using System.Data;
using System.Data.Common;
using Encina.Dapper.MySQL.TypeHandlers;
using Encina.Dapper.PostgreSQL.DeadLetter;
using Encina.Messaging.DeadLetter;
using Encina.Testing.Shouldly;
using Encina.UnitTests.Security.Audit.Relational;
using Encina.UnitTests.Support;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Time.Testing;
using static Encina.UnitTests.Messaging.DeadLetter.DeadLetterStoreAssertions;

namespace Encina.UnitTests.Dapper.PostgreSQL.DeadLetter;

/// <summary>
/// Unit tests for the Dapper PostgreSQL <see cref="DeadLetterStoreDapper"/> (#2879).
/// Argument checks are covered by the dead letter store guard tests.
/// </summary>
/// <remarks>
/// SQLite in-memory is only a relational stand-in that runs the statements the store shares with SQLite
/// (quoted identifiers, <c>LIMIT/OFFSET</c>, <c>ON CONFLICT DO NOTHING</c>); no provider claim is made.
/// Npgsql type mapping and <c>timestamptz</c> behaviour are covered by the integration tests.
/// </remarks>
[Collection(ProcessTimeZoneIsolation.Name)]
public sealed class DeadLetterStoreDapperTests : IAsyncDisposable
{
    private static readonly DateTime Start = new(2026, 11, 24, 10, 0, 0, DateTimeKind.Utc);

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(Start));

    public DeadLetterStoreDapperTests()
    {
        // SQLite returns GUID columns as text, which Dapper cannot map to Guid without a handler
        // (PostgreSQL returns a native uuid). The MySQL handler already parses text.
        GuidTypeHandler.EnsureRegistered();
    }

    public static IEnumerable<object[]> FailingOperations() =>
    [
        [(Func<DeadLetterStoreDapper, Task<string>>)(s => LeftCode(s.AddAsync(NewMessage()))), DeadLetterErrorCodes.StoreFailed],
        [(Func<DeadLetterStoreDapper, Task<string>>)(s => LeftCode(s.GetAsync(Guid.NewGuid()))), DeadLetterErrorCodes.GetFailed],
        [(Func<DeadLetterStoreDapper, Task<string>>)(s => LeftCode(s.GetCountAsync())), DeadLetterErrorCodes.QueryFailed],
        [(Func<DeadLetterStoreDapper, Task<string>>)(s => LeftCode(s.GetMessagesAsync())), DeadLetterErrorCodes.QueryFailed],
        [(Func<DeadLetterStoreDapper, Task<string>>)(s => LeftCode(s.TryClaimForReplayAsync(Guid.NewGuid(), Start))), DeadLetterErrorCodes.ClaimFailed],
        [(Func<DeadLetterStoreDapper, Task<string>>)(s => LeftCode(s.MarkAsReplayedAsync(Guid.NewGuid(), "ok"))), DeadLetterErrorCodes.MarkReplayedFailed],
        [(Func<DeadLetterStoreDapper, Task<string>>)(s => LeftCode(s.DeleteAsync(Guid.NewGuid()))), DeadLetterErrorCodes.DeleteFailed],
        [(Func<DeadLetterStoreDapper, Task<string>>)(s => LeftCode(s.DeleteManyAsync(new DeadLetterFilter()))), DeadLetterErrorCodes.DeleteFailed],
        [(Func<DeadLetterStoreDapper, Task<string>>)(s => LeftCode(s.DeleteExpiredAsync())), DeadLetterErrorCodes.CleanupFailed],
    ];

    public async ValueTask DisposeAsync() => await _connection.DisposeAsync();

    private async Task<DeadLetterStoreDapper> CreateStoreAsync()
    {
        await _connection.OpenAsync();
        await using var command = _connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE DeadLetterMessages (
                Id TEXT PRIMARY KEY, RequestType TEXT NOT NULL, RequestContent TEXT NOT NULL, ErrorCode TEXT NOT NULL,
                ExceptionType TEXT NULL, ExceptionStackTrace TEXT NULL, CorrelationId TEXT NULL,
                SourcePattern TEXT NOT NULL, SourceMessageId TEXT NOT NULL, TenantId TEXT NULL,
                TotalRetryAttempts INTEGER NOT NULL, FirstFailedAtUtc TEXT NOT NULL, DeadLetteredAtUtc TEXT NOT NULL,
                ExpiresAtUtc TEXT NULL, ReplayClaimedAtUtc TEXT NULL, ReplayedAtUtc TEXT NULL, ReplayResult TEXT NULL,
                UNIQUE (SourcePattern, SourceMessageId));
            """;
        await command.ExecuteNonQueryAsync();
        return new DeadLetterStoreDapper(_connection, timeProvider: _clock);
    }

    private static DeadLetterMessage NewMessage(
        string sourceMessageId = "src-1",
        DateTime? expiresAtUtc = null,
        DateTime? deadLetteredAtUtc = null) => new()
        {
            Id = Guid.NewGuid(),
            RequestType = "Orders.PlaceOrder",
            RequestContent = "{}",
            ErrorCode = "orders.failed",
            ExceptionType = "System.InvalidOperationException",
            CorrelationId = "corr-1",
            SourcePattern = "outbox",
            SourceMessageId = sourceMessageId,
            TenantId = "tenant-1",
            TotalRetryAttempts = 3,
            FirstFailedAtUtc = Start.AddHours(-2),
            DeadLetteredAtUtc = deadLetteredAtUtc ?? Start.AddHours(-1),
            ExpiresAtUtc = expiresAtUtc
        };

    private static DbConnection FailingOpenConnection()
    {
        var connection = Substitute.For<DbConnection>();
        connection.OpenAsync(Arg.Any<CancellationToken>()).Returns(Task.FromException(new InvalidOperationException("boom")));
        return connection;
    }

    #region Failures

    [Theory]
    [MemberData(nameof(FailingOperations))]
    public async Task Operation_ConnectionFailsToOpen_ReturnsItsErrorCode(Func<DeadLetterStoreDapper, Task<string>> operation, string expectedCode)
    {
        var store = new DeadLetterStoreDapper(FailingOpenConnection());

        (await operation(store)).ShouldBe(expectedCode);
    }

    [Fact]
    public async Task GetAsync_CancelledOpen_PropagatesOperationCanceledException()
    {
        var connection = Substitute.For<DbConnection>();
        connection.OpenAsync(Arg.Any<CancellationToken>()).Returns(Task.FromCanceled(new CancellationToken(true)));
        var store = new DeadLetterStoreDapper(connection);

        await Should.ThrowAsync<OperationCanceledException>(() => store.GetAsync(Guid.NewGuid(), new CancellationToken(true)));
    }

    [Fact]
    public async Task ClosedConnection_IsOpenedByTheStoreBeforeTheFirstCommand()
    {
        await using var closed = new SqliteConnection("DataSource=:memory:");
        var store = new DeadLetterStoreDapper(closed, timeProvider: _clock);

        // A fresh in-memory database has no table, so the query fails, but only after OpenAsync ran.
        (await store.GetCountAsync()).ShouldBeErrorWithCode(DeadLetterErrorCodes.QueryFailed);
        closed.State.ShouldBe(ConnectionState.Open);
    }

    #endregion

    #region Add, get, page, count

    [Fact]
    public async Task AddAsync_NewMessage_IsInsertedAndReadBackAsUtc()
    {
        var store = await CreateStoreAsync();
        var message = NewMessage(expiresAtUtc: Start.AddDays(1));

        (await store.AddAsync(message)).ShouldBeRight().ShouldBeTrue();

        var stored = Stored(await store.GetAsync(message.Id));
        stored.SourceMessageId.ShouldBe("src-1");
        stored.FirstFailedAtUtc.Kind.ShouldBe(DateTimeKind.Utc);
        stored.DeadLetteredAtUtc.ShouldBe(Start.AddHours(-1));
        stored.ExpiresAtUtc.ShouldBe(Start.AddDays(1));
        stored.ExpiresAtUtc!.Value.Kind.ShouldBe(DateTimeKind.Utc);
        stored.ReplayedAtUtc.ShouldBeNull();
    }

    [Fact]
    public async Task AddAsync_DuplicateSource_ReturnsFalseWithoutAnError()
    {
        var store = await CreateStoreAsync();
        await store.AddAsync(NewMessage());

        (await store.AddAsync(NewMessage())).ShouldBeRight().ShouldBeFalse();
        (await store.GetCountAsync()).ShouldBeRight().ShouldBe(1);
    }

    [Fact]
    public async Task AddAsync_LocalAndUnspecifiedInstants_AreBoundAsTheSameUtcInstant()
    {
        // On a UTC machine (CI) a local instant equals its UTC one, so the process zone is moved off UTC.
        using var zone = new ProcessTimeZoneOverride();
        ProcessTimeZoneOverride.SkipWhenLocalIsUtc(Start);
        var connection = new RecordingDbConnection();
        var store = new DeadLetterStoreDapper(connection, timeProvider: _clock);
        var local = NewMessage("local");
        local.FirstFailedAtUtc = Start.ToLocalTime();
        var unspecified = NewMessage("unspecified");
        unspecified.FirstFailedAtUtc = DateTime.SpecifyKind(Start, DateTimeKind.Unspecified);

        await store.AddAsync(local);
        await store.AddAsync(unspecified);

        var bound = connection.BoundParameters.Where(p => p.Name == "FirstFailedAtUtc").Select(p => (DateTime)p.Value!).ToList();
        bound.ShouldBe([Start, Start]);
        bound.ShouldAllBe(instant => instant.Kind == DateTimeKind.Utc);
    }

    // SQLite accepts the name quoted or not, so the quoting is asserted on the SQL a recording connection receives.
    [Theory]
    [InlineData("DeadLetterMessages", "\"DeadLetterMessages\"")]
    [InlineData("messaging.DeadLetters", "\"messaging\".\"DeadLetters\"")]
    [InlineData("[messaging].[DeadLetters]", "\"messaging\".\"DeadLetters\"")]
    [InlineData("messaging.[DeadLetters]", "\"messaging\".\"DeadLetters\"")]
    public async Task Statements_TableName_QuotesEveryPart(string tableName, string quoted)
    {
        var connection = new RecordingDbConnection();
        var store = new DeadLetterStoreDapper(connection, tableName);

        (await store.AddAsync(NewMessage())).ShouldBeRight();
        (await store.GetAsync(Guid.NewGuid())).ShouldBeRight();
        (await store.DeleteAsync(Guid.NewGuid())).ShouldBeRight();

        connection.Executed.Count.ShouldBe(3);
        connection.Executed[0].CommandText.ShouldStartWith($"INSERT INTO {quoted} (\"Id\", ");
        connection.Executed[1].CommandText.ShouldEndWith($" FROM {quoted} WHERE \"Id\" = @Id");
        connection.Executed[2].CommandText.ShouldBe($"DELETE FROM {quoted} WHERE \"Id\" = @Id");
    }

    [Fact]
    public async Task GetAsync_UnknownId_ReturnsNone()
    {
        var store = await CreateStoreAsync();

        (await store.GetAsync(Guid.NewGuid())).ShouldBeRight().IsNone.ShouldBeTrue();
    }

    [Theory]
    [InlineData(false, new[] { "a", "b", "c" })]
    [InlineData(true, new[] { "c", "b", "a" })]
    public async Task GetMessagesAsync_OrdersByDeadLetteredAtAndPages(bool newestFirst, string[] expectedOrder)
    {
        var store = await CreateStoreAsync();
        await store.AddAsync(NewMessage("b", deadLetteredAtUtc: Start.AddMinutes(-20)));
        await store.AddAsync(NewMessage("c", deadLetteredAtUtc: Start.AddMinutes(-10)));
        await store.AddAsync(NewMessage("a", deadLetteredAtUtc: Start.AddMinutes(-30)));

        var all = (await store.GetMessagesAsync(newestFirst: newestFirst)).ShouldBeRight();
        var page = (await store.GetMessagesAsync(null, 1, 1, newestFirst)).ShouldBeRight();

        all.Select(m => m.SourceMessageId).ShouldBe(expectedOrder);
        page.Select(m => m.SourceMessageId).ShouldBe(["b"]);
    }

    [Fact]
    public async Task GetCountAsync_WithEveryFilterField_CountsOnlyTheMatchingMessage()
    {
        var store = await CreateStoreAsync();
        await store.AddAsync(NewMessage("a", expiresAtUtc: Start.AddDays(1)));
        await store.AddAsync(NewMessage("b"));
        var filter = new DeadLetterFilter
        {
            SourcePattern = "outbox",
            RequestType = "Orders.PlaceOrder",
            ErrorCode = "orders.failed",
            CorrelationId = "corr-1",
            TenantId = "tenant-1",
            SourceMessageId = "a",
            ExcludeReplayed = true,
            DeadLetteredAfterUtc = Start.AddHours(-2),
            DeadLetteredBeforeUtc = Start,
            ExpiresAtOrBeforeUtc = Start.AddDays(2)
        };

        (await store.GetCountAsync()).ShouldBeRight().ShouldBe(2);
        (await store.GetCountAsync(filter)).ShouldBeRight().ShouldBe(1);
    }

    #endregion

    #region Replay, delete, expiry

    [Fact]
    public async Task TryClaimForReplayAsync_ClaimsAtTheClockTimeAndHoldsUntilTheClaimExpires()
    {
        var store = await CreateStoreAsync();
        var message = NewMessage();
        await store.AddAsync(message);

        (await store.TryClaimForReplayAsync(message.Id, Start.AddMinutes(-5))).ShouldBeRight().ShouldBeTrue();
        Stored(await store.GetAsync(message.Id)).ReplayClaimedAtUtc.ShouldBe(Start);

        _clock.Advance(TimeSpan.FromMinutes(10));
        (await store.TryClaimForReplayAsync(message.Id, Start.AddMinutes(-5))).ShouldBeRight().ShouldBeFalse();
        (await store.TryClaimForReplayAsync(message.Id, Start.AddMinutes(5))).ShouldBeRight().ShouldBeTrue();
    }

    [Fact]
    public async Task MarkAsReplayedAsync_StampsTheClockTimeOnlyOnce()
    {
        var store = await CreateStoreAsync();
        var message = NewMessage();
        await store.AddAsync(message);
        _clock.Advance(TimeSpan.FromHours(1));

        (await store.MarkAsReplayedAsync(message.Id, "success")).ShouldBeRight().ShouldBeTrue();
        (await store.MarkAsReplayedAsync(message.Id, "again")).ShouldBeRight().ShouldBeFalse();

        var stored = Stored(await store.GetAsync(message.Id));
        stored.ReplayedAtUtc.ShouldBe(Start.AddHours(1));
        stored.ReplayResult.ShouldBe("success");
        (await store.GetCountAsync(new DeadLetterFilter { ExcludeReplayed = false })).ShouldBeRight().ShouldBe(1);
    }

    [Fact]
    public async Task DeleteAsync_ExistingMessage_DeletesItOnce()
    {
        var store = await CreateStoreAsync();
        var message = NewMessage();
        await store.AddAsync(message);

        (await store.DeleteAsync(message.Id)).ShouldBeRight().ShouldBeTrue();
        (await store.DeleteAsync(message.Id)).ShouldBeRight().ShouldBeFalse();
    }

    [Fact]
    public async Task DeleteManyAsync_FilterBySourceMessage_DeletesOnlyTheMatchingMessages()
    {
        var store = await CreateStoreAsync();
        await store.AddAsync(NewMessage("a"));
        await store.AddAsync(NewMessage("b"));

        (await store.DeleteManyAsync(new DeadLetterFilter { SourceMessageId = "a" })).ShouldBeRight().ShouldBe(1);
        (await store.GetCountAsync()).ShouldBeRight().ShouldBe(1);
    }

    [Fact]
    public async Task DeleteExpiredAsync_DeletesOnlyMessagesExpiredAtTheClockTime()
    {
        var store = await CreateStoreAsync();
        await store.AddAsync(NewMessage("expired", expiresAtUtc: Start.AddMinutes(30)));
        await store.AddAsync(NewMessage("later", expiresAtUtc: Start.AddDays(1)));
        await store.AddAsync(NewMessage("never"));

        (await store.DeleteExpiredAsync()).ShouldBeRight().ShouldBe(0);
        _clock.Advance(TimeSpan.FromHours(1));

        (await store.DeleteExpiredAsync()).ShouldBeRight().ShouldBe(1);
        (await store.GetCountAsync()).ShouldBeRight().ShouldBe(2);
    }

    [Fact]
    public async Task SaveChangesAsync_ReturnsUnit()
    {
        var store = await CreateStoreAsync();

        (await store.SaveChangesAsync()).IsRight.ShouldBeTrue();
    }

    #endregion
}
