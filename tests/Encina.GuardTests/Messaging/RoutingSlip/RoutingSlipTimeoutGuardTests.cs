using Encina.Messaging.RoutingSlip;

using LanguageExt;

using Microsoft.Extensions.Time.Testing;

using Shouldly;

using static LanguageExt.Prelude;

namespace Encina.GuardTests.Messaging.RoutingSlip;

/// <summary>
/// The time bound of a routing slip fails closed (#3305): a value the runner cannot enforce is rejected, and a run
/// that outlives its bound is never reported as a success.
/// </summary>
public class RoutingSlipTimeoutGuardTests
{
    private static readonly TimeSpan Bound = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan TooLong = TimeSpan.FromMilliseconds(uint.MaxValue);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void DefaultTimeout_NonPositive_ThrowsArgumentOutOfRangeException(int minutes)
    {
        var options = new RoutingSlipOptions();

        Should.Throw<ArgumentOutOfRangeException>(() => options.DefaultTimeout = TimeSpan.FromMinutes(minutes));
    }

    [Fact]
    public void DefaultTimeout_LongerThanTheTimerSupports_ThrowsArgumentOutOfRangeException()
    {
        var options = new RoutingSlipOptions();

        Should.Throw<ArgumentOutOfRangeException>(() => options.DefaultTimeout = TooLong);
    }

    [Fact]
    public void WithTimeout_LongerThanTheTimerSupports_ThrowsArgumentOutOfRangeException()
    {
        var builder = RoutingSlipBuilder.Create<Data>("Slip");

        Should.Throw<ArgumentOutOfRangeException>(() => builder.WithTimeout(TooLong)).ParamName.ShouldBe("timeout");
    }

    [Fact]
    public async Task RunAsync_StepOutlivesTheTimeout_ReturnsTimeout()
    {
        // Arrange
        var time = new FakeTimeProvider();
        var sut = new RoutingSlipRunner(
            Substitute.For<IRequestContextAccessor>(),
            new RoutingSlipOptions(),
            NullLogger<RoutingSlipRunner>.Instance,
            time);
        var definition = RoutingSlipBuilder.Create<Data>("Slip")
            .Step("Step1")
                .Execute((data, _, ct) =>
                {
                    time.Advance(Bound);
                    ct.ThrowIfCancellationRequested();
                    return ValueTask.FromResult(Right<EncinaError, Data>(data));
                })
            .WithTimeout(Bound)
            .Build();

        // Act
        var result = await sut.RunAsync(definition, new Data());

        // Assert
        result.LeftAsEnumerable().First().GetCode().IfNone(string.Empty).ShouldBe(RoutingSlipErrorCodes.Timeout);
    }

    [Fact]
    public async Task RunAsync_CompletionHandlerFinishesAfterTheTimeout_ReturnsTimeout()
    {
        // Arrange
        var time = new FakeTimeProvider();
        var sut = new RoutingSlipRunner(
            Substitute.For<IRequestContextAccessor>(),
            new RoutingSlipOptions(),
            NullLogger<RoutingSlipRunner>.Instance,
            time);
        var definition = RoutingSlipBuilder.Create<Data>("Slip")
            .Step("Step1")
                .Execute((data, _, _) => ValueTask.FromResult(Right<EncinaError, Data>(data)))
            .OnCompletion((_, _, _) =>
            {
                time.Advance(Bound);
                return Task.CompletedTask;
            })
            .WithTimeout(Bound)
            .Build();

        // Act
        var result = await sut.RunAsync(definition, new Data());

        // Assert
        result.LeftAsEnumerable().First().GetCode().IfNone(string.Empty).ShouldBe(RoutingSlipErrorCodes.Timeout);
    }

    [Fact]
    public async Task RunAsync_ATokenCallbackThrowsAtTheBound_TheTimerDoesNotThrow()
    {
        // Arrange
        var time = new FakeTimeProvider();
        var sut = new RoutingSlipRunner(
            Substitute.For<IRequestContextAccessor>(),
            new RoutingSlipOptions(),
            NullLogger<RoutingSlipRunner>.Instance,
            time);
        var release = new TaskCompletionSource<Either<EncinaError, Data>>();
        var definition = RoutingSlipBuilder.Create<Data>("Slip")
            .Step("Step1")
                .Execute((_, _, ct) =>
                {
                    ct.Register(() => throw new InvalidOperationException("callback failed"));
                    return new ValueTask<Either<EncinaError, Data>>(release.Task);
                })
            .WithTimeout(Bound)
            .Build();

        // Act
        var run = sut.RunAsync(definition, new Data()).AsTask();
        Should.NotThrow(() => time.Advance(Bound));
        release.SetResult(Right<EncinaError, Data>(new Data()));

        // Assert
        (await run).LeftAsEnumerable().First().GetCode().IfNone(string.Empty).ShouldBe(RoutingSlipErrorCodes.Timeout);
    }

    [Fact]
    public async Task RunAsync_TimerFiringAfterTheRunEnded_DoesNotThrow()
    {
        // Arrange
        var time = new CapturingTimeProvider();
        var sut = new RoutingSlipRunner(
            Substitute.For<IRequestContextAccessor>(),
            new RoutingSlipOptions(),
            NullLogger<RoutingSlipRunner>.Instance,
            time);
        var definition = RoutingSlipBuilder.Create<Data>("Slip")
            .Step("Step1")
                .Execute((data, _, _) => ValueTask.FromResult(Right<EncinaError, Data>(data)))
            .Build();

        // Act
        var result = await sut.RunAsync(definition, new Data());

        // Assert
        result.IsRight.ShouldBeTrue();
        Should.NotThrow(() => time.Fire());
    }

    /// <summary>A clock whose timer can fire after its owner disposed it, as a system timer already queued can.</summary>
    private sealed class CapturingTimeProvider : TimeProvider
    {
        private TimerCallback? _callback;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            _callback = callback;
            return Substitute.For<ITimer>();
        }

        public void Fire() => _callback!(null);
    }

    private sealed class Data;
}
