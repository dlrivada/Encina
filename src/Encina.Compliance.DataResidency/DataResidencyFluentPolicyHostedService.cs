using Encina.Compliance.DataResidency.Abstractions;
using Encina.Compliance.DataResidency.Diagnostics;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Encina.Compliance.DataResidency;

/// <summary>
/// Hosted service that creates fluent-configured residency policies via the service at startup.
/// </summary>
/// <remarks>
/// This service is only registered when fluent policies are configured via
/// <see cref="DataResidencyOptions.AddPolicy"/> and auto-registration from attributes is disabled.
/// When auto-registration is enabled, the <see cref="DataResidencyAutoRegistrationHostedService"/>
/// handles both attribute-discovered and fluent-configured policies.
/// </remarks>
internal sealed class DataResidencyFluentPolicyHostedService : IHostedService
{
    private readonly DataResidencyFluentPolicyDescriptor _descriptor;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DataResidencyFluentPolicyHostedService> _logger;

    public DataResidencyFluentPolicyHostedService(
        DataResidencyFluentPolicyDescriptor descriptor,
        IServiceScopeFactory scopeFactory,
        ILogger<DataResidencyFluentPolicyHostedService> logger)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        ArgumentNullException.ThrowIfNull(scopeFactory);
        ArgumentNullException.ThrowIfNull(logger);

        _descriptor = descriptor;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (_descriptor.Policies.Count == 0)
        {
            return;
        }

        // Same conflict rule as the auto-registration service: two policies of one category that
        // disagree seed neither, instead of seeding the first and ignoring the second.
        var (policies, _) = DataResidencyFluentPolicyReconciler.Reconcile(_descriptor.Policies, _logger);

        await using var scope = _scopeFactory.CreateAsyncScope();
        if (DataResidencyAutoRegistrationHostedService.HasAmbientTenant(scope.ServiceProvider, _logger))
        {
            return;
        }

        var policyService = scope.ServiceProvider.GetRequiredService<IResidencyPolicyService>();
        var policiesCreated = 0;

        foreach (var entry in policies)
        {
            if (entry.AllowedRegions.Count == 0)
            {
                _logger.ResidencyCategoryWithoutRegions(entry.DataCategory, DataResidencyFluentPolicyReconciler.FluentSource);
                continue;
            }

            var created = await DataResidencyAutoRegistrationHostedService.SeedPolicyAsync(
                policyService,
                entry.DataCategory,
                entry.AllowedRegions.Select(r => r.Code).ToList(),
                entry.RequireAdequacyDecision,
                entry.AllowedTransferBases,
                _logger,
                cancellationToken)
                .ConfigureAwait(false);

            policiesCreated += created ? 1 : 0;
        }

        _logger.LogInformation(
            "Data residency fluent policy registration completed: {PoliciesCreated} policies created",
            policiesCreated);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
