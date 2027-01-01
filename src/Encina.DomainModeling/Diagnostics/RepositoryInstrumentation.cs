namespace Encina.DomainModeling.Diagnostics;

/// <summary>
/// Wraps repositories and bulk operations with distributed tracing, for the provider packages that build them.
/// </summary>
/// <remarks>
/// <para>
/// A provider applies the wrapper inside the factory that builds the repository, so the spans appear in every
/// registration order without overriding the application's own registration. The spans are emitted by the
/// <c>Encina.Repository</c> and <c>Encina.BulkOperations</c> activity sources; an application opts in by subscribing
/// to them (for example with <c>WithEncina()</c> of <c>Encina.OpenTelemetry</c>).
/// </para>
/// <para>
/// Each span carries the operation name, the entity type name, the provider name and the result count (the rows
/// affected for bulk operations). Entity data is never recorded. Without a listener the wrappers start no activity
/// and add only one delegated call.
/// </para>
/// </remarks>
public static class RepositoryInstrumentation
{
    /// <summary>
    /// Wraps a repository so each operation starts a span on the <c>Encina.Repository</c> activity source.
    /// </summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <typeparam name="TId">The entity identifier type.</typeparam>
    /// <param name="inner">The repository to wrap.</param>
    /// <param name="provider">The data access provider name recorded on each span (for example <c>ado_sqlserver</c>).</param>
    /// <returns>The instrumented repository, which forwards every call to <paramref name="inner"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="inner"/> or <paramref name="provider"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException"><paramref name="provider"/> is empty or whitespace.</exception>
    public static IFunctionalRepository<TEntity, TId> Wrap<TEntity, TId>(
        IFunctionalRepository<TEntity, TId> inner,
        string provider)
        where TEntity : class
        where TId : notnull
    {
        ArgumentNullException.ThrowIfNull(inner);
        ArgumentException.ThrowIfNullOrWhiteSpace(provider);

        return new InstrumentedFunctionalRepository<TEntity, TId>(inner, provider);
    }

    /// <summary>
    /// Wraps bulk operations so each operation starts a span on the <c>Encina.BulkOperations</c> activity source.
    /// </summary>
    /// <typeparam name="TEntity">The entity type.</typeparam>
    /// <param name="inner">The bulk operations to wrap.</param>
    /// <param name="provider">The data access provider name recorded on each span (for example <c>ado_sqlserver</c>).</param>
    /// <returns>The instrumented bulk operations, which forward every call to <paramref name="inner"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="inner"/> or <paramref name="provider"/> is <c>null</c>.</exception>
    /// <exception cref="ArgumentException"><paramref name="provider"/> is empty or whitespace.</exception>
    public static IBulkOperations<TEntity> Wrap<TEntity>(
        IBulkOperations<TEntity> inner,
        string provider)
        where TEntity : class
    {
        ArgumentNullException.ThrowIfNull(inner);
        ArgumentException.ThrowIfNullOrWhiteSpace(provider);

        return new InstrumentedBulkOperations<TEntity>(inner, provider);
    }
}
