# Implementation Plan: Resilience for the gRPC and GraphQL providers

> **Issue**: [#745](https://github.com/dlrivada/Encina/issues/745)
> **Milestone**: v0.18.0 — Integration & Platform Capabilities
> **Blocked by**: #3384 (what resilience means for these two bridges). No code before it is answered.

## Summary

`Encina.gRPC` and `Encina.GraphQL` are inbound adapters: `GrpcEncinaService` and `GraphQLEncinaBridge` only dispatch to `IEncina`, and neither package makes an outbound call. The retry, endpoint breaker and network-error criteria of #745 therefore have nothing to decorate, and ADR-055 R7 assumed a client-side call. #3384 owns that question; this plan does not decide it. It states what gets built, and how big it is, under each of its three options:

| #3384 option | Outcome | Pull requests (estimate) | Gate (what does not exist yet) |
|---|---|---|---|
| **A** inbound dispatch resilience | A provider-keyed concurrency limit (and, by choice 2, a timeout) around each bridge; no retry, no breaker | 3 (4 under choice 2 option b), about 1,300 lines | `Encina.Resilience` (#4380), the #742 executor, #335; for gRPC also the dispatcher of #196 |
| **B** wait for an outbound client | #745 waits; a client issue is opened; then resilience for that client | 0 now; 2 later, about 700 lines | No plan or issue builds an outbound client |
| **C** not needed | Unused client reference removed, ADR-055 amended, #745 closed as not planned | 1 (3 files, about 25 lines) | None |

- **Affected packages**: `Encina.gRPC`; under A also `Encina.GraphQL` and `Encina.Resilience` (planned).
- **Provider category**: Transports (AGENTS.md section 5), gRPC and GraphQL only. No database, caching, lock or validation code.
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

- **Class:** Dilemma

</details>

<details>
<summary><strong>2. Under option A only: where the timeout of the bridge comes from</strong></summary>

GraphQL already cancels after `EncinaGraphQLOptions.ExecutionTimeout`. `EncinaGrpcOptions.DefaultDeadline` exists, but no code reads it; the #196 plan wires it.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **a) The decorator adds the concurrency limit only; each package keeps its own timeout option** | One timeout per bridge; smallest change | The timeout is not in the `Encina.Resilience` options model, so it has no `encina.timeout` code or Polly telemetry |
| **b) The provider pipeline supplies timeout and limit; `ExecutionTimeout` and `DefaultDeadline` are removed** | One options model and one telemetry (R3, R5); matches the wording of #3384 option A | A fourth pull request; the gRPC host loses a gRPC-named option |

### Chosen Option: **a — Limit only, existing timeouts stay** (recommended, pending the maintainer)

### Rationale
- a wins when hosts configure each protocol next to its other options; b wins when operators tune all resilience in one place. Keeping both timeouts is not offered: the shorter one would win silently.

- **Class:** Dilemma

</details>

<details>
<summary><strong>3. No retry and no circuit breaker on the inbound dispatch</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **a) Neither** | One retry owner per request; one failing request type cannot reject all traffic of a protocol | A caller that wants a retry does it itself |
| **b) Retry or breaker around `IEncina.Send`** | Looks like the text of #745 | A second retry layer on the same request |

### Chosen Option: **a — Neither**

### Rationale
ADR-050 makes several retry layers on one request a registration error, and ADR-055 R2 gives each request type its own pipeline with retry and breaker. #745 and #3384 define option A as "no transient-status retry or endpoint breaker". This says nothing about outbound calls (option B).

- **Class:** Settled
- **Settled by:** ADR-055, settled point "Several retry layers on the same request are a registration error" (ADR-050 resilience row), and R2.

</details>

<details>
<summary><strong>4. Engine and keys: the shared provider pipeline, never a second one</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **a) The provider-keyed pipeline of the R2 registry, through the shared executor (#742 `IProviderResilience`), keys `grpc` and `graphql`** | One options model and telemetry | Waits for the foundation and #742 |
| **b) A pipeline built inside each package** | No wait | Rejected by ADR-055 (R7 option 7b) |

### Chosen Option: **a — Shared pipeline, constant keys**

