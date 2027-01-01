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
    public void Constructor_NullExtractor_ThrowsArgumentNullException()
    {
        var exception = Should.Throw<ArgumentNullException>(
            () => new ModuleSchemaRegistry(new ModuleIsolationOptions(), null!));

        exception.ParamName.ShouldBe("extractSchemas");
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

    #region Query member guards

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GetAllowedSchemas_NullOrBlankModuleName_ReturnsEmptySet(string? moduleName)
    {
        var registry = CreateRegistry();

        registry.GetAllowedSchemas(moduleName!).ShouldBeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void GetModuleOptions_NullOrBlankModuleName_ReturnsNull(string? moduleName)
    {
        var registry = CreateRegistry();

        registry.GetModuleOptions(moduleName!).ShouldBeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void IsModuleRegistered_NullOrBlankModuleName_ReturnsFalse(string? moduleName)
    {
        var registry = CreateRegistry();

        registry.IsModuleRegistered(moduleName!).ShouldBeFalse();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CanAccessSchema_NullOrBlankSchemaName_ReturnsTrue(string? schemaName)
    {
        var registry = CreateRegistry();

        registry.CanAccessSchema("Orders", schemaName!).ShouldBeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CanAccessSchema_NullOrBlankModuleName_DeniesNonSharedSchema(string? moduleName)
    {
        var registry = CreateRegistry();

        registry.CanAccessSchema(moduleName!, "orders").ShouldBeFalse();
    }

    #endregion

    private static ModuleSchemaRegistry CreateRegistry()
    {
        var options = new ModuleIsolationOptions();
        options.AddModuleSchema("Orders", "orders", _ => { });

        return new ModuleSchemaRegistry(options);
    }
}
