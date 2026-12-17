# Creator Content Analyzer — Option C

## PROG3330 Term Project

**Course:** Software Design Principles & Patterns  
**Professor:** Pedro Da Silva E Souza Miranda  
**Team:** Tricolour (Group 5)

## Team Members

| Member | Responsibilities |
|---|---|
| Andres Borges | Import and validation, CLI, reporting and scalability experiment |
| Aden Hirdes | Domain calculations, rules and sorting |
| Jess Nguyen | Data structures, Iterator, AVL index, record storage and lookup |

## Project Overview

The Creator Content Analyzer is a C# console application developed to analyze content performance using the dataset provided for Option C.

The application imports and validates JSON records, compares baseline and current content performance, and generates findings based on configurable rules.

Users can review and sort findings, search for individual records, append new records, generate reports and run performance experiments.

The project also demonstrates the use of custom data structures, algorithms, design patterns and SOLID principles covered throughout the course.

### Main Features

- Import and validate JSON datasets.
- Traverse accepted records in their original file order using a custom Iterator.
- Search for records using AVL lookup and linear search.
- Calculate content performance metrics.
- Evaluate rules and generate findings.
- Sort findings using merge sort and insertion sort.
- Append new records while rejecting duplicate IDs.
- Generate Markdown reports.
- Run automated tests and scalability experiments.

## Requirements

- .NET 10 SDK
- Visual Studio 2026 or another editor that supports C#
- Git (if cloning the repository)
- Instructor-provided Option C dataset pack

To check the installed .NET SDK:

```powershell
dotnet --version
```

## Getting Started

Download and extract the submitted project ZIP file, or clone
the GitHub repository.

Open a terminal in the project root and navigate to the
solution folder:

```powershell
cd PROG3330_TermProject_TeamTricolour_OptionC
```

All commands below should be executed from this folde

### Build the Solution

```powershell
dotnet build
```

The solution can also be opened and built directly in Visual Studio.

### Run the Application

```powershell
dotnet run --project Cli
```

This opens the interactive console menu.

### Run the Automated Tests

```powershell
dotnet run --project Tests
```

Alternatively, run the tests through the CLI:

```powershell
dotnet run --project Cli -- test
```

The project uses a custom test runner instead of `dotnet test`.

The runner displays the result of each test, followed by the total number of passed, failed and skipped tests.

The final team verification reported:

- 77 passed
- 0 failed
- 0 skipped

### Run All Use Cases

```powershell
dotnet run --project Cli -- run-all
```

This runs the demonstration scenarios without having to select each use case manually.

### Run the Scalability Experiment

```powershell
dotnet run --project Cli -- experiment
```

The experiment compares:

- AVL lookup against linear search.
- Merge sort against insertion sort.

It measures execution time, key comparisons, AVL tree height and sorting operations. It also checks whether the results match the expected values.

The experiment results are saved in `out/experiment.md`.

## Main Menu

| Option | Description |
|---|---|
| 1 | Set and load a dataset |
| 2 | Run an individual use case |
| 3 | Run all use cases |
| 4 | Run all automated tests |
| 5 | Choose sorting algorithm and ranking |
| 6 | Run the scalability experiment |
| 7 | Reset or reload the dataset |
| 0 | Exit the application |

### Quick Demo

1. Run the CLI application.
2. Select option `1` to load a dataset.
3. Load the supplied `sample_verified.json` dataset.
4. Select option `2` and enter `UC03` to traverse the accepted records.
5. Run `UC04` and enter record ID `66` or `15` to compare AVL lookup with linear search.
6. Run `UC06` to review the analysis results.
7. Run `UC08` to append additional records.
8. Select option `4` to run the automated tests.
9. Select option `6` to run the scalability experiment.

The verified sample dataset should initially contain 151 accepted records, 0 rejected records and 4 findings.

## Use Cases

| Use Case | Description |
|---|---|
| UC01 | Set and load a dataset |
| UC02 | Validate records |
| UC03 | Traverse accepted records using the custom Iterator |
| UC04 | Find a record by ID |
| UC08 | Append records and reject duplicates |
| UC11 | Run automated tests |
| UC12 | Run the scalability experiment |

The application also supports content analysis, rule evaluation, sorting and report generation.

