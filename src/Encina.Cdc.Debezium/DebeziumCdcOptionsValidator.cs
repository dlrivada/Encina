using Microsoft.Extensions.Options;

namespace Encina.Cdc.Debezium;

/// <summary>
/// Validates the listener prefix of <see cref="DebeziumCdcOptions"/>: <see cref="DebeziumCdcOptions.ListenUrl"/>
/// must be <c>http://</c> or <c>https://</c> followed by a host (or the <c>+</c>/<c>*</c> wildcards) and
/// nothing else, <see cref="DebeziumCdcOptions.ListenPort"/> must be a valid TCP port,
/// <see cref="DebeziumCdcOptions.ListenPath"/> must start with <c>/</c> and
/// <see cref="DebeziumCdcOptions.ChannelCapacity"/> must be at least 1 and
/// <see cref="DebeziumCdcOptions.ListenerRetryDelay"/> must be between 1 millisecond and
/// <c>int.MaxValue</c> milliseconds (the longest wait <see cref="Task.Delay(TimeSpan)"/> accepts).
/// </summary>
/// <remarks>
/// The listener binds an inbound prefix, so only its format is checked; loopback and wildcard hosts
/// are valid (decision 4 of #852).
/// </remarks>
internal sealed class DebeziumCdcOptionsValidator : IValidateOptions<DebeziumCdcOptions>
{
    private static readonly string[] AllowedPrefixes = ["http://", "https://"];

    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, DebeziumCdcOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var error = ListenUrlError(options.ListenUrl)
            ?? ListenPortError(options.ListenPort)
            ?? ListenPathError(options.ListenPath)
            ?? ChannelCapacityError(options.ChannelCapacity)
            ?? ListenerRetryDelayError(options.ListenerRetryDelay);

        return error is null ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(error);
    }

    private static string? ListenUrlError(string? listenUrl) =>
        IsValidListenUrl(listenUrl)
            ? null
            : "DebeziumCdcOptions.ListenUrl must be 'http://' or 'https://' followed by a host name, an IP address, '+' or '*', without port or path (for example 'http://+').";

    private static string? ListenPortError(int listenPort) =>
        listenPort is >= 1 and <= 65535 ? null : "DebeziumCdcOptions.ListenPort must be between 1 and 65535.";

    // The bounded channel is created lazily from these options, so its capacity is checked here.
    private static string? ChannelCapacityError(int channelCapacity) =>
        channelCapacity >= 1 ? null : "DebeziumCdcOptions.ChannelCapacity must be at least 1.";

    // The delay paces the start retry and the pause after a failed accept. Task.Delay truncates to whole
    // milliseconds, so less than 1 ms would spin; a negative value makes it throw out of the background service.
    private static string? ListenerRetryDelayError(TimeSpan listenerRetryDelay) =>
        listenerRetryDelay >= TimeSpan.FromMilliseconds(1) && listenerRetryDelay.TotalMilliseconds <= int.MaxValue
            ? null
            : "DebeziumCdcOptions.ListenerRetryDelay must be between 1 millisecond and int.MaxValue milliseconds.";

    private static string? ListenPathError(string? listenPath) =>
        listenPath is { Length: > 0 } && listenPath[0] == '/' ? null : "DebeziumCdcOptions.ListenPath must start with '/'.";

    private static bool IsValidListenUrl(string? listenUrl)
    {
        var prefix = Array.Find(
            AllowedPrefixes,
            p => listenUrl?.StartsWith(p, StringComparison.OrdinalIgnoreCase) == true);
        if (prefix is null)
        {
            return false;
        }

        return IsValidListenHost(listenUrl![prefix.Length..]);
    }

    // HttpListener needs IPv6 literals in brackets ("http://[::1]"); "http://::1" fails at Prefixes.Add.
    private static bool IsValidListenHost(string host) =>
        IsWildcard(host) || (IsBracketed(host) ? IsIPv6Literal(host[1..^1]) : IsDnsNameOrIPv4(host));

    private static bool IsWildcard(string host) =>
        string.Equals(host, "+", StringComparison.Ordinal) || string.Equals(host, "*", StringComparison.Ordinal);

    private static bool IsBracketed(string host) => host.Length > 1 && host[0] == '[' && host[^1] == ']';

    private static bool IsIPv6Literal(string host) => Uri.CheckHostName(host) == UriHostNameType.IPv6;

    private static bool IsDnsNameOrIPv4(string host) =>
        Uri.CheckHostName(host) is UriHostNameType.Dns or UriHostNameType.IPv4;
}
