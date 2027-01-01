namespace Encina.Messaging.RoutingSlip;

/// <summary>
/// Keys of the error details of a <see cref="RoutingSlipErrorCodes.CompensationFailed"/> error.
/// </summary>
/// <remarks>
/// <para>
/// The details never contain exception messages: they can carry personal data.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// var details = error.GetDetails();
/// var triggerCode = (string)details[RoutingSlipErrorDetails.TriggerCode]!;
/// var failures = (IReadOnlyList&lt;IReadOnlyDictionary&lt;string, object?&gt;&gt;)
///     details[RoutingSlipErrorDetails.CompensationFailures]!;
/// </code>
/// </example>
public static class RoutingSlipErrorDetails
{
    /// <summary>
    /// The code the run would have returned if every compensation had succeeded: the failed step's
    /// error code, <see cref="RoutingSlipErrorCodes.HandlerFailed"/>,
    /// <see cref="RoutingSlipErrorCodes.HandlerCancelled"/> or
    /// <see cref="RoutingSlipErrorCodes.Timeout"/>. For a failed step whose error has no code
    /// the value is <c>encina.unknown</c>. The value is a <see cref="string"/>.
    /// </summary>
    public const string TriggerCode = "triggerCode";

    /// <summary>
    /// The steps left undone, in compensation (reverse execution) order. The value is an
    /// <c>IReadOnlyList&lt;IReadOnlyDictionary&lt;string, object?&gt;&gt;</c> whose entries use
    /// <see cref="StepIndex"/>, <see cref="StepName"/> and <see cref="Failure"/>.
    /// </summary>
    public const string CompensationFailures = "compensationFailures";

    /// <summary>
    /// The zero-based position of the step among the executed steps. The value is an <see cref="int"/>.
    /// </summary>
    public const string StepIndex = "stepIndex";

    /// <summary>
    /// The name of the step. The value is a <see cref="string"/>.
    /// </summary>
    public const string StepName = "stepName";

    /// <summary>
    /// The exception type name of the failed compensation, or
    /// <see cref="RoutingSlipErrorCodes.CompensationNotAttempted"/> when it was not run.
    /// The value is a <see cref="string"/>.
    /// </summary>
    public const string Failure = "failure";
}
