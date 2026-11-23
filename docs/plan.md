# Plan

Who does what and when, what's still undecided, and what we hand in.

## Timeline

<!-- TODO: Write out ideal checkpoints/timeline dates -->

## Workstreams

This is the split the pack's README suggests. We should assign owners as soon as possible. Since there are three of us and four workstreams, my suggestion is that one person takes both 3 and 4, since I think those are the lightest.

| # | Workstream | Tests | Owner |
| --- | --- | --- | --- |
| 1 | Import and validation | TODO | Andres |
| 2 | Domain calculations and rules | TODO | Aden |
| 3 | Data structures and lookup | TODO | Jess |
| 4 | Sorting, CLI and experiment | TODO | Everyone |

What each one owns:

1. **Import and validation:** `JsonDatasetReader`, the three validators, `DatasetService` (load, append, reset), `PathResolver`, `MarkdownReportWriter`
2. **Domain calculations and rules:** `GroupAggregator`, `MetricContext`, the rule Composite, creators, `RuleTreeBuilder`, `AnalysisService`, the C1-C4 services, and the extension
3. **Data structures and lookup:** `RecordList` and its iterator, `AvlIndex`, `RecordStore`, `LookupService`
4. **Sorting, CLI and experiment:** `Finding`, `FindingsArray`, the sorters, `FindingRanking`, menus, presenters, `UseCaseRunner`, the test runner, `ExperimentService`

**Shared contracts:** these should get merged as stubs on day one, so every workstream can build against them without waiting on anyone else: `ContentRecord` (with its metrics and tags), `IRecordSource`, `IRecordIndex`, `MetricContext`, `IRule`, `RuleResult`, `Outcome`, `Finding`, `FindingSorter`, `IFindingsView`, `IDatasetReader`, `IReportWriter`, `TestCase`.

## Checklist

<!-- TODO: Write out the by-week checklist for the next three weeks -->

## Definition of Done

A piece of work is done when:

- It's merged to `main`
- Its tests are in the catalogue and pass from the menu
- Nothing from [Banned in assessed code](requirements.md#banned-in-assessed-code) shows up in it

The project as a whole is done when the reports are written and the ZIP is handed in.

## Open Questions

<!-- Finish writing out the questions I had for everyone for each part of this, like how we're handling the one million record file because of its size. -->

## Deliverables

What the assignment wants in the ZIP.

| Deliverable | Source | Status |
| --- | --- | --- |
| README | Repo root | Draft |
| Design report | requirements.md, data-and-rules.md and architecture.md (use cases, architecture, UML, sequence diagram, SOLID, trade-offs, schema mapping) | In progress |
| Verification report | Expected values are in [data-and-rules.md](data-and-rules.md#expected-results-on-the-sample) | To do |
| Extension evidence | The change log in [Extension exercise](engineering.md#extension-exercise) | Planning |
| Contribution record | Template goes in [Contribution record](#contribution-record) below | To do |
| Assistance statement | AI usage disclosure | Not started |

### Repo README

<!-- TODO: Finish this section -->

### Verification Report

<!-- TODO: Finish this section -->

### Contribution Record

<!-- TODO: Finish this section -->

### Assistance Statement

<!-- TODO: Finish this section -->
