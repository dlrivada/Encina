# Implementation Plan: `Encina.gRPC` strong typing and streaming

> **Issue**: [#196](https://github.com/dlrivada/Encina/issues/196)
> **Type**: Feature
> **Complexity**: High (7 phases, 1 package plus an optional generator, about 60 files)
> **Estimated Scope**: about 1,500-2,200 lines of production code and 2,000-2,800 lines of tests
> **Status**: **Blocked by the open spike [#3400](https://github.com/dlrivada/Encina/issues/3400)**. No phase starts until Dilemma 1 is answered, and the phases exist only if it builds the full package.

## Summary

`Encina.gRPC` today is `GrpcEncinaService`, a plain class (no `ServiceBase`, no `MapGrpcService`) that resolves a CLR type from a caller string (`CachingTypeResolver`, `Type.GetType`) and exchanges `System.Text.Json` bytes; `StreamAsync` returns a not-implemented `Left`, the seven `EncinaGrpcOptions` are read by no code and `GrpcHealthCheck` only checks the service registration. This plan covers typed services, an allow-list exposure model, an interceptor with context and error mapping (the table delivered by [#3429](https://github.com/dlrivada/Encina/issues/3429)), server streaming, client and bidirectional streaming (dependent on a core contract), health and reflection.

- **Affected packages**: `Encina.gRPC`; under Dilemma 4 b) a new analyzer/generator project; under Dilemma 5 a) `Encina` core (owned by #257).
- **Provider category**: transports (`AGENTS.md` §5), gRPC row. No database code.
- **Delivery**: six pull requests (S1 to S6), each at most 15 files and 1,500 changed lines.
- **Existing bugs first**: #3383 (value-type response fails after the handler committed) is open and is fixed on its own, whatever #3400 decides.

## Design Choices

<details>
<summary><strong>1. Shape of <code>Encina.gRPC</code> for 1.0 (spike #3400, Dilemma D-1g)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **a) Thin adapter, fixed** (value types, error mapping, dead options and stubs removed) | Low effort; wins when the only need is dispatch from an existing gRPC host and capacity is limited | No `.proto`, interceptor or streaming; this plan is closed |
| **b) Build the real package for 1.0** | First-class gRPC front door; wins when the 1.0 promise includes it | Largest scope; adapter work done now may be thrown away |
| **c) Remove from the 1.0 contract** (SPEC-000 §6 amendment) | Frees capacity | A public package is hidden; DEC-009 puts it in scope, so it needs the maintainer's amendment; this plan is closed |
| **d) a) now and b) after 1.0** | Something safe ships at 1.0 | Two pieces of work and an amendment; phases move after 1.0 unchanged |

### Chosen Option: **b) Build the real package** (recommended, pending the maintainer)

### Rationale

DEC-009 puts the package in scope by default, the issue sits in v0.18.0 and the project is pre-1.0. (d) is the fallback if capacity is short.

**Class**: Dilemma (owned by #3400)

</details>

<details>
<summary><strong>2. Where the gRPC half of #2404 is fixed (spike #3400, Dilemma D-3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **a) Inside #196**, with an interim default that disables `GrpcEncinaService` until authorized | No effort on code #196 replaces; wins if #196 is soon and nothing maps the service | The hole stays documented-only until #196; #196 must build the allow-list |
| **b) Fix now in #2404 with the shared allow-list**, #196 reuses it | Closes the exposure early; wins if a host can expose the bridge today | Effort on code #196 replaces |

### Chosen Option: **b) Fix now** (recommended, pending the maintainer)

### Rationale

#2404 is a P0 in v0.14.0 and its SignalR half already ships an allow-list (`SignalROptions.AllowRequest`). The sub-question of D-3 about persisted type names in outbox and scheduler rows is out of scope here. Under b) phase 1 shrinks to reusing the delivered model.

