//++ **Test Program**
// Created by Andres Borges on 2026-12-04
// Edited by Aden Hirdes on 2026-12-07
//
// Runs all tests from the command line: dotnet run --project Tests

using Cca.Tests.Domain;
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
    public static int Main()
    {
        var tests = new List<TestCase>();

        tests.AddRange(ImportTests.All());
        
        // Tests added by Aden
        tests.AddRange(RuleTests.All());
        tests.AddRange(SortTests.All());
        tests.AddRange(DomainTests.All());

        // TODO: Add other tests here
        
        TestRunSummary summary = TestRunner.Run(tests);
        TestRunner.Print(summary, Console.Out);

        return summary.Failed == 0 ? 0 : 1;
    }
}