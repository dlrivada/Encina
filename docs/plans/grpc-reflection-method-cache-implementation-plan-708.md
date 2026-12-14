# Implementation Plan: In-memory cache for gRPC reflection lookups and generic method closings

> **Issue**: [#708](https://github.com/dlrivada/Encina/issues/708)
> **Type**: Feature (internal optimization of one protocol bridge)
> **Complexity**: Low (no code under Option A; one pull request under B or C)
> **Provider Scope**: None (no database, caching, transport-agnostic, lock or validation provider code)
> **State on 2026-12-14**: Dilemma D1 (Design Choice 1) is open. This plan does not decide it.

---

## Summary

`GrpcEncinaService` (`src/Encina.gRPC/GrpcMediatorService.cs`; the file name differs from the class name) repeats reflection on every call:

| Per call today | Where (lines on `cd2fb315f`) |
|---|---|
| `typeof(IEncina).GetMethods()` lookup of `Send` or `Publish` | `FindGenericMethod`, 243-246 |
| `GetInterfaces()` search for `IRequest<TResponse>` | `ResolveResponseType`, 248-252 (send only) |
| `MakeGenericMethod` + `Invoke` of `Send` or `Publish` | `InvokeGeneric`, 276-284 |
| `MakeGenericMethod` + `Invoke` of `AwaitEitherAsync` | `InvokeSendAsync`, 253-274 (send only) |
| `dynamic` binder to read the `Either` | `ReadIsRight`, `CaptureRight`, `CaptureLeft`, 315-337 |

The type itself comes from a caller string through `CachingTypeResolver` (lines 10-11 and 27-30), which keeps every name, misses included, in two unbounded dictionaries. The `dynamic` extraction fails for value-type responses after the handler committed (#3383).

What each answer to D1 delivers:

| Option | Delivers | Code | Files / lines |
|---|---|---|---|
| **A** close as moot | #708 closed with a reason; #3400, #196, #2404 and #3383 own the work | None | 0 |
| **B** typed per-type registrations | No per-call method lookup, interface search or `MakeGenericMethod`; a table bounded by the allow-list | After #2404 and #3383 | about 15 / 500 |
| **C** cache today's code | No repeated lookups or closings; `Invoke` and `dynamic` remain, and so does #3383 | After #2404 (see Design Choice 2) | about 8 / 250 |

- **Affected package**: `Encina.gRPC` only. No new package.
- **Standards**: none.
- **Public API**: no new public type. The package has no `PublicAPI.*.txt` files on `main`.

---

## Design Choices

<details>
<summary><strong>1. What happens to this issue (Dilemma D1 of the issue)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|---|---|---|
| **A) Close as moot** | No code that a removal would delete; wins when #3400 and #196 remove the string-typed bridge before 1.0 (#196 Design Choice 6 a) | The per-call cost stays until the bridge is removed |
| **B) Narrow to typed per-type registrations, with #2404 and #3383** | Removes the per-call reflection, not only memoizes it; wins when the string bridge stays behind an allow-list (#196 Design Choice 6 b) | Waits for #2404 and #3383; deleted if the bridge is removed later |
| **C) Add the three caches to today's code, keyed by `Type`** | Smallest change to the existing paths; wins when the bridge's removal is far off and the per-call cost matters | Work that may be deleted; keeps `dynamic`, `Invoke` and #3383; waits for #2404 too (Design Choice 2), so the issue's "add the caches now" is not immediate |

### Chosen Option: **A) Close as moot** (recommended, pending the maintainer)

### Rationale

It follows the recommendation the #196 plan already records for the bridge (Design Choice 6 a, remove). B is the better answer if the maintainer keeps the bridge (6 b). Since the issue was written, #3400 D-1g was decided (2026-12-10: full build, thin-adapter fixes first). That decision keeps the package; it does not say whether the string-typed bridge inside it stays, so D1 is still open. C's scenario (#3400 delayed) is weaker after that decision, but it still applies while #196 is not scheduled.

**Class**: Dilemma

</details>

<details>
<summary><strong>2. Key of any cache or registration table</strong></summary>

### Options Considered

