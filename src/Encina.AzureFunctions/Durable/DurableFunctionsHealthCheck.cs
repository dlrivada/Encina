using Encina.Messaging.Health;
using Microsoft.Extensions.Options;

namespace Encina.AzureFunctions.Durable;

/// <summary>
/// Health check for Durable Functions integration.
/// </summary>
/// <remarks>
/// <para>
/// This health check validates that Durable Functions integration is properly configured.
/// Since Durable Functions relies on external storage (Azure Storage, SQL Server, etc.),
/// this check verifies configuration rather than connectivity (use dedicated storage health checks).
/// </para>
/// </remarks>
public sealed class DurableFunctionsHealthCheck : IEncinaHealthCheck
{
    private readonly DurableFunctionsOptions _options;

    /// <summary>
    /// Initializes a new instance of the <see cref="DurableFunctionsHealthCheck"/> class.
    /// </summary>
    /// <param name="options">The Durable Functions options.</param>
    public DurableFunctionsHealthCheck(IOptions<DurableFunctionsOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options.Value;
    }

    /// <inheritdoc/>
    public string Name => _options.ProviderHealthCheck.Name ?? "encina-durable-functions";

    /// <inheritdoc/>
    public IReadOnlyCollection<string> Tags => _options.ProviderHealthCheck.Tags;

    /// <inheritdoc/>
    public Task<HealthCheckResult> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        var data = BuildData();
        var issues = CollectIssues();

        if (issues.Count > 0)
        {
            data["issues"] = issues;
            return Task.FromResult(HealthCheckResult.Degraded(
                $"Durable Functions configuration has issues: {string.Join("; ", issues)}",
                data: data));
        }

        return Task.FromResult(HealthCheckResult.Healthy(
            "Durable Functions integration is configured and ready",
            data: data));
    }

    private Dictionary<string, object> BuildData()
    {
        var data = new Dictionary<string, object>
        {
            ["defaultMaxRetries"] = _options.DefaultMaxRetries,
            ["defaultFirstRetryInterval"] = _options.DefaultFirstRetryInterval.ToString(),
            ["defaultBackoffCoefficient"] = _options.DefaultBackoffCoefficient,
            ["continueCompensationOnError"] = _options.ContinueCompensationOnError
        };

        if (_options.DefaultSagaTimeout.HasValue)
        {
            data["defaultSagaTimeout"] = _options.DefaultSagaTimeout.Value.ToString();
        }

        return data;
    }

    private List<string> CollectIssues()
    {
        var issues = new List<string>();

        AddIssueIf(issues, _options.DefaultMaxRetries < 0, "DefaultMaxRetries cannot be negative");
        AddIssueIf(issues, _options.DefaultFirstRetryInterval <= TimeSpan.Zero, "DefaultFirstRetryInterval must be positive");
        AddIssueIf(issues, _options.DefaultBackoffCoefficient <= 0, "DefaultBackoffCoefficient must be positive");
        AddIssueIf(issues, _options.DefaultMaxRetryInterval <= TimeSpan.Zero, "DefaultMaxRetryInterval must be positive");
        AddIssueIf(issues, _options.DefaultSagaTimeout is { } timeout && timeout <= TimeSpan.Zero, "DefaultSagaTimeout must be positive if set");

        return issues;
    }

    private static void AddIssueIf(List<string> issues, bool condition, string issue)
    {
        if (condition)
        {
            issues.Add(issue);
        }
    }
}
