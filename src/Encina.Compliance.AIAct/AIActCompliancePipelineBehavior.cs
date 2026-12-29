using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Reflection;

using Encina.Compliance.AIAct.Abstractions;
using Encina.Compliance.AIAct.Attributes;
using Encina.Compliance.AIAct.Diagnostics;
using Encina.Compliance.AIAct.Model;

using LanguageExt;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using static LanguageExt.Prelude;

namespace Encina.Compliance.AIAct;

/// <summary>
/// Pipeline behavior that enforces EU AI Act compliance requirements declared via attributes.
/// </summary>
/// <typeparam name="TRequest">The request type.</typeparam>
/// <typeparam name="TResponse">The response type.</typeparam>
/// <remarks>
/// <para>
/// This behavior inspects the request type for AI Act-related attributes and enforces
/// compliance checks before the request is handled:
/// </para>
/// <list type="number">
/// <item><description>Detects <see cref="HighRiskAIAttribute"/>, <see cref="RequireHumanOversightAttribute"/>, and <see cref="AITransparencyAttribute"/>.</description></item>
/// <item><description>Resolves the AI system identifier from attributes or explicit parameter.</description></item>
/// <item><description>Runs the <see cref="IAIActComplianceValidator"/> for risk classification and compliance checks.</description></item>
/// <item><description>Blocks every prohibited practice declared on a registered AI system (Art. 5).</description></item>
/// <item><description>Refuses a request that requires human oversight (Art. 14) unless a registered
/// <see cref="IHumanOversightGate"/> approves it.</description></item>
/// <item><description>Logs transparency obligations (Art. 13, Art. 50).</description></item>
/// </list>
/// <para>
/// <b>Human oversight (Art. 14):</b> when the compliance result has
/// <see cref="AIActComplianceResult.RequiresHumanOversight"/>, or the request type carries
/// <see cref="RequireHumanOversightAttribute"/>, <see cref="AIActEnforcementMode.Block"/> runs the
/// request only when the gate returns <c>Right</c>. With no gate registered it is refused with
/// <see cref="AIActErrors.HumanOversightNotConfiguredCode"/>.
/// <see cref="AIActEnforcementMode.Warn"/> lets the request run without calling the gate and logs it at Warning
/// with <see cref="AIActErrors.HumanOversightRequiredCode"/>.
/// </para>
/// <para>
/// <b>Known limitation (issue #5408):</b> the default validator treats a <c>Left</c> from
/// <see cref="IHumanOversightEnforcer.RequiresHumanReviewAsync{TRequest}"/> (a custom enforcer) as "review not
/// required". Until that is fixed, such a failed lookup does not stop the request when the system is not high risk
/// and the request type does not carry <see cref="RequireHumanOversightAttribute"/>.
/// </para>
/// <para>
/// <b>Transparency (Art. 13, Art. 50) is informational:</b> it is a disclosure duty at the point of interaction,
/// not a precondition of the operation, so it is logged and never refuses a request.
/// </para>
/// <para>
/// The behavior supports three enforcement modes via <see cref="AIActOptions.EnforcementMode"/>:
/// <see cref="AIActEnforcementMode.Block"/> blocks non-compliant requests,
/// <see cref="AIActEnforcementMode.Warn"/> logs warnings but allows processing,
/// <see cref="AIActEnforcementMode.Disabled"/> skips all checks.
/// </para>
/// <para>
/// <b>Important:</b> A prohibited practice (Art. 5) is blocked when it is declared on a registered AI
/// system that the request resolves to, in <see cref="AIActEnforcementMode.Block"/> and
/// <see cref="AIActEnforcementMode.Warn"/> mode alike; <see cref="AIActEnforcementMode.Warn"/> relaxes
/// the other violations. Nothing is detected in <see cref="AIActEnforcementMode.Disabled"/> mode, for a
/// request with no AI Act attribute, for a request whose system id cannot be resolved, or for a system
/// that is not registered.
/// </para>
/// <para>
/// <b>Observability:</b> Emits OpenTelemetry traces via <c>Encina.Compliance.AIAct</c> ActivitySource,
/// metrics via <c>Encina.Compliance.AIAct</c> Meter, and structured log messages via
/// <c>LoggerMessage.Define</c> (EventIds 9500-9510).
/// </para>
/// </remarks>
public sealed class AIActCompliancePipelineBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private static readonly ConcurrentDictionary<Type, AIActAttributeInfo?> AttributeCache = new();

    private readonly IAIActComplianceValidator _validator;
    private readonly AIActOptions _options;
    private readonly ILogger<AIActCompliancePipelineBehavior<TRequest, TResponse>> _logger;
    private readonly IHumanOversightGate? _oversightGate;

    /// <summary>
    /// Initializes a new instance of the <see cref="AIActCompliancePipelineBehavior{TRequest, TResponse}"/> class.
    /// </summary>
    /// <param name="validator">The AI Act compliance validator.</param>
    /// <param name="options">AI Act configuration options.</param>
    /// <param name="logger">Logger for structured compliance logging.</param>
    /// <param name="oversightGate">
    /// The application's human oversight mechanism, or <c>null</c> when none is registered; a request that
    /// requires oversight is then refused in <see cref="AIActEnforcementMode.Block"/>.
    /// </param>
    public AIActCompliancePipelineBehavior(
        IAIActComplianceValidator validator,
        IOptions<AIActOptions> options,
        ILogger<AIActCompliancePipelineBehavior<TRequest, TResponse>> logger,
        IHumanOversightGate? oversightGate = null)
    {
        ArgumentNullException.ThrowIfNull(validator);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        _validator = validator;
        _options = options.Value;
        _logger = logger;
        _oversightGate = oversightGate;
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, TResponse>> Handle(
        TRequest request,
        IRequestContext context,
        RequestHandlerCallback<TResponse> nextStep,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);

        return await DispatchAsync(request, context, nextStep, cancellationToken).ConfigureAwait(false);
    }

    private ValueTask<Either<EncinaError, TResponse>> DispatchAsync(
        TRequest request,
        IRequestContext context,
        RequestHandlerCallback<TResponse> nextStep,
        CancellationToken cancellationToken)
    {
        var requestType = typeof(TRequest);
        var requestTypeName = requestType.Name;

        // Step 1: Disabled mode — no-op
        if (_options.EnforcementMode == AIActEnforcementMode.Disabled)
        {
            _logger.PipelineDisabled(requestTypeName);
            return nextStep();
        }

        // Step 2: Check for AI Act attributes (cached)
        var attrInfo = AttributeCache.GetOrAdd(requestType, static type => ResolveAttributeInfo(type));

        // No AI Act attributes — skip entirely (zero overhead for non-AI requests)
        if (attrInfo is null)
        {
            _logger.ComplianceCheckSkipped(requestTypeName);
            AIActDiagnostics.ComplianceCheckSkipped.Add(1, new TagList
            {
                { AIActDiagnostics.TagRequestType, requestTypeName }
            });
            return nextStep();
        }

        return RunCheckAsync(request, context, attrInfo, requestType, nextStep, cancellationToken);
    }

    private async ValueTask<Either<EncinaError, TResponse>> RunCheckAsync(
        TRequest request,
        IRequestContext context,
        AIActAttributeInfo attrInfo,
        Type requestType,
        RequestHandlerCallback<TResponse> nextStep,
        CancellationToken cancellationToken)
    {
        var requestTypeName = requestType.Name;

        // Step 3: Start timing and activity span
        var startTimestamp = Stopwatch.GetTimestamp();
        var enforcementModeName = _options.EnforcementMode.ToString();
        using var activity = AIActDiagnostics.StartComplianceCheck(requestTypeName, enforcementModeName);

        var resolvedSystemId = attrInfo.SystemId ?? "auto";
        _logger.ComplianceCheckStarted(requestTypeName, resolvedSystemId);

        // Step 4: Run compliance validation
        var validationResult = await _validator
            .ValidateAsync(request, attrInfo.SystemId, cancellationToken)
            .ConfigureAwait(false);

        var check = new CheckContext(activity, startTimestamp, requestType, requestTypeName);

        if (TryBlock(validationResult, check, out var blocked, out var compliance))
        {
            return blocked;
        }

        // [RequireHumanOversight] holds the request even when the validator's result does not ask for it
        // (no system id to resolve, or a failed review lookup).
        if (attrInfo.RequireHumanOversight is not null)
        {
            compliance = compliance! with { RequiresHumanOversight = true };
        }

        // Steps 7 and 8: Human oversight (Art. 14) and transparency (Art. 13, Art. 50) obligations
        LogObligations(compliance!, requestTypeName);

        if (compliance!.RequiresHumanOversight)
        {
            var oversight = await EnforceOversightAsync(
                    request, context, attrInfo, compliance, check, cancellationToken)
                .ConfigureAwait(false);

            // Only Right approves: a gate that returns neither side never lets the handler run.
            if (!oversight.IsRight)
            {
                return Left<EncinaError, TResponse>((EncinaError)oversight);
            }
        }

        // Step 9: Record success and proceed
        RecordPassed(activity, startTimestamp, requestTypeName, compliance!.RiskLevel.ToString());
        return await nextStep().ConfigureAwait(false);
    }

    private bool TryBlock(
        Either<EncinaError, AIActComplianceResult> validationResult,
        CheckContext check,
        out Either<EncinaError, TResponse> blocked,
        out AIActComplianceResult? compliance)
    {
        blocked = default;
        compliance = null;

        // Handle validator errors
        if (validationResult.IsLeft)
        {
            blocked = HandleValidatorError((EncinaError)validationResult, check);
            return true;
        }

        compliance = (AIActComplianceResult)validationResult;
        AIActDiagnostics.SetSystemId(check.Activity, compliance.SystemId);
        AIActDiagnostics.SetRiskLevel(check.Activity, compliance.RiskLevel.ToString());

        // Step 5: A prohibited practice declared on the system is blocked in Block and Warn mode alike (Art. 5)
        if (compliance.IsProhibited)
        {
            blocked = BlockProhibited(compliance, check);
            return true;
        }

        // Step 6: Check for violations in Block vs Warn mode
        return TryBlockOnViolations(compliance, check, out blocked);
    }

    private static AIActAttributeInfo? ResolveAttributeInfo(Type type)
    {
        var highRisk = type.GetCustomAttribute<HighRiskAIAttribute>();
        var oversight = type.GetCustomAttribute<RequireHumanOversightAttribute>();
        var transparency = type.GetCustomAttribute<AITransparencyAttribute>();

        if (highRisk is null && oversight is null && transparency is null)
        {
            return null;
        }

        return new AIActAttributeInfo(highRisk, oversight, transparency, ResolveSystemId(highRisk, oversight));
    }

    private static string? ResolveSystemId(HighRiskAIAttribute? highRisk, RequireHumanOversightAttribute? oversight)
        => highRisk?.SystemId ?? oversight?.SystemId;

    private Either<EncinaError, TResponse> HandleValidatorError(EncinaError innerError, CheckContext check)
    {
        var validatorError = AIActErrors.ValidatorError(check.RequestType, innerError);
        _logger.ValidatorError(check.RequestTypeName, innerError.GetCode().IfNone("encina.unknown"));
        RecordFailed(check.Activity, check.StartTimestamp, check.RequestTypeName, AIActErrors.ValidatorErrorCode);
        return Left<EncinaError, TResponse>(validatorError);
    }

    private Either<EncinaError, TResponse> BlockProhibited(AIActComplianceResult compliance, CheckContext check)
    {
        var error = AIActErrors.ProhibitedUse(check.RequestType, compliance.SystemId, compliance.Violations);
        var violationsSummary = string.Join("; ", compliance.Violations);
        _logger.ProhibitedUseBlocked(check.RequestTypeName, compliance.SystemId, violationsSummary);
        AIActDiagnostics.ProhibitedUseBlocked.Add(1, new TagList
        {
            { AIActDiagnostics.TagRequestType, check.RequestTypeName },
            { AIActDiagnostics.TagSystemId, compliance.SystemId }
        });
        RecordFailed(check.Activity, check.StartTimestamp, check.RequestTypeName, AIActErrors.ProhibitedUseCode);
        return Left<EncinaError, TResponse>(error);
    }

    private bool TryBlockOnViolations(
        AIActComplianceResult compliance,
        CheckContext check,
        out Either<EncinaError, TResponse> blocked)
    {
        blocked = default;

        if (compliance.Violations.Count == 0)
        {
            return false;
        }

        var violationsSummary = string.Join("; ", compliance.Violations);

        if (_options.EnforcementMode == AIActEnforcementMode.Block)
        {
            var error = AIActErrors.ComplianceValidationFailed(
                check.RequestType, compliance.SystemId, compliance.RiskLevel, compliance.Violations);
            _logger.ViolationsBlocked(check.RequestTypeName, compliance.SystemId, violationsSummary);
            RecordFailed(check.Activity, check.StartTimestamp, check.RequestTypeName, AIActErrors.ComplianceValidationFailedCode);
            blocked = Left<EncinaError, TResponse>(error);
            return true;
        }

        // Warn mode — log but proceed
        _logger.ViolationsWarned(check.RequestTypeName, compliance.SystemId, violationsSummary);
        return false;
    }

    private async ValueTask<Either<EncinaError, Unit>> EnforceOversightAsync(
        TRequest request,
        IRequestContext context,
        AIActAttributeInfo attrInfo,
        AIActComplianceResult compliance,
        CheckContext check,
        CancellationToken cancellationToken)
    {
        // Warn mode lets the request run and logs it at Warning.
        if (_options.EnforcementMode == AIActEnforcementMode.Warn)
        {
            _logger.ViolationsWarned(check.RequestTypeName, compliance.SystemId, AIActErrors.HumanOversightRequiredCode);
            return unit;
        }

        var outcome = _oversightGate is null
            ? Left<EncinaError, Unit>(AIActErrors.HumanOversightNotConfigured(check.RequestType, compliance.SystemId))
            : await _oversightGate
                .EnsureApprovedAsync(
                    new HumanOversightGateContext
                    {
                        Request = request,
                        SystemId = compliance.SystemId,
                        RequestTypeName = check.RequestType.FullName ?? check.RequestTypeName,
                        CorrelationId = context.CorrelationId,
                        Reason = attrInfo.RequireHumanOversight?.Reason
                    },
                    cancellationToken)
                .ConfigureAwait(false);

        return outcome.MapLeft(error => RecordOversightRefusal(error, compliance.SystemId, check));
    }

    private EncinaError RecordOversightRefusal(EncinaError error, string systemId, CheckContext check)
    {
        var code = error.GetCode().IfNone("encina.unknown");
        _logger.ViolationsBlocked(check.RequestTypeName, systemId, code);
        RecordFailed(check.Activity, check.StartTimestamp, check.RequestTypeName, code);
        return error;
    }

    private void LogObligations(AIActComplianceResult compliance, string requestTypeName)
    {
        if (compliance.RequiresHumanOversight)
        {
            _logger.HumanOversightRequired(requestTypeName, compliance.SystemId);
        }

        if (compliance.RequiresTransparency)
        {
            _logger.TransparencyObligation(requestTypeName, compliance.SystemId);
        }
    }

    private void RecordPassed(Activity? activity, long startTimestamp, string requestTypeName, string riskLevel)
    {
        var elapsed = Stopwatch.GetElapsedTime(startTimestamp);
        var tags = new TagList
        {
            { AIActDiagnostics.TagRequestType, requestTypeName }
        };

        AIActDiagnostics.ComplianceCheckTotal.Add(1, tags);
        AIActDiagnostics.ComplianceCheckPassed.Add(1, tags);
        AIActDiagnostics.ComplianceCheckDuration.Record(elapsed.TotalMilliseconds, tags);
        AIActDiagnostics.RecordPassed(activity);
        _logger.ComplianceCheckPassed(requestTypeName, riskLevel);
    }

    private void RecordFailed(Activity? activity, long startTimestamp, string requestTypeName, string failureReason)
    {
        var elapsed = Stopwatch.GetElapsedTime(startTimestamp);
        var tags = new TagList
        {
            { AIActDiagnostics.TagRequestType, requestTypeName },
            { AIActDiagnostics.TagFailureReason, failureReason }
        };

        AIActDiagnostics.ComplianceCheckTotal.Add(1, tags);
        AIActDiagnostics.ComplianceCheckFailed.Add(1, tags);
        AIActDiagnostics.ComplianceCheckDuration.Record(elapsed.TotalMilliseconds, tags);
        AIActDiagnostics.RecordFailed(activity, failureReason);
        _logger.ComplianceCheckFailed(requestTypeName, "", failureReason);
    }

    private readonly record struct CheckContext(
        Activity? Activity,
        long StartTimestamp,
        Type RequestType,
        string RequestTypeName);

    /// <summary>
    /// Cached AI Act attribute information for a request type.
    /// </summary>
    private sealed record AIActAttributeInfo(
        HighRiskAIAttribute? HighRisk,
        RequireHumanOversightAttribute? RequireHumanOversight,
        AITransparencyAttribute? Transparency,
        string? SystemId);
}
