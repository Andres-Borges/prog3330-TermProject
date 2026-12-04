//++ **Recording Reporter Writer**
// Created by Andres Borges on 2026-12-04
//
// Test implementation of IReportWriter, keeping every report instead of writing a file.

using Cca.Application.Reports;

namespace Cca.Tests.Support;

/// <summary>
/// Test implementation of <see cref="IReportWriter">, keeping every report instead of writing a file.
/// </summary>
public sealed class RecordingReportWriter : IReportWriter
{
    #region Fields...

    private readonly List<(string Path, ReportDocument Report)> _written = [];

    #endregion

    #region Properties...

    /// <summary>
    /// Every "written" report, in order.
    /// </summary>
    /// <remarks>
    /// We use a tuple object containing both the path and the <see cref="ReportDocument"/>.
    /// </remarks>
    public IReadOnlyList<(string Path, ReportDocument Report)> Written => _written;

    #endregion

    #region Methods...

    /// <inheritdoc />
    public ReportWriteResult Write(string fullPath, ReportDocument report)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullPath);
        ArgumentNullException.ThrowIfNull(report);

        _written.Add((fullPath, report));
        return ReportWriteResult.Written(fullPath);
    }

    #endregion
}