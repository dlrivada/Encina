using System.Diagnostics.Metrics;
using Encina.OpenTelemetry.Sharding;
using Encina.Sharding;
using Encina.Sharding.TimeBased;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using static Encina.UnitTests.HostedServices.OpenTelemetryHost.OpenTelemetryBHostHarness;

namespace Encina.UnitTests.HostedServices.OpenTelemetryHost;

/// <summary>
/// Issue #4317: <c>TimeBasedShardingMetricsInitializer</c> on a real host. It runs once at start, so
/// there is no iteration to fail; its optional dependencies are the metrics callbacks and the
/// <see cref="ITierStore"/>.
/// </summary>
[Trait("Category", "Unit")]
public sealed class TimeBasedShardingMetricsInitializerHostTests
{
    private sealed class TieredHostOrder;

    // A distance in days that no other test uses: the static Encina meter is shared by the whole run,
    // so the age measurement of this test is recognised by its value.
    private const int HotShardAgeDays = 12345;

    [Fact]
    public async Task HostStartWithoutCallbacksOrTierStore_CreatesNoMetrics()
    {
        using var host = Build();
        var initializer = Initializer<TimeBasedShardingMetricsInitializer>(host);

        await host.StartAsync();

        HoldsMetrics(initializer).ShouldBeFalse();
        ShouldNotBeStopping(host);
        await host.StopAsync();
        ShouldHaveLoggedNoWarningOrError(host);
    }

    [Fact]
    public async Task HostStartWithTimeBasedSharding_CreatesTheMetricsAndReleasesThem()
    {
        using var host = Build(services => services.AddEncinaSharding<TieredHostOrder>(options =>
            options
                .UseTimeBasedRouting(timeBased => timeBased.InitialShards =
                    [Shard("orders-2026-01", ShardTier.Hot, new DateOnly(2026, 2, 1))])
                .AddShard("orders-2026-01", "Server=hot")));
        var initializer = Initializer<TimeBasedShardingMetricsInitializer>(host);
        host.Services.GetService<ITierStore>().ShouldNotBeNull();

        await host.StartAsync();
        HoldsMetrics(initializer).ShouldBeTrue();
        ShouldNotBeStopping(host);
        await host.StopAsync();

        HoldsMetrics(initializer).ShouldBeFalse();
        ShouldHaveLoggedNoWarningOrError(host);
    }

