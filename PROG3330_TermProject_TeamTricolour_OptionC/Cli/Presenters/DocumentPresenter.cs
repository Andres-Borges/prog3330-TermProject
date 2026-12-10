//++ **Document Presenter**
// Created by Andres Borges on 2026-12-10
//
// This class prints a report document to the console, with aligned tables.

using Cca.Application.Reports;

namespace Cca.Cli.Presenters;

/// <summary>
/// Prints a report document to the console, with aligned tables.
/// </summary>
public static class DocumentPresenter
{
    #region Methods...

    /// <summary>
    /// Prints a report document to a text output.
    /// </summary>
    /// <param name="document">The report document to print.</param>
    /// <param name="output">The writer to receive the formatted report.</param>
    public static void Print(ReportDocument document, TextWriter output)
    {
        output.WriteLine(document.Title);

        foreach (ReportSection section in document.Sections)
        {
            output.WriteLine();
            output.WriteLine(section.Heading);

            foreach (ReportBlock block in section.Blocks)
            {
                switch (block)
                {
                    case ReportParagraph paragraph:
                        output.WriteLine(paragraph.Text);
                        break;
                    case ReportList list:
                        foreach (string item in list.Items)
                            output.WriteLine($"  - {item}");
                        break;
                    case ReportTable table:
                        PrintTable(table, output);
                        break;
                }
            }
        }
    }

    /// <summary>
    /// Prints a table with column widths adjusted to fit its headers and rows.
    /// </summary>
    /// <param name="table">The table to print.</param>
    /// <param name="output">The writer to receive the formatted table.</param>
    private static void PrintTable(ReportTable table, TextWriter output)
    {
        var widths = new int[table.Headers.Count];
        for (int c = 0; c < widths.Length; c++)
            widths[c] = table.Headers[c].Length;

        foreach (IReadOnlyList<string> row in table.Rows)
            for (int c = 0; c < widths.Length; c++)
                widths[c] = Math.Max(widths[c], row[c].Length);

        var rule = new string[widths.Length];
        for (int c = 0; c < widths.Length; c++)
            rule[c] = new string('-', widths[c]);

        output.WriteLine(Line(table.Headers, widths));
        output.WriteLine(Line(rule, widths));
        foreach (IReadOnlyList<string> row in table.Rows)
            output.WriteLine(Line(row, widths));
    }

    /// <summary>
    /// Formats a row of cells with padding to align them to their respective column widths.
    /// </summary>
    /// <param name="cells">The cell values to format.</param>
    /// <param name="widths">The width allocated to each column.</param>
    /// <returns>A formatted line with the cells separated by spacing.</returns>
    private static string Line(IReadOnlyList<string> cells, int[] widths)
    {
        var parts = new string[cells.Count];
        for (int c = 0; c < cells.Count; c++)
            parts[c] = cells[c].PadRight(widths[c]);

        return ("  " + string.Join("  ", parts)).TrimEnd();
    }

    #endregion
}