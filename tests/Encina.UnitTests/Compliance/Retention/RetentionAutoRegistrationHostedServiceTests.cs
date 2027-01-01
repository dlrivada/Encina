using System.Reflection;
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
/// Unit tests for <see cref="RetentionAutoRegistrationHostedService"/>.
/// </summary>
public sealed class RetentionAutoRegistrationHostedServiceTests
{
    private readonly IRetentionPolicyService _policyService = Substitute.For<IRetentionPolicyService>();

    private IServiceScopeFactory CreateScopeFactory()
    {
        var services = new ServiceCollection();
        services.AddSingleton(_policyService);
        var provider = services.BuildServiceProvider();
        return provider.GetRequiredService<IServiceScopeFactory>();
    }

    #region StartAsync - Skip Scenarios

    [Fact]
    public async Task StartAsync_AutoRegisterDisabledAndNoFluent_SkipsRegistration()
    {
        var options = new RetentionOptions { AutoRegisterFromAttributes = false };
        var descriptor = new RetentionAutoRegistrationDescriptor([]);
        var sut = new RetentionAutoRegistrationHostedService(
            descriptor,
            Options.Create(options),
            CreateScopeFactory(),
            NullLogger<RetentionAutoRegistrationHostedService>.Instance);

        await sut.StartAsync(CancellationToken.None);

        await _policyService.DidNotReceive()
            .CreatePolicyAsync(
                Arg.Any<string>(), Arg.Any<TimeSpan>(), Arg.Any<bool>(),
                Arg.Any<RetentionPolicyType>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartAsync_AutoRegisterEnabledButEmptyAssembliesNoFluent_SkipsRegistration()
    {
        var options = new RetentionOptions { AutoRegisterFromAttributes = true };
        var descriptor = new RetentionAutoRegistrationDescriptor([]);
        var sut = new RetentionAutoRegistrationHostedService(
            descriptor,
            Options.Create(options),
            CreateScopeFactory(),
            NullLogger<RetentionAutoRegistrationHostedService>.Instance);

        await sut.StartAsync(CancellationToken.None);

        await _policyService.DidNotReceive()
            .CreatePolicyAsync(
                Arg.Any<string>(), Arg.Any<TimeSpan>(), Arg.Any<bool>(),
                Arg.Any<RetentionPolicyType>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<CancellationToken>());
    }

    #endregion

    #region StartAsync - Attribute Discovery

    [Fact]
    public async Task StartAsync_WithAttributeDecoratedTypes_DiscoversPolicies()
    {
        // Scan the test assembly which contains our test types below
        var testAssembly = typeof(RetentionAutoRegistrationHostedServiceTests).Assembly;
        var options = new RetentionOptions { AutoRegisterFromAttributes = true };
        var descriptor = new RetentionAutoRegistrationDescriptor([testAssembly]);

        // Setup policy service to return "not found" for get, "success" for create
        _policyService.GetPolicyByCategoryAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, RetentionPolicyReadModel>(
                RetentionErrors.NoPolicyForCategory("test")));

        _policyService.CreatePolicyAsync(
                Arg.Any<string>(), Arg.Any<TimeSpan>(), Arg.Any<bool>(),
                Arg.Any<RetentionPolicyType>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Guid>(Guid.NewGuid()));

        var sut = new RetentionAutoRegistrationHostedService(
            descriptor,
            Options.Create(options),
            CreateScopeFactory(),
            NullLogger<RetentionAutoRegistrationHostedService>.Instance);

        await sut.StartAsync(CancellationToken.None);

        // Should have attempted to create at least some policies
        // (test assembly contains decorated types below)
        await _policyService.Received().CreatePolicyAsync(
            Arg.Any<string>(), Arg.Any<TimeSpan>(), Arg.Any<bool>(),
            Arg.Any<RetentionPolicyType>(),
            Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartAsync_PolicyAlreadyExists_SkipsCreation()
    {
        var testAssembly = typeof(RetentionAutoRegistrationHostedServiceTests).Assembly;
        var options = new RetentionOptions { AutoRegisterFromAttributes = true };
        var descriptor = new RetentionAutoRegistrationDescriptor([testAssembly]);

        // All policies already exist
        _policyService.GetPolicyByCategoryAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, RetentionPolicyReadModel>(new RetentionPolicyReadModel
            {
                Id = Guid.NewGuid(),
                DataCategory = "test-data",
                RetentionPeriod = TimeSpan.FromDays(365),
                IsActive = true
            }));

        var sut = new RetentionAutoRegistrationHostedService(
            descriptor,
            Options.Create(options),
            CreateScopeFactory(),
            NullLogger<RetentionAutoRegistrationHostedService>.Instance);

        await sut.StartAsync(CancellationToken.None);

        // Should NOT create any policies since they all exist
        await _policyService.DidNotReceive()
            .CreatePolicyAsync(
                Arg.Any<string>(), Arg.Any<TimeSpan>(), Arg.Any<bool>(),
                Arg.Any<RetentionPolicyType>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartAsync_CreatePolicyFails_LogsWarningAndContinues()
    {
        var testAssembly = typeof(RetentionAutoRegistrationHostedServiceTests).Assembly;
        var options = new RetentionOptions { AutoRegisterFromAttributes = true };
        var descriptor = new RetentionAutoRegistrationDescriptor([testAssembly]);

        _policyService.GetPolicyByCategoryAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, RetentionPolicyReadModel>(
                RetentionErrors.NoPolicyForCategory("test")));

        _policyService.CreatePolicyAsync(
                Arg.Any<string>(), Arg.Any<TimeSpan>(), Arg.Any<bool>(),
                Arg.Any<RetentionPolicyType>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, Guid>(
                RetentionErrors.StoreError("Create", "Store unavailable")));

        var sut = new RetentionAutoRegistrationHostedService(
            descriptor,
            Options.Create(options),
            CreateScopeFactory(),
            NullLogger<RetentionAutoRegistrationHostedService>.Instance);

        // Should not throw, should handle errors gracefully
        await sut.StartAsync(CancellationToken.None);
    }

    [Fact]
    public async Task StartAsync_CreatePolicyThrows_LogsWarningAndContinues()
    {
        var testAssembly = typeof(RetentionAutoRegistrationHostedServiceTests).Assembly;
        var options = new RetentionOptions { AutoRegisterFromAttributes = true };
        var descriptor = new RetentionAutoRegistrationDescriptor([testAssembly]);

        _policyService.GetPolicyByCategoryAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, RetentionPolicyReadModel>(
                RetentionErrors.NoPolicyForCategory("test")));

#pragma warning disable CA2012 // NSubstitute mock setup for ValueTask-returning method
        _policyService.CreatePolicyAsync(
                Arg.Any<string>(), Arg.Any<TimeSpan>(), Arg.Any<bool>(),
                Arg.Any<RetentionPolicyType>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns<ValueTask<Either<EncinaError, Guid>>>(_ =>
                throw new InvalidOperationException("Database unavailable"));
#pragma warning restore CA2012

        var sut = new RetentionAutoRegistrationHostedService(
            descriptor,
            Options.Create(options),
            CreateScopeFactory(),
            NullLogger<RetentionAutoRegistrationHostedService>.Instance);

        // Should not throw — exception is caught and logged
        await sut.StartAsync(CancellationToken.None);
    }

    [Fact]
    public async Task StartAsync_LookupReturnsStoreError_CreatesNothingAndLogsTheCode()
    {
        var fluentDescriptor = new RetentionFluentPolicyDescriptor([
            new RetentionPolicyDescriptor("lookup-category", TimeSpan.FromDays(30), true, "Reason", null),
            new RetentionPolicyDescriptor("next-category", TimeSpan.FromDays(60), true, "Reason", null)
        ]);

        _policyService.GetPolicyByCategoryAsync("lookup-category", Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, RetentionPolicyReadModel>(
                RetentionErrors.StoreError("GetPolicyByCategory", "Connection refused")));
        _policyService.GetPolicyByCategoryAsync("next-category", Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, RetentionPolicyReadModel>(
                RetentionErrors.NoPolicyForCategory("next-category")));
        _policyService.CreatePolicyAsync(
                "next-category", Arg.Any<TimeSpan>(), Arg.Any<bool>(),
                Arg.Any<RetentionPolicyType>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Guid>(Guid.NewGuid()));

        var logger = new FakeLogger<RetentionAutoRegistrationHostedService>();
        var sut = new RetentionAutoRegistrationHostedService(
            new RetentionAutoRegistrationDescriptor([]),
            Options.Create(new RetentionOptions { AutoRegisterFromAttributes = false }),
            CreateScopeFactory(),
            logger,
            fluentDescriptor);

        await sut.StartAsync(CancellationToken.None);

        await _policyService.DidNotReceive().CreatePolicyAsync(
            "lookup-category", Arg.Any<TimeSpan>(), Arg.Any<bool>(),
            Arg.Any<RetentionPolicyType>(),
            Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<CancellationToken>());
        await _policyService.Received(1).CreatePolicyAsync(
            "next-category", Arg.Any<TimeSpan>(), Arg.Any<bool>(),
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
    public async Task StartAsync_LookupThrowsWithoutHostCancellation_LogsAndContinues(bool isCancellation)
    {
        var fluentDescriptor = new RetentionFluentPolicyDescriptor([
            new RetentionPolicyDescriptor("timeout-category", TimeSpan.FromDays(30), true, "Reason", null),
            new RetentionPolicyDescriptor("after-category", TimeSpan.FromDays(60), true, "Reason", null)
        ]);

        _policyService.GetPolicyByCategoryAsync("after-category", Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, RetentionPolicyReadModel>(
                RetentionErrors.NoPolicyForCategory("after-category")));
        _policyService.CreatePolicyAsync(
                "after-category", Arg.Any<TimeSpan>(), Arg.Any<bool>(),
                Arg.Any<RetentionPolicyType>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Guid>(Guid.NewGuid()));

#pragma warning disable CA2012 // NSubstitute mock setup for ValueTask-returning method
        _policyService.GetPolicyByCategoryAsync("timeout-category", Arg.Any<CancellationToken>())
            .Returns<ValueTask<Either<EncinaError, RetentionPolicyReadModel>>>(_ =>
                throw (isCancellation ? new OperationCanceledException() : new InvalidOperationException()));
#pragma warning restore CA2012

        var logger = new FakeLogger<RetentionAutoRegistrationHostedService>();
        var sut = new RetentionAutoRegistrationHostedService(
            new RetentionAutoRegistrationDescriptor([]),
            Options.Create(new RetentionOptions { AutoRegisterFromAttributes = false }),
            CreateScopeFactory(),
            logger,
            fluentDescriptor);

        await sut.StartAsync(CancellationToken.None);

        logger.Collector.GetSnapshot().ShouldContain(r => r.Level == LogLevel.Warning);
        await _policyService.Received(1).CreatePolicyAsync(
            "after-category", Arg.Any<TimeSpan>(), Arg.Any<bool>(),
            Arg.Any<RetentionPolicyType>(),
            Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task StartAsync_HostCancelsDuringTheLookup_PropagatesAndLogsNoFailure(bool lookupThrows)
    {
        using var cts = new CancellationTokenSource();
        var fluentDescriptor = new RetentionFluentPolicyDescriptor([
            new RetentionPolicyDescriptor("cancel-category", TimeSpan.FromDays(30), true, "Reason", null)
        ]);

#pragma warning disable CA2012 // NSubstitute mock setup for ValueTask-returning method
        _policyService.GetPolicyByCategoryAsync("cancel-category", cts.Token)
            .Returns(_ =>
            {
                cts.Cancel();
                return lookupThrows
                    ? throw new OperationCanceledException(cts.Token)
                    : ValueTask.FromResult(Left<EncinaError, RetentionPolicyReadModel>(
                        RetentionErrors.StoreError("GetPolicyByCategory", "Cancelled")));
            });
#pragma warning restore CA2012

        var logger = new FakeLogger<RetentionAutoRegistrationHostedService>();
        var sut = new RetentionAutoRegistrationHostedService(
            new RetentionAutoRegistrationDescriptor([]),
            Options.Create(new RetentionOptions { AutoRegisterFromAttributes = false }),
            CreateScopeFactory(),
            logger,
            fluentDescriptor);

        await Should.ThrowAsync<OperationCanceledException>(() => sut.StartAsync(cts.Token));

        logger.Collector.GetSnapshot().ShouldNotContain(r => r.Level == LogLevel.Warning);
    }

    [Fact]
    public async Task StartAsync_HostCancelsAndCreateReturnsError_PropagatesAndLogsNoFailure()
    {
        using var cts = new CancellationTokenSource();
        var fluentDescriptor = new RetentionFluentPolicyDescriptor([
            new RetentionPolicyDescriptor("create-cancel-category", TimeSpan.FromDays(30), true, "Reason", null)
        ]);

        _policyService.GetPolicyByCategoryAsync("create-cancel-category", cts.Token)
            .Returns(Left<EncinaError, RetentionPolicyReadModel>(
                RetentionErrors.NoPolicyForCategory("create-cancel-category")));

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

        var logger = new FakeLogger<RetentionAutoRegistrationHostedService>();
        var sut = new RetentionAutoRegistrationHostedService(
            new RetentionAutoRegistrationDescriptor([]),
            Options.Create(new RetentionOptions { AutoRegisterFromAttributes = false }),
            CreateScopeFactory(),
            logger,
            fluentDescriptor);

        await Should.ThrowAsync<OperationCanceledException>(() => sut.StartAsync(cts.Token));

        logger.Collector.GetSnapshot().ShouldNotContain(r => r.Id.Id == 8596);
    }

    #endregion

    #region StartAsync - Fluent Policy Merge

    [Fact]
    public async Task StartAsync_WithFluentPoliciesOnly_CreatesFluentPolicies()
    {
        var options = new RetentionOptions { AutoRegisterFromAttributes = false };
        var descriptor = new RetentionAutoRegistrationDescriptor([]);
        var fluentDescriptor = new RetentionFluentPolicyDescriptor([
            new RetentionPolicyDescriptor("fluent-category", TimeSpan.FromDays(180), true, "Fluent reason", null)
        ]);

        _policyService.GetPolicyByCategoryAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, RetentionPolicyReadModel>(
                RetentionErrors.NoPolicyForCategory("test")));

        _policyService.CreatePolicyAsync(
                Arg.Any<string>(), Arg.Any<TimeSpan>(), Arg.Any<bool>(),
                Arg.Any<RetentionPolicyType>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Guid>(Guid.NewGuid()));

        var sut = new RetentionAutoRegistrationHostedService(
            descriptor,
            Options.Create(options),
            CreateScopeFactory(),
            NullLogger<RetentionAutoRegistrationHostedService>.Instance,
            fluentDescriptor);

        await sut.StartAsync(CancellationToken.None);

        await _policyService.Received(1).CreatePolicyAsync(
            "fluent-category",
            TimeSpan.FromDays(180),
            true,
            RetentionPolicyType.TimeBased,
            Arg.Any<string?>(),
            Arg.Any<string?>(),
            Arg.Any<string?>(),
            Arg.Any<string?>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartAsync_FluentPolicyWithLegalBasisButNoReason_UsesLegalBasisAsReason()
    {
        var options = new RetentionOptions { AutoRegisterFromAttributes = false };
        var descriptor = new RetentionAutoRegistrationDescriptor([]);
        var fluentDescriptor = new RetentionFluentPolicyDescriptor([
            new RetentionPolicyDescriptor("legal-category", TimeSpan.FromDays(365), false, null, "GDPR Art. 5")
        ]);

        _policyService.GetPolicyByCategoryAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, RetentionPolicyReadModel>(
                RetentionErrors.NoPolicyForCategory("test")));

        _policyService.CreatePolicyAsync(
                Arg.Any<string>(), Arg.Any<TimeSpan>(), Arg.Any<bool>(),
                Arg.Any<RetentionPolicyType>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Guid>(Guid.NewGuid()));

        var sut = new RetentionAutoRegistrationHostedService(
            descriptor,
            Options.Create(options),
            CreateScopeFactory(),
            NullLogger<RetentionAutoRegistrationHostedService>.Instance,
            fluentDescriptor);

        await sut.StartAsync(CancellationToken.None);

        // The reason should fall back to legal basis
        await _policyService.Received(1).CreatePolicyAsync(
            "legal-category",
            TimeSpan.FromDays(365),
            false,
            RetentionPolicyType.TimeBased,
            "GDPR Art. 5",
            Arg.Any<string?>(),
            Arg.Any<string?>(),
            Arg.Any<string?>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartAsync_FluentPolicyWithNeitherReasonNorLegalBasis_UsesDefaultReason()
    {
        var options = new RetentionOptions { AutoRegisterFromAttributes = false };
        var descriptor = new RetentionAutoRegistrationDescriptor([]);
        var fluentDescriptor = new RetentionFluentPolicyDescriptor([
            new RetentionPolicyDescriptor("no-reason", TimeSpan.FromDays(30), true, null, null)
        ]);

        _policyService.GetPolicyByCategoryAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, RetentionPolicyReadModel>(
                RetentionErrors.NoPolicyForCategory("test")));

        _policyService.CreatePolicyAsync(
                Arg.Any<string>(), Arg.Any<TimeSpan>(), Arg.Any<bool>(),
                Arg.Any<RetentionPolicyType>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Guid>(Guid.NewGuid()));

        var sut = new RetentionAutoRegistrationHostedService(
            descriptor,
            Options.Create(options),
            CreateScopeFactory(),
            NullLogger<RetentionAutoRegistrationHostedService>.Instance,
            fluentDescriptor);

        await sut.StartAsync(CancellationToken.None);

        await _policyService.Received(1).CreatePolicyAsync(
            "no-reason",
            TimeSpan.FromDays(30),
            true,
            RetentionPolicyType.TimeBased,
            "Configured via AddPolicy() fluent API",
            Arg.Any<string?>(),
            Arg.Any<string?>(),
            Arg.Any<string?>(),
            Arg.Any<CancellationToken>());
    }

    #endregion

    #region StartAsync - Multi-Tenancy

    [Theory]
    [InlineData(true, false, null)]
    [InlineData(false, true, null)]
    [InlineData(false, false, true)]
    public async Task StartAsync_UnderTenantScoping_SeedsNothingAndLogsOneWarningWithTheCount(
        bool marker, bool tenantProvider, bool? requireTenantContext)
    {
        var logger = new FakeLogger<RetentionAutoRegistrationHostedService>();
        await using var provider = CreateTenancyProvider(logger, marker, tenantProvider, requireTenantContext);
        var sut = ActivatorUtilities.CreateInstance<RetentionAutoRegistrationHostedService>(provider);

        await sut.StartAsync(CancellationToken.None);

        _policyService.ReceivedCalls().ShouldBeEmpty();
        var record = logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Id.Id.ShouldBe(8556);
        record.Level.ShouldBe(LogLevel.Warning);
        record.Message.ShouldContain("PolicyCount=2, Categories=tenant-cat-1, tenant-cat-2.");
        record.Message.ShouldContain(nameof(RetentionAutoRegistrationHostedService));
        record.Message.ShouldContain(nameof(IRetentionPolicyService));
    }

    [Fact]
    public async Task StartAsync_AttributePoliciesUnderTenantScoping_SeedsNothing()
    {
        var logger = new FakeLogger<RetentionAutoRegistrationHostedService>();
        var services = new ServiceCollection();
        services.AddSingleton(_policyService);
        services.AddSingleton<MultiTenancyMarker>();
        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        var sut = new RetentionAutoRegistrationHostedService(
            new RetentionAutoRegistrationDescriptor([typeof(AutoRegTestFinancialRecord).Assembly]),
            Options.Create(new RetentionOptions { AutoRegisterFromAttributes = true }),
            provider.GetRequiredService<IServiceScopeFactory>(),
            logger);

        await sut.StartAsync(CancellationToken.None);

        _policyService.ReceivedCalls().ShouldBeEmpty();
        var warning = logger.Collector.GetSnapshot()
            .Where(r => r.Level >= LogLevel.Warning)
            .ShouldHaveSingleItem();
        warning.Id.Id.ShouldBe(8556);
        warning.Message.ShouldNotContain("PolicyCount=0");
    }

    [Theory]
    [InlineData(true, false, false)]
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
        var logger = new FakeLogger<RetentionAutoRegistrationHostedService>();
        await using var provider = CreateTenancyProvider(logger, marker, tenantProvider, requireTenantContext);
        var sut = ActivatorUtilities.CreateInstance<RetentionAutoRegistrationHostedService>(provider);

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

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StartAsync_OptedOutWithNothingToSeed_LogsTheOptOut(bool scanAssembly)
    {
        var logger = new FakeLogger<RetentionAutoRegistrationHostedService>();
        var services = new ServiceCollection();
        services.AddSingleton<MultiTenancyMarker>();
        await using var provider = services.BuildServiceProvider();
        var sut = new RetentionAutoRegistrationHostedService(
            new RetentionAutoRegistrationDescriptor(scanAssembly ? [typeof(string).Assembly] : []),
            Options.Create(new RetentionOptions { RequireTenantContext = false }),
            provider.GetRequiredService<IServiceScopeFactory>(),
            logger);

        await sut.StartAsync(CancellationToken.None);

        logger.Collector.GetSnapshot().Count(r => r.Id.Id == 8599).ShouldBe(1);
    }

    private ServiceProvider CreateTenancyProvider(
        FakeLogger<RetentionAutoRegistrationHostedService> logger,
        bool marker,
        bool tenantProvider,
        bool? requireTenantContext)
    {
        var services = new ServiceCollection();
        services.AddSingleton(_policyService);
        services.AddSingleton<ILogger<RetentionAutoRegistrationHostedService>>(logger);
        services.AddSingleton(Options.Create(new RetentionOptions
        {
            AutoRegisterFromAttributes = false,
            RequireTenantContext = requireTenantContext
        }));
        services.AddSingleton(new RetentionAutoRegistrationDescriptor([]));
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
    public async Task StopAsync_CompletesImmediately()
    {
        var sut = new RetentionAutoRegistrationHostedService(
            new RetentionAutoRegistrationDescriptor([]),
            Options.Create(new RetentionOptions()),
            CreateScopeFactory(),
            NullLogger<RetentionAutoRegistrationHostedService>.Instance);

        var task = sut.StopAsync(CancellationToken.None);

        task.IsCompletedSuccessfully.ShouldBeTrue();
    }

    #endregion

    // ========================================================================
    // Test types with [RetentionPeriod] attributes for discovery testing
    // ========================================================================

    [RetentionPeriod(Years = 7, DataCategory = "auto-reg-test-financial",
        Reason = "Tax law retention")]
    internal sealed record AutoRegTestFinancialRecord
    {
        public string Id { get; init; } = string.Empty;
    }

    internal sealed record AutoRegTestRecordWithPropertyAttribute
    {
        public string Id { get; init; } = string.Empty;

        [RetentionPeriod(Days = 90, DataCategory = "auto-reg-test-session-logs")]
        public string? SessionData { get; init; }
    }
}
