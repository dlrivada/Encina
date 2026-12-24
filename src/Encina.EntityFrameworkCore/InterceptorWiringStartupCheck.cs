using Encina.Diagnostics;
using Encina.EntityFrameworkCore.Auditing;
using Encina.EntityFrameworkCore.SoftDelete;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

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
    where TDbContext : DbContext
{
    /// <summary>
    /// Adds these expectations to those of an earlier registration for the same context: an interceptor the earlier
    /// call attached stays attached (a later call without it does not remove it), and when this call registers the
    /// audit interceptor again its <c>LogChangesToStore</c> replaces the earlier one, like the keyed interceptor.
    /// </summary>
    /// <param name="earlier">The expectations of the earlier registration, or <c>null</c>.</param>
    /// <returns>The effective expectations.</returns>
    internal InterceptorWiringExpectations<TDbContext> After(InterceptorWiringExpectations<TDbContext>? earlier) =>
        earlier is null
            ? this
            : new(Auditing || earlier.Auditing, SoftDelete || earlier.SoftDelete, Auditing ? LogChangesToStore : earlier.LogChangesToStore);
}

/// <summary>
/// Fails the host start when an enabled option cannot work, instead of leaving it silently ignored (#5612): the
/// resolved options of <typeparamref name="TDbContext"/> must hold each enabled interceptor (a context registered
/// as <c>AddDbContext&lt;TService, TImplementation&gt;</c> gets its configuration on the implementation type only,
/// so <typeparamref name="TDbContext"/> would never receive it), and <c>AuditingOptions.LogChangesToStore</c> is
/// rejected until the audit log write of #2477 lands.
/// </summary>
/// <remarks>
/// The check proves that an interceptor of the type is attached, not which options it carries: an interceptor the
/// application attaches itself (for example one resolved from the container, which has the options of the first
/// registration) keeps its own options. This is documented in the feature pages.
/// </remarks>
/// <typeparam name="TDbContext">The context type the interceptors are attached to.</typeparam>
internal sealed class InterceptorWiringStartupCheck<TDbContext>(
    IServiceProvider services,
    InterceptorWiringExpectations<TDbContext> expectations,
    ILogger<InterceptorWiringStartupCheck<TDbContext>> logger) : IHostedService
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
        VerifyStore();
        if (Inspect() is not { } interceptors)
        {
            return;
        }

        Require(expectations.Auditing, interceptors.OfType<AuditInterceptor>().Any(), "UseAuditing", nameof(AuditInterceptor));
        Require(expectations.SoftDelete, interceptors.OfType<SoftDeleteInterceptor>().Any(), "UseSoftDelete", nameof(SoftDeleteInterceptor));
    }

    // The audit log write (a store resolved per save from the context's scope) is not available yet: the interceptor
    // would take the scoped store in its singleton constructor, which fails at the first context. Until #2477 lands
    // the option is rejected instead of being silently ignored.
    private void VerifyStore()
    {
        if (expectations.LogChangesToStore)
        {
            throw new InvalidOperationException(
                $"AuditingOptions.LogChangesToStore is enabled for {typeof(TDbContext).Name} but the audit log write is not available yet (#2477): disable it until that change lands.");
        }
    }

    // Builds the options in a fresh scope. A resolution error that is not about the interceptors (an AddDbContext
    // lambda that needs a per-request service) must not stop the host: it is reported once by a warning and the
    // wiring is left unchecked.
    private List<IInterceptor>? Inspect()
    {
        try
        {
            using var scope = services.CreateScope();
            return InterceptorsOf(scope.ServiceProvider);
        }
        catch (Exception ex)
        {
            Log.WiringCheckSkipped(logger, typeof(TDbContext), ex.ForLogging());
            return null;
        }
    }

    private static List<IInterceptor> InterceptorsOf(IServiceProvider scopedServices) =>
        scopedServices.GetService<DbContextOptions<TDbContext>>()?.FindExtension<CoreOptionsExtension>()?.Interceptors?.ToList()
        ?? [];

    private static void Require(bool enabled, bool attached, string option, string interceptor)
    {
        if (enabled && !attached)
        {
            throw NotAttached(option, interceptor);
        }
    }

    private static InvalidOperationException NotAttached(string option, string interceptor) =>
        new(
            $"{option} is enabled, but {interceptor} is not attached to {typeof(TDbContext).Name}: its options do not hold it. " +
            $"Register the context as AddDbContext<{typeof(TDbContext).Name}>, AddDbContextPool or AddDbContextFactory, and call AddEncinaEntityFrameworkCore with the same type " +
            "(for AddDbContext<TService, TImplementation> use the implementation type).");
}
