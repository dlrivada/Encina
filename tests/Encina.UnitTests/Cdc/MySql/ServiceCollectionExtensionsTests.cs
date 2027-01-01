using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using Encina.Cdc;
using Encina.Cdc.Abstractions;
using Encina.Cdc.MySql;
using Encina.Cdc.MySql.Health;
using Encina.UnitTests.Validation.Endpoints;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using MySqlCdc.Events;
using NSubstitute;
using Shouldly;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.Cdc.MySql;

/// <summary>
/// Unit tests for MySQL CDC <see cref="ServiceCollectionExtensions"/>.
/// </summary>
public sealed class ServiceCollectionExtensionsTests
{
    private sealed class CustomBinlogStatusClient : IMySqlBinlogStatusClient
    {
        public Task<(string File, long Position)?> GetBinlogStatusAsync(CancellationToken cancellationToken) =>
            Task.FromResult<(string File, long Position)?>(null);
    }

    private static void Valid(MySqlCdcOptions options)
    {
        options.Hostname = "mysql.example.com";
        options.ConnectionString = "Server=mysql.example.com;Database=app";
        options.ReplicationTransportSecurity = MySqlCdcReplicationTransportSecurity.Unencrypted;
    }

    private static void ValidLocal(MySqlCdcOptions options)
    {
        options.ConnectionString = "Server=localhost";
        options.AllowLocalEndpoints = true;
        options.ReplicationTransportSecurity = MySqlCdcReplicationTransportSecurity.Unencrypted;
    }

    #region Null Guards

    [Fact]
    public void AddEncinaCdcMySql_NullServices_ThrowsArgumentNullException()
    {
        IServiceCollection services = null!;

        Should.Throw<ArgumentNullException>(() =>
            services.AddEncinaCdcMySql(Valid));
    }

    [Fact]
    public void AddEncinaCdcMySql_NullConfigure_ThrowsArgumentNullException()
    {
        var services = new ServiceCollection();

        Should.Throw<ArgumentNullException>(() =>
            services.AddEncinaCdcMySql(null!));
    }

    #endregion

    #region Service Registrations

