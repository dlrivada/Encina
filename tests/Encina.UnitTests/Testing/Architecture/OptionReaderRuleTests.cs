using System.Linq.Expressions;

using Encina.Testing.Architecture;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

using Shouldly;

namespace Encina.UnitTests.Testing.Architecture;

/// <summary>
/// Unit tests of <see cref="OptionReaderRule"/> (#3480) over the small real option types of
/// <see cref="OptionReaderRuleFixtures"/>: read, unread, validator-only, copy-only, bound-only and member-read properties.
/// </summary>
public sealed class OptionReaderRuleTests
{
    private const string Prefix = "Encina.UnitTests::Encina.UnitTests.Testing.Architecture.OptionReaderRuleFixtures+";

    private static readonly Lazy<Dictionary<string, OptionPropertyReadResult>> Results = new(() =>
        OptionReaderRule.Analyze([typeof(OptionReaderRuleFixtures)]).ToDictionary(static result => result.Id, StringComparer.Ordinal));

    [Theory]
    [InlineData("ReadOptions.Value")]
    [InlineData("ContractOptions.Limit")]
    [InlineData("BaseOptions.Depth")]
    [InlineData("DerivedOptions.Depth")]
    [InlineData("LambdaOptions.Name")]
    [InlineData("ExpressionOptions.Value")]
    [InlineData("GenericOptions`1.Item")]
    [InlineData("SourceOptions.CopiedToRead")]
    [InlineData("TargetSettings.Used")]
    public void APropertyWithAReaderOutsideItsType_IsRead(string member) =>
        Kind(member).ShouldBe(OptionPropertyReadKind.Read);

    [Fact]
    public void APropertyNothingReads_IsUnread()
    {
        var result = Result("UnreadOptions.Value");

        result.Kind.ShouldBe(OptionPropertyReadKind.Unread);
        result.IsUnread.ShouldBeTrue();
        result.CopiedInto.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("ValidatedOptions.Value")]
    [InlineData("NamedOptions.Value")]
    [InlineData("GenericValidatedOptions.Value")]
    public void APropertyOnlyItsValidatorReads_IsValidatorOnly(string member)
    {
        Kind(member).ShouldBe(OptionPropertyReadKind.ValidatorOnly);
        Result(member).IsUnread.ShouldBeTrue();
    }

    [Fact]
    public void APropertyCopiedIntoAnUnreadOption_IsCopyOnly()
    {
        var result = Result("SourceOptions.Copied");

        result.Kind.ShouldBe(OptionPropertyReadKind.CopyOnly);
        result.CopiedInto.ShouldBe([Prefix + "TargetSettings.Unused"]);
        Kind("TargetSettings.Unused").ShouldBe(OptionPropertyReadKind.Unread);
    }

    [Fact]
    public void ACopyChain_IsReadWhenItsLastLinkIsRead()
    {
        Kind("SourceOptions.Chained").ShouldBe(OptionPropertyReadKind.Read);
        Kind("TargetSettings.Middle").ShouldBe(OptionPropertyReadKind.Read);
    }

    [Fact]
    public void APropertyOnlyBoundThroughConfigurationBind_IsUnread() =>
        Kind("BoundConfiguration.Url").ShouldBe(OptionPropertyReadKind.Unread);

    [Fact]
    public void APropertyReadOnlyByToString_IsUnread() =>
        Kind("DerivedOptions.Self").ShouldBe(OptionPropertyReadKind.Unread);

    [Fact]
    public void APropertyReadByAMemberOfItsTypeThatOutsideCodeCalls_IsRead() =>
        Kind("MemberOptions.Name").ShouldBe(OptionPropertyReadKind.Read);

    [Fact]
    public void APropertyReadByAMemberOfItsTypeThatNobodyCalls_IsUnread() =>
        Kind("MemberOptions.Hidden").ShouldBe(OptionPropertyReadKind.Unread);

    [Fact]
    public void APropertyReadByAnAsyncMemberOfItsType_IsRead() =>
        Kind("MemberOptions.Delay").ShouldBe(OptionPropertyReadKind.Read);

