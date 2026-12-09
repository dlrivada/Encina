using Encina.Messaging.DeadLetter;
using Encina.Messaging.Health;
using Encina.MongoDB;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using MongoDB.Driver;

using MySqlConnector;

using Npgsql;

using NSubstitute;

using Shouldly;

using AdoMySqlFactory = Encina.ADO.MySQL.DeadLetter.DeadLetterMessageFactory;
using AdoMySqlStore = Encina.ADO.MySQL.DeadLetter.DeadLetterStoreADO;
using AdoPostgreSqlFactory = Encina.ADO.PostgreSQL.DeadLetter.DeadLetterMessageFactory;
using AdoPostgreSqlStore = Encina.ADO.PostgreSQL.DeadLetter.DeadLetterStoreADO;
using AdoSqlServerFactory = Encina.ADO.SqlServer.DeadLetter.DeadLetterMessageFactory;
using AdoSqlServerStore = Encina.ADO.SqlServer.DeadLetter.DeadLetterStoreADO;
using DapperMySqlFactory = Encina.Dapper.MySQL.DeadLetter.DeadLetterMessageFactory;
using DapperMySqlStore = Encina.Dapper.MySQL.DeadLetter.DeadLetterStoreDapper;
using DapperPostgreSqlFactory = Encina.Dapper.PostgreSQL.DeadLetter.DeadLetterMessageFactory;
using DapperPostgreSqlStore = Encina.Dapper.PostgreSQL.DeadLetter.DeadLetterStoreDapper;
using DapperSqlServerFactory = Encina.Dapper.SqlServer.DeadLetter.DeadLetterMessageFactory;
using DapperSqlServerStore = Encina.Dapper.SqlServer.DeadLetter.DeadLetterStoreDapper;
using EfConfiguration = Encina.EntityFrameworkCore.DeadLetter.DeadLetterMessageConfiguration;
using EfFactory = Encina.EntityFrameworkCore.DeadLetter.DeadLetterMessageFactory;
using EfStore = Encina.EntityFrameworkCore.DeadLetter.DeadLetterStoreEF;
using MongoFactory = Encina.MongoDB.DeadLetter.DeadLetterMessageFactory;
using MongoStore = Encina.MongoDB.DeadLetter.DeadLetterStoreMongoDB;

namespace Encina.GuardTests.Messaging.DeadLetter;

/// <summary>
/// Argument rules every persistent <see cref="IDeadLetterStore"/> enforces before any I/O, with the
/// <see cref="ArgumentException.ParamName"/> of each check. The stores are built over unopened connections,
/// so a violation that reached the database would fail differently.
/// </summary>
public abstract class DeadLetterStoreGuardTests
{
    /// <summary>Creates the store under test; it must never touch its database in these tests.</summary>
    protected abstract IDeadLetterStore CreateStore();

    [Fact]
    public async Task AddAsync_NullMessage_ThrowsArgumentNullException()
        => (await Should.ThrowAsync<ArgumentNullException>(() => CreateStore().AddAsync(null!))).ParamName.ShouldBe("message");

    [Fact]
    public async Task AddAsync_NullSourceMessageId_ThrowsArgumentNullException()
        => (await Should.ThrowAsync<ArgumentNullException>(() => CreateStore().AddAsync(MessageWithSource(null))))
            .ParamName.ShouldBe("message.SourceMessageId");

    [Fact]
    public async Task AddAsync_EmptySourceMessageId_ThrowsArgumentException()
        => (await Should.ThrowAsync<ArgumentException>(() => CreateStore().AddAsync(MessageWithSource(string.Empty))))
            .ParamName.ShouldBe("message.SourceMessageId");

    [Fact]
    public async Task Operations_EmptyMessageId_ThrowArgumentOutOfRangeException()
    {
        var store = CreateStore();
        Func<Task>[] operations =
        [
            () => store.GetAsync(Guid.Empty),
            () => store.TryClaimForReplayAsync(Guid.Empty, DateTime.UnixEpoch),
            () => store.MarkAsReplayedAsync(Guid.Empty, "replay.succeeded"),
            () => store.DeleteAsync(Guid.Empty)
        ];

        foreach (var operation in operations)
        {
            (await Should.ThrowAsync<ArgumentOutOfRangeException>(operation)).ParamName.ShouldBe("messageId");
        }
    }

    [Theory]
    [InlineData(-1, 10, "skip")]
    [InlineData(0, 0, "take")]
    [InlineData(0, -5, "take")]
    [InlineData(0, DeadLetterStoreLimits.MaxPageSize + 1, "take")]
    public async Task GetMessagesAsync_SkipOrTakeOutOfRange_ThrowsArgumentOutOfRangeException(int skip, int take, string paramName)
        => (await Should.ThrowAsync<ArgumentOutOfRangeException>(() => CreateStore().GetMessagesAsync(null, skip, take)))
            .ParamName.ShouldBe(paramName);

