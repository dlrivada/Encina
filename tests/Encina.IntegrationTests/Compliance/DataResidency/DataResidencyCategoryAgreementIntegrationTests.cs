using Encina.Compliance.DataResidency;
using Encina.Compliance.DataResidency.Abstractions;
using Encina.Compliance.DataResidency.Attributes;
using Encina.Compliance.DataResidency.Model;
using Encina.Compliance.DataResidency.ReadModels;

using LanguageExt;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

using Shouldly;

using static LanguageExt.Prelude;

#pragma warning disable CA2012 // Use ValueTasks correctly (NSubstitute setup)

namespace Encina.IntegrationTests.Compliance.DataResidency;

/// <summary>
/// Seeding, the pipeline behavior and the region router must read the policy of a request type under the
/// same data category: two request types that share a short name get their own policy each.
/// </summary>
[Trait("Category", "Integration")]
public sealed class DataResidencyCategoryAgreementIntegrationTests
{
    private readonly Dictionary<string, List<string>> _policies = new(StringComparer.Ordinal);
    private readonly IResidencyPolicyService _policyService = Substitute.For<IResidencyPolicyService>();
    private readonly IRegionContextProvider _regionProvider = Substitute.For<IRegionContextProvider>();

    public DataResidencyCategoryAgreementIntegrationTests()
    {
        _policyService.GetPolicyByCategoryAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call => ValueTask.FromResult(_policies.ContainsKey(call.Arg<string>())
                ? Right<EncinaError, ResidencyPolicyReadModel>(new ResidencyPolicyReadModel())
                : Left<EncinaError, ResidencyPolicyReadModel>(DataResidencyErrors.PolicyNotFound(call.Arg<string>()))));

