using Encina.Compliance.DataResidency;
using Encina.Compliance.DataResidency.Abstractions;
using Encina.Compliance.DataResidency.Attributes;
using Encina.Compliance.DataResidency.Model;

using LanguageExt;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

#pragma warning disable CA2012 // Use ValueTasks correctly (NSubstitute setup)

namespace Encina.GuardTests.Compliance.DataResidency;

/// <summary>
/// Guard tests for <see cref="DataResidencyPipelineBehavior{TRequest, TResponse}"/>
/// verifying null parameter handling in constructor and Handle method.
/// </summary>
public class DataResidencyPipelineBehaviorGuardTests
{
    private sealed record TestCommand(string Data) : IRequest<Unit>;

    private readonly IRegionContextProvider _regionCtx = Substitute.For<IRegionContextProvider>();
    private readonly IResidencyPolicyService _policyService = Substitute.For<IResidencyPolicyService>();
    private readonly ICrossBorderTransferValidator _transferValidator = Substitute.For<ICrossBorderTransferValidator>();
    private readonly IDataLocationService _locationService = Substitute.For<IDataLocationService>();
    private readonly IAdequacyDecisionProvider _adequacyProvider = Substitute.For<IAdequacyDecisionProvider>();
    private readonly IRecipientCertificationResolver _certificationResolver = Substitute.For<IRecipientCertificationResolver>();
    private readonly IOptions<DataResidencyOptions> _options = Options.Create(new DataResidencyOptions());
    private readonly TimeProvider _timeProvider = TimeProvider.System;
    private readonly Microsoft.Extensions.Logging.ILogger<DataResidencyPipelineBehavior<TestCommand, Unit>> _logger =
        NullLoggerFactory.Instance.CreateLogger<DataResidencyPipelineBehavior<TestCommand, Unit>>();

    #region Constructor Guards

    [Fact]
    public void Constructor_NullRegionContextProvider_ThrowsArgumentNullException()
    {
        var act = () => new DataResidencyPipelineBehavior<TestCommand, Unit>(
            null!, _policyService, _transferValidator, _locationService, _adequacyProvider, _certificationResolver, _options, _timeProvider, _logger);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("regionContextProvider");
    }

    [Fact]
    public void Constructor_NullResidencyPolicyService_ThrowsArgumentNullException()
    {
        var act = () => new DataResidencyPipelineBehavior<TestCommand, Unit>(
            _regionCtx, null!, _transferValidator, _locationService, _adequacyProvider, _certificationResolver, _options, _timeProvider, _logger);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("residencyPolicyService");
    }

    [Fact]
    public void Constructor_NullTransferValidator_ThrowsArgumentNullException()
    {
        var act = () => new DataResidencyPipelineBehavior<TestCommand, Unit>(
            _regionCtx, _policyService, null!, _locationService, _adequacyProvider, _certificationResolver, _options, _timeProvider, _logger);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("transferValidator");
    }

    [Fact]
    public void Constructor_NullDataLocationService_ThrowsArgumentNullException()
    {
        var act = () => new DataResidencyPipelineBehavior<TestCommand, Unit>(
            _regionCtx, _policyService, _transferValidator, null!, _adequacyProvider, _certificationResolver, _options, _timeProvider, _logger);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("dataLocationService");
    }

    [Fact]
    public void Constructor_NullAdequacyProvider_ThrowsArgumentNullException()
    {
        var act = () => new DataResidencyPipelineBehavior<TestCommand, Unit>(
            _regionCtx, _policyService, _transferValidator, _locationService, null!, _certificationResolver, _options, _timeProvider, _logger);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("adequacyProvider");
    }

    [Fact]
    public void Constructor_NullCertificationResolver_ThrowsArgumentNullException()
    {
        var act = () => new DataResidencyPipelineBehavior<TestCommand, Unit>(
            _regionCtx, _policyService, _transferValidator, _locationService, _adequacyProvider, null!, _options, _timeProvider, _logger);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("certificationResolver");
    }

    [Fact]
    public void Constructor_NullOptions_ThrowsArgumentNullException()
    {
        var act = () => new DataResidencyPipelineBehavior<TestCommand, Unit>(
            _regionCtx, _policyService, _transferValidator, _locationService, _adequacyProvider, _certificationResolver, null!, _timeProvider, _logger);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("options");
    }

