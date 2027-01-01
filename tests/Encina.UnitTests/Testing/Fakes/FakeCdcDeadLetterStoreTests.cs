using Encina.Cdc.DeadLetter;
using Encina.Testing.Fakes.Stores;

namespace Encina.UnitTests.Testing.Fakes;

/// <summary>
/// Resolution and verification helpers of <see cref="FakeCdcDeadLetterStore"/>.
/// </summary>
public sealed class FakeCdcDeadLetterStoreTests
{
    [Theory]
    [InlineData(CdcDeadLetterResolution.Replay, CdcDeadLetterStatus.Replayed)]
    [InlineData(CdcDeadLetterResolution.Discard, CdcDeadLetterStatus.Discarded)]
    public async Task ResolveAsync_PendingEntry_ChangesItsStatus(
        CdcDeadLetterResolution resolution, CdcDeadLetterStatus expected)
    {
        var store = new FakeCdcDeadLetterStore();
        var entry = Entry("orders");
        await store.AddAsync(entry);

        (await store.ResolveAsync(entry.Id, resolution)).IsRight.ShouldBeTrue();

        store.GetResolvedEntries().ShouldHaveSingleItem().ShouldBe((entry.Id, resolution));
        store.GetEntriesByConnector("orders").ShouldHaveSingleItem().Status.ShouldBe(expected);
        (await store.GetPendingAsync(10)).Match(Right: e => e.Count, Left: _ => -1).ShouldBe(0);
    }

    [Fact]
    public async Task ResolveAsync_UnknownOrResolvedEntry_ReturnsLeft()
    {
        var store = new FakeCdcDeadLetterStore();
        var entry = Entry("orders");
        await store.AddAsync(entry);
        await store.ResolveAsync(entry.Id, CdcDeadLetterResolution.Replay);

        (await store.ResolveAsync(Guid.NewGuid(), CdcDeadLetterResolution.Replay)).IsLeft.ShouldBeTrue();
        (await store.ResolveAsync(entry.Id, CdcDeadLetterResolution.Discard)).IsLeft.ShouldBeTrue();
        store.GetResolvedEntries().Count.ShouldBe(1);
    }

    [Fact]
    public async Task ResolveAsync_UndefinedResolution_Throws()
    {
        var store = new FakeCdcDeadLetterStore();
        var entry = Entry("orders");
        await store.AddAsync(entry);

        await Should.ThrowAsync<ArgumentOutOfRangeException>(
            () => store.ResolveAsync(entry.Id, (CdcDeadLetterResolution)99));
    }

    [Fact]
    public async Task Clear_RemovesEntriesAndResolutions()
    {
        var store = new FakeCdcDeadLetterStore();
        var entry = Entry("orders");
        await store.AddAsync(entry);
        await store.ResolveAsync(entry.Id, CdcDeadLetterResolution.Replay);
        store.WasEventDeadLettered(entry.Id).ShouldBeTrue();

        store.Clear();

        store.WasEventDeadLettered(entry.Id).ShouldBeFalse();
        store.GetEntries().ShouldBeEmpty();
        store.GetResolvedEntries().ShouldBeEmpty();
    }

    private static CdcDeadLetterEntry Entry(string connectorId) => new(
        Guid.NewGuid(), null!, "error", "trace", 3,
        new DateTime(2026, 3, 1, 12, 0, 0, DateTimeKind.Utc), connectorId, CdcDeadLetterStatus.Pending);
}
