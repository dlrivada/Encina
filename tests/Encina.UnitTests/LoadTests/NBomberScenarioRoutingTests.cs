using Encina.NBomber;

namespace Encina.UnitTests.LoadTests;

/// <summary>
/// Regression tests for #1760: the NBomber harness must run the workload its <c>--scenario</c> name
/// promises, and must fail on a name it does not know instead of running the default ping.
/// </summary>
public sealed class NBomberScenarioRoutingTests
{
    private const string WorkflowRelativePath = ".github/workflows/load-tests.yml";
    private const string NBomberProject = "tests/Encina.NBomber/Encina.NBomber.csproj";

    public static TheoryData<string> WorkflowScenarioNames()
    {
        var data = new TheoryData<string>();
        foreach (var name in ReadWorkflowScenarioNames())
        {
            data.Add(name);
        }

        return data;
    }

    [Fact]
    public void Workflow_PassesScenarioNamesToTheHarness()
    {
        // Guards the theory below against a parser that silently finds nothing.
        var names = ReadWorkflowScenarioNames();

        names.ShouldContain("messaging");
        names.ShouldContain("caching");
        names.ShouldContain("locking");
        names.ShouldContain("brokers");
    }

    [Theory]
    [MemberData(nameof(WorkflowScenarioNames))]
    public void WorkflowScenarioName_IsKnownToTheRouter_OrIsDatabaseUntilItsRunnerExists(string name)
    {
        var options = NbomberOptions.Parse(["--scenario", name]);
        options.Normalize();

        var known = ScenarioRouter.TryResolve(options.Scenario, out var family);

        if (options.Scenario.StartsWith("db-", StringComparison.Ordinal))
        {
            // The database runner lands in a later change: until then db-* exit 2 as unknown, never the ping.
            known.ShouldBeFalse($"'{name}' must not fall back to another workload.");
        }
        else
        {
            known.ShouldBeTrue($"The workflow passes --scenario {name} but the router does not know it.");
            family.ShouldNotBe(ScenarioFamily.Ping, $"--scenario {name} must run its own workload, not the ping.");
        }
    }

    [Theory]
    [InlineData("nope")]
    [InlineData("msg-inmemory")]
    [InlineData("db-uow")]
    [InlineData("")]
    public void UnknownScenario_ReturnsExitCode2_AndListsTheKnownNames(string name)
    {
        // Arrange
        using var error = new StringWriter();

        // Act
        ScenarioRouter.TryResolve(name, out _).ShouldBeFalse();
        var exitCode = ScenarioRouter.ReportUnknown(name, error);

        // Assert
        exitCode.ShouldBe(2);
        var message = error.ToString();
        message.ShouldStartWith($"Unknown scenario '{name}'. Known scenarios: ");
        foreach (var known in ScenarioRouter.KnownNames)
        {
            message.ShouldContain(known);
        }
    }

    [Fact]
    public void Table_HasNoDuplicateNames()
    {
        ScenarioRouter.KnownNames.Distinct(StringComparer.Ordinal).Count()
            .ShouldBe(ScenarioRouter.KnownNames.Count);
    }

    [Fact]
    public void OnlySendBurstAndMixedTraffic_MapToThePing()
    {
        var pingNames = ScenarioRouter.Table
            .Where(entry => entry.Family == ScenarioFamily.Ping)
            .Select(entry => entry.Name)
            .Order(StringComparer.Ordinal)
            .ToArray();

        pingNames.ShouldBe(["mixed-traffic", "send-burst"]);
    }

    [Theory]
    [InlineData("messaging", "Messaging")]
    [InlineData("caching", "Caching")]
    [InlineData("locking", "Locking")]
    [InlineData("brokers", "Brokers")]
    [InlineData("idgen-ulid", "IdGeneration")]
    [InlineData("send-burst", "Ping")]
    public void KnownScenario_ResolvesToItsFamily(string name, string expected)
    {
        ScenarioRouter.TryResolve(name, out var family).ShouldBeTrue();
        family.ToString().ShouldBe(expected);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(3, 0)]
    public void BuiltScenarioCount_MapsToTheExitCode(int count, int expected)
    {
        ScenarioRouter.ExitCodeForBuiltScenarios(count).ShouldBe(expected);
    }

    [Fact]
    public void OmittedScenario_KeepsTheSendBurstDefault()
    {
        var options = NbomberOptions.Parse([]);
        options.Normalize();

        ScenarioRouter.TryResolve(options.Scenario, out var family).ShouldBeTrue();
        family.ShouldBe(ScenarioFamily.Ping);
    }

    private static string[] ReadWorkflowScenarioNames()
    {
        var lines = File.ReadAllLines(Path.Combine(FindRepositoryRoot(), WorkflowRelativePath));
        var names = new SortedSet<string>(StringComparer.Ordinal);
        var inHarnessStep = false;

        foreach (var line in lines)
        {
            var trimmed = line.Trim();

            if (trimmed.StartsWith("- ", StringComparison.Ordinal))
            {
                inHarnessStep = false;
            }

            if (trimmed.Contains(NBomberProject, StringComparison.Ordinal))
            {
                inHarnessStep = true;
            }

            if (!inHarnessStep)
            {
                continue;
            }

            const string flag = "--scenario ";
            var index = trimmed.IndexOf(flag, StringComparison.Ordinal);
            if (index >= 0)
            {
                var value = trimmed[(index + flag.Length)..].Split([' ', '\\'], StringSplitOptions.RemoveEmptyEntries);
                if (value.Length > 0)
                {
                    names.Add(value[0]);
                }
            }
        }

        return names.ToArray();
    }

    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, WorkflowRelativePath)))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new InvalidOperationException(
            $"Could not find {WorkflowRelativePath} above {AppContext.BaseDirectory}.");
    }
}
