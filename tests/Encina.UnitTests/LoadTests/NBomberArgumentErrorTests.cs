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
    public void FeatureOption_StaysAccepted_BecauseTheWorkflowStillPassesItWithTheDatabaseScenarios()
    {
        var options = NbomberOptions.Parse(["--scenario", "db-uow", "--provider", "ado-mysql", "--feature", "UnitOfWork"]);

        options.ArgumentErrors.ShouldBeEmpty();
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
