# Contribution Record: Jess Nguyen

## Summary

**Course:** PROG3330 Software Design Principles and Patterns, Term Project (Option C, Team Tricolour)

**Workstream:** 3, Data Structures and Lookup, including shared record models, custom array-backed storage, the Iterator design pattern, AVL indexing, synchronized record storage, lookup services and automated testing.

**Final state:** Everything merged to `main`. The core data structures and lookup services were committed on December 1, followed by 22 dedicated automated tests and test runner integration on December 11.

**Totals:** 4 of the repository's 59 commits at the time of verification (3 commits and 1 merge); 11 core C# implementation files (1,021 lines); 1 dedicated test file; 22 automated tests; and shared test runner integration.

**Verification:** All 22 Workstream 3 tests passed. The integrated project passed all 65 automated tests at the time of testing. Functional verification was completed for UC03, UC04 and UC08, with scalability verification for UC12 using increasing and shuffled datasets of up to 10,000 records.

## Files Added and Changed

```text
prog3330-TermProject/
├─ README.md                              CHANGED  initial repository setup test
│
└─ PROG3330_TermProject_TeamTricolour_OptionC/
   ├─ Domain/
   │  ├─ DataModels/                      -- shared record models --
   │  │  ├─ ContentRecord.cs              NEW   accepted record with ID, timestamp, entity, kind, metrics and tags
   │  │  ├─ ContentMetrics.cs             NEW   views, likes, comments, shares, watch seconds and duration
   │  │  └─ ContentTags.cs                NEW   content ID, topic, format, reporting period and cohort
   │  │
   │  └─ Records/                         -- custom data structures and Iterator --
   │     ├─ IRecordSource.cs              NEW   common contract for record access and traversal
   │     ├─ IRecordIndex.cs               NEW   common contract for indexed lookup and structural validation
   │     ├─ RecordList.cs                 NEW   custom array-backed collection, capacity expansion, insertion order
   │     ├─ RecordIterator.cs             NEW   explicit Iterator, independent position, modification detection
   │     ├─ AvlIndex.cs                   NEW   self-balancing tree, four rotations, lookup, height and balance checks
   │     └─ RecordStore.cs                NEW   synchronized insertion, duplicate rejection, consistency checks
   │
   ├─ Application/
   │  └─ Services/                        -- lookup services --
   │     ├─ LookupResult.cs               NEW   lookup outcome and key comparison count
   │     └─ LookupService.cs              NEW   AVL lookup and linear search through the custom Iterator
   │
   └─ Tests/
      ├─ RecordStructureTests.cs         IMPLEMENTED  AVL01-AVL10, ITER01-ITER11, STORE01
      └─ Program.cs                      CHANGED      registers 22 Workstream 3 tests in the shared runner
```

The shared record models were originally created under `Domain/Data Models/`. Aden later renamed the folder to `Domain/DataModels/`.

The CLI, import orchestration and scalability experiment runner were implemented by Andres. The domain calculations and findings review services were implemented by Aden. My implementation provides the underlying record storage, traversal and lookup functionality used by these components.

### Implementation File Breakdown

| File | Lines in initial implementation | Contribution |
|---|---:|---|
| `ContentRecord.cs` | 55 | Shared representation of an accepted content record |
| `ContentMetrics.cs` | 36 | Content engagement and duration metrics |
| `ContentTags.cs` | 47 | Content classification, reporting period and cohort |
| `IRecordSource.cs` | 23 | Record access and traversal contract |
| `IRecordIndex.cs` | 30 | Indexed lookup and structural validation contract |
| `RecordList.cs` | 116 | Custom array-backed collection |
| `RecordIterator.cs` | 128 | Explicit Iterator implementation |
| `AvlIndex.cs` | 342 | AVL insertion, rotations, lookup and validation |
| `RecordStore.cs` | 112 | Synchronized storage and duplicate rejection |
| `LookupResult.cs` | 43 | Lookup result and comparison count |
| `LookupService.cs` | 89 | AVL and linear lookup |
| **Total** | **1,021** | **11 core implementation files** |

Line counts include comments and blank lines. Automatically generated Visual Studio files, the initial test placeholder and README setup changes are excluded from the implementation total.

The December 11 testing commit added 569 lines and removed 6 lines across `RecordStructureTests.cs` and `Tests/Program.cs`.

## Pull Requests and Branches

