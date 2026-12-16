# Design Report

| **Field** | **Details** |
|---|---|
| Project | Term Group Project - `Option C` |
| Group | Group 5 |
| Course | PROG3330 - Software Design Principles & Patterns |
| Professor | Pedro Da Silva E Souza Miranda |
| Dataset Pack | Option C |
| Dataset Version | `2026.11.20-v1` |

A C# console app (.NET 10) that:

- loads the professor's creator-content JSON and validates it
- works out metrics for each topic/format group across two 25-day windows
- runs the three rule trees from the dataset's config
- ranks whatever it finds

Everything runs offline on the supplied pack. Nothing in the core touches `Console`, so a different front end could reuse the same application services.

## 1. Use Cases

### Domain Use Cases (C1-C4)

The four Option C use cases. The actor is the Creator for all four.

```mermaid
flowchart TD
  D[("Accepted records<br/>RecordList + AVL index")] --> C1["C1 Calculate content metrics<br/>per topic/format, per window"]
  C1 --> C3["C3 Compare content groups<br/>explicit denominators"]
  C1 --> C2["C2 Detect changes<br/>three rule trees, three-valued"]
  C2 --> C4["C4 Prioritize review<br/>ranked findings"]
  C4 -. "supporting IDs looked up<br/>through the AVL index" .-> D
```

| Use case | Goal | Key steps | Success on the sample |
| --- | --- | --- | --- |
| **C1** Calculate content metrics | See views, likes, comments, shares, watch time, engagement rate and retention for each topic/format group, in each window | Walk the records with the iterator, put each one in its group and window, add up the totals, then work out the rates from those totals | 4 groups; `topic-0/format-0` has current views 7,748, engagement 0.029040 and retention 0.25 |
| **C2** Detect changes | Find groups with strong view growth, an engagement drop or low retention, but only where there's enough data | Evaluate every root rule against every group, make one finding for each `Match`, rebuild the findings array from scratch | 12 outcomes (4 groups × 3 roots) and 4 findings |
| **C3** Compare content groups | Compare groups between the baseline and current windows, with every denominator shown | Roll the window totals up to `topic/format`, `topic` or `format`, show each rate as numerator / denominator | `topic-0/format-0`: engagement 258 / 2,750 = 0.093818 vs 225 / 7,748 = 0.029040 |
| **C4** Prioritize review | Get a ranked list of findings and see the records behind the one you pick | Show the findings in order, look up each supporting record through the AVL index | `severity` order: engagement-decline, retention-review (`topic-0`), retention-review (sparse), view-growth; the sparse finding shows record 151 |

Retention is the watch-time measure: total watch seconds / total possible watch seconds (views × video length). Every metric is a total for one day, so adding days together is fine. The "is there enough data?" checks are the `MinimumSample` leaves (`currentCount >= 5`, `baselineCount >= 5`, `views >= 100`). An empty dataset says "empty or insufficient data", never a clean "0 findings".

### Universal Use Cases (UC01-UC12)

| Use case | Goal | Menu |
| --- | --- | --- |
| UC01 Set and load a dataset | Point the app at a dataset file and load it without recompiling | 1 |
| UC02 Validate records | Know how many records got accepted and why the others didn't | 1, 2 |
| UC03 Traverse records | Show that the records go through our own iterator, in file order | 2 |
| UC04 Find a record by ID | Look up an accepted record through the AVL index | 2 |
| UC05 Show and evaluate a rule | See a rule tree and how it evaluates for one group | 2 |
| UC06 Run the domain use cases | Run C1-C4 in order, with a pass/fail line for each | 2 |
| UC07 Sort findings | Pick merge or insertion sort and a ranking mode, and see the sorted findings | 5 |
| UC08 Append a record | Add new records after loading, without reloading | 2 |
| UC09 Export a findings report | Save a findings report to a path the user picks | 2 |
| UC10 Reset or reload | Start clean, or reload the current file | 7 |
| UC11 Run all tests | Run the whole test suite from the menu and get honest totals | 4 |
| UC12 Run the scalability experiment | Measure lookup and sorting at 100, 1,000 and 10,000 records (plus the million-record file) | 6 |

