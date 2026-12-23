using Encina.Compliance.Retention;
using Encina.Compliance.Retention.Abstractions;
using Encina.Compliance.Retention.Aggregates;
using Encina.Compliance.Retention.Model;
using Encina.Compliance.Retention.ReadModels;
using Encina.IntegrationTests.Infrastructure.Marten.Fixtures;
using Encina.Marten;

using LanguageExt;

using Marten;

using Shouldly;

namespace Encina.IntegrationTests.Compliance.Retention;

/// <summary>
/// Retention policy reads and writes are scoped to the tenant of the request, against Marten on PostgreSQL.
/// </summary>
/// <remarks>
/// The store is shared by the whole Marten collection, so every test uses data categories and tenant ids of
/// its own. Error codes are literal strings so that they are checked as the public contract.
/// </remarks>
[Collection(MartenCollection.Name)]
[Trait("Category", "Integration")]
[Trait("Database", "PostgreSQL")]
public sealed class RetentionPolicyTenantScopingIntegrationTests : IAsyncLifetime
{
    private const string NoPolicyForCategory = "retention.no_policy_for_category";
    private const string PolicyNotFound = "retention.policy_not_found";
    private const string TenantMismatch = "retention.tenant_mismatch";
    private const string TenantRequired = "tenancy.tenant_required";

    private static readonly TimeSpan FiveYears = TimeSpan.FromDays(5 * 365);
    private static readonly TimeSpan OneYear = TimeSpan.FromDays(365);

    private readonly MartenFixture _fixture;

    public RetentionPolicyTenantScopingIntegrationTests(MartenFixture fixture)
    {
        _fixture = fixture;
    }

