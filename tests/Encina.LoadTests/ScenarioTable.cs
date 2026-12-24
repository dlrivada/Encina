using System.Collections.Frozen;
using Encina.LoadTests.AuditMarten;
using Encina.LoadTests.Cdc;
using Encina.LoadTests.Compliance.Anonymization;
using Encina.LoadTests.Compliance.BreachNotification;
using Encina.LoadTests.Compliance.CrossBorderTransfer;
using Encina.LoadTests.Compliance.DataResidency;
using Encina.LoadTests.Compliance.DPIA;
using Encina.LoadTests.Compliance.GDPR;
using Encina.LoadTests.Compliance.PrivacyByDesign;
using Encina.LoadTests.Compliance.ProcessorAgreements;
using Encina.LoadTests.Compliance.Retention;
using Encina.LoadTests.Security.ABAC;
using Encina.LoadTests.Security.Audit;
using Encina.LoadTests.Sharding;

namespace Encina.LoadTests;

/// <summary>One named scenario: the load-test class it runs and its entry point.</summary>
/// <param name="Class">The static <c>*LoadTests</c> class the scenario runs.</param>
/// <param name="Run">The entry point; the options carry <c>--duration</c> and <c>--send-workers</c>.</param>
internal sealed record Scenario(Type Class, Func<LoadHarnessOptions, Task> Run);

/// <summary>
/// The one closed table of named load scenarios: <c>--scenario &lt;name&gt;</c> resolves here and nowhere else.
/// A static <c>*LoadTests</c> class that is neither an entry nor in <see cref="Pending"/> fails
/// <c>LoadTestScenarioTableTests</c>, so a class can no longer be added without being runnable.
/// </summary>
internal static class ScenarioTable
{
    /// <summary>Scenario name to scenario. Names are lower-case and match the class headers.</summary>
    public static IReadOnlyDictionary<string, Scenario> Scenarios { get; } =
        new Dictionary<string, Scenario>(StringComparer.Ordinal)
        {
            ["abac-decision-audit"] = new(typeof(ABACDecisionAuditLoadTests), options => ABACDecisionAuditLoadTests.RunAllAsync(options.SendWorkers, options.Duration)),
            ["anonymization"] = new(typeof(AnonymizationLoadTests), _ => AnonymizationLoadTests.RunAllAsync()),
            ["breachnotification"] = new(typeof(BreachNotificationLoadTests), _ => BreachNotificationLoadTests.RunAllAsync()),
            ["crossborder"] = new(typeof(CrossBorderTransferLoadTests), _ => CrossBorderTransferLoadTests.RunAllAsync()),
            ["dataresidency"] = new(typeof(DataResidencyLoadTests), _ => DataResidencyLoadTests.RunAllAsync()),
            ["dpia"] = new(typeof(DPIALoadTests), _ => DPIALoadTests.RunAllAsync()),
            ["gdpr"] = new(typeof(GDPRComplianceLoadTests), _ => GDPRComplianceLoadTests.RunAllAsync()),
            ["privacybydesign"] = new(typeof(PrivacyByDesignLoadTests), _ => PrivacyByDesignLoadTests.RunAllAsync()),
            ["processor-agreements"] = new(typeof(ProcessorAgreementLoadTests), _ => ProcessorAgreementLoadTests.RunAllAsync()),
            ["retention"] = new(typeof(RetentionLoadTests), _ => RetentionLoadTests.RunAllAsync()),
        }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>
    /// Static <c>*LoadTests</c> classes not wired yet. S4 of #1760 wires these five and deletes this set.
    /// </summary>
    public static IReadOnlySet<Type> Pending { get; } = new HashSet<Type>
    {
        typeof(AuditPipelineLoadTests), // S4
        typeof(AuditEncryptionLoadTests), // S4
        typeof(CdcProcessorLoadTests), // S4
        typeof(ReferenceTableLoadTests), // S4
        typeof(ReplicaDistributionLoadTests), // S4
    };

    /// <summary>Scenario names in ordinal order, for the "Known scenarios" message.</summary>
    public static IReadOnlyList<string> Names { get; } = Scenarios.Keys.Order(StringComparer.Ordinal).ToArray();

    /// <summary>
    /// Runs the named scenario and returns the process exit code: 0 after it ran without a recorded failure,
    /// 1 when a sub-test failed, 2 for an unknown name (messages go to <paramref name="error"/>).
    /// </summary>
    public static Task<int> RunAsync(string name, LoadHarnessOptions options, TextWriter error)
        => RunAsync(name, Scenarios, options, error);

    /// <summary>
    /// Same as the table overload with an explicit scenario set. Returns 0 when the scenario ran and
    /// recorded no failure, 1 when any sub-test failed (<see cref="LoadTestFailures"/>), 2 for an unknown name.
    /// </summary>
    internal static async Task<int> RunAsync(string name, IReadOnlyDictionary<string, Scenario> scenarios, LoadHarnessOptions options, TextWriter error)
    {
        if (!scenarios.TryGetValue(name, out var scenario))
        {
            await error.WriteLineAsync($"Unknown scenario '{name}'. Known scenarios: {string.Join(", ", Names)}.").ConfigureAwait(false);
            return 2;
        }

        await scenario.Run(options).ConfigureAwait(false);

        if (LoadTestFailures.Count > 0)
        {
            await error.WriteLineAsync($"Scenario '{name}' failed: {string.Join("; ", LoadTestFailures.Describe())}.").ConfigureAwait(false);
        }

        return LoadTestFailures.ExitCode;
    }
}
