using System.Reflection;
using Encina.Cdc.Abstractions;
using Encina.Cdc.MySql;
using Microsoft.Extensions.Options;

namespace Encina.GuardTests.Cdc.MySql;

/// <summary>
/// Guard clause tests for the internal <c>MySqlCdcConnector</c>, <c>MySqlBinlogStatusClient</c> and
/// <c>MySqlCdcOptionsValidator</c>. The package does not expose internals to this project, so the real
/// constructors are invoked through reflection on the types of the production assembly.
/// </summary>
public sealed class MySqlCdcConnectorGuardTests
{
    private static readonly Assembly Package = typeof(MySqlCdcOptions).Assembly;

    private static ArgumentNullException? Construct(string typeName, params object?[] args)
    {
        var type = Package.GetType(typeName, throwOnError: true)!;
        try
        {
            Activator.CreateInstance(type, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, args, null);
            return null;
        }
        catch (TargetInvocationException ex) when (ex.InnerException is ArgumentNullException ane)
        {
            return ane;
        }
    }

    private static object ValidClient() =>
        Activator.CreateInstance(
            Package.GetType("Encina.Cdc.MySql.MySqlBinlogStatusClient", true)!,
            new MySqlCdcOptions())!;

    private static object?[] ConnectorArgs(
        object? options,
        object? store,
        object? logger,
        object? client) =>
        [options, store, logger, client, null];

    private static object?[] Valid() =>
        ConnectorArgs(
            new MySqlCdcOptions(),
            Substitute.For<ICdcPositionStore>(),
            CreateLogger(),
            ValidClient());

    private static object CreateLogger() =>
        Activator.CreateInstance(
            typeof(Microsoft.Extensions.Logging.Abstractions.NullLogger<>).MakeGenericType(
                Package.GetType("Encina.Cdc.MySql.MySqlCdcConnector", true)!))!;

    private const string ConnectorType = "Encina.Cdc.MySql.MySqlCdcConnector";

    [Fact]
    public void Connector_NullOptions_ShouldThrow()
    {
        var args = Valid();
        args[0] = null;
        Construct(ConnectorType, args)!.ParamName.ShouldBe("options");
    }

    [Fact]
    public void Connector_NullPositionStore_ShouldThrow()
    {
        var args = Valid();
        args[1] = null;
        Construct(ConnectorType, args)!.ParamName.ShouldBe("positionStore");
    }

    [Fact]
    public void Connector_NullLogger_ShouldThrow()
    {
        var args = Valid();
        args[2] = null;
        Construct(ConnectorType, args)!.ParamName.ShouldBe("logger");
    }

    [Fact]
    public void Connector_NullBinlogStatusClient_ShouldThrow()
    {
        var args = Valid();
        args[3] = null;
        Construct(ConnectorType, args)!.ParamName.ShouldBe("binlogStatusClient");
    }

    [Fact]
    public void Connector_AllArgumentsValid_ShouldNotThrow()
    {
        Construct(ConnectorType, Valid()).ShouldBeNull();
    }

    [Fact]
    public void BinlogStatusClient_NullOptions_ShouldThrow()
    {
        Construct("Encina.Cdc.MySql.MySqlBinlogStatusClient", [null])!.ParamName.ShouldBe("options");
    }

    // The logger of the options validator is optional: null gives a working validator.
    private static IValidateOptions<MySqlCdcOptions> ValidatorWithoutLogger() =>
        (IValidateOptions<MySqlCdcOptions>)Activator.CreateInstance(
            Package.GetType("Encina.Cdc.MySql.MySqlCdcOptionsValidator", throwOnError: true)!,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            null,
            [null],
            null)!;

    [Fact]
    public void OptionsValidator_NullLogger_ValidatesOptions()
    {
        var options = new MySqlCdcOptions
        {
            Hostname = "mysql.example.com",
            ConnectionString = "Server=mysql.example.com",
            AllowLocalEndpoints = true,
            ReplicationTransportSecurity = MySqlCdcReplicationTransportSecurity.Unencrypted,
        };

        ValidatorWithoutLogger().Validate(null, options).Succeeded.ShouldBeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void OptionsValidator_BlankConnectionString_FailsValidation(string? connectionString)
    {
        var options = new MySqlCdcOptions
        {
            Hostname = "mysql.example.com",
            ConnectionString = connectionString!,
            ReplicationTransportSecurity = MySqlCdcReplicationTransportSecurity.Unencrypted,
        };

        var result = ValidatorWithoutLogger().Validate(null, options);

        result.Failed.ShouldBeTrue();
        result.FailureMessage!.ShouldContain("ConnectionString");
    }

    [Fact]
    public void OptionsValidator_NoTransportChoice_FailsValidation()
    {
        var options = new MySqlCdcOptions
        {
            Hostname = "mysql.example.com",
            ConnectionString = "Server=mysql.example.com",
        };

        var result = ValidatorWithoutLogger().Validate(null, options);

        result.Failed.ShouldBeTrue();
        result.FailureMessage!.ShouldContain("ReplicationTransportSecurity");
    }

    [Fact]
    public void OptionsValidator_Validate_NullOptions_ShouldThrow()
    {
        Should.Throw<ArgumentNullException>(() => ValidatorWithoutLogger().Validate(null, null!))
            .ParamName.ShouldBe("options");
    }
}
