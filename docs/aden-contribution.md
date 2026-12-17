# Contribution Record: Aden Hirdes

## Summary

**Disclaimer:** Based on how Andres structured his Contribution Record, I left off the Design Decisions section because most things were specified in the provided assignment documentation.

**Course:** PROG3330 Software Design Principles and Patterns, Term Project (Option C, Team Tricolour)

**Workstreams:** 2, Domain Calculations and Rules; the sorting half of 4 (findings, sorters, ranking); the extension exercise; and the working docs.

**Final state:** Everything merged to `main`: the docs and shared stubs straight to `main`, workstream 2 and sorting through PRs #3 and #4 (`ws2`), the tests through PR #9 (`ws2-and-sorting-tests`), the sorter rework straight to `main`, and the extension through PR #11 (`extension-testing`). I merged #3, #4, #9 and #11.

**Totals:** 17 of the repository's 61 commits (12 commits, 5 merges); 60 C# files created (about 3,820 lines); 6 docs written (about 1,490 lines).

## Files Added and Changed

```text
prog3330-TermProject/
├─ cca.settings.json                         CHANGED  demo.extensionRule, null so the extension is off by default
├─ docs/                                     -- the working docs --
│  ├─ README.md                              NEW
│  ├─ requirements.md                        NEW
│  ├─ data-and-rules.md                       NEW
│  ├─ architecture.md                        NEW
│  ├─ engineering.md                         NEW
│  └─ plan.md                                NEW
│
└─ PROG3330_TermProject_TeamTricolour_OptionC/
   ├─ Domain/
   │  ├─ Analysis/                           -- metrics (C1) --
   │  │  ├─ GroupAggregator.cs               NEW  one pass into baseline/current totals per group; by topic/format, topic or format; can rebuild only changed groups
   │  │  ├─ MetricContext.cs                 NEW  one group's metrics by name: rates, changes, priority score, affected views, evidence IDs
   │  │  ├─ MetricNames.cs                   NEW  the 18 metric names a rule can use, and the known-name check
   │  │  ├─ Ratio.cs                         NEW  numerator and denominator together; a zero denominator is undefined
   │  │  └─ WindowTotals.cs                  NEW  one window's rows, views, likes, comments, shares, watch seconds, exposure
   │  │
   │  ├─ Configuration/
   │  │  ├─ AnalysisConfiguration.cs         NEW  windows, rounding, rule roots and ranking modes, after validation
   │  │  └─ AnalysisWindow.cs                NEW  a [start, end) UTC window
   │  │
   │  ├─ DataModels/                         -- Jess's records; folder renamed from "Data Models" --
   │  │  ├─ ContentMetrics.cs                MOVED
   │  │  ├─ ContentRecord.cs                 MOVED
   │  │  └─ ContentTags.cs                   MOVED
   │  │
   │  ├─ Findings/                           -- findings and sorting (C4, UC07) --
   │  │  ├─ Finding.cs                       NEW  "rule|group" ID, severity, priority, affected views, explanation, evidence IDs
   │  │  ├─ FindingRanking.cs                NEW  a ranking mode as a comparer; must end with timestampUtc, then id ORDINAL ASC
   │  │  ├─ FindingSorter.cs                 NEW  Template Method base: checks arguments, times and counts the sort, checks the order
   │  │  ├─ FindingsArray.cs                 NEW  rebuilds with merge sort, adds and priority updates with insertion sort, catches changes mid-loop
   │  │  ├─ IFindingsView.cs                 NEW  read-only view of the findings (count and enumeration) for the services
   │  │  ├─ InsertionSorter.cs               NEW  insertion sort, every comparison and move counted
   │  │  ├─ MergeSorter.cs                   NEW  top-down merge sort with one buffer, every comparison and move counted
   │  │  └─ SortResult.cs                    NEW  one sort's algorithm, count, comparisons, moves and time
   │  │
   │  └─ Rules/                              -- the rule Composite (C2, UC05) --
   │     ├─ IRule.cs                         NEW  the component: Evaluate, Describe, Children
   │     ├─ Outcome.cs                       NEW  Match, NoMatch, InsufficientData
   │     ├─ RuleResult.cs                    NEW  outcome, explanation and the children's results
   │     ├─ RuleRoot.cs                      NEW  rule ID, severity 1-3 and the tree
   │     ├─ ComparisonOperator.cs            NEW  <, <=, >, >=: parsing, symbols and comparing
   │     ├─ LeafRule.cs                      NEW  shared leaf logic: look up the metric, compare; undefined -> InsufficientData
   │     ├─ GroupRule.cs                     NEW  shared group logic: evaluates every child; needs one or more; copies the list
   │     ├─ AndRule.cs                       NEW  any NoMatch -> NoMatch, all Match -> Match, otherwise InsufficientData
   │     ├─ OrRule.cs                        NEW  any Match -> Match, all NoMatch -> NoMatch, otherwise InsufficientData
   │     ├─ MinimumSampleRule.cs             NEW  leaf; falling short is InsufficientData, not NoMatch
   │     ├─ ViewGrowthRule.cs                NEW  leaf; explained as a percent change
   │     ├─ EngagementDeclineRule.cs         NEW  leaf; explained as a percent change
   │     ├─ LowEngagementRule.cs             NEW  leaf; value against threshold
   │     ├─ LowRetentionRule.cs              NEW  leaf; value against threshold
   │     ├─ RetentionDeclineRule.cs          NEW  leaf; explained in percentage points
   │     ├─ MinimumAffectedVolumeRule.cs     NEW  the extension leaf (affectedCount >= 5)
   │     │
   │     └─ Creation/                        -- one creator per leaf type (Factory Method) --
   │        ├─ RuleSpecs.cs                  NEW  root, group and leaf specs: the trees as read, before building
   │        ├─ LeafRuleCreator.cs            NEW  base: checks metric, operator and a finite threshold, then CreateRule
   │        ├─ MinimumSampleRuleCreator.cs   NEW  also needs a whole-number threshold, 0 or more
   │        ├─ ViewGrowthRuleCreator.cs      NEW  creates ViewGrowthRule
   │        ├─ EngagementDeclineRuleCreator.cs NEW  creates EngagementDeclineRule
   │        ├─ LowEngagementRuleCreator.cs   NEW  creates LowEngagementRule
   │        ├─ LowRetentionRuleCreator.cs    NEW  creates LowRetentionRule
   │        ├─ RetentionDeclineRuleCreator.cs NEW  creates RetentionDeclineRule
   │        ├─ MinimumAffectedVolumeRuleCreator.cs NEW  also needs a whole-number threshold, 0 or more
   │        ├─ RuleTreeBuilder.cs            NEW  specs -> trees through the creators; every error with its path
   │        ├─ RuleTreeBuildResult.cs        NEW  the roots, or every error
   │        └─ InvalidRuleSpecException.cs   NEW  thrown by a creator, turned into a path error by the builder
   │
   ├─ Application/
   │  ├─ Import/
   │  │  ├─ IRuleSpecReader.cs                NEW      port + RuleSpecReadResult for the extension rule file
   │  │  └─ Workspace.cs                     CHANGED  takes the bulk and insert sorters instead of new MergeSorter()
   │  │
   │  ├─ Services/
   │  │  ├─ AnalysisService.cs               NEW      C1 metrics; C2 every root on every group, a finding per match; Refresh after an append
   │  │  ├─ AnalysisModel.cs                 NEW      AnalysisResult + RootOutcome, InsufficientData count, empty message
   │  │  ├─ ComparisonService.cs             NEW      C3 at topic/format, topic or format level; warns when the windows differ
   │  │  ├─ ComparisonModels.cs              NEW      ComparisonLevel, ComparisonRow (numerators and denominators), ComparisonResult
   │  │  ├─ ReviewService.cs                 NEW      C4 ranked findings; pick by number or ID, evidence through the AVL index
   │  │  ├─ ReviewModel.cs                   NEW      RankedFindings, ReviewResult
   │  │  ├─ RuleInspector.cs                 NEW      UC05 one rule's tree on one group, node by node; valid choices on a bad pick
   │  │  ├─ InspectionModels.cs             NEW      InspectedNode, InspectionResult
   │  │  └─ DatasetService.cs                CHANGED  uses the workspace's sorters; adds the extension rule as the last root on load and reload
   │  │
   │  └─ Settings/
   │     └─ AppSettings.cs                   CHANGED  ExtensionRuleFile
   │
   ├─ Infrastructure/
   │  ├─ Import/
   │  │  └─ JsonRuleSpecReader.cs             NEW      reads extension_rule.json; only checks its shape; severity 1
   │  │
   │  ├─ Settings/
   │  │  └─ SettingsLoader.cs                CHANGED  reads demo.extensionRule
   │  │
   │  └─ Composition/
   │     ├─ AppComposer.Rules.cs             NEW      composition root: the tree builder with every creator
   │     ├─ AppComposer.Sorting.cs           NEW      composition root: the workspace with merge sort and insertion sort
   │     └─ AppComposer.Import.cs            CHANGED  passes the rule reader and extension file to DatasetService and run-all
   │
   ├─ Cli/
   │  └─ ConsoleApp.cs                       CHANGED  passes the setting through; the header shows "Extra rule file: ..."
   │
   └─ Tests/
      ├─ Program.cs                         CHANGED  adds the rule, sort, domain and extension suites
      ├─ Runner/
      │  └─ Check.cs                         CHANGED  Near, Null, Throws and Sorted
      ├─ Support/
      │  └─ DomainData.cs                    NEW      loads pack files into sessions; reads expected_sample.json and the sorting files
      ├─ Rules/
      │  └─ RuleTests.cs                     NEW      RULE01-RULE12
      ├─ Findings/
      │  └─ SortTests.cs                     NEW      SORT01-SORT10
      ├─ Domain/
      │  └─ DomainTests.cs                   NEW      DOM01-DOM08
      ├─ Extension/
      │  └─ ExtensionTests.cs                NEW      EXT01-EXT04, and RULE11 for the new leaf
      └─ Import/
         └─ ImportTests.cs                   CHANGED  workspaces from AppComposer.CreateWorkspace()
```

