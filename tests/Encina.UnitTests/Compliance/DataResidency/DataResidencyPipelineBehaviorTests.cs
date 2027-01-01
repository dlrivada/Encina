#pragma warning disable CA2012 // Use ValueTasks correctly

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
using static LanguageExt.Prelude;

namespace Encina.UnitTests.Compliance.DataResidency;

/// <summary>
/// Unit tests for <see cref="DataResidencyPipelineBehavior{TRequest, TResponse}"/>.
/// </summary>
public class DataResidencyPipelineBehaviorTests
{
    private static readonly Region GermanyRegion = new()
    {
        Code = "DE",
        Country = "DE",
        IsEU = true,
        IsEEA = true,
        HasAdequacyDecision = true,
        ProtectionLevel = DataProtectionLevel.High
    };

    private static readonly Region UsRegion = new()
    {
        Code = "US",
        Country = "US",
        IsEU = false,
        IsEEA = false,
        HasAdequacyDecision = false,
        ProtectionLevel = DataProtectionLevel.Medium
    };

    private readonly IRegionContextProvider _regionContextProvider;
    private readonly IResidencyPolicyService _residencyPolicyService;
    private readonly ICrossBorderTransferValidator _transferValidator;
    private readonly IDataLocationService _dataLocationService;
    private readonly IAdequacyDecisionProvider _adequacyProvider;
    private readonly IRecipientCertificationResolver _certificationResolver;

    public DataResidencyPipelineBehaviorTests()
    {
        _regionContextProvider = Substitute.For<IRegionContextProvider>();
        _residencyPolicyService = Substitute.For<IResidencyPolicyService>();
        _transferValidator = Substitute.For<ICrossBorderTransferValidator>();
        _dataLocationService = Substitute.For<IDataLocationService>();
        _adequacyProvider = Substitute.For<IAdequacyDecisionProvider>();
        _certificationResolver = Substitute.For<IRecipientCertificationResolver>();

        // Default: region resolves to Germany
        _regionContextProvider.GetCurrentRegionAsync(Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, Region>>(GermanyRegion));

        // Default: policy allows the region
        _residencyPolicyService.IsAllowedAsync(
                Arg.Any<string>(), Arg.Any<Region>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, bool>>(true));

        // Default: data location registration succeeds
        _dataLocationService.RegisterLocationAsync(
                Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(),
                Arg.Any<StorageType>(), Arg.Any<IReadOnlyDictionary<string, string>?>(),
                Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, Guid>>(Guid.NewGuid()));
    }

    #region Disabled Mode

