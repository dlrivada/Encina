using Encina.Messaging.Health;
using Encina.Quartz;
using Encina.Quartz.Health;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

using Quartz;

using Shouldly;

namespace Encina.GuardTests.Quartz;

/// <summary>
/// Guard tests for Encina.Quartz covering constructor and method null guards.
/// </summary>
[Trait("Category", "Guard")]
public sealed class QuartzGuardTests
{
    // ─── QuartzNotificationJob constructor guards ───

    [Fact]
    public void NotificationJob_NullEncina_Throws()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            new QuartzNotificationJob<TestNotification>(null!,
                NullLogger<QuartzNotificationJob<TestNotification>>.Instance));
        ex.ParamName.ShouldBe("encina");
    }

    [Fact]
    public void NotificationJob_NullLogger_Throws()
    {
        var encina = Substitute.For<IEncina>();
        var ex = Should.Throw<ArgumentNullException>(() =>
            new QuartzNotificationJob<TestNotification>(encina, null!));
        ex.ParamName.ShouldBe("logger");
    }

    [Fact]
    public void NotificationJob_ValidArgs_Constructs()
    {
        var encina = Substitute.For<IEncina>();
        var sut = new QuartzNotificationJob<TestNotification>(encina,
            NullLogger<QuartzNotificationJob<TestNotification>>.Instance);
        sut.ShouldNotBeNull();
    }

    [Fact]
    public async Task NotificationJob_Execute_NullContext_Throws()
    {
        var encina = Substitute.For<IEncina>();
        var sut = new QuartzNotificationJob<TestNotification>(encina,
            NullLogger<QuartzNotificationJob<TestNotification>>.Instance);

        var ex = await Should.ThrowAsync<ArgumentNullException>(
            () => sut.Execute(null!));
        ex.ParamName.ShouldBe("context");
    }

    // ─── QuartzRequestJob constructor guards ───

    [Fact]
    public void RequestJob_NullEncina_Throws()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            new QuartzRequestJob<TestRequest, TestResponse>(null!,
                NullLogger<QuartzRequestJob<TestRequest, TestResponse>>.Instance));
        ex.ParamName.ShouldBe("encina");
    }

    [Fact]
    public void RequestJob_NullLogger_Throws()
    {
        var encina = Substitute.For<IEncina>();
        var ex = Should.Throw<ArgumentNullException>(() =>
            new QuartzRequestJob<TestRequest, TestResponse>(encina, null!));
        ex.ParamName.ShouldBe("logger");
    }

    [Fact]
    public void RequestJob_ValidArgs_Constructs()
    {
        var encina = Substitute.For<IEncina>();
        var sut = new QuartzRequestJob<TestRequest, TestResponse>(encina,
            NullLogger<QuartzRequestJob<TestRequest, TestResponse>>.Instance);
        sut.ShouldNotBeNull();
    }

    [Fact]
    public async Task RequestJob_Execute_NullContext_Throws()
    {
        var encina = Substitute.For<IEncina>();
        var sut = new QuartzRequestJob<TestRequest, TestResponse>(encina,
            NullLogger<QuartzRequestJob<TestRequest, TestResponse>>.Instance);

        var ex = await Should.ThrowAsync<ArgumentNullException>(
            () => sut.Execute(null!));
        ex.ParamName.ShouldBe("context");
    }

    // ─── QuartzHealthCheck constructor guards ───

    [Fact]
    public void QuartzHealthCheck_NullServiceProvider_Throws()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            new QuartzHealthCheck(null!, null));
        ex.ParamName.ShouldBe("serviceProvider");
    }

    // ─── EncinaQuartzOptions ───

    [Fact]
    public void EncinaQuartzOptions_Defaults()
    {
        var options = new EncinaQuartzOptions();

        options.ShouldNotBeNull();
        options.ProviderHealthCheck.ShouldNotBeNull();
        options.ProviderHealthCheck.Enabled.ShouldBeTrue();
        options.ProviderHealthCheck.Timeout.ShouldBe(TimeSpan.FromSeconds(5));
        options.ProviderHealthCheck.Name.ShouldBeNull();
        options.ProviderHealthCheck.Tags.ShouldBe(["encina", "database", "ready"]);
        options.ProviderHealthCheck.FailureStatus.ShouldBe(HealthStatus.Unhealthy);
    }

    // ─── ServiceCollectionExtensions guards ───

    // configureOptions runs before the first call that would reject a null collection with the same
    // ArgumentNullException("services"), so it throws a different exception when the member's own check is missing.
    [Fact]
    public void AddEncinaQuartz_NullServices_Throws()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddEncinaQuartz(
                configureOptions: _ => throw new InvalidOperationException("Reached with a null service collection.")));
        ex.ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaQuartz_NullDelegates_RegistersOptions()
    {
        var services = new ServiceCollection();

        services.AddEncinaQuartz(configure: null, configureOptions: null);

        services.ShouldContain(d => d.ServiceType == typeof(EncinaQuartzOptions));
        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<IOptions<QuartzHostedServiceOptions>>().Value.WaitForJobsToComplete.ShouldBeTrue();
    }

    [Theory]
    [InlineData("scheduler")]
    [InlineData("request")]
    [InlineData("trigger")]
    public async Task ScheduleRequest_NullArgument_Throws(string paramName)
    {
        var scheduler = Substitute.For<IScheduler>();

        var ex = await Should.ThrowAsync<ArgumentNullException>(() =>
            (paramName == "scheduler" ? null! : scheduler).ScheduleRequest<TestRequest, TestResponse>(
                paramName == "request" ? null! : new TestRequest(),
                paramName == "trigger" ? null! : Substitute.For<ITrigger>()));

        ex.ParamName.ShouldBe(paramName);
        scheduler.ReceivedCalls().ShouldBeEmpty();
    }

    [Theory]
    [InlineData("scheduler")]
    [InlineData("notification")]
    [InlineData("trigger")]
    public async Task ScheduleNotification_NullArgument_Throws(string paramName)
    {
        var scheduler = Substitute.For<IScheduler>();

        var ex = await Should.ThrowAsync<ArgumentNullException>(() =>
            (paramName == "scheduler" ? null! : scheduler).ScheduleNotification(
                paramName == "notification" ? null! : new TestNotification(),
                paramName == "trigger" ? null! : Substitute.For<ITrigger>()));

        ex.ParamName.ShouldBe(paramName);
        scheduler.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Schedule_NullJobKey_SchedulesBothJobs()
    {
        var scheduler = Substitute.For<IScheduler>();
        var trigger = TriggerBuilder.Create().WithIdentity("t").StartNow().Build();

        var requestKey = await scheduler.ScheduleRequest<TestRequest, TestResponse>(new TestRequest(), trigger, jobKey: null);
        var notificationKey = await scheduler.ScheduleNotification(new TestNotification(), trigger, jobKey: null);

        requestKey.ShouldBe(trigger.Key);
        notificationKey.ShouldBe(trigger.Key);
        scheduler.ReceivedCalls().Count().ShouldBe(2);
    }

    [Theory]
    [InlineData("configurator")]
    [InlineData("request")]
    [InlineData("configureTrigger")]
    public void AddRequestJob_NullArgument_Throws(string paramName)
    {
        AssertRejectedBeforeRegistering(paramName, configurator =>
            (paramName == "configurator" ? null! : configurator).AddRequestJob<TestRequest, TestResponse>(
                paramName == "request" ? null! : new TestRequest(),
                paramName == "configureTrigger" ? null! : _ => { }));
    }

    [Theory]
    [InlineData("configurator")]
    [InlineData("notification")]
    [InlineData("configureTrigger")]
    public void AddNotificationJob_NullArgument_Throws(string paramName)
    {
        AssertRejectedBeforeRegistering(paramName, configurator =>
            (paramName == "configurator" ? null! : configurator).AddNotificationJob(
                paramName == "notification" ? null! : new TestNotification(),
                paramName == "configureTrigger" ? null! : _ => { }));
    }

    // The configurator cannot be substituted (it has internal members), so the real one is used.
    private static void AssertRejectedBeforeRegistering(
        string paramName, Action<IServiceCollectionQuartzConfigurator> call)
    {
        var services = new ServiceCollection();
        var asserted = false;

        services.AddQuartz(configurator =>
        {
            var registrations = services.Count;

            var ex = Should.Throw<ArgumentNullException>(() => call(configurator));

            ex.ParamName.ShouldBe(paramName);
            services.Count.ShouldBe(registrations);
            asserted = true;
        });

        asserted.ShouldBeTrue();
    }

    [Fact]
    public void AddJobs_NullJobKey_RegistersBothJobsAndTriggers()
    {
        var services = new ServiceCollection();
        var triggers = 0;

        services.AddQuartz(quartz =>
        {
            quartz.AddRequestJob<TestRequest, TestResponse>(new TestRequest(), _ => triggers++, jobKey: null);
            quartz.AddNotificationJob(new TestNotification(), _ => triggers++, jobKey: null);
        });
        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<QuartzOptions>>().Value;

        options.JobDetails.Count.ShouldBe(2);
        triggers.ShouldBe(2);
    }

    public sealed record TestNotification : INotification;
    public sealed record TestRequest : IRequest<TestResponse>;
    public sealed record TestResponse;
}
