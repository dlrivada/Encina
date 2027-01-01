using System.Text.Json;
using Encina.Cdc.MySql;
using Encina.UnitTests.Validation.Endpoints;
using Microsoft.Extensions.Logging;
using MySqlCdc.Constants;
using Shouldly;

namespace Encina.UnitTests.Cdc.MySql;

/// <summary>
/// Unit tests for <see cref="MySqlCdcOptionsValidator"/> (#852): Hostname and every server in the
/// connection string are validated.
/// </summary>
public sealed class MySqlCdcOptionsValidatorTests
{
    private static MySqlCdcOptions Options(
        string hostname,
        string connectionString,
        bool local = false,
        MySqlCdcReplicationTransportSecurity? transport = MySqlCdcReplicationTransportSecurity.Unencrypted) => new()
        {
            Hostname = hostname,
            ConnectionString = connectionString,
            AllowLocalEndpoints = local,
            ReplicationTransportSecurity = transport,
        };

    private static MySqlCdcOptions Remote(MySqlCdcReplicationTransportSecurity? transport) =>
        Options("mysql.example.com", "Server=mysql.example.com", transport: transport);

    [Theory]
    [InlineData("Server=mysql.example.com;Database=app")]
    [InlineData("Server=10.0.0.5;Port=3306")]
    [InlineData("Server=db1.example.com, db2.example.com;Database=app")]
    public void Validate_RemoteServers_Succeed(string connectionString)
    {
        new MySqlCdcOptionsValidator().Validate(null, Options("mysql.example.com", connectionString)).Succeeded.ShouldBeTrue();
    }

    [Theory]
    [InlineData("localhost")]
    [InlineData("127.0.0.1")]
    [InlineData("::1")]
    public void Validate_LoopbackHostname_Fails(string hostname)
    {
        var result = new MySqlCdcOptionsValidator().Validate(null, Options(hostname, "Server=mysql.example.com"));

        result.FailureMessage.ShouldStartWith("MySqlCdcOptions.Hostname");
        result.FailureMessage.ShouldContain("AllowLocalEndpoints");
    }

    [Theory]
    [InlineData("169.254.169.254", "metadata")]
    [InlineData("0.0.0.0", "unspecified")]
    [InlineData("", "must be configured")]
    [InlineData("db:3306", "valid host")]
    public void Validate_ForbiddenHostname_Fails(string hostname, string reason)
    {
        var result = new MySqlCdcOptionsValidator().Validate(null, Options(hostname, "Server=mysql.example.com", local: true));

        result.FailureMessage.ShouldStartWith("MySqlCdcOptions.Hostname");
        result.FailureMessage.ShouldContain(reason);
    }

    [Theory]
    [InlineData("Server=localhost;Password=topsecret", "loopback")]
    [InlineData("Server=mysql.example.com,127.0.0.1;Password=topsecret", "loopback")]
    [InlineData("Database=app;Password=topsecret", "loopback")] // MySqlConnector defaults to localhost
    [InlineData("Server=169.254.169.254;Password=topsecret", "metadata")]
    [InlineData("Server=/var/run/mysqld/mysqld.sock;Protocol=Unix;Password=topsecret", "local transport")]
    [InlineData("Server=.;Protocol=Pipe;Password=topsecret", "local transport")]
    [InlineData("Server=/var/run/mysqld/mysqld.sock;Password=topsecret", "local transport")]
    [InlineData("NotAKey=1;Password=topsecret", "not a valid MySQL connection string")]
    [InlineData("", "must be configured")]
    public void Validate_UnsafeConnectionString_FailsWithoutEchoingIt(string connectionString, string reason)
    {
        var result = new MySqlCdcOptionsValidator().Validate(null, Options("mysql.example.com", connectionString));

        result.Failed.ShouldBeTrue();
        result.FailureMessage.ShouldStartWith("MySqlCdcOptions.ConnectionString");
        result.FailureMessage.ShouldContain(reason);
        result.FailureMessage.ShouldNotContain("topsecret");
    }

