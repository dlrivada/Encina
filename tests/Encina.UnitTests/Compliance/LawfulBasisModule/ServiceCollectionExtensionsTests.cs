using Encina.Caching;
using Encina.Compliance.GDPR;
using Encina.Compliance.LawfulBasis;
using Encina.Compliance.LawfulBasis.Abstractions;
using Encina.Compliance.LawfulBasis.ReadModels;
using Encina.Compliance.LawfulBasis.Services;
using Encina.Marten;
using Encina.Marten.Projections;
using Marten;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;

using GDPRLawfulBasis = global::Encina.Compliance.GDPR.LawfulBasis;

namespace Encina.UnitTests.Compliance.LawfulBasisModule;

/// <summary>
/// Unit tests for <see cref="ServiceCollectionExtensions"/>.
/// </summary>
public class ServiceCollectionExtensionsTests
{
    [Fact]
    public void AddEncinaLawfulBasis_NullServices_Throws()
    {
        IServiceCollection? services = null;
        Should.Throw<ArgumentNullException>(() => services!.AddEncinaLawfulBasis());
    }

    [Fact]
    public void AddEncinaLawfulBasis_NoConfigure_RegistersCoreServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        services.AddEncinaLawfulBasis();

        // Core services registered
        services.ShouldContain(sd => sd.ServiceType == typeof(ILawfulBasisService));
        services.ShouldContain(sd => sd.ServiceType == typeof(ILawfulBasisProvider));
        services.ShouldContain(sd => sd.ServiceType == typeof(ILawfulBasisSubjectIdExtractor));
        services.ShouldContain(sd => sd.ServiceType == typeof(IPipelineBehavior<,>));
    }

    [Fact]
    public void AddEncinaLawfulBasis_WithConfigure_AppliesConfiguration()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        services.AddEncinaLawfulBasis(options =>
        {
            options.EnforcementMode = LawfulBasisEnforcementMode.Warn;
            options.AutoRegisterFromAttributes = false;
        });

        var provider = services.BuildServiceProvider();
        var opts = provider.GetRequiredService<IOptions<LawfulBasisOptions>>();
        opts.Value.EnforcementMode.ShouldBe(LawfulBasisEnforcementMode.Warn);
    }

    [Fact]
    public void AddEncinaLawfulBasis_RegistersOptionsValidator()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        services.AddEncinaLawfulBasis();

        services.ShouldContain(sd => sd.ServiceType == typeof(IValidateOptions<LawfulBasisOptions>));
    }

    [Fact]
    public void AddEncinaLawfulBasis_RegistersTimeProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        services.AddEncinaLawfulBasis();

        services.ShouldContain(sd => sd.ServiceType == typeof(TimeProvider));
    }

    [Fact]
    public void AddEncinaLawfulBasis_WithHealthCheckEnabled_RegistersHealthCheck()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        services.AddEncinaLawfulBasis(options =>
        {
            options.AddHealthCheck = true;
            options.AutoRegisterFromAttributes = false;
        });

        var provider = services.BuildServiceProvider();
        var hcService = provider.GetService<HealthCheckService>();
        // HealthCheckService should be registered when AddHealthCheck = true
        hcService.ShouldNotBeNull();
    }

    [Fact]
    public void AddEncinaLawfulBasis_WithDefaultBases_RegistersHostedService()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        services.AddEncinaLawfulBasis(options =>
        {
            options.AutoRegisterFromAttributes = false;
            options.DefaultBasis<object>(GDPRLawfulBasis.Contract);
        });

        services.ShouldContain(sd => sd.ServiceType == typeof(IHostedService));
    }

    [Fact]
    public void AddEncinaLawfulBasis_WithAutoRegister_RegistersHostedService()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        services.AddEncinaLawfulBasis(options =>
        {
            options.AutoRegisterFromAttributes = true;
            options.ScanAssemblyContaining<ServiceCollectionExtensionsTests>();
        });

        services.ShouldContain(sd => sd.ServiceType == typeof(IHostedService));
    }

    [Fact]
    public void AddEncinaLawfulBasis_WithoutAutoRegistration_DoesNotRegisterHostedService()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        services.AddEncinaLawfulBasis(options =>
        {
            options.AutoRegisterFromAttributes = false;
            options.DefaultBases.Clear();
        });

        services.Where(sd => sd.ImplementationType != null
                && sd.ImplementationType.Name.Contains("AutoRegistration", StringComparison.Ordinal))
            .ShouldBeEmpty();
    }

    [Fact]
    public void AddEncinaLawfulBasis_PipelineBehaviorRegisteredAsTransient()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        services.AddEncinaLawfulBasis();

        var descriptor = services.First(sd =>
            sd.ServiceType == typeof(IPipelineBehavior<,>));
        descriptor.Lifetime.ShouldBe(ServiceLifetime.Transient);
    }

    [Fact]
    public async Task AddEncinaLawfulBasis_WithMartenRegistration_BuildsWithValidationAndResolvesTheServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        // Stand-ins for what the application supplies: the Marten store and session, the request
        // context (#5570), the cache (#4965) and the mediator.
        services.AddSingleton(Substitute.For<IDocumentStore>());
        services.AddScoped(_ => Substitute.For<IDocumentSession>());
        services.AddScoped(_ => Substitute.For<IRequestContext>());
        services.AddSingleton(Substitute.For<ICacheProvider>());
        services.AddSingleton(Substitute.For<IEncina>());

        services.AddEncinaMarten();
        services.AddEncinaLawfulBasis();
        services.AddLawfulBasisAggregates();

        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });

        var registry = provider.GetRequiredService<ProjectionRegistry>();
        registry.GetProjectionForReadModel<LawfulBasisReadModel>().ShouldNotBeNull();
        registry.GetProjectionForReadModel<LIAReadModel>().ShouldNotBeNull();

        await using var scope = provider.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<ILawfulBasisService>().ShouldNotBeNull();
        scope.ServiceProvider.GetServices<IHostedService>()
            .ShouldContain(s => s.GetType().Name == "LawfulBasisAutoRegistrationHostedService");

        // ValidateOnBuild skips open generics, so close the pipeline behavior here.
        scope.ServiceProvider.GetServices<IPipelineBehavior<ProbeCommand, string>>()
            .OfType<LawfulBasisValidationPipelineBehavior<ProbeCommand, string>>()
            .ShouldHaveSingleItem();
    }

    public sealed record ProbeCommand : ICommand<string>;
}
