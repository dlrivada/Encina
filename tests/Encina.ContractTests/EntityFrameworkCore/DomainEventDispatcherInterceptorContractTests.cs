using Encina.DomainModeling;
using Encina.EntityFrameworkCore.DomainEvents;
using LanguageExt;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Encina.ContractTests.EntityFrameworkCore;

/// <summary>
/// The <see cref="ISaveChangesInterceptor"/> contract of <see cref="DomainEventDispatcherInterceptor"/> run against a
/// real EF Core context: the interceptor is an EF Core save-changes interceptor, publishes the events of the
/// tracked aggregates after a successful save (asynchronous and synchronous), clears them afterwards, skips a
/// disabled configuration, skips events that are not notifications and surfaces a failed publish as
/// <see cref="DomainEventDispatchException"/> only when the options ask for it.
/// </summary>
[Trait("Category", "Contract")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "CA2012:Use ValueTasks correctly", Justification = "NSubstitute setup and verification of a ValueTask-returning member")]
public sealed class DomainEventDispatcherInterceptorContractTests
{
    private sealed class OrderAggregate : AggregateRoot<Guid>
    {
        public OrderAggregate() : base(Guid.NewGuid()) { }

        public string Name { get; set; } = string.Empty;

        public void Raise(IDomainEvent domainEvent) => RaiseDomainEvent(domainEvent);
    }

    private sealed record OrderPlaced(Guid OrderId) : IDomainEvent, INotification
    {
        public Guid EventId { get; init; } = Guid.NewGuid();
        public DateTime OccurredAtUtc { get; init; } = DateTime.UtcNow;
    }

    private sealed record InternalOnlyEvent(string Data) : IDomainEvent
    {
        public Guid EventId { get; init; } = Guid.NewGuid();
        public DateTime OccurredAtUtc { get; init; } = DateTime.UtcNow;
    }

    private sealed class OrdersDb(DbContextOptions<OrdersDb> options) : DbContext(options)
    {
        public DbSet<OrderAggregate> Orders => Set<OrderAggregate>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<OrderAggregate>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).ValueGeneratedNever();
                entity.Ignore(e => e.DomainEvents);
                entity.Ignore(e => e.RowVersion);
            });
        }
    }

    private static (OrdersDb Db, IEncina Encina) CreateDb(DomainEventDispatcherOptions options, Either<EncinaError, Unit>? publishResult = null)
    {
        var encina = Substitute.For<IEncina>();
        encina.Publish(Arg.Any<INotification>(), Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, Unit>>(publishResult ?? Unit.Default));

        var provider = new ServiceCollection().AddSingleton(encina).BuildServiceProvider();
        var interceptor = new DomainEventDispatcherInterceptor(
            provider, options, NullLogger<DomainEventDispatcherInterceptor>.Instance);

        var dbOptions = new DbContextOptionsBuilder<OrdersDb>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(interceptor)
            .Options;

        return (new OrdersDb(dbOptions), encina);
    }

    private static OrderAggregate NewOrderWith(params IDomainEvent[] events)
    {
        var order = new OrderAggregate();
        foreach (var domainEvent in events)
        {
            order.Raise(domainEvent);
        }

        return order;
    }

    [Fact]
    public void IsASealedSaveChangesInterceptor()
    {
        var sut = new DomainEventDispatcherInterceptor(
            new ServiceCollection().BuildServiceProvider(),
            new DomainEventDispatcherOptions(),
            NullLogger<DomainEventDispatcherInterceptor>.Instance);

        sut.ShouldBeAssignableTo<ISaveChangesInterceptor>();
        sut.ShouldBeAssignableTo<SaveChangesInterceptor>();
        typeof(DomainEventDispatcherInterceptor).IsSealed.ShouldBeTrue();
    }

    [Fact]
    public async Task SaveChangesAsync_PublishesEachNotificationOnce_AndClearsTheEvents()
    {
        var (db, encina) = CreateDb(new DomainEventDispatcherOptions());
        await using var _ = db;
        var order = NewOrderWith(new OrderPlaced(Guid.NewGuid()), new OrderPlaced(Guid.NewGuid()));
        db.Orders.Add(order);

        await db.SaveChangesAsync();

        await encina.Received(2).Publish(Arg.Any<INotification>(), Arg.Any<CancellationToken>());
        order.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public async Task SaveChangesAsync_WithClearingDisabled_KeepsTheEventsOnTheAggregate()
    {
        var (db, encina) = CreateDb(new DomainEventDispatcherOptions { ClearEventsAfterDispatch = false });
        await using var _ = db;
        var order = NewOrderWith(new OrderPlaced(Guid.NewGuid()));
        db.Orders.Add(order);

        await db.SaveChangesAsync();

        await encina.Received(1).Publish(Arg.Any<INotification>(), Arg.Any<CancellationToken>());
        order.DomainEvents.Count.ShouldBe(1);
    }

    [Fact]
    public void SaveChanges_Synchronous_PublishesTheNotifications()
    {
        var (db, encina) = CreateDb(new DomainEventDispatcherOptions());
        using var _ = db;
        db.Orders.Add(NewOrderWith(new OrderPlaced(Guid.NewGuid())));

        db.SaveChanges();

        encina.Received(1).Publish(Arg.Any<INotification>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SaveChangesAsync_WhenDisabled_PublishesNothing()
    {
        var (db, encina) = CreateDb(new DomainEventDispatcherOptions { Enabled = false });
        await using var _ = db;
        db.Orders.Add(NewOrderWith(new OrderPlaced(Guid.NewGuid())));

        await db.SaveChangesAsync();

        await encina.DidNotReceive().Publish(Arg.Any<INotification>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SaveChangesAsync_SkipsEventsThatAreNotNotifications(bool requireNotification)
    {
        var (db, encina) = CreateDb(new DomainEventDispatcherOptions { RequireINotification = requireNotification });
        await using var _ = db;
        db.Orders.Add(NewOrderWith(new InternalOnlyEvent("x")));

        await db.SaveChangesAsync();

        await encina.DidNotReceive().Publish(Arg.Any<INotification>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SaveChangesAsync_FailedPublish_WithStopOnFirstError_ThrowsDomainEventDispatchException()
    {
        var failure = EncinaErrors.Create("test.publish_failed", "publish failed");
        var (db, _) = CreateDb(new DomainEventDispatcherOptions { StopOnFirstError = true }, failure);
        await using var _ = db;
        db.Orders.Add(NewOrderWith(new OrderPlaced(Guid.NewGuid())));

        var thrown = await Should.ThrowAsync<DomainEventDispatchException>(() => db.SaveChangesAsync());

        thrown.ErrorCode.ShouldBe("test.publish_failed");
    }

    [Fact]
    public async Task SaveChangesAsync_FailedPublish_WithoutStopOnFirstError_DoesNotThrow()
    {
        var failure = EncinaErrors.Create("test.publish_failed", "publish failed");
        var (db, encina) = CreateDb(new DomainEventDispatcherOptions { StopOnFirstError = false }, failure);
        await using var _ = db;
        db.Orders.Add(NewOrderWith(new OrderPlaced(Guid.NewGuid())));

        var saved = await db.SaveChangesAsync();

        saved.ShouldBe(1);
        await encina.Received(1).Publish(Arg.Any<INotification>(), Arg.Any<CancellationToken>());
    }
}
