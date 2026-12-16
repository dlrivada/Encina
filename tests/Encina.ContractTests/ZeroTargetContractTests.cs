using Encina.Messaging.Outbox;
using Encina.Security.Audit;
using Encina.Testing.Fakes.Models;
using Encina.Testing.Fakes.Stores;

using LanguageExt;

using Microsoft.Extensions.Time.Testing;

using NSubstitute;

namespace Encina.ContractTests;

/// <summary>
/// Contract tests that run the real <see cref="ReadAuditContext"/> through <see cref="IReadAuditContext"/> (#4609).
/// </summary>
public sealed class ReadAuditContextContractTests
{
    /// <summary>Creates the context behind its interface: the tests assert the interface contract.</summary>
    public static IReadAuditContext NewContext() => new ReadAuditContext();

    [Fact]
    public void NewContext_HasNoPurposeAndNoMetadata()
    {
        var sut = NewContext();

        sut.Purpose.ShouldBeNull();
        sut.Metadata.ShouldBeEmpty();
    }

    [Fact]
    public void WithPurpose_SetsThePurposeAndReturnsTheSameContextForChaining()
    {
        var sut = NewContext();

        var returned = sut.WithPurpose("clinical-review");

        returned.ShouldBeSameAs(sut);
        sut.Purpose.ShouldBe("clinical-review");
    }

    [Fact]
    public void WithPurpose_CalledTwice_KeepsTheLastPurpose()
    {
        var sut = NewContext();

        sut.WithPurpose("first").WithPurpose("second");

        sut.Purpose.ShouldBe("second");
    }

    [Fact]
    public void WithMetadata_StoresEntriesAndReturnsTheSameContextForChaining()
    {
        var sut = NewContext();

        var returned = sut.WithMetadata("ticket", "T-1").WithMetadata("case", "C-9");

        returned.ShouldBeSameAs(sut);
        sut.Metadata.Count.ShouldBe(2);
        sut.Metadata["ticket"].ShouldBe("T-1");
        sut.Metadata["case"].ShouldBe("C-9");
    }

    [Fact]
    public void WithMetadata_SameKeyTwice_OverwritesTheValue()
    {
        var sut = NewContext();

        sut.WithMetadata("ticket", "T-1").WithMetadata("ticket", "T-2");

        sut.Metadata.Count.ShouldBe(1);
        sut.Metadata["ticket"].ShouldBe("T-2");
    }

    [Fact]
    public void WithMetadata_KeysAreCaseSensitive()
    {
        var sut = NewContext();

        sut.WithMetadata("Ticket", "A").WithMetadata("ticket", "B");

        sut.Metadata.Count.ShouldBe(2);
    }

    [Fact]
    public void TwoContexts_DoNotShareState()
    {
        var first = NewContext();
        var second = NewContext();

        first.WithPurpose("one").WithMetadata("k", "v");

        second.Purpose.ShouldBeNull();
        second.Metadata.ShouldBeEmpty();
    }
}

