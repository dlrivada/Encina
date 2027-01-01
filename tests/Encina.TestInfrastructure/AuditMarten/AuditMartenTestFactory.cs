using Encina.Audit.Marten.Crypto;

using Marten;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Encina.TestInfrastructure.AuditMarten;

/// <summary>
/// Builds the <c>Encina.Audit.Marten</c> types that tests need, so that a change to their constructors
/// touches one place.
/// </summary>
/// <remarks>
/// Tests of a constructor's own argument guards call the constructor directly.
/// </remarks>
public static class AuditMartenTestFactory
{
    /// <summary>
    /// Creates a working <see cref="MartenTemporalKeyProvider"/>.
    /// </summary>
    /// <param name="session">
    /// The Marten session the provider works on. It is not checked here: the constructor checks it.
    /// </param>
    /// <param name="timeProvider">The clock of the provider; <see cref="TimeProvider.System"/> when omitted.</param>
    /// <param name="logger">The logger of the provider; a logger that discards everything when omitted.</param>
    /// <returns>A new provider.</returns>
    /// <example>
    /// <code>
    /// var provider = AuditMartenTestFactory.CreateTemporalKeyProvider(session, new FakeTimeProvider(start));
    /// </code>
    /// </example>
    public static MartenTemporalKeyProvider CreateTemporalKeyProvider(
        IDocumentSession session,
        TimeProvider? timeProvider = null,
        ILogger<MartenTemporalKeyProvider>? logger = null) =>
        new MartenTemporalKeyProvider(
            session,
            timeProvider ?? TimeProvider.System,
            logger ?? NullLogger<MartenTemporalKeyProvider>.Instance);
}
