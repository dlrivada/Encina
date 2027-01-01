using Encina.Messaging.DeadLetter;
using Encina.Testing.Fakes.Models;
using Encina.Testing.Fakes.Stores;
using Encina.Testing.Shouldly;
using Shouldly;
using Xunit;

namespace Encina.ContractTests.Messaging.DeadLetter;

/// <summary>
/// Runs <see cref="DeadLetterStoreContract"/> against <see cref="FakeDeadLetterStore"/>, so the fake keeps
/// the behavior the persistent stores are held to.
/// </summary>
public sealed class FakeDeadLetterStoreContractTests : DeadLetterStoreContract
{
    private FakeDeadLetterStore _store = null!;

    protected override Task<IDeadLetterStore> CreateStoreAsync(TimeProvider timeProvider)
    {
        _store = new FakeDeadLetterStore(timeProvider);
        return Task.FromResult<IDeadLetterStore>(_store);
    }

    // The fake is one in-memory queue: the second "store" is the same instance.
    protected override IDeadLetterStore CreateSecondStore() => _store;

    // Contract: AddAsync accepts any IDeadLetterMessage; that the replay fields are copied too is behavior of the fake, not of IDeadLetterStore.
    [Fact]
    public async Task Add_MessageOfAnotherImplementation_IsStoredWithEveryField()
    {
        var at = StartUtc.AddMinutes(30);
        var foreign = new ForeignMessage
        {
            Id = Guid.NewGuid(),
            RequestType = "App.Orders.PlaceOrder",
            RequestContent = "{\"orderId\":7}",
            ErrorCode = "outbox.max_retries",
            ExceptionType = "System.InvalidOperationException",
            ExceptionStackTrace = "at App.Handler()",
            CorrelationId = "corr-foreign",
            SourcePattern = "Inbox",
            SourceMessageId = "foreign-1",
            TenantId = "tenant-f",
            TotalRetryAttempts = 3,
            FirstFailedAtUtc = at.AddMinutes(-10),
            DeadLetteredAtUtc = at,
            ExpiresAtUtc = at.AddDays(2),
            ReplayClaimedAtUtc = at.AddMinutes(1),
            ReplayedAtUtc = at.AddMinutes(2),
            ReplayResult = "success"
        };

        (await Store.AddAsync(foreign)).ShouldBeRight().ShouldBeTrue();
        (await Store.SaveChangesAsync()).ShouldBeRight();

        var stored = (await Store.GetAsync(foreign.Id)).ShouldBeRight()
            .Match(message => message, () => throw new Xunit.Sdk.XunitException("The message was not stored."));
        stored.Id.ShouldBe(foreign.Id);
        stored.RequestType.ShouldBe(foreign.RequestType);
        stored.RequestContent.ShouldBe(foreign.RequestContent);
        stored.ErrorCode.ShouldBe(foreign.ErrorCode);
        stored.ExceptionType.ShouldBe(foreign.ExceptionType);
        stored.ExceptionStackTrace.ShouldBe(foreign.ExceptionStackTrace);
        stored.CorrelationId.ShouldBe(foreign.CorrelationId);
        stored.SourcePattern.ShouldBe(foreign.SourcePattern);
        stored.SourceMessageId.ShouldBe(foreign.SourceMessageId);
        stored.TenantId.ShouldBe(foreign.TenantId);
        stored.TotalRetryAttempts.ShouldBe(foreign.TotalRetryAttempts);
        stored.FirstFailedAtUtc.ShouldBe(foreign.FirstFailedAtUtc);
        stored.DeadLetteredAtUtc.ShouldBe(foreign.DeadLetteredAtUtc);
        stored.ExpiresAtUtc.ShouldBe(foreign.ExpiresAtUtc);
        stored.ReplayClaimedAtUtc.ShouldBe(foreign.ReplayClaimedAtUtc);
        stored.ReplayedAtUtc.ShouldBe(foreign.ReplayedAtUtc);
        stored.ReplayResult.ShouldBe(foreign.ReplayResult);
        stored.IsReplayed.ShouldBeTrue();
    }

    [Fact]
    public async Task Add_MessageOfAnotherImplementation_SameSourceKeyAsStoredOne_ReturnsFalse()
    {
        var first = CreateMessage(Data(sourceId: "shared-source"));
        var duplicate = new ForeignMessage
        {
            Id = Guid.NewGuid(),
            RequestType = first.RequestType,
            RequestContent = first.RequestContent,
            ErrorCode = first.ErrorCode,
            SourcePattern = first.SourcePattern,
            SourceMessageId = "shared-source",
            FirstFailedAtUtc = StartUtc,
            DeadLetteredAtUtc = StartUtc
        };

        (await Store.AddAsync(first)).ShouldBeRight().ShouldBeTrue();
        (await Store.AddAsync(duplicate)).ShouldBeRight().ShouldBeFalse();

        (await Store.GetCountAsync()).ShouldBeRight().ShouldBe(1);
        (await Store.GetAsync(duplicate.Id)).ShouldBeRight().IsNone.ShouldBeTrue();
    }

    private sealed class ForeignMessage : IDeadLetterMessage
    {
        public Guid Id { get; set; }
        public string RequestType { get; set; } = string.Empty;
        public string RequestContent { get; set; } = string.Empty;
        public string ErrorCode { get; set; } = string.Empty;
        public string? ExceptionType { get; set; }
        public string? ExceptionStackTrace { get; set; }
        public string? CorrelationId { get; set; }
        public string SourcePattern { get; set; } = string.Empty;
        public string SourceMessageId { get; set; } = string.Empty;
        public string? TenantId { get; set; }
        public int TotalRetryAttempts { get; set; }
        public DateTime FirstFailedAtUtc { get; set; }
        public DateTime DeadLetteredAtUtc { get; set; }
        public DateTime? ExpiresAtUtc { get; set; }
        public DateTime? ReplayClaimedAtUtc { get; set; }
        public DateTime? ReplayedAtUtc { get; set; }
        public string? ReplayResult { get; set; }
        public bool IsReplayed => ReplayedAtUtc.HasValue;
        public bool IsExpiredAt(DateTime utcNow) => ExpiresAtUtc is { } expiresAtUtc && expiresAtUtc <= utcNow;
    }

    protected override IDeadLetterMessage CreateMessage(DeadLetterData data) => new FakeDeadLetterMessage
    {
        Id = data.Id,
        RequestType = data.RequestType,
        RequestContent = data.RequestContent,
        ErrorCode = data.ErrorCode,
        ExceptionType = data.ExceptionType,
        ExceptionStackTrace = data.ExceptionStackTrace,
        CorrelationId = data.CorrelationId,
        SourcePattern = data.SourcePattern,
        SourceMessageId = data.SourceMessageId,
        TenantId = data.TenantId,
        TotalRetryAttempts = data.TotalRetryAttempts,
        FirstFailedAtUtc = data.FirstFailedAtUtc,
        DeadLetteredAtUtc = data.DeadLetteredAtUtc,
        ExpiresAtUtc = data.ExpiresAtUtc
    };
}
