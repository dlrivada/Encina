using System.Reflection;
using Encina.LoadTests;
using Shouldly;

namespace Encina.UnitTests.LoadTests;

/// <summary>
/// #5551 (S5 of #1760): a failed load-test sub-scenario must set a non-zero exit code. The failure
/// counter is static, so these tests share one non-parallel collection.
/// </summary>
[CollectionDefinition("LoadTestFailures", DisableParallelization = true)]
public sealed class LoadTestFailuresSerialGroup;

/// <summary>Tests of the static failure counter; they also swap <c>Console.Out</c>, so they never run in parallel.</summary>
[Collection("LoadTestFailures")]
public sealed class LoadTestFailuresTests : IDisposable
{
    private static readonly Assembly LoadTestsAssembly = typeof(ScenarioTable).Assembly;

    public LoadTestFailuresTests() => LoadTestFailures.Reset();

    public void Dispose() => LoadTestFailures.Reset();

    /// <summary>Every static class with a private <c>RunTestAsync</c>, found by reflection.</summary>
    public static TheoryData<string> ClassesWithRunTestAsync()
    {
        var data = new TheoryData<string>();
        foreach (var type in RunTestAsyncOwners().OrderBy(type => type.FullName, StringComparer.Ordinal))
        {
            data.Add(type.FullName!);
        }

        return data;
    }

    [Fact]
    public void RunTestAsyncOwners_AreTheElevenKnownClasses()
    {
        RunTestAsyncOwners().Count().ShouldBe(11);
    }

    [Theory]
    [MemberData(nameof(ClassesWithRunTestAsync))]
    public async Task RunTestAsync_RecordsAFailingSubTest(string className)
    {
        var helper = RunTestAsyncOwners().Single(type => type.FullName == className)
            .GetMethod("RunTestAsync", BindingFlags.NonPublic | BindingFlags.Static)!;

        await InvokeAsync(helper, () => throw new InvalidOperationException("boom"));

        LoadTestFailures.Count.ShouldBe(1, $"{className}.RunTestAsync swallowed a failure without LoadTestFailures.Record");
        LoadTestFailures.ExitCode.ShouldBe(1);
    }

    [Theory]
    [MemberData(nameof(ClassesWithRunTestAsync))]
    public async Task RunTestAsync_LeavesAPassingSubTestUnrecorded(string className)
    {
        var helper = RunTestAsyncOwners().Single(type => type.FullName == className)
            .GetMethod("RunTestAsync", BindingFlags.NonPublic | BindingFlags.Static)!;

        await InvokeAsync(helper, () => Task.CompletedTask);

        LoadTestFailures.Count.ShouldBe(0);
        LoadTestFailures.ExitCode.ShouldBe(0);
    }

    [Fact]
    public void Record_KeepsTheExceptionTypeAndNeverTheMessage()
    {
        LoadTestFailures.Record("scenario", new InvalidOperationException("secret-message"));

        string.Join("|", LoadTestFailures.Describe()).ShouldNotContain("secret-message");
        LoadTestFailures.Describe().Single().ShouldContain("InvalidOperationException");
    }

    [Fact]
    public async Task Record_FromManyTasks_CountsEveryFailure()
    {
        const int threads = 32;
        const int perThread = 2_000;
        using var barrier = new Barrier(threads);

        var tasks = Enumerable.Range(0, threads).Select(index => Task.Factory.StartNew(() =>
        {
            barrier.SignalAndWait();
            for (var i = 0; i < perThread; i++)
            {
                LoadTestFailures.Record($"s{index}", new InvalidOperationException());
            }
        }, TaskCreationOptions.LongRunning)).ToArray();
        await Task.WhenAll(tasks);

        LoadTestFailures.Count.ShouldBe(threads * perThread);
    }

    [Fact]
    public async Task ScenarioTable_ReturnsNonZero_WhenTheScenarioRecordsAFailure()
    {
        var scenarios = new Dictionary<string, Scenario>
        {
            ["failing"] = new(typeof(LoadTestFailuresTests), _ =>
            {
                LoadTestFailures.Record("sub-test", new InvalidOperationException("boom"));
                return Task.CompletedTask;
            }),
        };
        using var error = new StringWriter();

        var exitCode = await ScenarioTable.RunAsync("failing", scenarios, new LoadHarnessOptions(TimeSpan.FromSeconds(1), 1, 1), error);

        exitCode.ShouldBe(1);
        error.ToString().ShouldContain("sub-test");
    }

    [Fact]
    public async Task ScenarioTable_ReturnsZero_WhenTheScenarioRecordsNoFailure()
    {
        var scenarios = new Dictionary<string, Scenario>
        {
            ["passing"] = new(typeof(LoadTestFailuresTests), _ => Task.CompletedTask),
        };
        using var error = new StringWriter();

        var exitCode = await ScenarioTable.RunAsync("passing", scenarios, new LoadHarnessOptions(TimeSpan.FromSeconds(1), 1, 1), error);

        exitCode.ShouldBe(0);
    }

    private static IEnumerable<Type> RunTestAsyncOwners() =>
        LoadTestsAssembly.GetTypes().Where(type => type.IsAbstract && type.IsSealed
            && type.GetMethod("RunTestAsync", BindingFlags.NonPublic | BindingFlags.Static) is not null);

    private static async Task InvokeAsync(MethodInfo helper, Func<Task> test)
    {
        var originalOut = Console.Out;
        Console.SetOut(TextWriter.Null);
        try
        {
            await (Task)helper.Invoke(null, ["probe", test])!;
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }
}
