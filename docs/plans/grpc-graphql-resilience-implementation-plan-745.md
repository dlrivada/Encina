# Implementation Plan: Resilience for the gRPC and GraphQL providers

> **Issue**: [#745](https://github.com/dlrivada/Encina/issues/745)
> **Milestone**: v0.18.0 — Integration & Platform Capabilities
> **Blocked by**: #3384 (what resilience means for these two bridges). No code before it is answered.

## Summary

`Encina.gRPC` and `Encina.GraphQL` are inbound adapters: `GrpcEncinaService` and `GraphQLEncinaBridge` only dispatch to `IEncina`, and neither package makes an outbound call. The retry, endpoint breaker and network-error criteria of #745 therefore have nothing to decorate, and ADR-055 R7 assumed a client-side call. #3384 owns that question; this plan does not decide it. It states what gets built under each of its three options:

| #3384 option | Outcome | Pull requests (estimate) | Gate (what does not exist yet) |
|---|---|---|---|
| **A** inbound dispatch resilience | A concurrency limit per protocol (and, by choice 2, a timeout); no retry, no breaker | 4 with documentation (6 under choice 2 option b), about 1,600 lines | `Encina.Resilience` (#4380), the #742 executor, #335; for gRPC also #196 phases S2a and S3 |
| **B** wait for an outbound client | #745 waits; a client issue is opened; then resilience for that client | 0 now; 3 later with documentation, about 800 lines | No plan or issue builds an outbound client |
| **C** not needed | Unused client reference removed, ADR-055 amended, #745 closed as not planned | 1 (3 files, about 25 lines) | None |

- **Affected packages**: `Encina.gRPC`; under A also `Encina.GraphQL` and `Encina.Resilience` (planned). Transports category (AGENTS.md section 5), gRPC and GraphQL only.
- **Not in this plan**: error mapping (#3396), streaming (#196, #195, #257), the deadline budget (#141), outbound transport publishers (#742).

## Design Choices

<details>
<summary><strong>1. What resilience of these two bridges means (owned by #3384, not decided here)</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) Inbound dispatch resilience** | Attaches to code that exists; caps how much of the host one protocol can use | The request pipeline already gives timeout, bulkhead and breaker per request type; the only new thing is a limit per protocol. The criteria of #745 are rewritten |
| **B) Keep ADR-055 R7 and wait for a client** | ADR-055 stays as accepted | No client is planned: #196 and #195 build server surfaces (#196's plan defers client retries to #745). #745 cannot start |
| **C) Close as not needed** | No code that decorates nothing; no second limit next to the request pipeline and the host's own limits | Amends an accepted ADR and narrows the scope decision of 2026-10-23 for #745 |
### Chosen Option: **C — Close as not needed** (recommended, pending the maintainer)
### Rationale
- A wins when operators must cap gRPC or GraphQL traffic as a whole, across request types, inside Encina rather than in the host (Kestrel limits, ASP.NET Core rate limiting).
- B wins when an outbound Encina client for gRPC or GraphQL enters the 1.0 scope.
- C wins when no client is built before 1.0 and the host and the request pipeline are enough. gRPC and GraphQL stay in 1.0 (#3400 decision D-1g); only the resilience decorators go. Whether this needs a line in SPEC-000 section 6 is part of the maintainer's answer.

**Class**: Dilemma
</details>

<details>
<summary><strong>2. Under option A only: where the timeout comes from</strong></summary>

GraphQL already cancels after `EncinaGraphQLOptions.ExecutionTimeout` (30 s by default). `EncinaGrpcOptions.DefaultDeadline` (30 s) is read by no code; the #196 interceptor (its phase S3) wires it.

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **a) The limit only; each package keeps its own timeout option** | One timeout per bridge: the GraphQL `ExecutionTimeout` is enforced by default today, the gRPC `DefaultDeadline` only once #196 phase S3 wires it; smallest change | The timeout is outside the `Encina.Resilience` options model, without `encina.timeout` or Polly telemetry |
| **b) The provider pipeline supplies the timeout; `ExecutionTimeout` and `DefaultDeadline` are removed** | One options model and one telemetry (R3, R5) | Resilience is opt-in, so a host that does not opt in loses today's 30 s GraphQL timeout and the gRPC deadline that #196 phase S3 would enforce by default; #742 declares `TimeSpan? Timeout` and no default, so a host that opts in has none unless it sets one; two more pull requests |
### Chosen Option: **a — Existing timeouts stay** (recommended, pending the maintainer)
### Rationale
- a wins when a safe default without opt-in matters; b wins when operators tune all resilience in one place. Keeping both timeouts is not offered: the shorter one would win silently.

**Class**: Dilemma
</details>

<details>
<summary><strong>3. No retry and no circuit breaker on the inbound dispatch</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **a) Neither, enforced at startup** | One retry owner per request; one failing request type cannot reject all traffic of a protocol | A caller that wants a retry does it itself |
| **b) Retry or breaker around `IEncina.Send`** | Looks like the text of #745 | A second retry layer on the same request |
### Chosen Option: **a — Neither**
### Rationale
The #742 options default to 3 attempts and a breaker after 5 failures. So the choice is enforced, not assumed: A1 makes retry and breaker off the built-in default of the keys `graphql` and `grpc` (configured or not), and its validator fails startup when either is enabled for them. No registration sets them, so an application's `ForProvider` call that enables one fails startup whether it comes before or after the registration. Tests: both orders, each failing, and one handler invocation on a retryable `Left`. It says nothing about outbound calls (option B).

