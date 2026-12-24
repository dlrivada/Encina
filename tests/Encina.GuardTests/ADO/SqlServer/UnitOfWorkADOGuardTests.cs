using Encina.ADO.SqlServer.Repository;
using Encina.ADO.SqlServer.UnitOfWork;
using Encina.Messaging.Transactions;
using NSubstitute;
using Shouldly;

namespace Encina.GuardTests.ADO.SqlServer;

/// <summary>
/// Guard tests for <see cref="UnitOfWorkADO"/> to verify null parameter handling and disposed state.
/// </summary>
public class UnitOfWorkADOGuardTests
{
    [Fact]
    public void Constructor_NullTransactionAccessor_ThrowsArgumentNullException()
    {
        // Arrange
        var serviceProvider = Substitute.For<IServiceProvider>();

        // Act & Assert
        var act = () => new UnitOfWorkADO(null!, serviceProvider);
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("transactionAccessor");
    }

    [Fact]
    public void Constructor_NullServiceProvider_ThrowsArgumentNullException()
    {
        // Arrange
        var transactionAccessor = Substitute.For<IDbTransactionAccessor>();

        // Act & Assert
        var act = () => new UnitOfWorkADO(transactionAccessor, null!);
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("serviceProvider");
    }

    [Fact]
    public void Constructor_ValidParameters_DoesNotThrow()
    {
        // Arrange
        var transactionAccessor = Substitute.For<IDbTransactionAccessor>();
        var serviceProvider = Substitute.For<IServiceProvider>();

        // Act & Assert
        Should.NotThrow(() => new UnitOfWorkADO(transactionAccessor, serviceProvider));
    }

    [Fact]
    public void HasActiveTransaction_InitiallyFalse()
    {
        // Arrange
        var transactionAccessor = Substitute.For<IDbTransactionAccessor>();
        var serviceProvider = Substitute.For<IServiceProvider>();
        var uow = new UnitOfWorkADO(transactionAccessor, serviceProvider);

        // Act & Assert
        uow.HasActiveTransaction.ShouldBeFalse();
    }

    [Fact]
    public async Task SaveChangesAsync_WhenDisposed_ThrowsObjectDisposedException()
    {
        // Arrange
        var transactionAccessor = Substitute.For<IDbTransactionAccessor>();
        var serviceProvider = Substitute.For<IServiceProvider>();
        var uow = new UnitOfWorkADO(transactionAccessor, serviceProvider);
        await uow.DisposeAsync();

        // Act & Assert
        var act = async () => await uow.SaveChangesAsync();
        await Should.ThrowAsync<ObjectDisposedException>(act);
    }

    [Fact]
    public async Task BeginTransactionAsync_WhenDisposed_ThrowsObjectDisposedException()
    {
        // Arrange
        var transactionAccessor = Substitute.For<IDbTransactionAccessor>();
        var serviceProvider = Substitute.For<IServiceProvider>();
        var uow = new UnitOfWorkADO(transactionAccessor, serviceProvider);
        await uow.DisposeAsync();

        // Act & Assert
        var act = async () => await uow.BeginTransactionAsync();
        await Should.ThrowAsync<ObjectDisposedException>(act);
    }

    [Fact]
    public async Task CommitAsync_WhenDisposed_ThrowsObjectDisposedException()
    {
        // Arrange
        var transactionAccessor = Substitute.For<IDbTransactionAccessor>();
        var serviceProvider = Substitute.For<IServiceProvider>();
        var uow = new UnitOfWorkADO(transactionAccessor, serviceProvider);
        await uow.DisposeAsync();

        // Act & Assert
        var act = async () => await uow.CommitAsync();
        await Should.ThrowAsync<ObjectDisposedException>(act);
    }

    [Fact]
    public async Task CommitAsync_NoActiveTransaction_ReturnsLeft()
    {
        // Arrange
        var transactionAccessor = Substitute.For<IDbTransactionAccessor>();
        var serviceProvider = Substitute.For<IServiceProvider>();
        var uow = new UnitOfWorkADO(transactionAccessor, serviceProvider);

        // Act
        var result = await uow.CommitAsync();

        // Assert
        result.IsLeft.ShouldBeTrue("Commit without active transaction should fail");
    }

