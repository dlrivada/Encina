using Encina.Caching;
using Encina.Compliance.Retention;
using Encina.Compliance.Retention.Abstractions;
using Encina.Compliance.Retention.Aggregates;
using Encina.Compliance.Retention.ReadModels;
using Encina.Marten;
using Encina.Marten.Projections;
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
/// Tenant requirement of <see cref="RetentionValidationPipelineBehavior{TRequest, TResponse}"/>: with
/// tenancy in use, a tracked request without a tenant is refused before the handler runs.
/// </summary>
public sealed class RetentionValidationPipelineBehaviorTenantTests
{
    private const string TenantRequiredCode = "tenancy.tenant_required";

    private readonly IRetentionRecordService _recordService = Substitute.For<IRetentionRecordService>();
    private readonly FakeLogger<RetentionValidationPipelineBehavior<TrackedCommand, TrackedResponse>> _logger = new();
    private int _handlerCalls;

    public enum TenancySignal
    {
        RequireTenantContext,
        Marker,
        TenantProvider
    }

    [RetentionPeriod(Days = 365, DataCategory = "test-category", Reason = "Test")]
    private sealed record TrackedResponse
    {
        public string Id { get; init; } = "entity-1";
    }

    private sealed record TrackedCommand : IRequest<TrackedResponse>;

    private sealed record PlainResponse;

    private sealed record PlainCommand : IRequest<PlainResponse>;

    [Theory]
    [InlineData(RetentionEnforcementMode.Block, TenancySignal.RequireTenantContext, null)]
    [InlineData(RetentionEnforcementMode.Warn, TenancySignal.RequireTenantContext, null)]
    [InlineData(RetentionEnforcementMode.Block, TenancySignal.Marker, null)]
    [InlineData(RetentionEnforcementMode.Warn, TenancySignal.Marker, "")]
    [InlineData(RetentionEnforcementMode.Block, TenancySignal.TenantProvider, "   ")]
    [InlineData(RetentionEnforcementMode.Warn, TenancySignal.TenantProvider, null)]
    public async Task Handle_TenancyInUseAndNoTenant_RefusesBeforeTheHandler(
        RetentionEnforcementMode mode, TenancySignal signal, string? tenantId)
    {
        var sut = CreateSut(mode, signal);

        var result = await HandleAsync(sut, tenantId);

        _handlerCalls.ShouldBe(0);
        await _recordService.DidNotReceiveWithAnyArgs().TrackEntityAsync(
            default!, default!, default, default, default, default, default);
        result.IsLeft.ShouldBeTrue();
        ((EncinaError)result).GetCode().IfNone(string.Empty).ShouldBe(TenantRequiredCode);
    }

    [Fact]
    public async Task Handle_TenancyInUseAndNoRequestContext_RefusesBeforeTheHandler()
    {
        var sut = CreateSut(RetentionEnforcementMode.Block, TenancySignal.Marker);

        var result = await sut.Handle(new TrackedCommand(), null!, Handler, CancellationToken.None);

        _handlerCalls.ShouldBe(0);
        ((EncinaError)result).GetCode().IfNone(string.Empty).ShouldBe(TenantRequiredCode);
    }

    [Fact]
    public async Task Handle_TenancyInUseAndNoTenant_LogsEvent8538WithTheCodeOnly()
    {
        var sut = CreateSut(RetentionEnforcementMode.Warn, TenancySignal.Marker);

        await HandleAsync(sut, tenantId: null);

        var record = _logger.Collector.GetSnapshot().Single(r => r.Id.Id == 8538);
        record.Level.ShouldBe(LogLevel.Warning);
        record.Message.ShouldContain(TenantRequiredCode);
        record.Message.ShouldContain(nameof(TrackedCommand));
        record.Message.ShouldNotContain(TenancyErrors.TenantRequired().Message);
    }