    [Fact]
    public void AddEncinaCdcMySql_RegistersOptionsSingleton()
    {
        var services = new ServiceCollection();

        services.AddEncinaCdcMySql(Valid);

        services.ShouldContain(d =>
            d.ServiceType == typeof(MySqlCdcOptions) &&
            d.Lifetime == ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddEncinaCdcMySql_RegistersConnectorAsSingleton()
    {
        var services = new ServiceCollection();

        services.AddEncinaCdcMySql(Valid);

        services.ShouldContain(d =>
            d.ServiceType == typeof(ICdcConnector) &&
            d.Lifetime == ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddEncinaCdcMySql_RegistersBinlogStatusClientAsSingleton()
    {
        var services = new ServiceCollection();

        services.AddEncinaCdcMySql(Valid);

        services.ShouldContain(d =>
            d.ServiceType == typeof(IMySqlBinlogStatusClient) &&
            d.ImplementationType == typeof(MySqlBinlogStatusClient) &&
            d.Lifetime == ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddEncinaCdcMySql_ValidateOnBuild_ResolvesClientConnectorAndHealthCheck()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Substitute.For<ICdcPositionStore>());
        services.AddEncinaCdcMySql(Valid);

        using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        provider.GetRequiredService<IMySqlBinlogStatusClient>().ShouldBeOfType<MySqlBinlogStatusClient>();
        provider.GetRequiredService<ICdcConnector>().ShouldBeOfType<MySqlCdcConnector>();
        provider.GetRequiredService<MySqlCdcHealthCheck>().ShouldNotBeNull();
    }

    [Fact]
    public void AddEncinaCdcMySql_ApplicationClientRegistration_IsNotOverridden()
    {
        var services = new ServiceCollection();
        var custom = new CustomBinlogStatusClient();
        services.AddSingleton<IMySqlBinlogStatusClient>(custom);

        services.AddEncinaCdcMySql(Valid);

        services.BuildServiceProvider().GetRequiredService<IMySqlBinlogStatusClient>().ShouldBeSameAs(custom);
    }

    [Fact]
    public void AddEncinaCdcMySql_RegistersHealthCheckAsSingleton()
    {
        var services = new ServiceCollection();

        services.AddEncinaCdcMySql(Valid);

        services.ShouldContain(d =>
            d.ServiceType == typeof(MySqlCdcHealthCheck) &&
            d.Lifetime == ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddEncinaCdcMySql_RegistersTimeProviderAsSingleton()
    {
        var services = new ServiceCollection();

        services.AddEncinaCdcMySql(Valid);

        services.ShouldContain(d =>
            d.ServiceType == typeof(TimeProvider) &&
            d.Lifetime == ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddEncinaCdcMySql_RegistersOptionsValidator()
    {
        var services = new ServiceCollection();

        services.AddEncinaCdcMySql(Valid);

        services.ShouldContain(d =>
            d.ServiceType == typeof(IValidateOptions<MySqlCdcOptions>) &&
            d.ImplementationType == typeof(MySqlCdcOptionsValidator));
    }

    [Fact]
    public void AddEncinaCdcMySql_ConfigureActionIsInvoked()
    {
        var services = new ServiceCollection();
        var configured = false;

        services.AddEncinaCdcMySql(o =>
        {
            Valid(o);
            configured = true;
        });

        configured.ShouldBeTrue();
    }

    [Fact]
    public void AddEncinaCdcMySql_ConfigureActionSetsOptions()
    {
        var services = new ServiceCollection();

        services.AddEncinaCdcMySql(o =>
        {
            Valid(o);
            o.Hostname = "db.example.com";
            o.Port = 3307;
            o.ServerId = 99;
        });

        var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<MySqlCdcOptions>();

        options.Hostname.ShouldBe("db.example.com");
        options.Port.ShouldBe(3307);
        options.ServerId.ShouldBe(99);
    }

    [Fact]
    public void AddEncinaCdcMySql_ReturnsSameServiceCollection()
    {
        var services = new ServiceCollection();

        var result = services.AddEncinaCdcMySql(Valid);

        result.ShouldBeSameAs(services);
    }

    [Fact]
    public void AddEncinaCdcMySql_DoesNotDuplicateConnectorOnSecondCall()
    {
        var services = new ServiceCollection();

        services.AddEncinaCdcMySql(Valid);
        services.AddEncinaCdcMySql(Valid);

        var connectorRegistrations = services
            .Where(d => d.ServiceType == typeof(ICdcConnector))
            .ToList();

        connectorRegistrations.Count.ShouldBe(1);
    }

    #endregion

    #region Endpoint Validation

    [Fact]
    public void AddEncinaCdcMySql_DefaultLocalhostHostname_ThrowsOptionsValidationException()
    {
        var services = new ServiceCollection();

        var ex = Should.Throw<OptionsValidationException>(() =>
            services.AddEncinaCdcMySql(o => o.ConnectionString = "Server=mysql.example.com"));

        ex.Message.ShouldContain("Hostname");
        ex.Message.ShouldContain("AllowLocalEndpoints");
    }

    [Fact]
    public void AddEncinaCdcMySql_LoopbackServerInConnectionString_ThrowsOptionsValidationException()
    {
        var services = new ServiceCollection();

        var ex = Should.Throw<OptionsValidationException>(() =>
            services.AddEncinaCdcMySql(o =>
            {
                Valid(o);
                o.ConnectionString = "Server=127.0.0.1;Password=secret-value";
            }));

        ex.Message.ShouldContain("ConnectionString");
        ex.Message.ShouldNotContain("secret-value");
    }

    [Fact]
    public void AddEncinaCdcMySql_LocalEndpointsAllowed_Registers()
    {
        var services = new ServiceCollection();

        services.AddEncinaCdcMySql(ValidLocal);

        services.ShouldContain(d => d.ServiceType == typeof(ICdcConnector));
    }

    [Fact]
    public void AddEncinaCdcMySql_NoReplicationTransportChoice_ThrowsOptionsValidationException()
    {
        var services = new ServiceCollection();

        var ex = Should.Throw<OptionsValidationException>(() =>
            services.AddEncinaCdcMySql(o =>
            {
                Valid(o);
                o.ReplicationTransportSecurity = null;
            }));

        ex.Message.ShouldContain("ReplicationTransportSecurity");
    }

    [Fact]
    public void AddEncinaCdcMySql_TransportChoiceRemovedLater_FailsValidationOnResolution()
    {
        var services = new ServiceCollection();
        services.AddEncinaCdcMySql(Valid);
        services.Configure<MySqlCdcOptions>(o => o.ReplicationTransportSecurity = null);
        using var provider = services.BuildServiceProvider();

        var ex = Should.Throw<OptionsValidationException>(() => provider.GetRequiredService<MySqlCdcOptions>());

        ex.Message.ShouldContain("ReplicationTransportSecurity");
    }

    [Theory]
    [InlineData(MySqlCdcReplicationTransportSecurity.EncryptedWithoutCertificateValidation, 12001, 12002)]
    [InlineData(MySqlCdcReplicationTransportSecurity.Unencrypted, 12002, 12001)]
    public async Task StreamChangesAsync_TransportChoice_WarnsOncePerConnector(
        MySqlCdcReplicationTransportSecurity choice,
        int expectedEventId,
        int otherEventId)
    {
        var logs = new CollectingLoggerProvider();
        using var provider = BuildProviderStoppingBeforeTheStream(logs, choice);
        var connector = provider.GetRequiredService<ICdcConnector>();

        await StreamUntilStoppedAsync(connector);
        await StreamUntilStoppedAsync(connector);

        logs.Count(expectedEventId, LogLevel.Warning).ShouldBe(1);
        logs.Count(otherEventId, LogLevel.Warning).ShouldBe(0);
        logs.Count(12000, LogLevel.Warning).ShouldBe(1, "the endpoint warning does not replace the transport one");
    }

    [Fact]
    public async Task StreamChangesAsync_ApplicationRegisteredOptions_WarnsForTheOptionsInUse()
    {
        var logs = new CollectingLoggerProvider();
        var registered = new MySqlCdcOptions
        {
            ReplicationTransportSecurity = MySqlCdcReplicationTransportSecurity.Unencrypted,
        };
        using var provider = BuildProviderStoppingBeforeTheStream(
            logs, MySqlCdcReplicationTransportSecurity.EncryptedWithoutCertificateValidation, registered);

        await StreamUntilStoppedAsync(provider.GetRequiredService<ICdcConnector>());
        _ = provider.GetRequiredService<IOptions<MySqlCdcOptions>>().Value;

        logs.Count(12002, LogLevel.Warning).ShouldBe(1);
        logs.Count(12001, LogLevel.Warning).ShouldBe(0);
    }

    // The position store throws, so a stream ends after the warning and before any connection.
    private static ServiceProvider BuildProviderStoppingBeforeTheStream(
        CollectingLoggerProvider logs,
        MySqlCdcReplicationTransportSecurity configured,
        MySqlCdcOptions? registered = null)
    {
        var store = Substitute.For<ICdcPositionStore>();
        store.GetPositionAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<Either<EncinaError, Option<CdcPosition>>>(
                new InvalidOperationException("stop before connecting")));
        var services = new ServiceCollection();
        services.AddLogging(b => b.AddProvider(logs));
        services.AddSingleton(store);
        if (registered is not null)
        {
            services.AddSingleton(registered);
        }

        services.AddEncinaCdcMySql(o =>
        {
            ValidLocal(o);
            o.ReplicationTransportSecurity = configured;
        });
        return services.BuildServiceProvider();
    }

    private static async Task StreamUntilStoppedAsync(ICdcConnector connector) =>
        await Should.ThrowAsync<InvalidOperationException>(async () =>
        {
            await foreach (var _ in connector.StreamChangesAsync(TestContext.Current.CancellationToken))
            {
                // The store stops the stream before the first change.
            }
        });

    [Fact]
    public async Task StreamChangesAsync_EncryptedChoiceAndServerWithoutTls_FailsBeforeSendingAnything()
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var store = Substitute.For<ICdcPositionStore>();
        store.GetPositionAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Right<EncinaError, Option<CdcPosition>>(
                Some<CdcPosition>(new MySqlCdcPosition("mysql-bin.000001", 4)))));
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(store);
        services.AddEncinaCdcMySql(o =>
        {
            ValidLocal(o);
            o.Hostname = "127.0.0.1";
            o.Port = ((IPEndPoint)listener.LocalEndpoint).Port;
            o.ReplicationTransportSecurity = MySqlCdcReplicationTransportSecurity.EncryptedWithoutCertificateValidation;
        });
        using var provider = services.BuildServiceProvider();
        await using var stream = provider.GetRequiredService<ICdcConnector>()
            .StreamChangesAsync(timeout.Token)
            .GetAsyncEnumerator(timeout.Token);

        var moving = stream.MoveNextAsync().AsTask();
        using var peer = await listener.AcceptTcpClientAsync(timeout.Token);
        await peer.GetStream().WriteAsync(HandshakeWithoutTls(), timeout.Token);

        var failure = await Should.ThrowAsync<InvalidOperationException>(() => moving);
        failure.Message.ShouldContain("SSL");
        peer.Available.ShouldBe(0, "no authentication packet may be sent to a server without TLS");
    }

    /// <summary>A protocol version 10 greeting whose capabilities do not include <c>CLIENT_SSL</c>.</summary>
    private static byte[] HandshakeWithoutTls()
    {
        byte[] payload =
        [
            10, .. "8.4.0\0"u8, // protocol version, server version
            1, 0, 0, 0, // connection id
            .. "12345678"u8, 0, // scramble, first part
            0x01, 0x82, // capabilities, lower: long password, protocol 41, secure connection
            255, 2, 0, // character set, status
            0x08, 0x00, // capabilities, upper: plugin authentication
            21, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, // scramble length, reserved
            .. "123456789012\0"u8, // scramble, second part
            .. "caching_sha2_password\0"u8,
        ];

        return [(byte)payload.Length, 0, 0, 0, .. payload];
    }

    [Fact]
    public async Task StreamChangesAsync_ApplicationRegisteredOptionsWithoutTransportChoice_YieldsLeft()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Substitute.For<ICdcPositionStore>());
        services.AddSingleton(new MySqlCdcOptions());
        services.AddEncinaCdcMySql(Valid);
        using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        var connector = provider.GetRequiredService<ICdcConnector>();

        var items = new List<string>();
        await foreach (var item in connector.StreamChangesAsync(TestContext.Current.CancellationToken))
        {
            items.Add(item.Match(_ => "change", Left: e => e.Message));
        }

        items.ShouldHaveSingleItem().ShouldContain("ReplicationTransportSecurity");
    }

    [Fact]
    public void AddEncinaCdcMySql_ValidOptions_ProviderBuildsWithValidateOnBuildAndScopes()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Substitute.For<ICdcPositionStore>());
        services.AddEncinaCdcMySql(Valid);

        using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        provider.GetRequiredService<ICdcConnector>().ShouldNotBeNull();
        provider.GetRequiredService<IOptions<MySqlCdcOptions>>().Value.Hostname.ShouldBe("mysql.example.com");
    }