    [Fact]
    public async Task GaugesOfATierStore_ReadItAndAgeTheOldestHotShardOnTheHostClock()
    {
        var now = new DateTimeOffset(2060, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var hotPeriodEnd = DateOnly.FromDateTime(now.UtcDateTime).AddDays(-HotShardAgeDays);
        // 37 Warm shards: a per-tier count no other test produces.
        var store = TierStore(
        [
            Shard("hot-old", ShardTier.Hot, hotPeriodEnd),
            Shard("hot-new", ShardTier.Hot, hotPeriodEnd.AddDays(1)),
            Shard("cold", ShardTier.Cold, hotPeriodEnd.AddDays(-1)),
            .. Enumerable.Range(0, 37).Select(i => Shard($"warm-{i}", ShardTier.Warm, hotPeriodEnd))
        ]);
        using var host = Build(services =>
        {
            services.AddSingleton<TimeProvider>(new FakeTimeProvider(now));
            services.AddSingleton(store);
        });
        await host.StartAsync();

        var measurements = ObserveTieredGauges();

        measurements.ShouldContain(("oldest_hot_shard_age_days", HotShardAgeDays, null));
        measurements.ShouldContain(("shards_per_tier", 37, "Warm"));
        await store.Received().GetAllTierInfoAsync(Arg.Any<CancellationToken>());
        await host.StopAsync();
        ShouldHaveLoggedNoWarningOrError(host);
    }

    // A Hot shard whose period has not ended has age zero; without a Hot shard there is no age.
    [Theory]
    [InlineData(ShardTier.Cold, new double[0])]
    [InlineData(ShardTier.Hot, new[] { 0d })]
    public async Task GaugesOfATierStoreWithoutAnAgedHotShard_ObserveWithoutError(ShardTier tier, double[] expectedAges)
    {
        var store = TierStore(Shard("shard", tier, new DateOnly(2999, 1, 1)));
        using var host = Build(services => services.AddSingleton(store));

        var (gauges, ages) = await StartAndReadOwnAgeGaugeAsync(host);

        gauges.ShouldBe(1);
        ages.ShouldBe(expectedAges);
        await store.Received().GetAllTierInfoAsync(Arg.Any<CancellationToken>());
        await host.StopAsync();
        ShouldHaveLoggedNoWarningOrError(host);
    }

    [Fact]
    public async Task RegisteredCallbacks_TakePrecedenceOverTheTierStore()
    {
        var reads = 0;
        var callbacks = new TimeBasedShardingMetricsCallbacks(
            () =>
            {
                Interlocked.Increment(ref reads);
                return [];
            },
            () => null);
        var store = TierStore();
        using var host = Build(services =>
        {
            services.AddSingleton(callbacks);
            services.AddSingleton(store);
        });
        await host.StartAsync();
        HoldsMetrics(Initializer<TimeBasedShardingMetricsInitializer>(host)).ShouldBeTrue();

        ObserveEncinaGauges();

        reads.ShouldBeGreaterThan(0);
        // Gauges left on the static meter by earlier tests read their own stores, never this one.
        await store.DidNotReceive().GetAllTierInfoAsync(Arg.Any<CancellationToken>());
        await host.StopAsync();
        ShouldHaveLoggedNoWarningOrError(host);
    }

    private static ShardTierInfo Shard(string shardId, ShardTier tier, DateOnly periodEnd) =>
        new(
            shardId,
            tier,
            periodEnd.AddMonths(-1),
            periodEnd,
            IsReadOnly: tier != ShardTier.Hot,
            ConnectionString: "Server=tier",
            CreatedAtUtc: DateTime.UnixEpoch);

    private static ITierStore TierStore(params ShardTierInfo[] shards)
    {
        var store = Substitute.For<ITierStore>();
        store.GetAllTierInfoAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<ShardTierInfo>>(shards));
        return store;
    }

    // Starts the host and reads the age gauge that this start created. The static Encina meter keeps the
    // gauges of other tests, so an instrument counts only if the async flow of this start published it.
    private static async Task<(int Gauges, List<double> Ages)> StartAndReadOwnAgeGaugeAsync(IHost host)
    {
        var startingThisHost = new AsyncLocal<bool>();
        var gauges = 0;
        var ages = new List<double>();
        using var listener = new MeterListener
        {
            InstrumentPublished = (instrument, meterListener) =>
            {
                if (startingThisHost.Value && instrument.Name == "encina.sharding.tiered.oldest_hot_shard_age_days")
                {
                    gauges++;
                    meterListener.EnableMeasurementEvents(instrument);
                }
            }
        };
        listener.SetMeasurementEventCallback<double>((_, value, _, _) => ages.Add(value));
        // Start replays the instruments published before the host starts; the flag is off, so they are skipped.
        listener.Start();
        startingThisHost.Value = true;
        await host.StartAsync();
        startingThisHost.Value = false;
        listener.RecordObservableInstruments();
        return (gauges, ages);
    }

    private static List<(string Gauge, double Value, string? Tier)> ObserveTieredGauges()
    {
        const string prefix = "encina.sharding.tiered.";
        var measurements = new List<(string Gauge, double Value, string? Tier)>();
        using var listener = new MeterListener
        {
            InstrumentPublished = (instrument, meterListener) =>
            {
                if (instrument.IsObservable && instrument.Name.StartsWith(prefix, StringComparison.Ordinal))
                {
                    meterListener.EnableMeasurementEvents(instrument);
                }
            }
        };
        listener.SetMeasurementEventCallback<double>((instrument, value, _, _) =>
            measurements.Add((instrument.Name[prefix.Length..], value, null)));
        listener.SetMeasurementEventCallback<int>((instrument, value, tags, _) =>
            measurements.Add((instrument.Name[prefix.Length..], value, tags[0].Value as string)));
        listener.Start();
        listener.RecordObservableInstruments();
        return measurements;
    }
}
