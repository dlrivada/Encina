using Encina.Messaging.Inbox;
using Encina.Messaging.Serialization;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Encina.UnitTests.Messaging.Inbox;

/// <summary>
/// Regression tests for #3437/#5468: the inbox dedupe key is scoped to the tenant, the request type and, for user
/// identities, the user, instead of being the raw client idempotency key.
/// </summary>
public sealed class InboxOrchestratorTenantScopeTests
{
    private const string ClientKey = "order-42";

    [Fact]
    public async Task ProcessAsync_TwoTenantsWithOneClientKey_RunsTheHandlerForBothAndStoresTwoRows()
    {
        var store = new KeyedInboxStore();
        var orchestrator = CreateOrchestrator(store);
        var runs = 0;

        var a = await orchestrator.ProcessAsync(new object(), ClientKey, "Req", "corr", Metadata("tenant-a"), Handler("a", () => runs++));
        var b = await orchestrator.ProcessAsync(new object(), ClientKey, "Req", "corr", Metadata("tenant-b"), Handler("b", () => runs++));

        runs.ShouldBe(2);
        a.RightToArray()[0].ShouldBe("a");
        b.RightToArray()[0].ShouldBe("b");
        store.Rows.Count.ShouldBe(2);
        store.Rows.ContainsKey(ClientKey).ShouldBeFalse();
        store.Rows.ContainsKey(InboxMessageKey.Create("tenant-a", typeof(object), ClientKey)).ShouldBeTrue();
        store.Rows.ContainsKey(InboxMessageKey.Create("tenant-b", typeof(object), ClientKey)).ShouldBeTrue();
    }

    [Fact]
    public async Task ProcessAsync_SameTenantRedelivery_ReplaysTheCachedResponse()
    {
        var store = new KeyedInboxStore();
        var orchestrator = CreateOrchestrator(store);
        var runs = 0;

        await orchestrator.ProcessAsync(new object(), ClientKey, "Req", "corr", Metadata("tenant-a"), Handler("first", () => runs++));
        var second = await orchestrator.ProcessAsync(new object(), ClientKey, "Req", "corr", Metadata("tenant-a"), Handler("second", () => runs++));

        runs.ShouldBe(1);
        second.RightToArray()[0].ShouldBe("first");
        store.Rows.Count.ShouldBe(1);
    }

    [Fact]
    public async Task ProcessAsync_TwoRequestTypesWithOneClientKey_AreStoredSeparately()
    {
        var store = new KeyedInboxStore();
        var orchestrator = CreateOrchestrator(store);

        await orchestrator.ProcessAsync(new object(), ClientKey, "Req", "corr", Metadata("tenant-a"), Handler("object", () => { }));
        await orchestrator.ProcessAsync("a string", ClientKey, "Req", "corr", Metadata("tenant-a"), Handler("string", () => { }));

        store.Rows.Count.ShouldBe(2);
    }

    [Fact]
    public async Task ProcessAsync_TwoUsersOfOneTenantWithOneClientKey_AreStoredSeparately()
    {
        var store = new KeyedInboxStore();
        var orchestrator = CreateOrchestrator(store);
        var runs = 0;

        await orchestrator.ProcessAsync(new object(), ClientKey, "Req", "corr", Metadata("tenant-a", "user-1", IdentityKind.User), Handler("1", () => runs++));
        await orchestrator.ProcessAsync(new object(), ClientKey, "Req", "corr", Metadata("tenant-a", "user-2", IdentityKind.User), Handler("2", () => runs++));

        runs.ShouldBe(2);
        store.Rows.Count.ShouldBe(2);
        store.Rows.ContainsKey(InboxMessageKey.Create("tenant-a", typeof(object), ClientKey, "user-1")).ShouldBeTrue();
        store.Rows.ContainsKey(InboxMessageKey.Create("tenant-a", typeof(object), ClientKey, "user-2")).ShouldBeTrue();
    }

