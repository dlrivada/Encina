using System.Diagnostics;
using System.Diagnostics.Metrics;
using Encina.Diagnostics;
using Encina.Sharding;
using Encina.Sharding.Diagnostics;
using LanguageExt;

namespace Encina.UnitTests.Core.Sharding.Diagnostics;

/// <summary>
/// Verifies the tracing activities and metric measurements recorded by <see cref="InstrumentedShardRouter"/>
/// (and the delegation of <c>InstrumentedShardRouter&lt;TEntity&gt;</c>), and that the inner result is
/// returned unchanged. Each test uses a unique router type tag so concurrent tests do not see each other.
/// </summary>
public sealed class InstrumentedShardRouterDiagnosticsTests
{
    private static ShardTopology CreateTopology(params string[] shardIds) =>
        new(shardIds.Select(id => new ShardInfo(id, $"conn-{id}")));

    private static string UniqueRouterType() => "rt-" + Guid.NewGuid().ToString("N");

    private static EncinaError Failure() =>
        EncinaErrors.Create(ShardingErrorCodes.ShardNotFound, "sensitive message that must not be recorded");

    private sealed record SampleEntity(string Id);

    // IShardRouter has default interface methods, which the NSubstitute proxy cannot intercept on this runtime,
    // so the inner router is a hand-written fake.
    private class FakeRouter : IShardRouter
    {
        public Either<EncinaError, string> ById { get; init; } = Prelude.Right<EncinaError, string>("shard-1");
        public Either<EncinaError, string> ByCompound { get; init; } = Prelude.Right<EncinaError, string>("shard-1");
        public Either<EncinaError, IReadOnlyList<string>> Many { get; init; } =
            Prelude.Right<EncinaError, IReadOnlyList<string>>([]);
        public IReadOnlyList<string> AllIds { get; init; } = [];
        public Either<EncinaError, string> Conn { get; init; } = Prelude.Right<EncinaError, string>("conn");
        public Action? StringHook { get; init; }
        public List<string> StringCalls { get; } = [];

        public Either<EncinaError, string> GetShardId(string shardKey)
        {
            StringCalls.Add(shardKey);
            StringHook?.Invoke();
            return ById;
        }

        public Either<EncinaError, string> GetShardId(CompoundShardKey key) => ByCompound;

        public Either<EncinaError, IReadOnlyList<string>> GetShardIds(CompoundShardKey partialKey) => Many;

        public IReadOnlyList<string> GetAllShardIds() => AllIds;

        public Either<EncinaError, string> GetShardConnectionString(string shardId) => Conn;
    }

    private sealed class FakeEntityRouter : FakeRouter, IShardRouter<SampleEntity>
    {
        public Either<EncinaError, string> ByEntity { get; init; } = Prelude.Right<EncinaError, string>("shard-1");
        public Either<EncinaError, IReadOnlyList<string>> ManyByEntity { get; init; } =
            Prelude.Right<EncinaError, IReadOnlyList<string>>([]);

        public Either<EncinaError, string> GetShardId(SampleEntity entity) => ByEntity;

        public Either<EncinaError, IReadOnlyList<string>> GetShardIds(SampleEntity entity) => ManyByEntity;
    }

    private sealed record Measurement(string Instrument, double Value, Dictionary<string, object?> Tags);

    private sealed class Capture : IDisposable
    {
        private readonly ActivityListener _activityListener;
        private readonly MeterListener _meterListener;
        private readonly string _routerType;
        private readonly object _gate = new();
        private readonly List<Activity> _activities = [];
        private readonly List<Measurement> _measurements = [];

