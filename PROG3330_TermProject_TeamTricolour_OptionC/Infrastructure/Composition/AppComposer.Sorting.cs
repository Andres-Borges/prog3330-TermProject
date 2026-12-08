using Cca.Application.Import;
using Cca.Domain.Findings;

// Created by Aden Hirdes on 2026-12-08

// TODO: Write docu comments

namespace Cca.Infrastructure.Composition;

public static partial class AppComposer
{
    // Merge sort for bulk rebuilds, insertion sort for adding one to an already sorted array
    public static Workspace CreateWorkspace() => new(new MergeSorter(), new InsertionSorter());
}