    public ValueTask InitializeAsync()
    {
        Assert.SkipUnless(_fixture.IsAvailable, "Marten PostgreSQL container not available");
        return ValueTask.CompletedTask;
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task ByCategory_OtherTenantsPolicy_ReturnsNoPolicyForCategory()
    {
        await using var provider = BuildServiceProvider(tenancy: true);
        var category = NewCategory();
        var (tenantA, tenantB) = NewTenants();
        await CreateAsync(provider, tenantA, category, FiveYears);

        var byCategory = await RunAsync(provider, tenantB, s => s.GetPolicyByCategoryAsync(category).AsTask());
        var period = await RunAsync(provider, tenantB, s => s.GetRetentionPeriodAsync(category).AsTask());

        ShouldBeLeftWith(byCategory, NoPolicyForCategory);
        ShouldBeLeftWith(period, NoPolicyForCategory);
    }

    [Fact]
    public async Task ById_OtherTenantsPolicy_ReturnsPolicyNotFound_AndLeavesItUnchanged()
    {
        await using var provider = BuildServiceProvider(tenancy: true);
        var category = NewCategory();
        var (tenantA, tenantB) = NewTenants();
        var policyId = await CreateAsync(provider, tenantA, category, FiveYears);

        var get = await RunAsync(provider, tenantB, s => s.GetPolicyAsync(policyId).AsTask());
        var update = await RunAsync(provider, tenantB, s => s.UpdatePolicyAsync(policyId, OneYear, false, "x", "y").AsTask());
        var deactivate = await RunAsync(provider, tenantB, s => s.DeactivatePolicyAsync(policyId, "x").AsTask());
        var history = await RunAsync(provider, tenantB, s => s.GetPolicyHistoryAsync(policyId).AsTask());

        ShouldBeLeftWith(get, PolicyNotFound);
        ShouldBeLeftWith(update, PolicyNotFound);
        ShouldBeLeftWith(deactivate, PolicyNotFound);
        ShouldBeLeftWith(history, PolicyNotFound);

        var own = await RunAsync(provider, tenantA, s => s.GetPolicyAsync(policyId).AsTask());
        var model = ShouldBeRight(own);
        model.RetentionPeriod.ShouldBe(FiveYears);
        model.IsActive.ShouldBeTrue();
        model.Version.ShouldBe(1);
    }

    [Fact]
    public async Task ActivePolicies_ExcludeOtherTenants()
    {
        await using var provider = BuildServiceProvider(tenancy: true);
        var (tenantA, tenantB) = NewTenants();
        var idA = await CreateAsync(provider, tenantA, NewCategory(), FiveYears);
        var idB = await CreateAsync(provider, tenantB, NewCategory(), OneYear);

        var listB = await RunAsync(provider, tenantB, s => s.GetActivePoliciesAsync().AsTask());

        var ids = ShouldBeRight(listB).Select(p => p.Id).ToList();
        ids.ShouldContain(idB);
        ids.ShouldNotContain(idA);
    }

    [Fact]
    public async Task HealthData_TenantlessPolicyAndShorterDefault_TenantNeverReceivesTheDefault()
    {
        var category = $"clinical-records-{Guid.NewGuid():N}";
        await using var untenanted = BuildServiceProvider(tenancy: false, defaultPeriod: OneYear);
        await CreateAsync(untenanted, null, category, FiveYears);
        await using var tenanted = BuildServiceProvider(tenancy: true, defaultPeriod: OneYear);
        var (tenantA, _) = NewTenants();

        var underTenancy = await RunAsync(tenanted, tenantA, s => s.GetRetentionPeriodAsync(category).AsTask());
        var withoutTenancy = await RunAsync(untenanted, null, s => s.GetRetentionPeriodAsync(category).AsTask());

        ShouldBeLeftWith(underTenancy, NoPolicyForCategory);
        ShouldBeRight(withoutTenancy).ShouldBe(FiveYears);
    }

    [Fact]
    public async Task Create_ExplicitTenantContradictingTheRequest_IsRefused()
    {
        await using var provider = BuildServiceProvider(tenancy: true);
        var category = NewCategory();
        var (tenantA, tenantB) = NewTenants();

        var result = await RunAsync(provider, tenantB, s =>
            s.CreatePolicyAsync(category, OneYear, true, RetentionPolicyType.TimeBased, tenantId: tenantA).AsTask());

        ShouldBeLeftWith(result, TenantMismatch);
        var lookupA = await RunAsync(provider, tenantA, s => s.GetPolicyByCategoryAsync(category).AsTask());
        ShouldBeLeftWith(lookupA, NoPolicyForCategory);
    }

    [Fact]
    public async Task TenancyWithNoTenant_EveryOperationIsRefused_AndExplicitCreateIsAccepted()
    {
        await using var provider = BuildServiceProvider(tenancy: true, defaultPeriod: OneYear);
        var category = NewCategory();
        var (tenantA, _) = NewTenants();
        var policyId = await CreateAsync(provider, tenantA, category, FiveYears);

        var create = await RunAsync(provider, null, s =>
            s.CreatePolicyAsync(category, OneYear, true, RetentionPolicyType.TimeBased).AsTask());
        var update = await RunAsync(provider, null, s => s.UpdatePolicyAsync(policyId, OneYear, false, null, null).AsTask());
        var deactivate = await RunAsync(provider, null, s => s.DeactivatePolicyAsync(policyId, "x").AsTask());
        var get = await RunAsync(provider, null, s => s.GetPolicyAsync(policyId).AsTask());
        var byCategory = await RunAsync(provider, null, s => s.GetPolicyByCategoryAsync(category).AsTask());
        var active = await RunAsync(provider, null, s => s.GetActivePoliciesAsync().AsTask());
        var period = await RunAsync(provider, null, s => s.GetRetentionPeriodAsync(category).AsTask());
        var history = await RunAsync(provider, null, s => s.GetPolicyHistoryAsync(policyId).AsTask());
        var explicitCreate = await RunAsync(provider, null, s =>
            s.CreatePolicyAsync(NewCategory(), OneYear, true, RetentionPolicyType.TimeBased, tenantId: tenantA).AsTask());

        ShouldBeLeftWith(create, TenantRequired);
        ShouldBeLeftWith(update, TenantRequired);
        ShouldBeLeftWith(deactivate, TenantRequired);
        ShouldBeLeftWith(get, TenantRequired);
        ShouldBeLeftWith(byCategory, TenantRequired);
        ShouldBeLeftWith(active, TenantRequired);
        ShouldBeLeftWith(period, TenantRequired);
        ShouldBeLeftWith(history, TenantRequired);
        ShouldBeRight(explicitCreate).ShouldNotBe(Guid.Empty);
    }

    [Fact]
    public async Task WithoutTenancy_TheNullScopeWorks()
    {
        await using var provider = BuildServiceProvider(tenancy: false);
        var category = NewCategory();
        var policyId = await CreateAsync(provider, null, category, FiveYears);

        var get = await RunAsync(provider, null, s => s.GetPolicyAsync(policyId).AsTask());
        var byCategory = await RunAsync(provider, null, s => s.GetPolicyByCategoryAsync(category).AsTask());
        var active = await RunAsync(provider, null, s => s.GetActivePoliciesAsync().AsTask());
        var update = await RunAsync(provider, null, s => s.UpdatePolicyAsync(policyId, OneYear, true, null, null).AsTask());
        var deactivate = await RunAsync(provider, null, s => s.DeactivatePolicyAsync(policyId, "x").AsTask());

        ShouldBeRight(get).Id.ShouldBe(policyId);
        ShouldBeRight(byCategory).Id.ShouldBe(policyId);
        ShouldBeRight(active).Select(p => p.Id).ShouldContain(policyId);
        update.IsRight.ShouldBeTrue();
        deactivate.IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task OptOutWithNoTenant_NeverReachesATenantsPolicyOrTheDefaultPeriod()
    {
        await using var tenanted = BuildServiceProvider(tenancy: true);
        await using var optedOut = BuildServiceProvider(tenancy: true, defaultPeriod: OneYear, requireTenant: false);
        var category = NewCategory();
        var (tenantA, _) = NewTenants();
        var policyId = await CreateAsync(tenanted, tenantA, category, FiveYears);

        var period = await RunAsync(optedOut, null, s => s.GetRetentionPeriodAsync(category).AsTask());
        var byCategory = await RunAsync(optedOut, null, s => s.GetPolicyByCategoryAsync(category).AsTask());
        var active = await RunAsync(optedOut, null, s => s.GetActivePoliciesAsync().AsTask());
        var get = await RunAsync(optedOut, null, s => s.GetPolicyAsync(policyId).AsTask());
        var update = await RunAsync(optedOut, null, s => s.UpdatePolicyAsync(policyId, OneYear, false, null, null).AsTask());
        var deactivate = await RunAsync(optedOut, null, s => s.DeactivatePolicyAsync(policyId, "x").AsTask());
        var history = await RunAsync(optedOut, null, s => s.GetPolicyHistoryAsync(policyId).AsTask());

        ShouldBeLeftWith(period, NoPolicyForCategory);
        ShouldBeLeftWith(byCategory, NoPolicyForCategory);
        ShouldBeRight(active).Select(p => p.Id).ShouldNotContain(policyId);
        ShouldBeLeftWith(get, PolicyNotFound);
        ShouldBeLeftWith(update, PolicyNotFound);
        ShouldBeLeftWith(deactivate, PolicyNotFound);
        ShouldBeLeftWith(history, PolicyNotFound);
    }

    [Fact]
    public async Task NullScope_MatchesAStoredEmptyTenant_AndABlankTenantIsStoredAsNone()
    {
        await using var provider = BuildServiceProvider(tenancy: true, requireTenant: false);
        var emptyCategory = NewCategory();
        var blankCategory = NewCategory();
        var emptyId = Guid.NewGuid();
        using (var scope = provider.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IAggregateRepository<RetentionPolicyAggregate>>();
            (await repository.CreateAsync(RetentionPolicyAggregate.Create(
                emptyId, emptyCategory, FiveYears, true, RetentionPolicyType.TimeBased,
                null, null, DateTimeOffset.UtcNow, string.Empty, null))).IsRight.ShouldBeTrue();
        }

        await RunAsync(provider, null, s => s.CreatePolicyAsync(
            blankCategory, OneYear, true, RetentionPolicyType.TimeBased, tenantId: "  ").AsTask());

        var empty = await RunAsync(provider, null, s => s.GetPolicyByCategoryAsync(emptyCategory).AsTask());
        var blank = await RunAsync(provider, null, s => s.GetPolicyByCategoryAsync(blankCategory).AsTask());

        ShouldBeRight(empty).Id.ShouldBe(emptyId);
        ShouldBeRight(blank).TenantId.ShouldBeNull();
    }

    private static string NewCategory() => $"category-{Guid.NewGuid():N}";

    private static (string TenantA, string TenantB) NewTenants() =>
        ($"tenant-a-{Guid.NewGuid():N}", $"tenant-b-{Guid.NewGuid():N}");

    private ServiceProvider BuildServiceProvider(
        bool tenancy, TimeSpan? defaultPeriod = null, bool? requireTenant = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();

        services.AddSingleton(_fixture.Store!);
        services.AddScoped(sp => sp.GetRequiredService<IDocumentStore>().LightweightSession());
        services.AddEncinaMarten();
        services.AddSingleton<IRequestContextAccessor, RequestContextAccessor>();
        if (tenancy)
        {
            services.AddSingleton<MultiTenancyMarker>();
        }

        services.AddEncinaRetention(options =>
        {
            options.EnableAutomaticEnforcement = false;
            options.AutoRegisterFromAttributes = false;
            options.DefaultRetentionPeriod = defaultPeriod;
            options.RequireTenantContext = requireTenant;
        });
        services.AddRetentionAggregates();

        var requestContext = Substitute.For<IRequestContext>();
        requestContext.CorrelationId.Returns(Guid.NewGuid().ToString());
        services.AddScoped<IRequestContext>(_ => requestContext);

        return services.BuildServiceProvider();
    }

    /// <summary>Runs one operation in its own scope under the given ambient tenant.</summary>
    private static async Task<T> RunAsync<T>(
        IServiceProvider provider,
        string? tenantId,
        Func<IRetentionPolicyService, Task<T>> operation)
    {
        provider.GetRequiredService<IRequestContextAccessor>().RequestContext =
            ((RequestContext)RequestContext.Create()).WithTenantId(tenantId);
        using var scope = provider.CreateScope();
        return await operation(scope.ServiceProvider.GetRequiredService<IRetentionPolicyService>());
    }

    private static async Task<Guid> CreateAsync(
        IServiceProvider provider, string? tenantId, string category, TimeSpan period)
    {
        var result = await RunAsync(provider, tenantId, s =>
            s.CreatePolicyAsync(category, period, true, RetentionPolicyType.TimeBased).AsTask());
        return ShouldBeRight(result);
    }

    private static T ShouldBeRight<T>(Either<EncinaError, T> result) =>
        result.Match(value => value, error => throw new InvalidOperationException($"Expected Right: {error.GetCode()}"));

    private static void ShouldBeLeftWith<T>(Either<EncinaError, T> result, string expectedCode) =>
        _ = result.Match(
            Right: _ => throw new ShouldAssertException($"Expected Left {expectedCode} but the operation succeeded."),
            Left: error =>
            {
                error.GetCode().IfNone(string.Empty).ShouldBe(expectedCode);
                return true;
            });
}
