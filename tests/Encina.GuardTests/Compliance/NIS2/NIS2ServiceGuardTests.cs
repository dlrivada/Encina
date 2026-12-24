using Encina.Compliance.BreachNotification.Abstractions;
using Encina.Compliance.BreachNotification.Model;
using Encina.Compliance.NIS2;
using Encina.Compliance.NIS2.Abstractions;
using Encina.Compliance.NIS2.Model;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using static LanguageExt.Prelude;

namespace Encina.GuardTests.Compliance.NIS2;

#region DefaultMFAEnforcer

/// <summary>
/// Guard clause tests for <see cref="DefaultMFAEnforcer"/>.
/// The default MFA enforcer is a pass-through — these tests verify it can be
/// instantiated and called without error.
/// </summary>
public sealed class DefaultMFAEnforcerGuardTests
{
    [Fact]
    public void DefaultMFAEnforcer_CanBeResolvedFromDI()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEncinaNIS2();

        var provider = services.BuildServiceProvider();
        var enforcer = provider.GetRequiredService<IMFAEnforcer>();

        enforcer.ShouldNotBeNull();
    }

    [Fact]
    public async Task IsMFAEnabledAsync_AlwaysReturnsTrue()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEncinaNIS2();

        var provider = services.BuildServiceProvider();
        var enforcer = provider.GetRequiredService<IMFAEnforcer>();

        var result = await enforcer.IsMFAEnabledAsync("test-user");

        result.IsRight.ShouldBeTrue();
        result.IfRight(v => v.ShouldBeTrue());
    }
}

#endregion

#region NIS2Options.AddSupplier

/// <summary>
/// Guard clause tests for <see cref="NIS2Options.AddSupplier"/>.
/// </summary>
public sealed class NIS2OptionsAddSupplierGuardTests
{
    [Fact]
    public void AddSupplier_NullSupplierId_ThrowsArgumentNullException()
    {
        var options = new NIS2Options();

        var act = () => options.AddSupplier(null!, _ => { });

        Should.Throw<ArgumentNullException>(act)
            .ParamName.ShouldBe("supplierId");
    }

    [Fact]
    public void AddSupplier_NullConfigure_ThrowsArgumentNullException()
    {
        var options = new NIS2Options();

        var act = () => options.AddSupplier("test", null!);

        Should.Throw<ArgumentNullException>(act)
            .ParamName.ShouldBe("configure");
    }

    [Fact]
    public void AddSupplier_ValidInputs_ShouldReturnSameOptionsForChaining()
    {
        var options = new NIS2Options();

        var result = options.AddSupplier("test", s =>
        {
            s.Name = "Test";
            s.RiskLevel = SupplierRiskLevel.Low;
        });

        result.ShouldBeSameAs(options);
    }
}

#endregion

#region NIS2BreachForwardingStartupCheck

/// <summary>
/// Guard clause tests for <c>NIS2BreachForwardingStartupCheck</c>.
/// </summary>
public sealed class NIS2BreachForwardingStartupCheckGuardTests
{
    [Fact]
    public void Constructor_NullScopeFactory_ThrowsArgumentNullException()
    {
        var act = () => new NIS2BreachForwardingStartupCheck(
            null!, NullLogger<NIS2BreachForwardingStartupCheck>.Instance);

        Should.Throw<ArgumentNullException>(act)
            .ParamName.ShouldBe("scopeFactory");
    }

    [Fact]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();

        var act = () => new NIS2BreachForwardingStartupCheck(
            provider.GetRequiredService<IServiceScopeFactory>(), null!);

        Should.Throw<ArgumentNullException>(act)
            .ParamName.ShouldBe("logger");
    }

    [Fact]
    public void ResolveBreachService_NullServiceProvider_ThrowsArgumentNullException()
    {
        var act = () => NIS2BreachForwardingStartupCheck.ResolveBreachService(null!);

        Should.Throw<ArgumentNullException>(act)
            .ParamName.ShouldBe("serviceProvider");
    }

    [Fact]
    public async Task StartAsync_WithoutBreachNotification_ThrowsInvalidOperationException()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var check = new NIS2BreachForwardingStartupCheck(
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<NIS2BreachForwardingStartupCheck>.Instance);

        await Should.ThrowAsync<InvalidOperationException>(
            () => check.StartAsync(CancellationToken.None));
    }
}

