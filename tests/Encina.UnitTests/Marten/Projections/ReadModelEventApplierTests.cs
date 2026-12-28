using System.Reflection;
using Encina.Marten.Projections;
using Marten;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using Counter = Encina.UnitTests.Marten.Projections.InlineProjectionDispatcherBehaviorTests;

namespace Encina.UnitTests.Marten.Projections;

/// <summary>
/// Exercises <see cref="ReadModelEventApplier"/>, which the inline dispatcher and the rebuild share.
/// </summary>
public sealed class ReadModelEventApplierTests
{
    private readonly IDocumentSession _session = Substitute.For<IDocumentSession>();
    private readonly Counter.CounterProjection _projection = new();
    private readonly ProjectionRegistration _registration = new(typeof(Counter.CounterProjection), typeof(Counter.CounterReadModel));
    private readonly Guid _streamId = Guid.NewGuid();

    private static ReadModelEventApplier CreateSut(bool trackQueuedRows = false) =>
        new(NullLogger.Instance, trackQueuedRows);

    private Task<bool> ApplyAsync(ReadModelEventApplier sut, object domainEvent) =>
        sut.ApplyAsync(
            _session,
            _projection,
            domainEvent,
            new ProjectionContext(_streamId, 1, 0, DateTime.UnixEpoch),
            _registration,
            CancellationToken.None);

    private void StoredRowIs(Counter.CounterReadModel? row) =>
        _session.LoadAsync<Counter.CounterReadModel>(_streamId, Arg.Any<CancellationToken>()).Returns(row);

