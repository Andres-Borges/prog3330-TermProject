//++ **Test Program**
// Created by Andres Borges on 2026-12-04
//
// Runs all tests from the command line: dotnet run --project Tests

using Cca.Tests.Import;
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
        
        // TODO: Add other tests here
        
        TestRunSummary summary = TestRunner.Run(tests);
        TestRunner.Print(summary, Console.Out);

        return summary.Failed == 0 ? 0 : 1;
    }
}