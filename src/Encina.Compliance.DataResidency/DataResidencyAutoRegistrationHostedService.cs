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
    private const string FluentSource = DataResidencyFluentPolicyReconciler.FluentSource;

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
        var discoveredPolicies = CollectPolicies();
        if (discoveredPolicies.Count == 0)
        {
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
    /// Collects the policies to seed from attributes and fluent configuration; empty when there is nothing to seed.
    /// </summary>
    private List<DiscoveredResidencyPolicy> CollectPolicies()
    {
        if (!HasAttributeWork() && !HasFluentWork())
        {
            _logger.LogDebug("Data residency auto-registration skipped: no assemblies to scan and no fluent policies");
            return [];
        }

        // Fluent policies are reconciled first (the rule the fluent-only service applies too), so a
        // category whose fluent declarations disagree is excluded from the attribute scan as well.
        var (fluentPolicies, conflicted) = DataResidencyFluentPolicyReconciler.Reconcile(
            _fluentDescriptor?.Policies ?? [], _logger);
        var discoveredPolicies = DiscoverResidencyPolicies(conflicted);

        // Merge fluent-configured policies
        MergeFluentPolicies(fluentPolicies, discoveredPolicies, conflicted);
        DropCategoriesWithoutRegions(discoveredPolicies);

        if (discoveredPolicies.Count == 0)
        {
            _logger.LogDebug(
                "Data residency auto-registration completed: 0 policies found in {AssemblyCount} assemblies",
                _descriptor.Assemblies.Count);
        }

        return discoveredPolicies;
    }

    private bool HasAttributeWork() => _options.AutoRegisterFromAttributes && _descriptor.Assemblies.Count > 0;

    private bool HasFluentWork() => _fluentDescriptor is { Policies.Count: > 0 };

    /// <summary>
    /// Adds the fluent-configured policies whose category was not discovered from attributes.
    /// A category left unseeded because of a conflict stays unseeded (fail closed).
    /// </summary>
    private void MergeFluentPolicies(
        List<DataResidencyFluentPolicyEntry> fluentPolicies,
        List<DiscoveredResidencyPolicy> discoveredPolicies,
        HashSet<string> conflicted)
    {
        foreach (var fluentPolicy in fluentPolicies)
        {
            if (!conflicted.Contains(fluentPolicy.DataCategory))
            {
                MergeFluentPolicy(fluentPolicy, discoveredPolicies, conflicted);
            }
        }
    }

    private void MergeFluentPolicy(
        DataResidencyFluentPolicyEntry fluentPolicy,
        List<DiscoveredResidencyPolicy> discoveredPolicies,
        HashSet<string> conflicted)
    {
        var fluentRegionCodes = fluentPolicy.AllowedRegions.Select(r => r.Code).ToList();
        var attributeIndex = discoveredPolicies.FindIndex(p =>
            string.Equals(p.DataCategory, fluentPolicy.DataCategory, StringComparison.OrdinalIgnoreCase));

        if (attributeIndex < 0)
        {
            discoveredPolicies.Add(new DiscoveredResidencyPolicy(
                fluentPolicy.DataCategory,
                fluentRegionCodes,
                fluentPolicy.RequireAdequacyDecision,
                fluentPolicy.AllowedTransferBases.ToList(),
                FluentSource));
            return;
        }

        var fromAttribute = discoveredPolicies[attributeIndex];
        if (!SameDeclaration(fromAttribute, fluentRegionCodes, fluentPolicy.RequireAdequacyDecision))
        {
            // Fail closed: seeding either declaration would silently drop the other, and an attribute
            // policy seeded with fewer regions (or none, which means "all allowed") weakens the fluent one.
            discoveredPolicies.RemoveAt(attributeIndex);
            conflicted.Add(fluentPolicy.DataCategory);
            _logger.ResidencyCategoryConflict(
                fluentPolicy.DataCategory, fromAttribute.SourceEntityType, FluentSource);
            return;
        }

        // Both declarations agree: keep the fluent transfer bases, which the attribute cannot express.
        discoveredPolicies[attributeIndex] = fromAttribute with
        {
            AllowedTransferBases = [.. fluentPolicy.AllowedTransferBases],
        };
    }

    /// <summary>
    /// Removes the categories that declare no allowed region: an empty list reads as "all regions
    /// allowed" in <c>IsAllowedAsync</c>, so seeding it would open the category instead of closing it.
    /// </summary>
    private void DropCategoriesWithoutRegions(List<DiscoveredResidencyPolicy> discoveredPolicies)
    {
        foreach (var policy in discoveredPolicies.Where(p => p.AllowedRegionCodes.Count == 0).ToList())
        {
            discoveredPolicies.Remove(policy);
            _logger.ResidencyCategoryWithoutRegions(policy.DataCategory, policy.SourceEntityType);
        }
    }

    /// <summary>
    /// Scans assemblies for types decorated with <see cref="DataResidencyAttribute"/>
    /// and collects unique residency policy descriptors.
    /// </summary>
    private List<DiscoveredResidencyPolicy> DiscoverResidencyPolicies(HashSet<string> conflicted)
    {
        var discovered = new Dictionary<string, DiscoveredResidencyPolicy>(StringComparer.OrdinalIgnoreCase);
        IReadOnlyList<Assembly> assemblies = HasAttributeWork() ? _descriptor.Assemblies : [];

        var attributed = assemblies
            .SelectMany(a => a.GetTypes())
            .Select(t => (Type: t, Attribute: t.GetCustomAttribute<DataResidencyAttribute>()))
            .Where(x => x.Attribute is not null);

        foreach (var (type, attr) in attributed)
        {
            RecordDeclaration(type, attr!, discovered, conflicted);
        }

        return [.. discovered.Values];
    }

    private void RecordDeclaration(
        Type type,
        DataResidencyAttribute attr,
        Dictionary<string, DiscoveredResidencyPolicy> discovered,
        HashSet<string> conflicted)
    {
        var dataCategory = DataResidencyCategoryResolver.Resolve(type);
        var entityTypeName = type.FullName ?? type.Name;

        if (conflicted.Contains(dataCategory))
        {
            return;
        }

        // Keep region codes as strings for the ES service API
        var allowedRegionCodes = attr.AllowedRegionCodes.ToList();

        if (!discovered.TryGetValue(dataCategory, out var first))
        {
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
        else if (!SameDeclaration(first, allowedRegionCodes, attr.RequireAdequacyDecision))
        {
            // Fail closed: two types share a category but declare different regions or adequacy,
            // so neither declaration can be chosen over the other; the category is not seeded.
            discovered.Remove(dataCategory);
            conflicted.Add(dataCategory);

            _logger.ResidencyCategoryConflict(dataCategory, first.SourceEntityType, entityTypeName);
        }
    }

    private static bool SameDeclaration(
        DiscoveredResidencyPolicy first,
        List<string> allowedRegionCodes,
        bool requireAdequacyDecision) =>
        first.RequireAdequacyDecision == requireAdequacyDecision
        && first.AllowedRegionCodes.ToHashSet(StringComparer.OrdinalIgnoreCase)
            .SetEquals(allowedRegionCodes);

    /// <summary>
    /// Creates residency policies via the service for discovered data categories
    /// that don't already have policies.
    /// </summary>
    private async Task<int> CreatePoliciesAsync(
        List<DiscoveredResidencyPolicy> discoveredPolicies,
        CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();

        // Startup policies are tenantless (the precedent of every other compliance module's startup
        // seeding). A tenant-scoped lookup would never find a tenantless policy, so under an ambient
        // tenant each start would create another one: nothing is seeded instead.
        if (HasAmbientTenant(scope.ServiceProvider, _logger))
        {
            return 0;
        }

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
    /// Whether the startup scope carries an ambient tenant, which makes startup seeding skip (logged):
    /// startup policies are tenantless, and a tenant-scoped lookup never finds a tenantless policy.
    /// </summary>
    internal static bool HasAmbientTenant(IServiceProvider scopeServices, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(scopeServices);
        ArgumentNullException.ThrowIfNull(logger);

        var ambientTenant = scopeServices.GetService<IRequestContextAccessor>()?.RequestContext?.TenantId;
        if (string.IsNullOrEmpty(ambientTenant))
        {
            return false;
        }

        logger.ResidencySeedingSkippedAmbientTenant();
        return true;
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
                cancellationToken.ThrowIfCancellationRequested();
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

            if (created.IsLeft)
            {
                cancellationToken.ThrowIfCancellationRequested();
                created.IfLeft(error => LogNotSeeded(logger, dataCategory, CodeOf(error)));
            }

            return created.IsRight;
        }
        catch (Exception ex) when (!(ex is OperationCanceledException && cancellationToken.IsCancellationRequested))
        {
            // Cancellation of the stopping token propagates; a timeout-style cancellation that did not
            // come from the token is a failure of this category and is logged like any other.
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