    [Fact]
    public void AViewWhoseFieldAMemberCalledFromOutsideReads_IsRead() =>
        Kind("ViewOptions.Items").ShouldBe(OptionPropertyReadKind.Read);

    [Fact]
    public void TypesAndPropertiesAHostCannotSet_AreNotAnalyzed()
    {
        Results.Value.Keys.ShouldNotContain(Prefix + "NotAHolder.Value");
        Results.Value.Keys.ShouldNotContain(Prefix + "HiddenOptions.Value");
        Results.Value.Keys.ShouldNotContain(Prefix + "ReadOptions.Item");
        Results.Value.Keys.ShouldNotContain(Prefix + "ReadOptions.Shared");
        Results.Value.Keys.ShouldNotContain(Prefix + "ReadOptions.IsSet");
    }

    [Theory]
    [InlineData("ReadOptions.Names")]
    [InlineData("ReadOptions.Views")]
    public void AGetOnlyCollectionTheHostFills_IsAnalyzed(string member) =>
        Kind(member).ShouldBe(OptionPropertyReadKind.Unread);

    [Fact]
    public void Results_AreOrderedById_AndDescribeThemselves()
    {
        var ids = OptionReaderRule.Analyze([typeof(OptionReaderRuleFixtures)]).Select(static result => result.Id).ToList();

        ids.ShouldBe(ids.Order(StringComparer.Ordinal).ToList());
        var unread = Result("UnreadOptions.Value");
        unread.AssemblyName.ShouldBe("Encina.UnitTests");
        unread.TypeName.ShouldBe(typeof(OptionReaderRuleFixtures.UnreadOptions).FullName);
        unread.PropertyName.ShouldBe("Value");
        unread.ToString().ShouldBe(Prefix + "UnreadOptions.Value (Unread)");
    }

    [Fact]
    public void AnalyzeAssemblies_ScansTheTypesOfEachAssembly() =>
        OptionReaderRule.Analyze([typeof(OptionReaderRule).Assembly]).ShouldBeEmpty("Encina.Testing.Architecture declares no option types");

    [Theory]
    [InlineData("NatsOptions", true)]
    [InlineData("CacheSettings", true)]
    [InlineData("MessagingConfiguration", true)]
    [InlineData("CacheOptions`1", true)]
    [InlineData("OptionsBuilder", false)]
    [InlineData("OutboxMessage", false)]
    [InlineData("Options`", true)]
    public void IsOptionTypeName_MatchesTheThreeSuffixes(string name, bool expected) =>
        OptionReaderRule.IsOptionTypeName(name).ShouldBe(expected);

    [Fact]
    public void CompareWithBaseline_IsEmptyWhenTheSetsMatch() =>
        OptionReaderRule.CompareWithBaseline(["b", "a"], ["a", "b"]).ShouldBeEmpty();

    [Fact]
    public void CompareWithBaseline_FailsOnANewUnreadProperty()
    {
        var violations = OptionReaderRule.CompareWithBaseline(["a", "new"], ["a"]);

        violations.Count.ShouldBe(1);
        violations[0].ShouldStartWith("New unread option property 'new'");
    }

    [Fact]
    public void CompareWithBaseline_FailsOnABaselineEntryThatIsNoLongerUnread()
    {
        var violations = OptionReaderRule.CompareWithBaseline(["a"], ["a", "fixed"]);

        violations.Count.ShouldBe(1);
        violations[0].ShouldStartWith("'fixed' is in the baseline but is no longer unread");
    }

    [Fact]
    public void CompareWithBaseline_FailsOnADuplicatedBaselineEntry() =>
        OptionReaderRule.CompareWithBaseline(["a"], ["a", "a"]).ShouldBe(["'a' is listed 2 times in the baseline."]);

    private static OptionPropertyReadResult Result(string member) => Results.Value[Prefix + member];

    private static OptionPropertyReadKind Kind(string member) => Result(member).Kind;
}

/// <summary>Real option types and readers for <see cref="OptionReaderRuleTests"/>; only their IL matters.</summary>
#pragma warning disable CA1034 // Nested types keep the fixtures out of every other scan of this assembly.
public static class OptionReaderRuleFixtures
{
    public sealed class ReadOptions
    {
        private readonly List<string> _views = [];