| PR / Branch | What it merged or introduced |
|---|---|
| #1 (`Test`) | Initial repository setup and README test |
| `main` (direct) | Shared record models, `RecordList`, `RecordIterator`, `AvlIndex`, `RecordStore`, interfaces and lookup services |
| `main` (direct) | Dedicated AVL, Iterator and RecordStore tests, including integration with the shared test runner |

### Commits

| Date | Commit ID | Commit |
|---|---|---|
| 2026-11-27 | `e7b4d74` | test readme |
| 2026-11-27 | `7e445aa` | Merge pull request #1 from Andres-Borges/Test |
| 2026-12-01 | `b3e337b` | RecordList, Iterator, AVL Index |
| 2026-12-11 | `4255335` | Add AVL, Iterator and RecordStore unit tests |

The December 1 commit introduced the main Workstream 3 implementation supporting UC03, UC04, UC08 and UC12.

The December 11 commit added dedicated verification for all four AVL rotations, tree ordering and balance, increasing and decreasing insertion orders, Iterator behaviour, collection modification detection and RecordStore consistency.

Git history was verified using:

```powershell
git log main --author="Jess" --oneline
git log --all --author="Jess" --stat
git rev-list --all --count --author="Jess"
git rev-list --count main
```

At the time of verification, all four commits were present on `main`.

## Use Cases Owned and Supported

| Use Case | Where it lives |
|---|---|
| UC01 — Set and load a dataset (storage support) | `ContentRecord`, `ContentMetrics`, `ContentTags`, `RecordStore` |
| UC02 — Validate records (duplicate ID support) | `RecordStore.TryAdd`, `AvlIndex` |
| UC03 — Traverse records | `RecordList`, `RecordIterator`, `IRecordSource` |
| UC04 — Find a record by ID | `AvlIndex`, `IRecordIndex`, `LookupService`, `LookupResult` |
| UC08 — Append records (storage side) | `RecordStore`, `RecordList`, `AvlIndex` |
| UC11 — Run all tests | `RecordStructureTests`, registration in `Tests/Program.cs` |
| UC12 — Scalability experiment (lookup side) | `AvlIndex`, `LookupService`, key comparison counting and tree height |
| C4 — Prioritize review (evidence retrieval support) | `AvlIndex`, `IRecordIndex` |

UC03 and UC04 are the main use cases implemented by Workstream 3.

For UC08, my responsibility was keeping the record collection and index consistent during insertion and duplicate rejection. Andres implemented the append orchestration, while Aden implemented the affected group and findings refresh.

For UC12, I implemented the AVL and linear lookup algorithms and their comparison counting. Andres implemented the experiment runner, timing and report generation.

## Tests

### AVL Index Tests

| ID | Checks |
|---|---|
| AVL01 | LL rotation using insertion sequence 30, 20, 10; final root 20 and height 2 |
| AVL02 | RR rotation using insertion sequence 10, 20, 30; final root 20 and height 2 |
| AVL03 | LR rotation using insertion sequence 30, 10, 20; final root 20 and height 2 |
| AVL04 | RL rotation using insertion sequence 10, 30, 20; final root 20 and height 2 |
| AVL05 | Duplicate ID is rejected without changing record count, tree height or insertion order |
| AVL06 | Existing and missing IDs return correct results and comparison counts for AVL and linear lookup |
| AVL07 | Inserting 1,000 increasing IDs maintains AVL balance, produces height 10 and preserves retrieval of every record |
| AVL08 | Inserting 1,000 decreasing IDs maintains AVL balance, produces height 10 and preserves retrieval of every record |
| AVL09 | Empty AVL tree has count 0, height 0 and requires zero comparisons for lookup |
| AVL10 | Single-node AVL tree has count 1, height 1 and satisfies the balance invariant |

Each rotation test also verifies that no records are lost, the original `RecordList` insertion order remains unchanged and both data structures remain consistent.

**Result:** 10 passed, 0 failed, 0 skipped.

### Iterator Contract Tests

