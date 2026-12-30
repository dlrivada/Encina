using Encina.Messaging.Inbox;
using Encina.Messaging.Serialization;
using Shouldly;

namespace Encina.GuardTests.Messaging.Inbox;

/// <summary>
/// Guard clause tests for InboxOrchestrator and InboxPipelineBehavior.
/// </summary>
public class InboxGuardTests
{
    #region InboxOrchestrator Constructor

    [Fact]
    public void InboxOrchestrator_NullStore_ThrowsArgumentNullException()
    {
        var act = () => new InboxOrchestrator(
            null!,
            new InboxOptions(),
            NullLogger<InboxOrchestrator>.Instance,
            Substitute.For<IInboxMessageFactory>(),
            Substitute.For<IMessageSerializer>());

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("store");
    }

    [Fact]
    public void InboxOrchestrator_NullOptions_ThrowsArgumentNullException()
    {
        var act = () => new InboxOrchestrator(
            Substitute.For<IInboxStore>(),
            null!,
            NullLogger<InboxOrchestrator>.Instance,
            Substitute.For<IInboxMessageFactory>(),
            Substitute.For<IMessageSerializer>());

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("options");
    }

    [Fact]
    public void InboxOrchestrator_NullLogger_ThrowsArgumentNullException()
    {
        var act = () => new InboxOrchestrator(
            Substitute.For<IInboxStore>(),
            new InboxOptions(),
            null!,
            Substitute.For<IInboxMessageFactory>(),
            Substitute.For<IMessageSerializer>());

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    [Fact]
    public void InboxOrchestrator_NullMessageFactory_ThrowsArgumentNullException()
    {
        var act = () => new InboxOrchestrator(
            Substitute.For<IInboxStore>(),
            new InboxOptions(),
            NullLogger<InboxOrchestrator>.Instance,
            null!,
            Substitute.For<IMessageSerializer>());

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("messageFactory");
    }

    [Fact]
    public void InboxOrchestrator_NullMessageSerializer_ThrowsArgumentNullException()
    {
        var act = () => new InboxOrchestrator(
            Substitute.For<IInboxStore>(),
            new InboxOptions(),
            NullLogger<InboxOrchestrator>.Instance,
            Substitute.For<IInboxMessageFactory>(),
            null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("messageSerializer");
    }

    [Fact]
    public void InboxOrchestrator_NullTenancy_IsAccepted()
    {
        var orchestrator = new InboxOrchestrator(
            Substitute.For<IInboxStore>(),
            new InboxOptions(),
            NullLogger<InboxOrchestrator>.Instance,
            Substitute.For<IInboxMessageFactory>(),
            Substitute.For<IMessageSerializer>(),
            tenancy: null);

        orchestrator.ShouldNotBeNull();
    }

    [Fact]
    public async Task InboxOrchestrator_WithTenancyMarkerAndNoMetadata_RefusesWithTenantRequired()
    {
        var store = Substitute.For<IInboxStore>();
        var orchestrator = new InboxOrchestrator(
            store,
            new InboxOptions(),
            NullLogger<InboxOrchestrator>.Instance,
            Substitute.For<IInboxMessageFactory>(),
            Substitute.For<IMessageSerializer>(),
            tenancy: new MultiTenancyMarker());

        var result = await orchestrator.ProcessAsync<string>(
            new object(), "msg-1", "type", "corr", null,
            () => ValueTask.FromResult<Either<EncinaError, string>>("never"));

        result.LeftToArray()[0].GetCode().IfNone(string.Empty).ShouldBe(InboxErrorCodes.TenantRequired);
        await store.DidNotReceiveWithAnyArgs().GetMessageAsync(default!, default);
    }

    #endregion

    #region InboxOrchestrator.ProcessAsync

    [Fact]
    public async Task ProcessAsync_NullRequest_ThrowsArgumentNullException()
    {
        var orchestrator = CreateOrchestrator();

        var act = async () => await orchestrator.ProcessAsync<string>(
            null!, "msg-1", "type", "corr", null, () => default);

        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("request");
    }

    [Fact]
    public async Task ProcessAsync_NullMessageId_ThrowsArgumentException()
    {
        var orchestrator = CreateOrchestrator();

        var act = async () => await orchestrator.ProcessAsync<string>(
            new object(), null!, "type", "corr", null, () => default);

        (await Should.ThrowAsync<ArgumentException>(act)).ParamName.ShouldBe("messageId");
    }

    [Fact]
    public async Task ProcessAsync_EmptyMessageId_ThrowsArgumentException()
    {
        var orchestrator = CreateOrchestrator();

        var act = async () => await orchestrator.ProcessAsync<string>(
            new object(), "", "type", "corr", null, () => default);

        (await Should.ThrowAsync<ArgumentException>(act)).ParamName.ShouldBe("messageId");
    }

    [Fact]
    public async Task ProcessAsync_WhitespaceMessageId_ThrowsArgumentException()
    {
        var orchestrator = CreateOrchestrator();

        var act = async () => await orchestrator.ProcessAsync<string>(
            new object(), "   ", "type", "corr", null, () => default);

        (await Should.ThrowAsync<ArgumentException>(act)).ParamName.ShouldBe("messageId");
    }

    [Fact]
    public async Task ProcessAsync_NullRequestType_ThrowsArgumentException()
    {
        var orchestrator = CreateOrchestrator();

        var act = async () => await orchestrator.ProcessAsync<string>(
            new object(), "msg-1", null!, "corr", null, () => default);

        (await Should.ThrowAsync<ArgumentException>(act)).ParamName.ShouldBe("requestType");
    }

    [Fact]
    public async Task ProcessAsync_EmptyRequestType_ThrowsArgumentException()
    {
        var orchestrator = CreateOrchestrator();

        var act = async () => await orchestrator.ProcessAsync<string>(
            new object(), "msg-1", "", "corr", null, () => default);

        (await Should.ThrowAsync<ArgumentException>(act)).ParamName.ShouldBe("requestType");
    }

    [Fact]
    public async Task ProcessAsync_NullProcessCallback_ThrowsArgumentNullException()
    {
        var orchestrator = CreateOrchestrator();

        var act = async () => await orchestrator.ProcessAsync<string>(
            new object(), "msg-1", "type", "corr", null, null!);

        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("processCallback");
    }

    [Fact]
    public async Task ProcessAsync_NullMetadataWithCachedError_ReplaysCachedErrorWithItsCategory()
    {
        var cached = Substitute.For<IInboxMessage>();
        cached.IsProcessed.Returns(true);
        cached.Response.Returns("{\"isSuccess\":false,\"errorMessage\":\"biz.rule\",\"errorCategory\":5}");
        var store = Substitute.For<IInboxStore>();
        store.GetMessageAsync(InboxMessageKey.Create(InboxMessageKey.DefaultTenant, typeof(object), "msg-1"), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Either<EncinaError, Option<IInboxMessage>>>(Option<IInboxMessage>.Some(cached)));
        var orchestrator = new InboxOrchestrator(
            store,
            new InboxOptions(),
            NullLogger<InboxOrchestrator>.Instance,
            Substitute.For<IInboxMessageFactory>(),
            new JsonMessageSerializer());

        var result = await orchestrator.ProcessAsync<string>(
            new object(), "msg-1", "type", "corr", null,
            () => ValueTask.FromResult<Either<EncinaError, string>>("never"));

        var error = result.LeftToArray()[0];
        error.GetCode().IfNone(string.Empty).ShouldBe(InboxErrorCodes.CachedError);
        error.GetCategory().ShouldBe(ErrorCategory.NotFound);
    }

    #endregion

    #region InboxPipelineBehavior Constructor

    [Fact]
    public void InboxPipelineBehavior_NullOrchestrator_ThrowsArgumentNullException()
    {
        var act = () => new InboxPipelineBehavior<TestRequest, string>(null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("orchestrator");
    }

    [Fact]
    public async Task InboxPipelineBehavior_ContextWithNoIdentity_IsTreatedAsAnonymous()
    {
        // IRequestContext.Identity may be null for a context a gate did not build: the behavior must not throw.
        var store = Substitute.For<IInboxStore>();
        store.GetMessageAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Either<EncinaError, Option<IInboxMessage>>>(Option<IInboxMessage>.None));
        store.AddAsync(Arg.Any<IInboxMessage>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Either<EncinaError, Unit>>(Unit.Default));
        store.MarkAsProcessedAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Either<EncinaError, Unit>>(Unit.Default));
        var orchestrator = new InboxOrchestrator(
            store,
            new InboxOptions(),
            NullLogger<InboxOrchestrator>.Instance,
            Substitute.For<IInboxMessageFactory>(),
            new JsonMessageSerializer());
        var behavior = new InboxPipelineBehavior<IdempotentTestRequest, string>(orchestrator);
        var context = Substitute.For<IRequestContext>();
        context.IdempotencyKey.Returns("client-key");
        context.CorrelationId.Returns("corr");
        context.Identity.Returns((RequestIdentity)null!);

        var result = await behavior.Handle(
            new IdempotentTestRequest(), context,
            () => ValueTask.FromResult<Either<EncinaError, string>>("ok"),
            CancellationToken.None);

        result.IsRight.ShouldBeTrue();
        await store.Received(1).GetMessageAsync(
            InboxMessageKey.Create(InboxMessageKey.DefaultTenant, typeof(IdempotentTestRequest), "client-key"),
            Arg.Any<CancellationToken>());
    }

    #endregion

    #region Helpers

    private static InboxOrchestrator CreateOrchestrator()
    {
        return new InboxOrchestrator(
            Substitute.For<IInboxStore>(),
            new InboxOptions(),
            NullLogger<InboxOrchestrator>.Instance,
            Substitute.For<IInboxMessageFactory>(),
            Substitute.For<IMessageSerializer>());
    }

    private sealed class TestRequest : IRequest<string>
    {
    }

    private sealed class IdempotentTestRequest : IRequest<string>, IIdempotentRequest
    {
    }

    #endregion
}
