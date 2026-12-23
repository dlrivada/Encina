---
title: "Examples"
layout: default
nav_exclude: true
---

# Examples

This page holds compilable code examples referenced from the CHANGELOG. Each example was built against the sources of the commit that introduced or last changed it.

## Scatter-Gather example (compilable)

This example shows a developer who already uses `Encina.Messaging` how to ask three suppliers for a price in parallel and keep the lowest one. It was compiled and run against `Encina.EntityFrameworkCore` (pre-1.0 API); the package that provides `IScatterGatherRunner` and `ScatterGatherBuilder` is `Encina.Messaging`.

Three things to notice:

- Every scatter handler returns `ValueTask<Either<EncinaError, decimal>>`; a success is a `Right`.
- The runner is not created by hand: `config.UseScatterGather = true` registers `IScatterGatherRunner` (scoped), and you resolve it from the container.
- `ExecuteAsync` returns an `Either<EncinaError, ScatterGatherResult<decimal>>`, so you unwrap it with `Match`.

```csharp
using Encina;
using Encina.EntityFrameworkCore;
using Encina.Messaging.ScatterGather;
using LanguageExt;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static LanguageExt.Prelude;

// The application's own DbContext (stands in for the real one).
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options);

public sealed record PriceRequest(string Sku);

public static class Suppliers
{
    public static async ValueTask<Either<EncinaError, decimal>> GetPriceFromA(PriceRequest req, CancellationToken ct)
    {
        await Task.Delay(10, ct);
        return Right<EncinaError, decimal>(10.5m);
    }

    public static async ValueTask<Either<EncinaError, decimal>> GetPriceFromB(PriceRequest req, CancellationToken ct)
    {
        await Task.Delay(20, ct);
        return Right<EncinaError, decimal>(9.99m);
    }

    public static async ValueTask<Either<EncinaError, decimal>> GetPriceFromC(PriceRequest req, CancellationToken ct)
    {
        await Task.Delay(15, ct);
        return Right<EncinaError, decimal>(11.0m);
    }
}

public static class ExampleRunner
{
    public static async Task RunAsync()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEncinaEntityFrameworkCore<AppDbContext>(config =>
        {
            config.UseScatterGather = true;
        });

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var runner = scope.ServiceProvider.GetRequiredService<IScatterGatherRunner>();

        var definition = ScatterGatherBuilder.Create<PriceRequest, decimal>("PriceAggregator")
            .ScatterTo("SupplierA", Suppliers.GetPriceFromA)
            .ScatterTo("SupplierB", Suppliers.GetPriceFromB)
            .ScatterTo("SupplierC", Suppliers.GetPriceFromC)
            .ExecuteInParallel()
            .GatherAll()
            .TakeMin(price => price) // lowest price wins
            .Build();

        var outcome = await runner.ExecuteAsync(definition, new PriceRequest("SKU123"));

        Console.WriteLine(outcome.Match(
            Right: result => $"Best price: {result.Response} from {result.ScatterResults.Count} suppliers",
            Left: error => $"Scatter-gather failed: {error.GetCode().IfNone("unknown")}"));
    }
}
```

The same registration works with the ADO.NET and Dapper packages, which call the same `Encina.Messaging` registration helper; see [the EF Core package README](https://github.com/dlrivada/Encina/blob/main/src/Encina.EntityFrameworkCore/README.md#recoverability-routing-slips-content-router-and-scatter-gather). The tests under `tests/Encina.UnitTests/Messaging/ScatterGather/` show the other gather strategies (first, quorum, partial failures).
