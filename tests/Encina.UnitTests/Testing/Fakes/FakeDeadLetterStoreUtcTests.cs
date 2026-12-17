using Encina.Messaging.DeadLetter;
using Encina.Testing.Fakes.Models;
using Encina.Testing.Fakes.Stores;
using Encina.Testing.Shouldly;
using Encina.UnitTests.Support;
using Microsoft.Extensions.Time.Testing;

namespace Encina.UnitTests.Testing.Fakes;

/// <summary>
/// <see cref="FakeDeadLetterStore"/> treats a <see cref="DateTimeKind.Local"/> instant like the database stores do:
/// it is converted to its UTC equivalent, never relabelled. The tests move the process zone off UTC, because on a
/// UTC runner local and UTC ticks are equal and a missing conversion would pass (#5127).
/// </summary>
[Collection(ProcessTimeZoneIsolation.Name)]
public sealed class FakeDeadLetterStoreUtcTests
{
    private static readonly DateTime Start = new(2026, 3, 10, 12, 0, 0, DateTimeKind.Utc);

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(Start));

    private static FakeDeadLetterMessage Message(DateTime instant) => new()
    {
        RequestType = "OrderCommand",
        RequestContent = "{}",
        ErrorCode = "order.failed",
        SourcePattern = "Outbox",
        SourceMessageId = "a",
        FirstFailedAtUtc = instant,
        DeadLetteredAtUtc = instant,
        ExpiresAtUtc = instant,
        ReplayClaimedAtUtc = instant,
        ReplayedAtUtc = instant
    };

    [Fact]
    public async Task AddAsync_LocalInstants_AreStoredAsTheEquivalentUtcInstants()
    {
        using var zone = new ProcessTimeZoneOverride();
        ProcessTimeZoneOverride.SkipWhenLocalIsUtc(Start);
        var store = new FakeDeadLetterStore(_time);
        var message = Message(Start.ToLocalTime());

        (await store.AddAsync(message)).IsRight.ShouldBeTrue();

        var stored = store.GetMessage(message.Id).ShouldNotBeNull();
        DateTime?[] instants =
        [
            stored.FirstFailedAtUtc, stored.DeadLetteredAtUtc, stored.ExpiresAtUtc, stored.ReplayClaimedAtUtc, stored.ReplayedAtUtc
        ];
        instants.ShouldAllBe(instant => instant!.Value.Kind == DateTimeKind.Utc && instant.Value == Start);
    }

    [Fact]
    public async Task AddAsync_UnspecifiedInstants_AreTakenAsUtc()
    {
        // Under a non-UTC zone, treating Unspecified as local would move the instant.
        using var zone = new ProcessTimeZoneOverride();
        ProcessTimeZoneOverride.SkipWhenLocalIsUtc(Start);
        var store = new FakeDeadLetterStore(_time);
        var message = Message(DateTime.SpecifyKind(Start, DateTimeKind.Unspecified));

        await store.AddAsync(message);

        var stored = store.GetMessage(message.Id).ShouldNotBeNull();
        stored.DeadLetteredAtUtc.Kind.ShouldBe(DateTimeKind.Utc);
        stored.DeadLetteredAtUtc.ShouldBe(Start);
        stored.ReplayedAtUtc!.Value.Kind.ShouldBe(DateTimeKind.Utc);
    }

    [Fact]
    public async Task GetCountAsync_LocalFilterInstants_AreComparedAsUtc()
    {
        using var zone = new ProcessTimeZoneOverride();
        ProcessTimeZoneOverride.SkipWhenLocalIsUtc(Start);
        var store = new FakeDeadLetterStore(_time);
        await store.AddAsync(Message(Start));
        var hourBefore = Start.AddHours(-1).ToLocalTime();

        // Each bound is one hour before the message as a UTC instant: read as a relabelled local it would be later.
        var notBefore = await store.GetCountAsync(new DeadLetterFilter { DeadLetteredBeforeUtc = hourBefore });
        var notExpired = await store.GetCountAsync(new DeadLetterFilter { ExpiresAtOrBeforeUtc = hourBefore });
        var after = await store.GetCountAsync(new DeadLetterFilter { DeadLetteredAfterUtc = Start.ToLocalTime() });

        notBefore.ShouldBeRight().ShouldBe(0);
        notExpired.ShouldBeRight().ShouldBe(0);
        after.ShouldBeRight().ShouldBe(1);
    }

    [Fact]
    public async Task TryClaimForReplayAsync_LocalClaimExpiredBefore_IsComparedAsUtc()
    {
        using var zone = new ProcessTimeZoneOverride();
        ProcessTimeZoneOverride.SkipWhenLocalIsUtc(Start);
        var store = new FakeDeadLetterStore(_time);
        var message = Message(Start);
        message.ReplayedAtUtc = null;
        await store.AddAsync(message);

        // The claim of the message is at Start; a claim older than one hour before Start does not release it.
        var claimed = await store.TryClaimForReplayAsync(message.Id, Start.AddHours(-1).ToLocalTime());

        claimed.ShouldBeRight().ShouldBeFalse();
    }
}
