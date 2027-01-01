using Confluent.Kafka;
using Encina.Kafka.Health;
using Encina.Messaging.Health;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Encina.Kafka;

/// <summary>
/// Extension methods for configuring Encina Kafka integration.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds Encina Kafka integration services.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Optional configuration action.</param>
    /// <returns>The service collection for chaining.</returns>
    /// <exception cref="ArgumentException">
    /// <see cref="EncinaKafkaOptions.Acks"/> is not <c>all</c>, <c>none</c> or <c>leader</c>, or it is not
    /// <c>all</c> while <see cref="EncinaKafkaOptions.EnableIdempotence"/> is on, or
    /// <see cref="EncinaKafkaOptions.SaslMechanism"/> is <c>OAuthBearer</c>.
    /// </exception>
    public static IServiceCollection AddEncinaKafka(
        this IServiceCollection services,
        Action<EncinaKafkaOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var options = new EncinaKafkaOptions();
        configure?.Invoke(options);
        ValidateAcks(options, nameof(configure));
        RejectOAuthBearer(options, nameof(configure));

        services.Configure<EncinaKafkaOptions>(opt =>
        {
            opt.BootstrapServers = options.BootstrapServers;
            opt.GroupId = options.GroupId;
            opt.DefaultCommandTopic = options.DefaultCommandTopic;
            opt.DefaultEventTopic = options.DefaultEventTopic;
            opt.AutoOffsetReset = options.AutoOffsetReset;
            opt.EnableAutoCommit = options.EnableAutoCommit;
            opt.Acks = options.Acks;
            opt.EnableIdempotence = options.EnableIdempotence;
            opt.MessageTimeoutMs = options.MessageTimeoutMs;
            opt.SecurityProtocol = options.SecurityProtocol;
            opt.SaslMechanism = options.SaslMechanism;
            opt.SaslUsername = options.SaslUsername;
            opt.SaslPassword = options.SaslPassword;
            opt.SslCaLocation = options.SslCaLocation;
            opt.SslCertificateLocation = options.SslCertificateLocation;
            opt.SslKeyLocation = options.SslKeyLocation;
            opt.SslKeyPassword = options.SslKeyPassword;
        });

        services.TryAddSingleton(sp => new ProducerBuilder<string, byte[]>(BuildProducerConfig(options)).Build());

        services.TryAddScoped<IKafkaMessagePublisher, KafkaMessagePublisher>();

        // Register health check if enabled
        if (options.ProviderHealthCheck.Enabled)
        {
            services.AddSingleton(options.ProviderHealthCheck);
            services.AddSingleton<IEncinaHealthCheck, KafkaHealthCheck>();
        }

        return services;
    }

    /// <summary>
    /// Builds the producer configuration. A security setting that is <see langword="null"/> is not passed
    /// to the client, so the client default applies.
    /// </summary>
    internal static ProducerConfig BuildProducerConfig(EncinaKafkaOptions options) => new()
    {
        BootstrapServers = options.BootstrapServers,
        Acks = ParseAcks(options.Acks),
        EnableIdempotence = options.EnableIdempotence,
        MessageTimeoutMs = options.MessageTimeoutMs,
        SecurityProtocol = options.SecurityProtocol,
        SaslMechanism = options.SaslMechanism,
        SaslUsername = options.SaslUsername,
        SaslPassword = options.SaslPassword,
        SslCaLocation = options.SslCaLocation,
        SslCertificateLocation = options.SslCertificateLocation,
        SslKeyLocation = options.SslKeyLocation,
        SslKeyPassword = options.SslKeyPassword
    };

    private static void ValidateAcks(EncinaKafkaOptions options, string parameterName)
    {
        var acks = ParseAcks(options.Acks)
            ?? throw new ArgumentException(
                $"{nameof(EncinaKafkaOptions)}.{nameof(EncinaKafkaOptions.Acks)} must be one of: all, none, leader.",
                parameterName);

        if (options.EnableIdempotence && acks != Acks.All)
        {
            throw new ArgumentException(
                $"{nameof(EncinaKafkaOptions)}.{nameof(EncinaKafkaOptions.EnableIdempotence)} requires "
                + $"{nameof(EncinaKafkaOptions)}.{nameof(EncinaKafkaOptions.Acks)} to be 'all'.",
                parameterName);
        }
    }

    // OAUTHBEARER needs a token refresh handler that this package does not offer.
    private static void RejectOAuthBearer(EncinaKafkaOptions options, string parameterName)
    {
        if (options.SaslMechanism == SaslMechanism.OAuthBearer)
        {
            throw new ArgumentException(
                $"{nameof(EncinaKafkaOptions)}.{nameof(EncinaKafkaOptions.SaslMechanism)} does not support OAuthBearer.",
                parameterName);
        }
    }

    private static Acks? ParseAcks(string? value) => value?.ToUpperInvariant() switch
    {
        "ALL" => Acks.All,
        "NONE" => Acks.None,
        "LEADER" => Acks.Leader,
        _ => null
    };
}