#endregion

#region NIS2 incident handler with valid arguments

/// <summary>
/// Valid-argument tests for the incident handler and the startup check: every argument check lets a
/// well-formed call through.
/// </summary>
public sealed class NIS2IncidentHandlerValidArgumentGuardTests
{
    private static ServiceProvider BuildProvider()
    {
        var breachService = Substitute.For<IBreachNotificationService>();
#pragma warning disable CA2012 // Use ValueTasks correctly (NSubstitute configures the call)
        breachService.RecordBreachAsync(
                Arg.Any<string>(), Arg.Any<BreachSeverity>(), Arg.Any<string>(),
                Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string?>(),
                Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(_ => new ValueTask<Either<EncinaError, Guid>>(
                Right<EncinaError, Guid>(Guid.NewGuid())));
#pragma warning restore CA2012

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddScoped(_ => breachService);
        services.AddEncinaNIS2(o =>
        {
            o.EnforceEncryption = false;
            o.CompetentAuthority = "csirt@test.eu";
        });
        return services.BuildServiceProvider();
    }

    private static NIS2Incident CreateIncident() => NIS2Incident.Create(
        "Guard incident",
        NIS2IncidentSeverity.High,
        DateTimeOffset.UtcNow,
        isSignificant: true,
        ["service-a"],
        "Assessment");

    [Fact]
    public async Task HandlerMethods_ValidArguments_Succeed()
    {
        using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var handler = scope.ServiceProvider.GetRequiredService<INIS2IncidentHandler>();
        var incident = CreateIncident();

        var reported = await handler.ReportIncidentAsync(incident);
        var within = await handler.IsWithinNotificationDeadlineAsync(incident, NIS2NotificationPhase.EarlyWarning);
        var next = await handler.GetNextDeadlineAsync(incident);

        reported.IsRight.ShouldBeTrue(reported.Match(_ => string.Empty, error => error.Message));
        within.IsRight.ShouldBeTrue();
        next.IsRight.ShouldBeTrue();
    }

    [Fact]
    public async Task StartupCheck_WithBreachNotification_StartsAndStops()
    {
        using var provider = BuildProvider();
        var check = new NIS2BreachForwardingStartupCheck(
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<NIS2BreachForwardingStartupCheck>.Instance);

        await Should.NotThrowAsync(async () =>
        {
            await check.StartAsync(CancellationToken.None);
            await check.StopAsync(CancellationToken.None);
        });
    }
}

#endregion

#region NIS2ResilienceHelper

/// <summary>
/// Guard clause tests for both <c>NIS2ResilienceHelper.ExecuteAsync</c> overloads.
/// </summary>
public sealed class NIS2ResilienceHelperGuardTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    [Fact]
    public async Task ExecuteAsyncWithResult_NullServiceProvider_ThrowsArgumentNullException()
    {
        var exception = await Should.ThrowAsync<ArgumentNullException>(async () =>
            await NIS2ResilienceHelper.ExecuteAsync(
                null!, _ => ValueTask.FromResult(1), 0, Timeout, CancellationToken.None));

        exception.ParamName.ShouldBe("serviceProvider");
    }

    [Fact]
    public async Task ExecuteAsyncWithResult_NullOperation_ThrowsArgumentNullException()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();

        var exception = await Should.ThrowAsync<ArgumentNullException>(async () =>
            await NIS2ResilienceHelper.ExecuteAsync<int>(
                provider, null!, 0, Timeout, CancellationToken.None));