| Option | Pros | Cons |
|---|---|---|
| **a) A CLR type the host registered** | The table is bounded; a caller cannot add an entry | Needs the allow-list of #2404 |
| **b) The caller's type-name string** | No prerequisite | Unbounded memory growth; unexposed types stay callable |
| **c) Any `Type` resolved from the caller's string** | No prerequisite | The caller still picks the entry; closed generic type names make the set of types unbounded |

### Chosen Option: **a) Host-registered CLR type** (the issue's Settled choice)

### Rationale

Under A there is no table, so the rule holds. Under B the key is the type passed to the registration call. Under C a `Type` key alone is not enough: `CachingTypeResolver` calls `Type.GetType` on the caller's string, so option C must land after the gRPC half of #2404 and cache only types the allow-list accepts. Without that, C is row c and does not comply.

**Class**: Settled
**Settled by**: AGENTS.md §3 (compliance and security gates fail closed), #2404

</details>

<details>
<summary><strong>3. Where the cache lives</strong></summary>

### Options Considered

| Option | Pros | Cons |
|---|---|---|
| **a) Process memory** | `MethodInfo` and delegates only mean something in this process | Rebuilt at each start |
| **b) `ICacheProvider`** | One cache abstraction | A delegate or `MethodInfo` cannot be serialized; adds a dependency |

### Chosen Option: **a) Process memory**

### Rationale

The entries are runtime objects, not application data. The caching provider category of `AGENTS.md` §5 covers `ICacheProvider` features, which this is not.

**Class**: Trivial
**Settled by**: AGENTS.md §5 (the Caching category applies to `ICacheProvider` and related features), #708

</details>

<details>
<summary><strong>4. No new surface; error codes change only where they become unreachable</strong></summary>

### Options Considered

| Option | Pros | Cons |
|---|---|---|
| **a) No new public type, option or log event; same response-type rule; a code goes only when no path can return it** | Nothing new to document or observe | Keeps today's rule of taking the first `IRequest<>` interface |
| **b) Add options, metrics or events for the cache** | Visibility | Surface with no operational question behind it |

### Chosen Option: **a) No new surface**

### Rationale

A table lookup has nothing to configure or observe. Under A nothing changes and under C every error code stays. Under B a type without `IRequest<>` fails at registration (`ArgumentException`) instead of at call time, so an allowed type can no longer reach `GRPC_RESPONSE_TYPE_NOT_FOUND`, and the two `*_METHOD_NOT_FOUND` codes lose their lookup: the three are deleted and the tests that assert the first one (`GrpcErrorCategoryTests.cs:42`, `GrpcEncinaServiceTests.cs:201`) change with them.

D13 of #3731 (recorded in `docs/knowledge/issues/4703.md`) leaves the category of `GRPC_TYPE_NOT_FOUND` and `GRPC_RESPONSE_TYPE_NOT_FOUND` to be settled together with #2404, both becoming `InvalidRequest` if decided before the allow-list lands. B keeps whatever category #2404 delivers for `GRPC_TYPE_NOT_FOUND` (the code an unregistered type returns) and does not decide it; only the other code disappears.

**Class**: Trivial
**Settled by**: AGENTS.md §3 (every line serves a current purpose), #708

</details>

---

## Implementation Phases

Run **one** phase, the one that matches the answer to D1.

The gates of Phases 2 and 3 assume #3400 D-3 b) (the #196 plan, Design Choice 2: the allow-list is built in #2404). Under D-3 a), #2404 delivers only a deny-all `ITypeResolver`, so there is no registry to build on: B and C then wait for #196 Phase 1, which creates it, and are moot if #196 removes the bridge.

### Phase 1: Option A, close as moot

<details>
<summary><strong>Tasks</strong></summary>

