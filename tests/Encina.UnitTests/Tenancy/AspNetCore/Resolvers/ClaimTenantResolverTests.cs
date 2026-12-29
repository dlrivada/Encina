using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Encina.UnitTests.Tenancy.AspNetCore.Resolvers;

/// <summary>
/// Unit tests for ClaimTenantResolver.
/// </summary>
public class ClaimTenantResolverTests
{
    private readonly ClaimTenantResolver _resolver;
    private readonly TenancyAspNetCoreOptions _options;

    public ClaimTenantResolverTests()
    {
        _options = new TenancyAspNetCoreOptions();
        _resolver = CreateResolver(_options);
    }

    [Fact]
    public void Constructor_NullOptions_ThrowsArgumentNullException()
    {
        // Act & Assert
        Should.Throw<ArgumentNullException>(() =>
            new ClaimTenantResolver(null!, CreateIdentityFactory()));
    }

    [Fact]
    public void Constructor_NullIdentityFactory_ThrowsArgumentNullException()
    {
        // Act & Assert
        Should.Throw<ArgumentNullException>(() =>
            new ClaimTenantResolver(Options.Create(_options), null!));
    }

    [Fact]
    public void Priority_ReturnsConfiguredPriority()
    {
        // Assert
        _resolver.Priority.ShouldBe(ClaimTenantResolver.DefaultPriority);
    }

    [Fact]
    public async Task ResolveAsync_WithValidClaim_ReturnsTenantId()
    {
        // Arrange
        var context = CreateContextWithClaims(new Claim("tenant_id", "acme-corp"));

        // Act
        var result = await _resolver.ResolveAsync(context);

        // Assert
        result.ShouldBe("acme-corp");
    }

    [Fact]
    public async Task ResolveAsync_UserNotAuthenticated_ReturnsNull()
    {
        // Arrange
        var context = new DefaultHttpContext();

        // Act
        var result = await _resolver.ResolveAsync(context);

        // Assert
        result.ShouldBeNull();
    }

    [Fact]
    public async Task ResolveAsync_ClaimNotPresent_ReturnsNull()
    {
        // Arrange
        var context = CreateContextWithClaims(new Claim("sub", "user-123"));

        // Act
        var result = await _resolver.ResolveAsync(context);

        // Assert
        result.ShouldBeNull();
    }

    [Fact]
    public async Task ResolveAsync_EmptyClaimValue_ReturnsNull()
    {
        // Arrange
        var context = CreateContextWithClaims(new Claim("tenant_id", ""));

        // Act
        var result = await _resolver.ResolveAsync(context);

        // Assert
        result.ShouldBeNull();
    }

    [Fact]
    public async Task ResolveAsync_WhitespaceClaimValue_ReturnsNull()
    {
        // Arrange
        var context = CreateContextWithClaims(new Claim("tenant_id", "   "));

        // Act
        var result = await _resolver.ResolveAsync(context);

        // Assert
        result.ShouldBeNull();
    }

    [Fact]
    public async Task ResolveAsync_WhenDisabled_ReturnsNull()
    {
        // Arrange
        _options.ClaimResolver.Enabled = false;
        var context = CreateContextWithClaims(new Claim("tenant_id", "acme-corp"));

        // Act
        var result = await _resolver.ResolveAsync(context);

        // Assert
        result.ShouldBeNull();
    }

    [Fact]
    public async Task ResolveAsync_NullContext_ThrowsArgumentNullException()
    {
        // Act & Assert
        await Should.ThrowAsync<ArgumentNullException>(async () =>
            await _resolver.ResolveAsync(null!));
    }

    [Fact]
    public void Priority_WithCustomValue_ReturnsCustomValue()
    {
        // Arrange
        _options.ClaimResolver.Priority = 50;
        var resolver = CreateResolver(_options);

        // Assert
        resolver.Priority.ShouldBe(50);
    }

