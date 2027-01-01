using System.Collections.Immutable;

namespace Encina.Validation;

/// <summary>
/// Reads the field errors that a validation failure carries in its details.
/// </summary>
public static class ValidationErrorExtensions
{
    /// <summary>
    /// Gets the field errors of a validation failure, stored under
    /// <see cref="EncinaErrorMetadataKeys.ValidationErrors"/> in the error details.
    /// </summary>
    /// <param name="error">The Encina error.</param>
    /// <returns>
    /// The field errors in the order the validator reported them, or an empty list when the details have no
    /// such entry or the entry is not a list of <see cref="ValidationError"/>.
    /// </returns>
    /// <remarks>
    /// <para>
    /// The texts come from the validator and may quote submitted values, so treat the list as personal data:
    /// do not log or persist it.
    /// </para>
    /// <para>
    /// Inbox and distributed idempotency replays keep only the code and category of the first failure, so a
    /// replayed error has no field errors.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="error"/> is null.</exception>
    /// <example>
    /// <code>
    /// result.IfLeft(error =>
    /// {
    ///     foreach (var fieldError in error.GetValidationErrors())
    ///     {
    ///         // A generic text: fieldError.ErrorMessage may quote what the user submitted.
    ///         modelState.AddModelError(fieldError.PropertyName ?? string.Empty, "The value is not valid.");
    ///     }
    /// });
    /// </code>
    /// </example>
    public static IReadOnlyList<ValidationError> GetValidationErrors(this EncinaError error)
    {
        ArgumentNullException.ThrowIfNull(error);

        error.GetDetails().TryGetValue(EncinaErrorMetadataKeys.ValidationErrors, out var value);

        // A default ImmutableArray implements the interface but throws when read.
        return value is IReadOnlyList<ValidationError> errors and not ImmutableArray<ValidationError> { IsDefault: true }
            ? errors
            : [];
    }
}
