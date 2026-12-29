using LanguageExt;

namespace Encina.Messaging.RoutingSlip;

/// <summary>
/// Builder for configuring a single step in a routing slip.
/// </summary>
/// <typeparam name="TData">The type of data being routed.</typeparam>
public sealed class RoutingSlipStepBuilder<TData>
    where TData : class, new()
{
    private readonly RoutingSlipBuilder<TData> _parent;
    private readonly string _name;
    private Func<TData, RoutingSlipContext<TData>, CancellationToken, ValueTask<Either<EncinaError, TData>>>? _execute;
    private Func<TData, RoutingSlipContext<TData>, CancellationToken, Task>? _compensate;
    private Dictionary<string, object?>? _metadata;

    internal RoutingSlipStepBuilder(RoutingSlipBuilder<TData> parent, string name)
    {
        _parent = parent;
        _name = name;
    }

    /// <summary>
    /// Sets the execution function for this step.
    /// </summary>
    /// <param name="execute">The function to execute.</param>
    /// <returns>This builder for fluent chaining.</returns>
    public RoutingSlipStepBuilder<TData> Execute(
        Func<TData, RoutingSlipContext<TData>, CancellationToken, ValueTask<Either<EncinaError, TData>>> execute)
    {
        ArgumentNullException.ThrowIfNull(execute);
        _execute = execute;
        return this;
    }

    /// <summary>
    /// Sets the execution function for this step (simplified overload without context).
    /// </summary>
    /// <param name="execute">The function to execute.</param>
    /// <returns>This builder for fluent chaining.</returns>
    public RoutingSlipStepBuilder<TData> Execute(
        Func<TData, CancellationToken, ValueTask<Either<EncinaError, TData>>> execute)
    {
        ArgumentNullException.ThrowIfNull(execute);
        _execute = (data, _, ct) => execute(data, ct);
        return this;
    }

    /// <summary>
    /// Sets the execution function for this step (simplified synchronous overload).
    /// </summary>
    /// <param name="execute">The function to execute.</param>
    /// <returns>This builder for fluent chaining.</returns>
    public RoutingSlipStepBuilder<TData> Execute(
        Func<TData, Either<EncinaError, TData>> execute)
    {
        ArgumentNullException.ThrowIfNull(execute);
        _execute = (data, _, _) => ValueTask.FromResult(execute(data));
        return this;
    }

    /// <summary>
    /// Sets the compensation function for this step.
    /// </summary>
    /// <param name="compensate">The compensation function.</param>
    /// <returns>This builder for fluent chaining.</returns>
    public RoutingSlipStepBuilder<TData> Compensate(
        Func<TData, RoutingSlipContext<TData>, CancellationToken, Task> compensate)
    {
        ArgumentNullException.ThrowIfNull(compensate);
        _compensate = compensate;
        return this;
    }

    /// <summary>
    /// Sets the compensation function for this step (simplified overload without context).
    /// </summary>
    /// <param name="compensate">The compensation function.</param>
    /// <returns>This builder for fluent chaining.</returns>
    public RoutingSlipStepBuilder<TData> Compensate(
        Func<TData, CancellationToken, Task> compensate)
    {
        ArgumentNullException.ThrowIfNull(compensate);
        _compensate = (data, _, ct) => compensate(data, ct);
        return this;
    }

    /// <summary>
    /// Sets the compensation function for this step (simplified synchronous overload).
    /// </summary>
    /// <param name="compensate">The compensation action.</param>
    /// <returns>This builder for fluent chaining.</returns>
    public RoutingSlipStepBuilder<TData> Compensate(Action<TData> compensate)
    {
        ArgumentNullException.ThrowIfNull(compensate);
        _compensate = (data, _, _) =>
        {
            compensate(data);
            return Task.CompletedTask;
        };
        return this;
    }

    /// <summary>
    /// Adds metadata to this step.
    /// </summary>
    /// <param name="key">The metadata key.</param>
    /// <param name="value">The metadata value.</param>
    /// <returns>This builder for fluent chaining.</returns>
    public RoutingSlipStepBuilder<TData> WithMetadata(string key, object? value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        _metadata ??= [];
        _metadata[key] = value;
        return this;
    }

    /// <summary>
    /// Adds a new step to the routing slip.
    /// </summary>
    /// <param name="stepName">Optional name for the step.</param>
    /// <returns>A new step builder.</returns>
    /// <exception cref="InvalidOperationException">Thrown when this step has no Execute function.</exception>
    public RoutingSlipStepBuilder<TData> Step(string? stepName = null)
    {
        EnsureHasExecute();
        return _parent.Step(stepName);
    }

    /// <summary>
    /// Configures a completion handler for the routing slip.
    /// </summary>
    /// <param name="onCompletion">The completion handler.</param>
    /// <returns>The parent builder for fluent chaining.</returns>
    /// <exception cref="InvalidOperationException">Thrown when this step has no Execute function.</exception>
    public RoutingSlipBuilder<TData> OnCompletion(
        Func<TData, RoutingSlipContext<TData>, CancellationToken, Task> onCompletion)
    {
        EnsureHasExecute();
        return _parent.OnCompletion(onCompletion);
    }

    /// <summary>
    /// Configures a timeout for the routing slip.
    /// </summary>
    /// <param name="timeout">The timeout duration.</param>
    /// <returns>The parent builder for fluent chaining.</returns>
    /// <remarks>See <see cref="RoutingSlipBuilder{TData}.WithTimeout"/>.</remarks>
    /// <exception cref="InvalidOperationException">Thrown when this step has no Execute function.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="timeout"/> is zero, negative or longer than a timer supports (about 49.7 days).
    /// </exception>
    public RoutingSlipBuilder<TData> WithTimeout(TimeSpan timeout)
    {
        EnsureHasExecute();
        return _parent.WithTimeout(timeout);
    }

    /// <summary>
    /// Builds the routing slip definition.
    /// </summary>
    /// <returns>The built routing slip definition.</returns>
    /// <exception cref="InvalidOperationException">Thrown when a step has no Execute function.</exception>
    /// <exception cref="ArgumentException">Thrown when a step has a blank name.</exception>
    public BuiltRoutingSlipDefinition<TData> Build() => _parent.Build();

    /// <summary>
    /// Creates the step definition from the current configuration; the metadata is copied so that
    /// later configuration does not change a definition already built.
    /// </summary>
    internal RoutingSlipStepDefinition<TData> ToDefinition()
    {
        return new RoutingSlipStepDefinition<TData>(
            _name,
            EnsureHasExecute(),
            _compensate,
            _metadata is null ? null : new Dictionary<string, object?>(_metadata));
    }

    private Func<TData, RoutingSlipContext<TData>, CancellationToken, ValueTask<Either<EncinaError, TData>>> EnsureHasExecute()
        => _execute ?? throw new InvalidOperationException($"Step '{_name}' must have an Execute function defined.");
}
