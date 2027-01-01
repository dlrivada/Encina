using System.Diagnostics;
using System.Reflection;

using Encina.Compliance.Retention.Abstractions;
using Encina.Compliance.Retention.Diagnostics;
using Encina.Compliance.Retention.Model;
using Encina.Compliance.Retention.Services;
using Encina.Diagnostics;
using Encina.Modules;
using Encina.Tenancy;

using LanguageExt;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using static LanguageExt.Prelude;

namespace Encina.Compliance.Retention;

/// <summary>
/// Pipeline behavior that automatically tracks retention records for response
/// properties or types decorated with the <see cref="RetentionPeriodAttribute"/>.
/// </summary>
/// <typeparam name="TRequest">The request type.</typeparam>
/// <typeparam name="TResponse">The response type whose class or properties may be decorated with retention attributes.</typeparam>
/// <remarks>
/// <para>
/// Per GDPR Article 5(1)(e) (storage limitation), personal data shall be kept for no longer
/// than is necessary for the purposes for which it is processed. This behavior intercepts
/// responses after the handler has processed the request and automatically registers retention
/// records to ensure data lifecycle tracking begins at creation time.
/// </para>
/// <para>
/// The behavior scans <typeparamref name="TResponse"/> for <see cref="RetentionPeriodAttribute"/>
/// applied at class level or on individual properties. When found, a retention record is tracked
/// via <see cref="IRetentionRecordService.TrackEntityAsync"/> with a retention period resolved
/// either from the attribute or from <see cref="IRetentionPolicyService.GetRetentionPeriodAsync"/>.
/// </para>
/// <para>
/// <b>Attribute resolution:</b> Each closed generic type resolves its attribute info exactly once
/// via a <c>static readonly</c> field. This ensures zero reflection overhead on subsequent calls
/// for the same <typeparamref name="TRequest"/>/<typeparamref name="TResponse"/> pair.
/// </para>
/// <para>
/// <b>Entity ID resolution:</b> The behavior attempts to resolve the entity identifier from the
/// response by looking for a public property named <c>Id</c> or <c>EntityId</c> (case-insensitive).
/// If no suitable property is found, the behavior reports an error or warning depending on the
/// <see cref="RetentionOptions.EnforcementMode"/>.
/// </para>
/// <para>
/// The enforcement mode is controlled by <see cref="RetentionOptions.EnforcementMode"/>:
/// <see cref="RetentionEnforcementMode.Block"/> returns an error if record creation fails,
/// <see cref="RetentionEnforcementMode.Warn"/> logs a warning but returns the response,
/// <see cref="RetentionEnforcementMode.Disabled"/> skips all retention tracking entirely.
/// </para>
/// <para>
/// <b>Tenant requirement:</b> when a tenant is required (multi-tenancy is registered, or
/// <see cref="RetentionOptions.RequireTenantContext"/> is <c>true</c>) and
/// <see cref="IRequestContext.TenantId"/> is missing, a request whose response is tracked is refused with
/// <c>tenancy.tenant_required</c> before the handler runs, in both
/// <see cref="RetentionEnforcementMode.Block"/> and <see cref="RetentionEnforcementMode.Warn"/>: the
/// request never reaches its handler. <see cref="RetentionOptions.RequireTenantContext"/> set to
/// <c>false</c> opts out; in a multi-tenant application that opt-out is logged once.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// // Response type with declarative retention tracking
/// [RetentionPeriod(Years = 7, DataCategory = "financial-records",
///     Reason = "German tax law (AO section 147)")]
/// public sealed record CreateInvoiceResponse
/// {
///     public string Id { get; init; } = string.Empty;
///     public decimal Amount { get; init; }
/// }
///
/// // The pipeline behavior automatically creates a retention record
/// // when the handler returns a successful CreateInvoiceResponse.
/// </code>
/// </example>
public sealed class RetentionValidationPipelineBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    /// <summary>
    /// Static per-generic-type attribute info. Each closed generic type (e.g.,
    /// <c>RetentionValidationPipelineBehavior&lt;CreateInvoiceCommand, CreateInvoiceResponse&gt;</c>)
    /// resolves its own attribute info exactly once via the CLR's static field guarantee.
    /// </summary>
    private static readonly RetentionAttributeInfo? CachedAttributeInfo = ResolveAttributeInfo();

    private readonly IRetentionRecordService _recordService;
    private readonly IRetentionPolicyService _policyService;
    private readonly RetentionOptions _options;
    private readonly ILogger<RetentionValidationPipelineBehavior<TRequest, TResponse>> _logger;
    private readonly TimeProvider _timeProvider;
    private readonly bool _isMultiTenantApplication;

    /// <summary>
    /// Initializes a new instance of the <see cref="RetentionValidationPipelineBehavior{TRequest, TResponse}"/> class.
    /// </summary>
    /// <param name="recordService">Service for tracking retention records via event-sourced aggregates.</param>
    /// <param name="policyService">Service for resolving retention periods from policies.</param>
    /// <param name="options">Retention configuration options controlling enforcement mode.</param>
    /// <param name="logger">Logger for structured retention pipeline logging.</param>
    /// <param name="timeProvider">
    /// Source of the current time for the logged expiry. Defaults to <see cref="TimeProvider.System"/>.
    /// </param>
    /// <param name="tenantProvider">
    /// Present only when <c>Encina.Tenancy</c> is registered; used solely to detect a multi-tenant application.
    /// </param>
    /// <param name="multiTenancy">The container signal of a multi-tenant application, if registered.</param>
    public RetentionValidationPipelineBehavior(
        IRetentionRecordService recordService,
        IRetentionPolicyService policyService,
        IOptions<RetentionOptions> options,
        ILogger<RetentionValidationPipelineBehavior<TRequest, TResponse>> logger,
        TimeProvider? timeProvider = null,
        ITenantProvider? tenantProvider = null,
        MultiTenancyMarker? multiTenancy = null)
    {
        ArgumentNullException.ThrowIfNull(recordService);
        ArgumentNullException.ThrowIfNull(policyService);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        _recordService = recordService;
        _policyService = policyService;
        _options = options.Value;
        _logger = logger;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _isMultiTenantApplication = tenantProvider is not null || multiTenancy is not null;

        // The policy service may be the application's own, so the pipeline logs the opt-out it honors itself.
        RetentionTenantScope.LogOptOutOnce(_options, _isMultiTenantApplication, _logger);
    }

    /// <summary>
    /// The clock in use: the injected <see cref="TimeProvider"/>, or <see cref="TimeProvider.System"/>
    /// when none was supplied. Internal so that tests can verify the default.
    /// </summary>
    internal TimeProvider Clock => _timeProvider;

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, TResponse>> Handle(
        TRequest request,
        IRequestContext context,
        RequestHandlerCallback<TResponse> nextStep,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var requestTypeName = typeof(TRequest).Name;
        var responseTypeName = typeof(TResponse).Name;

        // Step 1: Disabled mode — no-op, no logging, no metrics
        if (_options.EnforcementMode == RetentionEnforcementMode.Disabled)
        {
            _logger.RetentionPipelineDisabled(requestTypeName);
            return await nextStep().ConfigureAwait(false);
        }

        var attrInfo = CachedAttributeInfo;

        // Step 2: No retention attributes on response type — skip entirely
        if (attrInfo is null)
        {
            return await nextStep().ConfigureAwait(false);
        }

        using var activity = RetentionDiagnostics.StartPipelineExecution(requestTypeName, responseTypeName);
        var startTimestamp = Stopwatch.GetTimestamp();

        // A tracked request without a required tenant is refused before the handler stores anything.
        if (RetentionTenantScope.RefusesMissingTenant(_options, _isMultiTenantApplication, TenantOf(context)))
        {
            return RefuseWithoutTenant(requestTypeName, activity, startTimestamp);
        }

        // Step 3: Execute the handler to get the response
        var result = await nextStep().ConfigureAwait(false);

        // Step 4: If the handler returned an error, pass it through
        if (result.IsLeft)
        {
            _logger.RetentionPipelineHandlerError(requestTypeName);
            RetentionDiagnostics.RecordSkipped(activity);
            RetentionDiagnostics.PipelineDuration.Record(
                Stopwatch.GetElapsedTime(startTimestamp).TotalMilliseconds);
            return result;
        }

        // Step 5: Create retention records for decorated fields/type
        var response = (TResponse)result;

        _logger.RetentionPipelineStarted(requestTypeName, responseTypeName, attrInfo.Fields.Length);

        return await TrackAllRetentionRecordsAsync(
            response!, attrInfo, requestTypeName, responseTypeName, activity, startTimestamp,
            context, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The tenant of the request; an absent request context carries none.</summary>
    private static string? TenantOf(IRequestContext? context) => context?.TenantId;

    /// <summary>
    /// Refuses a tracked request that has no tenant: logs the error code and records the blocked outcome.
    /// </summary>
    private Either<EncinaError, TResponse> RefuseWithoutTenant(
        string requestTypeName, Activity? activity, long startTimestamp)
    {
        var error = TenancyErrors.TenantRequired();

        _logger.RetentionPipelineTenantRequired(requestTypeName, TenancyErrors.TenantRequiredCode);
        RetentionDiagnostics.RecordFailed(activity, TenancyErrors.TenantRequiredCode);
        RetentionDiagnostics.PipelineExecutionsTotal.Add(1,
            new KeyValuePair<string, object?>(RetentionDiagnostics.TagOutcome, "blocked"));
        RetentionDiagnostics.PipelineDuration.Record(
            Stopwatch.GetElapsedTime(startTimestamp).TotalMilliseconds);

        return Left<EncinaError, TResponse>(error);
    }

    /// <summary>
    /// Tracks a retention record for every decorated field, returning the response on success or
    /// the enforcement-mode-appropriate error/pass-through on failure. Extracted from
    /// <see cref="Handle"/> so the outer method stays within the AGENTS.md CRAP gate (#1488).
    /// </summary>
    private async ValueTask<Either<EncinaError, TResponse>> TrackAllRetentionRecordsAsync(
        TResponse response,
        RetentionAttributeInfo attrInfo,
        string requestTypeName,
        string responseTypeName,
        Activity? activity,
        long startTimestamp,
        IRequestContext context,
        CancellationToken cancellationToken)
    {
        try
        {
            foreach (var field in attrInfo.Fields)
            {
                var recordResult = await TrackRetentionRecordAsync(
                    response, field, responseTypeName, context, cancellationToken).ConfigureAwait(false);

                if (recordResult.IsLeft)
                {
                    // Block mode — return error immediately
                    RetentionDiagnostics.RecordFailed(activity, "record_creation_blocked");
                    RetentionDiagnostics.PipelineExecutionsTotal.Add(1,
                        new KeyValuePair<string, object?>(RetentionDiagnostics.TagOutcome, "blocked"));
                    RetentionDiagnostics.PipelineDuration.Record(
                        Stopwatch.GetElapsedTime(startTimestamp).TotalMilliseconds);
                    return Left<EncinaError, TResponse>((EncinaError)recordResult);
                }
            }

            _logger.RetentionPipelineCompleted(requestTypeName, responseTypeName, attrInfo.Fields.Length);
            RetentionDiagnostics.RecordCompleted(activity, attrInfo.Fields.Length);
            RetentionDiagnostics.PipelineExecutionsTotal.Add(1,
                new KeyValuePair<string, object?>(RetentionDiagnostics.TagOutcome, "completed"));
            RetentionDiagnostics.PipelineDuration.Record(
                Stopwatch.GetElapsedTime(startTimestamp).TotalMilliseconds);

            return Right<EncinaError, TResponse>(response);
        }
        catch (Exception ex)
        {
            _logger.RetentionPipelineError(requestTypeName, responseTypeName, ex.ForLogging());
            RetentionDiagnostics.RecordFailed(activity, ex.GetType().Name);
            RetentionDiagnostics.PipelineExecutionsTotal.Add(1,
                new KeyValuePair<string, object?>(RetentionDiagnostics.TagOutcome, "failed"));
            RetentionDiagnostics.PipelineDuration.Record(
                Stopwatch.GetElapsedTime(startTimestamp).TotalMilliseconds);

            if (_options.EnforcementMode == RetentionEnforcementMode.Block)
            {
                return Left<EncinaError, TResponse>(
                    RetentionErrors.PipelineRecordCreationFailed("(pipeline)", ex.Message, ex));
            }

            // Warn mode — log and allow through
            return Right<EncinaError, TResponse>(response);
        }
    }

    // ================================================================
    // Retention record tracking via ES services
    // ================================================================

    private async ValueTask<Either<EncinaError, Unit>> TrackRetentionRecordAsync(
        TResponse response,
        RetentionFieldInfo field,
        string responseTypeName,
        IRequestContext context,
        CancellationToken cancellationToken)
    {
        // Resolve entity ID from the response
        var entityId = ResolveEntityId(response, field);

        if (string.IsNullOrWhiteSpace(entityId))
        {
            return HandleMissingEntityId(field.DataCategory, responseTypeName);
        }

        var dataCategory = field.DataCategory ?? responseTypeName;

        // If no retention period on attribute, resolve from policy service. Extracted to keep this
        // method's cyclomatic complexity under the CRAP gate (AGENTS.md §9).
        var periodResolution = await ResolveRetentionPeriodAsync(field.RetentionPeriod, dataCategory, responseTypeName, cancellationToken)
            .ConfigureAwait(false);

        if (periodResolution.IsLeft)
        {
            return (Either<EncinaError, Unit>)periodResolution;
        }

        return await CreateRecordAsync(entityId, dataCategory, (TimeSpan)periodResolution, responseTypeName, context, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Tracks the entity via the event-sourced record service (policyId = Guid.Empty for
    /// attribute-based tracking) and reports the enforcement-mode-appropriate result on failure.
    /// Extracted from <see cref="TrackRetentionRecordAsync"/> to keep it under the CRAP gate
    /// (AGENTS.md §9).
    /// </summary>
    /// <remarks>
    /// The tenant and module come from the request context: the enforcement service runs later in a
    /// background scope with no ambient tenant, so the record must carry them for the eraser to scope
    /// the erasure (see <c>IRetentionDataEraser</c>).
    /// </remarks>
    private async ValueTask<Either<EncinaError, Unit>> CreateRecordAsync(
        string entityId,
        string dataCategory,
        TimeSpan retentionPeriod,
        string responseTypeName,
        IRequestContext context,
        CancellationToken cancellationToken)
    {
        var trackResult = await _recordService
            .TrackEntityAsync(
                entityId,
                dataCategory,
                Guid.Empty,
                retentionPeriod,
                tenantId: RetentionTenantScope.Normalize(context?.TenantId),
                moduleId: context?.GetModuleName(),
                cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        if (trackResult.IsRight)
        {
            _logger.RetentionRecordCreated(entityId, dataCategory, _timeProvider.GetUtcNow() + retentionPeriod, retentionPeriod);
            RetentionDiagnostics.RecordsCreatedTotal.Add(1,
                new KeyValuePair<string, object?>(RetentionDiagnostics.TagDataCategory, dataCategory));
            return Right<EncinaError, Unit>(unit);
        }

        var trackError = (EncinaError)trackResult;
        return BuildEnforcementResult(
            dataCategory,
            responseTypeName,
            trackError.GetCode().IfNone("encina.unknown"),
            RetentionErrors.PipelineRecordCreationFailed(dataCategory, trackError.Message));
    }

    /// <summary>
    /// Builds the enforcement-mode-appropriate result for a retention record creation failure:
    /// <see cref="RetentionEnforcementMode.Block"/> logs and returns the blocking error;
    /// <see cref="RetentionEnforcementMode.Warn"/> logs and lets the response through.
    /// Shared by <see cref="TrackRetentionRecordAsync"/> and <see cref="ResolveRetentionPeriodAsync"/>
    /// to keep both under the CRAP gate (AGENTS.md §9).
    /// </summary>
    private Either<EncinaError, Unit> BuildEnforcementResult(
        string dataCategory, string responseTypeName, string errorCode, EncinaError blockError)
    {
        if (_options.EnforcementMode == RetentionEnforcementMode.Block)
        {
            _logger.RetentionRecordCreationBlocked(dataCategory, responseTypeName, errorCode);
            return Left<EncinaError, Unit>(blockError);
        }

        _logger.RetentionRecordCreationWarned(dataCategory, responseTypeName, errorCode);
        return Right<EncinaError, Unit>(unit);
    }

    /// <summary>
    /// Handles a response with no resolvable entity ID: <see cref="RetentionEnforcementMode.Block"/>
    /// logs and returns the blocking error; any other mode logs and lets the response through.
    /// </summary>
    private Either<EncinaError, Unit> HandleMissingEntityId(string? dataCategory, string responseTypeName)
    {
        var error = RetentionErrors.PipelineEntityIdNotFound(responseTypeName);

        if (_options.EnforcementMode == RetentionEnforcementMode.Block)
        {
            _logger.RetentionRecordCreationBlocked(dataCategory ?? responseTypeName, responseTypeName, "Entity ID not found");
            return Left<EncinaError, Unit>(error);
        }

        _logger.RetentionEntityIdNotFound(responseTypeName);
        return Right<EncinaError, Unit>(unit);
    }

    /// <summary>
    /// Resolves the retention period from the attribute, or from <see cref="_policyService"/> when the
    /// attribute carries none. The <c>Left</c> of the outer <see cref="Either{L,R}"/> is the early
    /// return value <see cref="TrackRetentionRecordAsync"/> must propagate when the policy lookup fails.
    /// </summary>
    private async ValueTask<Either<Either<EncinaError, Unit>, TimeSpan>> ResolveRetentionPeriodAsync(
        TimeSpan attributePeriod, string dataCategory, string responseTypeName, CancellationToken cancellationToken)
    {
        if (attributePeriod > TimeSpan.Zero)
        {
            return attributePeriod;
        }

        var periodResult = await _policyService
            .GetRetentionPeriodAsync(dataCategory, cancellationToken)
            .ConfigureAwait(false);

        return BuildPeriodOutcome(periodResult, dataCategory, responseTypeName);
    }

    /// <summary>
    /// Turns the policy service's period lookup into the outer <see cref="Either{L,R}"/>
    /// <see cref="ResolveRetentionPeriodAsync"/> returns. Kept separate (and synchronous) so a
    /// change to either the lookup or this mapping keeps its own CRAP score low (AGENTS.md §9).
    /// </summary>
    private Either<Either<EncinaError, Unit>, TimeSpan> BuildPeriodOutcome(
        Either<EncinaError, TimeSpan> periodResult, string dataCategory, string responseTypeName)
    {
        if (periodResult.IsLeft)
        {
            var periodError = (EncinaError)periodResult;
            var earlyReturn = BuildEnforcementResult(
                dataCategory, responseTypeName, periodError.GetCode().IfNone("encina.unknown"), periodError);
            return Left<Either<EncinaError, Unit>, TimeSpan>(earlyReturn);
        }

        return Right<Either<EncinaError, Unit>, TimeSpan>((TimeSpan)periodResult);
    }

    // ================================================================
    // Entity ID resolution
    // ================================================================

    private static string? ResolveEntityId(TResponse response, RetentionFieldInfo field)
    {
        if (response is null)
        {
            return null;
        }

        // If the field has an EntityIdProperty resolved during attribute scanning, use it
        if (field.EntityIdProperty is not null)
        {
            var value = field.EntityIdProperty.GetValue(response);
            return value?.ToString();
        }

        return null;
    }

    // ================================================================
    // Attribute resolution (runs once per closed generic type)
    // ================================================================

    private static RetentionAttributeInfo? ResolveAttributeInfo()
    {
        var responseType = typeof(TResponse);
        var fields = new List<RetentionFieldInfo>();

        // Resolve entity ID property (Id or EntityId) from the response type
        var entityIdProperty = ResolveEntityIdProperty(responseType);

        // Check for class-level [RetentionPeriod] attribute
        var classAttr = responseType.GetCustomAttribute<RetentionPeriodAttribute>();
        if (classAttr is not null && classAttr.RetentionPeriod > TimeSpan.Zero)
        {
            fields.Add(new RetentionFieldInfo(
                RetentionPeriod: classAttr.RetentionPeriod,
                DataCategory: classAttr.DataCategory,
                Reason: classAttr.Reason,
                AutoDelete: classAttr.AutoDelete,
                EntityIdProperty: entityIdProperty));
        }

        // Check for property-level [RetentionPeriod] attributes
        foreach (var property in responseType.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!property.CanRead)
            {
                continue;
            }

            var propAttr = property.GetCustomAttribute<RetentionPeriodAttribute>();
            if (propAttr is not null && propAttr.RetentionPeriod > TimeSpan.Zero)
            {
                fields.Add(new RetentionFieldInfo(
                    RetentionPeriod: propAttr.RetentionPeriod,
                    DataCategory: propAttr.DataCategory ?? property.Name,
                    Reason: propAttr.Reason,
                    AutoDelete: propAttr.AutoDelete,
                    EntityIdProperty: entityIdProperty));
            }
        }

        // No decorated fields at all — null signals "skip entirely"
        if (fields.Count == 0)
        {
            return null;
        }

        return new RetentionAttributeInfo([.. fields]);
    }

    private static PropertyInfo? ResolveEntityIdProperty(Type responseType)
    {
        // Look for "EntityId" first (more specific), then "Id" (more common)
        var properties = responseType.GetProperties(BindingFlags.Public | BindingFlags.Instance);

        var entityIdProp = System.Array.Find(properties,
            p => string.Equals(p.Name, "EntityId", StringComparison.OrdinalIgnoreCase) && p.CanRead);

        if (entityIdProp is not null)
        {
            return entityIdProp;
        }

        var idProp = System.Array.Find(properties,
            p => string.Equals(p.Name, "Id", StringComparison.OrdinalIgnoreCase) && p.CanRead);

        return idProp;
    }

    // ================================================================
    // Nested types
    // ================================================================

    /// <summary>
    /// Cached attribute information for a response type's retention-related decorations.
    /// </summary>
    /// <param name="Fields">
    /// The list of retention-tracked fields/class decorations that need record creation.
    /// </param>
    private sealed record RetentionAttributeInfo(RetentionFieldInfo[] Fields);

    /// <summary>
    /// Metadata for a single retention-tracked field or class decoration.
    /// </summary>
    /// <param name="RetentionPeriod">The computed retention period from the attribute.</param>
    /// <param name="DataCategory">The data category for retention policy resolution (null uses type name).</param>
    /// <param name="Reason">The documented reason for the retention period.</param>
    /// <param name="AutoDelete">Whether data should be automatically deleted when the retention period expires.</param>
    /// <param name="EntityIdProperty">The property used to resolve the entity identifier from the response.</param>
    private sealed record RetentionFieldInfo(
        TimeSpan RetentionPeriod,
        string? DataCategory,
        string? Reason,
        bool AutoDelete,
        PropertyInfo? EntityIdProperty);
}
