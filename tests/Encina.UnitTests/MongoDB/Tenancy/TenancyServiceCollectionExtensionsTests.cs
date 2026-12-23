using Encina.DomainModeling;
using Encina.MongoDB;
using Encina.MongoDB.Tenancy;
using Encina.Tenancy;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Encina.UnitTests.MongoDB.Tenancy;

/// <summary>
/// Unit tests for <see cref="TenancyServiceCollectionExtensions"/>.
/// </summary>
[Trait("Category", "Unit")]
public sealed class TenancyServiceCollectionExtensionsTests
{
    [Fact]
    public void AddEncinaMongoDBWithTenancy_RegistersRequiredServices()
    {
        // Arrange
        var services = new ServiceCollection();

        // Add required dependencies
        services.AddSingleton(Substitute.For<ITenantProvider>());
        services.AddSingleton(Substitute.For<ITenantStore>());
        services.AddSingleton(Substitute.For<IMongoClient>());

        // Act
        services.AddEncinaMongoDBWithTenancy(config =>
        {
            config.ConnectionString = "mongodb://localhost:27017";
            config.DatabaseName = "TestDb";
        });

        // Assert
        var provider = services.BuildServiceProvider();
        var tenancyOptions = provider.GetService<IOptions<MongoDbTenancyOptions>>();
        tenancyOptions.ShouldNotBeNull();
        tenancyOptions.Value.AutoFilterTenantQueries.ShouldBeTrue();
    }

    [Fact]
    public void AddEncinaMongoDBWithTenancy_WithCustomOptions_AppliesConfiguration()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddSingleton(Substitute.For<ITenantProvider>());
        services.AddSingleton(Substitute.For<ITenantStore>());
        services.AddSingleton(Substitute.For<IMongoClient>());

        // Act
        services.AddEncinaMongoDBWithTenancy(
            config =>
            {
                config.ConnectionString = "mongodb://localhost:27017";
                config.DatabaseName = "TestDb";
            },
            tenancy =>
            {
                tenancy.AutoFilterTenantQueries = false;
                tenancy.TenantFieldName = "OrganizationId";
                tenancy.EnableDatabasePerTenant = true;
                tenancy.RequireTenantContext = false;
            });

