//++ **Test Runner**
// Created by Andres Borges on 2026-12-04
//
// An local assertion-based test runner.

namespace Cca.Tests.Runner;

/// <summary>
/// A singular test.
/// </summary>
/// <param name="Id">The catalogue ID.</param>
/// <param name="Name">The readable name.</param>
/// <param name="Body">The code to run.</param>
public sealed record TestCase(string Id, string Name, Action Body);

/// <summary>
/// This exception is thrown when a test can't run.
/// </summary>
/// <param name="reason">The reason for the exception.</param>
public sealed class SkipException(string reason) : Exception(reason);

/// <summary>
/// Indicates the test status after it ran.
/// </summary>
public enum TestStatus
{
    Passed,
    Failed,
    Skipped
}

/// <summary>
/// The outcome of the test execution.
/// </summary>
/// <param name="Test">The test.</param>
/// <param name="Status">The status after execution.</param>
/// <param name="Message">The reason it failed or got skipped.</param>
public sealed record TestOutcome(TestCase Test, TestStatus Status, string? Message);

/// <summary>
/// The results of a test run.
/// </summary>
public sealed class TestRunSummary
{
    #region Properties...

    /// <summary>
    /// Every test's result, in run order.
    /// </summary>
    public IReadOnlyList<TestOutcome> Outcomes { get; }

    /// <summary>
    /// The amount of tests that passed.
    /// </summary>
    public int Passed => Count(TestStatus.Passed);

    /// <summary>
    /// The amount of tests that failed.
    /// </summary>
    public int Failed => Count(TestStatus.Failed);

    /// <summary>
    /// The amount of tests that were skipped.
    /// </summary>
    public int Skipped => Count(TestStatus.Skipped);

    #endregion

    #region Constructors...

    public TestRunSummary(IReadOnlyList<TestOutcome> outcomes)
    {
        ArgumentNullException.ThrowIfNull(outcomes);
        Outcomes = [.. outcomes];
    }

    #endregion

    #region Helpers...

    /// <summary>
    /// Counts the amount of tests that have the given status.
    /// </summary>
    /// <param name="status">The status to count for.</param>
    /// <returns>The amount of tests with the given status.</returns>
    private int Count(TestStatus status)
    {
        int count = 0;
        foreach (TestOutcome outcome in Outcomes)
            if (outcome.Status == status)
                count++;

        return count;
    }

    #endregion
}

/// <summary>
/// Runs tests one by one. All tests run, even if one fails.
/// </summary>
/// <remarks>
/// A test passes if its body returns, is skipped if it throws <see cref="SkipException"/>, and fails on any other exception.
/// </remarks>
public static class TestRunner
{
    #region Methods...

    /// <summary>
    /// Runs every test and collects the results.
    /// </summary>
    /// <param name="tests">The tests to run.</param>
    /// <returns>The summary of the test run.</returns>
    public static TestRunSummary Run(IEnumerable<TestCase> tests)
    {
        ArgumentNullException.ThrowIfNull(tests);

        var outcomes = new List<TestOutcome>();

        foreach (TestCase test in tests)
        {
            try
            {
                test.Body();
                outcomes.Add(new TestOutcome(test, TestStatus.Passed, null));
            }
            catch (SkipException ex)
            {
                outcomes.Add(new TestOutcome(test, TestStatus.Skipped, ex.Message));
            }
            catch (Exception ex)
            {
                string message = ex is CheckFailedException ? ex.Message : $"{ex.GetType().Name}: {ex.Message}";
                outcomes.Add(new TestOutcome(test, TestStatus.Failed, message));
            }
        }

        return new TestRunSummary(outcomes);
    }

    /// <summary>
    /// Prints one line per test and the totals.
    /// </summary>
    /// <param name="summary">The test run's summary.</param>
    /// <param name="output">The output writer.</param>
    public static void Print(TestRunSummary summary, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(summary);
        ArgumentNullException.ThrowIfNull(output);

        foreach (TestOutcome outcome in summary.Outcomes)
        {
            string label = outcome.Status switch
            {
                TestStatus.Passed => "PASS",
                TestStatus.Failed => "FAIL",
                _ => "SKIP"
            };

            string detail = outcome.Message is null ? "" : $": {outcome.Message}";
            output.WriteLine($" {label} {outcome.Test.Id} {outcome.Test.Name}{detail}");
        }

        output.WriteLine($"{summary.Outcomes.Count} tests: {summary.Passed} passed, {summary.Failed} failed, {summary.Skipped} skipped");
    }

    #endregion
}