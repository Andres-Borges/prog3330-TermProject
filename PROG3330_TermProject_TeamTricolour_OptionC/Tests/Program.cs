//++ **Test Program**
// Created by Andres Borges on 2026-12-04
// Edited by Aden Hirdes on 2026-12-07
//
// Runs all tests from the command line: dotnet run --project Tests

using Cca.Tests.Domain;
using Cca.Tests.Extension;
using Cca.Tests.Findings;
using Cca.Tests.Import;
using Cca.Tests.Rules;
using Cca.Tests.Runner;


namespace Cca.Tests;

/// <summary>
/// Runs all tests from the command line: dotnet run --project Tests
/// </summary>
public static class TestProgram
{
    /// <summary>
    /// Retrieves all application tests.
    /// </summary>
    /// <returns>A list containing all of the application's test suites.</returns>
    public static List<TestCase> AllTests()
    {
        var tests = new List<TestCase>();

        tests.AddRange(ImportTests.All());

        // Tests added by Aden
        tests.AddRange(RuleTests.All());
        tests.AddRange(SortTests.All());
        tests.AddRange(DomainTests.All());

        // Tests added by Jess
        // Workstream 3 - Data Structures and Lookup
        tests.AddRange(RecordStructureTests.All());

        tests.AddRange(ExtensionTests.All());

        return tests;
    }

    public static int Main()
    {
        TestRunSummary summary = TestRunner.Run(AllTests());
        TestRunner.Print(summary, Console.Out);

        return summary.Failed == 0 ? 0 : 1;
    }
}