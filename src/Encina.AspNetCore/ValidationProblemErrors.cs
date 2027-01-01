using Encina.Validation;
using Microsoft.AspNetCore.Mvc;

namespace Encina.AspNetCore;

/// <summary>
/// Builds the <c>errors</c> member of the problem body of a validation failure (#3415): a dictionary from the field
/// name to its error texts, the shape of <see cref="ValidationProblemDetails.Errors"/>.
/// </summary>
/// <remarks>
/// <para>
/// The field errors are read only through <see cref="ValidationErrorExtensions.GetValidationErrors(EncinaError)"/>,
/// never from <see cref="EncinaError.Message"/>. A missing or malformed entry, a null entry of the list or a
/// non-validation category yields no <c>errors</c> member; nothing here throws.
/// </para>
/// <para>
/// The field name is the property path as the validation provider reports it, with no renaming; an error with no
/// property goes under the <c>""</c> key. Each field error is one entry, in the order the validator reported it.
/// The body is bounded by fixed caps (<see cref="MaxFields"/>, <see cref="MaxEntriesPerField"/>,
/// <see cref="MaxFieldNameLength"/>, <see cref="MaxMessageLength"/>); when any cap drops or shortens something the
/// body carries <c>errorsTruncated: true</c>.
/// </para>
/// </remarks>
internal static class ValidationProblemErrors
{
    /// <summary>The text of every entry unless the validator's messages are turned on.</summary>
    internal const string GenericMessage = "The value is not valid.";

    /// <summary>The most fields the <c>errors</c> member lists; the errors of further fields are dropped.</summary>
    internal const int MaxFields = 100;

    /// <summary>The most entries one field lists; its further errors are dropped.</summary>
    internal const int MaxEntriesPerField = 10;

    /// <summary>The longest field name written; a longer one is cut to this length.</summary>
    internal const int MaxFieldNameLength = 256;

    /// <summary>The longest validator message written when messages are on; a longer one is cut to this length.</summary>
    internal const int MaxMessageLength = 512;

    /// <summary>The extension member written, with the value <c>true</c>, when a cap applied.</summary>
    internal const string TruncatedExtension = "errorsTruncated";

    /// <summary>
    /// Creates the problem body of an error: a <see cref="ValidationProblemDetails"/> with the field errors when the
    /// error is a validation failure that carries them and the options allow it, otherwise a plain
    /// <see cref="ProblemDetails"/> with no <c>errors</c> member.
    /// </summary>
    /// <param name="error">The error being answered.</param>
    /// <param name="options">The host options.</param>
    /// <returns>The problem body, with no status, title or extensions other than the truncation marker.</returns>
    internal static ProblemDetails CreateProblemDetails(EncinaError error, EncinaAspNetCoreOptions options)
    {
        if (!options.IncludeValidationErrorsInProblemDetails || error.GetCategory() != ErrorCategory.Validation)
        {
            return new ProblemDetails();
        }

        var (errors, truncated) = Group(error.GetValidationErrors(), options.IncludeValidationMessagesInProblemDetails);
        if (errors.Count == 0)
        {
            return new ProblemDetails();
        }

        var problemDetails = new ValidationProblemDetails(errors);
        if (truncated)
        {
            problemDetails.Extensions[TruncatedExtension] = true;
        }

        return problemDetails;
    }

    /// <summary>Groups the field errors by field name within the caps.</summary>
    /// <param name="fieldErrors">The field errors in the order the validator reported them.</param>
    /// <param name="includeMessages">Whether each entry carries the validator's message instead of the generic text.</param>
    /// <returns>The grouped errors and whether any cap applied.</returns>
    internal static (Dictionary<string, string[]> Errors, bool Truncated) Group(
        IReadOnlyList<ValidationError> fieldErrors,
        bool includeMessages)
    {
        var grouped = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var truncated = false;

        foreach (var fieldError in fieldErrors)
        {
            // A null entry is malformed data: it is skipped, never dereferenced.
            if (fieldError is not null)
            {
                truncated |= Add(grouped, fieldError, includeMessages);
            }
        }

        return (grouped.ToDictionary(static entry => entry.Key, static entry => entry.Value.ToArray(), StringComparer.Ordinal), truncated);
    }

    /// <summary>
    /// Cuts a text to at most <paramref name="maxLength"/> characters without splitting a surrogate pair.
    /// </summary>
    /// <param name="value">The text.</param>
    /// <param name="maxLength">The largest length kept, at least 2.</param>
    /// <param name="truncated">Whether the text was cut.</param>
    /// <returns>The text, or its cut prefix.</returns>
    internal static string Truncate(string value, int maxLength, out bool truncated)
    {
        truncated = value.Length > maxLength;
        if (!truncated)
        {
            return value;
        }

        var length = char.IsHighSurrogate(value[maxLength - 1]) ? maxLength - 1 : maxLength;
        return value[..length];
    }

    // Adds one field error; returns true when a cap dropped it or shortened its field name or message.
    private static bool Add(Dictionary<string, List<string>> grouped, ValidationError fieldError, bool includeMessages)
    {
        var field = Truncate(fieldError.PropertyName ?? string.Empty, MaxFieldNameLength, out var fieldTruncated);

        if (!grouped.TryGetValue(field, out var entries))
        {
            if (grouped.Count >= MaxFields)
            {
                return true;
            }

            entries = [];
            grouped.Add(field, entries);
        }

        if (entries.Count >= MaxEntriesPerField)
        {
            return true;
        }

        entries.Add(GetText(fieldError, includeMessages, out var messageTruncated));
        return fieldTruncated || messageTruncated;
    }

    // The validator's message only when messages are on and it has one; otherwise the generic text.
    private static string GetText(ValidationError fieldError, bool includeMessages, out bool truncated)
    {
        if (!includeMessages || string.IsNullOrEmpty(fieldError.ErrorMessage))
        {
            truncated = false;
            return GenericMessage;
        }

        return Truncate(fieldError.ErrorMessage, MaxMessageLength, out truncated);
    }
}
