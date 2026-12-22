using Encina.Modules.Isolation;

namespace Encina.GuardTests.Core.Modules;

/// <summary>
/// Guard clause tests for <see cref="ModuleSchemaRegistry"/>.
/// Verifies the constructor arguments and the null, empty and whitespace inputs of ValidateSqlAccess.
/// </summary>
public sealed class ModuleSchemaRegistryGuardTests
{
    #region Constructors

    [Fact]
    public void Constructor_NullOptions_ThrowsArgumentNullException()
    {
        var exception = Should.Throw<ArgumentNullException>(() => new ModuleSchemaRegistry(null!));

        exception.ParamName.ShouldBe("options");
    }

    [Fact]
    public void ParameterlessConstructor_CreatesRegistryWithoutModules()
    {
        var registry = new ModuleSchemaRegistry();

        registry.GetRegisteredModules().ShouldBeEmpty();
    }

    #endregion

    #region ValidateSqlAccess Guards

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ValidateSqlAccess_NullOrBlankSql_ReturnsValidResult(string? sql)
    {
        var registry = CreateRegistry();

        var result = registry.ValidateSqlAccess("Orders", sql!);

        result.IsValid.ShouldBeTrue();
        result.AccessedSchemas.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ValidateSqlAccess_NullOrBlankModuleName_DeniesQualifiedSchema(string? moduleName)
    {
        var registry = CreateRegistry();

        var result = registry.ValidateSqlAccess(moduleName!, "SELECT * FROM orders.Orders");

        result.IsValid.ShouldBeFalse();
        result.UnauthorizedSchemas.ShouldContain("orders");
    }

    [Fact]
    public void ValidateSqlAccess_AllowedSchema_ReturnsValidResult()
    {
        var registry = CreateRegistry();

        var result = registry.ValidateSqlAccess("Orders", "SELECT * FROM orders.Orders");

        result.IsValid.ShouldBeTrue();
    }

    #endregion

    private static ModuleSchemaRegistry CreateRegistry()
    {
        var options = new ModuleIsolationOptions();
        options.AddModuleSchema("Orders", "orders", _ => { });

        return new ModuleSchemaRegistry(options);
    }
}