| ID | Checks |
|---|---|
| ITER01 | Empty collection returns false from `MoveNext()` |
| ITER02 | Single-record collection returns the record exactly once |
| ITER03 | Multiple records are traversed in their original insertion order |
| ITER04 | Repeated traversal returns identical sequences without removing records |
| ITER05 | Two independent Iterators maintain separate traversal positions |
| ITER06 | Accessing `Current` before `MoveNext()` throws `InvalidOperationException` |
| ITER07 | Accessing `Current` after the sequence ends throws `InvalidOperationException` |
| ITER08 | Repeated `MoveNext()` calls after the sequence ends continue returning false |
| ITER09 | Modifying the collection during traversal is detected and throws `InvalidOperationException` |
| ITER10 | `Reset()` throws `NotSupportedException` |
| ITER11 | Accessing a disposed Iterator throws `ObjectDisposedException` |

**Result:** 11 passed, 0 failed, 0 skipped.

### RecordStore Consistency Test

| ID | Checks |
|---|---|
| STORE01 | `RecordList` and `AvlIndex` maintain identical record counts and reference the same `ContentRecord` objects after successful insertion and duplicate rejection. Every sequentially accessible record is also retrievable through the AVL index. |

**Result:** 1 passed, 0 failed, 0 skipped.

### Automated Test Results

| Test Suite | Passed | Failed | Skipped |
|---|---:|---:|---:|
| Existing team tests | 43 | 0 | 0 |
| AVL Index tests | 10 | 0 | 0 |
| Iterator contract tests | 11 | 0 | 0 |
| RecordStore consistency test | 1 | 0 | 0 |
| **Total at Workstream 3 verification** | **65** | **0** | **0** |

**Individual result:** 22 passed, 0 failed, 0 skipped.

Whole suite (all workstreams):

```powershell
dotnet run --project Tests
```

**Result at the time of verification:** 65 passed, 0 failed, 0 skipped.

Adding the Workstream 3 tests increased the shared test suite from 43 to 65 tests, a 51.16% increase. The 22 dedicated tests accounted for 33.85% of the suite at that stage.

The team later expanded the automated test suite to 77 tests following additional domain and extension testing.

## Verified Results

### Solution Compilation

```powershell
dotnet build
```

- Domain, Application, Infrastructure, Tests and CLI projects compiled successfully under .NET 10.
- Zero compilation errors.
- Two nullable-reference warnings were reported in `SortTests.cs`, outside Workstream 3.
- All 65 automated tests passed following registration of the dedicated `RecordStructureTests` suite.

### Dataset Integration

Using the instructor-provided `sample_verified.json`:

- 151 accepted records, 0 rejected.
- Four content groups and four findings.
- Successful integration between the import service, shared record models, `RecordStore` and domain analysis.
- Existing integration tests IMP08 and IMP09 passed, verifying valid insertion and duplicate rejection.

### UC03 — Iterator Traversal

- All 151 accepted records were traversed in their original file order.
- Initial record sequence: 66, 75, 124, 9, 149.
- Final record ID: 15.
- A second traversal returned the same count and sequence.
- No records were consumed, removed or reordered during traversal.
- All 11 dedicated Iterator contract tests passed.

These results verify that the custom Iterator preserves the original file order and supports repeatable traversal.

### UC04 — Record Lookup

| Record ID | Scenario | Result | AVL comparisons | Linear comparisons |
|---|---|---|---:|---:|
| 66 | First record | Found | 4 | 1 |
| 15 | Last record | Found | 8 | 151 |
| 9223372036854775806 | Missing record | Not found | 7 | 151 |
| 2000000001 | Newly appended record | Found | 8 | 152 |

The AVL tree maintained a height of 8 during these lookup operations.

- First-record lookup demonstrates the best-case behaviour of linear search.
- Last-record lookup required 94.70% fewer key comparisons using AVL.
- Missing-record lookup required 95.36% fewer key comparisons using AVL.
- Lookup after append required 94.74% fewer key comparisons using AVL.
- Both lookup algorithms returned the expected results.

The first-record lookup is included to show that AVL lookup does not necessarily require fewer comparisons for every individual query. Its main advantage becomes clear when searching larger collections or records near the end of the collection.

### UC08 — Record Append and Consistency

| Scenario | Accepted | Rejected | Total records |
|---|---:|---:|---:|
| Initial sample import | 151 | 0 | 151 |
| Valid append | 1 | 0 | 152 |
| Duplicate append | 0 | 1 | 152 |

- Successfully appended record ID `2000000001`.
- Both `RecordList` and `AvlIndex` maintained 152 accepted records.
- The newly appended record was retrievable through both lookup algorithms.
- Reappending the same record was rejected as a duplicate.
- The duplicate attempt did not change the accepted record count or existing findings.
- The affected content group was successfully re-analyzed following the valid append.
- STORE01 independently verified synchronized record counts and shared object references.

