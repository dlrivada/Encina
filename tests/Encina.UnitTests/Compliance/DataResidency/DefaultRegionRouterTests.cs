using Encina.Compliance.DataResidency;
using Encina.Compliance.DataResidency.Abstractions;
using Encina.Compliance.DataResidency.Attributes;
using Encina.Compliance.DataResidency.Model;
using LanguageExt;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;
using static LanguageExt.Prelude;

#pragma warning disable CA2012 // Use ValueTasks correctly

namespace Encina.UnitTests.Compliance.DataResidency;

public class DefaultRegionRouterTests
{
    private readonly IResidencyPolicyService _policyService = Substitute.For<IResidencyPolicyService>();
    private readonly IRegionContextProvider _contextProvider = Substitute.For<IRegionContextProvider>();
    private readonly ILogger<DefaultRegionRouter> _logger = Substitute.For<ILogger<DefaultRegionRouter>>();
    private readonly DefaultRegionRouter _sut;

    public DefaultRegionRouterTests()
    {
        _sut = new DefaultRegionRouter(_policyService, _contextProvider, _logger);
    }

    [Fact]
    public async Task DetermineTargetRegionAsync_WhenCurrentRegionIsAllowed_ShouldReturnCurrentRegion()
    {
        // Arrange
        _contextProvider.GetCurrentRegionAsync(Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, Region>>(
                Right<EncinaError, Region>(RegionRegistry.DE)));

        _policyService.IsAllowedAsync("personal-data", RegionRegistry.DE, Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, bool>>(
                Right<EncinaError, bool>(true)));

        var request = new TestDataResidencyRequest();

        // Act
        var result = await _sut.DetermineTargetRegionAsync(request);

        // Assert
        result.IsRight.ShouldBeTrue();
        result.Match(
            Right: region => region.ShouldBe(RegionRegistry.DE),
            Left: _ => { });
    }

    [Fact]
    public async Task DetermineTargetRegionAsync_WhenRegionResolutionFails_ShouldReturnError()
    {
        // Arrange
        var error = DataResidencyErrors.RegionNotResolved("No default configured");
        _contextProvider.GetCurrentRegionAsync(Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, Region>>(
                Left<EncinaError, Region>(error)));

        var request = new TestDataResidencyRequest();

        // Act
        var result = await _sut.DetermineTargetRegionAsync(request);

        // Assert
        result.IsLeft.ShouldBeTrue();
    }

    [Fact]
    public async Task DetermineTargetRegionAsync_WhenPolicyCheckFails_ShouldFailClosedWithTheSameError()
    {
        // Arrange
        var error = DataResidencyErrors.StoreError("read", "store unavailable");
        _contextProvider.GetCurrentRegionAsync(Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, Region>>(
                Right<EncinaError, Region>(RegionRegistry.DE)));

        _policyService.IsAllowedAsync("personal-data", RegionRegistry.DE, Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, bool>>(
                Left<EncinaError, bool>(error)));

        // Act
        var result = await _sut.DetermineTargetRegionAsync(new TestDataResidencyRequest());

        // Assert
        result.IsLeft.ShouldBeTrue();
        result.Match(
            Right: _ => { },
            Left: e => e.GetCode().IfNone(string.Empty).ShouldBe(error.GetCode().IfNone("x")));
    }

    [Fact]
    public async Task DetermineTargetRegionAsync_WhenDataCategoryIsNotSet_ShouldCheckThePolicyUnderTheRequestTypeName()
    {
        // Arrange
        SetCurrentRegion(RegionRegistry.US);
        var error = DataResidencyErrors.PolicyNotFound(nameof(UncategorizedRequest));
        SetAllowed(nameof(UncategorizedRequest), RegionRegistry.US, Left<EncinaError, bool>(error));

        // Act
        var result = await _sut.DetermineTargetRegionAsync(new UncategorizedRequest());

        // Assert
        ErrorCodeOf(result).ShouldBe(DataResidencyErrors.PolicyNotFoundCode);
    }

