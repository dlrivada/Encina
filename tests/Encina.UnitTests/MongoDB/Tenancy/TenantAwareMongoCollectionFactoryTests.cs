using Encina.MongoDB;
using Encina.MongoDB.Tenancy;
using Encina.Tenancy;
using Encina.Testing.Shouldly;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Encina.UnitTests.MongoDB.Tenancy;

/// <summary>
/// Unit tests for <see cref="TenantAwareMongoCollectionFactory"/>.
/// </summary>
[Trait("Category", "Unit")]
public sealed class TenantAwareMongoCollectionFactoryTests
{
    private readonly IMongoClient _mongoClient;
    private readonly ITenantProvider _tenantProvider;
    private readonly ITenantStore _tenantStore;
    private readonly IMongoDatabase _database;
    private readonly IMongoCollection<MongoCollectionFactoryTestDocument> _collection;

    public TenantAwareMongoCollectionFactoryTests()
    {
        _mongoClient = Substitute.For<IMongoClient>();
        _tenantProvider = Substitute.For<ITenantProvider>();
        _tenantStore = Substitute.For<ITenantStore>();
        _database = Substitute.For<IMongoDatabase>();
        _collection = Substitute.For<IMongoCollection<MongoCollectionFactoryTestDocument>>();

        _mongoClient.GetDatabase(Arg.Any<string>()).Returns(_database);
        _database.GetCollection<MongoCollectionFactoryTestDocument>("orders").Returns(_collection);
    }

    [Fact]
    public void Constructor_NullMongoClient_ThrowsArgumentNullException()
    {
        // Arrange
        var mongoOptions = Options.Create(new EncinaMongoDbOptions());
        var tenancyOptions = Options.Create(new MongoDbTenancyOptions());

        // Act & Assert
        Should.Throw<ArgumentNullException>(() =>
            new TenantAwareMongoCollectionFactory(null!, _tenantProvider, _tenantStore, mongoOptions, tenancyOptions));
    }

    [Fact]
    public void Constructor_NullTenantProvider_ThrowsArgumentNullException()
    {
        // Arrange
        var mongoOptions = Options.Create(new EncinaMongoDbOptions());
        var tenancyOptions = Options.Create(new MongoDbTenancyOptions());

        // Act & Assert
        Should.Throw<ArgumentNullException>(() =>
            new TenantAwareMongoCollectionFactory(_mongoClient, null!, _tenantStore, mongoOptions, tenancyOptions));
    }

    [Fact]
    public void Constructor_NullTenantStore_ThrowsArgumentNullException()
    {
        // Arrange
        var mongoOptions = Options.Create(new EncinaMongoDbOptions());
        var tenancyOptions = Options.Create(new MongoDbTenancyOptions());

        // Act & Assert
        Should.Throw<ArgumentNullException>(() =>
            new TenantAwareMongoCollectionFactory(_mongoClient, _tenantProvider, null!, mongoOptions, tenancyOptions));
    }

    [Fact]
    public void Constructor_NullMongoOptions_ThrowsArgumentNullException()
    {
        // Arrange
        var tenancyOptions = Options.Create(new MongoDbTenancyOptions());

        // Act & Assert
        Should.Throw<ArgumentNullException>(() =>
            new TenantAwareMongoCollectionFactory(_mongoClient, _tenantProvider, _tenantStore, null!, tenancyOptions));
    }

