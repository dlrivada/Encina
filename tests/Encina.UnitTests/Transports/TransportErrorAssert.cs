using LanguageExt;

namespace Encina.UnitTests.Transports;

/// <summary>
/// Shared assertions of the transport error category tests (#3731, ADR-062): reads the <c>Left</c> of a real
/// producer and checks its code, declared category and the HTTP status that category answers.
/// </summary>
internal static class TransportErrorAssert
{
    private static readonly System.Collections.Generic.Dictionary<ErrorCategory, int> ExpectedStatus = new()
    {
        [ErrorCategory.Internal] = 500,
        [ErrorCategory.Validation] = 400,
        [ErrorCategory.Timeout] = 504,
    };

    /// <summary>Returns the error of a <c>Left</c>, failing the test when the result is a <c>Right</c>.</summary>
    internal static EncinaError LeftOf<T>(Either<EncinaError, T> result)
    {
        result.IsLeft.ShouldBeTrue();
        EncinaError error = default;
        _ = result.IfLeft(e => error = e);
        return error;
    }

    /// <summary>Asserts the code, the declared category and the status that category maps to.</summary>
    internal static void Declares<T>(Either<EncinaError, T> result, string expectedCode, ErrorCategory expectedCategory)
        => Declares(LeftOf(result), expectedCode, expectedCategory);

    /// <inheritdoc cref="Declares{T}(Either{EncinaError, T}, string, ErrorCategory)"/>
    internal static void Declares(EncinaError error, string expectedCode, ErrorCategory expectedCategory)
    {
        error.GetCode().IsSome.ShouldBeTrue();
        error.GetCode().IfSome(c => c.ShouldBe(expectedCode));
        error.GetCategory().ShouldBe(expectedCategory);
        error.GetStatusCode().ShouldBe(ExpectedStatus[expectedCategory]);
    }
}