1. No source, test, manifest or changelog file changes.
2. The orchestrator comments on #708 with the answer and closes it as not planned. The comment links #2404, #3383 and the #196 plan.
3. Check that the #196 plan still reports #708 as moot (its Phase 6, pull request S7c). If #196 later keeps the bridge (6 b), #708 is reopened and Phase 2 applies.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: issue #708; the maintainer answered D1 with option A.
TASK: draft the closing comment for #708. Change no file.
KEY RULES: agents do not comment on or close issues; hand the text to the orchestrator.
REFERENCE FILES: docs/plans/grpc-reflection-method-cache-implementation-plan-708.md, docs/plans/grpc-strong-typing-streaming-implementation-plan-196.md
```

</details>

### Phase 2: Option B, typed per-type registrations (one pull request)

<details>
<summary><strong>Tasks</strong></summary>

Gates: the gRPC half of #2404 merged (registry, named `GrpcExposureRegistry` in the #196 plan) and #3383 fixed with its regression test. Use the names those pull requests delivered.

1. **Create** `src/Encina.gRPC/GrpcDispatchPlan.cs`: `internal sealed class GrpcDispatchPlan`, holding the request type, the response type and a typed delegate `Func<IEncina, object, CancellationToken, ValueTask<Either<EncinaError, byte[]>>> Dispatch`. Factories close a private static generic helper once: `ForRequest(Type requestType)` and `ForNotification(Type notificationType)`. `ForRequest` throws `ArgumentException` at registration when the type implements no `IRequest<>` (fail closed).
2. **Modify** the registry: each allow call stores the plan next to its authorization flag; `internal bool TryGetPlan(Type type, out GrpcDispatchPlan plan)`. Entries are written during configuration only.
3. **Modify** `GrpcMediatorService.cs`: the constructor also takes the registry (if #2404 did not already); resolve the type, then `TryGetPlan`; an absent plan returns the same `GRPC_TYPE_NOT_FOUND` as an unknown type, so a replaced `ITypeResolver` cannot bypass the list. Delete `FindGenericMethod`, `ResolveResponseType`, `InvokeGeneric`, `AwaitEitherMethod` and whatever #3383 left unused. The codes `GRPC_SEND_METHOD_NOT_FOUND`, `GRPC_PUBLISH_METHOD_NOT_FOUND` and `GRPC_RESPONSE_TYPE_NOT_FOUND` become unreachable and are deleted.
4. **Modify** `Encina.gRPC.csproj`: `InternalsVisibleTo` for `Encina.UnitTests` only.
5. **Modify** the unit tests `GrpcEncinaServiceTests.cs`, `GrpcEncinaServiceDispatchTests.cs`, `GrpcEncinaServiceResponseExtractionTests.cs`, `GrpcErrorCategoryTests.cs` (under `tests/Encina.UnitTests/gRPC/`): constructor change; the same plan instance is returned on repeated lookups; a `Unit` and an `int` response succeed; an unregistered name creates no entry.
6. **Modify** `tests/Encina.GuardTests/gRPC/GrpcGuardTests.cs`: the registry constructor argument and the registration arguments.
7. **Create** `tests/Encina.BenchmarkTests/Encina.Benchmarks/GrpcDispatchBenchmarks.cs` and **modify** `Encina.Benchmarks.csproj` (project reference). Measure one `SendAsync` before and after on the same machine.
8. **Modify** `.github/coverage-manifest/Encina.gRPC.json` and **create** `changelog.d/708-grpc-dispatch-plans.changed.md`.

9. **Create** `tests/Encina.PropertyTests/Web/GrpcExposureRegistryPropertyTests.cs`, or extend the file #2404 delivered under that role: for any set of allowed types, each has a plan and no other type does.

That is at most 15 files, the limit. If the registry needs one more file, split the pull request. The PublicAPI step is empty: the package has no `PublicAPI.*.txt`.

Per-file targets (floors; existing figures never go down):

| File | Unit | Guard | Contract | Property | Integration | Justification |
|---|--:|--:|--:|--:|--:|---|
| `GrpcDispatchPlan.cs` | 95 | 0 | 0 | 0 | 0 | Unit drives both factories and the delegates; guard 0 because the type is internal without `InternalsVisibleTo` for `Encina.GuardTests`; contract 0 (no interface); property 0 (no invariant over generated input); integration 0 (no external system). |
| Registry file of #2404 | 95 | 80 | 0 | 60 | 0 | Keeps the figures of the #196 plan; precedent `SignalRAllowListStartupCheck.cs` (95/80). Contract 0 (one implementation); integration 0 (in process). |
| `GrpcMediatorService.cs` | 95 | 11 | 0 | 0 | 0 | Today's manifest figures; contract, property and integration 0: no second implementation, no invariant, no server host. |

`Encina.gRPC.csproj` and the manifest hold no coverable code.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: issue #708, D1 = B. Plan docs/plans/grpc-reflection-method-cache-implementation-plan-708.md.
The gRPC allow-list of #2404 and the value-type fix of #3383 are merged; read both diffs first.
TASK: close Send and Publish once per allowed type at registration and dispatch through the stored delegate.
KEY RULES: the key is a host-registered Type, never a caller string; an unregistered type behaves like an
unknown one and adds nothing; no per-call GetMethods, GetInterfaces or MakeGenericMethod; no dynamic;
no new public type, option, log event or error code (delete only the codes that become unreachable); EncinaError.Message never logged; CRAP at most 10;
at most 15 files; guard tests in Encina.GuardTests; per-flag targets of the manifest.
REFERENCE FILES: src/Encina.gRPC/GrpcMediatorService.cs, src/Encina.gRPC/ServiceCollectionExtensions.cs,
src/Encina.Messaging/RuntimeTypeRequestDispatcher.cs, src/Encina.SignalR/SignalROptions.cs
```

