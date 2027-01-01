using Encina.Compliance.DataResidency;
using Encina.Compliance.DataResidency.Abstractions;
using Encina.Compliance.DataResidency.Attributes;
using Encina.Compliance.DataResidency.Model;

using LanguageExt;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

using Shouldly;

#pragma warning disable CA2012 // Use ValueTasks correctly (NSubstitute setup)

namespace Encina.GuardTests.Compliance.DataResidency;

public class DefaultRegionRouterGuardTests
{
    private readonly IResidencyPolicyService _policyService = Substitute.For<IResidencyPolicyService>();
    private readonly IRegionContextProvider _contextProvider = Substitute.For<IRegionContextProvider>();
    private readonly ILogger<DefaultRegionRouter> _logger = NullLogger<DefaultRegionRouter>.Instance;
    private readonly IOptions<DataResidencyOptions> _options =
        Options.Create(new DataResidencyOptions { DefaultRegion = RegionRegistry.US });

    [Fact]
    public void Constructor_NullPolicy_ShouldThrow()
    {
        var act = () => new DefaultRegionRouter(null!, _contextProvider, _options, _logger);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("residencyPolicyService");
    }

    [Fact]
    public void Constructor_NullContextProvider_ShouldThrow()
    {
        var act = () => new DefaultRegionRouter(_policyService, null!, _options, _logger);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("regionContextProvider");
    }

    [Fact]
    public void Constructor_NullOptions_ShouldThrow()
    {
        var act = () => new DefaultRegionRouter(_policyService, _contextProvider, null!, _logger);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("options");
    }