### AVL Structural Verification

All four rotation cases produced the expected balanced tree.

| Rotation | Insertion sequence | Final root | Height | Result |
|---|---|---:|---:|---|
| LL | 30, 20, 10 | 20 | 2 | PASS |
| RR | 10, 20, 30 | 20 | 2 | PASS |
| LR | 30, 10, 20 | 20 | 2 | PASS |
| RL | 10, 30, 20 | 20 | 2 | PASS |

Additional structural verification:

| Scenario | Record count | AVL height | Result |
|---|---:|---:|---|
| Empty tree | 0 | 0 | PASS |
| Single-node tree | 1 | 1 | PASS |
| Increasing insertion order | 1,000 | 10 | PASS |
| Decreasing insertion order | 1,000 | 10 | PASS |

The increasing and decreasing insertion tests validated the tree after every insertion and confirmed successful retrieval of all inserted records.

### Integrated Use Case Verification

```powershell
dotnet run --project Cli -- run-all
```

| Use Case | Result |
|---|---|
| UC01 — Set and load a dataset | 151 accepted, 0 rejected |
| UC02 — Validate records | All accepted records validated |
| UC03 — Traverse records | 151 records, first 66, last 15, same on a second pass |
| UC04 — Find a record by ID | Found ID 66 in 4 AVL comparisons, linear search required 1, tree height 8 |
| UC08 — Append records | 1 accepted, 0 rejected, 152 records after append |
| UC09 — Export a findings report | Successfully generated `out/findings-report.md` |
| UC10 — Reset or reload | Reloaded twice with the same 4 findings in the same order |

**Overall result:** 13 steps, 13 passed, 0 failed.

The integrated run confirms that the Workstream 3 components operate correctly with the import, analysis, reporting and CLI components developed by the other workstreams.

### Scalability Experiment — UC12

The AVL index and linear lookup implementation were evaluated using the integrated scalability experiment runner developed by Andres.

```powershell
dotnet run --project Cli -- experiment
```

#### Experiment Methodology

| Parameter | Configuration |
|---|---|
| Runtime | .NET 10.0.12 |
| Operating system | Windows x64 |
| Logical processors | 16 |
| Build configuration | Debug |
| Dataset sizes | 100, 1,000 and 10,000 records |
| Insertion orders | Increasing and shuffled |
| Warm-up runs | 1 |
| Measured runs | 3 |
| Reported measurement | Median |
| Queries per dataset | 5 |
| Timing mechanism | High-resolution `Stopwatch` |

#### Key Comparison Results

| Records | Insertion order | AVL height | AVL comparisons | Linear comparisons | Reduction |
|---:|---|---:|---:|---:|---:|
| 100 | Increasing | 7 | 34 | 351 | 90.31% |
| 100 | Shuffled | 8 | 30 | 307 | 90.23% |
| 1,000 | Increasing | 10 | 48 | 3,501 | 98.63% |
| 1,000 | Shuffled | 12 | 50 | 3,388 | 98.52% |
| 10,000 | Increasing | 14 | 65 | 35,001 | 99.81% |
| 10,000 | Shuffled | 16 | 65 | 34,464 | 99.81% |

All lookup queries returned the expected results across the six completed dataset and insertion-order combinations.

#### Execution Time Results

Median execution times for batches of five queries:

| Records | Insertion order | AVL (µs) | Linear (µs) |
|---:|---|---:|---:|
| 100 | Increasing | 0.6 | 11.6 |
| 100 | Shuffled | 0.4 | 8.6 |
| 1,000 | Increasing | 0.6 | 91.7 |
| 1,000 | Shuffled | 0.7 | 95.3 |
| 10,000 | Increasing | 0.7 | 932.3 |
| 10,000 | Shuffled | 1.0 | 925.7 |

#### Scalability Analysis

When the dataset size increased 100 times, from 100 to 10,000 records in increasing insertion order:

- Linear search comparisons increased from 351 to 35,001, approximately 99.72 times.
- AVL lookup comparisons increased from 34 to 65, approximately 1.91 times.
- AVL tree height increased from 7 to 14.
- AVL median lookup time increased from 0.6 to 0.7 microseconds.
- Linear median lookup time increased from 11.6 to 932.3 microseconds.

