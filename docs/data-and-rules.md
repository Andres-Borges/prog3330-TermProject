# Data and Rules

The exact data we read, the rules we check it against, and the numbers that come out. Pretty much all of this comes straight from the professor's `schema.json` and `GUIDE.md`, plus the config inside the dataset.

- The rejection reason strings are copied from `expected_import_results.json`.
- The formulas come from `GUIDE.md`, and they match the numbers in `expected_sample.json`.

## Dataset Shape

A file is an envelope, and the records inside it are flat rows. Groups aren't in the file at all; they get worked out from the tags.

```mermaid
flowchart TB
  E["Envelope<br/>schemaVersion 1.0, option C,<br/>evaluationTimeUtc"] --> CF["Configuration<br/>windows, rule trees,<br/>ranking modes, rounding"]
  E --> RS["records[]<br/>one content item, one day"]
  RS --> G1["Group topic-0/format-0<br/>IDs 1 to 50"]
  RS --> G2["Group sparse-topic/sparse-format<br/>ID 151"]
  G1 --> W1["Baseline window<br/>Oct 1 to Oct 26, 25 rows"]
  G1 --> W2["Current window<br/>Oct 26 to Nov 20, 25 rows"]
  CF -. "windows decide which<br/>rows count where" .-> W1
```

## Envelope

Any problem here aborts the whole load, and the previous session is kept.

