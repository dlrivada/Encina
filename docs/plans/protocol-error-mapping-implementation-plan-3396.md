# Implementation Plan: gRPC and GraphQL protocol error mapping

> **Issue**: [#3396](https://github.com/dlrivada/Encina/issues/3396) (#3429 was closed as its duplicate; this plan covers #3396 only)
> **Type**: Feature
> **Complexity**: Medium (4 phases; 2 packages; 3 pull requests of 15, 15 and 3 files)
> **Estimated Scope**: about 550 lines of production code and 900 lines of tests
> **Status**: Plan only. Governed by the open spike [#3400](https://github.com/dlrivada/Encina/issues/3400); see Dilemma 1.

## Summary

`GrpcEncinaService.SendAsync` and `GraphQLEncinaBridge.QueryAsync/MutateAsync` return `Either<EncinaError, T>` and nothing in either package turns a `Left` into the protocol's error shape: there is no `RpcException`, no `StatusCode` and no HotChocolate `IErrorFilter`. `src/Encina.GraphQL/README.md` (lines 53, 137, 214-219) still teaches `throw new GraphQLException(error.Message)`, which sends the handler's free text to the client. ADR-062 already fixes one gRPC column and one GraphQL column of the category table; this plan implements those two columns, with the handler message protected by default.

- **What it builds**: `GrpcErrorStatus` (category to `Grpc.Core.StatusCode`) and `GrpcErrorMapper` (`EncinaError` to `RpcException`) in `Encina.gRPC`; `GraphQLErrorStatus` (category to `extensions.code`), `EncinaGraphQLException` and `EncinaGraphQLErrorFilter` in `Encina.GraphQL`; one opt-in per package that publishes the handler message only in Development, with a startup log.
- **Standards**: ADR-062 (category contract, gRPC and GraphQL columns), ADR-001/ADR-006 (ROP), `AGENTS.md` §3 (`EncinaError.Message` rule, fail closed), gRPC status codes, HotChocolate error filters.
- **Affected packages**: `Encina.gRPC`, `Encina.GraphQL`. `Encina` core is unchanged (`GetCategory` and `ErrorCategory` exist).
- **Provider category**: transports (`AGENTS.md` §5), gRPC and GraphQL rows. No database code.
- **Delivery**: two pull requests, one per package (`AGENTS.md` §11: a worker's issue is one package): R1 gRPC (15 files, including the `docs/messaging/transports.md` gRPC section), R2a GraphQL (15 files, builds and tests alone; the README is one of them) and R2b the GraphQL integration test (3 files, needs R2a). The issue spans two packages, so the orchestrator splits it into sub-issues before the briefs.
- **Deferred acceptance items of #3396** (to be noted on the issue): the OpenTelemetry error-category tag goes to plan #725 (no span exists in either package); the integration test against a real gRPC server goes to #196 (no gRPC server exists in `Encina.gRPC`); both are Defer rows in the matrix and Phase 4.
- **Not touched**: `GrpcEncinaService.ExtractEitherResult` and the `dynamic` readers. #4659 split that method (PR #4676) and left its characterization tests; #3383 (value-type response) and #4511 (CRAP backlog, open until a CI Full run confirms it) own it. This plan adds code beside it and never edits it, so it cannot collide with those fixes.

## Design Choices

<details>
<summary><strong>1. Starting before the spike #3400 answers the shape question (D-1g and D-14)</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **a) Build the mapping now** | The mapping is needed under #3400 options (a), (b) and (d) (ADR-062 assigns the two columns to these packages); #195 and #196 depend on it; closes the leak in the READMEs | If the maintainer picks (c) (remove both packages from 1.0) the work is discarded |
| **b) Wait for #3400** | No chance of discarded work | #195 and #196 stay blocked on it; the README leak (#1396 lines) stays taught; the issue is `p1-recommended` in v0.18.0 |

### Chosen Option: **a) Build the mapping now** (recommended, pending the maintainer)

### Rationale
Under (a) of #3400 the mapping is part of "fix the thin adapter". Under (b) #195/#196 reuse it, so it is not thrown away. Under (d) it ships at 1.0. Only (c) wastes it. #3400 says "#3396 moves into the build if a package is rebuilt"; this plan keeps the mapping standalone, so a rebuild reuses it. The stub methods of D-14 (`StreamAsync`, `SubscribeAsync`) return `Left` with an `Internal` category today and answer `INTERNAL` through this mapping; their removal (#3400 D-14 (a)) needs no change here.

**Class**: Dilemma (owned by #3400; this plan only records the outcomes that affect it)

</details>

<details>
<summary><strong>2. Does the handler message ever reach the client? (the opt-in)</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **a) Never** (no option; the client gets the generic category text only) | Fail closed with no switch to forget; nothing to warn about | No way to see the handler text while debugging through Nitro or a gRPC client; REST has an option and the two bridges would differ |
| **b) Opt-in `IncludeErrorMessage`, default false, honoured only in the Development environment, ignored elsewhere, one startup log either way** | Same semantics as `EncinaAspNetCoreOptions.IncludeErrorMessageInProblemDetails` (`ProblemDetailsStartupWarningService`); a production host cannot leak by mistake; the issue and plans #195/#196 assume it | A message still reaches a client in Development; one more option and a hosted service per package |
| **c) Opt-in honoured in any environment** | Simplest | A production host can publish handler text (patient names, ids) to unauthenticated clients; Rejected, not a rule violation: REST (closed bug #2649, `ProblemDetailsExtensions.ShouldExposeErrorMessage`, `ProblemDetailsStartupWarningService`) already limits the option to Development, so (c) would make the bridges less safe than REST |

### Chosen Option: **b) Development-only opt-in** (recommended, pending the maintainer)

### Rationale
(a) wins in a deployment where even development clients are shared with third parties. (b) wins where developers debug against a local host, which is the REST precedent (closed bug #2649). Only the `EncinaError.Message` text is ever published: exception text never is, and `IncludeExceptionDetails` of `EncinaGraphQLOptions` (read by no code today) stays out of this plan; #195 phase G1 deletes it, and if #195 is closed the first PR of #3400's child issues does. If the maintainer picks (a), the option, the hosted service, the two `Log` warnings and `EncinaGraphQLOptions`/`EncinaGrpcOptions` changes disappear from R1 and R2.

**Class**: Dilemma (valid options (a) and (b); (c) is rejected by the REST precedent #2649). This departs from the issue text, which lists "default off, opt-in" as Settled with no open choices: the plan narrows it to Development-only. The EventId and delivery row 6 below depends on the outcome: under (a) ids 4511, 4512, 4564, 4565 and the hosted services disappear.

</details>

<details>
<summary><strong>3. How a GraphQL resolver hands a <code>Left</code> to the error filter</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **a) Throw `EncinaGraphQLException(EncinaError)` from the resolver; `EncinaGraphQLErrorFilter` maps it** | The only HotChocolate hook that sees every error, including unhandled exceptions, so one filter masks everything; matches the issue and the README shape | An exception at the protocol edge; ADR-006 forbids exceptions for business logic inside the pipeline, not translation at the transport boundary |
| **b) `IResolverContext.ReportError(IError)` and return `null`** | No exception | Every field type must be nullable; no hook masks other exceptions; each resolver repeats the mapping |
| **c) Mutation-convention error unions** | Typed errors for clients | Needs a schema design that belongs to #195 phase 2 and a type per error category |

