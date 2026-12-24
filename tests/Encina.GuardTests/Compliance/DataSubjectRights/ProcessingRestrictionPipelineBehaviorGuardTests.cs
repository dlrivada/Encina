using Encina.Compliance.DataSubjectRights;
using Encina.Compliance.DataSubjectRights.Abstractions;
using Encina.Compliance.GDPR;

using LanguageExt;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

#pragma warning disable CA2012 // Use ValueTasks correctly (NSubstitute Returns with ValueTask)

namespace Encina.GuardTests.Compliance.DataSubjectRights;

/// <summary>
/// Guard tests for <see cref="ProcessingRestrictionPipelineBehavior{TRequest, TResponse}"/>
/// verifying null parameter handling in constructor and Handle method.
/// </summary>
public class ProcessingRestrictionPipelineBehaviorGuardTests
{
    private sealed record TestCommand(string SubjectId) : IRequest<Unit>;

    [ProcessesPersonalData]
    private sealed record PersonalDataCommand(string SubjectId) : IRequest<Unit>;

    private readonly IDSRService _dsrService = Substitute.For<IDSRService>();
    private readonly IDataSubjectIdExtractor _extractor = Substitute.For<IDataSubjectIdExtractor>();
    private readonly IOptions<DataSubjectRightsOptions> _options = Options.Create(new DataSubjectRightsOptions());

    #region Constructor Guards

    [Fact]
    public void Constructor_NullDsrService_ThrowsArgumentNullException()
    {
        var act = () => new ProcessingRestrictionPipelineBehavior<TestCommand, Unit>(
            null!,
            _extractor,
            _options,
            NullLoggerFactory.Instance.CreateLogger<ProcessingRestrictionPipelineBehavior<TestCommand, Unit>>());

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("dsrService");
    }

    [Fact]
    public void Constructor_NullExtractor_ThrowsArgumentNullException()
    {
        var act = () => new ProcessingRestrictionPipelineBehavior<TestCommand, Unit>(
            _dsrService,
            null!,
            _options,
            NullLoggerFactory.Instance.CreateLogger<ProcessingRestrictionPipelineBehavior<TestCommand, Unit>>());

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("subjectIdExtractor");
    }

    [Fact]
    public void Constructor_NullOptions_ThrowsArgumentNullException()
    {
        var act = () => new ProcessingRestrictionPipelineBehavior<TestCommand, Unit>(
            _dsrService,
            _extractor,
            null!,
            NullLoggerFactory.Instance.CreateLogger<ProcessingRestrictionPipelineBehavior<TestCommand, Unit>>());

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("options");
    }

    [Fact]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        var act = () => new ProcessingRestrictionPipelineBehavior<TestCommand, Unit>(
            _dsrService,
            _extractor,
            _options,
            null!);

        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("logger");
    }

    #endregion

    #region Handle Guards

    [Fact]
    public async Task Handle_NullRequest_ThrowsArgumentNullException()
    {
        var behavior = new ProcessingRestrictionPipelineBehavior<TestCommand, Unit>(
            _dsrService,
            _extractor,
            _options,
            NullLoggerFactory.Instance.CreateLogger<ProcessingRestrictionPipelineBehavior<TestCommand, Unit>>());

        var act = () => behavior.Handle(
            null!,
            Substitute.For<IRequestContext>(),
            () => ValueTask.FromResult<Either<EncinaError, Unit>>(Unit.Default),
            CancellationToken.None).AsTask();

        await Should.ThrowAsync<ArgumentNullException>(act);
    }

    [Fact]
    public async Task Handle_CancelledToken_DuringRestrictionLookup_PropagatesCancellation()
    {
        // A cancellation requested by the caller is not a failed lookup: the gate must not turn it
        // into a denial (or a pass), it propagates (#2387).
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        _extractor.ExtractSubjectId(Arg.Any<PersonalDataCommand>(), Arg.Any<IRequestContext>()).Returns("subject-1");
        _dsrService.HasActiveRestrictionAsync("subject-1", Arg.Any<CancellationToken>())
            .Returns<ValueTask<Either<EncinaError, bool>>>(_ => throw new OperationCanceledException(cts.Token));
        var options = Options.Create(new DataSubjectRightsOptions { RestrictionEnforcementMode = DSREnforcementMode.Block });
        var behavior = new ProcessingRestrictionPipelineBehavior<PersonalDataCommand, Unit>(
            _dsrService,
            _extractor,
            options,
            NullLoggerFactory.Instance.CreateLogger<ProcessingRestrictionPipelineBehavior<PersonalDataCommand, Unit>>());

        var act = () => behavior.Handle(
            new PersonalDataCommand("subject-1"),
            Substitute.For<IRequestContext>(),
            () => ValueTask.FromResult<Either<EncinaError, Unit>>(Unit.Default),
            cts.Token).AsTask();

        await Should.ThrowAsync<OperationCanceledException>(act);
    }

    #endregion
}
