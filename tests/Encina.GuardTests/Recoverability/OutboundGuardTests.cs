using System.Net.Http.Headers;
using Encina.Recoverability;

namespace Encina.GuardTests.Recoverability;

/// <summary>
/// Guard clause tests for the public methods of the outbound taxonomy in core (#1223).
/// </summary>
public sealed class OutboundGuardTests
{
    [Fact]
    public void RetryAfterParser_ParseHeader_NullTimeProvider_Throws() =>
        Should.Throw<ArgumentNullException>(() => RetryAfterParser.Parse(new RetryConditionHeaderValue(TimeSpan.FromSeconds(1)), null!))
            .ParamName.ShouldBe("timeProvider");

    [Fact]
    public void RetryAfterParser_ParseText_NullTimeProvider_Throws() =>
        Should.Throw<ArgumentNullException>(() => RetryAfterParser.Parse("1", null!))
            .ParamName.ShouldBe("timeProvider");

    [Fact]
    public void RetryMetrics_RecordAttempt_NullArguments_Throw()
    {
        Should.Throw<ArgumentNullException>(() => RetryMetrics.RecordAttempt(null!, "code", null)).ParamName.ShouldBe("requestName");
        Should.Throw<ArgumentNullException>(() => RetryMetrics.RecordAttempt("req", null!, null)).ParamName.ShouldBe("errorCode");
    }

    [Fact]
    public void RetryMetrics_RecordSkipped_NullArguments_Throw()
    {
        Should.Throw<ArgumentNullException>(() => RetryMetrics.RecordSkipped(null!, "req", "code", null)).ParamName.ShouldBe("reason");
        Should.Throw<ArgumentNullException>(() => RetryMetrics.RecordSkipped("r", null!, "code", null)).ParamName.ShouldBe("requestName");
        Should.Throw<ArgumentNullException>(() => RetryMetrics.RecordSkipped("r", "req", null!, null)).ParamName.ShouldBe("errorCode");
    }

    [Fact]
    public void OutboundRetryRules_NullIdempotencyKeyAndExplicitError_DoNotThrow()
    {
        var error = EncinaError.New("explicit");

        OutboundRetryRules.AllowsAutomaticRetry(error, null, false).ShouldBeTrue();
        OutboundRetryRules.GetRetryAfter(error).ShouldBeNull();
    }

    [Fact]
    public void OutboundRetryRules_NullError_ThrowsOnReferenceShapeAndIsNoOpOnValueShape()
    {
        if (typeof(EncinaError).IsValueType)
        {
            Should.NotThrow(() => OutboundRetryRules.AllowsAutomaticRetry(default!, null, false));
            Should.NotThrow(() => OutboundRetryRules.GetRetryAfter(default!));
            return;
        }

        Should.Throw<ArgumentNullException>(() => OutboundRetryRules.AllowsAutomaticRetry(default!, null, false))
            .ParamName.ShouldBe("error");
        Should.Throw<ArgumentNullException>(() => OutboundRetryRules.GetRetryAfter(default!))
            .ParamName.ShouldBe("error");
    }

    [Fact]
    public void DefaultErrorClassifier_Classify_ExplicitErrorAndNullException_DoesNotThrow() =>
        new DefaultErrorClassifier().Classify(EncinaError.New("explicit"), null).ShouldBe(ErrorClassification.Unknown);

    [Fact]
    public void DefaultErrorClassifier_Classify_NullError_ThrowsOnReferenceShapeAndIsNoOpOnValueShape()
    {
        var classifier = new DefaultErrorClassifier();

        if (typeof(EncinaError).IsValueType)
        {
            Should.NotThrow(() => classifier.Classify(default!, null));
            return;
        }

        Should.Throw<ArgumentNullException>(() => classifier.Classify(default!, null))
            .ParamName.ShouldBe("encinaError");
    }
}