        public Capture(string routerType)
        {
            _routerType = routerType;
            _activityListener = new ActivityListener
            {
                ShouldListenTo = source => source.Name == "Encina.Sharding",
                Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
                ActivityStopped = activity =>
                {
                    if (Equals(activity.GetTagItem(ActivityTagNames.RouterType), _routerType))
                    {
                        lock (_gate) { _activities.Add(activity); }
                    }
                }
            };
            ActivitySource.AddActivityListener(_activityListener);

            _meterListener = new MeterListener
            {
                InstrumentPublished = (instrument, listener) =>
                {
                    if (instrument.Meter.Name == "Encina" && instrument.Name.StartsWith("encina.sharding.", StringComparison.Ordinal))
                    {
                        listener.EnableMeasurementEvents(instrument);
                    }
                }
            };
            _meterListener.SetMeasurementEventCallback<long>(OnMeasurement);
            _meterListener.Start();
        }

        private void OnMeasurement<T>(Instrument instrument, T value, ReadOnlySpan<KeyValuePair<string, object?>> tags, object? state)
            where T : struct
        {
            var dictionary = new Dictionary<string, object?>();
            foreach (var tag in tags)
            {
                dictionary[tag.Key] = tag.Value;
            }

            if (!Equals(dictionary.GetValueOrDefault(ActivityTagNames.RouterType), _routerType))
            {
                return;
            }

            lock (_gate)
            {
                _measurements.Add(new Measurement(instrument.Name, Convert.ToDouble(value, System.Globalization.CultureInfo.InvariantCulture), dictionary));
            }
        }

        public IReadOnlyList<Activity> Activities { get { lock (_gate) { return [.. _activities]; } } }

        public List<Measurement> Of(string instrument)
        {
            lock (_gate) { return _measurements.Where(m => m.Instrument == instrument).ToList(); }
        }

        public void Dispose()
        {
            _meterListener.Dispose();
            _activityListener.Dispose();
        }
    }

    private static InstrumentedShardRouter Create(IShardRouter inner, string routerType, params string[] shards) =>
        new(inner, new ShardRoutingMetrics(CreateTopology(shards.Length == 0 ? ["shard-1"] : shards)), routerType);

    // ───────────────────────── GetShardId(string) ─────────────────────────

    [Fact]
    public void GetShardId_String_Success_ReturnsInnerResultAndRecordsDecisionAndActivity()
    {
        var routerType = UniqueRouterType();
        using var capture = new Capture(routerType);
        Either<EncinaError, string> expected = Prelude.Right<EncinaError, string>("shard-7");
        var inner = new FakeRouter { ById = expected };
        var router = Create(inner, routerType);

        var result = router.GetShardId("key-1");

        result.ShouldBe(expected);

        var decisions = capture.Of("encina.sharding.route.decisions");
        decisions.Count.ShouldBe(1);
        decisions[0].Value.ShouldBe(1);
        decisions[0].Tags[ActivityTagNames.ShardId].ShouldBe("shard-7");
        decisions[0].Tags[ActivityTagNames.RouterType].ShouldBe(routerType);

        var durations = capture.Of("encina.sharding.route.duration_ns");
        durations.Count.ShouldBe(1);
        durations[0].Value.ShouldBeGreaterThanOrEqualTo(0);
        durations[0].Tags[ActivityTagNames.ShardId].ShouldBe("shard-7");

        var activity = capture.Activities.ShouldHaveSingleItem();
        activity.OperationName.ShouldBe("Encina.Sharding.Route");
        activity.GetTagItem(ActivityTagNames.ShardKey).ShouldBe("key-1");
        activity.GetTagItem(ActivityTagNames.RouterType).ShouldBe(routerType);
        activity.GetTagItem(ActivityTagNames.ShardId).ShouldBe("shard-7");
        activity.Status.ShouldBe(ActivityStatusCode.Ok);
    }