    [Theory]
    [InlineData(TenancySignal.RequireTenantContext)]
    [InlineData(TenancySignal.Marker)]
    [InlineData(TenancySignal.TenantProvider)]
    public async Task Handle_TenancyInUseWithTenant_RunsTheHandlerAndTracksUnderTheTenant(TenancySignal signal)
    {
        var sut = CreateSut(RetentionEnforcementMode.Block, signal);

        var result = await HandleAsync(sut, "tenant-a");

        result.IsRight.ShouldBeTrue();
        _handlerCalls.ShouldBe(1);
        await _recordService.Received(1).TrackEntityAsync(
            "entity-1", "test-category", Guid.Empty, TimeSpan.FromDays(365), "tenant-a",
            Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(TenancySignal.Marker, false)]
    [InlineData(TenancySignal.TenantProvider, false)]
    [InlineData(null, false)]
    public async Task Handle_TenantNotRequiredAndNoTenant_RunsTheHandlerAndTracks(
        TenancySignal? signal, bool? requireTenantContext)
    {
        var sut = CreateSut(RetentionEnforcementMode.Block, signal, requireTenantContext);

        var result = await HandleAsync(sut, tenantId: null);

        result.IsRight.ShouldBeTrue();
        _handlerCalls.ShouldBe(1);
        await _recordService.ReceivedWithAnyArgs(1).TrackEntityAsync(
            default!, default!, default, default, default, default, default);
    }

    [Theory]
    [InlineData(TenancySignal.RequireTenantContext)]
    [InlineData(TenancySignal.Marker)]
    public async Task Handle_DisabledModeAndNoTenant_RunsTheHandlerWithoutTracking(TenancySignal signal)
    {
        var sut = CreateSut(RetentionEnforcementMode.Disabled, signal);

        var result = await HandleAsync(sut, tenantId: null);

        result.IsRight.ShouldBeTrue();
        _handlerCalls.ShouldBe(1);
        await _recordService.DidNotReceiveWithAnyArgs().TrackEntityAsync(
            default!, default!, default, default, default, default, default);
    }

    [Fact]
    public async Task Handle_UntrackedResponseAndNoTenant_RunsTheHandler()
    {
        var sut = new RetentionValidationPipelineBehavior<PlainCommand, PlainResponse>(
            _recordService,
            Substitute.For<IRetentionPolicyService>(),
            Options.Create(new RetentionOptions { EnforcementMode = RetentionEnforcementMode.Block }),
            NullLogger<RetentionValidationPipelineBehavior<PlainCommand, PlainResponse>>.Instance,
            multiTenancy: new MultiTenancyMarker());

        var result = await sut.Handle(
            new PlainCommand(),
            Substitute.For<IRequestContext>(),
            () => new ValueTask<Either<EncinaError, PlainResponse>>(
                Right<EncinaError, PlainResponse>(new PlainResponse())),
            CancellationToken.None);

        result.IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task AddEncinaRetention_MultiTenantApplicationAndNoTenant_ResolvedBehaviorRefuses()
    {
        var services = new ServiceCollection();
        services.AddLogging();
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
        });

        using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        using var scope = provider.CreateScope();
        var sut = scope.ServiceProvider
            .GetServices<IPipelineBehavior<TrackedCommand, TrackedResponse>>()
            .Single();

        var result = await sut.Handle(
            new TrackedCommand(), Substitute.For<IRequestContext>(), Handler, CancellationToken.None);

        _handlerCalls.ShouldBe(0);
        ((EncinaError)result).GetCode().IfNone(string.Empty).ShouldBe(TenantRequiredCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task Handle_BlankTenant_TracksTheRecordWithANullTenant(string? tenantId)
    {
        var sut = CreateSut(RetentionEnforcementMode.Block, signal: null);

        var result = await HandleAsync(sut, tenantId);

        result.IsRight.ShouldBeTrue();
        await _recordService.Received(1).TrackEntityAsync(
            "entity-1", "test-category", Guid.Empty, TimeSpan.FromDays(365),
            Arg.Is<string?>(tenant => tenant == null), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    private ValueTask<Either<EncinaError, TrackedResponse>> Handler()
    {
        _handlerCalls++;
        return new ValueTask<Either<EncinaError, TrackedResponse>>(
            Right<EncinaError, TrackedResponse>(new TrackedResponse()));
    }

    private RetentionValidationPipelineBehavior<TrackedCommand, TrackedResponse> CreateSut(
        RetentionEnforcementMode mode, TenancySignal? signal, bool? requireTenantContext = null)
    {
#pragma warning disable CA2012 // NSubstitute mock setup for ValueTask-returning method
        _recordService.TrackEntityAsync(
                Arg.Any<string>(), Arg.Any<string>(), Arg.Any<Guid>(), Arg.Any<TimeSpan>(),
                Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, Guid>>(Guid.NewGuid()));
#pragma warning restore CA2012

        var options = new RetentionOptions
        {
            EnforcementMode = mode,
            RequireTenantContext = signal == TenancySignal.RequireTenantContext ? true : requireTenantContext
        };

        var services = new ServiceCollection();
        services.AddSingleton(_recordService);
        services.AddSingleton(Substitute.For<IRetentionPolicyService>());
        services.AddSingleton(Options.Create(options));
        services.AddSingleton<ILogger<RetentionValidationPipelineBehavior<TrackedCommand, TrackedResponse>>>(_logger);
        if (signal == TenancySignal.Marker)
        {
            services.AddSingleton<MultiTenancyMarker>();
        }

        if (signal == TenancySignal.TenantProvider)
        {
            services.AddSingleton(Substitute.For<ITenantProvider>());
        }

        return ActivatorUtilities.CreateInstance<RetentionValidationPipelineBehavior<TrackedCommand, TrackedResponse>>(
            services.BuildServiceProvider());
    }

    private ValueTask<Either<EncinaError, TrackedResponse>> HandleAsync(
        RetentionValidationPipelineBehavior<TrackedCommand, TrackedResponse> sut, string? tenantId)
    {
        var context = Substitute.For<IRequestContext>();
        context.TenantId.Returns(tenantId);

        return sut.Handle(new TrackedCommand(), context, Handler, CancellationToken.None);
    }
}
