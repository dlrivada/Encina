using Encina.Compliance.DataResidency;
using Encina.Compliance.DataResidency.Abstractions;
using Encina.Compliance.DataResidency.Attributes;
using Encina.Compliance.DataResidency.Model;
using LanguageExt;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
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
        // The home region is US: the marked requests below run in US, so they reach the policy checks
        _sut = CreateRouter(RegionRegistry.US);
    }

    private DefaultRegionRouter CreateRouter(Region? homeRegion) =>
        new(_policyService, _contextProvider,
            Options.Create(new DataResidencyOptions { DefaultRegion = homeRegion }), _logger);

    [Fact]
    public async Task DetermineTargetRegionAsync_WhenMarkedRequestRunsOutsideTheHomeRegion_ShouldDenyEvenIfThePolicyAllowsIt()
    {
        // Arrange: a stored policy that allows DE cannot relax [NoCrossBorderTransfer]
        SetCurrentRegion(RegionRegistry.DE);
        SetAllowed("health-data", RegionRegistry.DE, Right<EncinaError, bool>(true));

        // Act
        var result = await _sut.DetermineTargetRegionAsync(new NoCrossBorderCategoryRequest());

        // Assert
        ErrorCodeOf(result).ShouldBe(DataResidencyErrors.RegionNotAllowedCode);
    }

    [Fact]
    public async Task DetermineTargetRegionAsync_WhenMarkedRequestHasNoDataResidencyAttribute_ShouldStillDenyOutsideTheHomeRegion()
    {
        // Arrange
        SetCurrentRegion(RegionRegistry.DE);

        // Act
        var result = await _sut.DetermineTargetRegionAsync(new MarkedOnlyRequest());

        // Assert
        ErrorCodeOf(result).ShouldBe(DataResidencyErrors.RegionNotAllowedCode);
        await _policyService.DidNotReceiveWithAnyArgs().IsAllowedAsync(default!, default!, default);
    }

    [Fact]
    public async Task DetermineTargetRegionAsync_WhenMarkedRequestRunsInTheHomeRegionWithoutDataResidency_ShouldRouteThere()
    {
        // Arrange
        SetCurrentRegion(RegionRegistry.US);

        // Act
        var result = await _sut.DetermineTargetRegionAsync(new MarkedOnlyRequest());

        // Assert
        result.Match(Right: r => r, Left: _ => null!).ShouldBe(RegionRegistry.US);
    }

    [Fact]
    public async Task DetermineTargetRegionAsync_WhenNoHomeRegionIsConfigured_ShouldDenyAMarkedRequest()
    {
        // Arrange
        var sut = CreateRouter(homeRegion: null);
        SetCurrentRegion(RegionRegistry.US);

        // Act
        var result = await sut.DetermineTargetRegionAsync(new MarkedOnlyRequest());

        // Assert
        ErrorCodeOf(result).ShouldBe(DataResidencyErrors.RegionNotAllowedCode);
    }

    [Fact]
    public async Task DetermineTargetRegionAsync_WhenTheHomeRegionCodeIsBlank_ShouldDenyAMarkedRequest()
    {
        // Arrange: a blank home code is "no home region", even when the current region has the same blank code
        var blank = RegionRegistry.US with { Code = " " };
        var sut = CreateRouter(homeRegion: blank);
        SetCurrentRegion(blank);

        // Act
        var result = await sut.DetermineTargetRegionAsync(new MarkedOnlyRequest());

        // Assert
        ErrorCodeOf(result).ShouldBe(DataResidencyErrors.RegionNotAllowedCode);
    }

    [Fact]
    public async Task DetermineTargetRegionAsync_WhenNoHomeRegionIsConfigured_ShouldNotAffectAnUnmarkedRequest()
    {
        // Arrange
        var sut = CreateRouter(homeRegion: null);
        SetCurrentRegion(RegionRegistry.DE);

        // Act
        var result = await sut.DetermineTargetRegionAsync(new UnattributedRequest());

        // Assert
        result.Match(Right: r => r, Left: _ => null!).ShouldBe(RegionRegistry.DE);
    }

    [Fact]
    public async Task DefaultRegionContextProvider_WithoutDefaultRegion_ShouldReturnRegionNotResolved()
    {
        // Arrange: the default provider cannot resolve a region without DefaultRegion
        var provider = new DefaultRegionContextProvider(
            Options.Create(new DataResidencyOptions()),
            Substitute.For<ILogger<DefaultRegionContextProvider>>());

        // Act
        var result = await provider.GetCurrentRegionAsync();

        // Assert
        result.Match(Right: _ => string.Empty, Left: e => e.GetCode().IfNone(string.Empty))
            .ShouldBe(DataResidencyErrors.RegionNotResolvedCode);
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
    public async Task DetermineTargetRegionAsync_WhenDataCategoryIsNotSet_ShouldCheckThePolicyUnderTheRequestTypeFullName()
    {
        // Arrange
        SetCurrentRegion(RegionRegistry.US);
        var category = typeof(UncategorizedRequest).FullName!;
        var error = DataResidencyErrors.PolicyNotFound(category);
        SetAllowed(category, RegionRegistry.US, Left<EncinaError, bool>(error));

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

    [Fact]
    public async Task DetermineTargetRegionAsync_WhenNotAllowedAndRequestForbidsCrossBorderTransfer_ShouldReturnRegionNotAllowed()
    {
        // Arrange: no DataCategory on [DataResidency], the category comes from [NoCrossBorderTransfer]
        SetCurrentRegion(RegionRegistry.US);
        SetAllowed("health-data", RegionRegistry.US, Right<EncinaError, bool>(false));
        _policyService.GetAllowedRegionsAsync("health-data", Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, IReadOnlyList<Region>>>(
                Right<EncinaError, IReadOnlyList<Region>>(new[] { RegionRegistry.FR })));

        // Act
        var result = await _sut.DetermineTargetRegionAsync(new NoCrossBorderCategoryRequest());

        // Assert
        ErrorCodeOf(result).ShouldBe(DataResidencyErrors.RegionNotAllowedCode);
        await _policyService.DidNotReceiveWithAnyArgs().GetAllowedRegionsAsync(default!, default);
    }

    [Fact]
    public async Task DetermineTargetRegionAsync_WhenBothAttributesSetACategory_ShouldUseTheDataResidencyOneAndNotCrossBorders()
    {
        // Arrange
        SetCurrentRegion(RegionRegistry.US);
        SetAllowed("personal-data", RegionRegistry.US, Right<EncinaError, bool>(false));
        SetAllowedRegions(Right<EncinaError, IReadOnlyList<Region>>(new[] { RegionRegistry.DE }));

        // Act
        var result = await _sut.DetermineTargetRegionAsync(new BothCategoriesRequest());

        // Assert
        ErrorCodeOf(result).ShouldBe(DataResidencyErrors.RegionNotAllowedCode);
        await _policyService.Received(1).IsAllowedAsync("personal-data", RegionRegistry.US, Arg.Any<CancellationToken>());
        await _policyService.DidNotReceive().IsAllowedAsync("health-data", Arg.Any<Region>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DetermineTargetRegionAsync_WhenRequestIsHeldAsItsInterface_ShouldReadTheAttributesOfTheRuntimeType()
    {
        // Arrange
        SetCurrentRegion(RegionRegistry.US);
        SetAllowed("personal-data", RegionRegistry.US, Right<EncinaError, bool>(false));
        SetAllowedRegions(Right<EncinaError, IReadOnlyList<Region>>(new[] { RegionRegistry.FR }));
        IRequest<int> request = new InterfaceHeldRequest();

        // Act: TRequest is IRequest<int>, which has no attributes
        var result = await _sut.DetermineTargetRegionAsync(request);

        // Assert
        result.Match(Right: r => r, Left: _ => null!).ShouldBe(RegionRegistry.FR);
    }

    [Fact]
    public async Task DetermineTargetRegionAsync_WhenARestrictedRequestIsHeldAsItsInterface_ShouldReturnRegionNotAllowed()
    {
        // Arrange: neither attribute sets a category, so it is the runtime type full name
        SetCurrentRegion(RegionRegistry.US);
        SetAllowed(typeof(InterfaceHeldRestrictedRequest).FullName!, RegionRegistry.US, Right<EncinaError, bool>(false));
        IRequest<int> request = new InterfaceHeldRestrictedRequest();

        // Act
        var result = await _sut.DetermineTargetRegionAsync(request);

        // Assert
        ErrorCodeOf(result).ShouldBe(DataResidencyErrors.RegionNotAllowedCode);
        await _policyService.DidNotReceiveWithAnyArgs().GetAllowedRegionsAsync(default!, default);
    }

    [Fact]
    public async Task DetermineTargetRegionAsync_WhenTwoNestedTypesShareAShortName_ShouldCheckEachUnderItsOwnCategory()
    {
        // Arrange: the policy answer is the default for every category; what matters is the category asked for
        SetCurrentRegion(RegionRegistry.DE);
        _policyService.IsAllowedAsync(Arg.Any<string>(), Arg.Any<Region>(), Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, bool>>(Right<EncinaError, bool>(true)));

        // Act
        await _sut.DetermineTargetRegionAsync(new CreatePatient.Command());
        await _sut.DetermineTargetRegionAsync(new ExportStats.Command());

        // Assert
        await _policyService.Received(1).IsAllowedAsync(
            typeof(CreatePatient.Command).FullName!, RegionRegistry.DE, Arg.Any<CancellationToken>());
        await _policyService.Received(1).IsAllowedAsync(
            typeof(ExportStats.Command).FullName!, RegionRegistry.DE, Arg.Any<CancellationToken>());
        typeof(CreatePatient.Command).FullName.ShouldNotBe(typeof(ExportStats.Command).FullName);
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

    [NoCrossBorderTransfer]
    private sealed class MarkedOnlyRequest;

    [DataResidency("DE", DataCategory = "personal-data")]
    [NoCrossBorderTransfer(DataCategory = "health-data")]
    private sealed class BothCategoriesRequest;

    [DataResidency("DE", "FR", DataCategory = "personal-data")]
    private sealed record InterfaceHeldRequest : IRequest<int>;

    [DataResidency("DE")]
    [NoCrossBorderTransfer]
    private sealed record InterfaceHeldRestrictedRequest : IRequest<int>;

    private static class CreatePatient
    {
        [DataResidency("DE")]
        internal sealed class Command;
    }

    private static class ExportStats
    {
        [DataResidency("US")]
        internal sealed class Command;
    }
}
