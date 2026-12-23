using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Reflection;

using Encina.Compliance.PrivacyByDesign.Diagnostics;
using Encina.Compliance.PrivacyByDesign.Model;
using Encina.Diagnostics;

using LanguageExt;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using static LanguageExt.Prelude;

namespace Encina.Compliance.PrivacyByDesign;

/// <summary>
/// Default implementation of <see cref="IPrivacyByDesignValidator"/> that orchestrates
/// data minimization, purpose limitation, and default privacy checks.
/// </summary>
/// <remarks>
/// <para>
/// Coordinates the <see cref="IDataMinimizationAnalyzer"/> for field-level analysis and the
/// <see cref="IPurposeRegistry"/> for purpose lookup, producing an aggregate
/// <see cref="PrivacyValidationResult"/>.
/// </para>
/// <para>
/// Uses a static <see cref="ConcurrentDictionary{TKey, TValue}"/> to cache
/// <see cref="EnforceDataMinimizationAttribute"/> lookups per request type, ensuring zero
/// reflection overhead after the first invocation for each type.
/// </para>
/// <para>
/// Per GDPR Article 25(1), the controller shall implement appropriate technical and
/// organisational measures "designed to implement data-protection principles, such as
/// data minimisation, in an effective manner."
/// </para>
/// </remarks>
internal sealed class DefaultPrivacyByDesignValidator : IPrivacyByDesignValidator
{
    private static readonly ConcurrentDictionary<Type, EnforceDataMinimizationAttribute?> AttributeCache = new();

    private readonly IDataMinimizationAnalyzer _analyzer;
    private readonly IPurposeRegistry _purposeRegistry;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<DefaultPrivacyByDesignValidator> _logger;
    private readonly bool _allowAttributeFallback;

