using Encina.Validation;
using ValidationResult = Encina.Validation.ValidationResult;

namespace Encina.DataAnnotations;

/// <summary>
/// Validation provider that uses System.ComponentModel.DataAnnotations to validate requests.
/// </summary>
/// <remarks>
/// <para>
/// This provider integrates Data Annotations with Encina's validation orchestration system.
/// It validates requests decorated with attributes like <c>[Required]</c>, <c>[EmailAddress]</c>, etc.
/// </para>
/// <para>
/// Nested objects, collection elements and dictionary values are validated too, as are the
/// attributes on the constructor parameters of positional records. A visited set ends reference
/// cycles. A graph deeper than 32 levels, or a member that cannot be read, is a validation error.
/// </para>
/// <para>
/// <b>Zero External Dependencies</b>: Uses built-in .NET validation, no additional packages required.
/// </para>
/// </remarks>
public sealed class DataAnnotationsValidationProvider : IValidationProvider
{
    /// <inheritdoc />
    public ValueTask<ValidationResult> ValidateAsync<TRequest>(
        TRequest request,
        IRequestContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);

        var errors = new ObjectGraphValidator(CreateItems(context)).Validate(request);

        return ValueTask.FromResult(errors.Count == 0
            ? ValidationResult.Success
            : ValidationResult.Failure(errors));
    }

    // Encina metadata that every validation context of the request exposes.
    private static Dictionary<object, object?> CreateItems(IRequestContext context)
    {
        var items = new Dictionary<object, object?> { ["CorrelationId"] = context.CorrelationId };

        if (context.UserId is not null)
        {
            items["UserId"] = context.UserId;
        }

        if (context.TenantId is not null)
        {
            items["TenantId"] = context.TenantId;
        }

        return items;
    }
}