    [Theory]
    [InlineData("tid")]
    [InlineData(RequestIdentityOptions.TenantIdentifierClaimType)]
    public async Task ResolveAsync_OtherDefaultTenantClaimTypes_ReturnsTenantId(string claimType)
    {
        // Arrange
        var context = CreateContextWithClaims(new Claim(claimType, "acme-corp"));

        // Act
        var result = await _resolver.ResolveAsync(context);

        // Assert
        result.ShouldBe("acme-corp");
    }

    [Fact]
    public async Task ResolveAsync_ConflictingAuthenticatedTenants_Throws()
    {
        // Arrange
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(
            [
                new ClaimsIdentity([new Claim("tenant_id", "t1")], "TestAuthentication"),
                new ClaimsIdentity([new Claim("tenant_id", "t2")], "TestAuthentication"),
            ])
        };

        // Act & Assert
        var exception = await Should.ThrowAsync<InvalidOperationException>(async () => await _resolver.ResolveAsync(context));
        exception.Message.ShouldNotContain("t1");
        exception.Message.ShouldNotContain("t2");
    }

    [Fact]
    public void AddTenantResolverByTypeBeforeTenancyAspNetCore_FailsToActivate()
    {
        // The constructor is internal, so only the factory of AddEncinaTenancyAspNetCore can build the resolver.
        var services = new ServiceCollection();
        services.AddEncinaTenancy();
        services.AddTenantResolver<ClaimTenantResolver>();
        services.AddEncinaTenancyAspNetCore();
        using var provider = services.BuildServiceProvider();

        var exception = Should.Throw<InvalidOperationException>(() => provider.GetServices<ITenantResolver>().ToList());

        exception.Message.ShouldContain(nameof(ClaimTenantResolver));
    }

    [Fact]
    public async Task ResolveAsync_AuthenticatedSecondIdentity_ContributesTheTenant()
    {
        // Arrange
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(
            [
                new ClaimsIdentity([new Claim("tenant_id", "ignored")]),
                new ClaimsIdentity([new Claim("tenant_id", "acme-corp")], "TestAuthentication"),
            ])
        };

        // Act
        var result = await _resolver.ResolveAsync(context);

        // Assert
        result.ShouldBe("acme-corp");
    }

    [Fact]
    public async Task ResolveAsync_UnauthenticatedIdentityCarriesTenant_ReturnsNull()
    {
        // Arrange
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(
            [
                new ClaimsIdentity([new Claim("sub", "user-123")], "TestAuthentication"),
                new ClaimsIdentity([new Claim("tenant_id", "t2")]),
            ])
        };

        // Act
        var result = await _resolver.ResolveAsync(context);

        // Assert
        result.ShouldBeNull();
    }

    [Fact]
    public async Task ResolveAsync_ClaimTypeFromRequestIdentityOptions_ReturnsTenantId()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddEncinaTenancy();
        services.AddEncinaTenancyAspNetCore();
        services.AddEncinaRequestIdentity(o => o.TenantIdClaimTypes.Add("org_id"));
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        var resolver = provider.GetServices<ITenantResolver>().OfType<ClaimTenantResolver>().ShouldHaveSingleItem();
        var context = CreateContextWithClaims(new Claim("org_id", "contoso"));

        // Act
        var result = await resolver.ResolveAsync(context);

        // Assert
        result.ShouldBe("contoso");
    }

    private static ClaimTenantResolver CreateResolver(TenancyAspNetCoreOptions options) =>
        new(Options.Create(options), CreateIdentityFactory());

    private static ClaimsRequestIdentityFactory CreateIdentityFactory() =>
        new(Options.Create(new RequestIdentityOptions()));

    private static DefaultHttpContext CreateContextWithClaims(params Claim[] claims)
    {
        var identity = new ClaimsIdentity(claims, "TestAuthentication");
        var principal = new ClaimsPrincipal(identity);

        var context = new DefaultHttpContext
        {
            User = principal
        };

        return context;
    }
}