    /// <summary>
    /// Initializes a new instance of the <see cref="DefaultPrivacyByDesignValidator"/> class.
    /// </summary>
    /// <param name="analyzer">The data minimization analyzer for field-level inspection.</param>
    /// <param name="purposeRegistry">The purpose registry for purpose definition lookup.</param>
    /// <param name="timeProvider">Time provider for deterministic timestamps.</param>
    /// <param name="logger">Logger for diagnostic output.</param>
    /// <param name="options">
    /// Privacy by Design options; when <see langword="null"/> the defaults apply (an unregistered purpose fails).
    /// </param>
    public DefaultPrivacyByDesignValidator(
        IDataMinimizationAnalyzer analyzer,
        IPurposeRegistry purposeRegistry,
        TimeProvider timeProvider,
        ILogger<DefaultPrivacyByDesignValidator> logger,
        IOptions<PrivacyByDesignOptions>? options = null)
    {
        ArgumentNullException.ThrowIfNull(analyzer);
        ArgumentNullException.ThrowIfNull(purposeRegistry);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _analyzer = analyzer;
        _purposeRegistry = purposeRegistry;
        _timeProvider = timeProvider;
        _logger = logger;
        _allowAttributeFallback = options?.Value.AllowUnregisteredPurposeAttributeFallback ?? false;
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, PrivacyValidationResult>> ValidateAsync<TRequest>(
        TRequest request,
        string? moduleId = null,
        CancellationToken cancellationToken = default)
        where TRequest : notnull
    {
        ArgumentNullException.ThrowIfNull(request);

        var requestType = typeof(TRequest);
        var requestTypeName = requestType.FullName ?? requestType.Name;

        try
        {
            var violations = new List<PrivacyViolation>();

            // Step 1: Data minimization analysis.
            var minimizationResult = await _analyzer.AnalyzeAsync(request, cancellationToken).ConfigureAwait(false);
            var minimization = CollectMinimizationViolations(minimizationResult, violations, requestTypeName);

            // A check that cannot run fails the validation: compliance cannot be proven (fail closed).
            if (minimization.IsLeft)
            {
                return (EncinaError)minimization;
            }

            // Step 2: Purpose limitation (if a purpose is declared).
            var purposeCheck = await CheckDeclaredPurposeAsync(
                request, moduleId, violations, requestTypeName, cancellationToken).ConfigureAwait(false);

            // Step 3: Default privacy checks. They run even when the purpose check failed, so every
            // violation is collected and a failing defaults inspection is still logged.
            var defaultsResult = await _analyzer.InspectDefaultsAsync(request, cancellationToken).ConfigureAwait(false);

            var defaults = CollectDefaultViolations(defaultsResult, violations, requestTypeName);

            if (purposeCheck.IsLeft)
            {
                // The validation fails closed, but the violations collected so far are kept in the log.
                if (violations.Count > 0)
                {
                    _logger.PbDValidationFailedWithViolations(requestTypeName, violations.Count, moduleId);
                }
                else
                {
                    _logger.PbDValidationCompleted(requestTypeName, false, 0, moduleId);
                }

                return (EncinaError)purposeCheck;
            }

            if (defaults.IsLeft)
            {
                return (EncinaError)defaults;
            }

            var purposeValidation = ((Option<PurposeValidationResult>)purposeCheck)
                .IfNoneUnsafe((PurposeValidationResult?)null);

            var result = new PrivacyValidationResult
            {
                RequestTypeName = requestTypeName,
                Violations = violations,
                MinimizationReport = (MinimizationReport)minimization,
                PurposeValidation = purposeValidation,
                ValidatedAtUtc = _timeProvider.GetUtcNow(),
                ModuleId = moduleId,
            };

            _logger.PbDValidationCompleted(requestTypeName, result.IsCompliant, violations.Count, moduleId);

            RecordPurposeMetrics(purposeValidation, requestTypeName);

            return Right<EncinaError, PrivacyValidationResult>(result);
        }
        catch (Exception ex)
        {
            _logger.PbDValidationError(requestTypeName, ex.ForLogging());
            return Left<EncinaError, PrivacyValidationResult>(
                PrivacyByDesignErrors.StoreError("Validate", ex.Message, ex));
        }
    }

    /// <inheritdoc />
    public ValueTask<Either<EncinaError, MinimizationReport>> AnalyzeMinimizationAsync<TRequest>(
        TRequest request,
        CancellationToken cancellationToken = default)
        where TRequest : notnull
    {
        ArgumentNullException.ThrowIfNull(request);
        return _analyzer.AnalyzeAsync(request, cancellationToken);
    }

    /// <inheritdoc />
    public async ValueTask<Either<EncinaError, PurposeValidationResult>> ValidatePurposeLimitationAsync<TRequest>(
        TRequest request,
        string purpose,
        string? moduleId = null,
        CancellationToken cancellationToken = default)
        where TRequest : notnull
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(purpose);

        try
        {
            var requestType = typeof(TRequest);
            var cache = DefaultDataMinimizationAnalyzer.MetadataCache.GetOrAdd(
                requestType, static type => FieldMetadataCache.Build(type));

            // Look up the purpose definition from the registry (module-scoped → global fallback).
            var purposeResult = await _purposeRegistry.GetPurposeAsync(purpose, moduleId, cancellationToken)
                .ConfigureAwait(false);

            // A failed lookup is not "no definition registered": never fall back to the attribute-only check.
            if (purposeResult.IsLeft)
            {
                return (EncinaError)purposeResult;
            }

            // Allowed fields come from the registered PurposeDefinition.
            var allowedFieldsSet = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            var violatingFields = new List<string>();

            var hasPurposeDefinition = TryLoadAllowedFields(
                (Option<PurposeDefinition>)purposeResult, allowedFieldsSet);

            if (hasPurposeDefinition)
            {
                CollectViolationsAgainstDefinition(cache, request, allowedFieldsSet, violatingFields);
            }
            else
            {
                // An unregistered purpose is a failure whatever the attributes say, unless the
                // application opted in explicitly to attribute-only validation.
                var denial = DenyUnregisteredPurpose(requestType, purpose, moduleId);
                if (denial is not null)
                {
                    return denial;
                }

                CollectViolationsFromAttributes(cache, request, purpose, allowedFieldsSet, violatingFields);
            }

            var result = new PurposeValidationResult(
                DeclaredPurpose: purpose,
                AllowedFields: [.. allowedFieldsSet],
                ViolatingFields: violatingFields,
                IsValid: violatingFields.Count == 0);

            return Right<EncinaError, PurposeValidationResult>(result);
        }
        catch (Exception ex)
        {
            _logger.PbDPurposeLimitationError(typeof(TRequest).FullName ?? typeof(TRequest).Name, ex.ForLogging());
            return Left<EncinaError, PurposeValidationResult>(
                PrivacyByDesignErrors.StoreError("ValidatePurposeLimitation", ex.Message, ex));
        }
    }

