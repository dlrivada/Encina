using Microsoft.Extensions.Logging;

namespace Encina.Cdc.MySql.Diagnostics;

/// <summary>
/// High-performance logging methods for the MySQL CDC connector.
/// </summary>
/// <remarks>Event IDs: 12000-12049 (see EventIdRanges.CdcMySql).</remarks>
internal static partial class MySqlCdcLog
{
    /// <summary>Logs, once per options instance, that local endpoints are allowed.</summary>
    [LoggerMessage(
        EventId = 12000,
        Level = LogLevel.Warning,
        Message = "MySqlCdcOptions '{OptionsName}' relaxes endpoint validation (AllowLocalEndpoints=true); use only for local development")]
    public static partial void EndpointValidationRelaxed(ILogger logger, string optionsName);

    /// <summary>Logs, once per connector instance, that the replication stream is encrypted without certificate validation.</summary>
    [LoggerMessage(
        EventId = 12001,
        Level = LogLevel.Warning,
        Message = "Connector '{ConnectorId}' replicates the binlog encrypted without certificate validation (ReplicationTransportSecurity=EncryptedWithoutCertificateValidation): the server certificate is not checked, so the protection of the password and the data depends on a trusted network path")]
    public static partial void ReplicationEncryptedWithoutCertificateValidation(ILogger logger, string connectorId);

    /// <summary>Logs, once per connector instance, that the replication stream is unencrypted.</summary>
    [LoggerMessage(
        EventId = 12002,
        Level = LogLevel.Warning,
        Message = "Connector '{ConnectorId}' replicates the binlog unencrypted (ReplicationTransportSecurity=Unencrypted): no TLS; the user name and the changed data travel unencrypted and the password has no transport protection. Use only on a trusted network")]
    public static partial void ReplicationUnencrypted(ILogger logger, string connectorId);
}
