# Architecture

How the solution is laid out, what goes where, and why. In order: projects and layers, settings, services, session state, the load sequence, error handling, the domain model, our data structures, the four patterns, and the SOLID stuff.

> [!NOTE]
> I wrote this before the repo was made, so the folder and project names below still need adjusting to match it.

```text
PROG3330-CCA/
|_ Cca.slnx
|_ NuGet.Config                  no package sources, so the build works offline
|_ cca.settings.json             demo and experiment file paths (no filenames in code)
|_ src/
|  |_ Cca.Domain/                records, record list + iterator, AVL, metrics, rules, findings, sorters
|  |_ Cca.Application/           use-case services, workspace/session, ports, use-case runner
|  |_ Cca.Infrastructure/        JSON readers, report writer, settings, AppComposer
|  |_ Cca.Cli/                   static Main, menus, presenters
|  |_ Cca.Web/                   web UI (later)
|_ tests/
|  |_ Cca.Tests/                 our test runner, tests, in-memory doubles
|_ data/
|  |_ Option_C_Creator_Content/  instructor pack, unchanged
|_ docs/                         these docs
|_ out/                          reports and experiment output (ignored by Git)
```

| Project | Depends on | What's in it |
| --- | --- | --- |
| `Cca.Domain` | Nothing | Everything the rubric marks as ours: the record list and iterator, the AVL index, rules and creators, the findings array, sorters, ranking, metrics and validators. Plain C# |
| `Cca.Application` | Domain | One service per group of use cases, the workspace and session, the ports (interfaces for reading and writing files), and the use-case runner |
| `Cca.Infrastructure` | Application, Domain | The JSON readers, report writer, path handling, SHA-256, settings loader, and `AppComposer` |
| `Cca.Cli` | All of the above, plus Tests | `Program.Main`, menus, and presenters (which turn results into console tables) |
| `Cca.Tests` | Domain, Application, Infrastructure | Our test runner, the tests, and in-memory stand-ins for file I/O |
| `Cca.Web` (later) | Application, Infrastructure | A web UI over the same services. We haven't picked what to build it with yet |

```mermaid
flowchart TD
  CLI["Cca.Cli<br/>Main, menus, presenters"] --> APP["Cca.Application<br/>services, ports, workspace"]
  CLI --> INF["Cca.Infrastructure<br/>JSON, files, AppComposer"]
  CLI --> TST["Cca.Tests<br/>runner + tests"]
  WEB["Cca.Web<br/>later"] -.-> APP
  WEB -.-> INF
  TST --> INF
  INF --> APP
  APP --> DOM["Cca.Domain<br/>data structures, rules, sorting"]
  INF --> DOM
  TST --> DOM
  classDef core fill:#dbeafe,stroke:#1e40af,color:#111827
  classDef later fill:#ffffff,stroke:#6b7280,stroke-dasharray:4 3,color:#111827
  class DOM core
  class WEB later
```

`Cca.Cli` only references `Cca.Tests` so the menu can actually run the suite (UC11). Nothing else references the tests.

## Layer Rules

- **Domain has no I/O.** No `Console`, no `File`, no `System.Text.Json`, no `DateTime.Now`. Time comes from `evaluationTimeUtc`. This is what lets us test the core without any files.
- **Application services return result objects and never write to the console.** The menu formats them, and the web UI will format the same objects its own way.
- **No business logic in `Main` or the presenters.** Presenters only format. If a presenter is doing maths on metrics, that code is in the wrong place.
- **The application layer never indexes into the record list.** Records get read through the iterator (`foreach`) or looked up through the AVL index.
- **A load builds a whole new session and only swaps it in if it worked.** That's how a failed load keeps the previous state without any undo logic.

## How Composition Works

