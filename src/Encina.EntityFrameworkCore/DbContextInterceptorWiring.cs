using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Encina.EntityFrameworkCore;

/// <summary>
/// Attaches an Encina interceptor to every <typeparamref name="TDbContext"/> the application builds, whatever
/// registers the context (<c>AddDbContext</c>, <c>AddDbContextPool</c> or <c>AddDbContextFactory</c>) and in
/// any registration order (#5612).
/// </summary>
/// <remarks>
/// It composes with the application's own options through EF Core's <c>ConfigureDbContext</c>, which adds an
/// <c>IDbContextOptionsConfiguration&lt;TDbContext&gt;</c> that EF applies to the options of every one of
/// those registrations, so it never replaces what the application configured. An interceptor of the same type
/// that the application already attached is not attached a second time.
/// </remarks>
internal static class DbContextInterceptorWiring
{
    /// <summary>
    /// Attaches the interceptor resolved from the application provider to every <typeparamref name="TDbContext"/>.
    /// </summary>
    /// <typeparam name="TDbContext">The context type that receives the interceptor.</typeparam>
    /// <typeparam name="TInterceptor">The interceptor type, registered as a singleton by the caller.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <param name="serviceKey">
    /// The key the interceptor is registered under as a keyed singleton, so each context type gets its own
    /// instance with its own options.
    /// </param>
    internal static void Attach<TDbContext, TInterceptor>(IServiceCollection services, object serviceKey)
        where TDbContext : DbContext
        where TInterceptor : class, IInterceptor
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(serviceKey);

        services.ConfigureDbContext<TDbContext>(
            (serviceProvider, builder) => AttachOnce<TInterceptor>(serviceProvider, builder, serviceKey),
            ServiceLifetime.Singleton);
    }

    private static void AttachOnce<TInterceptor>(IServiceProvider serviceProvider, DbContextOptionsBuilder builder, object serviceKey)
        where TInterceptor : class, IInterceptor
    {
        var interceptors = builder.Options.FindExtension<CoreOptionsExtension>()?.Interceptors;
        if (interceptors is not null && interceptors.OfType<TInterceptor>().Any())
        {
            return;
        }

        builder.AddInterceptors(serviceProvider.GetRequiredKeyedService<TInterceptor>(serviceKey));
    }
}
