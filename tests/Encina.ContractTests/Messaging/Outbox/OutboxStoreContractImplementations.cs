using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;

using Encina.Messaging.Outbox;
using Encina.MongoDB;
using Encina.MongoDB.Outbox;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using MongoDB.Driver;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using AdoMySql = Encina.ADO.MySQL.Outbox;
using AdoPostgreSql = Encina.ADO.PostgreSQL.Outbox;
using AdoSqlServer = Encina.ADO.SqlServer.Outbox;
using DapperMySql = Encina.Dapper.MySQL.Outbox;
using DapperPostgreSql = Encina.Dapper.PostgreSQL.Outbox;
using DapperSqlServer = Encina.Dapper.SqlServer.Outbox;
using EfOutbox = Encina.EntityFrameworkCore.Outbox;

namespace Encina.ContractTests.Messaging.Outbox;

// The ten database providers are eight store classes: EF Core uses one store for its three databases, and the
// behaviour of this contract does not depend on the database behind it.

[Trait("Category", "Contract")]
[Trait("Provider", "ADO.SqlServer")]
public sealed class OutboxStoreADOSqlServerContractTests : OutboxStoreContract
{
    protected override IOutboxStore CreateStore(Exception backendFault)
        => new AdoSqlServer.OutboxStoreADO(new FaultingDbConnection(backendFault));

    protected override IOutboxMessage CreateMessage()
        => new AdoSqlServer.OutboxMessage { Id = Guid.NewGuid(), NotificationType = "t", Content = "{}" };
}

[Trait("Category", "Contract")]
[Trait("Provider", "ADO.PostgreSQL")]
public sealed class OutboxStoreADOPostgreSqlContractTests : OutboxStoreContract
{
    protected override IOutboxStore CreateStore(Exception backendFault)
        => new AdoPostgreSql.OutboxStoreADO(new FaultingDbConnection(backendFault));

    protected override IOutboxMessage CreateMessage()
        => new AdoPostgreSql.OutboxMessage { Id = Guid.NewGuid(), NotificationType = "t", Content = "{}" };
}

[Trait("Category", "Contract")]
[Trait("Provider", "ADO.MySQL")]
public sealed class OutboxStoreADOMySqlContractTests : OutboxStoreContract
{
    protected override IOutboxStore CreateStore(Exception backendFault)
        => new AdoMySql.OutboxStoreADO(new FaultingDbConnection(backendFault));

    protected override IOutboxMessage CreateMessage()
        => new AdoMySql.OutboxMessage { Id = Guid.NewGuid(), NotificationType = "t", Content = "{}" };
}

[Trait("Category", "Contract")]
[Trait("Provider", "Dapper.SqlServer")]
public sealed class OutboxStoreDapperSqlServerContractTests : OutboxStoreContract
{
    protected override IOutboxStore CreateStore(Exception backendFault)
        => new DapperSqlServer.OutboxStoreDapper(new FaultingDbConnection(backendFault));

    protected override IOutboxMessage CreateMessage()
        => new DapperSqlServer.OutboxMessage { Id = Guid.NewGuid(), NotificationType = "t", Content = "{}" };
}

[Trait("Category", "Contract")]
[Trait("Provider", "Dapper.PostgreSQL")]
public sealed class OutboxStoreDapperPostgreSqlContractTests : OutboxStoreContract
{
    protected override IOutboxStore CreateStore(Exception backendFault)
        => new DapperPostgreSql.OutboxStoreDapper(new FaultingDbConnection(backendFault));

    protected override IOutboxMessage CreateMessage()
        => new DapperPostgreSql.OutboxMessage { Id = Guid.NewGuid(), NotificationType = "t", Content = "{}" };
}

[Trait("Category", "Contract")]
[Trait("Provider", "Dapper.MySQL")]
public sealed class OutboxStoreDapperMySqlContractTests : OutboxStoreContract
{
    protected override IOutboxStore CreateStore(Exception backendFault)
        => new DapperMySql.OutboxStoreDapper(new FaultingDbConnection(backendFault));

