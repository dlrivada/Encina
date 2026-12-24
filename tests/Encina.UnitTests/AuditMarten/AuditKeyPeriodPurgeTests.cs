using Encina.Audit.Marten;
using Encina.Audit.Marten.Crypto;
using Encina.Audit.Marten.Projections;
using Encina.Security.Audit;

using LanguageExt;

using Marten;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using Shouldly;

namespace Encina.UnitTests.AuditMarten;

/// <summary>
/// The retention purge destroys a temporal key period only when the whole period has ended at or before the cutoff
/// (issue #5512), and a cancellation requested through the caller's token propagates (issue #5509).
/// </summary>
public sealed class AuditKeyPeriodPurgeTests
{
    private static readonly IOptions<MartenOperationAuditOptions> Options =
        Microsoft.Extensions.Options.Options.Create(new MartenOperationAuditOptions());

    // granularity, periods in ascending order with their start, cutoff (ISO 8601, UTC), periods the purge destroys
    public static TheoryData<TemporalKeyGranularity, string, string> CutoffCases() => new()
    {
        { TemporalKeyGranularity.Monthly, "2020-02-15T00:00:00", "2019-12,2020-01" },
        { TemporalKeyGranularity.Monthly, "2020-02-01T00:00:00", "2019-12,2020-01" },
        { TemporalKeyGranularity.Monthly, "2020-01-31T23:59:59", "2019-12" },
        { TemporalKeyGranularity.Quarterly, "2020-05-15T00:00:00", "2019-Q4,2020-Q1" },
        { TemporalKeyGranularity.Quarterly, "2020-04-01T00:00:00", "2019-Q4,2020-Q1" },
        { TemporalKeyGranularity.Quarterly, "2020-03-31T23:59:59", "2019-Q4" },
        { TemporalKeyGranularity.Yearly, "2020-06-30T00:00:00", "2018,2019" },
        { TemporalKeyGranularity.Yearly, "2020-01-01T00:00:00", "2018,2019" },
        { TemporalKeyGranularity.Yearly, "2019-12-31T23:59:59", "2018" },
    };

    private static (string Period, DateTime Start)[] PeriodsOf(TemporalKeyGranularity granularity)
    {
        static DateTime Utc(int year, int month) => new(year, month, 1, 0, 0, 0, DateTimeKind.Utc);

        return granularity switch
        {
            TemporalKeyGranularity.Monthly =>
                [("2019-12", Utc(2019, 12)), ("2020-01", Utc(2020, 1)), ("2020-02", Utc(2020, 2)), ("2020-03", Utc(2020, 3))],
            TemporalKeyGranularity.Quarterly =>
                [("2019-Q4", Utc(2019, 10)), ("2020-Q1", Utc(2020, 1)), ("2020-Q2", Utc(2020, 4)), ("2020-Q3", Utc(2020, 7))],
            _ => [("2018", Utc(2018, 1)), ("2019", Utc(2019, 1)), ("2020", Utc(2020, 1)), ("2021", Utc(2021, 1))],
        };
    }

    private static DateTime Cutoff(string iso) =>
        DateTime.SpecifyKind(DateTime.Parse(iso, System.Globalization.CultureInfo.InvariantCulture), DateTimeKind.Utc);

    [Theory]
    [MemberData(nameof(CutoffCases))]
    public void MartenProvider_SelectsOnlyThePeriodsThatEndedAtOrBeforeTheCutoff(
        TemporalKeyGranularity granularity, string cutoff, string expected)
    {
        var keys = PeriodsOf(granularity)
            .Select(p => new TemporalKeyDocument { Id = p.Period, Period = p.Period, Version = 1 });

        var selected = MartenTemporalKeyProvider.SelectPeriodsBefore(keys, Cutoff(cutoff), granularity);

        selected.ShouldBe(expected.Split(','), ignoreOrder: true);
    }