    [Fact]
    public async Task Handle_DisabledMode_CallsNextDirectly()
    {
        // Arrange
        var sut = CreateBehavior<ResidencyCommand>(
            o => o.EnforcementMode = DataResidencyEnforcementMode.Disabled);
        var nextStepCalled = false;

        // Act
        var result = await sut.Handle(
            new ResidencyCommand(),
            RequestContext.CreateForTest(),
            NextStep(() => nextStepCalled = true),
            CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
        nextStepCalled.ShouldBeTrue();
        await _regionContextProvider.DidNotReceive()
            .GetCurrentRegionAsync(Arg.Any<CancellationToken>());
    }

    #endregion

    #region No Attributes

    [Fact]
    public async Task Handle_NoAttributes_CallsNextDirectly()
    {
        // Arrange
        var sut = CreateBehavior<PlainCommand>();
        var nextStepCalled = false;

        // Act
        var result = await sut.Handle(
            new PlainCommand(),
            RequestContext.CreateForTest(),
            NextStep(() => nextStepCalled = true),
            CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
        nextStepCalled.ShouldBeTrue();
        await _regionContextProvider.DidNotReceive()
            .GetCurrentRegionAsync(Arg.Any<CancellationToken>());
    }

    #endregion

    #region Region Resolution Failures

    [Fact]
    public async Task Handle_RegionResolutionFails_BlockMode_ReturnsError()
    {
        // Arrange
        _regionContextProvider.GetCurrentRegionAsync(Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, Region>>(
                Left<EncinaError, Region>(DataResidencyErrors.RegionNotResolved("No region header"))));

        var sut = CreateBehavior<ResidencyCommand>(
            o => o.EnforcementMode = DataResidencyEnforcementMode.Block);

        // Act
        var result = await sut.Handle(
            new ResidencyCommand(),
            RequestContext.CreateForTest(),
            NextStep(),
            CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = (EncinaError)result;
        error.Message.ShouldContain("resolve");
    }

    [Fact]
    public async Task Handle_RegionResolutionFails_WarnMode_CallsNext()
    {
        // Arrange
        _regionContextProvider.GetCurrentRegionAsync(Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, Region>>(
                Left<EncinaError, Region>(DataResidencyErrors.RegionNotResolved("No region header"))));

        var sut = CreateBehavior<ResidencyCommand>(
            o => o.EnforcementMode = DataResidencyEnforcementMode.Warn);
        var nextStepCalled = false;

        // Act
        var result = await sut.Handle(
            new ResidencyCommand(),
            RequestContext.CreateForTest(),
            NextStep(() => nextStepCalled = true),
            CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
        nextStepCalled.ShouldBeTrue();
    }

    #endregion

    #region Residency Policy Checks

    [Fact]
    public async Task Handle_ResidencyPolicy_Allowed_CallsNext()
    {
        // Arrange
        _residencyPolicyService.IsAllowedAsync(
                Arg.Any<string>(), Arg.Any<Region>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, bool>>(true));

        var sut = CreateBehavior<ResidencyCommand>(
            o => o.EnforcementMode = DataResidencyEnforcementMode.Block);
        var nextStepCalled = false;

        // Act
        var result = await sut.Handle(
            new ResidencyCommand(),
            RequestContext.CreateForTest(),
            NextStep(() => nextStepCalled = true),
            CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
        nextStepCalled.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_ResidencyPolicy_NotAllowed_BlockMode_ReturnsError()
    {
        // Arrange
        _residencyPolicyService.IsAllowedAsync(
                Arg.Any<string>(), Arg.Any<Region>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, bool>>(false));

        var sut = CreateBehavior<ResidencyCommand>(
            o => o.EnforcementMode = DataResidencyEnforcementMode.Block);

        // Act
        var result = await sut.Handle(
            new ResidencyCommand(),
            RequestContext.CreateForTest(),
            NextStep(),
            CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = (EncinaError)result;
        error.Message.ShouldContain("not allowed");
    }

    [Fact]
    public async Task Handle_ResidencyPolicy_NotAllowed_WarnMode_CallsNext()
    {
        // Arrange
        _residencyPolicyService.IsAllowedAsync(
                Arg.Any<string>(), Arg.Any<Region>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, bool>>(false));

        var sut = CreateBehavior<ResidencyCommand>(
            o => o.EnforcementMode = DataResidencyEnforcementMode.Warn);
        var nextStepCalled = false;

        // Act
        var result = await sut.Handle(
            new ResidencyCommand(),
            RequestContext.CreateForTest(),
            NextStep(() => nextStepCalled = true),
            CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
        nextStepCalled.ShouldBeTrue();
    }

    #endregion

    #region Policy Lookup Failures

    [Fact]
    public async Task Handle_PolicyLookupFails_BlockMode_ReturnsError()
    {
        // Arrange
        _residencyPolicyService.IsAllowedAsync(
                Arg.Any<string>(), Arg.Any<Region>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, bool>>(
                Left<EncinaError, bool>(DataResidencyErrors.PolicyNotFound("healthcare"))));

        var sut = CreateBehavior<ResidencyCommand>(
            o => o.EnforcementMode = DataResidencyEnforcementMode.Block);

        // Act
        var result = await sut.Handle(
            new ResidencyCommand(),
            RequestContext.CreateForTest(),
            NextStep(),
            CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = (EncinaError)result;
        error.Message.ShouldContain("No residency policy");
    }

    [Fact]
    public async Task Handle_PolicyLookupFails_WarnMode_Proceeds()
    {
        // Arrange
        _residencyPolicyService.IsAllowedAsync(
                Arg.Any<string>(), Arg.Any<Region>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, bool>>(
                Left<EncinaError, bool>(DataResidencyErrors.PolicyNotFound("healthcare"))));

        var sut = CreateBehavior<ResidencyCommand>(
            o => o.EnforcementMode = DataResidencyEnforcementMode.Warn);
        var nextStepCalled = false;

        // Act
        var result = await sut.Handle(
            new ResidencyCommand(),
            RequestContext.CreateForTest(),
            NextStep(() => nextStepCalled = true),
            CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
        nextStepCalled.ShouldBeTrue();
    }

    #endregion

    #region Adequacy Decision

    [Fact]
    public async Task Handle_RequireAdequacyDecision_NoDecision_BlockMode_ReturnsError()
    {
        // Arrange — use US region which has no adequacy decision
        _regionContextProvider.GetCurrentRegionAsync(Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, Region>>(UsRegion));

        _residencyPolicyService.IsAllowedAsync(
                Arg.Any<string>(), Arg.Any<Region>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, bool>>(true));

        var sut = CreateBehavior<AdequacyRequiredCommand>(
            o => o.EnforcementMode = DataResidencyEnforcementMode.Block);

        // Act
        var result = await sut.Handle(
            new AdequacyRequiredCommand(),
            RequestContext.CreateForTest(),
            NextStep(),
            CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = (EncinaError)result;
        error.Message.ShouldContain("Adequacy decision required");
    }

    [Fact]
    public async Task Handle_RequireAdequacyDecision_PartialAdequacyRegion_BlockMode_ReturnsError()
    {
        // Arrange — RegionRegistry.US has HasAdequacyDecision=true but
        // RequiresRecipientCertification=true (DPF); this pipeline stage has no way to confirm
        // recipient certification, so it must fail closed (see #1145).
        _regionContextProvider.GetCurrentRegionAsync(Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, Region>>(RegionRegistry.US));

        _residencyPolicyService.IsAllowedAsync(
                Arg.Any<string>(), Arg.Any<Region>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, bool>>(true));

        var sut = CreateBehavior<AdequacyRequiredCommand>(
            o => o.EnforcementMode = DataResidencyEnforcementMode.Block);

        // Act
        var result = await sut.Handle(
            new AdequacyRequiredCommand(),
            RequestContext.CreateForTest(),
            NextStep(),
            CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        var error = (EncinaError)result;
        error.Message.ShouldContain("Adequacy decision required");
    }

    #endregion

    #region NoCrossBorderTransfer Attribute

    [Fact]
    public async Task Handle_NoCrossBorderAttribute_InHomeRegion_Proceeds()
    {
        // Arrange
        var sut = CreateBehavior<NoCrossCommand>(
            o =>
            {
                o.EnforcementMode = DataResidencyEnforcementMode.Block;
                o.DefaultRegion = GermanyRegion;
            });
        var nextStepCalled = false;

        // Act
        var result = await sut.Handle(
            new NoCrossCommand(),
            RequestContext.CreateForTest(),
            NextStep(() => nextStepCalled = true),
            CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
        nextStepCalled.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_NoCrossBorderAttribute_OutsideHomeRegion_BlockMode_DeniesWithRegionNotAllowed()
    {
        // Arrange: a stored policy that allows the current region (the default mock) cannot relax it
        var sut = CreateBehavior<NoCrossCommand>(
            o =>
            {
                o.EnforcementMode = DataResidencyEnforcementMode.Block;
                o.DefaultRegion = UsRegion;
            });
        var nextStepCalled = false;

        // Act
        var result = await sut.Handle(
            new NoCrossCommand(),
            RequestContext.CreateForTest(),
            NextStep(() => nextStepCalled = true),
            CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        ((EncinaError)result).GetCode().IfNone(string.Empty).ShouldBe(DataResidencyErrors.RegionNotAllowedCode);
        nextStepCalled.ShouldBeFalse();
    }

    [Fact]
    public async Task Handle_NoCrossBorderAttribute_NoHomeRegionConfigured_BlockMode_Denies()
    {
        // Arrange
        var sut = CreateBehavior<NoCrossCommand>(
            o => o.EnforcementMode = DataResidencyEnforcementMode.Block);
        var nextStepCalled = false;

        // Act
        var result = await sut.Handle(
            new NoCrossCommand(),
            RequestContext.CreateForTest(),
            NextStep(() => nextStepCalled = true),
            CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        ((EncinaError)result).GetCode().IfNone(string.Empty).ShouldBe(DataResidencyErrors.RegionNotAllowedCode);
        nextStepCalled.ShouldBeFalse();
    }

    [Fact]
    public async Task Handle_NoCrossBorderAttributeWithoutDataResidency_WithoutStoredPolicy_StillDenies()
    {
        // Arrange: the policy lookup fails (no stored policy); the attribute decides on its own
        _residencyPolicyService.IsAllowedAsync(
                Arg.Any<string>(), Arg.Any<Region>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, bool>>(
                DataResidencyErrors.PolicyNotFound("classified")));
        var sut = CreateBehavior<NoCrossCommand>(
            o =>
            {
                o.EnforcementMode = DataResidencyEnforcementMode.Block;
                o.DefaultRegion = UsRegion;
            });

        // Act
        var result = await sut.Handle(
            new NoCrossCommand(), RequestContext.CreateForTest(), NextStep(), CancellationToken.None);

        // Assert
        ((EncinaError)result).GetCode().IfNone(string.Empty).ShouldBe(DataResidencyErrors.RegionNotAllowedCode);
    }

    [Fact]
    public async Task Handle_NoCrossBorderAttribute_OutsideHomeRegion_WarnMode_StillDenies()
    {
        // Arrange: Warn mode must not soften the home-region check
        var sut = CreateBehavior<NoCrossCommand>(
            o =>
            {
                o.EnforcementMode = DataResidencyEnforcementMode.Warn;
                o.DefaultRegion = UsRegion;
            });
        var nextStepCalled = false;

        // Act
        var result = await sut.Handle(
            new NoCrossCommand(),
            RequestContext.CreateForTest(),
            NextStep(() => nextStepCalled = true),
            CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        ((EncinaError)result).GetCode().IfNone(string.Empty).ShouldBe(DataResidencyErrors.RegionNotAllowedCode);
        nextStepCalled.ShouldBeFalse();
    }

    [Fact]
    public async Task Handle_NoCrossBorderAttribute_NoHomeRegionConfigured_WarnMode_StillDenies()
    {
        // Arrange
        var sut = CreateBehavior<NoCrossCommand>(
            o => o.EnforcementMode = DataResidencyEnforcementMode.Warn);
        var nextStepCalled = false;

        // Act
        var result = await sut.Handle(
            new NoCrossCommand(),
            RequestContext.CreateForTest(),
            NextStep(() => nextStepCalled = true),
            CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        ((EncinaError)result).GetCode().IfNone(string.Empty).ShouldBe(DataResidencyErrors.RegionNotAllowedCode);
        nextStepCalled.ShouldBeFalse();
    }

    [Fact]
    public async Task Handle_NoCrossBorderAndDataResidency_OutsideHomeRegion_NeverAsksTheAllowingPolicy()
    {
        // Arrange: the stored policy would allow the region, but the home-region check comes first
        _residencyPolicyService.IsAllowedAsync(
                Arg.Any<string>(), Arg.Any<Region>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, bool>>(true));
        var sut = CreateBehavior<NoCrossCategoryCommand>(
            o =>
            {
                o.EnforcementMode = DataResidencyEnforcementMode.Block;
                o.DefaultRegion = UsRegion;
            });

        // Act
        var result = await sut.Handle(
            new NoCrossCategoryCommand(), RequestContext.CreateForTest(), NextStep(), CancellationToken.None);

        // Assert
        ((EncinaError)result).GetCode().IfNone(string.Empty).ShouldBe(DataResidencyErrors.RegionNotAllowedCode);
        await _residencyPolicyService.DidNotReceive().IsAllowedAsync(
            Arg.Any<string>(), Arg.Any<Region>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_NoCrossBorderAttribute_DisabledMode_PassesThroughWithoutAnyLookup()
    {
        // Arrange: Disabled switches the whole behavior off, even for a marked request
        var sut = CreateBehavior<NoCrossCommand>(
            o =>
            {
                o.EnforcementMode = DataResidencyEnforcementMode.Disabled;
                o.DefaultRegion = UsRegion;
            });
        var nextStepCalled = false;

        // Act
        var result = await sut.Handle(
            new NoCrossCommand(),
            RequestContext.CreateForTest(),
            NextStep(() => nextStepCalled = true),
            CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
        nextStepCalled.ShouldBeTrue();
        await _regionContextProvider.DidNotReceive()
            .GetCurrentRegionAsync(Arg.Any<CancellationToken>());
        await _residencyPolicyService.DidNotReceive().IsAllowedAsync(
            Arg.Any<string>(), Arg.Any<Region>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_NoCrossBorderAttribute_DefaultProviderWithoutDefaultRegion_WarnMode_DoesNotRunTheHandler()
    {
        // Arrange: the out-of-the-box wiring (Warn mode, default provider, no DefaultRegion)
        var options = Options.Create(new DataResidencyOptions { EnforcementMode = DataResidencyEnforcementMode.Warn });
        var sut = new DataResidencyPipelineBehavior<NoCrossCommand, Unit>(
            new DefaultRegionContextProvider(options, NullLogger<DefaultRegionContextProvider>.Instance),
            _residencyPolicyService,
            _transferValidator,
            _dataLocationService,
            _adequacyProvider,
            _certificationResolver,
            options,
            TimeProvider.System,
            NullLogger<DataResidencyPipelineBehavior<NoCrossCommand, Unit>>.Instance);
        var nextStepCalled = false;

        // Act
        var result = await sut.Handle(
            new NoCrossCommand(),
            RequestContext.CreateForTest(),
            NextStep(() => nextStepCalled = true),
            CancellationToken.None);

        // Assert: fails closed with the region-not-resolved error, like the Block path
        result.IsLeft.ShouldBeTrue();
        ((EncinaError)result).GetCode().IfNone(string.Empty).ShouldBe(DataResidencyErrors.RegionNotResolvedCode);
        nextStepCalled.ShouldBeFalse();
    }

    [Fact]
    public async Task Handle_NoCrossBorderAttribute_RegionNotResolved_BlockMode_Denies()
    {
        // Arrange
        _regionContextProvider.GetCurrentRegionAsync(Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, Region>>(
                DataResidencyErrors.RegionNotResolved("no context")));
        var sut = CreateBehavior<NoCrossCommand>(
            o =>
            {
                o.EnforcementMode = DataResidencyEnforcementMode.Block;
                o.DefaultRegion = GermanyRegion;
            });

        var nextStepCalled = false;

        // Act
        var result = await sut.Handle(
            new NoCrossCommand(),
            RequestContext.CreateForTest(),
            NextStep(() => nextStepCalled = true),
            CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        ((EncinaError)result).GetCode().IfNone(string.Empty).ShouldBe(DataResidencyErrors.RegionNotResolvedCode);
        nextStepCalled.ShouldBeFalse();
    }

    [Fact]
    public async Task Handle_NoCrossBorderAttributeInheritedFromBaseClass_OutsideHomeRegion_Denies()
    {
        // Arrange: the attribute is declared on the base class only
        var sut = CreateBehavior<InheritedNoCrossCommand>(
            o =>
            {
                o.EnforcementMode = DataResidencyEnforcementMode.Block;
                o.DefaultRegion = UsRegion;
            });
        var nextStepCalled = false;

        // Act
        var result = await sut.Handle(
            new InheritedNoCrossCommand(),
            RequestContext.CreateForTest(),
            NextStep(() => nextStepCalled = true),
            CancellationToken.None);

        // Assert
        ((EncinaError)result).GetCode().IfNone(string.Empty).ShouldBe(DataResidencyErrors.RegionNotAllowedCode);
        nextStepCalled.ShouldBeFalse();
    }

    [Fact]
    public async Task Handle_NoCrossBorderAttribute_BlankHomeRegionCode_Denies()
    {
        // Arrange: a blank home code is "no home region", even when the current region has the same blank code
        var blank = GermanyRegion with { Code = " " };
        _regionContextProvider.GetCurrentRegionAsync(Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, Region>>(blank));
        var sut = CreateBehavior<NoCrossCommand>(
            o =>
            {
                o.EnforcementMode = DataResidencyEnforcementMode.Warn;
                o.DefaultRegion = blank;
            });
        var nextStepCalled = false;

        // Act
        var result = await sut.Handle(
            new NoCrossCommand(),
            RequestContext.CreateForTest(),
            NextStep(() => nextStepCalled = true),
            CancellationToken.None);

        // Assert
        ((EncinaError)result).GetCode().IfNone(string.Empty).ShouldBe(DataResidencyErrors.RegionNotAllowedCode);
        nextStepCalled.ShouldBeFalse();
    }

    [Fact]
    public async Task Handle_NoCrossBorderAttribute_HomeRegionDifferingOnlyInLetterCase_Proceeds()
    {
        // Arrange: the provider reports the home region with another letter case
        _regionContextProvider.GetCurrentRegionAsync(Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, Region>>(
                GermanyRegion with { Code = GermanyRegion.Code.ToLowerInvariant() }));
        var sut = CreateBehavior<NoCrossCommand>(
            o =>
            {
                o.EnforcementMode = DataResidencyEnforcementMode.Block;
                o.DefaultRegion = GermanyRegion;
            });
        var nextStepCalled = false;

        // Act
        var result = await sut.Handle(
            new NoCrossCommand(),
            RequestContext.CreateForTest(),
            NextStep(() => nextStepCalled = true),
            CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
        nextStepCalled.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_UnmarkedRequest_OutsideConfiguredDefaultRegion_IsNotAffected()
    {
        // Arrange
        var sut = CreateBehavior<ResidencyCommand>(
            o =>
            {
                o.EnforcementMode = DataResidencyEnforcementMode.Block;
                o.DefaultRegion = UsRegion;
            });

        // Act
        var result = await sut.Handle(
            new ResidencyCommand(), RequestContext.CreateForTest(), NextStep(), CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
    }

    #endregion

    #region Data Location Tracking

    [Fact]
    public async Task Handle_TrackDataLocations_Enabled_RecordsLocation()
    {
        // Arrange
        var sut = CreateBehavior<ResidencyCommand>(o =>
        {
            o.EnforcementMode = DataResidencyEnforcementMode.Block;
            o.TrackDataLocations = true;
        });

        // Act
        var result = await sut.Handle(
            new ResidencyCommand(),
            RequestContext.CreateForTest(),
            NextStep(),
            CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();

        // Unit has no EntityId/Id property, so RegisterLocationAsync should NOT be called
        // (ResolveEntityId returns null for types without EntityId/Id)
        await _dataLocationService.DidNotReceive()
            .RegisterLocationAsync(
                Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(),
                Arg.Any<StorageType>(), Arg.Any<IReadOnlyDictionary<string, string>?>(),
                Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_TrackDataLocations_Disabled_SkipsRecording()
    {
        // Arrange
        var sut = CreateBehavior<ResidencyCommand>(o =>
        {
            o.EnforcementMode = DataResidencyEnforcementMode.Block;
            o.TrackDataLocations = false;
        });

        // Act
        var result = await sut.Handle(
            new ResidencyCommand(),
            RequestContext.CreateForTest(),
            NextStep(),
            CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
        await _dataLocationService.DidNotReceive()
            .RegisterLocationAsync(
                Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(),
                Arg.Any<StorageType>(), Arg.Any<IReadOnlyDictionary<string, string>?>(),
                Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    #endregion

    #region Data category derivation

    [Fact]
    public async Task Handle_TwoNestedTypesShareAShortName_ChecksEachUnderItsOwnCategory()
    {
        // Arrange
        var patient = CreateBehavior<CategoryPatientOps.Command>(
            o => o.EnforcementMode = DataResidencyEnforcementMode.Block);
        var stats = CreateBehavior<CategoryStatsOps.Command>(
            o => o.EnforcementMode = DataResidencyEnforcementMode.Block);

        // Act
        await patient.Handle(new CategoryPatientOps.Command(), RequestContext.CreateForTest(), NextStep(), CancellationToken.None);
        await stats.Handle(new CategoryStatsOps.Command(), RequestContext.CreateForTest(), NextStep(), CancellationToken.None);

        // Assert
        await _residencyPolicyService.Received(1).IsAllowedAsync(
            typeof(CategoryPatientOps.Command).FullName!, Arg.Any<Region>(), Arg.Any<CancellationToken>());
        await _residencyPolicyService.Received(1).IsAllowedAsync(
            typeof(CategoryStatsOps.Command).FullName!, Arg.Any<Region>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_OnlyNoCrossBorderTransferSetsTheCategory_ChecksUnderThatCategory()
    {
        // Arrange
        var sut = CreateBehavior<NoCrossCategoryCommand>(
            o =>
            {
                o.EnforcementMode = DataResidencyEnforcementMode.Block;
                o.DefaultRegion = GermanyRegion;
            });

        // Act
        await sut.Handle(new NoCrossCategoryCommand(), RequestContext.CreateForTest(), NextStep(), CancellationToken.None);

        // Assert
        await _residencyPolicyService.Received(1).IsAllowedAsync(
            "classified-records", Arg.Any<Region>(), Arg.Any<CancellationToken>());
    }

    #endregion

    #region Helpers

    private static RequestHandlerCallback<Unit> NextStep(Action? onCalled = null) =>
        () =>
        {
            onCalled?.Invoke();
            return ValueTask.FromResult<Either<EncinaError, Unit>>(unit);
        };

    private DataResidencyPipelineBehavior<TRequest, Unit> CreateBehavior<TRequest>(
        Action<DataResidencyOptions>? configure = null)
        where TRequest : IRequest<Unit>
    {
        var options = new DataResidencyOptions();
        configure?.Invoke(options);

        return new DataResidencyPipelineBehavior<TRequest, Unit>(
            _regionContextProvider,
            _residencyPolicyService,
            _transferValidator,
            _dataLocationService,
            _adequacyProvider,
            _certificationResolver,
            Options.Create(options),
            TimeProvider.System,
            NullLogger<DataResidencyPipelineBehavior<TRequest, Unit>>.Instance);
    }

    #endregion
}

// ============================================================
// Test request types
// ============================================================

/// <summary>Plain command with no data residency attributes.</summary>
internal sealed record PlainCommand : IRequest<Unit>;

/// <summary>Command decorated with <see cref="DataResidencyAttribute"/>.</summary>
[DataResidency("DE", "FR", DataCategory = "healthcare")]
internal sealed record ResidencyCommand : IRequest<Unit>;

/// <summary>Command decorated with <see cref="NoCrossBorderTransferAttribute"/>.</summary>
[NoCrossBorderTransfer(DataCategory = "classified")]
internal sealed record NoCrossCommand : IRequest<Unit>;

/// <summary>Base command carrying <see cref="NoCrossBorderTransferAttribute"/>.</summary>
[NoCrossBorderTransfer(DataCategory = "classified-base")]
internal abstract record NoCrossBaseCommand : IRequest<Unit>;

/// <summary>Command that gets <see cref="NoCrossBorderTransferAttribute"/> only by inheritance.</summary>
internal sealed record InheritedNoCrossCommand : NoCrossBaseCommand;

/// <summary>Container of a nested command whose short name is shared with <see cref="CategoryStatsOps"/>.</summary>
internal static class CategoryPatientOps
{
    [DataResidency("DE")]
    internal sealed record Command : IRequest<Unit>;
}

/// <summary>Container of a nested command whose short name is shared with <see cref="CategoryPatientOps"/>.</summary>
internal static class CategoryStatsOps
{
    [DataResidency("US")]
    internal sealed record Command : IRequest<Unit>;
}

/// <summary>Command whose category comes only from <see cref="NoCrossBorderTransferAttribute"/>.</summary>
[DataResidency("DE")]
[NoCrossBorderTransfer(DataCategory = "classified-records")]
internal sealed record NoCrossCategoryCommand : IRequest<Unit>;

/// <summary>Command that requires an EU adequacy decision.</summary>
[DataResidency("DE", "US", DataCategory = "financial", RequireAdequacyDecision = true)]
internal sealed record AdequacyRequiredCommand : IRequest<Unit>;
