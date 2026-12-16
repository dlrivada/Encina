using System.Linq.Expressions;
using Encina.EntityFrameworkCore.Extensions;

namespace Encina.GuardTests.EntityFrameworkCore;

/// <summary>
/// Argument tests for the internal <see cref="KeysetComparison"/> helper. Its callers validate their arguments, so
/// the helper has no null checks of its own: the tests pin the valid results it returns for the keys it accepts and
/// the one argument it rejects, a string member declared nullable.
/// </summary>
public sealed class KeysetComparisonGuardTests
{
    private sealed class Holder
    {
        public string NonNullable { get; set; } = string.Empty;
        public string? Nullable { get; set; }
        public int Number { get; set; }
#pragma warning disable CS0649 // Assigned through reflection-free expression building only
        public string? NullableField;
#pragma warning restore CS0649
    }

    private static MemberExpression Member(string name) => Expression.PropertyOrField(Expression.Parameter(typeof(Holder), "h"), name);

    [Theory]
    [InlineData(true, ExpressionType.GreaterThan)]
    [InlineData(false, ExpressionType.LessThan)]
    public void After_NonNullableStringMember_ComparesThroughStringCompare(bool greaterThan, ExpressionType expected)
    {
        var comparison = (BinaryExpression)KeysetComparison.After(Member(nameof(Holder.NonNullable)), Expression.Constant("m"), greaterThan);

        comparison.NodeType.ShouldBe(expected);
        comparison.Left.ShouldBeAssignableTo<MethodCallExpression>();
    }

    [Theory]
    [InlineData(true, ExpressionType.GreaterThan)]
    [InlineData(false, ExpressionType.LessThan)]
    public void After_NumericMember_KeepsTheComparisonOperator(bool greaterThan, ExpressionType expected)
    {
        var comparison = KeysetComparison.After(Member(nameof(Holder.Number)), Expression.Constant(5), greaterThan);

        comparison.NodeType.ShouldBe(expected);
    }

    [Fact]
    public void After_NullableStringProperty_Throws()
    {
        var act = () => KeysetComparison.After(Member(nameof(Holder.Nullable)), Expression.Constant("m"), true);

        Should.Throw<NotSupportedException>(act).Message.ShouldContain(nameof(Holder.Nullable));
    }

    [Fact]
    public void After_NullableStringField_Throws()
    {
        var act = () => KeysetComparison.After(Member(nameof(Holder.NullableField)), Expression.Constant("m"), true);

        Should.Throw<NotSupportedException>(act);
    }

    [Fact]
    public void After_StringExpressionThatIsNotAMember_IsAccepted()
    {
        var key = Expression.Parameter(typeof(string), "key");

        var comparison = KeysetComparison.After(key, Expression.Constant("m"), true);

        comparison.NodeType.ShouldBe(ExpressionType.GreaterThan);
    }

    [Fact]
    public void Equal_StringMember_MatchesByEqualityOrByCulturalComparison()
    {
        var equality = KeysetComparison.Equal(Member(nameof(Holder.NonNullable)), Expression.Constant("m"));

        equality.NodeType.ShouldBe(ExpressionType.OrElse);
    }

    [Fact]
    public void Equal_NumericMember_IsPlainEquality()
    {
        var equality = KeysetComparison.Equal(Member(nameof(Holder.Number)), Expression.Constant(5));

        equality.NodeType.ShouldBe(ExpressionType.Equal);
    }
}
