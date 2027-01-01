using LanguageExt;

namespace Encina.Testing.Shouldly;

/// <summary>
/// Shared helpers of the Either assertion extensions: they describe the failing side of an
/// <see cref="Either{L,R}"/> for assertion messages and unwrap the expected side.
/// </summary>
internal static class EitherDescriptions
{
    private const string UnreachableMessage = "Unreachable";

    /// <summary>Describes the Left value ("null" for a null value, empty for a Right).</summary>
    internal static string DescribeLeft<TLeft, TRight>(Either<TLeft, TRight> either)
        => either.Match(
            Right: _ => string.Empty,
            Left: e => e?.ToString() ?? "null");

    /// <summary>Describes the Right value ("null" for a null value, empty for a Left).</summary>
    internal static string DescribeRight<TLeft, TRight>(Either<TLeft, TRight> either)
        => either.Match(
            Right: v => v?.ToString() ?? "null",
            Left: _ => string.Empty);

    /// <summary>Returns the Right value; a Left is an unreachable state after the assertion.</summary>
    internal static TRight UnwrapRight<TLeft, TRight>(Either<TLeft, TRight> either)
        => either.Match(
            Right: value => value,
            Left: _ => throw new InvalidOperationException(UnreachableMessage));

    /// <summary>Returns the Left value; a Right is an unreachable state after the assertion.</summary>
    internal static TLeft UnwrapLeft<TLeft, TRight>(Either<TLeft, TRight> either)
        => either.Match(
            Right: _ => throw new InvalidOperationException(UnreachableMessage),
            Left: error => error);
}
