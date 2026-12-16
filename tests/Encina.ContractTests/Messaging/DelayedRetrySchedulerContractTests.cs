using Encina.Messaging.Recoverability;
using Encina.Messaging.Serialization;
using Encina.Recoverability;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;

namespace Encina.ContractTests.Messaging;

/// <summary>
/// The <see cref="IDelayedRetryScheduler"/> contract run against the real <see cref="DelayedRetryScheduler"/>:
/// scheduling persists one message through the store with the delay applied from the injected clock, the stored
/// request type is the runtime type and the context metadata carries only the error code, never its message;
/// cancelling returns <c>Right</c> whether or not a retry existed.
/// </summary>
[Trait("Category", "Contract")]
public sealed class DelayedRetrySchedulerContractTests
{
    private sealed record PaymentCommand(int Amount);

    private readonly IDelayedRetryStore _store = Substitute.For<IDelayedRetryStore>();
    private readonly IDelayedRetryMessageFactory _factory = Substitute.For<IDelayedRetryMessageFactory>();
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero));
    private readonly DelayedRetryScheduler _sut;
    private DelayedRetryMessageData? _captured;

    public DelayedRetrySchedulerContractTests()
    {
        var message = Substitute.For<IDelayedRetryMessage>();
        message.Id.Returns(Guid.NewGuid());
        _factory.Create(Arg.Do<DelayedRetryMessageData>(d => _captured = d)).Returns(message);

        _sut = new DelayedRetryScheduler(
            _store, _factory, NullLogger<DelayedRetryScheduler>.Instance, new JsonMessageSerializer(), _clock);
    }

    private static RecoverabilityContext NewContext(string? sentinelMessage = null)
    {
        var context = new RecoverabilityContext { CorrelationId = "corr-1", RequestTypeName = typeof(PaymentCommand).FullName };
        if (sentinelMessage is not null)
        {
            context.RecordFailedAttempt(
                EncinaErrors.Create("PAY_FAILED", sentinelMessage),
                new InvalidOperationException(sentinelMessage),
                ErrorClassification.Transient);
        }

        return context;
    }

    [Fact]
    public void ImplementsIDelayedRetryScheduler()
    {
        _sut.ShouldBeAssignableTo<IDelayedRetryScheduler>();
        typeof(DelayedRetryScheduler).IsSealed.ShouldBeTrue();
    }

    [Fact]
    public async Task ScheduleRetryAsync_PersistsOneMessage_AndReturnsRight()
    {
        var context = NewContext();

        var result = await _sut.ScheduleRetryAsync(new PaymentCommand(10), context, TimeSpan.FromMinutes(5), 1);

        result.ShouldBeRight();
        await _store.Received(1).AddAsync(Arg.Any<IDelayedRetryMessage>(), Arg.Any<CancellationToken>());
        _captured.ShouldNotBeNull();
        _captured.RecoverabilityContextId.ShouldBe(context.Id);
        _captured.DelayedRetryAttempt.ShouldBe(1);
        _captured.CorrelationId.ShouldBe("corr-1");
    }

    [Fact]
    public async Task ScheduleRetryAsync_AppliesTheDelayToTheInjectedClock()
    {
        await _sut.ScheduleRetryAsync(new PaymentCommand(10), NewContext(), TimeSpan.FromMinutes(5), 0);

        _captured.ShouldNotBeNull();
        _captured.ScheduledAtUtc.ShouldBe(_clock.GetUtcNow().UtcDateTime);
        _captured.ExecuteAtUtc.ShouldBe(_clock.GetUtcNow().UtcDateTime.AddMinutes(5));
    }

    [Fact]
    public async Task ScheduleRetryAsync_AnAbsurdDelay_SaturatesInsteadOfThrowing()
    {
        var result = await _sut.ScheduleRetryAsync(new PaymentCommand(10), NewContext(), TimeSpan.MaxValue, 0);

        result.ShouldBeRight();
        _captured.ShouldNotBeNull();
        _captured.ExecuteAtUtc.ShouldBeGreaterThan(_captured.ScheduledAtUtc);
    }

    [Fact]
    public async Task ScheduleRetryAsync_StoresTheRuntimeTypeOfTheRequest()
    {
        object request = new PaymentCommand(10);

        await _sut.ScheduleRetryAsync(request, NewContext(), TimeSpan.FromSeconds(1), 0);

        _captured.ShouldNotBeNull();
        _captured.RequestType.ShouldContain(nameof(PaymentCommand));
        _captured.RequestContent.ShouldContain("10");
    }

    [Fact]
    public async Task ScheduleRetryAsync_ContextMetadata_CarriesTheErrorCodeButNeverTheErrorMessage()
    {
        const string Sentinel = "patient-record-4711";

        await _sut.ScheduleRetryAsync(new PaymentCommand(10), NewContext(Sentinel), TimeSpan.FromSeconds(1), 0);

        _captured.ShouldNotBeNull();
        _captured.ContextContent.ShouldContain("\"lastErrorCode\":\"PAY_FAILED\"");
        _captured.ContextContent.ShouldNotContain(Sentinel);
    }

    [Fact]
    public async Task CancelScheduledRetryAsync_ReturnsRight_WhetherOrNotARetryExisted()
    {
        var existing = Guid.NewGuid();
        var missing = Guid.NewGuid();
        _store.DeleteByContextIdAsync(existing, Arg.Any<CancellationToken>()).Returns(true);
        _store.DeleteByContextIdAsync(missing, Arg.Any<CancellationToken>()).Returns(false);

        (await _sut.CancelScheduledRetryAsync(existing)).ShouldBeRight();
        (await _sut.CancelScheduledRetryAsync(missing)).ShouldBeRight();

        await _store.Received(1).DeleteByContextIdAsync(existing, Arg.Any<CancellationToken>());
        await _store.Received(1).DeleteByContextIdAsync(missing, Arg.Any<CancellationToken>());
    }
}
