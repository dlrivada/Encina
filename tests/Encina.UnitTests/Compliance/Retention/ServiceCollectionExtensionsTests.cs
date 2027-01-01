using Encina.Caching;
using Encina.Compliance.Retention;
using Encina.Compliance.Retention.Abstractions;
using Encina.Compliance.Retention.Aggregates;
using Encina.Compliance.Retention.Health;
using Encina.Compliance.Retention.Model;
using Encina.Compliance.Retention.ReadModels;
using Encina.Compliance.Retention.Services;
using Encina.Marten;
using Encina.Marten.Projections;
using Encina.Tenancy;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;

namespace Encina.UnitTests.Compliance.Retention;

/// <summary>
/// Unit tests for <see cref="ServiceCollectionExtensions.AddEncinaRetention"/>.
/// </summary>
public sealed class ServiceCollectionExtensionsTests
{
    [Fact]
    public void AddEncinaRetention_DefaultConfiguration_RegistersRequiredServices()
    {
        var services = new ServiceCollection();

        services.AddEncinaRetention();

        services.ShouldContain(sd => sd.ServiceType == typeof(IRetentionPolicyService));
        services.ShouldContain(sd => sd.ServiceType == typeof(IRetentionRecordService));
        services.ShouldContain(sd => sd.ServiceType == typeof(ILegalHoldService));
    }

    [Fact]
    public void AddEncinaRetention_DefaultConfiguration_RegistersValidator()
    {
        var services = new ServiceCollection();

        services.AddEncinaRetention();

        services.ShouldContain(sd =>
            sd.ServiceType == typeof(IValidateOptions<RetentionOptions>));
    }

    [Fact]
    public void AddEncinaRetention_WithHealthCheck_RegistersHealthCheckService()
    {
        var services = new ServiceCollection();

        services.AddEncinaRetention(options =>
        {
            options.AddHealthCheck = true;
        });

        // Health checks are registered via IHealthChecksBuilder, which registers
        // the HealthCheckService infrastructure, not individual IHealthCheck entries
        services.ShouldContain(sd =>
            sd.ServiceType == typeof(HealthCheckService));
    }

    [Fact]
    public void AddEncinaRetention_WithoutHealthCheck_DoesNotRegisterHealthCheck()
    {
        var services = new ServiceCollection();

        services.AddEncinaRetention(options =>
        {
            options.AddHealthCheck = false;
        });

        services.ShouldNotContain(sd =>
            sd.ImplementationType == typeof(RetentionHealthCheck));
    }

    [Fact]
    public void AddEncinaRetention_AutomaticEnforcementEnabled_RegistersHostedService()
    {
        var services = new ServiceCollection();

        services.AddEncinaRetention(options =>
        {
            options.EnableAutomaticEnforcement = true;
        });

        services.ShouldContain(sd =>
            sd.ImplementationType == typeof(RetentionEnforcementService));
    }

    [Fact]
    public void AddEncinaRetention_AutomaticEnforcementDisabled_DoesNotRegisterHostedService()
    {
        var services = new ServiceCollection();

        services.AddEncinaRetention(options =>
        {
            options.EnableAutomaticEnforcement = false;
        });

        services.ShouldNotContain(sd =>
            sd.ImplementationType == typeof(RetentionEnforcementService));
    }

    [Fact]
    public void AddEncinaRetention_WithConfigureAction_AppliesConfiguration()
    {
        var services = new ServiceCollection();

        services.AddEncinaRetention(options =>
        {
            options.EnforcementMode = RetentionEnforcementMode.Block;
            options.AlertBeforeExpirationDays = 7;
        });

        var provider = services.BuildServiceProvider();
        var opts = provider.GetRequiredService<IOptions<RetentionOptions>>().Value;

        opts.EnforcementMode.ShouldBe(RetentionEnforcementMode.Block);
        opts.AlertBeforeExpirationDays.ShouldBe(7);
    }

