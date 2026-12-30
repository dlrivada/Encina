using Encina.Compliance.Retention;
using Encina.Compliance.Retention.Abstractions;
using Encina.Compliance.Retention.Services;

using LanguageExt;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

namespace Encina.GuardTests.Compliance.Retention;

/// <summary>
/// Guard tests for <see cref="RetentionValidationPipelineBehavior{TRequest, TResponse}"/>
/// constructor null parameter handling.
/// </summary>
public sealed class RetentionValidationPipelineBehaviorGuardTests
{
    private readonly IRetentionRecordService _recordService = Substitute.For<IRetentionRecordService>();
    private readonly IRetentionPolicyService _policyService = Substitute.For<IRetentionPolicyService>();
    private readonly IOptions<RetentionOptions> _options = Options.Create(new RetentionOptions());

    private readonly ILogger<RetentionValidationPipelineBehavior<TestRequest, TestResponse>> _logger =
        NullLogger<RetentionValidationPipelineBehavior<TestRequest, TestResponse>>.Instance;

    [Fact]
    public void Constructor_NullRecordService_ThrowsArgumentNullException()
    {
        var act = () => new RetentionValidationPipelineBehavior<TestRequest, TestResponse>(
            null!, _policyService, _options, _logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("recordService");
    }

    [Fact]
    public void Constructor_NullPolicyService_ThrowsArgumentNullException()
    {
        var act = () => new RetentionValidationPipelineBehavior<TestRequest, TestResponse>(
            _recordService, null!, _options, _logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("policyService");
    }

    [Fact]
    public void Constructor_NullOptions_ThrowsArgumentNullException()
    {
        var act = () => new RetentionValidationPipelineBehavior<TestRequest, TestResponse>(
            _recordService, _policyService, null!, _logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("options");
    }

    [Fact]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        var act = () => new RetentionValidationPipelineBehavior<TestRequest, TestResponse>(
            _recordService, _policyService, _options, null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    [Fact]
    public void Constructor_NullTimeProvider_DefaultsToSystemClock()
    {
        var sut = new RetentionValidationPipelineBehavior<TestRequest, TestResponse>(
            _recordService, _policyService, _options, _logger, timeProvider: null);

        sut.Clock.ShouldBeSameAs(TimeProvider.System);
    }

    [Fact]
    public void Constructor_ExplicitTimeProvider_IsUsed()
    {
        var clock = Substitute.For<TimeProvider>();

        var sut = new RetentionValidationPipelineBehavior<TestRequest, TestResponse>(
            _recordService, _policyService, _options, _logger, clock);

        sut.Clock.ShouldBeSameAs(clock);
    }

    [Fact]
    public async Task Constructor_NullTenancySignals_DoesNotRequireATenant()
    {
        var sut = new RetentionValidationPipelineBehavior<TrackedRequest, TrackedResponse>(
            _recordService,
            _policyService,
            Options.Create(new RetentionOptions { EnforcementMode = RetentionEnforcementMode.Block }),
            NullLogger<RetentionValidationPipelineBehavior<TrackedRequest, TrackedResponse>>.Instance,
            timeProvider: null,
            tenantProvider: null,
            multiTenancy: null);
        var handled = false;

        await sut.Handle(
            new TrackedRequest(),
            Substitute.For<IRequestContext>(),
            () =>
            {
                handled = true;
                return new ValueTask<Either<EncinaError, TrackedResponse>>(
                    Prelude.Left<EncinaError, TrackedResponse>(EncinaErrors.Create("test.stop", "stop")));
            },
            CancellationToken.None);

        handled.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_NullRequest_ThrowsArgumentNullException()
    {
        var sut = new RetentionValidationPipelineBehavior<TestRequest, TestResponse>(
            _recordService, _policyService, _options, _logger);

        var act = async () => await sut.Handle(
            null!,
            Substitute.For<IRequestContext>(),
            () => new ValueTask<Either<EncinaError, TestResponse>>(
                Prelude.Right<EncinaError, TestResponse>(new TestResponse())),
            CancellationToken.None);

        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe("request");
    }

    [Fact]
    public void RefusesMissingTenant_NullOptions_ThrowsArgumentNullException()
    {
        Action act = () => _ = RetentionTenantScope.RefusesMissingTenant(null!, true, "tenant-a");

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("options");
    }

    [Fact]
    public void RefusesMissingTenant_NullTenantId_RefusesOnlyWhenATenantIsRequired()
    {
        RetentionTenantScope.RefusesMissingTenant(new RetentionOptions(), true, null).ShouldBeTrue();
        RetentionTenantScope.RefusesMissingTenant(new RetentionOptions(), false, null).ShouldBeFalse();
    }

    [Fact]
    public void LogOptOutOnce_NullOptions_ThrowsArgumentNullException()
    {
        Action act = () => RetentionTenantScope.LogOptOutOnce(null!, true, _logger);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("options");
    }

    [Fact]
    public void LogOptOutOnce_NullLogger_ThrowsArgumentNullException()
    {
        Action act = () => RetentionTenantScope.LogOptOutOnce(new RetentionOptions(), true, null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    // Test types for guard tests
    [RetentionPeriod(Days = 365, DataCategory = "test-category", Reason = "Test")]
    public sealed record TrackedResponse;
    public sealed record TrackedRequest : IRequest<TrackedResponse>;
    public sealed record TestRequest : IRequest<TestResponse>;
    public sealed record TestResponse;
}
