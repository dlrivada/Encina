using Microsoft.Extensions.Logging;

namespace Encina.Security.Secrets.AzureKeyVault;

/// <summary>
/// High-performance logging methods using LoggerMessage source generators
/// for the Azure Key Vault secret provider.
/// </summary>
internal static partial class Log
{
    // Azure Key Vault operations: EventIds 50400-50409

    [LoggerMessage(EventId = 50400, Level = LogLevel.Debug,
        Message = "Secret '{SecretName}' retrieved from Azure Key Vault")]
    public static partial void SecretRetrieved(ILogger logger, string secretName);

    [LoggerMessage(EventId = 50401, Level = LogLevel.Debug,
        Message = "Secret '{SecretName}' not found in Azure Key Vault")]
    public static partial void SecretNotFound(ILogger logger, string secretName);

    [LoggerMessage(EventId = 50402, Level = LogLevel.Debug,
        Message = "Secret '{SecretName}' written to Azure Key Vault")]
    public static partial void SecretWritten(ILogger logger, string secretName);

    [LoggerMessage(EventId = 50403, Level = LogLevel.Information,
        Message = "Secret '{SecretName}' rotated in Azure Key Vault (new version created)")]
    public static partial void SecretRotated(ILogger logger, string secretName);

    [LoggerMessage(EventId = 50404, Level = LogLevel.Warning,
        Message = "Access denied to secret '{SecretName}' in Azure Key Vault: {Reason}")]
    public static partial void AccessDenied(ILogger logger, string secretName, string reason, Exception exception);

    [LoggerMessage(EventId = 50405, Level = LogLevel.Warning,
        Message = "Azure Key Vault provider is unavailable: {Reason}")]
    public static partial void ProviderUnavailable(ILogger logger, string reason, Exception exception);

    [LoggerMessage(EventId = 50406, Level = LogLevel.Error,
        Message = "Secret rotation failed for '{SecretName}' in Azure Key Vault: {Reason}")]
    public static partial void RotationFailed(ILogger logger, string secretName, string reason, Exception exception);

    [LoggerMessage(EventId = 50407, Level = LogLevel.Warning,
        Message = "Failed to deserialize secret '{SecretName}' to type '{TargetType}' from Azure Key Vault")]
    public static partial void DeserializationFailed(ILogger logger, string secretName, string targetType, Exception exception);

    [LoggerMessage(EventId = 50408, Level = LogLevel.Information,
        Message = "Azure Key Vault secrets provider registered for vault '{VaultUri}'")]
    public static partial void ProviderRegistered(ILogger logger, string vaultUri);

    [LoggerMessage(EventId = 50409, Level = LogLevel.Warning,
        Message = "AzureKeyVaultOptions '{OptionsName}' relaxes endpoint validation (AllowInsecureHttp={AllowInsecureHttp}, AllowLocalEndpoints={AllowLocalEndpoints}); use only for local development")]
    public static partial void EndpointValidationRelaxed(ILogger logger, string optionsName, bool allowInsecureHttp, bool allowLocalEndpoints);
}