    [Fact]
    public async Task MarkAsReplayedAsync_NullOutcome_ThrowsArgumentNullException()
        => (await Should.ThrowAsync<ArgumentNullException>(() => CreateStore().MarkAsReplayedAsync(Guid.NewGuid(), null!)))
            .ParamName.ShouldBe("replayResult");

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task MarkAsReplayedAsync_BlankOutcome_ThrowsArgumentException(string replayResult)
        => (await Should.ThrowAsync<ArgumentException>(() => CreateStore().MarkAsReplayedAsync(Guid.NewGuid(), replayResult)))
            .ParamName.ShouldBe("replayResult");

    [Fact]
    public async Task DeleteManyAsync_NullFilter_ThrowsArgumentNullException()
        => (await Should.ThrowAsync<ArgumentNullException>(() => CreateStore().DeleteManyAsync(null!))).ParamName.ShouldBe("filter");

    private static IDeadLetterMessage MessageWithSource(string? sourceMessageId)
    {
        var message = Substitute.For<IDeadLetterMessage>();
        message.SourceMessageId.Returns(sourceMessageId!);
        return message;
    }

    internal static DeadLetterData SampleData() => new(
        Id: Guid.NewGuid(),
        RequestType: "T",
        RequestContent: "{}",
        ErrorCode: "e",
        SourcePattern: "Outbox",
        SourceMessageId: "s",
        TotalRetryAttempts: 1,
        FirstFailedAtUtc: new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        DeadLetteredAtUtc: new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        ExpiresAtUtc: null);
}

/// <summary>The ADO.NET and Dapper stores share the constructor checks of the connection and the table name.</summary>
public abstract class SqlDeadLetterStoreGuardTests : DeadLetterStoreGuardTests
{
    /// <summary>Builds the provider's store with the given constructor arguments.</summary>
    protected abstract IDeadLetterStore Construct(System.Data.IDbConnection connection, string tableName);

    /// <summary>An unopened connection of the provider.</summary>
    protected abstract System.Data.IDbConnection CreateConnection();

    protected override IDeadLetterStore CreateStore() => Construct(CreateConnection(), "DeadLetterMessages");

    [Fact]
    public void Constructor_NullConnection_Throws()
        => Should.Throw<ArgumentNullException>(() => Construct(null!, "DeadLetterMessages")).ParamName.ShouldBe("connection");

    [Fact]
    public void Constructor_NonDbConnection_Throws()
        => Should.Throw<ArgumentException>(() => Construct(Substitute.For<System.Data.IDbConnection>(), "DeadLetterMessages"))
            .ParamName.ShouldBe("connection");

    [Fact]
    public void Constructor_NullTableName_Throws()
        => Should.Throw<ArgumentNullException>(() => Construct(CreateConnection(), null!)).ParamName.ShouldBe("tableName");

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("bad name; drop")]
    public void Constructor_InvalidTableName_Throws(string tableName)
        => Should.Throw<ArgumentException>(() => Construct(CreateConnection(), tableName)).ParamName.ShouldBe("tableName");
}

public sealed class AdoSqlServerDeadLetterStoreGuardTests : SqlDeadLetterStoreGuardTests
{
    protected override System.Data.IDbConnection CreateConnection() => new SqlConnection();

    protected override IDeadLetterStore Construct(System.Data.IDbConnection connection, string tableName)
        => new AdoSqlServerStore(connection, tableName);
}

public sealed class AdoPostgreSqlDeadLetterStoreGuardTests : SqlDeadLetterStoreGuardTests
{
    protected override System.Data.IDbConnection CreateConnection() => new NpgsqlConnection();

    protected override IDeadLetterStore Construct(System.Data.IDbConnection connection, string tableName)
        => new AdoPostgreSqlStore(connection, tableName);
}

public sealed class AdoMySqlDeadLetterStoreGuardTests : SqlDeadLetterStoreGuardTests
{
    protected override System.Data.IDbConnection CreateConnection() => new MySqlConnection();

    protected override IDeadLetterStore Construct(System.Data.IDbConnection connection, string tableName)
        => new AdoMySqlStore(connection, tableName);
}

public sealed class DapperSqlServerDeadLetterStoreGuardTests : SqlDeadLetterStoreGuardTests
{
    protected override System.Data.IDbConnection CreateConnection() => new SqlConnection();

    protected override IDeadLetterStore Construct(System.Data.IDbConnection connection, string tableName)
        => new DapperSqlServerStore(connection, tableName);
}

public sealed class DapperPostgreSqlDeadLetterStoreGuardTests : SqlDeadLetterStoreGuardTests
{
    protected override System.Data.IDbConnection CreateConnection() => new NpgsqlConnection();

    protected override IDeadLetterStore Construct(System.Data.IDbConnection connection, string tableName)
        => new DapperPostgreSqlStore(connection, tableName);
}

public sealed class DapperMySqlDeadLetterStoreGuardTests : SqlDeadLetterStoreGuardTests
{
    protected override System.Data.IDbConnection CreateConnection() => new MySqlConnection();

