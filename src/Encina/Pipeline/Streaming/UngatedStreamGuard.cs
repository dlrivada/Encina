using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Encina.Sharding.Shadow.Behaviors;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Encina;

/// <summary>
/// How a stream request with ungated request pipeline steps was allowed to run.
/// </summary>
internal enum UngatedStreamExemption
{
    /// <summary>Not exempted: the stream is refused when it has ungated steps.</summary>
    None,

    /// <summary>Exempted by <see cref="EncinaConfiguration.AllowUngatedStreams"/>.</summary>
    GlobalSwitch,

    /// <summary>Exempted by <see cref="AllowUngatedStreamAttribute"/> on the request type.</summary>
    RequestAttribute
}

/// <summary>
/// Outcome of the ungated-stream check for one closed stream request type.
/// </summary>
/// <param name="UngatedSteps">Request pipeline steps that apply to the request type and would not run on the stream.</param>
/// <param name="Exemption">The opt-out that lets the stream run anyway, if any.</param>
/// <param name="Reason">The reason of <see cref="AllowUngatedStreamAttribute"/> when it is the exemption.</param>
internal sealed record UngatedStreamVerdict(IReadOnlyList<string> UngatedSteps, UngatedStreamExemption Exemption, string? Reason)
{
    /// <summary>Gets whether the dispatch must be refused.</summary>
    public bool IsRefused => UngatedSteps.Count > 0 && Exemption == UngatedStreamExemption.None;
}

/// <summary>
/// What every container built from one service collection shares with its <see cref="UngatedStreamGuard"/>: the
/// collection itself and the global opt-out.
/// </summary>
/// <remarks>
/// One instance is registered per collection by the first <c>AddEncina</c> call; the guard is registered through a
/// factory, so each container gets its own guard and its own verdict cache.
/// </remarks>
internal sealed class UngatedStreamGuardSettings
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UngatedStreamGuardSettings"/> class.
    /// </summary>
    /// <param name="services">The service collection the host is built from; read lazily.</param>
    public UngatedStreamGuardSettings(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        Services = services;
    }

    /// <summary>Gets the service collection the host is built from.</summary>
    public IServiceCollection Services { get; }

    /// <summary>
    /// Gets or sets the global opt-out, copied from <see cref="EncinaConfiguration.AllowUngatedStreams"/> by every
    /// <c>AddEncina</c> call (any call that sets it turns it on).
    /// </summary>
    public bool AllowUngatedStreams { get; set; }
}

/// <summary>
/// Refuses a stream dispatch when a request pipeline step registered for its request type would be skipped silently
/// (#4927, deny by default).
/// </summary>
/// <remarks>
/// <para>
/// <b>Detection.</b> <c>IEncina.Stream</c> runs only <see cref="IStreamPipelineBehavior{TRequest, TItem}"/> steps. The guard
/// reads every descriptor of the <see cref="IServiceCollection"/> the host is built from, whoever added it
/// (<see cref="EncinaConfiguration"/>, assembly scanning, a package's <c>AddEncina*</c> method or a direct
/// <c>services.Add*</c> call), lazily at the first dispatch of each closed stream request type. A non-keyed registration
/// under <see cref="IPipelineBehavior{TRequest, TResponse}"/>, <see cref="IRequestPreProcessor{TRequest}"/>,
/// <see cref="IRequestPostProcessor{TRequest, TResponse}"/>, <see cref="IRequestErrorProcessor{TRequest, TResponse}"/> or
/// <see cref="IRequestPostCommitProcessor{TRequest, TResponse}"/> applies to the stream request type when it is open
/// generic (whatever its constraints: an open generic gate runs for every request it can close over, and a stream
/// request is exactly what it cannot see) or closed over a request type the stream request type is assignable to.
/// Module behaviors are closed <see cref="IPipelineBehavior{TRequest, TResponse}"/> factory registrations and follow the
/// same rule.
/// </para>
/// <para>
/// An applicable step is gated when a registered stream behavior that closes over the stream's request and item types
/// is marked <see cref="StreamCounterpartAttribute"/> for its implementation type (the exact type, or its generic type
/// definition when the attribute names the definition: an attribute naming one closed type covers no other closing of
/// it), or when the step is neutral
/// (<see cref="StreamNeutralAttribute"/>, or one of Encina's own observability steps listed here). A step registered
/// through a factory has no readable implementation type, so it is never gated. Every other applicable step refuses
/// the stream unless <see cref="EncinaConfiguration.AllowUngatedStreams"/> (evaluated first) or
/// <see cref="AllowUngatedStreamAttribute"/> exempts it; both opt-outs are logged as warnings once per closed type.
/// </para>
/// <para>
/// The verdict is cached per closed (request, item) pair for the lifetime of the container (each container has its
/// own guard), so the service collection is read once per stream request type. Registrations made outside that
/// collection (the native registrations of a third-party container, or descriptors added to a copy of it) are not
/// visible to the guard.
/// </para>
/// </remarks>
internal sealed partial class UngatedStreamGuard
{
    internal const string FactoryRegistrationSuffix = " (factory registration)";

