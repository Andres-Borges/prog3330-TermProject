# Engineering

I might want to add how the repo was set up in here, plus the prerequisites. I've also added some basic conventions and tried to list all the tests we need. The performance experiment and the extension exercise notes go here too.

## Setup

<!-- TODO: Notes on how to get repo and other stuff running, including the data. -->

## Testing

Most of these come straight from the assignment's minimum test list; I've just laid them out and split them up by area. There are also a few extra tests that back up our SOLID claims.

### Naming

- Test names start with their ID from the catalogue below, like `"AVL03 LR case: rotate left child, then right"`.
- Try to write the test for new behaviour when you build it. Not a hard and fast rule though.

### How Tests Run

We're using our own assertion-based runner in `Cca.Tests`. It's the same idea as how the professor has been doing it in the labs, plus a "skipped" state. It's the easiest way to have the menu run every test without going through `dotnet test`.

This is roughly what it looks like:

```csharp
public sealed record TestCase(string Id, string Name, Action Body);

// RunAll: try Body(); pass if it returns, skip on a SkipException, fail on anything else.
// Every test runs, even if earlier ones failed.
```

- **Skipped never counts as passed.** It gets its own total, along with the reason it was skipped.
- **Each test builds its own session.** Anything a test writes goes to a temp folder that gets deleted afterwards.
- **Fixture paths come from `cca.settings.json`.** If the pack isn't there, the tests that need it get skipped instead of failing.
- **Tests can hard-code expected values from the answer file.** App code can't.

### Test Catalogue

