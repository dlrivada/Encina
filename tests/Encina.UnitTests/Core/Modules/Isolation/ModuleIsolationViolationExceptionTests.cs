using Encina.Modules.Isolation;

namespace Encina.UnitTests.Core.Modules.Isolation;

/// <summary>
/// Unit tests for <see cref="ModuleIsolationViolationException"/>: message, properties and the
/// <see cref="EncinaError"/> conversion of every constructor.
/// </summary>
public sealed class ModuleIsolationViolationExceptionTests
{
    private static System.Collections.Generic.HashSet<string> Set(params string[] values) =>
        new System.Collections.Generic.HashSet<string>(values, StringComparer.OrdinalIgnoreCase);

    private static string[] Sorted(IEnumerable<string> values) => values.OrderBy(v => v, StringComparer.Ordinal).ToArray();

    [Fact]
    public void ErrorCode_IsTheDocumentedConstant()
    {
        ModuleIsolationViolationException.ErrorCode.ShouldBe("Encina.ModuleIsolationViolation");
    }

    // ───────────────────────── (module, attempted, allowed) ─────────────────────────

    [Fact]
    public void Constructor_SchemaLists_BuildsTheExactMessage()
    {
        var ex = new ModuleIsolationViolationException("Orders", ["orders", "billing"], ["orders"]);

        ex.Message.ShouldBe(
            "Module 'Orders' attempted to access unauthorized schemas. Unauthorized: [billing]. Allowed: [orders].");
    }

    [Fact]
    public void Constructor_SchemaLists_SetsEveryProperty()
    {
        var ex = new ModuleIsolationViolationException("Orders", ["orders", "billing"], ["orders", "shared"]);

        ex.ModuleName.ShouldBe("Orders");
        Sorted(ex.AttemptedSchemas).ShouldBe(["billing", "orders"]);
        Sorted(ex.AllowedSchemas).ShouldBe(["orders", "shared"]);
        Sorted(ex.UnauthorizedSchemas).ShouldBe(["billing"]);
        ex.SqlStatement.ShouldBeNull();
        ex.InnerException.ShouldBeNull();
    }

    [Fact]
    public void Constructor_SchemaComparisonIgnoresCase()
    {
        var ex = new ModuleIsolationViolationException("Orders", ["ORDERS", "Billing"], ["orders"]);

        Sorted(ex.UnauthorizedSchemas).ShouldBe(["Billing"]);
        ex.AttemptedSchemas.Contains("orders").ShouldBeTrue();
        ex.AllowedSchemas.Contains("ORDERS").ShouldBeTrue();
        ex.UnauthorizedSchemas.Contains("BILLING").ShouldBeTrue();
        ex.Message.ShouldContain("Unauthorized: [Billing].");
    }

    [Fact]
    public void Constructor_DuplicateSchemas_AreCollapsed()
    {
        var ex = new ModuleIsolationViolationException("Orders", ["a", "A", "a"], []);

        ex.AttemptedSchemas.Count.ShouldBe(1);
        ex.UnauthorizedSchemas.Count.ShouldBe(1);
        ex.AllowedSchemas.ShouldBeEmpty();
        ex.Message.ShouldBe(
            "Module 'Orders' attempted to access unauthorized schemas. Unauthorized: [a]. Allowed: [].");
    }

    [Fact]
    public void Constructor_SeveralSchemas_JoinsThemWithCommaAndSpaceInTheMessage()
    {
        var ex = new ModuleIsolationViolationException("Orders", ["a", "b", "c"], ["x", "y"]);

        ex.Message.ShouldBe(
            "Module 'Orders' attempted to access unauthorized schemas. Unauthorized: [a, b, c]. Allowed: [x, y].");
    }

    [Fact]
    public void Constructor_NoUnauthorizedSchema_HasEmptyUnauthorizedSet()
    {
        var ex = new ModuleIsolationViolationException("Orders", ["orders"], ["orders", "shared"]);

        ex.UnauthorizedSchemas.ShouldBeEmpty();
    }