**Class**: Dilemma (owned by #3400)

</details>

<details>
<summary><strong>3. The <code>StreamAsync</code> stub (spike #3400, Dilemma D-14)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **a) Remove it now; re-add with the real design** | No placeholder to reshape | A later API addition |
| **b) Keep it and throw `NotSupportedException`** | Callers fail loudly | Public API with no design |
| **c) Keep as is** | No work; wins only if this plan is imminent | Callers must check the not-implemented code |

### Chosen Option: **a) Remove now** (recommended, pending the maintainer)

### Rationale

Streaming becomes typed service methods (phase 4), not a byte-array method on the bridge. Under b) or c) phase 4 removes the member.

**Class**: Dilemma (owned by #3400)

</details>

<details>
<summary><strong>4. Where the contract comes from (strong typing)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **a) Generate `.proto` from handler types** by a build task or CLI | Matches the issue's "proto generation from handlers" | A Roslyn source generator cannot write files for `protoc`, so it needs a separate tool and a checked-in or build-ordered file; field numbers must be stabilised |
| **b) Contract-first**: the host writes `.proto`, `Grpc.Tools` generates stubs, an Encina generator maps each method to a request type | Standard toolchain; stable field numbers; other languages; AOT friendly | The host maintains `.proto` (the issue rejected this); acceptance criterion 1 must be reworded |
| **c) Code-first via a library such as protobuf-net.Grpc** | No `.proto` to write | New dependency; runtime code generation, weak under AOT (#3170) |

### Chosen Option: **b) Contract-first** (recommended, pending the maintainer)

### Rationale

It is the standard gRPC for .NET path. Choosing it changes the issue's first acceptance criterion, which only the maintainer can do. Phase 2 depends on this choice.

**Class**: Dilemma

</details>

<details>
<summary><strong>5. Owner of the client and bidirectional streaming contract</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **a) #257 defines the core contract first; #196 only maps it to gRPC** | One contract for gRPC, SignalR and later transports | #196 phase 5 waits for #257 |
| **b) A gRPC-local `IBidirectionalStreamHandler<TIn, TOut>` in `Encina.gRPC`** | #196 is self-contained; wins if gRPC is the only consumer | #257 later redefines it; gates and audit need a second design |
| **c) Server streaming only in #196; client and bidirectional move to #257** | Smallest scope | Two acceptance criteria move out of #196 |

### Chosen Option: **a) #257 first** (recommended, pending the maintainer)

### Rationale

A client stream needs authorization, validation and audit decisions (#4897 family) that belong to core. Phase 5 depends on it.

**Class**: Dilemma

</details>

<details>
<summary><strong>6. The string-typed bridge once typed services exist</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **a) Remove `IGrpcEncinaService`, `ITypeResolver` and `CachingTypeResolver`** | One way to expose a request; no type names on the wire | Hosts that route by name lose it |
| **b) Keep it behind the allow-list for dynamic gateways** | Serves generic proxies | Two surfaces to secure; the JSON bytes protocol stays |

### Chosen Option: **a) Remove** (recommended, pending the maintainer)

### Rationale

No user exists yet (`AGENTS.md` §1). b) wins for a generic gateway product, so it stays open. Phase 6 depends on it.

**Class**: Dilemma

</details>

<details>
<summary><strong>7. Health integration and reflection defaults</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **a) Opt-in gRPC health checking protocol mapping the registered `IEncinaHealthCheck`s; reflection off by default** | Standard for load balancers; the schema is not published by accident | Two more package references |
| **b) Keep only `IEncinaHealthCheck`; reflection on by default as today's unread option says** | Fewer dependencies; friendly tooling; wins for internal services | Orchestrators using the gRPC health protocol get nothing; schema public in production |

### Chosen Option: **a) Opt-in health protocol, reflection off** (recommended, pending the maintainer)

### Rationale

`EnableReflection` and `EnableHealthChecks` become live in phase 6, so their defaults are chosen then.

**Class**: Dilemma

</details>