        _policyService.CreatePolicyAsync(
                Arg.Any<string>(), Arg.Any<IReadOnlyList<string>>(),
                Arg.Any<bool>(), Arg.Any<IReadOnlyList<TransferLegalBasis>>(),
                Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                _policies[call.ArgAt<string>(0)] = [.. call.ArgAt<IReadOnlyList<string>>(1)];
                return ValueTask.FromResult(Right<EncinaError, Guid>(Guid.NewGuid()));
            });

        _policyService.IsAllowedAsync(Arg.Any<string>(), Arg.Any<Region>(), Arg.Any<CancellationToken>())
            .Returns(call => ValueTask.FromResult(_policies.TryGetValue(call.Arg<string>(), out var regions)
                ? Right<EncinaError, bool>(regions.Contains(call.Arg<Region>().Code))
                : Left<EncinaError, bool>(DataResidencyErrors.PolicyNotFound(call.Arg<string>()))));

        _policyService.GetAllowedRegionsAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(call => ValueTask.FromResult(Right<EncinaError, IReadOnlyList<Region>>(
                _policies[call.Arg<string>()].Select(code => RegionRegistry.GetByCode(code)!).ToList())));

        _regionProvider.GetCurrentRegionAsync(Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult(Right<EncinaError, Region>(RegionRegistry.DE)));
    }

    [Fact]
    public async Task SeededPolicies_AreFoundByTheBehaviorAndTheRouterUnderTheirOwnType()
    {
        // Arrange
        await SeedAsync();

        // Act
        var patientBehavior = await HandleAsync<AgreementPatient.Command>(new AgreementPatient.Command());
        var statsBehavior = await HandleAsync<AgreementStats.Command>(new AgreementStats.Command());
        var router = new DefaultRegionRouter(
            _policyService, _regionProvider, Options.Create(new DataResidencyOptions { DefaultRegion = RegionRegistry.DE }),
            NullLogger<DefaultRegionRouter>.Instance);
        var patientRoute = await router.DetermineTargetRegionAsync(new AgreementPatient.Command());
        var statsRoute = await router.DetermineTargetRegionAsync(new AgreementStats.Command());

        // Assert: patient data stays in DE, statistics data is refused in DE and routed to US
        patientBehavior.IsRight.ShouldBeTrue();
        statsBehavior.IsLeft.ShouldBeTrue();
        patientRoute.Match(Right: r => r.Code, Left: _ => "error").ShouldBe("DE");
        statsRoute.Match(Right: r => r.Code, Left: _ => "error").ShouldBe("US");
    }

    [Fact]
    public async Task SeededPolicy_OfATypeWithNoCrossBorderTransferCategory_IsTheOneTheBehaviorLooksUp()
    {
        // Arrange
        await SeedAsync();

        // Act
        var result = await HandleAsync<AgreementClassified>(new AgreementClassified());

        // Assert
        _policies.ContainsKey("agreement-classified").ShouldBeTrue();
        result.IsRight.ShouldBeTrue();
        await _policyService.Received().IsAllowedAsync(
            "agreement-classified", Arg.Any<Region>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ConflictingFluentPolicies_SeedNothing_AndBlockModeDeniesTheRequest()
    {
        // Arrange: two fluent policies of one category disagree (DE+US vs DE), attribute scanning is off
        var services = new ServiceCollection();
        services.AddSingleton(_policyService);
        using var provider = services.BuildServiceProvider();
        var fluentDescriptor = new DataResidencyFluentPolicyDescriptor(
        [
            new DataResidencyFluentPolicyEntry("agreement-fluent-conflict", [RegionRegistry.DE, RegionRegistry.US], false, []),
            new DataResidencyFluentPolicyEntry("agreement-fluent-conflict", [RegionRegistry.DE], false, [])
        ]);
        var seeder = new DataResidencyFluentPolicyHostedService(
            fluentDescriptor,
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<DataResidencyFluentPolicyHostedService>.Instance);

        // Act
        await seeder.StartAsync(CancellationToken.None);
        var result = await HandleAsync<AgreementFluentConflict>(new AgreementFluentConflict());

        // Assert: nothing was seeded and no policy is stored, so Block mode denies the request
        _policies.ShouldNotContainKey("agreement-fluent-conflict");
        result.IsLeft.ShouldBeTrue();
    }

    private async Task SeedAsync()
    {
        var services = new ServiceCollection();
        services.AddSingleton(_policyService);
        using var provider = services.BuildServiceProvider();

        var seeder = new DataResidencyAutoRegistrationHostedService(
            new DataResidencyAutoRegistrationDescriptor([typeof(AgreementPatient).Assembly]),
            Options.Create(new DataResidencyOptions { AutoRegisterFromAttributes = true }),
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<DataResidencyAutoRegistrationHostedService>.Instance);

        await seeder.StartAsync(CancellationToken.None);
    }

    private ValueTask<Either<EncinaError, Unit>> HandleAsync<TRequest>(TRequest request)
        where TRequest : IRequest<Unit>
    {
        var behavior = new DataResidencyPipelineBehavior<TRequest, Unit>(
            _regionProvider,
            _policyService,
            Substitute.For<ICrossBorderTransferValidator>(),
            Substitute.For<IDataLocationService>(),
            Substitute.For<IAdequacyDecisionProvider>(),
            Substitute.For<IRecipientCertificationResolver>(),
            Options.Create(new DataResidencyOptions
            {
                EnforcementMode = DataResidencyEnforcementMode.Block,
                DefaultRegion = RegionRegistry.DE,
                TrackDataLocations = false
            }),
            TimeProvider.System,
            NullLogger<DataResidencyPipelineBehavior<TRequest, Unit>>.Instance);

        return behavior.Handle(
            request,
            Substitute.For<IRequestContext>(),
            () => ValueTask.FromResult(Right<EncinaError, Unit>(unit)),
            CancellationToken.None);
    }
}

internal static class AgreementPatient
{
    [DataResidency("DE")]
    internal sealed record Command : IRequest<Unit>;
}

internal static class AgreementStats
{
    [DataResidency("US")]
    internal sealed record Command : IRequest<Unit>;
}

[DataResidency("DE")]
[NoCrossBorderTransfer(DataCategory = "agreement-classified")]
internal sealed record AgreementClassified : IRequest<Unit>;

[DataResidency("DE")]
[NoCrossBorderTransfer(DataCategory = "agreement-fluent-conflict")]
internal sealed record AgreementFluentConflict : IRequest<Unit>;
