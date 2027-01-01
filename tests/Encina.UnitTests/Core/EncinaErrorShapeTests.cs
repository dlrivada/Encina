using Encina.Sharding;
using Shouldly;

namespace Encina.UnitTests.Core;

/// <summary>
/// Unit tests of the sealed-record shape of <see cref="EncinaError"/> (#4567): the text form never prints the
/// message, and equality stays by value.
/// </summary>
public sealed class EncinaErrorShapeTests
{
    private const string KnownMessage = "Patient 'Jane Roe' has diagnosis X";

    [Fact]
    public void ToString_ErrorWithoutCode_NeverContainsMessage()
    {
        var error = EncinaError.New(KnownMessage);

        var text = error.ToString();

        text.ShouldNotContain(KnownMessage);
        text.ShouldNotContain("Jane Roe");
        text.ShouldContain("Encina.unknown");
        text.ShouldContain("ExceptionType = none");
    }

    [Fact]
    public void ToString_ErrorWithCode_PrintsCodeAndNeverMessage()
    {
        var error = EncinaErrors.Create("orders.not_found", ErrorCategory.NotFound, KnownMessage);

        var text = error.ToString();

        text.ShouldContain("orders.not_found");
        text.ShouldNotContain("Jane Roe");
        text.ShouldContain("ExceptionType = none");
    }

    [Fact]
    public void ToString_ErrorWithCause_PrintsExceptionTypeNotItsMessage()
    {
        var error = EncinaErrors.Create("store.failure", ErrorCategory.Internal, KnownMessage, new TimeoutException("secret detail"));

        var text = error.ToString();

        text.ShouldContain("store.failure");
        text.ShouldContain(nameof(TimeoutException));
        text.ShouldNotContain("secret detail");
        text.ShouldNotContain("Jane Roe");
    }

    [Fact]
    public void ToString_ErrorFromException_PrintsExceptionTypeAsCodeAndNeverMessage()
    {
        EncinaError error = new InvalidOperationException(KnownMessage);

        var text = error.ToString();

        text.ShouldContain(nameof(InvalidOperationException));
        text.ShouldNotContain("Jane Roe");
    }

    [Fact]
    public void Equals_SameMessageAndNoException_AreEqualByValue()
    {
        var left = EncinaError.New("same");
        var right = EncinaError.New("same");

        left.ShouldNotBeSameAs(right);
        left.ShouldBe(right);
        (left == right).ShouldBeTrue();
        left.GetHashCode().ShouldBe(right.GetHashCode());
    }

    [Fact]
    public void Equals_DifferentMessage_AreNotEqual()
    {
        EncinaError.New("one").ShouldNotBe(EncinaError.New("two"));
    }

    [Fact]
    public void Equals_SameExceptionInstance_AreEqual()
    {
        var cause = new TimeoutException("db timeout");

        EncinaError.New("same", cause).ShouldBe(EncinaError.New("same", cause));
    }

    [Fact]
    public void Equals_DifferentExceptionMessages_AreNotEqual()
    {
        var left = EncinaError.New("same", new TimeoutException("a"));
        var right = EncinaError.New("same", new TimeoutException("b"));

        left.ShouldNotBe(right);
    }

    [Fact]
    public void Equals_DistinctInstancesOfSameExceptionShape_AreEqual()
    {
        // Equality is by value over Message and the two Option<Exception> members, exactly as on the former
        // readonly record struct. LanguageExt compares the wrapped exceptions by their message (not by
        // reference or type), so two distinct instances with the same message are equal.
        var left = EncinaError.New("same", new TimeoutException("a"));
        var right = EncinaError.New("same", new TimeoutException("a"));

        left.ShouldBe(right);
    }

    [Fact]
    public void Equals_SameMessageDifferentExceptionTypes_AreEqualBecauseLanguageExtComparesExceptionsByMessage()
    {
        // Pins the observed behaviour: LanguageExt's Option<Exception> compares the wrapped exceptions by
        // message, so the exception type does not take part in equality.
        var left = EncinaError.New("same", new TimeoutException("shared"));
        var right = EncinaError.New("same", new InvalidOperationException("shared"));

        left.ShouldBe(right);
    }

