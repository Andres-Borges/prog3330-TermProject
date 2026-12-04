//++ **Session**
// Created by Andres Borges on 2026-12-04
//
// This class represents one loaded dataset and all of its built components.

using Cca.Application.Services;
using Cca.Domain.Configuration;
using Cca.Domain.Findings;
using Cca.Domain.Import;
using Cca.Domain.Records;

namespace Cca.Application.Import;

/// <summary>
/// One loaded dataset and all of its built components.
/// </summary>
public sealed class Session
{
    #region Fields...

    private readonly List<ImportReport> _appends = [];

    #endregion

    #region Properties...

    /// <summary>
    /// The loaded dataset identity, including its origin, version, and exact file.
    /// </summary>
    public DatasetIdentity Identity { get; }

    /// <summary>
    /// The checked configuration values.
    /// </summary>
    public CheckedConfiguration CheckedConfiguration { get; }

    /// <summary>
    /// The configuration the analysis runs with.
    /// </summary>
    public AnalysisConfiguration Configuration { get; }

    /// <summary>
    /// The accepted records, including the <see cref="RecordList"/> and <see cref="AvlIndex"/>.
    /// </summary>
    public RecordStore Store { get; }

    /// <summary>
    /// A report of what happened to each record in the original load.
    /// </summary>
    public ImportReport Import { get; }

    /// <summary>
    /// A list of reports indicating what happened in each append since the load.
    /// </summary>
    /// <remarks>
    /// Ordered by oldest first.
    /// </remarks>
    public IReadOnlyList<ImportReport> Appends => _appends;

    /// <summary>
    /// The sorted findings.
    /// </summary>
    public FindingsArray Findings { get; }

    /// <summary>
    /// The latest group metrics and every root's outcome for every group.
    /// </summary>
    public AnalysisResult Analysis { get; private set; }

    /// <summary>
    /// The amount of accepted records.
    /// </summary>
    public int AcceptedCount => Store.Count;

    /// <summary>
    /// The amount of rejected records.
    /// </summary>
    public int RejectedCount
    {
        get
        {
            int total = Import.RejectedCount;
            foreach (ImportReport append in _appends)
                total += append.RejectedCount;

            return total;
        }
    }

    #endregion

    #region Constructors...

    public Session(DatasetIdentity identity, CheckedConfiguration checkedConfiguration, AnalysisConfiguration configuration,
        RecordStore store, ImportReport import, FindingsArray findings, AnalysisResult analysis)
    {
        ArgumentNullException.ThrowIfNull(identity);
        ArgumentNullException.ThrowIfNull(checkedConfiguration);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(import);
        ArgumentNullException.ThrowIfNull(findings);
        ArgumentNullException.ThrowIfNull(analysis);

        Identity = identity;
        CheckedConfiguration = checkedConfiguration;
        Configuration = configuration;
        Store = store;
        Import = import;
        Findings = findings;
        Analysis = analysis;
    }

    #endregion

    #region Methods...

    /// <summary>
    /// Records a finished append and the refreshed analysis.
    /// </summary>
    /// <remarks>
    /// <see langword="internal"/> because only the <see cref="DatasetService"/> calls this method.
    /// </remarks>
    /// <param name="report">The import report to append.</param>
    /// <param name="refreshed">The refreshed analysis result.</param>
    internal void ApplyAppend(ImportReport report, AnalysisResult refreshed)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(refreshed);

        _appends.Add(report);
        Analysis = refreshed;
    }

    /// <summary>
    /// Replaces the analysis value after a full rerun.
    /// </summary>
    /// <remarks>
    /// <see langword="internal"/> because only the Application services calls this method.
    /// </remarks>
    /// <param name="analysis">The analysis result to replace.</param>
    internal void ReplaceAnalysis(AnalysisResult analysis)
    {
        ArgumentNullException.ThrowIfNull(analysis);
        Analysis = analysis;
    }

    #endregion
}