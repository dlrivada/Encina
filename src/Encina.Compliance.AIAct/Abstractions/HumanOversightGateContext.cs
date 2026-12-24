namespace Encina.Compliance.AIAct.Abstractions;

/// <summary>
/// What the AI Act pipeline behavior knows about a request that requires human oversight,
/// handed to <see cref="IHumanOversightGate"/>.
/// </summary>
/// <remarks>
/// <see cref="ToString"/> omits <see cref="Request"/>, which can hold personal data.
/// </remarks>
public sealed record HumanOversightGateContext
{
    /// <summary>
    /// Gets the request that is about to run. The gate reads it to bind a human decision to this request.
    /// </summary>
    public required object Request { get; init; }

    /// <summary>
    /// Gets the identifier of the AI system, as returned by the compliance validator.
    /// </summary>
    public required string SystemId { get; init; }

    /// <summary>
    /// Gets the full type name of the request.
    /// </summary>
    public required string RequestTypeName { get; init; }

    /// <summary>
    /// Gets the correlation identifier of the request context.
    /// </summary>
    public required string CorrelationId { get; init; }

    /// <summary>
    /// Gets the reason declared by <see cref="Attributes.RequireHumanOversightAttribute.Reason"/>,
    /// or <c>null</c> when the request declares none.
    /// </summary>
    public string? Reason { get; init; }

    /// <inheritdoc />
    public override string ToString() =>
        $"{nameof(HumanOversightGateContext)} {{ SystemId = {SystemId}, RequestTypeName = {RequestTypeName}, CorrelationId = {CorrelationId} }}";
}
