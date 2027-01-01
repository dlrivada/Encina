using Encina.Compliance.BreachNotification;
using Encina.Compliance.BreachNotification.Abstractions;
using Encina.Compliance.BreachNotification.Model;
using Encina.Compliance.BreachNotification.ReadModels;
using Encina.IntegrationTests.Infrastructure.Marten.Fixtures;
using Encina.Marten;
using Encina.Recoverability;

using LanguageExt;

using Marten;

using Shouldly;

namespace Encina.IntegrationTests.Compliance.BreachNotification;

/// <summary>
/// End-to-end tests (real PostgreSQL through Marten) proving that a breach detected by
/// <see cref="BreachDetectionPipelineBehavior{TRequest, TResponse}"/> is recorded with the tenant
/// of the request, so the query by tenant returns it for that tenant and for no other (#5302).
/// </summary>
[Collection(MartenCollection.Name)]
[Trait("Category", "Integration")]
public sealed class BreachDetectionPipelineTenantIntegrationTests
{
    private readonly MartenFixture _fixture;

    public BreachDetectionPipelineTenantIntegrationTests(MartenFixture fixture)
    {
        _fixture = fixture;
    }

    private ServiceProvider BuildServiceProvider(
        BreachDetectionEnforcementMode mode = BreachDetectionEnforcementMode.Warn)
    {
        var services = new ServiceCollection();
        services.AddLogging();

        services.AddSingleton(_fixture.Store!);
        services.AddScoped(sp => sp.GetRequiredService<IDocumentStore>().LightweightSession());

        services.AddEncinaMarten();
        services.AddEncinaBreachNotification(options =>
        {
            options.AddHealthCheck = false;
            options.EnforcementMode = mode;
        });
        services.AddBreachNotificationAggregates();
        services.AddScoped<IRequestContext>(_ => RequestContext.CreateForTest());

        return services.BuildServiceProvider();
    }

    private static async Task RunMonitoredRequestAsync(ServiceProvider provider, string? tenantId)
    {
        using var scope = provider.CreateScope();
        var behavior = ActivatorUtilities.CreateInstance<
            BreachDetectionPipelineBehavior<TenantMonitoredRequest, Unit>>(scope.ServiceProvider);

        var context = RequestContext.CreateForTest().WithTenantId(tenantId);

        var result = await behavior.Handle(
            new TenantMonitoredRequest("user-1"),
            context,
            () => ValueTask.FromResult<Either<EncinaError, Unit>>(Unit.Default),
            CancellationToken.None);

        result.IsRight.ShouldBeTrue("Warn mode returns the handler response");
    }

    private static async Task<IReadOnlyList<BreachReadModel>> GetByTenantAsync(
        ServiceProvider provider, string tenantId)
    {
        using var scope = provider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IBreachNotificationService>();
        var result = await service.GetBreachesByTenantAsync(tenantId);
        return result.Match(
            Right: list => list,
            Left: error => throw new InvalidOperationException($"Query failed: {error.GetCode().IfNone("unknown")}"));
    }

    [Fact]
    public async Task Pipeline_BreachDetectedInTenantRequest_RecordsBreachWithThatTenant()
    {
        // Arrange
        using var provider = BuildServiceProvider();
        var tenantA = $"tenant-a-{Guid.NewGuid():N}";

        // Act
        await RunMonitoredRequestAsync(provider, tenantA);

        // Assert
        var breaches = await GetByTenantAsync(provider, tenantA);
        breaches.Count.ShouldBe(1);
        breaches[0].TenantId.ShouldBe(tenantA);
        breaches[0].DetectedByRule.ShouldBe("UnauthorizedAccess");
    }

    [Fact]
    public async Task Pipeline_BreachesInTwoTenants_EachTenantSeesOnlyItsOwnBreach()
    {
        // Arrange
        using var provider = BuildServiceProvider();
        var tenantA = $"tenant-a-{Guid.NewGuid():N}";
        var tenantB = $"tenant-b-{Guid.NewGuid():N}";

        // Act
        await RunMonitoredRequestAsync(provider, tenantA);
        await RunMonitoredRequestAsync(provider, tenantB);

        // Assert
        var breachesA = await GetByTenantAsync(provider, tenantA);
        var breachesB = await GetByTenantAsync(provider, tenantB);

        breachesA.Count.ShouldBe(1);
        breachesA.ShouldAllBe(b => b.TenantId == tenantA);
        breachesB.Count.ShouldBe(1);
        breachesB.ShouldAllBe(b => b.TenantId == tenantB);
        breachesB[0].Id.ShouldNotBe(breachesA[0].Id);
    }

