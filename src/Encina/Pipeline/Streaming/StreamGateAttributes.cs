namespace Encina;

/// <summary>
/// Exempts one stream request type from the ungated-stream refusal: <see cref="IEncina.Stream{TItem}(IStreamRequest{TItem}, System.Threading.CancellationToken)"/>
/// runs it although request pipeline steps registered for it have no stream counterpart and are not declared neutral.
/// </summary>
/// <remarks>
/// <para>
/// <c>IEncina.Stream</c> runs only <see cref="IStreamPipelineBehavior{TRequest, TItem}"/> steps. A request pipeline step
/// (an <see cref="IPipelineBehavior{TRequest, TResponse}"/> or a pre-, post-, error- or post-commit processor) that
/// would apply to the stream request type, has no stream behavior marked <see cref="StreamCounterpartAttribute"/>
/// for it and is not marked <see cref="StreamNeutralAttribute"/> makes the dispatch return exactly one
/// <see cref="EncinaErrorCodes.StreamUngatedStep"/> error and no item, because that step may be a gate
/// (authorization, validation, audit) that would otherwise be skipped silently.
/// </para>
/// <para>
/// This attribute is the per type opt-out: the stream runs without those steps. The exemption is logged as a
/// warning, with the reason and the skipped steps, the first time the closed request type is dispatched. The attribute
/// is not inherited. <see cref="EncinaConfiguration.AllowUngatedStreams"/> is the global opt-out and takes precedence.
/// </para>
/// <para>
/// The check reads the <c>IServiceCollection</c> that <c>AddEncina</c> was called on, at the first dispatch of each
/// stream request type in each container. A step registered only in a copy of that collection, or natively in a
/// third-party container, is not seen and does not refuse the stream; register request steps in the same collection.
/// </para>
/// <para>
/// A host also runs the check when it starts and fails to start when a registered stream request handler would be
/// refused. An open generic stream handler has no request type to read this attribute from, so only
/// <see cref="EncinaConfiguration.AllowUngatedStreams"/> exempts it at startup.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// [AllowUngatedStream("Public price list; the endpoint authorizes the caller before streaming.")]
/// public sealed record StreamPriceList : IStreamRequest&lt;PriceRow&gt;;
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false, AllowMultiple = false)]
public sealed class AllowUngatedStreamAttribute : Attribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AllowUngatedStreamAttribute"/> class.
    /// </summary>
    /// <param name="reason">Why the stream may run without its request pipeline steps; logged with the exemption.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="reason"/> is null, empty or whitespace.</exception>
    public AllowUngatedStreamAttribute(string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        Reason = reason;
    }

    /// <summary>
    /// Gets why the stream may run without its request pipeline steps.
    /// </summary>
    public string Reason { get; }
}

/// <summary>
/// Declares that a request pipeline step (an <see cref="IPipelineBehavior{TRequest, TResponse}"/> or a pre-, post-,
/// error- or post-commit processor) enforces nothing a stream request would miss, so its registration does not make
/// <c>IEncina.Stream</c> refuse a stream request.
/// </summary>
/// <remarks>
/// <para>
/// Only a step that observes (logging, tracing, metrics) and never authorizes, validates, audits, transforms,
/// rejects or commits may be declared neutral. A gate is never neutral: give it a stream counterpart
/// (<see cref="StreamCounterpartAttribute"/>) instead. The declaration is read from the step's implementation type
/// (the generic type definition for an open generic step) and is not inherited; a step registered through a factory
/// delegate has no readable type and is never neutral.
/// </para>
/// <para>
/// Every neutral step is logged at information level, with its reason, the first time a stream dispatch meets it, so a
/// gate cannot pass as neutral unnoticed.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// [StreamNeutral("Writes a timing log line; it never rejects or changes the request.")]
/// public sealed class TimingBehavior&lt;TRequest, TResponse&gt; : IPipelineBehavior&lt;TRequest, TResponse&gt;
///     where TRequest : IRequest&lt;TResponse&gt;
/// {
///     // ...
/// }
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public sealed class StreamNeutralAttribute : Attribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="StreamNeutralAttribute"/> class.
    /// </summary>
    /// <param name="reason">Why a stream request misses nothing when this step does not run; logged with the declaration.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="reason"/> is null, empty or whitespace.</exception>
    public StreamNeutralAttribute(string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        Reason = reason;
    }

    /// <summary>
    /// Gets why a stream request misses nothing when this step does not run.
    /// </summary>
    public string Reason { get; }
}

/// <summary>
/// Declares that the annotated <see cref="IStreamPipelineBehavior{TRequest, TItem}"/> evaluates, on stream requests,
/// what a request pipeline step evaluates on requests, so that step does not make <c>IEncina.Stream</c> refuse a stream
/// request the stream behavior runs for.
/// </summary>
/// <remarks>
/// <para>
/// The request step is named by its implementation type; for an open generic step, pass the generic type definition
/// (<c>typeof(AuthorizationPipelineBehavior&lt;,&gt;)</c>), which covers every closing of it; a closed type covers only
/// a step registered with exactly that closed type, never another closing or the open registration. A step counts as covered for a stream request only when the
/// annotated stream behavior is registered and closes over that stream request and item type; a stream behavior
/// registered through a factory delegate has no readable type and covers nothing. The attribute may be repeated when
/// one stream behavior covers several request steps, and is not inherited.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// [StreamCounterpart(typeof(TenantGateBehavior&lt;,&gt;))]
/// public sealed class TenantGateStreamBehavior&lt;TRequest, TItem&gt; : IStreamPipelineBehavior&lt;TRequest, TItem&gt;
///     where TRequest : IStreamRequest&lt;TItem&gt;
/// {
///     // ...
/// }
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = true)]
public sealed class StreamCounterpartAttribute : Attribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="StreamCounterpartAttribute"/> class.
    /// </summary>
    /// <param name="requestStepType">
    /// Implementation type of the request pipeline step this stream behavior covers; the generic type definition for an
    /// open generic step.
    /// </param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="requestStepType"/> is null.</exception>
    public StreamCounterpartAttribute(Type requestStepType)
    {
        ArgumentNullException.ThrowIfNull(requestStepType);
        RequestStepType = requestStepType;
    }

    /// <summary>
    /// Gets the implementation type of the request pipeline step this stream behavior covers.
    /// </summary>
    public Type RequestStepType { get; }
}
