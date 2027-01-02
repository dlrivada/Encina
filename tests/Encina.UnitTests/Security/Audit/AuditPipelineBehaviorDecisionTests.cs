using Encina.Security.Audit;
using Encina.TestInfrastructure.Extensions;

using LanguageExt;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

using Shouldly;

using Unit = LanguageExt.Unit;

namespace Encina.UnitTests.Security.Audit;

/// <summary>
/// Pins the two decisions of <see cref="AuditPipelineBehavior{TRequest, TResponse}"/>: which requests are
/// audited, and which outcome an error maps to.
/// </summary>
[Trait("Category", "Unit")]
public sealed class AuditPipelineBehaviorDecisionTests
{
    public static TheoryData<string, AuditOutcome> ErrorMessages => new()
    {
        { "Request is unauthorized", AuditOutcome.Denied },
        { "FORBIDDEN resource", AuditOutcome.Denied },
        { "Access Denied for user", AuditOutcome.Denied },
        { "Caller is not authorized", AuditOutcome.Denied },
        { "Permission denied on object", AuditOutcome.Denied },
        { "Invalid input: access denied", AuditOutcome.Denied },
        { "Validation failed", AuditOutcome.Failure },
        { "Invalid state", AuditOutcome.Failure },
        { "Name is required", AuditOutcome.Failure },
        { "Order cannot be placed", AuditOutcome.Failure },
        { "", AuditOutcome.Failure },
    };

    [Theory]
    [MemberData(nameof(ErrorMessages))]
    public async Task Handle_ErrorMessage_MapsToOutcome(string message, AuditOutcome expected)
    {
        var entry = await RunAsync(
            new DecisionCommand(),
            new OperationAuditOptions(),
            Either<EncinaError, int>.Left(EncinaError.New(message)));

        entry.ShouldNotBeNull();
        entry.Outcome.ShouldBe(expected);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Handle_Command_IsAuditedOnlyWhenAllCommandsAreAudited(bool auditAllCommands)
    {
        var options = new OperationAuditOptions { AuditAllCommands = auditAllCommands };

        (await IsAuditedAsync(new DecisionCommand(), options)).ShouldBe(auditAllCommands);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Handle_AuditableCommand_StillFollowsAuditAllCommands(bool auditAllCommands)
    {
        var options = new OperationAuditOptions { AuditAllCommands = auditAllCommands };

        (await IsAuditedAsync(new AuditableCommand(), options)).ShouldBe(auditAllCommands);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Handle_Query_IsAuditedOnlyWhenAllQueriesAreAudited(bool auditAllQueries)
    {
        var options = new OperationAuditOptions { AuditAllQueries = auditAllQueries };

        (await IsAuditedAsync(new DecisionQuery(), options)).ShouldBe(auditAllQueries);
    }

    [Fact]
    public async Task Handle_IncludedQuery_IsAudited()
    {
        var options = new OperationAuditOptions { AuditAllQueries = false };
        options.IncludeQueryType<DecisionQuery>();

        (await IsAuditedAsync(new DecisionQuery(), options)).ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_AuditableQuery_IsAudited()
    {
        var options = new OperationAuditOptions { AuditAllQueries = false };

        (await IsAuditedAsync(new AuditableQuery(), options)).ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_ExcludedQuery_IsNotAuditedEvenWhenAllQueriesAre()
    {
        var options = new OperationAuditOptions { AuditAllQueries = true };
        options.ExcludeType<AuditableQuery>();

        (await IsAuditedAsync(new AuditableQuery(), options)).ShouldBeFalse();
    }

    [Fact]
    public async Task Handle_SkippedCommand_IsNotAudited()
    {
        var options = new OperationAuditOptions { AuditAllCommands = true };

        (await IsAuditedAsync(new SkippedCommand(), options)).ShouldBeFalse();
    }

    [Fact]
    public async Task Handle_CommandThatIsAlsoQuery_FollowsTheCommandRule()
    {
        var options = new OperationAuditOptions { AuditAllCommands = false, AuditAllQueries = true };

        (await IsAuditedAsync(new CommandAndQuery(), options)).ShouldBeFalse();
    }

    [Fact]
    public async Task Handle_RequestThatIsNeitherCommandNorQuery_IsNotAudited()
    {
        var options = new OperationAuditOptions { AuditAllCommands = true, AuditAllQueries = true };

        (await IsAuditedAsync(new AuditablePlainRequest(), options)).ShouldBeFalse();
    }

    private static async Task<bool> IsAuditedAsync<TRequest>(TRequest request, OperationAuditOptions options)
        where TRequest : IRequest<int>
        => await RunAsync(request, options, 1) is not null;

    private static async Task<OperationAuditEntry?> RunAsync<TRequest>(
        TRequest request,
        OperationAuditOptions options,
        Either<EncinaError, int> handlerResult)
        where TRequest : IRequest<int>
    {
        OperationAuditEntry? stored = null;
        var store = Substitute.For<IOperationAuditStore>();
#pragma warning disable CA2012 // Use ValueTasks correctly - NSubstitute internally manages the ValueTask
        store.RecordAsync(Arg.Any<OperationAuditEntry>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                stored = call.Arg<OperationAuditEntry>();
                return new ValueTask<Either<EncinaError, Unit>>(Unit.Default);
            });
#pragma warning restore CA2012

        var wrapped = Options.Create(options);
        var behavior = new AuditPipelineBehavior<TRequest, int>(
            SingletonScopeFactory.For(store),
            new DefaultOperationAuditEntryFactory(new DefaultSensitiveDataRedactor(wrapped), wrapped),
            wrapped,
            NullLogger<AuditPipelineBehavior<TRequest, int>>.Instance);

        AuditPipelineBehavior<TRequest, int>.ClearCache();
        try
        {
            await behavior.Handle(
                request,
                RequestContext.CreateForTest(),
                () => new ValueTask<Either<EncinaError, int>>(handlerResult),
                CancellationToken.None);
        }
        finally
        {
            AuditPipelineBehavior<TRequest, int>.ClearCache();
        }

        return stored;
    }

    public sealed class DecisionCommand : ICommand<int>;

    public sealed class DecisionQuery : IQuery<int>;

    [Auditable]
    public sealed class AuditableCommand : ICommand<int>;

    [Auditable]
    public sealed class AuditableQuery : IQuery<int>;

    [Auditable(Skip = true)]
    public sealed class SkippedCommand : ICommand<int>;

    public sealed class CommandAndQuery : ICommand<int>, IQuery<int>;

    [Auditable]
    public sealed class AuditablePlainRequest : IRequest<int>;
}
