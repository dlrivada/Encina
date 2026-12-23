using Encina.Sharding.TimeBased;
using Microsoft.Extensions.Time.Testing;

namespace Encina.UnitTests.Sharding.TimeBased;

/// <summary>
/// Unit tests for <see cref="InMemoryTierStore"/>: the stored and returned state of every member.
/// </summary>
public sealed class InMemoryTierStoreTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 15, 10, 30, 0, TimeSpan.Zero);

    private static ShardTierInfo CreateInfo(
        string shardId,
        ShardTier tier = ShardTier.Hot,
        DateOnly? start = null,
        DateOnly? end = null,
        bool isReadOnly = false)
    {
        var periodStart = start ?? new DateOnly(2026, 1, 1);
        return new ShardTierInfo(
            shardId,
            tier,
            periodStart,
            end ?? periodStart.AddMonths(1),
            isReadOnly,
            $"Server=test;Database={shardId}",
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
    }

    private static (InMemoryTierStore Store, FakeTimeProvider Clock) CreateStore()
    {
        var clock = new FakeTimeProvider(Now);
        return (new InMemoryTierStore(clock), clock);
    }

    // ───────────────────────── AddShardAsync / GetTierInfoAsync ─────────────────────────

    [Fact]
    public async Task AddShardAsync_ThenGetTierInfoAsync_ReturnsTheStoredInstance()
    {
        var (store, _) = CreateStore();
        var info = CreateInfo("orders-2026-01");

        await store.AddShardAsync(info);
        var found = await store.GetTierInfoAsync("orders-2026-01");

        found.ShouldBeSameAs(info);
    }

    [Fact]
    public async Task GetTierInfoAsync_UnknownShard_ReturnsNull()
    {
        var (store, _) = CreateStore();
        await store.AddShardAsync(CreateInfo("orders-2026-01"));

        var found = await store.GetTierInfoAsync("unknown");

        found.ShouldBeNull();
    }

    [Fact]
    public async Task GetTierInfoAsync_ShardIdIsCaseInsensitive()
    {
        var (store, _) = CreateStore();
        var info = CreateInfo("Orders-2026-01");
        await store.AddShardAsync(info);

        var found = await store.GetTierInfoAsync("ORDERS-2026-01");

        found.ShouldBeSameAs(info);
    }

    [Fact]
    public async Task AddShardAsync_DuplicateShardId_ThrowsAndKeepsTheFirst()
    {
        var (store, _) = CreateStore();
        var first = CreateInfo("orders-2026-01");
        await store.AddShardAsync(first);

        var ex = await Should.ThrowAsync<ArgumentException>(
            () => store.AddShardAsync(CreateInfo("ORDERS-2026-01", ShardTier.Cold)));

        ex.ParamName.ShouldBe("tierInfo");
        ex.Message.ShouldContain("ORDERS-2026-01");
        ex.Message.ShouldContain("already exists in the tier store");
        (await store.GetTierInfoAsync("orders-2026-01")).ShouldBeSameAs(first);
    }

    [Fact]
    public async Task AddShardAsync_Valid_ReturnsCompletedTask()
    {
        var (store, _) = CreateStore();

        var task = store.AddShardAsync(CreateInfo("orders-2026-01"));

        task.IsCompletedSuccessfully.ShouldBeTrue();
        await task;
    }

    // ───────────────────────── GetAllTierInfoAsync ─────────────────────────

    [Fact]
    public async Task GetAllTierInfoAsync_EmptyStore_ReturnsEmptyList()
    {
        var (store, _) = CreateStore();

        var all = await store.GetAllTierInfoAsync();

        all.ShouldBeEmpty();
    }

    [Fact]
    public async Task GetAllTierInfoAsync_ReturnsEveryAddedShard()
    {
        var (store, _) = CreateStore();
        var a = CreateInfo("a");
        var b = CreateInfo("b", ShardTier.Warm);
        await store.AddShardAsync(a);
        await store.AddShardAsync(b);

        var all = await store.GetAllTierInfoAsync();

        all.Count.ShouldBe(2);
        all.ShouldContain(a);
        all.ShouldContain(b);
    }

    [Fact]
    public async Task GetAllTierInfoAsync_ReturnsASnapshot_NotALiveView()
    {
        var (store, _) = CreateStore();
        await store.AddShardAsync(CreateInfo("a"));

        var snapshot = await store.GetAllTierInfoAsync();
        await store.AddShardAsync(CreateInfo("b"));

        snapshot.Count.ShouldBe(1);
        (await store.GetAllTierInfoAsync()).Count.ShouldBe(2);
    }

    // ───────────────────────── UpdateTierAsync ─────────────────────────

    [Fact]
    public async Task UpdateTierAsync_UnknownShard_ReturnsFalseAndStoresNothing()
    {
        var (store, _) = CreateStore();

        var updated = await store.UpdateTierAsync("missing", ShardTier.Warm);

        updated.ShouldBeFalse();
        (await store.GetAllTierInfoAsync()).ShouldBeEmpty();
    }

    [Theory]
    [InlineData(ShardTier.Warm)]
    [InlineData(ShardTier.Cold)]
    [InlineData(ShardTier.Archived)]
    public async Task UpdateTierAsync_NonHotTier_SetsTierReadOnlyAndTransitionTimestamp(ShardTier newTier)
    {
        var (store, _) = CreateStore();
        var original = CreateInfo("orders-2026-01");
        await store.AddShardAsync(original);

        var updated = await store.UpdateTierAsync("orders-2026-01", newTier);

        updated.ShouldBeTrue();
        var stored = (await store.GetTierInfoAsync("orders-2026-01"))!;
        stored.CurrentTier.ShouldBe(newTier);
        stored.IsReadOnly.ShouldBeTrue();
        stored.LastTransitionAtUtc.ShouldBe(Now.UtcDateTime);
        stored.ShardId.ShouldBe(original.ShardId);
        stored.ConnectionString.ShouldBe(original.ConnectionString);
        stored.PeriodStart.ShouldBe(original.PeriodStart);
        stored.PeriodEnd.ShouldBe(original.PeriodEnd);
        stored.CreatedAtUtc.ShouldBe(original.CreatedAtUtc);
    }

    [Fact]
    public async Task UpdateTierAsync_BackToHot_ClearsReadOnly()
    {
        var (store, _) = CreateStore();
        await store.AddShardAsync(CreateInfo("orders-2026-01", ShardTier.Cold, isReadOnly: true));

        var updated = await store.UpdateTierAsync("orders-2026-01", ShardTier.Hot);

        updated.ShouldBeTrue();
        var stored = (await store.GetTierInfoAsync("orders-2026-01"))!;
        stored.CurrentTier.ShouldBe(ShardTier.Hot);
        stored.IsReadOnly.ShouldBeFalse();
    }

    [Fact]
    public async Task UpdateTierAsync_UsesTheClockAtCallTime()
    {
        var (store, clock) = CreateStore();
        await store.AddShardAsync(CreateInfo("orders-2026-01"));
        await store.UpdateTierAsync("orders-2026-01", ShardTier.Warm);
        clock.Advance(TimeSpan.FromHours(5));

        await store.UpdateTierAsync("orders-2026-01", ShardTier.Cold);

        var stored = (await store.GetTierInfoAsync("orders-2026-01"))!;
        stored.LastTransitionAtUtc.ShouldBe(Now.UtcDateTime.AddHours(5));
        stored.CurrentTier.ShouldBe(ShardTier.Cold);
    }

    [Fact]
    public async Task UpdateTierAsync_DoesNotTouchOtherShards()
    {
        var (store, _) = CreateStore();
        var other = CreateInfo("other");
        await store.AddShardAsync(CreateInfo("orders-2026-01"));
        await store.AddShardAsync(other);

        await store.UpdateTierAsync("orders-2026-01", ShardTier.Archived);

        (await store.GetTierInfoAsync("other")).ShouldBeSameAs(other);
    }

    [Fact]
    public async Task UpdateTierAsync_ShardIdIsCaseInsensitive()
    {
        var (store, _) = CreateStore();
        await store.AddShardAsync(CreateInfo("Orders-2026-01"));

        var updated = await store.UpdateTierAsync("orders-2026-01", ShardTier.Warm);

        updated.ShouldBeTrue();
        (await store.GetTierInfoAsync("Orders-2026-01"))!.CurrentTier.ShouldBe(ShardTier.Warm);
    }

    // ───────────────────────── GetShardsDueForTransitionAsync ─────────────────────────

    [Fact]
    public async Task GetShardsDueForTransitionAsync_ReturnsOnlyMatchingTierEndedBeforeCutoff()
    {
        var (store, _) = CreateStore();
        // now = 2026-03-15; threshold 30 days -> cutoff 2026-02-13.
        var due = CreateInfo("due", ShardTier.Hot, new DateOnly(2026, 1, 1), new DateOnly(2026, 2, 1));
        var notYetOld = CreateInfo("young", ShardTier.Hot, new DateOnly(2026, 2, 1), new DateOnly(2026, 3, 1));
        var otherTier = CreateInfo("warm", ShardTier.Warm, new DateOnly(2025, 1, 1), new DateOnly(2025, 2, 1));
        await store.AddShardAsync(due);
        await store.AddShardAsync(notYetOld);
        await store.AddShardAsync(otherTier);

        var result = await store.GetShardsDueForTransitionAsync(ShardTier.Hot, TimeSpan.FromDays(30));

        result.Count.ShouldBe(1);
        result[0].ShouldBeSameAs(due);
    }

    [Fact]
    public async Task GetShardsDueForTransitionAsync_PeriodEndEqualToCutoff_IsDue()
    {
        var (store, _) = CreateStore();
        // cutoff = 2026-03-15 minus 30 days = 2026-02-13; PeriodEnd == cutoff is included.
        var boundary = CreateInfo("boundary", ShardTier.Hot, new DateOnly(2026, 1, 13), new DateOnly(2026, 2, 13));
        var dayAfter = CreateInfo("after", ShardTier.Hot, new DateOnly(2026, 1, 14), new DateOnly(2026, 2, 14));
        await store.AddShardAsync(boundary);
        await store.AddShardAsync(dayAfter);

        var result = await store.GetShardsDueForTransitionAsync(ShardTier.Hot, TimeSpan.FromDays(30));

        result.Select(s => s.ShardId).ShouldBe(["boundary"]);
    }

    [Fact]
    public async Task GetShardsDueForTransitionAsync_OrdersByPeriodStartAscending()
    {
        var (store, _) = CreateStore();
        await store.AddShardAsync(CreateInfo("c", ShardTier.Hot, new DateOnly(2025, 3, 1), new DateOnly(2025, 4, 1)));
        await store.AddShardAsync(CreateInfo("a", ShardTier.Hot, new DateOnly(2025, 1, 1), new DateOnly(2025, 2, 1)));
        await store.AddShardAsync(CreateInfo("b", ShardTier.Hot, new DateOnly(2025, 2, 1), new DateOnly(2025, 3, 1)));

        var result = await store.GetShardsDueForTransitionAsync(ShardTier.Hot, TimeSpan.Zero);

        result.Select(s => s.ShardId).ShouldBe(["a", "b", "c"]);
    }

    [Fact]
    public async Task GetShardsDueForTransitionAsync_NothingDue_ReturnsEmpty()
    {
        var (store, _) = CreateStore();
        await store.AddShardAsync(CreateInfo("future", ShardTier.Hot, new DateOnly(2026, 3, 1), new DateOnly(2026, 4, 1)));

        var result = await store.GetShardsDueForTransitionAsync(ShardTier.Hot, TimeSpan.Zero);

        result.ShouldBeEmpty();
    }

    [Fact]
    public async Task GetShardsDueForTransitionAsync_UsesTheClock()
    {
        var (store, clock) = CreateStore();
        await store.AddShardAsync(CreateInfo("s", ShardTier.Hot, new DateOnly(2026, 3, 1), new DateOnly(2026, 4, 1)));
        (await store.GetShardsDueForTransitionAsync(ShardTier.Hot, TimeSpan.Zero)).ShouldBeEmpty();

        clock.Advance(TimeSpan.FromDays(20));

        (await store.GetShardsDueForTransitionAsync(ShardTier.Hot, TimeSpan.Zero)).Count.ShouldBe(1);
    }

    // ───────────────────────── Argument checks ─────────────────────────

    [Fact]
    public async Task GetTierInfoAsync_NullShardId_Throws()
    {
        var (store, _) = CreateStore();

        (await Should.ThrowAsync<ArgumentNullException>(() => store.GetTierInfoAsync(null!))).ParamName.ShouldBe("shardId");
    }

    [Fact]
    public async Task UpdateTierAsync_NullShardId_Throws()
    {
        var (store, _) = CreateStore();

        (await Should.ThrowAsync<ArgumentNullException>(() => store.UpdateTierAsync(null!, ShardTier.Warm))).ParamName.ShouldBe("shardId");
    }

    [Fact]
    public async Task AddShardAsync_NullTierInfo_Throws()
    {
        var (store, _) = CreateStore();

        (await Should.ThrowAsync<ArgumentNullException>(() => store.AddShardAsync(null!))).ParamName.ShouldBe("tierInfo");
    }

    // ───────────────────────── Constructor ─────────────────────────

    [Fact]
    public async Task Constructor_NoTimeProvider_UsesTheSystemClock()
    {
        var store = new InMemoryTierStore();
        await store.AddShardAsync(CreateInfo("orders-2026-01"));
        var before = DateTime.UtcNow;

        await store.UpdateTierAsync("orders-2026-01", ShardTier.Warm);

        var stamp = (await store.GetTierInfoAsync("orders-2026-01"))!.LastTransitionAtUtc!.Value;
        stamp.ShouldBeGreaterThanOrEqualTo(before.AddSeconds(-1));
        stamp.ShouldBeLessThanOrEqualTo(DateTime.UtcNow.AddSeconds(1));
    }
}