For the complete use-case descriptions and verification results, see the design and verification reports.

## Command-Line Arguments

The application supports running operations directly from the command line.

| Argument | Description |
|---|---|
| No argument | Opens the interactive menu |
| `test` | Runs all automated tests |
| `run-all` | Runs all demonstration scenarios |
| `experiment` | Runs the scalability experiment |
| `--settings <path>` | Uses a specified settings file |

For example, to run all use cases with a specified settings file:

```powershell
dotnet run --project Cli -- --settings ../cca.settings.json run-all
```

The `--` separates the arguments for `dotnet run` from the arguments passed to our application.

## Configuration

The main configuration file is `cca.settings.json`, located in the repository root.

This file allows users to configure dataset locations, demonstration fixtures, experiment sizes and output paths without changing the source code.

| Setting | Purpose |
|---|---|
| `packRoot` | Location of the Option C dataset pack |
| `demo` | Dataset and fixtures used by the demonstration |
| `experiment.sizes` | Dataset sizes used in the experiment |
| `experiment.insertionOrders` | Increasing and shuffled insertion orders |
| `experiment.warmupRuns` | Number of warm-up runs |
| `experiment.measuredRuns` | Number of measured runs |
| `experiment.millionFile` | One-million-record dataset file |
| `output.reportFile` | Generated findings report location |
| `output.experimentFile` | Generated experiment report location |

The default scalability experiment uses datasets containing 100, 1,000 and 10,000 records.

Each experiment includes one warm-up run and three measured runs, with the median execution time reported.

## Dataset Setup

The Option C dataset pack is located in:

```text
data/Option_C_Creator_Content/
```

Most of the required datasets and fixtures are already included in the repository.

These include:

- Verified sample dataset.
- Invalid record fixtures.
- Empty dataset fixtures.
- Valid and duplicate append fixtures.
- Lookup queries.
- Scalability datasets.
- Expected results and checksums.

The original dataset files should not be modified because they are used to verify the expected results.

### One-Million-Record Dataset

The file `data_1000000_shuffled.json` is not included in the GitHub repository because it is approximately 381 MB, which exceeds GitHub's regular file size limit. Note that it is included in the submitted ZIP file. The steps below are for getting the file if cloning the repository directly.

To run the million-record experiment:

1. Download the original dataset pack on eConestoga.
2. Extract the dataset pack.
3. Locate `data_1000000_shuffled.json`.
4. Copy the file into:

```text
data/Option_C_Creator_Content/
```

The expected file location is:

```text
data/Option_C_Creator_Content/data_1000000_shuffled.json
```

To verify the file, run the following command from the repository root:

```powershell
Get-FileHash data/Option_C_Creator_Content/data_1000000_shuffled.json -Algorithm SHA256
```

Compare the result with the checksum provided in the original dataset pack.

The million-record file is excluded through `.gitignore` and not committed to GitHub.

The regular automated tests do not require this file. If the file is missing, the million-record portion of the experiment is skipped.

## Project Structure

```text
prog3330-TermProject/
│
├── data/
│   └── Option_C_Creator_Content/
│
├── docs/
├── out/
├── cca.settings.json
├── design-report.md
├── verification-report.md
├── README.md
│
└── PROG3330_TermProject_TeamTricolour_OptionC/
    ├── Domain/
    ├── Application/
    ├── Infrastructure/
    ├── Cli/
    └── Tests/
```

### Project Responsibilities

| Project | Responsibility |
|---|---|
| Domain | Record models, custom data structures, calculations, rules and sorting |
| Application | Application services and use-case logic |
| Infrastructure | JSON reading, settings, file paths and report writing |
| Cli | Console menus, user input and result presentation |
| Tests | Automated unit and integration tests |

## Data Structures

The application uses different data structures depending on the operation being performed.

### RecordList

A custom array-backed collection used to store accepted records in their original insertion order.

### RecordIterator

An explicit Iterator implementation that allows records to be traversed without exposing the internal array.

Each Iterator maintains its own traversal position.

### AvlIndex

A self-balancing binary search tree used to search for records by their numeric ID.

The AVL tree supports all four rotation cases and maintains its balance as new records are inserted.

### RecordStore

Coordinates insertion into RecordList and AvlIndex.