    [Fact]
    public void GetShardId_String_DurationReflectsTheInnerCallTime()
    {
        var routerType = UniqueRouterType();
        using var capture = new Capture(routerType);
        var inner = new FakeRouter
        {
            StringHook = () =>
            {
                var spin = Stopwatch.StartNew();
                while (spin.Elapsed < TimeSpan.FromMilliseconds(2))
                {
                }
            }
        };
        var router = Create(inner, routerType);

        router.GetShardId("slow");

        var duration = capture.Of("encina.sharding.route.duration_ns").ShouldHaveSingleItem();
        duration.Value.ShouldBeGreaterThanOrEqualTo(1_000_000);
        duration.Value.ShouldBeLessThan(TimeSpan.FromSeconds(30).TotalNanoseconds);
    }

    [Fact]
    public void GetShardId_String_Failure_ReturnsInnerErrorRecordsFailedActivityAndNoDecision()
    {
        var routerType = UniqueRouterType();
        using var capture = new Capture(routerType);
        Either<EncinaError, string> expected = Prelude.Left<EncinaError, string>(Failure());
        var inner = new FakeRouter { ById = expected };
        var router = Create(inner, routerType);

        var result = router.GetShardId("bad");

        result.ShouldBe(expected);
        capture.Of("encina.sharding.route.decisions").ShouldBeEmpty();
        capture.Of("encina.sharding.route.duration_ns").ShouldBeEmpty();

        var activity = capture.Activities.ShouldHaveSingleItem();
        activity.Status.ShouldBe(ActivityStatusCode.Error);
        activity.StatusDescription.ShouldBe(ShardingErrorCodes.ShardNotFound);
        activity.GetTagItem(ActivityTagNames.FailureCode).ShouldBe(ShardingErrorCodes.ShardNotFound);
        activity.GetTagItem(ActivityTagNames.ShardId).ShouldBeNull();
        activity.TagObjects.Select(t => t.Value?.ToString()).ShouldNotContain("sensitive message that must not be recorded");
    }

    // ───────────────────────── GetShardId(CompoundShardKey) ─────────────────────────

    [Fact]
    public void GetShardId_Compound_Success_RecordsExtractionDecisionAndActivity()
    {
        var routerType = UniqueRouterType();
        using var capture = new Capture(routerType);
        var key = new CompoundShardKey("eu", "customer-1", "order-9");
        Either<EncinaError, string> expected = Prelude.Right<EncinaError, string>("shard-3");
        var inner = new FakeRouter { ByCompound = expected };
        var router = Create(inner, routerType);

        var result = router.GetShardId(key);

        result.ShouldBe(expected);

        var extraction = capture.Of("encina.sharding.compound_key_extractions_total").ShouldHaveSingleItem();
        extraction.Value.ShouldBe(1);
        extraction.Tags[ActivityTagNames.CompoundKeyComponents].ShouldBe(3);
        extraction.Tags[ActivityTagNames.RouterType].ShouldBe(routerType);

        var decision = capture.Of("encina.sharding.route.decisions").ShouldHaveSingleItem();
        decision.Tags[ActivityTagNames.ShardId].ShouldBe("shard-3");
        capture.Of("encina.sharding.route.duration_ns").ShouldHaveSingleItem();

        var activity = capture.Activities.ShouldHaveSingleItem();
        activity.OperationName.ShouldBe("Encina.Sharding.CompoundRoute");
        activity.GetTagItem(ActivityTagNames.ShardKey).ShouldBe("eu|customer-1|order-9");
        activity.GetTagItem(ActivityTagNames.CompoundKeyComponents).ShouldBe(3);
        activity.GetTagItem(ActivityTagNames.CompoundKeyPartial).ShouldBe(false);
        activity.GetTagItem(ActivityTagNames.ShardId).ShouldBe("shard-3");
        activity.Status.ShouldBe(ActivityStatusCode.Ok);
    }

