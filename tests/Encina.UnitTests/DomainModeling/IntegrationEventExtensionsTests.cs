using Encina.DomainModeling;

namespace Encina.UnitTests.DomainModeling;

/// <summary>
/// Unit tests for the integration event mapping extensions and their error types.
/// </summary>
public class IntegrationEventExtensionsTests
{
    private sealed record Placed(int Number) : DomainEvent;

    private sealed record Enriched(int Number) : IDomainEvent, IIntegrationEvent
    {
        public Guid EventId { get; } = Guid.NewGuid();

        public DateTime OccurredAtUtc { get; }

        public int EventVersion => 1;

        public string? CorrelationId => null;
    }

    private sealed record Published(string Reference) : IntegrationEvent;

    private sealed class EnrichingMapper : IDomainEventToIntegrationEventMapper<Placed, Enriched>
    {
        public Enriched Map(Placed domainEvent) => new(domainEvent.Number * 10);
    }

    private sealed class PublishingMapper : IDomainEventToIntegrationEventMapper<Enriched, Published>
    {
        public Published Map(Enriched domainEvent) => new($"ref-{domainEvent.Number}");
    }

    private sealed class CountingMapper : IDomainEventToIntegrationEventMapper<Placed, Published>
    {
        public int Calls { get; private set; }

        public Published Map(Placed domainEvent)
        {
            Calls++;
            return new Published($"ref-{domainEvent.Number}");
        }
    }

    private sealed class AsyncMapper : IAsyncDomainEventToIntegrationEventMapper<Placed, Published>
    {
        public List<CancellationToken> Tokens { get; } = [];

        public Task<Published> MapAsync(Placed domainEvent, CancellationToken cancellationToken = default)
        {
            Tokens.Add(cancellationToken);
            return Task.FromResult(new Published($"ref-{domainEvent.Number}"));
        }
    }

    [Fact]
    public void MapTo_ReturnsTheMappersResult()
        => new Placed(7).MapTo(new CountingMapper()).Reference.ShouldBe("ref-7");

    [Fact]
    public async Task MapToAsync_ReturnsTheMappersResultAndForwardsTheToken()
    {
        using var source = new CancellationTokenSource();
        var mapper = new AsyncMapper();

        var result = await new Placed(7).MapToAsync(mapper, source.Token);

        result.Reference.ShouldBe("ref-7");
        mapper.Tokens.ShouldBe([source.Token]);
    }

    [Fact]
    public void MapAll_MapsLazilyInOrder()
    {
        var mapper = new CountingMapper();

        var results = new[] { new Placed(1), new Placed(2) }.MapAll(mapper);

        mapper.Calls.ShouldBe(0);
        results.Select(r => r.Reference).ShouldBe(["ref-1", "ref-2"]);
        mapper.Calls.ShouldBe(2);
    }

    [Fact]
    public async Task MapAllAsync_MapsEveryEventInOrder()
    {
        using var source = new CancellationTokenSource();
        var mapper = new AsyncMapper();

        var results = await new[] { new Placed(1), new Placed(2) }.MapAllAsync(mapper, source.Token);

        results.Select(r => r.Reference).ShouldBe(["ref-1", "ref-2"]);
        mapper.Tokens.ShouldBe([source.Token, source.Token]);
    }

    [Fact]
    public void Compose_FeedsTheFirstResultIntoTheSecondMapper()
    {
        var composed = new EnrichingMapper().Compose<Placed, Enriched, Published>(new PublishingMapper());

        composed.Map(new Placed(4)).Reference.ShouldBe("ref-40");
    }

    [Fact]
    public void MappingErrorFactories_DescribeEachFailure()
    {
        var cause = new TimeoutException();

        var missing = IntegrationEventMappingError.MissingField<Placed, Published>("Number");
        var invalid = IntegrationEventMappingError.ValidationFailed<Placed, Published>("too small");
        var lookup = IntegrationEventMappingError.LookupFailed<Placed, Published>("customer", cause);

        missing.ErrorCode.ShouldBe("MAPPING_MISSING_FIELD");
        missing.Message.ShouldBe("Required field 'Number' is missing or null");
        missing.DomainEventType.ShouldBe(typeof(Placed));
        missing.IntegrationEventType.ShouldBe(typeof(Published));
        invalid.ErrorCode.ShouldBe("MAPPING_VALIDATION_FAILED");
        invalid.Message.ShouldBe("Validation failed: too small");
        lookup.ErrorCode.ShouldBe("MAPPING_LOOKUP_FAILED");
        lookup.Message.ShouldBe("Failed to lookup resource: customer");
        lookup.InnerException.ShouldBeSameAs(cause);
    }

    [Fact]
    public void PublishErrorFactories_DescribeEachFailure()
    {
        var eventId = Guid.NewGuid();
        var cause = new InvalidOperationException("down");

        var serialization = IntegrationEventPublishError.SerializationFailed<Published>(eventId, cause);
        var outbox = IntegrationEventPublishError.OutboxStoreFailed<Published>(eventId, cause);
        var broker = IntegrationEventPublishError.BrokerFailed<Published>(eventId, "bus", cause);

        serialization.ErrorCode.ShouldBe("PUBLISH_SERIALIZATION_FAILED");
        serialization.Message.ShouldBe("Failed to serialize event: down");
        outbox.ErrorCode.ShouldBe("PUBLISH_OUTBOX_FAILED");
        outbox.Message.ShouldBe("Failed to store event in outbox: down");
        broker.ErrorCode.ShouldBe("PUBLISH_BROKER_FAILED");
        broker.Message.ShouldBe("Failed to publish to broker 'bus': down");

        foreach (var error in new[] { serialization, outbox, broker })
        {
            error.EventId.ShouldBe(eventId);
            error.EventType.ShouldBe(typeof(Published));
            error.InnerException.ShouldBeSameAs(cause);
        }
    }
}
