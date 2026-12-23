using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Encina.Diagnostics;
using Encina.Security.Audit;
using Encina.Security.PII.Abstractions;
using Encina.Security.PII.Diagnostics;
using Encina.Security.PII.Internal;
using Encina.Security.PII.Strategies;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Encina.Security.PII;

/// <summary>
/// Default implementation of <see cref="IPIIMasker"/> and <see cref="IPiiMasker"/>
/// that masks PII using configurable strategies per <see cref="PIIType"/>.
/// </summary>
/// <remarks>
/// <para>
/// This class provides the primary PII masking orchestration for the Encina framework.
/// It delegates masking to <see cref="IMaskingStrategy"/> implementations registered
/// for each <see cref="PIIType"/>, and integrates with the <c>Encina.Security.Audit</c>
/// package by implementing <see cref="IPiiMasker"/>.
/// </para>
/// <para>
/// Property metadata is discovered via reflection on first access per type and cached
/// in <see cref="PIIPropertyScanner"/> using a <c>ConcurrentDictionary</c> for
/// thread-safe, lock-free lookups on subsequent calls.
/// </para>
/// <para>
/// The <see cref="MaskObject{T}"/> method uses JSON serialization to create a deep copy
/// of the object, then applies masking to decorated properties. This ensures the original
/// object is never modified.
/// </para>
/// <para>
/// When <see cref="PIIOptions.EnableTracing"/> is enabled, OpenTelemetry activities are
/// created for each masking operation via <see cref="PIIDiagnostics.ActivitySource"/>.
/// When <see cref="PIIOptions.EnableMetrics"/> is enabled, counters and histograms are
/// recorded via <see cref="PIIDiagnostics.Meter"/>.
/// </para>
/// </remarks>
public sealed class PIIMasker : IPIIMasker, IPiiMasker
{
    private const string RedactedValue = "[REDACTED]";

    private readonly Dictionary<PIIType, IMaskingStrategy> _strategies;
    private readonly PIIOptions _options;
    private readonly ILogger<PIIMasker> _logger;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly ConcurrentDictionary<PIIType, byte> _hashRedactionLogged = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="PIIMasker"/> class.
    /// </summary>
    /// <param name="options">The PII configuration options.</param>
    /// <param name="logger">The logger instance.</param>
    /// <param name="serviceProvider">
    /// The service provider for resolving custom <see cref="IMaskingStrategy"/> implementations.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="options"/> or <paramref name="logger"/> is <c>null</c>.
    /// </exception>
    public PIIMasker(
        IOptions<PIIOptions> options,
        ILogger<PIIMasker> logger,
        IServiceProvider serviceProvider)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(serviceProvider);

