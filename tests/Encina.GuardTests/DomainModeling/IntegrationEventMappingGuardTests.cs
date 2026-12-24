using Encina.DomainModeling;

namespace Encina.GuardTests.DomainModeling;

/// <summary>
/// Guard tests for <see cref="IntegrationEventMappingExtensions"/> (the event mapper overloads,
/// not the <c>ResultMapper</c> ones).
/// </summary>
public class IntegrationEventMappingGuardTests
{
    public interface IBothEvent : IDomainEvent, IIntegrationEvent;

    private static IDomainEventToIntegrationEventMapper<IDomainEvent, IIntegrationEvent> Mapper()
        => Substitute.For<IDomainEventToIntegrationEventMapper<IDomainEvent, IIntegrationEvent>>();

    private static IAsyncDomainEventToIntegrationEventMapper<IDomainEvent, IIntegrationEvent> AsyncMapper()
        => Substitute.For<IAsyncDomainEventToIntegrationEventMapper<IDomainEvent, IIntegrationEvent>>();

    [Fact]
    public void SerializationFailed_NullException_Throws()
        => Should.Throw<ArgumentNullException>(
                () => IntegrationEventPublishError.SerializationFailed<IIntegrationEvent>(Guid.NewGuid(), null!))
            .ParamName.ShouldBe("exception");

    [Fact]
    public void OutboxStoreFailed_NullException_Throws()
        => Should.Throw<ArgumentNullException>(
                () => IntegrationEventPublishError.OutboxStoreFailed<IIntegrationEvent>(Guid.NewGuid(), null!))
            .ParamName.ShouldBe("exception");

    [Fact]
    public void BrokerFailed_NullException_Throws()
        => Should.Throw<ArgumentNullException>(
                () => IntegrationEventPublishError.BrokerFailed<IIntegrationEvent>(Guid.NewGuid(), "broker", null!))
            .ParamName.ShouldBe("exception");

    [Fact]
    public void MapTo_NullDomainEvent_Throws()
        => Should.Throw<ArgumentNullException>(
                () => IntegrationEventMappingExtensions.MapTo<IDomainEvent, IIntegrationEvent>(null!, Mapper()))
            .ParamName.ShouldBe("domainEvent");

    [Fact]
    public void MapTo_NullMapper_Throws()
        => Should.Throw<ArgumentNullException>(
                () => Substitute.For<IDomainEvent>().MapTo<IDomainEvent, IIntegrationEvent>(null!))
            .ParamName.ShouldBe("mapper");

    [Fact]
    public void MapToAsync_NullDomainEvent_Throws()
        => Should.Throw<ArgumentNullException>(
                () => IntegrationEventMappingExtensions.MapToAsync<IDomainEvent, IIntegrationEvent>(null!, AsyncMapper()))
            .ParamName.ShouldBe("domainEvent");

    [Fact]
    public void MapToAsync_NullMapper_Throws()
        => Should.Throw<ArgumentNullException>(
                () => Substitute.For<IDomainEvent>().MapToAsync<IDomainEvent, IIntegrationEvent>(null!))
            .ParamName.ShouldBe("mapper");

    [Fact]
    public void MapAll_NullDomainEvents_Throws()
        => Should.Throw<ArgumentNullException>(
                () => IntegrationEventMappingExtensions.MapAll<IDomainEvent, IIntegrationEvent>(null!, Mapper()))
            .ParamName.ShouldBe("domainEvents");

    [Fact]
    public void MapAll_NullMapper_Throws()
        => Should.Throw<ArgumentNullException>(
                () => new List<IDomainEvent>().MapAll<IDomainEvent, IIntegrationEvent>(null!))
            .ParamName.ShouldBe("mapper");

    [Fact]
    public async Task MapAllAsync_NullDomainEvents_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(
                () => IntegrationEventMappingExtensions.MapAllAsync<IDomainEvent, IIntegrationEvent>(null!, AsyncMapper())))
            .ParamName.ShouldBe("domainEvents");

    [Fact]
    public async Task MapAllAsync_NullMapper_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(
                () => new List<IDomainEvent>().MapAllAsync<IDomainEvent, IIntegrationEvent>(null!)))
            .ParamName.ShouldBe("mapper");

    [Fact]
    public void TryMapTo_NullDomainEvent_ReturnsNone()
        => IntegrationEventMappingExtensions.TryMapTo<IDomainEvent, IIntegrationEvent>(null!, Mapper())
            .IsNone.ShouldBeTrue();

    [Fact]
    public void TryMapTo_NullMapper_ReturnsNone()
        => Substitute.For<IDomainEvent>().TryMapTo<IDomainEvent, IIntegrationEvent>(null!)
            .IsNone.ShouldBeTrue();

    [Fact]
    public void Compose_NullFirstMapper_Throws()
        => Should.Throw<ArgumentNullException>(
                () => IntegrationEventMappingExtensions.Compose<IDomainEvent, IBothEvent, IIntegrationEvent>(
                    null!,
                    Substitute.For<IDomainEventToIntegrationEventMapper<IBothEvent, IIntegrationEvent>>()))
            .ParamName.ShouldBe("firstMapper");

    [Fact]
    public void Compose_NullSecondMapper_Throws()
        => Should.Throw<ArgumentNullException>(
                () => Substitute.For<IDomainEventToIntegrationEventMapper<IDomainEvent, IBothEvent>>()
                    .Compose<IDomainEvent, IBothEvent, IIntegrationEvent>(null!))
            .ParamName.ShouldBe("secondMapper");
}