| Field | Rule |
| --- | --- |
| `schemaVersion` | Exactly `"1.0"` |
| `option` | Exactly `"C"` |
| `evaluationTimeUtc` | ISO 8601 UTC ending in `Z`. Supplied: `2026-11-20T00:00:00Z` |
| `configuration` | An object, checked as in [Configuration checks](#configuration-checks) |
| `records` | An array (can be empty) |
| Anything else | Not allowed (`additionalProperties: false`) |

I think "reject unknown version" means `schemaVersion`, not `datasetVersion`, since a new file from the instructor could easily have a different dataset version.

## Records

Option C only has one kind of record, `content-period`, which is one content item for one day. Every metric is a total for that day, never a running total, so adding days together is fine. The one exception is `durationSeconds`, which is the video's length. It only ever gets multiplied by `views`, never added up on its own.

| Field | JSON type | Rule |
| --- | --- | --- |
| `id` | integer | 1 to 9223372036854775807. Unique in the file and across appends |
| `timestampUtc` | string | ISO 8601 UTC ending in `Z`. Same as `periodStartUtc`, and before `evaluationTimeUtc` |
| `entityId` | string | Not empty. Not the group key |
| `kind` | string | `content-period` |
| `metrics.views` | integer | 0 or more |
| `metrics.likes`, `comments`, `shares` | integer | Each one between 0 and `views` (they can overlap) |
| `metrics.watchSeconds` | number | Between 0 and `views * durationSeconds` |
| `metrics.durationSeconds` | number | More than 0 |
| `tags.contentId`, `topic`, `format` | string | Not empty. The group key is `topic + "/" + format` |
| `tags.periodStartUtc` | string | Same instant as `timestampUtc` |
| `tags.periodEndUtc` | string | After `timestampUtc` (one day later in the pack) |
| `tags.cohort` | string | `baseline` or `current`, and it has to agree with the timestamp |

No extra properties anywhere: not in the record, its metrics or its tags. Missing optional values get left out, never filled with zeros. JSON can't hold `NaN` or `Infinity`, so "finite" only matters for values we build in code.

## Record Validation

Each record goes through these stages in order. A stage collects every reason it finds, and the record stops there if it has any (same as the instructor's generator). The one early exit is `unknown kind`, since the metric and tag names depend on the kind.

```mermaid
flowchart TD
  R["Raw record at index i"] --> S1{"1 Shape<br/>exactly the six fields?"}
  S1 -- no --> REJ["Rejected<br/>index + reasons"]
  S1 -- yes --> S2{"2 Fields<br/>id, timestamp, kind, entityId,<br/>metric and tag names"}
  S2 -- "any reason" --> REJ
  S2 -- ok --> S3{"3 Values<br/>numeric, not negative,<br/>whole counts"}
  S3 -- "any reason" --> REJ
  S3 -- ok --> S4{"4 Semantics<br/>cohort, evaluation time,<br/>watch time, interactions, period"}
  S4 -- "any reason" --> REJ
  S4 -- ok --> S5{"5 ID not already<br/>in the AVL index?"}
  S5 -- no --> REJ
  S5 -- yes --> ACC["Accepted<br/>RecordList + AVL"]
  classDef bad fill:#fee2e2,stroke:#b91c1c,color:#111827
  classDef good fill:#dcfce7,stroke:#15803d,color:#111827
  class REJ bad
  class ACC good
```

| Stage | Reason string | When |
| --- | --- | --- |
| 1 | `required record fields or unknown fields` | The record doesn't have exactly `id`, `timestampUtc`, `entityId`, `kind`, `metrics` and `tags` |
| 2 | `id must be positive Int64` | Not an integer, less than 1, or too big for a `long` |
| 2 | `invalid UTC timestamp` | Doesn't end in `Z`, or isn't a real date (`2026-02-30T25:00:00Z`) |
| 2 | `unknown kind` | Not `content-period`. Validation stops here |
| 2 | `empty entityId` | Empty, or not a string |
| 2 | `invalid metric fields` | A metric is missing, or there's an extra one |
| 2 | `invalid tag fields` | Not exactly the six tags, or a tag is empty or not a string |
| 3 | `non-numeric metric` | A metric isn't a JSON number |
| 3 | `negative metric` | A metric is below 0 |
| 3 | `non-integer count` | `views`, `likes`, `comments` or `shares` isn't a whole number. This reason is ours: `schema.json` says counts are integers, but the generator never checks |
| 4 | `unknown cohort` | Not `baseline` or `current` |
| 4 | `cohort/timestamp mismatch` | `baseline` but on or after the current window's start, or `current` but before it |
| 4 | `timestamp at or after evaluation` | `timestampUtc` is at or after `evaluationTimeUtc` |
| 4 | `invalid watch time` | `durationSeconds` is 0 or less, or `watchSeconds` is more than `views * durationSeconds` |
| 4 | `interactions exceed views` | Likes, comments or shares is more than views |
| 4 | `invalid period` | `periodStartUtc` isn't `timestampUtc`, `periodEndUtc` isn't after it, or either one doesn't parse |
| 5 | `duplicate id` | The ID was already accepted earlier in the file (or before the append) |

Timestamps can have whole or fractional seconds, but they have to be UTC with a trailing `Z`. Parse them with the invariant culture and compare them as `DateTime` (UTC), not as strings.

### Example: mixed_invalid.json

| Index | ID | What's wrong | Reason |
| --- | --- | --- | --- |
| 0 to 2 | 1, 2, 3 | Nothing | accepted |
| 3 | 1 | Same record as index 0 | `duplicate id` |
| 4 | 9001 | No `timestampUtc` | `required record fields or unknown fields` |
| 5 | 9002 | `kind: "unknown-kind"` | `unknown kind` |
| 6 | -1 | Negative ID | `id must be positive Int64` |
| 7 | 9004 | `2026-02-30T25:00:00Z` | `invalid UTC timestamp` |
| 8 | 9005 | `views: "not-a-number"` | `non-numeric metric` |
| 9 | 9006 | `metrics: {}` | `invalid metric fields` |
| 10 | 9007 | `entityId: ""` | `empty entityId` |

## Configuration Checks

Any failure here aborts the load. The config has 16 required keys, and 7 of them belong to other options (`featureRange`, `sensorRanges`, `sensorCadenceHours`, `staleAfterHours`, `sustainedIncreaseThreshold`, `dailyCompletenessMinimum`, `positiveClass`). We still require those and sanity-check them, then ignore them.

**General**

- All 16 keys are there, and nothing extra.
- `datasetVersion`, `grouping` and `priorityDefinition` are strings. `seed` and `positiveClass` are integers. `synthetic` is a boolean.
- `roundingDecimalPlaces` is a whole number, 0 or more (6 in the pack).

**Windows**

- `baseline` and `current` each have a valid UTC `startUtc` and `endUtc`, with start before end.
- The two windows don't overlap.
- `endpointConvention` is `start-inclusive,end-exclusive`.

**Keys for other options** (checked, then ignored)

- `featureRange` and each `sensorRanges` entry have finite values with `minimum <= maximum`.
- `sensorCadenceHours` is more than 0, and `staleAfterHours` is a whole number, 0 or more.
- The two thresholds are finite numbers.

**Rule trees**

- Each root has a unique, non-empty `id`, a `severity` from 1 to 3, and a `tree`. Nothing else.
- A group node has `type` `AND` or `OR` and a non-empty `children` array. Nothing else.
- A leaf node has:
  - a `type` that has a registered creator
  - a `metric` from the [metric list](#metrics)
  - an `operator` of `<`, `<=`, `>` or `>=`
  - a finite `threshold` (a whole number, 0 or more, for `MinimumSample`)
  - nothing else

**Ranking modes**

- Every key is a known field (`severity`, `priorityScore`, `affectedCount`, `timestampUtc`, `id`).
- Every direction is `ASC` or `DESC`. The one exception is `id`, which is always written `id ORDINAL ASC`.
- The last two keys are `timestampUtc` (either direction) and then `id ORDINAL ASC`. The assignment wants every mode to end with those tie-breakers, and since IDs are unique there are never any ties.

Cycles can't happen: JSON is a tree, and `AndRule`/`OrRule` only get children through their constructor. Thresholds don't have to match the supplied values.

## Groups, Windows and Time

- **Group key:** `tags.topic + "/" + tags.format`. Not `entityId`.
- **Windows include the start and exclude the end:** baseline is Oct 1 up to (not including) Oct 26, and current is Oct 26 up to Nov 20. That's 25 days each. A row stamped exactly `2026-10-26T00:00:00Z` is current.
- **A row lands in a window by its `timestampUtc` only.** Rows outside both windows still count in `allCount` and the supporting IDs. That's what the generator does, and there aren't any in our pack anyway.
- **Evaluation time is fixed** at `2026-11-20T00:00:00Z`, from the file. Nothing reads the machine clock.
- **File order has nothing to do with time order.** The record list keeps file order; windows only look at `timestampUtc`. A late record (appended later, or out of order in the file) counts in its window whenever the analysis runs again.

## Metrics

These are the names a rule can use as its `metric`, and exactly what `MetricContext.Get(name)` returns. **Plain names (`views`, `likes`, `retention`...) mean the current window.**

**Counts and totals.** These are never undefined (0 is a real value):

- `baselineCount`, `currentCount`: rows in each window
- `allCount`: all rows in the group, in or out of a window
- `views`, `likes`, `comments`, `shares`, `watchSeconds`: totals for the current window
- `baselineViews`: total views for the baseline window
- `affectedCount`: same as `views`

**Rates and changes.** These can be undefined:

| Metric | Formula | Undefined when |
| --- | --- | --- |
| `engagementRate` | (likes + comments + shares) / views | Current views are 0 |
| `baselineEngagementRate` | Same, for the baseline window | Baseline views are 0 |
| `retention` | watchSeconds / exposure | Current exposure is 0 |
| `baselineRetention` | Same, for the baseline window | Baseline exposure is 0 |
| `viewsChange` | (views - baselineViews) / baselineViews | Baseline views are 0 |
| `engagementChange` | (engagementRate - baselineEngagementRate) / baselineEngagementRate | Either rate is undefined, or the baseline rate is 0 |
| `retentionChange` | retention - baselineRetention | Either one is undefined |

Every name in the formulas is a total for the window. Exposure is `views * durationSeconds`, worked out for each row and then added up.

**Priority score.** `priorityScore` = 100 * the largest of abs(`viewsChange`), abs(`engagementChange`) and 1 - `retention`. Any part that's undefined counts as 0, so the score itself is never undefined.

- **Never average row percentages.** Add up the numerators, add up the denominators, divide once.
- **Relative change vs rate difference:** `viewsChange` 0.25 means +25%, but `retentionChange` 0.25 means +25 percentage points. The output should label them that way.
- **Undefined is `null`, not 0.** A leaf that needs an undefined metric returns `InsufficientData`.
- A group with only baseline rows has `views = 0`, so `viewsChange = -1` (defined), but every current rate is undefined. Good edge case for the tests.

### Worked Example: topic-0/format-0

| | Baseline (25 rows) | Current (25 rows) |
| --- | --- | --- |
| Views | 2,750 | 7,748 |
| Likes + comments + shares | 208 + 25 + 25 = 258 | 75 + 75 + 75 = 225 |
| Engagement rate | 258 / 2,750 = 0.093818 | 225 / 7,748 = 0.029040 |
| Watch seconds | 247,500 | 232,440 |
| Exposure (views * 120) | 330,000 | 929,760 |
| Retention | 0.75 | 0.25 |

- `viewsChange` = (7,748 - 2,750) / 2,750 = **1.817455** (+181.7%)
- `engagementChange` = (0.029040 - 0.093818) / 0.093818 = **-0.690468** (-69.0%), using the unrounded rates
- `retentionChange` = 0.25 - 0.75 = **-0.5** (-50 percentage points)
- `priorityScore` = 100 * max(1.817455, 0.690468, 0.75) = **181.745455**
- `affectedCount` = **7,748**

The sparse group (`sparse-topic/sparse-format`, just record 151) is the other useful one: views 316, engagement 9 / 316 = 0.028481, retention 0.25, and no baseline at all. So every baseline rate and every change is undefined, and `priorityScore` = 100 * max(0, 0, 0.75) = 75.

## Rules

### Leaf Types

Every leaf has a `type`, `metric`, `operator` and `threshold`. If the metric is undefined, every leaf returns `InsufficientData`. Otherwise it compares the **unrounded** value with the threshold:

| Type | How the pack uses it | Met | Not met |
| --- | --- | --- | --- |
| `MinimumSample` | `currentCount >= 5`, `baselineCount >= 5`, `views >= 100` | Match | **InsufficientData** |
| `ViewGrowth` | `viewsChange > 0.5` | Match | NoMatch |
| `EngagementDecline` | `engagementChange < -0.25` | Match | NoMatch |
| `LowEngagement` | `engagementRate < 0.03` | Match | NoMatch |
| `LowRetention` | `retention < 0.4` | Match | NoMatch |
| `RetentionDecline` | `retentionChange < -0.2` | Match | NoMatch |
| `MinimumAffectedVolume` (extension) | `affectedCount >= 5` | Match | NoMatch |

`MinimumSample` is the only "enough data?" leaf, and it never says `NoMatch`. The extension leaf looks similar, but it's a normal comparison leaf: the generator works out `extension_expected.json` as `Match` if `affectedCount >= 5`, otherwise `NoMatch`.

Boundaries from `rule_boundaries.json` (`value > 0.5`): 0.49 is NoMatch, 0.5 is NoMatch, 0.51 is Match, and null is InsufficientData.

### AND and OR

- **AND:** any child `NoMatch` makes it `NoMatch`. All children `Match` makes it `Match`. Anything else is `InsufficientData`.
- **OR:** any child `Match` makes it `Match`. All children `NoMatch` makes it `NoMatch`. Anything else is `InsufficientData`.

| AND | Match | NoMatch | Insufficient |
| --- | --- | --- | --- |
| **Match** | Match | NoMatch | Insufficient |
| **NoMatch** | NoMatch | NoMatch | NoMatch |
| **Insufficient** | Insufficient | NoMatch | Insufficient |

| OR | Match | NoMatch | Insufficient |
| --- | --- | --- | --- |
| **Match** | Match | Match | Match |
| **NoMatch** | Match | NoMatch | Insufficient |
| **Insufficient** | Match | Insufficient | Insufficient |

Evaluate every child even after the answer is known, so UC05 can show the whole tree. Empty groups get rejected when the config loads.

### The Three Rule Trees

The three roots from `configuration.ruleTrees`. Two of them have both AND and OR groups, with a group below the root, which covers the assignment's "at least one nested tree with both". Purple is a group, yellow is an "enough data?" leaf, and blue is a comparison leaf.

**`C-engagement-decline`**, severity 3

```mermaid
flowchart TD
  R(["C-engagement-decline<br/>severity 3"]) --> A1{{"AND"}}
  A1 --> L1["MinimumSample<br/>currentCount >= 5"]
  A1 --> L2["MinimumSample<br/>baselineCount >= 5"]
  A1 --> O1{{"OR"}}
  O1 --> L3["EngagementDecline<br/>engagementChange < -0.25"]
  O1 --> A2{{"AND"}}
  A2 --> L4["LowEngagement<br/>engagementRate < 0.03"]
  A2 --> L5["MinimumSample<br/>views >= 100"]
  classDef grp fill:#ede9fe,stroke:#6d28d9,color:#111827
  classDef suff fill:#fef3c7,stroke:#b45309,color:#111827
  classDef cmp fill:#dbeafe,stroke:#1e40af,color:#111827
  class A1,O1,A2 grp
  class L1,L2,L5 suff
  class L3,L4 cmp
```

**`C-retention-review`**, severity 2

```mermaid
flowchart TD
  R(["C-retention-review<br/>severity 2"]) --> O1{{"OR"}}
  O1 --> A1{{"AND"}}
  O1 --> A2{{"AND"}}
  A1 --> L1["LowRetention<br/>retention < 0.4"]
  A1 --> L2["MinimumSample<br/>views >= 100"]
  A2 --> L3["RetentionDecline<br/>retentionChange < -0.2"]
  A2 --> L4["MinimumSample<br/>currentCount >= 5"]
  A2 --> L5["MinimumSample<br/>baselineCount >= 5"]
  classDef grp fill:#ede9fe,stroke:#6d28d9,color:#111827
  classDef suff fill:#fef3c7,stroke:#b45309,color:#111827
  classDef cmp fill:#dbeafe,stroke:#1e40af,color:#111827
  class O1,A1,A2 grp
  class L2,L4,L5 suff
  class L1,L3 cmp
```

**`C-view-growth`**, severity 1

```mermaid
flowchart TD
  R(["C-view-growth<br/>severity 1"]) --> A1{{"AND"}}
  A1 --> L1["MinimumSample<br/>currentCount >= 5"]
  A1 --> L2["MinimumSample<br/>baselineCount >= 5"]
  A1 --> L3["ViewGrowth<br/>viewsChange > 0.5"]
  classDef grp fill:#ede9fe,stroke:#6d28d9,color:#111827
  classDef suff fill:#fef3c7,stroke:#b45309,color:#111827
  classDef cmp fill:#dbeafe,stroke:#1e40af,color:#111827
  class A1 grp
  class L1,L2 suff
  class L3 cmp
```

### Sample Outcomes

| Group | engagement-decline | retention-review | view-growth |
| --- | --- | --- | --- |
| `sparse-topic/sparse-format` | InsufficientData | **Match** | InsufficientData |
| `topic-0/format-0` | **Match** | **Match** | **Match** |
| `topic-1/format-1` | NoMatch | NoMatch | NoMatch |
| `topic-2/format-0` | NoMatch | NoMatch | NoMatch |

The sparse group is the interesting one. In `C-engagement-decline`, its OR branch actually matches (engagement 0.028481 < 0.03 with 316 views), but the two `MinimumSample` leaves are `InsufficientData` (1 current row, 0 baseline rows), so the root AND is `InsufficientData`. In `C-retention-review`, the first AND only needs views, so it matches.

## Findings

One finding for each root that comes out `Match` for a group.

| Field | Value |
| --- | --- |
| `id` | `ruleId + "\|" + groupKey`, e.g. `C-view-growth\|topic-0/format-0` |
| `ruleId` | The root's ID |
| `entityId` | The group key |
| `timestampUtc` | `evaluationTimeUtc` |
| `severity` | The root's severity: 3 high, 2 medium, 1 informational |
| `priorityScore` | The group's `priorityScore`, rounded to 6 decimals |
| `affectedCount` | The group's current views |
| `explanation` | Our own wording. Has to name the rule and the metric values that matched |
| `supportingRecordIds` | Every record ID in the group, both windows, in increasing order |

`priorityScore` and `affectedCount` belong to the group, so every finding for one group shares them. That's why the ranking modes need more keys after them.

## Ranking Modes

Read from `configuration.rankingModes`. A `FindingRanking` comparer gets built from each mode's list of keys. Picking the algorithm (merge or insertion) is a separate setting.

| Mode | Sorted by, in order |
| --- | --- |
| `severity` | severity (high first), priorityScore (high first), timestampUtc (newest first), id (ordinal, A to Z) |
| `impact` | affectedCount (high first), severity (high first), timestampUtc (newest first), id (ordinal, A to Z) |

The ID key uses `string.CompareOrdinal`, so there are never ties and both sorters give identical results. In the 10,000-finding sorting fixture, every finding shares its severity, priority and timestamp with at least one other (there are only 2,550 distinct combinations), so the ID tie-break decides a big part of the order.

Sample order:

| # | `severity` mode | `impact` mode |
| --- | --- | --- |
| 1 | `C-engagement-decline\|topic-0/format-0` | `C-engagement-decline\|topic-0/format-0` |
| 2 | `C-retention-review\|topic-0/format-0` | `C-retention-review\|topic-0/format-0` |
| 3 | `C-retention-review\|sparse-topic/sparse-format` | `C-view-growth\|topic-0/format-0` |
| 4 | `C-view-growth\|topic-0/format-0` | `C-retention-review\|sparse-topic/sparse-format` |

## Rounding

- `Math.Round(value, roundingDecimalPlaces, MidpointRounding.ToEven)`, with `roundingDecimalPlaces` from the config (6).
- Round for display, and round `priorityScore` before it gets stored on a finding (so ranking uses the rounded score).
- Never round before a threshold comparison.

## Expected Results on the Sample

From `expected_sample.json`, for the verification report and the tests. Rule outcomes are in [Sample outcomes](#sample-outcomes), and finding order is in [Ranking modes](#ranking-modes).

### Import, Lookup and Iterator

| Check | Expected |
| --- | --- |
| Accepted / rejected | 151 / 0 |
| Find 66 | found |
| Find 15 | found |
| Find 9223372036854775806 | not found |
| Iterator count | 151 |
| Iterator first five | 66, 75, 124, 9, 149 |
| Iterator last five | 5, 52, 27, 143, 15 |
| Iterator full order | same as `iteratorOrder` |

Not in the answer file, but from our own AVL check (see [AVL index](architecture.md#avl-index)): height 8, and the three lookups take 4, 8 and 7 key comparisons.

### Domain Metrics (C1)

DOM01 checks all of these.

| Metric | `sparse-topic/sparse-format` | `topic-0/format-0` | `topic-1/format-1` | `topic-2/format-0` |
| --- | --- | --- | --- | --- |
| baselineCount | 0 | 25 | 25 | 25 |
| currentCount | 1 | 25 | 25 | 25 |
| allCount | 1 | 50 | 50 | 50 |
| views | 316 | 7,748 | 2,721 | 2,730 |
| baselineViews | 0 | 2,750 | 2,763 | 2,720 |
| likes | 3 | 75 | 206 | 209 |
| comments | 3 | 75 | 25 | 25 |
| shares | 3 | 75 | 25 | 25 |
| watchSeconds | 9,480 | 232,440 | 244,890 | 245,700 |
| engagementRate | 0.028481 | 0.029040 | 0.094083 | 0.094872 |
| baselineEngagementRate | undefined | 0.093818 | 0.093377 | 0.094485 |
| retention | 0.25 | 0.25 | 0.75 | 0.75 |
| baselineRetention | undefined | 0.75 | 0.75 | 0.75 |
| viewsChange | undefined | 1.817455 | -0.015201 | 0.003676 |
| engagementChange | undefined | -0.690468 | 0.007564 | 0.004091 |
| retentionChange | undefined | -0.5 | 0.0 | 0.0 |
| priorityScore | 75.0 | 181.745455 | 25.0 | 25.0 |
| affectedCount | 316 | 7,748 | 2,721 | 2,730 |
| supportingRecordIds | 151 | 1 to 50 | 51 to 100 | 101 to 150 |

## Fixtures

The small files in `fixtures/`, plus the sample. Each one tests one thing.

| File | Tests | Expected |
| --- | --- | --- |
| `sample_verified.json` | Everything (151 records) | The values in `expected_sample.json` (above) |
| `mixed_invalid.json` | Record rejections | 3 accepted (1, 2, 3), 8 rejected at indexes 3 to 10 ([example above](#example-mixed_invalidjson)) |
| `empty.json` | Empty but valid file | 0 accepted, 0 rejected, "empty or insufficient data" |
| `malformed.json` | Broken JSON | Load aborted, previous state kept |
| `invalid_envelope.json` | `schemaVersion: "99"` | Load aborted, previous state kept |
| `invalid_configuration.json` | An AND with no children | Load aborted, previous state kept |
| `append_valid.json` | Appending a new ID (2000000001) | 1 accepted, 152 records, findings unchanged |
| `append_duplicate.json` | Appending an ID that's already there (66) | 0 accepted, 1 rejected (`duplicate id`), nothing changed |
| `timestamp_ties_and_out_of_order.json` | File order with timestamp ties | Iterator order 26, 1, 51, 2, 52 |
| `rule_boundaries.json` | Exact boundaries and three-valued AND/OR | 0.49 NoMatch, 0.5 NoMatch, 0.51 Match, null InsufficientData, plus 4 AND/OR cases listed in the file |
| `extension*.json` | The new leaf rule | All four groups `Match` (`extension_expected.json`) |

Experiment files (not datasets you'd load in the menu):

- **`fixtures/lookup_queries.json`:** the IDs to look up at each size, `[1, n/2, n, n+1, 9223372036854775806]`. The first three are found, the last two aren't, at every size.
- **`scale/data_{100,1000,10000}_{increasing,shuffled}.json`:** datasets with IDs 1 to N, in increasing or shuffled order.
- **`sorting/`:** finding arrays to sort. The result has to match `expected_order_{n}.json` exactly, in both modes, with both algorithms. With `updates.json`, the first finding after the append is `finding-new`, and after the update it's `finding-00001`.

> [!NOTE]
> **Two easy things to miss in the pack**
> - `extension.json` is byte-for-byte the same file as `sample_verified.json` (same SHA-256 in `manifest.json`). The new rule comes from `extension_rule.json`, not from the dataset's config.
> - The scale files reuse IDs 1 to N, and the `sorting/` files are plain arrays of findings, not envelopes. Never load two scale files into one session, and never import a sorting file as a dataset.
