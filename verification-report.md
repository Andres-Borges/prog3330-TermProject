# Verification Report

| **Field** | **Details** |
|---|---|
| Project | Term Group Project - `Option C` |
| Group | Group 5 |
| Course | PROG3330 - Software Design Principles & Patterns |
| Professor | Pedro Da Silva E Souza Miranda |
| Build Verified | `main` branch with the latest changes |
| Run On | 2026-12-15 |
| Operating System | Windows 10.0.26300 x64 |
| .NET Version | .NET 10.0.16 |
| Logical Processors | 8 |
| Build Configuration | Debug |
| Dataset Pack | Option C |
| Dataset Version | `2026.11.20-v1` |

## Summary

Every automated check passed on the final build.

| Evidence | Result |
| --- | --- |
| Build | Succeeded, 0 errors, 2 warnings (see [Known issues](#known-issues)) |
| Test suite (UC11, `test`) | **77 passed, 0 failed, 0 skipped** |
| Scripted menu run (`cli-check.txt`, checked by `check_cli.py`) | **46 of 46** checks passed, 0 unexpected errors |
| Command-line exit codes (`args-check.ps1`) | **11 of 11** as expected |
| Run all use cases (menu 3, `run-all`) | **13 of 13** steps passed, in each of 3 runs |
| Scalability experiment (UC12, `experiment`) | 0 problems: 70/70 lookups, 12/12 sort orders and 2/2 updates as expected |

## How It Was Verified
 
We have verified the results through two parts. We started by running a set of commands in the PowerShell, and saving the output. Then, we compared the full output with the expected values provided in the professor's JSON files and our own `requirements.md`.

### STEP 1. Commands Run
 
`NOTE:` All commands run from the solution folder, on a clean build. After each command runs, the output of each is saved in the `out/` folder.
We use `*>` and `*>>` in the commands. The first one saves everything the command prints to the specified file, which includes output and errors, and the second one appends the new results to the end of an existing file. This way, we can run all commands, in order, and analyze the file afterwards against the expected values.

```powershell
# Build
dotnet build *> ..\out\final-build.txt
 
# Test suite (UC11): we use our own test runner, which is why we don't use `dotnet test`
dotnet run --project Cli --no-build -- test *> ..\out\final-tests.txt
 
# To make testing easier, we placed all typed inputs for going through every menu item and use case in a text file, which we run below. 
# This way, we don't have to type all of the inputs manually, saving significant time in the testing process.
Get-Content ..\out\cli-check.txt | dotnet run --project Cli --no-build *> ..\out\cli-check-output.txt
 
# Command-line arguments; the comment is the expected exit code
"0" | dotnet run --project Cli --no-build *> ..\out\args-check-output.txt # 0
dotnet run --project Cli --no-build -- test *>> ..\out\args-check-output.txt # 0
dotnet run --project Cli --no-build -- run-all *>> ..\out\args-check-output.txt # 0
dotnet run --project Cli --no-build -- RUN-ALL *>> ..\out\args-check-output.txt # 0
dotnet run --project Cli --no-build -- experiment *>> ..\out\args-check-output.txt # 0
dotnet run --project Cli --no-build -- --settings ..\out\settings-no-million.json experiment *>> ..\out\args-check-output.txt # 0
dotnet run --project Cli --no-build -- banana *>> ..\out\args-check-output.txt # 1
dotnet run --project Cli --no-build -- test run-all *>> ..\out\args-check-output.txt # 1
dotnet run --project Cli --no-build -- --settings ..\cca.settings.json run-all *>> ..\out\args-check-output.txt # 0
dotnet run --project Cli --no-build -- --settings nope.json run-all *>> ..\out\args-check-output.txt # 1
dotnet run --project Cli --no-build -- --settings *>> ..\out\args-check-output.txt # 1
```
 
### STEP 2. Comparison With the Expected Values

We then compare the results in two ways, manually or test suite (if applicable).

#### Covered by the Test Suite
 
These comparisons are done in code. The tests load the pack's JSON files and fail on any difference, so `77 passed` in `final-tests.txt` confirms all of them.
 
| What is checked | Expected values from | Tests |
| --- | --- | --- |
| C1 metrics for all 4 groups (within 0.000001) | `expected_sample.json` | DOM01 |
| All 12 rule outcomes and the 4 findings, every field | `expected_sample.json` | RULE07, DOM03 |
| Finding order in both ranking modes | `expected_sample.json` | DOM07 |
| Full iterator order and the sample's AVL lookups | `expected_sample.json` | EXT04 |
| Accepted IDs, rejection indexes and reasons | `fixtures/expected_import_results.json` | IMP01 |
| Failed loads keep the previous session; empty file; appends | `GUIDE.md` fixture descriptions | IMP02-IMP05, IMP08, IMP09 |
| Leaf and AND/OR boundary cases | `fixtures/rule_boundaries.json` | RULE03, RULE06 |
| The extension rule's outcomes, and the original results unchanged | `fixtures/extension_expected.json`, `expected_sample.json` | EXT01-EXT04 |
| Sorted orders from sorted, reversed and shuffled input | `sorting/expected_order_{size}.json` | SORT02-SORT04 |
| First finding after the append and the priority update | `sorting/updates.json` | SORT08 |
 
#### Checked From the Saved Output
 
These aren't covered by a test, so they were compared from the saved output files.
 
| What is checked | Expected values from | Where to look |
| --- | --- | --- |
| Menu values: import counts, iterator first/last five, lookups with comparisons, C1-C4 output, both orders, appends | `expected_sample.json`, `fixtures/expected_import_results.json` | `cli-check-output.txt` |
| Console behaviour: invalid input asks again, UC06 runs C1-C4, run-all gives 13/13 and leaves the menu's dataset alone, UC09 refuses a folder | `requirements.md` | `cli-check-output.txt` |
| Exit code of every command-line run | `requirements.md` (Command-Line Arguments) | `args-check-output.txt` |
| Found/not-found for every lookup query at 100 to 1,000,000 records | `fixtures/lookup_queries.json` | `experiment.md` (the experiment also marks any mismatch itself) |
| The report's dataset SHA-256 | `manifest.json` | `findings-report.md` |
| AVL heights and comparison counts (not in the answer files) | Worked out separately from the insert order | `cli-check-output.txt`, `experiment.md` |

## Results on the Sample

### Import, Iterator and Lookup (UC01-UC04)

| Check | Expected | Actual | Evidence |
| --- | --- | --- | --- |
| Accepted / rejected | 151 / 0 | 151 / 0 | Menu script, run-all UC01, IMP02 |
| Iterator count | 151 | 151 | Menu script (UC03) |
| Iterator first five | 66, 75, 124, 9, 149 | 66, 75, 124, 9, 149 | Menu script, run-all UC03 |
| Iterator last five | 5, 52, 27, 143, 15 | 5, 52, 27, 143, 15 | Menu script |
| Second pass | Same order | Same order | Menu script, run-all UC03, ITER04 |
| Full order | `iteratorOrder` | Matches | EXT04 |
| Find 66 | Found, 4 comparisons | Found, 4 comparisons | Menu script, run-all UC04 |
| Find 15 | Found, 8 comparisons | Found, 8 comparisons | Menu script |
| Find 9223372036854775806 | Not found, 7 comparisons | Not found, 7 comparisons | Menu script |
| AVL height | 8 | 8 | Menu script, run-all UC04 |
| Invalid IDs (`abc`, `0`) | Message, then ask again | Message, then ask again | Menu script |

### Rule Outcomes and Findings (C1, C2, UC05)

All 4 groups' `domainMetrics` match `expected_sample.json` within 0.000001 (DOM01). All 12 root outcomes match `ruleOutcomes` (RULE07, DOM03, menu script):

| Group | engagement-decline | retention-review | view-growth |
| --- | --- | --- | --- |
| `sparse-topic/sparse-format` | InsufficientData | **Match** | InsufficientData |
| `topic-0/format-0` | **Match** | **Match** | **Match** |
| `topic-1/format-1` | NoMatch | NoMatch | NoMatch |
| `topic-2/format-0` | NoMatch | NoMatch | NoMatch |

| Check | Expected | Actual | Evidence |
| --- | --- | --- | --- |
| Findings | 4, every field as in the answer file | 4, every field matches | DOM03 |
| InsufficientData stays visible | 2 roots shown | 2 roots shown | DOM04, menu script |
| UC05: `C-retention-review` on the sparse group | `LowRetention` 0.25 < 0.4 Match, views 316 >= 100 Match, root Match, supporting ID 151 | Same | Menu script |

### Comparison and Review (C3, C4)

| Check | Expected | Actual | Evidence |
| --- | --- | --- | --- |
| C3 `topic-0/format-0` fractions | 258 / 2,750; 225 / 7,748; 247,500 / 330,000; 232,440 / 929,760 | Same | DOM05, menu script |
| C3 by topic and by format | Roll-ups with explicit denominators | Shown | DOM05, menu script |
| C3 zero denominators | "undefined" | "undefined" | DOM06 |
| C4 sparse finding's evidence | Record 151, found through the AVL index | Record 151 | DOM07, menu script |
| C4 bad picks | Message, then ask again | Message, then ask again | DOM08, menu script |

### Sorting and Ranking (UC07)

| Mode | Expected order (`orderedFindingIds`) | Actual (merge and insertion) | Evidence |
| --- | --- | --- | --- |
| `severity` | `C-engagement-decline\|topic-0/format-0`, `C-retention-review\|topic-0/format-0`, `C-retention-review\|sparse-topic/sparse-format`, `C-view-growth\|topic-0/format-0` | Same | DOM07, menu script |
| `impact` | engagement-decline, retention-review and view-growth for `topic-0/format-0`, then `C-retention-review\|sparse-topic/sparse-format` | Same | DOM07, menu script |

### Append, Report and Reset (UC08-UC10)

| Check | Expected | Actual | Evidence |
| --- | --- | --- | --- |
| `append_valid.json` | 1 accepted (ID 2000000001), 152 records, new group `topic-4/format-0` all InsufficientData, findings unchanged | Same | IMP08, menu script, run-all UC08 |
| `append_duplicate.json` | 0 accepted, 1 rejected (`duplicate id`), nothing changes | Same | IMP09, menu script |
| List and index agree after an append | Consistent | Consistent | IMP08, STORE01, run-all UC08 |
| UC09 report, default path and a path with spaces | Written; contains identity and SHA-256, counts, config, rule trees, formulas, every outcome, every finding with evidence IDs | Written | INT02, menu script, run-all UC09 |
| UC09 report's SHA-256 | Matches `manifest.json` (`f5cb4786…18d6`) | Matches | Manual check of `out/findings-report.md` |
| UC09 to a folder path | Refused, nothing left behind | Refused | Menu script |
| UC10 reset, then a use case | Loads the sample from settings | Loads | Menu script |
| UC10 reload twice | Same 4 findings in the same order | Same | Run-all UC10 |

## Results on the Fixtures

| Fixture | Expected | Actual | Evidence |
| --- | --- | --- | --- |
| `mixed_invalid.json` | 3 accepted (IDs 1, 2, 3), 8 rejected at indexes 3 to 10 with the reasons in `expected_import_results.json` | Same | IMP01, menu script |
| `malformed.json` | Load aborts; the sample stays active (151 records, 4 findings) | Same | IMP02 |
| `invalid_envelope.json` | Load aborts; the sample stays active | Same | IMP03 |
| `invalid_configuration.json` | Load aborts; the sample stays active | Same | IMP04 |
| `empty.json` | 0 / 0, and "empty or insufficient data" everywhere, never "0 findings" | Same | IMP05, DOM04, menu script |
| `rule_boundaries.json` | Leaf cases 0.49, 0.5, 0.51 and null, and the AND/OR cases | All match | RULE03, RULE06 |
| Paths with spaces and quotes | Found by absolute and relative path | Found | IMP06, IMP07, menu script |

## Extension

The extension adds the `MinimumAffectedVolume` leaf (`affectedCount >= 5`) from `extension_rule.json` through the creator mechanism. It's off by default, so a normal run still matches `expected_sample.json`; all the results above were produced with it off.

| Check | Expected | Actual | Evidence |
| --- | --- | --- | --- |
| The leaf on its own | 5 Match, 4 NoMatch, undefined InsufficientData; bad thresholds rejected | Same | EXT01 |
| `extension.json` with the rule | Every group matches `extension_expected.json` | Matches | EXT02 |
| Original roots with the extension in | Same outcomes, findings and order as `expected_sample.json` | Same | EXT03 |
| Iterator, AVL and run-all with the extension in | Unchanged; run-all passes every step | Same | EXT04 |
| `IRule` contract | Holds | Holds | RULE11 (MinimumAffectedVolume) |

## Console Behaviour

| Check | Expected | Actual | Evidence |
| --- | --- | --- | --- |
| Invalid menu choice or pick | Message listing the valid choices, then ask again | Same | Menu script |
| Exit with `0` | Exits cleanly with exit code 0 | Exits, code 0 | Menu script, exit-code script |
| UC06 | C1, C2, C3, C4 in order, a PASS line for each, totals 4/4 | Same | Menu script |
| Run-all (menu 3) | 13 steps in order (UC01-UC05, C1-C4, UC07-UC10), all PASS, 13/13 | Same | Menu script |
| Run-all isolation | The menu's dataset is unchanged afterwards | Unchanged | Menu script |
| Unexpected exceptions | Shown as failures, never as success | No unexpected errors occurred | All scripts |

### Command-Line Arguments

| Case | Expected exit | Actual |
| --- | --- | --- |
| No arguments (menu, then `0`) | 0 | 0 |
| `test` | 0 | 0 |
| `run-all` | 0 | 0 |
| `RUN-ALL` (case) | 0 | 0 |
| `experiment` | 0 | 0 |
| `experiment` with no million-record file | 0 (skipped with a note) | 0 |
| Unknown command | 1 | 1 |
| Two commands | 1 | 1 |
| `--settings` good file, `run-all` | 0 | 0 |
| `--settings` missing file, `run-all` | 1 (all 13 steps fail honestly) | 1 |
| `--settings` with no path | 1 | 1 |

## Scalability Experiment (UC12)

### Lookup: AVL Index vs Linear Search

Five queries per row from `lookup_queries.json` (three present, two missing).

| Size | Order | Algorithm | Height | Comparisons | Found as expected | Median (µs) |
| --- | --- | --- | --- | --- | --- | --- |
| 100 | increasing | AVL | 7 | 34 | 5/5 | 0.4 |
| 100 | increasing | Linear | - | 351 | 5/5 | 7.5 |
| 100 | shuffled | AVL | 8 | 30 | 5/5 | 0.3 |
| 100 | shuffled | Linear | - | 307 | 5/5 | 6.9 |
| 1,000 | increasing | AVL | 10 | 48 | 5/5 | 0.5 |
| 1,000 | increasing | Linear | - | 3,501 | 5/5 | 88.7 |
| 1,000 | shuffled | AVL | 12 | 50 | 5/5 | 0.6 |
| 1,000 | shuffled | Linear | - | 3,388 | 5/5 | 102.6 |
| 10,000 | increasing | AVL | 14 | 65 | 5/5 | 1.4 |
| 10,000 | increasing | Linear | - | 35,001 | 5/5 | 918.6 |
| 10,000 | shuffled | AVL | 16 | 65 | 5/5 | 1.0 |
| 10,000 | shuffled | Linear | - | 34,464 | 5/5 | 2,231.0 |
| 1,000,000 | shuffled | AVL | 24 | 95 | 5/5 | 3.7 |
| 1,000,000 | shuffled | Linear | - | 3,504,320 | 5/5 | 369,541.0 |

The heights and AVL comparison counts are exactly what the independent simulation predicted. AVL comparisons grow with log n (30-95 across four orders of magnitude), while linear search grows with n. The heights stay within the AVL bound of about 1.44·log₂(n).

**Million-record load:** 1,000,000 accepted, 0 rejected. Load, validation and analysis took 48.2 s on this run (14.1 s on an earlier, quieter run with the same counts). Managed memory went from 16 MB to 956 MB, with a 1,457 MB peak working set.

### Sorting: Merge Sort vs Insertion Sort

Shuffled findings from `findings_{size}_shuffled.json`, in both ranking modes.

| Size | Ranking | Algorithm | Comparisons | Moves | Matches expected order | Median (ms) |
| --- | --- | --- | --- | --- | --- | --- |
| 100 | severity | Merge | 546 | 1,344 | yes | 0.139 |
| 100 | severity | Insertion | 2,618 | 2,619 | yes | 0.391 |
| 100 | impact | Merge | 543 | 1,344 | yes | 0.127 |
| 100 | impact | Insertion | 2,530 | 2,528 | yes | 0.364 |
| 1,000 | severity | Merge | 8,686 | 19,952 | yes | 2.274 |
| 1,000 | severity | Insertion | 244,785 | 244,782 | yes | 34.047 |
| 1,000 | impact | Merge | 8,706 | 19,952 | yes | 2.255 |
| 1,000 | impact | Insertion | 259,696 | 259,696 | yes | 35.658 |
| 10,000 | severity | Merge | 120,522 | 267,232 | yes | 36.225 |
| 10,000 | severity | Insertion | 25,055,315 | 25,055,307 | yes | 4,161.301 |
| 10,000 | impact | Merge | 120,440 | 267,232 | yes | 40.576 |
| 10,000 | impact | Insertion | 25,167,821 | 25,167,815 | yes | 4,259.834 |

Merge sort stays near n·log₂(n) comparisons; insertion sort on shuffled input is near n²/4 (25 million at 10,000). Both give exactly the expected order in every case.

### Single Updates Through `FindingsArray`

| Step | Expected first | Actual first | Result |
| --- | --- | --- | --- |
| Append `finding-new` | `finding-new` | `finding-new` | yes |
| Priority update `finding-00001` | `finding-00001` | `finding-00001` | yes |

## Test Suite

77 tests, 77 passed, 0 failed, 0 skipped.

| Group | Tests | What they cover |
| --- | --- | --- |
| Import (IMP01-IMP12) | 12 | Fixtures, rollback on bad files, empty file, paths with spaces and quotes, appends, every rejection reason, bad configurations, in-memory loading |
| Integration (INT02) | 1 | Report written to a path with spaces through a temp file |
| Rules (RULE01-RULE12) | 20 | Every leaf type, three-valued AND/OR, boundaries, the supplied trees, empty groups, creators, bad thresholds, the `IRule` contract for every rule type (9 tests), immutable trees |
| Sorting (SORT01-SORT10) | 10 | Empty, sorted, reversed, shuffled and tied data, nothing lost, the template method, `updates.json`, `FindingsArray` staying sorted, the `FindingSorter` contract |
| Domain (DOM01-DOM08) | 8 | A normal case and an edge case for each of C1-C4 |
| AVL index (AVL01-AVL10) | 10 | All four rotations, duplicates, hits and misses, 1,000 increasing and decreasing inserts staying balanced, empty and single-node heights |
| Iterator (ITER01-ITER11) | 11 | Empty, one and many records, order, repeated traversal, independent iterators, invalid `Current`, end of sequence, modification detected, `Reset` and `Dispose` |
| Record store (STORE01) | 1 | `RecordList` and `AvlIndex` stay consistent |
| Extension (EXT01-EXT04) | 4 | See [Extension](#extension) |

## Traceability

| Use case | Automated tests | Scripted / run-all evidence |
| --- | --- | --- |
| UC01 Set and load a dataset | IMP02, IMP06, IMP07, IMP12 | Menu item 1 and UC01, run-all UC01 |
| UC02 Validate records | IMP01-IMP05, IMP10, IMP11 | Import report on the sample and `mixed_invalid.json`, run-all UC02 |
| UC03 Traverse records | ITER01-ITER11, EXT04 | First/last five, count, second pass, run-all UC03 |
| UC04 Find a record by ID | AVL01-AVL10, STORE01 | 66, 15 and the missing ID with comparisons, invalid IDs, run-all UC04 |
| UC05 Show and evaluate a rule | RULE01-RULE12 | Sparse retention inspection, run-all UC05 (12 pairs) |
| UC06 Run C1-C4 | DOM01-DOM08 | PASS line per step, totals 4/4 |
| C1 Calculate content metrics | DOM01, DOM02 | Run-all C1 |
| C2 Detect changes | RULE07, DOM03, DOM04 | All 12 outcomes, run-all C2 |
| C3 Compare content groups | DOM05, DOM06 | Fractions, topic and format levels, run-all C3 |
| C4 Prioritize review | DOM07, DOM08 | Ranked list, record 151 lookup, bad picks, run-all C4 |
| UC07 Sort findings | SORT01-SORT10, DOM07 | Both algorithms and modes, run-all UC07 |
| UC08 Append a record | IMP08, IMP09, SORT08, SORT09 | Valid and duplicate appends, run-all UC08 |
| UC09 Export a findings report | INT02 | Default path, path with spaces, folder refused, run-all UC09 |
| UC10 Reset or reload | IMP02-IMP04 (state kept on failure) | Reset then self-load, run-all UC10 (reload twice) |
| UC11 Run all tests | The suite itself | Menu item 4, UC11, `test` exit code |
| UC12 Scalability experiment | SORT04, SORT08 | `experiment` with and without the million-record file |
| Extension | EXT01-EXT04, RULE11 | - |

## Known Issues

- **2 compiler warnings** (CS8625, `Tests/Findings/SortTests.cs` lines 144-145), from tests that pass `null` on purpose to check that the sorter rejects it. Harmless.
- **No automated test yet** for re-running the analysis on the same session without a reload, for the test runner's own pass/fail/skip totals, or for the traversal order of `timestamp_ties_and_out_of_order.json`.
- **Timings vary between runs** (the million-record load took 14.1 s on a previous run and 48.2 s on this one, with identical counts). The operation counts are the reliable comparison.

## Appendix: Menu Input Script (`cli-check.txt`)
 
This is the full content of `cli-check.txt`, the typed input for the scripted menu session in step 1. Each line is one thing a user would type at a prompt, and an empty line is pressing Enter. The table below explains what each group of inputs does.
 
| Inputs | What they do |
| --- | --- |
| `2`, `UC03` | Traverse records. No dataset is loaded yet, so the use case loads the sample from settings first |
| `2`, `UC04`, `66` | Find record 66 |
| `2`, `UC04`, `abc`, `0`, `15` | Two invalid IDs (each asks again), then find record 15 |
| `2`, `UC04`, `9223372036854775806` | Look up an ID that isn't there |
| `2`, `UC05`, `2`, `1` | Show and evaluate `C-retention-review` on `sparse-topic/sparse-format` |
| `2`, `UC02` | Import report for the sample |
| `1`, `…/mixed_invalid.json`, `2`, `UC02` | Load `mixed_invalid.json` and show its import report |
| `2`, `UC10`, `x` | Reset |
| `2`, `UC02` | With nothing loaded, the use case loads the sample again |
| `7`, `r` | Reload |
| `2`, `C1` / `2`, `C2` | Metrics and rule outcomes |
| `2`, `C3`, `1` / `2`, `C3`, `2` | Compare by topic/format, then by topic |
| `2`, `C4`, `9`, `abc`, `3` | Two invalid picks (each asks again), then review the sparse finding |
| `2`, `UC06`, `1` | Run C1-C4 in order, picking finding 1 in C4 |
| `1`, `…/empty.json`, then `C1`, `C2`, `C3`, `C4` | Load the empty dataset and run every domain use case on it |
| `7`, `x` | Reset |
| `5`, `2`, `impact` | Choose insertion sort and the `impact` ranking |
| `2`, `UC07`, Enter, Enter | Sort findings, keeping both current choices |
| `5`, `1`, `severity` | Back to merge sort and the `severity` ranking |
| `2`, `UC08`, Enter | Append the default file from settings (`append_valid.json`) |
| `2`, `UC08`, `…/append_duplicate.json` | Append a duplicate record |
| `2`, `UC02` | Import report, now including both appends |
| `2`, `UC09`, Enter | Export the report to the default path |
| `2`, `UC09`, `…/report test folder/my findings report.md` | Export to a path with spaces |
| `2`, `UC09`, `../out` | Export to a folder (refused) |
| `2`, `UC01`, `…/sample_verified.json` | Load the sample through UC01 |
| `2`, `UC11` | Run all tests |
| `3` | Run all use cases on a fresh workspace |
| `0` | Exit |
 
```text
2
UC03
2
UC04
66
2
UC04
abc
0
15
2
UC04
9223372036854775806
2
UC05
2
1
2
UC02
1
../data/Option_C_Creator_Content/fixtures/mixed_invalid.json
2
UC02
2
UC10
x
2
UC02
7
r
2
C1
2
C2
2
C3
1
2
C3
2
2
C4
9
abc
3
2
UC06
1
1
../data/Option_C_Creator_Content/fixtures/empty.json
2
C1
2
C2
2
C3
1
2
C4
7
x
5
2
impact
2
UC07
 
 
5
1
severity
2
UC08
 
2
UC08
../data/Option_C_Creator_Content/fixtures/append_duplicate.json
2
UC02
2
UC09
 
2
UC09
../out/report test folder/my findings report.md
2
UC09
../out
2
UC01
../data/Option_C_Creator_Content/sample_verified.json
2
UC11
3
0
```