    [Theory]
    [MemberData(nameof(CutoffCases))]
    public async Task InMemoryProvider_DestroysOnlyThePeriodsThatEndedAtOrBeforeTheCutoff(
        TemporalKeyGranularity granularity, string cutoff, string expected)
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var sut = new InMemoryTemporalKeyProvider(time, NullLogger<InMemoryTemporalKeyProvider>.Instance);
        var periods = PeriodsOf(granularity);

        foreach (var (period, start) in periods)
        {
            time.SetUtcNow(new DateTimeOffset(start, TimeSpan.Zero));
            (await sut.GetOrCreateKeyAsync(period)).IsRight.ShouldBeTrue();
        }

        var result = await sut.DestroyKeysBeforeAsync(Cutoff(cutoff), granularity);

        var destroyed = expected.Split(',');
        result.Match(Right: count => count, Left: _ => -1).ShouldBe(destroyed.Length);
        foreach (var (period, _) in periods)
        {
            (await sut.GetKeyAsync(period)).IsLeft.ShouldBe(destroyed.Contains(period), period);
        }
    }

    [Theory]
    [InlineData("9999-12", TemporalKeyGranularity.Monthly)]
    [InlineData("9999", TemporalKeyGranularity.Yearly)]
    [InlineData("not-a-period", TemporalKeyGranularity.Monthly)]
    public void MartenProvider_NeverSelectsAPeriodWithoutARepresentableEnd(string period, TemporalKeyGranularity granularity)
    {
        var keys = new[] { new TemporalKeyDocument { Id = period, Period = period, Version = 1 } };

        MartenTemporalKeyProvider.SelectPeriodsBefore(keys, DateTime.SpecifyKind(DateTime.MaxValue, DateTimeKind.Utc), granularity)
            .ShouldBeEmpty();
    }

    [Theory]
    [InlineData("9999-12", TemporalKeyGranularity.Monthly)]
    [InlineData("9999", TemporalKeyGranularity.Yearly)]
    [InlineData("not-a-period", TemporalKeyGranularity.Monthly)]
    public async Task InMemoryProvider_NeverDestroysAPeriodWithoutARepresentableEnd(string period, TemporalKeyGranularity granularity)
    {
        var sut = new InMemoryTemporalKeyProvider(TimeProvider.System, NullLogger<InMemoryTemporalKeyProvider>.Instance);
        (await sut.GetOrCreateKeyAsync(period)).IsRight.ShouldBeTrue();

        var result = await sut.DestroyKeysBeforeAsync(DateTime.SpecifyKind(DateTime.MaxValue, DateTimeKind.Utc), granularity);

        result.Match(Right: count => count, Left: _ => -1).ShouldBe(0);
        (await sut.GetKeyAsync(period)).IsRight.ShouldBeTrue();
    }

    // A granularity change never leaves the periods of the old format unselected (issue #5462).
    [Theory]
    [InlineData("2020-01", TemporalKeyGranularity.Yearly)]
    [InlineData("2020-Q1", TemporalKeyGranularity.Monthly)]
    [InlineData("2020", TemporalKeyGranularity.Quarterly)]
    [InlineData("1-Q1", TemporalKeyGranularity.Monthly)] // the quarterly year is written unpadded
    public async Task BothProviders_SelectThePeriodsOfAnotherGranularitysFormat(
        string period, TemporalKeyGranularity configured)
    {
        var sut = new InMemoryTemporalKeyProvider(TimeProvider.System, NullLogger<InMemoryTemporalKeyProvider>.Instance);
        (await sut.GetOrCreateKeyAsync(period)).IsRight.ShouldBeTrue();
        var keys = new[] { new TemporalKeyDocument { Id = period, Period = period, Version = 1 } };
        var cutoff = Cutoff("2021-01-01T00:00:00");

        MartenTemporalKeyProvider.SelectPeriodsBefore(keys, cutoff, configured).ShouldBe([period]);
        var result = await sut.DestroyKeysBeforeAsync(cutoff, configured);

        result.Match(Right: count => count, Left: _ => -1).ShouldBe(1);
    }

    [Fact]
    public async Task BothProviders_WithAnUndefinedGranularity_DestroyNothing()
    {
        var sut = new InMemoryTemporalKeyProvider(TimeProvider.System, NullLogger<InMemoryTemporalKeyProvider>.Instance);
        (await sut.GetOrCreateKeyAsync("2020-01")).IsRight.ShouldBeTrue();
        var keys = new[] { new TemporalKeyDocument { Id = "2020-01", Period = "2020-01", Version = 1 } };
        var cutoff = Cutoff("2021-01-01T00:00:00");

        MartenTemporalKeyProvider.SelectPeriodsBefore(keys, cutoff, (TemporalKeyGranularity)999).ShouldBeEmpty();
        var result = await sut.DestroyKeysBeforeAsync(cutoff, (TemporalKeyGranularity)999);

        result.Match(Right: count => count, Left: _ => -1).ShouldBe(0);
    }

    // A period with a component no date can hold is never destroyed and does not fail the purge of the others.
    [Theory]
    [InlineData("0000-Q1", TemporalKeyGranularity.Quarterly)]
    [InlineData("-001-Q1", TemporalKeyGranularity.Quarterly)]
    [InlineData("0000-01", TemporalKeyGranularity.Monthly)]
    [InlineData("0000", TemporalKeyGranularity.Yearly)]
    public async Task BothProviders_NeverDestroyAPeriodWithAnImpossibleDate(string period, TemporalKeyGranularity configured)
    {
        var sut = new InMemoryTemporalKeyProvider(TimeProvider.System, NullLogger<InMemoryTemporalKeyProvider>.Instance);
        (await sut.GetOrCreateKeyAsync(period)).IsRight.ShouldBeTrue();
        (await sut.GetOrCreateKeyAsync("2020-01")).IsRight.ShouldBeTrue();
        var keys = new[] { period, "2020-01" }.Select(p => new TemporalKeyDocument { Id = p, Period = p, Version = 1 });
        var cutoff = Cutoff("2021-01-01T00:00:00");

        MartenTemporalKeyProvider.SelectPeriodsBefore(keys, cutoff, configured).ShouldBe(["2020-01"]);
        var result = await sut.DestroyKeysBeforeAsync(cutoff, configured);

        result.Match(Right: count => count, Left: _ => -1).ShouldBe(1);
        (await sut.GetKeyAsync(period)).IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task InMemoryProvider_GetKeyOfAMissingVersion_ReturnsLeft()
    {
        var sut = new InMemoryTemporalKeyProvider(TimeProvider.System, NullLogger<InMemoryTemporalKeyProvider>.Instance);
        (await sut.GetOrCreateKeyAsync("2020-01")).IsRight.ShouldBeTrue();

        (await sut.GetKeyAsync("2020-01", 2)).IsLeft.ShouldBeTrue();
        (await sut.GetKeyAsync("2020-01", 1)).IsRight.ShouldBeTrue();
        (await sut.GetKeyAsync("2020-01")).IsRight.ShouldBeTrue();
    }

    // ---- cancellation requested by the caller ----

    [Fact]
    public async Task InMemoryProvider_DestroyWithCancelledToken_PropagatesAndLogsNoError()
    {
        var logger = new FakeLogger<InMemoryTemporalKeyProvider>();
        var sut = new InMemoryTemporalKeyProvider(TimeProvider.System, logger);

        await ShouldCancel(token => sut.DestroyKeysBeforeAsync(Cutoff("2020-01-01T00:00:00"), TemporalKeyGranularity.Monthly, null, token));

        ShouldHaveNoError(logger);
    }

    [Fact]
    public async Task InMemoryProvider_EveryOtherOperationWithCancelledToken_Propagates()
    {
        var sut = new InMemoryTemporalKeyProvider(TimeProvider.System, NullLogger<InMemoryTemporalKeyProvider>.Instance);

        await ShouldCancel(token => sut.GetOrCreateKeyAsync("2020-01", token));
        await ShouldCancel(token => sut.GetKeyAsync("2020-01", null, token));
        await ShouldCancel(token => sut.IsKeyDestroyedAsync("2020-01", token));
        await ShouldCancel(token => sut.GetActiveKeysAsync(token));

        sut.PeriodCount.ShouldBe(0);
    }

    [Fact]
    public async Task MartenProvider_EveryOperationWithCancelledToken_PropagatesAndLogsNoError()
    {
        var session = Substitute.For<IDocumentSession>();
        session.Query<TemporalKeyDocument>().Throws(new OperationCanceledException());
        session.LoadAsync<TemporalKeyDestroyedMarker>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new OperationCanceledException());
        ReturnAsOwnSession(session, session);
        var logger = new FakeLogger<MartenTemporalKeyProvider>();
        var sut = new MartenTemporalKeyProvider(session, TimeProvider.System, logger);

        await ShouldCancel(token => sut.DestroyKeysBeforeAsync(Cutoff("2020-01-01T00:00:00"), TemporalKeyGranularity.Monthly, null, token));
        await ShouldCancel(token => sut.GetOrCreateKeyAsync("2020-01", token));
        await ShouldCancel(token => sut.GetKeyAsync("2020-01", null, token));
        await ShouldCancel(token => sut.IsKeyDestroyedAsync("2020-01", token));
        await ShouldCancel(token => sut.GetActiveKeysAsync(token));

        ShouldHaveNoError(logger);
    }

    [Fact]
    public async Task MartenProvider_DestroyWithACancellationNotRequestedByTheCaller_ReturnsLeft()
    {
        var session = Substitute.For<IDocumentSession>();
        session.Query<TemporalKeyDocument>().Throws(new OperationCanceledException());
        ReturnAsOwnSession(session, session);
        var sut = new MartenTemporalKeyProvider(session, TimeProvider.System, NullLogger<MartenTemporalKeyProvider>.Instance);

        var result = await sut.DestroyKeysBeforeAsync(Cutoff("2020-01-01T00:00:00"), TemporalKeyGranularity.Monthly);

        result.IsLeft.ShouldBeTrue();
    }

    [Theory]
    [InlineData(true, true, false)]
    [InlineData(false, false, false)]
    [InlineData(false, true, true)]
    public async Task MartenProvider_GetKeyOfAVersion_YieldsOnlyAStoredKeyOfAnUnmarkedPeriod(
        bool marked, bool stored, bool expected)
    {
        var session = Substitute.For<IDocumentSession>();
        session.LoadAsync<TemporalKeyDestroyedMarker>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(marked ? new TemporalKeyDestroyedMarker { Period = "2020-01" } : null);
        session.LoadAsync<TemporalKeyDocument>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(stored ? new TemporalKeyDocument { Id = "temporal:2020-01:v1", Period = "2020-01", Version = 1 } : null);
        var sut = new MartenTemporalKeyProvider(session, TimeProvider.System, NullLogger<MartenTemporalKeyProvider>.Instance);

        var result = await sut.GetKeyAsync("2020-01", 1);

        result.IsRight.ShouldBe(expected);
    }

    // ---- which existing markers authorise deleting leftover keys (issue #5462) ----

    [Theory]
    [InlineData(null, null, false)]
    [InlineData("erasure", null, true)]
    [InlineData(null, "2020-02-01T00:00:00", true)]
    [InlineData(null, "2020-01-31T23:59:59", false)]
    [InlineData(null, "", false)]
    [InlineData("erasure", "2020-02-01T00:00:00", false)]
    public void MartenProvider_AuthorisesKeyDeletionOnlyUnderAValidMarker(string? erasure, string? retentionCutoff, bool expected)
    {
        var at = new DateTimeOffset(2026, 10, 1, 8, 0, 0, TimeSpan.Zero);
        var marker = new TemporalKeyDestroyedMarker
        {
            Period = "2020-01",
            ErasureRequestId = erasure,
            ErasureRequestedAtUtc = erasure is null ? null : at,
            ErasureActor = erasure is null ? null : "dpo",
            // null: no retention reference; empty: a retention reference without its cutoff
            RetentionPolicyId = retentionCutoff is null ? null : "policy",
            RetentionCutoffUtc = string.IsNullOrEmpty(retentionCutoff) ? null : new DateTimeOffset(Cutoff(retentionCutoff)),
            RetentionExecutedAtUtc = retentionCutoff is null ? null : at,
            RetentionActor = retentionCutoff is null ? null : "system",
        };

        MartenTemporalKeyProvider.AuthorisesKeyDeletion(marker, "2020-01").ShouldBe(expected);
    }

    [Fact]
    public void MartenProvider_RecognisesOnlyADuplicateKeyConflict()
    {
        var duplicate = new Npgsql.PostgresException("duplicate", "ERROR", "ERROR", Npgsql.PostgresErrorCodes.UniqueViolation);

        MartenTemporalKeyProvider.IsDuplicateKeyConflict(new InvalidOperationException("save", duplicate)).ShouldBeTrue();
        MartenTemporalKeyProvider.IsDuplicateKeyConflict(new InvalidOperationException("save")).ShouldBeFalse();
    }

    private static void ReturnAsOwnSession(IDocumentSession injected, IDocumentSession own) =>
        injected.DocumentStore.LightweightSession(Arg.Any<string>()).Returns(own);

    [Fact]
    public async Task OperationStore_EveryOperationWithCancelledToken_PropagatesAndLogsNoError()
    {
        var (store, logger) = CreateOperationStore(CancellingSession(), CancellingKeys());
        var entry = new OperationAuditEntry
        {
            Id = Guid.NewGuid(),
            CorrelationId = "c",
            Action = "Create",
            EntityType = "Order",
            Outcome = AuditOutcome.Success,
            TimestampUtc = Cutoff("2020-01-01T00:00:00"),
            StartedAtUtc = DateTimeOffset.UnixEpoch,
            CompletedAtUtc = DateTimeOffset.UnixEpoch,
        };

        await ShouldCancel(token => store.PurgeEntriesAsync(Cutoff("2020-01-01T00:00:00"), token));
        await ShouldCancel(token => store.RecordAsync(entry, token));
        await ShouldCancel(token => store.GetByEntityAsync("Order", null, token));
        await ShouldCancel(token => store.GetByUserAsync("u", null, null, token));
        await ShouldCancel(token => store.GetByCorrelationIdAsync("c", token));
        await ShouldCancel(token => store.QueryAsync(new OperationAuditQuery(), token));

        ShouldHaveNoError(logger);
    }

    [Fact]
    public async Task ReadStore_EveryOperationWithCancelledToken_PropagatesAndLogsNoError()
    {
        var (store, logger) = CreateReadStore(CancellingSession(), CancellingKeys());
        var entry = new ReadAuditEntry
        {
            Id = Guid.NewGuid(),
            EntityType = "Patient",
            EntityId = "p1",
            AccessedAtUtc = DateTimeOffset.UnixEpoch,
            AccessMethod = ReadAccessMethod.Api,
            EntityCount = 1,
        };

        await ShouldCancel(token => store.PurgeEntriesAsync(DateTimeOffset.UnixEpoch, token));
        await ShouldCancel(token => store.LogReadAsync(entry, token));
        await ShouldCancel(token => store.GetAccessHistoryAsync("Patient", "p1", token));
        await ShouldCancel(token => store.GetUserAccessHistoryAsync("u", DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, token));
        await ShouldCancel(token => store.QueryAsync(new ReadAuditQuery(), token));

        ShouldHaveNoError(logger);
    }

    [Fact]
    public async Task Stores_EveryReadAndPurgeWithACancellationNotRequestedByTheCaller_ReturnLeft()
    {
        var (operationStore, _) = CreateOperationStore(CancellingSession(), CancellingKeys());
        var (readStore, _) = CreateReadStore(CancellingSession(), CancellingKeys());

        (await operationStore.PurgeEntriesAsync(Cutoff("2020-01-01T00:00:00"))).IsLeft.ShouldBeTrue();
        (await operationStore.GetByEntityAsync("Order", null)).IsLeft.ShouldBeTrue();
        (await operationStore.GetByUserAsync("u", null, null)).IsLeft.ShouldBeTrue();
        (await operationStore.GetByCorrelationIdAsync("c")).IsLeft.ShouldBeTrue();
        (await operationStore.QueryAsync(new OperationAuditQuery())).IsLeft.ShouldBeTrue();
        (await readStore.PurgeEntriesAsync(DateTimeOffset.UnixEpoch)).IsLeft.ShouldBeTrue();
        (await readStore.GetAccessHistoryAsync("Patient", "p1")).IsLeft.ShouldBeTrue();
        (await readStore.GetUserAccessHistoryAsync("u", DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch)).IsLeft.ShouldBeTrue();
        (await readStore.QueryAsync(new ReadAuditQuery())).IsLeft.ShouldBeTrue();
    }

    private static async Task ShouldCancel<T>(Func<CancellationToken, ValueTask<Either<EncinaError, T>>> act)
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(async () => await act(cts.Token));
    }

    private static void ShouldHaveNoError<T>(FakeLogger<T> logger) =>
        logger.Collector.GetSnapshot().ShouldNotContain(record => record.Level >= LogLevel.Error);

    private static IDocumentSession CancellingSession()
    {
        var session = Substitute.For<IDocumentSession>();
        session.Query<OperationAuditEntryReadModel>().Throws(new OperationCanceledException());
        session.Query<ReadAuditEntryReadModel>().Throws(new OperationCanceledException());
        return session;
    }

    private static ITemporalKeyProvider CancellingKeys()
    {
        var keys = Substitute.For<ITemporalKeyProvider>();
#pragma warning disable CA2012 // NSubstitute setup: the ValueTask is never consumed
        keys.GetOrCreateKeyAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns<ValueTask<Either<EncinaError, TemporalKeyInfo>>>(_ => throw new OperationCanceledException());
        keys.DestroyKeysBeforeAsync(
                Arg.Any<DateTime>(), Arg.Any<TemporalKeyGranularity>(), Arg.Any<KeyDestructionReference?>(), Arg.Any<CancellationToken>())
            .Returns<ValueTask<Either<EncinaError, int>>>(_ => throw new OperationCanceledException());
#pragma warning restore CA2012
        return keys;
    }

    private static (MartenOperationAuditStore Store, FakeLogger<MartenOperationAuditStore> Logger) CreateOperationStore(
        IDocumentSession session, ITemporalKeyProvider keys)
    {
        var logger = new FakeLogger<MartenOperationAuditStore>();
        var encryptor = new AuditEventEncryptor(keys, Options, NullLogger<AuditEventEncryptor>.Instance);
        return (new MartenOperationAuditStore(session, encryptor, keys, Options, logger, TimeProvider.System), logger);
    }

    private static (MartenReadAuditStore Store, FakeLogger<MartenReadAuditStore> Logger) CreateReadStore(
        IDocumentSession session, ITemporalKeyProvider keys)
    {
        var logger = new FakeLogger<MartenReadAuditStore>();
        var encryptor = new AuditEventEncryptor(keys, Options, NullLogger<AuditEventEncryptor>.Instance);
        return (new MartenReadAuditStore(session, encryptor, keys, Options, logger, TimeProvider.System), logger);
    }
}
