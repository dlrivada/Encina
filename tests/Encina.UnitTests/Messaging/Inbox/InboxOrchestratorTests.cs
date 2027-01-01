using Encina.Messaging.Inbox;
using Encina.Messaging.Serialization;
using LanguageExt;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.Messaging.Inbox;

/// <summary>
/// Unit tests for InboxOrchestrator.
/// </summary>
public sealed class InboxOrchestratorTests
{
    private static readonly DateTime FixedUtcNow = new(2020, 1, 15, 12, 0, 0, DateTimeKind.Utc);

    private readonly IInboxStore _store;
    private readonly InboxOptions _options;
    private readonly ILogger<InboxOrchestrator> _logger;
    private readonly IInboxMessageFactory _messageFactory;
    private readonly IMessageSerializer _messageSerializer;
    private readonly InboxOrchestrator _orchestrator;

    public InboxOrchestratorTests()
    {
        _store = Substitute.For<IInboxStore>();
        _options = new InboxOptions
        {
            MaxRetries = 3,
            MessageRetentionPeriod = TimeSpan.FromDays(30)
        };
        _logger = Substitute.For<ILogger<InboxOrchestrator>>();
        _messageFactory = Substitute.For<IInboxMessageFactory>();
        _messageSerializer = new JsonMessageSerializer();
        _orchestrator = new InboxOrchestrator(_store, _options, _logger, _messageFactory, _messageSerializer);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_NullStore_ThrowsArgumentNullException()
    {
        // Arrange
        var options = new InboxOptions { MaxRetries = 3 };
        var logger = Substitute.For<ILogger<InboxOrchestrator>>();
        var messageFactory = Substitute.For<IInboxMessageFactory>();

        // Act
        var act = () => new InboxOrchestrator(null!, options, logger, messageFactory, new JsonMessageSerializer());

        // Assert
        act.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("store");
    }

    [Fact]
    public void Constructor_NullOptions_ThrowsArgumentNullException()
    {
        // Arrange
        var store = Substitute.For<IInboxStore>();
        var logger = Substitute.For<ILogger<InboxOrchestrator>>();
        var messageFactory = Substitute.For<IInboxMessageFactory>();

        // Act
        var act = () => new InboxOrchestrator(store, null!, logger, messageFactory, new JsonMessageSerializer());

        // Assert
        act.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("options");
    }

    [Fact]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        // Arrange
        var store = Substitute.For<IInboxStore>();
        var options = new InboxOptions { MaxRetries = 3 };
        var messageFactory = Substitute.For<IInboxMessageFactory>();

        // Act
        var act = () => new InboxOrchestrator(store, options, null!, messageFactory, new JsonMessageSerializer());

        // Assert
        act.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("logger");
    }

    [Fact]
    public void Constructor_NullMessageFactory_ThrowsArgumentNullException()
    {
        // Arrange
        var store = Substitute.For<IInboxStore>();
        var options = new InboxOptions { MaxRetries = 3 };
        var logger = Substitute.For<ILogger<InboxOrchestrator>>();

        // Act
        var act = () => new InboxOrchestrator(store, options, logger, null!, new JsonMessageSerializer());

        // Assert
        act.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("messageFactory");
    }

    [Fact]
    public void Constructor_NullMessageSerializer_ThrowsArgumentNullException()
    {
        // Arrange
        var store = Substitute.For<IInboxStore>();
        var options = new InboxOptions { MaxRetries = 3 };
        var logger = Substitute.For<ILogger<InboxOrchestrator>>();
        var messageFactory = Substitute.For<IInboxMessageFactory>();

        // Act
        var act = () => new InboxOrchestrator(store, options, logger, messageFactory, null!);

        // Assert
        act.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("messageSerializer");
    }

    #endregion

    #region ValidateMessageId Tests

    [Fact]
    public void ValidateMessageId_KeyOfTheMaximumLength_ReturnsNone()
    {
        _orchestrator.ValidateMessageId(new string('k', 255), "TestRequest", "corr").IsNone.ShouldBeTrue();
    }