    // Returns the PurposeNotRegistered error for an unregistered purpose, or null when the explicit opt-out
    // allows attribute-only validation. Both outcomes are logged by error code, never by purpose text.
    private EncinaError? DenyUnregisteredPurpose(Type requestType, string purpose, string? moduleId)
    {
        var notRegistered = PrivacyByDesignErrors.PurposeNotRegistered(purpose, moduleId);
        var requestTypeName = requestType.FullName ?? requestType.Name;
        var code = notRegistered.GetCode().IfNone("encina.unknown");

        if (_allowAttributeFallback)
        {
            _logger.PbDPurposeAttributeFallbackUsed(requestTypeName, code);
            return null;
        }

        _logger.PbDPurposeNotRegistered(requestTypeName, code);
        return notRegistered;
    }

    // Runs purpose limitation when the request type declares a purpose; None when it declares none.
    private async ValueTask<Either<EncinaError, Option<PurposeValidationResult>>> CheckDeclaredPurposeAsync<TRequest>(
        TRequest request,
        string? moduleId,
        List<PrivacyViolation> violations,
        string requestTypeName,
        CancellationToken cancellationToken)
        where TRequest : notnull
    {
        var purpose = AttributeCache.GetOrAdd(typeof(TRequest), static type =>
            type.GetCustomAttribute<EnforceDataMinimizationAttribute>())?.Purpose;

        if (purpose is null)
        {
            return Option<PurposeValidationResult>.None;
        }

        var purposeResult = await ValidatePurposeLimitationAsync(request, purpose, moduleId, cancellationToken)
            .ConfigureAwait(false);

        return CollectPurposeViolations(purposeResult, purpose, violations, requestTypeName)
            .Map(static result => Some(result));
    }

    private Either<EncinaError, MinimizationReport> CollectMinimizationViolations(
        Either<EncinaError, MinimizationReport> minimizationResult,
        List<PrivacyViolation> violations,
        string requestTypeName)
    {
        if (minimizationResult.IsLeft)
        {
            var error = (EncinaError)minimizationResult;
            _logger.PbDMinimizationAnalysisFailed(requestTypeName, error.GetCode().IfNone("encina.unknown"));
            return error;
        }

        var report = (MinimizationReport)minimizationResult;
        AddMinimizationViolations(report, violations);
        return report;
    }

    private static void AddMinimizationViolations(MinimizationReport report, List<PrivacyViolation> violations)
    {
        foreach (var field in report.UnnecessaryFields)
        {
            if (field.HasValue)
            {
                violations.Add(new PrivacyViolation(
                    FieldName: field.FieldName,
                    ViolationType: PrivacyViolationType.DataMinimization,
                    Message: $"Field '{field.FieldName}' is not strictly necessary: {field.Reason}",
                    Severity: field.Severity));
            }
        }
    }

    private Either<EncinaError, PurposeValidationResult> CollectPurposeViolations(
        Either<EncinaError, PurposeValidationResult> purposeResult,
        string purpose,
        List<PrivacyViolation> violations,
        string requestTypeName)
    {
        if (purposeResult.IsLeft)
        {
            var error = (EncinaError)purposeResult;
            _logger.PbDPurposeValidationFailed(requestTypeName, error.GetCode().IfNone("encina.unknown"));
            return error;
        }

        var result = (PurposeValidationResult)purposeResult;
        foreach (var field in result.ViolatingFields)
        {
            violations.Add(new PrivacyViolation(
                FieldName: field,
                ViolationType: PrivacyViolationType.PurposeLimitation,
                Message: $"Field '{field}' is not allowed for purpose '{purpose}'.",
                Severity: MinimizationSeverity.Warning));
        }

        return result;
    }