    protected override IOutboxMessage CreateMessage()
        => new DapperMySql.OutboxMessage { Id = Guid.NewGuid(), NotificationType = "t", Content = "{}" };
}

[Trait("Category", "Contract")]
[Trait("Provider", "EntityFrameworkCore")]
public sealed class OutboxStoreEFContractTests : OutboxStoreContract
{
    protected override IOutboxStore CreateStore(Exception backendFault)
        => new EfOutbox.OutboxStoreEF(new FaultingDbContext(backendFault));

    protected override IOutboxMessage CreateMessage()
        => new EfOutbox.OutboxMessage { Id = Guid.NewGuid(), NotificationType = "t", Content = "{}" };

    protected override IOutboxStore CreateStoreForSave()
        => new EfOutbox.OutboxStoreEF(new DbContext(
            new DbContextOptionsBuilder<DbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options));

    private sealed class FaultingDbContext(Exception fault) : DbContext
    {
        public override DbSet<TEntity> Set<TEntity>() => throw fault;
    }
}

[Trait("Category", "Contract")]
[Trait("Provider", "MongoDB")]
public sealed class OutboxStoreMongoDBSharedContractTests : OutboxStoreContract
{
    protected override IOutboxStore CreateStore(Exception backendFault)
    {
        var collection = Substitute.For<IMongoCollection<OutboxMessage>>();
        collection.InsertOneAsync(Arg.Any<OutboxMessage>(), Arg.Any<InsertOneOptions>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(backendFault);
        collection.FindAsync(
                Arg.Any<FilterDefinition<OutboxMessage>>(),
                Arg.Any<FindOptions<OutboxMessage, OutboxMessage>>(),
                Arg.Any<CancellationToken>())
            .ThrowsAsync(backendFault);
        collection.UpdateOneAsync(
                Arg.Any<FilterDefinition<OutboxMessage>>(),
                Arg.Any<UpdateDefinition<OutboxMessage>>(),
                Arg.Any<UpdateOptions>(),
                Arg.Any<CancellationToken>())
            .ThrowsAsync(backendFault);
        collection.UpdateManyAsync(
                Arg.Any<FilterDefinition<OutboxMessage>>(),
                Arg.Any<UpdateDefinition<OutboxMessage>>(),
                Arg.Any<UpdateOptions>(),
                Arg.Any<CancellationToken>())
            .ThrowsAsync(backendFault);
        collection.CountDocumentsAsync(
                Arg.Any<FilterDefinition<OutboxMessage>>(), Arg.Any<CountOptions>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(backendFault);

        var client = Substitute.For<IMongoClient>();
        var database = Substitute.For<IMongoDatabase>();
        client.GetDatabase(Arg.Any<string>(), Arg.Any<MongoDatabaseSettings>()).Returns(database);
        database.GetCollection<OutboxMessage>(Arg.Any<string>(), Arg.Any<MongoCollectionSettings>()).Returns(collection);

        return new OutboxStoreMongoDB(
            client,
            Options.Create(new EncinaMongoDbOptions { DatabaseName = "contract" }),
            NullLogger<OutboxStoreMongoDB>.Instance);
    }

    protected override IOutboxMessage CreateMessage()
        => new OutboxMessage { Id = Guid.NewGuid(), NotificationType = "t", Content = "{}" };
}

/// <summary>A closed <see cref="DbConnection"/> that raises the given exception on every use.</summary>
internal sealed class FaultingDbConnection(Exception fault) : DbConnection
{
    [AllowNull]
    public override string ConnectionString { get; set; } = string.Empty;

    public override string Database => string.Empty;

    public override string DataSource => string.Empty;

    public override string ServerVersion => string.Empty;

    public override ConnectionState State => ConnectionState.Closed;

    public override void ChangeDatabase(string databaseName) => throw fault;

    public override void Close()
    {
    }

    public override void Open() => throw fault;

    public override Task OpenAsync(CancellationToken cancellationToken) => Task.FromException(fault);

    protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) => throw fault;

    protected override DbCommand CreateDbCommand() => throw fault;
}
