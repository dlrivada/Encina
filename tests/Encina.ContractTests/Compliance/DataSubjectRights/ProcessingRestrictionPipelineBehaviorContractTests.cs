#pragma warning disable CA2012

using Encina.Compliance.DataSubjectRights;
using Encina.Compliance.DataSubjectRights.Abstractions;
using Encina.Compliance.GDPR;

using LanguageExt;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

using static LanguageExt.Prelude;

namespace Encina.ContractTests.Compliance.DataSubjectRights;

/// <summary>
/// Behavioral contract tests for <see cref="ProcessingRestrictionPipelineBehavior{TRequest, TResponse}"/>.
/// Validates that the behavior follows its documented contract: disabled mode skips,
/// unrestricted subjects pass through, restricted subjects are blocked.
/// </summary>
public class ProcessingRestrictionPipelineBehaviorContractTests
{
    // Test request types for contract verification
    [RestrictProcessing(SubjectIdProperty = nameof(CustomerId))]
    private sealed record RestrictedCommand(string CustomerId) : IRequest<Unit>;

    private sealed record UnmarkedCommand(string SubjectId) : IRequest<Unit>;

    private static IDSRService CreateDsrServiceWithRestriction(string subjectId, bool isRestricted)
    {
        var dsrService = Substitute.For<IDSRService>();
        dsrService.HasActiveRestrictionAsync(subjectId, Arg.Any<CancellationToken>())
            .Returns(callInfo =>
                new ValueTask<Either<EncinaError, bool>>(Right<EncinaError, bool>(isRestricted)));
        return dsrService;
    }

    #region Contract: Disabled mode skips all checks

