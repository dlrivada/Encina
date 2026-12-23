using Encina.Caching;
using Encina.Compliance.LawfulBasis;
using Encina.Compliance.LawfulBasis.Abstractions;
using Encina.IntegrationTests.Infrastructure.Marten.Fixtures;
using Encina.Marten;

using LanguageExt;

using Marten;

using Microsoft.Extensions.DependencyInjection;

using Shouldly;

using GDPR = Encina.Compliance.GDPR;

namespace Encina.IntegrationTests.Compliance.LawfulBasis;

/// <summary>
/// Issue #5613: the package's own registration must add the projections, so what is written through
/// <see cref="ILawfulBasisService"/> can be read back through it. Nothing of the package is registered by hand.
/// </summary>
[Collection(MartenCollection.Name)]
[Trait("Category", "Integration")]
[Trait("Database", "PostgreSQL")]
public sealed class LawfulBasisMartenRegistrationIntegrationTests
{
    private readonly MartenFixture _fixture;

    public LawfulBasisMartenRegistrationIntegrationTests(MartenFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Registration_RegisteredAndChanged_IsReadBackThroughThePackageRegistration()
    {
        await using var provider = BuildProvider();
        var id = Guid.NewGuid();
        var requestTypeName = $"Tests.Lb5613.Command{id:N}";

        (await InScopeAsync(provider, service => service.RegisterAsync(
            id, requestTypeName, GDPR.LawfulBasis.Contract,
            "Order fulfilment", null, null, "CONTRACT-5613"))).ShouldSucceed();
        (await InScopeAsync(provider, service => service.ChangeBasisAsync(
            id, GDPR.LawfulBasis.LegalObligation,
            "Tax records", null, "LEGAL-5613", null))).ShouldSucceed();

        var byId = (await InScopeAsync(provider, service => service.GetRegistrationAsync(id))).ShouldSucceed();
        byId.RequestTypeName.ShouldBe(requestTypeName);
        byId.Basis.ShouldBe(GDPR.LawfulBasis.LegalObligation);
        byId.LegalReference.ShouldBe("LEGAL-5613");

        // The query that feeds the pipeline gate.
        var byType = (await InScopeAsync(provider, service => service.GetRegistrationByRequestTypeAsync(requestTypeName)))
            .ShouldSucceed();
        byType.IsSome.ShouldBeTrue("the registration must be found by request type");
        byType.IfSome(registration => registration.Id.ShouldBe(id));
    }

    [Fact]
    public async Task LegitimateInterestAssessment_CreatedAndApproved_IsReadBackThroughThePackageRegistration()
    {
        await using var provider = BuildProvider();
        var id = Guid.NewGuid();
        var reference = $"LIA-5613-{id:N}";

        (await InScopeAsync(provider, service => service.CreateLIAAsync(
            id, reference, "Fraud prevention", "Prevent fraud", "Protect the business", "Fewer losses",
            "Fraud goes undetected", "No less intrusive way", ["Manual review"], "Only what is needed",
            "Transaction data", "Customers expect it", "Low", ["Access control"], "dpo", true))).ShouldSucceed();
        (await InScopeAsync(provider, service => service.ApproveLIAAsync(id, "Interest prevails", "dpo")))
            .ShouldSucceed();

        // The query that feeds the pipeline gate for the legitimate-interests basis.
        var byReference = (await InScopeAsync(provider, service => service.GetLIAByReferenceAsync(reference)))
            .ShouldSucceed();
        byReference.IsSome.ShouldBeTrue("the assessment must be found by reference");
        byReference.IfSome(lia =>
        {
            lia.Id.ShouldBe(id);
            lia.Outcome.ShouldBe(GDPR.LIAOutcome.Approved);
        });
    }

    /// <summary>Runs one service call in its own scope, as a request does.</summary>
    private static async Task<Either<EncinaError, T>> InScopeAsync<T>(
        ServiceProvider provider,
        Func<ILawfulBasisService, ValueTask<Either<EncinaError, T>>> call)
    {
        await using var scope = provider.CreateAsyncScope();
        return await call(scope.ServiceProvider.GetRequiredService<ILawfulBasisService>());
    }

    private ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        services.AddSingleton(_fixture.Store!);
        services.AddScoped(sp => sp.GetRequiredService<IDocumentStore>().LightweightSession());

        services.AddEncinaMarten();
        services.AddEncinaLawfulBasis();
        services.AddLawfulBasisAggregates();

        // Not registered by the packages: the application supplies them (#4965, #5570). The substituted
        // cache always misses, so every read below comes from the read model.
        services.AddSingleton(Substitute.For<ICacheProvider>());
        var requestContext = Substitute.For<IRequestContext>();
        requestContext.CorrelationId.Returns(Guid.NewGuid().ToString());
        services.AddScoped(_ => requestContext);

        return services.BuildServiceProvider();
    }
}

internal static class LawfulBasis5613EitherExtensions
{
    public static T ShouldSucceed<T>(this Either<EncinaError, T> result) =>
        result.Match(
            Right: value => value,
            Left: error => throw new ShouldAssertException($"expected success, got error: {error.Message}"));
}