    [Fact]
    public void ValidateMessageId_KeyOneCharacterOverTheMaximum_IsRefusedAsInvalidRequest()
    {
        var result = _orchestrator.ValidateMessageId(new string('k', 256), "TestRequest", "corr");

        var error = result.IfNone(() => throw new InvalidOperationException("Expected Some"));
        error.GetCode().IfNone(string.Empty).ShouldBe(InboxErrorCodes.MessageIdTooLong);
        error.GetCategory().ShouldBe(ErrorCategory.InvalidRequest);
    }

    [Fact]
    public void InboxMetadata_NewInstance_IsAnonymousWithNoUser()
    {
        var metadata = new InboxMetadata();

        metadata.IdentityKind.ShouldBe(IdentityKind.Anonymous);
        metadata.UserId.ShouldBeNull();
    }

    [Fact]
    public void ValidateMessageId_NullMessageId_ReturnsSomeError()
    {
        // Act
        var result = _orchestrator.ValidateMessageId(null, "TestRequest", "correlation-123");

        // Assert
        result.IsSome.ShouldBeTrue();
        result.Match(
            Some: error => error.Message.ShouldContain("IdempotencyKey"),
            None: () => throw new InvalidOperationException("Expected Some"));
    }

    [Fact]
    public void ValidateMessageId_EmptyMessageId_ReturnsSomeError()
    {
        // Act
        var result = _orchestrator.ValidateMessageId("", "TestRequest", "correlation-123");

        // Assert
        result.IsSome.ShouldBeTrue();
    }

    [Fact]
    public void ValidateMessageId_WhitespaceMessageId_ReturnsSomeError()
    {
        // Act
        var result = _orchestrator.ValidateMessageId("   ", "TestRequest", "correlation-123");

        // Assert
        result.IsSome.ShouldBeTrue();
    }

    [Fact]
    public void ValidateMessageId_ValidMessageId_ReturnsNone()
    {
        // Act
        var result = _orchestrator.ValidateMessageId("valid-message-id", "TestRequest", "correlation-123");

        // Assert
        result.IsNone.ShouldBeTrue();
    }

    #endregion

    #region ProcessAsync Tests - New Message