    [Fact]
    public async Task RollbackAsync_WhenDisposed_ThrowsObjectDisposedException()
    {
        // Arrange
        var transactionAccessor = Substitute.For<IDbTransactionAccessor>();
        var serviceProvider = Substitute.For<IServiceProvider>();
        var uow = new UnitOfWorkADO(transactionAccessor, serviceProvider);
        await uow.DisposeAsync();

        // Act & Assert
        var act = async () => await uow.RollbackAsync();
        await Should.ThrowAsync<ObjectDisposedException>(act);
    }

    [Fact]
    public void Repository_WhenDisposed_ThrowsObjectDisposedException()
    {
        // Arrange
        var transactionAccessor = Substitute.For<IDbTransactionAccessor>();
        var serviceProvider = Substitute.For<IServiceProvider>();
        var uow = new UnitOfWorkADO(transactionAccessor, serviceProvider);
        uow.DisposeAsync().AsTask().GetAwaiter().GetResult();

        // Act & Assert
        var act = () => uow.Repository<TestEntity, Guid>();
        Should.Throw<ObjectDisposedException>(act);
    }

    [Fact]
    public void UpdateImmutable_NullModified_ThrowsArgumentNullException()
    {
        // Arrange
        var transactionAccessor = Substitute.For<IDbTransactionAccessor>();
        var serviceProvider = Substitute.For<IServiceProvider>();
        var uow = new UnitOfWorkADO(transactionAccessor, serviceProvider);

        // Act & Assert
        Should.Throw<ArgumentNullException>(() => { uow.UpdateImmutable<TestEntity>(null!); });
    }

    [Fact]
    public void UpdateImmutable_ValidEntity_ReturnsLeftNotSupported()
    {
        // Arrange
        var transactionAccessor = Substitute.For<IDbTransactionAccessor>();
        var serviceProvider = Substitute.For<IServiceProvider>();
        var uow = new UnitOfWorkADO(transactionAccessor, serviceProvider);

        // Act
        var result = uow.UpdateImmutable(new TestEntity());

        // Assert
        result.IsLeft.ShouldBeTrue("UpdateImmutable should return not supported for ADO.NET");
    }

    [Fact]
    public async Task UpdateImmutableAsync_NullModified_ThrowsArgumentNullException()
    {
        // Arrange
        var transactionAccessor = Substitute.For<IDbTransactionAccessor>();
        var serviceProvider = Substitute.For<IServiceProvider>();
        var uow = new UnitOfWorkADO(transactionAccessor, serviceProvider);

        // Act & Assert
        var act = async () => await uow.UpdateImmutableAsync<TestEntity>(null!);
        await Should.ThrowAsync<ArgumentNullException>(act);
    }

    [Fact]
    public async Task UpdateImmutableAsync_ValidEntity_ReturnsLeftNotSupported()
    {
        // Arrange
        var transactionAccessor = Substitute.For<IDbTransactionAccessor>();
        var serviceProvider = Substitute.For<IServiceProvider>();
        var uow = new UnitOfWorkADO(transactionAccessor, serviceProvider);

        // Act
        var result = await uow.UpdateImmutableAsync(new TestEntity());

        // Assert
        result.IsLeft.ShouldBeTrue("UpdateImmutableAsync should return not supported for ADO.NET");
    }

    [Fact]
    public async Task DisposeAsync_CalledTwice_DoesNotThrow()
    {
        // Arrange
        var transactionAccessor = Substitute.For<IDbTransactionAccessor>();
        var serviceProvider = Substitute.For<IServiceProvider>();
        var uow = new UnitOfWorkADO(transactionAccessor, serviceProvider);

        // Act & Assert - Double dispose should be safe
        await uow.DisposeAsync();
        await Should.NotThrowAsync(async () => await uow.DisposeAsync());
    }

    [Fact]
    public async Task RepositoryUpdates_NullArguments_ThrowArgumentNullException()
    {
        var serviceProvider = Substitute.For<IServiceProvider>();
        serviceProvider.GetService(typeof(IEntityMapping<TestEntity, Guid>))
            .Returns(Substitute.For<IEntityMapping<TestEntity, Guid>>());
        var repository = new UnitOfWorkADO(Substitute.For<IDbTransactionAccessor>(), serviceProvider)
            .Repository<TestEntity, Guid>();

        (await Should.ThrowAsync<ArgumentNullException>(() => repository.UpdateAsync(null!))).ParamName.ShouldBe("entity");
        (await Should.ThrowAsync<ArgumentNullException>(() => repository.UpdateRangeAsync(null!))).ParamName.ShouldBe("entities");
    }

    public class TestEntity
    {
        public Guid Id { get; set; }
    }
}