`AppComposer` lives in Infrastructure so the CLI and the later web app share the same wiring. It's the only place that knows the concrete types, and it's where the extension gets registered ([Extension exercise](engineering.md#extension-exercise)).

It's going to be a bit annoying, but it should basically just create all of the rule creators we need and wire everything else together.

## Settings File

The assignment bans hard-coded filenames, IDs and counts in app logic, but run-all, the tests and the experiment need a bunch of files. So they come from `cca.settings.json` in the repo root (or `--settings <path>`). Paths are relative to `packRoot`, except the output paths, which are relative to the working directory.

If the file or an entry is missing:

- **In the menu,** the step that needs it asks for the path instead of failing.
- **With a command-line argument** (no menu to ask from), tests that need the file get skipped and experiment rows say "missing", same as UC11 and UC12 describe.

## Application Services

| Service | Does | Use cases | Depends on |
| --- | --- | --- | --- |
| `DatasetService` | Loads, validates and appends records, and builds the session | UC01, UC02, UC08, UC10 | `IDatasetReader`, `IRuleSpecReader`, validators |
| `AnalysisService` | Works out group metrics, evaluates every root, builds findings | C1, C2, UC08 | `IRecordSource`, rule roots, `FindingsArray` |
| `ComparisonService` | Compares windows by topic/format, topic or format | C3 | `IRecordSource` |
| `ReviewService` | Ranked findings and their supporting records | C4 | `IFindingsView`, `IRecordIndex` |
| `LookupService` | AVL lookup, plus the linear search through the iterator to compare against | UC04, UC12 | `IRecordIndex`, `IRecordSource` |
| `RuleInspector` | Prints a rule tree with each node's outcome | UC05 | `IRule` |
| `ReportService` | Builds and writes the findings report | UC09 | `IFindingsView`, `IReportWriter` |
| `UseCaseRunner` | Runs one use case, or all of them in order on a fresh workspace | UC06, run all | The list of use-case demos |
| `ExperimentService` | The lookup and sorting experiment | UC12 | `IFixtureReader`, `IDatasetReader`, `FindingSorter` |

`AnalysisService` only refreshes the groups that changed on an append, instead of redoing everything.

## Session State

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

## Load to Findings

The design report asks for a sequence diagram, going through loading the sample from the menu and then the analysis that runs right after. I haven't done it yet.

<!-- TODO: Create sequence diagram for this -->

## Error Handling

| Kind | Example | What happens |
| --- | --- | --- |
| Bad input | Menu choice `9`, ID `abc` | A message saying what's valid, then ask again |
| Expected data error | File not found, malformed JSON, schema version `99`, empty AND group | The load fails with the reason, and the previous session is kept |
| Rejected record | Duplicate ID, negative views | Listed in the import report, and the load carries on |
| Unexpected exception | A bug | Caught once at the top of the menu loop and printed with the exception type and message, then back to the menu. In run-all it marks that step FAIL |

Expected errors are result values (`LoadResult`, `LookupResult`), not exceptions. Exceptions are for bugs and broken contracts, like `InvalidOperationException` from the iterator or `ArgumentException` from the sorter.

## Domain Model

The types in `Cca.Domain` and how they fit together. Most of the field names follow the provided JSON, so it should be easy to map one to the other.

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

There's a bunch of stuff this graph can't show, like `ContentRecord` needing to be immutable. I'll try to go through and try to write those out later.

<!-- TODO: Write out domain model stuff that can't be shown in this graph and what rules the models need to adhere to. -->

## Data Structures

We have to write three data structures ourselves (the record list with its iterator, the AVL index, and the findings array), including their invariants and what they cost. `RecordStore` just wraps the first two. None of them can be swapped for something built-in ([Banned in assessed code](requirements.md#banned-in-assessed-code)).

### Record Store

<!-- TODO: Finish this section -->

### Record List and Iterator

<!-- TODO: Finish this section -->

### AVL Index

<!-- TODO: Finish this section -->

### Findings Array

<!-- TODO: Finish this section -->

### Merge Sort and Insertion Sort

<!-- TODO: Finish this section -->

### Big O Complexity

<!-- TODO: Finish this section -->

## Patterns

<!-- TODO: Finish this section -->

### Iterator

<!-- TODO: Finish this section -->

### Composite

<!-- TODO: Finish this section -->

### Template Method

<!-- TODO: Finish this section -->

### Factory Method (Creational Choice)

<!-- TODO: Finish this section -->

### Design Patterns Not In Use

<!-- TODO: Finish this section -->

## SOLID

<!-- TODO: Finish this section -->

### Single Responsibility

<!-- TODO: Finish this section -->

### Open/Closed

<!-- TODO: Finish this section -->

### Liskov Substitution

<!-- TODO: Finish this section -->

### Interface Segregation

<!-- TODO: Finish this section -->

### Dependency Inversion

<!-- TODO: Finish this section -->
