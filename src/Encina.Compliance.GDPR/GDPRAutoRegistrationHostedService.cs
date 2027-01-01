using Encina.Compliance.GDPR.Diagnostics;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Encina.Compliance.GDPR;

/// <summary>
/// Hosted service that auto-registers processing activities from assembly attributes at startup.
/// </summary>
/// <remarks>
/// The registry can be registered as scoped (EF Core does), so the service resolves it from a scope
/// that lives for the registration only. It runs once at startup: a failure there fails the host start.
/// Auto-registration only works with <see cref="InMemoryProcessingActivityRegistry"/>: with any other
/// registry it registers nothing and logs a warning, and the application registers those processing
/// activities itself.
/// </remarks>
internal sealed class GDPRAutoRegistrationHostedService : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly GDPRAutoRegistrationDescriptor _descriptor;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<GDPRAutoRegistrationHostedService> _logger;

    public GDPRAutoRegistrationHostedService(
        IServiceScopeFactory scopeFactory,
        GDPRAutoRegistrationDescriptor descriptor,
        TimeProvider timeProvider,
        ILogger<GDPRAutoRegistrationHostedService> logger)
    {
        ArgumentNullException.ThrowIfNull(scopeFactory);
        ArgumentNullException.ThrowIfNull(descriptor);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _scopeFactory = scopeFactory;
        _descriptor = descriptor;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var registry = scope.ServiceProvider.GetRequiredService<IProcessingActivityRegistry>();

        if (registry is InMemoryProcessingActivityRegistry inMemoryRegistry)
        {
            var count = inMemoryRegistry.AutoRegisterFromAssemblies(_descriptor.Assemblies, _timeProvider);
            _logger.AutoRegistrationCompleted(count, _descriptor.Assemblies.Count);
        }
        else
        {
            _logger.AutoRegistrationSkipped(registry.GetType().Name);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
