using Encina.Messaging.DeadLetter;
using Encina.Testing.Fakes.Models;
using Encina.Testing.Fakes.Stores;
using Microsoft.Extensions.Time.Testing;

namespace Encina.UnitTests.Testing.Fakes;

/// <summary>
/// Unit tests for what <see cref="FakeDeadLetterStore"/> adds on top of <see cref="IDeadLetterStore"/>: the
/// default-timestamp stamping and the inspection, reset and tracking helpers (the interface itself is held by
/// the contract tests).
/// </summary>
public sealed class FakeDeadLetterStoreTests
{
    private static readonly DateTime Start = new(2026, 3, 10, 12, 0, 0, DateTimeKind.Utc);

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(Start));
    private readonly FakeDeadLetterStore _sut;

    public FakeDeadLetterStoreTests() => _sut = new FakeDeadLetterStore(_time);

    private static FakeDeadLetterMessage Message(string source = "Outbox", string sourceId = "a") => new()
    {
        RequestType = "OrderCommand",
        RequestContent = "{}",
        ErrorCode = "order.failed",
        SourcePattern = source,
        SourceMessageId = sourceId
    };

    // ---------------------------------------------------------------- stamping

    [Fact]
    public async Task AddAsync_DefaultTimestamps_AreStampedFromTheTimeProvider()
    {
        var message = Message();

        (await _sut.AddAsync(message)).IsRight.ShouldBeTrue();

        var stored = _sut.GetMessage(message.Id).ShouldNotBeNull();
        stored.DeadLetteredAtUtc.ShouldBe(Start);
        stored.FirstFailedAtUtc.ShouldBe(Start);
    }

    [Fact]
    public async Task AddAsync_OnlyDeadLetteredAtGiven_FirstFailedAtFollowsIt()
    {
        var deadLettered = Start.AddHours(-2);
        var message = Message();
        message.DeadLetteredAtUtc = deadLettered;

        await _sut.AddAsync(message);

        var stored = _sut.GetMessage(message.Id).ShouldNotBeNull();
        stored.DeadLetteredAtUtc.ShouldBe(deadLettered);
        stored.FirstFailedAtUtc.ShouldBe(deadLettered);
    }

    [Fact]
    public async Task AddAsync_OwnTimestamps_AreKept()
    {
        var firstFailed = Start.AddHours(-3);
        var deadLettered = Start.AddHours(-1);
        var message = Message();
        message.FirstFailedAtUtc = firstFailed;
        message.DeadLetteredAtUtc = deadLettered;

        await _sut.AddAsync(message);

        var stored = _sut.GetMessage(message.Id).ShouldNotBeNull();
        stored.FirstFailedAtUtc.ShouldBe(firstFailed);
        stored.DeadLetteredAtUtc.ShouldBe(deadLettered);
    }

    // ---------------------------------------------------------------- inspection helpers

    [Fact]
    public async Task GetMessages_ReturnsASnapshotOfTheStoredMessages()
    {
        var first = Message(sourceId: "a");
        var second = Message(sourceId: "b");
        await _sut.AddAsync(first);
        var snapshot = _sut.GetMessages();
        await _sut.AddAsync(second);

        snapshot.Select(m => m.Id).ShouldBe(new[] { first.Id });
        _sut.GetMessages().Select(m => m.Id).ShouldBe(new[] { first.Id, second.Id }, ignoreOrder: true);
    }

    [Fact]
    public async Task GetAddedMessages_ListsEveryAcceptedAddAndNotTheDuplicates()
    {
        var first = Message(sourceId: "a");
        var duplicate = Message(sourceId: "a");
        await _sut.AddAsync(first);
        await _sut.AddAsync(duplicate);

        var added = _sut.GetAddedMessages();

        added.Count.ShouldBe(1);
        added[0].Id.ShouldBe(first.Id);
    }

    [Fact]
    public async Task GetAddedMessages_KeepsTheMessageAsAddedAfterItIsReplayed()
    {
        var message = Message();
        await _sut.AddAsync(message);
        await _sut.MarkAsReplayedAsync(message.Id, "success");

        _sut.GetAddedMessages().Single().IsReplayed.ShouldBeFalse();
        _sut.GetMessage(message.Id)!.IsReplayed.ShouldBeTrue();
    }

    [Fact]
    public async Task GetReplayedMessageIds_ListsOnlyTheMessagesMarkedReplayed()
    {
        var replayed = Message(sourceId: "a");
        var pending = Message(sourceId: "b");
        await _sut.AddAsync(replayed);
        await _sut.AddAsync(pending);

        await _sut.MarkAsReplayedAsync(replayed.Id, "success");
        await _sut.MarkAsReplayedAsync(replayed.Id, "again");
        await _sut.MarkAsReplayedAsync(Guid.NewGuid(), "unknown");

        _sut.GetReplayedMessageIds().ShouldBe(new[] { replayed.Id });
    }

    [Fact]
    public async Task GetDeletedMessageIds_ListsOnlyTheMessagesActuallyRemoved()
    {
        var deleted = Message(sourceId: "a");
        var kept = Message(sourceId: "b");
        await _sut.AddAsync(deleted);
        await _sut.AddAsync(kept);

        await _sut.DeleteAsync(deleted.Id);
        await _sut.DeleteAsync(deleted.Id);
        await _sut.DeleteAsync(Guid.NewGuid());

        _sut.GetDeletedMessageIds().ShouldBe(new[] { deleted.Id });
    }

    [Fact]
    public async Task GetDeletedMessageIds_IncludesTheMessagesRemovedByDeleteManyAndDeleteExpired()
    {
        var byFilter = Message(source: "Inbox", sourceId: "a");
        var expired = Message(sourceId: "b");
        expired.ExpiresAtUtc = Start.AddMinutes(-1);
        await _sut.AddAsync(byFilter);
        await _sut.AddAsync(expired);

        await _sut.DeleteManyAsync(new DeadLetterFilter { SourcePattern = "Inbox" });
        await _sut.DeleteExpiredAsync();

        _sut.GetDeletedMessageIds().ShouldBe(new[] { byFilter.Id, expired.Id }, ignoreOrder: true);
    }

    [Fact]
    public async Task SaveChangesAsync_CountsEveryCall()
    {
        _sut.SaveChangesCallCount.ShouldBe(0);

        await _sut.SaveChangesAsync();
        await _sut.SaveChangesAsync();

        _sut.SaveChangesCallCount.ShouldBe(2);
    }

    [Fact]
    public async Task GetMessage_ReturnsTheStoredMessageOrNull()
    {
        var message = Message();
        await _sut.AddAsync(message);

        _sut.GetMessage(message.Id).ShouldBeSameAs(message);
        _sut.GetMessage(Guid.NewGuid()).ShouldBeNull();
    }

    [Fact]
    public async Task WasMessageDeadLettered_IsTrueForASourceThatWasAdded_EvenAfterItIsDeleted()
    {
        var message = Message(source: "Outbox");
        await _sut.AddAsync(message);
        await _sut.DeleteAsync(message.Id);

        _sut.WasMessageDeadLettered("Outbox").ShouldBeTrue();
        _sut.WasMessageDeadLettered("Inbox").ShouldBeFalse();
    }

    [Fact]
    public async Task GetMessagesBySource_ReturnsOnlyTheStoredMessagesOfThatSource()
    {
        var outbox = Message(source: "Outbox", sourceId: "a");
        var inbox = Message(source: "Inbox", sourceId: "a");
        var removed = Message(source: "Outbox", sourceId: "b");
        await _sut.AddAsync(outbox);
        await _sut.AddAsync(inbox);
        await _sut.AddAsync(removed);
        await _sut.DeleteAsync(removed.Id);

        _sut.GetMessagesBySource("Outbox").Select(m => m.Id).ShouldBe(new[] { outbox.Id });
        _sut.GetMessagesBySource("Inbox").Select(m => m.Id).ShouldBe(new[] { inbox.Id });
        _sut.GetMessagesBySource("Saga").ShouldBeEmpty();
    }

    [Fact]
    public async Task Clear_EmptiesTheStoreAndResetsEveryTrackingList()
    {
        var message = Message();
        await _sut.AddAsync(message);
        await _sut.MarkAsReplayedAsync(message.Id, "success");
        await _sut.DeleteAsync(message.Id);
        await _sut.SaveChangesAsync();
        await _sut.AddAsync(Message(sourceId: "b"));

        _sut.Clear();

        _sut.GetMessages().ShouldBeEmpty();
        _sut.GetAddedMessages().ShouldBeEmpty();
        _sut.GetReplayedMessageIds().ShouldBeEmpty();
        _sut.GetDeletedMessageIds().ShouldBeEmpty();
        _sut.SaveChangesCallCount.ShouldBe(0);
        _sut.WasMessageDeadLettered("Outbox").ShouldBeFalse();
    }
}