    [Fact]
    public async Task ProcessAsync_NewMessage_CreatesInboxEntryAndProcesses()
    {
        // Arrange
        var messageId = "msg-123";
        var requestType = "TestRequest";
        var correlationId = "corr-456";
        var expectedResponse = "Success";

        _store.GetMessageAsync(Key(messageId), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Either<EncinaError, Option<IInboxMessage>>>(Option<IInboxMessage>.None));

        var inboxMessage = CreateTestInboxMessage(messageId, FixedUtcNow);
        _messageFactory.Create(
            Arg.Any<string>(),
            Arg.Any<string>(),
            Arg.Any<DateTime>(),
            Arg.Any<DateTime>(),
            Arg.Any<InboxMetadata?>())
            .Returns(inboxMessage);

        var callback = () => ValueTask.FromResult<Either<EncinaError, string>>(expectedResponse);

        // Act
        var result = await _orchestrator.ProcessAsync(
            new object(), messageId, requestType, correlationId, null, callback);

        // Assert
        result.IsRight.ShouldBeTrue();
        result.Match(
            Right: value => value.ShouldBe(expectedResponse),
            Left: _ => throw new InvalidOperationException("Expected Right"));

        await _store.Received(1).AddAsync(inboxMessage, Arg.Any<CancellationToken>());
        await _store.Received(1).MarkAsProcessedAsync(Key(messageId), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ProcessAsync_NewMessage_WithMetadata_PassesMetadataToFactory()
    {
        // Arrange
        var messageId = "msg-123";
        var metadata = new InboxMetadata
        {
            CorrelationId = "corr-123",
            UserId = "service:worker",
            IdentityKind = IdentityKind.Service,
            TenantId = "tenant-789"
        };

        _store.GetMessageAsync(Key(messageId, "tenant-789"), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Either<EncinaError, Option<IInboxMessage>>>(Option<IInboxMessage>.None));

        var inboxMessage = CreateTestInboxMessage(messageId, FixedUtcNow);
        _messageFactory.Create(
            Arg.Any<string>(),
            Arg.Any<string>(),
            Arg.Any<DateTime>(),
            Arg.Any<DateTime>(),
            Arg.Any<InboxMetadata?>())
            .Returns(inboxMessage);

        var callback = () => ValueTask.FromResult<Either<EncinaError, string>>("Success");

        // Act
        await _orchestrator.ProcessAsync(
            new object(), messageId, "TestRequest", "corr-123", metadata, callback);

        // Assert
        _messageFactory.Received(1).Create(
            Key(messageId, "tenant-789"),
            Arg.Any<string>(),
            Arg.Any<DateTime>(),
            Arg.Any<DateTime>(),
            Arg.Is<InboxMetadata?>(m => m != null && m.UserId == "service:worker"));
    }

    #endregion

    #region ProcessAsync Tests - Tenant scope (#3437, #5468)

    // Regression test: it uses only the API that exists without the tenant scope (InboxMetadata.TenantId and the
    // orchestrator constructor), so on the unfixed code it fails on its assertions, not on a compile error.
    [Fact]
    public async Task ProcessAsync_TwoTenantsWithTheSameClientKey_RunsTheHandlerForBothAndStoresTwoRows()
    {
        // Arrange: a store keyed by message id, as every provider's store is
        var rows = new Dictionary<string, TestInboxMessage>();
        var store = Substitute.For<IInboxStore>();
        store.GetMessageAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(call =>
            Task.FromResult<Either<EncinaError, Option<IInboxMessage>>>(
                rows.TryGetValue(call.Arg<string>(), out var row) ? Option<IInboxMessage>.Some(row) : Option<IInboxMessage>.None));
        store.AddAsync(Arg.Any<IInboxMessage>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            var message = (TestInboxMessage)call.Arg<IInboxMessage>();
            rows.Add(message.MessageId, message);
            return Task.FromResult<Either<EncinaError, Unit>>(Unit.Default);
        });
        store.MarkAsProcessedAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            rows[call.ArgAt<string>(0)].Response = call.ArgAt<string>(1);
            rows[call.ArgAt<string>(0)].ProcessedAtUtc = FixedUtcNow;
            return Task.FromResult<Either<EncinaError, Unit>>(Unit.Default);
        });
        var factory = Substitute.For<IInboxMessageFactory>();
        factory.Create(default!, default!, default, default, default).ReturnsForAnyArgs(call =>
            new TestInboxMessage { MessageId = call.ArgAt<string>(0), RequestType = "TestRequest" });
        var orchestrator = new InboxOrchestrator(store, _options, _logger, factory, _messageSerializer);
        var runs = 0;
        Func<ValueTask<Either<EncinaError, string>>> handler = () =>
        {
            runs++;
            return ValueTask.FromResult<Either<EncinaError, string>>("done");
        };

        // Act: the same client key reaches two tenants
        await orchestrator.ProcessAsync(
            new object(), "order-42", "TestRequest", "corr", new InboxMetadata { TenantId = "tenant-a" }, handler);
        await orchestrator.ProcessAsync(
            new object(), "order-42", "TestRequest", "corr", new InboxMetadata { TenantId = "tenant-b" }, handler);

