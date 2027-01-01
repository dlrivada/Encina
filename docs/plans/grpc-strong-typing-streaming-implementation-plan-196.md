# Implementation Plan: `Encina.gRPC` strong typing and streaming

> **Issue**: [#196](https://github.com/dlrivada/Encina/issues/196)
> **Type**: Feature
> **Complexity**: High (8 phases, 0 to 7; 1 package plus an optional generator, about 60 files)
> **Estimated Scope**: about 1,500-2,200 lines of production code and 2,000-2,800 lines of tests
> **Status**: **Blocked by the open spike [#3400](https://github.com/dlrivada/Encina/issues/3400)**. No phase starts until Dilemma 1 is answered, and the phases exist only if it builds the full package.

## Summary

`Encina.gRPC` today is `GrpcEncinaService`, a plain class (no `ServiceBase`, no `MapGrpcService`) that resolves a CLR type from a caller string (`CachingTypeResolver`, `Type.GetType`) and exchanges `System.Text.Json` bytes; `StreamAsync` returns a not-implemented `Left`, the seven `EncinaGrpcOptions` are read by no code and `GrpcHealthCheck` only checks the service registration. This plan covers typed services, an allow-list exposure model, an interceptor with context and error mapping (the mapping delivered by [#3396](https://github.com/dlrivada/Encina/issues/3396)), server streaming, client and bidirectional streaming (dependent on a core contract), health and reflection.

- **Affected packages**: `Encina.gRPC`; under Dilemma 4 b) a new analyzer/generator project; under Dilemma 5 a) `Encina` core (owned by #257).
- **Provider category**: transports (`AGENTS.md` §5), gRPC row. No database code.
- **Delivery**: two early steps (S0a, S0b) and pull requests S1, S2a, S2b, S3 to S6, S7a, S7b, S8, each at most 15 files and 1,500 changed lines.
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
#2404 is a P0 in v0.14.0 and its SignalR half already ships an allow-list (`SignalROptions.AllowRequest`). The sub-question of D-3 about persisted type names in outbox and scheduler rows is out of scope here. Under a) the interim disable is step S0a, which waits for no other work and stays owned by #2404 if this plan is closed; under b) phase 1 reuses the delivered model.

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
Streaming becomes typed service methods (phase 4), not a byte-array method on the bridge. Under a) the removal is step S0b, which waits for no other work (a #3400 child issue owns it if this plan is closed); under b) or c) phase 4 removes the member.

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
b) is eliminated by rule. The type is resolved against the allow-list **before** any deserialization (#2404 acceptance addition), and the check sits in the dispatcher itself, so a `[EncinaRpc]` attribute alone exposes nothing. Identity comes from the authenticated call bound by `UseEncinaContext()`; `tenant`, user and role metadata sent by the client are never trusted (the tenant header stays off by default). The raw name is never logged unbounded.

**Class**: Settled
**Settled by**: AGENTS.md §3 (fail closed); the #2404 comment of 2026-10-17 (allow-list plus per-type authorization)

</details>

<details>
<summary><strong>9. Errors, context and server streaming path</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **a) Map `Either.Left` to `RpcException` with the #3396 mapping of the `ErrorCategory` table; server streaming only through `IEncina.Stream` with a context** | One mapping; pipeline gates apply | Waits for #3396 and #4897 |
| **b) Catch `EncinaException` and publish `error.Message`; call stream handlers directly** | No waiting | `EncinaException` is internal to core; leaks messages; skips every gate |
### Chosen Option: **a) Table and `IEncina.Stream`**

### Rationale
The issue's interceptor sketch cannot compile (`EncinaException` is internal, `ToGrpcStatus` does not exist) and a handler exception is not business flow. #4897 decision D3 refuses, with one `Left`, a stream request carrying a gate no stream behavior evaluates, and D5 also fails host startup in that case. This plan adds no message opt-in; the handler-message one belongs to #3396, and exception text is never sent.

**Class**: Settled
**Settled by**: ADR-062 (gRPC column), #3396, AGENTS.md §3 (Railway Oriented Programming), the #4897 maintainer decisions of 2026-12-08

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

Gates: phases 1 to 7 need Dilemma 1 answered with (b) or (d) and #3383 fixed; phases 2 to 6 also need #3396 merged. Phase 0 needs neither.

### Phase 0: Early independent steps (S0a under Dilemma 2 a; S0b under Dilemma 3 a)

<details>
<summary><strong>Tasks</strong></summary>

1. S0a (#2404): `AddEncinaGrpc` registers a deny-all `ITypeResolver` by default, so `GrpcEncinaService` executes nothing until the host supplies an authorizing one. **Modify** `ServiceCollectionExtensions.cs`, add `DenyAllTypeResolver.cs`, unit and guard tests, manifest, changelog.
2. S0b: remove `StreamAsync` from `IGrpcMediatorService.cs` and `GrpcMediatorService.cs` with its tests; manifest, changelog.
3. Neither waits for #3383 or #3396, nor for Dilemma 1.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 0</strong></summary>

```text
CONTEXT: Dilemmas 2 and 3 of docs/plans/grpc-strong-typing-streaming-implementation-plan-196.md answered; run only the steps whose answer is a).
TASK: disable the string-typed bridge by default (S0a) and remove the streaming stub (S0b).
KEY RULES: deny by default; no [Obsolete]; one pull request per step; regression test that a resolvable type name is refused.
REFERENCE FILES: src/Encina.gRPC/ServiceCollectionExtensions.cs, src/Encina.gRPC/ITypeResolver.cs, src/Encina.gRPC/GrpcMediatorService.cs
```

</details>

### Phase 1: Exposure list (pull request S1; Dilemma 2)

<details>
<summary><strong>Tasks</strong></summary>

1. Under 2 a): **create** `src/Encina.gRPC/GrpcExposureRegistry.cs` (`public sealed class GrpcExposureRegistry`; `Allow<TRequest>(bool allowAnonymous = false)`; frozen after configuration), **modify** `EncinaGrpcOptions.cs`, `ServiceCollectionExtensions.cs` (the resolver reads only the registry, replacing the S0a deny-all; delete `CachingTypeResolver.cs` or restrict it to the registry), and the unbounded caches go.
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

### Phase 2: Typed service mapping (pull requests S2a and S2b; Dilemma 4)

<details>
<summary><strong>Tasks</strong></summary>

1. S2a: **create** `src/Encina.gRPC/Services/GrpcDispatcher.cs` (`public sealed class GrpcDispatcher`, constructor `(IEncina encina, IRequestContextAccessor contextAccessor, GrpcExposureRegistry registry)`): `ValueTask<TResponse> UnaryAsync<TRequest, TResponse>(TRequest request, ServerCallContext call)`. Before sending it refuses a type absent from the registry and an anonymous caller on a type without `allowAnonymous`; a `Left` goes to the #3396 mapping.
2. S2a files (about 7): dispatcher, `ServiceCollectionExtensions.cs`, `Log.cs`, unit, guard, manifest, changelog. Tests deny an unlisted type and an anonymous caller here, before the interceptor exists.
3. S2b, under 4 b): generator project `src/Encina.gRPC.Analyzers/` (pattern: `Encina.Security.ABAC.Analyzers`) emitting overrides that call the dispatcher for each rpc declared with `[EncinaRpc(typeof(CreateOrderCommand))]`. Files (about 13): csproj, `EncinaRpcGenerator.cs`, `EncinaRpcAttribute.cs`, `Encina.slnx`, `Directory.Packages.props` (`Grpc.Tools`), sample `.proto`, unit and integration test csproj, generator test, snapshot, integration test over `TestServer`, manifest, changelog.
4. Message to request conversion is a host mapping delegate; no reflection per call.
5. Under 4 a) or c), rewrite this phase before briefing.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Phase 1 merged; Dilemma 4 answered. Grpc.AspNetCore 2.83.0.
TASK: typed unary services dispatching to IEncina.Send.
KEY RULES: deny unlisted types and anonymous callers in the dispatcher; resolve against the allow-list before deserializing; no dynamic and no per-call MakeGenericMethod; value-type responses covered by a test; CancellationToken from ServerCallContext; CRAP <= 10; error.Message only through the #3396 opt-in.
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
CONTEXT: Phase 2 merged; #3396 delivers the category to StatusCode mapping.
TASK: add the interceptor and wire its options.
KEY RULES: fail closed on missing context; never log or send error.Message; no exception used for business outcomes.
REFERENCE FILES: src/Encina.AspNetCore/EncinaContextMiddleware.cs, src/Encina/Diagnostics/RedactedException.cs, src/Encina.gRPC/Log.cs
```

</details>

### Phase 4: Server streaming (pull request S4)

<details>
<summary><strong>Tasks</strong></summary>

1. **Modify** `Services/GrpcDispatcher.cs`: `Task ServerStreamAsync<TRequest, TItem>(TRequest request, IServerStreamWriter<TItem> writer, ServerCallContext call) where TRequest : IStreamRequest<TItem>`, using `IEncina.Stream(request, context, ct)`; the same registry and anonymous checks as unary; the first `Left` ends the call with its status.
2. **Modify** the generator for server-streaming rpcs; under Dilemma 3 b) or c) remove `StreamAsync` here.
3. Back-pressure is the writer's awaiting `WriteAsync`; no buffering.
4. Tests: unit, guard, integration (ordering, cancellation mid-stream, anonymous and unlisted denial, gated stream request refused, and the #4897 D5 startup failure). The README tells hosts that such a request fails startup.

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

### Phase 6: Health, reflection, bridge removal, observability (pull requests S6, S7a, S7b, S7c, S8; Dilemmas 6 and 7)

<details>
<summary><strong>Tasks</strong></summary>

1. S6 (about 11 files): under 7 a) **create** `src/Encina.gRPC/Health/EncinaGrpcHealthService.cs` mapping the registered `IEncinaHealthCheck`s to the gRPC health protocol (opt-in; statuses only); reflection through `AddGrpcReflection` when `EnableReflection` is true. Plus `EncinaGrpcOptions.cs`, `ServiceCollectionExtensions.cs`, `Log.cs` (4508-4510), csproj, `Directory.Packages.props`, unit, guard, integration, manifest, changelog.
2. Spans for gRPC calls come from #725 phase 4; S4 and S6 add only the counter `encina.grpc.stream.messages` (tag `direction`), no second span per call.
3. S7a, under 6 a) (5 files): `Health/GrpcHealthCheck.cs`, `GrpcHealthCheckTests.cs`, `GrpcGuardTests.cs`, manifest, changelog.
4. S7b (12 files): `GrpcMediatorService.cs`, `IGrpcMediatorService.cs`, `GrpcEncinaServiceTests.cs`, `GrpcEncinaServiceDispatchTests.cs`, `GrpcEncinaServiceResponseExtractionTests.cs`, `GrpcErrorCategoryTests.cs`, `ServiceCollectionExtensions.cs` and its tests, `GrpcGuardTests.cs`, `Log.cs`, manifest, changelog. The deletion is close to 1,500 lines: measure at brief time and, if over, remove `PublishAsync` with its tests first.
5. S7c (about 10 files): `ITypeResolver.cs`, `CachingTypeResolver.cs`, `DenyAllTypeResolver.cs` and their tests, DI and its tests, `GrpcGuardTests.cs`, manifest, changelog; report #708 as moot to the maintainer.
6. S8, documentation (about 9 files, `docs-writer`): package description in the csproj (#3391), README, `docs/features/grpc.md`, ADR and its index, `ROADMAP.md`, `docs/INVENTORY.md`, release notes, changelog.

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

### Phase 7: Testing obligations (inside S0a to S7c)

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
| `GrpcMediatorService.cs` (while it exists) | 95 | 11 | 0 | 0 | 0 | Today's unit and guard figures are kept; no integration host exercises the bridge being removed. |
| `DenyAllTypeResolver.cs` (S0a) | 95 | 80 | 0 | 0 | 0 | Two methods with one argument check each. |
| Generator sources (`Encina.gRPC.Analyzers`) | 85 | 0 | 0 | 0 | 0 | Compile-time code with no runtime arguments for guard tests to reach. |

Tests: unit, guard (every public parameter), integration over `TestServer` (add the project reference to `Encina.IntegrationTests`). Load: justification file (thin dispatch). Benchmark: implement a unary dispatch benchmark with `BenchmarkSwitcher` only if the maintainer wants the issue's performance motivation measured; otherwise a justification file. Check for `PublicAPI.*.txt` files (none on `main`) before adding symbols. Pull request split: S0a about 6 files, S0b about 6, S1 about 8, S2a about 7, S2b about 13, S3 about 9, S4 about 10, S5 about 8, S6 to S8 as listed in phase 6.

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
| `ErrorCategory` | `src/Encina/Errors/ErrorCategory.cs` | Status mapping via #3396 |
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
PROJECT CONTEXT: Encina, .NET 11 / C# 14, pre-1.0, Railway Oriented Programming. Issue #196, blocked by spike #3400; depends on #3383, #3396, #4897 and, for client streaming, #257.
IMPLEMENTATION OVERVIEW: (S0) interim disable and stub removal; (S1) allow-list; (S2a) dispatcher with authorization; (S2b) generator; (S3) interceptor and error mapping; (S4) server streaming; (S5) client and bidirectional; (S6) health and reflection; (S7a-c) removal; (S8) documentation. At most 15 files and 1,500 lines per pull request.
KEY PATTERNS: deny by default; no type names on the wire; no error.Message in logs, and on the wire only through the #3396 opt-in; ForLogging(); IEncina.Stream only; no dynamic; CRAP <= 10; per-file numeric targets of Phase 7.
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
| #3396 (error mapping; #3429 closed as its duplicate) | Open | Blocks phases 2 to 6; #3400 notes the work may move into a rebuild |
| #4897 (stream gates; decision D3 of 2026-12-08) | Open | Blocks phases 4 and 5 |
| #2404 (allow-list) | Open (SignalR half shipped) | Phase 0 (S0a) and phase 1 |
| #257 (bidirectional streaming) | Open | Phase 5 under Dilemma 5 a) or c) |
| #725, #745 | Open | Telemetry order; resilience deferred |
| #3391, #3392 | Open | Package description and references |
| #4859 (open PR, `EncinaError` sealed record) | Open | Edits a gRPC test file; rebase on it |

## Next Steps

1. Answer #3400 (Dilemmas 1 to 3); answer Dilemmas 4 to 7 when work on #196 starts and record them in a `## Maintainer Decisions` section.
2. The issue comment of 2026-11-09 asks for the body to be rewritten against the code once #3400 is decided; do it before the first brief.
3. Comment on #196 linking this plan.
