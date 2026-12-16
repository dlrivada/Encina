using System.Diagnostics;

using Encina.Security;
using Encina.Security.ABAC;
using Encina.Security.ABAC.Evaluation;
using Encina.Security.ABAC.Providers;
using Encina.Security.Audit;
using Encina.Security.Encryption.Diagnostics;
using Encina.Security.Health;
using Encina.Security.Secrets.Abstractions;
using Encina.Security.Secrets.Configuration;
using Encina.Security.Secrets.Diagnostics;

using LanguageExt;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

using NSubstitute;

namespace Encina.GuardTests.Security;

/// <summary>
/// Guard tests for <c>SecretsConfigurationProvider</c>: its constructor rejects missing arguments (#4609).
/// </summary>
public sealed class SecretsConfigurationProviderGuardTests
{
    [Fact]
    public void Constructor_NullServiceProvider_ThrowsArgumentNullException()
    {
        var act = () => new SecretsConfigurationProvider(null!, new SecretsConfigurationOptions());

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("serviceProvider");
    }

    [Fact]
    public void Constructor_NullOptions_ThrowsArgumentNullException()
    {
        var services = new ServiceCollection().BuildServiceProvider();

        var act = () => new SecretsConfigurationProvider(services, null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("options");
    }

    [Fact]
    public void Load_WithoutRegisteredReader_LeavesConfigurationEmpty()
    {
        using var sut = new SecretsConfigurationProvider(
            new ServiceCollection().BuildServiceProvider(),
            new SecretsConfigurationOptions { SecretNames = ["db"] });

        sut.Load();

        sut.TryGet("db", out _).ShouldBeFalse();
    }

    [Fact]
    public void Load_WithReader_MapsTheKeyDelimiterToTheConfigurationSeparator()
    {
        var reader = Substitute.For<ISecretReader>();
#pragma warning disable CA2012 // Use ValueTasks correctly - required for NSubstitute mocking pattern
        reader.GetSecretAsync("app--db", Arg.Any<CancellationToken>())
            .Returns(_ => ValueTask.FromResult<Either<EncinaError, string>>("s3cret"));
#pragma warning restore CA2012
        var services = new ServiceCollection().AddSingleton(reader).BuildServiceProvider();
        using var sut = new SecretsConfigurationProvider(
            services,
            new SecretsConfigurationOptions { SecretNames = ["app--db"] });

        sut.Load();

        sut.TryGet($"app{ConfigurationPath.KeyDelimiter}db", out var value).ShouldBeTrue();
        value.ShouldBe("s3cret");
    }
}

/// <summary>
/// Guard tests for <c>SecretsDiagnostics.StartGetSecret</c>: the secret name is recorded as a tag (#4609).
/// </summary>
public sealed class SecretsDiagnosticsGuardTests
{
    [Fact]
    public void StartGetSecret_WithListener_TagsTheActivityWithTheSecretName()
    {
        using var listener = Listen(SecretsDiagnostics.SourceName);

        using var activity = SecretsDiagnostics.StartGetSecret("db-password");

        activity.ShouldNotBeNull();
        activity.GetTagItem(SecretsDiagnostics.TagSecretName).ShouldBe("db-password");
        activity.GetTagItem(SecretsDiagnostics.TagOperation).ShouldBe("get");
    }

    [Fact]
    public void StartSetSecretAndRotateSecret_WithListener_TagTheirOperation()
    {
        using var listener = Listen(SecretsDiagnostics.SourceName);

        using var set = SecretsDiagnostics.StartSetSecret("a");
        using var rotate = SecretsDiagnostics.StartRotateSecret("b");

        set.ShouldNotBeNull();
        set.GetTagItem(SecretsDiagnostics.TagOperation).ShouldBe("set");
        set.GetTagItem(SecretsDiagnostics.TagSecretName).ShouldBe("a");
        rotate.ShouldNotBeNull();
        rotate.GetTagItem(SecretsDiagnostics.TagOperation).ShouldBe("rotate");
        rotate.GetTagItem(SecretsDiagnostics.TagSecretName).ShouldBe("b");
    }