        // Assert
        var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<MongoDbTenancyOptions>>().Value;
        options.RequireTenantContext.ShouldBeFalse();
        options.AutoFilterTenantQueries.ShouldBeFalse();
        options.TenantFieldName.ShouldBe("OrganizationId");
        options.EnableDatabasePerTenant.ShouldBeTrue();
    }

    [Fact]
    public void AddEncinaMongoDBWithTenancy_RegistersMongoCollectionFactory()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddSingleton(Substitute.For<ITenantProvider>());
        services.AddSingleton(Substitute.For<ITenantStore>());
        services.AddSingleton(Substitute.For<IMongoClient>());

        // Act
        services.AddEncinaMongoDBWithTenancy(config =>
        {
            config.ConnectionString = "mongodb://localhost:27017";
            config.DatabaseName = "TestDb";
        });

        // Assert - Check that IMongoCollectionFactory is registered
        var descriptor = services.FirstOrDefault(d => d.ServiceType == typeof(IMongoCollectionFactory));
        descriptor.ShouldNotBeNull();
        descriptor.Lifetime.ShouldBe(ServiceLifetime.Scoped);
    }

    [Fact]
    public void AddTenantAwareRepository_RegistersRepositoryWithCorrectMapping()
    {
        // Arrange
        var services = new ServiceCollection();
        var mockDatabase = Substitute.For<IMongoDatabase>();
        var mockCollection = Substitute.For<IMongoCollection<MongoTenantTestEntity>>();
        var mockMongoClient = Substitute.For<IMongoClient>();

        mockMongoClient.GetDatabase(Arg.Any<string>()).Returns(mockDatabase);
        mockDatabase.GetCollection<MongoTenantTestEntity>(Arg.Any<string>()).Returns(mockCollection);

        services.AddSingleton(mockMongoClient);
        services.AddSingleton(TenantProvider("acme"));
        services.AddSingleton(Substitute.For<ITenantStore>());
        services.AddSingleton(Options.Create(new EncinaMongoDbOptions { DatabaseName = "TestDb" }));
        services.AddSingleton(Options.Create(new MongoDbTenancyOptions()));

        // Act
        services.AddTenantAwareRepository<MongoTenantTestEntity, Guid>(mapping =>
            mapping.ToCollection("entities")
                   .HasId(e => e.Id)
                   .HasTenantId(e => e.TenantId)
                   .MapField(e => e.Name));

        // Assert
        var provider = services.BuildServiceProvider();

        // Check mapping is registered
        var entityMapping = provider.GetService<ITenantEntityMapping<MongoTenantTestEntity, Guid>>();
        entityMapping.ShouldNotBeNull();
        entityMapping.IsTenantEntity.ShouldBeTrue();
        entityMapping.CollectionName.ShouldBe("entities");

        // Check repository is registered
        var repository = provider.GetService<IFunctionalRepository<MongoTenantTestEntity, Guid>>();
        repository.ShouldNotBeNull();
        repository.ShouldBeOfType<TenantAwareFunctionalRepositoryMongoDB<MongoTenantTestEntity, Guid>>();
    }

    [Fact]
    public void AddTenantAwareRepository_RegistersReadRepositoryInterface()
    {
        // Arrange
        var services = new ServiceCollection();
        var mockDatabase = Substitute.For<IMongoDatabase>();
        var mockCollection = Substitute.For<IMongoCollection<MongoTenantTestEntity>>();
        var mockMongoClient = Substitute.For<IMongoClient>();

        mockMongoClient.GetDatabase(Arg.Any<string>()).Returns(mockDatabase);
        mockDatabase.GetCollection<MongoTenantTestEntity>(Arg.Any<string>()).Returns(mockCollection);

        services.AddSingleton(mockMongoClient);
        services.AddSingleton(TenantProvider("acme"));
        services.AddSingleton(Substitute.For<ITenantStore>());
        services.AddSingleton(Options.Create(new EncinaMongoDbOptions { DatabaseName = "TestDb" }));
        services.AddSingleton(Options.Create(new MongoDbTenancyOptions()));

        // Act
        services.AddTenantAwareRepository<MongoTenantTestEntity, Guid>(mapping =>
            mapping.ToCollection("entities")
                   .HasId(e => e.Id)
                   .HasTenantId(e => e.TenantId)
                   .MapField(e => e.Name));

        // Assert
        var provider = services.BuildServiceProvider();
        var readRepository = provider.GetService<IFunctionalReadRepository<MongoTenantTestEntity, Guid>>();
        readRepository.ShouldNotBeNull();
    }

    [Fact]
    public void AddTenantAwareReadRepository_RegistersOnlyReadRepository()
    {
        // Arrange
        var services = new ServiceCollection();
        var mockDatabase = Substitute.For<IMongoDatabase>();
        var mockCollection = Substitute.For<IMongoCollection<MongoTenantTestEntity>>();
        var mockMongoClient = Substitute.For<IMongoClient>();

        mockMongoClient.GetDatabase(Arg.Any<string>()).Returns(mockDatabase);
        mockDatabase.GetCollection<MongoTenantTestEntity>(Arg.Any<string>()).Returns(mockCollection);

        services.AddSingleton(mockMongoClient);
        services.AddSingleton(TenantProvider("acme"));
        services.AddSingleton(Substitute.For<ITenantStore>());
        services.AddSingleton(Options.Create(new EncinaMongoDbOptions { DatabaseName = "TestDb" }));
        services.AddSingleton(Options.Create(new MongoDbTenancyOptions()));

        // Act
        services.AddTenantAwareReadRepository<MongoTenantTestEntity, Guid>(mapping =>
            mapping.ToCollection("entity_summaries")
                   .HasId(e => e.Id)
                   .HasTenantId(e => e.TenantId)
                   .MapField(e => e.Name));

        // Assert
        var provider = services.BuildServiceProvider();

        // Read repository should be registered
        var readRepository = provider.GetService<IFunctionalReadRepository<MongoTenantTestEntity, Guid>>();
        readRepository.ShouldNotBeNull();

        // Full repository should NOT be registered
        var fullRepository = provider.GetService<IFunctionalRepository<MongoTenantTestEntity, Guid>>();
        fullRepository.ShouldBeNull();
    }

    [Fact]
    public void AddTenantAwareRepository_WithNonTenantEntity_CreatesNonTenantAwareMapping()
    {
        // Arrange
        var services = new ServiceCollection();
        var mockDatabase = Substitute.For<IMongoDatabase>();
        var mockCollection = Substitute.For<IMongoCollection<MongoTenantTestEntity>>();
        var mockMongoClient = Substitute.For<IMongoClient>();

        mockMongoClient.GetDatabase(Arg.Any<string>()).Returns(mockDatabase);
        mockDatabase.GetCollection<MongoTenantTestEntity>(Arg.Any<string>()).Returns(mockCollection);

        services.AddSingleton(mockMongoClient);
        services.AddSingleton(Substitute.For<ITenantProvider>());
        services.AddSingleton(Substitute.For<ITenantStore>());
        services.AddSingleton(Options.Create(new EncinaMongoDbOptions { DatabaseName = "TestDb" }));
        services.AddSingleton(Options.Create(new MongoDbTenancyOptions()));

        // Act - Register without HasTenantId
        services.AddTenantAwareRepository<MongoTenantTestEntity, Guid>(mapping =>
            mapping.ToCollection("global_entities")
                   .HasId(e => e.Id)
                   .MapField(e => e.Name));

        // Assert
        var provider = services.BuildServiceProvider();
        var entityMapping = provider.GetRequiredService<ITenantEntityMapping<MongoTenantTestEntity, Guid>>();
        entityMapping.IsTenantEntity.ShouldBeFalse();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ResolvingRepository_UnknownTenant_ThrowsWithCodeAndNoTenantId(bool readOnly)
    {
        var mongoClient = MongoClient();
        var provider = BuildProvider(
            mongoClient,
            TenantProvider("unknown-tenant"),
            Substitute.For<ITenantStore>(),
            new MongoDbTenancyOptions { EnableDatabasePerTenant = true },
            readOnly);

        var exception = Should.Throw<InvalidOperationException>(() => Resolve(provider));

        exception.Message.ShouldContain(TenancyErrors.TenantNotFoundCode);
        exception.Message.ShouldNotContain("unknown-tenant");
        mongoClient.DidNotReceiveWithAnyArgs().GetDatabase(default!);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ResolvingRepository_BlankTenantAndTenantRequired_Throws(string? tenantId)
    {
        var mongoClient = MongoClient();
        var provider = BuildProvider(
            mongoClient, TenantProvider(tenantId), Substitute.For<ITenantStore>(), new MongoDbTenancyOptions());

        var exception = Should.Throw<InvalidOperationException>(() => Resolve(provider));

        exception.Message.ShouldContain(TenancyErrors.TenantRequiredCode);
        mongoClient.DidNotReceiveWithAnyArgs().GetDatabase(default!);
    }

    [Fact]
    public void ResolvingRepository_EntityWithoutTenantIdAndNoTenant_Throws()
    {
        var services = new ServiceCollection();
        services.AddSingleton(MongoClient());
        services.AddSingleton(TenantProvider(null));
        services.AddSingleton(Substitute.For<ITenantStore>());
        services.AddSingleton(Options.Create(new EncinaMongoDbOptions { DatabaseName = "TestDb" }));
        services.AddSingleton(Options.Create(new MongoDbTenancyOptions()));
        services.AddTenantAwareRepository<MongoTenantTestEntity, Guid>(mapping =>
            mapping.ToCollection("global_entities").HasId(e => e.Id));
        using var provider = services.BuildServiceProvider();

        var exception = Should.Throw<InvalidOperationException>(() => Resolve(provider));

        exception.Message.ShouldContain(TenancyErrors.TenantRequiredCode);
    }

    [Fact]
    public void ResolvingRepository_BlankTenantAndTenantNotRequired_UsesDefaultDatabase()
    {
        var mongoClient = MongoClient();
        var provider = BuildProvider(
            mongoClient,
            TenantProvider(null),
            Substitute.For<ITenantStore>(),
            new MongoDbTenancyOptions { EnableDatabasePerTenant = true, RequireTenantContext = false });

        Resolve(provider);

        mongoClient.Received(1).GetDatabase("TestDb");
    }

    [Theory]
    [InlineData(TenantIsolationStrategy.DatabasePerTenant, "TestDb_acme")]
    [InlineData(TenantIsolationStrategy.SharedSchema, "TestDb")]
    public void ResolvingRepository_KnownTenant_UsesItsDatabase(TenantIsolationStrategy strategy, string expected)
    {
        var mongoClient = MongoClient();
        var store = Substitute.For<ITenantStore>();
        store.GetTenantAsync("acme", Arg.Any<CancellationToken>())
            .Returns(new TenantInfo(TenantId: "acme", Name: "Acme", Strategy: strategy));
        var provider = BuildProvider(
            mongoClient, TenantProvider("acme"), store, new MongoDbTenancyOptions { EnableDatabasePerTenant = true });

        Resolve(provider);

        mongoClient.Received(1).GetDatabase(expected);
    }

    [Fact]
    public async Task ResolvingRepository_DatabasePerTenantDisabled_DoesNotConsultTheStore()
    {
        var mongoClient = MongoClient();
        var store = Substitute.For<ITenantStore>();
        var provider = BuildProvider(
            mongoClient, TenantProvider("unknown-tenant"), store, new MongoDbTenancyOptions());

        Resolve(provider);

        mongoClient.Received(1).GetDatabase("TestDb");
        await store.DidNotReceiveWithAnyArgs().GetTenantAsync(default!, default);
    }

    private static IMongoClient MongoClient()
    {
        var database = Substitute.For<IMongoDatabase>();
        database.GetCollection<MongoTenantTestEntity>(Arg.Any<string>())
            .Returns(Substitute.For<IMongoCollection<MongoTenantTestEntity>>());
        var client = Substitute.For<IMongoClient>();
        client.GetDatabase(Arg.Any<string>()).Returns(database);
        return client;
    }

    private static ITenantProvider TenantProvider(string? tenantId)
    {
        var tenantProvider = Substitute.For<ITenantProvider>();
        tenantProvider.GetCurrentTenantId().Returns(tenantId);
        return tenantProvider;
    }

    private static ServiceProvider BuildProvider(
        IMongoClient mongoClient,
        ITenantProvider tenantProvider,
        ITenantStore tenantStore,
        MongoDbTenancyOptions tenancyOptions,
        bool readOnly = false)
    {
        var services = new ServiceCollection();
        services.AddSingleton(mongoClient);
        services.AddSingleton(tenantProvider);
        services.AddSingleton(tenantStore);
        services.AddSingleton(Options.Create(new EncinaMongoDbOptions { DatabaseName = "TestDb" }));
        services.AddSingleton(Options.Create(tenancyOptions));

        if (readOnly)
        {
            services.AddTenantAwareReadRepository<MongoTenantTestEntity, Guid>(Map);
        }
        else
        {
            services.AddTenantAwareRepository<MongoTenantTestEntity, Guid>(Map);
        }

        return services.BuildServiceProvider();
    }

    private static void Map(TenantEntityMappingBuilder<MongoTenantTestEntity, Guid> mapping)
        => mapping.ToCollection("entities")
            .HasId(e => e.Id)
            .HasTenantId(e => e.TenantId)
            .MapField(e => e.Name);

    private static void Resolve(IServiceProvider provider)
        => provider.GetRequiredService<IFunctionalReadRepository<MongoTenantTestEntity, Guid>>();

    [Fact]
    public void AddEncinaMongoDBWithTenancy_NullServices_ThrowsArgumentNullException()
    {
        // Act & Assert
        Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddEncinaMongoDBWithTenancy(config => { }));
    }

    [Fact]
    public void AddEncinaMongoDBWithTenancy_NullConfigure_ThrowsArgumentNullException()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act & Assert
        Should.Throw<ArgumentNullException>(() =>
            services.AddEncinaMongoDBWithTenancy(null!));
    }

    [Fact]
    public void AddTenantAwareRepository_NullServices_ThrowsArgumentNullException()
    {
        // Act & Assert
        Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddTenantAwareRepository<MongoTenantTestEntity, Guid>(
                m => m.ToCollection("entities").HasId(e => e.Id)));
    }

    [Fact]
    public void AddTenantAwareRepository_NullConfigure_ThrowsArgumentNullException()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act & Assert
        Should.Throw<ArgumentNullException>(() =>
            services.AddTenantAwareRepository<MongoTenantTestEntity, Guid>(null!));
    }
}

/// <summary>
/// Test entity for MongoDB tenancy service registration tests.
/// </summary>
public sealed class MongoTenantTestEntity
{
    public Guid Id { get; set; }
    public string TenantId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}