Menu item 3 runs all use cases (UC01-UC05, C1-C4, UC07-UC10) on a fresh workspace with a pass/fail summary. Every use case sets up what it needs: if there's no dataset yet, it loads the sample from settings or asks for a path.

## 2. Architecture

### Projects and Layers

```text
prog3330-TermProject/
|_ cca.settings.json                              demo, experiment and output paths (no filenames in code)
|_ data/Option_C_Creator_Content/                 instructor pack, unchanged
|_ docs/                                          working docs
|_ out/                                           reports and experiment output (ignored by Git)
|_ PROG3330_TermProject_TeamTricolour_OptionC/
   |_ PROG3330_TermProject_TeamTricolour_OptionC.slnx
   |_ Domain/          Cca.Domain: records, record list + iterator, AVL, metrics, rules, findings, sorters, validators
   |_ Application/     Cca.Application: use-case services, workspace/session, ports, use-case runner, experiment
   |_ Infrastructure/  Cca.Infrastructure: JSON readers, report writer, settings, AppComposer
   |_ Cli/             Cca.Cli: static Main, menus, presenters
   |_ Tests/           Cca.Tests: our test runner, tests, in-memory doubles
```

| Project | Depends on | What's in it |
| --- | --- | --- |
| `Cca.Domain` | Nothing | Everything the rubric marks as ours: the record list and iterator, the AVL index, rules and creators, the findings array, sorters, ranking, metrics and validators. Plain C# |
| `Cca.Application` | Domain | One service per group of use cases, the workspace and session, the ports (interfaces for reading and writing files), the use-case runner and the experiment |
| `Cca.Infrastructure` | Application, Domain | The JSON readers, report writer, path handling, SHA-256, settings loader, and `AppComposer` |
| `Cca.Cli` | All of the above, plus Tests | `Program.Main`, menus, and presenters (which turn results into console tables) |
| `Cca.Tests` | Domain, Application, Infrastructure | Our test runner, the tests, and in-memory stand-ins for file I/O |

```mermaid
flowchart TD
  CLI["Cca.Cli<br/>Main, menus, presenters"] --> APP["Cca.Application<br/>services, ports, workspace"]
  CLI --> INF["Cca.Infrastructure<br/>JSON, files, AppComposer"]
  CLI --> TST["Cca.Tests<br/>runner + tests"]
  TST --> INF
  INF --> APP
  APP --> DOM["Cca.Domain<br/>data structures, rules, sorting"]
  INF --> DOM
  TST --> DOM
```

`Cca.Cli` only references `Cca.Tests` so the menu can actually run the suite (UC11). Nothing else references the tests.

### Layer Rules

- **Domain has no I/O.** No `Console`, no `File`, no `System.Text.Json`, no `DateTime.Now`. Time comes from `evaluationTimeUtc`. This is what lets us test the core without any files.
- **Application services return result objects and never write to the console.** The menu formats them.
- **No business logic in `Main` or the presenters.** Presenters only format.
- **The application layer never indexes into the record list.** Records get read through the iterator (`foreach`) or looked up through the AVL index.
- **A load builds a whole new session and only swaps it in if it worked.** That's how a failed load keeps the previous state without any undo logic.

### How Composition Works

