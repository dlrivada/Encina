using LanguageExt;

namespace Encina;

/// <summary>
/// Helper methods for wrapping exception-throwing operations into <see cref="Either{L,R}"/> results.
/// </summary>
/// <remarks>
/// <para>
/// These helpers are designed for infrastructure boundaries where external libraries or database
/// drivers throw exceptions that need to be captured as <see cref="EncinaError"/> values.
/// </para>
/// <para>
/// <see cref="OperationCanceledException"/> raised by the operation propagates (cancellation is not an error).
/// A <see langword="null"/> operation is a programming error in the call: the returned task fails with
/// <see cref="ArgumentNullException"/> and no <see cref="Either{L,R}"/> is produced.
/// Every other exception raised by the operation, guard clause exceptions such as
/// <see cref="ArgumentNullException"/> included, becomes a <c>Left</c> with <see cref="ErrorCategory.Internal"/>.
/// </para>
/// <para>
/// The error code is checked only when a failure is turned into an error: if the operation fails and the code is
/// <see langword="null"/>, empty or blank, the returned task fails with <see cref="ArgumentException"/>.
/// </para>
/// </remarks>
public static class EitherHelpers
{
    /// <summary>
    /// Wraps an async void operation in an <see cref="Either{EncinaError, Unit}"/> result.
    /// </summary>
    /// <param name="operation">The async operation to execute.</param>
    /// <param name="errorCode">The error code to use if the operation fails.</param>
    /// <returns>
    /// <see cref="Unit"/> on success, or an <see cref="EncinaError"/> wrapping the caught exception.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="operation"/> is <see langword="null"/>.</exception>
    public static async Task<Either<EncinaError, Unit>> TryAsync(
        Func<Task> operation,
        string errorCode)
    {
        ArgumentNullException.ThrowIfNull(operation);

        try
        {
            await operation().ConfigureAwait(false);
            return Unit.Default;
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            return EncinaErrors.FromException(errorCode, category: ErrorCategory.Internal, ex);
        }
    }

    /// <summary>
    /// Wraps an async void operation in an <see cref="Either{EncinaError, Unit}"/> result
    /// with a contextual message.
    /// </summary>
    /// <param name="operation">The async operation to execute.</param>
    /// <param name="errorCode">The error code to use if the operation fails.</param>
    /// <param name="message">Contextual message describing the failed operation.</param>
    /// <returns>
    /// <see cref="Unit"/> on success, or an <see cref="EncinaError"/> wrapping the caught exception.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="operation"/> is <see langword="null"/>.</exception>
    public static async Task<Either<EncinaError, Unit>> TryAsync(
        Func<Task> operation,
        string errorCode,
        string message)
    {
        ArgumentNullException.ThrowIfNull(operation);

        try
        {
            await operation().ConfigureAwait(false);
            return Unit.Default;
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            return EncinaErrors.FromException(errorCode, category: ErrorCategory.Internal, ex, message);
        }
    }

    /// <summary>
    /// Wraps an async operation returning <typeparamref name="T"/> in an <see cref="Either{EncinaError, T}"/> result.
    /// </summary>
    /// <typeparam name="T">The success value type.</typeparam>
    /// <param name="operation">The async operation to execute.</param>
    /// <param name="errorCode">The error code to use if the operation fails.</param>
    /// <returns>
    /// The operation result on success, or an <see cref="EncinaError"/> wrapping the caught exception.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="operation"/> is <see langword="null"/>.</exception>
    public static async Task<Either<EncinaError, T>> TryAsync<T>(
        Func<Task<T>> operation,
        string errorCode)
    {
        ArgumentNullException.ThrowIfNull(operation);

        try
        {
            return await operation().ConfigureAwait(false);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            return EncinaErrors.FromException(errorCode, category: ErrorCategory.Internal, ex);
        }
    }

    /// <summary>
    /// Wraps an async operation returning <typeparamref name="T"/> in an <see cref="Either{EncinaError, T}"/> result
    /// with a contextual message.
    /// </summary>
    /// <typeparam name="T">The success value type.</typeparam>
    /// <param name="operation">The async operation to execute.</param>
    /// <param name="errorCode">The error code to use if the operation fails.</param>
    /// <param name="message">Contextual message describing the failed operation.</param>
    /// <returns>
    /// The operation result on success, or an <see cref="EncinaError"/> wrapping the caught exception.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="operation"/> is <see langword="null"/>.</exception>
    public static async Task<Either<EncinaError, T>> TryAsync<T>(
        Func<Task<T>> operation,
        string errorCode,
        string message)
    {
        ArgumentNullException.ThrowIfNull(operation);

        try
        {
            return await operation().ConfigureAwait(false);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            return EncinaErrors.FromException(errorCode, category: ErrorCategory.Internal, ex, message);
        }
    }
}
