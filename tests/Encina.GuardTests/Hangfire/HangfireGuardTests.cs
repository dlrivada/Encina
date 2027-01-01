using Encina.Hangfire;
using Encina.Hangfire.Health;

using Hangfire;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using Shouldly;

namespace Encina.GuardTests.Hangfire;

/// <summary>
/// Guard tests for Encina.Hangfire covering constructor and method null guards.
/// </summary>
[Trait("Category", "Guard")]
public sealed class HangfireGuardTests
{
    // ─── HangfireNotificationJobAdapter constructor guards ───

    [Fact]
    public void NotificationAdapter_NullEncina_Throws()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            new HangfireNotificationJobAdapter<TestNotification>(null!,
                NullLogger<HangfireNotificationJobAdapter<TestNotification>>.Instance));
        ex.ParamName.ShouldBe("encina");
    }

    [Fact]
    public void NotificationAdapter_NullLogger_Throws()
    {
        var encina = Substitute.For<IEncina>();
        var ex = Should.Throw<ArgumentNullException>(() =>
            new HangfireNotificationJobAdapter<TestNotification>(encina, null!));
        ex.ParamName.ShouldBe("logger");
    }

    [Fact]
    public void NotificationAdapter_ValidArgs_Constructs()
    {
        var encina = Substitute.For<IEncina>();
        var sut = new HangfireNotificationJobAdapter<TestNotification>(encina,
            NullLogger<HangfireNotificationJobAdapter<TestNotification>>.Instance);
        sut.ShouldNotBeNull();
    }

    [Fact]
    public async Task NotificationAdapter_PublishAsync_NullNotification_Throws()
    {
        var encina = Substitute.For<IEncina>();
        var sut = new HangfireNotificationJobAdapter<TestNotification>(encina,
            NullLogger<HangfireNotificationJobAdapter<TestNotification>>.Instance);

        var ex = await Should.ThrowAsync<ArgumentNullException>(
            () => sut.PublishAsync(null!));
        ex.ParamName.ShouldBe("notification");
    }

    // ─── HangfireRequestJobAdapter constructor guards ───

    [Fact]
    public void RequestAdapter_NullEncina_Throws()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            new HangfireRequestJobAdapter<TestRequest, TestResponse>(null!,
                NullLogger<HangfireRequestJobAdapter<TestRequest, TestResponse>>.Instance));
        ex.ParamName.ShouldBe("encina");
    }

    [Fact]
    public void RequestAdapter_NullLogger_Throws()
    {
        var encina = Substitute.For<IEncina>();
        var ex = Should.Throw<ArgumentNullException>(() =>
            new HangfireRequestJobAdapter<TestRequest, TestResponse>(encina, null!));
        ex.ParamName.ShouldBe("logger");
    }

    [Fact]
    public void RequestAdapter_ValidArgs_Constructs()
    {
        var encina = Substitute.For<IEncina>();
        var sut = new HangfireRequestJobAdapter<TestRequest, TestResponse>(encina,
            NullLogger<HangfireRequestJobAdapter<TestRequest, TestResponse>>.Instance);
        sut.ShouldNotBeNull();
    }

    [Fact]
    public async Task RequestAdapter_ExecuteAsync_NullRequest_Throws()
    {
        var encina = Substitute.For<IEncina>();
        var sut = new HangfireRequestJobAdapter<TestRequest, TestResponse>(encina,
            NullLogger<HangfireRequestJobAdapter<TestRequest, TestResponse>>.Instance);

        var ex = await Should.ThrowAsync<ArgumentNullException>(
            () => sut.ExecuteAsync(null!));
        ex.ParamName.ShouldBe("request");
    }

    // ─── HangfireHealthCheck ───

    [Fact]
    public void HangfireHealthCheck_NullServiceProvider_Throws()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            new HangfireHealthCheck(null!, null));
        ex.ParamName.ShouldBe("serviceProvider");
    }

    [Fact]
    public void HangfireHealthCheck_Constructs()
    {
        using var sp = new ServiceCollection().BuildServiceProvider();
        var sut = new HangfireHealthCheck(sp, null);
        sut.ShouldNotBeNull();
    }

    // ─── EncinaHangfireOptions ───

    [Fact]
    public void EncinaHangfireOptions_Defaults()
    {
        var options = new EncinaHangfireOptions();

        options.ShouldNotBeNull();
        options.ProviderHealthCheck.ShouldNotBeNull();
    }

    // ─── EncinaAutomaticRetry ───

    [Fact]
    public void UseEncinaAutomaticRetry_NullFilters_Throws()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            EncinaAutomaticRetry.UseEncinaAutomaticRetry(null!));
        ex.ParamName.ShouldBe("filters");
    }

    [Fact]
    public void EncinaAutomaticRetry_Create_NegativeAttempts_Throws()
    {
        var ex = Should.Throw<ArgumentOutOfRangeException>(() => EncinaAutomaticRetry.Create(-1));
        ex.ParamName.ShouldBe("attempts");
    }

    [Fact]
    public void UseEncinaAutomaticRetry_NegativeAttempts_Throws()
    {
        var ex = Should.Throw<ArgumentOutOfRangeException>(() =>
            new global::Hangfire.Common.JobFilterCollection().UseEncinaAutomaticRetry(-1));
        ex.ParamName.ShouldBe("attempts");
    }

    [Fact]
    public void RequestAdapter_NullErrorClassifier_UsesDefault()
    {
        var encina = Substitute.For<IEncina>();
        var sut = new HangfireRequestJobAdapter<TestRequest, TestResponse>(encina,
            NullLogger<HangfireRequestJobAdapter<TestRequest, TestResponse>>.Instance, errorClassifier: null);
        sut.ShouldNotBeNull();
    }

    // ─── ServiceCollectionExtensions guards ───

    [Fact]
    public void AddEncinaHangfire_NullServices_Throws()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            ((IServiceCollection)null!).AddEncinaHangfire());
        ex.ParamName.ShouldBe("services");
    }

    [Fact]
    public void AddEncinaHangfire_NullConfigure_RegistersAdapters()
    {
        var services = new ServiceCollection();

        services.AddEncinaHangfire(configure: null);

        services.ShouldContain(d => d.ServiceType == typeof(HangfireRequestJobAdapter<,>));
    }

    public static TheoryData<string, Action<IBackgroundJobClient>> NullClientCalls => new()
    {
        { "EnqueueRequest", c => c.EnqueueRequest<TestRequest, TestResponse>(new TestRequest()) },
        { "EnqueueRequestWithResult", c => c.EnqueueRequestWithResult<TestRequest, TestResponse>(new TestRequest()) },
        { "ScheduleRequestWithDelay", c => c.ScheduleRequestWithDelay<TestRequest, TestResponse>(new TestRequest(), TimeSpan.Zero) },
        { "ScheduleRequestAt", c => c.ScheduleRequestAt<TestRequest, TestResponse>(new TestRequest(), DateTimeOffset.UnixEpoch) },
        { "EnqueueNotification", c => c.EnqueueNotification(new TestNotification()) },
        { "ScheduleNotificationWithDelay", c => c.ScheduleNotificationWithDelay(new TestNotification(), TimeSpan.Zero) },
        { "ScheduleNotificationAt", c => c.ScheduleNotificationAt(new TestNotification(), DateTimeOffset.UnixEpoch) },
    };

    // The payload is null as well: Hangfire's own Enqueue/Schedule extensions reject a null client with
    // ArgumentNullException("client"), so only the member's own client check (which runs before the payload
    // check) can make this throw "client"; without it the payload check would throw "request"/"notification".
    [Theory]
    [MemberData(nameof(NullPayloadCalls))]
    public void BackgroundJobExtensions_NullClient_Throws(string method, string payloadParamName, Action<IBackgroundJobClient> call)
    {
        payloadParamName.ShouldNotBe("client");

        var ex = Should.Throw<ArgumentNullException>(() => call(null!), method);
        ex.ParamName.ShouldBe("client");
    }

    public static TheoryData<string, string, Action<IBackgroundJobClient>> NullPayloadCalls => new()
    {
        { "EnqueueRequest", "request", c => c.EnqueueRequest<TestRequest, TestResponse>(null!) },
        { "EnqueueRequestWithResult", "request", c => c.EnqueueRequestWithResult<TestRequest, TestResponse>(null!) },
        { "ScheduleRequestWithDelay", "request", c => c.ScheduleRequestWithDelay<TestRequest, TestResponse>(null!, TimeSpan.Zero) },
        { "ScheduleRequestAt", "request", c => c.ScheduleRequestAt<TestRequest, TestResponse>(null!, DateTimeOffset.UnixEpoch) },
        { "EnqueueNotification", "notification", c => c.EnqueueNotification<TestNotification>(null!) },
        { "ScheduleNotificationWithDelay", "notification", c => c.ScheduleNotificationWithDelay<TestNotification>(null!, TimeSpan.Zero) },
        { "ScheduleNotificationAt", "notification", c => c.ScheduleNotificationAt<TestNotification>(null!, DateTimeOffset.UnixEpoch) },
    };

    [Theory]
    [MemberData(nameof(NullPayloadCalls))]
    public void BackgroundJobExtensions_NullPayload_ThrowsAndCreatesNoJob(
        string method, string paramName, Action<IBackgroundJobClient> call)
    {
        var client = Substitute.For<IBackgroundJobClient>();

        var ex = Should.Throw<ArgumentNullException>(() => call(client), method);

        ex.ParamName.ShouldBe(paramName);
        client.ReceivedCalls().ShouldBeEmpty();
    }

    [Theory]
    [MemberData(nameof(NullClientCalls))]
    public void BackgroundJobExtensions_ValidArguments_CreateOneJob(string method, Action<IBackgroundJobClient> call)
    {
        var client = Substitute.For<IBackgroundJobClient>();

        call(client);

        client.ReceivedCalls().Count().ShouldBe(1, method);
    }

    // Every other argument is null as well: Hangfire's AddOrUpdate extension rejects a null manager with
    // ArgumentNullException("manager"), so only the member's own manager check (first in order) makes this
    // throw "manager"; without it the recurringJobId check would throw "recurringJobId".
    [Fact]
    public void AddOrUpdateRecurringRequest_NullManager_Throws()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            ((IRecurringJobManager)null!).AddOrUpdateRecurringRequest<TestRequest, TestResponse>(
                null!, null!, null!));

        ex.ParamName.ShouldBe("manager");
    }

    [Fact]
    public void AddOrUpdateRecurringNotification_NullManager_Throws()
    {
        var ex = Should.Throw<ArgumentNullException>(() =>
            ((IRecurringJobManager)null!).AddOrUpdateRecurringNotification<TestNotification>(
                null!, null!, null!));

        ex.ParamName.ShouldBe("manager");
    }

    [Theory]
    [InlineData("recurringJobId")]
    [InlineData("request")]
    [InlineData("cronExpression")]
    public void AddOrUpdateRecurringRequest_NullArgument_Throws(string paramName)
    {
        var manager = Substitute.For<IRecurringJobManager>();

        var ex = Should.Throw<ArgumentNullException>(() =>
            manager.AddOrUpdateRecurringRequest<TestRequest, TestResponse>(
                paramName == "recurringJobId" ? null! : "job",
                paramName == "request" ? null! : new TestRequest(),
                paramName == "cronExpression" ? null! : "* * * * *"));

        ex.ParamName.ShouldBe(paramName);
        manager.ReceivedCalls().ShouldBeEmpty();
    }

    [Theory]
    [InlineData("recurringJobId")]
    [InlineData("notification")]
    [InlineData("cronExpression")]
    public void AddOrUpdateRecurringNotification_NullArgument_Throws(string paramName)
    {
        var manager = Substitute.For<IRecurringJobManager>();

        var ex = Should.Throw<ArgumentNullException>(() =>
            manager.AddOrUpdateRecurringNotification(
                paramName == "recurringJobId" ? null! : "job",
                paramName == "notification" ? null! : new TestNotification(),
                paramName == "cronExpression" ? null! : "* * * * *"));

        ex.ParamName.ShouldBe(paramName);
        manager.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public void AddOrUpdateRecurringJobs_NullOptions_AddsBothJobs()
    {
        var manager = Substitute.For<IRecurringJobManager>();

        manager.AddOrUpdateRecurringRequest<TestRequest, TestResponse>("r", new TestRequest(), "* * * * *", options: null);
        manager.AddOrUpdateRecurringNotification("n", new TestNotification(), "* * * * *", options: null);

        manager.ReceivedCalls().Count().ShouldBe(2);
    }

    // ─── Test types ───

    public sealed record TestNotification : INotification;
    public sealed record TestRequest : IRequest<TestResponse>;
    public sealed record TestResponse;
}
