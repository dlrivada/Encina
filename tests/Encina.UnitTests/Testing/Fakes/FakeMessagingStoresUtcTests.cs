using Encina.Cdc.DeadLetter;
using Encina.Testing.Fakes.Models;
using Encina.Testing.Fakes.Stores;
using Encina.UnitTests.Support;
using Microsoft.Extensions.Time.Testing;

namespace Encina.UnitTests.Testing.Fakes;

/// <summary>
/// The fake outbox, inbox, saga and scheduled message stores treat an instant like <see cref="FakeDeadLetterStore"/>:
/// a <see cref="DateTimeKind.Local"/> one is converted to its UTC equivalent and an <see cref="DateTimeKind.Unspecified"/>
/// one is taken as UTC. The process runs in a non-UTC zone, so a missing conversion also shows on a UTC machine.
/// </summary>
[Collection(ProcessTimeZoneIsolation.Name)]
public sealed class FakeMessagingStoresUtcTests : IDisposable
{
    private static readonly DateTime Start = new(2026, 3, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly ProcessTimeZoneOverride _zone = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(Start));

    public void Dispose() => _zone.Dispose();

    [Fact]
    public async Task Outbox_LocalInstants_AreStoredAsUtc()
    {
        ProcessTimeZoneOverride.SkipWhenLocalIsUtc(Start);
        var store = new FakeOutboxStore(_time);
        var message = new FakeOutboxMessage
        {
            CreatedAtUtc = Start.ToLocalTime(),
            ProcessedAtUtc = Start.ToLocalTime(),
            NextRetryAtUtc = Start.ToLocalTime()
        };

        (await store.AddAsync(message)).IsRight.ShouldBeTrue();

        var stored = store.GetMessage(message.Id).ShouldNotBeNull();
        ShouldBeUtc(stored.CreatedAtUtc, Start);
        ShouldBeUtc(stored.ProcessedAtUtc, Start);
        ShouldBeUtc(stored.NextRetryAtUtc, Start);
    }

    [Fact]
    public async Task Outbox_LocalNextRetry_IsDueAtItsUtcInstant()
    {
        ProcessTimeZoneOverride.SkipWhenLocalIsUtc(Start);
        var store = new FakeOutboxStore(_time);
        var message = new FakeOutboxMessage { CreatedAtUtc = Start };
        await store.AddAsync(message);

        await store.MarkAsFailedAsync(message.Id, "error", Start.ToLocalTime());

        ShouldBeUtc(store.GetMessage(message.Id)!.NextRetryAtUtc, Start);
        (await store.GetPendingMessagesAsync(10, 3))
            .Match(Right: m => m.Count(), Left: _ => -1)
            .ShouldBe(1);
    }

    [Fact]
    public async Task Inbox_LocalInstants_AreStoredAsUtc()
    {
        ProcessTimeZoneOverride.SkipWhenLocalIsUtc(Start);
        var store = new FakeInboxStore(_time);
        var message = new FakeInboxMessage
        {
            MessageId = "m1",
            ReceivedAtUtc = Start.ToLocalTime(),
            ProcessedAtUtc = Start.ToLocalTime(),
            ExpiresAtUtc = Start.ToLocalTime(),
            NextRetryAtUtc = Start.ToLocalTime()
        };

        (await store.AddAsync(message)).IsRight.ShouldBeTrue();

        var stored = store.GetMessage("m1").ShouldNotBeNull();
        ShouldBeUtc(stored.ReceivedAtUtc, Start);
        ShouldBeUtc(stored.ProcessedAtUtc, Start);
        ShouldBeUtc(stored.ExpiresAtUtc, Start);
        ShouldBeUtc(stored.NextRetryAtUtc, Start);

        await store.MarkAsFailedAsync("m1", "error", Start.AddHours(1).ToLocalTime());

        ShouldBeUtc(stored.NextRetryAtUtc, Start.AddHours(1));
    }

