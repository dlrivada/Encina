using Microsoft.Extensions.Options;

namespace Encina.Audit.Marten;

/// <summary>
/// Validates <see cref="MartenOperationAuditOptions"/>: a configured
/// <see cref="MartenOperationAuditOptions.RetentionPolicyId"/> must not be empty or whitespace, and with
/// <see cref="MartenOperationAuditOptions.EnableAutoPurge"/> the
/// <see cref="MartenOperationAuditOptions.PurgeIntervalHours"/> must be a period the retention timer accepts.
/// </summary>
internal sealed class MartenOperationAuditOptionsValidator : IValidateOptions<MartenOperationAuditOptions>
{
    internal const string RetentionPolicyIdBlankMessage =
        "MartenOperationAuditOptions.RetentionPolicyId must not be empty or whitespace; leave it null to derive the policy id from RetentionPeriod.";

    internal const string PurgeIntervalOutOfRangeMessage =
        "MartenOperationAuditOptions.PurgeIntervalHours must be between 1 and 1193 when EnableAutoPurge is true.";

    // PeriodicTimer accepts at most uint.MaxValue - 1 milliseconds.
    private const int MaxPurgeIntervalHours = (int)((uint.MaxValue - 1) / 3_600_000);

    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, MartenOperationAuditOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        string?[] candidates = [RetentionPolicyIdFailure(options), PurgeIntervalFailure(options)];
        var failures = candidates.OfType<string>().ToArray();

        return failures.Length == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    private static string? RetentionPolicyIdFailure(MartenOperationAuditOptions options) =>
        options.RetentionPolicyId is { } policyId && string.IsNullOrWhiteSpace(policyId)
            ? RetentionPolicyIdBlankMessage
            : null;

    private static string? PurgeIntervalFailure(MartenOperationAuditOptions options) =>
        options.EnableAutoPurge && options.PurgeIntervalHours is < 1 or > MaxPurgeIntervalHours
            ? PurgeIntervalOutOfRangeMessage
            : null;
}
