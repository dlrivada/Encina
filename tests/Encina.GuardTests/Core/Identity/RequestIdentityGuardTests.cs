using Encina.Testing.Identity;
using Microsoft.Extensions.Options;

namespace Encina.GuardTests.Core.Identity;

/// <summary>
/// Guard clauses of the request identity model.
/// </summary>
public sealed class RequestIdentityGuardTests
{
    private static readonly DateTimeOffset Stamp = new(2026, 10, 5, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ForUser_NullUserId_Throws() =>
        Should.Throw<ArgumentNullException>(() => RequestIdentity.ForUser(null!));

    [Fact]
    public void HasClaim_NullType_Throws() =>
        Should.Throw<ArgumentNullException>(() => RequestIdentity.Anonymous.HasClaim(null!)).ParamName.ShouldBe("type");

    [Fact]
    public void ToPersisted_NullCorrelationId_Throws() =>
        Should.Throw<ArgumentNullException>(() => RequestIdentity.Anonymous.ToPersisted(null, null!, null)).ParamName.ShouldBe("correlationId");

    [Fact]
    public void ClaimsRequestIdentityFactory_NullOptions_Throws() =>
        Should.Throw<ArgumentNullException>(() => new ClaimsRequestIdentityFactory(null!)).ParamName.ShouldBe("options");

    [Fact]
    public void ClaimsRequestIdentityFactory_NullPrincipal_IsAnonymousNotAnException()
    {
        var factory = new ClaimsRequestIdentityFactory(Options.Create(new RequestIdentityOptions()));

        factory.Create(null).ShouldBeSameAs(RequestIdentity.Anonymous);
        factory.TryResolveTenantId(null, out var tenantId).ShouldBeTrue();
        tenantId.ShouldBeNull();
        factory.CheckSubject(null).ShouldBeNull();
    }

    [Fact]
    public void ClaimsRequestIdentityFactory_AnAuthenticatedPrincipalWithoutSubject_IsRefusedNotThrown()
    {
        var factory = new ClaimsRequestIdentityFactory(Options.Create(new RequestIdentityOptions()));
        var principal = new System.Security.Claims.ClaimsPrincipal(
            new System.Security.Claims.ClaimsIdentity([new("email", "alice@example.test")], "test"));

        ((EncinaError)factory.CheckSubject(principal)!).GetCode().IfNone("none")
            .ShouldBe(RequestIdentityErrorCodes.MissingSubjectClaim);
    }

    [Fact]
    public void ClaimsRequestIdentityFactory_ConflictingTenantClaims_AreNeverResolved()
    {
        var factory = new ClaimsRequestIdentityFactory(Options.Create(new RequestIdentityOptions()));
        var identity = new System.Security.Claims.ClaimsIdentity(
            [new("sub", "alice"), new("tenant_id", "a"), new("tenant_id", "b")], "test");
        var principal = new System.Security.Claims.ClaimsPrincipal(identity);

        factory.TryResolveTenantId(principal, out var tenantId).ShouldBeFalse();
        tenantId.ShouldBeNull();
        factory.Create(principal).ShouldBeSameAs(RequestIdentity.Anonymous);
    }

    [Fact]
    public void Validator_NullOptions_Throws() =>
        Should.Throw<ArgumentNullException>(() => new RequestIdentityOptionsValidator().Validate(null, null!)).ParamName.ShouldBe("options");

    [Fact]
    public void AddEncinaRequestIdentity_NullServices_Throws() =>
        Should.Throw<ArgumentNullException>(() => RequestIdentityServiceCollectionExtensions.AddEncinaRequestIdentity(null!)).ParamName.ShouldBe("services");

    [Fact]
    public void CreateAnonymousAt_NullCorrelationId_Throws() =>
        Should.Throw<ArgumentNullException>(() => RequestContext.CreateAnonymousAt(Stamp, null!)).ParamName.ShouldBe("correlationId");

    [Fact]
    public void CreateAt_NullIdentity_Throws() =>
        Should.Throw<ArgumentNullException>(() => RequestContext.CreateAt(Stamp, "corr", null!)).ParamName.ShouldBe("identity");

    [Fact]
    public void WithIdentity_NullIdentity_Throws() =>
        Should.Throw<ArgumentNullException>(() => ((RequestContext)RequestContext.CreateAnonymousAt(Stamp, "corr")).WithIdentity(null!)).ParamName.ShouldBe("identity");

    [Fact]
    public void CopyOf_NullSource_Throws() =>
        Should.Throw<ArgumentNullException>(() => RequestContext.CopyOf(null!)).ParamName.ShouldBe("source");

    [Fact]
    public void AccessorPushAndEnd_Null_Throw()
    {
        Should.Throw<ArgumentNullException>(() => RequestContextAccessor.Push(null!)).ParamName.ShouldBe("context");
        Should.Throw<ArgumentNullException>(() => RequestContextAccessor.End(null!)).ParamName.ShouldBe("holder");
    }

    [Fact]
    public void TestIdentity_User_NullUserId_Throws() =>
        Should.Throw<ArgumentNullException>(() => TestIdentity.User(null!));

    [Fact]
    public void TestRequestContext_For_NullIdentity_Throws() =>
        Should.Throw<ArgumentNullException>(() => TestRequestContext.For(null!));

    [Fact]
    public void TestRequestContext_WithIdentity_NullArguments_Throw()
    {
        Should.Throw<ArgumentNullException>(() => TestRequestContext.WithIdentity(null!, RequestIdentity.Anonymous));
        Should.Throw<ArgumentNullException>(() => TestRequestContext.WithIdentity(RequestContext.CreateForTest(), null!));
    }
}
