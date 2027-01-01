using System.Net;
using System.Text;
using Encina.Caching;
using Encina.DomainModeling;
using Encina.DomainModeling.Concurrency;
using Encina.DomainModeling.Concurrency.Resolvers;
using Encina.GuardClauses;
using Encina.Messaging.Encryption;
using Encina.Testing.Fakes;
using Encina.Testing.Pact;
using LanguageExt;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using static LanguageExt.Prelude;

namespace Encina.UnitTests.Core;

/// <summary>
/// Runs every <c>EncinaErrors.Create</c> producer of Caching, DomainModeling, GuardClauses, Messaging.Encryption,
/// Testing.Fakes and Testing.Pact and reads the declared category and the HTTP status back (#3737, ADR-062).
/// Rows marked "held" keep today's category (Internal, 500) until the follow-up named in the register: D15 and D17
/// wait for the split of their mixed-cause codes, D23 for #4738. A held row changing is a visible one-line edit here.
/// </summary>
[Trait("Category", "Unit")]
public sealed class MiscErrorCategoryTests
{
    private sealed record Row(string Name, EncinaError Error, string Code, ErrorCategory Category, int Status);

    private static Row R(string name, EncinaError error, string code, ErrorCategory category, int status) =>
        new(name, error, code, category, status);

    private sealed class Widget
    {
    }

    private sealed class DefaultMergeResolver : MergeResolver<Widget>
    {
    }

    private sealed record WidgetQuery(string Data) : IRequest<string>;

    private sealed record IdemCommand(string Data) : IRequest<string>, IDistributedIdempotentRequest;

    private sealed class FailingContent : HttpContent
    {
        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) =>
            throw new HttpRequestException("network broke");

