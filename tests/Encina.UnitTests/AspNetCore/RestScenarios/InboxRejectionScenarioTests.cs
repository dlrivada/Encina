using Encina.Messaging;
using Encina.Messaging.Inbox;
using Encina.Testing.Fakes.Factories;
using Encina.Testing.Fakes.Models;
using Encina.Testing.Fakes.Stores;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Hosting;

namespace Encina.UnitTests.AspNetCore.RestScenarios;

/// <summary>
/// The inbox answers over HTTP: a request without a message id is refused with the status of its category, and
/// a replayed message id answers the first response without running the handler again (#5885).
/// </summary>
/// <remarks>
/// The behavior and the orchestrator are registered by the real messaging registration; only the storage is the
/// in-memory <see cref="FakeInboxStore"/>.
/// </remarks>
public sealed class InboxRejectionScenarioTests
{
    private const string IdempotencyHeader = "X-Idempotency-Key";

    public sealed record PlaceOrderCommand(bool Exists) : ICommand<int>, IIdempotentRequest;

    public sealed class OrderCounter
    {
        private int _count;

        public int Count => Volatile.Read(ref _count);

        public int Next() => Interlocked.Increment(ref _count);
    }

    public sealed class PlaceOrderHandler(OrderCounter counter) : IRequestHandler<PlaceOrderCommand, int>
    {
        public Task<Either<EncinaError, int>> Handle(PlaceOrderCommand request, CancellationToken cancellationToken)
        {
            var number = counter.Next();
            return Task.FromResult<Either<EncinaError, int>>(request.Exists
                ? number
                : EncinaErrors.Create("orders.not_found", ErrorCategory.NotFound, "Order not found."));
        }
    }

    private sealed class InboxMessageFactory : IInboxMessageFactory
    {
        public IInboxMessage Create(
            string messageId, string requestType, DateTime receivedAtUtc, DateTime expiresAtUtc, InboxMetadata? metadata) =>
            new FakeInboxMessage
            {
                MessageId = messageId,
                RequestType = requestType,
                ReceivedAtUtc = receivedAtUtc,
                ExpiresAtUtc = expiresAtUtc
            };
    }

    // The outbox processor the generic registration names; the outbox is off, so it is never registered.
    private sealed class UnusedOutboxProcessor : BackgroundService
    {
        protected override Task ExecuteAsync(CancellationToken stoppingToken) => Task.CompletedTask;
    }

    private static Task<WebApplication> StartAsync(OrderCounter counter) => RestScenarioHost.StartAsync(
        services =>
        {
            var configuration = new MessagingConfiguration { UseInbox = true };
            configuration.InboxOptions.EnableAutomaticPurge = false;
            services.AddMessagingServicesCore<FakeOutboxStore, FakeOutboxMessageFactory, FakeInboxStore, InboxMessageFactory, UnusedOutboxProcessor>(
                configuration);
            // One store for the whole host: the generic registration is scoped, and a replay needs the first row.
            services.AddSingleton<IInboxStore>(sp => new FakeInboxStore(sp.GetRequiredService<TimeProvider>()));
            services.AddSingleton(counter);
            services.AddScoped<IRequestHandler<PlaceOrderCommand, int>, PlaceOrderHandler>();
        },
        app => app.MapPost("/orders", async (PlaceOrderCommand command, IEncina encina, HttpContext httpContext) =>
            (await encina.Send(command, httpContext.RequestAborted)).ToRestResult(httpContext)));

    [Fact]
    public async Task ARequestWithoutAMessageId_AnswersTheStatusOfItsCategory_AndTheHandlerNeverRuns()
    {
        var counter = new OrderCounter();
        await using var app = await StartAsync(counter);

        var response = await app.PostAsync("/orders", new { exists = true });

        response.Status.ShouldBe(ErrorCategoryHttp.GetStatusCode(ErrorCategory.InvalidRequest));
        response.Status.ShouldBe(StatusCodes.Status400BadRequest);
        response.ErrorCode.ShouldBe(InboxErrorCodes.MissingMessageId);
        counter.Count.ShouldBe(0);
    }

    [Fact]
    public async Task AReplayedMessageId_AnswersTheFirstSuccessfulResponse()
    {
        var counter = new OrderCounter();
        await using var app = await StartAsync(counter);

        var first = await app.PostAsync("/orders", new { exists = true }, (IdempotencyHeader, "order-1"));
        var replay = await app.PostAsync("/orders", new { exists = true }, (IdempotencyHeader, "order-1"));

        first.Status.ShouldBe(StatusCodes.Status200OK);
        replay.Status.ShouldBe(first.Status);
        replay.Body.ShouldBe(first.Body);
        counter.Count.ShouldBe(1);
    }

    [Fact]
    public async Task AReplayedMessageId_AnswersTheStatusOfTheFirstRejection()
    {
        var counter = new OrderCounter();
        await using var app = await StartAsync(counter);

        var first = await app.PostAsync("/orders", new { exists = false }, (IdempotencyHeader, "order-2"));
        var replay = await app.PostAsync("/orders", new { exists = false }, (IdempotencyHeader, "order-2"));

        first.Status.ShouldBe(StatusCodes.Status404NotFound);
        first.ErrorCode.ShouldBe("orders.not_found");
        replay.Status.ShouldBe(first.Status);
        // A cached rejection is replayed under the inbox's own code, with the original category (#4247).
        replay.ErrorCode.ShouldBe(InboxErrorCodes.CachedError);
        counter.Count.ShouldBe(1);
    }
}
