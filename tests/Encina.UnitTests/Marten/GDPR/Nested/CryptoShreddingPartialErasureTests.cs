#pragma warning disable CA2012 // NSubstitute ValueTask stubbing pattern
using Encina.Caching;
using Encina.Compliance.DataSubjectRights;
using Encina.Compliance.DataSubjectRights.Abstractions;
using Encina.Compliance.DataSubjectRights.Aggregates;
using Encina.Compliance.DataSubjectRights.Projections;
using Encina.Compliance.DataSubjectRights.Services;
using Encina.Compliance.GDPR;
using Encina.Marten;
using Encina.Marten.GDPR;
using Encina.Marten.GDPR.Abstractions;
using Encina.Marten.Projections;

using LanguageExt;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

using static LanguageExt.Prelude;

namespace Encina.UnitTests.Marten.GDPR.Nested;

/// <summary>
/// The topology of <c>AddEncinaDataSubjectRights</c> plus <c>AddEncinaMartenGdpr</c> with no application
/// strategy (#5216): the router with the default strategy as its inner one.
/// </summary>
[Trait("Category", "Unit")]
public sealed class CryptoShreddingPartialErasureTests
{
    private const string Subject = "subject-partial";

    [Fact]
    public async Task HandleErasure_MartenFieldErasedAndRelationalFieldNot_ReturnsLeftAndNotifies()
    {
        var keys = Substitute.For<ISubjectKeyProvider>();
        keys.DeleteSubjectKeysAsync(Subject, Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, CryptoShreddingResult>(new CryptoShreddingResult { SubjectId = Subject, KeysDeleted = 1, FieldsAffected = 0, ShreddedAtUtc = DateTimeOffset.UnixEpoch }));
        var router = new CryptoShredRoutingErasureStrategy(
            new CryptoShredErasureStrategy(keys, NullLogger<CryptoShredErasureStrategy>.Instance),
            [new HardDeleteErasureStrategy(NullLogger<HardDeleteErasureStrategy>.Instance)]);
        var marten = Location("Email");
        CryptoShredRoutingErasureStrategy.MarkMartenLocation(marten);
        var relational = Location("Phone");
        var locator = Substitute.For<IPersonalDataLocator>();
        locator.LocateAllDataAsync(Subject, Arg.Any<CancellationToken>())
            .Returns(_ => ValueTask.FromResult(Right<EncinaError, IReadOnlyList<PersonalDataLocation>>([marten, relational])));
        var encina = Substitute.For<IEncina>();
        encina.Publish(Arg.Any<INotification>(), Arg.Any<CancellationToken>())
            .Returns(_ => ValueTask.FromResult(Right<EncinaError, Unit>(unit)));
        var service = new DefaultDSRService(
            Substitute.For<IAggregateRepository<DSRRequestAggregate>>(),
            Substitute.For<IReadModelRepository<DSRRequestReadModel>>(),
            locator,
            new DefaultDataErasureExecutor(locator, router, NullLogger<DefaultDataErasureExecutor>.Instance),
            Substitute.For<IDataPortabilityExporter>(),
            Substitute.For<IProcessingActivityRegistry>(),
            Substitute.For<ICacheProvider>(),
            Options.Create(new DataSubjectRightsOptions()),
            TimeProvider.System,
            new RequestContextAccessor(),
            NullLogger<DefaultDSRService>.Instance,
            encina);

        var result = await service.HandleErasureAsync(new ErasureRequest(Subject, ErasureReason.ConsentWithdrawn, null));

        result.IsLeft.ShouldBeTrue("a relational field is still in the store");
        result.IfLeft(error =>
        {
            error.GetCode().IfNone(string.Empty).ShouldBe("dsr.erasure_incomplete");
            var details = error.GetDetails();
            details["fieldsErased"].ShouldBe(1);
            details["fieldsFailed"].ShouldBe(1);
            details["fieldsRetained"].ShouldBe(0);
        });
        await keys.Received(1).DeleteSubjectKeysAsync(Subject, Arg.Any<CancellationToken>());
        await encina.Received(1).Publish(
            Arg.Is<DataErasedNotification>(n => n.AffectedFields.Count == 1), Arg.Any<CancellationToken>());
    }

    private static PersonalDataLocation Location(string fieldName) => new()
    {
        EntityType = typeof(NoPiiEvent),
        EntityId = Subject,
        FieldName = fieldName,
        Category = PersonalDataCategory.Contact,
        IsErasable = true,
        IsPortable = true,
        HasLegalRetention = false,
    };
}
