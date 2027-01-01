using System.Text.Json.Serialization;

using Confluent.Kafka;

using Encina.Messaging.Health;

namespace Encina.Kafka;

/// <summary>
/// Configuration options for Encina Kafka integration.
/// </summary>
public sealed class EncinaKafkaOptions
{
    /// <summary>
    /// Gets or sets the Kafka bootstrap servers.
    /// </summary>
    public string BootstrapServers { get; set; } = "localhost:9092";

    /// <summary>
    /// Gets or sets the consumer group ID.
    /// </summary>
    public string GroupId { get; set; } = "encina-consumer";

    /// <summary>
    /// Gets or sets the default topic for commands.
    /// </summary>
    public string DefaultCommandTopic { get; set; } = "encina-commands";

    /// <summary>
    /// Gets or sets the default topic for events.
    /// </summary>
    public string DefaultEventTopic { get; set; } = "encina-events";

    /// <summary>
    /// Gets or sets the auto offset reset behavior.
    /// </summary>
    public string AutoOffsetReset { get; set; } = "earliest";

    /// <summary>
    /// Gets or sets a value indicating whether to enable auto commit.
    /// </summary>
    public bool EnableAutoCommit { get; set; }

    /// <summary>
    /// Gets or sets the acks configuration for producer.
    /// </summary>
    /// <remarks>
    /// The accepted values are <c>all</c> (default), <c>none</c> and <c>leader</c>, compared ignoring case.
    /// Any other value, including an empty or whitespace-only one, makes <c>AddEncinaKafka</c> throw
    /// <see cref="ArgumentException"/>. <c>none</c> and <c>leader</c> require
    /// <see cref="EnableIdempotence"/> to be <see langword="false"/>. With <c>none</c> or <c>leader</c>, fewer
    /// acknowledgements mean messages can be lost when a broker fails.
    /// </remarks>
    public string Acks { get; set; } = "all";

    /// <summary>
    /// Gets or sets a value indicating whether to enable idempotence.
    /// </summary>
    /// <remarks>Idempotence requires <see cref="Acks"/> to be <c>all</c>; any other value is rejected at registration.</remarks>
    public bool EnableIdempotence { get; set; } = true;

    /// <summary>
    /// Gets or sets the message timeout in milliseconds.
    /// </summary>
    public int MessageTimeoutMs { get; set; } = 30000;

    /// <summary>
    /// Gets or sets the protocol used to talk to the brokers (<c>security.protocol</c>).
    /// </summary>
    /// <remarks>
    /// <see langword="null"/> leaves the client default, which is plaintext. Encina does not reject a protocol
    /// that does not use the other settings: SASL credentials without a protocol travel over a plaintext
    /// connection and are not used; <c>SaslPlaintext</c> with the <c>Plain</c> mechanism sends the password
    /// unencrypted; <c>Ssl</c> with SASL credentials uses TLS without SASL authentication.
    /// </remarks>
    /// <example><code>options.SecurityProtocol = SecurityProtocol.SaslSsl;</code></example>
    public SecurityProtocol? SecurityProtocol { get; set; }

    /// <summary>
    /// Gets or sets the SASL mechanism (<c>sasl.mechanism</c>).
    /// </summary>
    /// <remarks>
    /// <see langword="null"/> leaves the client default, GSSAPI, which does not use
    /// <see cref="SaslUsername"/> or <see cref="SaslPassword"/>; Encina does not reject that combination.
    /// <c>OAuthBearer</c> is not supported and makes <c>AddEncinaKafka</c> throw <see cref="ArgumentException"/>.
    /// </remarks>
    public SaslMechanism? SaslMechanism { get; set; }

    /// <summary>
    /// Gets or sets the SASL user name (<c>sasl.username</c>).
    /// </summary>
    /// <remarks>
    /// <c>System.Text.Json</c> and <see cref="ToString"/> omit it. It is used only with a SASL
    /// <see cref="SecurityProtocol"/> and a <c>Plain</c> or SCRAM <see cref="SaslMechanism"/>; Encina does not
    /// reject other combinations.
    /// </remarks>
    [JsonIgnore]
    public string? SaslUsername { get; set; }

    /// <summary>
    /// Gets or sets the SASL password (<c>sasl.password</c>).
    /// </summary>
    /// <remarks>
    /// Read it from a secret store or configuration; <c>System.Text.Json</c> and <see cref="ToString"/> omit it.
    /// It is used only as described for <see cref="SaslUsername"/>.
    /// </remarks>
    [JsonIgnore]
    public string? SaslPassword { get; set; }

    /// <summary>
    /// Gets or sets the path of the CA certificate that verifies the broker (<c>ssl.ca.location</c>).
    /// </summary>
    public string? SslCaLocation { get; set; }

    /// <summary>
    /// Gets or sets the path of the client certificate (<c>ssl.certificate.location</c>).
    /// </summary>
    public string? SslCertificateLocation { get; set; }

    /// <summary>
    /// Gets or sets the path of the client private key (<c>ssl.key.location</c>).
    /// </summary>
    public string? SslKeyLocation { get; set; }

    /// <summary>
    /// Gets or sets the password of the client private key (<c>ssl.key.password</c>).
    /// </summary>
    /// <remarks>Read it from a secret store or configuration; <c>System.Text.Json</c> and <see cref="ToString"/> omit it.</remarks>
    [JsonIgnore]
    public string? SslKeyPassword { get; set; }

    /// <summary>
    /// Gets the provider health check options.
    /// </summary>
    public ProviderHealthCheckOptions ProviderHealthCheck { get; } = new();

    /// <summary>
    /// Returns the connection settings that are safe to log: brokers, default topics, security protocol
    /// and SASL mechanism. Credentials, passwords and certificate paths are never included.
    /// </summary>
    /// <returns>A description of these options without secrets.</returns>
    public override string ToString() =>
        $"{nameof(EncinaKafkaOptions)} {{ {nameof(BootstrapServers)} = {BootstrapServers}, "
        + $"{nameof(DefaultCommandTopic)} = {DefaultCommandTopic}, "
        + $"{nameof(DefaultEventTopic)} = {DefaultEventTopic}, "
        + $"{nameof(SecurityProtocol)} = {SecurityProtocol}, "
        + $"{nameof(SaslMechanism)} = {SaslMechanism} }}";
}