    [Fact]
    public void GetHashCode_EqualErrorsWithDifferentExceptionTypes_AreEqual()
    {
        var left = EncinaError.New(new TimeoutException("boom"));
        var right = EncinaError.New(new InvalidOperationException("boom"));

        (left.Equals(right) && left.GetHashCode() == right.GetHashCode()).ShouldBeTrue();
    }

    [Fact]
    public void GetHashCode_EqualErrorsWithCodeAndCause_AreEqual()
    {
        var left = EncinaErrors.Create("orders.failed", ErrorCategory.Internal, "boom", new TimeoutException("inner"));
        var right = EncinaErrors.Create("orders.failed", ErrorCategory.Internal, "boom", new InvalidOperationException("inner"));

        left.ShouldBe(right);
        left.GetHashCode().ShouldBe(right.GetHashCode());
    }

    [Fact]
    public void HashSetAndDistinct_EqualErrors_AreDeduplicated()
    {
        EncinaError[] errors =
        [
            EncinaError.New("same", new TimeoutException("boom")),
            EncinaError.New("same", new InvalidOperationException("boom")),
            EncinaError.New("same", new TimeoutException("boom")),
        ];

        errors.ToHashSet().Count.ShouldBe(1);
        errors.Distinct().Count().ShouldBe(1);
    }

    [Fact]
    public void GetHashCode_EqualErrorsWithoutException_AreEqualAndDeduplicated()
    {
        var left = EncinaError.New("same");
        var right = EncinaError.New("same", exception: null);

        left.GetHashCode().ShouldBe(right.GetHashCode());
        new[] { left, right }.Distinct().Count().ShouldBe(1);
    }

    [Fact]
    public void Equals_SameCodeDifferentMessage_AreNotEqual()
    {
        var left = EncinaErrors.Create("orders.not_found", ErrorCategory.NotFound, "one");
        var right = EncinaErrors.Create("orders.not_found", ErrorCategory.NotFound, "two");

        left.ShouldNotBe(right);
        new[] { left, right }.Distinct().Count().ShouldBe(2);
    }

    [Fact]
    public void GetHashCode_NullAndEmptyExceptionMessages_AreEqualAndHashEqual()
    {
        // LanguageExt treats a null exception message as an empty one.
        var left = EncinaError.New("same", new NullMessageException());
        var right = EncinaError.New("same", new InvalidOperationException(string.Empty));

        left.ShouldBe(right);
        left.GetHashCode().ShouldBe(right.GetHashCode());
    }

    [Fact]
    public void Equals_DifferentExposedCauseOnly_AreNotEqual()
    {
        var left = EncinaErrors.Create("store.failure", ErrorCategory.Internal, "same", new TimeoutException("a"));
        var right = EncinaErrors.Create("store.failure", ErrorCategory.Internal, "same", new TimeoutException("b"));

        left.ShouldNotBe(right);
    }

    [Fact]
    public void Equals_DifferentMetadataExceptionOnly_AreNotEqual()
    {
        // Same exposed cause; only the internal metadata exception differs.
        var left = EncinaErrors.Create("store.failure", ErrorCategory.Internal, "bang", new TimeoutException("boom"));
        var right = EncinaError.New("bang", new TimeoutException("boom"));

        left.ShouldNotBe(right);
    }

    [Fact]
    public void Equals_WithAndWithoutException_AreNotEqual()
    {
        EncinaError.New("same").ShouldNotBe(EncinaError.New("same", new InvalidOperationException("same")));
    }

    private sealed class NullMessageException : Exception
    {
        public override string Message => null!;
    }

    [Fact]
    public void ContainingRecord_ToString_PrintsNoMessage()
    {
        var failure = new ShardFailure("shard-1", EncinaError.New(KnownMessage));

        var text = failure.ToString();

        text.ShouldContain("shard-1");
        text.ShouldContain("Encina.unknown");
        text.ShouldNotContain("Jane Roe");
        text.ShouldNotContain(KnownMessage);
    }

    [Fact]
    public void Type_IsSealedReferenceType()
    {
        typeof(EncinaError).IsClass.ShouldBeTrue();
        typeof(EncinaError).IsSealed.ShouldBeTrue();
    }
}
