# Encina.AzureFunctions

Azure Functions integration for Encina with Railway Oriented Programming support.

## Features

- ✅ HTTP Trigger integration with automatic result-to-response conversion
- ✅ Queue Trigger support for message processing
- ✅ Timer Trigger support for scheduled operations
- ✅ Request context enrichment (correlation ID; the user ID is read with `GetUserId(req, options)` and the tenant with `ResolveTenantId`)
- ✅ RFC 7807 Problem Details for error responses
- ✅ Health check for monitoring
- ✅ Middleware for request context propagation

## Installation

```bash
dotnet add package Encina.AzureFunctions
```

## Quick Start

### 1. Configure Services

```csharp
var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults(builder =>
    {
        builder.UseEncinaMiddleware();
    })
    .ConfigureServices(services =>
    {
        services.AddEncina(typeof(Program).Assembly);
        services.AddEncinaAzureFunctions();
    })
    .Build();

await host.RunAsync();
```

### 2. Create HTTP Trigger Functions

```csharp
public class OrderFunctions
{
    private readonly IEncina _encina;

    public OrderFunctions(IEncina encina) => _encina = encina;

    [Function("CreateOrder")]
    public async Task<HttpResponseData> CreateOrder(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "orders")]
        HttpRequestData req)
    {
        var command = await req.ReadFromJsonAsync<CreateOrder>();
        var result = await _encina.Send(command!);

        return await result.ToCreatedResponse(req, order => $"/orders/{order.Id}");
    }

    [Function("GetOrder")]
    public async Task<HttpResponseData> GetOrder(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "orders/{id}")]
        HttpRequestData req,
        Guid id)
    {
        var query = new GetOrderById(id);
        var result = await _encina.Send(query);

        return await result.ToHttpResponseData(req);
    }

    [Function("DeleteOrder")]
    public async Task<HttpResponseData> DeleteOrder(
        [HttpTrigger(AuthorizationLevel.Function, "delete", Route = "orders/{id}")]
        HttpRequestData req,
        Guid id)
    {
        var command = new DeleteOrder(id);
        var result = await _encina.Send(command);

        return await result.ToNoContentResponse(req);
    }
}
```

### 3. Create Queue Trigger Functions

```csharp
public class PaymentFunctions
{
    private readonly IEncina _encina;

    public PaymentFunctions(IEncina encina) => _encina = encina;

    [Function("ProcessPayment")]
    public async Task ProcessPayment(
        [QueueTrigger("payments")] ProcessPaymentCommand command,
        FunctionContext context)
    {
        var correlationId = context.GetCorrelationId();

        var result = await _encina.Send(command);

        result.Match(
            Right: _ => { /* Success */ },
            Left: error => throw new InvalidOperationException(error.Message)
        );
    }
}
```

### 4. Create Timer Trigger Functions

```csharp
public class MaintenanceFunctions
{
    private readonly IEncina _encina;

    public MaintenanceFunctions(IEncina encina) => _encina = encina;

    [Function("CleanupExpiredSessions")]
    public async Task CleanupExpiredSessions(
        [TimerTrigger("0 0 * * * *")] TimerInfo timer,
        FunctionContext context)
    {
        var command = new CleanupExpiredSessions();
        var result = await _encina.Send(command);

        result.Match(
            Right: count => Console.WriteLine($"Cleaned up {count} sessions"),
            Left: error => Console.WriteLine($"Cleanup failed: {error.Message}")
        );
    }
}
```

## Configuration

```csharp
services.AddEncinaAzureFunctions(options =>
{
    // Request context enrichment
    options.EnableRequestContextEnrichment = true;

    // Custom header names
    options.CorrelationIdHeader = "X-Request-ID";
    options.TenantIdHeader = "X-Tenant-ID";

    // The header is ignored unless this is true (default: false). Enable it only when a
    // trusted gateway is the only party that can set it; it never overrides a verified claim.
    options.TrustTenantIdHeader = false;

    // Claims configuration
    options.UserIdClaimType = "sub";
    options.TenantIdClaimType = "tid";

    // Error responses (production-safe by default)
    options.IncludeExceptionDetailsInResponse = false;

    // Health check configuration
    options.ProviderHealthCheck.Enabled = true;
    options.ProviderHealthCheck.Name = "azure-functions";
    options.ProviderHealthCheck.Tags = ["encina", "serverless", "ready"];
});
```