    [Fact]
    public async Task Contract_DisabledMode_ShouldSkipRestrictionCheck()
    {
        // Arrange
        var dsrService = Substitute.For<IDSRService>();
        var extractor = Substitute.For<IDataSubjectIdExtractor>();
        var options = Options.Create(new DataSubjectRightsOptions
        {
            RestrictionEnforcementMode = DSREnforcementMode.Disabled
        });
        var logger = NullLoggerFactory.Instance.CreateLogger<ProcessingRestrictionPipelineBehavior<RestrictedCommand, Unit>>();

        var behavior = new ProcessingRestrictionPipelineBehavior<RestrictedCommand, Unit>(
            dsrService, extractor, options, logger);

        var request = new RestrictedCommand("subject-1");
        var context = Substitute.For<IRequestContext>();
        var nextCalled = false;

        // Act
        var result = await behavior.Handle(
            request,
            context,
            () =>
            {
                nextCalled = true;
                return new ValueTask<Either<EncinaError, Unit>>(Right<EncinaError, Unit>(unit));
            },
            CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue("Disabled mode should allow processing");
        nextCalled.ShouldBeTrue("Disabled mode should call next step");
        await dsrService.DidNotReceive().HasActiveRestrictionAsync(
            Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    #endregion

    #region Contract: Unmarked requests pass through without restriction check

    [Fact]
    public async Task Contract_UnmarkedRequest_ShouldPassThrough()
    {
        // Arrange
        var dsrService = Substitute.For<IDSRService>();
        var extractor = Substitute.For<IDataSubjectIdExtractor>();
        var options = Options.Create(new DataSubjectRightsOptions
        {
            RestrictionEnforcementMode = DSREnforcementMode.Block
        });
        var logger = NullLoggerFactory.Instance.CreateLogger<ProcessingRestrictionPipelineBehavior<UnmarkedCommand, Unit>>();

        var behavior = new ProcessingRestrictionPipelineBehavior<UnmarkedCommand, Unit>(
            dsrService, extractor, options, logger);

        var request = new UnmarkedCommand("subject-1");
        var context = Substitute.For<IRequestContext>();
        var nextCalled = false;

        // Act
        var result = await behavior.Handle(
            request,
            context,
            () =>
            {
                nextCalled = true;
                return new ValueTask<Either<EncinaError, Unit>>(Right<EncinaError, Unit>(unit));
            },
            CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue("Unmarked request should pass through");
        nextCalled.ShouldBeTrue("Unmarked request should call next step");
    }

    #endregion

    #region Contract: Restricted subject in Block mode returns error

    [Fact]
    public async Task Contract_RestrictedSubject_BlockMode_ShouldReturnError()
    {
        // Arrange
        var dsrService = CreateDsrServiceWithRestriction("subject-1", true);
        var extractor = Substitute.For<IDataSubjectIdExtractor>();
        var options = Options.Create(new DataSubjectRightsOptions
        {
            RestrictionEnforcementMode = DSREnforcementMode.Block
        });
        var logger = NullLoggerFactory.Instance.CreateLogger<ProcessingRestrictionPipelineBehavior<RestrictedCommand, Unit>>();

        var behavior = new ProcessingRestrictionPipelineBehavior<RestrictedCommand, Unit>(
            dsrService, extractor, options, logger);

        var request = new RestrictedCommand("subject-1");
        var context = Substitute.For<IRequestContext>();
        var nextCalled = false;

        // Act
        var result = await behavior.Handle(
            request,
            context,
            () =>
            {
                nextCalled = true;
                return new ValueTask<Either<EncinaError, Unit>>(Right<EncinaError, Unit>(unit));
            },
            CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue("Block mode should return error for restricted subject");
        nextCalled.ShouldBeFalse("Block mode should NOT call next step for restricted subject");
    }

    [Fact]
    public async Task Contract_TenantRequiredLookup_BlockMode_ShouldFailClosed()
    {
        // Arrange — the restriction lookup is refused because no tenant is present (#1963).
        var dsrService = Substitute.For<IDSRService>();
        dsrService.HasActiveRestrictionAsync("subject-1", Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, bool>>(
                Left<EncinaError, bool>(DSRErrors.TenantRequired("HasActiveRestriction"))));
        var options = Options.Create(new DataSubjectRightsOptions
        {
            RestrictionEnforcementMode = DSREnforcementMode.Block
        });
        var behavior = new ProcessingRestrictionPipelineBehavior<RestrictedCommand, Unit>(
            dsrService,
            Substitute.For<IDataSubjectIdExtractor>(),
            options,
            NullLoggerFactory.Instance.CreateLogger<ProcessingRestrictionPipelineBehavior<RestrictedCommand, Unit>>());
        var nextCalled = false;

        // Act
        var result = await behavior.Handle(
            new RestrictedCommand("subject-1"),
            Substitute.For<IRequestContext>(),
            () =>
            {
                nextCalled = true;
                return new ValueTask<Either<EncinaError, Unit>>(Right<EncinaError, Unit>(unit));
            },
            CancellationToken.None);

        // Assert — unknown restriction status is never read as "no restriction".
        result.IsLeft.ShouldBeTrue("a missing tenant must block, not allow, in Block mode");
        result.LeftAsEnumerable().Single().GetCode().IfNone(string.Empty).ShouldBe(DSRErrors.TenantRequiredCode);
        nextCalled.ShouldBeFalse();
    }

    [Fact]
    public async Task Contract_StoreFailureLookup_BlockMode_ShouldFailClosedWithStoreErrorCode()
    {
        // Arrange — the restriction store fails for a reason other than the tenant (#2387).
        var dsrService = Substitute.For<IDSRService>();
        dsrService.HasActiveRestrictionAsync("subject-1", Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, bool>>(
                Left<EncinaError, bool>(DSRErrors.ServiceError("HasActiveRestriction", new InvalidOperationException("db down")))));
        var options = Options.Create(new DataSubjectRightsOptions
        {
            RestrictionEnforcementMode = DSREnforcementMode.Block
        });
        var behavior = new ProcessingRestrictionPipelineBehavior<RestrictedCommand, Unit>(
            dsrService,
            Substitute.For<IDataSubjectIdExtractor>(),
            options,
            NullLoggerFactory.Instance.CreateLogger<ProcessingRestrictionPipelineBehavior<RestrictedCommand, Unit>>());
        var nextCalled = false;

        // Act
        var result = await behavior.Handle(
            new RestrictedCommand("subject-1"),
            Substitute.For<IRequestContext>(),
            () =>
            {
                nextCalled = true;
                return new ValueTask<Either<EncinaError, Unit>>(Right<EncinaError, Unit>(unit));
            },
            CancellationToken.None);

        // Assert — an unknown restriction status denies the request with a stable code.
        result.IsLeft.ShouldBeTrue("a failed restriction lookup must block, not allow, in Block mode");
        result.LeftAsEnumerable().Single().GetCode().IfNone(string.Empty).ShouldBe(DSRErrors.StoreErrorCode);
        nextCalled.ShouldBeFalse();
    }

    [Fact]
    public async Task Contract_StoreFailureLookup_WarnMode_ShouldProceed()
    {
        // Arrange — Warn mode keeps the documented behavior: the failure is logged, the request proceeds.
        var dsrService = Substitute.For<IDSRService>();
        dsrService.HasActiveRestrictionAsync("subject-1", Arg.Any<CancellationToken>())
            .Returns(new ValueTask<Either<EncinaError, bool>>(
                Left<EncinaError, bool>(DSRErrors.ServiceError("HasActiveRestriction", new InvalidOperationException("db down")))));
        var options = Options.Create(new DataSubjectRightsOptions
        {
            RestrictionEnforcementMode = DSREnforcementMode.Warn
        });
        var behavior = new ProcessingRestrictionPipelineBehavior<RestrictedCommand, Unit>(
            dsrService,
            Substitute.For<IDataSubjectIdExtractor>(),
            options,
            NullLoggerFactory.Instance.CreateLogger<ProcessingRestrictionPipelineBehavior<RestrictedCommand, Unit>>());
        var nextCalled = false;

        // Act
        var result = await behavior.Handle(
            new RestrictedCommand("subject-1"),
            Substitute.For<IRequestContext>(),
            () =>
            {
                nextCalled = true;
                return new ValueTask<Either<EncinaError, Unit>>(Right<EncinaError, Unit>(unit));
            },
            CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue();
        nextCalled.ShouldBeTrue();
    }

    [Fact]
    public async Task Contract_StoreExceptionLookup_BlockMode_ShouldFailClosedWithStoreErrorCode()
    {
        // Arrange — the restriction store throws instead of returning a Left.
        var dsrService = Substitute.For<IDSRService>();
        dsrService.HasActiveRestrictionAsync("subject-1", Arg.Any<CancellationToken>())
            .Returns<ValueTask<Either<EncinaError, bool>>>(_ => throw new InvalidOperationException("db down"));
        var options = Options.Create(new DataSubjectRightsOptions
        {
            RestrictionEnforcementMode = DSREnforcementMode.Block
        });
        var behavior = new ProcessingRestrictionPipelineBehavior<RestrictedCommand, Unit>(
            dsrService,
            Substitute.For<IDataSubjectIdExtractor>(),
            options,
            NullLoggerFactory.Instance.CreateLogger<ProcessingRestrictionPipelineBehavior<RestrictedCommand, Unit>>());

        // Act
        var result = await behavior.Handle(
            new RestrictedCommand("subject-1"),
            Substitute.For<IRequestContext>(),
            () => new ValueTask<Either<EncinaError, Unit>>(Right<EncinaError, Unit>(unit)),
            CancellationToken.None);

        // Assert
        result.IsLeft.ShouldBeTrue();
        result.LeftAsEnumerable().Single().GetCode().IfNone(string.Empty).ShouldBe(DSRErrors.StoreErrorCode);
    }

    #endregion

    #region Contract: Unrestricted subject passes through

    [Fact]
    public async Task Contract_UnrestrictedSubject_ShouldPassThrough()
    {
        // Arrange
        var dsrService = CreateDsrServiceWithRestriction("subject-1", false);
        var extractor = Substitute.For<IDataSubjectIdExtractor>();
        var options = Options.Create(new DataSubjectRightsOptions
        {
            RestrictionEnforcementMode = DSREnforcementMode.Block
        });
        var logger = NullLoggerFactory.Instance.CreateLogger<ProcessingRestrictionPipelineBehavior<RestrictedCommand, Unit>>();

        var behavior = new ProcessingRestrictionPipelineBehavior<RestrictedCommand, Unit>(
            dsrService, extractor, options, logger);

        var request = new RestrictedCommand("subject-1");
        var context = Substitute.For<IRequestContext>();
        var nextCalled = false;

        // Act
        var result = await behavior.Handle(
            request,
            context,
            () =>
            {
                nextCalled = true;
                return new ValueTask<Either<EncinaError, Unit>>(Right<EncinaError, Unit>(unit));
            },
            CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue("Unrestricted subject should pass through");
        nextCalled.ShouldBeTrue("Unrestricted subject should call next step");
    }

    #endregion

    #region Contract: Warn mode logs but allows processing

    [Fact]
    public async Task Contract_RestrictedSubject_WarnMode_ShouldAllowProcessing()
    {
        // Arrange
        var dsrService = CreateDsrServiceWithRestriction("subject-1", true);
        var extractor = Substitute.For<IDataSubjectIdExtractor>();
        var options = Options.Create(new DataSubjectRightsOptions
        {
            RestrictionEnforcementMode = DSREnforcementMode.Warn
        });
        var logger = NullLoggerFactory.Instance.CreateLogger<ProcessingRestrictionPipelineBehavior<RestrictedCommand, Unit>>();

        var behavior = new ProcessingRestrictionPipelineBehavior<RestrictedCommand, Unit>(
            dsrService, extractor, options, logger);

        var request = new RestrictedCommand("subject-1");
        var context = Substitute.For<IRequestContext>();
        var nextCalled = false;

        // Act
        var result = await behavior.Handle(
            request,
            context,
            () =>
            {
                nextCalled = true;
                return new ValueTask<Either<EncinaError, Unit>>(Right<EncinaError, Unit>(unit));
            },
            CancellationToken.None);

        // Assert
        result.IsRight.ShouldBeTrue("Warn mode should allow processing despite restriction");
        nextCalled.ShouldBeTrue("Warn mode should call next step");
    }

    #endregion
}
