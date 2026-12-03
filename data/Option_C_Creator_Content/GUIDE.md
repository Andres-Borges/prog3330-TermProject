# Option C: Creator Content Performance Analyzer

**Instructor dataset pack · 2026.11.20-v1 · Synthetic**

## Start here

1. Extract this ZIP. Read `GUIDE.md` and `schema.json`.
2. Load `sample_verified.json` (151 accepted records); compare against `expected_sample.json`.
3. Exercise import failures in `fixtures/`; use a disposable analysis state for tests.
4. Use `scale/` at 100, 1,000 and 10,000 records, comparing shuffled and increasing IDs.
5. Load `data_1000000_shuffled.json` for the million-record test. Each object in `records` is one row.
6. Use `sorting/` for the separate 100 / 1,000 / 10,000 finding experiment. Do not run insertion sort on one million findings as a required test.

The top-level JSON is a single UTF-8 document, with one record object per physical line in the scale files. It is NOT JSONL. Do not treat the header and footer as records. JSON input is mandatory in the syllabus; CSV is optional and is not included. No network, account, external data source or generator execution is needed to use the supplied files.

All observations, people, teams, regions and organizations are fictional. These are educational test inputs, not representative real-world distributions or official health/environment thresholds. Each option has its own one-million-record file, supporting all four domain use cases for that option. Secondary record kinds are included in that total; each kind is not separately one million rows.

## Common contract

Schema version `1.0`, dataset version `2026.11.20-v1`; fixed seed `3330666`. Mandatory record fields: positive Int64 `id`, UTC `timestampUtc`, nonempty `entityId`, `kind`, numeric `metrics`, and string `tags`. Missing optional measurements are omitted, never zero-filled. JSON null, NaN and Infinity are not stored as numeric input. The answer file uses null for an undefined metric.

IDs are unique within a dataset, not across different alternative scale files. Load/reset between sizes; do not concatenate them. `sample_verified.json` is an independently curated small fixture with one sparse group. The scale files use IDs 1..N and are alternative samples. A full dataset represents a single simulation run. Use record IDs for evidence retrieval. Do not use source row numbers as record IDs.

Import rejects a malformed record, keeps the first valid instance of an ID, and reports its zero-based records-array index and reasons. Malformed JSON, invalid envelope/schema version, or invalid configuration aborts the entire load and preserves previous state. An empty valid dataset is permitted. Schema validation is supplemented by the semantic constraints below; values deliberately marked as domain quality problems in D/F are accepted records.

Configuration validation: require every field listed in `schema.json`; reject unknown option/version, absent/invalid UTC endpoints, nonpositive window length, overlapping windows, noninteger/negative count thresholds, nonnumeric/nonfinite thresholds, unknown leaf types/metrics/operators, duplicate rule IDs, severity outside 1..3, empty AND/OR children, malformed/cyclic rule trees, invalid feature/sensor ranges, unknown ranking mode, and nonpositive sensor cadence. Leaf fields are `type`, `metric`, `operator`, `threshold`; group fields are `type`, `children`; each root has `id`, `severity`, `tree`. Supported leaf names are those in the supplied option configuration plus the separately specified extension. Configuration is configurable: do not require every threshold to equal the supplied value.

Time windows are [start, end): baseline October 1–26, 2026; current October 26–November 20, 2026. Both contain 25 days. Evaluation is fixed at November 20, 2026 00:00:00 UTC. Analytical cohorts follow timestamps; the cohort tag must agree. Historical F readings can precede the baseline; they contribute to latest-reading/staleness, not window means. File order is intentionally unrelated to timestamp order. Late observations in a selected window participate when analysis is rerun. Do not read the machine clock.

Compute rates using summed numerators / summed denominators, not unweighted averages of row percentages. Division by zero and absent baseline mean yield an undefined metric and `InsufficientData` for a leaf that needs it. Evaluate thresholds on unrounded values; round displayed metrics and finding priority scores to six decimal places (midpoint to even). Compare expected numeric results with absolute tolerance 0.000001. A fractional change of 0.25 is 25%; a rate difference of 0.25 is 25 percentage points.

AND: NoMatch if any child is NoMatch; Match if all are Match; otherwise InsufficientData. OR: Match if any child is Match; NoMatch if all are NoMatch; otherwise InsufficientData. MinimumSample is a sufficiency leaf: it returns Match when the count meets the minimum, otherwise InsufficientData, including when the count is absent. Other comparison leaves return NoMatch when their known value fails the comparison. Keep every root result visible even when it emits no finding. Some rule types do not apply to every record kind: their metric is undefined in that group.

