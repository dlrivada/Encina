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

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

using static LanguageExt.Prelude;

#pragma warning disable CA2012 // Use ValueTasks correctly (NSubstitute Returns with ValueTask)

namespace Encina.ContractTests.Compliance.DataSubjectRights;

/// <summary>
/// Contract tests verifying that <see cref="IDSRService"/> implementations follow the
/// expected behavioral contract for DSR request lifecycle management via event sourcing.
/// </summary>
/// <remarks>
/// Replaces the old <c>IDSRRequestStoreContractTests</c> and <c>IDSRAuditStoreContractTests</c>
/// which tested the entity-based persistence model. The event-sourced model unifies lifecycle
/// commands, handler operations, and queries in a single service interface.
/// </remarks>
public abstract class DSRServiceContractTestsBase
{
    /// <summary>
    /// Creates a new instance of the service being tested, optionally over a given erasure executor.
    /// </summary>
    protected abstract IDSRService CreateService(IDataErasureExecutor? erasureExecutor = null);

    /// <summary>
    /// Contract: an erasure with a field that failed is an error, whether or not other fields were erased.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public async Task Contract_HandleErasureAsync_AFieldFailed_ShouldReturnError(int fieldsErased)
    {
        var executor = Substitute.For<IDataErasureExecutor>();
        executor.EraseAsync(Arg.Any<string>(), Arg.Any<ErasureScope>(), Arg.Any<CancellationToken>())
            .Returns(_ => ValueTask.FromResult(Right<EncinaError, ErasureResult>(new ErasureResult
            {
                FieldsErased = fieldsErased,
                FieldsRetained = 0,
                FieldsFailed = 1,
                RetentionReasons = [],
                Exemptions = []
            })));
        var service = CreateService(executor);

        var result = await service.HandleErasureAsync(
            new ErasureRequest("subject-1", ErasureReason.ConsentWithdrawn, null));

        result.Match(_ => string.Empty, e => e.GetCode().IfNone(string.Empty))
            .ShouldBe(DSRErrors.ErasureIncompleteCode);
    }

    #region SubmitRequestAsync Contract

    /// <summary>
    /// Contract: SubmitRequestAsync with valid parameters should return a new Guid.
    /// </summary>
    [Fact]
    public async Task Contract_SubmitRequestAsync_ValidRequest_ShouldReturnGuid()
    {
        var service = CreateService();

        var result = await service.SubmitRequestAsync("subject-1", DataSubjectRight.Access);

        result.IsRight.ShouldBeTrue();
        var id = result.RightAsEnumerable().First();
        id.ShouldNotBe(Guid.Empty);
    }

    /// <summary>
    /// Contract: SubmitRequestAsync should support all GDPR right types.
    /// </summary>
    [Theory]
    [InlineData(DataSubjectRight.Access)]
    [InlineData(DataSubjectRight.Rectification)]
    [InlineData(DataSubjectRight.Erasure)]
    [InlineData(DataSubjectRight.Restriction)]
    [InlineData(DataSubjectRight.Portability)]
    [InlineData(DataSubjectRight.Objection)]
    public async Task Contract_SubmitRequestAsync_AllRightTypes_ShouldSucceed(DataSubjectRight rightType)
    {
        var service = CreateService();

        var result = await service.SubmitRequestAsync("subject-1", rightType);

        result.IsRight.ShouldBeTrue();
    }

    #endregion

    #region GetRequestAsync Contract

    /// <summary>
    /// Contract: GetRequestAsync for a non-existing request should return Left (error).
    /// </summary>
    [Fact]
    public async Task Contract_GetRequestAsync_NonExisting_ShouldReturnError()
    {
        var service = CreateService();

        var result = await service.GetRequestAsync(Guid.NewGuid());

        result.IsLeft.ShouldBeTrue();
    }

    #endregion

    #region Lifecycle State Machine Contract

    /// <summary>
    /// Contract: VerifyIdentityAsync on a non-existing request should return error.
    /// </summary>
    [Fact]
    public async Task Contract_VerifyIdentityAsync_NonExisting_ShouldReturnError()
    {
        var service = CreateService();

        var result = await service.VerifyIdentityAsync(Guid.NewGuid(), "admin-1");

        result.IsLeft.ShouldBeTrue();
    }