At 10,000 records, the AVL index achieved a 99.81% reduction in key comparisons compared with linear search.

The results are consistent with the expected O(log n) lookup complexity of AVL trees compared with the O(n) worst-case complexity of linear search.

The increasing-order experiment is particularly important because an ordinary binary search tree can become a long chain when receiving sequential IDs. The implemented AVL index maintained a height of only 14 for 10,000 increasing records.

The execution times are specific to the machine and Debug build used during testing. Key comparison counts and tree heights provide additional evidence that does not depend directly on processor speed.

#### Million-Record Experiment

The million-record load was skipped during my local verification because `data_1000000_shuffled.json` was unavailable in my local dataset directory.

Andres completed the million-record experiment separately, as documented in his contribution record.

The completed local experiment results were generated in `out/experiment.md`. The million-record scenario is not claimed as independently verified in my contribution record.

## Design Decisions

- **Two data structures serve different purposes.** `RecordList` preserves the original insertion order for sequential traversal, while `AvlIndex` provides efficient lookup by unique record ID. Keeping both allows the application to support traversal and indexed retrieval without changing the original record order.

- **Custom array-backed collection.** `RecordList` manages its own storage and capacity expansion instead of relying on a built-in `List<ContentRecord>`. This demonstrates the underlying collection implementation required by the assignment.

- **Explicit Iterator instead of yield return.** `RecordIterator` implements `IEnumerator` explicitly and maintains its own traversal position. This makes the Iterator design pattern and its state-management responsibilities visible in the implementation.

- **Independent Iterator state.** Each Iterator instance maintains its own position, allowing multiple independent traversals over the same collection without interfering with each other.

- **Non-destructive traversal.** Iteration reads existing records without removing or reordering them. Repeated traversal produces the same sequence when the collection remains unchanged.

- **Collection modification detection.** `RecordList` maintains a version number. The Iterator checks this version to detect changes to the collection during traversal rather than silently continuing with potentially inconsistent results.

- **AVL instead of an ordinary binary search tree.** Sequential IDs can cause an ordinary binary search tree to become a long chain. AVL rotations prevent this by maintaining balanced subtree heights.

- **All four rotation cases are implemented.** LL and RR imbalances require single rotations, while LR and RL imbalances require double rotations. This allows the tree to handle different insertion patterns.

- **Consistent height convention.** An empty subtree has height zero, while a leaf node has height one. Each node stores its height based on the taller of its two child subtrees.

- **Balance is maintained after insertion.** As recursive insertion returns through affected ancestors, their heights are recalculated and rotations are applied when necessary.

- **Rotations preserve ordering.** AVL rotations rearrange tree nodes without violating binary search tree ordering or modifying the original insertion sequence maintained by `RecordList`.

- **RecordStore coordinates both structures.** Accepted records enter through a common insertion mechanism, reducing the risk of updating one data structure without updating the other during normal insertion.

- **Duplicate detection uses the index.** `RecordStore` rejects duplicate IDs through the AVL-based storage mechanism rather than scanning the entire `RecordList`.

- **Shared object references.** `RecordList` and `AvlIndex` reference the same `ContentRecord` objects instead of creating separate copies of each record.

- **Interfaces separate contracts from implementation.** `IRecordSource` and `IRecordIndex` allow other application components to consume traversal and lookup functionality without depending directly on the internal storage implementation.

- **Lookup logic is separated from presentation.** `LookupService` performs searches and returns `LookupResult` objects. Console input, formatting and presentation remain the responsibility of the CLI.

- **Comparison counting is consistent.** Each visited record or AVL node contributes one key comparison. This provides a meaningful comparison between the two lookup algorithms.

- **Structural validation is explicit.** `ValidateBalance()` verifies binary search tree ordering, actual subtree heights, stored node heights, balance factors and node count instead of relying solely on successful lookup.

- **Controlled synthetic test records.** Dedicated unit tests use small records with predictable IDs to isolate AVL rotations and Iterator behaviour from JSON parsing and domain calculations.

- **Integration testing complements unit testing.** Dedicated tests verify internal data structure behaviour, while the instructor-provided datasets verify interaction with import, analysis, append and CLI operations.

- **Performance conclusions are based on measured results.** Key comparison counts, tree heights and execution times are reported separately rather than assuming one algorithm is always faster than another.