It ensures that both structures contain the same accepted records and prevents duplicate IDs from being added.

### Other Structures

The application also uses findings arrays, rule trees and grouping structures to support domain calculations, rule evaluation and sorting.

## Design Patterns

The main design patterns implemented in the project are:

| Pattern | Purpose |
|---|---|
| Iterator | Traverse records without exposing the underlying collection |
| Composite | Represent and evaluate rule trees |
| Factory Method | Create objects based on application requirements |
| Template Method | Define a common process while allowing specific steps to vary |

The implementation details and application of SOLID principles are explained in the [Design Report](design-report.md).

## Generated Reports

The application generates Markdown reports in the `out/` directory.

| File | Description |
|---|---|
| `findings-report.md` | Content analysis and generated findings (UC09) |
| `experiment.md` | Lookup and sorting performance results (UC12) |

To generate the findings report, run:

```powershell
dotnet run --project Cli -- run-all
```

To generate the experiment report, run:

```powershell
dotnet run --project Cli -- experiment
```

Both commands should be executed from the solution folder.

Reports are generated when the corresponding use cases are
executed. Output paths are configured in `cca.settings.json`.

## Testing and Verification

The application was tested using both synthetic test records and the instructor-provided datasets.

The tests cover:

- Dataset import and validation.
- Invalid records and duplicate IDs.
- Iterator traversal and edge cases.
- All four AVL rotation cases.
- AVL ordering, heights and balance.
- Successful and unsuccessful record lookup.
- RecordStore consistency.
- Domain calculations and rule evaluation.
- Sorting correctness.
- Append operations.
- CLI and use-case execution.

### Final Team Verification Results

| Verification | Result |
|---|---|
| Solution build | Successful, 0 errors |
| Automated tests | 77 passed, 0 failed, 0 skipped |
| Verified sample import | 151 accepted, 0 rejected |
| Sample findings | 4 |
| Run all use cases | 13/13 steps passed |
| Scripted menu checks | 46/46 passed |
| Command-line exit code checks | 11/11 passed |
| Scalability lookup checks | 70/70 correct |
| Scalability sorting checks | 12/12 correct |

Two nullable-reference warnings were reported in `SortTests.cs`. These are documented in the verification report.

### Lookup Performance

The scalability experiment demonstrates the difference between AVL lookup and linear search as the dataset grows.

The following results use increasing insertion order and a batch of five lookup queries.

| Records | AVL Height | AVL Comparisons | Linear Comparisons |
|---:|---:|---:|---:|
| 100 | 7 | 34 | 351 |
| 1,000 | 10 | 48 | 3,501 |
| 10,000 | 14 | 65 | 35,001 |

At 10,000 records, AVL lookup required approximately 99.81% fewer key comparisons than linear search.

The team also completed the experiment using the one-million-record shuffled dataset.

| Measurement | Result |
|---|---:|
| Accepted records | 1,000,000 |
| Rejected records | 0 |
| AVL height | 24 |
| AVL comparisons | 95 |
| Linear comparisons | 3,504,320 |

These results are consistent with the expected O(log n) lookup complexity of an AVL tree compared with O(n) linear search.

The complete experiment methodology and results are available in the verification report.

## Documentation

| Document | Description |
|---|---|
| [Design Report](design-report.md) | Architecture, data structures, algorithms, design patterns and SOLID principles |
| [Verification Report](verification-report.md) | Expected and actual results, automated tests and use-case verification |
| [Requirements](docs/requirements.md) | Project requirements and traceability |
| [Architecture](docs/architecture.md) | Application architecture and design details |
| [Engineering](docs/engineering.md) | Setup, testing and performance experiment |
| [Dataset Instructions](data/README.md) | Dataset setup and million-record file instructions |

## Contributions

This project was developed collaboratively by Team Tricolour.

Each team member's individual implementation, testing and design decisions are documented in their contribution record.

- [Andres Borges — Contribution Record](docs/andres-contribution.md)
- [Aden Hirdes — Contribution Record](docs/aden-contribution.md)
- [Jess Nguyen — Contribution Record](docs/jess-contribution.md)

## Acknowledgements

The datasets and project requirements were provided as part of the PROG3330 Software Design Principles & Patterns course at Conestoga College.