/// <summary>
/// Contract tests that run the real <see cref="FakeOutboxStore"/> through <see cref="IOutboxStore"/>: the fake must
/// honour the same outbox contract as the database stores (#4609).
/// </summary>
public sealed class FakeOutboxStoreContractTests
{
    private static readonly DateTimeOffset Start = new(2026, 11, 30, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _time = new(Start);

    /// <summary>Creates the store behind its interface: the tests assert the interface contract.</summary>
    public IOutboxStore NewStore() => new FakeOutboxStore(_time);

    private static FakeOutboxMessage Message(string type, DateTime createdAtUtc) => new()
    {
        NotificationType = type,
        Content = "{}",
        CreatedAtUtc = createdAtUtc
    };

    [Fact]
    public async Task AddAsync_ThenGetPending_ReturnsTheMessageOldestFirstUpToTheBatchSize()
    {
        var sut = NewStore();
        var newer = Message("Newer", Start.UtcDateTime.AddMinutes(-1));
        var older = Message("Older", Start.UtcDateTime.AddMinutes(-5));
        (await sut.AddAsync(newer)).IsRight.ShouldBeTrue();
        (await sut.AddAsync(older)).IsRight.ShouldBeTrue();

        var all = (await sut.GetPendingMessagesAsync(10, 3)).RightToSeq().Single().ToList();
        var batch = (await sut.GetPendingMessagesAsync(1, 3)).RightToSeq().Single().ToList();

        all.Select(m => m.NotificationType).ShouldBe(["Older", "Newer"]);
        batch.Select(m => m.NotificationType).ShouldBe(["Older"]);
    }

    [Fact]
    public async Task MarkAsProcessedAsync_RemovesTheMessageFromPending()
    {
        var sut = NewStore();
        var message = Message("Done", Start.UtcDateTime);
        await sut.AddAsync(message);

        (await sut.MarkAsProcessedAsync(message.Id)).IsRight.ShouldBeTrue();

        (await sut.GetPendingMessagesAsync(10, 3)).RightToSeq().Single().ShouldBeEmpty();
        message.ProcessedAtUtc.ShouldBe(Start.UtcDateTime);
        message.ErrorMessage.ShouldBeNull();
    }

    [Fact]
    public async Task MarkAsProcessedAsync_UnknownMessage_IsASuccessfulNoOp()
    {
        var sut = NewStore();

        var result = await sut.MarkAsProcessedAsync(Guid.NewGuid());

        result.IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task MarkAsFailedAsync_CountsTheRetryAndHidesTheMessageUntilItsRetryTime()
    {
        var sut = NewStore();
        var message = Message("Retry", Start.UtcDateTime);
        await sut.AddAsync(message);
        var retryAt = Start.UtcDateTime.AddMinutes(10);

        (await sut.MarkAsFailedAsync(message.Id, "boom", retryAt)).IsRight.ShouldBeTrue();

        message.RetryCount.ShouldBe(1);
        message.NextRetryAtUtc.ShouldBe(retryAt);
        (await sut.GetPendingMessagesAsync(10, 3)).RightToSeq().Single().ShouldBeEmpty();

        _time.Advance(TimeSpan.FromMinutes(10));

        (await sut.GetPendingMessagesAsync(10, 3)).RightToSeq().Single().Single().Id.ShouldBe(message.Id);
    }

    [Fact]
    public async Task GetPendingMessagesAsync_MessageThatReachedMaxRetries_IsNoLongerReturned()
    {
        var sut = NewStore();
        var message = Message("Exhausted", Start.UtcDateTime);
        await sut.AddAsync(message);
        await sut.MarkAsFailedAsync(message.Id, "boom", null);
        await sut.MarkAsFailedAsync(message.Id, "boom", null);

        (await sut.GetPendingMessagesAsync(10, 2)).RightToSeq().Single().ShouldBeEmpty();
        (await sut.GetPendingMessagesAsync(10, 3)).RightToSeq().Single().Count().ShouldBe(1);
    }

    [Fact]
    public async Task Counts_SeparatePendingFromExhausted()
    {
        var sut = NewStore();
        var pending = Message("Pending", Start.UtcDateTime);
        var failing = Message("Failing", Start.UtcDateTime);
        var processed = Message("Processed", Start.UtcDateTime);
        await sut.AddAsync(pending);
        await sut.AddAsync(failing);
        await sut.AddAsync(processed);
        await sut.MarkAsProcessedAsync(processed.Id);
        await sut.MarkAsExhaustedAsync(failing.Id, "gave up", 3);

        (await sut.GetPendingCountAsync(3)).RightToSeq().Single().ShouldBe(1);
        (await sut.GetExhaustedCountAsync(3)).RightToSeq().Single().ShouldBe(1);
        failing.RetryCount.ShouldBe(3);
        failing.NextRetryAtUtc.ShouldBeNull();
    }

    [Fact]
    public async Task RequeueExhaustedAsync_ResetsOnlyTheRequestedExhaustedMessages()
    {
        var sut = NewStore();
        var first = Message("A", Start.UtcDateTime);
        var second = Message("B", Start.UtcDateTime);
        await sut.AddAsync(first);
        await sut.AddAsync(second);
        await sut.MarkAsExhaustedAsync(first.Id, "x", 3);
        await sut.MarkAsExhaustedAsync(second.Id, "x", 3);

        var requeued = (await sut.RequeueExhaustedAsync(3, [first.Id])).RightToSeq().Single();

        requeued.ShouldBe(1);
        first.RetryCount.ShouldBe(0);
        first.ErrorMessage.ShouldBeNull();
        second.RetryCount.ShouldBe(3);
        (await sut.RequeueExhaustedAsync(3, null)).RightToSeq().Single().ShouldBe(1);
    }

    [Fact]
    public async Task SaveChangesAsync_Succeeds()
    {
        var sut = new FakeOutboxStore(_time);

        (await ((IOutboxStore)sut).SaveChangesAsync()).IsRight.ShouldBeTrue();

        sut.SaveChangesCallCount.ShouldBe(1);
    }

    [Fact]
    public async Task AddAsync_ForeignOutboxMessage_IsCopiedIntoTheStore()
    {
        var sut = new FakeOutboxStore(_time);
        var foreign = Substitute.For<IOutboxMessage>();
        var id = Guid.NewGuid();
        foreign.Id.Returns(id);
        foreign.NotificationType.Returns("Foreign");
        foreign.Content.Returns("{}");
        foreign.CreatedAtUtc.Returns(Start.UtcDateTime);

        (await ((IOutboxStore)sut).AddAsync(foreign)).IsRight.ShouldBeTrue();

        sut.GetMessage(id).ShouldNotBeNull().NotificationType.ShouldBe("Foreign");
        sut.WasMessageAdded("Foreign").ShouldBeTrue();
    }

    [Fact]
    public async Task Clear_ForgetsMessagesAndTracking()
    {
        var sut = new FakeOutboxStore(_time);
        await ((IOutboxStore)sut).AddAsync(Message("X", Start.UtcDateTime));

        sut.Clear();

        sut.GetMessages().ShouldBeEmpty();
        sut.GetAddedMessages().ShouldBeEmpty();
    }
}