Andres fixed compile errors in `MetricContext` and `MetricNames`, filled in `IFindingsView`, and fixed `FindingRanking` (see his record).

## Pull Requests and Branches

| PR / Branch | What it merged |
|---|---|
| `main` (direct) | The six docs, workstream owners, and the shared stubs (`MetricContext`, `MetricNames`, `Ratio`, `WindowTotals`, `IRule`, `Outcome`, `RuleResult`, `RuleRoot`) |
| #3 (`ws2`) | `ComparisonOperator`, the leaf and group rules, every creator, `RuleTreeBuilder`, `GroupAggregator`, `AnalysisWindow`, `AppComposer.Rules`, the `DataModels` rename |
| #4 (`ws2`) | `Finding`, `FindingsArray`, `FindingRanking`, `FindingSorter`, `MergeSorter`, `InsertionSorter`, `AnalysisConfiguration`, the analysis, comparison and review services, `RuleInspector` |
| #9 (`ws2-and-sorting-tests`) | Rule, sort and domain tests, `DomainData`, the new checks, the rest of `MetricContext`, `ComparisonService`, the merge sort fix |
| `main` (direct) | The sorter rework: Template Method, `SortResult`, `AppComposer.Sorting` |
| #11 (`extension-testing`) | The extension exercise and its tests |

