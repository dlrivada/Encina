using Encina.Compliance.BreachNotification;
using Encina.Compliance.BreachNotification.Abstractions;
using Encina.Compliance.BreachNotification.Model;
using Encina.Compliance.BreachNotification.ReadModels;
using Encina.Compliance.NIS2;
using Encina.Compliance.NIS2.Abstractions;
using Encina.Compliance.NIS2.Model;
using Encina.IntegrationTests.Infrastructure.Marten.Fixtures;
using Encina.Marten;

using LanguageExt;

using Marten;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using NSubstitute;

using Shouldly;

namespace Encina.IntegrationTests.Compliance.NIS2;

/// <summary>
/// End-to-end tests (real PostgreSQL through Marten) proving that a NIS2 incident forwarded to
/// BreachNotification is recorded under the tenant of the incident, or else under the tenant of the
/// request context, and that a contradiction between the two records nothing (#5356).
/// </summary>
[Collection(MartenCollection.Name)]
[Trait("Category", "Integration")]
public sealed class NIS2BreachForwardingTenantIntegrationTests
{
    private readonly MartenFixture _marten;

    public NIS2BreachForwardingTenantIntegrationTests(MartenFixture marten)
    {
        _marten = marten;
    }

    [Fact]
    public async Task ReportIncidentAsync_IncidentTenantWithoutContext_OnlyThatTenantSeesTheBreach()
    {
        // Arrange
        var tenantA = NewTenant("a");
        var tenantB = NewTenant("b");
        await using var provider = await BuildProviderAsync(contextTenantId: null);
        var incident = CreateIncident() with { TenantId = tenantA };

        // Act
        var result = await ReportAsync(provider, incident);

        // Assert
        result.IsRight.ShouldBeTrue(Describe(result));
        var breach = (await GetByTenantAsync(provider, tenantA)).ShouldHaveSingleItem();
        breach.TenantId.ShouldBe(tenantA);
        breach.Description.ShouldContain(incident.Id.ToString());
        (await GetByTenantAsync(provider, tenantB)).ShouldBeEmpty();
    }

    [Fact]
    public async Task ReportIncidentAsync_ContextTenantWithoutIncidentTenant_RecordsUnderTheContextTenant()
    {
        // Arrange
        var tenantA = NewTenant("a");
        await using var provider = await BuildProviderAsync(contextTenantId: tenantA);
        var incident = CreateIncident();

        // Act
        var result = await ReportAsync(provider, incident);

        // Assert
        result.IsRight.ShouldBeTrue(Describe(result));
        var breach = (await GetByTenantAsync(provider, tenantA)).ShouldHaveSingleItem();
        breach.TenantId.ShouldBe(tenantA);
        breach.Description.ShouldContain(incident.Id.ToString());
    }

    [Fact]
    public async Task ReportIncidentAsync_IncidentTenantContradictsContext_FailsAndRecordsNothing()
    {
        // Arrange
        var tenantA = NewTenant("a");
        var tenantB = NewTenant("b");
        await using var provider = await BuildProviderAsync(contextTenantId: tenantA);
        var incident = CreateIncident() with { TenantId = tenantB };

        // Act
        var result = await ReportAsync(provider, incident);

        // Assert — the caller receives the breach error unchanged
        result.Match(_ => "success", error => error.GetCode().IfNone("unknown"))
            .ShouldBe(BreachNotificationErrors.TenantMismatchCode);

        // Query without a request context, so a read can never be refused or narrowed by it
        await using var reader = await BuildProviderAsync(contextTenantId: null);
        (await GetByTenantAsync(reader, tenantA)).ShouldBeEmpty();
        (await GetByTenantAsync(reader, tenantB)).ShouldBeEmpty();
        (await GetDetectedAsync(reader)).ShouldNotContain(
            b => b.Description.Contains(incident.Id.ToString(), StringComparison.Ordinal));
    }

    private static string NewTenant(string name) => $"tenant-{name}-{Guid.NewGuid():N}";

    private static NIS2Incident CreateIncident() =>
        NIS2Incident.Create(
            "Tenant incident",
            NIS2IncidentSeverity.High,
            DateTimeOffset.UtcNow,
            isSignificant: true,
            ["service-a"],
            "Forwarded as a breach");

    private static string Describe(Either<EncinaError, Unit> result) =>
        result.Match(_ => string.Empty, error => error.GetCode().IfNone("unknown"));

    /// <summary>
    /// Builds NIS2 and BreachNotification on Marten. The request context carries
    /// <paramref name="contextTenantId"/>; <c>null</c> means there is no request context.
    /// </summary>
    private async Task<ServiceProvider> BuildProviderAsync(string? contextTenantId)
    {
        IRequestContext? context = contextTenantId is null
            ? null
            : RequestContext.CreateForTest().WithTenantId(contextTenantId);
        var accessor = Substitute.For<IRequestContextAccessor>();
        accessor.RequestContext.Returns(context);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(accessor);
        services.AddSingleton(_marten.Store!);
        services.AddScoped(sp => sp.GetRequiredService<IDocumentStore>().LightweightSession());
        services.AddEncinaMarten();
        services.AddEncinaBreachNotification(o => o.AddHealthCheck = false);
        services.AddBreachNotificationAggregates();
        services.AddScoped<IRequestContext>(_ => RequestContext.CreateForTest());
        services.AddEncinaNIS2(o =>
        {
            o.Sector = NIS2Sector.DigitalInfrastructure;
            o.CompetentAuthority = "csirt@test.eu";
            o.EnforceEncryption = false;
        });

        var provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });
        foreach (var hosted in provider.GetServices<IHostedService>())
        {
            await hosted.StartAsync(CancellationToken.None);
        }

        return provider;
    }

    private static async Task<Either<EncinaError, Unit>> ReportAsync(ServiceProvider provider, NIS2Incident incident)
    {
        using var scope = provider.CreateScope();
        var handler = scope.ServiceProvider.GetRequiredService<INIS2IncidentHandler>();
        return await handler.ReportIncidentAsync(incident);
    }

    private static async Task<IReadOnlyList<BreachReadModel>> GetByTenantAsync(ServiceProvider provider, string tenantId)
    {
        using var scope = provider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IBreachNotificationService>();
        return (await service.GetBreachesByTenantAsync(tenantId))
            .Match(list => list, error => throw new InvalidOperationException(error.GetCode().IfNone("unknown")));
    }

    private static async Task<IReadOnlyList<BreachReadModel>> GetDetectedAsync(ServiceProvider provider)
    {
        using var scope = provider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IBreachNotificationService>();
        return (await service.GetBreachesByStatusAsync(BreachStatus.Detected))
            .Match(list => list, error => throw new InvalidOperationException(error.GetCode().IfNone("unknown")));
    }
}
