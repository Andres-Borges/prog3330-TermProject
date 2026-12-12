//++ **Dataset Service**
// Created by Andres Borges on 2026-12-04
// Edited by Aden Hirdes on 2026-12-08
//
// This service is responsible for loading, appending, resetting and reloading datasets.

using Cca.Application.Import;
using Cca.Domain.Configuration;
using Cca.Domain.Findings;
using Cca.Domain.Import;
using Cca.Domain.Records;
using Cca.Domain.Rules.Creation;

namespace Cca.Application.Services;

/// <summary>
/// Responsible for loading, appending, resetting and reloading datasets.
/// </summary>
/// <remarks>
/// A new session is only made active if every load and import step is successful. 
/// </remarks>
public sealed class DatasetService
{
    #region Fields...

    private readonly IDatasetReader _reader;
    private readonly IPathResolver _paths;
    private readonly RuleTreeBuilder _rules;
    private readonly AnalysisService _analysis;
    private readonly Workspace _workspace;
    private readonly IRuleSpecReader? _ruleReader;
    private readonly string? _extraRuleFile;

    private readonly EnvelopeValidator _envelopes = new();
    private readonly ConfigurationValidator _configurations = new();

    #endregion

    #region Constructors...

    public DatasetService(IDatasetReader reader, IPathResolver paths, RuleTreeBuilder rules,
        AnalysisService analysis, Workspace workspace, IRuleSpecReader? ruleReader = null, string? extraRuleFile = null)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(analysis);
        ArgumentNullException.ThrowIfNull(workspace);

        if (extraRuleFile is not null && ruleReader is null)
            throw new ArgumentException("An extra rule file needs a rule reader.", nameof(ruleReader));

