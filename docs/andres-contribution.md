# Contribution Record: Andres Borges

## Summary

**Course:** PROG3330 Software Design Principles and Patterns, Term Project (Option C, Team Tricolour)

**Workstreams:** 1, Import and Validation; then the whole CLI, including the scalability experiment (UC12).

**Final state:** Everything merged to `main`: Import and Validation through PRs #2, #5, #6, #7 and #8, and the CLI through PR #10 (`cli_feature`, 12 commits).

**Totals:** 39 of the repository's 57 commits; 45 C# files created (about 8,860 lines).

## Files Added and Changed

```text
prog3330-TermProject/
├─ .gitignore                         NEW   bin/obj, .vs, out/, and the 380 MB file excluded
├─ cca.settings.json                  NEW   every demo, experiment and output path (no hard-coded file names)
├─ data/
│  ├─ README.md                       NEW   why the 1M-record file isn't in Git, and how to get and verify it
│  └─ Option_C_Creator_Content/       ADDED the instructor's pack, unchanged (minus the 1M file)
│
└─ PROG3330_TermProject_TeamTricolour_OptionC/
   ├─ PROG3330_TermProject_TeamTricolour_OptionC.slnx   NEW   the solution (Cli project added later)
   ├─ .vs/                                           REMOVED from Git (per-machine cache)
   │
   ├─ Domain/
   │  ├─ Cca.Domain.csproj            NEW
   │  ├─ Import/                      -- validation core: plain C#, no I/O --
   │  │  ├─ RawValue.cs               NEW   neutral JSON tree (exact number text, duplicates kept)
   │  │  ├─ UtcTimestamp.cs           NEW   the one strict UTC "...Z" parser
   │  │  ├─ RejectionReasons.cs       NEW   exact reason strings from the instructor's files
   │  │  ├─ ImportReport.cs           NEW   ImportReport + Rejection (index, ID, reasons)
   │  │  ├─ CheckResult.cs            NEW   "value or every error" result
   │  │  ├─ EnvelopeValidator.cs      NEW   schemaVersion, option, evaluation time, keys
   │  │  ├─ ConfigurationValidator.cs NEW   16 keys, windows, rounding, rule-tree and ranking shapes
   │  │  └─ RecordValidator.cs        NEW   stages 1-4, same order and reasons as record_errors
   │  │
   │  ├─ Analysis/MetricContext.cs    FIXED 4 compile errors
   │  ├─ Analysis/MetricNames.cs      FIXED duplicate Shares constant
   │  └─ Findings/
   │     ├─ IFindingsView.cs          FILLED IN  was committed empty, so main didn't build
   │     └─ FindingRanking.cs         FIXED Split(""), priorityScore, affectedCount, timestampUtc typo
   │
   ├─ Application/
   │  ├─ Cca.Application.csproj       NEW
   │  ├─ Import/                      -- ports and session state --
   │  │  ├─ IDatasetDocument.cs       NEW   parsed file; records walked one at a time
   │  │  ├─ IDatasetReader.cs         NEW   port + DatasetReadResult
   │  │  ├─ IPathResolver.cs          NEW   port + ResolvedPath
   │  │  ├─ DatasetIdentity.cs        NEW   path, versions, evaluation time, SHA-256
   │  │  ├─ Session.cs                NEW   one loaded dataset and everything built from it
   │  │  ├─ Workspace.cs              NEW   active session + sorter/ranking choice
   │  │  ├─ LoadResult.cs             NEW   ImportFailure enum + load result
   │  │  └─ AppendResult.cs           NEW   append result + changed groups
   │  │
   │  ├─ Reports/
   │  │  ├─ ReportDocument.cs         NEW   format-neutral report (sections, paragraphs, lists, tables)
   │  │  ├─ IReportWriter.cs          NEW   port + ReportWriteResult
   │  │  └─ ReportService.cs          NEW   builds the UC09 findings report (dataset, import, config, formulas, outcomes, findings)
   │  │
   │  ├─ Services/
   │  │  └─ DatasetService.cs         NEW   Load, Append, Reset, Reload
   │  │
   │  ├─ Settings/
   │  │  └─ AppSettings.cs            NEW   AppSettings + ExperimentSettings (sizes, file patterns, run counts)
   │  │
   │  ├─ Runner/
   │  │  └─ UseCaseRunner.cs          NEW   runs the 13 use-case steps on a fresh workspace, PASS/FAIL per step
   │  │
   │  └─ Experiment/
   │     ├─ IExperimentReader.cs      NEW   port + LookupQuerySet, FindingUpdates
   │     └─ ExperimentService.cs      NEW   UC12: AVL vs linear, merge vs insertion, single updates, 1M-record test
   │
   ├─ Infrastructure/
   │  ├─ Cca.Infrastructure.csproj    NEW
   │  ├─ Import/
   │  │  ├─ JsonDatasetReader.cs      NEW   System.Text.Json, SHA-256, malformed -> clear error
   │  │  ├─ JsonRawConverter.cs       NEW   JsonElement -> RawValue
   │  │  └─ PathResolver.cs           NEW   trims quotes and spaces, GetFullPath, file vs folder
   │  │
   │  ├─ Reports/
   │  │  └─ MarkdownReportWriter.cs   NEW   Markdown through a temp file, never half-written
   │  │
   │  ├─ Settings/
   │  │  └─ SettingsLoader.cs         NEW   finds cca.settings.json (or --settings), resolves pack and output paths
   │  │
   │  ├─ Experiment/
   │  │  └─ JsonExperimentReader.cs   NEW   reads lookup queries, finding arrays, expected orders, updates
   │  │
   │  └─ Composition/
   │     ├─ AppComposer.Import.cs     NEW   composition root: import, reports, use-case runner
   │     └─ AppComposer.Experiment.cs NEW   composition root: experiment
   │
   ├─ Cli/                            -- the whole console application --
   │  ├─ Cca.Cli.csproj               NEW
   │  ├─ Program.cs                   NEW   explicit static Main, reads --settings, returns the exit code
   │  ├─ ConsoleApp.cs                NEW   header, menu 1-7/0, all use cases, input loops, command-line commands
   │  │
   │  └─ Presenters/
   │     ├─ ImportPresenter.cs        NEW   load and append results, rejections
   │     ├─ DataPresenter.cs          NEW   import report, traversal, lookup, rule inspection
   │     ├─ DomainPresenter.cs        NEW   C1-C4 metrics, outcomes, comparisons, ranked and sorted findings
   │     └─ DocumentPresenter.cs      NEW   prints any ReportDocument as aligned console tables
   │
   └─ Tests/
      ├─ Cca.Tests.csproj             NEW
      ├─ Program.cs                   NEW   runs the suite, prints totals, exit code 0/1 (later: AllTests() for the menu)
      │
      ├─ Runner/
      │  ├─ TestRunner.cs             NEW   TestCase, SkipException, runner and summary
      │  └─ Check.cs                  NEW   assertions
      │
      ├─ Support/
      │  ├─ TestData.cs               NEW   finds the pack (skips if missing), JSON helpers
      │  ├─ InMemoryFiles.cs          NEW   test double for IDatasetReader + IPathResolver
      │  └─ RecordingReportWriter.cs  NEW   test double for IReportWriter
      │
      └─ Import/
         └─ ImportTests.cs            NEW   IMP01-IMP12, INT02
```