    [Theory]
    [InlineData("Server=/var/run/mysqld/mysqld.sock;Protocol=Unix")]
    [InlineData("Server=/var/run/mysqld/mysqld.sock")]
    public void Validate_LocalTransportWithOptOut_Succeeds(string connectionString)
    {
        var options = Options("localhost", connectionString, local: true);

        new MySqlCdcOptionsValidator().Validate(null, options).Succeeded.ShouldBeTrue();
    }

    [Fact]
    public void Validate_LocalhostWithOptOut_SucceedsAndWarnsOnce()
    {
        var logs = new CollectingLoggerProvider();
        using var factory = LoggerFactory.Create(b => b.AddProvider(logs));
        var sut = new MySqlCdcOptionsValidator(factory.CreateLogger<MySqlCdcOptionsValidator>());
        var options = Options("localhost", "Server=localhost", local: true);

        sut.Validate(null, options).Succeeded.ShouldBeTrue();
        sut.Validate(null, options).Succeeded.ShouldBeTrue();

        logs.Count(12000, LogLevel.Warning).ShouldBe(1);
    }

    [Fact]
    public void Validate_NoReplicationTransportChoice_Fails()
    {
        var options = Options(
            "mysql.example.com",
            "Server=mysql.example.com;User=cdc;Password=topsecret",
            transport: null);
        options.Username = "replica-user";
        options.Password = "topsecret";

        var result = new MySqlCdcOptionsValidator().Validate(null, options);

        result.Failed.ShouldBeTrue();
        result.FailureMessage.ShouldStartWith("MySqlCdcOptions.ReplicationTransportSecurity");
        result.FailureMessage.ShouldContain("EncryptedWithoutCertificateValidation (TLS; the server certificate is not validated)");
        result.FailureMessage.ShouldContain("Unencrypted");
        result.FailureMessage.ShouldNotContain("mysql.example.com");
        result.FailureMessage.ShouldNotContain("replica-user");
        result.FailureMessage.ShouldNotContain("topsecret");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void Validate_UndefinedReplicationTransportChoice_Fails(int value)
    {
        var result = new MySqlCdcOptionsValidator()
            .Validate(null, Remote((MySqlCdcReplicationTransportSecurity)value));

        result.Failed.ShouldBeTrue();
        result.FailureMessage.ShouldStartWith("MySqlCdcOptions.ReplicationTransportSecurity has an undefined value");
        result.FailureMessage.ShouldNotContain("mysql.example.com");
    }

    [Theory]
    [InlineData(MySqlCdcReplicationTransportSecurity.EncryptedWithoutCertificateValidation, SslMode.Require)]
    [InlineData(MySqlCdcReplicationTransportSecurity.Unencrypted, SslMode.Disabled)]
    public void ToSslMode_DefinedChoice_MapsToTheClientMode(
        MySqlCdcReplicationTransportSecurity choice,
        SslMode expected)
    {
        MySqlCdcOptionsValidator.ToSslMode(choice).ShouldBe(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(3)]
    public void ToSslMode_NoValidChoice_ReturnsNull(int? value)
    {
        MySqlCdcOptionsValidator.ToSslMode((MySqlCdcReplicationTransportSecurity?)value).ShouldBeNull();
    }

    [Fact]
    public void Options_SerializedAndFormatted_ContainNeitherPasswordNorConnectionString()
    {
        var options = Remote(MySqlCdcReplicationTransportSecurity.EncryptedWithoutCertificateValidation);
        options.ConnectionString = "Server=mysql.example.com;Password=connection-secret";
        options.Password = "replication-secret";

        var serialized = JsonSerializer.Serialize(options);
        var formatted = options.ToString();

        foreach (var text in new[] { serialized, formatted })
        {
            text.ShouldNotContain("replication-secret");
            text.ShouldNotContain("connection-secret");
            text.ShouldNotContain(options.ConnectionString);
        }
    }

    [Fact]
    public void Validate_NullOptions_Throws()
    {
        Should.Throw<ArgumentNullException>(() => new MySqlCdcOptionsValidator().Validate(null, null!));
    }
}
