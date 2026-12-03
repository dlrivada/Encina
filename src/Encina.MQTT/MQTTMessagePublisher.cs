using System.Buffers;
using System.Text.Json;
using Encina.Diagnostics;
using LanguageExt;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MQTTnet;
using static LanguageExt.Prelude;

namespace Encina.MQTT;

/// <summary>
/// MQTT-based implementation of the message publisher.
/// </summary>
/// <remarks>
/// The publisher does not own the injected <see cref="IMqttClient"/>; the DI container owns
/// and disposes it, so ending a scope that resolved the publisher leaves the client connected.
/// </remarks>
public sealed class MQTTMessagePublisher : IMQTTMessagePublisher
{
    private readonly IMqttClient _client;
    private readonly ILogger<MQTTMessagePublisher> _logger;
    private readonly EncinaMQTTOptions _options;

    /// <summary>
    /// Initializes a new instance of the <see cref="MQTTMessagePublisher"/> class.
    /// </summary>
    /// <param name="client">The MQTT client.</param>
    /// <param name="logger">The logger instance.</param>
    /// <param name="options">The configuration options.</param>
    public MQTTMessagePublisher(
        IMqttClient client,
        ILogger<MQTTMessagePublisher> logger,
        IOptions<EncinaMQTTOptions> options)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(options);

        _client = client;
        _logger = logger;
        _options = options.Value;
    }

    internal const string MessageIdProperty = "MessageId";

    /// <inheritdoc />
    public bool IsConnected => _client.IsConnected;

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, Unit>> PublishAsync<TMessage>(
        TMessage message,
        string? topic = null,
        MqttQualityOfService? qos = null,
        bool retain = false,
        string? messageId = null,
        CancellationToken cancellationToken = default)
        where TMessage : class
    {
        ArgumentNullException.ThrowIfNull(message);

        var effectiveTopic = topic ?? $"{_options.TopicPrefix}/{typeof(TMessage).Name}";
        var effectiveQos = qos ?? _options.QualityOfService;

        try
        {
            Log.PublishingMessage(_logger, typeof(TMessage).Name, effectiveTopic, effectiveQos);

            var payload = JsonSerializer.SerializeToUtf8Bytes(message);

            var mqttQos = effectiveQos switch
            {
                MqttQualityOfService.AtMostOnce => MQTTnet.Protocol.MqttQualityOfServiceLevel.AtMostOnce,
                MqttQualityOfService.AtLeastOnce => MQTTnet.Protocol.MqttQualityOfServiceLevel.AtLeastOnce,
                MqttQualityOfService.ExactlyOnce => MQTTnet.Protocol.MqttQualityOfServiceLevel.ExactlyOnce,
                _ => MQTTnet.Protocol.MqttQualityOfServiceLevel.AtLeastOnce
            };

            var mqttMessage = new MqttApplicationMessageBuilder()
                .WithTopic(effectiveTopic)
                .WithPayload(payload)
                .WithQualityOfServiceLevel(mqttQos)
                .WithRetainFlag(retain)
                .WithUserProperty(
                    MessageIdProperty,
                    System.Text.Encoding.UTF8.GetBytes(string.IsNullOrEmpty(messageId) ? Guid.NewGuid().ToString() : messageId))
                .Build();

            await _client.PublishAsync(mqttMessage, cancellationToken).ConfigureAwait(false);

            Log.SuccessfullyPublishedMessage(_logger, effectiveTopic);

            return Right<EncinaError, Unit>(Unit.Default); // NOSONAR S6966: LanguageExt Right is a pure function
        }
        catch (Exception ex)
        {
            Log.FailedToPublishMessage(_logger, ex.ForLogging(), typeof(TMessage).Name, effectiveTopic);

            return Left<EncinaError, Unit>( // NOSONAR S6966: LanguageExt Left is a pure function
                EncinaErrors.FromException(
                    "MQTT_PUBLISH_FAILED", ErrorCategory.Internal,
                    ex,
                    $"Failed to publish message of type {typeof(TMessage).Name} to topic {effectiveTopic}."));
        }
    }

    /// <inheritdoc />
    public async ValueTask<IAsyncDisposable> SubscribeAsync<TMessage>(
        Func<TMessage, ValueTask> handler,
        string topic,
        MqttQualityOfService? qos = null,
        CancellationToken cancellationToken = default)
        where TMessage : class
    {
        ArgumentNullException.ThrowIfNull(handler);
        ArgumentNullException.ThrowIfNull(topic);

        var effectiveQos = qos ?? _options.QualityOfService;

        var mqttQos = effectiveQos switch
        {
            MqttQualityOfService.AtMostOnce => MQTTnet.Protocol.MqttQualityOfServiceLevel.AtMostOnce,
            MqttQualityOfService.AtLeastOnce => MQTTnet.Protocol.MqttQualityOfServiceLevel.AtLeastOnce,
            MqttQualityOfService.ExactlyOnce => MQTTnet.Protocol.MqttQualityOfServiceLevel.ExactlyOnce,
            _ => MQTTnet.Protocol.MqttQualityOfServiceLevel.AtLeastOnce
        };

        Log.SubscribingToTopic(_logger, topic, typeof(TMessage).Name);

        var subscribeOptions = new MqttClientSubscribeOptionsBuilder()
            .WithTopicFilter(f => f.WithTopic(topic).WithQualityOfServiceLevel(mqttQos))
            .Build();

        await _client.SubscribeAsync(subscribeOptions, cancellationToken).ConfigureAwait(false);

        var subscription = new MqttSubscription<TMessage>((MqttClient)_client, topic, handler, _logger);

        return subscription;
    }

    /// <inheritdoc />
    public async ValueTask<IAsyncDisposable> SubscribePatternAsync<TMessage>(
        Func<string, TMessage, ValueTask> handler,
        string topicFilter,
        MqttQualityOfService? qos = null,
        CancellationToken cancellationToken = default)
        where TMessage : class
    {
        ArgumentNullException.ThrowIfNull(handler);
        ArgumentNullException.ThrowIfNull(topicFilter);

        var effectiveQos = qos ?? _options.QualityOfService;

        var mqttQos = effectiveQos switch
        {
            MqttQualityOfService.AtMostOnce => MQTTnet.Protocol.MqttQualityOfServiceLevel.AtMostOnce,
            MqttQualityOfService.AtLeastOnce => MQTTnet.Protocol.MqttQualityOfServiceLevel.AtLeastOnce,
            MqttQualityOfService.ExactlyOnce => MQTTnet.Protocol.MqttQualityOfServiceLevel.ExactlyOnce,
            _ => MQTTnet.Protocol.MqttQualityOfServiceLevel.AtLeastOnce
        };

        Log.SubscribingToPattern(_logger, topicFilter, typeof(TMessage).Name);

        var subscribeOptions = new MqttClientSubscribeOptionsBuilder()
            .WithTopicFilter(f => f.WithTopic(topicFilter).WithQualityOfServiceLevel(mqttQos))
            .Build();

        await _client.SubscribeAsync(subscribeOptions, cancellationToken).ConfigureAwait(false);

        var subscription = new MqttPatternSubscription<TMessage>((MqttClient)_client, topicFilter, handler, _logger);

        return subscription;
    }
}