    [Fact]
    public void AddEncinaRetention_NullConfigure_RegistersDefaultOptions()
    {
        var services = new ServiceCollection();

        services.AddEncinaRetention(configure: null);

        var provider = services.BuildServiceProvider();
        var opts = provider.GetRequiredService<IOptions<RetentionOptions>>().Value;

        opts.EnforcementMode.ShouldBe(RetentionEnforcementMode.Warn);
    }

    [Fact]
    public void AddEncinaRetention_ReturnsSameServiceCollection()
    {
        var services = new ServiceCollection();

        var result = services.AddEncinaRetention();

        result.ShouldBeSameAs(services);
    }

    [Fact]
    public void AddEncinaRetention_WithFluentPolicies_RegistersFluentPolicyDescriptor()
    {
        var services = new ServiceCollection();

        services.AddEncinaRetention(options =>
        {
            options.AutoRegisterFromAttributes = false;
            options.AddPolicy("user-data", policy =>
            {
                policy.RetainForDays(365);
                policy.WithAutoDelete();
            });
        });

        services.ShouldContain(sd =>
            sd.ServiceType == typeof(RetentionFluentPolicyDescriptor));
    }

    [Fact]
    public void AddEncinaRetention_AutoRegisterEnabled_RegistersAutoRegistrationDescriptor()
    {
        var services = new ServiceCollection();

        services.AddEncinaRetention(options =>
        {
            options.AutoRegisterFromAttributes = true;
        });

        services.ShouldContain(sd =>
            sd.ServiceType == typeof(RetentionAutoRegistrationDescriptor));
    }

    [Fact]
    public void AddEncinaRetention_RegistersTimeProvider()
    {
        var services = new ServiceCollection();

        services.AddEncinaRetention();

        services.ShouldContain(sd =>
            sd.ServiceType == typeof(TimeProvider));
    }

    [Fact]
    public void AddEncinaRetention_TryAdd_DoesNotOverrideCustomRegistrations()
    {
        var services = new ServiceCollection();
        var customService = NSubstitute.Substitute.For<IRetentionPolicyService>();
        services.AddSingleton(customService);

        services.AddEncinaRetention();

        // The custom registration should remain (TryAdd does not override)
        services.Where(sd => sd.ServiceType == typeof(IRetentionPolicyService))
            .Count().ShouldBe(1);
    }

    [Fact]
    public void AddEncinaRetention_RegistersScopedServices()
    {
        var services = new ServiceCollection();

        services.AddEncinaRetention();

        var policyDescriptor = services.FirstOrDefault(sd =>
            sd.ServiceType == typeof(IRetentionPolicyService) &&
            sd.ImplementationType == typeof(DefaultRetentionPolicyService));

        policyDescriptor.ShouldNotBeNull();
        policyDescriptor!.Lifetime.ShouldBe(ServiceLifetime.Scoped);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task AddEncinaRetention_TenancySignal_ProviderValidatesAndScopesThePolicyService(
        bool marker, bool tenantProvider)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Substitute.For<ICacheProvider>());
        services.AddSingleton(Substitute.For<IAggregateRepository<RetentionPolicyAggregate>>());
        services.AddSingleton(Substitute.For<IAggregateRepository<RetentionRecordAggregate>>());
        services.AddSingleton(Substitute.For<IAggregateRepository<LegalHoldAggregate>>());
        var policies = Substitute.For<IReadModelRepository<RetentionPolicyReadModel>>();
        policies.QueryAsync(
                Arg.Any<Func<IQueryable<RetentionPolicyReadModel>, IQueryable<RetentionPolicyReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Prelude.Right<EncinaError, IReadOnlyList<RetentionPolicyReadModel>>([]));
        services.AddSingleton(policies);
        services.AddSingleton(Substitute.For<IReadModelRepository<RetentionRecordReadModel>>());
        services.AddSingleton(Substitute.For<IReadModelRepository<LegalHoldReadModel>>());
        if (marker)
        {
            services.AddSingleton<MultiTenancyMarker>();
        }