### Rationale
Keys are constants, so the registry stays bounded. The registration shape (one opt-in extension per transport, or one call for all) follows whatever the maintainer answers for the #742 plan, so that all transports register alike.

- **Class:** Settled
- **Settled by:** ADR-055 R1, R3 and R7; AGENTS.md section 5 (coherence across a provider category).

</details>

<details>
<summary><strong>5. Opt-in, coded rejections, no telemetry of its own</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **a) Off by default; a rejection is a coded `Left`; logs, metrics and spans come from the shared executor and Polly** | Pay for what you use; no new EventIds | The client-visible status needs #3396 |
| **b) Default limits and per-package logs, meter and switches** | Protection without configuration | Against AGENTS.md section 1 and ADR-055 R5 |

### Chosen Option: **a — Opt-in and shared**

### Rationale
No EventId is registered by this plan. The `Left` of a full limit uses the foundation's bulkhead rejection code; #3396 maps its `ErrorCategory` to the protocol status. Stubs (`StreamAsync`, `SubscribeAsync`) are passed through unwrapped: there is no work to limit yet (AGENTS.md section 3, every line serves a current purpose).

- **Class:** Settled
- **Settled by:** AGENTS.md sections 1 and 3; ADR-055 R5 and the settled points on coded `Left` and on no telemetry switches.

</details>

## Implementation Phases

Phase 1 always runs. Then exactly one branch: **C** = Phase 2; **A** = Phases 3 to 5 and 7; **B** = Phase 6 and 7. Every pull request stays within 15 files and 1,500 lines. A pull request that depends on unmerged work does not start.

### Phase 1: Record the answer to #3384

<details>
<summary>Tasks</summary>

No repository file. The orchestrator records the answer under `## Maintainer Decisions` of this plan, rewrites the acceptance criteria of #745 to the chosen row of the Summary table, and closes #3384.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina issue #745, plan docs/plans/grpc-graphql-resilience-implementation-plan-745.md, spike #3384.
TASK: With the maintainer's answer to Design Choice 1 (and 2 if A), write the rewritten acceptance list of #745. Do not decide.
KEY RULES: only the maintainer answers a Dilemma; no code in this phase.
REFERENCE FILES: docs/architecture/adr/055-resilience-family.md
```

</details>

### Phase 2 (option C): Remove the unused reference and amend ADR-055

<details>
<summary>Tasks</summary>

One pull request, 3 files, about 25 lines, `Refs #745`:

1. **Modify** `src/Encina.gRPC/Encina.gRPC.csproj`: remove the `Grpc.Net.Client` `PackageReference`. `Grpc.AspNetCore` is expected to keep bringing it transitively; check with `dotnet list package --include-transitive`. The central `PackageVersion` entry stays (no change to shared build files).
2. **Modify** `docs/architecture/adr/055-resilience-family.md`: remove gRPC and GraphQL from R7 and from the scope table, qualify the settled point on the 10 transports to those that make outbound calls, and record the date and #3384 (`docs-writer`).
3. **Add** `changelog.d/745-grpc-client-reference.removed.md` (`mechanical-fixer`).

No `.cs` file changes, so no coverage targets move. Then the maintainer closes #745 as not planned.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: #3384 answered option C. Encina.gRPC references Grpc.Net.Client and no code uses it.
TASK: Remove the reference, amend ADR-055 R7 and its tables, add the changelog fragment.
KEY RULES: build Encina.slnx with zero warnings; do not touch .github/workflows or Directory.Packages.props.
REFERENCE FILES: src/Encina.gRPC/Encina.gRPC.csproj, docs/architecture/adr/055-resilience-family.md
```

</details>

### Phase 3 (option A): Concurrency limit in the provider pipeline

<details>
<summary>Tasks</summary>

Pull request A1, 7 files, about 350 lines. Gate: #4380 and the #742 executor are on `main`.

1. **Modify** `src/Encina.Resilience/Providers/ProviderResilienceOptions.cs`: `int? MaxConcurrency` (null: no limit) and a per-provider switch that leaves the breaker out, if #742 has none.
2. **Modify** `ProviderResilienceOptionsValidator.cs` (`MaxConcurrency` > 0) and `ProviderResilience.cs` (limiter step, rejection as the coded `Left`, using the foundation's bulkhead strategy).
3. **Modify** `PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Resilience.json`, and the #742 tests under `tests/Encina.UnitTests/Resilience/Providers/` and `tests/Encina.PropertyTests/Resilience/`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: #3384 answered option A. IProviderResilience (#742) runs a provider-keyed Polly pipeline.
TASK: Add an opt-in concurrency limit per provider and allow a provider with no retry and no breaker.
KEY RULES: default unchanged; rejection is a Left, never an exception; cancellation propagates; reuse the foundation's strategy.
REFERENCE FILES: docs/plans/transport-resilience-implementation-plan-742.md, src/Encina.Resilience/Providers/
```