    protected override IDeadLetterStore Construct(System.Data.IDbConnection connection, string tableName)
        => new DapperMySqlStore(connection, tableName);
}

public sealed class EntityFrameworkDeadLetterStoreGuardTests : DeadLetterStoreGuardTests
{
    protected override IDeadLetterStore CreateStore() => new EfStore(new DbContext(new DbContextOptions<DbContext>()));

    [Fact]
    public void Constructor_NullDbContext_Throws()
        => Should.Throw<ArgumentNullException>(() => new EfStore(null!)).ParamName.ShouldBe("dbContext");

    [Fact]
    public void Configuration_NullBuilder_Throws()
        => Should.Throw<ArgumentNullException>(() => new EfConfiguration(null).Configure(null!)).ParamName.ShouldBe("builder");
}

public sealed class MongoDbDeadLetterStoreGuardTests : DeadLetterStoreGuardTests
{
    protected override IDeadLetterStore CreateStore()
    {
        var client = Substitute.For<IMongoClient>();
        client.GetDatabase(Arg.Any<string>(), Arg.Any<MongoDatabaseSettings>()).Returns(Substitute.For<IMongoDatabase>());
        return new MongoStore(client, Options.Create(new EncinaMongoDbOptions()), NullLogger<MongoStore>.Instance);
    }

    [Fact]
    public void Constructor_NullClient_Throws()
        => Should.Throw<ArgumentNullException>(() => new MongoStore(null!, Options.Create(new EncinaMongoDbOptions()), NullLogger<MongoStore>.Instance))
            .ParamName.ShouldBe("mongoClient");

    [Fact]
    public void Constructor_NullOptions_Throws()
        => Should.Throw<ArgumentNullException>(() => new MongoStore(Substitute.For<IMongoClient>(), null!, NullLogger<MongoStore>.Instance))
            .ParamName.ShouldBe("options");

    [Fact]
    public void Constructor_NullLogger_Throws()
        => Should.Throw<ArgumentNullException>(() => new MongoStore(Substitute.For<IMongoClient>(), Options.Create(new EncinaMongoDbOptions()), null!))
            .ParamName.ShouldBe("logger");
}

/// <summary>The dead letter health check rejects a null store and answers for a healthy empty queue.</summary>
public sealed class DeadLetterHealthCheckGuardTests
{
    [Fact]
    public void Constructor_NullStore_ThrowsArgumentNullException()
        => Should.Throw<ArgumentNullException>(() => new DeadLetterHealthCheck(null!));

    [Fact]
    public async Task CheckHealthAsync_EmptyQueue_IsHealthy()
    {
        var store = Substitute.For<IDeadLetterStore>();
        store.GetCountAsync(Arg.Any<DeadLetterFilter?>(), Arg.Any<CancellationToken>())
            .Returns(LanguageExt.Prelude.Right<EncinaError, int>(0));
        store.GetMessagesAsync(Arg.Any<DeadLetterFilter?>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(LanguageExt.Prelude.Right<EncinaError, IEnumerable<IDeadLetterMessage>>(Array.Empty<IDeadLetterMessage>()));
        var check = new DeadLetterHealthCheck(store);

        var result = await check.CheckHealthAsync();

        result.Status.ShouldBe(HealthStatus.Healthy);
    }
}

/// <summary>Every provider factory rejects a null <see cref="DeadLetterData"/>.</summary>
public sealed class DeadLetterMessageFactoryGuardTests
{
    public static TheoryData<string, IDeadLetterMessageFactory> Factories => new()
    {
        { "ADO.SqlServer", new AdoSqlServerFactory() },
        { "ADO.PostgreSQL", new AdoPostgreSqlFactory() },
        { "ADO.MySQL", new AdoMySqlFactory() },
        { "Dapper.SqlServer", new DapperSqlServerFactory() },
        { "Dapper.PostgreSQL", new DapperPostgreSqlFactory() },
        { "Dapper.MySQL", new DapperMySqlFactory() },
        { "EntityFrameworkCore", new EfFactory() },
        { "MongoDB", new MongoFactory() }
    };

    [Theory]
    [MemberData(nameof(Factories))]
    public void Create_NullData_ThrowsArgumentNullException(string provider, IDeadLetterMessageFactory factory)
    {
        provider.ShouldNotBeNullOrEmpty();
        Should.Throw<ArgumentNullException>(() => factory.Create(null!)).ParamName.ShouldBe("data");
    }

    [Theory]
    [MemberData(nameof(Factories))]
    public void Create_ValidData_BuildsAMessageWithTheSameIdentity(string provider, IDeadLetterMessageFactory factory)
    {
        provider.ShouldNotBeNullOrEmpty();
        var data = DeadLetterStoreGuardTests.SampleData();

        var message = factory.Create(data);

        message.Id.ShouldBe(data.Id);
        message.SourceMessageId.ShouldBe(data.SourceMessageId);
        message.IsReplayed.ShouldBeFalse();
    }
}
