using Microsoft.Extensions.Logging;

namespace Encina.Security.Diagnostics;

/// <summary>
/// High-performance structured log messages for the security pipeline.
/// </summary>
/// <remarks>
/// <para>
/// Uses <c>LoggerMessage.Define</c> to avoid boxing and string formatting overhead
/// in hot paths. All methods are extension methods on <see cref="ILogger"/> for ergonomic use.
/// </para>
/// <para>
/// Event IDs are allocated in the 50600–50649 range (moved from 8000–8009 in #4007 SC-1) reserved for security core
/// (see <c>EventIdRanges.Security</c>).
/// </para>
/// </remarks>
internal static class SecurityLogMessages
{
    // -- 50600: Authorization started --

    private static readonly Action<ILogger, string, int, Exception?> AuthorizationStartedDef =
        LoggerMessage.Define<string, int>(
            LogLevel.Debug,
            new EventId(50600, nameof(AuthorizationStarted)),
            "Security authorization started. RequestType={RequestType}, AttributeCount={AttributeCount}");

    internal static void AuthorizationStarted(this ILogger logger, string requestType, int attributeCount)
        => AuthorizationStartedDef(logger, requestType, attributeCount, null);

    // -- 50601: Authorization allowed --

    private static readonly Action<ILogger, string?, string, Exception?> AuthorizationAllowedDef =
        LoggerMessage.Define<string?, string>(
            LogLevel.Information,
            new EventId(50601, nameof(AuthorizationAllowed)),
            "Security authorization allowed. UserId={UserId}, RequestType={RequestType}");

    internal static void AuthorizationAllowed(this ILogger logger, string? userId, string requestType)
        => AuthorizationAllowedDef(logger, userId, requestType, null);

    // -- 50602: Authorization denied --

    private static readonly Action<ILogger, string?, string, string, Exception?> AuthorizationDeniedDef =
        LoggerMessage.Define<string?, string, string>(
            LogLevel.Warning,
            new EventId(50602, nameof(AuthorizationDenied)),
            "Security authorization denied. UserId={UserId}, RequestType={RequestType}, DenialReason={DenialReason}");

    internal static void AuthorizationDenied(this ILogger logger, string? userId, string requestType, string denialReason)
        => AuthorizationDeniedDef(logger, userId, requestType, denialReason, null);

    // -- 50603: Allow anonymous bypass --

    private static readonly Action<ILogger, string, Exception?> AllowAnonymousBypassDef =
        LoggerMessage.Define<string>(
            LogLevel.Debug,
            new EventId(50603, nameof(AllowAnonymousBypass)),
            "Security bypassed via [AllowAnonymous]. RequestType={RequestType}");

    internal static void AllowAnonymousBypass(this ILogger logger, string requestType)
        => AllowAnonymousBypassDef(logger, requestType, null);

    // -- 50604: Missing security context --

    private static readonly Action<ILogger, string, Exception?> MissingSecurityContextDef =
        LoggerMessage.Define<string>(
            LogLevel.Warning,
            new EventId(50604, nameof(MissingSecurityContext)),
            "Security context not available. RequestType={RequestType}");

    internal static void MissingSecurityContext(this ILogger logger, string requestType)
        => MissingSecurityContextDef(logger, requestType, null);

    // -- 50608: Ownership check denied (concrete reason, log only; 50605-50607 are reserved for #204) --

    private static readonly Action<ILogger, string, string, string?, Exception?> OwnershipCheckDeniedDef =
        LoggerMessage.Define<string, string, string?>(
            LogLevel.Warning,
            new EventId(50608, nameof(OwnershipCheckDenied)),
            "Security ownership check denied. RequestType={RequestType}, Reason={Reason}, ErrorCode={ErrorCode}");

    internal static void OwnershipCheckDenied(
        this ILogger logger,
        string requestType,
        string reason,
        string? errorCode = null,
        Exception? exception = null)
        => OwnershipCheckDeniedDef(logger, requestType, reason, errorCode, exception);
}
