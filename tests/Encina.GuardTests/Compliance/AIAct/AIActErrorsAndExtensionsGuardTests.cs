using Encina.Compliance.AIAct;
using Encina.Compliance.AIAct.Diagnostics;
using Encina.Compliance.AIAct.Model;

namespace Encina.GuardTests.Compliance.AIAct;

/// <summary>
/// Guard tests for <see cref="AIActErrors"/>, <see cref="ProhibitedPracticeExtensions"/> and
/// <c>AIActLogMessages</c>: the explicit argument check is asserted, and the members that take reference types
/// without a check are run with valid arguments.
/// </summary>
[Trait("Category", "Guard")]
public sealed class AIActErrorsAndExtensionsGuardTests
{
    [Fact]
    public void ProhibitedUse_ValidArguments_ReturnsErrorWithProhibitedUseCode()
    {
        var error = AIActErrors.ProhibitedUse(typeof(string), "sys-1", ["Social scoring"]);

        error.GetCode().IsSome.ShouldBeTrue();
        error.GetCode().IfSome(code => code.ShouldBe(AIActErrors.ProhibitedUseCode));
    }

    [Fact]
    public void ValidatorError_NullInnerError_ThrowsArgumentNullException()
    {
        var act = () => AIActErrors.ValidatorError(typeof(string), null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("innerError");
    }

    [Fact]
    public void ValidatorError_NullRequestType_ThrowsArgumentNullException()
    {
        var act = () => AIActErrors.ValidatorError(null!, EncinaErrors.Create("inner.code", "inner failure"));

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("requestType");
    }

    [Fact]
    public void ValidatorError_ValidInnerError_ReturnsErrorWithValidatorErrorCode()
    {
        var error = AIActErrors.ValidatorError(typeof(string), EncinaErrors.Create("inner.code", "inner failure"));

        error.GetCode().IfSome(code => code.ShouldBe(AIActErrors.ValidatorErrorCode));
    }

    [Fact]
    public void GetArticlePoint_UndefinedValue_ThrowsArgumentOutOfRangeException()
    {
        var act = () => ((ProhibitedPractice)int.MaxValue).GetArticlePoint();

        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("practice");
    }

    [Fact]
    public void GetArticlePoint_DefinedValue_ReturnsArticlePoint()
    {
        ProhibitedPractice.SocialScoring.GetArticlePoint().ShouldBe("5(1)(c)");
    }

    [Fact]
    public void ComplianceCheckStarted_EnabledLogger_WritesDebugEntryWithEventId()
    {
        var logger = new CapturingLogger();

        logger.ComplianceCheckStarted("MyRequest", "sys-1");

        logger.Entries.Count.ShouldBe(1);
        logger.Entries[0].Level.ShouldBe(LogLevel.Debug);
        logger.Entries[0].EventId.Id.ShouldBe(9500);
    }

    private sealed class CapturingLogger : ILogger
    {
        public List<(LogLevel Level, EventId EventId)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
            => Entries.Add((logLevel, eventId));
    }
}
