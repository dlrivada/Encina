using Confluent.Kafka;

using Encina.Kafka;
using Encina.Kafka.Health;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

using Shouldly;

namespace Encina.GuardTests.Kafka;

/// <summary>
/// Guard tests for Encina.Kafka covering constructor and method null guards.
/// </summary>
[Trait("Category", "Guard")]
public sealed class KafkaGuardTests
{
    private static readonly IProducer<string, byte[]> Producer = Substitute.For<IProducer<string, byte[]>>();

    // ─── KafkaMessagePublisher constructor guards ───

    [Fact]
    public void Constructor_NullProducer_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new KafkaMessagePublisher(null!,
                NullLogger<KafkaMessagePublisher>.Instance,
                Options.Create(new EncinaKafkaOptions())));
    }

    [Fact]
    public void Constructor_NullLogger_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new KafkaMessagePublisher(Producer, null!,
                Options.Create(new EncinaKafkaOptions())));
    }

    [Fact]
    public void Constructor_NullOptions_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            new KafkaMessagePublisher(Producer,
                NullLogger<KafkaMessagePublisher>.Instance, null!));
    }

    [Fact]
    public void Constructor_ValidArgs_Constructs()
    {
        var sut = new KafkaMessagePublisher(Producer,
            NullLogger<KafkaMessagePublisher>.Instance,
            Options.Create(new EncinaKafkaOptions()));
        sut.ShouldNotBeNull();
    }

    // ─── KafkaMessagePublisher method guards ───

    [Fact]
    public async Task ProduceAsync_NullTopicAndKey_FallBackToTheConfiguredDefaultTopic()
    {
        var producer = Substitute.For<IProducer<string, byte[]>>();
        var sut = new KafkaMessagePublisher(producer,
            NullLogger<KafkaMessagePublisher>.Instance,
            Options.Create(new EncinaKafkaOptions { DefaultEventTopic = "default-events" }));

        await sut.ProduceAsync(new object(), topic: null, key: null, messageId: null);

        await producer.Received(1).ProduceAsync(
            "default-events",
            Arg.Is<Message<string, byte[]>>(m => !string.IsNullOrEmpty(m.Key)),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ProduceWithHeadersAsync_NullTopicAndKey_FallBackToTheConfiguredDefaultTopic()
    {
        var producer = Substitute.For<IProducer<string, byte[]>>();
        var sut = new KafkaMessagePublisher(producer,
            NullLogger<KafkaMessagePublisher>.Instance,
            Options.Create(new EncinaKafkaOptions { DefaultEventTopic = "default-events" }));

        await sut.ProduceWithHeadersAsync(new object(), new Dictionary<string, byte[]>(), topic: null, key: null);

        await producer.Received(1).ProduceAsync(
            "default-events",
            Arg.Any<Message<string, byte[]>>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ProduceAsync_NullMessage_Throws()
    {
        var sut = new KafkaMessagePublisher(Producer,
            NullLogger<KafkaMessagePublisher>.Instance,
            Options.Create(new EncinaKafkaOptions()));

        await Should.ThrowAsync<ArgumentNullException>(
            async () => await sut.ProduceAsync<object>(null!));
    }

    [Fact]
    public async Task ProduceBatchAsync_NullMessages_Throws()
    {
        var sut = new KafkaMessagePublisher(Producer,
            NullLogger<KafkaMessagePublisher>.Instance,
            Options.Create(new EncinaKafkaOptions()));

        await Should.ThrowAsync<ArgumentNullException>(
            () => sut.ProduceBatchAsync<object>(null!).AsTask());
    }

    [Fact]
    public async Task ProduceWithHeadersAsync_NullMessage_Throws()
    {
        var sut = new KafkaMessagePublisher(Producer,
            NullLogger<KafkaMessagePublisher>.Instance,
            Options.Create(new EncinaKafkaOptions()));

        await Should.ThrowAsync<ArgumentNullException>(
            () => sut.ProduceWithHeadersAsync<object>(null!, new Dictionary<string, byte[]>()).AsTask());
    }

    [Fact]
    public async Task ProduceWithHeadersAsync_NullHeaders_Throws()
    {
        var sut = new KafkaMessagePublisher(Producer,
            NullLogger<KafkaMessagePublisher>.Instance,
            Options.Create(new EncinaKafkaOptions()));

        await Should.ThrowAsync<ArgumentNullException>(
            () => sut.ProduceWithHeadersAsync(new { Id = 1 }, (IDictionary<string, byte[]>)null!).AsTask());
    }

    // ─── KafkaHealthCheck ───

    [Fact]
    public void KafkaHealthCheck_Constructs()
    {
        using var sp = new ServiceCollection().BuildServiceProvider();
        var sut = new KafkaHealthCheck(sp, null);
        sut.ShouldNotBeNull();
    }

    // ─── ServiceCollectionExtensions ───

    [Fact]
    public void AddEncinaKafka_NullServices_Throws()
    {
        Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddEncinaKafka(_ => { }));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("bogus")]
    public void AddEncinaKafka_UnrecognizedAcks_Throws(string? acks)
    {
        Should.Throw<ArgumentException>(() =>
            new ServiceCollection().AddEncinaKafka(o => o.Acks = acks!));
    }

    [Theory]
    [InlineData("none")]
    [InlineData("leader")]
    public void AddEncinaKafka_IdempotenceWithWeakerAcks_Throws(string acks)
    {
        Should.Throw<ArgumentException>(() =>
            new ServiceCollection().AddEncinaKafka(o => o.Acks = acks));
    }

    [Fact]
    public void AddEncinaKafka_OAuthBearerMechanism_Throws()
    {
        Should.Throw<ArgumentException>(() =>
            new ServiceCollection().AddEncinaKafka(o => o.SaslMechanism = SaslMechanism.OAuthBearer));
    }

    [Fact]
    public void AddEncinaKafka_ValidServices_RegistersExpectedServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        var result = services.AddEncinaKafka(o =>
            o.BootstrapServers = "localhost:9092");

        result.ShouldNotBeNull();

        ServiceDescriptor? publisherRegistration = null;
        foreach (var service in services)
        {
            if (service.ServiceType == typeof(IKafkaMessagePublisher))
            {
                publisherRegistration = service;
                break;
            }
        }

        publisherRegistration.ShouldNotBeNull();
        publisherRegistration!.ImplementationType.ShouldBe(typeof(KafkaMessagePublisher));
        publisherRegistration.Lifetime.ShouldBe(ServiceLifetime.Scoped);
    }

    // ─── EncinaKafkaOptions ───

    [Fact]
    public void EncinaKafkaOptions_Defaults()
    {
        var options = new EncinaKafkaOptions();

        options.ShouldNotBeNull();
        options.BootstrapServers.ShouldBe("localhost:9092");
        options.GroupId.ShouldBe("encina-consumer");
        options.DefaultCommandTopic.ShouldBe("encina-commands");
        options.DefaultEventTopic.ShouldBe("encina-events");
        options.AutoOffsetReset.ShouldBe("earliest");
        options.EnableAutoCommit.ShouldBeFalse();
        options.Acks.ShouldBe("all");
        options.EnableIdempotence.ShouldBeTrue();
        options.MessageTimeoutMs.ShouldBe(30000);
    }

    [Fact]
    public void EncinaKafkaOptions_NullSecuritySettings_AreAccepted()
    {
        var options = new EncinaKafkaOptions
        {
            SecurityProtocol = null,
            SaslMechanism = null,
            SaslUsername = null,
            SaslPassword = null,
            SslCaLocation = null,
            SslCertificateLocation = null,
            SslKeyLocation = null,
            SslKeyPassword = null
        };

        var services = new ServiceCollection();
        services.AddEncinaKafka(o =>
        {
            o.SecurityProtocol = options.SecurityProtocol;
            o.SaslMechanism = options.SaslMechanism;
            o.SaslUsername = options.SaslUsername;
            o.SaslPassword = options.SaslPassword;
            o.SslCaLocation = options.SslCaLocation;
            o.SslCertificateLocation = options.SslCertificateLocation;
            o.SslKeyLocation = options.SslKeyLocation;
            o.SslKeyPassword = options.SslKeyPassword;
        });
        using var provider = services.BuildServiceProvider();
        var registered = provider.GetRequiredService<IOptions<EncinaKafkaOptions>>().Value;

        registered.SecurityProtocol.ShouldBeNull();
        registered.SaslMechanism.ShouldBeNull();
        registered.SaslUsername.ShouldBeNull();
        registered.SaslPassword.ShouldBeNull();
        registered.SslCaLocation.ShouldBeNull();
        registered.SslCertificateLocation.ShouldBeNull();
        registered.SslKeyLocation.ShouldBeNull();
        registered.SslKeyPassword.ShouldBeNull();
        options.ToString().ShouldContain(nameof(EncinaKafkaOptions.BootstrapServers));
    }

    // ─── KafkaDeliveryResult record ───

    [Fact]
    public void KafkaDeliveryResult_PropertiesAssignable()
    {
        var result = new KafkaDeliveryResult(
            Topic: "test-topic",
            Partition: 0,
            Offset: 42,
            Timestamp: DateTimeOffset.UtcNow);

        result.Topic.ShouldBe("test-topic");
        result.Partition.ShouldBe(0);
        result.Offset.ShouldBe(42);
    }
}