        protected override bool TryComputeLength(out long length)
        {
            length = -1;
            return false;
        }
    }

    private static IRequestContext CreateContext(string? idempotencyKey)
    {
        var context = Substitute.For<IRequestContext>();
        context.IdempotencyKey.Returns(idempotencyKey);
        context.TenantId.Returns("tenant-1");
        context.CorrelationId.Returns("corr-1");
        return context;
    }

    private static async Task<EncinaError> IdempotencyErrorAsync(string? key, IdempotencyEntry<string>? cached)
    {
        var cache = Substitute.For<ICacheProvider>();
        cache.GetAsync<IdempotencyEntry<string>>(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(cached);
        var options = new CachingOptions { EnableDistributedIdempotency = true, ThrowOnCacheErrors = false };
        var behavior = new DistributedIdempotencyPipelineBehavior<IdemCommand, string>(
            cache, Options.Create(options), NullLogger<DistributedIdempotencyPipelineBehavior<IdemCommand, string>>.Instance);

        var result = await behavior.Handle(
            new IdemCommand("x"),
            CreateContext(key),
            () => ValueTask.FromResult(Right<EncinaError, string>("ok")),
            CancellationToken.None);

        return result.Match<EncinaError>(_ => throw new InvalidOperationException("expected an error"), e => e);
    }

    private static async Task<EncinaError> PactErrorAsync<TResponse>(HttpResponseMessage response)
    {
        var result = await response.ReadAsEitherAsync<TResponse>();
        return result.Match<EncinaError>(_ => throw new InvalidOperationException("expected an error"), e => e);
    }

    private static Task<EncinaError> PactErrorAsync(HttpResponseMessage response) => PactErrorAsync<string>(response);

    // An interface cannot be deserialized, so System.Text.Json throws NotSupportedException (not JsonException).
    private static async Task<EncinaError> PactNotSupportedErrorAsync()
    {
        using var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{}", Encoding.UTF8, "application/json") };
        return await PactErrorAsync<IDisposable>(response);
    }

    private static EncinaError GuardError(bool ok, EncinaError? error) =>
        ok ? throw new InvalidOperationException("guard unexpectedly passed") : error!;

    private static async Task<List<Row>> BuildRowsAsync()
    {
        var rows = new List<Row>();
        var ex = new InvalidOperationException("boom");
        var info = new ConcurrencyConflictInfo<Widget>(new Widget(), new Widget(), new Widget());

        // Caching
        rows.Add(R("Idempotency.MissingKey", await IdempotencyErrorAsync(null, null), "idempotency.missing_key", ErrorCategory.InvalidRequest, 400));
        rows.Add(R("Idempotency.InProgress", await IdempotencyErrorAsync("k", new IdempotencyEntry<string> { IsSuccess = false }), "idempotency.in_progress", ErrorCategory.Conflict, 409));

        // DomainModeling: domain event dispatch and merge
        rows.Add(R("DomainEventDispatch.NoErrors", DomainEventDispatchErrors.CreateAggregateError([]), "DOMAIN_EVENT_DISPATCH_FAILED", ErrorCategory.Internal, 500));
        rows.Add(R("DomainEventDispatch.Aggregate", DomainEventDispatchErrors.CreateAggregateError([EncinaErrors.Create("a.b", ErrorCategory.Internal, "1"), EncinaErrors.Create("a.c", ErrorCategory.Internal, "2")]), "DOMAIN_EVENT_DISPATCH_FAILED", ErrorCategory.Internal, 500));
        var merge = await new DefaultMergeResolver().ResolveAsync(new Widget(), new Widget(), new Widget());
        rows.Add(R("MergeResolver.NotImplemented", merge.Match<EncinaError>(_ => throw new InvalidOperationException("expected an error"), e => e), "Repository.MergeNotImplemented", ErrorCategory.Internal, 500));

        // DomainModeling: RepositoryErrors
        rows.Add(R("Repository.TenantRequired", RepositoryErrors.TenantRequired<Widget>("Add"), "Repository.TenantRequired", ErrorCategory.InvalidRequest, 400));
        rows.Add(R("Repository.NotFound (id)", RepositoryErrors.NotFound<Widget, int>(1), "Repository.NotFound", ErrorCategory.NotFound, 404));
        rows.Add(R("Repository.NotFound (criteria)", RepositoryErrors.NotFound<Widget>("c"), "Repository.NotFound", ErrorCategory.NotFound, 404));
        rows.Add(R("Repository.ConcurrencyConflict (id)", RepositoryErrors.ConcurrencyConflict<Widget, int>(1), "Repository.ConcurrencyConflict", ErrorCategory.Conflict, 409));
        rows.Add(R("Repository.ConcurrencyConflict (type)", RepositoryErrors.ConcurrencyConflict<Widget>(), "Repository.ConcurrencyConflict", ErrorCategory.Conflict, 409));
        rows.Add(R("Repository.ConcurrencyConflict (info)", RepositoryErrors.ConcurrencyConflict(info), "Repository.ConcurrencyConflict", ErrorCategory.Conflict, 409));
        rows.Add(R("Repository.ValidationFailed", RepositoryErrors.ValidationFailed<Widget>("bad"), "Repository.ValidationFailed", ErrorCategory.Validation, 400));
        rows.Add(R("Repository.PersistenceError", RepositoryErrors.PersistenceError<Widget>("Insert", ex), "Repository.PersistenceError", ErrorCategory.Internal, 500));
        rows.Add(R("Repository.PersistenceError (id)", RepositoryErrors.PersistenceError<Widget, int>(1, "Insert", ex), "Repository.PersistenceError", ErrorCategory.Internal, 500));
        rows.Add(R("Repository.AlreadyExists (id)", RepositoryErrors.AlreadyExists<Widget, int>(1), "Repository.AlreadyExists", ErrorCategory.AlreadyExists, 409));
        rows.Add(R("Repository.AlreadyExists (reason)", RepositoryErrors.AlreadyExists<Widget>("r"), "Repository.AlreadyExists", ErrorCategory.AlreadyExists, 409));
        rows.Add(R("Repository.InvalidOperation (held D15)", RepositoryErrors.InvalidOperation<Widget>("op", "r"), "Repository.InvalidOperation", ErrorCategory.Internal, 500));
        rows.Add(R("Repository.BulkInsertFailed (exception)", RepositoryErrors.BulkInsertFailed<Widget>(2, ex, 1), "Repository.BulkInsertFailed", ErrorCategory.Internal, 500));
        rows.Add(R("Repository.BulkInsertFailed (reason)", RepositoryErrors.BulkInsertFailed<Widget>("r"), "Repository.BulkInsertFailed", ErrorCategory.Internal, 500));
        rows.Add(R("Repository.BulkUpdateFailed (exception)", RepositoryErrors.BulkUpdateFailed<Widget>(2, ex, 1), "Repository.BulkUpdateFailed", ErrorCategory.Internal, 500));
        rows.Add(R("Repository.BulkUpdateFailed (reason)", RepositoryErrors.BulkUpdateFailed<Widget>("r"), "Repository.BulkUpdateFailed", ErrorCategory.Internal, 500));
        rows.Add(R("Repository.BulkDeleteFailed (exception)", RepositoryErrors.BulkDeleteFailed<Widget>(2, ex, 1), "Repository.BulkDeleteFailed", ErrorCategory.Internal, 500));
        rows.Add(R("Repository.BulkDeleteFailed (reason)", RepositoryErrors.BulkDeleteFailed<Widget>("r"), "Repository.BulkDeleteFailed", ErrorCategory.Internal, 500));
        rows.Add(R("Repository.BulkMergeFailed (exception)", RepositoryErrors.BulkMergeFailed<Widget>(2, ex, 1), "Repository.BulkMergeFailed", ErrorCategory.Internal, 500));
        rows.Add(R("Repository.BulkMergeFailed (reason)", RepositoryErrors.BulkMergeFailed<Widget>("r"), "Repository.BulkMergeFailed", ErrorCategory.Internal, 500));
        rows.Add(R("Repository.BulkReadFailed (exception)", RepositoryErrors.BulkReadFailed<Widget>(2, ex), "Repository.BulkReadFailed", ErrorCategory.Internal, 500));
        rows.Add(R("Repository.BulkReadFailed (reason)", RepositoryErrors.BulkReadFailed<Widget>("r"), "Repository.BulkReadFailed", ErrorCategory.Internal, 500));
        rows.Add(R("Repository.EntityNotTracked", RepositoryErrors.EntityNotTracked<Widget>(), "Repository.EntityNotTracked", ErrorCategory.Internal, 500));
        rows.Add(R("Repository.EntityNotTracked (id)", RepositoryErrors.EntityNotTracked<Widget, int>(1), "Repository.EntityNotTracked", ErrorCategory.Internal, 500));
        rows.Add(R("Repository.UpdateFailed", RepositoryErrors.UpdateFailed<Widget>("r", ex), "Repository.UpdateFailed", ErrorCategory.Internal, 500));
        rows.Add(R("Repository.UpdateFailed (id)", RepositoryErrors.UpdateFailed<Widget, int>(1, "r", ex), "Repository.UpdateFailed", ErrorCategory.Internal, 500));
        rows.Add(R("Repository.OperationNotSupported", RepositoryErrors.OperationNotSupported<Widget>("op"), "Repository.OperationNotSupported", ErrorCategory.Internal, 500));
        rows.Add(R("Repository.OperationNotSupported (reason)", RepositoryErrors.OperationNotSupported<Widget>("op", "r"), "Repository.OperationNotSupported", ErrorCategory.Internal, 500));

        // DomainModeling: UnitOfWorkErrors
        rows.Add(R("UnitOfWork.TransactionAlreadyActive", UnitOfWorkErrors.TransactionAlreadyActive(), "UnitOfWork.TransactionAlreadyActive", ErrorCategory.Internal, 500));
        rows.Add(R("UnitOfWork.NoActiveTransaction", UnitOfWorkErrors.NoActiveTransaction(), "UnitOfWork.NoActiveTransaction", ErrorCategory.Internal, 500));
        rows.Add(R("UnitOfWork.SaveChangesFailed (held D17)", UnitOfWorkErrors.SaveChangesFailed(ex), "UnitOfWork.SaveChangesFailed", ErrorCategory.Internal, 500));
        rows.Add(R("UnitOfWork.SaveChangesFailed (concurrency, held D17)", UnitOfWorkErrors.SaveChangesFailed(ex, ["Widget"]), "UnitOfWork.SaveChangesFailed", ErrorCategory.Internal, 500));
        rows.Add(R("UnitOfWork.SaveChangesFailed (details, held D17)", UnitOfWorkErrors.SaveChangesFailed(ex, ["Widget"], new Dictionary<string, object?> { ["k"] = 1 }), "UnitOfWork.SaveChangesFailed", ErrorCategory.Internal, 500));
        rows.Add(R("UnitOfWork.CommitFailed", UnitOfWorkErrors.CommitFailed(ex), "UnitOfWork.CommitFailed", ErrorCategory.Internal, 500));
        rows.Add(R("UnitOfWork.TransactionStartFailed", UnitOfWorkErrors.TransactionStartFailed(ex), "UnitOfWork.TransactionStartFailed", ErrorCategory.Internal, 500));

        // GuardClauses: one call per TryValidate*
        const string guard = "Encina.guard.validation_failed";
        rows.Add(R("Guards.NotNull", GuardError(Guards.TryValidateNotNull<string>(null, "p", out var e1), e1), guard, ErrorCategory.Validation, 400));
        rows.Add(R("Guards.NotEmpty (string)", GuardError(Guards.TryValidateNotEmpty("", "p", out var e2), e2), guard, ErrorCategory.Validation, 400));
        rows.Add(R("Guards.NotWhiteSpace", GuardError(Guards.TryValidateNotWhiteSpace(" ", "p", out var e3), e3), guard, ErrorCategory.Validation, 400));
        rows.Add(R("Guards.NotEmpty (collection)", GuardError(Guards.TryValidateNotEmpty<int>([], "p", out var e4), e4), guard, ErrorCategory.Validation, 400));
        rows.Add(R("Guards.Positive", GuardError(Guards.TryValidatePositive(0, "p", out var e5), e5), guard, ErrorCategory.Validation, 400));
        rows.Add(R("Guards.Negative", GuardError(Guards.TryValidateNegative(1, "p", out var e6), e6), guard, ErrorCategory.Validation, 400));
        rows.Add(R("Guards.InRange", GuardError(Guards.TryValidateInRange(5, "p", 1, 3, out var e7), e7), guard, ErrorCategory.Validation, 400));
        rows.Add(R("Guards.Email", GuardError(Guards.TryValidateEmail("nope", "p", out var e8), e8), guard, ErrorCategory.Validation, 400));
        rows.Add(R("Guards.Url", GuardError(Guards.TryValidateUrl("nope", "p", out var e9), e9), guard, ErrorCategory.Validation, 400));
        rows.Add(R("Guards.NotEmpty (guid)", GuardError(Guards.TryValidateNotEmpty(Guid.Empty, "p", out var e10), e10), guard, ErrorCategory.Validation, 400));
        rows.Add(R("Guards.Condition", GuardError(Guards.TryValidate(false, "p", out var e11), e11), guard, ErrorCategory.Validation, 400));
        rows.Add(R("Guards.Pattern", GuardError(Guards.TryValidatePattern("abc", "p", "^[0-9]+$", out var e12), e12), guard, ErrorCategory.Validation, 400));

        // Messaging.Encryption
        rows.Add(R("MsgEncryption.EncryptionFailed", MessageEncryptionErrors.EncryptionFailed("T", ex), "msg_encryption.encryption_failed", ErrorCategory.Internal, 500));
        rows.Add(R("MsgEncryption.DecryptionFailed", MessageEncryptionErrors.DecryptionFailed("T", "k", ex), "msg_encryption.decryption_failed", ErrorCategory.Internal, 500));
        rows.Add(R("MsgEncryption.KeyNotFound", MessageEncryptionErrors.KeyNotFound("k"), "msg_encryption.key_not_found", ErrorCategory.Internal, 500));
        rows.Add(R("MsgEncryption.InvalidPayload", MessageEncryptionErrors.InvalidPayload("r"), "msg_encryption.invalid_payload", ErrorCategory.Internal, 500));
        rows.Add(R("MsgEncryption.UnsupportedVersion", MessageEncryptionErrors.UnsupportedVersion(9), "msg_encryption.unsupported_version", ErrorCategory.Internal, 500));
        rows.Add(R("MsgEncryption.TenantKeyResolutionFailed", MessageEncryptionErrors.TenantKeyResolutionFailed("t", ex), "msg_encryption.tenant_key_resolution_failed", ErrorCategory.Internal, 500));
        rows.Add(R("MsgEncryption.SerializationFailed", MessageEncryptionErrors.SerializationFailed("T", ex), "msg_encryption.serialization_failed", ErrorCategory.Internal, 500));
        rows.Add(R("MsgEncryption.DeserializationFailed", MessageEncryptionErrors.DeserializationFailed("T", ex), "msg_encryption.deserialization_failed", ErrorCategory.Internal, 500));
        rows.Add(R("MsgEncryption.ProviderUnavailable (held D23)", MessageEncryptionErrors.ProviderUnavailable("r", ex), "msg_encryption.provider_unavailable", ErrorCategory.Internal, 500));

        // Testing.Fakes
        var fake = new FakeEncina();
        var fakeResult = await fake.Send(new WidgetQuery("x"));
        rows.Add(R("FakeEncina.HandlerMissing", fakeResult.Match<EncinaError>(_ => throw new InvalidOperationException("expected an error"), e => e), EncinaErrorCodes.HandlerMissing, ErrorCategory.Internal, 500));

        // Testing.Pact
        using var noContent = new HttpResponseMessage(HttpStatusCode.NoContent);
        rows.Add(R("Pact.NoContent", await PactErrorAsync(noContent), "pact.deserialization", ErrorCategory.Internal, 500));
        using var nullBody = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("null", Encoding.UTF8, "application/json") };
        rows.Add(R("Pact.NullBody", await PactErrorAsync(nullBody), "pact.deserialization", ErrorCategory.Internal, 500));
        using var badJson = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{{{", Encoding.UTF8, "application/json") };
        rows.Add(R("Pact.JsonException", await PactErrorAsync(badJson), "pact.deserialization", ErrorCategory.Internal, 500));
        rows.Add(R("Pact.NotSupported", await PactNotSupportedErrorAsync(), "pact.deserialization", ErrorCategory.Internal, 500));
        using var network = new HttpResponseMessage(HttpStatusCode.OK) { Content = new FailingContent() };
        network.Content.Headers.ContentType = new("application/json");
        rows.Add(R("Pact.Network", await PactErrorAsync(network), "pact.network", ErrorCategory.Internal, 500));
        using var remoteError = new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("""{"errorCode":"orders.not_found","errorMessage":"m"}""", Encoding.UTF8, "application/json") };
        rows.Add(R("Pact.RemoteCode", await PactErrorAsync(remoteError), "orders.not_found", ErrorCategory.Internal, 500));
        using var unknownError = new HttpResponseMessage(HttpStatusCode.InternalServerError) { Content = new StringContent("null", Encoding.UTF8, "application/json") };
        rows.Add(R("Pact.UnknownError", await PactErrorAsync(unknownError), "pact.error", ErrorCategory.Internal, 500));

        return rows;
    }

    [Fact]
    public async Task EveryProducer_DeclaresTheDecidedCodeCategoryAndStatus()
    {
        var mismatches = new List<string>();

        foreach (var row in await BuildRowsAsync())
        {
            var code = row.Error.GetCode().IfNone("<none>");
            var category = row.Error.GetCategory();
            var status = ErrorCategoryHttp.GetStatusCode(row.Error);

            if (code != row.Code || category != row.Category || status != row.Status)
            {
                mismatches.Add($"{row.Name}: code {code} category {category} status {status}, expected {row.Code} {row.Category} {row.Status}");
            }
        }

        mismatches.ShouldBeEmpty(string.Join(Environment.NewLine, mismatches));
    }

    [Fact]
    public async Task PactNotSupportedRow_ReachesTheNotSupportedCatch()
    {
        var error = await PactNotSupportedErrorAsync();

        error.Message.ShouldStartWith("Unsupported content type:");
    }

    [Fact]
    public async Task HeldCodes_StayInternalUntilTheirDecisionLands()
    {
        var held = (await BuildRowsAsync()).Where(r => r.Name.Contains("held", StringComparison.Ordinal)).ToList();

        held.Count.ShouldBe(5);
        // Read back from the produced error, not from the row's expected values.
        foreach (var row in held)
        {
            row.Error.GetCategory().ShouldBe(ErrorCategory.Internal, row.Name);
            ErrorCategoryHttp.GetStatusCode(row.Error).ShouldBe(500, row.Name);
        }
    }
}
