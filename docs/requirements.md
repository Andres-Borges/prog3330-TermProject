# Requirements

What the app has to do, what "done" looks like on the sample, and what would cost us marks. The exact field rules, formulas and rule trees are in [data-and-rules.md](data-and-rules.md). How the code is laid out is in [architecture.md](architecture.md).

## Who Uses It

| Actor | Who they are | Uses |
| --- | --- | --- |
| Creator | The main user. Manages videos across topics and formats | C1-C4, UC01-UC10 |
| Marker | The instructor, running our build on the supplied pack or a new file | Everything, plus UC11 (tests) and UC12 (experiment) |

## Ground Rules for Every Use Case

- **Each use case sets up what it needs.** If there's no dataset yet, it asks for a path or says what's missing. None of them depend on the user picking other menu items first.
- **Expected problems** (bad path, bad file, bad choice) print a message saying what happened and what to do, then go back to the menu.
- **Unexpected exceptions show up as failures.** Never as a success with zero results.
- **Demo file paths come from settings.** If a use case needs a fixture or an append file for its demo, the path comes from `cca.settings.json`, never hard-coded ([Settings file](architecture.md#settings-file)).

## Domain Use Cases (C1-C4)

The four Option C use cases. The IDs come from the assignment, so they can't change. The actor is the Creator for all four.

```mermaid
flowchart TD
  D[("Accepted records<br/>RecordList + AVL index")] --> C1["C1 Calculate content metrics<br/>per topic/format, per window"]
  C1 --> C3["C3 Compare content groups<br/>explicit denominators"]
  C1 --> C2["C2 Detect changes<br/>three rule trees, three-valued"]
  C2 --> C4["C4 Prioritize review<br/>ranked findings"]
  C4 -. "supporting IDs looked up<br/>through the AVL index" .-> D
```

### C1 - Calculate Content Metrics

- **Goal:** see views, likes, comments, shares, watch time, engagement rate and retention for each topic/format group, in each window.
- **Inputs:** the active dataset. Windows and rounding come from its config.
- **Preconditions:** a dataset loaded without aborting (UC01). It can be empty.
- **Steps:**
  1. Walk the accepted records with the iterator (file order)
  2. Put each record in its group (`topic/format` from the tags) and its window (baseline or current, by `timestampUtc`)
  3. Add up the totals for each group and window
  4. Work out the rates from those totals
  5. Show one row per group, ordered by group key (ordinal), rounded to 6 decimals
- **Success:** each group shows its row counts per window, its current views, likes, comments, shares and watch seconds, and its engagement rate and retention for both windows. The sample has 4 groups, and `topic-0/format-0` has current views 7,748, engagement 0.029040 and retention 0.25.
- **Failure:**
  - Empty dataset: "No groups: empty or insufficient data."
  - A group with no current views shows its rates as "undefined (0 views)" instead of dividing by zero.
  - No dataset: ask for one (UC01).

Retention is the watch-time measure: total watch seconds / total possible watch seconds (views * video length). Every metric is a total for one day, so adding days together is fine. `durationSeconds` is the video's length, so it only ever gets multiplied by views, never added up on its own.

### C2 - Detect Changes

- **Goal:** find groups with strong view growth, an engagement drop or low retention, but only where there's enough data.
- **Inputs:** each group's metric context (from C1) and the rule trees from `configuration.ruleTrees`.
- **Preconditions:** dataset loaded. The rule trees get built during the load (a bad tree aborts the load), so they're always valid here.
- **Steps:**
  1. Build each group's metric context
  2. Evaluate every root rule against every group
  3. Make one finding for each `Match`
  4. Rebuild the findings array from scratch (merge sort, active ranking), so reruns never duplicate anything
  5. Show every root's outcome for every group, `InsufficientData` included, then the findings
- **Success:** the sample gives 12 outcomes (4 groups x 3 roots) and 4 findings, matching `ruleOutcomes` and `findings` in `expected_sample.json`.
- **Failure:**
  - `sparse-topic/sparse-format` has 0 baseline rows and 1 current row, so `C-view-growth` and `C-engagement-decline` come out `InsufficientData`. They stay visible in the summary.
  - Empty dataset: "empty or insufficient data", never a clean "0 findings".

The "is there enough data?" checks are the `MinimumSample` leaves (`currentCount >= 5`, `baselineCount >= 5`, `views >= 100`).

### C3 - Compare Content Groups

- **Goal:** compare groups between the baseline and current windows, with every denominator shown.
- **Inputs:** the active dataset, and what to compare by: `topic/format` (default), `topic` or `format`.
- **Preconditions:** dataset loaded.
- **Steps:**
  1. Check both windows are the same length (25 days each in the supplied config)
  2. Roll the window totals up to the chosen level by adding numerators and denominators
  3. For each group and window, show engagement (interactions / views) and retention (watch seconds / (views * duration)) as numerator / denominator = rate
  4. Show views and the relative change as well
- **Success:** on the sample, `topic-0/format-0` shows:
  - engagement 258 / 2,750 = 0.093818 (baseline) vs 225 / 7,748 = 0.029040 (current)
  - retention 247,500 / 330,000 = 0.75 vs 232,440 / 929,760 = 0.25
  - views +181.7%
- **Failure:**
  - A zero denominator shows "undefined (0 views)" and no change value.
  - Windows of different lengths: still compare, but print a warning. This one isn't decided yet, it's just my current guess.
  - Empty dataset: "empty or insufficient data".

The `topic` and `format` roll-ups aren't in the answer file, so they get hand-checked tests with small in-memory data.

### C4 - Prioritize Review

- **Goal:** get a ranked list of findings and see the records behind the one you pick.
- **Inputs:** the findings array, the active ranking mode and sorter, and the finding the user picks.
- **Preconditions:** dataset loaded. The analysis runs right after every load, so there's always a findings array to work with.
- **Steps:**
  1. Show the findings in order with severity, priority score, affected views and rule
  2. User picks one by position or ID
  3. Look up each `supportingRecordId` through the AVL index (not a scan), counting comparisons
  4. Show those records and the metric values that made the rule match
- **Success:** on the sample in `severity` mode, the order is:
  1. `C-engagement-decline|topic-0/format-0`
  2. `C-retention-review|topic-0/format-0`
  3. `C-retention-review|sparse-topic/sparse-format`
  4. `C-view-growth|topic-0/format-0`

  Picking the sparse finding shows record 151.
- **Failure:**
  - No findings: "No findings to review", plus how many roots were `InsufficientData`.
  - A bad pick (out of range or unknown ID): message, back to the list.
  - A supporting ID that's missing from the index means the list and index are out of sync, so it gets reported as an error, not skipped.

## Universal Use Cases (UC01-UC12)

Every option shares these twelve use cases from the assignment. The actor is the Creator unless it says otherwise, and the Marker can run all of them.

### UC01 - Set and Load a Dataset

- **Goal:** point the app at a dataset file and load it without recompiling.
- **Inputs:** an absolute or relative path. It can have spaces in it, and it can be wrapped in quotes (which is what you get when you copy a path from a file manager).
- **Preconditions:** none.
- **Steps:**
  1. Ask for a path
  2. Trim spaces and one pair of surrounding quotes
  3. Resolve it with `Path.GetFullPath` against the working directory
  4. Show the resolved path
  5. Check the file exists, then load it (UC02 runs as part of the load)
  6. Swap in the new session
- **Success:** the header shows the resolved path and Option C, and the import summary prints. Sample: 151 accepted, 0 rejected.
- **Failure:** file not found, malformed JSON, bad envelope or bad config: a message with the reason, and the previous session stays exactly as it was.

### UC02 - Validate Records

- **Goal:** know how many records got accepted and why the others didn't.
- **Inputs:** the file being loaded.
- **Preconditions:** the envelope and config are valid (otherwise the whole load aborts).
- **Steps:**
  1. Validate each record in file order ([Record validation](data-and-rules.md#record-validation))
  2. Check for duplicate IDs through the AVL index
  3. Add accepted records to the record list and index
  4. List rejected records with their zero-based index in `records` and the reasons
- **Success:** `mixed_invalid.json` gives 3 accepted (IDs 1, 2, 3) and 8 rejected at indexes 3 to 10, with the reasons from `expected_import_results.json`.
- **Failure:**
  - `malformed.json`, `invalid_envelope.json` or `invalid_configuration.json`: the load aborts, and the previous session (say, the sample) is still active with the same counts.
  - `empty.json` loads fine with 0 and 0, and the analysis says "empty or insufficient data".

### UC03 - Traverse Records

- **Goal:** show that the records go through our own iterator, in file order.
- **Inputs:** none (optionally, how many to print).
- **Preconditions:** dataset loaded.
- **Steps:**
  1. `foreach` over the record list (our `RecordIterator`)
  2. Print position, ID and timestamp for the first few and the last few
  3. Print the count
- **Success:** the sample starts 66, 75, 124, 9, 149 and ends with 15, with a count of 151. That's the same as `iteratorOrder` in the answer file. `timestamp_ties_and_out_of_order.json` comes out 26, 1, 51, 2, 52.
- **Failure:**
  - No dataset: ask for one.
  - Empty dataset: "0 records".
  - Going through twice gives the same result (nothing gets used up).

### UC04 - Find a Record by ID

- **Goal:** look up an accepted record through the AVL index.
- **Inputs:** an ID typed in by the user.
- **Preconditions:** dataset loaded.
- **Steps:**
  1. Parse the ID
  2. Look it up with `AvlIndex.Find`
  3. Print found or not found, the record if it was found, the number of key comparisons and the tree height
- **Success:** on the sample, 66 and 15 are found, and 9223372036854775806 isn't.
- **Failure:**
  - Not a number, zero, negative or too big: "IDs are whole numbers from 1 to 9223372036854775807", then ask again.
  - No dataset: ask for one.

### UC05 - Show and Evaluate a Rule

- **Goal:** see a rule tree (a single leaf or a nested group) and how it evaluates for one group.
- **Inputs:** a root rule from the loaded config (optionally a node inside it), and a group key.
- **Preconditions:** dataset loaded.
- **Steps:**
  1. Print the tree with indentation
  2. Evaluate it against the group's metric context
  3. Print each node's outcome with the metric value and threshold
  4. Print the group's supporting record IDs
- **Success:** `C-retention-review` on `sparse-topic/sparse-format`: `LowRetention` (0.25 < 0.4) is `Match` and `views` (316 >= 100) is `Match`, so the first AND matches and the root is `Match`. The supporting ID is 151.
- **Failure:**
  - Unknown root or group: message, plus the list of valid ones.
  - A root that comes out `InsufficientData` is a valid result, so it gets shown as one.

### UC06 - Run the Domain Use Cases

- **Goal:** run C1, C2, C3 or C4 on its own, or all four in order.
- **Inputs:** which one, or "all".
- **Preconditions:** none. Each one sets up what it needs.
- **Steps:** "all" runs C1, then C2, C3 and C4. Each one prints its own output and a pass/fail line.
- **Success:** each one shows the sample results listed under C1-C4 above.
- **Failure:** a failing step is reported by name, and the rest still run.

### UC07 - Sort Findings

- **Goal:** see the sorted `Finding[]`, and pick merge or insertion sort and a ranking mode.
- **Inputs:** the algorithm (merge or insertion) and the ranking mode (`severity`, `impact`, or whatever else the config defines).
- **Preconditions:** dataset loaded.
- **Steps:**
  1. Show the current choices
  2. User changes one
  3. Re-sort the array with the chosen algorithm before returning
  4. Print the findings, plus comparisons, moves and time taken
- **Success:** both algorithms give the same order. On the sample in `impact` mode: engagement, retention, then growth for `topic-0/format-0`, then the sparse retention finding.
- **Failure:**
  - Unknown choice: message.
  - No findings: the empty array gets shown as empty, with the current choices still printed.

### UC08 - Append a Record

- **Goal:** add new records after loading, without reloading.
- **Inputs:** a file in the dataset format. Typing a record in field by field is a maybe, only if we have time.
- **Preconditions:** dataset loaded.
- **Steps:**
  1. Read the file. Only its records get used; the active config and evaluation time stay as they are
  2. Validate each record
  3. Check for duplicates through the AVL index
  4. Add the new records to the record list and index
  5. Recompute only the groups that got new records
  6. Replace those groups' findings, inserting each one with insertion sort
- **Success:** `append_valid.json` after the sample: 1 accepted (ID 2000000001), 152 records. It makes a new group, `topic-4/format-0`, with one current row. That group is `InsufficientData` on all three roots, so the four findings don't change.
- **Failure:** `append_duplicate.json` (ID 66): 0 accepted, 1 rejected (`duplicate id`). The record count, index and findings are exactly as before.

### UC09 - Export a Findings Report

- **Goal:** save a findings report to a path the user picks.
- **Inputs:** an output path (spaces are fine).
- **Preconditions:** dataset loaded.
- **Steps:**
  1. Build the report
  2. Write it through `IReportWriter`
  3. Print the resolved path
- **Success:** a Markdown file with everything below. The format isn't decided yet, but Markdown is readable and easy to paste into the verification report.
  - dataset path, schema version, option, dataset version, evaluation time and the file's SHA-256
  - accepted and rejected counts
  - windows, sorter, ranking mode, and the rule trees with their thresholds
  - the metric formulas
  - every root's outcome for every group
  - the findings in order, with their supporting record IDs
- **Failure:** the folder doesn't exist or can't be written to: message, nothing half-written left behind, back to the menu.

### UC10 - Reset or Reload

- **Goal:** start clean, or reload the current file. Reruns can't pile up duplicate findings.
- **Inputs:** reset (no dataset) or reload (same path).
- **Preconditions:** none.
- **Steps:** reset drops the active session. Reload reads the file again into a fresh session and swaps it in.
- **Success:** reloading the sample twice gives the same 4 findings in the same order.
- **Failure:** if the file got deleted or broken since, the reload fails, the previous session is kept, and the message says so.

### UC11 - Run All Tests

- **Actor:** the Marker, or any of us.
- **Goal:** run the whole test suite from the menu and get honest totals.
- **Inputs:** none.
- **Preconditions:** none. Tests build their own sessions and never touch the active one.
- **Steps:**
  1. Run every test
  2. Print each failure by name, with its message
  3. Print the passed, failed and skipped totals
- **Success:** totals with 0 failed.
- **Failure:** failures get listed by name and the run keeps going. A test that can't run (say, the data pack isn't there) counts as skipped, never as passed.

### UC12 - Run the Scalability Experiment

- **Actor:** the Marker, or any of us.
- **Goal:** measure lookup and sorting at 100, 1,000 and 10,000.
- **Inputs:** none. Sizes, files and run counts come from settings.
- **Preconditions:** the scale and sorting files are there.
- **Steps:** see [Performance experiment](engineering.md#performance-experiment-uc12).
- **Success:** a table with dataset size, insertion order, algorithm, operation counts (comparisons, tree height, moves) and median time, plus the machine details.
- **Failure:** a missing file makes that row say "missing", and the rest still run. Timeouts and exceptions go in the table instead of getting hidden.

## Traceability

<!-- TODO: Fill this in once testing has been written. -->

## Console Menu

The assignment wants: set or load a dataset, run one use case, run all use cases, run all tests, pick sorting and ranking, run the performance comparison, reset, and exit. The current dataset path and active options have to be on screen the whole time.

### Header

Printed above every menu:

```text
=== Creator Content Analyzer | Option C ===
Dataset: PATH/TO/DATASET
Records: 0 accepted, 0 rejected | 0 groups | 0 findings
Sorting: merge | Ranking: severity
```

When nothing's loaded: `Dataset: (none, choose 1 to load one)`.

### Menu Items

| Item | Does | Use cases |
| --- | --- | --- |
| 1 | Set or load a dataset (absolute or relative path, spaces and quotes are fine) | UC01, UC02 |
| 2 | Run one use case (type its ID, e.g. `c2`) | UC02-UC09, C1-C4 |
| 3 | Run all use cases on a fresh workspace, with a pass/fail summary | UC01-UC05, UC07-UC10, C1-C4 |
| 4 | Run all tests | UC11 |
| 5 | Pick the sorting algorithm (merge or insertion) and ranking mode (`severity`, `impact`) | UC07 |
| 6 | Run the performance comparison | UC12 |
| 7 | Reset, or reload the current dataset | UC10 |
| 0 | Exit | - |

Item 3 example:

```text
Run all use cases (fresh workspace)
 PASS UC01 Set and load a dataset
 PASS UC02 Validate records
 ...
 FAIL UC09 Export a findings report: folder 'out' could not be created (access denied)
13 steps, 12 passed, 1 failed
```

That's 13 steps: UC01-UC05, C1-C4, then UC07-UC10. UC06 isn't its own step since C1-C4 already are, and the tests and the experiment have their own menu items.

### Input Rules

- **Menu choices:** trimmed and not case-sensitive. Anything else prints the valid choices and shows the menu again.
- **Paths:** trim spaces, strip one pair of matching quotes, then `Path.GetFullPath` against the working directory. Always print the resolved path. Spaces don't need any special handling, since we never split the input.
- **IDs:** digits only, parsed as a `long` with the invariant culture, and at least 1.
- **End of input:** if `Console.ReadLine()` returns `null`, exit cleanly instead of looping.

### Command-Line Arguments

Running with an argument skips the menu. The assignment doesn't ask for these; they're for quick checks and for the README's build/run/test commands.

| Argument | Does | Exit code |
| --- | --- | --- |
| `test` | Runs the whole suite and prints totals | 0 if nothing failed, 1 otherwise |
| `run-all` | Runs all use cases | 0 if every step passed, 1 otherwise |
| `experiment` | Runs UC12 and writes `output.experimentFile` | 0, or 1 on an error |
| `--settings <path>` | Uses a different settings file | - |

## Things That Can Cost Us Marks

- **Group by `tags.topic + "/" + tags.format`, never by `entityId`.** The expected findings use the tag-based key.
- **`MinimumSample` below its threshold is `InsufficientData`, not `NoMatch`.** Every other leaf returns `NoMatch` when the comparison fails.
- **Rates are total numerator over total denominator.** Never average the per-row percentages.
- **Compare finding IDs with `string.CompareOrdinal`.** The pack's ranking modes say `id ORDINAL ASC`. Culture-aware comparison (what `string.Compare` does by default) puts `a` before `B`, while ordinal puts `B` first. Our IDs are all lowercase anyway, but just in case.
- **No built-in sorting for findings, and no built-in lookup for record IDs.** The full list is in [Banned in assessed code](#banned-in-assessed-code).
- **A failed load keeps the old state, and an empty dataset isn't "0 findings, all good."** The output has to say "empty or insufficient data".
- **No hard-coded IDs, record counts, filenames or expected answers in app code.** Tests can use them. Demo file paths come from `cca.settings.json`.
- **Don't read the machine clock.** Anything time-based uses `evaluationTimeUtc` from the file.
- **Explicit `static Main`.** The labs use top-level statements, but the assignment wants an explicit `static Main` entry point.

### Banned in Assessed Code

These would replace something we get marked on writing ourselves:

| Don't use | For | Use instead |
| --- | --- | --- |
| `Array.Sort`, `List<T>.Sort`, `OrderBy`, `ThenBy` | Findings | `FindingSorter` subclasses |
| `SortedDictionary`, `SortedList`, `SortedSet`, `Dictionary<long, ContentRecord>` | Record ID lookup and duplicate checks | `AvlIndex` |
| `List<ContentRecord>`, `yield return` | Storing and iterating records | `RecordList` and `RecordIterator` |

Dictionaries are fine for metric aggregation, config and the creator registry though.