        _options = options.Value;
        _logger = logger;

        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };

        // Build strategy map: custom overrides take precedence over defaults
        _strategies = BuildStrategyMap(serviceProvider);
    }

    /// <inheritdoc />
    public string Mask(string value, PIIType type)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        var strategy = GetStrategy(type);
        var maskingOptions = ResolveMaskingOptions(type, _options.DefaultMode);

        return strategy.Apply(value, maskingOptions);
    }

    /// <inheritdoc />
    public string Mask(string value, string pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);

        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        var maskingOptions = BuildMaskingOptions(PIIType.Custom, _options.DefaultMode);
        return MaskByPattern(value, pattern, maskingOptions.MaskCharacter);
    }

    /// <summary>
    /// Masks the parts of <paramref name="value"/> matching <paramref name="pattern"/>, failing closed:
    /// an invalid pattern, an invalid timeout or a match timeout masks the whole value, never returns it.
    /// </summary>
    private string MaskByPattern(string value, string pattern, char maskCharacter)
    {
        try
        {
            return Regex.Replace(
                value,
                pattern,
                match => new string(maskCharacter, match.Length),
                RegexOptions.None,
                _options.RegexTimeout);
        }
        catch (Exception ex) when (ex is ArgumentException or RegexMatchTimeoutException)
        {
            // Never log the value or the pattern text (a pattern can embed personal data): only its length.
            PIILogMessages.PatternMaskingFailed(_logger, ex.ForLogging(), pattern.Length);
            return new string(maskCharacter, value.Length);
        }
    }

    /// <inheritdoc />
    public T MaskObject<T>(T obj) where T : class
    {
        ArgumentNullException.ThrowIfNull(obj);

        var typeName = typeof(T).Name;
        var properties = PIIPropertyScanner.GetProperties(obj.GetType());

        // Start tracing activity (only if listeners are registered and tracing is enabled)
        var activity = StartMaskObjectActivity(typeName, properties.Length);

        // Structured logging
        PIILogMessages.PIIMaskingStarted(_logger, typeName, properties.Length);

        var stopwatch = _options.EnableMetrics || _options.EnableTracing
            ? Stopwatch.StartNew()
            : null;

        try
        {
            var result = MaskObjectInternal(obj, logContextOnly: false, out var maskedCount);

            stopwatch?.Stop();
            RecordMaskObjectSuccess(activity, typeName, maskedCount, ElapsedMilliseconds(stopwatch));

            return result;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            stopwatch?.Stop();
            RecordMaskObjectFailure(activity, typeName, ex, ElapsedMilliseconds(stopwatch));

            throw;
        }
    }

    private Activity? StartMaskObjectActivity(string typeName, int propertyCount)
    {
        if (!_options.EnableTracing)
        {
            return null;
        }

        var activity = PIIDiagnostics.StartMaskObject(typeName);
        activity?.SetTag(PIIDiagnostics.TagPropertyCount, propertyCount);
        return activity;
    }

    private static double ElapsedMilliseconds(Stopwatch? stopwatch) =>
        stopwatch?.Elapsed.TotalMilliseconds ?? 0;

    private void RecordMaskObjectSuccess(Activity? activity, string typeName, int maskedCount, double elapsedMs)
    {
        // Record success tracing
        PIIDiagnostics.RecordSuccess(activity, maskedCount);
        activity?.Dispose();

        // Structured log completion
        PIILogMessages.PIIMaskingCompleted(_logger, typeName, maskedCount, elapsedMs);

        // Record metrics
        if (_options.EnableMetrics)
        {
            PIIDiagnostics.RecordOperationMetrics(
                typeName,
                _options.DefaultMode.ToString(),
                success: true,
                maskedCount,
                elapsedMs);
        }
    }

    private void RecordMaskObjectFailure(Activity? activity, string typeName, Exception ex, double elapsedMs)
    {
        // Record failure tracing
        PIIDiagnostics.RecordFailure(activity, ex);
        activity?.Dispose();

        // Structured log failure
        PIILogMessages.PIIMaskingFailed(_logger, typeName, ex.ForLogging());

        // Record error metrics
        if (_options.EnableMetrics)
        {
            PIIDiagnostics.RecordOperationMetrics(
                typeName,
                _options.DefaultMode.ToString(),
                success: false,
                maskedCount: 0,
                elapsedMs);

            PIIDiagnostics.RecordErrorMetric(ex.GetType().Name);
        }
    }

    /// <inheritdoc />
    public T MaskForLog<T>(T obj) where T : class
    {
        ArgumentNullException.ThrowIfNull(obj);

        if (!_options.MaskInLogs)
        {
            return obj;
        }

        try
        {
            return MaskObjectInternal(obj, logContextOnly: true, out _);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // Fail closed: the caller gets the exception instead of an unmasked copy; the log helpers
            // write a placeholder. No activity or metrics on the log path (hot path), only this warning.
            PIILogMessages.LogMaskingFailed(_logger, ex.ForLogging(), typeof(T).Name);
            throw;
        }
    }

    /// <inheritdoc cref="IPiiMasker.MaskForAudit{T}(T)" />
    public T MaskForAudit<T>(T request) where T : notnull
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!_options.MaskInAuditTrails)
        {
            return request;
        }

        // For value types, we cannot mask properties — return as-is
        if (!typeof(T).IsClass)
        {
            return request;
        }

        try
        {
            return MaskObjectInternal(request, logContextOnly: false, out _);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // Fail closed: the caller gets the exception instead of an unmasked copy; the audit factory
            // turns it into an audit.masking_failed Left and stores nothing (#1835).
            PIILogMessages.AuditMaskingFailed(_logger, ex.ForLogging(), typeof(T).Name);
            throw;
        }
    }

    /// <inheritdoc cref="IPiiMasker.MaskForAudit(object)" />
    public object MaskForAudit(object request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!_options.MaskInAuditTrails)
        {
            return request;
        }

        try
        {
            return MaskObjectViaJson(request, request.GetType(), logContextOnly: false);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // Fail closed: the caller gets the exception instead of an unmasked copy; the audit factory
            // turns it into an audit.masking_failed Left and stores nothing (#1835).
            PIILogMessages.AuditMaskingFailed(_logger, ex.ForLogging(), request.GetType().Name);
            throw;
        }
    }

    private T MaskObjectInternal<T>(T obj, bool logContextOnly, out int maskedCount)
    {
        var type = obj!.GetType();
        var properties = ScanProperties(type, logContextOnly);

        if (properties.Length == 0)
        {
            // No PII properties found - check sensitive field patterns
            maskedCount = 0;
            return MaskViaSensitiveFieldPatterns(obj, type);
        }

        return MaskViaPropertyMetadata(obj, type, properties, logContextOnly, out maskedCount);
    }

    private T MaskViaPropertyMetadata<T>(
        T obj,
        Type type,
        PropertyMaskingMetadata[] properties,
        bool logContextOnly,
        out int maskedCount)
    {
        maskedCount = 0;

        try
        {
            // Serialize to JSON for deep copy
            var json = JsonSerializer.Serialize(obj, type, _jsonOptions);
            var node = JsonNode.Parse(json);

            if (!TryGetObjectRoot(node, type, properties, logContextOnly, out var jsonObj))
            {
                return obj;
            }

            var applied = new List<(PropertyMaskingMetadata Property, string MaskedValue)>();
            foreach (var prop in properties)
            {
                if (TryMaskNodeProperty(jsonObj, prop, logContextOnly, out var maskedValue))
                {
                    applied.Add((prop, maskedValue));
                }
            }

            maskedCount = applied.Count;

            // Also apply sensitive field pattern matching
            MaskSensitiveFieldsInNode(jsonObj);

            var result = node.Deserialize<T>(_jsonOptions) ?? obj;
            EnsureMasked(result!, type, ExpectAfterFieldPatterns(applied));
            return result;
        }
        catch (JsonException ex)
        {
            // Fail closed: the unmasked object must never be returned (MaskObject logs and rethrows).
            PIILogMessages.SerializationFailed(_logger, ex.ForLogging(), type.Name);
            throw;
        }
    }

    /// <summary>
    /// Returns the value each attribute-masked property must hold once the sensitive field patterns have
    /// run. The patterns run last and win (they redact the whole root-level key whose name matches), so a
    /// property whose name matches a pattern must end up as <see cref="RedactedValue"/>; any other keeps its
    /// attribute mask. Nothing else is accepted, so a located and masked property that did not take effect
    /// on the copy still fails the check. A property that is not located in the JSON (custom JSON name,
    /// #1834) is not in the list and is not checked.
    /// </summary>
    private List<(PropertyMaskingMetadata Property, string MaskedValue)> ExpectAfterFieldPatterns(
        List<(PropertyMaskingMetadata Property, string MaskedValue)> applied)
    {
        var expected = new List<(PropertyMaskingMetadata Property, string MaskedValue)>(applied.Count);
        foreach (var (property, maskedValue) in applied)
        {
            var final = IsSensitiveField(ResolveJsonPropertyName(property)) ? RedactedValue : maskedValue;
            expected.Add((property, final));
        }

        return expected;
    }

    /// <summary>
    /// Fails closed when a masked property did not take effect on the deserialized copy (for example a
    /// get-only property that the deserializer cannot set): the unmasked copy is never returned.
    /// </summary>
    private static void EnsureMasked(
        object result,
        Type type,
        List<(PropertyMaskingMetadata Property, string MaskedValue)> applied)
    {
        foreach (var (property, maskedValue) in applied)
        {
            // A member declared on a derived type does not exist on a copy deserialized as its base type.
            if (!property.Property.DeclaringType!.IsInstanceOfType(result))
            {
                continue;
            }

            var actual = property.GetValue(result) as string;
            if (!string.Equals(actual, maskedValue, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"PII property '{property.Property.Name}' of type '{type.Name}' could not be masked on the copy.");
            }
        }
    }

    /// <summary>
    /// Masks one decorated property inside the JSON node; returns <c>true</c> when it was masked.
    /// </summary>
    private bool TryMaskNodeProperty(
        JsonObject jsonObj,
        PropertyMaskingMetadata prop,
        bool logContextOnly,
        out string maskedValue)
    {
        maskedValue = string.Empty;

        if (SkipsContext(prop, logContextOnly))
        {
            return false;
        }

        var propertyName = ResolveJsonPropertyName(prop);

        var originalValue = (jsonObj[propertyName] as JsonValue)?.ToString();
        if (string.IsNullOrEmpty(originalValue))
        {
            return false;
        }

        maskedValue = MaskPropertyValue(originalValue, prop);
        jsonObj[propertyName] = maskedValue;

        // Trace-level log per property
        if (_options.EnableTracing)
        {
            LogStrategyApplied(prop);
        }

        return true;
    }

    // Log-only properties are skipped outside the log context. A decorated value that cannot be masked
    // (not a string) must never reach a response, audit record or log in clear: fail closed, whatever
    // the value (null included). The message names the property and its type, never a value.
    private static bool SkipsContext(PropertyMaskingMetadata prop, bool logContextOnly)
    {
        if (!AppliesToContext(prop, logContextOnly))
        {
            return true;
        }

        if (prop.Unmaskable)
        {
            throw new InvalidOperationException(
                $"Property '{prop.Property.Name}' of type '{prop.Property.DeclaringType?.Name}' is marked "
                + $"[{DescribeAttribute(prop)}] but is not a string and cannot be masked.");
        }

        return false;
    }

    // Always-masked members ([PII], [SensitiveData]) apply in every context; log-only ([MaskInLogs])
    // members apply only in the log context.
    private static bool AppliesToContext(PropertyMaskingMetadata prop, bool logContextOnly) =>
        logContextOnly || !prop.LogOnly;

    /// <summary>
    /// Returns <c>true</c> with the JSON object to mask when the serialized root is an object. A
    /// non-object root (array, scalar or <c>null</c>, for example a collection-derived type or a type
    /// with a scalar <c>JsonConverter</c>) cannot be masked member by member: it returns <c>false</c>
    /// (the caller returns the object unchanged) only when no decorated member applies to the context,
    /// and fails closed otherwise, whatever the member values (null included).
    /// </summary>
    /// <remarks>
    /// Interim guard (#3332) until #1834 masks non-object roots. The message names the type, the root
    /// kind and the member names, never a value.
    /// </remarks>
    private static bool TryGetObjectRoot(
        JsonNode? node,
        Type type,
        PropertyMaskingMetadata[] properties,
        bool logContextOnly,
        [NotNullWhen(true)] out JsonObject? jsonObj)
    {
        jsonObj = node as JsonObject;
        if (jsonObj is not null)
        {
            return true;
        }

        var applicable = properties
            .Where(p => AppliesToContext(p, logContextOnly))
            .Select(p => p.Property.Name)
            .ToArray();

        if (applicable.Length == 0)
        {
            return false;
        }

        var rootKind = node?.GetValueKind() ?? JsonValueKind.Null;
        throw new InvalidOperationException(
            $"Type '{type.Name}' serializes to a JSON {rootKind} root, not an object, so its decorated "
            + $"members ({string.Join(", ", applicable)}) cannot be masked.");
    }

    private static string DescribeAttribute(PropertyMaskingMetadata prop)
    {
        if (prop.LogOnly)
        {
            return "MaskInLogs";
        }

        return Attribute.IsDefined(prop.Property, typeof(Attributes.PIIAttribute), inherit: true) ? "PII" : "SensitiveData";
    }

    private string ResolveJsonPropertyName(PropertyMaskingMetadata prop) =>
        _jsonOptions.PropertyNamingPolicy?.ConvertName(prop.Property.Name) ?? prop.Property.Name;

    private void LogStrategyApplied(PropertyMaskingMetadata prop) =>
        PIILogMessages.StrategyApplied(
            _logger,
            prop.Property.Name,
            prop.Type.ToString(),
            GetStrategy(prop.Type).GetType().Name);

    private T MaskViaSensitiveFieldPatterns<T>(T obj, Type type)
    {
        if (_options.SensitiveFieldPatterns.Count == 0)
        {
            return obj;
        }

        // Fail closed: a serialization failure propagates (the callers log and fail the operation);
        // the unmasked object is never returned.
        var json = JsonSerializer.Serialize(obj, type, _jsonOptions);
        var node = JsonNode.Parse(json);

        if (node is not JsonObject jsonObj)
        {
            return obj;
        }

        var modified = MaskSensitiveFieldsInNode(jsonObj);
        if (!modified)
        {
            return obj;
        }

        var result = node.Deserialize<T>(_jsonOptions);
        return result ?? obj;
    }

    // An unmaskable log-only ([MaskInLogs]) property only matters to the log context (it fails closed
    // there); the response and audit contexts ignore it, so a type decorated only that way is not
    // copied. An unmaskable always-masked ([PII], [SensitiveData]) property is kept in every context so
    // that SkipsContext fails closed on it.
    private static PropertyMaskingMetadata[] ScanProperties(Type type, bool logContextOnly)
    {
        var properties = PIIPropertyScanner.GetProperties(type);
        return logContextOnly ? properties : [.. properties.Where(p => !(p.Unmaskable && p.LogOnly))];
    }

    private object MaskObjectViaJson(object obj, Type type, bool logContextOnly)
    {
        var properties = PIIPropertyScanner.GetProperties(type);

        // Fail closed: a serialization failure propagates (MaskForAudit logs and rethrows).
        var json = JsonSerializer.Serialize(obj, type, _jsonOptions);
        var node = JsonNode.Parse(json);

        if (!TryGetObjectRoot(node, type, properties, logContextOnly, out var jsonObj))
        {
            return obj;
        }

        // Apply attribute-based masking
        var applied = new List<(PropertyMaskingMetadata Property, string MaskedValue)>();
        foreach (var prop in properties)
        {
            if (TryMaskNodeProperty(jsonObj, prop, logContextOnly, out var maskedValue))
            {
                applied.Add((prop, maskedValue));
            }
        }

        // Apply sensitive field pattern matching
        MaskSensitiveFieldsInNode(jsonObj);

        var result = node.Deserialize(type, _jsonOptions) ?? obj;
        EnsureMasked(result, type, ExpectAfterFieldPatterns(applied));
        return result;
    }

    private string MaskPropertyValue(string value, PropertyMaskingMetadata metadata)
    {
        // Custom replacement takes priority
        if (metadata.Replacement is not null)
        {
            return metadata.Replacement;
        }

        // Custom pattern masking (fails closed: see MaskByPattern)
        if (metadata.Pattern is not null)
        {
            var maskingOptions = BuildMaskingOptions(metadata.Type, metadata.Mode);
            return MaskByPattern(value, metadata.Pattern, maskingOptions.MaskCharacter);
        }

        // Strategy-based masking
        var strategy = GetStrategy(metadata.Type);
        var options = ResolveMaskingOptions(metadata.Type, metadata.Mode);
        return strategy.Apply(value, options);
    }

    private bool MaskSensitiveFieldsInNode(JsonObject obj)
    {
        var modified = false;
        var keysToRedact = new List<string>();
        var nodesToRecurse = new List<(string Key, JsonNode Node)>();

        foreach (var property in obj)
        {
            if (IsSensitiveField(property.Key))
            {
                keysToRedact.Add(property.Key);
            }
            else if (property.Value is not null)
            {
                nodesToRecurse.Add((property.Key, property.Value));
            }
        }

        foreach (var key in keysToRedact)
        {
            obj[key] = RedactedValue;
            modified = true;
        }

        foreach (var (_, childNode) in nodesToRecurse)
        {
            modified |= MaskSensitiveFieldsInChild(childNode);
        }

        return modified;
    }

    // crap-exempt: single-question switch — does masking change this child node (object, array or neither)?
    private bool MaskSensitiveFieldsInChild(JsonNode child) => child switch
    {
        JsonObject childObj => MaskSensitiveFieldsInNode(childObj),
        JsonArray childArray => MaskSensitiveFieldsInArray(childArray),
        _ => false,
    };

    private bool MaskSensitiveFieldsInArray(JsonArray array)
    {
        var modified = false;

        foreach (var item in array)
        {
            if (item is JsonObject childObj && MaskSensitiveFieldsInNode(childObj))
            {
                modified = true;
            }
        }

        return modified;
    }

    private bool IsSensitiveField(string fieldName)
    {
        foreach (var pattern in _options.SensitiveFieldPatterns)
        {
            if (fieldName.Contains(pattern, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private IMaskingStrategy GetStrategy(PIIType type)
    {
        if (_strategies.TryGetValue(type, out var strategy))
        {
            return strategy;
        }

        // Log strategy not found
        PIILogMessages.StrategyNotFound(_logger, type.ToString());

        // Fallback: use Full masking for unknown types
        return _strategies[PIIType.Custom];
    }

    private Dictionary<PIIType, IMaskingStrategy> BuildStrategyMap(IServiceProvider serviceProvider)
    {
        var strategies = new Dictionary<PIIType, IMaskingStrategy>
        {
            [PIIType.Email] = new EmailMaskingStrategy(),
            [PIIType.Phone] = new PhoneMaskingStrategy(),
            [PIIType.CreditCard] = new CreditCardMaskingStrategy(),
            [PIIType.SSN] = new SSNMaskingStrategy(),
            [PIIType.Name] = new NameMaskingStrategy(),
            [PIIType.Address] = new AddressMaskingStrategy(),
            [PIIType.DateOfBirth] = new DateOfBirthMaskingStrategy(),
            [PIIType.IPAddress] = new IPAddressMaskingStrategy(),
            [PIIType.Custom] = new FullMaskingStrategy()
        };

        // Override with custom strategies from options
        foreach (var (piiType, strategyType) in _options.CustomStrategies)
        {
            var customStrategy = serviceProvider.GetService(strategyType) as IMaskingStrategy;
            if (customStrategy is not null)
            {
                strategies[piiType] = customStrategy;
            }
            else
            {
                _logger.LogWarning(
                    "Custom masking strategy {StrategyType} for {PIIType} could not be resolved from DI",
                    strategyType.Name,
                    piiType);
            }
        }

        return strategies;
    }

    /// <summary>
    /// Builds the per-type masking options and applies the configured hash key.
    /// </summary>
    /// <remarks>
    /// Fails closed: <see cref="MaskingMode.Hash"/> with no key and no <see cref="PIIOptions.AllowUnkeyedHash"/>
    /// (for example a property whose attribute selects Hash while <see cref="PIIOptions.DefaultMode"/> does not)
    /// is downgraded to <see cref="MaskingMode.Redact"/> and logged, never an unkeyed hash.
    /// </remarks>
    private MaskingOptions ResolveMaskingOptions(PIIType type, MaskingMode mode)
    {
        if (mode == MaskingMode.Hash && !HasUsableHashKeyOrOptOut())
        {
            if (_hashRedactionLogged.TryAdd(type, 0))
            {
                PIILogMessages.HashWithoutKeyRedacted(_logger, type.ToString());
            }

            mode = MaskingMode.Redact;
        }

        return BuildMaskingOptions(type, mode) with { HashKey = _options.HashKey };
    }

    // A blank key is never "no key": it fails closed even when the options skipped validation.
    private bool HasUsableHashKeyOrOptOut() =>
        _options.HashKey is null
            ? _options.AllowUnkeyedHash
            : !string.IsNullOrWhiteSpace(_options.HashKey);

    private static MaskingOptions BuildMaskingOptions(PIIType type, MaskingMode mode)
    {
        return type switch
        {
            PIIType.Email => new MaskingOptions
            {
                Mode = mode,
                MaskCharacter = '*',
                PreserveLength = false,
                VisibleCharactersStart = 1,
                VisibleCharactersEnd = 0
            },
            PIIType.Phone => new MaskingOptions
            {
                Mode = mode,
                MaskCharacter = '*',
                PreserveLength = true,
                VisibleCharactersStart = 0,
                VisibleCharactersEnd = 4
            },
            PIIType.CreditCard => new MaskingOptions
            {
                Mode = mode,
                MaskCharacter = '*',
                PreserveLength = true,
                VisibleCharactersStart = 0,
                VisibleCharactersEnd = 4
            },
            PIIType.SSN => new MaskingOptions
            {
                Mode = mode,
                MaskCharacter = '*',
                PreserveLength = true,
                VisibleCharactersStart = 0,
                VisibleCharactersEnd = 4
            },
            PIIType.Name => new MaskingOptions
            {
                Mode = mode,
                MaskCharacter = '*',
                PreserveLength = true,
                VisibleCharactersStart = 1,
                VisibleCharactersEnd = 0
            },
            PIIType.Address => new MaskingOptions
            {
                Mode = mode,
                MaskCharacter = '*',
                PreserveLength = true,
                VisibleCharactersStart = 0,
                VisibleCharactersEnd = 0
            },
            PIIType.DateOfBirth => new MaskingOptions
            {
                Mode = mode,
                MaskCharacter = '*',
                PreserveLength = true,
                VisibleCharactersStart = 0,
                VisibleCharactersEnd = 0
            },
            PIIType.IPAddress => new MaskingOptions
            {
                Mode = mode,
                MaskCharacter = '*',
                PreserveLength = false,
                VisibleCharactersStart = 0,
                VisibleCharactersEnd = 0
            },
            _ => new MaskingOptions
            {
                Mode = mode,
                MaskCharacter = '*',
                PreserveLength = true,
                VisibleCharactersStart = 0,
                VisibleCharactersEnd = 0
            }
        };
    }
}