<details>
<summary><strong>8. Exposure and authorization of every method</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **a) Only host-registered types; per-type authorization; anonymous only with an explicit flag; one indistinguishable error for unknown and not exposed** | Fails closed; no type-existence oracle | Registration per type |
| **b) Anonymous execution of any resolvable type name** | None | Breaks the fail-closed rule |

### Chosen Option: **a) Allow-list**

### Rationale

b) is eliminated by rule. Identity comes from the authenticated call bound by `UseEncinaContext()`; `tenant`, user and role metadata sent by the client are never trusted (the tenant header stays off by default). The raw name is never logged unbounded.

**Class**: Settled
**Settled by**: AGENTS.md §3 (fail closed); the #2404 comment of 2026-10-17 (allow-list plus per-type authorization)

</details>

<details>
<summary><strong>9. Errors, context and server streaming path</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **a) Map `Either.Left` to `RpcException` with the `ErrorCategory` table from #3429; server streaming only through `IEncina.Stream` with a context** | One mapping; pipeline gates apply | Waits for #3429 and #4897 |
| **b) Catch `EncinaException` and publish `error.Message`; call stream handlers directly** | No waiting | `EncinaException` is internal to core; leaks messages; skips every gate |

### Chosen Option: **a) Table and `IEncina.Stream`**

### Rationale

The issue's interceptor sketch cannot compile (`EncinaException` is internal, `ToGrpcStatus` does not exist) and a handler exception is not business flow. #4897 decision D3 refuses, with one `Left`, a stream request carrying a gate no stream behavior evaluates.

**Class**: Settled
**Settled by**: ADR-062 (gRPC column), AGENTS.md §3 (Railway Oriented Programming), the #4897 maintainer decision of 2026-12-08

</details>

<details>
<summary><strong>10. Options, references and value-type responses</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **a) Wire or delete every option; use or drop each package reference; typed generic dispatch (no `dynamic`)** | No dead surface; value types work | Touches `ExtractEitherResult` again |
| **b) Leave them** | No work | Dead options; descriptions promise what fails |

### Chosen Option: **a) Wire or delete; typed dispatch**

### Rationale

`MaxReceiveMessageSize`, `MaxSendMessageSize`, `EnableCompression` map to `AddGrpc` options; `DefaultDeadline` applies when the call has none. `GrpcEncinaService.ExtractEitherResult` was split by #4659 (PR #4676); #4511 (CRAP backlog) stays open until a CI Full run confirms it. The typed generic helper of #3383 (model: `RuntimeTypeRequestDispatcher` in `Encina.Messaging`) replaces the `dynamic` readers. #3391 (description) and #3392 (references) are coordinated.

**Class**: Settled
**Settled by**: AGENTS.md §3 (every line serves a current purpose), AGENTS.md §9 (CRAP at most 10 on changed methods), #3383

</details>

## Implementation Phases

Gate for every phase: Dilemma 1 answered with (b) or (d), #3383 fixed, #3429 merged.
### Phase 1: Exposure list (pull request S1; Dilemma 2)

<details>
<summary><strong>Tasks</strong></summary>

