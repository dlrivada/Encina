using Encina.MongoDB;
using Encina.MongoDB.Tenancy;
using Encina.Tenancy;
using Encina.Testing.Shouldly;
using MongoDB.Driver;

namespace Encina.GuardTests.MongoDB.Tenancy;

public class TenantAwareCollectionFactoryGuardTests
{
    private static readonly IMongoClient Client = Substitute.For<IMongoClient>();
    private static readonly ITenantProvider TenantProvider = Substitute.For<ITenantProvider>();
    private static readonly ITenantStore TenantStore = Substitute.For<ITenantStore>();
    private static readonly IOptions<EncinaMongoDbOptions> MongoOpts =
        Options.Create(new EncinaMongoDbOptions { DatabaseName = "test" });
    private static readonly IOptions<MongoDbTenancyOptions> TenancyOpts =
        Options.Create(new MongoDbTenancyOptions());

    #region Constructor

    [Fact]
    public void Ctor_NullClient_Throws()
        => Should.Throw<ArgumentNullException>(() =>
            new TenantAwareMongoCollectionFactory(null!, TenantProvider, TenantStore, MongoOpts, TenancyOpts));

    [Fact]
    public void Ctor_NullTenantProvider_Throws()
        => Should.Throw<ArgumentNullException>(() =>
            new TenantAwareMongoCollectionFactory(Client, null!, TenantStore, MongoOpts, TenancyOpts));

    [Fact]
    public void Ctor_NullTenantStore_Throws()
        => Should.Throw<ArgumentNullException>(() =>
            new TenantAwareMongoCollectionFactory(Client, TenantProvider, null!, MongoOpts, TenancyOpts));

    [Fact]
    public void Ctor_NullMongoOptions_Throws()
        => Should.Throw<ArgumentNullException>(() =>
            new TenantAwareMongoCollectionFactory(Client, TenantProvider, TenantStore, null!, TenancyOpts));

    [Fact]
    public void Ctor_NullTenancyOptions_Throws()
        => Should.Throw<ArgumentNullException>(() =>
            new TenantAwareMongoCollectionFactory(Client, TenantProvider, TenantStore, MongoOpts, null!));

    #endregion

    #region MongoDbTenancyOptions.GetDatabaseName

    [Theory]
    [InlineData(null, "tenant-123", "baseName")]
    [InlineData("", "tenant-123", "baseName")]
    [InlineData("MyApp", null, "tenantId")]
    [InlineData("MyApp", "", "tenantId")]
    public void TenancyOptions_GetDatabaseName_InvalidArgument_Throws(
        string? baseName, string? tenantId, string expectedParamName)
    {
        var options = new MongoDbTenancyOptions();

        var exception = Should.Throw<ArgumentException>(() => options.GetDatabaseName(baseName!, tenantId!));

        exception.ParamName.ShouldBe(expectedParamName);
    }

    #endregion

    #region GetCollectionAsync

    [Fact]
    public async Task GetCollectionAsync_NullCollectionName_Throws()
    {
        SetupMockClient();
        var factory = CreateFactory();
        await Should.ThrowAsync<ArgumentException>(async () =>
            await factory.GetCollectionAsync<TestEntity>(null!));
    }

    [Fact]
    public async Task GetCollectionAsync_EmptyCollectionName_Throws()
    {
        SetupMockClient();
        var factory = CreateFactory();
        await Should.ThrowAsync<ArgumentException>(async () =>
            await factory.GetCollectionAsync<TestEntity>(""));
    }

    #endregion

    #region GetCollectionForTenantAsync

    [Fact]
    public async Task GetCollectionForTenantAsync_NullCollectionName_Throws()
    {
        SetupMockClient();
        var factory = CreateFactory();
        await Should.ThrowAsync<ArgumentException>(async () =>
            await factory.GetCollectionForTenantAsync<TestEntity>(null!, "tenant1"));
    }

    [Fact]
    public async Task GetCollectionForTenantAsync_NullTenantId_Throws()
    {
        SetupMockClient();
        var factory = CreateFactory();
        await Should.ThrowAsync<ArgumentException>(async () =>
            await factory.GetCollectionForTenantAsync<TestEntity>("coll", null!));
    }

    [Fact]
    public async Task GetCollectionForTenantAsync_EmptyTenantId_Throws()
    {
        SetupMockClient();
        var factory = CreateFactory();
        await Should.ThrowAsync<ArgumentException>(async () =>
            await factory.GetCollectionForTenantAsync<TestEntity>("coll", ""));
    }

    [Fact]
    public async Task GetCollectionForTenantAsync_WhitespaceTenantId_ReturnsTenantRequired()
    {
        SetupMockClient();
        var factory = CreateFactory();

        var result = await factory.GetCollectionForTenantAsync<TestEntity>("coll", "   ");

        result.ShouldBeErrorWithCode(TenancyErrors.TenantRequiredCode);
    }

    #endregion

    #region Tenant resolution guards

    [Fact]
    public async Task GetCollectionAsync_BlankTenant_ReturnsTenantRequired()
    {
        var provider = Substitute.For<ITenantProvider>();
        provider.GetCurrentTenantId().Returns((string?)null);
        var factory = new TenantAwareMongoCollectionFactory(Client, provider, TenantStore, MongoOpts, TenancyOpts);

        var result = await factory.GetCollectionAsync<TestEntity>("coll");

        result.ShouldBeErrorWithCode(TenancyErrors.TenantRequiredCode);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetDatabaseNameAsync_TenantUnknownToTheStore_ReturnsTenantNotFound(bool explicitId)
    {
        SetupMockClient();
        var provider = Substitute.For<ITenantProvider>();
        provider.GetCurrentTenantId().Returns("unknown-tenant");
        var factory = new TenantAwareMongoCollectionFactory(
            Client,
            provider,
            Substitute.For<ITenantStore>(),
            MongoOpts,
            Options.Create(new MongoDbTenancyOptions { EnableDatabasePerTenant = true }));

        if (explicitId)
        {
            var collection = await factory.GetCollectionForTenantAsync<TestEntity>("coll", "unknown-tenant");
            collection.ShouldBeErrorWithCode(TenancyErrors.TenantNotFoundCode);
        }
        else
        {
            var name = await factory.GetDatabaseNameAsync();
            name.ShouldBeErrorWithCode(TenancyErrors.TenantNotFoundCode);
        }
    }

    #endregion

    private static TenantAwareMongoCollectionFactory CreateFactory()
        => new(Client, TenantProvider, TenantStore, MongoOpts, TenancyOpts);

    private static void SetupMockClient()
    {
        var db = Substitute.For<IMongoDatabase>();
        Client.GetDatabase(Arg.Any<string>(), Arg.Any<MongoDatabaseSettings>()).Returns(db);
        db.GetCollection<TestEntity>(Arg.Any<string>(), Arg.Any<MongoCollectionSettings>())
            .Returns(Substitute.For<IMongoCollection<TestEntity>>());
    }

    public class TestEntity { public Guid Id { get; set; } }
}
