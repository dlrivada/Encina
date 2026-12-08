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
/// Argument rules every persistent <see cref="IDeadLetterStore"/> enforces before any I/O. The stores are
/// built over unopened connections, so a violation that reached the database would fail differently.
/// </summary>
public abstract class DeadLetterStoreGuardTests
{
    /// <summary>Creates the store under test; it must never touch its database in these tests.</summary>
    protected abstract IDeadLetterStore CreateStore();

    [Fact]
    public async Task AddAsync_NullMessage_ThrowsArgumentNullException()
        => await Should.ThrowAsync<ArgumentNullException>(() => CreateStore().AddAsync(null!));

    [Fact]
    public async Task GetAsync_EmptyId_ThrowsArgumentException()
        => await Should.ThrowAsync<ArgumentException>(() => CreateStore().GetAsync(Guid.Empty));

    [Theory]
    [InlineData(-1, 10)]
    [InlineData(0, 0)]
    [InlineData(0, -5)]
    [InlineData(0, DeadLetterStoreLimits.MaxPageSize + 1)]
    public async Task GetMessagesAsync_SkipOrTakeOutOfRange_ThrowsArgumentOutOfRangeException(int skip, int take)
        => await Should.ThrowAsync<ArgumentOutOfRangeException>(() => CreateStore().GetMessagesAsync(null, skip, take));

    [Fact]
    public async Task TryClaimForReplayAsync_EmptyId_ThrowsArgumentException()
        => await Should.ThrowAsync<ArgumentException>(() => CreateStore().TryClaimForReplayAsync(Guid.Empty, DateTime.UtcNow));

