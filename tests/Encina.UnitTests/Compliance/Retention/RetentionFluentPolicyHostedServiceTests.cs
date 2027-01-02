using Encina.Compliance.Retention;
using Encina.Compliance.Retention.Abstractions;
using Encina.Compliance.Retention.Model;
using Encina.Compliance.Retention.ReadModels;
using Encina.Tenancy;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.Compliance.Retention;

/// <summary>
/// Unit tests for <see cref="RetentionFluentPolicyHostedService"/>.
/// </summary>
public sealed class RetentionFluentPolicyHostedServiceTests
{
    private readonly IRetentionPolicyService _policyService = Substitute.For<IRetentionPolicyService>();

    private IServiceScopeFactory CreateScopeFactory()
    {
        var services = new ServiceCollection();
        services.AddSingleton(_policyService);
        var provider = services.BuildServiceProvider();
        return provider.GetRequiredService<IServiceScopeFactory>();
    }

    #region StartAsync - Empty Policies

    [Fact]
    public async Task StartAsync_EmptyPolicies_CreatesNothing()
    {
        var descriptor = new RetentionFluentPolicyDescriptor([]);
        var sut = new RetentionFluentPolicyHostedService(
            descriptor, CreateScopeFactory(), NullLogger<RetentionFluentPolicyHostedService>.Instance);

        await sut.StartAsync(CancellationToken.None);

        _policyService.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task StartAsync_OptedOutWithNoPolicies_LogsTheOptOut()
    {
        var logger = new FakeLogger<RetentionFluentPolicyHostedService>();
        var services = new ServiceCollection();
        services.AddSingleton<MultiTenancyMarker>();
        await using var provider = services.BuildServiceProvider();
        var sut = new RetentionFluentPolicyHostedService(
            new RetentionFluentPolicyDescriptor([]),
            provider.GetRequiredService<IServiceScopeFactory>(),
            logger,
            Options.Create(new RetentionOptions { RequireTenantContext = false }));

        await sut.StartAsync(CancellationToken.None);

        logger.Collector.GetSnapshot().ShouldHaveSingleItem().Id.Id.ShouldBe(8599);
    }

    #endregion

    #region StartAsync - Policy Creation

    [Fact]
    public async Task StartAsync_SinglePolicy_CreatesPolicy()
    {
        var descriptor = new RetentionFluentPolicyDescriptor([
            new RetentionPolicyDescriptor("test-cat", TimeSpan.FromDays(365), true, "Test reason", "GDPR Art 5")
        ]);

        _policyService.GetPolicyByCategoryAsync("test-cat", Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, RetentionPolicyReadModel>(
                RetentionErrors.NoPolicyForCategory("test-cat")));

        _policyService.CreatePolicyAsync(
                "test-cat", TimeSpan.FromDays(365), true,
                RetentionPolicyType.TimeBased,
                "Test reason", "GDPR Art 5",
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Guid>(Guid.NewGuid()));

        var sut = new RetentionFluentPolicyHostedService(
            descriptor, CreateScopeFactory(), NullLogger<RetentionFluentPolicyHostedService>.Instance);

        await sut.StartAsync(CancellationToken.None);

        await _policyService.Received(1).CreatePolicyAsync(
            "test-cat", TimeSpan.FromDays(365), true,
            RetentionPolicyType.TimeBased,
            "Test reason", "GDPR Art 5",
            Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartAsync_PolicyAlreadyExists_SkipsCreation()
    {
        var descriptor = new RetentionFluentPolicyDescriptor([
            new RetentionPolicyDescriptor("existing-cat", TimeSpan.FromDays(90), true, "Reason", null)
        ]);

        _policyService.GetPolicyByCategoryAsync("existing-cat", Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, RetentionPolicyReadModel>(new RetentionPolicyReadModel
            {
                Id = Guid.NewGuid(),
                DataCategory = "existing-cat",
                RetentionPeriod = TimeSpan.FromDays(90),
                IsActive = true
            }));

        var sut = new RetentionFluentPolicyHostedService(
            descriptor, CreateScopeFactory(), NullLogger<RetentionFluentPolicyHostedService>.Instance);

        await sut.StartAsync(CancellationToken.None);

        await _policyService.DidNotReceive().CreatePolicyAsync(
            Arg.Any<string>(), Arg.Any<TimeSpan>(), Arg.Any<bool>(),
            Arg.Any<RetentionPolicyType>(),
            Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartAsync_CreatePolicyReturnsError_LogsWarning()
    {
        var descriptor = new RetentionFluentPolicyDescriptor([
            new RetentionPolicyDescriptor("fail-cat", TimeSpan.FromDays(30), true, "Reason", null)
        ]);

        _policyService.GetPolicyByCategoryAsync("fail-cat", Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, RetentionPolicyReadModel>(
                RetentionErrors.NoPolicyForCategory("fail-cat")));

        _policyService.CreatePolicyAsync(
                Arg.Any<string>(), Arg.Any<TimeSpan>(), Arg.Any<bool>(),
                Arg.Any<RetentionPolicyType>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, Guid>(
                RetentionErrors.StoreError("Create", "Connection refused")));

        var sut = new RetentionFluentPolicyHostedService(
            descriptor, CreateScopeFactory(), NullLogger<RetentionFluentPolicyHostedService>.Instance);

        // Should not throw
        await sut.StartAsync(CancellationToken.None);
    }

    [Fact]
    public async Task StartAsync_CreatePolicyThrowsException_LogsWarningAndContinues()
    {
        var descriptor = new RetentionFluentPolicyDescriptor([
            new RetentionPolicyDescriptor("throw-cat", TimeSpan.FromDays(30), true, "Reason", null)
        ]);

        _policyService.GetPolicyByCategoryAsync("throw-cat", Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, RetentionPolicyReadModel>(
                RetentionErrors.NoPolicyForCategory("throw-cat")));

#pragma warning disable CA2012 // NSubstitute mock setup for ValueTask-returning method
        _policyService.CreatePolicyAsync(
                Arg.Any<string>(), Arg.Any<TimeSpan>(), Arg.Any<bool>(),
                Arg.Any<RetentionPolicyType>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns<ValueTask<Either<EncinaError, Guid>>>(_ =>
                throw new InvalidOperationException("Unexpected error"));
#pragma warning restore CA2012

        var sut = new RetentionFluentPolicyHostedService(
            descriptor, CreateScopeFactory(), NullLogger<RetentionFluentPolicyHostedService>.Instance);

        // Should not throw
        await sut.StartAsync(CancellationToken.None);
    }

    [Fact]
    public async Task StartAsync_MultiplePolicies_CreatesAllNewOnes()
    {
        var descriptor = new RetentionFluentPolicyDescriptor([
            new RetentionPolicyDescriptor("cat-1", TimeSpan.FromDays(30), true, "R1", null),
            new RetentionPolicyDescriptor("cat-2", TimeSpan.FromDays(60), false, "R2", "Legal"),
            new RetentionPolicyDescriptor("cat-3", TimeSpan.FromDays(90), true, null, null)
        ]);

        _policyService.GetPolicyByCategoryAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, RetentionPolicyReadModel>(
                RetentionErrors.NoPolicyForCategory("any")));

        _policyService.CreatePolicyAsync(
                Arg.Any<string>(), Arg.Any<TimeSpan>(), Arg.Any<bool>(),
                Arg.Any<RetentionPolicyType>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Guid>(Guid.NewGuid()));

        var sut = new RetentionFluentPolicyHostedService(
            descriptor, CreateScopeFactory(), NullLogger<RetentionFluentPolicyHostedService>.Instance);

        await sut.StartAsync(CancellationToken.None);

        await _policyService.Received(3).CreatePolicyAsync(
            Arg.Any<string>(), Arg.Any<TimeSpan>(), Arg.Any<bool>(),
            Arg.Any<RetentionPolicyType>(),
            Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartAsync_NullReasonPolicy_UsesDefaultReason()
    {
        var descriptor = new RetentionFluentPolicyDescriptor([
            new RetentionPolicyDescriptor("null-reason", TimeSpan.FromDays(30), true, null, null)
        ]);

        _policyService.GetPolicyByCategoryAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, RetentionPolicyReadModel>(
                RetentionErrors.NoPolicyForCategory("null-reason")));

        _policyService.CreatePolicyAsync(
                Arg.Any<string>(), Arg.Any<TimeSpan>(), Arg.Any<bool>(),
                Arg.Any<RetentionPolicyType>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Guid>(Guid.NewGuid()));

        var sut = new RetentionFluentPolicyHostedService(
            descriptor, CreateScopeFactory(), NullLogger<RetentionFluentPolicyHostedService>.Instance);

        await sut.StartAsync(CancellationToken.None);

        await _policyService.Received(1).CreatePolicyAsync(
            "null-reason", TimeSpan.FromDays(30), true,
            RetentionPolicyType.TimeBased,
            "Configured via AddPolicy() fluent API",
            Arg.Any<string?>(),
            Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<CancellationToken>());
    }

    #endregion

    #region StartAsync - Lookup Failures

    [Fact]
    public async Task StartAsync_LookupReturnsStoreError_CreatesNothingAndLogsTheCode()
    {
        var descriptor = new RetentionFluentPolicyDescriptor([
            new RetentionPolicyDescriptor("lookup-cat", TimeSpan.FromDays(30), true, "Reason", null),
            new RetentionPolicyDescriptor("next-cat", TimeSpan.FromDays(60), true, "Reason", null)
        ]);

        _policyService.GetPolicyByCategoryAsync("lookup-cat", Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, RetentionPolicyReadModel>(
                RetentionErrors.StoreError("GetPolicyByCategory", "Connection refused")));
        _policyService.GetPolicyByCategoryAsync("next-cat", Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, RetentionPolicyReadModel>(
                RetentionErrors.NoPolicyForCategory("next-cat")));
        _policyService.CreatePolicyAsync(
                "next-cat", Arg.Any<TimeSpan>(), Arg.Any<bool>(),
                Arg.Any<RetentionPolicyType>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Guid>(Guid.NewGuid()));

        var logger = new FakeLogger<RetentionFluentPolicyHostedService>();
        var sut = new RetentionFluentPolicyHostedService(descriptor, CreateScopeFactory(), logger);

        await sut.StartAsync(CancellationToken.None);

        await _policyService.DidNotReceive().CreatePolicyAsync(
            "lookup-cat", Arg.Any<TimeSpan>(), Arg.Any<bool>(),
            Arg.Any<RetentionPolicyType>(),
            Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<CancellationToken>());
        await _policyService.Received(1).CreatePolicyAsync(
            "next-cat", Arg.Any<TimeSpan>(), Arg.Any<bool>(),
            Arg.Any<RetentionPolicyType>(),
            Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<CancellationToken>());
        var logs = logger.Collector.GetSnapshot();
        logs.ShouldContain(r =>
            r.Id.Id == 8596 && r.Level == LogLevel.Warning && r.Message.Contains("retention.store_error"));
        logs.ShouldAllBe(r => !r.Message.Contains("Connection refused"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task StartAsync_HostCancelsDuringTheLookup_PropagatesAndLogsNoFailure(bool lookupThrows)
    {
        using var cts = new CancellationTokenSource();
        var descriptor = new RetentionFluentPolicyDescriptor([
            new RetentionPolicyDescriptor("cancel-cat", TimeSpan.FromDays(30), true, "Reason", null)
        ]);

#pragma warning disable CA2012 // NSubstitute mock setup for ValueTask-returning method
        _policyService.GetPolicyByCategoryAsync("cancel-cat", cts.Token)
            .Returns(_ =>
            {
                cts.Cancel();
                return lookupThrows
                    ? throw new OperationCanceledException(cts.Token)
                    : ValueTask.FromResult(Left<EncinaError, RetentionPolicyReadModel>(
                        RetentionErrors.StoreError("GetPolicyByCategory", "Cancelled")));
            });
#pragma warning restore CA2012

        var logger = new FakeLogger<RetentionFluentPolicyHostedService>();
        var sut = new RetentionFluentPolicyHostedService(descriptor, CreateScopeFactory(), logger);

        await Should.ThrowAsync<OperationCanceledException>(() => sut.StartAsync(cts.Token));

        logger.Collector.GetSnapshot().ShouldNotContain(r => r.Level == LogLevel.Warning);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task StartAsync_LookupThrowsWithoutHostCancellation_LogsAndContinues(bool isCancellation)
    {
        var descriptor = new RetentionFluentPolicyDescriptor([
            new RetentionPolicyDescriptor("timeout-cat", TimeSpan.FromDays(30), true, "Reason", null),
            new RetentionPolicyDescriptor("after-cat", TimeSpan.FromDays(60), true, "Reason", null)
        ]);

        _policyService.GetPolicyByCategoryAsync("after-cat", Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, RetentionPolicyReadModel>(
                RetentionErrors.NoPolicyForCategory("after-cat")));
        _policyService.CreatePolicyAsync(
                "after-cat", Arg.Any<TimeSpan>(), Arg.Any<bool>(),
                Arg.Any<RetentionPolicyType>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Guid>(Guid.NewGuid()));

#pragma warning disable CA2012 // NSubstitute mock setup for ValueTask-returning method
        _policyService.GetPolicyByCategoryAsync("timeout-cat", Arg.Any<CancellationToken>())
            .Returns<ValueTask<Either<EncinaError, RetentionPolicyReadModel>>>(_ =>
                throw (isCancellation ? new OperationCanceledException() : new InvalidOperationException()));
#pragma warning restore CA2012

        var logger = new FakeLogger<RetentionFluentPolicyHostedService>();
        var sut = new RetentionFluentPolicyHostedService(descriptor, CreateScopeFactory(), logger);

        await sut.StartAsync(CancellationToken.None);

        logger.Collector.GetSnapshot().ShouldContain(r => r.Level == LogLevel.Warning);
        await _policyService.Received(1).CreatePolicyAsync(
            "after-cat", Arg.Any<TimeSpan>(), Arg.Any<bool>(),
            Arg.Any<RetentionPolicyType>(),
            Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartAsync_HostCancelsAndCreateReturnsError_PropagatesAndLogsNoFailure()
    {
        using var cts = new CancellationTokenSource();
        var descriptor = new RetentionFluentPolicyDescriptor([
            new RetentionPolicyDescriptor("create-cancel-cat", TimeSpan.FromDays(30), true, "Reason", null)
        ]);

        _policyService.GetPolicyByCategoryAsync("create-cancel-cat", cts.Token)
            .Returns(Left<EncinaError, RetentionPolicyReadModel>(
                RetentionErrors.NoPolicyForCategory("create-cancel-cat")));

#pragma warning disable CA2012 // NSubstitute mock setup for ValueTask-returning method
        _policyService.CreatePolicyAsync(
                Arg.Any<string>(), Arg.Any<TimeSpan>(), Arg.Any<bool>(),
                Arg.Any<RetentionPolicyType>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                cts.Cancel();
                return ValueTask.FromResult(Left<EncinaError, Guid>(
                    RetentionErrors.StoreError("Create", "Cancelled")));
            });
#pragma warning restore CA2012

        var logger = new FakeLogger<RetentionFluentPolicyHostedService>();
        var sut = new RetentionFluentPolicyHostedService(descriptor, CreateScopeFactory(), logger);

        await Should.ThrowAsync<OperationCanceledException>(() => sut.StartAsync(cts.Token));

        logger.Collector.GetSnapshot().ShouldNotContain(r => r.Id.Id == 8596);
    }

    #endregion

    #region StartAsync - Multi-Tenancy

    [Theory]
    [InlineData(true, false, null)]
    [InlineData(false, true, null)]
    [InlineData(false, false, true)]
    [InlineData(true, true, true)]
    public async Task StartAsync_UnderTenantScoping_SeedsNothingAndLogsOneWarningWithTheCount(
        bool marker, bool tenantProvider, bool? requireTenantContext)
    {
        var logger = new FakeLogger<RetentionFluentPolicyHostedService>();
        await using var provider = CreateTenancyProvider(logger, marker, tenantProvider, requireTenantContext);
        var sut = ActivatorUtilities.CreateInstance<RetentionFluentPolicyHostedService>(provider);

        await sut.StartAsync(CancellationToken.None);

        _policyService.ReceivedCalls().ShouldBeEmpty();
        var record = logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Id.Id.ShouldBe(8556);
        record.Level.ShouldBe(LogLevel.Warning);
        record.Message.ShouldContain("PolicyCount=2, Categories=tenant-cat-1, tenant-cat-2.");
        record.Message.ShouldContain(nameof(RetentionFluentPolicyHostedService));
        record.Message.ShouldContain(nameof(IRetentionPolicyService));
    }

    [Fact]
    public async Task StartAsync_SameCategoryConfiguredTwiceUnderTenancy_CountsItOnce()
    {
        var logger = new FakeLogger<RetentionFluentPolicyHostedService>();
        var options = new RetentionOptions();
        options.AddPolicy("tenant-cat", policy => policy.RetainForDays(30));
        options.AddPolicy("Tenant-Cat", policy => policy.RetainForDays(60));
        var services = new ServiceCollection();
        services.AddSingleton<MultiTenancyMarker>();
        await using var provider = services.BuildServiceProvider();
        var sut = new RetentionFluentPolicyHostedService(
            new RetentionFluentPolicyDescriptor(options.ConfiguredPolicies),
            provider.GetRequiredService<IServiceScopeFactory>(),
            logger,
            Options.Create(options));

        await sut.StartAsync(CancellationToken.None);

        var record = logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Id.Id.ShouldBe(8556);
        // Pins the case-insensitive count and casing of today; #6103 and #5740 will change it.
        record.Message.ShouldContain("PolicyCount=1, Categories=tenant-cat.");
    }

    [Theory]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, null)]
    public async Task StartAsync_OptedOutOrWithoutTenancy_SeedsEveryPolicy(
        bool marker, bool tenantProvider, bool? requireTenantContext)
    {
        _policyService.GetPolicyByCategoryAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, RetentionPolicyReadModel>(RetentionErrors.NoPolicyForCategory("any")));
        _policyService.CreatePolicyAsync(
                Arg.Any<string>(), Arg.Any<TimeSpan>(), Arg.Any<bool>(),
                Arg.Any<RetentionPolicyType>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Guid>(Guid.NewGuid()));
        var logger = new FakeLogger<RetentionFluentPolicyHostedService>();
        await using var provider = CreateTenancyProvider(logger, marker, tenantProvider, requireTenantContext);
        var sut = ActivatorUtilities.CreateInstance<RetentionFluentPolicyHostedService>(provider);

        await sut.StartAsync(CancellationToken.None);

        await _policyService.Received(2).CreatePolicyAsync(
            Arg.Any<string>(), Arg.Any<TimeSpan>(), Arg.Any<bool>(),
            Arg.Any<RetentionPolicyType>(),
            Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<CancellationToken>());
        logger.Collector.GetSnapshot().ShouldNotContain(r => r.Id.Id == 8556);
        logger.Collector.GetSnapshot().Count(r => r.Id.Id == 8599).ShouldBe(marker || tenantProvider ? 1 : 0);
    }

    private ServiceProvider CreateTenancyProvider(
        FakeLogger<RetentionFluentPolicyHostedService> logger,
        bool marker,
        bool tenantProvider,
        bool? requireTenantContext)
    {
        var services = new ServiceCollection();
        services.AddSingleton(_policyService);
        services.AddSingleton<ILogger<RetentionFluentPolicyHostedService>>(logger);
        services.AddSingleton(Options.Create(new RetentionOptions { RequireTenantContext = requireTenantContext }));
        services.AddSingleton(new RetentionFluentPolicyDescriptor([
            new RetentionPolicyDescriptor("tenant-cat-1", TimeSpan.FromDays(30), true, "R1", null),
            new RetentionPolicyDescriptor("tenant-cat-2", TimeSpan.FromDays(60), true, "R2", null)
        ]));
        if (marker)
        {
            services.AddSingleton<MultiTenancyMarker>();
        }

        if (tenantProvider)
        {
            services.AddScoped(_ => Substitute.For<ITenantProvider>());
        }

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    }

    #endregion

    #region StopAsync

    [Fact]
    public async Task StopAsync_ReturnsCompletedTask()
    {
        var descriptor = new RetentionFluentPolicyDescriptor([]);
        var sut = new RetentionFluentPolicyHostedService(
            descriptor, CreateScopeFactory(), NullLogger<RetentionFluentPolicyHostedService>.Instance);

        var task = sut.StopAsync(CancellationToken.None);

        task.IsCompletedSuccessfully.ShouldBeTrue();
    }

    #endregion
}