    [Fact]
    public void Constructor_NullTimeProvider_ThrowsArgumentNullException()
    {
        var act = () => new DataResidencyPipelineBehavior<TestCommand, Unit>(
            _regionCtx, _policyService, _transferValidator, _locationService, _adequacyProvider, _certificationResolver, _options, null!, _logger);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("timeProvider");
    }

    [Fact]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        var act = () => new DataResidencyPipelineBehavior<TestCommand, Unit>(
            _regionCtx, _policyService, _transferValidator, _locationService, _adequacyProvider, _certificationResolver, _options, _timeProvider, null!);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    #endregion

    #region Handle Guards

    [Fact]
    public async Task Handle_NullRequest_ThrowsArgumentNullException()
    {
        var sut = new DataResidencyPipelineBehavior<TestCommand, Unit>(
            _regionCtx, _policyService, _transferValidator, _locationService, _adequacyProvider, _certificationResolver, _options, _timeProvider, _logger);

        var act = () => sut.Handle(
            null!,
            Substitute.For<IRequestContext>(),
            () => ValueTask.FromResult<Either<EncinaError, Unit>>(Unit.Default),
            CancellationToken.None).AsTask();

        await Should.ThrowAsync<ArgumentNullException>(act);
    }

    [Fact]
    public async Task Handle_MarkedRequestOutsideTheHomeRegion_InWarnMode_DeniesWithoutCallingNext()
    {
        var sut = CreateMarkedBehavior(RegionRegistry.US, RegionRegistry.DE);
        var nextCalled = false;

        var result = await sut.Handle(
            new MarkedCommand(),
            Substitute.For<IRequestContext>(),
            () =>
            {
                nextCalled = true;
                return ValueTask.FromResult<Either<EncinaError, Unit>>(Unit.Default);
            },
            CancellationToken.None);

        result.IsLeft.ShouldBeTrue();
        ((EncinaError)result).GetCode().IfNone(string.Empty).ShouldBe(DataResidencyErrors.RegionNotAllowedCode);
        nextCalled.ShouldBeFalse();
        await _policyService.DidNotReceiveWithAnyArgs().IsAllowedAsync(default!, default!, default);
    }

    [Fact]
    public async Task Handle_MarkedRequestWithNoHomeRegion_DeniesWithoutCallingNext()
    {
        var sut = CreateMarkedBehavior(null, RegionRegistry.DE);

        var result = await sut.Handle(
            new MarkedCommand(),
            Substitute.For<IRequestContext>(),
            () => ValueTask.FromResult<Either<EncinaError, Unit>>(Unit.Default),
            CancellationToken.None);

        result.IsLeft.ShouldBeTrue();
        ((EncinaError)result).GetCode().IfNone(string.Empty).ShouldBe(DataResidencyErrors.RegionNotAllowedCode);
    }

    [Fact]
    public async Task Handle_MarkedRequestInTheHomeRegion_CallsNext()
    {
        var sut = CreateMarkedBehavior(RegionRegistry.DE, RegionRegistry.DE);

        var result = await sut.Handle(
            new MarkedCommand(),
            Substitute.For<IRequestContext>(),
            () => ValueTask.FromResult<Either<EncinaError, Unit>>(Unit.Default),
            CancellationToken.None);

        result.IsRight.ShouldBeTrue();
    }

    private DataResidencyPipelineBehavior<MarkedCommand, Unit> CreateMarkedBehavior(Region? home, Region current)
    {
        _regionCtx.GetCurrentRegionAsync(Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, Region>>(current));

        return new DataResidencyPipelineBehavior<MarkedCommand, Unit>(
            _regionCtx, _policyService, _transferValidator, _locationService, _adequacyProvider, _certificationResolver,
            Options.Create(new DataResidencyOptions
            {
                EnforcementMode = DataResidencyEnforcementMode.Warn,
                DefaultRegion = home,
                TrackDataLocations = false
            }),
            _timeProvider,
            NullLoggerFactory.Instance.CreateLogger<DataResidencyPipelineBehavior<MarkedCommand, Unit>>());
    }

    [NoCrossBorderTransfer(DataCategory = "classified")]
    private sealed record MarkedCommand : IRequest<Unit>;

    #endregion
}