## HTTP Response Extensions

### ToHttpResponseData

Converts `Either<EncinaError, T>` to an HTTP response:

```csharp
var result = await _encina.Send(query);
return await result.ToHttpResponseData(req);
```

### ToCreatedResponse

Creates a 201 Created response with Location header:

```csharp
var result = await _encina.Send(command);
return await result.ToCreatedResponse(req, order => $"/orders/{order.Id}");
```

### ToNoContentResponse

Creates a 204 No Content response for void operations:

```csharp
var result = await _encina.Send(deleteCommand);
return await result.ToNoContentResponse(req);
```

### ToProblemDetailsResponse

Converts errors to RFC 7807 Problem Details:

```csharp
if (result.IsLeft)
{
    var error = result.LeftToSeq().First();
    return await error.ToProblemDetailsResponse(req);
}
```

## Error category to HTTP status mapping

The host does not parse error code text. The status comes from the error's `ErrorCategory` ([ADR-062](../../docs/architecture/adr/062-error-category-contract.md)) through the core `ErrorCategoryHttp` table, and an explicit `statusCode` or `errorStatusCode` argument overrides it. The `title` of the problem body is the reason phrase of the status written. An error created without a category is read with the transitional legacy inference and, when nothing matches, answers 500.

| ErrorCategory | HTTP status |
| --- | --- |
| `Internal` | 500 Internal Server Error |
| `Validation` | 400 Bad Request |
| `InvalidRequest` | 400 Bad Request |
| `Unauthenticated` | 401 Unauthorized |
| `Forbidden` | 403 Forbidden |
| `NotFound` | 404 Not Found |
| `Conflict` | 409 Conflict |
| `AlreadyExists` | 409 Conflict |
| `FailedPrecondition` | 400 Bad Request (provisional) |
| `RateLimited` | 429 Too Many Requests |
| `Unavailable` | 503 Service Unavailable |
| `Timeout` | 504 Gateway Timeout |
| `UpstreamFailure` | 502 Bad Gateway |
| `Cancelled` | 499 Client Closed Request |