    [Fact]
    public async Task MarkAsReplayedAsync_EmptyId_ThrowsArgumentException()
        => await Should.ThrowAsync<ArgumentException>(() => CreateStore().MarkAsReplayedAsync(Guid.Empty, "replay.succeeded"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task MarkAsReplayedAsync_BlankOutcome_ThrowsArgumentException(string? replayResult)
        => await Should.ThrowAsync<ArgumentException>(() => CreateStore().MarkAsReplayedAsync(Guid.NewGuid(), replayResult!));

    [Fact]
    public async Task DeleteAsync_EmptyId_ThrowsArgumentException()
        => await Should.ThrowAsync<ArgumentException>(() => CreateStore().DeleteAsync(Guid.Empty));

    [Fact]
    public async Task DeleteManyAsync_NullFilter_ThrowsArgumentNullException()
        => await Should.ThrowAsync<ArgumentNullException>(() => CreateStore().DeleteManyAsync(null!));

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

public sealed class AdoSqlServerDeadLetterStoreGuardTests : DeadLetterStoreGuardTests
{
    protected override IDeadLetterStore CreateStore() => new AdoSqlServerStore(new SqlConnection());

    [Fact]
    public void Constructor_NullConnection_Throws() => Should.Throw<ArgumentNullException>(() => new AdoSqlServerStore(null!));

    [Fact]
    public void Constructor_NonDbConnection_Throws() => Should.Throw<ArgumentException>(() => new AdoSqlServerStore(Substitute.For<System.Data.IDbConnection>()));

    [Fact]
    public void Constructor_InvalidTableName_Throws() => Should.Throw<ArgumentException>(() => new AdoSqlServerStore(new SqlConnection(), "bad name; drop"));
}

public sealed class AdoPostgreSqlDeadLetterStoreGuardTests : DeadLetterStoreGuardTests
{
    protected override IDeadLetterStore CreateStore() => new AdoPostgreSqlStore(new NpgsqlConnection());

    [Fact]
    public void Constructor_NullConnection_Throws() => Should.Throw<ArgumentNullException>(() => new AdoPostgreSqlStore(null!));

    [Fact]
    public void Constructor_NonDbConnection_Throws() => Should.Throw<ArgumentException>(() => new AdoPostgreSqlStore(Substitute.For<System.Data.IDbConnection>()));

    [Fact]
    public void Constructor_InvalidTableName_Throws() => Should.Throw<ArgumentException>(() => new AdoPostgreSqlStore(new NpgsqlConnection(), "bad name; drop"));
}

public sealed class AdoMySqlDeadLetterStoreGuardTests : DeadLetterStoreGuardTests
{
    protected override IDeadLetterStore CreateStore() => new AdoMySqlStore(new MySqlConnection());

    [Fact]
    public void Constructor_NullConnection_Throws() => Should.Throw<ArgumentNullException>(() => new AdoMySqlStore(null!));

    [Fact]
    public void Constructor_NonDbConnection_Throws() => Should.Throw<ArgumentException>(() => new AdoMySqlStore(Substitute.For<System.Data.IDbConnection>()));

    [Fact]
    public void Constructor_InvalidTableName_Throws() => Should.Throw<ArgumentException>(() => new AdoMySqlStore(new MySqlConnection(), "bad name; drop"));
}

/// <summary>
/// The Dapper stores additionally pin the <see cref="ArgumentException.ParamName"/> of every argument check.
/// </summary>
public abstract class DapperDeadLetterStoreGuardTestsBase : DeadLetterStoreGuardTests
{
    /// <summary>Builds the provider's store with the given constructor arguments.</summary>
    protected abstract IDeadLetterStore Construct(System.Data.IDbConnection connection, string tableName);

    /// <summary>An unopened connection of the provider.</summary>
    protected abstract System.Data.IDbConnection CreateConnection();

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

    [Fact]
    public async Task AddAsync_NullMessage_NamesTheMessageParameter()
        => (await Should.ThrowAsync<ArgumentNullException>(() => CreateStore().AddAsync(null!))).ParamName.ShouldBe("message");

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task AddAsync_NullOrEmptySourceMessageId_NamesTheProperty(string? sourceMessageId)
    {
        var message = Substitute.For<IDeadLetterMessage>();
        message.SourceMessageId.Returns(sourceMessageId!);

        var exception = await Should.ThrowAsync<ArgumentException>(() => CreateStore().AddAsync(message));

        exception.ParamName.ShouldBe("message.SourceMessageId");
    }

    [Fact]
    public async Task Operations_EmptyMessageId_NameTheMessageIdParameter()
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
    public async Task GetMessagesAsync_SkipOrTakeOutOfRange_NamesTheParameter(int skip, int take, string paramName)
        => (await Should.ThrowAsync<ArgumentOutOfRangeException>(() => CreateStore().GetMessagesAsync(null, skip, take)))
            .ParamName.ShouldBe(paramName);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task MarkAsReplayedAsync_BlankOutcome_NamesTheReplayResultParameter(string? replayResult)
        => (await Should.ThrowAsync<ArgumentException>(() => CreateStore().MarkAsReplayedAsync(Guid.NewGuid(), replayResult!)))
            .ParamName.ShouldBe("replayResult");

    [Fact]
    public async Task DeleteManyAsync_NullFilter_NamesTheFilterParameter()
        => (await Should.ThrowAsync<ArgumentNullException>(() => CreateStore().DeleteManyAsync(null!))).ParamName.ShouldBe("filter");
}

public sealed class DapperSqlServerDeadLetterStoreGuardTests : DapperDeadLetterStoreGuardTestsBase
{
    protected override IDeadLetterStore CreateStore() => new DapperSqlServerStore(new SqlConnection());

    protected override System.Data.IDbConnection CreateConnection() => new SqlConnection();

    protected override IDeadLetterStore Construct(System.Data.IDbConnection connection, string tableName)
        => new DapperSqlServerStore(connection, tableName);
}

public sealed class DapperPostgreSqlDeadLetterStoreGuardTests : DapperDeadLetterStoreGuardTestsBase
{
    protected override IDeadLetterStore CreateStore() => new DapperPostgreSqlStore(new NpgsqlConnection());

    protected override System.Data.IDbConnection CreateConnection() => new NpgsqlConnection();

    protected override IDeadLetterStore Construct(System.Data.IDbConnection connection, string tableName)
        => new DapperPostgreSqlStore(connection, tableName);
}

public sealed class DapperMySqlDeadLetterStoreGuardTests : DapperDeadLetterStoreGuardTestsBase
{
    protected override IDeadLetterStore CreateStore() => new DapperMySqlStore(new MySqlConnection());

    protected override System.Data.IDbConnection CreateConnection() => new MySqlConnection();

    protected override IDeadLetterStore Construct(System.Data.IDbConnection connection, string tableName)
        => new DapperMySqlStore(connection, tableName);
}

public sealed class EntityFrameworkDeadLetterStoreGuardTests : DeadLetterStoreGuardTests
{
    protected override IDeadLetterStore CreateStore() => new EfStore(new DbContext(new DbContextOptions<DbContext>()));

    [Fact]
    public void Constructor_NullDbContext_Throws() => Should.Throw<ArgumentNullException>(() => new EfStore(null!));

    [Fact]
    public void Configuration_NullBuilder_Throws() => Should.Throw<ArgumentNullException>(() => new EfConfiguration(null).Configure(null!));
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
        => Should.Throw<ArgumentNullException>(() => new MongoStore(null!, Options.Create(new EncinaMongoDbOptions()), NullLogger<MongoStore>.Instance));

    [Fact]
    public void Constructor_NullOptions_Throws()
        => Should.Throw<ArgumentNullException>(() => new MongoStore(Substitute.For<IMongoClient>(), null!, NullLogger<MongoStore>.Instance));

    [Fact]
    public void Constructor_NullLogger_Throws()
        => Should.Throw<ArgumentNullException>(() => new MongoStore(Substitute.For<IMongoClient>(), Options.Create(new EncinaMongoDbOptions()), null!));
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
        Should.Throw<ArgumentNullException>(() => factory.Create(null!));
    }

    public static TheoryData<string, IDeadLetterMessageFactory> DapperFactories => new()
    {
        { "Dapper.SqlServer", new DapperSqlServerFactory() },
        { "Dapper.PostgreSQL", new DapperPostgreSqlFactory() },
        { "Dapper.MySQL", new DapperMySqlFactory() }
    };

    [Theory]
    [MemberData(nameof(DapperFactories))]
    public void Create_NullData_NamesTheDataParameter(string provider, IDeadLetterMessageFactory factory)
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
