using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Encina;

/// <summary>
/// Fails the host startup when a registered stream request handler would be served without a request pipeline step
/// registered for it (#4928, deny by default), so the misconfiguration shows at deployment instead of at the first
/// stream dispatch.
/// </summary>
/// <remarks>
/// <para>
/// Every closed <c>IStreamRequestHandler&lt;,&gt;</c> registration is evaluated with the rule of
/// <see cref="UngatedStreamGuard"/>. An open generic stream handler has no request type to evaluate, so with one
/// registered every open generic request step needs an open generic stream counterpart or a neutral declaration, and
/// every request step closed over a stream request type is evaluated for that type. An application without stream
/// handlers always starts.
/// </para>
/// <para>
/// The global switch <see cref="EncinaConfiguration.AllowUngatedStreams"/> is reported as a warning on every start, and
/// the neutral steps the check meets are logged by the guard. An application without a host never runs this check and
/// relies on the refusal at dispatch.
/// </para>
/// </remarks>
internal sealed partial class UngatedStreamStartupCheck : IHostedService
{
    private const string OpenHandlersName = "open generic stream handlers";

    private readonly UngatedStreamGuard _guard;
    private readonly UngatedStreamGuardSettings _settings;
    private readonly ILogger _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="UngatedStreamStartupCheck"/> class.
    /// </summary>
    /// <param name="guard">The guard that holds the detection rule.</param>
    /// <param name="settings">The service collection the host is built from and the global opt-out.</param>
    /// <param name="logger">The logger; absent when the application registers no logging.</param>
    public UngatedStreamStartupCheck(
        UngatedStreamGuard guard,
        UngatedStreamGuardSettings settings,
        ILogger<UngatedStreamStartupCheck>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(settings);
        _guard = guard;
        _settings = settings;
        _logger = logger ?? (ILogger)NullLogger.Instance;
    }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">
    /// Thrown when a stream request handler is registered and a request pipeline step would not run on its streams.
    /// </exception>
    public Task StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var verdicts = InspectStreamHandlers();
        if (_settings.AllowUngatedStreams)
        {
            ReportGlobalSwitch(verdicts);
        }

        var refused = verdicts.Where(static v => v.Verdict.IsRefused).ToList();
        return refused.Count == 0
            ? Task.CompletedTask
            : throw new InvalidOperationException(BuildFailureMessage(refused));
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private List<(string Stream, UngatedStreamVerdict Verdict)> InspectStreamHandlers()
    {
        var services = _settings.Services.ToArray();
        var servesOpenGenerics = services.Any(static d => IsStreamHandler(d) && d.ServiceType.IsGenericTypeDefinition);

        var streams = services
            .Where(static d => IsStreamHandler(d) && !d.ServiceType.IsGenericTypeDefinition)
            .Select(static d => (Request: d.ServiceType.GenericTypeArguments[0], Item: d.ServiceType.GenericTypeArguments[1]));

        if (servesOpenGenerics)
        {
            streams = streams.Concat(services.SelectMany(GetStreamsOfClosedStep));
        }

        var verdicts = streams
            .Distinct()
            .Select(s => (s.Request.Name, _guard.Evaluate(s.Request, s.Item, _logger)))
            .ToList();

        if (servesOpenGenerics)
        {
            verdicts.Add((OpenHandlersName, _guard.EvaluateOpenHandlers(_logger)));
        }

        return verdicts;
    }

    private static bool IsStreamHandler(ServiceDescriptor descriptor)
        => !descriptor.IsKeyedService
            && descriptor.ServiceType.IsGenericType
            && descriptor.ServiceType.GetGenericTypeDefinition() == typeof(IStreamRequestHandler<,>);

    // A request step closed over a type that is also a stream request applies to the stream an open handler serves
    private static IEnumerable<(Type Request, Type Item)> GetStreamsOfClosedStep(ServiceDescriptor descriptor)
    {
        if (!UngatedStreamGuard.IsRequestStep(descriptor) || descriptor.ServiceType.IsGenericTypeDefinition)
        {
            return [];
        }

        var requestType = descriptor.ServiceType.GenericTypeArguments[0];
        return requestType
            .GetInterfaces()
            .Where(static i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IStreamRequest<>))
            .Select(i => (requestType, i.GenericTypeArguments[0]));
    }

    private void ReportGlobalSwitch(List<(string Stream, UngatedStreamVerdict Verdict)> verdicts)
    {
        var skipped = verdicts.SelectMany(static v => v.Verdict.UngatedSteps).Distinct().ToList();
        Log.GlobalSwitchOn(_logger, skipped.Count == 0 ? "none" : string.Join(", ", skipped));
    }

    private static string BuildFailureMessage(List<(string Stream, UngatedStreamVerdict Verdict)> refused)
    {
        var streams = string.Join("; ", refused.Select(static r => $"{r.Stream}: {string.Join(", ", r.Verdict.UngatedSteps)}"));
        var message = "Encina cannot start: stream request handlers are registered and request pipeline steps would not run "
            + $"on IEncina.Stream ({streams}). Give each step a stream behavior marked [StreamCounterpart], declare it "
            + "[StreamNeutral] if it only observes, exempt the request with [AllowUngatedStream], or set "
            + "EncinaConfiguration.AllowUngatedStreams (the only exemption for an open generic stream handler).";

        // A factory registration hides its implementation type, so neither declaration can reach it
        var hasFactoryStep = refused
            .SelectMany(static r => r.Verdict.UngatedSteps)
            .Any(static step => step.EndsWith(UngatedStreamGuard.FactoryRegistrationSuffix, StringComparison.Ordinal));
        return hasFactoryStep
            ? message + " A step registered through a factory delegate cannot be declared: register it by type to declare it."
            : message;
    }

    /// <summary>
    /// Log messages of the startup check. Event ID: 10091 (see <c>EventIdRanges.Core</c>).
    /// </summary>
    private static partial class Log
    {
        [LoggerMessage(EventId = 10091, Level = LogLevel.Warning, Message = "EncinaConfiguration.AllowUngatedStreams is on: stream requests run without the request pipeline steps that have no stream counterpart. Skipped by the registered stream handlers: {UngatedSteps}.")]
        public static partial void GlobalSwitchOn(ILogger logger, string ungatedSteps);
    }
}
