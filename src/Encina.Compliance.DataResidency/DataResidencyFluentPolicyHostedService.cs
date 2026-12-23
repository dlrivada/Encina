using Encina.Compliance.DataResidency.Abstractions;
using Encina.Compliance.DataResidency.Diagnostics;
using Encina.Compliance.DataResidency.Model;
using Encina.Diagnostics;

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
        var policyService = scope.ServiceProvider.GetRequiredService<IResidencyPolicyService>();
        var policiesCreated = 0;

        foreach (var entry in policies)
        {
            if (entry.AllowedRegions.Count == 0)
            {
                _logger.ResidencyCategoryWithoutRegions(entry.DataCategory, DataResidencyFluentPolicyReconciler.FluentSource);
                continue;
            }

            try
            {
                // Check if a policy already exists for this category
                var existingResult = await policyService
                    .GetPolicyByCategoryAsync(entry.DataCategory, cancellationToken)
                    .ConfigureAwait(false);

                var policyExists = existingResult.IsRight;

                if (policyExists)
                {
                    _logger.LogDebug(
                        "Residency policy already exists for data category '{DataCategory}', skipping",
                        entry.DataCategory);
                    continue;
                }

                // Create the policy via event-sourced service
                var createResult = await policyService.CreatePolicyAsync(
                    dataCategory: entry.DataCategory,
                    allowedRegionCodes: entry.AllowedRegions.Select(r => r.Code).ToList(),
                    requireAdequacyDecision: entry.RequireAdequacyDecision,
                    allowedTransferBases: entry.AllowedTransferBases,
                    cancellationToken: cancellationToken)
                    .ConfigureAwait(false);

                createResult.Match(
                    Right: _ => policiesCreated++,
                    Left: error => _logger.LogWarning(
                        "Failed to create fluent residency policy for '{DataCategory}': {ErrorCode}",
                        entry.DataCategory, error.GetCode().IfNone("encina.unknown")));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex.ForLogging(),
                    "Failed to create fluent residency policy for '{DataCategory}'",
                    entry.DataCategory);
            }
        }

        _logger.LogInformation(
            "Data residency fluent policy registration completed: {PoliciesCreated} policies created",
            policiesCreated);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
