using System.Reflection;

using Encina.Compliance.DataResidency.Abstractions;
using Encina.Compliance.DataResidency.Attributes;
using Encina.Compliance.DataResidency.Diagnostics;
using Encina.Compliance.DataResidency.Model;
using Encina.Diagnostics;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Encina.Compliance.DataResidency;

/// <summary>
/// Hosted service that scans configured assemblies for <see cref="DataResidencyAttribute"/>
/// decorations at startup and creates matching residency policies via the service.
/// </summary>
/// <remarks>
/// <para>
/// This service runs once at application startup. It discovers all types
/// decorated with <see cref="DataResidencyAttribute"/> in the configured assemblies,
/// then creates corresponding residency policies via <see cref="IResidencyPolicyService"/>
/// for any data categories that don't already have policies (see <see cref="SeedPolicyAsync"/>:
/// in an application that requires tenant context nothing is seeded, #5326).
/// </para>
/// <para>
/// Per GDPR Chapter V (Articles 44-49), controllers should establish explicit residency
/// policies for all categories of personal data subject to international transfer.
/// This auto-registration ensures that attribute-based residency declarations are
/// reflected in the event-sourced policy store.
/// </para>
/// </remarks>
internal sealed class DataResidencyAutoRegistrationHostedService : IHostedService
{
    private readonly DataResidencyAutoRegistrationDescriptor _descriptor;
    private readonly DataResidencyFluentPolicyDescriptor? _fluentDescriptor;
    private readonly DataResidencyOptions _options;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DataResidencyAutoRegistrationHostedService> _logger;

    public DataResidencyAutoRegistrationHostedService(
        DataResidencyAutoRegistrationDescriptor descriptor,
        IOptions<DataResidencyOptions> options,
        IServiceScopeFactory scopeFactory,
        ILogger<DataResidencyAutoRegistrationHostedService> logger,
        DataResidencyFluentPolicyDescriptor? fluentDescriptor = null)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(scopeFactory);
        ArgumentNullException.ThrowIfNull(logger);

        _descriptor = descriptor;
        _fluentDescriptor = fluentDescriptor;
        _options = options.Value;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var hasAttributeWork = _options.AutoRegisterFromAttributes && _descriptor.Assemblies.Count > 0;
        var hasFluentWork = _fluentDescriptor is { Policies.Count: > 0 };

        if (!hasAttributeWork && !hasFluentWork)
        {
            _logger.LogDebug("Data residency auto-registration skipped: no assemblies to scan and no fluent policies");
            return;
        }

        var discoveredPolicies = hasAttributeWork
            ? DiscoverResidencyPolicies(_descriptor.Assemblies)
            : [];

        // Merge fluent-configured policies
        if (hasFluentWork)
        {
            foreach (var fluentPolicy in _fluentDescriptor!.Policies)
            {
                var existing = discoveredPolicies.Find(p =>
                    string.Equals(p.DataCategory, fluentPolicy.DataCategory, StringComparison.OrdinalIgnoreCase));

                if (existing is null)
                {
                    discoveredPolicies.Add(new DiscoveredResidencyPolicy(
                        fluentPolicy.DataCategory,
                        fluentPolicy.AllowedRegions.Select(r => r.Code).ToList(),
                        fluentPolicy.RequireAdequacyDecision,
                        fluentPolicy.AllowedTransferBases.ToList(),
                        "FluentConfiguration"));
                }
            }
        }

        if (discoveredPolicies.Count == 0)
        {
            _logger.LogDebug(
                "Data residency auto-registration completed: 0 policies found in {AssemblyCount} assemblies",
                _descriptor.Assemblies.Count);
            return;
        }

        var policiesCreated = await CreatePoliciesAsync(discoveredPolicies, cancellationToken)
            .ConfigureAwait(false);

        _logger.LogInformation(
            "Data residency auto-registration completed: {PoliciesCreated} policies created from {AssemblyCount} assemblies",
            policiesCreated, _descriptor.Assemblies.Count);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>
    /// Scans assemblies for types decorated with <see cref="DataResidencyAttribute"/>
    /// and collects unique residency policy descriptors.
    /// </summary>
    private List<DiscoveredResidencyPolicy> DiscoverResidencyPolicies(IReadOnlyList<Assembly> assemblies)
    {
        var discovered = new Dictionary<string, DiscoveredResidencyPolicy>(StringComparer.OrdinalIgnoreCase);

        foreach (var assembly in assemblies)
        {
            foreach (var type in assembly.GetTypes())
            {
                var attr = type.GetCustomAttribute<DataResidencyAttribute>();
                if (attr is null)
                {
                    continue;
                }

                var dataCategory = attr.DataCategory ?? type.Name;
                var entityTypeName = type.FullName ?? type.Name;

                if (!discovered.ContainsKey(dataCategory))
                {
                    // Keep region codes as strings for the ES service API
                    var allowedRegionCodes = attr.AllowedRegionCodes.ToList();

                    discovered[dataCategory] = new DiscoveredResidencyPolicy(
                        dataCategory,
                        allowedRegionCodes,
                        attr.RequireAdequacyDecision,
                        AllowedTransferBases: [],
                        entityTypeName);

                    _logger.LogDebug(
                        "Discovered data residency policy for '{EntityType}': category='{DataCategory}', "
                        + "regions={RegionCount}, requireAdequacy={RequireAdequacy}",
                        entityTypeName, dataCategory, allowedRegionCodes.Count, attr.RequireAdequacyDecision);
                }
            }
        }

        return [.. discovered.Values];
    }

