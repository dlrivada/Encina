using System.Reflection;
using Encina.Cdc.Abstractions;
using Encina.Cdc.PostgreSql;

namespace Encina.GuardTests.Cdc.PostgreSql;

/// <summary>
/// Guard clause tests for the internal <c>PostgresCdcConnector</c> and <c>NpgsqlReplicationClient</c>.
/// The package does not expose internals to this project, so the real constructors are invoked through
/// reflection on the types of the production assembly.
/// </summary>
public sealed class PostgresCdcConnectorGuardTests
{
    private const string ConnectorType = "Encina.Cdc.PostgreSql.PostgresCdcConnector";
    private const string ReplicationClientType = "Encina.Cdc.PostgreSql.NpgsqlReplicationClient";

    private static readonly Assembly Package = typeof(PostgresCdcOptions).Assembly;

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
            Package.GetType(ReplicationClientType, true)!,
            new PostgresCdcOptions())!;

    private static object CreateLogger() =>
        Activator.CreateInstance(
            typeof(Microsoft.Extensions.Logging.Abstractions.NullLogger<>).MakeGenericType(
                Package.GetType(ConnectorType, true)!))!;

    // Arguments of the constructor: options, positionStore, logger, replicationClient, timeProvider.
    private static object?[] Valid() =>
        [new PostgresCdcOptions(), Substitute.For<ICdcPositionStore>(), CreateLogger(), ValidClient(), null];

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
    public void Connector_NullReplicationClient_ShouldThrow()
    {
        var args = Valid();
        args[3] = null;
        Construct(ConnectorType, args)!.ParamName.ShouldBe("replicationClient");
    }

    [Fact]
    public void Connector_AllArgumentsValid_ShouldNotThrow()
    {
        Construct(ConnectorType, Valid()).ShouldBeNull();
    }

    [Fact]
    public void NpgsqlReplicationClient_NullOptions_ShouldThrow()
    {
        Construct(ReplicationClientType, [null])!.ParamName.ShouldBe("options");
    }
}
