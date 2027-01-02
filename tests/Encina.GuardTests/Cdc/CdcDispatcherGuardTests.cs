using Encina.Cdc;
using Encina.Cdc.Abstractions;
using Encina.Cdc.DeadLetter;
using Encina.Cdc.Errors;
using Encina.Cdc.Messaging;
using Encina.Cdc.Processing;
using LanguageExt;
using Microsoft.Extensions.Logging.Abstractions;

namespace Encina.GuardTests.Cdc;

/// <summary>
/// Guard clause tests for <see cref="CdcDispatcher"/>.
/// Verifies that all null/invalid parameters are properly guarded.
/// </summary>
public sealed class CdcDispatcherGuardTests
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<CdcDispatcher> _logger;
    private readonly CdcConfiguration _configuration;

    public CdcDispatcherGuardTests()
    {
        _serviceProvider = Substitute.For<IServiceProvider>();
        _logger = NullLogger<CdcDispatcher>.Instance;
        _configuration = new CdcConfiguration();
    }

    #region Constructor Guards

    /// <summary>
    /// Verifies that the constructor throws ArgumentNullException when serviceProvider is null.
    /// </summary>
    [Fact]
    public void Constructor_NullServiceProvider_ShouldThrowArgumentNullException()
    {
        // Act
        var act = () => new CdcDispatcher(null!, _logger, _configuration);

        // Assert
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("serviceProvider");
    }

    /// <summary>
    /// Verifies that the constructor throws ArgumentNullException when logger is null.
    /// </summary>
    [Fact]
    public void Constructor_NullLogger_ShouldThrowArgumentNullException()
    {
        // Act
        var act = () => new CdcDispatcher(_serviceProvider, null!, _configuration);

        // Assert
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("logger");
    }

    /// <summary>
    /// Verifies that the constructor throws ArgumentNullException when configuration is null.
    /// </summary>
    [Fact]
    public void Constructor_NullConfiguration_ShouldThrowArgumentNullException()
    {
        // Act
        var act = () => new CdcDispatcher(_serviceProvider, _logger, null!);

        // Assert
        var ex = Should.Throw<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("configuration");
    }

    #endregion

    #region DispatchAsync Guards

    /// <summary>
    /// Verifies that DispatchAsync throws ArgumentNullException when changeEvent is null.
    /// </summary>
    [Fact]
    public async Task DispatchAsync_NullChangeEvent_ShouldThrowArgumentNullException()
    {
        // Arrange
        var dispatcher = new CdcDispatcher(_serviceProvider, _logger, _configuration);
        ChangeEvent changeEvent = null!;

        // Act
        var act = async () => await dispatcher.DispatchAsync(changeEvent);

        // Assert
        var ex = await Should.ThrowAsync<ArgumentNullException>(act);
        ex.ParamName.ShouldBe("changeEvent");
    }

    #endregion

    #region DispatchAsync per-event scope

    /// <summary>
    /// Verifies that a mapped event whose scope cannot be created is reported as a Left, not thrown (#5226).
    /// </summary>
    [Fact]
    public async Task DispatchAsync_ScopeCannotBeCreated_ShouldReturnLeft()
    {
        // Arrange: a provider with no IServiceScopeFactory
        _configuration.WithTableMapping<object>("orders");
        _configuration.AddHandler<object, ObjectHandler>();
        var dispatcher = new CdcDispatcher(_serviceProvider, _logger, _configuration);
        var changeEvent = new ChangeEvent(
            "orders",
            ChangeOperation.Insert,
            null,
            new object(),
            new ChangeMetadata(Substitute.For<CdcPosition>(), DateTime.UnixEpoch, null, null, null));

        // Act
        var result = await dispatcher.DispatchAsync(changeEvent);

        // Assert
        var error = result.Match(Right: _ => throw new InvalidOperationException("expected Left"), Left: e => e);
        error.Message.ShouldStartWith($"[{CdcErrorCodes.HandlerFailed}]");
    }

    #endregion

    #region ICdcEventInterceptor default method

    [Fact]
    public async Task OnShardedEventDispatchedAsync_DefaultImplementation_PassesTheEventAndToken()
    {
        var interceptor = new UnshardedInterceptor();
        var changeEvent = new ChangeEvent(
            "orders",
            ChangeOperation.Insert,
            null,
            new object(),
            new ChangeMetadata(Substitute.For<CdcPosition>(), DateTime.UnixEpoch, null, null, null));
        using var cancellation = new CancellationTokenSource();

        await ((ICdcEventInterceptor)interceptor).OnShardedEventDispatchedAsync(changeEvent, "shard-1", cancellation.Token);

        interceptor.Received.ShouldBeSameAs(changeEvent);
        interceptor.Token.ShouldBe(cancellation.Token);
    }

    private sealed class UnshardedInterceptor : ICdcEventInterceptor
    {
        public ChangeEvent? Received { get; private set; }

        public CancellationToken Token { get; private set; }

        public ValueTask<Either<EncinaError, Unit>> OnEventDispatchedAsync(
            ChangeEvent changeEvent,
            CancellationToken cancellationToken = default)
        {
            Received = changeEvent;
            Token = cancellationToken;
            return new(Prelude.Right<EncinaError, Unit>(Prelude.unit));
        }
    }

    #endregion

    #region CdcProcessor paths

    [Fact]
    public async Task CdcProcessor_Disabled_ReturnsWithoutResolvingServices()
    {
        var provider = Substitute.For<IServiceProvider>();
        using var sut = new CdcProcessor(provider, NullLogger<CdcProcessor>.Instance, new CdcOptions { Enabled = false });

        await sut.StartAsync(CancellationToken.None);
        await sut.ExecuteTask!;

        provider.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task CdcProcessor_EmptyStream_PollsAgainWithoutDeadLettering()
    {
        var connector = Substitute.For<ICdcConnector>();
        var streams = 0;
        connector.ConnectorId.Returns("empty");
        connector.StreamChangesAsync(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            Interlocked.Increment(ref streams);
            return NoChanges();
        });
        var services = new ServiceCollection();
        services.AddSingleton(connector);
        services.AddSingleton(Substitute.For<ICdcDispatcher>());
        services.AddSingleton(Substitute.For<ICdcPositionStore>());
        using var provider = services.BuildServiceProvider();
        var deadLetters = new InMemoryCdcDeadLetterStore();
        using var sut = new CdcProcessor(
            provider,
            NullLogger<CdcProcessor>.Instance,
            new CdcOptions { Enabled = true, PollingInterval = TimeSpan.FromMilliseconds(5) },
            deadLetters);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));

        await sut.StartAsync(timeout.Token);
        while (Volatile.Read(ref streams) < 2)
        {
            await Task.Delay(1, timeout.Token);
        }

        await sut.StopAsync(timeout.Token);

        (await deadLetters.GetPendingAsync(1, timeout.Token)).IfLeft(_ => []).ShouldBeEmpty();
    }

    private static async IAsyncEnumerable<Either<EncinaError, ChangeEvent>> NoChanges()
    {
        await Task.CompletedTask;
        yield break;
    }

    private sealed class ObjectHandler : IChangeEventHandler<object>
    {
        public ValueTask<Either<EncinaError, Unit>> HandleInsertAsync(object entity, ChangeContext context) =>
            new(Prelude.Right<EncinaError, Unit>(Prelude.unit));

        public ValueTask<Either<EncinaError, Unit>> HandleUpdateAsync(object before, object after, ChangeContext context) =>
            new(Prelude.Right<EncinaError, Unit>(Prelude.unit));

        public ValueTask<Either<EncinaError, Unit>> HandleDeleteAsync(object entity, ChangeContext context) =>
            new(Prelude.Right<EncinaError, Unit>(Prelude.unit));
    }

    #endregion
}