1. Under 2 a): **create** `src/Encina.gRPC/GrpcExposureRegistry.cs` (`public sealed class GrpcExposureRegistry`; `Allow<TRequest>(bool allowAnonymous = false)`; frozen after configuration), **modify** `EncinaGrpcOptions.cs`, `ServiceCollectionExtensions.cs` (default `ITypeResolver` is deny-all; delete `CachingTypeResolver.cs` or restrict it to the registry), and the unbounded caches go.
2. Under 2 b): reuse the model delivered by #2404; this phase only adds the typed registration used by phases 2 to 5.
3. A host with a mapped service and an empty list logs a startup warning (pattern: `SignalRAllowListStartupCheck`).
4. Tests: unit, guard; manifest; changelog fragment.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: issue #196, plan docs/plans/grpc-strong-typing-streaming-implementation-plan-196.md; #3400 answered; check whether #2404's gRPC half already landed.
TASK: provide the deny-by-default exposure list.
KEY RULES: unknown and not-exposed give the same error; no client string kept unbounded or logged raw; ArgumentNullException on public parameters; guard tests in Encina.GuardTests.
REFERENCE FILES: src/Encina.gRPC/CachingTypeResolver.cs, src/Encina.gRPC/ServiceCollectionExtensions.cs, src/Encina.SignalR/SignalROptions.cs, src/Encina.SignalR/SignalRAllowListStartupCheck.cs
```

</details>

### Phase 2: Typed service mapping (pull request S2; Dilemma 4)

<details>
<summary><strong>Tasks</strong></summary>

1. Under 4 b): **create** the generator project `src/Encina.gRPC.Analyzers/` (pattern: `Encina.Security.ABAC.Analyzers`) that, for a partial service class deriving from a `Grpc.Tools` base, emits overrides mapping each rpc to a request type declared with `[EncinaRpc(typeof(CreateOrderCommand))]`; add `Grpc.Tools` to `Directory.Packages.props` (test project only for the sample `.proto`).
2. **Create** `src/Encina.gRPC/Services/GrpcDispatcher.cs` (`public sealed class GrpcDispatcher`, constructor `(IEncina encina, IRequestContextAccessor contextAccessor, GrpcExposureRegistry registry)`): `ValueTask<TResponse> UnaryAsync<TRequest, TResponse>(TRequest request, ServerCallContext call)`; a `Left` goes to the #3429 mapping.
3. Message to request conversion is a host mapping delegate; no reflection per call.
4. Under 4 a) or c), rewrite this phase before briefing.
5. Tests: unit (generator snapshot with `Encina.Testing.Verify`), guard, integration over an in-memory `TestServer` with a real `.proto`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Phase 1 merged; Dilemma 4 answered. Grpc.AspNetCore 2.83.0.
TASK: typed unary services dispatching to IEncina.Send.
KEY RULES: no dynamic and no per-call MakeGenericMethod; value-type responses covered by a test; CancellationToken from ServerCallContext; CRAP <= 10; no error.Message on the wire.
REFERENCE FILES: src/Encina.gRPC/GrpcMediatorService.cs, src/Encina.Messaging/RuntimeTypeRequestDispatcher.cs, src/Encina.Security.ABAC.Analyzers/, docs/architecture/adr/062-error-category-contract.md
```

</details>

### Phase 3: Interceptor and error mapping (pull request S3)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.gRPC/Interceptors/EncinaGrpcInterceptor.cs` (`public sealed class EncinaGrpcInterceptor : Interceptor`, constructor `(IRequestContextAccessor contextAccessor, ILogger<EncinaGrpcInterceptor> logger)`): unary and server-streaming handlers; deny when no request context is bound; unhandled exceptions become `INTERNAL` with a generic message, logged through `ForLogging()`. Cancellation maps to `CANCELLED` and is not an error.
2. `EnableLoggingInterceptor` and `DefaultDeadline` are wired; **modify** `Log.cs` (4504-4507).
3. Correlation, tenant and idempotency headers arrive through `UseEncinaContext()` (gRPC metadata are HTTP/2 headers); a test asserts it. A host without it is denied, not run anonymously.
4. Tests: unit, guard, integration (`UNAUTHENTICATED`, `PERMISSION_DENIED`, `INVALID_ARGUMENT`, deadline).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: Phase 2 merged; #3429 delivers the category to StatusCode table.
TASK: add the interceptor and wire its options.
KEY RULES: fail closed on missing context; never log or send error.Message; no exception used for business outcomes.
REFERENCE FILES: src/Encina.AspNetCore/EncinaContextMiddleware.cs, src/Encina/Diagnostics/RedactedException.cs, src/Encina.gRPC/Log.cs
```

</details>

### Phase 4: Server streaming (pull request S4; Dilemma 3)

<details>
<summary><strong>Tasks</strong></summary>

1. **Modify** `Services/GrpcDispatcher.cs`: `Task ServerStreamAsync<TRequest, TItem>(TRequest request, IServerStreamWriter<TItem> writer, ServerCallContext call) where TRequest : IStreamRequest<TItem>`, using `IEncina.Stream(request, context, ct)`; the first `Left` ends the call with its status.
2. **Modify** the generator for server-streaming rpcs; **modify** `IGrpcMediatorService.cs` and `GrpcMediatorService.cs` to remove `StreamAsync` (Dilemma 3 a).
3. Back-pressure is the writer's awaiting `WriteAsync`; no buffering.
4. Tests: unit, guard, integration (ordering, cancellation mid-stream, gated stream request refused).

Blocked by the #4897 core refusal pull request.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: Phases 2 and 3 merged; #4897 core refusal merged (verify in src/Encina/Core/Encina.Stream.cs).
TASK: server streaming over IEncina.Stream.
KEY RULES: never call a stream handler directly; honour cancellation; one terminal status per call.
REFERENCE FILES: src/Encina/Abstractions/IStreamRequest.cs, src/Encina/Core/Encina.Stream.cs, src/Encina.gRPC/GrpcMediatorService.cs
```

