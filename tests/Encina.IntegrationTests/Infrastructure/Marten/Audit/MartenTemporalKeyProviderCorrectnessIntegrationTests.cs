using System.Security.Cryptography;

using Encina.Audit.Marten;
using Encina.Audit.Marten.Crypto;
using Encina.IntegrationTests.Infrastructure.Marten.Fixtures;

using Marten;
using Marten.Linq.SoftDeletes;
using Marten.Services;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;

using Shouldly;

namespace Encina.IntegrationTests.Infrastructure.Marten.Audit;

/// <summary>
/// Correctness of <see cref="MartenTemporalKeyProvider"/> on real PostgreSQL (issue #5462): the first key of a period
/// is created once, a marked period never yields a key, and keys are destroyed only under a valid marker, by hard
/// delete, within the session's tenant.
/// </summary>
[Collection(MartenCollection.Name)]
[Trait("Category", "Integration")]
[Trait("Database", "PostgreSQL")]
public sealed class MartenTemporalKeyProviderCorrectnessIntegrationTests : IAsyncLifetime
{
    private const string Period = "2020-01";
    private static readonly DateTime Cutoff = new(2021, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTimeOffset At = new(2026, 10, 1, 8, 0, 0, TimeSpan.Zero);

    private readonly MartenFixture _fixture;
    private readonly List<IAsyncDisposable> _sessions = [];
    private readonly List<DocumentStore> _stores = [];

    public MartenTemporalKeyProviderCorrectnessIntegrationTests(MartenFixture fixture)
    {
        _fixture = fixture;
    }

    public ValueTask InitializeAsync()
    {
        Assert.SkipUnless(_fixture.IsAvailable, "Marten PostgreSQL container not available");
        return ValueTask.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var session in _sessions)
        {
            await session.DisposeAsync();
        }

        foreach (var store in _stores)
        {
            store.Dispose();
        }
    }

    [Fact]
    public async Task GetOrCreateKeyAsync_TwoCallersThatBothSeeNoKey_GetTheSameKey()
    {
        // The second caller runs complete between the first caller's lookup and its save.
        var schema = NewSchema();
        var plain = await NewStoreAsync(schema);
        var listener = new RunOnceBeforeSave();
        var racing = await NewStoreAsync(schema, o => o.Listeners.Add(listener));
        TemporalKeyInfo? second = null;
        listener.Action = async token => second = (TemporalKeyInfo)await NewProvider(plain).GetOrCreateKeyAsync(Period, token);

        var first = await NewProvider(racing).GetOrCreateKeyAsync(Period);

        second.ShouldNotBeNull();
        first.IsRight.ShouldBeTrue();
        ((TemporalKeyInfo)first).KeyMaterial.ShouldBe(second.KeyMaterial);
        (await StoredKeysAsync(plain)).Single().KeyMaterial.ShouldBe(second.KeyMaterial);
    }

    [Fact]
    public async Task GetOrCreateKeyAsync_WhenThePeriodIsMarkedBeforeTheInsertCommits_LeavesNoKeyDocument()
    {
        var schema = NewSchema();
        var plain = await NewStoreAsync(schema);
        var listener = new RunOnceBeforeSave();
        var marking = await NewStoreAsync(schema, o => o.Listeners.Add(listener));
        listener.Action = async token =>
        {
            await using var session = plain.LightweightSession();
            session.Store(ErasureMarker());
            await session.SaveChangesAsync(token);
        };

        var result = await NewProvider(marking).GetOrCreateKeyAsync(Period);

        result.IsLeft.ShouldBeTrue();
        result.IfLeft(error => error.GetCode().IfNone(string.Empty).ShouldBe(MartenAuditErrors.KeyNotFoundCode));
        (await StoredKeysAsync(plain)).ShouldBeEmpty("the key that was never handed out is removed");
    }

    [Fact]
    public async Task GetOrCreateKeyAsync_WhenTheConflictingPeriodIsMarked_YieldsNoKey()
    {
        // Between the lookup and the insert another writer stores a key and the period's marker.
        var schema = NewSchema();
        var plain = await NewStoreAsync(schema);
        var listener = new RunOnceBeforeSave();
        var racing = await NewStoreAsync(schema, o => o.Listeners.Add(listener));
        listener.Action = _ => StoreAsync(plain, ErasureMarker(), KeyDocument());

        var result = await NewProvider(racing).GetOrCreateKeyAsync(Period);

        result.IsLeft.ShouldBeTrue();
        result.IfLeft(error => error.GetCode().IfNone(string.Empty).ShouldBe(MartenAuditErrors.KeyNotFoundCode));
    }

