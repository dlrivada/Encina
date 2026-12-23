using LanguageExt;

using Microsoft.Extensions.Logging;

namespace Encina.Compliance.DataSubjectRights;

/// <summary>
/// The default <see cref="IDataErasureStrategy"/>: it fails closed, because the library cannot
/// erase an application's data by itself.
/// </summary>
/// <remarks>
/// <para>
/// Despite its name, this strategy erases, nullifies and deletes nothing. A
/// <see cref="PersonalDataLocation"/> carries no way to write to the store that holds the value,
/// so <see cref="EraseFieldAsync"/> returns
/// <see cref="DSRErrors.ErasureStrategyNotConfiguredCode"/> and the executor counts the field as
/// failed, never as erased.
/// </para>
/// <para>
/// Register your own <see cref="IDataErasureStrategy"/> that persists the erasure (nullification,
/// anonymization, record deletion or crypto-shredding). With <c>Encina.Marten.GDPR</c>, register it
/// before <c>AddEncinaMartenGdpr</c>.
/// </para>
/// </remarks>
public sealed class HardDeleteErasureStrategy : IDataErasureStrategy
{
    private readonly ILogger<HardDeleteErasureStrategy> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="HardDeleteErasureStrategy"/> class.
    /// </summary>
    /// <param name="logger">Logger for structured erasure logging.</param>
    public HardDeleteErasureStrategy(ILogger<HardDeleteErasureStrategy> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    /// <inheritdoc />
    public ValueTask<Either<EncinaError, Unit>> EraseFieldAsync(
        PersonalDataLocation location,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(location);

        // No EntityId here: for some locators it is the data subject's own identifier (#1429).
        _logger.LogDebug(
            "No erasure strategy is configured: field '{FieldName}' on entity {EntityType} was not erased",
            location.FieldName,
            location.EntityType.Name);

        return ValueTask.FromResult<Either<EncinaError, Unit>>(DSRErrors.ErasureStrategyNotConfigured());
    }
}
