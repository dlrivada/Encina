namespace Encina.Messaging.RoutingSlip;

/// <summary>
/// Factory for creating routing slip definitions.
/// </summary>
/// <remarks>
/// <para>
/// This is the entry point for the routing slip fluent API.
/// Use <see cref="Create{TData}"/> to start defining a routing slip.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// var routingSlip = RoutingSlipBuilder.Create&lt;OrderData&gt;("ProcessOrder")
///     .Step("Validate Order")
///         .Execute(async (data, ctx, ct) =>
///         {
///             var result = await _validator.ValidateAsync(data, ct);
///             return result.IsValid
///                 ? Right&lt;EncinaError, OrderData&gt;(data)
///                 : Left&lt;EncinaError, OrderData&gt;(new EncinaError(result.Errors));
///         })
///     .Step("Process Payment")
///         .Execute(async (data, ctx, ct) =>
///         {
///             var result = await _paymentService.ProcessAsync(data, ct);
///
///             // Dynamically add a step based on payment result
///             if (result.RequiresVerification)
///             {
///                 ctx.AddStepNext(new RoutingSlipStepDefinition&lt;OrderData&gt;(
///                     "Verify Payment",
///                     async (d, c, t) => await VerifyPaymentAsync(d, t),
///                     async (d, c, t) => await CancelVerificationAsync(d, t)));
///             }
///
///             return Right&lt;EncinaError, OrderData&gt;(data with { PaymentId = result.Id });
///         })
///         .Compensate(async (data, ctx, ct) =>
///         {
///             await _paymentService.RefundAsync(data.PaymentId, ct);
///         })
///     .Step("Ship Order")
///         .Execute(async (data, ctx, ct) =>
///         {
///             var tracking = await _shippingService.ShipAsync(data, ct);
///             return Right&lt;EncinaError, OrderData&gt;(data with { TrackingNumber = tracking });
///         })
///         .Compensate(async (data, ctx, ct) =>
///         {
///             await _shippingService.CancelShipmentAsync(data.TrackingNumber, ct);
///         })
///     .OnCompletion(async (data, ctx, ct) =>
///     {
///         await _notificationService.NotifyOrderCompletedAsync(data, ct);
///     })
///     .WithTimeout(TimeSpan.FromMinutes(5))
///     .Build();
/// </code>
/// </example>
public static class RoutingSlipBuilder
{
    /// <summary>
    /// Creates a new routing slip definition with the specified type name.
    /// </summary>
    /// <typeparam name="TData">The type of data being routed.</typeparam>
    /// <param name="slipType">The routing slip type name (used for persistence and identification).</param>
    /// <returns>A new routing slip builder.</returns>
    public static RoutingSlipBuilder<TData> Create<TData>(string slipType)
        where TData : class, new()
        => new(slipType);
}

