using Shouldly;

namespace Encina.UnitTests.Core.Identity;

/// <summary>
/// Tests for the preallocated errors of <see cref="RequestIdentityErrors"/>.
/// </summary>
public sealed class RequestIdentityErrorsTests
{
    [Fact]
    public void ScopeCancelled_HasTheCancellationCodeCategoryAndMessage()
    {
        var error = RequestIdentityErrors.ScopeCancelled;

        error.GetCode().IfNone(string.Empty).ShouldBe(EncinaErrorCodes.RequestCancelled);
        error.GetCategory().ShouldBe(ErrorCategory.Cancelled);
        error.Message.ShouldBe("The identity scope was not opened because the operation was cancelled.");
    }

    [Fact]
    public void ScopeCancelled_ReturnsTheSameInstanceOnEveryRead()
    {
        var first = RequestIdentityErrors.ScopeCancelled;
        var second = RequestIdentityErrors.ScopeCancelled;

        second.ShouldBeSameAs(first);
    }
}
