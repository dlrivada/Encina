using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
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
    private readonly ConcurrentDictionary<Type, JsonKeys> _jsonKeys = new();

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
            var masked = MaskNode(obj!, type, properties, logContextOnly);
            if (masked is null)
            {
                return obj;
            }

            maskedCount = masked.Applied.Count;

            var result = RequireCopy(masked.Node.Deserialize<T>(_jsonOptions), type);
            VerifyCopy(masked, result!);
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
    /// The JSON copy of one object after masking, with what the verification of the deserialized copy
    /// needs: the properties masked by attribute, the root-level members redacted by a field pattern and
    /// the decorated properties that apply to the context.
    /// </summary>
    private sealed record MaskedNode(
        JsonNode Node,
        object Original,
        Type Type,
        PropertyMaskingMetadata[] Properties,
        bool LogContextOnly,
        List<(PropertyMaskingMetadata Property, string MaskedValue)> Applied,
        List<MemberInfo> RedactedMembers,
        List<string> UnlocatedKeys,
        bool FieldsRedacted);

    /// <summary>
    /// Serializes <paramref name="obj"/>, masks the decorated properties and then the sensitive field
    /// patterns in the JSON node. Returns <c>null</c> when the root is not an object that needs masking
    /// (the caller returns the object unchanged).
    /// </summary>
    private MaskedNode? MaskNode(
        object obj,
        Type type,
        PropertyMaskingMetadata[] properties,
        bool logContextOnly)
    {
        // Fail closed: a serialization failure propagates (the callers log and fail the operation);
        // the unmasked object is never returned.
        var json = JsonSerializer.Serialize(obj, type, _jsonOptions);
        var node = JsonNode.Parse(json);

        if (!TryGetObjectRoot(node, type, properties, logContextOnly, out var jsonObj))
        {
            return null;
        }

        EnsureObjectContract(type, properties, logContextOnly);

        var applied = new List<(PropertyMaskingMetadata Property, string MaskedValue)>();
        foreach (var prop in properties)
        {
            if (TryMaskNodeProperty(jsonObj, type, prop, logContextOnly, out var maskedValue))
            {
                applied.Add((prop, maskedValue));
            }
        }

        // The patterns run last and win: note the root-level members they will redact before they do.
        var redactedMembers = FindRedactedRootMembers(jsonObj, type, out var unlocatedKeys);
        var fieldsRedacted = MaskSensitiveFieldsInNode(jsonObj);

        return new MaskedNode(
            node!, obj, type, properties, logContextOnly, applied, redactedMembers, unlocatedKeys, fieldsRedacted);
    }

    /// <summary>
    /// Fails closed when a type that has decorated members applying to the context is not serialized
    /// through the object contract of the serializer (for example a type with its own
    /// <c>JsonConverter</c>): its members cannot be located in the JSON, and the copy may not be an
    /// instance of the type (declared as <c>object</c>), so nothing could verify the result.
    /// </summary>
    private void EnsureObjectContract(Type type, PropertyMaskingMetadata[] properties, bool logContextOnly)
    {
        if (GetJsonKeys(type).IsObjectContract)
        {
            return;
        }

        var applicable = properties
            .Where(p => AppliesToContext(p, logContextOnly))
            .Select(p => p.Property.Name)
            .ToArray();

        if (applicable.Length > 0)
        {
            throw new InvalidOperationException(
                $"Type '{type.Name}' is not serialized through the object contract, so its decorated "
                + $"members ({string.Join(", ", applicable)}) cannot be located and masked.");
        }
    }

    /// <summary>
    /// Fails closed when the deserialized copy does not hold what masking promised: an attribute-masked
    /// property that did not take effect, a decorated property that could not be located and still holds a
    /// value, or a member redacted by a field pattern that the copy recomputed (a get-only property).
    /// </summary>
    private void VerifyCopy(MaskedNode masked, object copy)
    {
        EnsureMasked(copy, masked.Type, ExpectAfterFieldPatterns(masked.Type, masked.Applied));
        EnsureLocatedOrEmpty(masked, copy);
        EnsureRedacted(copy, masked.Type, masked.RedactedMembers);
        EnsureUnlocatedRedacted(copy, masked.Type, masked.UnlocatedKeys);
    }

    /// <summary>
    /// Returns the value each attribute-masked property must hold once the sensitive field patterns have
    /// run. The patterns run last and win (they redact the whole root-level key whose name matches), so a
    /// property whose JSON key matches a pattern must end up as <see cref="RedactedValue"/>; any other keeps
    /// its attribute mask. Nothing else is accepted, so a located and masked property that did not take
    /// effect on the copy still fails the check. A property that could not be located in the JSON is not
    /// in the list: <see cref="EnsureLocatedOrEmpty"/> covers it.
    /// </summary>
    private List<(PropertyMaskingMetadata Property, string MaskedValue)> ExpectAfterFieldPatterns(
        Type type,
        List<(PropertyMaskingMetadata Property, string MaskedValue)> applied)
    {
        var expected = new List<(PropertyMaskingMetadata Property, string MaskedValue)>(applied.Count);
        foreach (var (property, maskedValue) in applied)
        {
            var key = ResolveJsonKey(type, property.Property);
            var final = key is not null && IsSensitiveField(key) ? RedactedValue : maskedValue;
            expected.Add((property, final));
        }

        return expected;
    }

    /// <summary>
    /// Fails closed for a decorated property that applies to the context, had a non-empty value on the
    /// original, was not masked and still holds a non-empty value on the copy. Such a property was not
    /// located in the JSON (<c>[JsonIgnore]</c>, a converter that does not write a string) or is computed
    /// by its getter, so the copy shows what the original showed. Equality with the original is not
    /// required: an ignored property with a setter is empty on the copy and does not fail. A property whose
    /// copy holds a non-empty default value also fails (accepted cost: it cannot be told from a leak).
    /// </summary>
    private static void EnsureLocatedOrEmpty(MaskedNode masked, object copy)
    {
        foreach (var property in masked.Properties)
        {
            if (LeavesAValueOnCopy(masked, property, copy))
            {
                throw new InvalidOperationException(
                    $"PII property '{property.Property.Name}' of type '{masked.Type.Name}' is marked "
                    + $"[{DescribeAttribute(property)}] but could not be located and masked, and the copy still holds a value.");
            }
        }
    }

    private static bool LeavesAValueOnCopy(MaskedNode masked, PropertyMaskingMetadata property, object copy)
    {
        // An indexer has no value to read without arguments and is never serialized.
        if (!AppliesToContext(property, masked.LogContextOnly)
            || IsApplied(masked.Applied, property)
            || property.Property.GetIndexParameters().Length > 0)
        {
            return false;
        }

        return property.Property.DeclaringType!.IsInstanceOfType(copy)
            && HasStringValue(property, masked.Original)
            && HasStringValue(property, copy);
    }

    private static bool HasStringValue(PropertyMaskingMetadata property, object instance) =>
        !string.IsNullOrEmpty(property.GetValue(instance) as string);

    private static bool IsApplied(
        List<(PropertyMaskingMetadata Property, string MaskedValue)> applied,
        PropertyMaskingMetadata property)
    {
        foreach (var (appliedProperty, _) in applied)
        {
            if (appliedProperty.Property == property.Property)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Returns the string members (properties, or fields included by the serializer), by their CLR member,
    /// whose root-level JSON key matches a sensitive field pattern and holds a non-empty value: the pattern
    /// replaces the value in the node, and the copy must hold <see cref="RedactedValue"/>. A key that the
    /// object contract of the type does not map to a member (the type has its own <c>JsonConverter</c>, or
    /// the key is an extension-data entry or a dictionary key) is returned in <paramref name="unlocatedKeys"/>
    /// and verified on the serialized copy instead. Nested members are not checked.
    /// </summary>
    private List<MemberInfo> FindRedactedRootMembers(JsonObject root, Type type, out List<string> unlocatedKeys)
    {
        var members = new List<MemberInfo>();
        unlocatedKeys = [];
        var byKey = GetJsonKeys(type).ByKey;
        foreach (var (key, value) in root)
        {
            if (!IsRedactedRootValue(key, value))
            {
                continue;
            }

            if (!byKey.TryGetValue(key, out var member))
            {
                unlocatedKeys.Add(key);
            }
            else if (GetMemberType(member) == typeof(string))
            {
                members.Add(member);
            }
        }

        return members;
    }

    private bool IsRedactedRootValue(string key, JsonNode? value) =>
        IsSensitiveField(key) && HasContent(value);

    // A non-empty scalar, array or object: the pattern overwrites all of them with RedactedValue.
    private static bool HasContent(JsonNode? node) => node switch
    {
        JsonValue value => !string.IsNullOrEmpty(value.ToString()),
        JsonArray array => array.Count > 0,
        JsonObject obj => obj.Count > 0,
        _ => false,
    };

    // Only properties and fields are admitted by BuildJsonKeys.
    private static Type GetMemberType(MemberInfo member) =>
        member is PropertyInfo property ? property.PropertyType : ((FieldInfo)member).FieldType;

    private static object? ReadMember(MemberInfo member, object instance) =>
        member is PropertyInfo property ? property.GetValue(instance) : ((FieldInfo)member).GetValue(instance);

    private static void EnsureRedacted(object copy, Type type, List<MemberInfo> members)
    {
        foreach (var member in members)
        {
            // A member declared on a derived type does not exist on a copy deserialized as its base type.
            if (member.DeclaringType!.IsInstanceOfType(copy)
                && !string.Equals(ReadMember(member, copy) as string, RedactedValue, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"Member '{member.Name}' of type '{type.Name}' matches a sensitive field pattern "
                    + "but could not be redacted on the copy.");
            }
        }
    }

    /// <summary>
    /// Fails closed when a key redacted by a field pattern that the object contract does not map to a
    /// member (a type with its own <c>JsonConverter</c>) leaves a value other than
    /// <see cref="RedactedValue"/> once the copy is serialized again: the converter recomputed it, wrote
    /// it under another spelling of the key, or the copy does not serialize to an object. A key the copy
    /// does not write, or writes as <c>null</c> or empty, holds nothing to leak. The message names the
    /// type only (a key of a converter or dictionary can be data), never a key or a value.
    /// </summary>
    private void EnsureUnlocatedRedacted(object copy, Type type, List<string> keys)
    {
        if (keys.Count == 0)
        {
            return;
        }

        if (JsonSerializer.SerializeToNode(copy, copy.GetType(), _jsonOptions) is not JsonObject written
            || HoldsUnredactedUnmappedKey(written, GetJsonKeys(type).ByKey))
        {
            throw new InvalidOperationException(
                $"Type '{type.Name}' has a member matching a sensitive field pattern "
                + "that could not be redacted on the copy.");
        }
    }

    private bool HoldsUnredactedUnmappedKey(JsonObject written, Dictionary<string, MemberInfo> mapped)
    {
        foreach (var (key, node) in written)
        {
            if (IsSensitiveField(key) && !mapped.ContainsKey(key) && HasContent(node) && !IsRedactedNode(node))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsRedactedNode(JsonNode? node) =>
        node is JsonValue value
        && value.TryGetValue<string>(out var text)
        && string.Equals(text, RedactedValue, StringComparison.Ordinal);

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
        Type type,
        PropertyMaskingMetadata prop,
        bool logContextOnly,
        out string maskedValue)
    {
        maskedValue = string.Empty;

        if (SkipsContext(prop, logContextOnly))
        {
            return false;
        }

        // Not serialized ([JsonIgnore]) or serialized under no key of this property: nothing to mask here,
        // EnsureLocatedOrEmpty decides on the copy.
        var propertyName = ResolveJsonKey(type, prop.Property);
        if (propertyName is null)
        {
            return false;
        }

        EnsureValueNode(jsonObj[propertyName], type, prop);

        var originalValue = ReadStringValue(jsonObj, propertyName);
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

    // A node that is not a JSON value (a converter writing an object or an array) cannot be masked here,
    // whatever type the copy is deserialized as.
    private static void EnsureValueNode(JsonNode? node, Type type, PropertyMaskingMetadata prop)
    {
        if (node is null or JsonValue)
        {
            return;
        }

        throw new InvalidOperationException(
            $"PII property '{prop.Property.Name}' of type '{type.Name}' is marked "
            + $"[{DescribeAttribute(prop)}] but is serialized as a JSON {node.GetValueKind()}, not a value, so it cannot be masked.");
    }

    private static string? ReadStringValue(JsonObject jsonObj, string key) =>
        (jsonObj[key] as JsonValue)?.ToString();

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
    /// Interim guard (#3332) until #5670 masks non-object roots. The message names the type, the root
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

        // A member that hides a decorated one carries the attribute of the hidden member.
        var source = PIIPropertyScanner.ResolveAttributeSource(prop.Property);
        return Attribute.IsDefined(source, typeof(Attributes.PIIAttribute), inherit: true) ? "PII" : "SensitiveData";
    }

    /// <summary>
    /// Returns the JSON key under which the serializer writes <paramref name="property"/> of
    /// <paramref name="type"/> (<c>[JsonPropertyName]</c>, then the naming policy), or <c>null</c> when it
    /// is not serialized. The serializer's own contract answers, so inherited and hidden members, ignored
    /// members and any contract change are honored.
    /// </summary>
    private string? ResolveJsonKey(Type type, PropertyInfo property) =>
        GetJsonKeys(type).ByMember.GetValueOrDefault((property.DeclaringType!, property.MetadataToken));

    private JsonKeys GetJsonKeys(Type type) =>
        _jsonKeys.GetOrAdd(type, static (t, self) => self.BuildJsonKeys(t), this);

    private JsonKeys BuildJsonKeys(Type type)
    {
        var byMember = new Dictionary<(Type Declaring, int Token), string>();
        var byKey = new Dictionary<string, MemberInfo>(StringComparer.Ordinal);

        var typeInfo = _jsonOptions.GetTypeInfo(type);
        var isObject = typeInfo.Kind == JsonTypeInfoKind.Object;
        if (isObject)
        {
            MapMembers(typeInfo, byMember, byKey);
        }

        return new JsonKeys(byMember, byKey, isObject);
    }

    private static void MapMembers(
        JsonTypeInfo typeInfo,
        Dictionary<(Type Declaring, int Token), string> byMember,
        Dictionary<string, MemberInfo> byKey)
    {
        foreach (var info in typeInfo.Properties)
        {
            if (AsPropertyOrField(info) is { } member)
            {
                byMember[(member.DeclaringType!, member.MetadataToken)] = info.Name;
                byKey[info.Name] = member;
            }
        }
    }

    // Properties, and public fields the serializer includes ([JsonInclude]).
    private static MemberInfo? AsPropertyOrField(JsonPropertyInfo info) =>
        info.AttributeProvider as MemberInfo is { MemberType: MemberTypes.Property or MemberTypes.Field } member
            ? member
            : null;

    /// <summary>The JSON keys the serializer uses for the properties of one type.</summary>
    private sealed record JsonKeys(
        Dictionary<(Type Declaring, int Token), string> ByMember,
        Dictionary<string, MemberInfo> ByKey,
        bool IsObjectContract);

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

        var masked = MaskNode(obj!, type, [], logContextOnly: false);
        if (masked is not { FieldsRedacted: true })
        {
            return obj;
        }

        var result = RequireCopy(masked.Node.Deserialize<T>(_jsonOptions), type);
        VerifyCopy(masked, result!);
        return result;
    }

    /// <summary>
    /// Fails closed when the serializer returns no copy (a converter whose <c>Read</c> returns
    /// <c>null</c>): the original, whose nested members were not redacted, is never returned instead.
    /// </summary>
    private static T RequireCopy<T>(T? copy, Type type) =>
        copy ?? throw new InvalidOperationException(
            $"Type '{type.Name}' could not be copied after masking: the serializer returned no copy.");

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
        var masked = MaskNode(obj, type, properties, logContextOnly);
        if (masked is null)
        {
            return obj;
        }

        var result = RequireCopy(masked.Node.Deserialize(type, _jsonOptions), type);
        VerifyCopy(masked, result);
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