    [Fact]
    public async Task ApplyAsync_CreatorEventAndNoRow_QueuesStoreWithoutSaving()
    {
        StoredRowIs(null);

        var queued = await ApplyAsync(CreateSut(), new Counter.CounterCreated("first"));

        queued.ShouldBeTrue();
        _session.Received(1).Store(Arg.Is<Counter.CounterReadModel[]>(rows => rows.Length == 1 && rows[0].Id == _streamId && rows[0].Name == "first"));
        await _session.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ApplyAsync_CreatorEventAndExistingRow_QueuesNothing()
    {
        StoredRowIs(new Counter.CounterReadModel { Id = _streamId });

        var queued = await ApplyAsync(CreateSut(), new Counter.CounterCreated("again"));

        queued.ShouldBeFalse();
        _session.DidNotReceiveWithAnyArgs().Store(Arg.Any<Counter.CounterReadModel[]>());
    }

    [Fact]
    public async Task ApplyAsync_HandlerEventAndExistingRow_QueuesTheUpdatedRow()
    {
        StoredRowIs(new Counter.CounterReadModel { Id = _streamId, Count = 2 });

        var queued = await ApplyAsync(CreateSut(), new Counter.CounterIncremented());

        queued.ShouldBeTrue();
        _session.Received(1).Store(Arg.Is<Counter.CounterReadModel[]>(rows => rows.Length == 1 && rows[0].Count == 3));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ApplyAsync_HandlerOrDeleterEventAndNoRow_IsSkipped(bool delete)
    {
        StoredRowIs(null);
        object domainEvent = delete ? new Counter.CounterRemoved() : new Counter.CounterIncremented();

        var queued = await ApplyAsync(CreateSut(), domainEvent);

        queued.ShouldBeFalse();
        _session.DidNotReceiveWithAnyArgs().Store(Arg.Any<Counter.CounterReadModel[]>());
        _session.DidNotReceiveWithAnyArgs().Delete<Counter.CounterReadModel>(Arg.Any<Guid>());
    }

    [Fact]
    public async Task ApplyAsync_DeleterEventAndExistingRow_QueuesDeleteWithoutSaving()
    {
        StoredRowIs(new Counter.CounterReadModel { Id = _streamId });

        var queued = await ApplyAsync(CreateSut(), new Counter.CounterRemoved());

        queued.ShouldBeTrue();
        _session.Received(1).Delete<Counter.CounterReadModel>(_streamId);
        await _session.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ApplyAsync_EventWithoutHandler_QueuesNothing()
    {
        var queued = await ApplyAsync(CreateSut(), new Unhandled());

        queued.ShouldBeFalse();
        _session.DidNotReceiveWithAnyArgs().Store(Arg.Any<Counter.CounterReadModel[]>());
    }

    [Fact]
    public async Task ApplyAsync_HandlerThrows_PropagatesAndQueuesNothing()
    {
        StoredRowIs(null);

        var exception = await Should.ThrowAsync<TargetInvocationException>(
            () => ApplyAsync(CreateSut(), new Counter.CounterCreated("explode")));

        exception.InnerException.ShouldBeOfType<InvalidOperationException>();
        _session.DidNotReceiveWithAnyArgs().Store(Arg.Any<Counter.CounterReadModel[]>());
    }

    [Fact]
    public async Task ApplyAsync_StoreThrows_PropagatesTheSessionExceptionUnwrapped()
    {
        StoredRowIs(null);
        _session.When(s => s.Store(Arg.Any<Counter.CounterReadModel[]>()))
            .Throw(new InvalidOperationException("store failed"));

        await Should.ThrowAsync<InvalidOperationException>(
            () => ApplyAsync(CreateSut(), new Counter.CounterCreated("first")));
    }

    [Fact]
    public async Task ApplyAsync_LoadFails_PropagatesTheSessionException()
    {
        _session.LoadAsync<Counter.CounterReadModel>(_streamId, Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("load failed"));

        await Should.ThrowAsync<InvalidOperationException>(
            () => ApplyAsync(CreateSut(), new Counter.CounterCreated("first")));
    }

    [Fact]
    public async Task ApplyAsync_TrackingQueuedRows_LaterEventsSeeTheQueuedRow()
    {
        StoredRowIs(null);
        var sut = CreateSut(trackQueuedRows: true);

        await ApplyAsync(sut, new Counter.CounterCreated("first"));
        var queued = await ApplyAsync(sut, new Counter.CounterIncremented());

        queued.ShouldBeTrue();
        _session.Received(2).Store(Arg.Is<Counter.CounterReadModel[]>(rows => rows[0].Count == 1));
    }

    [Fact]
    public async Task ApplyAsync_TrackingQueuedRows_QueuedDeleteHidesTheStoredRow()
    {
        StoredRowIs(new Counter.CounterReadModel { Id = _streamId });
        var sut = CreateSut(trackQueuedRows: true);

        await ApplyAsync(sut, new Counter.CounterRemoved());
        var queued = await ApplyAsync(sut, new Counter.CounterIncremented());

        queued.ShouldBeFalse();
        _session.DidNotReceiveWithAnyArgs().Store(Arg.Any<Counter.CounterReadModel[]>());
    }

    [Fact]
    public async Task ApplyAsync_TrackingQueuedRows_CreatorAfterAQueuedDeleteCreatesTheRowAgain()
    {
        StoredRowIs(new Counter.CounterReadModel { Id = _streamId });
        var sut = CreateSut(trackQueuedRows: true);

        await ApplyAsync(sut, new Counter.CounterRemoved());
        var queued = await ApplyAsync(sut, new Counter.CounterCreated("again"));

        queued.ShouldBeTrue();
        _session.Received(1).Store(Arg.Is<Counter.CounterReadModel[]>(rows => rows[0].Name == "again"));
    }

    [Fact]
    public async Task ApplyAsync_NotTracking_LoadsTheRowForEveryEvent()
    {
        StoredRowIs(null);
        var sut = CreateSut();

        await ApplyAsync(sut, new Counter.CounterCreated("first"));
        var queued = await ApplyAsync(sut, new Counter.CounterIncremented());

        queued.ShouldBeFalse();
        await _session.Received(2).LoadAsync<Counter.CounterReadModel>(_streamId, Arg.Any<CancellationToken>());
    }

    private sealed record Unhandled;
}
