using Encina.Compliance.DataSubjectRights;

using LanguageExt;

using Microsoft.Extensions.DependencyInjection;

namespace Encina.Marten.GDPR;

/// <summary>
/// The <see cref="IDataErasureStrategy"/> that <c>AddEncinaMartenGdpr</c> registers: locations of the event store
/// go to <see cref="CryptoShredErasureStrategy"/>; locations of an application store go to the strategy that was
/// registered before (its inner strategy), or fail with <c>crypto.erasure_strategy_missing</c> when there is none.
/// </summary>
/// <remarks>
/// <para>
/// The data subject rights executor resolves one strategy and applies it to every location. Without this router a
/// custom strategy would receive Marten crypto-shredded locations and report success while the data stays
/// readable, and crypto-shredding would report success for locations of other locators.
/// </para>
/// <para>
/// The only input of the decision is <see cref="PersonalDataLocation.Origin"/>, which travels with the location
/// through copies and rehydration. The entity type plays no part in the routing: a row of an application table that
/// stores a crypto-shredded type is the application's to erase. A location whose origin is not a defined value is
/// not erased at all. An event-store location whose type has no <c>[CryptoShredded]</c> field is refused by
/// <see cref="CryptoShredErasureStrategy"/> and is never passed to the inner strategy.
/// </para>
/// </remarks>
internal sealed class CryptoShredRoutingErasureStrategy : IDataErasureStrategy
{
    /// <summary>The service key of the strategy registered before <c>AddEncinaMartenGdpr</c>.</summary>
    internal const string InnerStrategyKey = "Encina.Marten.GDPR.InnerErasureStrategy";

    private readonly CryptoShredErasureStrategy _cryptoShredding;
    private readonly IDataErasureStrategy? _inner;

    public CryptoShredRoutingErasureStrategy(
        CryptoShredErasureStrategy cryptoShredding,
        [FromKeyedServices(InnerStrategyKey)] IEnumerable<IDataErasureStrategy> inner)
    {
        _cryptoShredding = cryptoShredding;
        _inner = inner.LastOrDefault();
    }

    /// <summary>Gets the strategy registered before <c>AddEncinaMartenGdpr</c>, or <c>null</c>.</summary>
    internal IDataErasureStrategy? Inner => _inner;

    /// <inheritdoc />
    public ValueTask<Either<EncinaError, Unit>> EraseFieldAsync(
        PersonalDataLocation location,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(location);

        return location.Origin switch
        {
            PersonalDataOrigin.EventStore => _cryptoShredding.EraseFieldAsync(location, cancellationToken),
            PersonalDataOrigin.ApplicationStore when _inner is not null => _inner.EraseFieldAsync(location, cancellationToken),
            PersonalDataOrigin.ApplicationStore => Fail(CryptoShreddingErrors.ErasureStrategyMissing(location.EntityType)),
            _ => Fail(DSRErrors.LocationOriginUnknown()),
        };
    }

    private static ValueTask<Either<EncinaError, Unit>> Fail(EncinaError error) =>
        ValueTask.FromResult<Either<EncinaError, Unit>>(error);
}
