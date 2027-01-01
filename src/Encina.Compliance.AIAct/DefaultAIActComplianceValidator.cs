using System.Reflection;

using Encina.Compliance.AIAct.Abstractions;
using Encina.Compliance.AIAct.Attributes;
using Encina.Compliance.AIAct.Model;

using LanguageExt;

using static LanguageExt.Prelude;

namespace Encina.Compliance.AIAct;

/// <summary>
/// Default implementation of <see cref="IAIActComplianceValidator"/> that orchestrates
/// compliance checks across the classifier, human oversight enforcer, and system registry.
/// </summary>
/// <remarks>
/// <para>
/// This is the main entry point invoked by the <c>AIActCompliancePipelineBehavior</c>.
/// The validation flow for each request is:
/// </para>
/// <list type="number">
/// <item>Resolve the system ID from the parameter or request attributes</item>
/// <item>Classify the system's risk level (Art. 6, Annex III)</item>
/// <item>Check for prohibited practices (Art. 5)</item>
/// <item>Verify human oversight requirements (Art. 14)</item>
/// <item>Assess transparency obligations (Art. 13, Art. 50)</item>
/// </list>
/// <para>
/// When no AI system can be resolved for the request (no system ID and no system-ID-bearing
/// attribute), the validator returns a minimal-risk compliance result with no violations.
/// </para>
/// <para>
/// A <c>Left</c> from the classifier or from <see cref="IHumanOversightEnforcer"/> is returned as the
/// result of the validation: a compliance question that cannot be answered is not answered with "no".
/// The enforcer is not asked about a prohibited system, whose result already denies the request.
/// </para>
/// <para>
/// When a system ID is resolved but is not registered in <see cref="IAISystemRegistry"/>, the system
/// cannot be classified and is treated as high risk: the result carries
/// <see cref="AIRiskLevel.HighRisk"/>, requires human oversight and transparency, is not marked
/// prohibited, and holds one violation naming the system. The validator itself does not enforce;
/// the pipeline behavior denies such a request in <see cref="AIActEnforcementMode.Block"/> and logs a
/// warning in <see cref="AIActEnforcementMode.Warn"/>, which is the explicit staged path for
/// systems that are not registered yet.
/// </para>
/// </remarks>
public sealed class DefaultAIActComplianceValidator : IAIActComplianceValidator
{
    private readonly IAIActClassifier _classifier;
    private readonly IAISystemRegistry _registry;
    private readonly IHumanOversightEnforcer _oversightEnforcer;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Initialises a new instance of <see cref="DefaultAIActComplianceValidator"/>.
    /// </summary>
    /// <param name="classifier">The AI Act classifier for risk evaluation.</param>
    /// <param name="registry">The AI system registry for metadata lookup.</param>
    /// <param name="oversightEnforcer">The human oversight enforcer for review checks.</param>
    /// <param name="timeProvider">Time provider for timestamps.</param>
    public DefaultAIActComplianceValidator(
        IAIActClassifier classifier,
        IAISystemRegistry registry,
        IHumanOversightEnforcer oversightEnforcer,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(classifier);
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(oversightEnforcer);
        ArgumentNullException.ThrowIfNull(timeProvider);
        _classifier = classifier;
        _registry = registry;
        _oversightEnforcer = oversightEnforcer;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, AIActComplianceResult>> ValidateAsync<TRequest>(
        TRequest request,
        string? systemId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var resolvedSystemId = ResolveSystemId<TRequest>(systemId);

        if (resolvedSystemId is null)
        {
            return NoSystemResult<TRequest>();
        }

        if (!_registry.IsRegistered(resolvedSystemId))
        {
            return UnregisteredSystemResult(resolvedSystemId);
        }

        var complianceResult = await _classifier.EvaluateComplianceAsync(resolvedSystemId, cancellationToken);

        return await complianceResult.MatchAsync(
            RightAsync: compliance => ApplyRequestObligationsAsync(request, compliance, cancellationToken),
            Left: error => error);
    }

    // Fails closed (#5408): an oversight lookup that cannot be answered is returned to the caller.
    // A prohibited system is not asked about: it is denied anyway (Art. 5), and a failed lookup
    // must not replace that denial with a validator error.
    private async Task<Either<EncinaError, AIActComplianceResult>> ApplyRequestObligationsAsync<TRequest>(
        TRequest request,
        AIActComplianceResult compliance,
        CancellationToken cancellationToken)
    {
        // Without the enforcer, [RequireHumanOversight] still marks the result.
        var oversightResult = compliance.IsProhibited
            ? Right<EncinaError, bool>(typeof(TRequest).IsDefined(typeof(RequireHumanOversightAttribute), inherit: true))
            : await _oversightEnforcer.RequiresHumanReviewAsync(request, cancellationToken);
        var transparencyAttr = typeof(TRequest).GetCustomAttribute<AITransparencyAttribute>();

        return oversightResult.Map(reviewRequired => compliance with
        {
            RequiresHumanOversight = compliance.RequiresHumanOversight || reviewRequired,
            RequiresTransparency = compliance.RequiresTransparency || transparencyAttr is not null,
            Violations = compliance.Violations.ToList().AsReadOnly()
        });
    }

    private AIActComplianceResult NoSystemResult<TRequest>() => new()
    {
        SystemId = typeof(TRequest).FullName ?? typeof(TRequest).Name,
        RiskLevel = AIRiskLevel.MinimalRisk,
        IsProhibited = false,
        RequiresHumanOversight = false,
        RequiresTransparency = false,
        EvaluatedAtUtc = _timeProvider.GetUtcNow()
    };

    private AIActComplianceResult UnregisteredSystemResult(string systemId) => new()
    {
        SystemId = systemId,
        RiskLevel = AIRiskLevel.HighRisk,
        IsProhibited = false,
        RequiresHumanOversight = true,
        RequiresTransparency = true,
        Violations = [$"AI system '{systemId}' is not registered in the AI system registry and cannot be classified; it is treated as high risk."],
        EvaluatedAtUtc = _timeProvider.GetUtcNow()
    };

    private static string? ResolveSystemId<TRequest>(string? explicitSystemId)
    {
        if (explicitSystemId is not null)
        {
            return explicitSystemId;
        }

        var requestType = typeof(TRequest);

        var highRiskAttr = requestType.GetCustomAttribute<HighRiskAIAttribute>();
        if (highRiskAttr?.SystemId is not null)
        {
            return highRiskAttr.SystemId;
        }

        var oversightAttr = requestType.GetCustomAttribute<RequireHumanOversightAttribute>();
        if (oversightAttr?.SystemId is not null)
        {
            return oversightAttr.SystemId;
        }

        if (highRiskAttr is not null)
        {
            return requestType.FullName ?? requestType.Name;
        }

        return null;
    }
}
