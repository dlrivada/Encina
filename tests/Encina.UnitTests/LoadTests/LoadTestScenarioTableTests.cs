using System.Reflection;
using Encina.LoadTests;
using Shouldly;

namespace Encina.UnitTests.LoadTests;

/// <summary>
/// Closed-world check of the <c>Encina.LoadTests</c> scenario table (#5546, S3 of #1760): every static
/// <c>*LoadTests</c> class is a named scenario or an explicit "not wired yet" entry, so a class added
/// without a scenario fails here instead of silently never running.
/// </summary>
public sealed class LoadTestScenarioTableTests
{
    private static readonly Assembly LoadTestsAssembly = typeof(ScenarioTable).Assembly;

    [Fact]
    public void EveryStaticLoadTestsClass_IsATableEntryOrPending()
    {
        var wired = ScenarioTable.Scenarios.Values.Select(scenario => scenario.Class.Name).ToHashSet(StringComparer.Ordinal);

        var unaccounted = LoadTestClasses()
            .Select(type => type.Name)
            .Where(name => !wired.Contains(name) && !ScenarioTable.Pending.Contains(name))
            .Order(StringComparer.Ordinal)
            .ToArray();

        unaccounted.ShouldBeEmpty("a static *LoadTests class needs a ScenarioTable entry (or a Pending entry for its sibling issue)");
    }

    [Fact]
    public void PendingAndTable_AreDisjoint_AndEveryEntryExists()
    {
        var existing = LoadTestClasses().Select(type => type.Name).ToHashSet(StringComparer.Ordinal);

        ScenarioTable.Pending.ShouldAllBe(name => existing.Contains(name));
        ScenarioTable.Scenarios.Values.ShouldAllBe(scenario => existing.Contains(scenario.Class.Name));
        ScenarioTable.Scenarios.Values.Select(scenario => scenario.Class.Name).ShouldAllBe(name => !ScenarioTable.Pending.Contains(name));
    }

    [Fact]
    public void Pending_IsExactlyTheFiveClassesOfS4()
    {
        ScenarioTable.Pending.Order(StringComparer.Ordinal).ShouldBe(
        [
            "AuditEncryptionLoadTests", "AuditPipelineLoadTests", "CdcProcessorLoadTests",
            "ReferenceTableLoadTests", "ReplicaDistributionLoadTests",
        ]);
    }

    [Fact]
    public void Names_AreLowerCase_AndAreTheTenScenarios()
    {
        ScenarioTable.Names.ShouldAllBe(name => name.Length > 0 && !name.Any(char.IsUpper));
        ScenarioTable.Names.ShouldBe(
        [
            "abac-decision-audit", "anonymization", "breachnotification", "crossborder", "dataresidency",
            "dpia", "gdpr", "privacybydesign", "processor-agreements", "retention",
        ]);
    }

    [Theory]
    [InlineData("anonymization", "AnonymizationLoadTests")]
    [InlineData("breachnotification", "BreachNotificationLoadTests")]
    [InlineData("crossborder", "CrossBorderTransferLoadTests")]
    [InlineData("dataresidency", "DataResidencyLoadTests")]
    [InlineData("dpia", "DPIALoadTests")]
    [InlineData("gdpr", "GDPRComplianceLoadTests")]
    [InlineData("privacybydesign", "PrivacyByDesignLoadTests")]
    [InlineData("processor-agreements", "ProcessorAgreementLoadTests")]
    [InlineData("retention", "RetentionLoadTests")]
    [InlineData("abac-decision-audit", "ABACDecisionAuditLoadTests")]
    public void Name_MapsToItsClass(string name, string className)
    {
        ScenarioTable.Scenarios[name].Class.Name.ShouldBe(className);
    }

    [Fact]
    public async Task UnknownName_ExitsWithCode2_AndTheMessageListsEveryName()
    {
        var options = new LoadHarnessOptions(TimeSpan.FromSeconds(1), 1, 1);
        using var error = new StringWriter();

        var exitCode = await ScenarioTable.RunAsync("nope", options, error);

        exitCode.ShouldBe(2);
        var message = error.ToString();
        message.ShouldStartWith("Unknown scenario 'nope'. Known scenarios: ");
        foreach (var name in ScenarioTable.Names)
        {
            message.ShouldContain(name);
        }
    }

    private static IEnumerable<Type> LoadTestClasses() =>
        LoadTestsAssembly.GetTypes().Where(type =>
            type.IsClass && type.IsAbstract && type.IsSealed
            && !type.IsNested
            && type.Name.EndsWith("LoadTests", StringComparison.Ordinal)
            && type.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Any(method => method.Name is "RunAllAsync" or "RunAsync"));
}
