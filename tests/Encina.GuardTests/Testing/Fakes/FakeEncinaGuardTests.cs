namespace Encina.GuardTests.Testing.Fakes;

/// <summary>
/// Guard tests for the explicit-context overloads of <see cref="FakeEncina"/> (issue #1147), the implicit-context
/// overloads and the unconfigured request (issue #3737).
/// </summary>
public class FakeEncinaGuardTests
{
    private sealed class TestRequest : IRequest<string> { }

    private sealed class TestNotification : INotification { }

    private sealed class TestStreamRequest : IStreamRequest<int> { }

    [Fact]
    public void SetupError_NullError_ThrowsArgumentNullException()
    {
        var sut = new FakeEncina();

        Should.Throw<ArgumentNullException>(() => sut.SetupError<TestRequest, string>(null!))
            .ParamName.ShouldBe("error");
    }

    [Fact]
    public void SetupPublishError_NullError_ThrowsArgumentNullException()
    {
        var sut = new FakeEncina();

        Should.Throw<ArgumentNullException>(() => sut.SetupPublishError<TestNotification>(null!))
            .ParamName.ShouldBe("error");
    }

    [Fact]
    public void SetupError_ValidError_ReturnsSameInstance()
    {
        var sut = new FakeEncina();

        sut.SetupError<TestRequest, string>(EncinaErrors.Create("test.code", "failure")).ShouldBeSameAs(sut);
    }

    [Fact]
    public void SetupPublishError_ValidError_ReturnsSameInstance()
    {
        var sut = new FakeEncina();

        sut.SetupPublishError<TestNotification>(EncinaErrors.Create("test.code", "failure")).ShouldBeSameAs(sut);
    }

    [Fact]
    public async Task Send_ExplicitContext_NullContext_ThrowsArgumentNullException()
    {
        var sut = new FakeEncina();

        var ex = await Should.ThrowAsync<ArgumentNullException>(async () => await sut.Send(new TestRequest(), null!));

        ex.ParamName.ShouldBe("context");
        sut.SentRequests.ShouldBeEmpty();
    }

    [Fact]
    public async Task Send_ExplicitContext_NullRequest_ThrowsArgumentNullException()
    {
        var sut = new FakeEncina();
        IRequest<string> request = null!;

        var ex = await Should.ThrowAsync<ArgumentNullException>(async () => await sut.Send(request, RequestContext.CreateForTest()));

        ex.ParamName.ShouldBe("request");
    }

    [Fact]
    public async Task Publish_ExplicitContext_NullContext_ThrowsArgumentNullException()
    {
        var sut = new FakeEncina();

        var ex = await Should.ThrowAsync<ArgumentNullException>(async () => await sut.Publish(new TestNotification(), null!));

        ex.ParamName.ShouldBe("context");
        sut.PublishedNotifications.ShouldBeEmpty();
    }

    [Fact]
    public async Task Publish_ExplicitContext_NullNotification_ThrowsArgumentNullException()
    {
        var sut = new FakeEncina();
        TestNotification notification = null!;

        var ex = await Should.ThrowAsync<ArgumentNullException>(async () => await sut.Publish(notification, RequestContext.CreateForTest()));

        ex.ParamName.ShouldBe("notification");
    }

    [Fact]
    public async Task Send_ImplicitContext_NullRequest_ThrowsArgumentNullException()
    {
        var sut = new FakeEncina();
        IRequest<string> request = null!;

        var ex = await Should.ThrowAsync<ArgumentNullException>(async () => await sut.Send(request));

        ex.ParamName.ShouldBe("request");
        sut.SentRequests.ShouldBeEmpty();
    }

    [Fact]
    public async Task Send_ImplicitContext_UnconfiguredRequest_ReturnsInternalHandlerMissing()
    {
        var result = await new FakeEncina().Send(new TestRequest());

        var error = result.Match<EncinaError>(_ => throw new InvalidOperationException("expected an error"), e => e);
        error.GetCode().IfNone("<none>").ShouldBe(EncinaErrorCodes.HandlerMissing);
        error.GetCategory().ShouldBe(ErrorCategory.Internal);
    }

    [Fact]
    public async Task Publish_ImplicitContext_NullNotification_ThrowsArgumentNullException()
    {
        var sut = new FakeEncina();
        TestNotification notification = null!;

        var ex = await Should.ThrowAsync<ArgumentNullException>(async () => await sut.Publish(notification));

        ex.ParamName.ShouldBe("notification");
        sut.PublishedNotifications.ShouldBeEmpty();
    }

    [Fact]
    public async Task Stream_ImplicitContext_NullRequest_ThrowsArgumentNullException()
    {
        var sut = new FakeEncina();
        IStreamRequest<int> request = null!;

        var ex = await Should.ThrowAsync<ArgumentNullException>(async () =>
        {
            await foreach (var _ in sut.Stream(request))
            {
                // The iterator throws before yielding anything.
            }
        });

        ex.ParamName.ShouldBe("request");
        sut.StreamRequests.ShouldBeEmpty();
    }

    [Fact]
    public void Stream_ExplicitContext_NullContext_ThrowsArgumentNullException()
    {
        var sut = new FakeEncina();

        Should.Throw<ArgumentNullException>(() => sut.Stream(new TestStreamRequest(), null!))
            .ParamName.ShouldBe("context");
        sut.StreamRequests.ShouldBeEmpty();
    }
}
