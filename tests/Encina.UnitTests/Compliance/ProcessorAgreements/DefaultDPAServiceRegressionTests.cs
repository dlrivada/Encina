using Encina.Caching;
using Encina.Compliance.ProcessorAgreements;
using Encina.Compliance.ProcessorAgreements.Abstractions;
using Encina.Compliance.ProcessorAgreements.Aggregates;
using Encina.Compliance.ProcessorAgreements.Model;
using Encina.Compliance.ProcessorAgreements.ReadModels;
using Encina.Compliance.ProcessorAgreements.Services;
using Encina.Marten;
using Encina.Marten.Projections;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.Compliance.ProcessorAgreements;

/// <summary>
/// Regression tests of #3680. They resolve <see cref="IDPAService"/> through
/// <see cref="ServiceCollectionExtensions.AddEncinaProcessorAgreements"/> (<c>ValidateOnBuild</c>,
/// <c>ValidateScopes</c>) so they compile against the service before and after the fix, and fail on an
/// assertion without it: tenant isolation of reads and mutations, and store-failure propagation.
/// </summary>
public sealed class DefaultDPAServiceRegressionTests
{
    private const string TenantA = "tenant-a";

    private readonly IAggregateRepository<DPAAggregate> _repository = Substitute.For<IAggregateRepository<DPAAggregate>>();
    private readonly IReadModelRepository<DPAReadModel> _readModels = Substitute.For<IReadModelRepository<DPAReadModel>>();

    [Fact]
    public async Task GetDPAsByStatusAsync_AsTenantA_ReturnsOnlyTenantADPAs()
    {
        // Arrange
        var own = Dpa(TenantA);
        UseStore(own, Dpa("tenant-b"), Dpa(null));
        var service = Resolve(TenantA, withTenancy: true);

        // Act
        var result = await service.GetDPAsByStatusAsync(DPAStatus.Active);

        // Assert
        result.Match(Right: list => list.Select(d => d.Id).ToList(), Left: _ => []).ShouldBe([own.Id]);
    }