A 401 response carries `WWW-Authenticate` (`Bearer` unless the error's details hold `encina.authenticate_challenge`), and a 429 or 503 response carries `Retry-After` in seconds when the details hold `encina.retry_after` (`EncinaErrorMetadataKeys.RetryAfter`).

Durable activity results carry the category across the Durable boundary in `ActivityResult<T>.ErrorCategory`. The tenancy errors `tenancy.invalid_tenant_claim` and `tenancy.tenant_mismatch` are `Forbidden` (403), `durable.event_timeout` is `Timeout` (504) and `durable.event_cancelled` is `Cancelled` (499).

## Context Extraction

Access context information from function context:

```csharp
public async Task MyFunction(FunctionContext context)
{
    var correlationId = context.GetCorrelationId();
    var userId = context.GetUserId();
    var invocationId = context.GetInvocationId();
}
```

The tenant is never stored on the function context. An HTTP-triggered function resolves it from the request. The claim named by `TenantIdClaimType` wins; a different `TenantIdHeader` value yields a `Left` with the code `tenancy.tenant_mismatch` (`FunctionContextExtensions.TenantMismatchErrorCode`); with no claim, the header is used only when `TrustTenantIdHeader` is `true` (each use logs a Warning), otherwise it is ignored.

`ResolveTenantId` and `context.GetUserId(req, options)` read claims only from identities with `IsAuthenticated == true`. A `ClaimsIdentity` needs an authentication type to count: one built without it is not authenticated. A tenant claim on such an identity counts as no claim, so the header rule above applies: the header is the tenant only when `TrustTenantIdHeader` is `true`, otherwise it is ignored. A user ID claim on such an identity is also ignored, and `GetUserId` falls back to the function context items. The middleware does not put a user ID there, so both that fallback and `context.GetUserId()` normally return `null`.

```csharp
// req: HttpRequestData, options: EncinaAzureFunctionsOptions, logger: ILogger (injected)
// Either<EncinaError, Option<string>>: Left is a tenant mismatch, Right(None) means no tenant
var tenant = context.ResolveTenantId(req, options, logger);
```

## Middleware

The Encina middleware provides:

- **Automatic correlation ID extraction/generation**
- **User ID is not set by the middleware**: HTTP functions call `GetUserId(req, options)`, which reads authenticated identities only (see Context Extraction)
- **Tenant ID is not set by the middleware**: HTTP functions call `ResolveTenantId` (see Context Extraction)
- **Structured logging for function execution**

Enable it in your configuration:

```csharp
.ConfigureFunctionsWorkerDefaults(builder =>
{
    builder.UseEncinaMiddleware();
})
```

## Health Checks

The package registers an `IEncinaHealthCheck` that verifies configuration:

```csharp
public class HealthFunction
{
    private readonly IEnumerable<IEncinaHealthCheck> _healthChecks;

    public HealthFunction(IEnumerable<IEncinaHealthCheck> healthChecks)
    {
        _healthChecks = healthChecks;
    }

    [Function("Health")]
    public async Task<HttpResponseData> Health(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "health")]
        HttpRequestData req)
    {
        var results = new List<object>();

        foreach (var check in _healthChecks)
        {
            var result = await check.CheckHealthAsync();
            results.Add(new { check.Name, result.Status, result.Description });
        }

        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(results);
        return response;
    }
}
```

## Integration with Other Encina Packages

### With Encina.FluentValidation

```csharp
services.AddEncina(typeof(Program).Assembly);
services.AddEncinaFluentValidation(typeof(Program).Assembly);
services.AddEncinaAzureFunctions();
```

### With Encina.EntityFrameworkCore

```csharp
services.AddEncina(typeof(Program).Assembly);
services.AddDbContext<AppDbContext>();
services.AddEncinaEntityFrameworkCore<AppDbContext>(config =>
{
    config.UseOutbox = true;
});
services.AddEncinaAzureFunctions();
```

## Durable Functions Integration

The package provides integration with Azure Durable Functions for orchestration workflows, including Railway Oriented Programming support.

### Enable Durable Functions

```csharp
services.AddEncina(typeof(Program).Assembly);
services.AddEncinaAzureFunctions();
services.AddEncinaDurableFunctions(options =>
{
    options.DefaultMaxRetries = 3;
    options.DefaultFirstRetryInterval = TimeSpan.FromSeconds(5);
    options.DefaultBackoffCoefficient = 2.0;
});
```

### Orchestration with ROP Support

```csharp
[Function("OrderProcessingOrchestrator")]
public async Task<Either<EncinaError, OrderResult>> RunOrchestrator(
    [OrchestrationTrigger] TaskOrchestrationContext context)
{
    var orderId = context.GetInput<Guid>();

    // Call activities with Either result support
    var validationResult = await context.CallEncinaActivityWithResultAsync<Guid, OrderData>(
        "ValidateOrder",
        orderId);

    if (validationResult.IsLeft)
    {
        return validationResult.Match(Left: e => e, Right: _ => default!);
    }

    var orderData = validationResult.Match(Right: d => d, Left: _ => default!);

    // Continue with more activities...
    var paymentResult = await context.CallEncinaActivityWithResultAsync<OrderData, PaymentConfirmation>(
        "ProcessPayment",
        orderData);

    return paymentResult.Match(
        Right: payment => new OrderResult(orderId, payment.TransactionId),
        Left: error => error);
}
```

### Activity Functions with Either Results

```csharp
[Function("ValidateOrder")]
public async Task<ActivityResult<OrderData>> ValidateOrder(
    [ActivityTrigger] Guid orderId,
    IEncina encina)
{
    var query = new GetOrderById(orderId);
    var result = await encina.Send(query);

    // Convert Either to serializable ActivityResult
    return result.ToActivityResult();
}
```

### Saga Pattern with Compensation

Build distributed sagas with automatic compensation on failure:

```csharp
[Function("OrderFulfillmentOrchestrator")]
public async Task<Either<DurableSagaError, FulfillmentResult>> RunSaga(
    [OrchestrationTrigger] TaskOrchestrationContext context)
{
    var orderData = context.GetInput<OrderData>();

    // Configuration — Build() returns Either<EncinaError, DurableSaga<TData>>.
    // Invalid saga definition is a programmer error, so fail fast.
    var saga = DurableSagaBuilder.Create<OrderData>()
        .WithDefaultRetryOptions(TaskOptions.FromRetryPolicy(new RetryPolicy(3, TimeSpan.FromSeconds(1))))
        .Step("ReserveInventory")
            .Execute("ReserveInventoryActivity")
            .Compensate("ReleaseInventoryActivity")
        .Step("ProcessPayment")
            .Execute("ProcessPaymentActivity")
            .Compensate("RefundPaymentActivity")
        .Step("ShipOrder")
            .Execute("ShipOrderActivity")
            .Compensate("CancelShipmentActivity")
        .Build()
        .Match(
            Right: s => s,
            Left: error => throw new InvalidOperationException(error.Message));

    return await saga.ExecuteAsync(context, orderData);
}
```

### Fan-Out/Fan-In Pattern

Execute activities in parallel with result aggregation. A fan-out activity returns `ActivityResult<T>` (call `ToActivityResult()` on its `Either`), and `FanOutAsync`, `FanOutAllAsync`, `FanOutFirstSuccessAsync` and both `FanOutMultipleAsync` overloads unwrap it. A failure the activity reports keeps its error code. An activity that throws, or that returns a plain value instead of an `ActivityResult<T>`, becomes a `Left` with the code `durable.activity_failed`.

```csharp
[Function("ProcessItemActivity")]
public async Task<ActivityResult<ProcessedItem>> ProcessItem(
    [ActivityTrigger] ItemToProcess item,
    IEncina encina)
{
    var result = await encina.Send(new ProcessItemCommand(item));
    return result.ToActivityResult();
}

[Function("BatchProcessingOrchestrator")]
public async Task<IReadOnlyList<Either<EncinaError, ProcessedItem>>> RunBatchProcessing(
    [OrchestrationTrigger] TaskOrchestrationContext context)
{
    var items = context.GetInput<List<ItemToProcess>>();

    // Process all items in parallel; one Either per input, in input order
    var results = await context.FanOutAsync<ItemToProcess, ProcessedItem>(
        "ProcessItemActivity",
        items);

    return results;
}

// Or require all to succeed
var allSuccessResult = await context.FanOutAllAsync<ItemToProcess, ProcessedItem>(
    "ProcessItemActivity",
    items);

// Or get the first success to complete
var firstSuccess = await context.FanOutFirstSuccessAsync<ItemToProcess, ProcessedItem>(
    "ProcessItemActivity",
    items);
```

#### Activities that return plain values

To fan out an activity that returns a plain value, run it yourself: call `CallEncinaActivityAsync` once per input, wait with `Task.WhenAll`, and split the results with `Partition`.

#### All-or-nothing: `FanOutAllAsync`

`FanOutAllAsync` returns `Right` with the values in input order, or one aggregate error even when a single activity failed. The error has the code `durable.fanout_failed`, a fixed message, and these details (read them with `GetDetails()`):

| Key | Type | Meaning |
| --- | --- | --- |
| `total` | `int` | Number of activities started |
| `failedCount` | `int` | Number of activities that failed |
| `failures` | list of entries | One entry per failure, ordered by input position; each has `index` (`int`, the input position) and `code` (`string`, the failure's error code) |

Messages are never included.

```csharp
var result = await context.FanOutAllAsync<ItemToProcess, ProcessedItem>(
    "ProcessItemActivity",
    items);

result.IfLeft(error =>
{
    var details = error.GetDetails();
    var total = (int)details["total"]!;
    var failedCount = (int)details["failedCount"]!;
    var failures = (IReadOnlyList<IReadOnlyDictionary<string, object?>>)details["failures"]!;

    foreach (var failure in failures)
    {
        var index = (int)failure["index"]!;
        var code = (string)failure["code"]!;
        // e.g. retry or report the input at position `index`
    }
});
```

#### First success: `FanOutFirstSuccessAsync`

`FanOutFirstSuccessAsync` waits with `Task.WhenAny` and returns the first `Right` to complete, which is the first by completion and not by input order. It ignores `Left` results until none remain; when every activity fails it returns the same `durable.fanout_failed` aggregate error described above. The activities still running when a success returns are not cancelled, so the orchestration completes only when they finish too. There is no first-success variant that cancels or waits out the remaining activities differently.

For an ordered choice, fan out and take the first `Right` in input order:

```csharp
var results = await context.FanOutAsync<ItemToProcess, ProcessedItem>(
    "ProcessItemActivity",
    items);

var first = results
    .Where(r => r.IsRight)
    .Select(r => r.Match(Right: value => value, Left: _ => default!))
    .FirstOrDefault();
```

### Durable Functions Configuration

```csharp
services.AddEncinaDurableFunctions(options =>
{
    // Retry defaults
    options.DefaultMaxRetries = 3;
    options.DefaultFirstRetryInterval = TimeSpan.FromSeconds(5);
    options.DefaultBackoffCoefficient = 2.0;
    options.DefaultMaxRetryInterval = TimeSpan.FromMinutes(5);

    // Saga configuration
    options.ContinueCompensationOnError = true;
    options.DefaultSagaTimeout = TimeSpan.FromHours(1);

    // Health check
    options.ProviderHealthCheck.Enabled = true;
    options.ProviderHealthCheck.Name = "durable-functions";
    options.ProviderHealthCheck.Tags = ["encina", "durable", "ready"];
});
```

## Performance

<!-- docref-table: bench:azure/* -->
<!-- /docref-table -->

*Auto-generated from benchmark data. See [methodology](../../docs/testing/performance-measurement-methodology.md).*

## Testing

Encina tests cloud features only locally, never against the real cloud. If you run this package in production, you do so under your own responsibility and risk.

The package is tested in process. The tests in `tests/Encina.IntegrationTests/Cloud/AzureFunctions` use concrete `Microsoft.Azure.Functions.Worker` types (a function context, HTTP request and response data, and a worker application builder) to drive `EncinaFunctionMiddleware`, `FunctionContextExtensions`, `HttpResponseDataExtensions`, the health check and `AddEncinaAzureFunctions` with a real `IEncina` pipeline.

The Durable Functions types that need no host (`ActivityResult`, `DurableFunctionsOptions`, `DurableServiceCollectionExtensions` and `DurableFunctionsHealthCheck`) are covered by in-process integration tests in `DurableFunctionsInProcessIntegrationTests.cs`.

The Durable engine, `DurableSagaBuilder`, `OrchestrationContextExtensions` and `FanOutFanInExtensions` are tested locally with the Durable Task in-process test host (`Microsoft.DurableTask.InProcessTestHost`, a preview package) in `Encina.IntegrationTests`. The Azure Functions host, its bindings and Azure Storage are not tested; a smoke test on a real local host is tracked in [#3252](https://github.com/dlrivada/Encina/issues/3252). Nothing is tested against the real cloud. The [justification](../../tests/Encina.IntegrationTests/Cloud/AzureFunctions/DurableFunctionsHost.md) gives the details; [#523](https://github.com/dlrivada/Encina/issues/523) is related.

## Best Practices

1. **Always use the middleware** for consistent context propagation
2. **Use appropriate response extensions** for each operation type
3. **Configure correlation headers** to match your infrastructure
4. **Disable exception details in production** for security
5. **Implement health check endpoints** for monitoring
6. **Use structured logging** through the ILogger interface
7. **Use ActivityResult<T>** for serializable Either results in activities
8. **Use DurableSagaBuilder** for workflows that need compensation

## Requirements

- .NET 10.0
- Azure Functions Worker SDK 2.0+
- Microsoft.Azure.Functions.Worker.Extensions.DurableTask (for Durable Functions)

## License

MIT