Expected values are in [data-and-rules.md](data-and-rules.md#expected-results-on-the-sample).

**Iterator.** The assignment wants: empty, one item, several items, correct order, independent iterators, end of sequence, invalid `Current`, and catching changes mid-loop.

| ID | Checks |
| --- | --- |
| IT01 | Empty list: nothing comes out, count is 0 |
| IT02 | A list with one record |
| IT03 | The sample comes out in the same order as `iteratorOrder` in the answer file (all 151 IDs) |
| IT04 | `timestamp_ties_and_out_of_order.json` comes out 26, 1, 51, 2, 52 (file order, not time order) |
| IT05 | Two iterators over the same list each keep their own place |
| IT06 | Once it hits the end, `MoveNext` keeps returning `false` |
| IT07 | `Current` throws `InvalidOperationException` before the first `MoveNext` and after the end |
| IT08 | Adding a record after an iterator is made: its next `MoveNext` throws `InvalidOperationException` |
| IT09 | `Reset` throws `NotSupportedException`, anything after `Dispose` throws `ObjectDisposedException`, and a second `foreach` gives the same IDs |

**AVL index.** The assignment wants: all four rotations, duplicates, IDs that are and aren't there, increasing and decreasing inserts, and valid heights, order and balance.

| ID | Checks |
| --- | --- |
| AVL01 | LL rotation: insert 3, 2, 1. The root ends up as 2, after one LL rotation, and the tree is valid |
| AVL02 | RR rotation: insert 1, 2, 3 |
| AVL03 | LR rotation: insert 3, 1, 2 |
| AVL04 | RL rotation: insert 1, 3, 2 |
| AVL05 | Inserting a duplicate ID returns `false`, and the count and height don't change |
| AVL06 | Looking up IDs that are there and IDs that aren't. A miss never returns a record |
| AVL07 | Insert 1 to 1000 in order: `ValidateBalance` passes after every insert, and the final height is 10 |
| AVL08 | Insert 1000 down to 1: same checks, height 10 |
| AVL09 | All six scale files: valid trees, with the heights we expect (still to be written up in [Performance experiment](#performance-experiment-uc12)) |
| AVL10 | The sample: height 8, and looking up 66, 15 and 9223372036854775806 takes 4, 8 and 7 comparisons |

AVL01-AVL04 use hand-picked keys because the scale files can't cover the rotations: increasing IDs only ever cause RR.

**Composite rules.** The assignment wants: every leaf type, AND/OR with all three outcomes, nesting, rejecting empty groups, and exact boundaries.

| ID | Checks |
| --- | --- |
| RULE01 | Each comparison leaf type gives `Match` and `NoMatch` on a hand-built context |
| RULE02 | `MinimumSample` below its threshold gives `InsufficientData`, and exactly at it gives `Match` |
| RULE03 | The leaf cases in `rule_boundaries.json`: 0.49, 0.5, 0.51 and null |
| RULE04 | AND with every combination of two child outcomes (all 9) |
| RULE05 | OR with every combination of two child outcomes (all 9) |
| RULE06 | The AND/OR cases in `rule_boundaries.json` |
| RULE07 | The three supplied trees on the sample groups match `ruleOutcomes` (all 12) |
| RULE08 | An empty AND/OR gets rejected, both by its constructor and when loading `invalid_configuration.json` |
| RULE09 | Every supplied type name has a creator. Unknown types, metrics and operators get rejected, and so do duplicate root IDs and a severity of 0 or 4 |
| RULE10 | `MinimumSample` thresholds of 2.5 or -1 get rejected. `NaN` and infinity do too (built in code, since JSON can't hold them) |
| RULE11 | The `IRule` contract suite, run on every leaf type, `AndRule` and `OrRule` ([Liskov substitution](architecture.md#liskov-substitution)). Each type is its own test, so a failure shows which type broke |
| RULE12 | Trees can't change: editing the list you passed into a group's constructor afterwards doesn't affect the group |

**Sorting and updates.** The assignment wants: both algorithms on empty, sorted, reversed, shuffled and tied data, nothing lost, the exact same order from both, and still sorted after appends and priority or ranking changes.

| ID | Checks |
| --- | --- |
| SORT01 | Both sorters on an empty array and on a single item |
| SORT02 | `findings_{n}_sorted.json` ends up in the expected order, in both modes |
| SORT03 | `findings_{n}_reversed.json` ends up in the expected order. This is insertion sort's worst case (about 50 million comparisons at 10,000), so it's slow but fine |
| SORT04 | `findings_{n}_shuffled.json` at 100, 1,000 and 10,000 matches `expected_order_{n}.json`, in both modes |
| SORT05 | The 10,000 findings with lots of ties: both algorithms give exactly the same array. A ranking that doesn't end with `timestampUtc` then `id ORDINAL ASC` gets refused |
| SORT06 | Nothing gets lost: same count and same IDs before and after |
| SORT07 | The template method's checks: a null array, a null comparer, a negative count or a count past the end all throw. A count of 0 or 1 makes no comparisons or moves, and a real sort reports its algorithm, count, comparisons and moves |
| SORT08 | `updates.json` on `findings_100_sorted.json`: after the append, `finding-new` is first. After the priority update, `finding-00001` is first. Sorted after each one |
| SORT09 | The array is still sorted after every public `FindingsArray` operation, including a ranking change. Rebuilds use merge sort, adds and priority updates use insertion sort, and changing the sorter or ranking re-sorts with the picked one |
| SORT10 | The `FindingSorter` contract suite, run on both sorters |

**Domain and import.** The assignment wants: a normal test and an edge or failure test for each of C1-C4, baseline and denominator cases, rejected records, rolling back a bad file, duplicates, and paths with spaces.

| ID | Checks |
| --- | --- |
| DOM01 | C1: the sample's `domainMetrics` for all 4 groups, within 0.000001 |
| DOM02 | C1 edge cases: a group with no current rows has null current rates and a `viewsChange` of -1. Zero baseline views makes `viewsChange` null. No exceptions |
| DOM03 | C2: the sample's `ruleOutcomes` and all 4 findings, every field |
| DOM04 | C2 edge cases: the sparse group's `InsufficientData` outcomes show up in the summary, and `empty.json` says "empty or insufficient data" |
| DOM05 | C3: `topic-0/format-0`'s numerators and denominators (258 / 2,750, 225 / 7,748, 247,500 / 330,000, 232,440 / 929,760), plus topic and format roll-ups on hand-built records |
| DOM06 | C3 edge cases: a zero denominator shows as undefined, and windows of different lengths print a warning |
| DOM07 | C4: `orderedFindingIds` in both modes. The sparse finding's evidence is record 151, found through the index |
| DOM08 | C4 edge cases: no findings prints a message, and an out-of-range pick gets rejected |
| IMP01 | `mixed_invalid.json`: 1, 2 and 3 accepted, and rejections at indexes 3 to 10 with the exact reasons |
| IMP02 | Load the sample, then `malformed.json`: it fails, and the sample is still active with 151 records and 4 findings |
| IMP03 | Same as IMP02, with `invalid_envelope.json` |
| IMP04 | Same as IMP02, with `invalid_configuration.json` |
| IMP05 | `empty.json` loads with 0 accepted and 0 rejected, and the analysis says "empty or insufficient data", not success |
| IMP06 | Copy the sample into a temp folder with spaces in its name, then load it by absolute and relative path |
| IMP07 | A quoted path with trailing spaces finds the same file |
| IMP08 | `append_valid.json` after the sample: 152 records, the index has 152 and is valid, the findings don't change, and the new group is `InsufficientData` on all three roots |
| IMP09 | `append_duplicate.json`: rejected as `duplicate id`, and the counts, index and findings don't change |
| IMP10 | The other rejection reasons, using records built in code: negative metric, non-integer count, interactions exceed views, invalid watch time, invalid period, cohort/timestamp mismatch, timestamp at or after evaluation, unknown cohort, invalid tag fields |

**Integration, extension, runner and experiment.** The assignment wants: a full load-to-report test, a repeatable reset, no duplicate findings on a rerun, the new rule working, test doubles, and the list and index staying consistent.

| ID | Checks |
| --- | --- |
| INT01 | Load, analyze and report with `RecordingReportWriter`: the report has the dataset identity, config, formulas, every outcome, and the findings with their evidence IDs |
| INT02 | The report gets written to a real temp path with spaces in it |
| INT03 | Reset and reload twice: same finding IDs in the same order, still 4 |
| INT04 | Rerun the analysis on the same session: no duplicates |
| INT05 | Load, analyze and report with `InMemoryDatasetReader` and `RecordingReportWriter`, so no files at all |
| INT06 | The list and index agree after a load and after an append |
| INT07 | Run-all on a fresh workspace: every step passes, and another workspace's session doesn't get touched |
| EXT01 | `MinimumAffectedVolume` through its creator: 5 is `Match`, 4 is `NoMatch`, and undefined is `InsufficientData`. Thresholds of 2.5 and -1 get rejected, and the tree builder knows the type |
| EXT02 | `extension.json` with `extension_rule.json`: 4 roots, the last one is the new leaf with the file's metric, operator and threshold, and every group matches `extension_expected.json`. Each match makes a finding the same way the other roots do |
| EXT03 | With the extension in, the original outcomes match `ruleOutcomes` with the same explanations, the original findings are the same field for field, and with the extension's findings taken out the order is still `orderedFindingIds` (both modes, both sorters) |
| EXT04 | With the extension in, the iterator order is still `iteratorOrder`, the index has the same height and the same comparisons for the answer file's lookups, the list and index agree, and run-all passes every step and its report lists the new rule |
| RUN01 | The runner checks itself: a mini suite with one pass, one fail and one skip reports 1/1/1, and keeps going after the failure |
| PERF01 | A quick experiment check on the 100-size files, 1 run: it produces rows, and the sorted output matches the expected order |

### Contract Suites

This is the LSP check. Each suite takes the base type and runs the same checks, and it gets called once for each implementation.

```csharp
static IEnumerable<TestCase> BlankContract(BlankImplementation blank) => [ /* Checks */ ];
```

## Performance Experiment (UC12)

<!-- TODO: Fill this out, this section seems like a massive headache -->

## Extension Exercise

The pack's `fixtures/extension_rule.json` asks for one new leaf type, `MinimumAffectedVolume` (`affectedCount >= 5`). It has to go in through our creation mechanism, and everything that was already there has to keep working the same. It all went in as one commit on top of `4255335`.

<!-- TODO: Add the commit hash once it's committed -->

### Change Log

There are two parts to it. The first part is the new rule, and it's the part that shows Open/Closed. Adding a leaf type only took two new files and one line:

- `Domain/Rules/MinimumAffectedVolumeRule.cs`: the new leaf. It's a `LeafRule` like the others, so it gets the comparison and the missing data handling for free. Falling short is `NoMatch`.
- `Domain/Rules/Creation/MinimumAffectedVolumeRuleCreator.cs`: its creator. It also rejects thresholds that aren't whole numbers 0 or more, since affected views is a count.
- `Infrastructure/Composition/AppComposer.Rules.cs`: one line that adds the new creator to the list the tree builder gets.

The second part is loading the rule file. `extension.json` is the exact same file as the sample, so the new rule has to come from `extension_rule.json`. That file isn't shaped like a `ruleTrees` entry, and before this the app could only read rules out of the dataset. This only had to be done once, so the next new leaf type would just be the three changes above.

- `Application/Import/IRuleSpecReader.cs` and `Infrastructure/Import/JsonRuleSpecReader.cs`: new. They read the rule file. The reader only checks the file's shape. The leaf type, metric and operator still go through `RuleTreeBuilder` like any other rule.
- `Application/Services/DatasetService.cs`: if a rule file is set, it gets read and added as one more root after the dataset's own rules. This happens on every load and reload.
- `Application/Settings/AppSettings.cs`, `Infrastructure/Settings/SettingsLoader.cs` and `cca.settings.json`: the new `demo.extensionRule` setting.
- `Infrastructure/Composition/AppComposer.Import.cs` and `Cli/ConsoleApp.cs`: pass the setting through to the menu and run-all. The menu header shows `Extra rule file: ...` when it's on.

And the tests:

- `Tests/Extension/ExtensionTests.cs`: new. EXT01-EXT04, plus a RULE11 test for the new leaf.
- `Tests/Rules/RuleTests.cs`: RULE11 is one test per rule type now, so a failure shows which type broke. It also means the new leaf could get its own RULE11 test without editing this file.
- `Tests/Program.cs`: adds the extension tests to the list.

Nothing in the evaluator, the record list, the AVL index or `UseCaseRunner` changed. `IRule`, `LeafRule`, `AndRule`, `OrRule`, `RuleTreeBuilder`, `MetricContext` and `AnalysisService` are all the same as before.

The rule file doesn't give a severity. Not decided yet, for now it's 1 (informational) and the leaf is the whole tree. It's also off by default, since the pack calls it "an exercise specification, not an added baseline requirement". That way a normal run of the sample still matches `expected_sample.json`.

To turn it on for a demo:

1. In `cca.settings.json`, change `"extensionRule": null` to `"extensionRule": "fixtures/extension_rule.json"`
2. Run the menu, choose 1, and load `data/Option_C_Creator_Content/fixtures/extension.json`
3. Set it back to `null` afterwards

### Before and After

Without the new leaf, the rule can't load. You can still see this by taking the creator line back out of `AppComposer.Rules.cs` and loading `extension.json` with the setting on:

```text
Load failed (InvalidConfiguration).
  - configuration.ruleTrees[3].tree: unknown leaf type 'MinimumAffectedVolume'
```

Run-all fails all 13 steps that way, since nothing loads.

With the leaf in, the same file loads with 4 rules, 4 groups and 8 findings, and run-all passes all 13 steps. C4 in severity mode:

```text
   1. C-engagement-decline|topic-0/format-0          severity 3, priority 181.745455, affected views 7748
   2. C-retention-review|topic-0/format-0            severity 2, priority 181.745455, affected views 7748
   3. C-retention-review|sparse-topic/sparse-format  severity 2, priority 75.000000, affected views 316
   4. C-extension-volume|topic-0/format-0            severity 1, priority 181.745455, affected views 7748
   5. C-view-growth|topic-0/format-0                 severity 1, priority 181.745455, affected views 7748
   6. C-extension-volume|sparse-topic/sparse-format  severity 1, priority 75.000000, affected views 316
   7. C-extension-volume|topic-1/format-1            severity 1, priority 25.000000, affected views 2721
   8. C-extension-volume|topic-2/format-0            severity 1, priority 25.000000, affected views 2730
```

- The four original findings (1, 2, 3 and 5) are in the same order as `orderedFindingIds`.
- 4 and 5 tie on severity, priority and time, so the finding ID decides it (`C-e` comes before `C-v`).
- All four groups match the new rule, which is what `extension_expected.json` says.

With the setting off, the sample still gives the same 4 findings as before.

### Tests

All 77 tests pass. The tests that were already there still pass with the new creator registered, since they all build through `AppComposer`.

| What has to keep working | Test |
| --- | --- |
| The new rule itself | EXT01, EXT02, and RULE11 for `MinimumAffectedVolume` |
| The evaluator | EXT03: the original rules give the same outcomes, explanations and findings, in the same order |
| The iterator and index | EXT04: same iterator order, same tree height, same lookup comparisons |
| The menu orchestration | EXT04: run-all passes every step with the rule on |

To make sure the EXT tests actually catch things, I planted one bug at a time in a copy of the code:

| Planted bug | Caught by |
| --- | --- |
| Creator not registered | EXT01, EXT02, EXT03, EXT04 |
| Falling short gives `InsufficientData` | EXT01 |
| No threshold check in the creator | EXT01 |
| Creator ignores the operator | EXT01, EXT02 |
| Extension rule added first instead of last | EXT02 |
| Adding the rule changes the rounding | EXT03 |
| Run-all doesn't get the rule | EXT04 |
| Reader drops the threshold | EXT02 |
| Reader swaps the metric | EXT02 |
| The setting gets ignored | EXT02, EXT04 |
