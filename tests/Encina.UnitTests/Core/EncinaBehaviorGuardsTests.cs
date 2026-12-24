namespace Encina.UnitTests.Core;

/// <summary>
/// Unit tests for the internal <c>EncinaBehaviorGuards</c>: the error code, category, message and
/// metadata of each guard for the failing and the passing case.
/// </summary>
public sealed class EncinaBehaviorGuardsTests
{
    private sealed class SampleBehavior;

    [Fact]
    public void TryValidateRequest_NonNullRequest_ReturnsTrueWithoutFailure()
    {
        var ok = EncinaBehaviorGuards.TryValidateRequest(typeof(SampleBehavior), new object(), out var failure);

        ok.ShouldBeTrue();
        failure.ShouldBeNull();
    }

    [Fact]
    public void TryValidateRequest_NullRequest_ReturnsFalseWithTheNullRequestError()
    {
        var ok = EncinaBehaviorGuards.TryValidateRequest(typeof(SampleBehavior), null, out var failure);

        ok.ShouldBeFalse();
        failure.ShouldNotBeNull();
        var error = failure!;
        error.GetCode().IfNone(string.Empty).ShouldBe(EncinaErrorCodes.BehaviorNullRequest);
        error.GetCode().IfNone(string.Empty).ShouldBe("encina.behavior.null_request");
        error.GetCategory().ShouldBe(ErrorCategory.Internal);
        error.Message.ShouldBe("SampleBehavior received a null request.");

        var details = error.GetDetails();
        details["behavior"].ShouldBe(typeof(SampleBehavior).FullName);
        details["stage"].ShouldBe("behavior_guard");
        details["issue"].ShouldBe("null_request");
        details.Count.ShouldBe(3);
    }

    [Fact]
    public void TryValidateNextStep_NonNullCallback_ReturnsTrueWithoutFailure()
    {
        Action next = static () => { };

        var ok = EncinaBehaviorGuards.TryValidateNextStep(typeof(SampleBehavior), next, out var failure);

        ok.ShouldBeTrue();
        failure.ShouldBeNull();
    }

    [Fact]
    public void TryValidateNextStep_NullCallback_ReturnsFalseWithTheNullNextError()
    {
        var ok = EncinaBehaviorGuards.TryValidateNextStep(typeof(SampleBehavior), null, out var failure);

        ok.ShouldBeFalse();
        failure.ShouldNotBeNull();
        var error = failure!;
        error.GetCode().IfNone(string.Empty).ShouldBe(EncinaErrorCodes.BehaviorNullNext);
        error.GetCode().IfNone(string.Empty).ShouldBe("encina.behavior.null_next");
        error.GetCategory().ShouldBe(ErrorCategory.Internal);
        error.Message.ShouldBe("SampleBehavior received a null callback.");

        var details = error.GetDetails();
        details["behavior"].ShouldBe(typeof(SampleBehavior).FullName);
        details["stage"].ShouldBe("behavior_guard");
        details["issue"].ShouldBe("null_next");
        details.Count.ShouldBe(3);
    }

    [Fact]
    public void Guards_UseTheBehaviorTypeNameAndFullName()
    {
        EncinaBehaviorGuards.TryValidateRequest(typeof(string), null, out var requestFailure);
        EncinaBehaviorGuards.TryValidateNextStep(typeof(string), null, out var nextFailure);

        requestFailure!.Message.ShouldStartWith("String ");
        nextFailure!.Message.ShouldStartWith("String ");
        requestFailure.GetDetails()["behavior"].ShouldBe("System.String");
        nextFailure.GetDetails()["behavior"].ShouldBe("System.String");
    }
}
