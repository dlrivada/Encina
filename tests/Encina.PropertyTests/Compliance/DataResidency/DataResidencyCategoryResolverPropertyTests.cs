using Encina.Compliance.DataResidency;

using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;

namespace Encina.PropertyTests.Compliance.DataResidency;

public class DataResidencyCategoryResolverPropertyTests
{
    private static readonly Type[] AllTypes =
        [.. typeof(DataResidencyCategoryResolver).Assembly.GetTypes()
            .Concat(typeof(DataResidencyCategoryResolverPropertyTests).Assembly.GetTypes())
            .Where(t => !t.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), inherit: false))
            .Distinct()];

    [Property(MaxTest = 200)]
    public Property DefaultFor_IsInjectivePerType()
    {
        var types = Gen.Elements(AllTypes).ToArbitrary();

        return Prop.ForAll(types, types, (a, b) =>
            a == b || DataResidencyCategoryResolver.DefaultFor(a) != DataResidencyCategoryResolver.DefaultFor(b));
    }

    [Property(MaxTest = 100)]
    public Property Resolve_ExplicitResidencyCategory_AlwaysWins()
    {
        var names = Gen.Elements("a", "health", "x.y", "Command").ToArbitrary();

        return Prop.ForAll(names, names, (residency, noCross) =>
            DataResidencyCategoryResolver.Resolve(residency, noCross, typeof(string)) == residency);
    }

    [Property(MaxTest = 100)]
    public Property Resolve_IsDeterministic()
    {
        var types = Gen.Elements(AllTypes).ToArbitrary();

        return Prop.ForAll(types, type =>
            DataResidencyCategoryResolver.Resolve(type) == DataResidencyCategoryResolver.Resolve(type));
    }
}
