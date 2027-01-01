using Encina.DomainModeling;
using LanguageExt;

namespace Encina.GuardTests.DomainModeling;

/// <summary>
/// Guard tests for the argument checks of the domain DSL (builders, extensions and value types).
/// </summary>
public class DomainDslGuardTests
{
    private static readonly DateOnly Day = new(2026, 1, 10);

    private static readonly TimeOnly Noon = new(12, 0);

    private sealed class Order(Guid id) : AggregateRoot<Guid>(id);

    private sealed class OrderBuilder : AggregateBuilder<Order, Guid, OrderBuilder>
    {
        protected override OrderBuilder This => this;

        public OrderBuilder With(IBusinessRule rule) => AddRule(rule);

        public OrderBuilder WithWhen(bool condition, IBusinessRule rule) => AddRuleWhen(condition, rule);

        public OrderBuilder WithFactory(bool condition, Func<IBusinessRule> ruleFactory)
            => AddRuleWhen(condition, ruleFactory);

        protected override Either<DomainBuilderError, Order> CreateAggregate() => new Order(Guid.NewGuid());
    }

    private sealed class NonEmpty : Specification<string>
    {
        public override System.Linq.Expressions.Expression<Func<string, bool>> ToExpression()
            => value => value.Length > 0;
    }

    [Fact]
    public void AddRule_NullRule_Throws()
        => Should.Throw<ArgumentNullException>(() => new OrderBuilder().With(null!))
            .ParamName.ShouldBe("rule");

    [Fact]
    public void AddRuleWhen_TrueAndNullRule_Throws()
        => Should.Throw<ArgumentNullException>(() => new OrderBuilder().WithWhen(true, null!))
            .ParamName.ShouldBe("rule");

    [Fact]
    public void AddRuleWhen_FalseAndNullRule_IsIgnoredAndBuilds()
        => new OrderBuilder().WithWhen(false, null!).Build().IsRight.ShouldBeTrue();

    [Fact]
    public void AddRuleWhenFactory_TrueAndNullFactory_Throws()
        => Should.Throw<ArgumentNullException>(() => new OrderBuilder().WithFactory(true, null!))
            .ParamName.ShouldBe("ruleFactory");

    [Fact]
    public void AddRuleWhenFactory_FalseAndNullFactory_IsIgnoredAndBuilds()
        => new OrderBuilder().WithFactory(false, null!).Build().IsRight.ShouldBeTrue();

    [Fact]
    public void Is_NullEntity_Throws()
        => Should.Throw<ArgumentNullException>(() => ((string)null!).Is(new NonEmpty()))
            .ParamName.ShouldBe("entity");

    [Fact]
    public void Is_NullSpecification_Throws()
        => Should.Throw<ArgumentNullException>(() => "a".Is(null!))
            .ParamName.ShouldBe("specification");

    [Fact]
    public void Satisfies_NullSpecification_Throws()
        => Should.Throw<ArgumentNullException>(() => "a".Satisfies(null!))
            .ParamName.ShouldBe("specification");

    [Fact]
    public void Violates_NullSpecification_Throws()
        => Should.Throw<ArgumentNullException>(() => "a".Violates(null!))
            .ParamName.ShouldBe("specification");

    [Fact]
    public void Passes_NullRule_Throws()
        => Should.Throw<ArgumentNullException>(() => ((IBusinessRule)null!).Passes())
            .ParamName.ShouldBe("rule");

    [Fact]
    public void Fails_NullRule_Throws()
        => Should.Throw<ArgumentNullException>(() => ((IBusinessRule)null!).Fails())
            .ParamName.ShouldBe("rule");

    [Fact]
    public void EnsureValid_NullCondition_Throws()
        => Should.Throw<ArgumentNullException>(() => 1.EnsureValid(null!, "message"))
            .ParamName.ShouldBe("condition");

    [Fact]
    public void EnsureValid_NullErrorMessage_Throws()
        => Should.Throw<ArgumentNullException>(() => 1.EnsureValid(_ => true, null!))
            .ParamName.ShouldBe("errorMessage");

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void EnsureValid_BlankErrorMessage_Throws(string errorMessage)
        => Should.Throw<ArgumentException>(() => 1.EnsureValid(_ => true, errorMessage))
            .ParamName.ShouldBe("errorMessage");

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void EnsureNotNull_BlankPropertyName_Throws(string propertyName)
        => Should.Throw<ArgumentException>(() => "a".EnsureNotNull(propertyName))
            .ParamName.ShouldBe("propertyName");

    [Fact]
    public void EnsureNotNull_NullValue_ReturnsMissingValueError()
        => ((string?)null).EnsureNotNull("Name")
            .Match(Right: _ => string.Empty, Left: error => error.ErrorCode)
            .ShouldBe("BUILDER_MISSING_VALUE");

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void EnsureNotEmptyString_BlankPropertyName_Throws(string propertyName)
        => Should.Throw<ArgumentException>(() => "a".EnsureNotEmpty(propertyName))
            .ParamName.ShouldBe("propertyName");

    [Fact]
    public void EnsureNotEmptyString_NullValue_ReturnsMissingValueError()
        => ((string?)null).EnsureNotEmpty("Name")
            .Match(Right: _ => string.Empty, Left: error => error.ErrorCode)
            .ShouldBe("BUILDER_MISSING_VALUE");

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void EnsureNotEmptyList_BlankPropertyName_Throws(string propertyName)
        => Should.Throw<ArgumentException>(() => new List<int> { 1 }.AsReadOnly().EnsureNotEmpty<int>(propertyName))
            .ParamName.ShouldBe("propertyName");

    [Fact]
    public void EnsureNotEmptyList_NullCollection_ReturnsValidationError()
        => ((IReadOnlyList<int>?)null).EnsureNotEmpty<int>("Items")
            .Match(Right: _ => string.Empty, Left: error => error.ErrorCode)
            .ShouldBe("BUILDER_VALIDATION_FAILED");

    [Fact]
    public void QuantityFrom_Negative_Throws()
        => Should.Throw<ArgumentOutOfRangeException>(() => Quantity.From(-1))
            .ParamName.ShouldBe("value");

    [Fact]
    public void QuantityMultiply_NegativeFactor_Throws()
        => Should.Throw<ArgumentOutOfRangeException>(() => Quantity.One.Multiply(-1))
            .ParamName.ShouldBe("factor");

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void PercentageFrom_OutOfRange_Throws(int value)
        => Should.Throw<ArgumentOutOfRangeException>(() => Percentage.From(value))
            .ParamName.ShouldBe("value");

    [Fact]
    public void DateRangeFrom_EndBeforeStart_Throws()
        => Should.Throw<ArgumentException>(() => DateRange.From(Day, Day.AddDays(-1)))
            .ParamName.ShouldBe("end");

    [Fact]
    public void BusinessRulesViolated_NullViolations_Throws()
        => Should.Throw<ArgumentNullException>(() => DomainBuilderError.BusinessRulesViolated(null!))
            .ParamName.ShouldBe("violations");

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void DateRangeDays_CountNotPositive_Throws(int count)
        => Should.Throw<ArgumentOutOfRangeException>(() => DateRange.Days(Day, count))
            .ParamName.ShouldBe("count");

    [Fact]
    public void TimeRangeFrom_EndNotAfterStart_Throws()
        => Should.Throw<ArgumentException>(() => TimeRange.From(Noon, Noon))
            .ParamName.ShouldBe("end");
}
