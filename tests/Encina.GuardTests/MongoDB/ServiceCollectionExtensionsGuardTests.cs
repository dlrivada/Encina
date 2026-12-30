using Encina.MongoDB;
using MongoDB.Driver;

namespace Encina.GuardTests.MongoDB;

public class ServiceCollectionExtensionsGuardTests
{
    [Fact]
    public void AddEncinaMongoDB_NullServices_Throws()
        => Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddEncinaMongoDB(_ => { }));

    [Fact]
    public void AddEncinaMongoDB_NullConfigure_Throws()
        => Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaMongoDB(null!));

    [Fact]
    public void AddEncinaMongoDB_WithClient_NullServices_Throws()
        => Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddEncinaMongoDB(Substitute.For<IMongoClient>(), _ => { }));

    [Fact]
    public void AddEncinaMongoDB_WithClient_NullClient_Throws()
        => Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaMongoDB((IMongoClient)null!, _ => { }));

    [Fact]
    public void AddEncinaMongoDB_WithClient_NullConfigure_Throws()
        => Should.Throw<ArgumentNullException>(() =>
            new ServiceCollection().AddEncinaMongoDB(Substitute.For<IMongoClient>(), null!));

    [Fact]
    public void AddEncinaUnitOfWork_NullServices_Throws()
        => Should.Throw<ArgumentNullException>(() =>
                ((IServiceCollection)null!).AddEncinaUnitOfWork())
            .ParamName.ShouldBe("services");

    [Fact]
    public void AddEncinaRepository_NullConfigure_Throws()
        => Should.Throw<ArgumentNullException>(() =>
                new ServiceCollection().AddEncinaRepository<TestEntity, Guid>(null!))
            .ParamName.ShouldBe("configure");

    [Fact]
    public void AddEncinaBulkOperations_NullServices_Throws()
        => Should.Throw<ArgumentNullException>(() =>
                ((IServiceCollection)null!).AddEncinaBulkOperations<TestEntity, Guid>())
            .ParamName.ShouldBe("services");

    [Fact]
    public void AddEncinaProcessingActivityMongoDB_NullServices_Throws()
        => Should.Throw<ArgumentNullException>(() =>
                ((IServiceCollection)null!).AddEncinaProcessingActivityMongoDB("mongodb://localhost"))
            .ParamName.ShouldBe("services");

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void AddEncinaProcessingActivityMongoDB_BlankConnectionString_Throws(string connectionString)
        => Should.Throw<ArgumentException>(() =>
                new ServiceCollection().AddEncinaProcessingActivityMongoDB(connectionString))
            .ParamName.ShouldBe("connectionString");

    public class TestEntity { public Guid Id { get; set; } }
}