    [Fact]
    public void AddEncinaCdcMySql_LocalEndpointsAllowed_LogsWarningOnceAtResolution()
    {
        var logger = new CollectingLoggerProvider();
        var services = new ServiceCollection();
        services.AddLogging(b => b.AddProvider(logger));
        services.AddEncinaCdcMySql(ValidLocal);

        using var provider = services.BuildServiceProvider();
        _ = provider.GetRequiredService<IOptions<MySqlCdcOptions>>().Value;
        _ = provider.GetRequiredService<IOptionsMonitor<MySqlCdcOptions>>().CurrentValue;

        logger.Count(12000, LogLevel.Warning).ShouldBe(1);
    }

    #endregion
}

/// <summary>
/// Unit tests for the mapping of binary log events to change events in <see cref="MySqlCdcConnector"/>,
/// driven with event instances built in memory.
/// </summary>
public sealed class MySqlCdcConnectorBinlogEventTests
{
    private const long TableId = 42;

    private static readonly DateTimeOffset Now = new(2026, 12, 23, 10, 0, 0, TimeSpan.Zero);

    private sealed class UnusedBinlogStatusClient : IMySqlBinlogStatusClient
    {
        public Task<(string File, long Position)?> GetBinlogStatusAsync(CancellationToken cancellationToken) =>
            throw new NotSupportedException("Event mapping does not read the binary log status.");
    }

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "ProcessBinlogEvent")]
    private static extern IEnumerable<Either<EncinaError, ChangeEvent>> ProcessBinlogEvent(
        MySqlCdcConnector connector,
        IBinlogEvent binlogEvent);

    private static MySqlCdcConnector CreateConnector(bool useGtid = false) =>
        new(
            new MySqlCdcOptions { UseGtid = useGtid },
            Substitute.For<ICdcPositionStore>(),
            NullLogger<MySqlCdcConnector>.Instance,
            new UnusedBinlogStatusClient(),
            new FakeTimeProvider(Now));

    private static TableMapEvent OrdersTableMap() =>
        new(TableId, "shop", "orders", [], [], [], null!);

    private static RowData Cells(params object?[] cells) => new(cells);

    private static List<ChangeEvent> Process(MySqlCdcConnector connector, IBinlogEvent binlogEvent) =>
        ProcessBinlogEvent(connector, binlogEvent)
            .Select(result => result.Match(e => e, error => throw new InvalidOperationException(error.Message)))
            .ToList();

    // The "column_0" names (#5230) and the "current" / "binlog" positions below describe what the
    // connector emits today; they are expected to change with it.

    [Fact]
    public void ProcessBinlogEvent_TableMap_ReturnsNoChanges()
    {
        Process(CreateConnector(), OrdersTableMap()).ShouldBeEmpty();
    }

    [Fact]
    public void ProcessBinlogEvent_WriteRows_ReturnsInsertWithTableFromTableMap()
    {
        var connector = CreateConnector();
        Process(connector, OrdersTableMap());

        var change = Process(connector, new WriteRowsEvent(TableId, 0, 1, [true], [Cells("new")]))
            .ShouldHaveSingleItem();

        change.TableName.ShouldBe("shop.orders");
        change.Operation.ShouldBe(ChangeOperation.Insert);
        change.Before.ShouldBeNull();
        change.After.ShouldNotBeNull().ToString().ShouldBe("{\"column_0\":\"new\"}");
        change.Metadata.SourceDatabase.ShouldBe("shop");
        change.Metadata.CapturedAtUtc.ShouldBe(Now.UtcDateTime);
    }

    [Fact]
    public void ProcessBinlogEvent_UpdateRows_ReturnsUpdateWithBeforeAndAfter()
    {
        var connector = CreateConnector(useGtid: true);
        Process(connector, OrdersTableMap());

        var update = new UpdateRowsEvent(
            TableId, 0, 1, [true], [true], [new UpdateRowData(Cells("old"), Cells("new"))]);

        var change = Process(connector, update).ShouldHaveSingleItem();

        change.TableName.ShouldBe("shop.orders");
        change.Operation.ShouldBe(ChangeOperation.Update);
        change.Before.ShouldNotBeNull().ToString().ShouldBe("{\"column_0\":\"old\"}");
        change.After.ShouldNotBeNull().ToString().ShouldBe("{\"column_0\":\"new\"}");
        change.Metadata.Position.ShouldBeOfType<MySqlCdcPosition>().GtidSet.ShouldBe("current");
    }

    [Fact]
    public void ProcessBinlogEvent_DeleteRowsForUnmappedTable_ReturnsDeleteWithPlaceholderName()
    {
        var change = Process(CreateConnector(), new DeleteRowsEvent(TableId, 0, 1, [true], [Cells("old")]))
            .ShouldHaveSingleItem();

        change.TableName.ShouldBe("unknown.table_42");
        change.Operation.ShouldBe(ChangeOperation.Delete);
        change.Before.ShouldNotBeNull().ToString().ShouldBe("{\"column_0\":\"old\"}");
        change.After.ShouldBeNull();
        change.Metadata.SourceDatabase.ShouldBeNull();
        change.Metadata.Position.ShouldBeOfType<MySqlCdcPosition>().BinlogFileName.ShouldBe("binlog");
    }

    [Fact]
    public void ProcessBinlogEvent_OtherEventType_ReturnsNoChanges()
    {
        Process(CreateConnector(), new XidEvent(7)).ShouldBeEmpty();
    }
}