        exception.ParamName.ShouldBe("operation");
    }

    [Fact]
    public async Task ExecuteAsync_NullServiceProvider_ThrowsArgumentNullException()
    {
        var exception = await Should.ThrowAsync<ArgumentNullException>(async () =>
            await NIS2ResilienceHelper.ExecuteAsync(
                null!, _ => ValueTask.CompletedTask, Timeout, CancellationToken.None));

        exception.ParamName.ShouldBe("serviceProvider");
    }

    [Fact]
    public async Task ExecuteAsync_NullOperation_ThrowsArgumentNullException()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();

        var exception = await Should.ThrowAsync<ArgumentNullException>(async () =>
            await NIS2ResilienceHelper.ExecuteAsync(
                provider, null!, Timeout, CancellationToken.None));

        exception.ParamName.ShouldBe("operation");
    }

    [Fact]
    public async Task ExecuteAsyncWithResult_ValidArguments_ReturnsTheOperationResult()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();

        var result = await NIS2ResilienceHelper.ExecuteAsync(
            provider, _ => ValueTask.FromResult(1), 0, Timeout, CancellationToken.None);

        result.ShouldBe(1);
    }

    [Fact]
    public async Task ExecuteAsync_ValidArguments_RunsTheOperation()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var ran = false;

        await NIS2ResilienceHelper.ExecuteAsync(
            provider,
            _ =>
            {
                ran = true;
                return ValueTask.CompletedTask;
            },
            Timeout,
            CancellationToken.None);

        ran.ShouldBeTrue();
    }
}

#endregion

#region NIS2Errors

/// <summary>
/// Guard clause tests for <see cref="NIS2Errors"/> factory methods.
/// Verifies that all error factory methods produce valid <see cref="EncinaError"/> instances.
/// </summary>
public sealed class NIS2ErrorsGuardTests
{
    [Fact]
    public void ComplianceCheckFailed_ShouldCreateError()
    {
        var error = NIS2Errors.ComplianceCheckFailed(5);

        error.Message.ShouldContain("compliance check failed");
    }

    [Fact]
    public void MeasureNotSatisfied_ShouldCreateError()
    {
        var error = NIS2Errors.MeasureNotSatisfied(NIS2Measure.RiskAnalysisAndSecurityPolicies, "Missing");

        error.Message.ShouldContain("RiskAnalysisAndSecurityPolicies");
    }

    [Fact]
    public void MFARequired_ShouldCreateError()
    {
        var error = NIS2Errors.MFARequired("TestRequest");

        error.Message.ShouldContain("TestRequest");
    }

    [Fact]
    public void MFARequired_WithUserId_ShouldCreateError()
    {
        var error = NIS2Errors.MFARequired("TestRequest", "user-1");

        error.Message.ShouldContain("user-1");
    }

    [Fact]
    public void EncryptionRequired_ShouldCreateError()
    {
        var error = NIS2Errors.EncryptionRequired("PII", "at-rest");

        error.Message.ShouldContain("PII");
    }

    [Fact]
    public void SupplierRiskHigh_ShouldCreateError()
    {
        var error = NIS2Errors.SupplierRiskHigh("supplier-1", SupplierRiskLevel.Critical);

        error.Message.ShouldContain("supplier-1");
    }

    [Fact]
    public void SupplyChainCheckFailed_ShouldCreateError()
    {
        var error = NIS2Errors.SupplyChainCheckFailed("supplier-1", "failed");

        error.Message.ShouldContain("supplier-1");
    }

    [Fact]
    public void SupplierNotFound_ShouldCreateError()
    {
        var error = NIS2Errors.SupplierNotFound("unknown-supplier");

        error.Message.ShouldContain("unknown-supplier");
    }

    [Fact]
    public void DeadlineExceeded_ShouldCreateError()
    {
        var error = NIS2Errors.DeadlineExceeded(NIS2NotificationPhase.EarlyWarning, 2.5);

        error.Message.ShouldContain("EarlyWarning");
    }

    [Fact]
    public void IncidentReportFailed_ShouldCreateError()
    {
        var error = NIS2Errors.IncidentReportFailed(Guid.NewGuid(), "failed");

        error.Message.ShouldContain("failed");
    }

    [Fact]
    public void AllPhasesComplete_ShouldCreateError()
    {
        var error = NIS2Errors.AllPhasesComplete(Guid.NewGuid());

        error.Message.ShouldContain("completed");
    }

    [Fact]
    public void ManagementAccountabilityMissing_ShouldCreateError()
    {
        var error = NIS2Errors.ManagementAccountabilityMissing();

        error.Message.ShouldContain("management accountability");
    }

    [Fact]
    public void SupplyChainBlocked_ShouldCreateError()
    {
        var error = NIS2Errors.SupplyChainBlocked("TestRequest", "supplier-1");

        error.Message.ShouldContain("TestRequest");
        error.Message.ShouldContain("supplier-1");
    }

