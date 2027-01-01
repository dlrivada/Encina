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

    [Fact]
    public async Task ACancelledScope_ReturnsThePreallocatedInstanceOnEveryCall()
    {
        var host = new ScopeTestHost();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var first = await host.Factory.RunAsServiceAsync(ScopeTestHost.Job, ScopeTestHost.Capture, cancellationToken: cts.Token);
        var second = await host.Factory.RunAsServiceAsync(ScopeTestHost.Job, ScopeTestHost.Capture, cancellationToken: cts.Token);

        first.IsLeft.ShouldBeTrue();
        second.IsLeft.ShouldBeTrue();
        first.IfLeft(error => error.ShouldBeSameAs(RequestIdentityErrors.ScopeCancelled));
        second.IfLeft(error => error.ShouldBeSameAs(RequestIdentityErrors.ScopeCancelled));
    }
}
