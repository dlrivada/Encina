using LanguageExt;
using static LanguageExt.Prelude;

namespace Encina;

/// <summary>
/// Minimal immutable Encina error representation with optional exception metadata.
/// </summary>
/// <remarks>
/// A sealed record: equality is by value (<see cref="Message"/> and both exception options). The text form
/// (<see cref="ToString"/>) never includes <see cref="Message"/>, which may carry personal data.
/// </remarks>
public sealed record EncinaError
{
    private static readonly string DefaultMessage = "An error occurred";

    private EncinaError(string message, Option<Exception> exposedException, Option<Exception> metadataException)
    {
        Message = string.IsNullOrWhiteSpace(message) ? DefaultMessage : message;
        Exception = exposedException;
        MetadataException = metadataException;
    }

    /// <summary>
    /// Human-readable description of the failure.
    /// </summary>
    public string Message { get; }

    /// <summary>
    /// Optional exception information associated with the failure that callers may inspect.
    /// </summary>
    public Option<Exception> Exception { get; }

    /// <summary>
    /// Exception metadata retained for Encina internals (e.g., codes, details).
    /// </summary>
    internal Option<Exception> MetadataException { get; }

    /// <summary>
    /// Creates an error from a message.
    /// </summary>
    public static EncinaError New(string message)
        => new(message, Option<Exception>.None, Option<Exception>.None);

    /// <summary>
    /// Creates an error from a message and optional exception.
    /// </summary>
    public static EncinaError New(string message, Exception? exception)
    {
        if (exception is null)
        {
            return new EncinaError(message, Option<Exception>.None, Option<Exception>.None);
        }

        var actualException = exception;
        return new EncinaError(message, Optional(actualException), Optional(actualException));
    }

    /// <summary>
    /// Creates an error from an exception, preserving the exception message by default.
    /// </summary>
    public static EncinaError New(Exception exception)
    {
        if (exception is null)
        {
            return new EncinaError(DefaultMessage, Option<Exception>.None, Option<Exception>.None);
        }

        return new EncinaError(exception.Message ?? DefaultMessage, Optional(Normalize(exception)), Optional(exception));
    }

    /// <summary>
    /// Creates an error from an exception and explicit message override.
    /// </summary>
    public static EncinaError New(Exception exception, string message)
    {
        if (exception is null)
        {
            return new EncinaError(message, Option<Exception>.None, Option<Exception>.None);
        }

        return new EncinaError(message, Optional(Normalize(exception)), Optional(exception));
    }

    internal static EncinaError FromEncinaException(EncinaException EncinaException)
    {
        var exposed = EncinaException.InnerException is { } inner
            ? Optional(inner)
            : Optional<Exception>(EncinaException);
        return new EncinaError(EncinaException.Message, exposed, Optional<Exception>(EncinaException));
    }

    private static Exception Normalize(Exception exception)
        => exception switch
        {
            EncinaException Encina when Encina.InnerException is { } inner => inner,
            _ => exception
        };

    /// <summary>
    /// Compares two errors by value: <see cref="Message"/> and both exception options, which LanguageExt compares by
    /// exception message only (not by type or instance).
    /// </summary>
    /// <param name="other">The error to compare with, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when both errors are equal.</returns>
    public bool Equals(EncinaError? other)
        => ReferenceEquals(this, other)
            || (other is not null
                && string.Equals(Message, other.Message, StringComparison.Ordinal)
                && Exception.Equals(other.Exception)
                && MetadataException.Equals(other.MetadataException));

    /// <summary>
    /// Returns a hash code over exactly what <see cref="Equals(EncinaError?)"/> compares, so equal errors hash equal.
    /// </summary>
    /// <returns>The hash code of <see cref="Message"/> and of the two exception messages.</returns>
    public override int GetHashCode()
        => HashCode.Combine(Message, ComparedValue(Exception), ComparedValue(MetadataException));

    // LanguageExt compares Option<Exception> by the exception message only, a null message being equal to an empty one,
    // so the hash uses that same value and nothing else of the exception.
    private static string? ComparedValue(Option<Exception> exception)
        => exception.MatchUnsafe(Some: static ex => ex.Message ?? string.Empty, None: static () => (string?)null);

    /// <summary>
    /// Returns a text form with the error code and the exception type only, never <see cref="Message"/>
    /// (it may contain personal data; AGENTS.md section 3).
    /// </summary>
    /// <returns>For example <c>EncinaError { Code = Encina.unknown, ExceptionType = none }</c>.</returns>
    public sealed override string ToString()
    {
        var exceptionType = this.GetCause().Match(Some: ex => ex.GetType().Name, None: () => "none");
        return $"EncinaError {{ Code = {this.GetEncinaCode()}, ExceptionType = {exceptionType} }}";
    }

    /// <summary>
    /// Implicit conversion from <see cref="string"/> to <see cref="EncinaError"/>.
    /// </summary>
    public static implicit operator EncinaError(string message)
    {
        return New(message);
    }

    /// <summary>
    /// Implicit conversion from <see cref="Exception"/> to <see cref="EncinaError"/>.
    /// </summary>
    public static implicit operator EncinaError(Exception exception)
    {
        return New(exception);
    }
}