### Chosen Option: **a) Throw a typed exception handled by the filter** (recommended, pending the maintainer)

### Rationale
(a) wins for hosts that write resolvers by hand today (the README shape). (b) wins for schemas that already model nullable payloads. (c) wins when clients need typed errors, and #195 may add it on top of `GraphQLErrorStatus`. The exception carries the `EncinaError` and a generic `Message` (the category text), never the handler text, so a logger that prints `ex.Message` is safe; the filter alone decides whether the handler text is added.

**Class**: Dilemma

</details>

<details>
<summary><strong>4. gRPC: the mapping is a separate mapper, the bridge signature stays</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **a) `GrpcErrorMapper.ToRpcException(EncinaError)`, called by the host service or by the #196 interceptor; `IGrpcEncinaService` unchanged** | Keeps ROP (`Either`) on the bridge; reused by #196 | The host must call it |
| **b) `GrpcEncinaService` throws `RpcException`** | Host code never sees a `Left` | Breaks the `Either` contract of the public interface (ADR-001, ADR-006), edits `ExtractEitherResult` territory (#4659, #3383) and removes the information needed by non-gRPC callers |

### Chosen Option: **a) Separate mapper**

### Rationale
The issue's settled choice 2 keeps the bridge signature, but its wording applies the mapping "inside the bridge adapter" and its Proposed Solution has the adapter throw `RpcException`. This plan diverges from that wording on purpose: the package has no gRPC server today (no `ServiceBase`, no `MapGrpcService`), so there is no adapter that could throw, and a throwing `GrpcEncinaService` would break the `Either` contract. A comment on #3396 records the divergence.

**Class**: Settled
**Settled by**: ADR-001, ADR-006, AGENTS.md §3 (Railway Oriented Programming), #3396 issue body (settled choice 2)
**Verified**: pending adversarial-reviewer

</details>

<details>
<summary><strong>5. What the client sees: category-derived values only, as arrays, never the Encina code</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **a) gRPC `StatusCode` and GraphQL `extensions.code` from the ADR-062 columns; generic English text per category; the Encina error code only in logs** | The table is already decided; the code reveals the subsystem that failed (#3426); constant per category | Clients cannot branch on the internal code |
| **b) Also publish the Encina error code** | Clients can branch finely | Leaks internals; #3426 (open) decides this for HTTP |

