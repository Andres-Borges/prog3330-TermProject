// created by Jess Nguyen 2026-12-01

using System;

using System.Collections.Generic;

namespace Cca.Domain.Records;

// Provides read-only access to the record collection.
//
// IEnumerable allows other classes to use foreach
// without knowing how records are stored internally.
//
// Aden can use this interface to read records for analysis.
// LookupService also uses it to perform linear search.
//
// No Add method is exposed because RecordStore should
// be responsible for adding records to both data structures.

public interface IRecordSource : IEnumerable<ContentRecord>
{
    int Count { get; }
}