    [Fact]
    public void CheckFailed_WithoutException_ShouldCreateError()
    {
        var error = NIS2Errors.CheckFailed("TestRequest");

        error.Message.ShouldContain("TestRequest");
        error.GetCode().IfNone(string.Empty).ShouldBe(NIS2Errors.CheckFailedCode);
    }

    [Fact]
    public void CheckFailed_WithException_ShouldAttachItAndOmitItsMessage()
    {
        var exception = new InvalidOperationException("SENTINEL-EXCEPTION-MSG");

        var error = NIS2Errors.CheckFailed("TestRequest", exception);

        error.Exception.Match(Some: attached => ReferenceEquals(attached, exception), None: () => false)
            .ShouldBeTrue();
        error.Message.ShouldNotContain("SENTINEL-EXCEPTION-MSG");
    }

    [Fact]
    public void MeasureEvaluationFailed_ShouldCreateError()
    {
        var error = NIS2Errors.MeasureEvaluationFailed(NIS2Measure.IncidentHandling, "failed");

        error.Message.ShouldContain("IncidentHandling");
    }
}

#endregion

#region NIS2AttributeInfo

/// <summary>
/// Guard clause tests for <see cref="NIS2AttributeInfo"/>.
/// </summary>
public sealed class NIS2AttributeInfoGuardTests
{
    [Fact]
    public void FromType_WithNoAttributes_ShouldHaveNoAttributes()
    {
        var info = NIS2AttributeInfo.FromType(typeof(PlainRequest));

        info.IsNIS2Critical.ShouldBeFalse();
        info.RequiresMFA.ShouldBeFalse();
        info.SupplyChainChecks.ShouldBeEmpty();
        info.HasAnyAttribute.ShouldBeFalse();
    }

    [Fact]
    public void FromType_WithNIS2Critical_ShouldDetectAttribute()
    {
        var info = NIS2AttributeInfo.FromType(typeof(CriticalRequest));

        info.IsNIS2Critical.ShouldBeTrue();
        info.CriticalDescription.ShouldBe("Critical operation");
        info.HasAnyAttribute.ShouldBeTrue();
    }

    [Fact]
    public void FromType_WithRequireMFA_ShouldDetectAttribute()
    {
        var info = NIS2AttributeInfo.FromType(typeof(MFARequest));

        info.RequiresMFA.ShouldBeTrue();
        info.MFAReason.ShouldBe("Admin operation");
        info.HasAnyAttribute.ShouldBeTrue();
    }

    [Fact]
    public void FromType_WithSupplyChainCheck_ShouldDetectAttribute()
    {
        var info = NIS2AttributeInfo.FromType(typeof(SupplyChainRequest));

        info.SupplyChainChecks.ShouldContain("payment-provider");
        info.SupplyChainChecks.Count.ShouldBe(1);
        info.HasAnyAttribute.ShouldBeTrue();
    }

    private sealed record PlainRequest;

    [NIS2Critical(Description = "Critical operation")]
    private sealed record CriticalRequest;

    [RequireMFA(Reason = "Admin operation")]
    private sealed record MFARequest;

    [NIS2SupplyChainCheck("payment-provider")]
    private sealed record SupplyChainRequest;
}

#endregion

#region NIS2SupplyChainCheckAttribute

/// <summary>
/// Guard clause tests for <see cref="NIS2SupplyChainCheckAttribute"/>.
/// </summary>
public sealed class NIS2SupplyChainCheckAttributeGuardTests
{
    [Fact]
    public void Constructor_NullSupplierId_ThrowsArgumentNullException()
    {
        var act = () => new NIS2SupplyChainCheckAttribute(null!);

        Should.Throw<ArgumentNullException>(act)
            .ParamName.ShouldBe("supplierId");
    }

    [Fact]
    public void Constructor_ValidSupplierId_ShouldSetProperty()
    {
        var attr = new NIS2SupplyChainCheckAttribute("supplier-1");

        attr.SupplierId.ShouldBe("supplier-1");
        attr.MinimumRiskLevel.ShouldBe(SupplierRiskLevel.Medium);
    }
}

#endregion
