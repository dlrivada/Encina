using Encina.Compliance.BreachNotification.Model;
using LanguageExt;
using Microsoft.Extensions.Logging;
using static LanguageExt.Prelude;

namespace Encina.Compliance.BreachNotification.Detection.Rules;

/// <summary>
/// Evaluates <see cref="SecurityEventType.UnauthorizedAccess"/> events to detect potential
/// unauthorized access breaches.
/// </summary>
/// <remarks>
/// <para>
/// This rule identifies unauthorized access patterns such as brute-force login attempts,
/// credential stuffing, or unauthorized API access.
/// </para>
/// <para>
/// Every submitted event of this type is reported as a potential breach to evaluate.
/// Pre-filtering belongs to the system that sees all the events and decides which to submit;
/// GDPR Art. 4(12) sets no minimum number of occurrences for a personal data breach.
/// </para>
/// </remarks>
public sealed class UnauthorizedAccessRule : IBreachDetectionRule
{
    private readonly ILogger<UnauthorizedAccessRule> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="UnauthorizedAccessRule"/> class.
    /// </summary>
    /// <param name="logger">Logger for diagnostic messages.</param>
    public UnauthorizedAccessRule(ILogger<UnauthorizedAccessRule> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    /// <inheritdoc />
    public string Name => "UnauthorizedAccess";

    /// <inheritdoc />
    public ValueTask<Either<EncinaError, Option<PotentialBreach>>> EvaluateAsync(
        SecurityEvent securityEvent,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(securityEvent);

        if (securityEvent.EventType != SecurityEventType.UnauthorizedAccess)
        {
            return ValueTask.FromResult(
                Right<EncinaError, Option<PotentialBreach>>(None));
        }

        _logger.LogDebug(
            "Evaluating unauthorized access event '{EventId}' from source '{Source}'",
            securityEvent.Id, securityEvent.Source);

        var breach = new PotentialBreach
        {
            DetectionRuleName = Name,
            Severity = BreachSeverity.High,
            Description = $"Unauthorized access detected from source '{securityEvent.Source}': {securityEvent.Description}",
            SecurityEvent = securityEvent,
            DetectedAtUtc = DateTimeOffset.UtcNow,
            RecommendedActions = [
                "Review access logs for affected accounts",
                "Rotate credentials for compromised accounts",
                "Enable multi-factor authentication if not already enabled",
                "Consider temporary IP-based blocking"
            ]
        };

        return ValueTask.FromResult(
            Right<EncinaError, Option<PotentialBreach>>(Some(breach)));
    }
}