    [Fact]
    public async Task GetOrCreateKeyAsync_CancelledAfterTheInsertOfAMarkedPeriod_StillRemovesTheNewKey()
    {
        var schema = NewSchema();
        var plain = await NewStoreAsync(schema);
        var listener = new RunOnceBeforeSave();
        var racing = await NewStoreAsync(schema, o => o.Listeners.Add(listener));
        using var cts = new CancellationTokenSource();
        listener.Action = async token =>
        {
            await using var session = plain.LightweightSession();
            session.Store(ErasureMarker());
            await session.SaveChangesAsync(token);
        };
        listener.AfterFirstCommit = cts.Cancel;

        var result = await NewProvider(racing).GetOrCreateKeyAsync(Period, cts.Token);

        cts.IsCancellationRequested.ShouldBeTrue();
        result.IfLeft(error => error.GetCode().IfNone(string.Empty).ShouldBe(MartenAuditErrors.KeyNotFoundCode));
        result.IsLeft.ShouldBeTrue();
        (await StoredKeysAsync(plain)).ShouldBeEmpty("the check and the removal are not cancelled");
    }

    [Fact]
    public async Task DestroyKeysBeforeAsync_WithASoftDeletedKey_RemovesItsRow()
    {
        var store = await NewStoreAsync(NewSchema(), o => o.Policies.AllDocumentsSoftDeleted());
        var sut = NewProvider(store);
        (await sut.GetOrCreateKeyAsync(Period)).IsRight.ShouldBeTrue();
        await using (var session = store.LightweightSession())
        {
            session.Delete<TemporalKeyDocument>(TemporalPeriodHelper.FormatKeyId(Period, 1));
            await session.SaveChangesAsync();
        }

        var result = await sut.DestroyKeysBeforeAsync(Cutoff, TemporalKeyGranularity.Monthly);

        ((int)result).ShouldBe(1);
        await using var query = store.QuerySession();
        var rows = await query.Query<TemporalKeyDocument>().Where(d => d.MaybeDeleted()).ToListAsync();
        rows.ShouldBeEmpty("a soft-deleted key still holds its material");
    }

    [Fact]
    public async Task MarkedPeriod_WithARestoredKeyDocument_YieldsNoKey()
    {
        var store = await NewStoreAsync(NewSchema());
        await StoreAsync(store, ErasureMarker(), KeyDocument());
        var sut = NewProvider(store);

        (await sut.GetOrCreateKeyAsync(Period)).IsLeft.ShouldBeTrue();
        (await sut.GetKeyAsync(Period)).IsLeft.ShouldBeTrue();
        (await sut.GetKeyAsync(Period, 1)).IsLeft.ShouldBeTrue();
        var active = await sut.GetActiveKeysAsync();
        active.IsRight.ShouldBeTrue();
        active.IfRight(keys => keys.ShouldBeEmpty());
    }

    [Fact]
    public async Task DestroyKeysBeforeAsync_WithSoftDeleteForAllDocuments_RemovesTheKeyRow()
    {
        var store = await NewStoreAsync(NewSchema(), o => o.Policies.AllDocumentsSoftDeleted());
        var sut = NewProvider(store);
        (await sut.GetOrCreateKeyAsync(Period)).IsRight.ShouldBeTrue();

        var result = await sut.DestroyKeysBeforeAsync(Cutoff, TemporalKeyGranularity.Monthly);

        ((int)result).ShouldBe(1);
        await using var query = store.QuerySession();
        var rows = await query.Query<TemporalKeyDocument>().Where(d => d.MaybeDeleted()).ToListAsync();
        rows.ShouldBeEmpty("a destroyed key leaves no row, soft-deleted or not");
    }

