using Encina.EntityFrameworkCore;
using Encina.EntityFrameworkCore.DeadLetter;
using Encina.EntityFrameworkCore.Inbox;
using Encina.EntityFrameworkCore.Outbox;
using Encina.EntityFrameworkCore.Sagas;
using Encina.EntityFrameworkCore.Scheduling;
using Encina.EntityFrameworkCore.Transactions;
using Encina.Messaging.DeadLetter;
using Encina.Messaging.Inbox;
using Encina.Messaging.Outbox;
using Encina.Messaging.Sagas;
using Encina.Messaging.Scheduling;
using Encina.Messaging.Transactions;
using Encina.Testing.Shouldly;
using LanguageExt;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Encina.UnitTests.EntityFrameworkCore;

/// <summary>
/// The category of every error the EF Core stores, the transaction pipeline behavior and the transaction accessor
/// return, read through <c>GetCategory()</c> from the real producers (ADR-062, #3725).
/// </summary>
/// <remarks>
/// Each store was handed a message of another implementation (a wiring fault, rule R4); the behavior turned a handler
/// exception into <c>transaction.failed</c>; the accessor refused a retrying execution strategy.
/// </remarks>
[Trait("Category", "Unit")]
public sealed class EntityFrameworkCoreStoreErrorCategoryTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly List<IDisposable> _disposables = [];

    public EntityFrameworkCoreStoreErrorCategoryTests() => _connection.Open();

    public void Dispose()
    {
        foreach (var disposable in _disposables)
        {
            disposable.Dispose();
        }

        _connection.Dispose();
    }

    private TestDbContext InMemoryContext()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        var context = new TestDbContext(options);
        _disposables.Add(context);
        return context;
    }

    private static string CodeOf(EncinaError error) => error.GetCode().IfNone(string.Empty);

    [Fact]
    public async Task DeadLetterStore_MessageOfAnotherImplementation_IsInternal()
    {
        var foreign = Substitute.For<IDeadLetterMessage>();
        foreign.SourceMessageId.Returns("src-1");

        var error = (await new DeadLetterStoreEF(InMemoryContext()).AddAsync(foreign)).ShouldBeLeft();

        CodeOf(error).ShouldBe(DeadLetterErrorCodes.InvalidMessageType);
        error.GetCategory().ShouldBe(ErrorCategory.Internal);
    }

    [Fact]
    public async Task InboxStore_MessageOfAnotherImplementation_IsInternal()
    {
        var error = (await new InboxStoreEF(InMemoryContext()).AddAsync(Substitute.For<IInboxMessage>())).ShouldBeLeft();

        CodeOf(error).ShouldBe("inbox.invalid_type");
        error.GetCategory().ShouldBe(ErrorCategory.Internal);
    }

    [Fact]
    public async Task OutboxStore_MessageOfAnotherImplementation_IsInternal()
    {
        var error = (await new OutboxStoreEF(InMemoryContext()).AddAsync(Substitute.For<IOutboxMessage>())).ShouldBeLeft();

        CodeOf(error).ShouldBe("outbox.invalid_type");
        error.GetCategory().ShouldBe(ErrorCategory.Internal);
    }

    [Fact]
    public async Task SagaStore_AddOfAnotherImplementation_IsInternal()
    {
        var error = (await new SagaStoreEF(InMemoryContext()).AddAsync(Substitute.For<ISagaState>())).ShouldBeLeft();

        CodeOf(error).ShouldBe("saga.invalid_type");
        error.GetCategory().ShouldBe(ErrorCategory.Internal);
    }

    [Fact]
    public async Task SagaStore_UpdateOfAnotherImplementation_IsInternal()
    {
        var error = (await new SagaStoreEF(InMemoryContext()).UpdateAsync(Substitute.For<ISagaState>())).ShouldBeLeft();

        CodeOf(error).ShouldBe("saga.invalid_type");
        error.GetCategory().ShouldBe(ErrorCategory.Internal);
    }

    [Fact]
    public async Task ScheduledMessageStore_MessageOfAnotherImplementation_IsInternal()
    {
        var error = (await new ScheduledMessageStoreEF(InMemoryContext()).AddAsync(Substitute.For<IScheduledMessage>())).ShouldBeLeft();

        CodeOf(error).ShouldBe("scheduling.invalid_type");
        error.GetCategory().ShouldBe(ErrorCategory.Internal);
    }

    [Fact]
    public async Task TransactionBehavior_HandlerThrows_IsInternal()
    {
        var context = Substitute.For<IRequestContext>();
        context.CorrelationId.Returns("c1");
        var db = SqliteContext();
        var accessor = new DbContextTransactionAccessor(db, NullLogger<DbContextTransactionAccessor>.Instance);
        _disposables.Add(accessor);
        var behavior = new TransactionPipelineBehavior<ThrowingCommand, string>(
            accessor, NullLogger<TransactionPipelineBehavior<ThrowingCommand, string>>.Instance);

        var result = await behavior.Handle(new ThrowingCommand(), context,
            () => throw new InvalidOperationException("boom"), CancellationToken.None);

        var error = result.ShouldBeLeft();
        CodeOf(error).ShouldBe("transaction.failed");
        error.GetCategory().ShouldBe(ErrorCategory.Internal);
    }

    [Fact]
    public async Task TransactionAccessor_RetryingExecutionStrategy_IsInternal()
    {
        var services = new ServiceCollection()
            .AddDbContext<TestDbContext>(o => o.UseSqlite(_connection).ReplaceService<IExecutionStrategyFactory, RetryingFactory>())
            .BuildServiceProvider();
        _disposables.Add(services);
        var accessor = new DbContextTransactionAccessor(
            services.GetRequiredService<TestDbContext>(), NullLogger<DbContextTransactionAccessor>.Instance);
        _disposables.Add(accessor);

        var error = (await accessor.BeginOrJoinAsync(CancellationToken.None)).ShouldBeLeft();

        CodeOf(error).ShouldBe(TransactionErrors.NotSupportedCode);
        error.GetCategory().ShouldBe(ErrorCategory.Internal);
    }

    private TestDbContext SqliteContext()
    {
        var provider = new ServiceCollection().AddDbContext<TestDbContext>(o => o.UseSqlite(_connection)).BuildServiceProvider();
        _disposables.Add(provider);
        var db = provider.GetRequiredService<TestDbContext>();
        db.Database.EnsureCreated();
        return db;
    }

    private sealed record ThrowingCommand : ICommand<string>, ITransactionalCommand;

    private sealed class RetryingFactory : IExecutionStrategyFactory
    {
        public IExecutionStrategy Create() => new RetryingStrategy();
    }

    private sealed class RetryingStrategy : IExecutionStrategy
    {
        public bool RetriesOnFailure => true;

        public TResult Execute<TState, TResult>(TState state, Func<DbContext, TState, TResult> operation, Func<DbContext, TState, ExecutionResult<TResult>>? verifySucceeded)
            => throw new NotSupportedException();

        public Task<TResult> ExecuteAsync<TState, TResult>(TState state, Func<DbContext, TState, CancellationToken, Task<TResult>> operation, Func<DbContext, TState, CancellationToken, Task<ExecutionResult<TResult>>>? verifySucceeded, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }
}
