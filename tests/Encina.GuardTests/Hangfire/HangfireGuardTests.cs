using Encina.Hangfire;
using Encina.Hangfire.Health;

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
        Should.Throw<ArgumentOutOfRangeException>(() =>
            new global::Hangfire.Common.JobFilterCollection().UseEncinaAutomaticRetry(-1));
    }

    [Fact]
    public void RequestAdapter_NullErrorClassifier_UsesDefault()
    {
        var encina = Substitute.For<IEncina>();
        var sut = new HangfireRequestJobAdapter<TestRequest, TestResponse>(encina,
            NullLogger<HangfireRequestJobAdapter<TestRequest, TestResponse>>.Instance, errorClassifier: null);
        sut.ShouldNotBeNull();
    }

    // ─── Test types ───

    public sealed record TestNotification : INotification;
    public sealed record TestRequest : IRequest<TestResponse>;
    public sealed record TestResponse;
}