### Chosen Option: **a) Category-derived values only**

### Rationale
ADR-062 gives one value per category per protocol. Each table is an array indexed by `(int)ErrorCategory`, never a `switch` (ADR-062, CRAP gate). A value outside the enum answers `Internal`/`INTERNAL`. `FailedPrecondition` has its row (gRPC `FAILED_PRECONDITION`, GraphQL `FAILED_PRECONDITION`) and no producer uses it before #3420 (R2). If #3426 later allows codes, it adds a field; nothing here blocks that.

**Class**: Settled
**Settled by**: ADR-062 (table, "Each table is an array"), AGENTS.md §3 (`EncinaError.Message` rule), #3426
**Verified**: pending adversarial-reviewer

</details>

<details>
<summary><strong>6. Delivery: two pull requests, EventIds inside the existing ranges</strong></summary>

### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **a) Three pull requests (R1 gRPC, R2a GraphQL, R2b GraphQL integration test with the test-project reference); EventIds inside the existing `GRpc` and `GraphQL` ranges (conditional on Dilemmas 2 and 3)** | Each at most 15 files; one package each; no new range or registry block | The orchestrator opens two sub-issues |
| **b) One pull request for both packages** | One review | About 28 files, over the size limit; needs `size-exception-approved` |

### Chosen Option: **a) Two pull requests, existing ranges**

### Rationale
EventIds: gRPC 4511-4512 inside `GRpc` 4500-4549, GraphQL 4564-4566 inside `GraphQL` 4550-4599; #4007 TR-2 moves both ranges to 40400-40499 and the same offsets apply.

