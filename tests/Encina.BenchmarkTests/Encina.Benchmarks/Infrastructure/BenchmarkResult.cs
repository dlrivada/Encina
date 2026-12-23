using LanguageExt;

namespace Encina.Benchmarks.Infrastructure;

/// <summary>
/// Checks the branch of an <see cref="Either{L, R}"/> a benchmark measures, so a benchmark that lands on the wrong
/// branch fails instead of exporting a number for the wrong scenario. Failures carry the error code only, never the
/// error message (AGENTS.md section 3).
/// </summary>
/// <remarks>
/// The same helper exists as <c>BenchmarkResult</c> in <c>Encina.Refit.Benchmarks</c> (#5626); the two can share one
/// file once that project is allowed to reference this one.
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
    public static int ExpectDenied<T>(Either<EncinaError, T> result, string? expectedCode = null) =>
        result.Match(
            Right: _ => throw new InvalidOperationException(
                "The benchmarked request was expected to be denied but succeeded."),
            Left: error => expectedCode is null || string.Equals(CodeOf(error), expectedCode, StringComparison.Ordinal)
                ? 0
                : throw new InvalidOperationException(
                    $"The benchmarked request was denied with error code '{CodeOf(error)}', expected '{expectedCode}'."));

    private static string CodeOf(EncinaError error) => error.GetCode().IfNone("unknown");
}