    private static readonly System.Collections.Generic.HashSet<Type> RequestStepDefinitions =
    [
        typeof(IPipelineBehavior<,>),
        typeof(IRequestPreProcessor<>),
        typeof(IRequestPostProcessor<,>),
        typeof(IRequestErrorProcessor<,>),
        typeof(IRequestPostCommitProcessor<,>)
    ];

    // Encina's own request steps that only observe; ValidationPipelineBehavior is a gate and is deliberately absent
    private static readonly Dictionary<Type, string> CoreNeutralSteps = new()
    {
        [typeof(CommandActivityPipelineBehavior<,>)] = "Records an OpenTelemetry activity for commands; it never rejects or changes the request.",
        [typeof(QueryActivityPipelineBehavior<,>)] = "Records an OpenTelemetry activity for queries; it never rejects or changes the request.",
        [typeof(CommandMetricsPipelineBehavior<,>)] = "Records command metrics; it never rejects or changes the request.",
        [typeof(QueryMetricsPipelineBehavior<,>)] = "Records query metrics; it never rejects or changes the request.",
        [typeof(ShadowReadPipelineBehavior<,>)] = "Samples a fire-and-forget shadow routing comparison after a query; it never rejects or changes the response.",
        [typeof(ShadowWritePipelineBehavior<,>)] = "Mirrors a successful command write to the shadow topology during a migration; it never rejects or changes the response, and a stream writes nothing to mirror."
    };

    private readonly UngatedStreamGuardSettings _settings;
    private readonly PipelineRegistrationSnapshot _snapshot;
    private readonly ConcurrentDictionary<(Type Request, Type Item), UngatedStreamVerdict> _verdicts = new();
    private readonly ConcurrentDictionary<Type, byte> _reportedNeutralSteps = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="UngatedStreamGuard"/> class.
    /// </summary>
    /// <param name="settings">The service collection and global opt-out shared by every container built from it.</param>
    public UngatedStreamGuard(UngatedStreamGuardSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _settings = settings;
        _snapshot = new PipelineRegistrationSnapshot(settings.Services);
    }

    /// <summary>
    /// Returns whether the stream dispatch of a closed request type must be refused and, if so, the error to yield.
    /// </summary>
    /// <param name="requestType">Runtime type of the stream request.</param>
    /// <param name="itemType">Item type of the stream.</param>
    /// <param name="logger">Logger of the dispatcher.</param>
    /// <param name="error">The refusal error when the method returns <see langword="true"/>.</param>
    public bool TryRefuse(Type requestType, Type itemType, ILogger logger, [NotNullWhen(true)] out EncinaError? error)
    {
        var verdict = GetVerdict(requestType, itemType, logger);
        if (!verdict.IsRefused)
        {
            error = null;
            return false;
        }

        var steps = string.Join(", ", verdict.UngatedSteps);
        Log.StreamRefused(logger, requestType.Name, steps);
        error = EncinaErrors.Create(
            EncinaErrorCodes.StreamUngatedStep,
            ErrorCategory.Internal,
            BuildRefusalMessage(requestType, verdict.UngatedSteps, steps),
            details: new Dictionary<string, object?>
            {
                ["requestType"] = requestType.FullName,
                ["itemType"] = itemType.FullName,
                ["ungatedSteps"] = verdict.UngatedSteps
            });
        return true;
    }