**Class**: Settled
**Settled by**: [ADR-055](../architecture/adr/055-resilience-family.md), settled point "Several retry layers on the same request are a registration error" ([ADR-050](../architecture/adr/050-modules-may-require-modules.md) resilience row), for retry; for the breaker, the definition of option A in the body of #745 ("no transient-status retry or endpoint breaker").
</details>

<details>
<summary><strong>4. Under option A only: which pipeline, and its keys</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **a) A pipeline of the R2 registry keyed by the constants `grpc` and `graphql`** | One options model and telemetry; bounded registry | Waits for the foundation |
| **b) A pipeline built inside each package** | No wait | Rejected by ADR-055 (R7 option 7b) |
### Chosen Option: **a — Registry pipeline, constant keys**
### Rationale
The plan reaches that pipeline through the #742 `IProviderResilience` executor. The executor is a dependency of this plan, not part of this choice: it exists only in an unmerged implementation with its own pending Dilemmas, and Phases 3 to 5 are re-planned if it changes. The registration shape follows the maintainer's answer for #742.

**Class**: Settled
**Settled by**: [ADR-055](../architecture/adr/055-resilience-family.md) R7 ("a pipeline from the R2 registry keyed by provider name").
</details>

<details>
<summary><strong>5. Opt-in, coded rejections, no switches</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **a) Off by default; a rejection is a coded `Left`; no meter or switches of its own** | Pay for what you use | The client-visible status needs #3396 |
| **b) Default limits and per-package meter and switches** | Protection without configuration | Against AGENTS.md section 1 and ADR-055 R5 |
### Chosen Option: **a — Opt-in**
### Rationale
The rejection code and category are #4380 Dilemma 5 (pending) and the bulkhead implementation its Dilemma 1: this plan takes whatever they give. A rejection is also logged, by one new entry A1 adds (the #742 log ids cover no limit rejection). Stubs (`StreamAsync`, `SubscribeAsync`) are passed through unwrapped: there is no work to limit yet.

**Class**: Settled
**Settled by**: AGENTS.md section 1 (opt-in); [ADR-055](../architecture/adr/055-resilience-family.md) R5 and the settled points on coded `Left` and on no telemetry switches.
</details>

<details>
<summary><strong>6. Under option A only: a call over the limit</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **a) Rejected at once** | No hidden wait; the caller learns it immediately | Short bursts are refused |
| **b) Queued up to a configured bound** | Absorbs bursts | The wait is outside the timeout: before `ExecutionTimeout` starts (choice 2 a), and before the pipeline timeout, since ADR-055 R2 puts the limiter first (2 b) |
### Chosen Option: **a — Reject at once** (recommended, pending the maintainer)
### Rationale
- a wins when callers have their own deadlines and retry; b wins for bursty, short calls from callers that do not retry.

**Class**: Dilemma
</details>

<details>
<summary><strong>7. Under option A only: where the gRPC limit sits</strong></summary>

