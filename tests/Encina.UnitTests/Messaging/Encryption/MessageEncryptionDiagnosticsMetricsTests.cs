using System.Diagnostics;
using System.Diagnostics.Metrics;
using Encina.Messaging.Encryption.Diagnostics;
using Shouldly;

namespace Encina.UnitTests.Messaging.Encryption;

/// <summary>
/// Executes every branch of <see cref="MessageEncryptionDiagnostics.RecordOperationMetrics"/>
/// with a real <see cref="MeterListener"/> and asserts instruments, values and tags (#4515).
/// </summary>
public sealed class MessageEncryptionDiagnosticsMetricsTests
{
    private sealed record Measurement(string Instrument, double Value, Dictionary<string, object?> Tags);

    private static MeterListener StartListener(string messageType, List<Measurement> sink)
    {
        var listener = new MeterListener
        {
            InstrumentPublished = (instrument, l) =>
            {
                if (ReferenceEquals(instrument.Meter, MessageEncryptionDiagnostics.Meter))
                {
                    l.EnableMeasurementEvents(instrument);
                }
            }
        };

        listener.SetMeasurementEventCallback<long>((instrument, value, tags, _) => Capture(instrument, value, tags, messageType, sink));
        listener.SetMeasurementEventCallback<double>((instrument, value, tags, _) => Capture(instrument, value, tags, messageType, sink));
        listener.Start();
        return listener;
    }

    private static void Capture(
        Instrument instrument,
        double value,
        ReadOnlySpan<KeyValuePair<string, object?>> tags,
        string messageType,
        List<Measurement> sink)
    {
        var dict = new Dictionary<string, object?>();
        foreach (var tag in tags)
        {
            dict[tag.Key] = tag.Value;
        }

        // The meter is static and shared: keep only this test's measurements.
        if (dict.TryGetValue(MessageEncryptionDiagnostics.TagMessageType, out var type) && Equals(type, messageType))
        {
            lock (sink)
            {
                sink.Add(new Measurement(instrument.Name, value, dict));
            }
        }
    }

    [Fact]
    public void RecordOperationMetrics_NoListener_DoesNotThrow()
    {
        // Proves the early-return branch: with no listener the counter is disabled.
        MessageEncryptionDiagnostics.OperationsTotal.Enabled.ShouldBeFalse();

        var act = () => MessageEncryptionDiagnostics.RecordOperationMetrics(
            "encrypt", "NoListenerMessage", "key-1", 1.5, 10);

        Should.NotThrow(act);
    }

    [Fact]
    public void RecordOperationMetrics_PositivePayload_RecordsCounterDurationAndPayloadWithTags()
    {
        const string messageType = "PositivePayloadMessage";
        var measurements = new List<Measurement>();
        using var listener = StartListener(messageType, measurements);

        MessageEncryptionDiagnostics.RecordOperationMetrics("encrypt", messageType, "key-1", 2.5, 128);

        measurements.Count.ShouldBe(3);

        var operations = measurements.Single(m => m.Instrument == "messaging.encryption.operations");
        operations.Value.ShouldBe(1);

        measurements.Single(m => m.Instrument == "messaging.encryption.duration").Value.ShouldBe(2.5);
        measurements.Single(m => m.Instrument == "messaging.encryption.payload_size").Value.ShouldBe(128);

        foreach (var m in measurements)
        {
            m.Tags.Count.ShouldBe(4);
            m.Tags[MessageEncryptionDiagnostics.TagOperation].ShouldBe("encrypt");
            m.Tags[MessageEncryptionDiagnostics.TagOutcome].ShouldBe("success");
            m.Tags[MessageEncryptionDiagnostics.TagMessageType].ShouldBe(messageType);
            m.Tags[MessageEncryptionDiagnostics.TagKeyId].ShouldBe("key-1");
        }
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-5L)]
    public void RecordOperationMetrics_NonPositivePayload_SkipsPayloadSizeHistogram(long payloadSize)
    {
        const string messageType = "NonPositivePayloadMessage";
        var measurements = new List<Measurement>();
        using var listener = StartListener(messageType, measurements);

        MessageEncryptionDiagnostics.RecordOperationMetrics("decrypt", messageType, "key-2", 4.0, payloadSize);

        measurements.Count.ShouldBe(2);
        measurements.ShouldContain(m => m.Instrument == "messaging.encryption.operations");
        measurements.ShouldContain(m => m.Instrument == "messaging.encryption.duration");
        measurements.ShouldNotContain(m => m.Instrument == "messaging.encryption.payload_size");
        foreach (var m in measurements)
        {
            m.Tags.Count.ShouldBe(4);
            m.Tags[MessageEncryptionDiagnostics.TagOperation].ShouldBe("decrypt");
            m.Tags[MessageEncryptionDiagnostics.TagOutcome].ShouldBe("success");
            m.Tags[MessageEncryptionDiagnostics.TagMessageType].ShouldBe(messageType);
            m.Tags[MessageEncryptionDiagnostics.TagKeyId].ShouldBe("key-2");
        }
    }

    [Fact]
    public void RecordOperationMetrics_PayloadOfOneByte_RecordsPayloadSizeAtBoundary()
    {
        const string messageType = "BoundaryPayloadMessage";
        var measurements = new List<Measurement>();
        using var listener = StartListener(messageType, measurements);

        MessageEncryptionDiagnostics.RecordOperationMetrics("encrypt", messageType, "key-3", 1.0, 1);

        measurements.Count.ShouldBe(3);
        measurements.Single(m => m.Instrument == "messaging.encryption.payload_size").Value.ShouldBe(1);
    }
}