    private Either<EncinaError, Unit> CollectDefaultViolations(
        Either<EncinaError, IReadOnlyList<DefaultPrivacyFieldInfo>> defaultsResult,
        List<PrivacyViolation> violations,
        string requestTypeName) =>
        defaultsResult.Match<Either<EncinaError, Unit>>(
            Right: defaults =>
            {
                AddDefaultViolations(defaults, violations);
                return unit;
            },
            Left: error =>
            {
                _logger.PbDDefaultsInspectionFailed(requestTypeName, error.GetCode().IfNone("encina.unknown"));
                return error;
            });

    private static void AddDefaultViolations(
        IReadOnlyList<DefaultPrivacyFieldInfo> defaults,
        List<PrivacyViolation> violations)
    {
        foreach (var defaultInfo in defaults)
        {
            if (!defaultInfo.MatchesDefault)
            {
                violations.Add(new PrivacyViolation(
                    FieldName: defaultInfo.FieldName,
                    ViolationType: PrivacyViolationType.DefaultPrivacy,
                    Message: $"Field '{defaultInfo.FieldName}' deviates from privacy default "
                        + $"(expected: {defaultInfo.DeclaredDefault ?? "null"}, actual: {defaultInfo.ActualValue ?? "null"}).",
                    Severity: MinimizationSeverity.Info));
            }
        }
    }

    // Record purpose validation metrics when purpose was checked.
    private static void RecordPurposeMetrics(PurposeValidationResult? purposeValidation, string requestTypeName)
    {
        if (purposeValidation is null)
        {
            return;
        }

        PrivacyByDesignDiagnostics.PurposeValidationsTotal.Add(1,
            new TagList { { PrivacyByDesignDiagnostics.TagRequestType, requestTypeName } });

        if (purposeValidation.ViolatingFields.Count > 0)
        {
            PrivacyByDesignDiagnostics.PurposeViolationsTotal.Add(
                purposeValidation.ViolatingFields.Count,
                new TagList { { PrivacyByDesignDiagnostics.TagRequestType, requestTypeName } });
        }
    }

    private static bool TryLoadAllowedFields(
        Option<PurposeDefinition> purpose,
        System.Collections.Generic.HashSet<string> allowedFieldsSet) =>
        purpose.Match(
            Some: definition => AddAllowedFields(definition, allowedFieldsSet),
            None: () => false);

    private static bool AddAllowedFields(
        PurposeDefinition definition,
        System.Collections.Generic.HashSet<string> allowedFieldsSet)
    {
        foreach (var field in definition.AllowedFields)
        {
            allowedFieldsSet.Add(field);
        }

        return true;
    }

    // Validates each property against the purpose definition's allowed fields: only fields with a
    // non-default value that are not in the allowed list are flagged.
    private static void CollectViolationsAgainstDefinition(
        FieldMetadataCache cache,
        object request,
        System.Collections.Generic.HashSet<string> allowedFieldsSet,
        List<string> violatingFields)
    {
        for (var i = 0; i < cache.Properties.Length; i++)
        {
            var property = cache.Properties[i];
            var value = property.GetValue(request);

            if (value is not null && !allowedFieldsSet.Contains(property.Name))
            {
                violatingFields.Add(property.Name);
            }
        }
    }

    // Explicit opt-out only (AllowUnregisteredPurposeAttributeFallback): use PurposeLimitation attributes on properties.
    private static void CollectViolationsFromAttributes(
        FieldMetadataCache cache,
        object request,
        string purpose,
        System.Collections.Generic.HashSet<string> allowedFieldsSet,
        List<string> violatingFields)
    {
        for (var i = 0; i < cache.Properties.Length; i++)
        {
            var purposeAttr = cache.PurposeLimitation[i];
            if (purposeAttr is null)
            {
                continue;
            }

            var property = cache.Properties[i];
            if (purposeAttr.Purpose != purpose && property.GetValue(request) is not null)
            {
                violatingFields.Add(property.Name);
            }

            allowedFieldsSet.Add(property.Name);
        }
    }

    /// <inheritdoc />
    public ValueTask<Either<EncinaError, IReadOnlyList<DefaultPrivacyFieldInfo>>> ValidateDefaultsAsync<TRequest>(
        TRequest request,
        CancellationToken cancellationToken = default)
        where TRequest : notnull
    {
        ArgumentNullException.ThrowIfNull(request);
        return _analyzer.InspectDefaultsAsync(request, cancellationToken);
    }
}