    [Fact]
    public void Constructor_WithSql_StoresTheStatement()
    {
        var ex = new ModuleIsolationViolationException("Orders", ["billing"], ["orders"], "SELECT * FROM billing.t");

        ex.SqlStatement.ShouldBe("SELECT * FROM billing.t");
        ex.ModuleName.ShouldBe("Orders");
    }

    [Fact]
    public void Constructor_NullModuleName_ThrowsArgumentNullException()
    {
        // BuildMessage runs first for a null module name, which formats as empty; the explicit guard still throws.
        var ex = Should.Throw<ArgumentNullException>(
            () => new ModuleIsolationViolationException(null!, ["a"], ["b"], null));

        ex.ParamName.ShouldBe("moduleName");
    }

    // ───────────────────────── (module, validationResult) ─────────────────────────

    [Fact]
    public void Constructor_ValidationResult_CopiesSchemasAndHasNoSql()
    {
        var result = SchemaAccessValidationResult.Failure(
            Set("orders", "billing"),
            Set("billing"),
            Set("orders"));

        var ex = new ModuleIsolationViolationException("Orders", result);

        ex.ModuleName.ShouldBe("Orders");
        Sorted(ex.AttemptedSchemas).ShouldBe(["billing", "orders"]);
        Sorted(ex.AllowedSchemas).ShouldBe(["orders"]);
        Sorted(ex.UnauthorizedSchemas).ShouldBe(["billing"]);
        ex.SqlStatement.ShouldBeNull();
        ex.Message.ShouldBe(
            "Module 'Orders' attempted to access unauthorized schemas. Unauthorized: [billing]. Allowed: [orders].");
    }

    [Fact]
    public void Constructor_ValidationResultWithSql_StoresTheStatement()
    {
        var result = SchemaAccessValidationResult.Failure(
            Set("billing"),
            Set("billing"),
            Set("orders"));

        var ex = new ModuleIsolationViolationException("Orders", result, "DELETE FROM billing.t");

        ex.SqlStatement.ShouldBe("DELETE FROM billing.t");
        Sorted(ex.UnauthorizedSchemas).ShouldBe(["billing"]);
    }

    // ───────────────────────── Argument guards ─────────────────────────

    [Fact]
    public void Constructor_NullAttemptedSchemas_ThrowsArgumentNullException()
    {
        Should.Throw<ArgumentNullException>(
            () => new ModuleIsolationViolationException("Orders", null!, ["a"], null));
    }

    [Fact]
    public void Constructor_NullAllowedSchemas_ThrowsArgumentNullException()
    {
        Should.Throw<ArgumentNullException>(
            () => new ModuleIsolationViolationException("Orders", ["a"], null!, null));
    }

    // ───────────────────────── ToEncinaError ─────────────────────────

    [Fact]
    public void ToEncinaError_WithoutSql_CarriesCodeMessageCauseAndDetails()
    {
        var ex = new ModuleIsolationViolationException("Orders", ["orders", "billing"], ["orders"]);

        var error = ex.ToEncinaError();

        error.GetCode().IfNone(string.Empty).ShouldBe("Encina.ModuleIsolationViolation");
        error.Message.ShouldBe(ex.Message);
        error.GetCause().IfNone((Exception)null!).ShouldBeSameAs(ex);

        var details = error.GetDetails();
        details["moduleName"].ShouldBe("Orders");
        Sorted((List<string>)details["attemptedSchemas"]!).ShouldBe(["billing", "orders"]);
        Sorted((List<string>)details["allowedSchemas"]!).ShouldBe(["orders"]);
        Sorted((List<string>)details["unauthorizedSchemas"]!).ShouldBe(["billing"]);
        details.ContainsKey("sqlStatement").ShouldBeFalse();
        details.Count.ShouldBe(4);
    }

    [Fact]
    public void ToEncinaError_WithSql_AddsTheStatement()
    {
        var ex = new ModuleIsolationViolationException("Orders", ["billing"], ["orders"], "SELECT 1 FROM billing.t");

        var details = ex.ToEncinaError().GetDetails();

        details["sqlStatement"].ShouldBe("SELECT 1 FROM billing.t");
        details.Count.ShouldBe(5);
    }
}
