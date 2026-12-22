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
/// Properties of the rectification and objection handlers of <see cref="DefaultDSRService"/> (#5258):
/// rectification never succeeds and never notifies, and an objection succeeds exactly when it was
/// persisted.
/// </summary>
public class DSRRectificationObjectionPropertyTests
{
    [Property(MaxTest = 100)]
    public bool HandleRectification_NeverSucceedsAndNeverNotifies(NonEmptyString field, NonEmptyString value)
    {
        var encina = Substitute.For<IEncina>();
        var service = CreateService(Substitute.For<IAggregateRepository<DSRRequestAggregate>>(), encina);

        var result = service.HandleRectificationAsync(
            new RectificationRequest("subject-1", field.Get, value.Get, null, null)).AsTask().Result;

        return result.IsLeft && !encina.ReceivedCalls().Any();
    }

    [Property(MaxTest = 100)]
    public bool HandleObjection_SucceedsExactlyWhenPersisted(
        NonEmptyString purpose, NonEmptyString reason, bool storeFails)
    {
        var repository = Substitute.For<IAggregateRepository<DSRRequestAggregate>>();
        repository.CreateAsync(Arg.Any<DSRRequestAggregate>(), Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromResult(storeFails
                ? Left<EncinaError, Unit>(DSRErrors.StoreError("Create", "failed"))
                : Right<EncinaError, Unit>(unit)));
        var service = CreateService(repository, Substitute.For<IEncina>());

        var result = service.HandleObjectionAsync(
            new ObjectionRequest("subject-1", purpose.Get, reason.Get)).AsTask().Result;

        // A blank purpose is rejected before the store is touched; the reason is free (Article 21(2-3)).
        if (string.IsNullOrWhiteSpace(purpose.Get))
        {
            return result.IsLeft && !repository.ReceivedCalls().Any();
        }

        return result.IsRight == !storeFails
            && repository.ReceivedCalls().Count() == 1;
    }

    private static DefaultDSRService CreateService(
        IAggregateRepository<DSRRequestAggregate> repository, IEncina encina) =>
        new(
            repository,
            Substitute.For<IReadModelRepository<DSRRequestReadModel>>(),
            Substitute.For<IPersonalDataLocator>(),
            Substitute.For<IDataErasureExecutor>(),
            Substitute.For<IDataPortabilityExporter>(),
            Substitute.For<IProcessingActivityRegistry>(),
            Substitute.For<ICacheProvider>(),
            Options.Create(new DataSubjectRightsOptions()),
            TimeProvider.System,
            new RequestContextAccessor(),
            NullLogger<DefaultDSRService>.Instance,
            encina);
}
