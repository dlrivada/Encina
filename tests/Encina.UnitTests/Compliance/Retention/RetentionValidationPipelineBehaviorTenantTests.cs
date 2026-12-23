using Encina.Compliance.Retention;
using Encina.Compliance.Retention.Abstractions;
using Encina.Tenancy;

using LanguageExt;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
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

    private RetentionValidationPipelineBehavior<TrackedCommand, TrackedResponse> CreateSut(
        RetentionEnforcementMode mode, TenancySignal? signal, bool? requireTenantContext = null)
    {
        _recordService.TrackEntityAsync(
                Arg.Any<string>(), Arg.Any<string>(), Arg.Any<Guid>(), Arg.Any<TimeSpan>(),
                Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, Guid>>(Guid.NewGuid()));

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

        return sut.Handle(
            new TrackedCommand(),
            context,
            () =>
            {
                _handlerCalls++;
                return new ValueTask<Either<EncinaError, TrackedResponse>>(
                    Right<EncinaError, TrackedResponse>(new TrackedResponse()));
            },
            CancellationToken.None);
    }
}