        public static int Shared { get; set; }

        public int Value { get; set; }

        public bool IsSet => Value > 0;

        public List<string> Names { get; } = [];

        public IReadOnlyList<string> Views => _views;

        public int this[int index] => index;

        public void AddView(string view) => _views.Add(view);
    }

    public sealed class UnreadOptions { public int Value { get; set; } }

    public sealed class ValidatedOptions { public int Value { get; set; } }

    public sealed class ValidatedOptionsCheck : IValidateOptions<ValidatedOptions>
    {
        public ValidateOptionsResult Validate(string? name, ValidatedOptions options) =>
            options.Value < 0 ? ValidateOptionsResult.Fail("negative") : ValidateOptionsResult.Success;
    }

    public sealed class NamedOptions { public int Value { get; set; } }

    public sealed class NamedOptionsValidator { public static bool IsValid(NamedOptions options) => options.Value > 0; }

    public sealed class GenericValidatedOptions { public int Value { get; set; } }

    public abstract class RuleSet<T> { public abstract bool Check(T item); }

    public sealed class GenericRulesValidator : RuleSet<GenericValidatedOptions>
    {
        public override bool Check(GenericValidatedOptions item) => item.Value > 0;
    }

    public sealed class SourceOptions
    {
        public int Copied { get; set; }

        public int CopiedToRead { get; set; }

        public int Chained { get; set; }
    }

    public sealed class TargetSettings
    {
        public int Unused { get; set; }

        public int Used { get; set; }

        public int Middle { get; set; }

        public int Last { get; set; }
    }

    public sealed class BoundConfiguration { public string? Url { get; set; } }

    public interface IContract { int Limit { get; } }

    public sealed class ContractOptions : IContract { public int Limit { get; set; } }

    public class BaseOptions { public virtual int Depth { get; set; } }

    public sealed class DerivedOptions : BaseOptions
    {
        public override int Depth { get; set; }

        public int Self { get; set; }

        public override string ToString() => Self.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    public sealed class MemberOptions
    {
        public string Name { get; set; } = string.Empty;

        public int Hidden { get; set; }

        public int Delay { get; set; }

        public string Describe() => Format();

        public int Twice() => Hidden * 2;

        public async Task<int> WaitAsync()
        {
            await Task.Yield();
            return Delay;
        }

        private string Format() => Name.ToUpperInvariant();
    }

    public sealed class ViewOptions
    {
        private readonly List<string> _items = [];

        public IReadOnlyList<string> Items => _items;

        public bool Has(string item) => _items.Contains(item);
    }

    public sealed class LambdaOptions { public string Name { get; set; } = string.Empty; }

    public sealed class ExpressionOptions { public int Value { get; set; } }

    public sealed class GenericOptions<T> { public T? Item { get; set; } }

    public sealed class NotAHolder { public int Value { get; set; } }

    internal sealed class HiddenOptions { public int Value { get; set; } }

    public static class Consumer
    {
        public static int Read(ReadOptions options, IContract contract, BaseOptions baseOptions, GenericOptions<int> generic, NotAHolder holder) =>
            options.Value + contract.Limit + baseOptions.Depth + generic.Item + holder.Value;

        public static TargetSettings Copy(SourceOptions source) => new()
        {
            Unused = source.Copied,
            Used = source.CopiedToRead,
            Middle = source.Chained
        };

        public static TargetSettings CopyOn(TargetSettings target) => new() { Last = target.Middle };

        public static int ReadTarget(TargetSettings target) => target.Used + target.Last;

        public static void Bind(IConfiguration configuration, BoundConfiguration bound) => configuration.Bind(bound);

        public static Func<string> Lazy(LambdaOptions options) => () => options.Name;

        public static Expression<Func<ExpressionOptions, int>> Select() => options => options.Value;

        public static async Task<string> UseMembers(MemberOptions options, ViewOptions view) =>
            $"{options.Describe()}{await options.WaitAsync()}{view.Has("a")}";
    }
}
#pragma warning restore CA1034