    [Fact]
    public async Task DetermineTargetRegionAsync_WhenOnlyNoCrossBorderTransferSetsTheCategory_ShouldUseThatCategory()
    {
        // Arrange
        SetCurrentRegion(RegionRegistry.US);
        var error = DataResidencyErrors.PolicyNotFound("health-data");
        SetAllowed("health-data", RegionRegistry.US, Left<EncinaError, bool>(error));

        // Act
        var result = await _sut.DetermineTargetRegionAsync(new NoCrossBorderCategoryRequest());

        // Assert
        ErrorCodeOf(result).ShouldBe(DataResidencyErrors.PolicyNotFoundCode);
    }

    [Fact]
    public async Task DetermineTargetRegionAsync_WhenRequestHasNoResidencyAttribute_ShouldReturnCurrentRegionWithoutAPolicyCheck()
    {
        // Arrange
        SetCurrentRegion(RegionRegistry.US);

        // Act
        var result = await _sut.DetermineTargetRegionAsync(new UnattributedRequest());

        // Assert
        result.Match(Right: r => r, Left: _ => null!).ShouldBe(RegionRegistry.US);
        await _policyService.DidNotReceiveWithAnyArgs().IsAllowedAsync(default!, default!, default);
    }

    [Fact]
    public async Task DetermineTargetRegionAsync_WhenCurrentRegionIsNotAllowed_ShouldReturnTheFirstAllowedRegion()
    {
        // Arrange
        SetCurrentRegion(RegionRegistry.US);
        SetAllowed("personal-data", RegionRegistry.US, Right<EncinaError, bool>(false));
        SetAllowedRegions(Right<EncinaError, IReadOnlyList<Region>>(new[] { RegionRegistry.FR, RegionRegistry.DE }));

        // Act
        var result = await _sut.DetermineTargetRegionAsync(new TestDataResidencyRequest());

        // Assert
        result.Match(Right: r => r, Left: _ => null!).ShouldBe(RegionRegistry.FR);
    }

    [Fact]
    public async Task DetermineTargetRegionAsync_WhenNotAllowedAndNoRegionResolves_ShouldReturnRegionNotAllowed()
    {
        // Arrange
        SetCurrentRegion(RegionRegistry.US);
        SetAllowed("personal-data", RegionRegistry.US, Right<EncinaError, bool>(false));
        SetAllowedRegions(Right<EncinaError, IReadOnlyList<Region>>(System.Array.Empty<Region>()));

        // Act
        var result = await _sut.DetermineTargetRegionAsync(new TestDataResidencyRequest());

        // Assert
        ErrorCodeOf(result).ShouldBe(DataResidencyErrors.RegionNotAllowedCode);
    }

    [Fact]
    public async Task DetermineTargetRegionAsync_WhenAllowedRegionsLookupFails_ShouldReturnThatError()
    {
        // Arrange
        SetCurrentRegion(RegionRegistry.US);
        SetAllowed("personal-data", RegionRegistry.US, Right<EncinaError, bool>(false));
        SetAllowedRegions(Left<EncinaError, IReadOnlyList<Region>>(
            DataResidencyErrors.StoreError("read", "store unavailable")));

        // Act
        var result = await _sut.DetermineTargetRegionAsync(new TestDataResidencyRequest());

        // Assert
        ErrorCodeOf(result).ShouldBe(DataResidencyErrors.StoreErrorCode);
    }

    private void SetCurrentRegion(Region region) =>
        _contextProvider.GetCurrentRegionAsync(Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, Region>>(Right<EncinaError, Region>(region)));

    private void SetAllowed(string category, Region region, Either<EncinaError, bool> answer) =>
        _policyService.IsAllowedAsync(category, region, Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, bool>>(answer));

    private void SetAllowedRegions(Either<EncinaError, IReadOnlyList<Region>> answer) =>
        _policyService.GetAllowedRegionsAsync("personal-data", Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, IReadOnlyList<Region>>>(answer));

    private static string ErrorCodeOf(Either<EncinaError, Region> result) =>
        result.Match(Right: r => "right:" + r.Code, Left: e => e.GetCode().IfNone(string.Empty));

    // Helper test types
    [DataResidency("DE", "FR", DataCategory = "personal-data")]
    private sealed class TestDataResidencyRequest;

    [DataResidency("DE", "FR")]
    private sealed class UncategorizedRequest;

    [DataResidency("DE", "FR")]
    [NoCrossBorderTransfer(DataCategory = "health-data")]
    private sealed class NoCrossBorderCategoryRequest;

    private sealed class UnattributedRequest;
}