For each matching root and group, emit one finding. ID = root rule ID + `|` + analysis group key. `entityId` is that group key; `timestampUtc` is evaluation time. Severity is the root's fixed educational score: 3 high, 2 medium, 1 informational. `supportingRecordIds` contains the group's IDs in increasing order, including baseline evidence; explanations may use different wording but must identify the matching rule and its metrics. `affectedCount` is current group count except A uses current matches or attempts, B unique sessions, C views, E observed nonmissing days. Sorting modes are supplied in configuration; compare IDs using ordinal comparison, independent of locale. Rebuild deterministically so reruns do not duplicate findings.

## Test fixtures

`fixtures/mixed_invalid.json`: 3 accepted, 8 rejected. `expected_import_results.json` gives indexes and reasons. `empty.json` is valid. `malformed.json`, `invalid_envelope.json`, and `invalid_configuration.json` abort the load. `append_valid.json` supplies one new ID; `append_duplicate.json` targets the verified sample. `timestamp_ties_and_out_of_order.json` exercises stable file traversal. `rule_boundaries.json` supplies exact boundary and three-valued logic checks. Extension files specify a new volume leaf and its expected outcomes without implementing the student application.

`sorting/` contains ordinary finding arrays, NOT dataset envelopes. They are inputs to the sorting benchmark, not domain import. `expected_order_*` contains complete expected finding-ID orders for both ranking modes; `updates.json` exercises append and priority changes. Supporting IDs in these sorting fixtures are opaque benchmark references, not assertions that all belong to the small sample.

## Reproduction and performance

The supplied Python generator uses only the standard library (Python 3.10+). From an extracted pack, run `python build_datasets.py --options A --rows 1000000 --out regenerated` (replace A with your option). It writes ready-to-load files and verifies them. The generator and expected-answer calculation are instructor tooling; they are not the required C# implementation or a substitute for student tests.

ZIPs are much smaller than extracted JSON; ensure sufficient disk space. At one million records, object-based JSON deserialization and an AVL tree may require several GB of RAM. Record actual memory/time limits; students are not assigned a universal speed threshold. Use the smaller files for correctness first, avoid printing every row, and time loading separately from algorithms. An input stream or System.Text.Json can be used; no custom JSON parser is expected.

SHA-256 and exact counts are in `manifest.json`; verification details are in `validation_report.json`. Synthetic data created for this course; no third-party source data was copied. Permission is granted to use, modify and redistribute these generated fixtures and generator for teaching, assessment and testing. Course academic-integrity rules still govern student work.


## Data dictionary

| Record kind | Numeric metrics | String tags |
|---|---|---|
| content-period | views, likes, comments, shares, watchSeconds, durationSeconds | contentId, topic, format, periodStartUtc, periodEndUtc, cohort |

A trailing ? marks an optional metric; it is not part of the field name. Counts are nonnegative integers. Flags/classes are 0 or 1. Other metrics are finite JSON numbers. Record and tag properties not in the schema are rejected. See formulas below for units and further cross-field constraints.

## Domain definitions and use-case mapping

Grain: one content item per nonoverlapping one-day reporting period. Metrics are PERIOD TOTALS, never cumulative snapshots. Each contentId keeps its topic/format and duration (120 seconds). No watch-time loops: 0 <= watchSeconds <= views*durationSeconds. Likes/comments/shares each lie within 0..views; counts may overlap across interaction types. Group by topic/format. views = sum views; engagementRate = (likes+comments+shares)/views; retention = sum watchSeconds / sum(views*durationSeconds). Growth and engagementChange are relative changes against the baseline; retentionChange is current minus baseline retention (percentage-point difference). C1 reports totals/rates; C2 detects growth, engagement decline and low retention; C3 compares equal windows and groups; C4 ranks and retrieves supporting records. Priority = 100 * max(|viewsChange|, |engagementChange|, 1-retention); missing components contribute zero.

## Rule configurations

The complete runnable configuration is embedded in every dataset. `expected_sample.json` lists the aggregate context, three-valued result of every root in every group, supporting record IDs, and full ordered findings. `baselineCount` and `currentCount` count rows unless a domain-specific exception is stated above. Additional count/denominator fields are named in each metric context.

## Lookup benchmark queries

Use `fixtures/lookup_queries.json` for identical existing and missing ID queries at every supplied scale size, with either insertion order. Each dataset size has its own expected found/not-found results.
