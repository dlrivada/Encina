using Encina.Compliance.Retention.Abstractions;
using Encina.Compliance.Retention.Diagnostics;
using Encina.Compliance.Retention.Model;
using Encina.Compliance.Retention.Services;
using Encina.Diagnostics;

using LanguageExt;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Encina.Compliance.Retention;

/// <summary>
/// Hosted service that creates fluent-configured retention policies in the store at startup.
/// </summary>
/// <remarks>
/// This service is registered when auto-registration from attributes is disabled and fluent
/// policies are configured via <see cref="RetentionOptions.AddPolicy"/>.
/// When auto-registration is enabled, the <see cref="RetentionAutoRegistrationHostedService"/>
/// handles both attribute-discovered and fluent-configured policies.
/// <para>
/// When a tenant is required (multi-tenancy is in use and <see cref="RetentionOptions.RequireTenantContext"/>
/// is not <c>false</c>) nothing is looked up or created, because there is no tenant at startup; one warning
/// reports how many policies to create per tenant.
/// </para>
/// </remarks>
internal sealed class RetentionFluentPolicyHostedService : IHostedService
{
    private readonly RetentionFluentPolicyDescriptor _descriptor;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<RetentionFluentPolicyHostedService> _logger;
    private readonly RetentionOptions _options;

    public RetentionFluentPolicyHostedService(
        RetentionFluentPolicyDescriptor descriptor,
        IServiceScopeFactory scopeFactory,
        ILogger<RetentionFluentPolicyHostedService> logger,
        IOptions<RetentionOptions>? options = null)
    {
        _descriptor = descriptor;
        _scopeFactory = scopeFactory;
        _logger = logger;

        // Without options the defaults apply, which require a tenant under multi-tenancy.
        _options = options?.Value ?? new RetentionOptions();
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();

        // Evaluated before looking at the policies, so the explicit opt-out is logged at every startup.
        var skipsSeeding = RetentionTenantScope.SkipsSeeding(_options, scope.ServiceProvider, _logger);

        if (_descriptor.Policies.Count == 0)
        {
            return;
        }

        if (skipsSeeding)
        {
            // The same category configured twice is one policy to create.
            var categories = _descriptor.Policies
                .Select(p => p.DataCategory)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            _logger.RetentionSeedingSkippedUnderTenancy(
                nameof(RetentionFluentPolicyHostedService), categories.Count, string.Join(", ", categories));
            return;
        }

        var policyService = scope.ServiceProvider.GetRequiredService<IRetentionPolicyService>();
        var policiesCreated = 0;

        foreach (var descriptor in _descriptor.Policies)
        {
            if (await SeedPolicyAsync(policyService, descriptor, cancellationToken).ConfigureAwait(false))
            {
                policiesCreated++;
            }
        }

        _logger.RetentionAutoRegistrationCompleted(policiesCreated, 0);
    }

    /// <summary>Creates the policy of one fluent declaration when its category has none.</summary>
    /// <returns><see langword="true"/> when a policy was created.</returns>
    private async Task<bool> SeedPolicyAsync(
        IRetentionPolicyService policyService,
        RetentionPolicyDescriptor descriptor,
        CancellationToken cancellationToken)
    {
        try
        {
            // Check if a policy already exists for this category
            var existingResult = await policyService
                .GetPolicyByCategoryAsync(descriptor.DataCategory, cancellationToken)
                .ConfigureAwait(false);

            if (existingResult.IsRight)
            {
                _logger.RetentionPolicyAlreadyExists(descriptor.DataCategory);
                return false;
            }

            // Only the "no policy for this category" answer allows creating one; after any other
            // error it is unknown whether a policy exists, so nothing is created.
            var lookupCode = existingResult.Match(
                Right: _ => string.Empty,
                Left: error => error.GetCode().IfNone("encina.unknown"));

            if (lookupCode != RetentionErrors.NoPolicyForCategoryCode)
            {
                // The read model store reports a cancelled query as an error.
                cancellationToken.ThrowIfCancellationRequested();
                _logger.RetentionAutoRegistrationPolicyFailed(descriptor.DataCategory, lookupCode);
                return false;
            }

            // Create the policy via the event-sourced service
            var createResult = await policyService
                .CreatePolicyAsync(
                    dataCategory: descriptor.DataCategory,
                    retentionPeriod: descriptor.RetentionPeriod,
                    autoDelete: descriptor.AutoDelete,
                    policyType: RetentionPolicyType.TimeBased,
                    reason: descriptor.Reason ?? "Configured via AddPolicy() fluent API",
                    legalBasis: descriptor.LegalBasis,
                    cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            createResult.IfLeft(error =>
            {
                // The aggregate store reports a cancelled save as an error: it is the stop, not a failure.
                cancellationToken.ThrowIfCancellationRequested();
                _logger.RetentionAutoRegistrationPolicyFailed(
                    descriptor.DataCategory,
                    error.GetCode().IfNone("encina.unknown"));
            });

            return createResult.IsRight;
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            _logger.RetentionAutoRegistrationPolicyFailed(descriptor.DataCategory, ex.ForLogging());
            return false;
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

/// <summary>
/// Hosted service that logs the explicit tenancy opt-out at startup when no seeding service is registered.
/// </summary>
/// <remarks>
/// It only evaluates <see cref="RetentionTenantScope.SkipsSeeding"/> (which logs the opt-out once per options
/// instance). It creates no policy and registers no policy descriptor, so it cannot change what the seeding
/// service of another <c>AddEncinaRetention</c> call stores.
/// </remarks>
internal sealed class RetentionTenantOptOutHostedService : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<RetentionTenantOptOutHostedService> _logger;
    private readonly RetentionOptions _options;

    public RetentionTenantOptOutHostedService(
        IOptions<RetentionOptions> options,
        IServiceScopeFactory scopeFactory,
        ILogger<RetentionTenantOptOutHostedService> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(scopeFactory);
        ArgumentNullException.ThrowIfNull(logger);

        _options = options.Value;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();

        _ = RetentionTenantScope.SkipsSeeding(_options, scope.ServiceProvider, _logger);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
