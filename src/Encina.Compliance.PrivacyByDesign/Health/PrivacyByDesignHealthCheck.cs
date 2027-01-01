using Encina.Compliance.PrivacyByDesign.Diagnostics;
using Encina.Compliance.PrivacyByDesign.Model;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Encina.Compliance.PrivacyByDesign.Health;

/// <summary>
/// Health check that verifies Privacy by Design infrastructure is properly configured.
/// </summary>
/// <remarks>
/// <para>
/// This health check verifies:
/// <list type="bullet">
/// <item><description>The Privacy by Design options are configured</description></item>
/// <item><description>The <see cref="IPrivacyByDesignValidator"/> is resolvable</description></item>
/// <item><description>The <see cref="IPurposeRegistry"/> is resolvable</description></item>
/// <item><description>The <see cref="IDataMinimizationAnalyzer"/> is resolvable</description></item>
/// </list>
/// </para>
/// <para>
/// Enable via <see cref="PrivacyByDesignOptions.AddHealthCheck"/>:
/// <code>
/// services.AddEncinaPrivacyByDesign(options =>
/// {
///     options.AddHealthCheck = true;
/// });
/// </code>
/// </para>
/// </remarks>
public sealed class PrivacyByDesignHealthCheck : IHealthCheck
{
    /// <summary>
    /// Default health check name.
    /// </summary>
    public const string DefaultName = "encina-privacy-by-design";

    private static readonly string[] DefaultTags =
        ["encina", "gdpr", "privacy-by-design", "compliance", "ready"];

    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<PrivacyByDesignHealthCheck> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="PrivacyByDesignHealthCheck"/> class.
    /// </summary>
    /// <param name="serviceProvider">The service provider used to resolve PbD services.</param>
    /// <param name="logger">The logger instance.</param>
    public PrivacyByDesignHealthCheck(
        IServiceProvider serviceProvider,
        ILogger<PrivacyByDesignHealthCheck> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    /// <summary>
    /// Gets the default tags for the Privacy by Design health check.
    /// </summary>
    internal static IEnumerable<string> Tags => DefaultTags;

    /// <inheritdoc />
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return RunChecks();
        }
        catch (Exception ex)
        {
            // Only the exception type: the health service would otherwise copy the message and the
            // exception object to the report entry.
            return Task.FromResult(HealthCheckResult.Unhealthy(
                $"Privacy by design health check failed with exception: {ex.GetType().Name}"));
        }
    }

    private Task<HealthCheckResult> RunChecks()
    {
        var data = new Dictionary<string, object>();

        using var scope = _serviceProvider.CreateScope();
        var scopedProvider = scope.ServiceProvider;

        // 1. Verify options are valid
        var options = scopedProvider.GetService<IOptions<PrivacyByDesignOptions>>()?.Value;
        if (options is null)
        {
            return Task.FromResult(HealthCheckResult.Unhealthy(
                "PrivacyByDesignOptions are not configured. "
                + "Call AddEncinaPrivacyByDesign() in DI setup."));
        }

        AddOptionsData(data, options);

        // 2. Verify validator is resolvable
        if (!TryRecordServiceType<IPrivacyByDesignValidator>(scopedProvider, data, "validatorType"))
        {
            return Task.FromResult(HealthCheckResult.Unhealthy(
                "IPrivacyByDesignValidator is not registered.",
                data: data));
        }

        // 3. Verify purpose registry is resolvable
        if (!TryRecordServiceType<IPurposeRegistry>(scopedProvider, data, "purposeRegistryType"))
        {
            return Task.FromResult(HealthCheckResult.Unhealthy(
                "IPurposeRegistry is not registered.",
                data: data));
        }

        // 4. Verify analyzer is resolvable (optional: a missing analyzer degrades the result)
        var warnings = CheckAnalyzer(scopedProvider, data);

        return Task.FromResult(BuildResult(data, warnings));
    }

    private static void AddOptionsData(Dictionary<string, object> data, PrivacyByDesignOptions options)
    {
        data["enforcementMode"] = options.EnforcementMode.ToString();
        data["privacyLevel"] = options.PrivacyLevel.ToString();
        data["minimizationScoreThreshold"] = options.MinimizationScoreThreshold;
    }

    // Resolves the service; when present, records its concrete type name under dataKey.
    private static bool TryRecordServiceType<TService>(
        IServiceProvider provider,
        Dictionary<string, object> data,
        string dataKey)
        where TService : class
    {
        var service = provider.GetService<TService>();
        if (service is null)
        {
            return false;
        }

        data[dataKey] = service.GetType().Name;
        return true;
    }

    private static List<string> CheckAnalyzer(IServiceProvider provider, Dictionary<string, object> data)
    {
        var warnings = new List<string>();

        if (!TryRecordServiceType<IDataMinimizationAnalyzer>(provider, data, "analyzerType"))
        {
            warnings.Add(
                "IDataMinimizationAnalyzer is not registered. "
                + "Data minimization analysis will not be available.");
        }

        return warnings;
    }

    private HealthCheckResult BuildResult(Dictionary<string, object> data, List<string> warnings)
    {
        var status = warnings.Count == 0 ? "Healthy" : "Degraded";
        _logger.PbDHealthCheckCompleted(status, warnings.Count);

        if (warnings.Count > 0)
        {
            data["warnings"] = warnings;
            return HealthCheckResult.Degraded(
                $"Privacy by Design infrastructure has warnings: {string.Join("; ", warnings)}",
                data: data);
        }

        return HealthCheckResult.Healthy(
            "Privacy by Design infrastructure is fully configured.",
            data: data);
    }
}