    [Theory]
    [InlineData("none", false)]
    [InlineData("both", false)]
    [InlineData("retention-before-period-end", false)]
    [InlineData("retention-without-cutoff", false)]
    [InlineData("retention-at-period-end", true)]
    [InlineData("erasure", true)]
    [InlineData("erasure-with-a-retention-field", false)]
    [InlineData("retention-with-an-erasure-field", false)]
    public async Task DestroyKeysBeforeAsync_LeftoverKeysOfAMarkedPeriod_AreRemovedOnlyUnderAValidMarker(string kind, bool removed)
    {
        var store = await NewStoreAsync(NewSchema());
        var marker = Marker(kind);
        await StoreAsync(store, marker, KeyDocument());
        var logger = new FakeLogger<MartenTemporalKeyProvider>();
        var session = store.LightweightSession();
        _sessions.Add(session);
        var sut = new MartenTemporalKeyProvider(session, TimeProvider.System, logger);

        var result = await sut.DestroyKeysBeforeAsync(
            Cutoff, TemporalKeyGranularity.Monthly, new ErasureReference("erasure-new", At, "dpo"));

        result.IsRight.ShouldBeTrue();
        ((int)result).ShouldBe(removed ? 1 : 0);
        (await StoredKeysAsync(store)).Count.ShouldBe(removed ? 0 : 1);
        var warnings = logger.Collector.GetSnapshot().Where(r => r.Level == LogLevel.Warning).ToList();
        warnings.Count.ShouldBe(removed ? 0 : 1, "a skipped period that keeps keys leaves a warning");
        warnings.ShouldAllBe(r => r.Message.Contains(Period) && !r.Message.Contains("temporal:"));
        await using var query = store.QuerySession();
        var stored = await query.LoadAsync<TemporalKeyDestroyedMarker>(TemporalPeriodHelper.FormatDestroyedMarkerId(Period));
        stored!.ErasureRequestId.ShouldBe(marker.ErasureRequestId, "an existing marker is never rewritten");
    }