    [Fact]
    public async Task TerminateDPAAsync_DPAOfAnotherTenant_IsNotFoundAndNothingIsSaved()
    {
        // Arrange
        var dpaId = Guid.NewGuid();
        _repository.LoadAsync(dpaId, Arg.Any<CancellationToken>()).Returns(Right<EncinaError, DPAAggregate>(
            DPAAggregate.Execute(dpaId, Guid.NewGuid(), Terms, true, ["analytics"], DateTimeOffset.UnixEpoch, null, DateTimeOffset.UnixEpoch, "tenant-b")));
        _repository.SaveAsync(Arg.Any<DPAAggregate>(), Arg.Any<CancellationToken>()).Returns(Right<EncinaError, Unit>(Unit.Default));
        var service = Resolve(TenantA, withTenancy: true);

        // Act
        var result = await service.TerminateDPAAsync(dpaId, "ended");

        // Assert
        CodeOf(result).ShouldBe(ProcessorAgreementErrors.DPANotFoundCode);
        await _repository.DidNotReceive().SaveAsync(Arg.Any<DPAAggregate>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HasValidDPAAsync_StoreError_IsPropagatedNotReportedAsFalse()
    {
        // Arrange
        StubQueryError();
        var service = Resolve(TenantA, withTenancy: true);

        // Act
        var result = await service.HasValidDPAAsync(Guid.NewGuid());

        // Assert
        CodeOf(result).ShouldBe("store.down");
    }

    [Fact]
    public async Task ValidateDPAAsync_StoreError_IsPropagatedNotReportedAsMissing()
    {
        // Arrange
        StubQueryError();
        var service = Resolve(TenantA, withTenancy: true);

        // Act
        var result = await service.ValidateDPAAsync(Guid.NewGuid());

        // Assert
        CodeOf(result).ShouldBe("store.down");
    }

    /// <summary>
    /// Regression test of #4728: an expired DPA used to be filtered out by the query and reported as
    /// <c>processor.dpa_missing</c>. The store stub applies the service's own query predicate.
    /// </summary>
    [Fact]
    public async Task ExpiredDPA_IsReportedAsExpiredNotMissingAndIsNeverValid()
    {
        // Arrange
        var expired = Dpa(TenantA);
        expired.ExpiresAtUtc = DateTimeOffset.UnixEpoch.AddDays(1);
        UseStore(expired);
        var service = Resolve(TenantA, withTenancy: true);

        // Act
        var active = await service.GetActiveDPAByProcessorIdAsync(expired.ProcessorId);
        var hasValid = await service.HasValidDPAAsync(expired.ProcessorId);

        // Assert
        CodeOf(active).ShouldBe(ProcessorAgreementErrors.DPAExpiredCode);
        hasValid.Match(Right: valid => valid, Left: _ => true).ShouldBeFalse();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AddEncinaProcessorAgreements_NoAmbientTenant_ResolvesTheServiceAndFailsClosedOnlyWithTenancy(bool withTenancy)
    {
        // Arrange
        UseStore();
        var service = Resolve(ambientTenant: null, withTenancy);

        // Act
        var result = await service.GetDPAsByStatusAsync(DPAStatus.Active);

        // Assert
        service.ShouldBeOfType<DefaultDPAService>();
        CodeOf(result).ShouldBe(withTenancy ? ProcessorAgreementErrors.TenantRequiredCode : "<right>");
    }

    private IDPAService Resolve(string? ambientTenant, bool withTenancy)
    {
        var context = Substitute.For<IRequestContext>();
        context.TenantId.Returns(ambientTenant);
        var accessor = Substitute.For<IRequestContextAccessor>();
        accessor.RequestContext.Returns(context);

        var services = new ServiceCollection().AddLogging().AddSingleton(accessor);
        services.AddScoped(_ => _repository).AddScoped(_ => _readModels);
        services.AddScoped(_ => Substitute.For<IAggregateRepository<ProcessorAggregate>>());
        services.AddScoped(_ => Substitute.For<IReadModelRepository<ProcessorReadModel>>());
        services.AddSingleton(Substitute.For<ICacheProvider>()).AddScoped(_ => Substitute.For<IEncina>());
        if (withTenancy)
        {
            services.AddScoped(_ => Substitute.For<ITenantProvider>());
        }

        services.AddEncinaProcessorAgreements();
        var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        return provider.CreateScope().ServiceProvider.GetRequiredService<IDPAService>();
    }

    /// <summary>Applies the service's own query to an in-memory store, so the tenant predicate runs.</summary>
    private void UseStore(params DPAReadModel[] store) =>
        _readModels.QueryAsync(Arg.Any<Func<IQueryable<DPAReadModel>, IQueryable<DPAReadModel>>>(), Arg.Any<CancellationToken>())
            .Returns(call => Right<EncinaError, IReadOnlyList<DPAReadModel>>(
                call.Arg<Func<IQueryable<DPAReadModel>, IQueryable<DPAReadModel>>>()(store.AsQueryable()).ToList()));

    private void StubQueryError() =>
        _readModels.QueryAsync(Arg.Any<Func<IQueryable<DPAReadModel>, IQueryable<DPAReadModel>>>(), Arg.Any<CancellationToken>())
            .Returns(Left<EncinaError, IReadOnlyList<DPAReadModel>>(EncinaErrors.Create("store.down", "fault")));

    private static DPAReadModel Dpa(string? tenantId) => new()
    {
        Id = Guid.NewGuid(),
        ProcessorId = Guid.NewGuid(),
        Status = DPAStatus.Active,
        MandatoryTerms = Terms,
        ProcessingPurposes = ["analytics"],
        TenantId = tenantId
    };

    private static string CodeOf<T>(Either<EncinaError, T> result) =>
        result.Match(Right: _ => "<right>", Left: e => e.GetCode().IfNone(""));

    private static DPAMandatoryTerms Terms => new()
    {
        ProcessOnDocumentedInstructions = true,
        ConfidentialityObligations = true,
        SecurityMeasures = true,
        SubProcessorRequirements = true,
        DataSubjectRightsAssistance = true,
        ComplianceAssistance = true,
        DataDeletionOrReturn = true,
        AuditRights = true
    };
}
