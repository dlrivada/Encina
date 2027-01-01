#pragma warning disable CA2012 // Use ValueTasks correctly (NSubstitute Returns with ValueTask)

using Encina.Compliance.AIAct;
using Encina.Compliance.AIAct.Abstractions;
using Encina.Compliance.AIAct.Model;

using LanguageExt;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

using static LanguageExt.Prelude;

namespace Encina.UnitTests.HostedServices.AIActHost;

/// <summary>
/// Runs <c>AIActAutoRegistrationHostedService</c> in a real host built through
/// <c>AddEncinaAIAct</c>: a failed registration is visible and does not fail the start, and
/// cancellation of the start propagates (#4299).
/// </summary>
[Trait("Category", "Unit")]
[Trait("Feature", "AIAct")]
public sealed class AIActAutoRegistrationHostedServiceHostTests
{
    private const string FailingSystemId = "cv-screener";
    private const string ErrorCode = "aiact.test_store_failure";
    private const string ErrorMessage = "secret connection detail";

    private readonly IAISystemRegistry _registry = Substitute.For<IAISystemRegistry>();

    public AIActAutoRegistrationHostedServiceHostTests()
    {
        _registry.RegisterSystemAsync(Arg.Any<AISystemRegistration>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, Unit>>(unit));
    }

    [Fact]
    public async Task Start_ARegistrationReturningLeft_IsAWarningAndTheCompletionCountsTheFailure()
    {
        _registry.RegisterSystemAsync(
                Arg.Is<AISystemRegistration>(r => r.SystemId == FailingSystemId), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromResult<Either<EncinaError, Unit>>(EncinaErrors.Create(ErrorCode, ErrorMessage)));
        using var host = BuildHost();

        await host.StartAsync();
        await host.StopAsync();

        var records = Records(host);
        var failure = records
            .Where(r => r.Level == LogLevel.Warning && r.Message.Contains(FailingSystemId, StringComparison.Ordinal))
            .ShouldHaveSingleItem();
        failure.Message.ShouldContain(ErrorCode);
        var completion = records.Where(r => r.Message.Contains("completed", StringComparison.Ordinal)).ShouldHaveSingleItem();
        completion.Level.ShouldBe(LogLevel.Warning);
        completion.Message.ShouldContain("SystemsFailed=1,");
        records.ShouldNotContain(r => r.Message.Contains(ErrorMessage, StringComparison.Ordinal));
        records.ShouldNotContain(r => r.Level >= LogLevel.Error);
    }

    [Fact]
    public async Task StartAndStop_EveryRegistrationSucceeds_LogsNoWarningOrError()
    {
        using var host = BuildHost();

        await host.StartAsync();
        await host.StopAsync();

        var records = Records(host);
        records.ShouldNotContain(r => r.Level >= LogLevel.Warning);
        var completion = records.Where(r => r.Message.Contains("completed", StringComparison.Ordinal)).ShouldHaveSingleItem();
        completion.Level.ShouldBe(LogLevel.Information);
        completion.Message.ShouldContain("SystemsFailed=0,");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Start_CancelledDuringARegistration_PropagatesAndRegistersNoFurtherSystem(bool registryReturnsLeft)
    {
        using var cts = new CancellationTokenSource();
        _registry.RegisterSystemAsync(Arg.Any<AISystemRegistration>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                cts.Cancel();
                Either<EncinaError, Unit> result = registryReturnsLeft
                    ? EncinaErrors.Create(ErrorCode, ErrorMessage)
                    : unit;
                return ValueTask.FromResult(result);
            });
        using var host = BuildHost();

        await Should.ThrowAsync<OperationCanceledException>(() => host.StartAsync(cts.Token));

        await _registry.Received(1).RegisterSystemAsync(Arg.Any<AISystemRegistration>(), Arg.Any<CancellationToken>());
        Records(host).ShouldNotContain(r => r.Message.Contains("completed", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Start_CancelledWhileSkippingKnownSystems_Propagates()
    {
        using var cts = new CancellationTokenSource();
        _registry.IsRegistered(Arg.Any<string>()).Returns(_ =>
        {
            cts.Cancel();
            return true;
        });
        using var host = BuildHost();

        await Should.ThrowAsync<OperationCanceledException>(() => host.StartAsync(cts.Token));

        _registry.Received(1).IsRegistered(Arg.Any<string>());
        Records(host).ShouldNotContain(r => r.Message.Contains("completed", StringComparison.Ordinal));
    }

    private IHost BuildHost()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Logging.ClearProviders();
        builder.Logging.SetMinimumLevel(LogLevel.Debug);
        builder.Services.AddFakeLogging();
        builder.Services.AddSingleton<TimeProvider>(new FakeTimeProvider());
        builder.Services.AddSingleton(_registry);
        builder.Services.AddEncinaAIAct(options =>
            options.AssembliesToScan.Add(typeof(AIActAutoRegistrationHostedServiceHostTests).Assembly));

        return builder.Build();
    }

    private static List<FakeLogRecord> Records(IHost host) =>
        host.Services.GetRequiredService<FakeLogCollector>().GetSnapshot()
            .Where(r => r.Category?.Contains("AIActAutoRegistration", StringComparison.Ordinal) == true)
            .ToList();
}