</details>

### Phase 5: Client and bidirectional streaming (pull request S5; Dilemma 5)

<details>
<summary><strong>Tasks</strong></summary>

1. Under 5 a): after #257, add the adapters mapping `IAsyncStreamReader<T>` to the core contract in `GrpcDispatcher` and the generator.
2. Under 5 b): define the contract locally and its gate behaviour (refuse gated types, as #4897 does).
3. Under 5 c): this phase moves to #257 and #196 acceptance criteria are amended.
4. Per-message validation and authorization at call start are tested.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 5</strong></summary>

```text
CONTEXT: Phase 4 merged; Dilemma 5 answered; #257 state checked.
TASK: implement the branch the maintainer chose.
KEY RULES: deny before reading the first message; bounded memory; cancellation propagates.
REFERENCE FILES: src/Encina.gRPC/Services/, issue #257
```

</details>

### Phase 6: Health, reflection, bridge removal, observability (pull request S6; Dilemmas 6 and 7)

<details>
<summary><strong>Tasks</strong></summary>

1. Under 7 a): **create** `src/Encina.gRPC/Health/EncinaGrpcHealthService.cs` mapping the registered `IEncinaHealthCheck`s to the gRPC health protocol (opt-in; statuses only, no descriptions on the wire); reflection through `AddGrpcReflection` when `EnableReflection` is true.
2. Under 6 a): delete `IGrpcMediatorService.cs`, `GrpcMediatorService.cs`, `ITypeResolver.cs`, `CachingTypeResolver.cs` and `GrpcHealthCheck.cs` or retarget the check; report #708 as moot to the maintainer.
3. Spans for gRPC calls come from #725 phase 4; add only stream counters `encina.grpc.stream.messages` (tag `direction`) on the package meter, no second span per call. `Log.cs` 4508-4510 (health, reflection, stream faults).
4. Description of the package (#3391), README, `docs/features/grpc.md`, ADR, `ROADMAP.md`, `docs/INVENTORY.md`, changelog fragments, release notes (documentation may be its own pull request through `docs-writer`).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 6</strong></summary>

```text
CONTEXT: earlier phases merged.
TASK: health, reflection, removal and documentation per the maintainer's answers.
KEY RULES: health results carry no EncinaError.Message; reflection off unless configured; no [Obsolete]; docs-writer writes docs.
REFERENCE FILES: src/Encina.gRPC/Health/GrpcHealthCheck.cs, src/Encina.Messaging/Health/IEncinaHealthCheck.cs, docs/plans/transport-opentelemetry-implementation-plan-725.md
```

</details>

### Phase 7: Testing obligations (inside S1 to S6)

<details>
<summary><strong>Tasks</strong></summary>

Per-file targets (floors; existing figures never go down). Contract is 0 (one implementation per type) and property is 0 except the registry.

| File | Unit | Guard | Contract | Property | Integration | Justification |
|------|-----:|------:|---------:|---------:|------------:|---------------|
| `GrpcExposureRegistry.cs` | 95 | 80 | 0 | 60 | 0 | Pure validation; guard reaches every public method; name invariants by FsCheck. |
| `EncinaGrpcOptions.cs` | 90 | 40 | 0 | 0 | 0 | Mostly properties; guard covers the registration methods. |
| `ServiceCollectionExtensions.cs` | 90 | 50 | 0 | 0 | 60 | `ValidateOnBuild` DI test. |
| `Services/GrpcDispatcher.cs` | 95 | 30 | 0 | 0 | 70 | Authorization, `Left` and stream branches are the security surface. |
| `Interceptors/EncinaGrpcInterceptor.cs` | 95 | 25 | 0 | 0 | 70 | Every status path reachable with a fake `ServerCallContext`. |
| `Health/EncinaGrpcHealthService.cs` | 90 | 30 | 0 | 0 | 60 | Mapping of check results. |
| `GrpcMediatorService.cs` (while it exists) | 95 | 11 | 0 | 0 | 30 | Today's targets are kept. |
| Generator sources (`Encina.gRPC.Analyzers`) | 85 | 0 | 0 | 0 | 0 | Compile-time code with no runtime arguments for guard tests to reach. |

Tests: unit, guard (every public parameter), integration over `TestServer` (add the project reference to `Encina.IntegrationTests`). Load: justification file (thin dispatch). Benchmark: implement a unary dispatch benchmark with `BenchmarkSwitcher` only if the maintainer wants the issue's performance motivation measured; otherwise a justification file. Check for `PublicAPI.*.txt` files (none on `main`) before adding symbols. Pull request split: S1 about 8 files, S2 about 14, S3 about 9, S4 about 10, S5 about 8, S6 about 14.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 7</strong></summary>

```text
CONTEXT: applies to every pull request of this plan.
TASK: add the tests and manifest entries of the table.
KEY RULES: tests execute real package code; every flag meets its own target; justification files for skipped load and benchmark tests.
REFERENCE FILES: .github/coverage-manifest/Encina.gRPC.json, tests/Encina.UnitTests/gRPC/, tests/Encina.GuardTests/gRPC/GrpcGuardTests.cs
```

</details>

## Research

### Relevant Standards & Specifications

| Standard | Relevance |
|----------|-----------|
| gRPC status codes | Target of the ADR-062 column |
| gRPC Health Checking Protocol | Dilemma 7 |
| gRPC Server Reflection | Dilemma 7 |
| Protocol Buffers proto3 | Dilemma 4 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `IEncina.Send`, `Stream`, `Publish` | `src/Encina/Abstractions/IEncina.cs` | Dispatch |
| `RuntimeTypeRequestDispatcher` | `src/Encina.Messaging/` | Typed-delegate model (#3383) |
| Hub allow-list and startup check | `src/Encina.SignalR/` | Exposure model |
| `UseEncinaContext()` | `src/Encina.AspNetCore/` | Identity, tenant, idempotency headers |
| `ErrorCategory` | `src/Encina/Errors/ErrorCategory.cs` | Status mapping via #3429 |
| `IEncinaHealthCheck` | `src/Encina.Messaging/Health/` | Health protocol bridge |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.gRPC` | existing `GRpc` 4500-4549 | 4500-4503 used; this plan takes 4504-4510, packed. #4007 TR-2 moves the range to 40400-40449; if merged first, use the same offsets there. Plan #2385 only cites the range. No new range, so no registry row |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Production (new) | 10 | registry, dispatcher, interceptor, health, generator |
| Production (modified or deleted) | 9 | options, DI, bridge files, csproj |
| Tests and manifest | 28 | unit, guard, property, integration, justifications |
| Documentation and metadata | 12 | README, feature page, ADR, changelog |

## Combined AI Agent Prompts

<details>
<summary><strong>Combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 11 / C# 14, pre-1.0, Railway Oriented Programming. Issue #196, blocked by spike #3400; depends on #3383, #3429, #4897 and, for client streaming, #257.
IMPLEMENTATION OVERVIEW: (S1) allow-list; (S2) typed unary services; (S3) interceptor and error mapping; (S4) server streaming; (S5) client and bidirectional; (S6) health, reflection, removal, documentation. At most 15 files and 1,500 lines per pull request.
KEY PATTERNS: deny by default; no type names on the wire; no error.Message in responses or logs; ForLogging(); IEncina.Stream only; no dynamic; CRAP <= 10; per-file numeric targets of Phase 7.
REFERENCE FILES: src/Encina.gRPC/, src/Encina.SignalR/SignalROptions.cs, docs/architecture/adr/062-error-category-contract.md, docs/plans/transport-opentelemetry-implementation-plan-725.md
```

</details>

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Query caching sits in the request pipeline behind `Send`; the transport adds nothing (#708 is moot under Dilemma 6 a) |
| 2 | OpenTelemetry | ✅ | Call spans from #725; stream message counter (Phase 6) |
| 3 | Structured Logging | ✅ | Ids 4504-4510 |
| 4 | Health Checks | ✅ | Opt-in gRPC health protocol (Phase 6, Dilemma 7) |
| 5 | Validation | ✅ | Proto types plus request pipeline validators on `Send`; stream requests wait for #4897 twins |
| 6 | Resilience | ⏭️ | #745 owns gRPC client retries and circuit breakers |
| 7 | Distributed Locks | ❌ | Stateless server calls |
| 8 | Transactions | ❌ | Handled by the request pipeline |
| 9 | Idempotency | ✅ | `X-Idempotency-Key` through `UseEncinaContext()`, tested in Phase 3 |
| 10 | Multi-Tenancy | ✅ | Tenant from the authenticated context, never from client metadata by default |
| 11 | Module Isolation | ❌ | Exposure is per type; module scoping stays in the pipeline |
| 12 | Audit Trail | ✅ | Unary calls pass the audit behaviors of `Send`; streams wait for #4897 twins |

## Prerequisites & Dependencies

| Item | State on 2026-12-08 | Effect |
|------|---------------------|--------|
| #3400 (shape, gRPC half of #2404, stub) | Open, `needs-decision` | **Blocks all phases** (Dilemmas 1 to 3) |
| #3383 (value-type response) | Open | Fix first, with its regression test |
| #4659 (split of `ExtractEitherResult`) | Closed (PR #4676) | Baseline for the change above |
| #4511 (gRPC CRAP backlog) | Open, awaiting confirmation | Close with a CI Full run before the first conversion |
| #3429 (error mapping); #3396 duplicates it | Open | Blocks phase 3 |
| #4897 (stream gates; decision D3 of 2026-12-08) | Open | Blocks phases 4 and 5 |
| #2404 (allow-list) | Open (SignalR half shipped) | Phase 1 |
| #257 (bidirectional streaming) | Open | Phase 5 under Dilemma 5 a) or c) |
| #725, #745 | Open | Telemetry order; resilience deferred |
| #3391, #3392 | Open | Package description and references |
| #4859 (open PR, `EncinaError` sealed record) | Open | Edits a gRPC test file; rebase on it |

## Next Steps

1. Answer #3400 (Dilemmas 1 to 3); answer Dilemmas 4 to 7 when work on #196 starts and record them in a `## Maintainer Decisions` section.
2. The issue comment of 2026-11-09 asks for the body to be rewritten against the code once #3400 is decided; do it before the first brief.
3. Comment on #196 linking this plan.
