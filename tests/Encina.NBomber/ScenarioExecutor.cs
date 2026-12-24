using NBomber.Contracts;
using NBomber.Contracts.Stats;
using NBomber.CSharp;

namespace Encina.NBomber;

/// <summary>
/// Runs NBomber scenarios and maps what they measured to the exit code of the harness.
/// </summary>
internal static class ScenarioExecutor
{
    /// <summary>
    /// Runs <paramref name="scenarios"/> and returns the exit code of the run: 1 when no scenario ran or any
    /// scenario had no successful request, otherwise 0. The error-rate threshold is not checked here (#5746).
    /// </summary>
    /// <param name="scenarios">The scenarios to run.</param>
    /// <param name="testName">The NBomber test name.</param>
    /// <param name="reportDirectory">The folder NBomber writes its report to.</param>
    /// <param name="reportingInterval">The interval of NBomber's progress reports.</param>
    /// <param name="error">The error stream; it receives scenario names and request counts only, never error messages.</param>
    /// <returns>The exit code of the run.</returns>
    internal static int RunAndGetExitCode(
        ScenarioProps[] scenarios,
        string testName,
        string reportDirectory,
        TimeSpan reportingInterval,
        TextWriter error)
    {
        var nodeStats = NBomberRunner
            .RegisterScenarios(scenarios)
            .WithTestSuite("Encina")
            .WithTestName(testName)
            .WithReportFolder(reportDirectory)
            .WithReportFileName("nbomber-report")
            .WithReportingInterval(reportingInterval)
            .Run();

        return ExitCodeFor(nodeStats, testName, error);
    }

    /// <summary>Maps the statistics of a finished run to its exit code, reporting the scenarios that measured nothing.</summary>
    /// <param name="nodeStats">The statistics of the run.</param>
    /// <param name="testName">The name used in the message of a run with no scenario.</param>
    /// <param name="error">The error stream.</param>
    /// <returns>The exit code of the run.</returns>
    internal static int ExitCodeFor(NodeStats nodeStats, string testName, TextWriter error)
    {
        var runExitCode = ScenarioRouter.ExitCodeForRunStats(nodeStats.ScenarioStats.Select(s => s.Ok.Request.Count));
        if (runExitCode == 0)
        {
            return 0;
        }

        // A scenario with no successful request measured nothing: the run is not green (names and counts only).
        foreach (var stats in nodeStats.ScenarioStats.Where(s => s.Ok.Request.Count <= 0))
        {
            error.WriteLine($"Scenario '{stats.ScenarioName}' measured nothing: {stats.Ok.Request.Count} successful and {stats.Fail.Request.Count} failed requests.");
        }

        if (nodeStats.ScenarioStats.Length == 0)
        {
            error.WriteLine($"Scenario '{testName}' ran no scenario.");
        }

        return runExitCode;
    }
}
