using Encina.Testing.FsCheck;
using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;

namespace Encina.PropertyTests.Core;

/// <summary>
/// Property tests of the hash code contract of <see cref="EncinaError"/> (#4977): equal errors have equal hash codes,
/// for any code, message and optional exception.
/// </summary>
/// <remarks>
/// The values come from small pools, so independently generated errors are often equal.
/// </remarks>
public sealed class EncinaErrorHashProperties : PropertyTestBase
{
    private static readonly string?[] Codes = [null, "orders.failed", "orders.not_found"];
    private static readonly string[] Messages = ["", "boom", "bang"];

    private static Gen<ErrorSpec> SpecGen =>
        from code in Gen.Elements(Codes)
        from message in Gen.Elements(Messages)
        from cause in Gen.Elements(Enum.GetValues<CauseKind>())
        from causeMessage in Gen.Elements(Messages)
        select new ErrorSpec(code, message, cause, causeMessage);

    private static Arbitrary<(ErrorSpec, ErrorSpec)> PairArb => Arb.From(
        from left in SpecGen
        from right in SpecGen
        select (left, right));

    private static Arbitrary<ErrorSpec> SpecArb => Arb.From(SpecGen);

    [EncinaProperty]
    public Property EqualErrors_HaveEqualHashCodes()
    {
        return Prop.ForAll(PairArb, pair =>
        {
            var left = pair.Item1.Build();
            var right = pair.Item2.Build();

            return !left.Equals(right) || left.GetHashCode() == right.GetHashCode();
        });
    }

    [EncinaProperty]
    public Property ErrorsDifferingOnlyInTheExceptionType_AreEqualAndHashEqual()
    {
        return Prop.ForAll(SpecArb, spec =>
        {
            var left = (spec with { Cause = CauseKind.Timeout }).Build();
            var right = (spec with { Cause = CauseKind.InvalidOperation }).Build();

            return left.Equals(right) && left.GetHashCode() == right.GetHashCode();
        });
    }

    private enum CauseKind
    {
        None,
        Timeout,
        InvalidOperation
    }

    private sealed record ErrorSpec(string? Code, string Message, CauseKind Cause, string CauseMessage)
    {
        public EncinaError Build()
        {
            Exception? exception = Cause switch
            {
                CauseKind.Timeout => new TimeoutException(CauseMessage),
                CauseKind.InvalidOperation => new InvalidOperationException(CauseMessage),
                _ => null
            };

            return Code is null
                ? EncinaError.New(Message, exception)
                : EncinaErrors.Create(Code, ErrorCategory.Internal, Message, exception);
        }
    }
}
