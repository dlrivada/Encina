using Encina.NBomber;

namespace Encina.UnitTests.LoadTests;

/// <summary>
/// Regression tests for #5725: the NBomber harness must not run with the defaults when a command-line
/// option is unknown or lacks its value; it reports the option by name and exits with 2.
/// </summary>
public sealed class NBomberArgumentErrorTests
{
    [Fact]
    public void ValidArguments_HaveNoArgumentErrors()
    {
        var options = NbomberOptions.Parse(
            ["--scenario", "messaging", "--messaging-feature", "inmemory", "--duration", "00:00:10", "--output", "out"]);

        options.ArgumentErrors.ShouldBeEmpty();
    }

    [Fact]
    public void NoArguments_HaveNoArgumentErrors()
    {
        NbomberOptions.Parse([]).ArgumentErrors.ShouldBeEmpty();
    }

    [Fact]
    public void UnknownOption_IsAnArgumentError_NamingTheOption()
    {
        var options = NbomberOptions.Parse(["--scenario", "messaging", "--bogus", "1"]);

        options.ArgumentErrors.Count.ShouldBeGreaterThan(0);
        options.ArgumentErrors.ShouldContain(error => error.Contains("--bogus", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("--scenario")]
    [InlineData("--duration")]
    [InlineData("--provider")]
    [InlineData("--profile")]
    [InlineData("--idgen-feature")]
    public void OptionWithoutItsValue_IsAnArgumentError_NamingTheOption(string flag)
    {
        var options = NbomberOptions.Parse([flag]);

        options.ArgumentErrors.Count.ShouldBe(1);
        options.ArgumentErrors[0].ShouldContain(flag);
    }

    [Fact]
    public void StrayValue_IsAnArgumentError_ThatNeverEchoesTheValue()
    {
        var options = NbomberOptions.Parse(["--scenario", "messaging", "Password=s3cret"]);

        options.ArgumentErrors.Count.ShouldBe(1);
        options.ArgumentErrors[0].ShouldNotContain("s3cret");
    }

    [Fact]
    public void UnknownOption_NeverEchoesTheValueThatFollowsIt()
    {
        // The value after an unknown flag is a stray argument of its own: only names are reported.
        var options = NbomberOptions.Parse(["--connection-string", "Password=s3cret"]);

        options.ArgumentErrors.ShouldNotBeEmpty();
        options.ArgumentErrors.ShouldAllBe(error => !error.Contains("s3cret", StringComparison.Ordinal));
        options.ArgumentErrors.ShouldContain(error => error.Contains("--connection-string", StringComparison.Ordinal));
    }

    [Fact]
    public void UnknownOption_WithEqualsForm_NeverEchoesTheValue()
    {
        var options = NbomberOptions.Parse(["--connection-string=Password=s3cret"]);

        options.ArgumentErrors.Count.ShouldBe(1);
        options.ArgumentErrors[0].ShouldContain("--connection-string");
        options.ArgumentErrors[0].ShouldNotContain("s3cret");
    }

    [Fact]
    public void OptionFollowedByAnotherOption_IsMissingItsValue()
    {
        var options = NbomberOptions.Parse(["--scenario", "--duration", "00:00:05"]);

        options.ArgumentErrors.Count.ShouldBe(1);
        options.ArgumentErrors[0].ShouldContain("--scenario");
        options.ArgumentErrors[0].ShouldContain("missing its value");
    }

    [Fact]
    public void TrailingOptionFollowedByAnotherOption_IsMissingItsValue()
    {
        var options = NbomberOptions.Parse(["--output", "--provider"]);

        options.ArgumentErrors.Count.ShouldBe(2);
        options.ArgumentErrors.ShouldAllBe(error => error.Contains("missing its value", StringComparison.Ordinal));
    }

    [Fact]
    public void OptionFollowedByAnUnknownOption_IsMissingItsValue_AndTheUnknownOptionIsReported()
    {
        var options = NbomberOptions.Parse(["--scenario", "--typo"]);

        options.ArgumentErrors.Count.ShouldBe(2);
        options.ArgumentErrors.ShouldContain(error => error.Contains("'--scenario' is missing its value", StringComparison.Ordinal));
        options.ArgumentErrors.ShouldContain(error => error.Contains("'--typo'", StringComparison.Ordinal));
    }

    [Fact]
    public void ArgumentErrors_AreReportedBeforeAProfileThatCannotBeLoaded()
    {
        // A missing profile exits the process with 1 from LoadProfile: the argument errors must win (exit 2).
        var options = NbomberOptions.Parse(["--profile", "does-not-exist.json", "--bogus"]);

        options.ArgumentErrors.ShouldContain(error => error.Contains("--bogus", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("--help")]
    [InlineData("-h")]
    public void HelpOption_IsRequestedHelp_NotAnArgumentError(string flag)
    {
        var options = NbomberOptions.Parse([flag]);

        options.HelpRequested.ShouldBeTrue();
        options.ArgumentErrors.ShouldBeEmpty();
    }

    [Fact]
    public void Usage_ListsTheOptionsAndTheScenarios()
    {
        var usage = NbomberOptions.Usage;

        usage.ShouldContain("--scenario");
        usage.ShouldContain("--provider");
        usage.ShouldContain("--help");
        usage.ShouldContain("send-burst");
        usage.ShouldContain("db-uow");
    }

    [Theory]
    [InlineData("--messaging-feature")]
    [InlineData("--caching-feature")]
    [InlineData("--locking-feature")]
    [InlineData("--broker-feature")]
    [InlineData("--idgen-feature")]
    public void InvalidFeatureValue_IsAnArgumentError_NamingTheOptionNeverTheValue(string flag)
    {
        var options = NbomberOptions.Parse([flag, "s3cret-value"]);

        options.ArgumentErrors.Count.ShouldBe(1);
        options.ArgumentErrors[0].ShouldContain(flag);
        options.ArgumentErrors[0].ShouldNotContain("s3cret-value");
    }

    [Fact]
    public void FeatureOption_IsRejected_BecauseTheScenarioNameCarriesTheFeature()
    {
        var options = NbomberOptions.Parse(["--scenario", "db-uow", "--provider", "ado-mysql", "--feature", "UnitOfWork"]);

        options.ArgumentErrors.ShouldContain(error => error.Contains("--feature", StringComparison.Ordinal));
        options.ArgumentErrors.ShouldAllBe(error => !error.Contains("UnitOfWork", StringComparison.Ordinal));
    }

    [Fact]
    public void EveryHarnessInvocationOfTheWorkflow_IsAcceptedByTheStrictParser()
    {
        // A workflow step that starts failing with exit 2 must be caught here, not in a nightly run.
        var invocations = ReadWorkflowHarnessInvocations();

        var harnessLines = File.ReadAllLines(Path.Combine(FindRepositoryRoot(), ".github", "workflows", "load-tests.yml"))
            .Count(line => line.Contains("Encina.NBomber.csproj", StringComparison.Ordinal));
        invocations.Count.ShouldBe(harnessLines);
        invocations.Count.ShouldBeGreaterThan(0);
        foreach (var arguments in invocations)
        {
            var options = NbomberOptions.Parse(arguments);

            options.ArgumentErrors.ShouldBeEmpty($"arguments: {string.Join(' ', arguments)}");
        }
    }

    [Fact]
    public void RunLoadHarnessInvocationOfTheWorkflow_IsAcceptedByTheStrictParser()
    {
        // run-load-harness.cs turns "--nbomber <alias>" into "--profile <profiles/nbomber.<alias>.json>" and
        // forwards the remaining options as they are.
        var line = File.ReadAllLines(Path.Combine(FindRepositoryRoot(), ".github", "workflows", "load-tests.yml"))
            .Single(l => l.Contains("run-load-harness.cs", StringComparison.Ordinal)
                && l.Contains("--nbomber", StringComparison.Ordinal));
        var tokens = line[(line.IndexOf(" -- ", StringComparison.Ordinal) + 4)..]
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var alias = tokens[Array.IndexOf(tokens, "--nbomber") + 1];
        var profilePath = Path.Combine(FindRepositoryRoot(), "tests", "Encina.LoadTests", "profiles", $"nbomber.{alias}.json");
        File.Exists(profilePath).ShouldBeTrue();

        var forwarded = new List<string> { "--profile", profilePath };
        for (var i = 0; i < tokens.Length; i++)
        {
            if (tokens[i] == "--nbomber")
            {
                i++;
                continue;
            }

            forwarded.Add(tokens[i]);
        }

        NbomberOptions.Parse(forwarded.ToArray()).ArgumentErrors.ShouldBeEmpty();
    }

    // The values of workflow expressions (${{ matrix.provider }}) are not known here: a valid sample per option.
    private static readonly Dictionary<string, string> PlaceholderValues = new(StringComparer.Ordinal)
    {
        ["--provider"] = "ado-sqlserver",
        ["--caching-provider"] = "memory",
        ["--locking-provider"] = "inmemory",
        ["--broker-provider"] = "rabbitmq"
    };

    private static List<string[]> ReadWorkflowHarnessInvocations()
    {
        var lines = File.ReadAllLines(Path.Combine(FindRepositoryRoot(), ".github", "workflows", "load-tests.yml"));
        var invocations = new List<string[]>();

        for (var i = 0; i < lines.Length; i++)
        {
            const string separator = "Encina.NBomber.csproj";
            var start = lines[i].IndexOf(separator, StringComparison.Ordinal);
            if (start < 0 || !lines[i].Contains("dotnet run", StringComparison.Ordinal))
            {
                continue;
            }

            var text = new System.Text.StringBuilder(lines[i][(start + separator.Length)..]);
            var line = lines[i];
            while (line.TrimEnd().EndsWith('\\') && i + 1 < lines.Length)
            {
                line = lines[++i];
                text.Append(' ').Append(line.TrimEnd().TrimEnd('\\'));
            }

            var tokens = System.Text.RegularExpressions.Regex
                .Replace(text.ToString(), @"\$\{\{.*?\}\}", "${{expr}}")
                .Replace("\\", " ", StringComparison.Ordinal)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var marker = Array.IndexOf(tokens, "--");
            var arguments = tokens.Skip(marker + 1).ToList();
            for (var t = 1; t < arguments.Count; t++)
            {
                if (arguments[t].StartsWith("${{", StringComparison.Ordinal))
                {
                    arguments[t] = PlaceholderValues.GetValueOrDefault(arguments[t - 1], "x");
                }
            }

            invocations.Add(arguments.ToArray());
        }

        return invocations;
    }

    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, ".github", "workflows", "load-tests.yml")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new InvalidOperationException("Could not find .github/workflows/load-tests.yml above the test binaries.");
    }

    [Fact]
    public void ReportArgumentErrors_WritesEveryError_AndReturnsExitCode2()
    {
        using var error = new StringWriter();

        var exitCode = ScenarioRouter.ReportArgumentErrors(["first problem", "second problem"], error);

        exitCode.ShouldBe(2);
        var text = error.ToString();
        text.ShouldContain("first problem");
        text.ShouldContain("second problem");
    }
}
