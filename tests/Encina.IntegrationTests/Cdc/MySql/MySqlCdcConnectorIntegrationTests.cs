using System.Text.Json;
using Encina.Cdc;
using Encina.Cdc.Abstractions;
using Encina.Cdc.MySql;
using LanguageExt;
using Microsoft.Extensions.Logging.Abstractions;
using MySqlConnector;
using NSubstitute;
using Shouldly;

namespace Encina.IntegrationTests.Cdc.MySql;

/// <summary>
/// Integration tests for <see cref="MySqlCdcConnector"/> and <see cref="MySqlBinlogStatusClient"/> against
/// real MySQL 8.4 (LTS) and 9.x servers with the binary log in ROW format and GTIDs enabled, shared
/// through the <c>CDC-MySQL</c> collection. They prove the position read (<c>SHOW BINARY LOG STATUS</c>,
/// which replaced the removed <c>SHOW MASTER STATUS</c>) and the MySqlCdc streaming path on 8.4+ (#2859).
/// </summary>
[Collection("CDC-MySQL")]
[Trait("Category", "Integration")]
[Trait("Database", "MySQL")]
[Trait("Feature", "CDC")]
public sealed class MySqlCdcConnectorIntegrationTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(90);

    // Each replication client needs a server id that is unique on the server (MySqlCdcOptions.ServerId).
    private static long _nextServerId = 1000;

    private readonly MySqlCdcFixture _fixture;

    public MySqlCdcConnectorIntegrationTests(MySqlCdcFixture fixture)
    {
        _fixture = fixture;
    }

    public static TheoryData<string> Servers => new() { MySqlCdcFixture.Server84, MySqlCdcFixture.Server9 };

    private static async Task<Exception?> ObserveFaultAsync(Task task)
    {
        try
        {
            await task;
            return null;
        }
        catch (OperationCanceledException)
        {
            // Expected: the inserter stops when the stream is cancelled.
            return null;
        }
        catch (Exception ex)
        {
            return ex;
        }
    }

    private async Task<MySqlCdcConnector> CreateConnectorAsync(
        string serverKey,
        MySqlCdcReplicationTransportSecurity transport = MySqlCdcReplicationTransportSecurity.Unencrypted,
        string username = MySqlCdcFixture.ReplicationUser,
        string password = MySqlCdcFixture.ReplicationPassword,
        CdcPosition? savedPosition = null)
    {
        var server = await _fixture.GetServerAsync(serverKey);
        var options = new MySqlCdcOptions
        {
            ConnectionString = server.ConnectionString,
            Hostname = server.Host,
            Port = server.Port,
            Username = username,
            Password = password,
            ServerId = Interlocked.Increment(ref _nextServerId),
            AllowLocalEndpoints = true,
            ReplicationTransportSecurity = transport,
        };

        var store = Substitute.For<ICdcPositionStore>();
        store.GetPositionAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(
                Prelude.Right<EncinaError, Option<CdcPosition>>(Prelude.Optional(savedPosition))));

        return new MySqlCdcConnector(
            options, store, NullLogger<MySqlCdcConnector>.Instance, new MySqlBinlogStatusClient(options));
    }

    private static MySqlCdcPosition ShouldBePosition(Either<EncinaError, CdcPosition> result)
    {
        result.IsRight.ShouldBeTrue(
            result.Match(_ => string.Empty, Left: e => e.Exception.Match(x => x.ToString(), () => e.Message)));
        return result.Match(p => p, Left: _ => throw new InvalidOperationException("Expected Right"))
            .ShouldBeOfType<MySqlCdcPosition>();
    }

    [Theory]
    [MemberData(nameof(Servers))]
    public async Task GetCurrentPositionAsync_RealServer_ReturnsBinlogFileAndPosition(string serverKey)
    {
        var connector = await CreateConnectorAsync(serverKey);

        var result = await connector.GetCurrentPositionAsync(TestContext.Current.CancellationToken);

        var position = ShouldBePosition(result);
        position.BinlogFileName.ShouldNotBeNullOrWhiteSpace();
        position.BinlogFileName.ShouldStartWith("mysql-bin.");
        position.BinlogPosition.ShouldBeGreaterThan(0);
    }

    [Theory]
    [MemberData(nameof(Servers))]
    public async Task GetCurrentPositionAsync_AfterCommittedDml_PositionAdvances(string serverKey)
    {
        var ct = TestContext.Current.CancellationToken;
        await _fixture.ResetAsync(serverKey, ct);
        var connector = await CreateConnectorAsync(serverKey);
        var before = ShouldBePosition(await connector.GetCurrentPositionAsync(ct));

        await _fixture.ExecuteAsync(serverKey, "INSERT INTO cdc_orders (id, name) VALUES (1, 'advance')", ct);

        var after = ShouldBePosition(await connector.GetCurrentPositionAsync(ct));
        after.CompareTo(before).ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task GetCurrentPositionAsync_BinaryLoggingDisabled_ReturnsLeft()
    {
        var connector = await CreateConnectorAsync(MySqlCdcFixture.ServerNoBinlog);

        var result = await connector.GetCurrentPositionAsync(TestContext.Current.CancellationToken);

        result.IsLeft.ShouldBeTrue();
        result.Match(
            _ => string.Empty,
            Left: e => e.Message).ShouldContain("Binary logging is not enabled");
    }

    [Theory]
    [MemberData(nameof(Servers))]
    public async Task StreamChangesAsync_RealServer_StreamsInsertedRow(string serverKey)
    {
        var ct = TestContext.Current.CancellationToken;
        await _fixture.ResetAsync(serverKey, ct);
        var current = ShouldBePosition(await (await CreateConnectorAsync(serverKey)).GetCurrentPositionAsync(ct));
        var connector = await CreateConnectorAsync(serverKey, savedPosition: current);

        var received = await ReceiveFirstInsertAsync(connector, serverKey, () => Task.CompletedTask);

        received.TableName.ShouldBe($"{MySqlCdcFixture.DatabaseName}.cdc_orders");
        received.Operation.ShouldBe(ChangeOperation.Insert);
        received.Before.ShouldBeNull();
        var after = received.After.ShouldBeOfType<JsonElement>();

        // MySqlCdc hands string columns over as byte[], which the connector serializes as base64.
        var name = Convert.FromBase64String(after.GetProperty("column_1").GetString()!);
        System.Text.Encoding.UTF8.GetString(name).ShouldStartWith("stream-");
    }

    public static TheoryData<string, MySqlCdcReplicationTransportSecurity> ServersAndTransports => new()
    {
        { MySqlCdcFixture.Server84, MySqlCdcReplicationTransportSecurity.EncryptedWithoutCertificateValidation },
        { MySqlCdcFixture.Server84, MySqlCdcReplicationTransportSecurity.Unencrypted },
        { MySqlCdcFixture.Server9, MySqlCdcReplicationTransportSecurity.EncryptedWithoutCertificateValidation },
        { MySqlCdcFixture.Server9, MySqlCdcReplicationTransportSecurity.Unencrypted },
    };

    [Theory]
    [MemberData(nameof(ServersAndTransports))]
    public async Task StreamChangesAsync_TransportChoice_ServerSeesTheChosenTransport(
        string serverKey,
        MySqlCdcReplicationTransportSecurity transport)
    {
        var ct = TestContext.Current.CancellationToken;
        await _fixture.ResetAsync(serverKey, ct);

        // A user of its own identifies the dump thread of this case among all the threads of the server.
        var username = $"cdc_{Guid.NewGuid():N}"[..32];
        const string password = MySqlCdcFixture.ReplicationPassword;
        await _fixture.ExecuteAsync(
            serverKey, $"CREATE USER '{username}'@'%' IDENTIFIED WITH caching_sha2_password BY '{password}'", ct);
        try
        {
            await _fixture.ExecuteAsync(
                serverKey, $"GRANT REPLICATION SLAVE, REPLICATION CLIENT, SELECT ON *.* TO '{username}'@'%'", ct);
            var connector = await CreateConnectorAsync(serverKey, transport, username, password);
            List<string>? tlsVersions = null;

            var received = await ReceiveFirstInsertAsync(
                connector,
                serverKey,
                async () => tlsVersions = await ReadDumpThreadTlsVersionsAsync(serverKey, username, ct));

            received.Operation.ShouldBe(ChangeOperation.Insert);
            var version = tlsVersions.ShouldNotBeNull().ShouldHaveSingleItem();
            if (transport == MySqlCdcReplicationTransportSecurity.Unencrypted)
            {
                version.ShouldBeEmpty();
            }
            else
            {
                version.ShouldStartWith("TLSv");
            }
        }
        finally
        {
            await _fixture.ExecuteAsync(serverKey, $"DROP USER IF EXISTS '{username}'@'%'", CancellationToken.None);
        }
    }

    /// <summary>Reads the TLS version of every binlog dump thread of <paramref name="username"/>.</summary>
    private async Task<List<string>> ReadDumpThreadTlsVersionsAsync(
        string serverKey,
        string username,
        CancellationToken cancellationToken)
    {
        var server = await _fixture.GetServerAsync(serverKey);
        await using var connection = new MySqlConnection(server.AdminConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT s.VARIABLE_VALUE FROM performance_schema.threads t " +
            "JOIN performance_schema.status_by_thread s " +
            "ON s.THREAD_ID = t.THREAD_ID AND s.VARIABLE_NAME = 'Ssl_version' " +
            "WHERE t.PROCESSLIST_USER = @user AND t.PROCESSLIST_COMMAND LIKE 'Binlog Dump%'";
        command.Parameters.AddWithValue("@user", username);

        var versions = new List<string>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            versions.Add(reader.GetString(0));
        }

        return versions;
    }

    /// <summary>
    /// Streams until the first insert event arrives, runs <paramref name="whileStreaming"/> with the stream
    /// still open and returns the event.
    /// </summary>
    private async Task<ChangeEvent> ReceiveFirstInsertAsync(
        MySqlCdcConnector connector,
        string serverKey,
        Func<Task> whileStreaming)
    {
        var ct = TestContext.Current.CancellationToken;
        using var timeout = new CancellationTokenSource(Timeout);
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token, ct);

        // The stream attaches asynchronously and starts at the end of the binlog, so keep inserting
        // rows until its first insert event arrives instead of sleeping for a guessed time.
        var inserter = Task.Run(async () =>
        {
            for (var id = 1; !cts.IsCancellationRequested; id++)
            {
                await _fixture.ExecuteAsync(
                    serverKey, $"INSERT INTO cdc_orders (id, name) VALUES ({id}, 'stream-{id}')", cts.Token);
                await Task.Delay(500, cts.Token);
            }
        }, CancellationToken.None);

        ChangeEvent? received = null;
        Exception? inserterFault = null;
        try
        {
            await foreach (var item in connector.StreamChangesAsync(cts.Token))
            {
                item.IsRight.ShouldBeTrue(
                    item.Match(_ => string.Empty, Left: e => e.Exception.Match(x => x.ToString(), () => e.Message)));
                received = item.Match(e => e, Left: _ => throw new InvalidOperationException("Expected Right"));
                await whileStreaming();
                break;
            }
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested && !ct.IsCancellationRequested)
        {
            // The connector filters cancellation out of its error handling, so the timeout surfaces as a
            // bare OperationCanceledException; the check below turns it into an explicit failure.
        }
        finally
        {
            await cts.CancelAsync();

            // Record an inserter fault instead of throwing it: a failure already in flight must win.
            inserterFault = await ObserveFaultAsync(inserter);
        }

        inserterFault.ShouldBeNull($"The row inserter failed, so no change event could arrive: {inserterFault}");
        received.ShouldNotBeNull($"No change event arrived within {Timeout.TotalSeconds:0} s.");
        return received;
    }
}
