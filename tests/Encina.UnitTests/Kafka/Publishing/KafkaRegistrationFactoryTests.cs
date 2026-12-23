using Confluent.Kafka;
using Encina.Kafka;

namespace Encina.UnitTests.Kafka.Publishing;

/// <summary>
/// Tests the producer factory registered by <c>AddEncinaKafka</c>; building a producer does not connect
/// to a broker, so every <c>Acks</c> mapping can be exercised without one.
/// </summary>
public sealed class KafkaRegistrationFactoryTests
{
    [Theory]
    [InlineData("all")]
    [InlineData("none")]
    [InlineData("leader")]
    [InlineData("None")]
    [InlineData("LEADER")]
    public void AddEncinaKafka_ProducerFactory_BuildsAProducerForEveryAcksSetting(string acks)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEncinaKafka(o =>
        {
            o.BootstrapServers = "localhost:1";
            o.Acks = acks;
            o.EnableIdempotence = acks == "all";
        });

        using var provider = services.BuildServiceProvider();
        var producer = provider.GetRequiredService<IProducer<string, byte[]>>();

        producer.ShouldNotBeNull();
        producer.Dispose();
    }

    [Theory]
    [InlineData("bogus")]
    [InlineData("")]
    [InlineData("   ")]
    public void AddEncinaKafka_WithUnrecognizedAcks_ThrowsAtRegistrationNamingAcceptedValues(string acks)
    {
        var services = new ServiceCollection();

        var exception = Should.Throw<ArgumentException>(() => services.AddEncinaKafka(o => o.Acks = acks));

        exception.Message.ShouldContain("Acks");
        exception.Message.ShouldContain("all, none, leader");
        services.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("none")]
    [InlineData("leader")]
    public void AddEncinaKafka_IdempotenceWithWeakerAcks_ThrowsAtRegistrationNamingBothProperties(string acks)
    {
        var services = new ServiceCollection();

        var exception = Should.Throw<ArgumentException>(() => services.AddEncinaKafka(o =>
        {
            o.EnableIdempotence = true;
            o.Acks = acks;
        }));

        exception.Message.ShouldContain("Acks");
        exception.Message.ShouldContain("EnableIdempotence");
        services.ShouldBeEmpty();
    }

    [Fact]
    public void AddEncinaKafka_WithOAuthBearer_ThrowsAtRegistrationNamingTheProperty()
    {
        var services = new ServiceCollection();

        var exception = Should.Throw<ArgumentException>(() => services.AddEncinaKafka(o =>
            o.SaslMechanism = SaslMechanism.OAuthBearer));

        exception.Message.ShouldContain("SaslMechanism");
        exception.Message.ShouldContain("OAuthBearer");
        services.ShouldBeEmpty();
    }

    [Fact]
    public void AddEncinaKafka_WithAMissingCaFile_FailsWhenTheProducerIsBuilt()
    {
        var services = new ServiceCollection();
        services.AddEncinaKafka(o =>
        {
            o.BootstrapServers = "localhost:1";
            o.SecurityProtocol = SecurityProtocol.Ssl;
            o.SslCaLocation = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName(), "missing-ca.pem");
        });
        using var provider = services.BuildServiceProvider();

        Should.Throw<InvalidOperationException>(() => provider.GetRequiredService<IProducer<string, byte[]>>());
    }

    [Fact]
    public void AddEncinaKafka_WithRealProducerFactory_BuildsWithScopeAndBuildValidation()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEncinaKafka(o => o.BootstrapServers = "localhost:1");

        using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<IKafkaMessagePublisher>().ShouldNotBeNull();
    }
}
