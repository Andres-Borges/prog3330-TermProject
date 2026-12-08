// Created by Aden Hirdes on 2026-12-08

// TODO: Write docu comments

namespace Cca.Domain.Findings;

// What one sort did, so the menu and the experiment can show comparisons, moves and time
public sealed record SortResult(string Algorithm, int Count, long Comparisons, long Moves, TimeSpan Elapsed);