    [Theory]
    [InlineData(IdentityKind.Service)]
    [InlineData(IdentityKind.Anonymous)]
    public async Task ProcessAsync_NonUserIdentity_AddsNoUserToTheKey(IdentityKind kind)
    {
        var store = new KeyedInboxStore();
        var orchestrator = CreateOrchestrator(store);
        var runs = 0;

        await orchestrator.ProcessAsync(new object(), ClientKey, "Req", "corr", Metadata("tenant-a", "worker-1", kind), Handler("1", () => runs++));
        await orchestrator.ProcessAsync(new object(), ClientKey, "Req", "corr", Metadata("tenant-a", "worker-2", kind), Handler("2", () => runs++));

        runs.ShouldBe(1);
        store.Rows.Keys.ShouldHaveSingleItem().ShouldBe(InboxMessageKey.Create("tenant-a", typeof(object), ClientKey));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task ProcessAsync_UserIdentityWithoutUserId_IsRefusedWithoutTouchingTheStoreOrRunningTheHandler(string? userId)
    {
        var store = new KeyedInboxStore();
        var orchestrator = CreateOrchestrator(store);
        var runs = 0;

        var result = await orchestrator.ProcessAsync(
            new object(), ClientKey, "Req", "corr", Metadata("tenant-a", userId, IdentityKind.User), Handler("1", () => runs++));

        var error = result.LeftToArray()[0];
        error.GetCode().IfNone(string.Empty).ShouldBe(InboxErrorCodes.UserRequired);
        error.GetCategory().ShouldBe(ErrorCategory.InvalidRequest);
        runs.ShouldBe(0);
        store.Calls.ShouldBe(0);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task ProcessAsync_MultiTenancyOnAndNoTenant_IsRefusedWithoutTouchingTheStoreOrRunningTheHandler(string? tenantId)
    {
        var store = new KeyedInboxStore();
        var orchestrator = CreateOrchestrator(store, new MultiTenancyMarker());
        var runs = 0;

        var result = await orchestrator.ProcessAsync(
            new object(), ClientKey, "Req", "corr", Metadata(tenantId), Handler("x", () => runs++));

        result.IsLeft.ShouldBeTrue();
        var error = result.LeftToArray()[0];
        error.GetCode().IfNone(string.Empty).ShouldBe(InboxErrorCodes.TenantRequired);
        error.GetCategory().ShouldBe(ErrorCategory.InvalidRequest);
        runs.ShouldBe(0);
        store.Calls.ShouldBe(0);
    }

    [Fact]
    public async Task ProcessAsync_MultiTenancyOnAndNoMetadata_IsRefused()
    {
        var orchestrator = CreateOrchestrator(new KeyedInboxStore(), new MultiTenancyMarker());

        var result = await orchestrator.ProcessAsync(new object(), ClientKey, "Req", "corr", null, Handler("x", () => { }));

        result.LeftToArray()[0].GetCode().IfNone(string.Empty).ShouldBe(InboxErrorCodes.TenantRequired);
    }

    [Fact]
    public async Task ProcessAsync_MultiTenancyOnAndATenant_Processes()
    {
        var store = new KeyedInboxStore();
        var orchestrator = CreateOrchestrator(store, new MultiTenancyMarker());

        var result = await orchestrator.ProcessAsync(new object(), ClientKey, "Req", "corr", Metadata("tenant-a"), Handler("x", () => { }));

        result.IsRight.ShouldBeTrue();
        store.Rows.Count.ShouldBe(1);
    }

    [Fact]
    public async Task ProcessAsync_MultiTenancyOffAndNoTenant_UsesTheDefaultTenant()
    {
        var store = new KeyedInboxStore();
        var orchestrator = CreateOrchestrator(store);

        var result = await orchestrator.ProcessAsync(new object(), ClientKey, "Req", "corr", null, Handler("x", () => { }));

        result.IsRight.ShouldBeTrue();
        store.Rows.Keys.ShouldHaveSingleItem()
            .ShouldBe(InboxMessageKey.Create(InboxMessageKey.DefaultTenant, typeof(object), ClientKey));
    }

    [Fact]
    public async Task ProcessAsync_MultiTenancyOffAndATenant_UsesThatTenant()
    {
        var store = new KeyedInboxStore();
        var orchestrator = CreateOrchestrator(store);

        await orchestrator.ProcessAsync(new object(), ClientKey, "Req", "corr", Metadata("tenant-a"), Handler("x", () => { }));

        store.Rows.Keys.ShouldHaveSingleItem().ShouldBe(InboxMessageKey.Create("tenant-a", typeof(object), ClientKey));
    }

    [Fact]
    public async Task OrchestratorResolvedFromTheContainer_WithTheTenancyMarkerRegistered_RefusesARequestWithNoTenant()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IInboxStore>(new KeyedInboxStore());
        services.AddSingleton<IInboxMessageFactory>(new RowFactory());
        services.AddSingleton<IMessageSerializer>(new JsonMessageSerializer());
        services.AddSingleton(new InboxOptions());
        services.AddSingleton<MultiTenancyMarker>();
        services.AddScoped<InboxOrchestrator>();
        await using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        await using var scope = provider.CreateAsyncScope();

        var orchestrator = scope.ServiceProvider.GetRequiredService<InboxOrchestrator>();
        var result = await orchestrator.ProcessAsync(new object(), ClientKey, "Req", "corr", Metadata(null), Handler("x", () => { }));

        result.LeftToArray()[0].GetCode().IfNone(string.Empty).ShouldBe(InboxErrorCodes.TenantRequired);
    }

    [Fact]
    public async Task ProcessAsync_StoresTheRequestTypeAsGivenAndTheComposedKeyAsMessageId()
    {
        var store = new KeyedInboxStore();
        var orchestrator = CreateOrchestrator(store);
        const string assemblyQualified = "Ns.Req, Some.Assembly, Version=1.0.0.0";

        await orchestrator.ProcessAsync(new object(), ClientKey, assemblyQualified, "corr", Metadata("tenant-a"), Handler("x", () => { }));

        var row = store.Rows.Values.ShouldHaveSingleItem();
        row.RequestType.ShouldBe(assemblyQualified);
        row.MessageId.ShouldBe(InboxMessageKey.Create("tenant-a", typeof(object), ClientKey));
        row.MessageId.Length.ShouldBe(64);
    }

    private static InboxMetadata Metadata(string? tenantId, string? userId = null, IdentityKind kind = IdentityKind.Anonymous) =>
        new() { TenantId = tenantId, UserId = userId, IdentityKind = kind };

    private static Func<ValueTask<Either<EncinaError, string>>> Handler(string result, Action onRun) => () =>
    {
        onRun();
        return ValueTask.FromResult<Either<EncinaError, string>>(result);
    };

    private static InboxOrchestrator CreateOrchestrator(KeyedInboxStore store, MultiTenancyMarker? tenancy = null) =>
        new(store,
            new InboxOptions { MaxRetries = 3 },
            NullLogger<InboxOrchestrator>.Instance,
            new RowFactory(),
            new JsonMessageSerializer(),
            tenancy: tenancy);

    private sealed class RowFactory : IInboxMessageFactory
    {
        public IInboxMessage Create(string messageId, string requestType, DateTime receivedAtUtc, DateTime expiresAtUtc, InboxMetadata? metadata) =>
            new TestInboxMessage
            {
                MessageId = messageId,
                RequestType = requestType,
                ReceivedAtUtc = receivedAtUtc,
                ExpiresAtUtc = expiresAtUtc
            };
    }

    /// <summary>A store keyed by message id, like the production stores.</summary>
    private sealed class KeyedInboxStore : IInboxStore
    {
        public Dictionary<string, TestInboxMessage> Rows { get; } = [];
        public int Calls { get; private set; }

        public Task<Either<EncinaError, Option<IInboxMessage>>> GetMessageAsync(string messageId, CancellationToken cancellationToken = default)
        {
            Calls++;
            Option<IInboxMessage> found = Rows.TryGetValue(messageId, out var row)
                ? Option<IInboxMessage>.Some(row)
                : Option<IInboxMessage>.None;
            return Task.FromResult<Either<EncinaError, Option<IInboxMessage>>>(found);
        }

        public Task<Either<EncinaError, Unit>> AddAsync(IInboxMessage message, CancellationToken cancellationToken = default)
        {
            Calls++;
            Rows.Add(message.MessageId, (TestInboxMessage)message);
            return Ok();
        }

        public Task<Either<EncinaError, Unit>> MarkAsProcessedAsync(string messageId, string response, CancellationToken cancellationToken = default)
        {
            Calls++;
            Rows[messageId].Response = response;
            Rows[messageId].ProcessedAtUtc = DateTime.UtcNow;
            return Ok();
        }

        public Task<Either<EncinaError, Unit>> CacheHandlerErrorAsync(string messageId, string response, CancellationToken cancellationToken = default) =>
            MarkAsProcessedAsync(messageId, response, cancellationToken);

        public Task<Either<EncinaError, Unit>> MarkAsFailedAsync(string messageId, string errorMessage, DateTime? nextRetryAtUtc, CancellationToken cancellationToken = default)
        {
            Calls++;
            Rows[messageId].RetryCount++;
            return Ok();
        }

        public Task<Either<EncinaError, IEnumerable<IInboxMessage>>> GetExpiredMessagesAsync(int batchSize, CancellationToken cancellationToken = default) =>
            Task.FromResult<Either<EncinaError, IEnumerable<IInboxMessage>>>(Array.Empty<IInboxMessage>());

        public Task<Either<EncinaError, Unit>> RemoveExpiredMessagesAsync(IEnumerable<string> messageIds, CancellationToken cancellationToken = default) => Ok();

        public Task<Either<EncinaError, Unit>> SaveChangesAsync(CancellationToken cancellationToken = default) => Ok();

        private static Task<Either<EncinaError, Unit>> Ok() => Task.FromResult<Either<EncinaError, Unit>>(Unit.Default);
    }
}