    /// <summary>
    /// Contract: CompleteRequestAsync on a non-existing request should return error.
    /// </summary>
    [Fact]
    public async Task Contract_CompleteRequestAsync_NonExisting_ShouldReturnError()
    {
        var service = CreateService();

        var result = await service.CompleteRequestAsync(Guid.NewGuid());

        result.IsLeft.ShouldBeTrue();
    }

    /// <summary>
    /// Contract: DenyRequestAsync on a non-existing request should return error.
    /// </summary>
    [Fact]
    public async Task Contract_DenyRequestAsync_NonExisting_ShouldReturnError()
    {
        var service = CreateService();

        var result = await service.DenyRequestAsync(Guid.NewGuid(), DSRRejectionReason.Other, "Reason");

        result.IsLeft.ShouldBeTrue();
    }

    /// <summary>
    /// Contract: DenyRequestAsync requires an explanation next to the reason code (Article 12(4)).
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Contract_DenyRequestAsync_BlankExplanation_ShouldReturnInvalidRequest(string explanation)
    {
        var service = CreateService();

        var result = await service.DenyRequestAsync(Guid.NewGuid(), DSRRejectionReason.Excessive, explanation);

        result.LeftAsEnumerable().Single().GetCode().IfNone(string.Empty).ShouldBe(DSRErrors.InvalidRequestCode);
    }

    /// <summary>
    /// Contract: with default options the draft-law ground is refused (SPEC-002 REQ-024, AC-024).
    /// </summary>
    [Fact]
    public async Task Contract_DenyRequestAsync_DraftLawGroundByDefault_ShouldReturnNotEnabled()
    {
        var service = CreateService();

        var result = await service.DenyRequestAsync(Guid.NewGuid(), DSRRejectionReason.AbusiveIntent, "Reason");

        result.LeftAsEnumerable().Single().GetCode().IfNone(string.Empty).ShouldBe(DSRErrors.RejectionReasonNotEnabledCode);
    }

    #endregion

    #region Handler Operations Contract

    /// <summary>
    /// Contract: HandleObjectionAsync with a valid request should succeed.
    /// </summary>
    [Fact]
    public async Task Contract_HandleObjectionAsync_ValidRequest_ShouldSucceed()
    {
        var service = CreateService();
        var request = new ObjectionRequest("subject-1", "direct-marketing", "I object");

        var result = await service.HandleObjectionAsync(request);

        result.IsRight.ShouldBeTrue();
    }

    /// <summary>
    /// Contract: HandleRectificationAsync never reports success for data it did not rectify (#5258).
    /// </summary>
    [Fact]
    public async Task Contract_HandleRectificationAsync_NothingRectified_ShouldReturnError()
    {
        var service = CreateService();
        var request = new RectificationRequest("subject-1", "Email", "new@example.org", null, null);

        var result = await service.HandleRectificationAsync(request);

        result.IsLeft.ShouldBeTrue();
        result.LeftAsEnumerable().Single().GetCode().IfNone(string.Empty)
            .ShouldBe(DSRErrors.RectificationNotConfiguredCode);
    }

    #endregion
}

/// <summary>
/// Runs the <see cref="IDSRService"/> contract against the real <see cref="DefaultDSRService"/>
/// with default options (current law).
/// </summary>
public sealed class DefaultDSRServiceContractTests : DSRServiceContractTestsBase
{
    protected override IDSRService CreateService(IDataErasureExecutor? erasureExecutor = null)
    {
        var repository = Substitute.For<IAggregateRepository<DSRRequestAggregate>>();
        repository.LoadAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Left<EncinaError, DSRRequestAggregate>(EncinaErrors.Create("test.not_found", "not found"))));
        repository.CreateAsync(Arg.Any<DSRRequestAggregate>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Right<EncinaError, Unit>(unit)));

        var readModels = Substitute.For<IReadModelRepository<DSRRequestReadModel>>();
        readModels.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Left<EncinaError, DSRRequestReadModel>(EncinaErrors.Create("test.not_found", "not found"))));

        return new DefaultDSRService(
            repository,
            readModels,
            Substitute.For<IPersonalDataLocator>(),
            erasureExecutor ?? Substitute.For<IDataErasureExecutor>(),
            Substitute.For<IDataPortabilityExporter>(),
            Substitute.For<IProcessingActivityRegistry>(),
            Substitute.For<ICacheProvider>(),
            Options.Create(new DataSubjectRightsOptions()),
            TimeProvider.System,
            new RequestContextAccessor(),
            NullLogger<DefaultDSRService>.Instance);
    }
}