</details>

### Phase 4 (option A): GraphQL decorator

<details>
<summary>Tasks</summary>

Pull request A2, 14 files, about 550 lines. Gate: A1.

1. **Create** `src/Encina.GraphQL/ResilientGraphQLEncinaBridge.cs`: `public sealed`, implements `IGraphQLEncinaBridge`, constructor `(IGraphQLEncinaBridge inner, IProviderResilience resilience)`, both null-checked; `QueryAsync` and `MutateAsync` run through `ExecuteAsync("graphql", ...)`; `SubscribeAsync` forwards.
2. **Create** `src/Encina.GraphQL/ResilienceServiceCollectionExtensions.cs` (`AddEncinaGraphQLResilience`, shape of choice 4). **Modify** `ServiceCollectionExtensions.cs`, the `.csproj` (project reference), `README.md`, `PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.GraphQL.json`.
3. **Tests**: `tests/Encina.UnitTests/GraphQL/ResilientGraphQLEncinaBridgeTests.cs` (limit, rejection, forwarding, DI with `ValidateOnBuild` and `ValidateScopes`, both registration orders); **modify** `tests/Encina.GuardTests` `GraphQLGuardTests.cs`; a derived class of the #742 shared suite in `tests/Encina.ContractTests/GraphQL/` and the project reference in `Encina.ContractTests.csproj`.
4. **Add** `tests/Encina.LoadTests/GraphQL/ResilientGraphQLBridge.md`, `tests/Encina.BenchmarkTests/GraphQL/ResilientGraphQLBridge.md`, `changelog.d/745-graphql-resilience.added.md`.

Under choice 2 option b, a further pull request A2b (7 files) removes `ExecutionTimeout` from `EncinaGraphQLOptions.cs` and `GraphQLMediatorBridge.cs`, with their two unit test files, `PublicAPI.Unshipped.txt`, the manifest and a `changed` fragment.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: #3384 option A; A1 merged. GraphQLEncinaBridge dispatches queries and mutations to IEncina.
TASK: Add the opt-in resilient decorator, its registration and tests.
KEY RULES: no retry, no breaker; errors stay coded Left; an application's own IGraphQLEncinaBridge registration is not overridden.
REFERENCE FILES: src/Encina.GraphQL/GraphQLMediatorBridge.cs, src/Encina.GraphQL/ServiceCollectionExtensions.cs
```

</details>

### Phase 5 (option A): gRPC decorator

<details>
<summary>Tasks</summary>

Pull request A3, 14 files, about 500 lines. Gate: A1, and the #196 dispatcher (its phase S2a), because #196 may remove `IGrpcEncinaService`; wrap whatever type performs the dispatch then. #2404 (open) and #3383 (value-type responses) must be resolved in it.

1. **Create** `src/Encina.gRPC/Resilient<Dispatcher>.cs` and `ResilienceServiceCollectionExtensions.cs` (`AddEncinaGrpcResilience`); the limit applies after authorization, so rejected callers hold no permit.
2. **Modify** `ServiceCollectionExtensions.cs`, the `.csproj`, `PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.gRPC.json`; **create** `src/Encina.gRPC/README.md` (or modify it if #196 added one).
3. **Tests**: `tests/Encina.UnitTests/gRPC/Resilient<Dispatcher>Tests.cs`, `GrpcGuardTests.cs` (modify), a derived contract class in `tests/Encina.ContractTests/gRPC/` and the project reference in `Encina.ContractTests.csproj`.
4. **Add** `tests/Encina.LoadTests/gRPC/Resilient<Dispatcher>.md`, `tests/Encina.BenchmarkTests/gRPC/Resilient<Dispatcher>.md`, `changelog.d/745-grpc-resilience.added.md`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: #3384 option A; A1 and the #196 dispatcher merged.
TASK: Add the opt-in concurrency limit around the gRPC dispatch, registration, README and tests.
KEY RULES: same keys and behavior as GraphQL; no retry, no breaker; authorization before the limit; Left stays coded.
REFERENCE FILES: the #196 dispatcher, src/Encina.GraphQL/ResilientGraphQLEncinaBridge.cs
```