    /// <summary>
    /// Creates residency policies via the service for discovered data categories
    /// that don't already have policies.
    /// </summary>
    private async Task<int> CreatePoliciesAsync(
        List<DiscoveredResidencyPolicy> discoveredPolicies,
        CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var policyService = scope.ServiceProvider.GetRequiredService<IResidencyPolicyService>();
        var policiesCreated = 0;

        foreach (var discovered in discoveredPolicies)
        {
            var created = await SeedPolicyAsync(
                policyService,
                discovered.DataCategory,
                discovered.AllowedRegionCodes,
                discovered.RequireAdequacyDecision,
                discovered.AllowedTransferBases,
                _logger,
                cancellationToken)
                .ConfigureAwait(false);

            policiesCreated += created ? 1 : 0;
        }

        return policiesCreated;
    }

    /// <summary>
    /// Creates one startup policy when the category has none. Only a
    /// <see cref="DataResidencyErrors.PolicyNotFoundCode"/> answer of the lookup means "none": any
    /// other error leaves the store untouched, so a refused or failed lookup never adds a duplicate
    /// (#5326). Startup runs without a tenant, so in an application that requires tenant context
    /// nothing is seeded and each tenant's policy is created explicitly.
    /// </summary>
    /// <returns><c>true</c> when a policy was created.</returns>
    internal static async Task<bool> SeedPolicyAsync(
        IResidencyPolicyService policyService,
        string dataCategory,
        IReadOnlyList<string> allowedRegionCodes,
        bool requireAdequacyDecision,
        IReadOnlyList<TransferLegalBasis> allowedTransferBases,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(policyService);
        ArgumentException.ThrowIfNullOrWhiteSpace(dataCategory);
        ArgumentNullException.ThrowIfNull(allowedRegionCodes);
        ArgumentNullException.ThrowIfNull(allowedTransferBases);
        ArgumentNullException.ThrowIfNull(logger);

        try
        {
            var existing = await policyService
                .GetPolicyByCategoryAsync(dataCategory, cancellationToken)
                .ConfigureAwait(false);

            if (existing.IsRight)
            {
                logger.LogDebug(
                    "Residency policy already exists for data category '{DataCategory}', skipping", dataCategory);
                return false;
            }

            var lookupCode = CodeOf((EncinaError)existing);
            if (lookupCode != DataResidencyErrors.PolicyNotFoundCode)
            {
                LogNotSeeded(logger, dataCategory, lookupCode);
                return false;
            }

            var created = await policyService.CreatePolicyAsync(
                dataCategory: dataCategory,
                allowedRegionCodes: allowedRegionCodes,
                requireAdequacyDecision: requireAdequacyDecision,
                allowedTransferBases: allowedTransferBases,
                cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            created.IfLeft(error => LogNotSeeded(logger, dataCategory, CodeOf(error)));
            return created.IsRight;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.ResidencySeedingThrew(dataCategory, ex.ForLogging());
            return false;
        }
    }

    private static string CodeOf(EncinaError error) => error.GetCode().IfNone("encina.unknown");

    private static void LogNotSeeded(ILogger logger, string dataCategory, string errorCode)
    {
        if (errorCode == DataResidencyErrors.TenantRequiredCode)
        {
            logger.ResidencySeedingSkippedNoTenant(dataCategory);
        }
        else
        {
            logger.ResidencySeedingFailed(dataCategory, errorCode);
        }
    }

    /// <summary>
    /// Internal descriptor for a residency policy discovered from attributes.
    /// </summary>
    private sealed record DiscoveredResidencyPolicy(
        string DataCategory,
        IReadOnlyList<string> AllowedRegionCodes,
        bool RequireAdequacyDecision,
        IReadOnlyList<TransferLegalBasis> AllowedTransferBases,
        string SourceEntityType);
}