#196 plans `public sealed class GrpcDispatcher`: no interface, `UnaryAsync<TRequest, TResponse>` returns `TResponse`, and authorization runs inside it. It cannot be decorated.

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **a) The dispatcher takes an optional `IProviderResilience` keyed `grpc`, registered only by the gRPC opt-in, and runs its `IEncina.Send` through it, after the exposure and authorization checks** | `Send` returns `Either`, so the executor fits; rejected callers hold no permit | A call inside the dispatcher, not a decorator as R7 words it |
| **b) Ask #196 for a dispatcher interface returning `Either`, and decorate it** | Keeps R7's shape | Changes a sibling plan; authorization must move in front of the decorator |
### Chosen Option: **a — Call inside the dispatcher** (recommended, pending the maintainer)
### Rationale
- a wins when #196 is built as planned; b wins when #196 is re-planned anyway and a decorator for every transport matters. Both paths are covered if #196 choice 6 b keeps `IGrpcEncinaService`: it returns `Either` and is decorated too (Phase 5). Under a, the service is keyed because any other transport's opt-in registers the unkeyed executor, which would limit gRPC without its opt-in (keyed services have precedent in `Encina.Marten.GDPR`; no new public type).

**Class**: Dilemma
</details>

## Implementation Phases

Phase 1 always runs. Then exactly one branch: **C** = Phase 2; **A** = Phases 3 to 5 and 7; **B** = Phase 6 and 7. Every pull request stays within 15 files and 1,500 lines. A pull request that depends on unmerged work does not start.

### Pull request split

The line counts are estimates. B1 and B2 are not listed: their files are fixed when the client exists (Phase 6).