    [Fact]
    public void StartSecretInjection_WithListener_TagsTheRequestType()
    {
        using var listener = Listen(SecretsDiagnostics.SourceName);

        using var activity = SecretsDiagnostics.StartSecretInjection("CreateOrder");

        activity.ShouldNotBeNull();
        activity.GetTagItem(SecretsDiagnostics.TagRequestType).ShouldBe("CreateOrder");
        activity.GetTagItem(SecretsDiagnostics.TagOperation).ShouldBe("inject");
    }

    [Fact]
    public void RecordSuccessAndRecordFailure_SetTheOutcomeAndStatus()
    {
        using var listener = Listen(SecretsDiagnostics.SourceName);
        using var ok = SecretsDiagnostics.StartGetSecret("ok");
        using var failed = SecretsDiagnostics.StartGetSecret("bad");

        SecretsDiagnostics.RecordSuccess(ok);
        SecretsDiagnostics.RecordFailure(failed, "secrets.not_found");

        ok.ShouldNotBeNull();
        ok.Status.ShouldBe(ActivityStatusCode.Ok);
        ok.GetTagItem(SecretsDiagnostics.TagOutcome).ShouldBe("success");
        failed.ShouldNotBeNull();
        failed.Status.ShouldBe(ActivityStatusCode.Error);
        failed.GetTagItem(SecretsDiagnostics.TagOutcome).ShouldBe("failure");
    }

    private static ActivityListener Listen(string sourceName)
    {
        var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == sourceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData
        };
        ActivitySource.AddActivityListener(listener);
        return listener;
    }
}

/// <summary>
/// Guard tests for <c>EncryptionDiagnostics.StartProcess</c>: the request type name is recorded as a tag (#4609).
/// </summary>
public sealed class EncryptionDiagnosticsGuardTests
{
    [Fact]
    public void StartProcess_WithListener_TagsTheActivityWithTheRequestTypeName()
    {
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == EncryptionDiagnostics.SourceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData
        };
        ActivitySource.AddActivityListener(listener);

        using var activity = EncryptionDiagnostics.StartProcess("CreateOrder");

        activity.ShouldNotBeNull();
        activity.OperationName.ShouldBe("Encryption.Process");
        activity.GetTagItem(EncryptionDiagnostics.TagRequestType).ShouldBe("CreateOrder");
    }
}

/// <summary>
/// Guard tests for <see cref="OperationAuditQueryBuilder.ForUser"/> and the builder it belongs to (#4609).
/// </summary>
public sealed class OperationAuditQueryGuardTests
{
    [Fact]
    public void ForUser_StoresTheUserIdInTheBuiltQuery()
    {
        var query = OperationAuditQuery.Builder().ForUser("user-123").Build();

        query.UserId.ShouldBe("user-123");
        query.PageNumber.ShouldBe(1);
        query.PageSize.ShouldBe(OperationAuditQuery.DefaultPageSize);
    }

    [Fact]
    public void Build_CombinesEveryFilterOfTheBuilder()
    {
        var from = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var to = from.AddDays(7);

        var query = OperationAuditQuery.Builder()
            .ForUser("u")
            .ForTenant("t")
            .ForEntity("Order", "42")
            .WithAction("Update")
            .WithOutcome(AuditOutcome.Denied)
            .WithCorrelationId("corr-1")
            .InDateRange(from, to)
            .FromIpAddress("10.0.0.1")
            .WithDurationRange(TimeSpan.FromMilliseconds(5), TimeSpan.FromSeconds(2))
            .OnPage(3)
            .WithPageSize(100)
            .Build();

        query.UserId.ShouldBe("u");
        query.TenantId.ShouldBe("t");
        query.EntityType.ShouldBe("Order");
        query.EntityId.ShouldBe("42");
        query.Action.ShouldBe("Update");
        query.Outcome.ShouldBe(AuditOutcome.Denied);
        query.CorrelationId.ShouldBe("corr-1");
        query.FromUtc.ShouldBe(from);
        query.ToUtc.ShouldBe(to);
        query.IpAddress.ShouldBe("10.0.0.1");
        query.MinDuration.ShouldBe(TimeSpan.FromMilliseconds(5));
        query.MaxDuration.ShouldBe(TimeSpan.FromSeconds(2));
        query.PageNumber.ShouldBe(3);
        query.PageSize.ShouldBe(100);
    }
}