</details>

### Phase 3: Option C, cache today's code (one pull request)

<details>
<summary><strong>Tasks</strong></summary>

Gate: the gRPC half of #2404 merged, so that only allowed types reach the cache (Design Choice 2). #3383 is not part of this option.

1. **Modify** `GrpcMediatorService.cs`:
   - two `static readonly ConcurrentDictionary<Type, ...>` fields: send entries `(MethodInfo ClosedSend, Type ResponseType, MethodInfo ClosedAwait)` and publish entries `MethodInfo ClosedPublish`;
   - the two open `IEncina` methods become `static readonly` fields;
   - fill with `GetOrAdd` only after the type passed the allow-list; never store a failed lookup.
2. **Modify** `Encina.gRPC.csproj` (`InternalsVisibleTo` for `Encina.UnitTests`) and `GrpcEncinaServiceDispatchTests.cs`: one entry per type after repeated calls, none for an unknown or unexposed name, concurrent first calls succeed. Tests must not depend on the static cache being empty.
3. **Create** `GrpcDispatchBenchmarks.cs` and **modify** `Encina.Benchmarks.csproj` (as in Phase 2, step 7).
4. **Modify** the manifest and **create** `changelog.d/708-grpc-reflection-cache.changed.md`.

About 8 files, counting the load-test justification named below. Target: `GrpcMediatorService.cs` keeps unit 95 (drives every new cache branch) and guard 11 (the public arguments do not change); contract, property and integration stay 0 (no second implementation, no invariant over generated input, no external system).

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: issue #708, D1 = C. Plan docs/plans/grpc-reflection-method-cache-implementation-plan-708.md.
The gRPC allow-list of #2404 is merged.
TASK: memoize the Send/Publish lookup, the response type and the generic closings, keyed by Type.
KEY RULES: cache only types the allow-list accepted; never key on a string; never cache a failure;
thread safe; same error codes; no new public type, option or log event; do not fix #3383 here;
CRAP at most 10; per-flag targets of the manifest.
REFERENCE FILES: src/Encina.gRPC/GrpcMediatorService.cs, tests/Encina.UnitTests/gRPC/GrpcEncinaServiceDispatchTests.cs
```

</details>

Testing obligations under B and C: unit and guard as listed; contract tests are not required (no new public contract); property tests only under B (Phase 2, step 9); integration tests are not applicable (no external system); load tests get a justification file `tests/Encina.LoadTests/gRPC/GrpcDispatch.md` (a read of a filled table has no contention to measure), counted within the 15-file limit; the benchmark is implemented because dispatch runs on every call.

Documentation under B and C: the changelog fragment is enough. No public API, README, ADR, ROADMAP or INVENTORY change. Verify with `dotnet build Encina.slnx --configuration Release` (0 warnings) and the unit, guard and benchmark (`--list flat`) projects.

---

## Research

### Relevant Standards & Specifications

| Source | Rule that applies |
|---|---|
| `AGENTS.md` §3 | Fail closed; every line serves a current purpose |
| `AGENTS.md` §9 | Per-flag targets; CRAP at most 10 on changed methods |
| SPEC-000 DEC-009, REQ-030 | gRPC stays in 1.0 |
| External standard | None applies |

### Existing Encina Infrastructure to Leverage

| Component | Location | Use |
|---|---|---|
| `IEncina.Send` / `Publish` | `src/Encina/Abstractions/IEncina.cs` | `Send<TResponse>` has one generic parameter; `Publish<TNotification>` one |
| `CachingTypeResolver`, `ITypeResolver` | `src/Encina.gRPC/` | Today's name lookup; #2404 bounds it |
| `RuntimeTypeRequestDispatcher` | `src/Encina.Messaging/` | Model of a typed send for a run-time type |
| `SignalROptions.AllowRequest` | `src/Encina.SignalR/` | Model of the allow-list registration |
| Characterization tests of #4659 | `tests/Encina.UnitTests/gRPC/` | Pin today's behaviour |

### Event ID Allocation

| Package | Range | Notes |
|---|---|---|
| `Encina.gRPC` | none requested | No new log event. `GRpc` is 4500-4549 in `EventIdRanges.cs`; open PR #5042 moves it to 40400-40449, so rebase on it if it merges first |

### Estimated File Count

| Category | Option A | Option B | Option C |
|---|--:|--:|--:|
| Source and csproj | 0 | 4 | 2 |
| Tests (unit, guard, property) | 0 | 6 | 1 |
| Benchmark | 0 | 2 | 2 |
| Manifest, changelog, load justification | 0 | 3 | 3 |
| **Total** | **0** | **15** | **8** |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 10 / C# 14, pre-1.0, Railway Oriented Programming. Issue #708.
Related: #2404 (allow-list), #3383 (value-type responses), #3400 (package shape), #196 (typed gRPC plan).
IMPLEMENTATION OVERVIEW: read the maintainer's answer to D1; without one, stop. A: change nothing, draft the
closing comment. B: after #2404 and #3383, store a typed dispatch delegate per allowed type and delete the
per-call reflection. C: after #2404, memoize lookups and closings keyed by allowed Type.
KEY PATTERNS: host-registered Type as the only key; fail closed; no new public surface or log event;
EncinaError.Message never logged; per-flag manifest targets; guard tests in Encina.GuardTests; at most 15 files.
REFERENCE FILES: src/Encina.gRPC/GrpcMediatorService.cs, src/Encina.gRPC/CachingTypeResolver.cs,
src/Encina.gRPC/ServiceCollectionExtensions.cs, .github/coverage-manifest/Encina.gRPC.json,
docs/plans/grpc-strong-typing-streaming-implementation-plan-196.md
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | An internal reflection table, not application data; `ICacheProvider` does not apply |
| 2 | OpenTelemetry | ❌ | No new operation; gRPC telemetry belongs to #725 |
| 3 | Structured Logging | ❌ | No new event |
| 4 | Health Checks | ❌ | No new dependency |
| 5 | Validation | ❌ | No new input; the allow-list is #2404's |
| 6 | Resilience | ❌ | No external call |
| 7 | Distributed Locks | ❌ | Process-local state |
| 8 | Transactions | ❌ | No persistence |
| 9 | Idempotency | ❌ | Dispatch behaviour unchanged |
| 10 | Multi-Tenancy | ❌ | Types are not tenant data; the tenant stays in the request context |
| 11 | Module Isolation | ❌ | Exposure is per type; module rules stay in the pipeline |
| 12 | Audit Trail | ❌ | No state change or compliance event |

---

## Prerequisites & Dependencies

| Item | State on 2026-12-14 | Effect |
|---|---|---|
| D1 (this issue) | Open, `needs-decision` | Blocks every phase |
| #2404 (allow-list, gRPC half) | Open; where it is fixed is #3400 D-3, not decided | Blocks B and C |
| #3383 (value-type responses) | Open; the `Action<object>` cast is still at line 325 | Blocks B |
| #3400 (shape of the package) | D-1g decided 2026-12-10 (full build); D-3 and D-14 open | Context for D1 |
| #196 (typed gRPC, plan merged in PR #4946) | Open; its Design Choice 6 (the bridge) is pending | Decides whether B and C code survives |
| #5042 (EventId move) | Open pull request | Rebase only |
| #3170 (Native AOT spike) | Open | B still closes generics by reflection once at registration, so it does not remove every AOT finding |

## Next Steps

1. When work on #708 starts, ask the maintainer D1 (and #196 Design Choice 6, which answers most of it) and record it in a `## Maintainer Decisions` section.
2. Run the matching phase. Under B or C, check the gates and measure the sizes again before the brief.
