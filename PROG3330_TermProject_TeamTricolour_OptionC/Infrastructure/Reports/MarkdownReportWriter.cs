//++ **Markdown Report Writer**
// Created by Andres Borges on 2026-12-04
//
// This class renders a ReportDocument as Markdown and safely writes it to the disk.

using Cca.Application.Reports;
using System.Text;

namespace Cca.Infrastructure.Reports;

/// <summary>
/// Renders a <see cref="ReportDocument"/> as Markdown and safely writes it to the disk.
/// </summary>
public sealed class MarkdownReportWriter :IReportWriter
{
    #region Methods...

    /// <inheritdoc />
    public ReportWriteResult Write(string fullPath, ReportDocument report)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullPath);
        ArgumentNullException.ThrowIfNull(report);

        if (Directory.Exists(fullPath))
            return ReportWriteResult.Failed(fullPath, $"{fullPath} is a folder; give a file name like report.md");

        string? folder = Path.GetDirectoryName(fullPath);
        if (string.IsNullOrEmpty(folder))
            return ReportWriteResult.Failed(fullPath, $"{fullPath} has no folder");

        string markdown = Render(report);
        string tempPath = Path.Combine(folder, $".{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");

        try
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(tempPath, markdown, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            File.Move(tempPath, fullPath, overwrite: true);

            return ReportWriteResult.Written(fullPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            TryDelete(tempPath);
            return ReportWriteResult.Failed(fullPath, $"couldn't write {fullPath}: {ex.Message}");
        }
    }

    /// <summary>
    /// Converts a <see cref="ReportDocument"/> into a Markdown text.
    /// </summary>
    /// <param name="report">The report document to convert.</param>
    /// <returns>The generated Markdown text.</returns>
    /// <exception cref="NotSupportedException">Thrown if the report contains unsupported block types.</exception>
    public static string Render(ReportDocument report)
    {
        ArgumentNullException.ThrowIfNull(report);

        var markdown = new StringBuilder();
        markdown.Append("# ").AppendLine(SingleLine(report.Title)).AppendLine();

        foreach (ReportSection section in report.Sections)
        {
            markdown.Append("## ").AppendLine(SingleLine(section.Heading)).AppendLine();

            foreach (ReportBlock block in section.Blocks)
            {
                switch (block)
                {
                    case ReportParagraph paragraph:
                        markdown.AppendLine(paragraph.Text);
                        break;

                    case ReportList list:
                        foreach (string item in list.Items)
                            markdown.Append("- ").AppendLine(SingleLine(item));
                        break;

                    case ReportTable table:
                        AppendTable(markdown, table);
                        break;

                    default:
                        throw new NotSupportedException($"The Markdown writer doesn't know how to write a {block.GetType().Name}.");
                }

                markdown.AppendLine();
            }
        }

        return markdown.ToString();
    }

    #region Helpers...

    /// <summary>
    /// Appends a Markdown table, including its headers, separator, and rows.
    /// </summary>
    /// <param name="markdown">The string builder to append the table to.</param>
    /// <param name="table">The table that contains the headers and rows.</param>
    private static void AppendTable(StringBuilder markdown, ReportTable table)
    {
        AppendRow(markdown, table.Headers);

        markdown.Append('|');
        for (int i = 0; i < table.Headers.Count; i++)
            markdown.Append(" --- |");
        markdown.AppendLine();

        foreach (IReadOnlyList<string> row in table.Rows)
            AppendRow(markdown, row);
    }

    /// <summary>
    /// Appends a Markdown table row using the provided cells.
    /// </summary>
    /// <param name="markdown">The string builder to append the row to.</param>
    /// <param name="cells">The cell values to append.</param>
    private static void AppendRow(StringBuilder markdown, IReadOnlyList<string> cells)
    {
        markdown.Append('|');
        foreach (string cell in cells)
            markdown.Append(' ').Append(Cell(cell)).Append(" |");
        markdown.AppendLine();
    }

    /// <summary>
    /// Normalizes a table's cell.
    /// </summary>
    /// <param name="text">The text to normalize.</param>
    /// <returns>The normailize string containing the table cell.</returns>
    private static string Cell(string text) => SingleLine(text).Replace("|", "\\|");

    /// <summary>
    /// Normalizes a single line.
    /// </summary>
    /// <param name="text">The text to normalize.</param>
    /// <returns>The normalized string of the single line.</returns>
    private static string SingleLine(string text) => text.Replace("\r\n", " ").Replace('\n', ' ').Replace('\r', ' ');

    /// <summary>
    /// Attempts to delete a file in the given path.
    /// </summary>
    /// <param name="path">The path of the file to try to delete.</param>
    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The writer already failed, and contains the error. No need to do anything here.
        }
    }

    #endregion

    #endregion
}