/// <summary>
/// Fluent builder for defining routing slips.
/// </summary>
/// <typeparam name="TData">The type of data being routed.</typeparam>
public sealed class RoutingSlipBuilder<TData>
    where TData : class, new()
{
    private readonly string _slipType;
    private readonly List<RoutingSlipStepBuilder<TData>> _stepBuilders = [];
    private Func<TData, RoutingSlipContext<TData>, CancellationToken, Task>? _onCompletion;
    private TimeSpan? _timeout;

    internal RoutingSlipBuilder(string slipType)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(slipType);
        _slipType = slipType;
    }

    /// <summary>
    /// Adds a step to the routing slip.
    /// </summary>
    /// <param name="stepName">Optional name for the step (for logging/debugging).</param>
    /// <returns>A step builder for configuring the step.</returns>
    /// <remarks>
    /// The step is part of the slip from this call on, in the order of the <c>Step</c> calls; it does not
    /// need to be closed. Its definition is read from the step builder by <see cref="Build"/>, so
    /// configuration added later is applied. A step without a name is called <c>Step N</c>, where N is its
    /// position among the steps opened so far. Explicit names are not checked for uniqueness.
    /// </remarks>
    public RoutingSlipStepBuilder<TData> Step(string? stepName = null)
    {
        var stepBuilder = new RoutingSlipStepBuilder<TData>(this, stepName ?? $"Step {_stepBuilders.Count + 1}");
        _stepBuilders.Add(stepBuilder);
        return stepBuilder;
    }

    /// <summary>
    /// Configures a completion handler that runs after all steps complete successfully.
    /// </summary>
    /// <param name="onCompletion">The completion handler.</param>
    /// <returns>This builder for fluent chaining.</returns>
    public RoutingSlipBuilder<TData> OnCompletion(
        Func<TData, RoutingSlipContext<TData>, CancellationToken, Task> onCompletion)
    {
        ArgumentNullException.ThrowIfNull(onCompletion);
        _onCompletion = onCompletion;
        return this;
    }

    /// <summary>
    /// Configures a completion handler that runs after all steps complete successfully.
    /// </summary>
    /// <param name="onCompletion">The completion handler (without context).</param>
    /// <returns>This builder for fluent chaining.</returns>
    public RoutingSlipBuilder<TData> OnCompletion(Func<TData, CancellationToken, Task> onCompletion)
    {
        ArgumentNullException.ThrowIfNull(onCompletion);
        _onCompletion = (data, _, ct) => onCompletion(data, ct);
        return this;
    }

    /// <summary>
    /// Configures a timeout for the entire routing slip. It takes precedence over
    /// <see cref="RoutingSlipOptions.DefaultTimeout"/>.
    /// </summary>
    /// <param name="timeout">The maximum duration before the routing slip times out.</param>
    /// <returns>This builder for fluent chaining.</returns>
    /// <remarks>
    /// The steps and the completion handler must honour the token they receive: the runner cancels
    /// it when the timeout elapses, but cannot abort code that ignores it. A completion handler that
    /// finishes after the timeout in that way keeps its effects, while the steps are compensated.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="timeout"/> is zero, negative or longer than a timer supports (about 49.7 days).
    /// </exception>
    public RoutingSlipBuilder<TData> WithTimeout(TimeSpan timeout)
    {
        _timeout = RoutingSlipOptions.ValidateTimeout(timeout, nameof(timeout));
        return this;
    }

    /// <summary>
    /// Builds the routing slip definition.
    /// </summary>
    /// <returns>An immutable routing slip definition ready for execution.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when no steps have been defined, or when a step has no Execute function.
    /// </exception>
    /// <exception cref="ArgumentException">Thrown when a step has a blank name.</exception>
    public BuiltRoutingSlipDefinition<TData> Build()
    {
        if (_stepBuilders.Count == 0)
        {
            throw new InvalidOperationException("At least one step must be defined in the routing slip.");
        }

        return new BuiltRoutingSlipDefinition<TData>(
            _slipType,
            [.. _stepBuilders.Select(s => s.ToDefinition())],
            _onCompletion,
            _timeout);
    }

    /// <summary>
    /// Gets the routing slip type name.
    /// </summary>
    public string SlipType => _slipType;
}

/// <summary>
/// Represents a built, immutable routing slip definition ready for execution.
/// </summary>
/// <typeparam name="TData">The type of data being routed.</typeparam>
public sealed class BuiltRoutingSlipDefinition<TData>
    where TData : class, new()
{
    /// <summary>
    /// Gets the routing slip type name.
    /// </summary>
    public string SlipType { get; }

    /// <summary>
    /// Gets the initial steps in the routing slip.
    /// </summary>
    /// <remarks>
    /// Note: Additional steps may be added during execution via the context.
    /// </remarks>
    public IReadOnlyList<RoutingSlipStepDefinition<TData>> Steps { get; }

    /// <summary>
    /// Gets the optional completion handler.
    /// </summary>
    public Func<TData, RoutingSlipContext<TData>, CancellationToken, Task>? OnCompletion { get; }

    /// <summary>
    /// Gets the optional timeout for the routing slip; when <see langword="null"/> the runner applies
    /// <see cref="RoutingSlipOptions.DefaultTimeout"/>.
    /// </summary>
    public TimeSpan? Timeout { get; }

    internal BuiltRoutingSlipDefinition(
        string slipType,
        IReadOnlyList<RoutingSlipStepDefinition<TData>> steps,
        Func<TData, RoutingSlipContext<TData>, CancellationToken, Task>? onCompletion,
        TimeSpan? timeout)
    {
        SlipType = slipType;
        Steps = steps;
        OnCompletion = onCompletion;
        Timeout = timeout;
    }

    /// <summary>
    /// Gets the initial number of steps in the routing slip.
    /// </summary>
    public int InitialStepCount => Steps.Count;
}
