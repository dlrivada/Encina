using Encina.Compliance.Consent;
using Encina.Compliance.Consent.Events;
using Encina.Compliance.Consent.ReadModels;
using Encina.Marten.Projections;

namespace Encina.GuardTests.Compliance.Consent;

/// <summary>
/// Guard tests for <c>ConsentStreamId</c> and <see cref="ConsentProjection"/>: the explicit null check of the key
/// parts is asserted, and the nullable tenant and the projection handler are run with valid arguments.
/// </summary>
[Trait("Category", "Guard")]
public sealed class ConsentStreamIdAndProjectionGuardTests
{
    [Fact]
    public void For_NullTenant_EqualsTheNoTenantKey()
    {
        var withNull = ConsentStreamId.For(null, "subject-1", "marketing");
        var withDash = ConsentStreamId.For(ConsentStreamId.NoTenant, "subject-1", "marketing");

        withNull.ShouldBe(withDash);
        withNull.ShouldNotBe(Guid.Empty);
    }

    [Fact]
    public void For_NullDataSubjectId_ThrowsArgumentNullExceptionNamingTheParts()
    {
        var act = () => { _ = ConsentStreamId.For("tenant-1", null!, "marketing"); };

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("parts");
    }

    [Fact]
    public void For_NullPurpose_ThrowsArgumentNullExceptionNamingTheParts()
    {
        var act = () => { _ = ConsentStreamId.For("tenant-1", "subject-1", null!); };

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("parts");
    }

    [Fact]
    public void Derive_NullPart_ThrowsArgumentNullException()
    {
        var act = () => { _ = ConsentStreamId.Derive(ConsentStreamId.ConsentNamespace, "a", null!); };

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("parts");
    }

    [Fact]
    public void Create_ConsentGrantedEvent_ReturnsActiveReadModelOfTheEvent()
    {
        var consentId = Guid.NewGuid();
        var grantedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var domainEvent = new ConsentGranted(
            ConsentId: consentId,
            DataSubjectId: "subject-1",
            Purpose: "marketing",
            ConsentVersionId: "v1",
            Source: "web-form",
            IpAddress: null,
            ProofOfConsent: null,
            Metadata: new Dictionary<string, object?>(),
            ExpiresAtUtc: null,
            GrantedBy: "system",
            OccurredAtUtc: grantedAt,
            TenantId: null,
            ModuleId: null);

        var readModel = new ConsentProjection().Create(domainEvent, new ProjectionContext());

        readModel.Id.ShouldBe(consentId);
        readModel.Status.ShouldBe(ConsentStatus.Active);
        readModel.GivenAtUtc.ShouldBe(grantedAt);
    }
}
