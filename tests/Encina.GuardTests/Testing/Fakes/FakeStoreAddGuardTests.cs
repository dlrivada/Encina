using Encina.Testing.Fakes.Stores;

namespace Encina.GuardTests.Testing.Fakes;

/// <summary>
/// The fake stores reject a null item instead of normalizing the instants of nothing.
/// </summary>
public sealed class FakeStoreAddGuardTests
{
    [Fact]
    public async Task OutboxAddAsync_NullMessage_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(() => new FakeOutboxStore().AddAsync(null!)))
            .ParamName.ShouldBe("message");

    [Fact]
    public async Task InboxAddAsync_NullMessage_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(() => new FakeInboxStore().AddAsync(null!)))
            .ParamName.ShouldBe("message");

    [Fact]
    public async Task SagaAddAsync_NullState_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(() => new FakeSagaStore().AddAsync(null!)))
            .ParamName.ShouldBe("sagaState");

    [Fact]
    public async Task SagaUpdateAsync_NullState_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(() => new FakeSagaStore().UpdateAsync(null!)))
            .ParamName.ShouldBe("sagaState");

    [Fact]
    public async Task ScheduledAddAsync_NullMessage_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(() => new FakeScheduledMessageStore().AddAsync(null!)))
            .ParamName.ShouldBe("message");

    [Fact]
    public async Task CdcDeadLetterAddAsync_NullEntry_Throws()
        => (await Should.ThrowAsync<ArgumentNullException>(() => new FakeCdcDeadLetterStore().AddAsync(null!)))
            .ParamName.ShouldBe("entry");
}