    [Fact]
    public void GetShardId_Compound_Failure_ReturnsInnerErrorAndRecordsFailedActivity()
    {
        var routerType = UniqueRouterType();
        using var capture = new Capture(routerType);
        var key = new CompoundShardKey("eu", "customer-1");
        Either<EncinaError, string> expected = Prelude.Left<EncinaError, string>(Failure());
        var inner = new FakeRouter { ByCompound = expected };
        var router = Create(inner, routerType);

        var result = router.GetShardId(key);

        result.ShouldBe(expected);
        capture.Of("encina.sharding.compound_key_extractions_total").ShouldHaveSingleItem();
        capture.Of("encina.sharding.route.decisions").ShouldBeEmpty();
        capture.Of("encina.sharding.route.duration_ns").ShouldBeEmpty();

        var activity = capture.Activities.ShouldHaveSingleItem();
        activity.Status.ShouldBe(ActivityStatusCode.Error);
        activity.StatusDescription.ShouldBe(ShardingErrorCodes.ShardNotFound);
        activity.GetTagItem(ActivityTagNames.CompoundKeyPartial).ShouldBe(false);
    }

    [Fact]
    public void GetShardId_Compound_SingleComponent_MarksTheActivityPartial()
    {
        var routerType = UniqueRouterType();
        using var capture = new Capture(routerType);
        var key = new CompoundShardKey("only");
        var inner = new FakeRouter();
        var router = Create(inner, routerType);

        router.GetShardId(key);

        capture.Activities.ShouldHaveSingleItem().GetTagItem(ActivityTagNames.CompoundKeyPartial).ShouldBe(true);
    }

    // ───────────────────────── GetShardIds(CompoundShardKey) ─────────────────────────

    [Fact]
    public void GetShardIds_Success_ReturnsInnerListAndRecordsPartialRoutingAndShardCount()
    {
        var routerType = UniqueRouterType();
        using var capture = new Capture(routerType);
        var key = new CompoundShardKey("eu");
        IReadOnlyList<string> ids = ["shard-1", "shard-2"];
        Either<EncinaError, IReadOnlyList<string>> expected = Prelude.Right<EncinaError, IReadOnlyList<string>>(ids);
        var inner = new FakeRouter { Many = expected, AllIds = ["shard-1", "shard-2", "shard-3", "shard-4"] };
        var router = Create(inner, routerType);

        var result = router.GetShardIds(key);

        result.ShouldBe(expected);

        var partial = capture.Of("encina.sharding.partial_key_routing_total").ShouldHaveSingleItem();
        partial.Value.ShouldBe(1);
        partial.Tags["components.provided"].ShouldBe(1);
        partial.Tags["components.expected"].ShouldBe(4);
        partial.Tags[ActivityTagNames.RouterType].ShouldBe(routerType);

        var activity = capture.Activities.ShouldHaveSingleItem();
        activity.OperationName.ShouldBe("Encina.Sharding.CompoundRoute");
        activity.GetTagItem(ActivityTagNames.ShardCount).ShouldBe(2);
        activity.Status.ShouldBe(ActivityStatusCode.Ok);
    }

    [Fact]
    public void GetShardIds_Failure_ReturnsInnerErrorAndRecordsFailedActivity()
    {
        var routerType = UniqueRouterType();
        using var capture = new Capture(routerType);
        var key = new CompoundShardKey("eu");
        Either<EncinaError, IReadOnlyList<string>> expected = Prelude.Left<EncinaError, IReadOnlyList<string>>(Failure());
        var inner = new FakeRouter { Many = expected, AllIds = ["shard-1"] };
        var router = Create(inner, routerType);

        var result = router.GetShardIds(key);

        result.ShouldBe(expected);
        capture.Of("encina.sharding.partial_key_routing_total").ShouldHaveSingleItem();

        var activity = capture.Activities.ShouldHaveSingleItem();
        activity.Status.ShouldBe(ActivityStatusCode.Error);
        activity.StatusDescription.ShouldBe(ShardingErrorCodes.ShardNotFound);
        activity.GetTagItem(ActivityTagNames.ShardCount).ShouldBeNull();
    }

    // ───────────────────────── Pure delegation ─────────────────────────

