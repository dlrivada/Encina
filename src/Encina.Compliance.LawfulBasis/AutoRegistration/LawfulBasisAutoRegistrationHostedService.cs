using System.Reflection;

using Encina.Compliance.GDPR;
using Encina.Compliance.LawfulBasis.Abstractions;
using Encina.Compliance.LawfulBasis.Diagnostics;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Encina.Compliance.LawfulBasis.AutoRegistration;

/// <summary>
/// Hosted service that auto-registers lawful basis from assembly attributes and default bases at startup.
/// </summary>
/// <remarks>
/// <para>
/// This service is registered automatically when <see cref="LawfulBasisOptions.AutoRegisterFromAttributes"/>
/// is <c>true</c> in the <c>AddEncinaLawfulBasis</c> call. At startup, it:
/// </para>
/// <list type="number">
/// <item><description>Scans assemblies from <see cref="LawfulBasisOptions.AssembliesToScan"/> for
/// types decorated with <see cref="LawfulBasisAttribute"/>.</description></item>
/// <item><description>Registers each discovered type in the <see cref="ILawfulBasisService"/>
/// via <see cref="ILawfulBasisService.RegisterAsync"/>.</description></item>
/// <item><description>Registers programmatic default bases from
/// <see cref="LawfulBasisOptions.DefaultBases"/>.</description></item>
/// <item><description>Logs a summary with EventId 8370.</description></item>
/// </list>
/// </remarks>
internal sealed class LawfulBasisAutoRegistrationHostedService : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly LawfulBasisAutoRegistrationDescriptor _descriptor;
    private readonly ILogger<LawfulBasisAutoRegistrationHostedService> _logger;

    public LawfulBasisAutoRegistrationHostedService(
        IServiceScopeFactory scopeFactory,
        LawfulBasisAutoRegistrationDescriptor descriptor,
        ILogger<LawfulBasisAutoRegistrationHostedService> logger)
    {
        ArgumentNullException.ThrowIfNull(scopeFactory);
        ArgumentNullException.ThrowIfNull(descriptor);
        ArgumentNullException.ThrowIfNull(logger);

        _scopeFactory = scopeFactory;
        _descriptor = descriptor;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        // The service is scoped, so one scope lives for the whole registration.
        await using var scope = _scopeFactory.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<ILawfulBasisService>();

        var count = await RegisterAttributedTypesAsync(service, cancellationToken).ConfigureAwait(false);
        var defaultCount = await RegisterDefaultBasesAsync(service, cancellationToken).ConfigureAwait(false);

        _logger.LawfulBasisAutoRegistrationCompleted(
            count + defaultCount,
            _descriptor.Assemblies.Count,
            defaultCount);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task<int> RegisterAttributedTypesAsync(ILawfulBasisService service, CancellationToken cancellationToken)
    {
        var count = 0;

        foreach (var (requestType, attr) in _descriptor.Assemblies.SelectMany(GetTypesWithLawfulBasisAttribute))
        {
            await service.RegisterAsync(
                Guid.NewGuid(),
                GetRequestTypeName(requestType),
                attr.Basis,
                attr.Purpose,
                attr.LIAReference,
                attr.LegalReference,
                attr.ContractReference,
                cancellationToken: cancellationToken).ConfigureAwait(false);

            count++;
        }

        return count;
    }

    private async Task<int> RegisterDefaultBasesAsync(ILawfulBasisService service, CancellationToken cancellationToken)
    {
        var count = 0;

        foreach (var (requestType, basis) in _descriptor.DefaultBases)
        {
            await service.RegisterAsync(
                Guid.NewGuid(),
                GetRequestTypeName(requestType),
                basis,
                $"Default basis from {nameof(LawfulBasisOptions)}.{nameof(LawfulBasisOptions.DefaultBases)}",
                liaReference: null,
                legalReference: null,
                contractReference: null,
                cancellationToken: cancellationToken).ConfigureAwait(false);

            count++;
        }

        return count;
    }

    private static string GetRequestTypeName(Type requestType) =>
        requestType.AssemblyQualifiedName ?? requestType.FullName ?? requestType.Name;

    private static IEnumerable<(Type RequestType, LawfulBasisAttribute Attribute)> GetTypesWithLawfulBasisAttribute(
        Assembly assembly)
    {
        Type[] types;
        try
        {
            types = assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            types = ex.Types.Where(t => t is not null).ToArray()!;
        }

        foreach (var type in types)
        {
            var attr = type.GetCustomAttribute<LawfulBasisAttribute>();
            if (attr is not null)
            {
                yield return (type, attr);
            }
        }
    }
}
