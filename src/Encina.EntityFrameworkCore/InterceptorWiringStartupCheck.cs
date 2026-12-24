using Encina.DomainModeling.Auditing;
using Encina.EntityFrameworkCore.Auditing;
using Encina.EntityFrameworkCore.SoftDelete;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Encina.EntityFrameworkCore;

/// <summary>
/// The interceptors <c>AddEncinaEntityFrameworkCore&lt;TDbContext&gt;</c> was asked to attach to
/// <typeparamref name="TDbContext"/>.
/// </summary>
/// <typeparam name="TDbContext">The context type.</typeparam>
/// <param name="Auditing">Whether <c>UseAuditing</c> is enabled.</param>
/// <param name="SoftDelete">Whether <c>UseSoftDelete</c> is enabled.</param>
/// <param name="LogChangesToStore">Whether <c>AuditingOptions.LogChangesToStore</c> is enabled.</param>
internal sealed record InterceptorWiringExpectations<TDbContext>(bool Auditing, bool SoftDelete, bool LogChangesToStore)
    where TDbContext : DbContext;

/// <summary>
/// Fails the host start when an enabled option cannot work, instead of leaving it silently ignored (#5612): the
/// resolved options of <typeparamref name="TDbContext"/> must hold each enabled interceptor (a context registered
/// as <c>AddDbContext&lt;TService, TImplementation&gt;</c> gets its configuration on the implementation type only,
/// so <typeparamref name="TDbContext"/> would never receive it), and <c>LogChangesToStore</c> needs an
/// <see cref="IAuditLogStore"/>.
/// </summary>
/// <typeparam name="TDbContext">The context type the interceptors are attached to.</typeparam>
internal sealed class InterceptorWiringStartupCheck<TDbContext>(
    IServiceProvider services,
    InterceptorWiringExpectations<TDbContext> expectations) : IHostedService
    where TDbContext : DbContext
{
    /// <inheritdoc/>
    public Task StartAsync(CancellationToken cancellationToken)
    {
        Verify();
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    internal void Verify()
    {
        if (expectations.LogChangesToStore && !HasAuditLogStore())
        {
            throw new InvalidOperationException(
                $"AuditingOptions.LogChangesToStore is enabled for {typeof(TDbContext).Name} but no IAuditLogStore is registered: enable UseAuditLogStore or register your own store.");
        }

        if (!expectations.Auditing && !expectations.SoftDelete)
        {
            return;
        }

        using var scope = services.CreateScope();
        var interceptors = scope.ServiceProvider.GetService<DbContextOptions<TDbContext>>()
            ?.FindExtension<CoreOptionsExtension>()?.Interceptors?.ToList() ?? [];

        if (expectations.Auditing && !interceptors.OfType<AuditInterceptor>().Any())
        {
            throw NotAttached("UseAuditing", nameof(AuditInterceptor));
        }

        if (expectations.SoftDelete && !interceptors.OfType<SoftDeleteInterceptor>().Any())
        {
            throw NotAttached("UseSoftDelete", nameof(SoftDeleteInterceptor));
        }
    }

    private bool HasAuditLogStore() =>
        services.GetService<AuditLogStoreEFRegistration>() is not null
        || (services.GetService<IServiceProviderIsService>()?.IsService(typeof(IAuditLogStore)) ?? false);

    private static InvalidOperationException NotAttached(string option, string interceptor) =>
        new(
            $"{option} is enabled, but {interceptor} is not attached to {typeof(TDbContext).Name}: its options do not hold it. " +
            $"Register the context as AddDbContext<{typeof(TDbContext).Name}>, AddDbContextPool or AddDbContextFactory, and call AddEncinaEntityFrameworkCore with the same type " +
            "(for AddDbContext<TService, TImplementation> use the implementation type).");
}