</details>

### Phase 6 (option B): Outbound client resilience

<details>
<summary>Tasks</summary>

Nothing is built until a client exists. First the orchestrator opens the `[FEATURE]` issue for the client with its plan (AGENTS.md section 11), and #745 waits on it. Then:

- **B1** gRPC (about 12 files, 600 lines): a decorator or client interceptor over the client's interface; retry on retryable statuses (`Unavailable`; `DeadlineExceeded` only for idempotent calls and within the deadline), breaker keyed by the configured client name, the overall deadline; unit, guard, contract and integration tests against an in-process server.
- **B2** GraphQL (about 5 files, 100 lines): if the client is HTTP-based, register it as a named client of `Encina.Http` (#1233) with a test that one retry layer exists; no Encina-owned decorator.

Exact file lists are written into this plan when the client's public types exist.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: #3384 option B and a merged outbound client. Re-plan the file list first.
TASK: Apply the provider pipeline to the gRPC client; wire the GraphQL client to Encina.Http.
KEY RULES: SDK retry off; ADR-029 classification; commands retried only when idempotent; keys never derived from input.
REFERENCE FILES: the client package, docs/plans/transport-resilience-implementation-plan-742.md
```

</details>

### Phase 7: Documentation and finalization (options A and B)

<details>
<summary>Tasks</summary>

Pull request, 4 files (`docs-writer`): `docs/features/transport-resilience.md` (create, or extend if #742 made it), `docs/INVENTORY.md`, `ROADMAP.md`, and a note in `docs/architecture/adr/055-resilience-family.md` R7 that states what the gRPC and GraphQL decorators do. Package READMEs, XML docs, `PublicAPI.Unshipped.txt` and changelog fragments ship in their code pull requests. Build with zero warnings; all tests pass.

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT: #745 code merged under option A or B.
TASK: Document what is limited, retried and not retried, with a configuration example.
KEY RULES: real API names only; no hand-typed figures; say that there is no inbound retry.
REFERENCE FILES: .claude/skills/encina-docs/SKILL.md, the merged source files
```

</details>

### Per-file coverage targets (option A)

Unit / guard / contract / property / integration. Precedents: `GrpcMediatorService.cs` 95 / 11, `GraphQLMediatorBridge.cs` 95 / 20, and the decorator rows of the #742 plan. Existing targets are never lowered.

| File | U | G | C | P | I | Justification |
|------|---|---|---|---|---|---------------|
| `ProviderResilience.cs`, `...Options.cs`, `...Validator.cs` | #742 | #742 | #742 | #742 | #742 | The #742 targets are kept; A1 tests reach the new lines |
| `ResilientGraphQLEncinaBridge.cs`, gRPC decorator | 95 | 40 | 80 | 0 | 0 | Guard: constructor and argument checks; contract: shared suite; property 0, forwarding has no invariant; integration 0, in-process code with no external system |
| `ResilienceServiceCollectionExtensions.cs` (both) | 95 | 40 | 0 | 0 | 0 | Guard: null `services`; contract 0, no interface implemented; property and integration 0 as above |

## Research

### Relevant Standards and Specifications

| Source | Relevance |
|--------|-----------|
| ADR-055 R1, R2, R5, R7 | One package, per-type pipeline, telemetry, decorators |
| ADR-050 resilience row | One retry layer per request |
| ADR-029 | Which failures are retried |
| gRPC deadlines (spike report for #2691) | The deadline spans all retries (option B) |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `GraphQLEncinaBridge` | `src/Encina.GraphQL/GraphQLMediatorBridge.cs` | Decorated type (A) |
| `GrpcEncinaService` | `src/Encina.gRPC/GrpcMediatorService.cs` | Decorated type today; #196 may replace it |
| `ResilientSecretReaderDecorator` | `src/Encina.Security.Secrets/Resilience/` | Decorator precedent |
| `IProviderResilience` (planned) | plan #742 | Executor (A) |
| Error mappers (planned) | plan #3396 | Protocol status of a rejection |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.gRPC`, `Encina.GraphQL` | none | This plan logs nothing of its own |
| `ResilienceProvider` | 970-984 | Owned by #742; a limit rejection is logged by its executor |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Option C | 3 | csproj, ADR, fragment |
| Option A production, metadata and tests | about 35 (42 with choice 2 b) | A1 7, A2 14, A3 14 |
| Option A documentation | 4 | Phase 7 |
| Option B, later | about 17 | B1 12, B2 5; re-planned with the client |

## Combined AI Agent Prompts

<details>
<summary>Combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina, .NET 10 / C# 14, pre-1.0, Railway Oriented Programming. Issue #745; plan docs/plans/grpc-graphql-resilience-implementation-plan-745.md.
IMPLEMENTATION OVERVIEW: Read the maintainer's answer to #3384 first; without it, stop. C: remove Grpc.Net.Client from Encina.gRPC and amend ADR-055. A: concurrency limit in the #742 provider pipeline, one opt-in decorator for GraphQL and one for the gRPC dispatcher. B: wait for a client, then re-plan.
KEY PATTERNS: decorators over existing interfaces; constant provider keys grpc and graphql; no inbound retry or breaker; coded Left; no new EventIds; ValidateOnBuild and ValidateScopes DI test; real code in tests.
REFERENCE FILES: src/Encina.GraphQL/GraphQLMediatorBridge.cs, src/Encina.gRPC/GrpcMediatorService.cs, docs/architecture/adr/055-resilience-family.md, docs/plans/transport-resilience-implementation-plan-742.md
```

</details>

## Cross-Cutting Integration Matrix

Status under option A; under C nothing is added at run time.

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | No data read |
| 2 | OpenTelemetry | ✅ | Polly instruments and spans through the shared executor (ADR-055 R5) |
| 3 | Structured Logging | ✅ | The #742 executor's logs; error code only, never the message |
| 4 | Health Checks | ❌ | No new dependency |
| 5 | Validation | ✅ | `MaxConcurrency` validated at startup |
| 6 | Resilience | ✅ | This issue |
| 7 | Distributed Locks | ❌ | The limit is per process |
| 8 | Transactions | ❌ | No persistence |
| 9 | Idempotency | ❌ | Nothing is retried inbound; under B, decided by ADR-029 in Phase 6 |
| 10 | Multi-Tenancy | ⏭️ | A limit per protocol can let one tenant use all permits; per-tenant limiting is the partitioned core (#2414, #5088) |
| 11 | Module Isolation | ❌ | No module-scoped state |
| 12 | Audit Trail | ❌ | No compliance event |

## Prerequisites & Dependencies

| Item | State (2026-12-14) | Needed by |
|------|--------------------|-----------|
| #3384 | Open, needs-decision | Everything |
| #4380 `Encina.Resilience`, #742 executor, #335 | Open; no code on `main` | A |
| #4382 (ADR-055 R6, token on the continuation) | Open | A with choice 2 option b |
| #196 dispatcher, #2404, #3383 | Open | A3 |
| #3396 error mapping | Open | Client-visible status under A |
| #141 cascading timeouts | Open (plan on main) | Not required: the deadline reaches the handler through the request pipeline |
| Outbound gRPC or GraphQL client | No issue | B |

## Next Steps

1. The maintainer answers #3384 (and choice 2 if the answer is A).
2. Run the adversarial review of choices 3 to 5 and add their `Verified` lines.
3. Under C, brief Phase 2. Under A, brief A1 once its gates are merged. Under B, open the client issue with its plan.
