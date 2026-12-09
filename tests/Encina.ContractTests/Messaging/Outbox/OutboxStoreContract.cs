using Encina.Messaging.Outbox;

using LanguageExt;

namespace Encina.ContractTests.Messaging.Outbox;

/// <summary>
/// The behaviour every <see cref="IOutboxStore"/> implementation shares without a database (#4259), run on the real
/// store over a backend that raises a chosen exception on every access: invalid arguments are rejected before the
/// backend is touched, an empty requeue touches nothing, a backend failure is a <c>Left</c> with the documented error
/// code, and cancellation propagates. What the store writes and reads back is covered by the integration tests.
/// </summary>
public abstract class OutboxStoreContract
{
    private const int MaxRetries = 3;

    /// <summary>The names of the operations that reach the backend.</summary>
    public static TheoryData<string> BackendOperations() => [.. Operations.Keys];

    private static readonly Dictionary<string, (string ErrorCode, Func<IOutboxStore, IOutboxMessage, Task<EncinaError?>> Run)> Operations = new()
    {
        ["Add"] = ("outbox.add_failed", async (s, m) => ErrorOf(await s.AddAsync(m))),
        ["GetPending"] = ("outbox.get_pending_failed", async (s, _) => ErrorOf(await s.GetPendingMessagesAsync(10, MaxRetries))),
        ["MarkAsProcessed"] = ("outbox.mark_processed_failed", async (s, m) => ErrorOf(await s.MarkAsProcessedAsync(m.Id))),
        ["MarkAsFailed"] = ("outbox.mark_failed_failed", async (s, m) => ErrorOf(await s.MarkAsFailedAsync(m.Id, "failure", null))),
        ["MarkAsExhausted"] = ("outbox.mark_exhausted_failed", async (s, m) => ErrorOf(await s.MarkAsExhaustedAsync(m.Id, "failure", MaxRetries))),
        ["GetPendingCount"] = ("outbox.get_pending_count_failed", async (s, _) => ErrorOf(await s.GetPendingCountAsync(MaxRetries))),
        ["GetExhaustedCount"] = ("outbox.get_exhausted_count_failed", async (s, _) => ErrorOf(await s.GetExhaustedCountAsync(MaxRetries))),
        ["RequeueExhausted"] = ("outbox.requeue_exhausted_failed", async (s, _) => ErrorOf(await s.RequeueExhaustedAsync(MaxRetries, null)))
    };

    /// <summary>Creates the real store over a backend that raises <paramref name="backendFault"/> on every access.</summary>
    protected abstract IOutboxStore CreateStore(Exception backendFault);

    /// <summary>Creates a message of the type the store persists.</summary>
    protected abstract IOutboxMessage CreateMessage();

    /// <summary>Creates a store whose <see cref="IOutboxStore.SaveChangesAsync"/> has a working backend.</summary>
    protected virtual IOutboxStore CreateStoreForSave() => CreateStore(new InvalidOperationException("backend"));

    [Theory]
    [MemberData(nameof(BackendOperations))]
    public async Task BackendFailure_IsALeftWithTheOperationCodeNotAnException(string operation)
    {
        var fault = new InvalidOperationException("backend");
        var (errorCode, run) = Operations[operation];

        var error = await run(CreateStore(fault), CreateMessage());

        error.ShouldNotBeNull();
        error.Value.GetCode().IfNone(string.Empty).ShouldBe(errorCode);
        error.Value.Exception.IfNone(() => null!).ShouldBeSameAs(fault);
    }

    [Theory]
    [MemberData(nameof(BackendOperations))]
    public async Task Cancellation_Propagates(string operation)
    {
        var (_, run) = Operations[operation];
        var store = CreateStore(new OperationCanceledException());

        await Should.ThrowAsync<OperationCanceledException>(() => run(store, CreateMessage()));
    }

    [Fact]
    public async Task AddAsync_NullMessage_ThrowsBeforeTheBackend()
    {
        var store = CreateStore(new InvalidOperationException("backend"));

        var ex = await Should.ThrowAsync<ArgumentNullException>(() => store.AddAsync(null!));

        ex.ParamName.ShouldBe("message");
    }

    [Fact]
    public async Task MarkAsExhaustedAsync_NullErrorMessage_ThrowsBeforeTheBackend()
    {
        var store = CreateStore(new InvalidOperationException("backend"));

        var ex = await Should.ThrowAsync<ArgumentNullException>(
            () => store.MarkAsExhaustedAsync(Guid.NewGuid(), null!, MaxRetries));

        ex.ParamName.ShouldBe("errorMessage");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task MarkAsExhaustedAsync_NonPositiveMaxRetries_ThrowsBeforeTheBackend(int maxRetries)
    {
        var store = CreateStore(new InvalidOperationException("backend"));

        var ex = await Should.ThrowAsync<ArgumentOutOfRangeException>(
            () => store.MarkAsExhaustedAsync(Guid.NewGuid(), "failure", maxRetries));

        ex.ParamName.ShouldBe("maxRetries");
    }

    [Theory]
    [InlineData("GetPendingCount")]
    [InlineData("GetExhaustedCount")]
    [InlineData("RequeueExhausted")]
    public async Task NegativeMaxRetries_ThrowsBeforeTheBackend(string operation)
    {
        var store = CreateStore(new InvalidOperationException("backend"));

        var ex = await Should.ThrowAsync<ArgumentOutOfRangeException>(() => operation switch
        {
            "GetPendingCount" => store.GetPendingCountAsync(-1),
            "GetExhaustedCount" => store.GetExhaustedCountAsync(-1),
            _ => store.RequeueExhaustedAsync(-1, null)
        });

        ex.ParamName.ShouldBe("maxRetries");
    }

    [Fact]
    public async Task RequeueExhaustedAsync_EmptyIds_IsZeroWithoutTouchingTheBackend()
    {
        var store = CreateStore(new InvalidOperationException("backend"));

        var result = await store.RequeueExhaustedAsync(MaxRetries, []);

        result.ShouldBeRight().ShouldBe(0);
    }

    [Fact]
    public async Task SaveChangesAsync_NothingPending_IsRight()
    {
        var result = await CreateStoreForSave().SaveChangesAsync();

        result.ShouldBeRight();
    }

    private static EncinaError? ErrorOf<T>(Either<EncinaError, T> result)
        => result.Match(Right: _ => (EncinaError?)null, Left: error => error);
}
