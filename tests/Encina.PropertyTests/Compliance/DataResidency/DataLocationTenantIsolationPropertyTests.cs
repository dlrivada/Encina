using Encina.Caching;
using Encina.Compliance.DataResidency;
using Encina.Compliance.DataResidency.Abstractions;
using Encina.Compliance.DataResidency.Aggregates;
using Encina.Compliance.DataResidency.Model;
using Encina.Compliance.DataResidency.ReadModels;
using Encina.Marten;
using Encina.Marten.Projections;
using Encina.Tenancy;

using FsCheck;
using FsCheck.Xunit;

using LanguageExt;

using Microsoft.Extensions.DependencyInjection;

using NSubstitute;

using static LanguageExt.Prelude;

namespace Encina.PropertyTests.Compliance.DataResidency;

/// <summary>
/// Property-based proof of the tenant isolation invariant of the data location service (#5329):
/// whatever the tenant identifiers and the entity id are, the locations of tenant X are never
/// returned to, changed by or removed by tenant Y, and tenant X still sees its own.
/// </summary>
public class DataLocationTenantIsolationPropertyTests
{
    private sealed class World
    {
        public Dictionary<Guid, DataLocationAggregate> Aggregates { get; } = [];
        public List<DataLocationReadModel> ReadModels { get; } = [];
        public string? Tenant { get; set; }
    }

    private static ServiceProvider BuildProvider(World world)
    {
        var repository = Substitute.For<IAggregateRepository<DataLocationAggregate>>();
        repository.CreateAsync(Arg.Any<DataLocationAggregate>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var aggregate = call.Arg<DataLocationAggregate>();
                world.Aggregates[aggregate.Id] = aggregate;
                world.ReadModels.Add(new DataLocationReadModel
                {
                    Id = aggregate.Id,
                    EntityId = aggregate.EntityId,
                    DataCategory = aggregate.DataCategory,
                    RegionCode = aggregate.RegionCode,
                    TenantId = aggregate.TenantId
                });
                return Task.FromResult(Right<EncinaError, Unit>(unit));
            });
        repository.LoadAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult(world.Aggregates.TryGetValue(call.Arg<Guid>(), out var found)
                ? Right<EncinaError, DataLocationAggregate>(found)
                : Left<EncinaError, DataLocationAggregate>(EncinaErrors.Create("test.not_found", "not found"))));
        repository.SaveAsync(Arg.Any<DataLocationAggregate>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var aggregate = call.Arg<DataLocationAggregate>();
                world.ReadModels.Single(m => m.Id == aggregate.Id).IsRemoved = aggregate.IsRemoved;
                return Task.FromResult(Right<EncinaError, Unit>(unit));
            });

        var readModels = Substitute.For<IReadModelRepository<DataLocationReadModel>>();
        readModels.QueryAsync(
                Arg.Any<Func<IQueryable<DataLocationReadModel>, IQueryable<DataLocationReadModel>>>(),
                Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var query = call.Arg<Func<IQueryable<DataLocationReadModel>, IQueryable<DataLocationReadModel>>>();
                IReadOnlyList<DataLocationReadModel> rows = query(world.ReadModels.AsQueryable()).ToList();
                return Task.FromResult(Right<EncinaError, IReadOnlyList<DataLocationReadModel>>(rows));
            });
        readModels.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var row = world.ReadModels.FirstOrDefault(m => m.Id == call.Arg<Guid>());
                return Task.FromResult(row is null
                    ? Left<EncinaError, DataLocationReadModel>(EncinaErrors.Create("test.not_found", "not found"))
                    : Right<EncinaError, DataLocationReadModel>(row));
            });

        var accessor = Substitute.For<IRequestContextAccessor>();
        accessor.RequestContext.Returns(_ => world.Tenant is null ? null : RequestContext.CreateForTest(tenantId: world.Tenant));

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Substitute.For<IAggregateRepository<ResidencyPolicyAggregate>>());
        services.AddSingleton(Substitute.For<IReadModelRepository<ResidencyPolicyReadModel>>());
        services.AddSingleton(repository);
        services.AddSingleton(readModels);
        services.AddSingleton(Substitute.For<ICacheProvider>());
        services.AddSingleton(accessor);
        services.AddSingleton(Substitute.For<ITenantProvider>());
        services.AddEncinaDataResidency(o => o.AutoRegisterFromAttributes = false);
        return services.BuildServiceProvider();
    }

    [Property(MaxTest = 40)]
    public bool LocationOfTenantX_IsNeverVisibleToNorRemovableByTenantY(NonEmptyString tenant, NonEmptyString entityName)
    {
        var entity = new { Get = $"e-{entityName.Get}" }; // a blank entity id is refused by the aggregate, not the subject here
        var tenantX = $"x-{tenant.Get}";
        var tenantY = $"y-{tenant.Get}";
        var world = new World();
        using var provider = BuildProvider(world);

        world.Tenant = tenantX;
        var idX = provider.GetRequiredService<IServiceScopeFactory>().CreateScope().ServiceProvider
            .GetRequiredService<IDataLocationService>()
            .RegisterLocationAsync(entity.Get, "personal-data", "DE", StorageType.Primary).AsTask().Result
            .Match(id => id, _ => Guid.Empty);

        world.Tenant = tenantY;
        var sutY = provider.CreateScope().ServiceProvider.GetRequiredService<IDataLocationService>();
        var byEntityY = sutY.GetByEntityAsync(entity.Get).AsTask().Result;
        var byIdY = sutY.GetLocationAsync(idX).AsTask().Result;
        var removedY = sutY.RemoveByEntityAsync(entity.Get, "erasure").AsTask().Result;
        var removeByIdY = sutY.RemoveLocationAsync(idX, "erasure").AsTask().Result;

        world.Tenant = tenantX;
        var byEntityX = provider.CreateScope().ServiceProvider.GetRequiredService<IDataLocationService>()
            .GetByEntityAsync(entity.Get).AsTask().Result;

        return idX != Guid.Empty
            && byEntityY.Match(rows => rows.Count == 0, _ => false)
            && byIdY.IsLeft
            && removedY.Match(count => count == 0, _ => false)
            && removeByIdY.IsLeft
            && !world.Aggregates[idX].IsRemoved
            && byEntityX.Match(rows => rows.Count == 1 && rows[0].Id == idX, _ => false);
    }
}
