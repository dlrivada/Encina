using System.Reflection;
using System.Reflection.Emit;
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
        var wired = ScenarioTable.Scenarios.Values.Select(scenario => scenario.Class).ToHashSet();

        var unaccounted = LoadTestClasses()
            .Where(type => !wired.Contains(type) && !ScenarioTable.Pending.Contains(type))
            .Select(type => type.FullName!)
            .Order(StringComparer.Ordinal)
            .ToArray();

        unaccounted.ShouldBeEmpty("a static *LoadTests class needs a ScenarioTable entry (or a Pending entry for its sibling issue)");
    }

    [Fact]
    public void PendingAndTable_AreDisjoint_AndEveryEntryIsALoadTestsClass()
    {
        var existing = LoadTestClasses().ToHashSet();
        var wired = ScenarioTable.Scenarios.Values.Select(scenario => scenario.Class).ToArray();

        ScenarioTable.Pending.ShouldAllBe(type => existing.Contains(type));
        wired.ShouldAllBe(type => existing.Contains(type));
        wired.ShouldAllBe(type => !ScenarioTable.Pending.Contains(type));
        wired.Distinct().Count().ShouldBe(wired.Length, "two names must not run the same class");
    }

    [Fact]
    public void Pending_IsExactlyTheFiveClassesOfS4()
    {
        ScenarioTable.Pending.Select(type => type.Name).Order(StringComparer.Ordinal).ShouldBe(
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
    public void Name_MapsToItsClass_AndItsEntryPointCallsThatClass(string name, string className)
    {
        var scenario = ScenarioTable.Scenarios[name];

        scenario.Class.Name.ShouldBe(className);
        CalledMethodDeclaringTypes(scenario.Run.Method).ShouldContain(scenario.Class, $"the entry point of '{name}' must call {className}");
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

    // Every non-nested static class named *LoadTests with a static RunAllAsync or RunAsync, whatever its visibility.
    private static IEnumerable<Type> LoadTestClasses() =>
        LoadTestsAssembly.GetTypes().Where(type =>
            type.IsClass && type.IsAbstract && type.IsSealed
            && !type.IsNested
            && type.Name.EndsWith("LoadTests", StringComparison.Ordinal)
            && type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Any(method => method.Name is "RunAllAsync" or "RunAsync"));

    // The declaring types of every method a body calls, read from its IL (call and callvirt tokens).
    private static IEnumerable<Type> CalledMethodDeclaringTypes(MethodInfo method)
    {
        var il = method.GetMethodBody()!.GetILAsByteArray()!;
        for (var index = 0; index < il.Length - 4; index++)
        {
            if (il[index] != OpCodes.Call.Value && il[index] != OpCodes.Callvirt.Value)
            {
                continue;
            }

            MethodBase? target = null;
            try
            {
                target = method.Module.ResolveMethod(BitConverter.ToInt32(il, index + 1), method.DeclaringType?.GetGenericArguments(), null);
            }
            catch (ArgumentException)
            {
                // not a method token: the byte was an operand of another instruction
            }

            if (target?.DeclaringType is { } declaring)
            {
                yield return declaring;
            }
        }
    }
}