/// <summary>
/// Guard tests for the ABAC <c>PolicyTraceNode</c> and <see cref="DefaultAttributeProvider"/> (#4609).
/// </summary>
public sealed class AbacZeroTargetGuardTests
{
    [Fact]
    public void AddChild_WithPolicyId_RecordsTheChildUnderTheRoot()
    {
        var root = PolicyTraceNode.CreateRoot(maxEntries: 5);

        var child = root.AddChild("policy-1", isPolicySet: false, version: "2");
        child.ShouldNotBeNull();
        child.Complete(Effect.Permit, PolicyTraceReason.Evaluated, ["rule-a"]);

        var traces = root.ToTraces();
        traces.Count.ShouldBe(1);
        traces[0].PolicyId.ShouldBe("policy-1");
        traces[0].IsPolicySet.ShouldBeFalse();
        traces[0].Version.ShouldBe("2");
        traces[0].Effect.ShouldBe(Effect.Permit);
        traces[0].DecisiveRuleIds.ShouldBe(["rule-a"]);
        root.Truncated.ShouldBeFalse();
    }

    [Fact]
    public void AddChild_BudgetSpent_ReturnsNullAndMarksTheTraceTruncated()
    {
        var root = PolicyTraceNode.CreateRoot(maxEntries: 1);
        root.AddChild("first", isPolicySet: true, version: null).ShouldNotBeNull();

        var dropped = root.AddChild("second", isPolicySet: false, version: null);

        dropped.ShouldBeNull();
        root.Truncated.ShouldBeTrue();
        root.ToTraces().Select(t => t.PolicyId).ShouldBe(["first"]);
    }

    [Fact]
    public async Task GetSubjectAttributesAsync_AnyIdentity_ReturnsNoAttributes()
    {
        var sut = new DefaultAttributeProvider();

        var attributes = await sut.GetSubjectAttributesAsync(RequestIdentity.Anonymous);

        attributes.ShouldBeEmpty();
    }

    [Fact]
    public async Task GetResourceAndEnvironmentAttributesAsync_ReturnNoAttributes()
    {
        var sut = new DefaultAttributeProvider();

        (await sut.GetResourceAttributesAsync("resource")).ShouldBeEmpty();
        (await sut.GetEnvironmentAttributesAsync()).ShouldBeEmpty();
    }
}

/// <summary>
/// Guard tests for <see cref="SecurityHealthCheck"/>: the constructor stores the provider the probe resolves from (#4609).
/// </summary>
public sealed class SecurityHealthCheckGuardTests
{
    [Fact]
    public async Task CheckHealthAsync_NoServicesRegistered_ReportsEveryMissingService()
    {
        var sut = new SecurityHealthCheck(new ServiceCollection().BuildServiceProvider());

        var result = await sut.CheckHealthAsync(new HealthCheckContext());

        result.Status.ShouldBe(HealthStatus.Unhealthy);
        result.Description.ShouldNotBeNull();
        result.Description.ShouldContain(nameof(ISecurityContextAccessor));
        result.Description.ShouldContain(nameof(IPermissionEvaluator));
        result.Description.ShouldContain(nameof(IResourceOwnershipEvaluator));
    }

    [Fact]
    public async Task CheckHealthAsync_AllServicesRegistered_IsHealthy()
    {
        var services = new ServiceCollection()
            .AddSingleton(Substitute.For<ISecurityContextAccessor>())
            .AddSingleton(Substitute.For<IPermissionEvaluator>())
            .AddSingleton(Substitute.For<IResourceOwnershipEvaluator>())
            .BuildServiceProvider();
        var sut = new SecurityHealthCheck(services);

        var result = await sut.CheckHealthAsync(new HealthCheckContext());

        result.Status.ShouldBe(HealthStatus.Healthy);
    }
}
