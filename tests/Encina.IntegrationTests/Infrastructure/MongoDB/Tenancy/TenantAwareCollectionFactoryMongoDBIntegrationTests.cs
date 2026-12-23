using Encina.MongoDB;
using Encina.MongoDB.Tenancy;
using Encina.Tenancy;
using Encina.TestInfrastructure.Fixtures;
using Encina.Testing.Shouldly;
using LanguageExt;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using NSubstitute;
using Shouldly;

namespace Encina.IntegrationTests.Infrastructure.MongoDB.Tenancy;

/// <summary>
/// Integration tests for <see cref="TenantAwareMongoCollectionFactory"/> using real MongoDB.
/// </summary>
[Collection(MongoDbTestCollection.Name)]
[Trait("Category", "Integration")]
[Trait("Database", "MongoDB")]
public sealed class TenantAwareCollectionFactoryMongoDBIntegrationTests : IAsyncLifetime
{
    private const string CollectionName = "tenant_factory_documents";

    private readonly MongoDbFixture _fixture;

    public TenantAwareCollectionFactoryMongoDBIntegrationTests(MongoDbFixture fixture)
    {
        _fixture = fixture;
    }

    public async ValueTask InitializeAsync() => await _fixture.ClearAllDataAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task GetCollection_UnknownTenant_ReturnsLeftAndWritesNothingToTheDefaultDatabase()
    {
        Assert.SkipUnless(_fixture.IsAvailable, "MongoDB container is not available");
        var databaseName = _fixture.Database!.DatabaseNamespace.DatabaseName;
        var factory = CreateFactory(databaseName, "unknown-tenant");

        var current = await factory.GetCollectionAsync<BsonDocument>(CollectionName);
        var explicitTenant = await factory.GetCollectionForTenantAsync<BsonDocument>(CollectionName, "unknown-tenant");
        // A caller writes through the collection it gets; a Left gives it none
        foreach (var collection in current.RightToSeq())
        {
            await collection.InsertOneAsync(
                new BsonDocument("name", "unknown"), cancellationToken: TestContext.Current.CancellationToken);
        }

        current.ShouldBeErrorWithCode(TenancyErrors.TenantNotFoundCode);
        explicitTenant.ShouldBeErrorWithCode(TenancyErrors.TenantNotFoundCode);
        var count = await _fixture.Database
            .GetCollection<BsonDocument>(CollectionName)
            .CountDocumentsAsync(Builders<BsonDocument>.Filter.Empty, cancellationToken: TestContext.Current.CancellationToken);
        count.ShouldBe(0);
    }

    [Fact]
    public async Task GetCollection_KnownTenant_WritesToTheTenantDatabase()
    {
        Assert.SkipUnless(_fixture.IsAvailable, "MongoDB container is not available");
        var databaseName = _fixture.Database!.DatabaseNamespace.DatabaseName;
        var factory = CreateFactory(databaseName, "acme");
        var tenantDatabaseName = $"{databaseName}_acme";

        try
        {
            var result = await factory.GetCollectionAsync<BsonDocument>(CollectionName);
            var collection = result.ShouldBeSuccess();
            await collection.InsertOneAsync(
                new BsonDocument("name", "acme"), cancellationToken: TestContext.Current.CancellationToken);

            collection.Database.DatabaseNamespace.DatabaseName.ShouldBe(tenantDatabaseName);
            (await collection.CountDocumentsAsync(
                Builders<BsonDocument>.Filter.Empty,
                cancellationToken: TestContext.Current.CancellationToken)).ShouldBe(1);
        }
        finally
        {
            await _fixture.Client!.DropDatabaseAsync(tenantDatabaseName, TestContext.Current.CancellationToken);
        }
    }

    private TenantAwareMongoCollectionFactory CreateFactory(string databaseName, string currentTenantId)
    {
        var tenantProvider = Substitute.For<ITenantProvider>();
        tenantProvider.GetCurrentTenantId().Returns(currentTenantId);
        var store = Substitute.For<ITenantStore>();
        store.GetTenantAsync("acme", Arg.Any<CancellationToken>())
            .Returns(new TenantInfo(
                TenantId: "acme", Name: "Acme", Strategy: TenantIsolationStrategy.DatabasePerTenant));

        return new TenantAwareMongoCollectionFactory(
            _fixture.Client!,
            tenantProvider,
            store,
            Options.Create(new EncinaMongoDbOptions { DatabaseName = databaseName }),
            Options.Create(new MongoDbTenancyOptions { EnableDatabasePerTenant = true }));
    }
}
