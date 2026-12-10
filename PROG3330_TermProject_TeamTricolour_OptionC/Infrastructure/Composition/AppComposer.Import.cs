//++ **App Composer: Import**
// Created by Andres Borges on 2026-12-04
//
// This class wires the import and validation workstream's concrete types.

using Cca.Application.Import;
using Cca.Application.Reports;
using Cca.Application.Services;
using Cca.Infrastructure.Import;
using Cca.Infrastructure.Reports;

namespace Cca.Infrastructure.Composition;

/// <summary>
/// Wires the import and validation workstream's concrete types.
/// </summary>
public static partial class AppComposer
{
    #region Methods...

    /// <summary>
    /// Creates the <see cref="DatasetService"/>.
    /// </summary>
    /// <param name="workspace">The <see cref="Workspace"/> the service loads into.</param>
    /// <returns>The created <see cref="DatasetService"/>.</returns>
    public static DatasetService CreateDatasetService(Workspace workspace)
    {
        ArgumentNullException.ThrowIfNull(workspace);

        return new DatasetService(
            CreateDatasetReader(),
            CreatePathResolver(),
            CreateRuleTreeBuilder(),
            new AnalysisService(),
            workspace);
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

    /// <summary>
    /// Creates the report writer.
    /// </summary>
    /// <returns>A instance of <see cref="MarkdownReportWriter"/>.</returns>
    public static IReportWriter CreateReportWriter() => new MarkdownReportWriter();

    /// <summary>
    /// Creaets the report service.
    /// </summary>
    /// <returns>A instance of <see cref="ReportService"/>.</returns>
    public static ReportService CreateReportService() => new(CreateReportWriter(), CreatePathResolver());

    #endregion
}