internal sealed class MqttSubscription<TMessage> : IAsyncDisposable
    where TMessage : class
{
    private readonly MqttClient _client;
    private readonly string _topic;
    private readonly Func<TMessage, ValueTask> _handler;
    private readonly ILogger _logger;

    public MqttSubscription(
        MqttClient client,
        string topic,
        Func<TMessage, ValueTask> handler,
        ILogger logger)
    {
        _client = client;
        _topic = topic;
        _handler = handler;
        _logger = logger;

        _client.ApplicationMessageReceivedAsync += OnMessageReceived;
    }

    internal async Task OnMessageReceived(MqttApplicationMessageReceivedEventArgs args)
    {
        if (args.ApplicationMessage.Topic == _topic)
        {
            try
            {
                var message = JsonSerializer.Deserialize<TMessage>(args.ApplicationMessage.Payload.ToArray());
                if (message is not null)
                {
                    await _handler(message).ConfigureAwait(false);
                }
            }
            catch (Exception ex)
            {
                Log.ErrorProcessingMessage(_logger, ex.ForLogging(), _topic);
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        _client.ApplicationMessageReceivedAsync -= OnMessageReceived;

        var unsubscribeOptions = new MqttClientUnsubscribeOptionsBuilder()
            .WithTopicFilter(_topic)
            .Build();

        await _client.UnsubscribeAsync(unsubscribeOptions).ConfigureAwait(false);
    }
}

internal sealed class MqttPatternSubscription<TMessage> : IAsyncDisposable
    where TMessage : class
{
    private readonly MqttClient _client;
    private readonly string _topicFilter;
    private readonly Func<string, TMessage, ValueTask> _handler;
    private readonly ILogger _logger;

    public MqttPatternSubscription(
        MqttClient client,
        string topicFilter,
        Func<string, TMessage, ValueTask> handler,
        ILogger logger)
    {
        _client = client;
        _topicFilter = topicFilter;
        _handler = handler;
        _logger = logger;

        _client.ApplicationMessageReceivedAsync += OnMessageReceived;
    }

    internal async Task OnMessageReceived(MqttApplicationMessageReceivedEventArgs args)
    {
        // Simple pattern matching (could be improved with proper MQTT topic matching)
        if (MatchesTopic(args.ApplicationMessage.Topic, _topicFilter))
        {
            try
            {
                var message = JsonSerializer.Deserialize<TMessage>(args.ApplicationMessage.Payload.ToArray());
                if (message is not null)
                {
                    await _handler(args.ApplicationMessage.Topic, message).ConfigureAwait(false);
                }
            }
            catch (Exception ex)
            {
                Log.ErrorProcessingMessage(_logger, ex.ForLogging(), args.ApplicationMessage.Topic);
            }
        }
    }

    private static bool MatchesTopic(string topic, string filter)
    {
        // Simple implementation - in production, use proper MQTT topic matching
        if (filter.EndsWith('#'))
        {
            return MatchesMultiLevelFilter(topic, filter);
        }

        if (filter.Contains('+'))
        {
            return MatchesSingleLevelFilter(topic, filter);
        }

        return topic == filter;
    }

    private static bool MatchesMultiLevelFilter(string topic, string filter)
    {
        var prefix = filter[..^1];
        return topic.StartsWith(prefix, StringComparison.Ordinal);
    }

    private static bool MatchesSingleLevelFilter(string topic, string filter)
    {
        var filterParts = filter.Split('/');
        var topicParts = topic.Split('/');

        if (filterParts.Length != topicParts.Length)
        {
            return false;
        }

        for (var i = 0; i < filterParts.Length; i++)
        {
            if (!SegmentMatches(filterParts[i], topicParts[i]))
            {
                return false;
            }
        }

        return true;
    }

    private static bool SegmentMatches(string filterSegment, string topicSegment) =>
        filterSegment == "+" || filterSegment == topicSegment;

    public async ValueTask DisposeAsync()
    {
        _client.ApplicationMessageReceivedAsync -= OnMessageReceived;

        var unsubscribeOptions = new MqttClientUnsubscribeOptionsBuilder()
            .WithTopicFilter(_topicFilter)
            .Build();

        await _client.UnsubscribeAsync(unsubscribeOptions).ConfigureAwait(false);
    }
}