    private static string BuildRefusalMessage(Type requestType, IReadOnlyList<string> ungatedSteps, string steps)
    {
        var message = $"The stream request {requestType.Name} was refused: request pipeline steps registered for it would not run on "
            + $"IEncina.Stream ({steps}). Give each step a stream behavior marked [StreamCounterpart], declare it "
            + "[StreamNeutral] if it only observes, or exempt the request with [AllowUngatedStream].";

        // A factory registration hides its implementation type, so neither declaration can reach it
        return ungatedSteps.Any(static step => step.EndsWith(FactoryRegistrationSuffix, StringComparison.Ordinal))
            ? message + " A step registered through a factory delegate cannot be declared: register it by type to declare it, "
                + "or exempt the request."
            : message;
    }

    /// <summary>
    /// Returns the cached verdict of a closed stream request type, computing it (and logging an opt-out) on first use.
    /// </summary>
    /// <remarks>
    /// <see cref="Evaluate"/> computes the same verdict without the cache; <see cref="UngatedStreamStartupCheck"/> calls
    /// it once per registered closed stream handler.
    /// </remarks>
    internal UngatedStreamVerdict GetVerdict(Type requestType, Type itemType, ILogger logger)
    {
        var key = (requestType, itemType);
        if (_verdicts.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var verdict = Evaluate(requestType, itemType, logger);
        if (_verdicts.TryAdd(key, verdict))
        {
            ReportExemption(requestType, verdict, logger);
        }

        return _verdicts[key];
    }

    /// <summary>
    /// Computes the verdict of a closed stream request type from the current service collection, without caching.
    /// </summary>
    internal UngatedStreamVerdict Evaluate(Type requestType, Type itemType, ILogger logger)
    {
        var counterparts = GetStreamCounterparts(requestType, itemType);
        var ungated = FindUngated(descriptor => AppliesToStream(descriptor, requestType), counterparts, logger);
        return ungated.Count == 0
            ? new UngatedStreamVerdict(ungated, UngatedStreamExemption.None, null)
            : DecideExemption(requestType, ungated);
    }

    /// <summary>
    /// Computes the verdict shared by every stream request an open generic stream handler can serve, whose types are not
    /// known before the dispatch: every open generic request step applies, and only an open generic stream behavior
    /// covers it.
    /// </summary>
    /// <remarks>
    /// Only the global switch can exempt it, since there is no request type to read an attribute from.
    /// </remarks>
    internal UngatedStreamVerdict EvaluateOpenHandlers(ILogger logger)
    {
        var ungated = FindUngated(IsOpenRequestStep, GetOpenStreamCounterparts(), logger);
        return ungated.Count == 0
            ? new UngatedStreamVerdict(ungated, UngatedStreamExemption.None, null)
            : DecideExemption(requestType: null, ungated);
    }

    private System.Collections.ObjectModel.ReadOnlyCollection<string> FindUngated(
        Func<ServiceDescriptor, bool> applies,
        System.Collections.Generic.HashSet<Type> counterparts,
        ILogger logger)
    {
        var found = new List<string>();
        foreach (var descriptor in _settings.Services.ToArray())
        {
            if (applies(descriptor) && !IsGated(descriptor, counterparts, logger))
            {
                found.Add(Describe(descriptor));
            }
        }

        // A verdict is cached and shared by every dispatch, so its list must not be writable through a cast
        return found.AsReadOnly();
    }

    private UngatedStreamVerdict DecideExemption(Type? requestType, IReadOnlyList<string> ungated)
    {
        if (_settings.AllowUngatedStreams)
        {
            return new UngatedStreamVerdict(ungated, UngatedStreamExemption.GlobalSwitch, null);
        }

        var optOut = requestType?.GetCustomAttribute<AllowUngatedStreamAttribute>(inherit: false);
        return optOut is null
            ? new UngatedStreamVerdict(ungated, UngatedStreamExemption.None, null)
            : new UngatedStreamVerdict(ungated, UngatedStreamExemption.RequestAttribute, optOut.Reason);
    }

    /// <summary>
    /// Returns whether a registration is a request pipeline step that would apply to the stream request type.
    /// </summary>
    internal static bool AppliesToStream(ServiceDescriptor descriptor, Type requestType)
    {
        if (!IsRequestStep(descriptor))
        {
            return false;
        }

        // An open generic step runs for every request it can close over; a closed one only for its own request type
        var serviceType = descriptor.ServiceType;
        return serviceType.IsGenericTypeDefinition || serviceType.GenericTypeArguments[0].IsAssignableFrom(requestType);
    }

    /// <summary>
    /// Returns whether a registration is a request pipeline step, open generic or closed.
    /// </summary>
    internal static bool IsRequestStep(ServiceDescriptor descriptor)
        => !descriptor.IsKeyedService
            && descriptor.ServiceType.IsGenericType
            && RequestStepDefinitions.Contains(descriptor.ServiceType.GetGenericTypeDefinition());

    private static bool IsOpenRequestStep(ServiceDescriptor descriptor)
        => IsRequestStep(descriptor) && descriptor.ServiceType.IsGenericTypeDefinition;

    private bool IsGated(ServiceDescriptor descriptor, System.Collections.Generic.HashSet<Type> counterparts, ILogger logger)
    {
        var implementation = GetImplementationType(descriptor);
        if (implementation is null)
        {
            // A factory registration hides its type, so nothing can be declared for it
            return false;
        }

        var step = Normalize(implementation);
        return HasCounterpart(implementation, step, counterparts) || IsNeutral(step, logger);
    }

    // A counterpart names either the exact step type or its generic type definition; naming one closed type covers no
    // other closing of the same definition
    private static bool HasCounterpart(Type implementation, Type step, System.Collections.Generic.HashSet<Type> counterparts)
        => counterparts.Contains(implementation) || (step != implementation && counterparts.Contains(step));

    // Neutrality is a property of the step's code, so it is read from the generic type definition
    private bool IsNeutral(Type step, ILogger logger)
    {
        var reason = GetNeutralReason(step);
        if (reason is null)
        {
            return false;
        }

        if (_reportedNeutralSteps.TryAdd(step, 0))
        {
            Log.NeutralStep(logger, step.ToString(), reason);
        }

        return true;
    }

    private static string? GetNeutralReason(Type step)
        => CoreNeutralSteps.GetValueOrDefault(step) ?? step.GetCustomAttribute<StreamNeutralAttribute>(inherit: false)?.Reason;

    private System.Collections.Generic.HashSet<Type> GetStreamCounterparts(Type requestType, Type itemType)
    {
        var streamBehaviorType = typeof(IStreamPipelineBehavior<,>).MakeGenericType(requestType, itemType);
        return ReadCounterparts(_snapshot.GetRegistrations(streamBehaviorType).Select(static r => r.ImplementationType));
    }

    private System.Collections.Generic.HashSet<Type> GetOpenStreamCounterparts()
        => ReadCounterparts(_settings.Services
            .ToArray()
            .Where(static d => !d.IsKeyedService && d.ServiceType == typeof(IStreamPipelineBehavior<,>))
            .Select(GetImplementationType)
            .Where(static t => t is null || HasNoExtraConstraint(t)));

    // Dispatch closes an open stream behavior over a request only when the request satisfies every generic constraint of
    // the behavior and skips it otherwise, so an open behavior with a constraint beyond IStreamRequest<TItem> (another
    // interface, class, struct or new()) does not cover every stream the open handlers can serve
    private static bool HasNoExtraConstraint(Type behavior)
    {
        if (!behavior.IsGenericTypeDefinition)
        {
            return false;
        }

        var contract = Array.Find(
            behavior.GetInterfaces(),
            static i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IStreamPipelineBehavior<,>));
        if (contract is null)
        {
            return false;
        }

        var arguments = contract.GetGenericArguments();
        foreach (var parameter in behavior.GetGenericArguments())
        {
            if ((parameter.GenericParameterAttributes & GenericParameterAttributes.SpecialConstraintMask) != 0)
            {
                return false;
            }

            var constraints = parameter.GetGenericParameterConstraints();
            var isRequest = parameter.GenericParameterPosition == arguments[0].GenericParameterPosition;
            if (!(constraints.Length == 0 || (isRequest && IsOnlyStreamRequestOfItem(constraints, arguments[1]))))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsOnlyStreamRequestOfItem(Type[] constraints, Type item)
        => constraints.Length == 1
            && constraints[0].IsGenericType
            && constraints[0].GetGenericTypeDefinition() == typeof(IStreamRequest<>)
            && constraints[0].GetGenericArguments()[0].GenericParameterPosition == item.GenericParameterPosition;

    private static System.Collections.Generic.HashSet<Type> ReadCounterparts(IEnumerable<Type?> streamBehaviorTypes)
    {
        var counterparts = new System.Collections.Generic.HashSet<Type>();
        foreach (var type in streamBehaviorTypes)
        {
            var attributes = type?.GetCustomAttributes<StreamCounterpartAttribute>(inherit: false) ?? [];
            foreach (var attribute in attributes)
            {
                counterparts.Add(attribute.RequestStepType);
            }
        }

        return counterparts;
    }

    private static Type? GetImplementationType(ServiceDescriptor descriptor)
        => descriptor.ImplementationType ?? descriptor.ImplementationInstance?.GetType();

    private static Type Normalize(Type type)
        => type.IsGenericType && !type.IsGenericTypeDefinition ? type.GetGenericTypeDefinition() : type;

    private static string Describe(ServiceDescriptor descriptor)
        => GetImplementationType(descriptor)?.ToString() ?? $"{descriptor.ServiceType}{FactoryRegistrationSuffix}";

    private static void ReportExemption(Type requestType, UngatedStreamVerdict verdict, ILogger logger)
    {
        if (verdict.Exemption == UngatedStreamExemption.GlobalSwitch)
        {
            Log.ExemptedByGlobalSwitch(logger, requestType.Name, string.Join(", ", verdict.UngatedSteps));
        }
        else if (verdict.Exemption == UngatedStreamExemption.RequestAttribute)
        {
            Log.ExemptedByAttribute(logger, requestType.Name, verdict.Reason!, string.Join(", ", verdict.UngatedSteps));
        }
    }

    /// <summary>
    /// Log messages of the ungated-stream check. Event IDs: 10077-10080 (see <c>EventIdRanges.Core</c>).
    /// </summary>
    private static partial class Log
    {
        [LoggerMessage(EventId = 10077, Level = LogLevel.Error, Message = "The stream {RequestType} was refused: request pipeline steps registered for it have no stream counterpart and are not declared neutral: {UngatedSteps}.")]
        public static partial void StreamRefused(ILogger logger, string requestType, string ungatedSteps);

        [LoggerMessage(EventId = 10078, Level = LogLevel.Warning, Message = "The stream {RequestType} runs without these request pipeline steps, exempted by the global switch EncinaConfiguration.AllowUngatedStreams: {UngatedSteps}.")]
        public static partial void ExemptedByGlobalSwitch(ILogger logger, string requestType, string ungatedSteps);

        [LoggerMessage(EventId = 10079, Level = LogLevel.Warning, Message = "The stream {RequestType} runs without these request pipeline steps, exempted by [AllowUngatedStream] ({Reason}): {UngatedSteps}.")]
        public static partial void ExemptedByAttribute(ILogger logger, string requestType, string reason, string ungatedSteps);

        [LoggerMessage(EventId = 10080, Level = LogLevel.Information, Message = "The request pipeline step {StepType} is declared neutral for streams: {Reason}")]
        public static partial void NeutralStep(ILogger logger, string stepType, string reason);
    }
}
