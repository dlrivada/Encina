using System.Globalization;
using System.Linq.Expressions;
using Encina.DomainModeling;
using Encina.Testing.Shouldly;

namespace Encina.UnitTests.DomainModeling;

/// <summary>
/// Unit tests for the domain DSL: builders, builder errors, extensions and value types.
/// </summary>
public class DomainDslTests
{
    private static readonly DateOnly Day = new(2026, 1, 10);

    private static readonly TimeOnly Noon = new(12, 0);

    private sealed class Order(Guid id) : AggregateRoot<Guid>(id);

    private sealed class Rule(bool satisfied, string message) : IBusinessRule
    {
        public string ErrorCode => "RULE";

        public string ErrorMessage => message;

        public bool IsSatisfied() => satisfied;
    }

    private sealed class NameBuilder : DomainBuilder<string, NameBuilder>
    {
        private string? _name;

        protected override NameBuilder This => this;

        public NameBuilder Named(string name)
        {
            _name = name;
            return This;
        }

        public override Either<DomainBuilderError, string> Build()
            => _name is null ? DomainBuilderError.MissingValue("Name") : _name;
    }

    private sealed class OrderBuilder : AggregateBuilder<Order, Guid, OrderBuilder>
    {
        public static readonly Guid OrderId = Guid.NewGuid();

        protected override OrderBuilder This => this;

        public OrderBuilder With(IBusinessRule rule) => AddRule(rule);

        public OrderBuilder WithWhen(bool condition, IBusinessRule rule) => AddRuleWhen(condition, rule);

        public OrderBuilder WithFactory(bool condition, Func<IBusinessRule> factory) => AddRuleWhen(condition, factory);

        protected override Either<DomainBuilderError, Order> CreateAggregate() => new Order(OrderId);
    }

    private sealed class LongerThanTwo : Specification<string>
    {
        public override Expression<Func<string, bool>> ToExpression() => value => value.Length > 2;
    }