    [Fact]
    public void Constructor_NullTenancyOptions_ThrowsArgumentNullException()
    {
        // Arrange
        var mongoOptions = Options.Create(new EncinaMongoDbOptions());

        // Act & Assert
        Should.Throw<ArgumentNullException>(() =>
            new TenantAwareMongoCollectionFactory(_mongoClient, _tenantProvider, _tenantStore, mongoOptions, null!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task GetCollectionAsync_BlankTenantAndTenantRequired_ReturnsTenantRequired(string? tenantId)
    {
        _tenantProvider.GetCurrentTenantId().Returns(tenantId);
        var factory = CreateFactory(new MongoDbTenancyOptions { EnableDatabasePerTenant = true });

        var result = await factory.GetCollectionAsync<MongoCollectionFactoryTestDocument>("orders");

        result.ShouldBeErrorWithCode(TenancyErrors.TenantRequiredCode);
        _mongoClient.DidNotReceiveWithAnyArgs().GetDatabase(default!);
        await _tenantStore.DidNotReceiveWithAnyArgs().GetTenantAsync(default!, default);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task GetDatabaseNameAsync_BlankTenantAndTenantRequired_ReturnsTenantRequired(string? tenantId)
    {
        _tenantProvider.GetCurrentTenantId().Returns(tenantId);
        var factory = CreateFactory(new MongoDbTenancyOptions());

        var result = await factory.GetDatabaseNameAsync();

        result.ShouldBeErrorWithCode(TenancyErrors.TenantRequiredCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task GetCollectionAsync_BlankTenantAndTenantNotRequired_UsesDefaultDatabase(string? tenantId)
    {
        _tenantProvider.GetCurrentTenantId().Returns(tenantId);
        var factory = CreateFactory(new MongoDbTenancyOptions
        {
            EnableDatabasePerTenant = true,
            RequireTenantContext = false
        });

        var result = await factory.GetCollectionAsync<MongoCollectionFactoryTestDocument>("orders");

        result.ShouldBeSuccess().ShouldBe(_collection);
        _mongoClient.Received(1).GetDatabase("DefaultDb");
        await _tenantStore.DidNotReceiveWithAnyArgs().GetTenantAsync(default!, default);
    }

    [Fact]
    public async Task GetCollectionAsync_DatabasePerTenantDisabled_UsesDefaultDatabaseWithoutStoreLookup()
    {
        _tenantProvider.GetCurrentTenantId().Returns("unknown-tenant");
        var factory = CreateFactory(new MongoDbTenancyOptions { EnableDatabasePerTenant = false });

        var result = await factory.GetCollectionAsync<MongoCollectionFactoryTestDocument>("orders");

        result.ShouldBeSuccess().ShouldBe(_collection);
        _mongoClient.Received(1).GetDatabase("DefaultDb");
        await _tenantStore.DidNotReceiveWithAnyArgs().GetTenantAsync(default!, default);
    }

    [Fact]
    public async Task GetCollectionAsync_KnownDatabasePerTenantTenant_UsesTenantDatabase()
    {
        _tenantProvider.GetCurrentTenantId().Returns("tenant-123");
        StoreReturns("tenant-123", TenantIsolationStrategy.DatabasePerTenant);
        var factory = CreateFactory(new MongoDbTenancyOptions { EnableDatabasePerTenant = true });

        var result = await factory.GetCollectionAsync<MongoCollectionFactoryTestDocument>("orders");

        result.ShouldBeSuccess().ShouldBe(_collection);
        _mongoClient.Received(1).GetDatabase("DefaultDb_tenant-123");
    }

    [Fact]
    public async Task GetCollectionAsync_SharedSchemaTenant_UsesDefaultDatabase()
    {
        _tenantProvider.GetCurrentTenantId().Returns("tenant-123");
        StoreReturns("tenant-123", TenantIsolationStrategy.SharedSchema);
        var factory = CreateFactory(new MongoDbTenancyOptions { EnableDatabasePerTenant = true });

        var result = await factory.GetCollectionAsync<MongoCollectionFactoryTestDocument>("orders");

        result.ShouldBeSuccess().ShouldBe(_collection);
        _mongoClient.Received(1).GetDatabase("DefaultDb");
    }

    [Theory]
    [InlineData("mongodb://localhost:27017/tenant_db", "tenant_db")]
    [InlineData("mongodb+srv://cluster.example.net/tenant_db?retryWrites=true", "tenant_db")]
    [InlineData("mongodb://localhost:27017", "DefaultDb_tenant-123")]
    [InlineData("not a connection string", "DefaultDb_tenant-123")]
    public async Task GetDatabaseNameAsync_TenantWithConnectionString_UsesItsDatabaseWhenNamed(
        string connectionString, string expected)
    {
        _tenantProvider.GetCurrentTenantId().Returns("tenant-123");
        _tenantStore.GetTenantAsync("tenant-123", Arg.Any<CancellationToken>())
            .Returns(new TenantInfo(
                TenantId: "tenant-123",
                Name: "Test Tenant",
                Strategy: TenantIsolationStrategy.DatabasePerTenant,
                ConnectionString: connectionString));
        var factory = CreateFactory(new MongoDbTenancyOptions { EnableDatabasePerTenant = true });

        var result = await factory.GetDatabaseNameAsync();

        result.ShouldBeSuccess().ShouldBe(expected);
    }

    [Fact]
    public async Task GetCollectionAsync_UnknownTenant_ReturnsTenantNotFoundWithoutTenantIdInMessage()
    {
        _tenantProvider.GetCurrentTenantId().Returns("unknown-tenant");
        var factory = CreateFactory(new MongoDbTenancyOptions { EnableDatabasePerTenant = true });

        var result = await factory.GetCollectionAsync<MongoCollectionFactoryTestDocument>("orders");

        var error = result.ShouldBeErrorWithCode(TenancyErrors.TenantNotFoundCode);
        error.Message.ShouldNotContain("unknown-tenant");
        _mongoClient.DidNotReceiveWithAnyArgs().GetDatabase(default!);
    }

    [Fact]
    public async Task GetDatabaseNameAsync_UnknownTenant_ReturnsTenantNotFound()
    {
        _tenantProvider.GetCurrentTenantId().Returns("unknown-tenant");
        var factory = CreateFactory(new MongoDbTenancyOptions { EnableDatabasePerTenant = true });

        var result = await factory.GetDatabaseNameAsync();

        result.ShouldBeErrorWithCode(TenancyErrors.TenantNotFoundCode);
    }

    [Fact]
    public async Task GetCollectionForTenantAsync_UnknownTenant_ReturnsTenantNotFound()
    {
        var factory = CreateFactory(new MongoDbTenancyOptions { EnableDatabasePerTenant = true });

        var result = await factory.GetCollectionForTenantAsync<MongoCollectionFactoryTestDocument>(
            "orders", "unknown-tenant");

        result.ShouldBeErrorWithCode(TenancyErrors.TenantNotFoundCode);
        _mongoClient.DidNotReceiveWithAnyArgs().GetDatabase(default!);
    }

    [Fact]
    public async Task GetCollectionForTenantAsync_KnownTenant_UsesTenantDatabase()
    {
        StoreReturns("specific-tenant", TenantIsolationStrategy.DatabasePerTenant);
        var factory = CreateFactory(new MongoDbTenancyOptions { EnableDatabasePerTenant = true });

        var result = await factory.GetCollectionForTenantAsync<MongoCollectionFactoryTestDocument>(
            "orders", "specific-tenant");

        result.ShouldBeSuccess().ShouldBe(_collection);
        _mongoClient.Received(1).GetDatabase("DefaultDb_specific-tenant");
    }

    [Fact]
    public async Task GetCollectionForTenantAsync_WhitespaceTenantIdAndTenantRequired_ReturnsTenantRequired()
    {
        var factory = CreateFactory(new MongoDbTenancyOptions { EnableDatabasePerTenant = true });

        var result = await factory.GetCollectionForTenantAsync<MongoCollectionFactoryTestDocument>("orders", "   ");

        result.ShouldBeErrorWithCode(TenancyErrors.TenantRequiredCode);
    }

    [Fact]
    public async Task GetCollectionForTenantAsync_WhitespaceTenantIdAndTenantNotRequired_UsesDefaultDatabase()
    {
        var factory = CreateFactory(new MongoDbTenancyOptions { RequireTenantContext = false });

        var result = await factory.GetCollectionForTenantAsync<MongoCollectionFactoryTestDocument>("orders", "   ");

        result.ShouldBeSuccess().ShouldBe(_collection);
        _mongoClient.Received(1).GetDatabase("DefaultDb");
    }

    [Fact]
    public async Task GetCollectionForTenantAsync_NullCollectionName_ThrowsArgumentException()
    {
        var factory = CreateFactory(new MongoDbTenancyOptions());

        await Should.ThrowAsync<ArgumentException>(() =>
            factory.GetCollectionForTenantAsync<MongoCollectionFactoryTestDocument>(null!, "tenant-123").AsTask());
    }

    [Fact]
    public async Task GetCollectionForTenantAsync_EmptyTenantId_ThrowsArgumentException()
    {
        var factory = CreateFactory(new MongoDbTenancyOptions());

        await Should.ThrowAsync<ArgumentException>(() =>
            factory.GetCollectionForTenantAsync<MongoCollectionFactoryTestDocument>("orders", string.Empty).AsTask());
    }

    [Fact]
    public async Task GetDatabaseNameAsync_StoreThrows_PropagatesTheException()
    {
        _tenantProvider.GetCurrentTenantId().Returns("acme");
        _tenantStore.GetTenantAsync("acme", Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromException<TenantInfo?>(new TimeoutException("store unavailable")));
        var factory = CreateFactory(new MongoDbTenancyOptions { EnableDatabasePerTenant = true });

        await Should.ThrowAsync<TimeoutException>(() => factory.GetDatabaseNameAsync().AsTask());
    }

    [Fact]
    public async Task GetDatabaseNameAsync_NoDatabaseNameConfigured_ThrowsInvalidOperationException()
    {
        _tenantProvider.GetCurrentTenantId().Returns((string?)null);
        var factory = new TenantAwareMongoCollectionFactory(
            _mongoClient,
            _tenantProvider,
            _tenantStore,
            Options.Create(new EncinaMongoDbOptions { DatabaseName = string.Empty }),
            Options.Create(new MongoDbTenancyOptions { RequireTenantContext = false }));

        await Should.ThrowAsync<InvalidOperationException>(() => factory.GetDatabaseNameAsync().AsTask());
    }

    private TenantAwareMongoCollectionFactory CreateFactory(MongoDbTenancyOptions tenancyOptions)
        => new(
            _mongoClient,
            _tenantProvider,
            _tenantStore,
            Options.Create(new EncinaMongoDbOptions { DatabaseName = "DefaultDb" }),
            Options.Create(tenancyOptions));

    private void StoreReturns(string tenantId, TenantIsolationStrategy strategy)
        => _tenantStore.GetTenantAsync(tenantId, Arg.Any<CancellationToken>())
            .Returns(new TenantInfo(TenantId: tenantId, Name: "Test Tenant", Strategy: strategy));
}

/// <summary>
/// Simple test document class for factory tests.
/// </summary>
public sealed class MongoCollectionFactoryTestDocument
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