### Commits

| Date | Commit |
|---|---|
| 2026-11-22 | Uploaded the working docs (README, requirements, data and rules, architecture, engineering, plan) |
| 2026-11-22 | Assigned owners to the workstreams in the plan |
| 2026-11-23 | Initial stub files that everyone builds against |
| 2026-11-23 | Updated `MetricContext` |
| 2026-11-23 | Created `ComparisonOperator` |
| 2026-12-03 | Rule tree builder, creators, leaf and group rules, `GroupAggregator`, and a couple of bug fixes |
| 2026-12-03 | Findings, sorters and ranking, plus the analysis, review and inspection services |
| 2026-12-07 | Rule tests, new checks, small fixes, and filling in what was deferred (`MetricContext`, `ComparisonService`) |
| 2026-12-07 | Sorting tests |
| 2026-12-07 | Domain tests, and getting the test suites running |
| 2026-12-08 | Realigned the sorters to the Template Method, wired through `AppComposer` instead of hard-coded |
| 2026-12-12 | Filled in the extension exercise and the EXT tests |

## Use Cases Owned

| Use Case | Where it lives |
|---|---|
| C1 — Calculate content metrics | `GroupAggregator`, `MetricContext`, `WindowTotals`, `Ratio`, `AnalysisService.CalculateMetrics` |
| C2 — Detect changes | `LeafRule`, `GroupRule`, `AndRule`, `OrRule`, the leaf types, `RuleTreeBuilder` and the creators, `AnalysisService.Analyze` |
| C3 — Compare content groups | `ComparisonService`, `ComparisonModels` |
| C4 — Prioritize review | `FindingRanking`, `FindingsArray`, `ReviewService` (evidence through Jess's `AvlIndex`) |
| UC05 — Show and evaluate a rule | `RuleInspector`, `InspectionModels` (CLI by Andres) |
| UC07 — Sort findings | `FindingSorter`, `MergeSorter`, `InsertionSorter`, `FindingsArray.SetSorter`, `FindingsArray.SetRanking` (menu 5 by Andres) |
| UC08 — Append a record (findings side) | `AnalysisService.Refresh`, `FindingsArray.RemoveGroup`, `FindingsArray.Add` (called from Andres's `DatasetService.Append`) |
| Extension exercise | `MinimumAffectedVolumeRule`, `MinimumAffectedVolumeRuleCreator`, `IRuleSpecReader`, `JsonRuleSpecReader`, `demo.extensionRule` |

## Tests

### Rule Tests

| ID | Checks |
|---|---|
| RULE01 | Each comparison leaf type gives `Match` and `NoMatch` on a hand-built context |
| RULE02 | `MinimumSample` below its threshold is `InsufficientData`, and exactly at it is `Match` |
| RULE03 | The leaf cases in `rule_boundaries.json`: 0.49, 0.5, 0.51 and null |
| RULE04 | AND over all 9 pairs of child outcomes |
| RULE05 | OR over all 9 pairs of child outcomes |
| RULE06 | The AND/OR cases in `rule_boundaries.json`, plus nesting |
| RULE07 | The three supplied trees on the sample groups match `ruleOutcomes` (all 12) |
| RULE08 | An empty AND/OR is rejected by its constructor and by the loader (`invalid_configuration.json`) |
| RULE09 | Every supplied type has a creator; unknown types, metrics and operators, duplicate root IDs and a severity of 0 or 4 are rejected |
| RULE10 | `MinimumSample` thresholds of 2.5 and -1, `NaN` and infinity are rejected |
| RULE11 | The `IRule` contract suite, one test per rule type: `MinimumSample`, `ViewGrowth`, `EngagementDecline`, `LowEngagement`, `LowRetention`, `RetentionDecline`, AND, OR, `MinimumAffectedVolume` |
| RULE12 | Editing the list passed into a group's constructor afterwards doesn't change the group |

### Sorting Tests

| ID | Checks |
|---|---|
| SORT01 | Both sorters on an empty array and on a single item |
| SORT02 | `findings_{n}_sorted.json` ends up in the expected order, in both modes |
| SORT03 | `findings_{n}_reversed.json` ends up in the expected order, in both modes (insertion sort's worst case) |
| SORT04 | `findings_{n}_shuffled.json` at 100, 1,000 and 10,000 matches `expected_order_{n}.json`, in both modes |
| SORT05 | With lots of ties, both algorithms give exactly the same array; a ranking that doesn't end with the tie-breakers is refused |
| SORT06 | Nothing gets lost: same count and same IDs before and after |
| SORT07 | The template method rejects bad arguments, 0 or 1 items cost no comparisons or moves, and a real sort reports its numbers |
| SORT08 | `updates.json` on `findings_100_sorted.json`: after the append `finding-new` is first, after the priority update `finding-00001` is first |
| SORT09 | `FindingsArray` stays sorted after every public operation, and each one uses the right sorter |
| SORT10 | The `FindingSorter` contract suite, on both sorters |

### Domain Tests

| ID | Checks |
|---|---|
| DOM01 | C1: the sample's `domainMetrics` for all 4 groups, within 0.000001 |
| DOM02 | C1: no current rows gives null current rates and a `viewsChange` of -1; zero baseline views makes `viewsChange` null; no exceptions |
| DOM03 | C2: the sample's `ruleOutcomes` and all 4 findings, every field |
| DOM04 | C2: the sparse group's `InsufficientData` outcomes show in the summary, and `empty.json` says "empty or insufficient data" |
| DOM05 | C3: `topic-0/format-0`'s numerators and denominators, plus topic and format roll-ups on hand-built records |
| DOM06 | C3: a zero denominator is undefined, and windows of different lengths give a warning |
| DOM07 | C4: `orderedFindingIds` in both modes; the sparse finding's evidence is record 151, found through the index |
| DOM08 | C4: no findings gives a message, and an out-of-range pick is rejected |

### Extension Tests

| ID | Checks |
|---|---|
| EXT01 | `MinimumAffectedVolume` through its creator: 5 is `Match`, 4 is `NoMatch`, undefined is `InsufficientData`; thresholds of 2.5 and -1 are rejected |
| EXT02 | `extension.json` with `extension_rule.json`: 4 roots, the last one is the new leaf, and every group matches `extension_expected.json` |
| EXT03 | With the extension in, the original outcomes, explanations and findings are unchanged and in the same order |
| EXT04 | With the extension in, the iterator order, AVL height and lookup comparisons are unchanged, and run-all passes every step |

**Result:** 42 passed, 0 failed, 0 skipped (RULE11 counts once per rule type).

Whole suite (all workstreams):

```powershell
dotnet run --project Tests
```

**77 passed, 0 failed, 0 skipped.**

## Verified Results

### Domain

`sample_verified.json` against `expected_sample.json`:

- C1: all 4 groups' metrics match `domainMetrics` within 0.000001.
- C2: all 12 rule outcomes match `ruleOutcomes` (2 `InsufficientData`, both on the sparse group), and the 4 findings match field for field.
- C3: `topic-0/format-0` engagement goes from 258 / 2,750 to 225 / 7,748, and retention from 247,500 / 330,000 to 232,440 / 929,760.
- C4: `orderedFindingIds` match in both `severity` and `impact` modes.
- `run-all`: 13/13 steps PASS, including C2 (12 outcomes, 4 findings) and UC07 (merge and insertion sort agree in both ranking modes).

### Sorting

Scalability experiment, Debug build, `out/experiment.md`.

| Result | Value |
|---|---|
| Sorted orders matching `expected_order_*.json` | 12/12 (3 sizes x 2 ranking modes x merge and insertion) |
| Merge vs insertion at 10,000 findings, `severity` | 120,522 vs 25,055,315 comparisons; 7.7 vs 614.4 ms median |
| Merge vs insertion at 10,000 findings, `impact` | 120,440 vs 25,167,821 comparisons; 6.7 vs 649.5 ms median |
| Single updates (`updates.json`) | 2/2 correct first finding; the append took 199 comparisons and 101 moves, the priority update 164 and 66 |

### Extension

- `extension.json` with the rule file on: 4 rules, 4 groups, 8 findings; every group matches `extension_expected.json`.
- The original 4 findings stay in the same order as `orderedFindingIds`; where a new finding ties on severity, priority and time, the finding ID decides it.
- With the setting off, the sample still gives the same 4 findings.
- 10 planted bugs (unregistered creator, wrong outcome, missing threshold check, ignored operator, wrong root order, changed rounding, run-all without the rule, dropped threshold, swapped metric, ignored setting): 10/10 caught by the EXT tests.
