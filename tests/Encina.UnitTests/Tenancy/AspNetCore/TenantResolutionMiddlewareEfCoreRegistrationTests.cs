using System.Security.Claims;

using Encina.EntityFrameworkCore;
using Encina.Tenancy;
using Encina.Tenancy.AspNetCore;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Shouldly;

using Xunit;

namespace Encina.UnitTests.Tenancy.AspNetCore;

/// <summary>
/// The real <see cref="TenantResolutionMiddleware"/> keeps the configured <see cref="TenancyOptions"/>
/// when <c>AddEncinaEntityFrameworkCore</c> with <c>UseTenancy = true</c> is registered too.
/// </summary>
public sealed class TenantResolutionMiddlewareEfCoreRegistrationTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task InvokeAsync_WithEfCoreTenancyRegistered_UnknownTenant_IsRejected(bool tenancyFirst)
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddDbContext<MiddlewareDbContext>(options => options.UseInMemoryDatabase("EfCoreTenancyMiddleware"));

        void AddTenancy() => services.AddEncinaTenancy(options =>
        {
            options.ValidateTenantOnRequest = true;
            options.RequireTenant = true;
            options.Tenants.Add(new TenantInfo("known", "Known", TenantIsolationStrategy.SharedSchema));
        });

        void AddEntityFrameworkCore() =>
            services.AddEncinaEntityFrameworkCore<MiddlewareDbContext>(config => config.UseTenancy = true);

        if (tenancyFirst)
        {
            AddTenancy();
            AddEntityFrameworkCore();
        }
        else
        {
            AddEntityFrameworkCore();
            AddTenancy();
        }

        services.AddEncinaTenancyAspNetCore();
        await using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        var nextCalled = false;
        var app = new ApplicationBuilder(provider);
        app.UseTenantResolution();
        app.Run(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });
        var pipeline = app.Build();

        await using var scope = provider.CreateAsyncScope();
        var context = new DefaultHttpContext
        {
            RequestServices = scope.ServiceProvider,
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTenantResolver.DefaultClaimType, "unknown")], "test"))
        };
        context.Response.Body = new MemoryStream();

        // Act
        await pipeline(context);

        // Assert
        context.Response.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        nextCalled.ShouldBeFalse();
    }

    private sealed class MiddlewareDbContext(DbContextOptions<MiddlewareDbContext> options) : DbContext(options);
}