        if (tenantProvider)
        {
            services.AddScoped(_ => Substitute.For<ITenantProvider>());
        }

        services.AddEncinaRetention(options =>
        {
            options.EnableAutomaticEnforcement = false;
            options.AutoRegisterFromAttributes = false;
        });

        using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        using var scope = provider.CreateScope();
        var sut = scope.ServiceProvider.GetRequiredService<IRetentionPolicyService>();

        var result = await sut.GetActivePoliciesAsync();

        provider.GetRequiredService<IRequestContextAccessor>().ShouldBeOfType<RequestContextAccessor>();
        result.IsLeft.ShouldBe(marker || tenantProvider);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task AddEncinaRetention_OptedOutUnderTenancy_SeedingAndPipelineLogTheOptOutOnce(
        bool replacePolicyService, bool autoRegisterFromAttributes)
    {
        var services = new ServiceCollection();
        services.AddLogging(builder => builder.AddFakeLogging());
        services.AddSingleton(Substitute.For<ICacheProvider>());
        services.AddSingleton(Substitute.For<IAggregateRepository<RetentionPolicyAggregate>>());
        services.AddSingleton(Substitute.For<IAggregateRepository<RetentionRecordAggregate>>());
        services.AddSingleton(Substitute.For<IAggregateRepository<LegalHoldAggregate>>());
        services.AddSingleton(Substitute.For<IReadModelRepository<RetentionPolicyReadModel>>());
        services.AddSingleton(Substitute.For<IReadModelRepository<RetentionRecordReadModel>>());
        services.AddSingleton(Substitute.For<IReadModelRepository<LegalHoldReadModel>>());
        services.AddSingleton<MultiTenancyMarker>();
        if (replacePolicyService)
        {
            services.AddSingleton(Substitute.For<IRetentionPolicyService>());
        }

        services.AddEncinaRetention(options =>
        {
            options.EnableAutomaticEnforcement = false;
            options.AutoRegisterFromAttributes = autoRegisterFromAttributes;
            options.AssembliesToScan.Add(typeof(string).Assembly);
            options.AddPolicy("opt-out-policy", policy => policy.RetainForDays(30));
            options.RequireTenantContext = false;
        });

        using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        var seedingServices = provider.GetServices<IHostedService>().ToList();
        seedingServices.ShouldHaveSingleItem();
        foreach (var seeding in seedingServices)
        {
            await seeding.StartAsync(CancellationToken.None);
        }

        var handlerCalls = 0;
        for (var request = 0; request < 2; request++)
        {
            using var scope = provider.CreateScope();
            var sut = scope.ServiceProvider
                .GetServices<IPipelineBehavior<OptOutCommand, OptOutResponse>>()
                .Single();

            await sut.Handle(
                new OptOutCommand(),
                Substitute.For<IRequestContext>(),
                () =>
                {
                    handlerCalls++;
                    return new ValueTask<Either<EncinaError, OptOutResponse>>(
                        Prelude.Right<EncinaError, OptOutResponse>(new OptOutResponse()));
                },
                CancellationToken.None);
        }

        handlerCalls.ShouldBe(2);
        var records = provider.GetFakeLogCollector().GetSnapshot();
        records.Count(r => r.Id.Id == 8599).ShouldBe(1);
        records.ShouldNotContain(r => r.Id.Id == 8556);
    }