    [Fact]
    public async Task Saga_LocalInstants_AreStoredAsUtcOnAddAndUpdate()
    {
        ProcessTimeZoneOverride.SkipWhenLocalIsUtc(Start);
        var store = new FakeSagaStore(_time);
        var saga = new FakeSagaState
        {
            StartedAtUtc = Start.ToLocalTime(),
            LastUpdatedAtUtc = Start.ToLocalTime(),
            CompletedAtUtc = Start.ToLocalTime(),
            TimeoutAtUtc = Start.ToLocalTime()
        };

        (await store.AddAsync(saga)).IsRight.ShouldBeTrue();

        var stored = store.GetSaga(saga.SagaId).ShouldNotBeNull();
        ShouldBeUtc(stored.StartedAtUtc, Start);
        ShouldBeUtc(stored.LastUpdatedAtUtc, Start);
        ShouldBeUtc(stored.CompletedAtUtc, Start);
        ShouldBeUtc(stored.TimeoutAtUtc, Start);
        (await store.GetExpiredSagasAsync(10)).Match(Right: s => s.Count(), Left: _ => -1).ShouldBe(1);

        var update = saga.Clone();
        update.CompletedAtUtc = Start.AddHours(1).ToLocalTime();
        update.TimeoutAtUtc = Start.AddHours(2).ToLocalTime();
        await store.UpdateAsync(update);

        ShouldBeUtc(stored.CompletedAtUtc, Start.AddHours(1));
        ShouldBeUtc(stored.TimeoutAtUtc, Start.AddHours(2));
    }

    [Fact]
    public async Task Scheduled_LocalInstants_AreStoredAsUtc()
    {
        ProcessTimeZoneOverride.SkipWhenLocalIsUtc(Start);
        var store = new FakeScheduledMessageStore(_time);
        var message = new FakeScheduledMessage
        {
            ScheduledAtUtc = Start.ToLocalTime(),
            CreatedAtUtc = Start.ToLocalTime(),
            ProcessedAtUtc = Start.ToLocalTime(),
            NextRetryAtUtc = Start.ToLocalTime(),
            LastExecutedAtUtc = Start.ToLocalTime()
        };

        (await store.AddAsync(message)).IsRight.ShouldBeTrue();

        var stored = store.GetMessage(message.Id).ShouldNotBeNull();
        ShouldBeUtc(stored.ScheduledAtUtc, Start);
        ShouldBeUtc(stored.CreatedAtUtc, Start);
        ShouldBeUtc(stored.ProcessedAtUtc, Start);
        ShouldBeUtc(stored.NextRetryAtUtc, Start);
        ShouldBeUtc(stored.LastExecutedAtUtc, Start);
    }

    [Fact]
    public async Task Scheduled_LocalRetryAndReschedule_AreStoredAsUtc()
    {
        ProcessTimeZoneOverride.SkipWhenLocalIsUtc(Start);
        var store = new FakeScheduledMessageStore(_time);
        var message = new FakeScheduledMessage { ScheduledAtUtc = Start };
        await store.AddAsync(message);

        await store.MarkAsFailedAsync(message.Id, "error", Start.ToLocalTime());

        ShouldBeUtc(message.NextRetryAtUtc, Start);
        (await store.GetDueMessagesAsync(10, 3)).Match(Right: m => m.Count(), Left: _ => -1).ShouldBe(1);

        await store.RescheduleRecurringMessageAsync(message.Id, Start.AddDays(1).ToLocalTime());

        ShouldBeUtc(message.ScheduledAtUtc, Start.AddDays(1));
    }

    [Fact]
    public async Task CdcDeadLetter_LocalFailedAt_IsStoredAsUtc()
    {
        ProcessTimeZoneOverride.SkipWhenLocalIsUtc(Start);
        var store = new FakeCdcDeadLetterStore();
        var entry = new CdcDeadLetterEntry(
            Guid.NewGuid(), null!, "error", "trace", 3, Start.ToLocalTime(), "connector", CdcDeadLetterStatus.Pending);

        (await store.AddAsync(entry)).IsRight.ShouldBeTrue();

        ShouldBeUtc(store.GetEntries().ShouldHaveSingleItem().FailedAtUtc, Start);
        (await store.GetPendingAsync(10))
            .Match(Right: e => ShouldBeUtc(e.ShouldHaveSingleItem().FailedAtUtc, Start), Left: e => Assert.Fail(e.Message));
    }

    [Fact]
    public async Task UnspecifiedInstant_IsTakenAsUtc()
    {
        var store = new FakeOutboxStore(_time);
        var message = new FakeOutboxMessage { CreatedAtUtc = DateTime.SpecifyKind(Start, DateTimeKind.Unspecified) };

        await store.AddAsync(message);

        ShouldBeUtc(store.GetMessage(message.Id)!.CreatedAtUtc, Start);
    }

    private static void ShouldBeUtc(DateTime? actual, DateTime expected)
    {
        var value = actual.ShouldNotBeNull();
        value.Kind.ShouldBe(DateTimeKind.Utc);
        value.ShouldBe(expected);
    }
}
