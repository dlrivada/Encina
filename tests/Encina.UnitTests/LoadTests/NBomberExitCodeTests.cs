using Encina.NBomber;
using NBomber.Contracts;
using NBomber.CSharp;

namespace Encina.UnitTests.LoadTests;

/// <summary>
/// Regression tests for #5725: the exit code of the NBomber harness is derived from what a real NBomber run measured.
/// Each test runs a real scenario for about one second.
/// </summary>
public sealed class NBomberExitCodeTests : IDisposable
{
    private readonly string _reportDirectory = Path.Combine(Path.GetTempPath(), "encina-nbomber-exit-" + Guid.NewGuid().ToString("N"));

    public NBomberExitCodeTests()
    {
        Directory.CreateDirectory(_reportDirectory);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_reportDirectory, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The report folder is a temporary one; a leftover is harmless.
        }
    }

    [Fact]
    public void RunWhereEveryRequestFails_ExitsWith1_AndNamesTheScenarioAndCountsOnly()
    {
        using var error = new StringWriter();

        var exitCode = Run(error, CreateScenario("always_fail", () => Response.Fail(message: "boom-secret")));

        exitCode.ShouldBe(1);
        var text = error.ToString();
        text.ShouldContain("always_fail");
        text.ShouldContain("measured nothing");
        text.ShouldNotContain("boom-secret");
    }

    [Fact]
    public void RunWhereEveryRequestSucceeds_ExitsWith0()
    {
        using var error = new StringWriter();

        var exitCode = Run(error, CreateScenario("always_ok", () => Response.Ok()));

        exitCode.ShouldBe(0);
        error.ToString().ShouldBeEmpty();
    }

    [Fact]
    public void RunWhereOneScenarioHasNoSuccessAmongOthers_ExitsWith1_NamingOnlyThatScenario()
    {
        using var error = new StringWriter();

        var exitCode = Run(
            error,
            CreateScenario("healthy", () => Response.Ok()),
            CreateScenario("broken", () => Response.Fail()));

        exitCode.ShouldBe(1);
        var text = error.ToString();
        text.ShouldContain("broken");
        text.ShouldNotContain("healthy");
    }

    [Fact]
    public void RunWithFailuresAlongsideSuccesses_ExitsWith0_BecauseTheErrorRateIsNotCheckedHere()
    {
        // The error-rate threshold is tracked in #5746; the exit code only catches a scenario that measured nothing.
        using var error = new StringWriter();
        var calls = 0;

        var exitCode = Run(
            error,
            CreateScenario("flaky", () => Interlocked.Increment(ref calls) % 2 == 0 ? Response.Fail() : Response.Ok()));

        exitCode.ShouldBe(0);
    }

    private int Run(StringWriter error, params ScenarioProps[] scenarios)
        => ScenarioExecutor.RunAndGetExitCode(scenarios, "exit-code-test", _reportDirectory, TimeSpan.FromSeconds(30), error);

    private static ScenarioProps CreateScenario(string name, Func<IResponse> response)
        => Scenario.Create(name, _ => Task.FromResult(response()))
            .WithoutWarmUp()
            .WithLoadSimulations(Simulation.Inject(rate: 5, interval: TimeSpan.FromSeconds(1), during: TimeSpan.FromSeconds(1)));
}