    [Fact]
    public async Task DestroyKeysBeforeAsync_WhenTheSaveFails_LeavesNothingQueuedInTheInjectedSession()
    {
        var schema = NewSchema();
        var listener = new RunOnceBeforeSave();
        var store = await NewStoreAsync(schema, o => o.Listeners.Add(listener));
        var session = store.LightweightSession();
        _sessions.Add(session);
        var sut = NewProvider(session);
        (await sut.GetOrCreateKeyAsync(Period)).IsRight.ShouldBeTrue();
        listener.Action = _ => throw new InvalidOperationException("save refused");

        (await sut.DestroyKeysBeforeAsync(Cutoff, TemporalKeyGranularity.Monthly)).IsLeft.ShouldBeTrue();
        await session.SaveChangesAsync();

        (await StoredKeysAsync(store)).Count.ShouldBe(1);
        (await sut.GetKeyAsync(Period)).IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task DestroyKeysBeforeAsync_ForOneTenant_LeavesTheOtherTenantsKeys()
    {
        var store = await NewStoreAsync(NewSchema(), o => o.Policies.AllDocumentsAreMultiTenanted());
        var sessionA = store.LightweightSession("tenant-a");
        var sessionB = store.LightweightSession("tenant-b");
        _sessions.Add(sessionA);
        _sessions.Add(sessionB);
        var tenantA = NewProvider(sessionA);
        var tenantB = NewProvider(sessionB);
        (await tenantA.GetOrCreateKeyAsync(Period)).IsRight.ShouldBeTrue();
        var keyB = (TemporalKeyInfo)await tenantB.GetOrCreateKeyAsync(Period);

        var result = await tenantA.DestroyKeysBeforeAsync(Cutoff, TemporalKeyGranularity.Monthly);

        ((int)result).ShouldBe(1);
        (await tenantA.GetKeyAsync(Period)).IsLeft.ShouldBeTrue();
        ((TemporalKeyInfo)await tenantB.GetKeyAsync(Period)).KeyMaterial.ShouldBe(keyB.KeyMaterial);
        ((bool)await tenantB.IsKeyDestroyedAsync(Period)).ShouldBeFalse();
    }

    [Theory]
    [InlineData("2020-01", TemporalKeyGranularity.Yearly)]
    [InlineData("2020-Q1", TemporalKeyGranularity.Monthly)]
    [InlineData("2020", TemporalKeyGranularity.Quarterly)]
    public async Task DestroyKeysBeforeAsync_AfterAGranularityChange_SelectsThePeriodsOfTheOldFormat(
        string period, TemporalKeyGranularity configured)
    {
        var store = await NewStoreAsync(NewSchema());
        var sut = NewProvider(store);
        (await sut.GetOrCreateKeyAsync(period)).IsRight.ShouldBeTrue();

        var result = await sut.DestroyKeysBeforeAsync(Cutoff, configured);

        ((int)result).ShouldBe(1);
        ((bool)await sut.IsKeyDestroyedAsync(period)).ShouldBeTrue();
    }

    private static string NewSchema() => $"audit_keys_ok_{Guid.NewGuid():N}"[..40];

    private async Task<DocumentStore> NewStoreAsync(string schema, Action<StoreOptions>? configure = null)
    {
        var store = DocumentStore.For(options =>
        {
            options.Connection(_fixture.ConnectionString);
            options.DatabaseSchemaName = schema;
            options.Schema.For<TemporalKeyDocument>();
            options.Schema.For<TemporalKeyDestroyedMarker>();
            configure?.Invoke(options);
        });
        _stores.Add(store);
        await store.Storage.ApplyAllConfiguredChangesToDatabaseAsync();
        return store;
    }

    private MartenTemporalKeyProvider NewProvider(DocumentStore store)
    {
        var session = store.LightweightSession();
        _sessions.Add(session);
        return NewProvider(session);
    }

    private static MartenTemporalKeyProvider NewProvider(IDocumentSession session) =>
        new(session, TimeProvider.System, NullLogger<MartenTemporalKeyProvider>.Instance);

    private static async Task StoreAsync(DocumentStore store, TemporalKeyDestroyedMarker marker, TemporalKeyDocument key)
    {
        await using var session = store.LightweightSession();
        session.Store(marker);
        session.Store(key);
        await session.SaveChangesAsync();
    }

    private static async Task<IReadOnlyList<TemporalKeyDocument>> StoredKeysAsync(DocumentStore store)
    {
        await using var session = store.QuerySession();
        return await session.Query<TemporalKeyDocument>().ToListAsync();
    }

    private static TemporalKeyDocument KeyDocument() => new()
    {
        Id = TemporalPeriodHelper.FormatKeyId(Period, 1),
        Period = Period,
        KeyMaterial = RandomNumberGenerator.GetBytes(32),
        Version = 1,
        Status = TemporalKeyStatus.Active,
        CreatedAtUtc = At
    };

    private static TemporalKeyDestroyedMarker Marker(string kind)
    {
        var periodEnd = new DateTimeOffset(2020, 2, 1, 0, 0, 0, TimeSpan.Zero);
        var marker = ErasureMarker();
        if (kind == "erasure-with-a-retention-field")
        {
            marker.RetentionPolicyId = "audit-retention:P2555D";
            return marker;
        }

        var isRetentionOnly = kind.StartsWith("retention", StringComparison.Ordinal);
        if (kind == "none" || isRetentionOnly)
        {
            marker.ErasureRequestId = null;
            marker.ErasureRequestedAtUtc = null;
            marker.ErasureActor = null;
        }

        if (kind == "both" || isRetentionOnly)
        {
            marker.RetentionPolicyId = "audit-retention:P2555D";
            marker.RetentionCutoffUtc = kind switch
            {
                "retention-without-cutoff" => null,
                "retention-before-period-end" => periodEnd.AddSeconds(-1),
                _ => periodEnd
            };
            marker.RetentionExecutedAtUtc = At;
            marker.RetentionActor = "system";
        }

        if (kind == "retention-with-an-erasure-field")
        {
            marker.ErasureActor = "dpo";
        }

        return marker;
    }

    private static TemporalKeyDestroyedMarker ErasureMarker() => new()
    {
        Id = TemporalPeriodHelper.FormatDestroyedMarkerId(Period),
        Period = Period,
        DestroyedAtUtc = At,
        ErasureRequestId = "erasure-1",
        ErasureRequestedAtUtc = At,
        ErasureActor = "dpo"
    };

    /// <summary>Runs <see cref="Action"/> the first time a session of the listened store saves.</summary>
    private sealed class RunOnceBeforeSave : DocumentSessionListenerBase
    {
        public Func<CancellationToken, Task>? Action { get; set; }

        public Action? AfterFirstCommit { get; set; }

        public override Task AfterCommitAsync(IDocumentSession session, IChangeSet commit, CancellationToken token)
        {
            var action = AfterFirstCommit;
            AfterFirstCommit = null;
            action?.Invoke();
            return Task.CompletedTask;
        }

        public override async Task BeforeSaveChangesAsync(IDocumentSession session, CancellationToken token)
        {
            var action = Action;
            Action = null;
            if (action is not null)
            {
                await action(token);
            }
        }
    }
}
