using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

using Encina.Cdc;
using Encina.Cdc.Abstractions;
using Encina.Cdc.Errors;
using Encina.Cdc.Messaging;

using LanguageExt;

using Microsoft.Extensions.DependencyInjection;

using static LanguageExt.Prelude;

namespace Encina.UnitTests.Cdc;

/// <summary>
/// Regression tests for #5226: the dispatcher resolves typed handlers and interceptors from one DI scope per
/// change event, so they work where scopes are validated and their scoped dependencies end with the event.
/// </summary>
[Trait("Category", "Unit")]
[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Instantiated by the DI container")]
public sealed class CdcDispatcherScopeTests
{
    private const string Table = "public.orders";

    private static readonly DateTime CapturedAtUtc = new(2026, 2, 1, 12, 0, 0, DateTimeKind.Utc);

    private sealed class Order
    {
        public int Id { get; set; }
    }

    private sealed class Recorder
    {
        public List<ScopedDependency> HandlerDependencies { get; } = [];

        public List<bool> EarlierDependenciesDisposed { get; } = [];

        public List<ScopedDependency> InterceptorDependencies { get; } = [];

        public List<RecordingInterceptor> Interceptors { get; } = [];
    }

    // Only IAsyncDisposable: a synchronous scope disposal would throw, so this also pins the async scope.
    private sealed class ScopedDependency : IAsyncDisposable
    {
        public bool Disposed { get; private set; }

        public ValueTask DisposeAsync()
        {
            Disposed = true;
            return ValueTask.CompletedTask;
        }
    }

    private class OrderHandler(ScopedDependency dependency, Recorder recorder) : IChangeEventHandler<Order>
    {
        public virtual ValueTask<Either<EncinaError, Unit>> HandleInsertAsync(Order entity, ChangeContext context)
        {
            recorder.EarlierDependenciesDisposed.Add(recorder.HandlerDependencies.TrueForAll(d => d.Disposed));
            recorder.HandlerDependencies.Add(dependency);
            return new(Right<EncinaError, Unit>(unit));
        }

        public ValueTask<Either<EncinaError, Unit>> HandleUpdateAsync(Order before, Order after, ChangeContext context) =>
            new(Right<EncinaError, Unit>(unit));

        public ValueTask<Either<EncinaError, Unit>> HandleDeleteAsync(Order entity, ChangeContext context) =>
            new(Right<EncinaError, Unit>(unit));
    }

    private sealed class ThrowingOrderHandler(ScopedDependency dependency, Recorder recorder)
        : OrderHandler(dependency, recorder)
    {
        public override async ValueTask<Either<EncinaError, Unit>> HandleInsertAsync(Order entity, ChangeContext context)
        {
            await base.HandleInsertAsync(entity, context);
            throw new InvalidOperationException("handler failed");
        }
    }

    private sealed class LeftOrderHandler(ScopedDependency dependency, Recorder recorder)
        : OrderHandler(dependency, recorder)
    {
        public override async ValueTask<Either<EncinaError, Unit>> HandleInsertAsync(Order entity, ChangeContext context)
        {
            await base.HandleInsertAsync(entity, context);
            return Left<EncinaError, Unit>(EncinaError.New("handler refused"));
        }
    }

    private sealed class FailingDisposal : IAsyncDisposable
    {
        public ValueTask DisposeAsync() => throw new InvalidOperationException("dispose failed");
    }

    private sealed class FailingDisposalOrderHandler(FailingDisposal dependency) : IChangeEventHandler<Order>
    {
        public ValueTask<Either<EncinaError, Unit>> HandleInsertAsync(Order entity, ChangeContext context) =>
            new(dependency is null ? Left<EncinaError, Unit>(EncinaError.New("missing")) : Right<EncinaError, Unit>(unit));

        public ValueTask<Either<EncinaError, Unit>> HandleUpdateAsync(Order before, Order after, ChangeContext context) =>
            new(Right<EncinaError, Unit>(unit));

        public ValueTask<Either<EncinaError, Unit>> HandleDeleteAsync(Order entity, ChangeContext context) =>
            new(Right<EncinaError, Unit>(unit));
    }

    private interface IUnregistered;

    private sealed class UnresolvableOrderHandler(IUnregistered missing) : IChangeEventHandler<Order>
    {
        public ValueTask<Either<EncinaError, Unit>> HandleInsertAsync(Order entity, ChangeContext context) =>
            throw new InvalidOperationException(missing.ToString());

        public ValueTask<Either<EncinaError, Unit>> HandleUpdateAsync(Order before, Order after, ChangeContext context) =>
            new(Right<EncinaError, Unit>(unit));

        public ValueTask<Either<EncinaError, Unit>> HandleDeleteAsync(Order entity, ChangeContext context) =>
            new(Right<EncinaError, Unit>(unit));
    }

    private sealed class UnresolvableInterceptor(IUnregistered missing) : ICdcEventInterceptor
    {
        public ValueTask<Either<EncinaError, Unit>> OnEventDispatchedAsync(
            ChangeEvent changeEvent,
            CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException(missing.ToString());
    }

    private sealed class RecordingInterceptor : ICdcEventInterceptor
    {
        private readonly ScopedDependency _dependency;
        private readonly Recorder _recorder;

        public RecordingInterceptor(ScopedDependency dependency, Recorder recorder)
        {
            _dependency = dependency;
            _recorder = recorder;
        }

        public ValueTask<Either<EncinaError, Unit>> OnEventDispatchedAsync(
            ChangeEvent changeEvent,
            CancellationToken cancellationToken = default)
        {
            _recorder.Interceptors.Add(this);
            _recorder.InterceptorDependencies.Add(_dependency);
            return new(Right<EncinaError, Unit>(unit));
        }
    }

    private static ServiceProvider BuildProvider<THandler>(
        ServiceProviderOptions options,
        Action<IServiceCollection>? configure = null)
        where THandler : class, IChangeEventHandler<Order>
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<Recorder>();
        services.AddScoped<ScopedDependency>();
        services.AddEncinaCdc(config => config
            .UseCdc()
            .WithTableMapping<Order>(Table)
            .AddHandler<Order, THandler>());
        configure?.Invoke(services);

        return services.BuildServiceProvider(options);
    }

    private static ServiceProviderOptions Validated() => new() { ValidateScopes = true, ValidateOnBuild = true };

    private static ChangeEvent Insert(int id) => new(
        Table,
        ChangeOperation.Insert,
        null,
        JsonSerializer.SerializeToElement(new Order { Id = id }),
        new ChangeMetadata(new TestCdcPosition(id), CapturedAtUtc, null, null, null));

    [Fact]
    public async Task DispatchAsync_ProviderValidatesScopes_RunsTheScopedHandler()
    {
        await using var provider = BuildProvider<OrderHandler>(Validated());

        var result = await provider.GetRequiredService<ICdcDispatcher>().DispatchAsync(Insert(1));

        result.IsRight.ShouldBeTrue();
        provider.GetRequiredService<Recorder>().HandlerDependencies.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task DispatchAsync_TwoEvents_EachHasItsOwnScopedDependencyDisposedWithTheEvent()
    {
        await using var provider = BuildProvider<OrderHandler>(new ServiceProviderOptions());
        var dispatcher = provider.GetRequiredService<ICdcDispatcher>();
        var recorder = provider.GetRequiredService<Recorder>();

        await dispatcher.DispatchAsync(Insert(1));
        await dispatcher.DispatchAsync(Insert(2));

        recorder.HandlerDependencies.Count.ShouldBe(2);
        recorder.HandlerDependencies[0].ShouldNotBeSameAs(recorder.HandlerDependencies[1]);
        recorder.EarlierDependenciesDisposed.ShouldAllBe(disposed => disposed);
        recorder.HandlerDependencies.ShouldAllBe(dependency => dependency.Disposed);
    }

    [Fact]
    public async Task DispatchAsync_ScopedInterceptor_IsResolvedPerEventInTheHandlerScope()
    {
        await using var provider = BuildProvider<OrderHandler>(
            Validated(),
            services => services.AddScoped<ICdcEventInterceptor, RecordingInterceptor>());
        var dispatcher = provider.GetRequiredService<ICdcDispatcher>();
        var recorder = provider.GetRequiredService<Recorder>();

        await dispatcher.DispatchAsync(Insert(1));
        await dispatcher.DispatchAsync(Insert(2));

        recorder.Interceptors.Count.ShouldBe(2);
        recorder.Interceptors[0].ShouldNotBeSameAs(recorder.Interceptors[1]);
        recorder.InterceptorDependencies[0].ShouldBeSameAs(recorder.HandlerDependencies[0]);
        recorder.InterceptorDependencies[1].ShouldBeSameAs(recorder.HandlerDependencies[1]);
    }

    [Fact]
    public async Task DispatchAsync_HandlerThrows_DisposesTheScope()
    {
        await using var provider = BuildProvider<ThrowingOrderHandler>(Validated());

        var result = await provider.GetRequiredService<ICdcDispatcher>().DispatchAsync(Insert(1));

        result.IsLeft.ShouldBeTrue();
        provider.GetRequiredService<Recorder>().HandlerDependencies.ShouldHaveSingleItem().Disposed.ShouldBeTrue();
    }

    [Fact]
    public async Task DispatchAsync_HandlerReturnsLeft_DisposesTheScope()
    {
        await using var provider = BuildProvider<LeftOrderHandler>(Validated());

        var result = await provider.GetRequiredService<ICdcDispatcher>().DispatchAsync(Insert(1));

        result.IsLeft.ShouldBeTrue();
        provider.GetRequiredService<Recorder>().HandlerDependencies.ShouldHaveSingleItem().Disposed.ShouldBeTrue();
    }

    [Fact]
    public async Task DispatchAsync_ScopeDisposalFails_ReturnsHandlerFailed()
    {
        await using var provider = BuildProvider<FailingDisposalOrderHandler>(
            Validated(),
            services => services.AddScoped<FailingDisposal>());

        var result = await provider.GetRequiredService<ICdcDispatcher>().DispatchAsync(Insert(1));

        var error = result.Match(Right: _ => throw new InvalidOperationException("expected Left"), Left: e => e);
        error.Message.ShouldStartWith($"[{CdcErrorCodes.HandlerFailed}]");
    }

    [Fact]
    public async Task DispatchAsync_HandlerCannotBeResolved_ReturnsHandlerFailed()
    {
        await using var provider = BuildProvider<UnresolvableOrderHandler>(new ServiceProviderOptions());

        var result = await provider.GetRequiredService<ICdcDispatcher>().DispatchAsync(Insert(1));

        var error = result.Match(Right: _ => throw new InvalidOperationException("expected Left"), Left: e => e);
        // CdcErrors carries its code as the message prefix.
        error.Message.ShouldStartWith($"[{CdcErrorCodes.HandlerFailed}]");
    }

    [Fact]
    public async Task DispatchAsync_InterceptorCannotBeResolved_ReturnsHandlerFailed()
    {
        await using var provider = BuildProvider<OrderHandler>(
            new ServiceProviderOptions(),
            services => services.AddScoped<ICdcEventInterceptor, UnresolvableInterceptor>());

        var result = await provider.GetRequiredService<ICdcDispatcher>().DispatchAsync(Insert(1));

        var error = result.Match(Right: _ => throw new InvalidOperationException("expected Left"), Left: e => e);
        error.Message.ShouldStartWith($"[{CdcErrorCodes.HandlerFailed}]");
    }
}
