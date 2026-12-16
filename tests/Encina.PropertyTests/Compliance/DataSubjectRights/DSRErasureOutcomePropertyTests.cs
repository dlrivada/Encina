using Encina.Caching;
using Encina.Compliance.DataSubjectRights;
using Encina.Compliance.DataSubjectRights.Abstractions;
using Encina.Compliance.DataSubjectRights.Aggregates;
using Encina.Compliance.DataSubjectRights.Projections;
using Encina.Compliance.DataSubjectRights.Services;
using Encina.Compliance.GDPR;
using Encina.Marten;
using Encina.Marten.Projections;

using FsCheck;
using FsCheck.Xunit;

using LanguageExt;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

using static LanguageExt.Prelude;

#pragma warning disable CA2012 // Use ValueTasks correctly (NSubstitute Returns with ValueTask)

namespace Encina.PropertyTests.Compliance.DataSubjectRights;

/// <summary>
/// Property of <see cref="DefaultDSRService.HandleErasureAsync"/> (#5216): for any field counts, the
/// request fails exactly when nothing was erased and something could not be erased, and the
/// Article 19 notification is published exactly when something was erased.
/// </summary>
public class DSRErasureOutcomePropertyTests
{
    [Property(MaxTest = 100)]
    public bool HandleErasure_FailsExactlyWhenNothingWasErasedAndSomethingFailed(
        NonNegativeInt erased, NonNegativeInt retained, NonNegativeInt failed)
    {
        var (erasedCount, failedCount) = (erased.Get % 4, failed.Get % 4);

        var executor = Substitute.For<IDataErasureExecutor>();
        executor.EraseAsync(Arg.Any<string>(), Arg.Any<ErasureScope>(), Arg.Any<CancellationToken>())
            .Returns(_ => ValueTask.FromResult(Right<EncinaError, ErasureResult>(new ErasureResult
            {
                FieldsErased = erasedCount,
                FieldsRetained = retained.Get % 4,
                FieldsFailed = failedCount,
                RetentionReasons = [],
                Exemptions = []
            })));
        var encina = Substitute.For<IEncina>();
        encina.Publish(Arg.Any<INotification>(), Arg.Any<CancellationToken>())
            .Returns(_ => ValueTask.FromResult(Right<EncinaError, Unit>(unit)));
        var service = new DefaultDSRService(
            Substitute.For<IAggregateRepository<DSRRequestAggregate>>(),
            Substitute.For<IReadModelRepository<DSRRequestReadModel>>(),
            Substitute.For<IPersonalDataLocator>(),
            executor,
            Substitute.For<IDataPortabilityExporter>(),
            Substitute.For<IProcessingActivityRegistry>(),
            Substitute.For<ICacheProvider>(),
            Options.Create(new DataSubjectRightsOptions()),
            TimeProvider.System,
            new RequestContextAccessor(),
            NullLogger<DefaultDSRService>.Instance,
            encina);

        var result = service.HandleErasureAsync(
            new ErasureRequest("subject-1", ErasureReason.ConsentWithdrawn, null)).AsTask().Result;

        var published = encina.ReceivedCalls().Any();
        return result.IsLeft == (erasedCount == 0 && failedCount > 0)
            && published == (erasedCount > 0);
    }
}