    [Fact]
    public void GetAllShardIds_ReturnsTheInnerListUnchanged()
    {
        IReadOnlyList<string> ids = ["a", "b"];
        var inner = new FakeRouter { AllIds = ids };
        var router = Create(inner, UniqueRouterType());

        router.GetAllShardIds().ShouldBeSameAs(ids);
    }

    [Fact]
    public void GetShardConnectionString_ReturnsTheInnerResultUnchanged()
    {
        Either<EncinaError, string> expected = Prelude.Right<EncinaError, string>("conn-1");
        var inner = new FakeRouter { Conn = expected };
        var router = Create(inner, UniqueRouterType());

        router.GetShardConnectionString("shard-1").ShouldBe(expected);
    }

    // ───────────────────────── InstrumentedShardRouter<TEntity> ─────────────────────────

    [Fact]
    public void EntityRouter_NullInner_ThrowsArgumentNullException()
    {
        var baseRouter = Create(new FakeRouter(), UniqueRouterType());

        Should.Throw<ArgumentNullException>(() => new InstrumentedShardRouter<SampleEntity>(null!, baseRouter))
            .ParamName.ShouldBe("inner");
    }

    [Fact]
    public void EntityRouter_NullInstrumentedBase_ThrowsArgumentNullException()
    {
        Should.Throw<ArgumentNullException>(() => new InstrumentedShardRouter<SampleEntity>(new FakeEntityRouter(), null!))
            .ParamName.ShouldBe("instrumentedBase");
    }

    [Fact]
    public void EntityRouter_DelegatesEntityRoutingToInnerWithoutInstrumenting()
    {
        var routerType = UniqueRouterType();
        using var capture = new Capture(routerType);
        var baseRouter = Create(new FakeRouter(), routerType);
        var entity = new SampleEntity("e-1");
        Either<EncinaError, string> single = Prelude.Right<EncinaError, string>("shard-5");
        Either<EncinaError, IReadOnlyList<string>> many =
            Prelude.Right<EncinaError, IReadOnlyList<string>>(["shard-5", "shard-6"]);
        var inner = new FakeEntityRouter { ByEntity = single, ManyByEntity = many };
        var router = new InstrumentedShardRouter<SampleEntity>(inner, baseRouter);

        router.GetShardId(entity).ShouldBe(single);
        router.GetShardIds(entity).ShouldBe(many);
        capture.Activities.ShouldBeEmpty();
    }

    [Fact]
    public void EntityRouter_StringKey_GoesThroughTheInstrumentedBase()
    {
        var routerType = UniqueRouterType();
        using var capture = new Capture(routerType);
        Either<EncinaError, string> expected = Prelude.Right<EncinaError, string>("shard-2");
        var baseInner = new FakeRouter { ById = expected };
        var baseRouter = Create(baseInner, routerType);
        var inner = new FakeEntityRouter();
        var router = new InstrumentedShardRouter<SampleEntity>(inner, baseRouter);

        var result = router.GetShardId("key");

        result.ShouldBe(expected);
        baseInner.StringCalls.ShouldBe(["key"]);
        capture.Of("encina.sharding.route.decisions").ShouldHaveSingleItem();
        inner.StringCalls.ShouldBeEmpty();
    }

    [Fact]
    public void EntityRouter_AllShardIdsAndConnectionString_DelegateToInner()
    {
        var baseRouter = Create(new FakeRouter(), UniqueRouterType());
        IReadOnlyList<string> ids = ["x"];
        Either<EncinaError, string> conn = Prelude.Right<EncinaError, string>("conn-x");
        var inner = new FakeEntityRouter { AllIds = ids, Conn = conn };
        var router = new InstrumentedShardRouter<SampleEntity>(inner, baseRouter);

        router.GetAllShardIds().ShouldBeSameAs(ids);
        router.GetShardConnectionString("x").ShouldBe(conn);
    }
}