    [Fact]
    public void Constructor_NullLogger_ShouldThrow()
    {
        var act = () => new DefaultRegionRouter(_policyService, _contextProvider, _options, null!);
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    [Fact]
    public async Task DetermineTargetRegionAsync_NullRequest_ShouldRouteByTheRequestType()
    {
        // Without an instance there is no runtime type: the router reads the attributes of TRequest.
        _contextProvider.GetCurrentRegionAsync(Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, Region>>(RegionRegistry.DE));
        var sut = new DefaultRegionRouter(_policyService, _contextProvider, _options, _logger);

        var result = await sut.DetermineTargetRegionAsync<string>(null!);

        result.Match(Right: r => r, Left: _ => null!).ShouldBe(RegionRegistry.DE);
    }

    [Fact]
    public async Task DetermineTargetRegionAsync_NullRequestOfARestrictedType_ShouldStillApplyItsAttributes()
    {
        _contextProvider.GetCurrentRegionAsync(Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, Region>>(RegionRegistry.US));
        _policyService.IsAllowedAsync("health-data", RegionRegistry.US, Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, bool>>(false));
        var sut = new DefaultRegionRouter(_policyService, _contextProvider, _options, _logger);

        var result = await sut.DetermineTargetRegionAsync<RestrictedRequest>(null!);

        result.Match(Right: _ => string.Empty, Left: e => e.GetCode().IfNone(string.Empty))
            .ShouldBe(DataResidencyErrors.RegionNotAllowedCode);
    }

    [Fact]
    public async Task DetermineTargetRegionAsync_NullRequestOfAnAllowedType_ShouldRouteToTheCurrentRegion()
    {
        _contextProvider.GetCurrentRegionAsync(Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, Region>>(RegionRegistry.DE));
        _policyService.IsAllowedAsync(typeof(UncategorizedRequest).FullName!, RegionRegistry.DE, Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, bool>>(true));
        var sut = new DefaultRegionRouter(_policyService, _contextProvider, _options, _logger);

        var result = await sut.DetermineTargetRegionAsync<UncategorizedRequest>(null!);

        result.Match(Right: r => r, Left: _ => null!).ShouldBe(RegionRegistry.DE);
    }

    [Fact]
    public async Task DetermineTargetRegionAsync_NullRequestNotAllowedInCurrentRegion_ShouldRouteToTheFirstAllowedRegion()
    {
        _contextProvider.GetCurrentRegionAsync(Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, Region>>(RegionRegistry.US));
        _policyService.IsAllowedAsync(typeof(UncategorizedRequest).FullName!, RegionRegistry.US, Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, bool>>(false));
        _policyService.GetAllowedRegionsAsync(typeof(UncategorizedRequest).FullName!, Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, IReadOnlyList<Region>>>(
                LanguageExt.Prelude.Right<EncinaError, IReadOnlyList<Region>>([RegionRegistry.DE])));
        var sut = new DefaultRegionRouter(_policyService, _contextProvider, _options, _logger);

        var result = await sut.DetermineTargetRegionAsync<UncategorizedRequest>(null!);

        result.Match(Right: r => r, Left: _ => null!).ShouldBe(RegionRegistry.DE);
    }

    [Fact]
    public async Task DetermineTargetRegionAsync_NullRequestOfAMarkedTypeOutsideTheHomeRegion_ShouldDenyWithoutAskingThePolicy()
    {
        // The home region is US (see _options); the current region is DE.
        _contextProvider.GetCurrentRegionAsync(Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, Region>>(RegionRegistry.DE));
        var sut = new DefaultRegionRouter(_policyService, _contextProvider, _options, _logger);

        var result = await sut.DetermineTargetRegionAsync<RestrictedRequest>(null!);

        result.Match(Right: _ => string.Empty, Left: e => e.GetCode().IfNone(string.Empty))
            .ShouldBe(DataResidencyErrors.RegionNotAllowedCode);
        await _policyService.DidNotReceiveWithAnyArgs().IsAllowedAsync(default!, default!, default);
    }

    [Fact]
    public async Task DetermineTargetRegionAsync_NullRequestOfAMarkedTypeWithNoHomeRegion_ShouldDeny()
    {
        _contextProvider.GetCurrentRegionAsync(Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, Region>>(RegionRegistry.US));
        var sut = new DefaultRegionRouter(
            _policyService, _contextProvider, Options.Create(new DataResidencyOptions()), _logger);

        var result = await sut.DetermineTargetRegionAsync<RestrictedRequest>(null!);

        result.Match(Right: _ => string.Empty, Left: e => e.GetCode().IfNone(string.Empty))
            .ShouldBe(DataResidencyErrors.RegionNotAllowedCode);
    }

    [Fact]
    public async Task DetermineTargetRegionAsync_NullRequestOfAMarkedTypeInTheHomeRegionNotAllowedByPolicy_ShouldDeny()
    {
        _contextProvider.GetCurrentRegionAsync(Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, Region>>(RegionRegistry.US));
        _policyService.IsAllowedAsync("health-data", RegionRegistry.US, Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, bool>>(false));
        var sut = new DefaultRegionRouter(_policyService, _contextProvider, _options, _logger);

        var result = await sut.DetermineTargetRegionAsync<RestrictedRequest>(null!);

        result.Match(Right: _ => string.Empty, Left: e => e.GetCode().IfNone(string.Empty))
            .ShouldBe(DataResidencyErrors.RegionNotAllowedCode);
        await _policyService.DidNotReceiveWithAnyArgs().GetAllowedRegionsAsync(default!, default);
    }

    [Fact]
    public async Task DetermineTargetRegionAsync_PolicyLookupFails_ShouldFailClosed()
    {
        _contextProvider.GetCurrentRegionAsync(Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, Region>>(RegionRegistry.DE));
        _policyService.IsAllowedAsync(Arg.Any<string>(), Arg.Any<Region>(), Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, bool>>(DataResidencyErrors.PolicyNotFound("x")));
        var sut = new DefaultRegionRouter(_policyService, _contextProvider, _options, _logger);

        var result = await sut.DetermineTargetRegionAsync<UncategorizedRequest>(null!);

        result.IsLeft.ShouldBeTrue();
    }

    [Fact]
    public async Task DetermineTargetRegionAsync_RegionNotResolved_ShouldReturnTheError()
    {
        _contextProvider.GetCurrentRegionAsync(Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, Region>>(DataResidencyErrors.RegionNotResolved("none")));
        var sut = new DefaultRegionRouter(_policyService, _contextProvider, _options, _logger);

        var result = await sut.DetermineTargetRegionAsync<UncategorizedRequest>(null!);

        result.Match(Right: _ => string.Empty, Left: e => e.GetCode().IfNone(string.Empty))
            .ShouldBe(DataResidencyErrors.RegionNotResolvedCode);
    }

    [DataResidency("DE")]
    private sealed class UncategorizedRequest;

    [DataResidency("DE")]
    [NoCrossBorderTransfer(DataCategory = "health-data")]
    private sealed class RestrictedRequest;
}
