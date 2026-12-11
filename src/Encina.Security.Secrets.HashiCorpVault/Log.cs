using Microsoft.Extensions.Logging;

namespace Encina.Security.Secrets.HashiCorpVault;

/// <summary>
/// High-performance logging methods using LoggerMessage source generators
/// for the HashiCorp Vault secret provider.
/// </summary>
internal static partial class Log
{
    // HashiCorp Vault operations: EventIds 50500-50508 (see EventIdRanges.SecuritySecretsHashiCorpVault)

    [LoggerMessage(EventId = 50500, Level = LogLevel.Debug,
        Message = "Secret '{SecretName}' retrieved from HashiCorp Vault")]
    public static partial void SecretRetrieved(ILogger logger, string secretName);

    [LoggerMessage(EventId = 50501, Level = LogLevel.Debug,
        Message = "Secret '{SecretName}' not found in HashiCorp Vault")]
    public static partial void SecretNotFound(ILogger logger, string secretName);

    [LoggerMessage(EventId = 50502, Level = LogLevel.Debug,
        Message = "Secret '{SecretName}' written to HashiCorp Vault")]
    public static partial void SecretWritten(ILogger logger, string secretName);

    [LoggerMessage(EventId = 50503, Level = LogLevel.Information,
        Message = "Secret '{SecretName}' rotated in HashiCorp Vault (new version created)")]
    public static partial void SecretRotated(ILogger logger, string secretName);

    [LoggerMessage(EventId = 50504, Level = LogLevel.Warning,
        Message = "Access denied to secret '{SecretName}' in HashiCorp Vault: {Reason}")]
    public static partial void AccessDenied(ILogger logger, string secretName, string reason, Exception exception);

    [LoggerMessage(EventId = 50505, Level = LogLevel.Warning,
        Message = "HashiCorp Vault provider is unavailable: {Reason}")]
    public static partial void ProviderUnavailable(ILogger logger, string reason, Exception exception);

    [LoggerMessage(EventId = 50506, Level = LogLevel.Error,
        Message = "Secret rotation failed for '{SecretName}' in HashiCorp Vault: {Reason}")]
    public static partial void RotationFailed(ILogger logger, string secretName, string reason, Exception exception);

    [LoggerMessage(EventId = 50507, Level = LogLevel.Warning,
        Message = "Failed to deserialize secret '{SecretName}' to type '{TargetType}' from HashiCorp Vault")]
    public static partial void DeserializationFailed(ILogger logger, string secretName, string targetType, Exception exception);

    [LoggerMessage(EventId = 50508, Level = LogLevel.Warning,
        Message = "HashiCorpVaultOptions '{OptionsName}' relaxes endpoint validation (AllowInsecureHttp={AllowInsecureHttp}, AllowLocalEndpoints={AllowLocalEndpoints}); use only for local development")]
    public static partial void EndpointValidationRelaxed(ILogger logger, string optionsName, bool allowInsecureHttp, bool allowLocalEndpoints);
}
