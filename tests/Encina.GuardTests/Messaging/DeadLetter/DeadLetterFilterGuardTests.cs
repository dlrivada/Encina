using Encina.Messaging.DeadLetter;

namespace Encina.GuardTests.Messaging.DeadLetter;

/// <summary>
/// Argument tests for <see cref="DeadLetterFilter"/>. <c>CopyWith</c> takes the nullable tenant and replay state a
/// caller overrides, so a null tenant is a valid argument (it removes the tenant), and the factory methods keep
/// the value they are given.
/// </summary>
public sealed class DeadLetterFilterGuardTests
{
    private static DeadLetterFilter Populated() => new()
    {
        SourcePattern = "Outbox",
        RequestType = "OrderCommand",
        ErrorCode = "E1",
        CorrelationId = "corr",
        ExcludeReplayed = true,
        DeadLetteredAfterUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        DeadLetteredBeforeUtc = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc),
        TenantId = "tenant-a",
        SourceMessageId = "msg-1",
        ExpiresAtOrBeforeUtc = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc),
        AllTenants = true,
    };

    [Fact]
    public void CopyWith_NullTenant_ReturnsACopyWithoutATenant()
    {
        var original = Populated();

        var copy = original.CopyWith(null, null);

        copy.TenantId.ShouldBeNull();
        copy.ExcludeReplayed.ShouldBeNull();
        original.TenantId.ShouldBe("tenant-a");
        original.ExcludeReplayed.ShouldBe(true);
    }

    [Fact]
    public void CopyWith_Tenant_ReplacesOnlyTheTenantAndTheReplayState()
    {
        var original = Populated();

        var copy = original.CopyWith("tenant-b", false);

        copy.ShouldNotBeSameAs(original);
        copy.TenantId.ShouldBe("tenant-b");
        copy.ExcludeReplayed.ShouldBe(false);
        copy.SourcePattern.ShouldBe(original.SourcePattern);
        copy.RequestType.ShouldBe(original.RequestType);
        copy.ErrorCode.ShouldBe(original.ErrorCode);
        copy.CorrelationId.ShouldBe(original.CorrelationId);
        copy.DeadLetteredAfterUtc.ShouldBe(original.DeadLetteredAfterUtc);
        copy.DeadLetteredBeforeUtc.ShouldBe(original.DeadLetteredBeforeUtc);
        copy.SourceMessageId.ShouldBe(original.SourceMessageId);
        copy.ExpiresAtOrBeforeUtc.ShouldBe(original.ExpiresAtOrBeforeUtc);
        copy.AllTenants.ShouldBeTrue();
    }

    [Fact]
    public void FromSource_KeepsTheSourcePatternAndExcludesReplayed()
    {
        var filter = DeadLetterFilter.FromSource("Saga");

        filter.SourcePattern.ShouldBe("Saga");
        filter.ExcludeReplayed.ShouldBe(true);
    }

    [Fact]
    public void ByCorrelationId_KeepsTheCorrelationId()
    {
        DeadLetterFilter.ByCorrelationId("corr-9").CorrelationId.ShouldBe("corr-9");
    }

    [Fact]
    public void Since_KeepsTheInstantAndExcludesReplayed()
    {
        var since = new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc);

        var filter = DeadLetterFilter.Since(since);

        filter.DeadLetteredAfterUtc.ShouldBe(since);
        filter.ExcludeReplayed.ShouldBe(true);
    }

    [Fact]
    public void All_ReturnsAnEmptyFilter()
    {
        var filter = DeadLetterFilter.All;

        filter.SourcePattern.ShouldBeNull();
        filter.TenantId.ShouldBeNull();
        filter.AllTenants.ShouldBeFalse();
    }
}
