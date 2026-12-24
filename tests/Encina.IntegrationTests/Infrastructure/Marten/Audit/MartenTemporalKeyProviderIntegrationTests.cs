using Encina.Audit.Marten;
using Encina.Audit.Marten.Crypto;
using Encina.IntegrationTests.Infrastructure.Marten.Fixtures;

using Marten;
using Marten.Services;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;

using Npgsql;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using Shouldly;

namespace Encina.IntegrationTests.Infrastructure.Marten.Audit;

/// <summary>
/// Integration tests for <see cref="MartenTemporalKeyProvider"/> using a real PostgreSQL instance.
/// </summary>
[Collection(MartenCollection.Name)]
[Trait("Category", "Integration")]
[Trait("Database", "PostgreSQL")]
public sealed class MartenTemporalKeyProviderIntegrationTests : IAsyncLifetime
{
    private readonly MartenFixture _fixture;

    public MartenTemporalKeyProviderIntegrationTests(MartenFixture fixture)
    {
        _fixture = fixture;
    }

    public ValueTask InitializeAsync()
    {
        Assert.SkipUnless(_fixture.IsAvailable, "Marten PostgreSQL container not available");
        return ValueTask.CompletedTask;
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task GetOrCreateKeyAsync_NewPeriod_PersistsToMarten()
    {
        // Arrange
        await using var session = _fixture.Store!.LightweightSession();
        var sut = new MartenTemporalKeyProvider(
            session, TimeProvider.System, NullLogger<MartenTemporalKeyProvider>.Instance);
        var period = $"test-{Guid.NewGuid():N}";

        // Act
        var result = await sut.GetOrCreateKeyAsync(period);

        // Assert — capture Left error for CI diagnostics
        result.Match(
            Right: _ => { },
            Left: err => Assert.Fail($"GetOrCreateKeyAsync returned Left: {err}"));
        result.IsRight.ShouldBeTrue("Should create key for new period");
        var info = result.Match(Right: i => i, Left: err => throw new InvalidOperationException($"GetOrCreateKeyAsync returned Left: {err}"));
        info.Period.ShouldBe(period);
        info.KeyMaterial.Length.ShouldBe(32);
        info.Version.ShouldBe(1);
        info.Status.ShouldBe(TemporalKeyStatus.Active);
    }

    [Fact]
    public async Task GetOrCreateKeyAsync_ExistingPeriod_ReturnsSameKey()
    {
        // Arrange
        await using var session = _fixture.Store!.LightweightSession();
        var sut = new MartenTemporalKeyProvider(
            session, TimeProvider.System, NullLogger<MartenTemporalKeyProvider>.Instance);
        var period = $"test-{Guid.NewGuid():N}";

        // Act
        var first = await sut.GetOrCreateKeyAsync(period);
        var second = await sut.GetOrCreateKeyAsync(period);

        // Assert
        first.IsRight.ShouldBeTrue();
        second.IsRight.ShouldBeTrue();

        var firstKey = ((TemporalKeyInfo)first).KeyMaterial;
        var secondKey = ((TemporalKeyInfo)second).KeyMaterial;

        firstKey.SequenceEqual(secondKey).ShouldBeTrue("Same period should return same key");
    }

    [Fact]
    public async Task GetKeyAsync_AfterCreate_ReturnsKey()
    {
        // Arrange
        await using var session = _fixture.Store!.LightweightSession();
        var sut = new MartenTemporalKeyProvider(
            session, TimeProvider.System, NullLogger<MartenTemporalKeyProvider>.Instance);
        var period = $"test-{Guid.NewGuid():N}";

        await sut.GetOrCreateKeyAsync(period);

        // Act
        var result = await sut.GetKeyAsync(period);

        // Assert
        result.IsRight.ShouldBeTrue();
        ((TemporalKeyInfo)result).Period.ShouldBe(period);
    }

    [Fact]
    public async Task GetKeyAsync_NonExistentPeriod_ReturnsLeft()
    {
        // Arrange
        await using var session = _fixture.Store!.LightweightSession();
        var sut = new MartenTemporalKeyProvider(
            session, TimeProvider.System, NullLogger<MartenTemporalKeyProvider>.Instance);

        // Act
        var result = await sut.GetKeyAsync($"nonexistent-{Guid.NewGuid():N}");

        // Assert
        result.IsLeft.ShouldBeTrue();
    }

    [Fact]
    public async Task DestroyKeysBeforeAsync_CutoffInsideAPeriod_KeepsThatPeriodsKey()
    {
        // A schema of its own: the purge destroys every older period of the schema it runs against (issue #5512).
        using var store = DocumentStore.For(options =>
        {
            options.Connection(_fixture.ConnectionString);
            options.DatabaseSchemaName = $"audit_keys_period_{Guid.NewGuid():N}"[..40];
        });
        await store.Storage.ApplyAllConfiguredChangesToDatabaseAsync();
        await using var session = store.LightweightSession();
        var sut = new MartenTemporalKeyProvider(
            session, TimeProvider.System, NullLogger<MartenTemporalKeyProvider>.Instance);
        (await sut.GetOrCreateKeyAsync("2020-01")).IsRight.ShouldBeTrue();
        (await sut.GetOrCreateKeyAsync("2020-02")).IsRight.ShouldBeTrue();

        var result = await sut.DestroyKeysBeforeAsync(
            new DateTime(2020, 2, 15, 0, 0, 0, DateTimeKind.Utc),
            TemporalKeyGranularity.Monthly);

        result.IsRight.ShouldBeTrue();
        ((int)result).ShouldBe(1);
        (await sut.GetKeyAsync("2020-01")).IsLeft.ShouldBeTrue();
        (await sut.GetKeyAsync("2020-02")).IsRight.ShouldBeTrue("the period contains the cutoff and has not ended");
    }

    [Fact]
    public async Task DestroyKeysBeforeAsync_WithCancelledToken_Propagates()
    {
        await using var session = _fixture.Store!.LightweightSession();
        var sut = new MartenTemporalKeyProvider(
            session, TimeProvider.System, NullLogger<MartenTemporalKeyProvider>.Instance);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(async () => await sut.DestroyKeysBeforeAsync(
            new DateTime(1700, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            TemporalKeyGranularity.Monthly,
            cancellationToken: cts.Token));
    }

    [Fact]
    public async Task DestroyKeysBeforeAsync_CancelledDuringTheSecondMarkerQuery_StagesAndLogsNothing()
    {
        // The destruction runs in a session of its own, so the query logger is registered on the store.
        using var cts = new CancellationTokenSource();
        var armed = false;
        var markerQueries = 0;
        var queryLogger = Substitute.For<IMartenSessionLogger>();
        queryLogger.When(l => l.OnBeforeExecute(Arg.Any<NpgsqlCommand>())).Do(call =>
        {
            if (armed
                && call.Arg<NpgsqlCommand>().CommandText.Contains("temporalkeydestroyedmarker", StringComparison.OrdinalIgnoreCase)
                && ++markerQueries == 2)
            {
                cts.Cancel();
            }
        });
        var martenLogger = Substitute.For<IMartenLogger>();
        martenLogger.StartSession(Arg.Any<IQuerySession>()).Returns(queryLogger);
        using var store = await CreateStoreAsync(options => options.Logger(martenLogger));
        await using var session = store.LightweightSession();
        var logger = new FakeLogger<MartenTemporalKeyProvider>();
        var sut = new MartenTemporalKeyProvider(session, TimeProvider.System, logger);
        (await sut.GetOrCreateKeyAsync("2020-01")).IsRight.ShouldBeTrue();
        (await sut.GetOrCreateKeyAsync("2020-02")).IsRight.ShouldBeTrue();
        armed = true;

        await Should.ThrowAsync<OperationCanceledException>(async () => await sut.DestroyKeysBeforeAsync(
            new DateTime(2020, 3, 1, 0, 0, 0, DateTimeKind.Utc),
            TemporalKeyGranularity.Monthly,
            cancellationToken: cts.Token));
        await session.SaveChangesAsync();

        markerQueries.ShouldBe(2);
        logger.Collector.GetSnapshot().ShouldNotContain(r => r.Message.StartsWith("Destroyed temporal keys", StringComparison.Ordinal));
        await using var verification = store.LightweightSession();
        var reader = new MartenTemporalKeyProvider(verification, TimeProvider.System, logger);
        (await reader.GetKeyAsync("2020-01")).IsRight.ShouldBeTrue("nothing was staged, so the later save destroyed nothing");
        (await reader.GetKeyAsync("2020-02")).IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task DestroyKeysBeforeAsync_WhenTheSaveFails_LogsNoDestruction()
    {
        var listener = Substitute.For<IDocumentSessionListener>();
        using var store = await CreateStoreAsync(options => options.Listeners.Add(listener));
        await using var seeding = store.LightweightSession();
        var seeder = new MartenTemporalKeyProvider(
            seeding, TimeProvider.System, NullLogger<MartenTemporalKeyProvider>.Instance);
        (await seeder.GetOrCreateKeyAsync("2020-01")).IsRight.ShouldBeTrue();
        listener.BeforeSaveChangesAsync(Arg.Any<IDocumentSession>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("save failed"));
        await using var session = store.LightweightSession();
        var logger = new FakeLogger<MartenTemporalKeyProvider>();
        var sut = new MartenTemporalKeyProvider(session, TimeProvider.System, logger);

        var result = await sut.DestroyKeysBeforeAsync(
            new DateTime(2020, 3, 1, 0, 0, 0, DateTimeKind.Utc), TemporalKeyGranularity.Monthly);

        result.IsLeft.ShouldBeTrue();
        logger.Collector.GetSnapshot().ShouldNotContain(r => r.Message.StartsWith("Destroyed temporal keys", StringComparison.Ordinal));
        (await seeder.GetKeyAsync("2020-01")).IsRight.ShouldBeTrue();
    }

    private async Task<DocumentStore> CreateStoreAsync(Action<StoreOptions> configure)
    {
        var store = DocumentStore.For(options =>
        {
            options.Connection(_fixture.ConnectionString);
            options.DatabaseSchemaName = $"audit_keys_{Guid.NewGuid():N}"[..40];
            configure(options);
        });
        await store.Storage.ApplyAllConfiguredChangesToDatabaseAsync();
        return store;
    }

    [Fact]
    public async Task DestroyKeysBeforeAsync_DestroysOlderPeriods()
    {
        // Arrange
        await using var session = _fixture.Store!.LightweightSession();
        var sut = new MartenTemporalKeyProvider(
            session, TimeProvider.System, NullLogger<MartenTemporalKeyProvider>.Instance);

        await sut.GetOrCreateKeyAsync("2020-01");
        await sut.GetOrCreateKeyAsync("2026-03");

        // Act
        var result = await sut.DestroyKeysBeforeAsync(
            new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            TemporalKeyGranularity.Monthly);

        // Assert
        result.IsRight.ShouldBeTrue();
        ((int)result).ShouldBeGreaterThan(0);

        // Verify destroyed
        var isDestroyed = await sut.IsKeyDestroyedAsync("2020-01");
        isDestroyed.IsRight.ShouldBeTrue();
        ((bool)isDestroyed).ShouldBeTrue();
    }

    [Fact]
    public async Task DestroyKeysBeforeAsync_WithReference_PersistsItInTheMarker_AndASecondRunSkipsThePeriod()
    {
        await using var session = _fixture.Store!.LightweightSession();
        var sut = new MartenTemporalKeyProvider(
            session, TimeProvider.System, NullLogger<MartenTemporalKeyProvider>.Instance);
        await sut.GetOrCreateKeyAsync("1901-05");
        var requested = new DateTimeOffset(2026, 10, 1, 8, 0, 0, TimeSpan.Zero);

        var first = await sut.DestroyKeysBeforeAsync(
            new DateTime(1901, 6, 1, 0, 0, 0, DateTimeKind.Utc), TemporalKeyGranularity.Monthly, new ErasureReference("erasure-9", requested, "dpo"));
        var second = await sut.DestroyKeysBeforeAsync(
            new DateTime(1901, 6, 1, 0, 0, 0, DateTimeKind.Utc), TemporalKeyGranularity.Monthly, new ErasureReference("erasure-10", requested, "dpo"));

        first.IsRight.ShouldBeTrue();
        second.IsRight.ShouldBeTrue();
        ((int)first).ShouldBe(1);
        ((int)second).ShouldBe(0);
        await using var query = _fixture.Store!.QuerySession();
        var marker = await query.LoadAsync<TemporalKeyDestroyedMarker>(TemporalPeriodHelper.FormatDestroyedMarkerId("1901-05"));
        marker!.HasErasureReference().ShouldBeTrue();
        marker.ErasureRequestId.ShouldBe("erasure-9", "the second run must not overwrite the first marker");
        marker.ErasureActor.ShouldBe("dpo");
        marker.ErasureRequestedAtUtc.ShouldBe(requested);
    }

    [Fact]
    public async Task DestroyKeysBeforeAsync_WithoutReference_PersistsAMarkerWithoutOne()
    {
        await using var session = _fixture.Store!.LightweightSession();
        var sut = new MartenTemporalKeyProvider(
            session, TimeProvider.System, NullLogger<MartenTemporalKeyProvider>.Instance);
        await sut.GetOrCreateKeyAsync("1902-05");

        var result = await sut.DestroyKeysBeforeAsync(
            new DateTime(1902, 6, 1, 0, 0, 0, DateTimeKind.Utc), TemporalKeyGranularity.Monthly);

        result.IsRight.ShouldBeTrue();
        ((int)result).ShouldBe(1);
        await using var query = _fixture.Store!.QuerySession();
        var marker = await query.LoadAsync<TemporalKeyDestroyedMarker>(TemporalPeriodHelper.FormatDestroyedMarkerId("1902-05"));
        marker!.HasErasureReference().ShouldBeFalse();
        marker.ErasureRequestId.ShouldBeNull();
    }

    [Fact]
    public async Task DestroyKeysBeforeAsync_WithInvalidReference_ReturnsLeftAndDestroysNothing()
    {
        await using var session = _fixture.Store!.LightweightSession();
        var sut = new MartenTemporalKeyProvider(
            session, TimeProvider.System, NullLogger<MartenTemporalKeyProvider>.Instance);
        await sut.GetOrCreateKeyAsync("1903-05");

        var result = await sut.DestroyKeysBeforeAsync(
            new DateTime(1903, 6, 1, 0, 0, 0, DateTimeKind.Utc), TemporalKeyGranularity.Monthly, new ErasureReference("", default, ""));

        result.IsLeft.ShouldBeTrue();
        var destroyed = await sut.IsKeyDestroyedAsync("1903-05");
        destroyed.IsRight.ShouldBeTrue();
        ((bool)destroyed).ShouldBeFalse();
        (await sut.GetKeyAsync("1903-05")).IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task IsKeyDestroyedAsync_ActivePeriod_ReturnsFalse()
    {
        // Arrange
        await using var session = _fixture.Store!.LightweightSession();
        var sut = new MartenTemporalKeyProvider(
            session, TimeProvider.System, NullLogger<MartenTemporalKeyProvider>.Instance);
        var period = $"test-{Guid.NewGuid():N}";

        await sut.GetOrCreateKeyAsync(period);

        // Act
        var result = await sut.IsKeyDestroyedAsync(period);

        // Assert
        result.IsRight.ShouldBeTrue();
        ((bool)result).ShouldBeFalse();
    }

    [Fact]
    public async Task GetActiveKeysAsync_ReturnsOnlyActiveKeys()
    {
        // Arrange
        await using var session = _fixture.Store!.LightweightSession();
        var sut = new MartenTemporalKeyProvider(
            session, TimeProvider.System, NullLogger<MartenTemporalKeyProvider>.Instance);

        var activePeriod = $"active-{Guid.NewGuid():N}";
        await sut.GetOrCreateKeyAsync(activePeriod);

        // Act
        var result = await sut.GetActiveKeysAsync();

        // Assert
        result.IsRight.ShouldBeTrue();
        var keys = result.Match(Right: k => k, Left: err => throw new InvalidOperationException($"GetActiveKeysAsync returned Left: {err}"));
        keys.ShouldNotBeEmpty();
        keys.ShouldContain(k => k.Period == activePeriod);
        keys.ShouldAllBe(k => k.Status == TemporalKeyStatus.Active);
    }
}