    [Fact]
    public async Task AddEncinaRetention_OptedOutWithNothingToSeed_LogsTheOptOutOnceAtHostStart()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.ConfigureContainer(new DefaultServiceProviderFactory(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }));
        builder.Logging.ClearProviders();
        builder.Logging.AddFakeLogging();
        var services = builder.Services;
        services.AddSingleton(Substitute.For<ICacheProvider>());
        services.AddSingleton(Substitute.For<IAggregateRepository<RetentionPolicyAggregate>>());
        services.AddSingleton(Substitute.For<IAggregateRepository<RetentionRecordAggregate>>());
        services.AddSingleton(Substitute.For<IAggregateRepository<LegalHoldAggregate>>());
        services.AddSingleton(Substitute.For<IReadModelRepository<RetentionPolicyReadModel>>());
        services.AddSingleton(Substitute.For<IReadModelRepository<RetentionRecordReadModel>>());
        services.AddSingleton(Substitute.For<IReadModelRepository<LegalHoldReadModel>>());
        services.AddSingleton<MultiTenancyMarker>();
        services.AddEncinaRetention(options =>
        {
            options.EnableAutomaticEnforcement = false;
            options.AutoRegisterFromAttributes = false;
            options.RequireTenantContext = false;
        });

        using var host = builder.Build();
        await host.StartAsync();

        var records = host.Services.GetFakeLogCollector().GetSnapshot();
        records.Count(r => r.Id.Id == 8599).ShouldBe(1);
        records.ShouldNotContain(r => r.Id.Id == 8556);
        await host.StopAsync();
    }

    [Fact]
    public async Task AddEncinaRetention_TwoCalls_AttributePeriodWinsAsWithTheSecondCallAlone()
    {
        var alone = await SeedTwoCallsAsync(withFirstCall: false);
        var both = await SeedTwoCallsAsync(withFirstCall: true);

        alone.ShouldBe(TimeSpan.FromDays(365));
        both.ShouldBe(alone);
    }

    /// <summary>
    /// Seeds "two-calls-category" (attribute: 365 days, fluent: 30) and returns the period stored first.
    /// The optional first call opts out of tenancy with nothing to seed.
    /// </summary>
    private static async Task<TimeSpan> SeedTwoCallsAsync(bool withFirstCall)
    {
        var created = new Dictionary<string, TimeSpan>(StringComparer.Ordinal);
        var policyService = Substitute.For<IRetentionPolicyService>();
        policyService.GetPolicyByCategoryAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call => created.ContainsKey(call.Arg<string>())
                ? Prelude.Right<EncinaError, RetentionPolicyReadModel>(new RetentionPolicyReadModel())
                : Prelude.Left<EncinaError, RetentionPolicyReadModel>(
                    RetentionErrors.NoPolicyForCategory(call.Arg<string>())));
        policyService.CreatePolicyAsync(
                Arg.Any<string>(), Arg.Any<TimeSpan>(), Arg.Any<bool>(), Arg.Any<RetentionPolicyType>(),
                Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                created[call.ArgAt<string>(0)] = call.ArgAt<TimeSpan>(1);
                return Prelude.Right<EncinaError, Guid>(Guid.NewGuid());
            });

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(policyService);
        if (withFirstCall)
        {
            services.AddEncinaRetention(options =>
            {
                options.AutoRegisterFromAttributes = false;
                options.RequireTenantContext = false;
            });
        }

        services.AddEncinaRetention(options =>
        {
            options.EnableAutomaticEnforcement = false;
            options.AutoRegisterFromAttributes = true;
            options.AssembliesToScan.Add(typeof(ServiceCollectionExtensionsTests).Assembly);
            options.AddPolicy("two-calls-category", policy => policy.RetainForDays(30));
        });

        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        foreach (var hosted in provider.GetServices<IHostedService>())
        {
            await hosted.StartAsync(CancellationToken.None);
        }

        return created["two-calls-category"];
    }

    [RetentionPeriod(Days = 365, DataCategory = "two-calls-category")]
    private sealed record TwoCallsEntity;

    [RetentionPeriod(Days = 30, DataCategory = "opt-out-category")]
    private sealed record OptOutResponse
    {
        public string Id { get; init; } = "entity-1";
    }

    private sealed record OptOutCommand : IRequest<OptOutResponse>;

    [Fact]
    public void AddEncinaRetention_RegistersPipelineBehavior()
    {
        var services = new ServiceCollection();

        services.AddEncinaRetention();

        services.ShouldContain(sd =>
            sd.ServiceType == typeof(IPipelineBehavior<,>) &&
            sd.ImplementationType == typeof(RetentionValidationPipelineBehavior<,>));
    }
}
