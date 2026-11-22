# PROG3330 Term Project: Creator Content Analyzer (Option C)

> [!NOTE]
> These are our working docs for the term project. The design report, the verification report and the README we hand in all get built from these. Anything I think we should decide together is in [Open questions](plan.md#open-questions), along with my current guess.

**What we're building:** a C# console app (.NET 10) that:

- loads the professor's creator-content JSON and validates it
- works out metrics for each topic/format group across two 25-day windows
- runs the three rule trees from the dataset's config
- ranks whatever it finds

Everything runs offline on the supplied pack. A web UI comes later and has to reuse the same application services, so nothing in the core is allowed to touch `Console`.

```mermaid
flowchart LR
F["Dataset JSON<br/>envelope, config, records"] --> L["Load + validate<br/>UC01, UC02"]
L --> S[("RecordList + AVL index<br/>UC03, UC04")]
S --> A["Metrics + rule trees<br/>C1, C2, C3"]
A --> K["Sorted Finding[]<br/>C4, UC07, UC09"]
```

Before writing any code, give [Things that can cost us marks](requirements.md#things-that-can-cost-us-marks) a read. A lot of it is easy to get wrong if you haven't seen it.

## Docs

| File | What's in it | Open it when |
| --- | --- | --- |
| [requirements.md](requirements.md) | What the app has to do: C1-C4, UC01-UC12, the menu, and what not to do | You're starting out or need a refresher |
| [data-and-rules.md](data-and-rules.md) | The data format, validation, formulas, rule trees, ranking and expected results | You're working on import, metrics or rules |
| [architecture.md](architecture.md) | Projects and layers, services, the domain model, data structures, patterns, SOLID | You're writing code or the design report |
| [engineering.md](engineering.md) | Setup, conventions, the test list, the performance experiment and the extension | You're setting up, testing or running the experiment |
| [plan.md](plan.md) | Timeline, workstreams, checklist, open questions and deliverables | Team meetings, picking up work, or putting the hand-in together |

## Dates

| Date | Checkpoint | What should be done |
| --- | --- | --- |
| Thu Nov 26 | Structural and behavioural patterns | Load slice, record list, AVL, rule trees and creators working on the sample |
| Thu Dec 3 | Integration | All use cases, run-all, the test suite, the extension and the experiment numbers |
| Thu Dec 10 | Final submission | ZIP built from a clean copy, reports filled in, handed in |

This is going to be pretty crunchy, since we're starting late and a lot of the technical work is front-loaded.

## Team Tricolour

| Name | Student ID | Role |
| --- | --- | --- |
| Aden Hirdes | 8829990 | Documentation, TBD |
| TBD | TBD | TBD |
| TBD | TBD | TBD |

## Dataset Pack

We're using the Option C pack, version `2026.11.20-v1`. The seed (`3330666`) is already set in the pack's config, so there's nothing for us to pick there.

The hand-in is a ZIP named `PROG3330_TermProject_TeamTricolour_OptionC.zip`. What goes in it is in [Deliverables](plan.md#deliverables).
