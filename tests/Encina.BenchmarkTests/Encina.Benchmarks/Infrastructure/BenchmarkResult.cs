using LanguageExt;

namespace Encina.Benchmarks.Infrastructure;

/// <summary>
/// Checks the branch of an <see cref="Either{L, R}"/> a benchmark measures, so a benchmark that lands on the wrong
/// branch fails instead of exporting a number for the wrong scenario. Failures carry the error code only, never the
/// error message (AGENTS.md section 3).
/// </summary>
/// <remarks>
/// A <c>BenchmarkResult.Unwrap</c> with the same contract is added to <c>Encina.Refit.Benchmarks</c> by #5626; the
/// two can be de-duplicated once both are on main.
/// </remarks>
internal static class BenchmarkResult
{
    /// <summary>
    /// Returns the value of a <c>Right</c>; for a <c>Left</c> throws an <see cref="InvalidOperationException"/>
    /// that carries the error code only.
    /// </summary>
    public static T Unwrap<T>(Either<EncinaError, T> result) =>
        result.Match(
            Right: value => value,
            Left: error => throw new InvalidOperationException(
                $"The benchmarked request failed with error code '{CodeOf(error)}'."));

    /// <summary>
    /// For a scenario that deliberately measures a denial: returns normally for a <c>Left</c> (whose code equals
    /// <paramref name="expectedCode"/> when given) and throws for a <c>Right</c> or a different code.
    /// </summary>
    /// <returns>Always 0: a denial carries no value, the denial itself is what is measured.</returns>
    public static int ExpectDenied<T>(Either<EncinaError, T> result, string? expectedCode = null)
    {
        // No lambdas: a capturing closure would allocate inside the measured body.
        if (result.IsRight)
        {
            throw new InvalidOperationException("The benchmarked request was expected to be denied but succeeded.");
        }

        var code = CodeOf((EncinaError)result);
        return expectedCode is null || string.Equals(code, expectedCode, StringComparison.Ordinal)
            ? 0
            : throw new InvalidOperationException(
                $"The benchmarked request was denied with error code '{code}', expected '{expectedCode}'.");
    }

    private static string CodeOf(EncinaError error) => error.GetCode().IfNone("unknown");
}
