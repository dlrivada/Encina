#pragma warning disable CA2012 // Use ValueTasks correctly

using Encina.Caching;
using Encina.Compliance.DataSubjectRights;
using Encina.Compliance.DataSubjectRights.Abstractions;
using Encina.Compliance.DataSubjectRights.Aggregates;
using Encina.Compliance.DataSubjectRights.Projections;
using Encina.Compliance.DataSubjectRights.Services;
using Encina.Compliance.GDPR;
using Encina.Marten;
using Encina.Marten.Projections;

using LanguageExt;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using Shouldly;

using static LanguageExt.Prelude;

namespace Encina.UnitTests.Compliance.DataSubjectRights;

/// <summary>
/// Free text supplied by the data subject (the restriction reason, the objection purpose and
/// reason) must never reach a log record of <see cref="DefaultDSRService"/>: not the formatted
/// message, not the structured state values and not the scopes (#5393).
/// </summary>
public sealed class DSRFreeTextLogLeakTests
{
    // Distinctive personal-data text that must never appear in any log record.
    private const string PersonalText = "SENTINEL-PERSONAL-FREE-TEXT-I-have-a-rare-illness-4d7e1b";

    [Fact]
    public async Task HandleRestrictionAsync_FreeTextReason_IsNotLogged()
    {
        var logger = new FakeLogger<DefaultDSRService>();
        var sut = CreateService(logger);

        var result = await sut.HandleRestrictionAsync(new RestrictionRequest("subject-1", PersonalText, Scope: null));

        result.IsRight.ShouldBeTrue();
        var logs = logger.Collector.GetSnapshot();
        logs.ShouldContain(r => r.Id.Id == 8335);
        AssertNoLeak(logs);
    }

    [Fact]
    public async Task HandleObjectionAsync_FreeTextPurposeAndReason_AreNotLogged()
    {
        var logger = new FakeLogger<DefaultDSRService>();
        var sut = CreateService(logger);

        var result = await sut.HandleObjectionAsync(
            new ObjectionRequest("subject-1", PersonalText + "-purpose", PersonalText + "-reason"));

        result.IsRight.ShouldBeTrue();
        var logs = logger.Collector.GetSnapshot();
        logs.ShouldContain(r => r.Id.Id == 8338);
        AssertNoLeak(logs);
    }

    private static void AssertNoLeak(IReadOnlyList<FakeLogRecord> logs)
    {
        foreach (var record in logs)
        {
            record.Message.ShouldNotContain(PersonalText);

            if (record.StructuredState is not null)
            {
                foreach (var pair in record.StructuredState)
                {
                    (pair.Key ?? string.Empty).ShouldNotContain(PersonalText);
                    (pair.Value ?? string.Empty).ShouldNotContain(PersonalText);
                }
            }

            foreach (var scope in record.Scopes)
            {
                (scope?.ToString() ?? string.Empty).ShouldNotContain(PersonalText);
            }
        }
    }

    private static DefaultDSRService CreateService(ILogger<DefaultDSRService> logger)
    {
        var repository = Substitute.For<IAggregateRepository<DSRRequestAggregate>>();
        repository.CreateAsync(Arg.Any<DSRRequestAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Right<EncinaError, Unit>(unit));

        return new DefaultDSRService(
            repository,
            Substitute.For<IReadModelRepository<DSRRequestReadModel>>(),
            Substitute.For<IPersonalDataLocator>(),
            Substitute.For<IDataErasureExecutor>(),
            Substitute.For<IDataPortabilityExporter>(),
            Substitute.For<IProcessingActivityRegistry>(),
            Substitute.For<ICacheProvider>(),
            Microsoft.Extensions.Options.Options.Create(new DataSubjectRightsOptions()),
            new FakeTimeProvider(),
            new RequestContextAccessor(),
            logger,
            encina: null);
    }
}