`AppComposer` (a static partial class in Infrastructure) is the composition root. It's the only place that knows the concrete types: it creates the workspace with its two sorters, the rule tree builder with every leaf creator, the JSON reader, path resolver and report writer, and passes them into the services. The CLI asks `AppComposer` for its services and never creates them itself. The extension's new leaf was registered here with one line ([Extension](#10-extension)).

### Settings File

The assignment bans hard-coded filenames, IDs and counts in app logic, but run-all, the tests and the experiment need a bunch of files. So they come from `cca.settings.json` in the repo root (or `--settings <path>`). Pack paths are relative to `packRoot`; output paths are relative to the settings file's folder.

If the file or an entry is missing:

- **In the menu,** the step that needs it asks for the path instead of failing.
- **With a command-line argument** (no menu to ask from), the steps that need it fail with a message, and experiment rows say "missing".

### Application Services

| Service | Does | Use cases | Depends on |
| --- | --- | --- | --- |
| `DatasetService` | Loads, validates and appends records, and builds the session | UC01, UC02, UC08, UC10 | `IDatasetReader`, `IPathResolver`, `IRuleSpecReader`, `RuleTreeBuilder`, validators |
| `AnalysisService` | Works out group metrics, evaluates every root, builds findings | C1, C2, UC08 | `IRecordSource`, rule roots, `FindingsArray` |
| `ComparisonService` | Compares windows by topic/format, topic or format | C3 | `IRecordSource` |
| `ReviewService` | Ranked findings and their supporting records | C4 | `IFindingsView`, `IRecordIndex` |
| `LookupService` | AVL lookup, plus the linear search through the iterator to compare against | UC04, UC12 | `IRecordIndex`, `IRecordSource` |
| `RuleInspector` | Shows a rule tree with each node's outcome | UC05 | `IRule` |
| `ReportService` | Builds and writes the findings report | UC09 | `IReportWriter`, `IPathResolver` |
| `UseCaseRunner` | Runs all use cases in order on a fresh workspace, PASS/FAIL per step | Run all (menu 3) | Workspace and dataset service factories, `ReportService` |
| `ExperimentService` | The lookup and sorting experiment | UC12 | `IExperimentReader`, `IReportWriter`, `IPathResolver`, `FindingSorter` |

`AnalysisService` only refreshes the groups that changed on an append, instead of redoing everything.

### Session State

A session is one loaded dataset: its identity (path, version, SHA-256), config, built rule roots, `RecordStore`, import report and `FindingsArray`. The analysis runs straight after a successful load, so a session is never left unanalyzed. The `Workspace` holds the active session (or none), plus the user's sorter and ranking choice.

```mermaid
stateDiagram-v2
  [*] --> NoDataset
  NoDataset --> Ready : load OK
  NoDataset --> NoDataset : load fails
  Ready --> Ready : load OK, new session replaces old
  Ready --> Ready : load fails, old session kept
  Ready --> Ready : append, sorter or ranking change
  Ready --> NoDataset : reset
```

### Load to Findings (Sequence Diagram)

Loading the sample from the menu, then the analysis that runs right after.

```mermaid
sequenceDiagram
  actor User
  participant CLI as ConsoleApp
  participant DS as DatasetService
  participant RD as IDatasetReader
  participant VAL as Envelope / Configuration validators
  participant RTB as RuleTreeBuilder
  participant RV as RecordValidator
  participant RS as RecordStore
  participant AN as AnalysisService
  participant FA as FindingsArray
  participant WS as Workspace

  User->>CLI: 1, then the dataset path
  CLI->>DS: Load(path)
  DS->>DS: resolve the path (IPathResolver)
  DS->>RD: Read(fullPath)
  RD-->>DS: IDatasetDocument (envelope, SHA-256)
  DS->>VAL: Validate envelope, then configuration
  VAL-->>DS: CheckResult (value or every error)
  DS->>RTB: Build(ruleTrees)
  RTB-->>DS: RuleRoot[] (leaves made by their creators)
  loop each record, in file order
    DS->>RV: Validate(raw record)
    alt valid
      DS->>RS: TryAdd(record)
      Note over RS: AVL index checks for a duplicate ID,<br/>then the record list adds it
    else invalid or duplicate
      DS->>DS: ImportReport.Reject(index, reasons)
    end
  end
  DS->>AN: Analyze(records, configuration, evaluationTimeUtc, findings)
  AN->>AN: GroupAggregator builds a MetricContext per group (via the iterator)
  loop each group × each root
    AN->>AN: RuleRoot.Evaluate(context) gives Match, NoMatch or InsufficientData
  end
  AN->>FA: ReplaceAll(findings for every Match)
  FA->>FA: MergeSorter.Sort with the active ranking
  AN-->>DS: AnalysisResult
  DS->>WS: Activate(new Session)
  DS-->>CLI: LoadResult.Loaded(session)
  CLI-->>User: import summary
  Note over DS,WS: Any failure before Activate returns LoadResult.Failed,<br/>so the previous session stays active
```

### Error Handling

| Kind | Example | What happens |
| --- | --- | --- |
| Bad input | Menu choice `9`, ID `abc` | A message saying what's valid, then ask again |
| Expected data error | File not found, malformed JSON, schema version `99`, empty AND group | The load fails with the reason, and the previous session is kept |
| Rejected record | Duplicate ID, negative views | Listed in the import report, and the load carries on |
| Unexpected exception | A bug | Caught once at the top of the menu loop and printed with the exception type and message, then back to the menu. In run-all it marks that step FAIL |

Expected errors are result values (`LoadResult`, `LookupResult`), not exceptions. Exceptions are for bugs and broken contracts, like `InvalidOperationException` from the iterator or `ArgumentException` from the sorter.

## 3. Domain Model

The types in `Cca.Domain` and how they fit together. Most of the field names follow the provided JSON, so it's easy to map one to the other.

```mermaid
classDiagram
  direction LR
  class ContentRecord {
    +long Id
    +DateTime TimestampUtc
    +string EntityId
    +string Kind
    +ContentMetrics Metrics
    +ContentTags Tags
    +string GroupKey
  }
  class ContentMetrics {
    +long Views
    +long Likes
    +long Comments
    +long Shares
    +double WatchSeconds
    +double DurationSeconds
  }
  class ContentTags {
    +string ContentId
    +string Topic
    +string Format
    +DateTime PeriodStartUtc
    +DateTime PeriodEndUtc
    +Cohort Cohort
  }
  class AnalysisConfiguration {
    +AnalysisWindow Baseline
    +AnalysisWindow Current
    +int RoundingDecimalPlaces
    +RuleRoot[] Roots
    +IReadOnlyDictionary~string, FindingRanking~ RankingModes
  }
  class AnalysisWindow {
    +DateTime StartUtc
    +DateTime EndUtc
    +Contains(DateTime) bool
  }
  class RecordStore {
    +IRecordSource Records
    +IRecordIndex Index
    +TryAdd(ContentRecord) bool
  }
  class MetricContext {
    +string GroupKey
    +Get(string metric) double?
    +long[] SupportingRecordIds
  }
  class RuleRoot {
    +string Id
    +int Severity
    +IRule Tree
  }
  class RuleResult {
    +Outcome Outcome
    +string Explanation
  }
  class Finding {
    +string Id
    +string RuleId
    +string EntityId
    +DateTime TimestampUtc
    +int Severity
    +double PriorityScore
    +long AffectedCount
    +string Explanation
    +long[] SupportingRecordIds
  }
  class FindingsArray {
    -Finding[] items
    -int count
  }
  class ImportReport {
    +int Accepted
    +Rejection[] Rejections
  }
  ContentRecord *-- ContentMetrics
  ContentRecord *-- ContentTags
  AnalysisConfiguration *-- "2" AnalysisWindow
  AnalysisConfiguration *-- "1..*" RuleRoot
  RecordStore o-- "0..*" ContentRecord
  MetricContext ..> ContentRecord : built from one group
  RuleRoot ..> MetricContext : evaluates
  RuleRoot ..> RuleResult : returns
  RuleRoot ..> Finding : one per Match
  FindingsArray o-- "0..*" Finding
  ImportReport ..> RecordStore : describes
```

Rules the model follows that the diagram can't show:

- **Records are immutable.** `ContentRecord`, `ContentMetrics` and `ContentTags` only have getters, and a record is only created after it passes validation. Nothing changes a record once it's in the store, which is what lets the list and the index share the same objects.
- **The group key comes from the tags, never from `entityId`.** It's `tags.topic + "/" + tags.format`.
- **A metric context is read-only.** `MetricContext.Get` returns `null` for an undefined metric (for example a rate with zero views), and a leaf turns that into `InsufficientData` instead of dividing by zero.
- **Rule trees can't change after they're built.** A group copies the list of children it's given, and an empty AND/OR is rejected by its constructor.
- **Findings are immutable too.** A priority update makes a new `Finding` with the new severity and score (`WithRanking`) and puts it in the same slot.
- **Finding IDs are unique.** `ruleId + "|" + groupKey`; the findings array refuses a duplicate.

## 4. Schema Mapping

How the dataset's JSON maps onto our types. Field names are kept the same wherever possible.

| JSON | C# type and member | Notes |
| --- | --- | --- |
| `schemaVersion`, `option`, `evaluationTimeUtc` | `EnvelopeValidator` → `DatasetIdentity` | Exactly `"1.0"` and `"C"`; `evaluationTimeUtc` is the only clock the app uses |
| `configuration.datasetVersion` | `DatasetIdentity.DatasetVersion` | Shown in the report |
| `configuration` windows | `AnalysisConfiguration.Baseline`, `.Current` (`AnalysisWindow`) | `[start, end)`; `Contains(DateTime)` decides a record's window |
| `configuration.roundingDecimalPlaces` | `AnalysisConfiguration.RoundingDecimalPlaces` | Display and finding scores only; thresholds use unrounded values |
| `configuration.ruleTrees[]` | `RuleRoot` (`Id`, `Severity`, `Tree`) | Built by `RuleTreeBuilder` from `RuleRootSpec` |
| A leaf (`type`, `metric`, `operator`, `threshold`) | `LeafRule` subclass, made by its `LeafRuleCreator` | e.g. `LowRetention` → `LowRetentionRule` |
| A group (`type`, `children`) | `AndRule` or `OrRule` | |
| `configuration.rankingModes` | `AnalysisConfiguration.RankingModes` (`FindingRanking`) | Each key string, e.g. `severity DESC`, becomes one comparison |
| `records[].id`, `timestampUtc`, `entityId`, `kind` | `ContentRecord.Id`, `.TimestampUtc`, `.EntityId`, `.Kind` | `Id` is the AVL key |
| `records[].metrics.*` | `ContentMetrics` (`Views`, `Likes`, `Comments`, `Shares`, `WatchSeconds`, `DurationSeconds`) | |
| `records[].tags.*` | `ContentTags` (`ContentId`, `Topic`, `Format`, `PeriodStartUtc`, `PeriodEndUtc`, `Cohort`) | `Topic` + `Format` give the group key |
| A finding in `expected_sample.json` | `Finding` | Same field names; `supportingRecordIds` in increasing order |

JSON is read with `System.Text.Json` in Infrastructure and converted into neutral `RawValue` trees, so the Domain validators never see a JSON library.

## 5. Data Structures

We wrote three data structures ourselves (the record list with its iterator, the AVL index, and the findings array), including their invariants and what they cost. `RecordStore` just wraps the first two. None of them can be swapped for something built-in.

### Record Store

`RecordStore` keeps the record list and the AVL index in step. `TryAdd` rejects an ID that isn't positive, checks the index for a duplicate first, makes sure the list has room, then adds the record to the index and the list. Because the duplicate check and the capacity check happen before either structure changes, a rejected record never leaves the two out of sync.

**Invariant:** both hold the same records, as the same objects. `ValidateConsistency` checks the counts match, the tree is balanced, and every listed record is found in the index (`ReferenceEquals`).

### Record List and Iterator

`RecordList` is a growable array of `ContentRecord` that keeps file order. It starts at 4 slots and doubles when full. It has no public indexer: the only way to read it is `foreach`, which goes through our `RecordIterator`.

`RecordIterator` keeps its own position, so two iterators over the same list don't affect each other. It remembers the list's version when it's made; if a record is added mid-loop, the next `MoveNext` or `Current` throws `InvalidOperationException`. `Current` also throws before the first `MoveNext` and after the end, `Reset` throws `NotSupportedException`, and anything after `Dispose` throws `ObjectDisposedException`.

**Invariants:** records come out in insertion order; a traversal never changes the list, so going through twice gives the same result.

### AVL Index

`AvlIndex` is a self-balancing binary search tree keyed on record ID. Each node stores its record and its height. After an insert, every node on the way back up updates its height and rebalances with one of four rotations: LL (rotate right), RR (rotate left), LR (rotate the left child left, then right) and RL (rotate the right child right, then left). A duplicate ID is refused and the tree doesn't change. `TryFind` reports how many key comparisons it took, which the menu and the experiment show.

**Invariants:** in-order traversal is sorted by ID; each node's left and right heights differ by at most 1; each stored height is correct. `ValidateBalance` checks all three. The height stays within about 1.44 · log₂(n): 8 for the 151-record sample, 24 for the million-record file.

### Findings Array

`FindingsArray` is a growable `Finding[]` (16 slots, doubling) that's always sorted by the active ranking. It's given two sorters: a bulk sorter (merge sort) for rebuilding everything, and an insert sorter (insertion sort) for single changes. Readers only see it through `IFindingsView` (count and enumeration).

| Operation | Sorter used |
| --- | --- |
| `ReplaceAll` (after a load) | Merge sort |
| `Add`, `UpdatePriority` (append, priority change) | Insertion sort, since only one item is out of place |
| `SetRanking`, `SetSorter` | Whichever sorter is selected |
| `RemoveGroup` | None needed: removing keeps the order |

**Invariants:** sorted after every public operation; no duplicate finding IDs; enumerating while the array changes throws `InvalidOperationException`.

### Merge Sort and Insertion Sort

Both inherit from `FindingSorter` (see [Template Method](#template-method)) and compare with `FindingRanking`, which applies the ranking keys in order and ends with `id ORDINAL ASC`, so no two findings ever tie.

- **Merge sort** splits the range in half, sorts each half, and merges them through a buffer. It's stable (on a tie it takes the left item) and always O(n log n), but needs an O(n) buffer.
- **Insertion sort** walks the array, shifting each item left until it's in place. It's stable and in place, O(n²) on shuffled input, but O(n) when the array is already almost sorted, which is exactly the case after one append or one priority change.

### Big O Complexity

| Operation | Time | Space | Measured (UC12) |
| --- | --- | --- | --- |
| Record list add | O(1) amortized, O(n) when it doubles | O(n) | |
| Traverse records (iterator) | O(n) | O(1) | |
| AVL insert | O(log n) | O(n) for the tree | |
| AVL lookup | O(log n) | O(1) | 95 comparisons for 5 queries at 1,000,000 records |
| Linear search (comparison only) | O(n) | O(1) | 3,504,320 comparisons for the same 5 queries |
| Record store add | O(log n) amortized | | |
| Load n records | O(n log n) | O(n) | 1,000,000 records loaded, validated and analysed |
| Group metrics (C1) | O(n) | O(groups) | |
| Rule evaluation (C2) | O(groups × rule nodes) | | |
| Merge sort of k findings | O(k log k) | O(k) | about 120,000 comparisons at 10,000 |
| Insertion sort of k shuffled findings | O(k²) | O(1) | about 25 million comparisons at 10,000 |
| One append or priority change | O(k) | O(1) | 199 and 164 comparisons at 100 findings |
| C4 evidence lookup of m records | O(m log n) | O(m) | |

The experiment results are in the verification report and `out/experiment.md`.

## 6. Patterns

The assignment asks for Iterator, Composite and Template Method, plus one creational pattern of our choice.

### Iterator

`RecordList` hands out a `RecordIterator` (`IEnumerator<ContentRecord>`), so callers walk the records with `foreach` without knowing they're in an array. It's what lets the Application layer read records without ever indexing into the list (a layer rule). Each iterator keeps its own position and detects changes to the list through a version number.

### Composite

Rule trees are a Composite. `IRule` is the component: `Evaluate(MetricContext)` returns a `RuleResult`, and `Children` lists the sub-rules. `LeafRule` is the leaf: it compares one metric with a threshold. `GroupRule` is the composite, with `AndRule` and `OrRule` combining their children's outcomes with three-valued logic:

- **AND:** `NoMatch` if any child is `NoMatch`; `Match` if all are `Match`; otherwise `InsufficientData`.
- **OR:** `Match` if any child is `Match`; `NoMatch` if all are `NoMatch`; otherwise `InsufficientData`.

`AnalysisService` and `RuleInspector` treat a single leaf and a whole nested tree the same way.

### Template Method

`FindingSorter.Sort` is the template method. It validates the arguments, wraps the comparer in a counter, times only the sorting step, then checks the result really is in order. The one step that varies, `SortRange`, is abstract: `MergeSorter` and `InsertionSorter` implement it. Every comparison and move goes through the counter, which is how both algorithms report the same comparisons and moves without repeating that code.

`LeafRule` uses the same idea on a smaller scale: `Evaluate` is fixed, and subclasses can override `NotMetOutcome` (which `MinimumSampleRule` sets to `InsufficientData`) and `Explain`.

### Factory Method (Creational Choice)

Each leaf type has a creator. `LeafRuleCreator.Create(spec)` checks the metric, operator and threshold, then calls the abstract factory method `CreateRule`, which each subclass implements to make its own rule (`LowRetentionRuleCreator` makes a `LowRetentionRule`, and so on). `RuleTreeBuilder` maps type names to creators and builds whole trees from the config, collecting every error with its path.

We picked Factory Method because rules come from data: the config names a leaf type as a string. Adding a leaf type means adding a rule class and its creator, and registering the creator in `AppComposer`; the builder and the evaluator don't change. That's exactly how the extension went in.

### Design Patterns Not In Use

- **Strategy:** the two sorters are also swapped at run time (UC07), which works like Strategy. We designed them as Template Method, since the shared steps (checks, counting, timing) are the point; being swappable comes from both being `FindingSorter`.
- **Singleton:** avoided. `AppComposer` creates new instances, so run-all and the experiment each get a fresh workspace, and tests never share state.
- **Builder:** `RuleTreeBuilder` builds trees from specs, but it isn't the GoF Builder (no step-by-step construction API).
- **Observer, Decorator, Visitor:** nothing in the app needed them. The console reads result objects instead of listening for changes, and the rules are evaluated through the Composite.

## 7. SOLID

### Single Responsibility

Each class has one reason to change. `RecordValidator` only validates records; `DatasetService` only runs the load steps; `ReportService` builds the report, while `MarkdownReportWriter` only writes it to disk; presenters only format results for the console.

### Open/Closed

The extension is the proof. Adding the `MinimumAffectedVolume` leaf took two new files (the rule and its creator) and one line in `AppComposer`. `IRule`, `LeafRule`, `AndRule`, `OrRule`, `RuleTreeBuilder`, `MetricContext` and `AnalysisService` didn't change. A new sorting algorithm would work the same way: a new `FindingSorter` subclass, with no changes to `FindingsArray`.

### Liskov Substitution

Every rule type can stand in for `IRule`, and both sorters for `FindingSorter`. We check this with contract suites run on every implementation: RULE11 runs the `IRule` contract on each leaf type, `AndRule` and `OrRule` (and on the extension's new leaf), and SORT10 runs the `FindingSorter` contract on both sorters. `MinimumSampleRule` changes what a failed comparison means (`InsufficientData` instead of `NoMatch`), which is allowed by the contract, since every outcome is still one of the three values.

### Interface Segregation

Clients depend on small interfaces. `IRecordSource` only offers a count and enumeration; `IRecordIndex` only offers lookup, count, height and validation. `ReviewService` and `ReportService` get findings through `IFindingsView`, which is read-only, so they can't change the array. The ports (`IDatasetReader`, `IPathResolver`, `IReportWriter`, `IRuleSpecReader`, `IExperimentReader`) each do one I/O job.

### Dependency Inversion

The Application layer depends on interfaces it owns (`IDatasetReader`, `IPathResolver`, `IReportWriter`, `IRuleSpecReader`, `IExperimentReader`), and Infrastructure implements them with `System.Text.Json` and the file system. `AppComposer` wires the real ones in; the tests can swap in in-memory stand-ins (`InMemoryFiles`, `RecordingReportWriter`), so a test can load and report without touching the disk (IMP12 loads the whole sample in memory).

## 8. Trade-offs

| Decision | Alternative | Why we chose it |
| --- | --- | --- |
| Our own AVL index for ID lookup and duplicates | `Dictionary<long, ContentRecord>` (O(1)) | Required by the assignment (built-in lookups are banned). O(log n) is still tiny: 95 comparisons for 5 queries in a million records |
| Merge sort for rebuilds, insertion sort for single changes | One algorithm for everything | Merge sort is O(n log n) on any input; insertion sort is O(n) when only one item is out of place, and needs no buffer |
| Rebuild findings from scratch on load; refresh only changed groups on append | Always recompute everything | Reruns can't duplicate findings, and appends stay cheap |
| A failed load returns a result and keeps the old session | Exceptions and rollback | A new session is only activated on success, so no undo logic is needed |
| JSON converted to `RawValue` before validation | Deserialize straight into typed objects | Domain stays free of JSON libraries and is testable without files; rejected records still get exact reasons |
| Records converted one at a time | Load every record into memory first | Keeps the million-record load at about 1 GB of managed memory |
| File paths in `cca.settings.json` | Paths in code | Hard-coded filenames are banned; a marker can point the app at other files |
| Our own test runner | xUnit, NUnit or MSTest | The menu can run the suite (UC11), tests that can't run are reported as skipped, and no packages are needed |
| The extension rule is off by default | Always on | The pack calls it an exercise, not a baseline requirement; with it off, the sample still matches `expected_sample.json` |

## 9. Performance

The scalability experiment (UC12) compares AVL lookup with linear search at 100, 1,000, 10,000 and 1,000,000 records, and merge sort with insertion sort at 100, 1,000 and 10,000 findings. The measured counts match the Big O table above: AVL lookups stay between 30 and 95 comparisons across four orders of magnitude while linear search grows with n, and for each 10 times more findings, insertion sort's comparisons grow about 100 times while merge sort's grow about 14 to 16 times. Full tables are in the verification report.

## 10. Extension

The pack's `fixtures/extension_rule.json` asks for one new leaf type, `MinimumAffectedVolume` (`affectedCount >= 5`). It had to go in through our creation mechanism, and everything that was already there had to keep working the same.

Adding the leaf took two new files and one line: `MinimumAffectedVolumeRule`, `MinimumAffectedVolumeRuleCreator`, and one line in `AppComposer.Rules.cs`. Loading the rule file needed `IRuleSpecReader` and `JsonRuleSpecReader`, plus a `demo.extensionRule` setting; that was a one-time change, so the next new leaf type only needs the first three changes. Nothing in the evaluator, the record list, the AVL index or `UseCaseRunner` changed. The full change log and before/after output are in `engineering.md` (Extension Exercise).