| PR | Files | Lines |
|----|-------|-------|
| C (Phase 2) | `src/Encina.gRPC/Encina.gRPC.csproj`, `docs/architecture/adr/055-resilience-family.md`, `changelog.d/745-grpc-client-reference.removed.md` | 25 |
| A1 (Phase 3) | `src/Encina.Resilience/Providers/ProviderResilienceOptions.cs`, `src/Encina.Resilience/Providers/ProviderResilienceOptionsValidator.cs`, `src/Encina.Resilience/Providers/ProviderResilience.cs`, `src/Encina.Resilience/Providers/ProviderResilienceLogMessages.cs`, `src/Encina.Resilience/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Resilience.json`, `tests/Encina.UnitTests/Resilience/Providers/ProviderResilienceTests.cs`, `tests/Encina.PropertyTests/Resilience/ProviderResiliencePropertyTests.cs`, `docs/engineering/eventid-block-registry.md` | 400 |
| A2 (Phase 4) | `src/Encina.GraphQL/ResilientGraphQLEncinaBridge.cs`, `src/Encina.GraphQL/ResilienceServiceCollectionExtensions.cs`, `src/Encina.GraphQL/ServiceCollectionExtensions.cs`, `src/Encina.GraphQL/Encina.GraphQL.csproj`, `src/Encina.GraphQL/README.md`, `src/Encina.GraphQL/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.GraphQL.json`, `tests/Encina.UnitTests/GraphQL/ResilientGraphQLEncinaBridgeTests.cs`, `tests/Encina.GuardTests/GraphQL/GraphQLGuardTests.cs`, `tests/Encina.ContractTests/GraphQL/ResilientGraphQLBridgeContractTests.cs`, `tests/Encina.ContractTests/Encina.ContractTests.csproj`, `tests/Encina.LoadTests/GraphQL/ResilientGraphQLBridge.md`, `tests/Encina.BenchmarkTests/GraphQL/ResilientGraphQLBridge.md`, `changelog.d/745-graphql-resilience.added.md` | 550 |
| A2b (Phase 4, choice 2 b) | `src/Encina.GraphQL/EncinaGraphQLOptions.cs`, `src/Encina.GraphQL/GraphQLMediatorBridge.cs`, `src/Encina.GraphQL/ServiceCollectionExtensions.cs`, `src/Encina.GraphQL/README.md`, `src/Encina.GraphQL/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.GraphQL.json`, `tests/Encina.UnitTests/GraphQL/EncinaGraphQLOptionsTests.cs`, `tests/Encina.UnitTests/Transports/GraphQLErrorCategoryTests.cs`, `tests/Encina.GuardTests/GraphQL/GraphQLGuardTests.cs`, `changelog.d/745-graphql-execution-timeout.changed.md` | 150 |
| A3 (Phase 5) | `src/Encina.gRPC/Services/GrpcDispatcher.cs`, `src/Encina.gRPC/ResilienceServiceCollectionExtensions.cs`, `src/Encina.gRPC/ServiceCollectionExtensions.cs`, `src/Encina.gRPC/Encina.gRPC.csproj`, `src/Encina.gRPC/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.gRPC.json`, `src/Encina.gRPC/README.md`, `tests/Encina.UnitTests/gRPC/ResilientGrpcDispatchTests.cs`, `tests/Encina.GuardTests/gRPC/GrpcGuardTests.cs`, `tests/Encina.ContractTests/gRPC/ResilientGrpcDispatchContractTests.cs`, `tests/Encina.ContractTests/Encina.ContractTests.csproj`, `tests/Encina.LoadTests/gRPC/ResilientGrpcDispatch.md`, `tests/Encina.BenchmarkTests/gRPC/ResilientGrpcDispatch.md`, `changelog.d/745-grpc-resilience.added.md` | 500 |
| A3b (Phase 5, choice 2 b) | `src/Encina.gRPC/EncinaGrpcOptions.cs`, `src/Encina.gRPC/ServiceCollectionExtensions.cs`, `src/Encina.gRPC/Interceptors/EncinaGrpcInterceptor.cs`, `tests/Encina.UnitTests/gRPC/EncinaGrpcInterceptorTests.cs`, `tests/Encina.UnitTests/gRPC/EncinaGrpcOptionsTests.cs`, `tests/Encina.UnitTests/gRPC/ServiceCollectionExtensionsTests.cs`, `tests/Encina.GuardTests/gRPC/GrpcGuardTests.cs`, `src/Encina.gRPC/README.md`, `src/Encina.gRPC/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.gRPC.json`, `changelog.d/745-grpc-default-deadline.changed.md` | 200 |
| A3c (Phase 5, #196 choice 6 b) | `src/Encina.gRPC/ResilientGrpcEncinaService.cs`, `src/Encina.gRPC/ResilienceServiceCollectionExtensions.cs`, `tests/Encina.UnitTests/gRPC/ResilientGrpcEncinaServiceTests.cs`, `tests/Encina.ContractTests/gRPC/ResilientGrpcEncinaServiceContractTests.cs`, `tests/Encina.GuardTests/gRPC/GrpcGuardTests.cs`, `src/Encina.gRPC/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.gRPC.json`, `changelog.d/745-grpc-service-resilience.added.md` | 350 |
| Documentation (Phase 7) | `docs/features/transport-resilience.md`, `docs/INVENTORY.md`, `ROADMAP.md`, `docs/architecture/adr/055-resilience-family.md` | 150 |

New files: `src/Encina.GraphQL/ResilientGraphQLEncinaBridge.cs`, `src/Encina.GraphQL/ResilienceServiceCollectionExtensions.cs`, `src/Encina.gRPC/ResilienceServiceCollectionExtensions.cs`, `src/Encina.gRPC/ResilientGrpcEncinaService.cs`

The next files do not exist yet either. Other plans create them, and the pull requests above only modify them after those plans merge.

New files: `src/Encina.Resilience/Providers/ProviderResilienceOptions.cs`, `src/Encina.Resilience/Providers/ProviderResilienceOptionsValidator.cs`, `src/Encina.Resilience/Providers/ProviderResilience.cs`, `src/Encina.Resilience/Providers/ProviderResilienceLogMessages.cs` (created by #742), `src/Encina.gRPC/Services/GrpcDispatcher.cs`, `src/Encina.gRPC/Interceptors/EncinaGrpcInterceptor.cs` (created by #196)

### Phase 1: Record the answer to #3384
<details>
<summary>Tasks</summary>

The orchestrator records the answers under `## Maintainer Decisions` of this plan (the only file edited; the plan is the technical note #3384 asks for), rewrites the acceptance criteria of #745 to the chosen row of the Summary table, and closes #3384.
</details>
<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: #745, plan docs/plans/grpc-graphql-resilience-implementation-plan-745.md, spike #3384.
TASK: With the maintainer's answers to choice 1 (and 2, 6, 7 if A), write the rewritten acceptance list of #745. Do not decide.
KEY RULES: only the maintainer answers a Dilemma; no code.
REFERENCE FILES: docs/architecture/adr/055-resilience-family.md
```
</details>

### Phase 2 (option C): Remove the unused reference and amend ADR-055
<details>
<summary>Tasks</summary>

One pull request, 3 files, about 25 lines, `Refs #745`:

1. **Modify** `src/Encina.gRPC/Encina.gRPC.csproj`: remove the `Grpc.Net.Client` `PackageReference` (`Grpc.AspNetCore` is expected to keep it transitively; check with `dotnet list package --include-transitive`). The central `PackageVersion` entry stays.
2. **Modify** `docs/architecture/adr/055-resilience-family.md`: remove gRPC and GraphQL from R7 and from the scope table, qualify the settled point on the 10 transports to those that make outbound calls, record the date and #3384 (`docs-writer`).
3. **Add** `changelog.d/745-grpc-client-reference.removed.md`.

No `.cs` file changes, so no coverage targets move. Then the maintainer closes #745 as not planned.
</details>
<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: #3384 answered option C. Encina.gRPC references Grpc.Net.Client and no code uses it.
TASK: Remove the reference, amend ADR-055 R7 and its tables, add the changelog fragment.
KEY RULES: zero warnings; do not touch .github/workflows or Directory.Packages.props.
REFERENCE FILES: src/Encina.gRPC/Encina.gRPC.csproj, docs/architecture/adr/055-resilience-family.md
```
</details>

### Phase 3 (option A): Limit-only policy in the provider pipeline
<details>
<summary>Tasks</summary>

Pull request A1, 9 files, about 400 lines. Gate: #4380 and the #742 executor are on `main`.

1. **Modify** `src/Encina.Resilience/Providers/ProviderResilienceOptions.cs`: `int? MaxConcurrency` (null: no limit; a queue bound only under choice 6 b) and `bool BreakerEnabled` if #742 has none; the policies of `grpc` and `graphql` start with retry and breaker off.
2. **Modify** `ProviderResilienceOptionsValidator.cs` (`MaxConcurrency` > 0; retry or breaker enabled for `grpc` or `graphql` fails startup, choice 3) and `ProviderResilience.cs` (limiter step, first in the pipeline, from the foundation's bulkhead strategy; rejection as its coded `Left`).
3. **Modify** `ProviderResilienceLogMessages.cs`: 981 `ProviderCallRejectedByLimit` (Warning: provider, operation). 970-975 are #742's and 976-980 are claimed by #4392.
4. **Modify** `PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Resilience.json`, `tests/Encina.UnitTests/Resilience/Providers/ProviderResilienceTests.cs` and the #742 property test under `tests/Encina.PropertyTests/Resilience/`; **modify** `docs/engineering/eventid-block-registry.md` (the claim of 981 by #745 under "Plan claims inside existing ranges and blocks"; the range itself is registered by #742).
</details>
<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: #3384 answered option A. IProviderResilience (#742) runs a provider-keyed Polly pipeline with retry and breaker on by default.
TASK: Add an opt-in concurrency limit, the breaker switch, the startup rule for grpc and graphql, and log 981.
KEY RULES: other providers unchanged; rejection is a Left; cancellation propagates; reuse the foundation's strategy; no EncinaError.Message in logs.
REFERENCE FILES: docs/plans/transport-resilience-implementation-plan-742.md, src/Encina.Resilience/Providers/
```
</details>

### Phase 4 (option A): GraphQL decorator
<details>
<summary>Tasks</summary>

Pull request A2, 14 files, about 550 lines. Gate: A1.

1. **Create** `src/Encina.GraphQL/ResilientGraphQLEncinaBridge.cs`: `public sealed`, implements `IGraphQLEncinaBridge`, constructor `(IGraphQLEncinaBridge inner, IProviderResilience resilience)`, both null-checked; `QueryAsync` and `MutateAsync` run through `ExecuteAsync("graphql", ...)`; `SubscribeAsync` forwards. Behavior change, noted in the README: caller cancellation today returns `Left` (`GRAPHQL_QUERY_FAILED`); through the executor it throws `OperationCanceledException`.
2. **Create** `src/Encina.GraphQL/ResilienceServiceCollectionExtensions.cs` (`AddEncinaGraphQLResilience`; it first calls #742's `AddEncinaProviderResilience()`, which registers the executor with `TryAdd*`; it sets no retry or breaker value, A1's default applies). **Modify** `ServiceCollectionExtensions.cs`, the `.csproj`, `README.md`, `PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.GraphQL.json`.
3. **Tests**: `tests/Encina.UnitTests/GraphQL/ResilientGraphQLEncinaBridgeTests.cs` (the choice 3 tests; a DI test with only this opt-in, `ValidateOnBuild` and `ValidateScopes`, that resolves the bridge and runs one call); **modify** `tests/Encina.GuardTests/GraphQL/GraphQLGuardTests.cs`; its own `tests/Encina.ContractTests/GraphQL/ResilientGraphQLBridgeContractTests.cs` (limit, rejection, forwarding, one attempt; not the #742 publisher suite, which asserts retries); the project reference in `Encina.ContractTests.csproj`.
4. **Add** `tests/Encina.LoadTests/GraphQL/ResilientGraphQLBridge.md`, `tests/Encina.BenchmarkTests/GraphQL/ResilientGraphQLBridge.md`, `changelog.d/745-graphql-resilience.added.md`.

Under choice 2 b, pull request A2b (10 files): **modify** `EncinaGraphQLOptions.cs`, `GraphQLMediatorBridge.cs`, `ServiceCollectionExtensions.cs` (line 33 assigns the option), `README.md`, `PublicAPI.Unshipped.txt`, the manifest, `EncinaGraphQLOptionsTests.cs`, `tests/Encina.UnitTests/Transports/GraphQLErrorCategoryTests.cs`, `GraphQLGuardTests.cs`; add a `changed` fragment.
</details>
<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: #3384 option A; A1 merged. GraphQLEncinaBridge dispatches queries and mutations to IEncina.
TASK: Add the opt-in decorator, its registration and tests.
KEY RULES: retry and breaker off; errors stay coded Left; an application's own IGraphQLEncinaBridge registration is not overridden.
REFERENCE FILES: src/Encina.GraphQL/GraphQLMediatorBridge.cs, src/Encina.GraphQL/ServiceCollectionExtensions.cs
```
</details>

### Phase 5 (option A): gRPC limit
<details>
<summary>Tasks</summary>

Pull request A3, 14 files, about 500 lines. Gate: A1 and #196 phases S2a (dispatcher) and S3 (interceptor, which wires `DefaultDeadline`, so gRPC keeps a timeout under choice 2 a). The file list is for choice 7 a. Server streaming (#196 S4) is not limited here.

1. **Modify** `src/Encina.gRPC/Services/GrpcDispatcher.cs`: optional `[FromKeyedServices("grpc")] IProviderResilience? resilience = null`; after its exposure and authorization checks, `Send` runs through `ExecuteAsync("grpc", ...)`; the `Left` reaches the #3396 mapping.
2. **Create** `src/Encina.gRPC/ResilienceServiceCollectionExtensions.cs` (`AddEncinaGrpcResilience`: first calls `AddEncinaProviderResilience()` (`TryAdd*`), then makes the only registration of the `IProviderResilience` keyed `grpc`, a factory over that executor; it sets no retry or breaker value). **Modify** `ServiceCollectionExtensions.cs`, the `.csproj`, `PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.gRPC.json`; **create** `src/Encina.gRPC/README.md` (or modify it if #196 added one).
3. **Tests**: `tests/Encina.UnitTests/gRPC/ResilientGrpcDispatchTests.cs` (including: a DI test with only this opt-in, `ValidateOnBuild` and `ValidateScopes`, that resolves the dispatcher and runs one call, since `ValidateOnBuild` does not see inside the keyed factory; and, with the executor registered by another transport and no gRPC opt-in, the dispatcher gets none and the handler runs once on a retryable `Left`), `GrpcGuardTests.cs` (modify; a null executor is valid), `tests/Encina.ContractTests/gRPC/ResilientGrpcDispatchContractTests.cs`, the reference in `Encina.ContractTests.csproj`.
4. **Add** `tests/Encina.LoadTests/gRPC/ResilientGrpcDispatch.md`, `tests/Encina.BenchmarkTests/gRPC/ResilientGrpcDispatch.md`, `changelog.d/745-grpc-resilience.added.md`.

If #196 choice 6 b keeps the bridge, pull request A3c (8 files): `ResilientGrpcEncinaService.cs` (decorator), `ResilienceServiceCollectionExtensions.cs` (`AddEncinaGrpcResilience` also wraps the bridge), its unit test (with the DI test), `tests/Encina.ContractTests/gRPC/ResilientGrpcEncinaServiceContractTests.cs` (the project reference comes from A3), `GrpcGuardTests.cs`, `PublicAPI.Unshipped.txt`, manifest, changelog.

Under choice 2 b, pull request A3b (11 files): remove `DefaultDeadline` from `EncinaGrpcOptions.cs`, `ServiceCollectionExtensions.cs`, the #196 `EncinaGrpcInterceptor.cs` and its unit test, `EncinaGrpcOptionsTests.cs`, gRPC `ServiceCollectionExtensionsTests.cs`, `GrpcGuardTests.cs`; with `README.md`, `PublicAPI.Unshipped.txt`, manifest, a `changed` fragment.
</details>
<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: #3384 option A; A1 and #196 S2a and S3 merged.
TASK: Add the opt-in concurrency limit to the gRPC dispatch, registration, README and tests.
KEY RULES: retry and breaker off; authorization before the limit; Left stays coded.
REFERENCE FILES: src/Encina.gRPC/Services/GrpcDispatcher.cs, docs/plans/grpc-strong-typing-streaming-implementation-plan-196.md
```
</details>

### Phase 6 (option B): Outbound client resilience
<details>
<summary>Tasks</summary>

Nothing is built until a client exists. First the orchestrator opens the `[FEATURE]` issue for the client with its plan (AGENTS.md section 11), and #745 waits on it. Then:

- **B1** gRPC (about 12 files, 600 lines): a decorator or client interceptor over the client's interface; SDK retry off; retry on retryable statuses (`Unavailable`; `DeadlineExceeded` only for idempotent calls within the deadline, ADR-029), breaker keyed by the configured client name; unit, guard, contract and integration tests against an in-process server.
- **B2** GraphQL (about 5 files, 100 lines): an HTTP client is a named client of `Encina.Http` (#1233), with a test that one retry layer exists.

Exact file lists are written into this plan when the client's public types exist.
</details>
<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: #3384 option B and a merged outbound client. Re-plan the file list first.
TASK: Apply the provider pipeline to the gRPC client; wire the GraphQL client to Encina.Http.
KEY RULES: SDK retry off; commands retried only when idempotent; keys never derived from input.
REFERENCE FILES: the client package, docs/plans/transport-resilience-implementation-plan-742.md
```
</details>

### Phase 7: Documentation and finalization (options A and B)
<details>
<summary>Tasks</summary>

Pull request, 4 files (`docs-writer`): `docs/features/transport-resilience.md` (create, or extend if #742 made it), `docs/INVENTORY.md`, `ROADMAP.md`, and a note in ADR-055 R7 on what the gRPC and GraphQL code does. READMEs, XML docs, `PublicAPI` and changelog fragments ship with the code. Zero warnings; all tests pass.
</details>
<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT: #745 code merged under option A or B.
TASK: Document what is limited, retried and not retried, with a configuration example.
KEY RULES: real API names only; no hand-typed figures.
REFERENCE FILES: .claude/skills/encina-docs/SKILL.md, the merged source files
```
</details>

### Per-file coverage targets (option A)

Unit / guard / contract / property / integration. Every number here is a target, not measured coverage. Precedents (unit / guard targets in the `Encina.gRPC` and `Encina.GraphQL` manifests): `GrpcMediatorService.cs` 95 / 11, `GraphQLMediatorBridge.cs` 95 / 20, and the decorator rows of the #742 and #196 plans. Existing targets are never lowered.

| File | U | G | C | P | I | Justification |
|------|---|---|---|---|---|---------------|
| `ProviderResilience.cs`, `...Options.cs`, `...Validator.cs`, `...LogMessages.cs` | #742 | #742 | #742 | #742 | #742 | The #742 targets are kept; A1 tests reach the new lines |
| `ResilientGraphQLEncinaBridge.cs`, `ResilientGrpcEncinaService.cs` | 95 | 40 | 80 | 0 | 0 | Guard: constructor and argument checks; contract: its own class; property 0, forwarding has no invariant; integration 0, in-process code with no external system |
| `ResilienceServiceCollectionExtensions.cs` (both) | 95 | 40 | 0 | 0 | 0 | Guard: null `services`; contract 0, no interface; property and integration 0 as above |
| `ServiceCollectionExtensions.cs` (both, modified) | 90 | 40 | 0 | 0 | 0 | Unit: registration and DI; guard: argument checks; 0 as above |
| `GrpcDispatcher.cs` (modified) | 95 | 30 | 0 | 0 | 70 | The #196 targets, kept |
| 2 b only: `EncinaGraphQLOptions.cs`, `EncinaGrpcOptions.cs` | 95 | 0 | 0 | 0 | 0 | Property bags; guard 0, no validated argument |
| 2 b only: `GraphQLMediatorBridge.cs`; `EncinaGrpcInterceptor.cs` | 95 | 20; 25 | 0 | 0 | 0; 70 | Existing and #196 targets, kept |

## Research

### Relevant Standards and Specifications

| Source | Relevance |
|--------|-----------|
| ADR-055 R1, R2, R5, R7 | One package, registry pipelines, telemetry, decorators |
| ADR-050 resilience row | One retry layer per request |
| ADR-029 | Which failures are retried (option B) |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `GraphQLEncinaBridge` | `src/Encina.GraphQL/GraphQLMediatorBridge.cs` | Decorated type (A) |
| `GrpcEncinaService` | `src/Encina.gRPC/GrpcMediatorService.cs` | Today's gRPC path; #196 replaces it |
| `ResilientSecretReaderDecorator` | `src/Encina.Security.Secrets/Resilience/` | Decorator precedent |
| `IProviderResilience`, `GrpcDispatcher` (planned) | plans #742, #196 | Executor and gRPC path (A) |
| Error mappers (planned) | plan #3396 | Protocol status of a rejection |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.gRPC`, `Encina.GraphQL` | none | No log of their own |
| `EventIdRanges.ResilienceProvider` (range registered by #742, 970-984) | 981 | New, A only; 976-980 are claimed by #4392 |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Option C | 3 | csproj, ADR, fragment |
| Option A production, metadata and tests | 37; 58 under 2 b | A1 9, A2 14, A3 14; A2b 10, A3b 11. A3c adds 8 |
| Option A documentation | 4 | Phase 7 |
| Option B, later | about 21 | B1 12, B2 5, documentation 4; re-planned with the client |

## Combined AI Agent Prompts

<details>
<summary>Combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina, .NET 10 / C# 14, pre-1.0, Railway Oriented Programming. Issue #745; plan docs/plans/grpc-graphql-resilience-implementation-plan-745.md.
IMPLEMENTATION OVERVIEW: Read the maintainer's answer to #3384 first; without it, stop. C: remove Grpc.Net.Client from Encina.gRPC and amend ADR-055. A: limit-only policy in the #742 provider pipeline, a GraphQL decorator and a call inside the #196 gRPC dispatcher. B: wait for a client, then re-plan.
KEY PATTERNS: constant keys grpc and graphql; retry and breaker off and rejected at startup; the gRPC dispatcher takes only the executor keyed grpc; coded Left; log 981; ValidateOnBuild and ValidateScopes DI test; real code in tests.
REFERENCE FILES: src/Encina.GraphQL/GraphQLMediatorBridge.cs, src/Encina.gRPC/GrpcMediatorService.cs, docs/architecture/adr/055-resilience-family.md, the #742 and #196 plans
```
</details>

## Cross-Cutting Integration Matrix

Status under option A; under C nothing is added at run time.

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | No data read |
| 2 | OpenTelemetry | ✅ | Polly instruments and spans through the shared executor (ADR-055 R5) |
| 3 | Structured Logging | ✅ | Log 981 for a rejection; error code only, never the message |
| 4 | Health Checks | ❌ | No new dependency |
| 5 | Validation | ✅ | Limit and the no-retry, no-breaker rule validated at startup |
| 6 | Resilience | ✅ | This issue |
| 7 | Distributed Locks | ❌ | The limit is per process |
| 8 | Transactions | ❌ | No persistence |
| 9 | Idempotency | ❌ | Nothing is retried inbound; under B, ADR-029 in Phase 6 |
| 10 | Multi-Tenancy | ⏭️ | A limit per protocol lets one tenant use all permits; per-tenant limiting is the partitioned core (#2414, #5088) |
| 11 | Module Isolation | ❌ | No module-scoped state |
| 12 | Audit Trail | ❌ | No compliance event |

## Prerequisites & Dependencies

| Item | State (2026-12-14) | Needed by |
|------|--------------------|-----------|
| #3384 | Open, needs-decision | Everything |
| #4380 `Encina.Resilience` (Dilemmas 1 and 5 pending), #742 executor, #335 | Open; no code on `main` | A |
| #196 phases S2a and S3, #2404, #3383 | Open | A3 |
| #3396 error mapping | Open | Client-visible status under A |
| Outbound gRPC or GraphQL client | No issue | B |

## Next Steps

1. The maintainer answers #3384 (and choices 2, 6 and 7 if the answer is A).
2. Run the adversarial review of choices 3 to 5 and add their `Verified` lines.
3. Under C, brief Phase 2. Under A, brief A1 once its gates are merged. Under B, open the client issue with its plan.