    [Fact]
    public async Task Pipeline_OneRuleFails_BreachOfTheOtherRulesIsStillRecorded()
    {
        // Arrange
        using var provider = BuildServiceProvider();
        provider.GetRequiredService<IBreachDetector>().RegisterDetectionRule(new FailingRule());
        var tenantA = $"tenant-a-{Guid.NewGuid():N}";

        // Act
        await RunMonitoredRequestAsync(provider, tenantA);

        // Assert
        var breaches = await GetByTenantAsync(provider, tenantA);
        breaches.Count.ShouldBe(1);
        breaches[0].DetectedByRule.ShouldBe("UnauthorizedAccess");
    }

    [Fact]
    public async Task Pipeline_BlockModeBreachDetected_RecordsBreachAndReturnsPermanentError()
    {
        // Arrange
        using var provider = BuildServiceProvider(BreachDetectionEnforcementMode.Block);
        var tenantA = $"tenant-a-{Guid.NewGuid():N}";
        using var scope = provider.CreateScope();
        var behavior = ActivatorUtilities.CreateInstance<
            BreachDetectionPipelineBehavior<TenantExportRequest, Unit>>(scope.ServiceProvider);

        // Act: the rule name, MassDataExfiltration, matches no message pattern of the error classifier
        var result = await behavior.Handle(
            new TenantExportRequest("user-1"),
            RequestContext.CreateForTest().WithTenantId(tenantA),
            () => ValueTask.FromResult<Either<EncinaError, Unit>>(Unit.Default),
            CancellationToken.None);

        // Assert
        var error = result.Match(
            Right: _ => throw new ShouldAssertException("Block mode returns an error."),
            Left: e => e);
        error.GetCode().IfNone(string.Empty).ShouldBe(BreachNotificationErrors.BreachDetectedCode);
        new DefaultErrorClassifier().Classify(error, null).ShouldBe(ErrorClassification.Permanent);
        error.GetDetails()[OutboundErrorMetadataKeys.Transient].ShouldBe(false);
        var breaches = await GetByTenantAsync(provider, tenantA);
        breaches.Count.ShouldBe(1);
        breaches[0].DetectedByRule.ShouldBe("MassDataExfiltration");
    }

    [Fact]
    public async Task Pipeline_BlockModeRuleFailsWithoutBreach_ReturnsPermanentErrorAndRecordsNothing()
    {
        // Arrange: no built-in rule handles DataModification, so only the failing rule matters
        using var provider = BuildServiceProvider(BreachDetectionEnforcementMode.Block);
        provider.GetRequiredService<IBreachDetector>().RegisterDetectionRule(new FailingRule());
        var tenantA = $"tenant-a-{Guid.NewGuid():N}";
        using var scope = provider.CreateScope();
        var behavior = ActivatorUtilities.CreateInstance<
            BreachDetectionPipelineBehavior<TenantUpdateRequest, Unit>>(scope.ServiceProvider);

        // Act
        var result = await behavior.Handle(
            new TenantUpdateRequest("user-1"),
            RequestContext.CreateForTest().WithTenantId(tenantA),
            () => ValueTask.FromResult<Either<EncinaError, Unit>>(Unit.Default),
            CancellationToken.None);

        // Assert
        var error = (EncinaError)result;
        error.GetCode().IfNone(string.Empty).ShouldBe(BreachNotificationErrors.DetectionRulesFailedCode);
        error.GetDetails()[OutboundErrorMetadataKeys.Transient].ShouldBe(false);
        (await GetByTenantAsync(provider, tenantA)).ShouldBeEmpty();
    }

    private sealed class FailingRule : IBreachDetectionRule
    {
        public string Name => "FailingRule";

        public ValueTask<Either<EncinaError, Option<PotentialBreach>>> EvaluateAsync(
            SecurityEvent securityEvent,
            CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Rule crashed");
    }

    [BreachMonitored(EventType = SecurityEventType.UnauthorizedAccess)]
    public sealed record TenantMonitoredRequest(string UserId) : ICommand<Unit>;

    [BreachMonitored(EventType = SecurityEventType.DataExfiltration)]
    public sealed record TenantExportRequest(string UserId) : ICommand<Unit>;

    [BreachMonitored(EventType = SecurityEventType.DataModification)]
    public sealed record TenantUpdateRequest(string UserId) : ICommand<Unit>;
}