        // Assert: tenant B is not answered from tenant A's row
        runs.ShouldBe(2);
        rows.Count.ShouldBe(2);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task ProcessAsync_MultiTenancyOnAndNoTenant_IsRefusedWithoutTouchingTheStoreOrRunningTheHandler(string? tenantId)
    {
        var orchestrator = new InboxOrchestrator(
            _store, _options, _logger, _messageFactory, _messageSerializer, tenancy: new MultiTenancyMarker());
        var runs = 0;

        var result = await orchestrator.ProcessAsync(
            new object(), "msg-1", "TestRequest", "corr", new InboxMetadata { TenantId = tenantId },
            () =>
            {
                runs++;
                return ValueTask.FromResult<Either<EncinaError, string>>("never");
            });

        var error = result.LeftToArray()[0];
        error.GetCode().IfNone(string.Empty).ShouldBe(InboxErrorCodes.TenantRequired);
        error.GetCategory().ShouldBe(ErrorCategory.InvalidRequest);
        runs.ShouldBe(0);
        _store.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task OrchestratorResolvedFromTheContainer_WithTheTenancyMarkerRegistered_RefusesARequestWithNoTenant()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(_store);
        services.AddSingleton(_messageFactory);
        services.AddSingleton(_messageSerializer);
        services.AddSingleton(_options);
        services.AddSingleton<MultiTenancyMarker>();
        services.AddScoped<InboxOrchestrator>();
        await using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        await using var scope = provider.CreateAsyncScope();

        var result = await scope.ServiceProvider.GetRequiredService<InboxOrchestrator>().ProcessAsync(
            new object(), "msg-1", "TestRequest", "corr", null,
            () => ValueTask.FromResult<Either<EncinaError, string>>("never"));

        result.LeftToArray()[0].GetCode().IfNone(string.Empty).ShouldBe(InboxErrorCodes.TenantRequired);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task ProcessAsync_UserIdentityWithoutUserId_IsRefusedWithoutTouchingTheStore(string? userId)
    {
        var result = await _orchestrator.ProcessAsync(
            new object(), "msg-1", "TestRequest", "corr",
            new InboxMetadata { TenantId = "tenant-a", UserId = userId, IdentityKind = IdentityKind.User },
            () => ValueTask.FromResult<Either<EncinaError, string>>("never"));

        var error = result.LeftToArray()[0];
        error.GetCode().IfNone(string.Empty).ShouldBe(InboxErrorCodes.UserRequired);
        error.GetCategory().ShouldBe(ErrorCategory.InvalidRequest);
        _store.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task ProcessAsync_AnonymousIdentityCarryingAUserId_IsRefusedWithoutTouchingTheStore()
    {
        var result = await _orchestrator.ProcessAsync(
            new object(), "msg-1", "TestRequest", "corr",
            new InboxMetadata { TenantId = "tenant-a", UserId = "user-1", IdentityKind = IdentityKind.Anonymous },
            () => ValueTask.FromResult<Either<EncinaError, string>>("never"));

        var error = result.LeftToArray()[0];
        error.GetCode().IfNone(string.Empty).ShouldBe(InboxErrorCodes.IdentityInvalid);
        error.GetCategory().ShouldBe(ErrorCategory.InvalidRequest);
        _store.ReceivedCalls().ShouldBeEmpty();
    }

    [Theory]
    [InlineData(IdentityKind.User, true)]
    [InlineData(IdentityKind.Service, false)]
    public async Task ProcessAsync_OnlyAUserIdentityAddsItsUserIdToTheKey(IdentityKind kind, bool withUser)
    {
        var expected = InboxMessageKey.Create("tenant-a", typeof(object), "msg-1", withUser ? "user-1" : null);
        _store.GetMessageAsync(expected, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Either<EncinaError, Option<IInboxMessage>>>(Option<IInboxMessage>.None));
        _messageFactory.Create(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<DateTime>(), Arg.Any<DateTime>(), Arg.Any<InboxMetadata?>())
            .Returns(CreateTestInboxMessage(expected, FixedUtcNow));

        await _orchestrator.ProcessAsync(
            new object(), "msg-1", "TestRequest", "corr",
            new InboxMetadata { TenantId = "tenant-a", UserId = "user-1", IdentityKind = kind },
            () => ValueTask.FromResult<Either<EncinaError, string>>("ok"));

        await _store.Received(1).GetMessageAsync(expected, Arg.Any<CancellationToken>());
    }

    #endregion

    #region ProcessAsync Tests - Existing Processed Message

    [Fact]
    public async Task ProcessAsync_ExistingProcessedMessage_ReturnsCachedResponse()
    {
        // Arrange
        var messageId = "msg-123";
        var cachedResponse = """{"isSuccess":true,"value":"Cached Result"}""";

        var existingMessage = CreateTestInboxMessage(messageId, FixedUtcNow);
        existingMessage.ProcessedAtUtc = FixedUtcNow;
        existingMessage.Response = cachedResponse;

        _store.GetMessageAsync(Key(messageId), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Either<EncinaError, Option<IInboxMessage>>>(Option<IInboxMessage>.Some(existingMessage)));

        var callbackInvoked = false;
        var callback = () =>
        {
            callbackInvoked = true;
            return ValueTask.FromResult<Either<EncinaError, string>>("New Result");
        };

        // Act
        var result = await _orchestrator.ProcessAsync<string>(
            new object(), messageId, "TestRequest", "corr-123", null, callback);

        // Assert
        callbackInvoked.ShouldBeFalse();
        result.IsRight.ShouldBeTrue();
        result.Match(
            Right: value => value.ShouldBe("Cached Result"),
            Left: _ => throw new InvalidOperationException("Expected Right"));
    }

    #endregion

    #region ProcessAsync Tests - Existing Failed Message

    [Fact]
    public async Task ProcessAsync_ExistingFailedMessage_RetriesIfWithinLimit()
    {
        // Arrange
        var messageId = "msg-123";
        var expectedResponse = "Retry Success";

        var existingMessage = CreateTestInboxMessage(messageId, FixedUtcNow);
        existingMessage.RetryCount = 1; // Less than MaxRetries (3)
        existingMessage.ProcessedAtUtc = null;
        existingMessage.Response = null;

        _store.GetMessageAsync(Key(messageId), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Either<EncinaError, Option<IInboxMessage>>>(Option<IInboxMessage>.Some(existingMessage)));

        var callback = () => ValueTask.FromResult<Either<EncinaError, string>>(expectedResponse);

        // Act
        var result = await _orchestrator.ProcessAsync(
            new object(), messageId, "TestRequest", "corr-123", null, callback);

        // Assert
        result.IsRight.ShouldBeTrue();
        result.Match(
            Right: value => value.ShouldBe(expectedResponse),
            Left: _ => throw new InvalidOperationException("Expected Right"));
    }

    [Fact]
    public async Task ProcessAsync_ExistingFailedMessage_ReturnsErrorWhenMaxRetriesExceeded()
    {
        // Arrange
        var messageId = "msg-123";

        var existingMessage = CreateTestInboxMessage(messageId, FixedUtcNow);
        existingMessage.RetryCount = 3; // Equal to MaxRetries
        existingMessage.ProcessedAtUtc = null;
        existingMessage.Response = null;

        _store.GetMessageAsync(Key(messageId), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Either<EncinaError, Option<IInboxMessage>>>(Option<IInboxMessage>.Some(existingMessage)));

        var callbackInvoked = false;
        var callback = () =>
        {
            callbackInvoked = true;
            return ValueTask.FromResult<Either<EncinaError, string>>("Should not be called");
        };

        // Act
        var result = await _orchestrator.ProcessAsync<string>(
            new object(), messageId, "TestRequest", "corr-123", null, callback);

        // Assert
        callbackInvoked.ShouldBeFalse();
        result.IsLeft.ShouldBeTrue();
        result.Match(
            Right: _ => throw new InvalidOperationException("Expected Left"),
            Left: error => error.Message.ShouldContain("will not be retried"));
    }

    #endregion

    #region ProcessAsync Tests - Error Handling

    [Fact]
    public async Task ProcessAsync_CallbackThrows_MarksAsFailedAndReturnsLeft()
    {
        // Arrange
        var messageId = "msg-123";

        _store.GetMessageAsync(Key(messageId), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Either<EncinaError, Option<IInboxMessage>>>(Option<IInboxMessage>.None));

        var inboxMessage = CreateTestInboxMessage(messageId, FixedUtcNow);
        _messageFactory.Create(
            Arg.Any<string>(),
            Arg.Any<string>(),
            Arg.Any<DateTime>(),
            Arg.Any<DateTime>(),
            Arg.Any<InboxMetadata?>())
            .Returns(inboxMessage);

        Func<ValueTask<Either<EncinaError, string>>> callback = () =>
            ValueTask.FromException<Either<EncinaError, string>>(new InvalidOperationException("Processing failed"));

        // Act
        var result = await _orchestrator.ProcessAsync(
            new object(), messageId, "TestRequest", "corr-123", null, callback);

        // Assert
        result.IsLeft.ShouldBeTrue();

        await _store.Received(1).MarkAsFailedAsync(
            Key(messageId),
            Arg.Is<string>(s => s == typeof(InvalidOperationException).FullName),
            Arg.Any<DateTime>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ProcessAsync_NullMessageId_ThrowsArgumentException()
    {
        // Arrange
        var callback = () => ValueTask.FromResult<Either<EncinaError, string>>("Success");

        // Act
        var act = async () => await _orchestrator.ProcessAsync(
            new object(), null!, "TestRequest", "corr-123", null, callback);

        // Assert
        await act.ShouldThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task ProcessAsync_NullRequestType_ThrowsArgumentException()
    {
        // Arrange
        var callback = () => ValueTask.FromResult<Either<EncinaError, string>>("Success");

        // Act
        var act = async () => await _orchestrator.ProcessAsync(
            new object(), "msg-123", null!, "corr-123", null, callback);

        // Assert
        await act.ShouldThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task ProcessAsync_NullCallback_ThrowsArgumentNullException()
    {
        // Act
        var act = async () => await _orchestrator.ProcessAsync<string>(
            new object(), "msg-123", "TestRequest", "corr-123", null, null!);

        // Assert
        await act.ShouldThrowAsync<ArgumentNullException>();
    }

    #endregion

    #region ProcessAsync Tests - What the Store Keeps of a Validation Failure

    [Fact]
    public async Task ProcessAsync_HandlerReturnsValidationFailure_CachedEnvelopeDoesNotKeepTheDetails()
    {
        // Arrange
        const string marker = "submitted-value-marker-3415";
        var messageId = "msg-123";

        _store.GetMessageAsync(Key(messageId), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Either<EncinaError, Option<IInboxMessage>>>(Option<IInboxMessage>.None));
        _messageFactory.Create(
            Arg.Any<string>(),
            Arg.Any<string>(),
            Arg.Any<DateTime>(),
            Arg.Any<DateTime>(),
            Arg.Any<InboxMetadata?>())
            .Returns(CreateTestInboxMessage(messageId, FixedUtcNow));
        _store.AddAsync(Arg.Any<IInboxMessage>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Either<EncinaError, Unit>>(Unit.Default));

        string? cached = null;
        _store.CacheHandlerErrorAsync(Key(messageId), Arg.Do<string>(s => cached = s), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Either<EncinaError, Unit>>(Unit.Default));

        var failure = EncinaErrors.Validation(
            "Validation failed",
            new Dictionary<string, object?>
            {
                [EncinaErrorMetadataKeys.ValidationErrors] =
                    new[] { new global::Encina.Validation.ValidationError("Name", marker) }
            });
        var callback = () => ValueTask.FromResult<Either<EncinaError, string>>(failure);

        // Act
        var result = await _orchestrator.ProcessAsync(
            new object(), messageId, "TestRequest", "corr-123", null, callback);

        // Assert
        result.IsLeft.ShouldBeTrue();
        cached.ShouldNotBeNull();
        cached.ShouldContain(EncinaErrorCodes.ValidationFailed);
        cached.ShouldNotContain(marker);
    }

    #endregion

    #region Helpers

    // The id the store sees for a message of type object sent with no tenant while tenancy is off.
    private static string Key(string messageId, string tenantId = InboxMessageKey.DefaultTenant) =>
        InboxMessageKey.Create(tenantId, typeof(object), messageId);

    private static TestInboxMessage CreateTestInboxMessage(
        string messageId,
        DateTime baseUtc,
        int retentionDays = 30)
    {
        return new TestInboxMessage
        {
            MessageId = messageId,
            RequestType = "TestRequest",
            ReceivedAtUtc = baseUtc,
            ExpiresAtUtc = baseUtc.AddDays(retentionDays),
            NowProvider = () => FixedUtcNow
        };
    }

    #endregion
}

/// <summary>
/// Test implementation of IInboxMessage for unit tests.
/// </summary>
internal sealed class TestInboxMessage : IInboxMessage
{
    public string MessageId { get; set; } = string.Empty;
    public string RequestType { get; set; } = string.Empty;
    public DateTime ReceivedAtUtc { get; set; }
    public DateTime? ProcessedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public string? Response { get; set; }
    public int RetryCount { get; set; }
    public DateTime? NextRetryAtUtc { get; set; }
    public string? ErrorMessage { get; set; }
    public string? CorrelationId { get; set; }
    public string? UserId { get; set; }
    public string? TenantId { get; set; }

    /// <summary>
    /// Time provider for deterministic testing. Defaults to DateTime.UtcNow.
    /// </summary>
    public Func<DateTime> NowProvider { get; set; } = () => DateTime.UtcNow;

    public bool IsProcessed => ProcessedAtUtc.HasValue;
    public bool IsExpired() => NowProvider() > ExpiresAtUtc;
}