    // The range types format with the current culture, so the text assertions pin it.
    private static string InvariantText(object value)
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        try
        {
            return value.ToString()!;
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void BuildOrThrow_BuildSucceeds_ReturnsValue()
        => new NameBuilder().Named("widget").BuildOrThrow().ShouldBe("widget");

    [Fact]
    public void BuildOrThrow_BuildFails_ThrowsWithTheErrorMessage()
        => Should.Throw<InvalidOperationException>(() => new NameBuilder().BuildOrThrow())
            .Message.ShouldBe("Required value 'Name' was not provided");

    [Fact]
    public void AggregateBuild_AllRulesSatisfied_CreatesTheAggregate()
    {
        var builder = new OrderBuilder()
            .With(new Rule(true, "a"))
            .WithWhen(true, new Rule(true, "b"))
            .WithFactory(true, () => new Rule(true, "c"));

        var result = builder.Build();

        result.ShouldBeRight().Id.ShouldBe(OrderBuilder.OrderId);
    }

    [Fact]
    public void AggregateBuild_BrokenRules_ReturnsEveryViolation()
    {
        var builder = new OrderBuilder()
            .With(new Rule(false, "first"))
            .WithWhen(true, new Rule(false, "second"))
            .WithFactory(true, () => new Rule(false, "third"));

        var error = builder.Build().ShouldBeLeft();

        error.ErrorCode.ShouldBe("BUILDER_RULES_VIOLATED");
        error.Details.ShouldBe(["first", "second", "third"]);
        error.Message.ShouldBe("Business rules violated: first; second; third");
    }

    [Fact]
    public void AddRuleWhen_ConditionFalse_NeitherAddsTheRuleNorCallsTheFactory()
    {
        var factoryCalls = 0;

        var result = new OrderBuilder()
            .WithWhen(false, new Rule(false, "ignored"))
            .WithFactory(false, () =>
            {
                factoryCalls++;
                return new Rule(false, "ignored");
            })
            .Build();

        result.IsRight.ShouldBeTrue();
        factoryCalls.ShouldBe(0);
    }

    [Fact]
    public void BuilderErrorFactories_DescribeEachFailure()
    {
        DomainBuilderError.ValidationFailed("bad").ShouldBe(
            new DomainBuilderError("Validation failed: bad", "BUILDER_VALIDATION_FAILED"));
        DomainBuilderError.InvalidState("closed").ShouldBe(
            new DomainBuilderError("Invalid builder state: closed", "BUILDER_INVALID_STATE"));
        DomainBuilderError.MissingValue("Id").ErrorCode.ShouldBe("BUILDER_MISSING_VALUE");
    }

    [Theory]
    [InlineData("abc", true)]
    [InlineData("ab", false)]
    public void SpecificationExtensions_AgreeWithTheSpecification(string value, bool expected)
    {
        var specification = new LongerThanTwo();

        value.Is(specification).ShouldBe(expected);
        value.Satisfies(specification).ShouldBe(expected);
        value.Violates(specification).ShouldBe(!expected);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RuleExtensions_AgreeWithTheRule(bool satisfied)
    {
        var rule = new Rule(satisfied, "m");

        rule.Passes().ShouldBe(satisfied);
        rule.Fails().ShouldBe(!satisfied);
    }

    [Fact]
    public void EnsureValid_ConditionDecidesTheSide()
    {
        5.EnsureValid(v => v > 0, "positive").ShouldBeRight().ShouldBe(5);
        (-5).EnsureValid(v => v > 0, "positive").ShouldBeLeft().Message.ShouldBe("Validation failed: positive");
    }

    [Fact]
    public void EnsureNotNull_ReturnsTheValueOrMissingValue()
    {
        "x".EnsureNotNull("Name").ShouldBeRight().ShouldBe("x");
        ((string?)null).EnsureNotNull("Name").ShouldBeLeft().ErrorCode.ShouldBe("BUILDER_MISSING_VALUE");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void EnsureNotEmpty_BlankString_ReturnsMissingValue(string? value)
        => value.EnsureNotEmpty("Name").ShouldBeLeft().ErrorCode.ShouldBe("BUILDER_MISSING_VALUE");

    [Fact]
    public void EnsureNotEmpty_NonBlankString_ReturnsIt()
        => "x".EnsureNotEmpty("Name").ShouldBeRight().ShouldBe("x");

    [Fact]
    public void EnsureNotEmpty_Collection_RequiresAtLeastOneElement()
    {
        IReadOnlyList<int> items = [1];

        items.EnsureNotEmpty("Items").ShouldBeRight().ShouldBe(items);
        ((IReadOnlyList<int>)[]).EnsureNotEmpty("Items").ShouldBeLeft()
            .Message.ShouldBe("Validation failed: Items cannot be empty");
        ((IReadOnlyList<int>?)null).EnsureNotEmpty("Items").ShouldBeLeft()
            .ErrorCode.ShouldBe("BUILDER_VALIDATION_FAILED");
    }

    [Fact]
    public void Quantity_Create_RejectsNegativeValues()
    {
        Quantity.Create(3).ShouldBeRight().Value.ShouldBe(3);
        Quantity.Create(0).ShouldBeRight().ShouldBe(Quantity.Zero);
        Quantity.Create(-1).ShouldBeLeft().ShouldBe("Quantity cannot be negative");
        Should.Throw<ArgumentOutOfRangeException>(() => Quantity.From(-1));
    }

    [Fact]
    public void Quantity_Arithmetic_FloorsSubtractionAtZero()
    {
        var two = Quantity.From(2);
        var five = Quantity.From(5);

        (five + two).Value.ShouldBe(7);
        (five - two).Value.ShouldBe(3);
        (two - five).ShouldBe(Quantity.Zero);
        (five * 3).Value.ShouldBe(15);
        Should.Throw<ArgumentOutOfRangeException>(() => five.Multiply(-1));
    }

    [Fact]
    public void Quantity_ComparisonsAndEquality_FollowTheValue()
    {
        var one = Quantity.One;
        var two = Quantity.From(2);

        (one < two).ShouldBeTrue();
        (two > one).ShouldBeTrue();
        (one <= Quantity.From(1)).ShouldBeTrue();
        (two >= one).ShouldBeTrue();
        (one >= Quantity.From(1)).ShouldBeTrue();
        (one == Quantity.From(1)).ShouldBeTrue();
        (one != two).ShouldBeTrue();
        (two < one).ShouldBeFalse();
        (one > two).ShouldBeFalse();
        (one == two).ShouldBeFalse();
        (one != Quantity.From(1)).ShouldBeFalse();
        two.IsGreaterThan(one).ShouldBeTrue();
        one.IsGreaterThan(Quantity.From(1)).ShouldBeFalse();
        one.IsZero.ShouldBeFalse();
        one.Equals((object)Quantity.From(1)).ShouldBeTrue();
        one.Equals((object)"1").ShouldBeFalse();
        one.GetHashCode().ShouldBe(Quantity.From(1).GetHashCode());
        two.ToString().ShouldBe("2");
        Quantity.Zero.IsZero.ShouldBeTrue();
        Quantity.Zero.IsPositive.ShouldBeFalse();
        one.IsPositive.ShouldBeTrue();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Percentage_OutOfRange_IsRejected(int value)
    {
        Percentage.Create(value).ShouldBeLeft().ShouldBe("Percentage must be between 0 and 100");
        Should.Throw<ArgumentOutOfRangeException>(() => Percentage.From(value));
    }

    [Fact]
    public void Percentage_AppliesAndComplements()
    {
        var quarter = Percentage.Create(25).ShouldBeRight();

        Percentage.Create(0).ShouldBeRight().ShouldBe(Percentage.Zero);
        Percentage.Create(100).ShouldBeRight().ShouldBe(Percentage.Full);
        Percentage.From(100).ShouldBe(Percentage.Full);
        quarter.ApplyTo(200m).ShouldBe(50m);
        quarter.AsFraction.ShouldBe(0.25m);
        quarter.Complement.ShouldBe(Percentage.From(75));
        quarter.ToString().ShouldBe("25%");
    }

    [Fact]
    public void Percentage_ComparisonsAndEquality_FollowTheValue()
    {
        var half = Percentage.Half;
        var full = Percentage.Full;

        (half < full).ShouldBeTrue();
        (full > half).ShouldBeTrue();
        (half <= Percentage.From(50)).ShouldBeTrue();
        (full >= half).ShouldBeTrue();
        (half >= Percentage.From(50)).ShouldBeTrue();
        (half == Percentage.From(50)).ShouldBeTrue();
        (half != Percentage.Zero).ShouldBeTrue();
        (full < half).ShouldBeFalse();
        (half > full).ShouldBeFalse();
        (half == full).ShouldBeFalse();
        (half != Percentage.From(50)).ShouldBeFalse();
        half.Equals((object)Percentage.From(50)).ShouldBeTrue();
        half.Equals((object)50m).ShouldBeFalse();
        half.GetHashCode().ShouldBe(Percentage.From(50).GetHashCode());
    }

    [Fact]
    public void DateRange_EndBeforeStart_IsRejected()
    {
        DateRange.Create(Day, Day.AddDays(-1)).ShouldBeLeft().ShouldBe("End date cannot be before start date");
        Should.Throw<ArgumentException>(() => DateRange.From(Day, Day.AddDays(-1))).ParamName.ShouldBe("end");
        Should.Throw<ArgumentOutOfRangeException>(() => DateRange.Days(Day, 0));
    }

    [Fact]
    public void DateRange_Factories_CountDaysInclusively()
    {
        DateRange.Create(Day, Day.AddDays(2)).ShouldBeRight().TotalDays.ShouldBe(3);
        DateRange.From(Day, Day).ShouldBe(DateRange.SingleDay(Day));
        DateRange.Days(Day, 3).End.ShouldBe(Day.AddDays(2));
        DateRange.Days(Day, 3).ExtendBy(2).TotalDays.ShouldBe(5);
    }

    [Fact]
    public void DateRange_ContainmentAndOverlap_IncludeTheBoundaries()
    {
        var range = DateRange.Days(Day, 5);

        range.Contains(Day).ShouldBeTrue();
        range.Contains(Day.AddDays(4)).ShouldBeTrue();
        range.Contains(Day.AddDays(5)).ShouldBeFalse();
        range.Contains(Day.AddDays(-1)).ShouldBeFalse();
        range.Overlaps(DateRange.SingleDay(Day.AddDays(-1))).ShouldBeFalse();
        range.FullyContains(DateRange.Days(Day.AddDays(-1), 3)).ShouldBeFalse();
        range.FullyContains(DateRange.Days(Day.AddDays(1), 2)).ShouldBeTrue();
        range.FullyContains(DateRange.Days(Day.AddDays(1), 9)).ShouldBeFalse();
        range.Overlaps(DateRange.SingleDay(Day.AddDays(4))).ShouldBeTrue();
        range.Overlaps(DateRange.SingleDay(Day.AddDays(5))).ShouldBeFalse();
    }

    [Fact]
    public void DateRange_Intersect_ReturnsTheSharedDaysOrNone()
    {
        var range = DateRange.Days(Day, 5);
        var later = DateRange.Days(Day.AddDays(3), 5);

        range.Intersect(later).ShouldBe(Option<DateRange>.Some(DateRange.Days(Day.AddDays(3), 2)));
        later.Intersect(range).ShouldBe(Option<DateRange>.Some(DateRange.Days(Day.AddDays(3), 2)));
        range.Intersect(DateRange.SingleDay(Day.AddDays(9))).IsNone.ShouldBeTrue();
    }

    [Fact]
    public void DateRange_EqualityAndText_UseBothEnds()
    {
        var range = DateRange.Days(Day, 2);

        (range == DateRange.Days(Day, 2)).ShouldBeTrue();
        (range != DateRange.Days(Day, 3)).ShouldBeTrue();
        range.Equals((object)DateRange.Days(Day, 2)).ShouldBeTrue();
        range.Equals((object)Day).ShouldBeFalse();
        range.GetHashCode().ShouldBe(DateRange.Days(Day, 2).GetHashCode());
        InvariantText(range).ShouldBe("2026-01-10 to 2026-01-11");
    }

    [Fact]
    public void TimeRange_EndNotAfterStart_IsRejected()
    {
        TimeRange.Create(Noon, Noon).ShouldBeLeft().ShouldBe("End time must be after start time");
        Should.Throw<ArgumentException>(() => TimeRange.From(Noon, Noon)).ParamName.ShouldBe("end");
    }

    [Fact]
    public void TimeRange_ContainsAndOverlaps_TreatTouchingRangesAsApart()
    {
        var range = TimeRange.Create(Noon, Noon.AddHours(2)).ShouldBeRight();

        range.Duration.ShouldBe(TimeSpan.FromHours(2));
        range.Contains(Noon).ShouldBeTrue();
        range.Contains(Noon.AddHours(2)).ShouldBeTrue();
        range.Contains(Noon.AddHours(3)).ShouldBeFalse();
        range.Contains(Noon.AddHours(-1)).ShouldBeFalse();
        range.Overlaps(TimeRange.From(Noon.AddHours(-2), Noon)).ShouldBeFalse();
        range.Overlaps(TimeRange.From(Noon.AddHours(1), Noon.AddHours(3))).ShouldBeTrue();
        range.Overlaps(TimeRange.From(Noon.AddHours(2), Noon.AddHours(3))).ShouldBeFalse();
    }

    [Fact]
    public void TimeRange_EqualityAndText_UseBothEnds()
    {
        var range = TimeRange.From(Noon, Noon.AddHours(1));

        (range == TimeRange.From(Noon, Noon.AddHours(1))).ShouldBeTrue();
        (range != TimeRange.From(Noon, Noon.AddHours(2))).ShouldBeTrue();
        range.Equals((object)TimeRange.From(Noon, Noon.AddHours(1))).ShouldBeTrue();
        range.Equals((object)Noon).ShouldBeFalse();
        range.GetHashCode().ShouldBe(TimeRange.From(Noon, Noon.AddHours(1)).GetHashCode());
        InvariantText(range).ShouldBe("12:00 - 13:00");
    }
}
