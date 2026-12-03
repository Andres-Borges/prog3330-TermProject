// Created by Aden Hirdes on 2026-12-03

// TODO: Write docu comments

namespace Cca.Domain.Configuration;

public sealed class AnalysisWindow
{
    public DateTime StartUtc { get; }

    public DateTime EndUtc { get; }

    public TimeSpan Length => EndUtc - StartUtc;

    public AnalysisWindow(DateTime startUtc, DateTime endUtc)
    {
        if (endUtc <= startUtc) throw new ArgumentException("A window cannot end before it starts.", nameof(endUtc));

        StartUtc = startUtc;
        EndUtc = endUtc;
    }

    public bool Contains(DateTime timestampUtc) => timestampUtc >= StartUtc && timestampUtc < EndUtc;
}