## Pull Requests and Branches

| PR / Branch | What it merged |
|---|---|
| #2 | Solution, projects, `.gitignore`, data pack, building blocks (`RawValue`, `UtcTimestamp`, `RejectionReasons`, `ImportReport`) |
| #5 | `IFindingsView`, `CheckResult`, `EnvelopeValidator`, `ConfigurationValidator`, `RecordValidator`, `FindingRanking` fixes |
| #6 | Ports, result types, `Session`, `Workspace`, `DatasetService`, `JsonDatasetReader`, `JsonRawConverter`, `PathResolver` |
| #7 | `ReportDocument`, `IReportWriter`, `MarkdownReportWriter`, `AppComposer.Import` |
| #8 | Test runner, test doubles, import tests |
| #10 (`cli_feature`) | The CLI: settings, menu, every use case, `ReportService`, `UseCaseRunner`, command-line arguments, `ExperimentService` |

### CLI Commits (PR #10)

| Date | Commit |
|---|---|
| 2026-12-08 | Added CLI, menu, header, load, tests, reset and reload |
| 2026-12-09 | Added `cca.settings.json` and settings loader |
| 2026-12-09 | Added CLI: run one use case (UC02-UC05) |
| 2026-12-09 | Added to CLI: domain use cases C1-C4 |
| 2026-12-09 | Added sorting and ranking (UC07, menu 5) and append (UC08) |
| 2026-12-09 | Added `ReportService` and UC09 export |
| 2026-12-09 | Minor updates to the use case menu (UC01, UC06, UC11 added) |
| 2026-12-09 | Typo fixes |
| 2026-12-09 | UC06 gap fix (PASS/FAIL per C step, a failure doesn't stop the rest) |
| 2026-12-09 | Added `UseCaseRunner` and run all use cases (menu 3) |
| 2026-12-09 | Added command-line arguments: `test`, `run-all`, `experiment`, `--settings` |
| 2026-12-10 | Added the scalability experiment (UC12, menu 6, `experiment`) with the million-record test |

## Use Cases Owned

| Use Case | Where it lives |
|---|---|
| UC01 — Set and load a dataset | `PathResolver`, `JsonDatasetReader`, `DatasetService.Load`, menu 1 |
| UC02 — Validate records | `EnvelopeValidator`, `ConfigurationValidator`, `RecordValidator`, `ImportReport`, `DataPresenter` |
| UC03 — Traverse records (CLI) | `ConsoleApp`, `DataPresenter` (over Jess's `RecordIterator`) |
| UC04 — Find a record by ID (CLI) | `ConsoleApp`, `DataPresenter` (over Jess's `AvlIndex` and `LookupService`) |
| UC05 — Show and evaluate a rule (CLI) | `ConsoleApp`, `DataPresenter` (over Aden's `RuleInspector`) |
| UC06 — Run C1-C4 in order | `ConsoleApp.RunDomainUseCases` |
| C1-C4 (CLI) | `ConsoleApp`, `DomainPresenter` (over Aden's analysis, comparison and review services) |
| UC07 — Sort findings (CLI) | `ConsoleApp.ChooseSortingAndRanking`, menu 5 (over Aden's sorters) |
| UC08 — Append a record | `DatasetService.Append`, `ImportPresenter` |
| UC09 — Export a findings report | `ReportService`, `ReportDocument`, `IReportWriter`, `MarkdownReportWriter` |
| UC10 — Reset or reload | `DatasetService.Reset`, `DatasetService.Reload`, menu 7 |
| UC11 — Run all tests | `TestRunner`, `Check`, menu 4, `test` |
| UC12 — Scalability experiment | `ExperimentService`, `JsonExperimentReader`, `DocumentPresenter`, menu 6, `experiment` |
| Run all use cases | `UseCaseRunner`, menu 3, `run-all` |

## Console Menu and Commands

| Item | Does |
|---|---|
| Header | Dataset path, record/group/finding counts, sorter and ranking, above every menu |
| 1 | Set or load a dataset (relative or absolute, spaces and quotes are fine) |
| 2 | Run one use case by ID (UC01-UC12, C1-C4); a bare number maps to UCnn |
| 3 | Run all 13 use-case steps on a fresh workspace, with PASS/FAIL and totals |
| 4 | Run all tests |
| 5 | Choose merge or insertion sort and the ranking mode |
| 6 | Run the scalability experiment |
| 7 | Reset, or reload the current dataset |
| 0 | Exit (end of input also exits cleanly) |
| `test` / `run-all` / `experiment` | Skip the menu; exit code 0 on success, 1 on failure |
| `--settings <path>` | Use a different settings file |

## Tests

### Import and Validation Tests

| ID | Checks |
|---|---|
| IMP01 | `mixed_invalid.json` matches `expected_import_results.json` (accepted IDs, every rejection index and reason) |
| IMP02 | `malformed.json` fails and the sample session stays active |
| IMP03 | `invalid_envelope.json` fails and the sample session stays active |
| IMP04 | `invalid_configuration.json` fails and the sample session stays active |
| IMP05 | `empty.json` loads with 0 accepted, 0 rejected and an empty analysis |
| IMP06 | A path with spaces loads by absolute and relative path |
| IMP07 | A quoted path with trailing spaces finds the same file |
| IMP08 | `append_valid.json` adds one record to one new group; list and index stay consistent |
| IMP09 | `append_duplicate.json` is rejected as duplicate id and nothing changes |
| IMP10 | Every record rejection reason, on records built in code |
| IMP11 | Bad configurations abort the load (unknown type, metric, operator, bad thresholds, duplicate root ID, severity, empty AND, overlapping windows, rounding, missing key, ranking without id last) |
| IMP12 | The sample loads through in-memory files, with no disk access |

### Integration Tests

| ID | Checks |
|---|---|
| INT02 | A report is written to a path with spaces, through a temp file, with pipe characters escaped in finding IDs |

**Result:** 13 passed, 0 failed, 0 skipped.

Whole suite from the menu (all workstreams, at the time of this contribution record):

**43 passed, 0 failed, 0 skipped.**

## Verified Results

### Import and Validation

- `sample_verified.json`: 151 accepted, 0 rejected.
- `mixed_invalid.json`: matches `expected_import_results.json` exactly (3 accepted, 8 rejections with the same indexes and reasons).
- Malformed file, bad envelope, bad configuration: load aborted, previous session kept (the same object).
- Record validation cross-checked against the instructor's `record_errors` (`build_datasets.py`) on 453 generated invalid records: 0 differences.

### CLI

Scripted runs checked against `expected_sample.json`.

- Menu script: 46/46 checks. Iterator order (66, 75, 124, 9, 149 ... 15), AVL lookups (4, 8 and 7 comparisons; height 8), rule inspection, every C1-C4 value, severity and impact orders, appends, report export, reset/reload, UC06, menu 3, and the empty dataset.
- Command-line script: 11/11 exit codes, including experiment with and without the million-record file.
- Menu 3: 13/13 steps PASS, and the menu's dataset is left untouched.
- UC09 report: SHA-256 matches the pack's `manifest.json`.

### Scalability Experiment

Debug build, `out/experiment.md`.

| Result | Value |
|---|---|
| Lookups as expected | 70/70 queries across 14 rows (100, 1,000, 10,000 x increasing/shuffled, plus 1,000,000) |
| AVL vs linear at 1,000,000 records | 95 vs 3,504,320 comparisons for 5 queries; AVL height 24 |
| Sorted orders matching `expected_order_*.json` | 12/12 (3 sizes x 2 ranking modes x merge and insertion) |
| Merge vs insertion at 10,000 findings | About 120,000 vs 25 million comparisons |
| Single updates (`updates.json`) | 2/2 correct first finding |
| Million-record load | 14.1 s; about 971 MB managed memory; 1,458 MB peak working set |

## Design Decisions

- **Domain has no JSON library.** The reader converts JSON into `RawValue`, and the validators only work on that, so validation is plain C# and testable without files.

- **Rules are checked where they belong.** `ConfigurationValidator` checks shape and types; rule meanings stay in `RuleTreeBuilder` and ranking keys in `FindingRanking.FromKeys`, so nothing is checked twice.

- **A failed load can't change state.** `DatasetService.Load` builds a new `Session` and only activates it on the last line, so rollback needs no undo logic.

- **Duplicates go through the AVL index.** Stage 5 is `RecordStore.TryAdd`, which checks the index before adding.

- **Records are converted one at a time.** This keeps the one-million-record file from needing every record as a `RawValue` in memory at once.

- **I/O sits behind interfaces.** `IDatasetReader`, `IPathResolver`, `IReportWriter` and `IExperimentReader` are wired in `AppComposer` and replaced by in-memory doubles in tests (Dependency Inversion).

- **No hard-coded file names.** Every demo, experiment and output path comes from `cca.settings.json`, and `--settings` can point to another file.

- **The CLI only talks and prints.** `ConsoleApp` reads input and calls services; presenters turn results into text. Run-all and the experiment live in Application, so the menu and the command-line commands share them.

- **Run-all and the experiment never touch the menu's session.** They get fresh workspaces through factories from `AppComposer`.

- **Checks don't hard-code answers.** Run-all checks the app against itself (AVL vs linear, merge vs insertion, reload vs reload); the experiment checks against the pack's expected files.

- **Failures are honest.** Unexpected exceptions show as errors or FAIL rows, never as a success; a missing experiment file is shown in its row, and the 1M file (not in the repo) is skipped with a note.
