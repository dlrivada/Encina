using Encina.Compliance.BreachNotification.Abstractions;
using Encina.Compliance.NIS2.Diagnostics;
using Encina.Diagnostics;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Encina.Compliance.NIS2;

/// <summary>
/// Fails the host start when NIS2 is registered without BreachNotification (ADR-050): NIS2 forwards
/// every reported incident to <see cref="IBreachNotificationService"/>, so an incident could otherwise
/// be reported and never recorded.
/// </summary>
/// <remarks>
/// The service is resolved from a scope of its own, not only checked for registration, so a missing
/// dependency of the breach service (for example <c>AddBreachNotificationAggregates</c>) also fails the
/// start. <see cref="ResolveBreachService"/> is the same check for applications that run without a host:
/// the incident handler factory calls it.
/// </remarks>
internal sealed class NIS2BreachForwardingStartupCheck : IHostedService
{
    internal const string MissingBreachNotificationMessage =
        "The NIS2 module requires BreachNotification (ADR-050): every reported NIS2 incident is recorded "
        + "as a breach, and IBreachNotificationService cannot be resolved. Call "
        + "AddEncinaBreachNotification() and AddBreachNotificationAggregates(), and register what the breach "
        + "service depends on: Marten (AddMarten and AddEncinaMarten) and an IRequestContext. "
        + "The inner exception names the missing service.";

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<NIS2BreachForwardingStartupCheck> _logger;

    public NIS2BreachForwardingStartupCheck(
        IServiceScopeFactory scopeFactory,
        ILogger<NIS2BreachForwardingStartupCheck> logger)
    {
        ArgumentNullException.ThrowIfNull(scopeFactory);
        ArgumentNullException.ThrowIfNull(logger);

        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    /// <summary>
    /// Resolves <see cref="IBreachNotificationService"/> and wraps any failure in an
    /// <see cref="InvalidOperationException"/> that names the requirement and the fix.
    /// </summary>
    internal static IBreachNotificationService ResolveBreachService(IServiceProvider serviceProvider)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);

        try
        {
            return serviceProvider.GetRequiredService<IBreachNotificationService>();
        }
        // No cancellation token reaches this resolution, so an OperationCanceledException from a
        // factory is a resolution failure like any other and must stop the host with the same message.
        catch (Exception ex)
        {
            throw new InvalidOperationException(MissingBreachNotificationMessage, ex);
        }
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();

        try
        {
            ResolveBreachService(scope.ServiceProvider);
        }
        catch (InvalidOperationException ex)
        {
            _logger.BreachForwardingUnavailable(ex.ForLogging());
            throw;
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
