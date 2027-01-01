using System.Text.Json;
using System.Threading.Channels;
using Encina.Cdc.Abstractions;
using Encina.Cdc.Debezium.Health;
using Encina.Cdc.Debezium.Kafka;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Encina.Cdc.Debezium;

/// <summary>
/// Extension methods for configuring Debezium CDC services (HTTP and Kafka modes).
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds Debezium HTTP Consumer CDC connector services.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Configuration action for Debezium CDC options.</param>
    /// <returns>The service collection for chaining.</returns>
    /// <remarks>
    /// <para>
    /// Registers the following services:
    /// <list type="bullet">
    ///   <item><description><see cref="Channel{T}"/> for passing events from the HTTP listener to the connector</description></item>
    ///   <item><description><see cref="DebeziumHttpListener"/> as a hosted service for receiving events</description></item>
    ///   <item><description><see cref="ICdcConnector"/> as the Debezium connector</description></item>
    /// </list>
    /// </para>
    /// </remarks>
    /// <exception cref="OptionsValidationException">
    /// Thrown when <see cref="DebeziumCdcOptions.ListenUrl"/> is not an <c>http</c>/<c>https</c> listener
    /// prefix without port or path, <see cref="DebeziumCdcOptions.ListenPort"/> is outside 1-65535,
    /// <see cref="DebeziumCdcOptions.ListenPath"/> does not start with <c>/</c>,
    /// <see cref="DebeziumCdcOptions.ChannelCapacity"/> is less than 1, or
    /// <see cref="DebeziumCdcOptions.ListenerRetryDelay"/> is not between 1 millisecond and
    /// <c>int.MaxValue</c> milliseconds. The same validation runs again at host startup
    /// (<c>ValidateOnStart</c>).
    /// </exception>
    public static IServiceCollection AddEncinaCdcDebezium(
        this IServiceCollection services,
        Action<DebeziumCdcOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        services.TryAddSingleton(TimeProvider.System);

        // Validate eagerly so a plain BuildServiceProvider (no host, no ValidateOnStart) is protected too.
        var options = new DebeziumCdcOptions();
        configure(options);
        var validation = new DebeziumCdcOptionsValidator().Validate(Options.DefaultName, options);
        if (validation.Failed)
        {
            throw new OptionsValidationException(Options.DefaultName, typeof(DebeziumCdcOptions), validation.Failures);
        }

        services.AddOptions<DebeziumCdcOptions>()
            .Configure(configure)
            .ValidateOnStart();
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<DebeziumCdcOptions>, DebeziumCdcOptionsValidator>());

        // The listener and connector take the concrete options; resolve them through IOptions so validation always runs.
        services.TryAddSingleton(sp => sp.GetRequiredService<IOptions<DebeziumCdcOptions>>().Value);

        // Register a bounded channel for passing events from HTTP listener to connector.
        // When the channel is full, the HTTP listener returns 503 to apply backpressure.
        services.TryAddSingleton(sp => Channel.CreateBounded<JsonElement>(
            new BoundedChannelOptions(sp.GetRequiredService<DebeziumCdcOptions>().ChannelCapacity)
            {
                SingleReader = true,
                SingleWriter = false,
                FullMode = BoundedChannelFullMode.Wait
            }));

        // Register the HTTP listener as a hosted service
        services.AddHostedService<DebeziumHttpListener>();

        // Register the connector
        services.TryAddSingleton<ICdcConnector, DebeziumCdcConnector>();
        services.TryAddSingleton<DebeziumCdcHealthCheck>();

        return services;
    }

    /// <summary>
    /// Adds Debezium Kafka Consumer CDC connector services.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Configuration action for Debezium Kafka CDC options.</param>
    /// <returns>The service collection for chaining.</returns>
    /// <remarks>
    /// <para>
    /// This method is mutually exclusive with <see cref="AddEncinaCdcDebezium"/>. Both register
    /// <see cref="ICdcConnector"/> via <c>TryAddSingleton</c>, so the first one registered wins.
    /// Use <see cref="AddEncinaCdcDebezium"/> for Debezium Server HTTP mode, or this method for
    /// Debezium Connect with Kafka.
    /// </para>
    /// <para>
    /// Registers the following services:
    /// <list type="bullet">
    ///   <item><description><see cref="DebeziumKafkaOptions"/> as configuration</description></item>
    ///   <item><description><see cref="ICdcConnector"/> as the Debezium Kafka connector</description></item>
    ///   <item><description><see cref="DebeziumKafkaHealthCheck"/> for Kubernetes health probes</description></item>
    /// </list>
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentException">
    /// Thrown when <see cref="DebeziumKafkaOptions.SecurityProtocol"/>, <see cref="DebeziumKafkaOptions.SaslMechanism"/>
    /// or <see cref="DebeziumKafkaOptions.AutoOffsetReset"/> holds an unrecognized value.
    /// </exception>
    public static IServiceCollection AddEncinaCdcDebeziumKafka(
        this IServiceCollection services,
        Action<DebeziumKafkaOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        services.TryAddSingleton(TimeProvider.System);

        var options = new DebeziumKafkaOptions();
        configure(options);
        DebeziumKafkaOptionValues.Validate(options);

        services.AddSingleton(options);

        // Register the Kafka connector (mutually exclusive with HTTP via TryAddSingleton)
        services.TryAddSingleton<ICdcConnector, DebeziumKafkaConnector>();
        services.TryAddSingleton<DebeziumKafkaHealthCheck>();

        return services;
    }
}