**Class**: Trivial
**Settled by**: AGENTS.md §11 (one package per pull request, at most 15 files), AGENTS.md §7 (use the package's registered range, pack sequentially)
**Verified**: pending adversarial-reviewer

</details>

## Implementation Phases

Gates: R1 and R2a are independent; R2b needs R2a; neither waits for #3383 or #4511. #195 and #196 start after the matching pull request merges.

### Phase 1: gRPC status table and mapper (pull request R1)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.gRPC/GrpcErrorStatus.cs` (`public static class GrpcErrorStatus`; `StatusCode GetStatusCode(ErrorCategory category)` over a `StatusCode[]` indexed by `(int)category`, unknown value gives `StatusCode.Internal`; `StatusCode GetStatusCode(this EncinaError error)` calls `error.GetCategory()`; `string GetGenericMessage(ErrorCategory)` over a `string[]`). The rows are the gRPC column of ADR-062: `Internal`, `Validation` and `InvalidRequest` `InvalidArgument`, `Unauthenticated`, `Forbidden` `PermissionDenied`, `NotFound`, `Conflict` `Aborted`, `AlreadyExists`, `FailedPrecondition`, `RateLimited` `ResourceExhausted`, `Unavailable`, `Timeout` `DeadlineExceeded`, `UpstreamFailure` `Unavailable`, `Cancelled`.
2. **Create** `src/Encina.gRPC/GrpcErrorMapper.cs` (`public sealed class GrpcErrorMapper`, constructor `(IOptions<EncinaGrpcOptions> options, IHostEnvironment? environment = null)`; `RpcException ToRpcException(EncinaError error)`): status from `GrpcErrorStatus`, detail the generic text, plus the `error.Message` only when `IncludeErrorMessage` is true and the environment is Development (no environment counts as not Development). It never reads exception text. `EncinaError` is a `readonly record struct`, so `default` is a valid input and maps to `INTERNAL` (no null check).
3. **Create** `src/Encina.gRPC/GrpcErrorMessageStartupWarningService.cs` (`internal sealed class ... : IHostedService`; model `ProblemDetailsStartupWarningService`): one log when `IncludeErrorMessage` is true, honoured or ignored.
4. **Modify** `EncinaGrpcOptions.cs` (`bool IncludeErrorMessage`, default false, XML docs say Development only), `ServiceCollectionExtensions.cs` (`TryAddSingleton<GrpcErrorMapper>()`, `AddHostedService` for the warning, copy the new option into `Configure`), `Log.cs` (4511 option honoured, 4512 option ignored; docs name the range).
5. **Modify** `docs/engineering/eventid-block-registry.md` (inside-range claims rows for 4511-4512 and, from R2, 4564-4566), `.github/coverage-manifest/Encina.gRPC.json`, and add `changelog.d/3396-grpc-error-mapping.added.md` (both through the specialists).
6. Tests: the table in Phase 4.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```text
CONTEXT: Encina.gRPC (net11.0, C# 14, nullable). Issue #3396, plan docs/plans/protocol-error-mapping-implementation-plan-3396.md. ADR-062 gRPC column. GrpcEncinaService returns Either; do NOT edit GrpcMediatorService.cs (ExtractEitherResult was split by #4659; #3383 and #4511 own it).
TASK: add GrpcErrorStatus (array indexed by (int)ErrorCategory, unknown -> Internal), GrpcErrorMapper (EncinaError -> RpcException), the IncludeErrorMessage option (Development only), its startup hosted service, DI and EventIds 4511-4512.
KEY RULES: never read or log EncinaError.Message except in the Development opt-in; exceptions to logs through ForLogging(); no switch for the table; XML docs with examples; EncinaError is a record struct (test default); guard tests in Encina.GuardTests; CRAP <= 10; zero warnings.
REFERENCE FILES: src/Encina.AspNetCore/ProblemDetailsStartupWarningService.cs, src/Encina/Errors/ErrorCategoryHttp.cs, docs/architecture/adr/062-error-category-contract.md, src/Encina.gRPC/EncinaGrpcOptions.cs
```

</details>

### Phase 2: GraphQL status table, exception and error filter (pull request R2)

<details>
<summary><strong>Tasks</strong></summary>

1. **Create** `src/Encina.GraphQL/GraphQLErrorStatus.cs` (`public static class GraphQLErrorStatus`; `string GetCode(ErrorCategory)` over a `string[]` of the ADR-062 column: `INTERNAL_SERVER_ERROR`, `BAD_USER_INPUT`, `BAD_REQUEST`, `UNAUTHENTICATED`, `FORBIDDEN`, `NOT_FOUND`, `CONFLICT`, `CONFLICT`, `FAILED_PRECONDITION`, `RATE_LIMITED`, `UNAVAILABLE`, `TIMEOUT`, `BAD_GATEWAY`, `CANCELLED`; `GetGenericMessage`).
2. **Create** `src/Encina.GraphQL/EncinaGraphQLException.cs` (`public sealed class EncinaGraphQLException : Exception`, constructor `(EncinaError error)`, property `EncinaError Error`; `Message` is the generic category text, never the handler text).
3. **Create** `src/Encina.GraphQL/EncinaGraphQLErrorFilter.cs` (`public sealed class EncinaGraphQLErrorFilter : IErrorFilter`, constructor `(IOptions<EncinaGraphQLOptions>, IHostEnvironment? , ILogger<EncinaGraphQLErrorFilter>)`; `IError OnError(IError error)`): an `EncinaGraphQLException` becomes `ErrorBuilder.FromError(error).SetMessage(generic or, under the Development opt-in, Error.Message).SetCode(GraphQLErrorStatus.GetCode(category)).RemoveException()`; any other exception is masked to `INTERNAL_SERVER_ERROR` with a generic message and logged by exception type through `ForLogging()` (EventId 4566); the stack trace, inner exceptions and exception message never reach the client.
4. **Create** `src/Encina.GraphQL/GraphQLErrorMessageStartupWarningService.cs` (as in Phase 1).
5. **Modify** `EncinaGraphQLOptions.cs` (`IncludeErrorMessage`), `ServiceCollectionExtensions.cs` (register the filter singleton and the hosted service; add `IRequestExecutorBuilder AddEncinaErrorFilter(this IRequestExecutorBuilder builder)` in the same static class: `builder.AddErrorFilter(sp => sp.GetRequiredService<EncinaGraphQLErrorFilter>())`), `Log.cs` (4564 honoured, 4565 ignored, 4566 unhandled resolver exception).
6. **Modify** `src/Encina.GraphQL/README.md` through `docs-writer`: replace `throw new GraphQLException(error.Message)` (lines 53, 137, 214-219) with `throw new EncinaGraphQLException(error)`, add the filter and the opt-in. Those lines are also the subject of #1396, which still owns the EF Core README; whichever pull request merges first resolves them, the other rebases.
7. Registry row, manifest and `changelog.d/3396-graphql-error-mapping.added.md` through the specialists.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 2</strong></summary>

```text
CONTEXT: Encina.GraphQL (HotChocolate 15, net11.0). Issue #3396, plan docs/plans/protocol-error-mapping-implementation-plan-3396.md; Phase 1 pattern. ADR-062 GraphQL column.
TASK: add GraphQLErrorStatus, EncinaGraphQLException, EncinaGraphQLErrorFilter (IErrorFilter), the Development-only IncludeErrorMessage option with its startup hosted service, AddEncinaErrorFilter, EventIds 4564-4566.
KEY RULES: the handler message reaches the client only through the opt-in in Development; exception text and stack traces never; unknown exceptions masked to INTERNAL_SERVER_ERROR; exceptions to logs through ForLogging(); tables are arrays; do not delete IncludeExceptionDetails (plan #195 owns it); XML docs; CRAP <= 10.
REFERENCE FILES: src/Encina.GraphQL/GraphQLMediatorBridge.cs, src/Encina.GraphQL/README.md, src/Encina.AspNetCore/ProblemDetailsStartupWarningService.cs, docs/architecture/adr/062-error-category-contract.md
```

</details>

### Phase 3: Cross-cutting integration and observability

<details>
<summary><strong>Tasks</strong></summary>

1. Logging: the four warnings above and one error log, all `[LoggerMessage]` in each package's `Log.cs`; only the error code or the exception type is logged (the existing `QueryFailed` logs `GetEncinaCode()`, kept).
2. OpenTelemetry: neither package has an `ActivitySource` today; the category tag on the call span needs the spans of plan #725 (transport OpenTelemetry), so it is deferred to #725, which tags `encina.error.category` and never the message.
3. Idempotency, tenancy, audit stay in the request pipeline behind `IEncina.Send`.

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 3</strong></summary>

```text
CONTEXT: Phases 1 and 2 merged in their packages.
TASK: verify only the error code or exception type is logged; confirm no ActivitySource is added here (deferred to #725); update the registry rows.
KEY RULES: AGENTS.md §3 EncinaError.Message rule; EventIds in range; sequential packing.
REFERENCE FILES: docs/engineering/eventid-block-registry.md, docs/plans/transport-opentelemetry-implementation-plan-725.md
```

</details>

### Phase 4: Testing and documentation

<details>
<summary><strong>Tasks</strong></summary>

1. **Unit** (`tests/Encina.UnitTests/gRPC/GrpcErrorStatusTests.cs`, `GrpcErrorMapperTests.cs`; `tests/Encina.UnitTests/GraphQL/GraphQLErrorMappingTests.cs`): every category row, a value outside the enum, `default(EncinaError)`; the detail and `Message` never carry the handler text unless the opt-in is set in Development; the opt-in is ignored in Production and with no environment; the filter masks an arbitrary exception and removes the exception from the client error; `ForLogging()` used (a logger test).
2. **Guard** (modify `tests/Encina.GuardTests/gRPC/GrpcGuardTests.cs` and `GraphQL/GraphQLGuardTests.cs`): null `IOptions`, null logger where the constructor takes one (not `GrpcErrorMapper`), null `IRequestExecutorBuilder`, null `IErrorFilter` input error; `IHostEnvironment?` and `EncinaError` (a struct) get tests of the valid result, not exceptions.
3. **Contract** (see the file names below): every defined `ErrorCategory` (`Enum.GetValues`) has a non-empty gRPC value and a non-empty GraphQL code, and the pairs match the ADR-062 table; adding a category without a row fails the test.
   The contract test is one file per package (`tests/Encina.ContractTests/MessageBrokers/GrpcErrorMappingContractTests.cs` in R1, `GraphQLErrorMappingContractTests.cs` in R2a) so each pull request builds alone; the DI test (`ValidateOnBuild`, `ValidateScopes`) is a modification of the existing `tests/Encina.UnitTests/gRPC/ServiceCollectionExtensionsTests.cs` in R1 and a **new** file `tests/Encina.UnitTests/GraphQL/ServiceCollectionExtensionsTests.cs` in R2a (none exists today).
4. **Integration** (R2b, 3 files: `tests/Encina.IntegrationTests/GraphQL/EncinaGraphQLErrorFilterIntegrationTests.cs`, `tests/Encina.IntegrationTests/Encina.IntegrationTests.csproj` with the new `Encina.GraphQL` project reference, and the `Encina.GraphQL.json` manifest integration target): a real HotChocolate executor (in process, no container) with a resolver that throws `EncinaGraphQLException`; asserts `extensions.code`, the generic text and the opt-in cases. **Defer** (to #196, note on #3396): the gRPC integration test against a real server, because `Encina.gRPC` has no server (the host or #196 maps the service); until then unit and contract tests cover the mapper. R2a carries the filter's unit target alone; its integration target is set in R2b.
5. **Property**: not required (a finite function over a closed enum, covered by the contract test). **Load** and **Benchmark**: not required (an array lookup, no I/O).
6. **Documentation** (`docs-writer`): the GraphQL README (Phase 2, file of R2a), a gRPC section for host authors in `docs/messaging/transports.md` (assigned to R1; the sample at line 503 already shows only the code; replace it with the mapper), changelog fragments, `PublicAPI` lines where the packages track them (none today), XML docs with examples.
7. Verify: `dotnet build -c Release` with no warnings; `dotnet test` of the five projects; the per-file targets below measured with the `coverage-report.cs` per-file table; `crap-gate` clean.

**Per-file targets (numeric, per flag)**

| File | Unit | Guard | Contract | Integration | Justification |
|------|-----:|------:|---------:|------------:|---------------|
| `Encina.gRPC/GrpcErrorStatus.cs` | 100 | 0 | 100 | 0 | Pure table; no reference parameters, so no guard path; contract test covers each row |
| `Encina.gRPC/GrpcErrorMapper.cs` | 100 | 40 | 0 | 0 | Two small methods; the constructor checks are the guard lines |
| `Encina.gRPC/GrpcErrorMessageStartupWarningService.cs` | 100 | 40 | 0 | 0 | Four branches; constructor guards |
| `Encina.gRPC/EncinaGrpcOptions.cs`, `ServiceCollectionExtensions.cs`, `Log.cs` | 100 | 0 | 0 | 0 | Property and registration lines; `Log.cs` is excluded from coverage |
| `Encina.GraphQL/GraphQLErrorStatus.cs` | 100 | 0 | 100 | 0 | As the gRPC table |
| `Encina.GraphQL/EncinaGraphQLException.cs` | 100 | 0 | 0 | 0 | `EncinaError` is a struct, no null path |
| `Encina.GraphQL/EncinaGraphQLErrorFilter.cs` | 95 | 40 | 0 | 90 | Unit covers each branch; the executor covers the real error path; the unreached lines are `Log` calls |
| `Encina.GraphQL/GraphQLErrorMessageStartupWarningService.cs` | 100 | 40 | 0 | 0 | As the gRPC service |
| `Encina.GraphQL/ServiceCollectionExtensions.cs` | 100 | 30 | 0 | 0 | One more extension; DI test with `ValidateOnBuild` and `ValidateScopes` |

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 4</strong></summary>

```text
CONTEXT: Phases 1-3 of docs/plans/protocol-error-mapping-implementation-plan-3396.md merged in their pull request.
TASK: add the tests listed in Phase 4 and the manifest targets; build a DI test that builds the provider with ValidateOnBuild and ValidateScopes for AddEncinaGrpc and AddEncinaGraphQL (the mapper, the filter and the hosted services resolve).
KEY RULES: tests execute real code (no reflection-only tests); Shouldly through Encina.Testing.Shouldly; guard tests only in Encina.GuardTests; every category and the out-of-range value covered; AAA; no Thread.Sleep.
REFERENCE FILES: tests/Encina.UnitTests/gRPC/GrpcErrorCategoryTests.cs, tests/Encina.GuardTests/gRPC/GrpcGuardTests.cs, tests/Encina.IntegrationTests/Web/, .github/coverage-manifest/Encina.gRPC.json
```

</details>

## Research

### Relevant Standards & Specifications

| Standard | Relevance |
|----------|-----------|
| ADR-062 | Category contract; the gRPC and GraphQL columns this plan implements |
| ADR-001, ADR-006 | `Either` stays on the bridges |
| AGENTS.md §3 | `EncinaError.Message` never reaches logs or clients unprotected; fail closed; `ForLogging()` |
| gRPC status codes | `Grpc.Core.StatusCode` values of the table |
| HotChocolate `IErrorFilter` | The only hook that sees every error |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `ErrorCategory`, `GetCategory` | `src/Encina/Errors/ErrorCategory.cs`, `src/Encina/Results/EncinaErrors.cs` | Table index |
| `ErrorCategoryHttp` | `src/Encina/Errors/ErrorCategoryHttp.cs` | Model of an array-indexed column |
| `ProblemDetailsStartupWarningService` | `src/Encina.AspNetCore/` | Model of the opt-in and its startup log |
| `GrpcEncinaService`, `GraphQLEncinaBridge` | `src/Encina.gRPC/GrpcMediatorService.cs`, `src/Encina.GraphQL/GraphQLMediatorBridge.cs` | Producers of the `Left` (file names differ from type names, #3392) |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.gRPC` | existing `GRpc` 4500-4549 | 4500-4503 used; plan #196 (merged, PR #4946, a6e090faf) claims 4504-4510; this plan takes 4511-4512 so that the two plans cannot collide, leaving no gap once #196 lands. Verified against `docs/engineering/eventid-block-registry.md` (no claim in the inside-range table) and the open plan diffs. Rows are added in R1 |
| `Encina.GraphQL` | existing `GraphQL` 4550-4599 | 4550-4557 used; the #195 plan (plan only, PR #4945) claims 4558-4563; this plan takes 4564-4566. If #4007 TR-2 moves the ranges to 40400-40499 first, use the same offsets there |

### Estimated File Count

| Category | R1 gRPC | R2a GraphQL | R2b integration |
|----------|--------:|------------:|----------------:|
| Production (new) | 3 (`GrpcErrorStatus`, `GrpcErrorMapper`, `GrpcErrorMessageStartupWarningService`) | 4 (`GraphQLErrorStatus`, `EncinaGraphQLException`, `EncinaGraphQLErrorFilter`, `GraphQLErrorMessageStartupWarningService`) | 0 |
| Production (modified) | 3 (`EncinaGrpcOptions`, `ServiceCollectionExtensions`, `Log`) | 3 (same three in GraphQL) | 0 |
| Tests | 5 (`GrpcErrorStatusTests`, `GrpcErrorMapperTests`, `ServiceCollectionExtensionsTests` modified, `GrpcGuardTests` modified, `GrpcErrorMappingContractTests`) | 4 (`GraphQLErrorMappingTests`, `ServiceCollectionExtensionsTests` new, `GraphQLGuardTests` modified, `GraphQLErrorMappingContractTests`) | 2 (integration test, `Encina.IntegrationTests.csproj`) |
| Manifest, registry, changelog | 3 | 3 | 1 (manifest) |
| Documentation | 1 (`docs/messaging/transports.md`) | 1 (`src/Encina.GraphQL/README.md`) | 0 |
| **Total** | **15** | **15** | **3** |

Both R1 and R2a sit at the limit of 15 with no margin; if the implementation needs one more file, the extra file moves to a follow-up pull request (the README of R2a or the `transports.md` section of R1 first). `eventid-block-registry.md` is edited by R1 and R2a; the second to merge rebases.

### Interaction with the open plans #195 and #196

| Plan | Depends on this plan for | What it must not duplicate | Conflict to watch |
|------|--------------------------|----------------------------|-------------------|
| The #195 plan (merged, plan only, PR #4945) | The `ErrorCategory` to `extensions.code` mapping and the single handler-message opt-in (its Dilemma on error shape reuses #3396) | The filter and the opt-in; #195 resolvers throw `EncinaGraphQLException` | #195 deletes `IncludeExceptionDetails` in G1; EventIds 4558-4563 are its own; `EncinaFieldResolver` calls the mapping from here |
| #196 gRPC (merged, PR #4946; it already says the mapping belongs to #3396) | The `ErrorCategory` to `StatusCode` mapping (`GrpcErrorMapper`) used by its interceptor and dispatcher | The table and the opt-in; its interceptor calls `GrpcErrorMapper` | #196 phase 2 rewrites the `dynamic` readers of `ExtractEitherResult` (#3383); this plan never edits it; `EncinaGrpcOptions` is edited by both (rebase); #196 deletes or wires the seven dead options and may rename the file `GrpcMediatorService.cs` (#3392) |

If #3400 picks (c), both dependent plans and this one close together.

## Combined AI Agent Prompts

<details>
<summary><strong>Combined prompt for all phases</strong></summary>

```text
PROJECT CONTEXT: Encina, .NET 11 / C# 14, pre-1.0, Railway Oriented Programming. Issue #3396 (duplicate #3429 closed); spike #3400 pending; plans #195/#196 depend on this.
IMPLEMENTATION OVERVIEW: R1 gRPC: GrpcErrorStatus, GrpcErrorMapper, option, startup service, DI, EventIds 4511-4512. R2 GraphQL: GraphQLErrorStatus, EncinaGraphQLException, EncinaGraphQLErrorFilter, option, startup service, AddEncinaErrorFilter, README, EventIds 4564-4566. At most 15 files per pull request.
KEY PATTERNS: category arrays from ADR-062; fail closed; the handler message only through the Development opt-in; never exception text; ForLogging(); do not edit ExtractEitherResult (#4659, #3383, #4511); numeric per-file per-flag targets of Phase 4.
REFERENCE FILES: docs/architecture/adr/062-error-category-contract.md, src/Encina/Errors/ErrorCategoryHttp.cs, src/Encina.AspNetCore/ProblemDetailsStartupWarningService.cs, src/Encina.gRPC/, src/Encina.GraphQL/
```

</details>

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Mapping an error is a lookup; query caching sits behind `Send` |
| 2 | OpenTelemetry | ⏭️ | No `ActivitySource` in either package; the category tag belongs to the transport spans of plan #725 (issue exists); Defer for #3396, noted on the issue |
| 3 | Structured Logging | ✅ | Ids 4511-4512 and 4564-4566; code or exception type only |
| 4 | Health Checks | ❌ | No dependency to check (#196 owns the gRPC health protocol) |
| 5 | Validation | ❌ | Validation errors already arrive as `Left` with the `Validation` category and map to `INVALID_ARGUMENT` / `BAD_USER_INPUT` |
| 6 | Resilience | ❌ | #745 owns client resilience |
| 7 | Distributed Locks | ❌ | Stateless |
| 8 | Transactions | ❌ | No state |
| 9 | Idempotency | ❌ | Stays in the request pipeline |
| 10 | Multi-Tenancy | ❌ | The mapping reads no tenant data |
| 11 | Module Isolation | ❌ | Not module scoped |
| 12 | Audit Trail | ❌ | Denials are audited by the pipeline behaviors before the `Left` reaches the mapping |

## Prerequisites & Dependencies

| Item | State on 2026-12-09 | Effect |
|------|---------------------|--------|
| ADR-062 and `ErrorCategory`, `GetCategory` | Merged | The tables |
| #3400 (shape of both packages) | Open | Dilemma 1; (c) discards this work |
| #3383 (value-type response), #4659 (split, closed, PR #4676), #4511 (CRAP backlog, closed) | #3383 open | Not touched here; `GrpcEncinaServiceResponseExtractionTests` keep pinning `ExtractEitherResult` |
| #3426 (error codes visible to clients) | Open | Choice 5 publishes none; additive later |
| #3420 (`FailedPrecondition` owner) | Open | Row exists; no producer uses it |
| #3731 (categories of the transports) | Open | `GRPC_*` and `GRAPHQL_*` already carry a category (see `GrpcErrorCategoryTests`) |
| #1396, #1624 | Open | README lines 53, 137, 214-219 (R2 rewrites them); the transports sample compile error is #1624 |
| #195, #196 | #195 plan merged, plan only (PR #4945); #196 plan merged (PR #4946); neither implemented | Consume this work |

## Next Steps

1. Answer #3400 and, when work on #3396 starts, Dilemmas 2 and 3; record them in `## Maintainer Decisions`.
2. The orchestrator splits #3396 into two sub-issues (R1 gRPC, R2 GraphQL), each with an exact file list, before the briefs.
3. Comment on #3396 linking this plan.

## Maintainer Decisions

Dilemma 1 is owned by #3400. Dilemmas 2 and 3 get their dated entries when work on #3396 starts; until then each is recommended and pending the maintainer.
