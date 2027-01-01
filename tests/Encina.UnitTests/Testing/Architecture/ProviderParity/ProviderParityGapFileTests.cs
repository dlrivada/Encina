using Shouldly;

namespace Encina.UnitTests.Testing.Architecture.ProviderParity;

/// <summary>
/// The shape of <c>provider-parity-gaps.json</c> (issue #5167): every row names a known store, known providers and
/// a kind, carries an issue number and lists no cell twice.
/// </summary>
public sealed class ProviderParityGapFileTests
{
    [Fact]
    public void TheGapFile_IsWellFormed()
    {
        var rows = ProviderParityCatalog.ParseGapFile(File.ReadAllText(ProviderParityCatalog.GapFilePath()));

        var problems = ProviderParityCatalog.ValidateRows(rows);

        rows.ShouldNotBeEmpty();
        problems.ShouldBeEmpty(string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void ARow_WithoutAnIssueNumber_Fails()
    {
        var rows = ProviderParityCatalog.ParseGapFile("""
            { "gaps": [ { "store": "IBulkOperations", "providers": ["ADO.MySQL"], "kind": "registration" } ] }
            """);

        ProviderParityCatalog.ValidateRows(rows).ShouldHaveSingleItem().ShouldContain("no issue number");
    }

    [Fact]
    public void ARow_WithAnUnknownStore_Fails()
    {
        var rows = ProviderParityCatalog.ParseGapFile("""
            { "gaps": [ { "store": "IMadeUpStore", "providers": ["ADO.MySQL"], "kind": "registration", "issue": 1 } ] }
            """);

        ProviderParityCatalog.ValidateRows(rows).ShouldHaveSingleItem().ShouldContain("unknown store");
    }

    [Fact]
    public void ARow_WithAnUnknownProviderOrKind_Fails()
    {
        var rows = ProviderParityCatalog.ParseGapFile("""
            { "gaps": [
              { "store": "IBulkOperations", "providers": ["ADO.Oracle"], "kind": "registration", "issue": 1 },
              { "store": "IBulkOperations", "providers": ["ADO.MySQL"], "kind": "behaviour", "issue": 1 } ] }
            """);

        var problems = ProviderParityCatalog.ValidateRows(rows);

        problems.ShouldContain(p => p.Contains("unknown provider 'ADO.Oracle'"));
        problems.ShouldContain(p => p.Contains("unknown kind"));
    }

    [Fact]
    public void ARow_ForAProviderTheStoreDoesNotApplyTo_Fails()
    {
        var rows = ProviderParityCatalog.ParseGapFile("""
            { "gaps": [ { "store": "IEntityMapping", "providers": ["MongoDB"], "kind": "registration", "issue": 1 } ] }
            """);

        ProviderParityCatalog.ValidateRows(rows).ShouldHaveSingleItem().ShouldContain("does not apply");
    }

    [Fact]
    public void ADuplicateCell_Fails()
    {
        var rows = ProviderParityCatalog.ParseGapFile("""
            { "gaps": [
              { "store": "IBulkOperations", "providers": ["ADO.MySQL"], "kind": "registration", "issue": 1 },
              { "store": "IBulkOperations", "providers": ["ADO.MySQL", "ADO.PostgreSQL"], "kind": "registration", "issue": 1 } ] }
            """);

        ProviderParityCatalog.ValidateRows(rows).ShouldHaveSingleItem().ShouldContain("more than once");
    }

    [Fact]
    public void AContractRow_ForANonStore_Fails()
    {
        var rows = ProviderParityCatalog.ParseGapFile("""
            { "gaps": [ { "store": "IUnitOfWork", "providers": ["MongoDB"], "kind": "contract", "issue": 1 } ] }
            """);

        ProviderParityCatalog.ValidateRows(rows).ShouldHaveSingleItem().ShouldContain("store interfaces only");
    }

    [Fact]
    public void AWellFormedRow_ExpandsToOneCellPerProvider()
    {
        var rows = ProviderParityCatalog.ParseGapFile("""
            { "gaps": [ { "store": "IBulkOperations", "providers": ["ADO.MySQL", "ADO.PostgreSQL"], "kind": "registration", "issue": 5032 } ] }
            """);

        ProviderParityCatalog.ValidateRows(rows).ShouldBeEmpty();
        rows.SelectMany(ProviderParityCatalog.CellsOf).Count().ShouldBe(2);
    }
}