        _reader = reader;
        _paths = paths;
        _rules = rules;
        _analysis = analysis;
        _workspace = workspace;
        _ruleReader = ruleReader;
        _extraRuleFile = extraRuleFile;
    }

    #endregion

    #region Methods...

    /// <summary>
    /// Loads a dataset and makes it active.
    /// </summary>
    /// <remarks>
    /// Previous session remains active on failure.
    /// </remarks>
    /// <param name="input">The user-typed path.</param>
    /// <returns>The new session, or why the load failed.</returns>
    public LoadResult Load(string? input)
    {
        (string? fullPath, ImportFailure failure, string? error) = ResolveFile(input);
        if (failure is not ImportFailure.None)
            return LoadResult.Failed(failure, fullPath, [error!]);

        DatasetReadResult read = _reader.Read(fullPath!);
        if (!read.Succeeded)
            return LoadResult.Failed(ImportFailure.ReadFailed, fullPath, [read.Error!]);

        using IDatasetDocument document = read.Document!;

        CheckResult<EnvelopeInfo> envelopeCheck = _envelopes.Validate(document.Envelope);
        if (!envelopeCheck.IsValid)
            return LoadResult.Failed(ImportFailure.InvalidEnvelope, fullPath, envelopeCheck.Errors);

        EnvelopeInfo envelope = envelopeCheck.Value!;

        CheckResult<CheckedConfiguration> configurationCheck = _configurations.Validate(envelope.Configuration);
        if (!configurationCheck.IsValid)
            return LoadResult.Failed(ImportFailure.InvalidConfiguration, fullPath, configurationCheck.Errors);

        CheckedConfiguration checkedConfiguration = configurationCheck.Value!;

        if (_extraRuleFile is not null)
        {
            (CheckedConfiguration? withExtra, List<string> extraErrors) = AddExtraRule(checkedConfiguration);
            if (withExtra is null)
                return LoadResult.Failed(ImportFailure.InvalidConfiguration, fullPath, extraErrors);

            checkedConfiguration = withExtra;
        }

        RuleTreeBuildResult built = _rules.Build(checkedConfiguration.RuleTrees);
        if (!built.Succeeded)
            return LoadResult.Failed(ImportFailure.InvalidConfiguration, fullPath, Prefix("configuration.", built.Errors));

        (Dictionary<string, FindingRanking> rankings, List<string> rankingErrors) = BuildRankings(checkedConfiguration);
        if (rankingErrors.Count > 0)
            return LoadResult.Failed(ImportFailure.InvalidConfiguration, fullPath, rankingErrors);

        var configuration = new AnalysisConfiguration(
            checkedConfiguration.Baseline,
            checkedConfiguration.Current,
            checkedConfiguration.RoundingDecimalPlaces,
            built.Roots,
            rankings);

        var store = new RecordStore();
        var report = new ImportReport();
        var validator = new RecordValidator(configuration.Current, envelope.EvaluationTimeUtc);

        document.ForEachRecord((index, raw) => ImportRecord(index, raw, validator, store, report, changedGroups: null));

        var findings = new FindingsArray(_workspace.BulkSorter, _workspace.InsertSorter, PickRanking(rankings));

        // Keeps the user's pick across loads, there's nothing to sort yet
        findings.SetSorter(_workspace.Sorter);
        AnalysisResult analysis = _analysis.Analyze(store.Records, configuration, envelope.EvaluationTimeUtc, findings);

        var identity = new DatasetIdentity(
            fullPath!,
            envelope.SchemaVersion,
            envelope.Option,
            checkedConfiguration.DatasetVersion,
            envelope.EvaluationTimeUtc,
            document.Sha256,
            document.SizeBytes);

        var session = new Session(identity, checkedConfiguration, configuration, store, report, findings, analysis);

        // Only changes the workspace after all validations pass and the new session is successfully built
        _workspace.Activate(session);

        return LoadResult.Loaded(session);
    }

    /// <summary>
    /// Appends the records from a dataset file to the active session.
    /// </summary>
    /// <param name="input">The user-typed path.</param>
    /// <returns>An <see cref="AppendResult"/> object, containing either the resolved path, or the reasons it failed to append.</returns>
    public AppendResult Append(string? input)
    {
        Session? session = _workspace.Active;
        if (session is null)
            return AppendResult.Failed(ImportFailure.NoDataset, null, ["no dataset is loaded; load one before appending"]);

        (string? fullPath, ImportFailure failure, string? error) = ResolveFile(input);
        if (failure is not ImportFailure.None)
            return AppendResult.Failed(failure, fullPath, [error!]);

        DatasetReadResult read = _reader.Read(fullPath!);
        if (!read.Succeeded)
            return AppendResult.Failed(ImportFailure.ReadFailed, fullPath, [read.Error!]);

        using IDatasetDocument document = read.Document!;

        CheckResult<EnvelopeInfo> envelopeCheck = _envelopes.Validate(document.Envelope);
        if (!envelopeCheck.IsValid)
            return AppendResult.Failed(ImportFailure.InvalidEnvelope, fullPath, envelopeCheck.Errors);

        var validator = new RecordValidator(session.Configuration.Current, session.Identity.EvaluationTimeUtc);
        var report = new ImportReport();
        var changedGroups = new HashSet<string>(StringComparer.Ordinal);

        document.ForEachRecord((index, raw) => ImportRecord(index, raw, validator, session.Store, report, changedGroups));

        AnalysisResult refreshed = changedGroups.Count == 0
            ? session.Analysis
            : _analysis.Refresh(
                session.Store.Records,
                session.Configuration,
                session.Identity.EvaluationTimeUtc,
                session.Findings,
                session.Analysis,
                changedGroups);

        session.ApplyAppend(report, refreshed);

        return AppendResult.Appended(fullPath!, report, changedGroups);
    }

    /// <summary>
    /// Drops the active session.
    /// </summary>
    /// <remarks>
    /// Ranking choices and sorting remain. 
    /// </remarks>
    public void Reset() => _workspace.Clear();

    /// <summary>
    /// Reads the active dataset's file in a brand-new session.
    /// </summary>
    /// <returns>The new active session, or the reasons why it failed to reload.</returns>
    public LoadResult Reload()
    {
        Session? session = _workspace.Active;
        if (session is null)
            return LoadResult.Failed(ImportFailure.NoDataset, null, ["no dataset is loaded, so there is nothing to reload"]);

        return Load(session.Identity.Path);
    }

    #region Helpers...

    /// <summary>
    /// Resolves the user's input, and checks if a file exists.
    /// </summary>
    /// <param name="input">The user's input to check.</param>
    /// <returns>A tuple object containing the resolved full path, and any failures found.</returns>
    private (string? FullPath, ImportFailure Failure, string? Error) ResolveFile(string? input)
    {
        ResolvedPath resolved = _paths.Resolve(input);

        if (resolved.Error is not null || resolved.FullPath is null)
            return (resolved.FullPath, ImportFailure.InvalidPath, resolved.Error ?? "the path couldn't be resolved");

        if (!resolved.FileExists)
            return (resolved.FullPath, ImportFailure.FileNotFound, $"no file at {resolved.FullPath}");

        return (resolved.FullPath, ImportFailure.None, null);
    }

    /// <summary>
    /// Imports a record.
    /// </summary>
    /// <param name="index">The zero-based index of the record.</param>
    /// <param name="raw">The raw data to import.</param>
    /// <param name="validator">The validator.</param>
    /// <param name="store">The store.</param>
    /// <param name="report">The report tracking accepted records.</param>
    /// <param name="changedGroups">A set of group keys for successfully imported records.</param>
    private static void ImportRecord(int index, RawValue raw, RecordValidator validator, RecordStore store, ImportReport report, HashSet<string>? changedGroups)
    {
        RecordCheck check = validator.Validate(raw);

        if (!check.IsValid)
        {
            report.Reject(new Rejection(index, check.RecordId, check.Reasons));
            return;
        }

        ContentRecord record = check.Record!;

        if (!store.TryAdd(record))
        {
            report.Reject(new Rejection(index, record.Id, [RejectionReasons.DuplicateId]));
            return;
        }

        report.Accept(record.Id);
        changedGroups?.Add(record.GroupKey);
    }

    private (CheckedConfiguration? Configuration, List<string> Errors) AddExtraRule(CheckedConfiguration configuration)
    {
        (string? fullPath, ImportFailure failure, string? error) = ResolveFile(_extraRuleFile);
        if (failure is not ImportFailure.None)
            return (null, [$"extra rule file: {error}"]);

        RuleSpecReadResult read = _ruleReader!.Read(fullPath!);
        if (!read.Succeeded)
            return (null, Prefix($"extra rule file {fullPath}: ", read.Errors));

        var ruleTrees = new List<RuleRootSpec>(configuration.RuleTrees) { read.Root! };

        var withExtra = new CheckedConfiguration(
            configuration.DatasetVersion,
            configuration.Seed,
            configuration.Synthetic,
            configuration.Grouping,
            configuration.PriorityDefinition,
            configuration.Baseline,
            configuration.Current,
            configuration.RoundingDecimalPlaces,
            ruleTrees,
            configuration.RankingModes);

        return (withExtra, []);
    }

    /// <summary>
    /// Builds a <see cref="FindingRanking"/> object for every ranking mode.
    /// </summary>
    /// <param name="configuration">The configuration.</param>
    /// <returns>A tuple object containing the rankings created and a list of errors (if any).</returns>
    private static (Dictionary<string, FindingRanking> Rankings, List<string> Errors) BuildRankings(CheckedConfiguration configuration)
    {
        var rankings = new Dictionary<string, FindingRanking>(StringComparer.Ordinal);
        List<string> errors = new();

        // Builds a FindingRanking for each mode
        foreach (KeyValuePair<string, IReadOnlyList<string>> mode in configuration.RankingModes)
        {
            try
            {
                rankings[mode.Key] = FindingRanking.FromKeys(mode.Value);
            }
            catch (ArgumentException ex)
            {
                errors.Add($"configuration.rankingModes.{mode.Key}: {ex.Message}");
            }
        }

        return (rankings, errors);
    }

    /// <summary>
    /// Picks the chosen ranking mode selected by the user.
    /// </summary>
    /// <remarks>
    /// Defaults to first mode if no ranking was chosen.
    /// </remarks>
    /// <param name="rankings">The list of ranking modes from the configuration.</param>
    /// <returns>The <see cref="FindingRanking"/> object containing the ranking mode selected by the user.</returns>
    /// <exception cref="InvalidOperationException">Thrown if no ranking mode can be found.</exception>
    private FindingRanking PickRanking(Dictionary<string, FindingRanking> rankings)
    {
        if (_workspace.RankingMode is string chosen && rankings.TryGetValue(chosen, out FindingRanking? ranking))
            return ranking;

        foreach (FindingRanking first in rankings.Values)
            return first;

        throw new InvalidOperationException("A checked configuration always needs to have at least one ranking mode.");
    }

    /// <summary>
    /// Adds a prefix string to each error message.
    /// </summary>
    /// <param name="prefix">The prefix to add.</param>
    /// <param name="errors">The list of all errors.</param>
    /// <returns>A list of prefixed error messages.</returns>
    private static List<string> Prefix(string prefix, IReadOnlyList<string> errors)
    {
        var prefixed = new List<string>(errors.Count);
        foreach (string error in errors)
            prefixed.Add(prefix + error);

        return prefixed;
    }

    #endregion

    #endregion
}