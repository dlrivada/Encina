using Encina.Compliance.Retention.Services;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Encina.Compliance.Retention;

/// <summary>
/// Hosted service that logs the explicit tenancy opt-out at startup when no seeding service is registered.
/// </summary>
/// <remarks>
/// It only evaluates <see cref="RetentionTenantScope.SkipsSeeding"/> (which logs the opt-out once per options
/// instance). It creates no policy and registers no policy descriptor, so it cannot change what the seeding
/// service of another <c>AddEncinaRetention</c> call stores.
/// </remarks>
internal sealed class RetentionTenantOptOutHostedService : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<RetentionTenantOptOutHostedService> _logger;
    private readonly RetentionOptions _options;

    public RetentionTenantOptOutHostedService(
        IOptions<RetentionOptions> options,
        IServiceScopeFactory scopeFactory,
        ILogger<RetentionTenantOptOutHostedService> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(scopeFactory);
        ArgumentNullException.ThrowIfNull(logger);

        _options = options.Value;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();

        _ = RetentionTenantScope.SkipsSeeding(_options, scope.ServiceProvider, _logger);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
