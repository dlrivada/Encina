using Encina.Cdc.Debezium;

namespace Encina.GuardTests.Cdc.Debezium;

/// <summary>
/// Guard tests for <see cref="DebeziumCdcOptionsValidator"/>: null options are rejected.
/// </summary>
[Trait("Category", "Guard")]
public sealed class DebeziumCdcOptionsValidatorGuardTests
{
    [Fact]
    public void Validate_NullOptions_ThrowsArgumentNullException()
    {
        var sut = new DebeziumCdcOptionsValidator();

        var act = () => sut.Validate(null, null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("options");
    }
}
