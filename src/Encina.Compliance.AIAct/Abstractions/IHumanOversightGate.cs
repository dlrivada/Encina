using LanguageExt;

namespace Encina.Compliance.AIAct.Abstractions;

/// <summary>
/// The application's human oversight mechanism (EU AI Act Art. 14) that the AI Act pipeline behavior
/// asks before it runs a request that requires human oversight.
/// </summary>
/// <remarks>
/// <para>
/// No implementation is registered by default. In <see cref="Model.AIActEnforcementMode.Block"/> a request
/// that requires oversight is refused with <see cref="AIActErrors.HumanOversightNotConfiguredCode"/> while no
/// gate is registered.
/// </para>
/// <para>
/// The implementation decides how a human decision is bound to the request (for example to a business key
/// of the request, carried by <see cref="HumanOversightGateContext.Request"/>) and whether an approval can be
/// spent only once. Return <c>Right</c> only when a human has approved this request; any <c>Left</c> refuses
/// it and is returned to the caller unchanged. An exception is not caught by the behavior, so the handler
/// does not run.
/// </para>
/// <para>
/// <see cref="HumanOversightGateContext"/> carries no tenant or user: a gate that binds an approval to them
/// takes them from <see cref="IRequestContextAccessor"/>. A later pipeline behavior or the handler can still
/// fail after a single-use approval has been spent.
/// </para>
/// <para>
/// <b>Warning:</b> do not base the decision on <see cref="IHumanOversightEnforcer.HasHumanApprovalAsync"/>. The
/// default enforcer returns <c>true</c> when a decision with that ID exists, without reading its outcome (a
/// rejection counts too), and the method takes only the decision ID, so it does not bind the decision to the
/// system or to the request.
/// </para>
/// <para>
/// Register it with the lifetime it needs, for example
/// <c>services.AddScoped&lt;IHumanOversightGate, MyOversightGate&gt;()</c>.
/// </para>
/// </remarks>
public interface IHumanOversightGate
{
    /// <summary>
    /// Checks that a human has approved the request described by <paramref name="context"/>.
    /// </summary>
    /// <param name="context">The request that requires oversight and what is known about it.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns><c>Right</c> when the request is approved; otherwise a coded error that refuses it.</returns>
    ValueTask<Either<EncinaError, Unit>> EnsureApprovedAsync(
        HumanOversightGateContext context,
        CancellationToken cancellationToken);
}
