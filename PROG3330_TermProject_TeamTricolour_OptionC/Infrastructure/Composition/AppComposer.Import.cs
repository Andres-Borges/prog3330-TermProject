//++ **App Composer: Import**
// Created by Andres Borges on 2026-12-04
// Edited by Aden Hirdes on 2026-12-12
//
// This class wires the import and validation workstream's concrete types.

using Cca.Application.Import;
using Cca.Application.Reports;
using Cca.Application.Runner;
using Cca.Application.Services;
using Cca.Infrastructure.Import;
using Cca.Infrastructure.Reports;

namespace Cca.Infrastructure.Composition;

public static partial class AppComposer
{
    #region Methods...

    /// <summary>
    /// Creates the <see cref="DatasetService"/>.
    /// </summary>
    /// <param name="workspace">The <see cref="Workspace"/> the service loads into.</param>
    /// <returns>The created <see cref="DatasetService"/>.</returns>
    public static DatasetService CreateDatasetService(Workspace workspace) => CreateDatasetService(workspace, extraRuleFile: null);

    public static DatasetService CreateDatasetService(Workspace workspace, string? extraRuleFile)
    {
        ArgumentNullException.ThrowIfNull(workspace);

        return new DatasetService(
            CreateDatasetReader(),
            CreatePathResolver(),
            CreateRuleTreeBuilder(),
            new AnalysisService(),
            workspace,
            CreateRuleSpecReader(),
            extraRuleFile);
    }

    /// <summary>
    /// Creates the database reader.
    /// </summary>
    /// <returns>A instance of <see cref="JsonDatasetReader"/>.</returns>
    public static IDatasetReader CreateDatasetReader() => new JsonDatasetReader();

    /// <summary>
    /// Creates the path resolver.
    /// </summary>
    /// <returns>A instance of <see cref="PathResolver"/>.</returns>
    public static IPathResolver CreatePathResolver() => new PathResolver();

    public static IRuleSpecReader CreateRuleSpecReader() => new JsonRuleSpecReader();

    /// <summary>
    /// Creates the report writer.
    /// </summary>
    /// <returns>A instance of <see cref="MarkdownReportWriter"/>.</returns>
    public static IReportWriter CreateReportWriter() => new MarkdownReportWriter();

    /// <summary>
    /// Creates the report service.
    /// </summary>
    /// <returns>A instance of <see cref="ReportService"/>.</returns>
    public static ReportService CreateReportService() => new(CreateReportWriter(), CreatePathResolver());

    /// <summary>
    /// Creates the use case runner to run all use cases.
    /// </summary>
    /// <remarks>
    /// Creates its own workspace as to not interfere with the active menu session.
    /// </remarks>
    /// <returns>A instance of <see cref="UseCaseRunner"/>.</returns>
    public static UseCaseRunner CreateUseCaseRunner() => CreateUseCaseRunner(extraRuleFile: null);

    public static UseCaseRunner CreateUseCaseRunner(string? extraRuleFile)
        => new(CreateWorkspace, workspace => CreateDatasetService(workspace, extraRuleFile), CreateReportService());

    #endregion
}