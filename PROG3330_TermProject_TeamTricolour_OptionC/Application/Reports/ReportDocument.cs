//++ **Report Document**
// Created by Andres Borges on 2026-12-04
//
// This class represens a format-neutral report, with a title and sections, lists and tables.

namespace Cca.Application.Reports;

/// <summary>
/// A completed report, independent of any file format.
/// </summary>
public sealed class ReportDocument
{
    #region Properties...

    /// <summary>
    /// The report's title.
    /// </summary>
    public string Title { get; }

    /// <summary>
    /// The report sections, in order.
    /// </summary>
    public IReadOnlyList<ReportSection> Sections { get; }

    #endregion

    #region Constructors...

    public ReportDocument(string title, IEnumerable<ReportSection> sections)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(sections);

        Title = title;

        // We use a copy to ensure immutability
        Sections = [.. sections];
    }

    #endregion
}

/// <summary>
/// A report's section.
/// </summary>
public sealed class ReportSection
{
    #region Properties...

    /// <summary>
    /// The section heading.
    /// </summary>
    public string Heading { get; }

    /// <summary>
    /// The section's content, in order.
    /// </summary>
    public IReadOnlyList<ReportBlock> Blocks { get; }

    #endregion

    #region Constructors...

    public ReportSection(string heading, IEnumerable<ReportBlock> blocks)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(heading);
        ArgumentNullException.ThrowIfNull(blocks);

        Heading = heading;

        // We use a copy to ensure immutability
        Blocks = [.. blocks];
    }

    #endregion
}

/// <summary>
/// An abstrac class representing a piece of section content.
/// </summary>
public abstract class ReportBlock {}

/// <summary>
/// A paragraph of plain text.
/// </summary>
public sealed class ReportParagraph : ReportBlock
{
    #region Properties...

    /// <summary>
    /// The text.
    /// </summary>
    public string Text { get; }

    #endregion

    #region Constructors...

    public ReportParagraph(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        Text = text;
    }

    #endregion
}

/// <summary>
/// A bulleted list.
/// </summary>
public sealed class ReportList : ReportBlock
{
    #region Properties...

    /// <summary>
    /// The items, in order.
    /// </summary>
    public IReadOnlyList<string> Items { get; }

    #endregion

    #region Constructors...

    public ReportList(IEnumerable<string> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        // We use a copy to ensure immutability
        Items = [.. items];
    }

    #endregion
}

/// <summary>
/// A table with a header row.
/// </summary>
/// <remarks>
/// Every row must have one cell per header.
/// </remarks>
public sealed class ReportTable : ReportBlock
{
    #region Properties...

    /// <summary>
    /// The column headers.
    /// </summary>
    public IReadOnlyList<string> Headers { get; }

    /// <summary>
    /// The rows, each with one cell per header.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<string>> Rows { get; }

    #endregion

    #region Constructors...

    public ReportTable(IEnumerable<string> headers, IEnumerable<IEnumerable<string>> rows)
    {
        ArgumentNullException.ThrowIfNull(headers);
        ArgumentNullException.ThrowIfNull(rows);

        string[] headerCopy = [.. headers];
        if (headerCopy.Length == 0)
            throw new ArgumentException("A table needs at least one column.", nameof(headers));

        var rowCopies = new List<IReadOnlyList<string>>();
        foreach (IEnumerable<string> row in rows)
        {
            string[] cells = [.. row];
            if (cells.Length != headerCopy.Length)
                throw new ArgumentException($"Every row needs {headerCopy.Length} cells, one got {cells.Length}.", nameof(rows));

            rowCopies.Add(cells);
        }

        Headers = headerCopy;
        Rows = rowCopies;
    }

    #endregion
}