using Encina.Compliance.DataResidency;
using Encina.Compliance.DataResidency.Abstractions;
using Encina.Compliance.DataResidency.ReadModels;

using LanguageExt;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

using static LanguageExt.Prelude;

namespace Encina.GuardTests.Compliance.DataResidency;

/// <summary>
/// Guard tests for <see cref="DataResidencyAutoRegistrationHostedService"/> verifying constructor null checks.
/// </summary>
public class DataResidencyAutoRegistrationHostedServiceGuardTests
{
    private readonly DataResidencyAutoRegistrationDescriptor _descriptor = new([]);
    private readonly IOptions<DataResidencyOptions> _options = Options.Create(new DataResidencyOptions());
    private readonly IServiceScopeFactory _scopeFactory = Substitute.For<IServiceScopeFactory>();

    [Fact]
    public void HasAmbientTenant_NullServices_ThrowsArgumentNullException()
    {
        Action act = () => DataResidencyAutoRegistrationHostedService.HasAmbientTenant(
            null!, NullLogger.Instance);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("scopeServices");
    }

    [Fact]
    public void HasAmbientTenant_NullLogger_ThrowsArgumentNullException()
    {
        Action act = () => DataResidencyAutoRegistrationHostedService.HasAmbientTenant(
            Substitute.For<IServiceProvider>(), null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    [Fact]
    public void HasAmbientTenant_NoAccessorRegistered_ReturnsFalse()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();

        DataResidencyAutoRegistrationHostedService
            .HasAmbientTenant(provider, NullLogger.Instance)
            .ShouldBeFalse();
    }

    [Fact]
    public void Constructor_NullDescriptor_ThrowsArgumentNullException()
    {
        var act = () => new DataResidencyAutoRegistrationHostedService(
            null!, _options, _scopeFactory,
            NullLogger<DataResidencyAutoRegistrationHostedService>.Instance);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("descriptor");
    }

    [Fact]
    public void Constructor_NullOptions_ThrowsArgumentNullException()
    {
        var act = () => new DataResidencyAutoRegistrationHostedService(
            _descriptor, null!, _scopeFactory,
            NullLogger<DataResidencyAutoRegistrationHostedService>.Instance);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("options");
    }

    [Fact]
    public void Constructor_NullScopeFactory_ThrowsArgumentNullException()
    {
        var act = () => new DataResidencyAutoRegistrationHostedService(
            _descriptor, _options, null!,
            NullLogger<DataResidencyAutoRegistrationHostedService>.Instance);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("scopeFactory");
    }

    [Fact]
    public async Task StartAsync_NullFluentDescriptorAndNothingToScan_CompletesWithoutTouchingTheScopeFactory()
    {
        // The optional fluent descriptor accepts null: with no assemblies and no fluent policy nothing is seeded.
        var sut = new DataResidencyAutoRegistrationHostedService(
            _descriptor, _options, _scopeFactory,
            NullLogger<DataResidencyAutoRegistrationHostedService>.Instance,
            fluentDescriptor: null);

        await sut.StartAsync(CancellationToken.None);
        await sut.StopAsync(CancellationToken.None);

        _scopeFactory.DidNotReceive().CreateScope();
    }

    [Fact]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        var act = () => new DataResidencyAutoRegistrationHostedService(
            _descriptor, _options, _scopeFactory,
            null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    [Theory]
    [InlineData("policyService")]
    [InlineData("dataCategory")]
    [InlineData("allowedRegionCodes")]
    [InlineData("allowedTransferBases")]
    [InlineData("logger")]
    public async Task SeedPolicyAsync_NullArgument_ThrowsArgumentNullException(string parameter)
    {
        var act = () => DataResidencyAutoRegistrationHostedService.SeedPolicyAsync(
            parameter == "policyService" ? null! : Substitute.For<IResidencyPolicyService>(),
            parameter == "dataCategory" ? null! : "data",
            parameter == "allowedRegionCodes" ? null! : [],
            false,
            parameter == "allowedTransferBases" ? null! : [],
            parameter == "logger" ? null! : NullLogger.Instance,
            CancellationToken.None);

        (await Should.ThrowAsync<ArgumentNullException>(act)).ParamName.ShouldBe(parameter);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task SeedPolicyAsync_BlankDataCategory_ThrowsArgumentException(string dataCategory)
    {
        var act = () => DataResidencyAutoRegistrationHostedService.SeedPolicyAsync(
            Substitute.For<IResidencyPolicyService>(), dataCategory, [], false, [],
            NullLogger.Instance, CancellationToken.None);

        (await Should.ThrowAsync<ArgumentException>(act)).ParamName.ShouldBe("dataCategory");
    }

    [Theory]
    [InlineData(DataResidencyErrors.PolicyNotFoundCode, true)]
    [InlineData(DataResidencyErrors.TenantRequiredCode, false)]
    [InlineData("store.unavailable", false)]
    public async Task SeedPolicyAsync_CreatesOnlyWhenTheCategoryHasNoPolicy(string lookupCode, bool expected)
    {
        var policyService = Substitute.For<IResidencyPolicyService>();
        policyService.GetPolicyByCategoryAsync("data", Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, ResidencyPolicyReadModel>(EncinaErrors.Create(lookupCode, "no")));
        policyService.CreatePolicyAsync(default!, default!, default, default!)
            .ReturnsForAnyArgs(Right<EncinaError, Guid>(Guid.NewGuid()));

        var created = await DataResidencyAutoRegistrationHostedService.SeedPolicyAsync(
            policyService, "data", [], false, [], NullLogger.Instance, CancellationToken.None);

        created.ShouldBe(expected);
    }
}
