# Implementation Plan: Dapr follow-ups, workflows, secrets, bindings, cross-service handler invocation, invocation audit and actors

> **Issue**: [#4597](https://github.com/dlrivada/Encina/issues/4597)
> **Type**: Feature
> **Verified against**: origin/main `dd6017116` (2026-11-30)
> **Complexity**: High (7 phases, 15 pull requests of 11, 12, 8, 13, 7, 14, 7, 14, 10, 8, 13, 12, 13, 8 and 5 files; the actors phase is conditional on a Dilemma)
> **Estimated Scope**: about 1,900 lines of production code and about 3,600 lines of tests across five new packages (six with actors)
> **Family**: Dapr (#387 core and state stores, #242 pub/sub, #4598 tenant-aware state stores, #4593 Event Mesh adapter). Related: #388 (virtual actors), #382 (`SendToService`), #4363 (tenant and module metadata of new transports).

---

## Summary

The plan of #387 delivers `Encina.Dapr` (sidecar client, health check, service invocation with an allow-list) and the state-store Outbox, Inbox and Saga stores, and records as omissions the items its duplicates (#420, #450) listed. This issue delivers them: Dapr Workflows, a Dapr provider for `Encina.Security.Secrets`, bindings as triggers, cross-service handler invocation, an audit of invocations, and Dapr Actors (conditional). State of `origin/main` (`dd6017116`):

- No Dapr code exists: `src/` has no `Encina.Dapr` (case-insensitive grep for `dapr` over `src` finds nothing), and `Directory.Packages.props` pins only `Dapr.Client` and `Dapr.AspNetCore` at 1.16.1 (no `Dapr.Workflow`, no `Dapr.Actors`, no `Dapr.Messaging`). `Encina.Dapr`, `EncinaDaprOptions` (with `AllowedAppIds` and `InvocationTimeout`), `IDaprServiceInvoker` and the EventId range `DaprCore` 80250-80299 (ids 80250-80252 used) are the plan of #387, merged and not implemented; every phase here starts after #387 pull requests 1 to 3 (Prerequisites).
- Existing code this plan builds on, verified on `main`: `IRequestContextScopeFactory` (`src/Encina/Identity/IRequestContextScopeFactory.cs`, `RunAsServiceAsync`, `RunAsPrincipalAsync`, `RunInboundAsync`, `RunRestoredAsync`; background work runs inside a declared service identity, refusals are `Left` values); `ISecretReader` (`src/Encina.Security.Secrets/Abstractions/ISecretReader.cs`, `GetSecretAsync` returning `ValueTask<Either<EncinaError, string>>`) and `AddEncinaSecrets<TReader>` (`src/Encina.Security.Secrets/ServiceCollectionExtensions.cs` line 109), the pattern of `src/Encina.Security.Secrets.AzureKeyVault`; `IOperationAuditStore.RecordAsync(OperationAuditEntry, ...)` with `OperationAuditEntry` (required `Id`, `CorrelationId`, `Action`, `EntityType`, `Outcome`, `TimestampUtc`, `StartedAtUtc`, `CompletedAtUtc`) and `OperationAuditOptions.FailureMode` (`FailClosed` default, `BestEffort`, `src/Encina.Security.Audit/OperationAuditOptions.cs` line 87); `ErrorCategoryHttp.GetStatusCode(EncinaError)` (`src/Encina/Errors/ErrorCategoryHttp.cs` line 96). `ITenantContext` does not exist (grep of `src`); the tenancy signal is `MultiTenancyMarker` and the ambient tenant is `IRequestContext.TenantId`.
- The Dapr APIs each item uses (workflows through `Dapr.Workflow`, actors through `Dapr.Actors`, the secrets and input-binding building blocks) exist in the 1.19.x SDK line that #387 verified on NuGet on 2026-11-20 for `Dapr.Workflow` and `Dapr.Actors`; every phase starts with a probe test, recorded in its pull request, that confirms the pinned SDK's member shapes (as #242 does for its subscribe seam). The Dapr secrets building block exposes get and bulk-get only; no write.
- The actors contract is #388's `Encina.Actors` (`ActorId`, `IEncinaActor`, `IActorSystem.GetActor<TActor>(ActorId)`, written runtime-neutral so a Dapr adapter can implement it); the remote handler protocol is the open question of `SendToService` in the #382 plan (its Design Choice 5 defers it to the transports and #1233).

Delivered: five packages, `Encina.Dapr.Workflows`, `Encina.Security.Secrets.Dapr`, `Encina.Dapr.Bindings`, `Encina.Dapr.Invocation` and `Encina.Dapr.Audit`, and (if the maintainer chooses it) `Encina.Dapr.Actors`; each registers every option and dependency it resolves with a DI test, runs background work under a declared service identity, fails closed, and carries its own unit, guard, contract and `daprd` integration tests. No lock provider and no cache provider is added (the sets of AGENTS.md section 5 stay closed); a state-store lock or cache backend is not part of this plan.

**Provider category**: none of the Encina categories (Dapr building blocks are not database, cache, lock, transport or validation providers). The secrets provider joins the `Encina.Security.Secrets` provider family beside AzureKeyVault, AwsSecretsManager, GoogleCloudSecretManager and HashiCorpVault; the transport rule is met by #242.

**Shared pieces and order**: #387 owns `Encina.Dapr`, `EncinaDaprOptions`, the invoker and the error-code and log files it creates; this plan adds new packages and edits `EncinaDaprOptions` only in Phase 4 (one option). #388 owns `Encina.Actors`. Order: workflows, secrets, bindings, invocation, audit (the audit decorates the invoker and the endpoint of Phase 4), then actors if chosen, then documentation.

---

## Design Choices

<details>
<summary><strong>1. One umbrella plan or one plan per item (Dilemma D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) This plan covers all six items as phases, each phase detailed enough to brief a worker; the orchestrator splits each phase into worker-sized sub-issues (at most 15 files) when it is picked up** | One place for the shared decisions (identity, EventIds, order, package layout); the family stays consistent | A long plan; its Dilemmas are answered together when the first item starts |
| **B) One plan per item, written when the item is picked up (the issue's "one plan per item, in this order")** | Each plan is short and current when work starts | Shared decisions are repeated or drift; the issue stays without a plan on `main` meanwhile |

### Chosen Option: **A, an umbrella plan with a phase per item** (recommended, pending the maintainer)

### Rationale

A wins because the items share the identity model, the EventId slice and the package conventions, and #4255 asks for a plan on `main` with the issue; B wins if the maintainer wants each item's design reviewed only when it starts, in which case each phase below becomes that item's plan unchanged.

**Class:** Dilemma

</details>

<details>
<summary><strong>2. Workflows: integration or a second saga model (Dilemma D2, the issue's D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Integration only: an activity that runs an Encina request, a starter that schedules a workflow, and failure details carrying error codes; `SagaOrchestrator` and the saga stores stay the saga model** | One saga model; Dapr workflows orchestrate Encina handlers where an application already uses them; small | An application wanting Dapr's durable saga must write its workflow code itself |
| **B) A saga backend: Encina saga definitions executed as Dapr workflows, with `ISagaStore`-like state in the workflow history** | Durable execution and history managed by Dapr | A second saga model beside `SagaOrchestrator` and its compensation transaction (#720); an unplanned mapping of saga steps to activities |

### Chosen Option: **A, integration only** (recommended, pending the maintainer)

### Rationale

A wins for the general case: workflows and sagas stay separate patterns (AGENTS.md section 3 lists them as different patterns); B wins for a team that standardizes on Dapr and wants Dapr's replay and history as the saga log. B would be its own plan after #720. An activity's failure details hold the error code only, because the workflow history is plaintext storage (the `EncinaError.Message` rule).

**Class:** Dilemma

</details>

<details>
<summary><strong>3. Identity and tenant of background Dapr work</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Workflow activities and binding triggers run inside `IRequestContextScopeFactory.RunAsServiceAsync(serviceId, work, new IdentityScopeOptions(TenantId: tenant), ct)` with a service identity the application declared (`AddEncinaServiceIdentity`) and named in the options; the tenant travels in the workflow input wrapper or the binding mapping, and with multi-tenancy on a missing tenant denies (`encina.dapr.tenant_required`, `InvalidRequest`, R3)** | The only way the scope API allows code to run as a declared service; an undeclared name is refused as a `Left`, so the gate fails closed; the tenant is restored explicitly | The application declares one identity per Dapr entry point |
| **B) Run with no identity** | Nothing to configure | Every gate sees an anonymous caller and denies; a work item that needs a tenant has none |

### Chosen Option: **A, a declared service identity per entry point**

### Rationale

`IRequestContextScopeFactory` documents itself as "the only way to run code as a declared service", with refusals (`UnknownServiceIdentity`, `ScopeConflict`) returned as `Left` values and an anonymous flow denied by every gate; AGENTS.md section 3 requires gates to fail closed when context is missing. Option B cannot work with any gate, so A is the only option that complies, whatever the Dilemmas answer.

**Class:** Settled
**Settled by:** `src/Encina/Identity/IRequestContextScopeFactory.cs` (type summary and `RunAsServiceAsync`); AGENTS.md section 3 (compliance and security gates fail closed)

</details>

<details>
<summary><strong>4. The secrets provider is read-only</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `DaprSecretProvider` implements `ISecretReader` only (`GetSecretAsync`, `GetSecretAsync<T>`), through `DaprClient.GetSecretAsync(storeName, key)`; no `ISecretWriter` or `ISecretRotator`** | Matches the building block, which has get and bulk-get and no write; no method that can only fail | An application that rotates secrets uses the cloud providers for that |
| **B) Also implement `ISecretWriter` and `ISecretRotator` by throwing or returning a "not supported" error** | Satisfies the AzureKeyVault shape | Methods that always fail are dead code, which AGENTS.md section 3 forbids |

### Chosen Option: **A, read-only**

### Rationale

The Dapr secrets API reference defines get and bulk-get; the existing providers implement the interfaces they can honor (`AzureKeyVaultSecretProvider` implements all three because Key Vault writes). `ISecretReader` is registered through `AddEncinaSecrets<TReader>`, which constrains only `ISecretReader` (`ServiceCollectionExtensions.cs` line 109 to 112).

**Class:** Settled
**Settled by:** Dapr secrets building block API reference (get and bulk-get only); `src/Encina.Security.Secrets/ServiceCollectionExtensions.cs` line 109 (`where TReader : class, ISecretReader`); AGENTS.md section 3 (no dead code)

</details>

<details>
<summary><strong>5. How a Dapr secret maps to the `string` of `GetSecretAsync` (Dilemma D3)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The secret name is the Dapr key; the value is the entry with the same name, otherwise the only entry; several entries and no match is `encina.secrets.dapr_ambiguous` (`InvalidRequest`, R3, constant message)** | Works for the common stores (Kubernetes, local file, environment) without syntax; no ambiguity is guessed | A multi-entry secret cannot be read as one string; `GetSecretAsync<T>` reads such a secret as JSON of all entries |
| **B) A `name/entry` syntax selects the entry** | Reads any entry | Secret keys of some stores contain `/`, so the syntax is ambiguous |

### Chosen Option: **A, same-name or only entry** (recommended, pending the maintainer)

### Rationale

A wins because it needs no escape rule and never guesses; B wins when the application's stores hold multi-entry secrets and its key names never contain `/`. A missing secret is `NotFound` (R1: the caller supplied the id) and a store failure is `Internal` (R4); no secret name or value appears in logs, errors or telemetry tags.

**Class:** Dilemma

</details>

<details>
<summary><strong>6. Bindings: input triggers only, authenticated, fail closed</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Input bindings as triggers: `MapEncinaDaprBinding<TRequest>(bindingName, mapper)` registers `POST /{bindingName}` (and the `OPTIONS` probe the sidecar sends), requires the Dapr app API token header, sends the mapped request through `IEncina.Send` under the declared identity of Design Choice 3, and returns a non-success status for a `Left`; a binding name not registered, a missing or wrong token (unless the explicit, logged opt-out `AllowUnauthenticatedBindings` is set) and a missing tenant are denied** | Meets "bindings as scheduled message triggers" (a cron binding fires a request); the endpoint is reachable only through the sidecar's token | The application sets an app API token on the sidecar |
| **B) Also output bindings (`InvokeBindingAsync`)** | Complete building block | Not asked by the issue; another allow-list design; no trigger semantics |

### Chosen Option: **A, input triggers with a token gate**

### Rationale

AGENTS.md section 3 makes security gates fail closed with an explicit, logged opt-out; an endpoint that any in-cluster caller can post to would let a request be injected under a service identity. Output bindings stay out of this plan.

**Class:** Settled
**Settled by:** AGENTS.md section 3 (compliance and security gates fail closed; the only opt-out is explicit and logged)

</details>

<details>
<summary><strong>7. Cross-service handler invocation: a Dapr-specific protocol now or the general one later (Dilemma D4)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A Dapr protocol over `IDaprServiceInvoker`: the callee registers named invocables (`AddEncinaDaprInvocable<TRequest, TResponse>("orders.get")`) and maps one endpoint `POST /encina/invoke/{name}`; the endpoint requires the app API token and a caller app id in `AllowedCallerAppIds` (empty denies), runs the request under the declared service identity mapped to that caller, takes the tenant from a header the caller's invoker sets (denied when tenancy is on and it is missing), and maps the `Left` to a status with `ErrorCategoryHttp`; the caller side is `IDaprHandlerClient.SendAsync` over the invoker's allow-list** | Delivers the carried item; names, not type names, cross the wire (no deserialization of arbitrary types); allow-lists on both sides; the peers are trusted only through Dapr's token and caller id | Invents the first remote protocol of Encina; trusted peers assert the tenant |
| **B) Wait for the general remote protocol that `SendToService` (the #382 plan, its Design Choice 5) leaves to the transports and #1233** | No second protocol to reconcile | The carried item stays open with no date |

### Chosen Option: **A, a Dapr protocol with named invocables** (recommended, pending the maintainer)

### Rationale

A wins because Dapr already provides discovery, mTLS and access policies, which are the hard parts of a protocol, and the invoker of #387 already gives the caller-side allow-list; B wins if the maintainer prefers one protocol for all transports and accepts waiting. Failures keep their ADR-062 categories on the wire only as HTTP statuses from `ErrorCategoryHttp`; the message text never crosses the wire.

**Class:** Dilemma

</details>

<details>
<summary><strong>8. Invocation audit: the entry and the failure mode</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One `OperationAuditEntry` per invocation, both directions (a decorator over `IDaprServiceInvoker` and a call in the Phase 4 endpoint through an optional `IDaprInvocationAuditSink`): `Id` new Guid, `CorrelationId` from the request context, `Action` `dapr.invoke.out` or `dapr.invoke.in`, `EntityType` `DaprInvocation`, `EntityId` the target or caller app id, `Outcome` from `AuditOutcome` (Success, Failure, Denied, Error), `TimestampUtc`, `StartedAtUtc` and `CompletedAtUtc` from `TimeProvider`, `TenantId` when present, `Metadata` with the invocable name; never the payload; the failure mode follows `OperationAuditOptions.FailureMode`** | Fits the required fields of `OperationAuditEntry`; one failure rule for every audit writer; no new option | The audit package references `Encina.Security.Audit` |
| **B) A separate failure option for Dapr audit** | Tunable per feature | A second rule that can disagree with the pipeline's |

### Chosen Option: **A, the standard entry and `FailureMode`**

### Rationale

`AuditPipelineBehavior` already honors `OperationAuditOptions.FailureMode` (`FailClosed` by default: a failed audit write fails the request, `BestEffort` logs at Warning), and the entry's required members are all derivable from the invocation; one rule is easier to operate. The decorator and sink live in `Encina.Dapr.Audit` so `Encina.Dapr` and `Encina.Dapr.Invocation` take no audit dependency (pay-for-what-you-use).

**Class:** Trivial
**Settled by:** `src/Encina.Security.Audit/OperationAuditOptions.cs` line 87; `src/Encina.Security.Audit/OperationAuditEntry.cs` (required members); AGENTS.md section 1 (pay-for-what-you-use)

</details>

<details>
<summary><strong>9. Dapr Actors, or leave them to Orleans (Dilemma D5, the issue's D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Encina.Dapr.Actors`: a `DaprActorSystem : IActorSystem` over the Dapr actor proxy and an `EncinaDaprActor<TState>` base that runs requests under a declared identity, with the same fail-closed tenant rule as the Orleans adapter (a tenant in the actor id is wire data until verified); built after #388 delivers `Encina.Actors`** | Dapr users get actors without Orleans; proves `IActorSystem` is runtime-neutral | A second actor runtime to maintain; the tenant-trust design of #388 (its Design Choice 6, pending) must be mirrored |
| **B) No Dapr actors: `Encina.Orleans` (#388) is the actor runtime and the carried item is closed as not planned** | No second runtime; #388 owns actors | Dapr-only deployments have no Encina actors |

### Chosen Option: **A, after #388, Phase 6 only if the maintainer confirms** (recommended, pending the maintainer)

### Rationale

A wins when Dapr is the platform of the deployment and the contract of #388 is merged; B wins when Orleans is acceptable everywhere or the maintainer wants one actor runtime before 1.0. Under B Phase 6 is dropped and nothing else changes.

**Class:** Dilemma

</details>

---

## Implementation Phases

### Phase 1: Dapr Workflows (pull requests 1 to 3)

> **Goal**: `Encina.Dapr.Workflows`. Prerequisite: #387 pull requests 1 and 2 (`AddEncinaDapr`). Dilemma D2 answered A or B (B is a separate plan).

<details>
<summary>Tasks</summary>

1. Pull request 1: `src/Encina.Dapr.Workflows/Encina.Dapr.Workflows.csproj` (net10.0; `Dapr.Workflow` pinned in `Directory.Packages.props` at the version the probe confirms, project reference `Encina.Dapr`), `PublicAPI` files, `Encina.slnx`, `EncinaDaprWorkflowOptions` (`ServiceIdentity` required, `Name` of the identity declared by the application; `Configure` hook for `WorkflowRuntimeOptions`), validator, `AddEncinaDaprWorkflows(configure)` registering options with `ValidateOnStart`, the validator and the SDK's workflow runtime (`TryAdd`), tests and manifest.
2. Pull request 2: `EncinaWorkflowInput<T>(T Value, string? TenantId, string? CorrelationId)` and `EncinaSendActivity<TRequest, TResponse>` (a `WorkflowActivity` that runs the request through `IRequestContextScopeFactory.RunAsServiceAsync` per Design Choice 3 and throws a failure whose details are the error code only on a `Left`, so the workflow's retry policy applies; with tenancy on a missing tenant is `encina.dapr.tenant_required`); `IEncinaWorkflowClient.StartAsync<TInput>(string workflowName, string instanceId, TInput input, CancellationToken)` returning `Either<EncinaError, string>` (a sidecar failure is `encina.dapr.workflow_start_failed`, `Internal`, R4); `Log` 80253-80256 (scheduled, start failed, activity failed with code, activity denied with code); the claim row `DaprCore | 80253-80272 | #4597` in the registry (through `docs-writer`).
3. Pull request 3: `tests/.../DaprWorkflowsIntegrationTests.cs` on the `Dapr` collection (a `daprd` with the workflow runtime and an actor-capable state component), contract subclass for the activity failure rule, README, changelog fragment `changelog.d/4597-dapr-workflows.added.md`, load and benchmark justification files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina.Dapr (#387) provides AddEncinaDapr and the DaprClient. Workflows are optional and not a saga backend (Design Choice 2 option A).
TASK: Create Encina.Dapr.Workflows: options, DI, the Encina send activity, the starter and the log messages 80253-80256, with unit, guard, contract and integration tests.
KEY RULES: run activities only through IRequestContextScopeFactory.RunAsServiceAsync with a declared identity; failure details hold the error code only, never EncinaError.Message; tenancy on and no tenant denies; named ADR-062 categories (InvalidRequest R3, Internal R4); cancellation never a Left; TryAdd with a DI test (ValidateOnBuild, ValidateScopes); no tenant or instance id in logs; targets never go down.
REFERENCE FILES: src/Encina/Identity/IRequestContextScopeFactory.cs, docs/plans/dapr-integration-implementation-plan-387.md, docs/plans/saga-compensation-transaction-implementation-plan-720.md, src/Encina.AmazonSQS/ServiceCollectionExtensions.cs.
```

</details>

---

### Phase 2: A Dapr provider for `Encina.Security.Secrets` (pull requests 4 and 5)

> **Goal**: `Encina.Security.Secrets.Dapr`, a read-only `ISecretReader`. Prerequisite: #387 pull requests 1 and 2.

<details>
<summary>Tasks</summary>

1. Pull request 4: csproj (project references `Encina.Security.Secrets` and `Encina.Dapr`), `PublicAPI` files, `Encina.slnx`, `DaprSecretsOptions` (`SecretStoreName` required; no secret in the options), validator, `DaprSecretProvider : ISecretReader` (singleton over the `DaprClient`; the mapping of Design Choice 5; `GetSecretAsync<T>` reads the entries as JSON), `AddDaprSecrets(configure)` registering the provider as `ISecretReader` through `AddEncinaSecrets<DaprSecretProvider>` and its options (the shape of `AddAzureKeyVaultSecrets`); codes `encina.secrets.dapr_ambiguous` (`InvalidRequest`, R3) and `encina.secrets.dapr_read_failed` (`Internal`, R4); `Log` 80257 (read failed, error code, never the name); unit tests over a substituted client, guard tests, DI test, manifest.
2. Pull request 5: integration test with `daprd` and the local-file secret store component on the `Dapr` collection, README, changelog fragment `changelog.d/4597-dapr-secrets.added.md`, justification files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Encina.Security.Secrets has ISecretReader and AddEncinaSecrets<TReader>; AzureKeyVault is the template. The Dapr secrets API is read-only.
TASK: Create Encina.Security.Secrets.Dapr with DaprSecretProvider (reader only), options, AddDaprSecrets, error codes and tests.
KEY RULES: no ISecretWriter or ISecretRotator; no secret name or value in logs, errors or tags; a missing secret is NotFound (R1), a store failure Internal (R4), ambiguity InvalidRequest (R3); TryAdd with a DI test; constant error messages; cancellation never a Left.
REFERENCE FILES: src/Encina.Security.Secrets.AzureKeyVault, src/Encina.Security.Secrets/Abstractions/ISecretReader.cs, src/Encina.Security.Secrets/ServiceCollectionExtensions.cs.
```

</details>

---

### Phase 3: Bindings as triggers (pull requests 6 and 7)

> **Goal**: `Encina.Dapr.Bindings`, input bindings as request triggers. Prerequisite: #387 pull requests 1 and 2.

<details>
<summary>Tasks</summary>

1. Pull request 6: csproj (`FrameworkReference` to `Microsoft.AspNetCore.App`, project reference `Encina.Dapr`), `PublicAPI` files, `Encina.slnx`, `EncinaDaprBindingsOptions` (`ServiceIdentity` required, `AllowUnauthenticatedBindings` default false, an explicit and logged opt-out), `MapEncinaDaprBinding<TRequest>(this IEndpointRouteBuilder, string bindingName, Func<DaprBindingPayload, TRequest> mapper)` (the `POST` and `OPTIONS` routes, the token check against the app API token header, the identity scope of Design Choice 3, a `Left` mapped to a status with `ErrorCategoryHttp`; an unknown binding is `encina.dapr.binding_unknown`, `Internal`, R1, a configuration entry), `Log` 80258-80260 (binding rejected with code, handler failed with code, identity or tenant denied with code); unit tests with a test server, guard tests, DI test, manifest.
2. Pull request 7: integration test with `daprd` and a cron input binding component (a short schedule on the fake-free test host), README, changelog fragment `changelog.d/4597-dapr-bindings.added.md`, justification files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: A Dapr input binding makes the sidecar POST to the app at /{bindingName} (and probe it with OPTIONS). Bindings here are triggers that run an Encina request.
TASK: Create Encina.Dapr.Bindings with the endpoint mapping, the token gate, the identity scope and tests.
KEY RULES: no token means deny unless AllowUnauthenticatedBindings is set (explicit and logged at start); run the request only through RunAsServiceAsync with a declared identity; a Left is a non-success status via ErrorCategoryHttp, never 200; no payload, binding name or tenant in logs; a probe test records the OPTIONS behavior of the pinned sidecar.
REFERENCE FILES: src/Encina/Errors/ErrorCategoryHttp.cs, src/Encina/Identity/IRequestContextScopeFactory.cs, src/Encina.AspNetCore.
```

</details>

---

### Phase 4: Cross-service handler invocation (pull requests 8 to 10)

> **Goal**: `Encina.Dapr.Invocation`, named invocables over Dapr service invocation. Prerequisite: #387 pull request 3 (`IDaprServiceInvoker`).

<details>
<summary>Tasks</summary>

1. Pull request 8 (callee): csproj, `PublicAPI` files, `Encina.slnx`, `EncinaDaprInvocationOptions` (`AllowedCallerAppIds`, empty denies; `CallerServiceIdentities` map from caller app id to a declared service identity; `AllowUnauthenticatedInvocation` default false), `AddEncinaDaprInvocable<TRequest, TResponse>(name)` (a registry of names, with a validator that rejects blank and unsafe names), `MapEncinaDaprInvocation()` (`POST /encina/invoke/{name}`, token gate, caller id gate, tenant header gate when tenancy is on, request deserialization only for the registered type, `RunAsServiceAsync`, `ErrorCategoryHttp` status, no error text in the body), the optional `IDaprInvocationAuditSink` interface (no implementation here); codes `encina.dapr.invocable_unknown` (`Internal`, R1), `encina.dapr.caller_not_allowed` (`Forbidden`, R6), `encina.dapr.tenant_required` (shared with Phase 1: defined once here if Phase 1 is not yet merged, otherwise reused); `Log` 80261-80264 (rejected with code, invocable unknown, handler failed with code, tenant denied); one new option on `EncinaDaprOptions` (`TenantHeaderName`) is not needed: the header name is a constant of this package.
2. Pull request 9 (caller): `IDaprHandlerClient.SendAsync<TRequest, TResponse>(string appId, string invocable, TRequest request, CancellationToken)` over `IDaprServiceInvoker` (the `AllowedAppIds` allow-list of #387 applies; the tenant header is set from the ambient `IRequestContext.TenantId` and omitted when none; a status maps back to an `EncinaError` with the category of its `ErrorCategoryHttp` class and a constant message), DI, tests.
3. Pull request 10: integration test with two `daprd` sidecars and two test hosts (an invocation round trip, a denied caller, a missing tenant with tenancy on), contract test of the status mapping against `ErrorCategoryHttp`, README, changelog fragment `changelog.d/4597-dapr-invocation.added.md`, justification files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: IDaprServiceInvoker (#387) posts JSON to appId/method with an allow-list of app ids. Encina has no remote handler protocol; this is the Dapr one (Design Choice 7 option A).
TASK: Create Encina.Dapr.Invocation: invocable registry, the callee endpoint with its gates, the caller client, error mapping and tests.
KEY RULES: names cross the wire, never CLR type names; empty AllowedCallerAppIds denies; token, caller and tenant gates fail closed; run only under a declared identity (RunAsServiceAsync); the response never carries error text; cancellation never a Left; a probe test records the caller-id header the pinned sidecar sets; named ADR-062 categories; no payload, app id or tenant in logs.
REFERENCE FILES: docs/plans/dapr-integration-implementation-plan-387.md (phase 3), src/Encina/Errors/ErrorCategoryHttp.cs, src/Encina/Identity/IRequestContextScopeFactory.cs, docs/plans/service-configuration-implementation-plan-382.md (design choice 5).
```

</details>

---

### Phase 5: Invocation audit (pull request 11)

> **Goal**: `Encina.Dapr.Audit` records every invocation, both directions. Prerequisite: Phase 4 and `Encina.Security.Audit` on `main` (it is).

<details>
<summary>Tasks</summary>

1. csproj (project references `Encina.Dapr.Invocation` and `Encina.Security.Audit`), `PublicAPI` files, `Encina.slnx`, `AuditedDaprServiceInvoker` (a decorator over `IDaprServiceInvoker`, registered by decoration so the application's registration stays the inner one), `DaprInvocationAuditSink : IDaprInvocationAuditSink` for the callee side, `DaprInvocationAuditEntryFactory` (builds the entry of Design Choice 8 with `TimeProvider`, never the payload), `AddEncinaDaprAudit()` (registers the sink and the decorator with `TryAdd`; requires an `IOperationAuditStore` and resolves it per call through `IServiceScopeFactory`, never from a singleton); the failure rule follows `OperationAuditOptions.FailureMode`; `Log` 80265 (audit write failed, error code); tests: entry fields, outcome mapping (Denied for a gate refusal), `FailClosed` and `BestEffort`, DI test, guard tests, manifest, README, changelog fragment `changelog.d/4597-dapr-audit.added.md`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: Phase 4 is merged: IDaprServiceInvoker, the callee endpoint and IDaprInvocationAuditSink exist. OperationAuditEntry has required members (Id, CorrelationId, Action, EntityType, Outcome, TimestampUtc, StartedAtUtc, CompletedAtUtc).
TASK: Create Encina.Dapr.Audit with the decorator, the sink, the entry factory, AddEncinaDaprAudit and tests.
KEY RULES: fill every required member; time only through TimeProvider; never the payload or its hash of secrets; honor OperationAuditOptions.FailureMode; resolve IOperationAuditStore through a scope, never into a singleton; the decorated call's own Left is never replaced by an audit success; no tenant or app id in logs.
REFERENCE FILES: src/Encina.Security.Audit/OperationAuditEntry.cs, src/Encina.Security.Audit/AuditPipelineBehavior.cs, src/Encina.Security.Secrets/Auditing/AuditedSecretReaderDecorator.cs.
```

</details>

---

### Phase 6: Dapr Actors (pull requests 12 to 14, only if D5 is A)

> **Goal**: `Encina.Dapr.Actors`, a second runtime for `IActorSystem`. Prerequisite: #388 pull request 1 (`Encina.Actors`), Phase 4 for the identity pattern.

<details>
<summary>Tasks</summary>

1. Pull request 12: csproj (`Dapr.Actors` and `Dapr.Actors.AspNetCore` pinned after the probe; project references `Encina.Actors` and `Encina.Dapr`), `PublicAPI` files, `Encina.slnx`, options (`ServiceIdentity`), `DaprActorSystem : IActorSystem` (`GetActor<TActor>(ActorId)` returns `Left` when `TActor` is not a Dapr actor interface, `encina.actors.dapr_not_an_actor`, `InvalidRequest`, R3; the proxy is created through `ActorProxy` with the actor type and the id), `AddEncinaDaprActors`, unit tests, guard tests, DI test, manifest.
2. Pull request 13: `EncinaDaprActor<TState>` (an `Actor` base: `SendAsync` through `RunAsServiceAsync`, state through the actor state manager, explicit `SaveStateAsync`), the tenant rule (a tenant inside an actor id is wire data: with tenancy on the call is denied, `encina.actors.tenant_not_verified`, `Forbidden`, R6, unless the application registered the tenant verifier #388 defines or the explicit, logged opt-in), `Log` 80267-80272, tests.
3. Pull request 14: integration test with `daprd` and an actor-capable state component, README, changelog fragment `changelog.d/4597-dapr-actors.added.md`, justification files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: #388 delivered Encina.Actors (ActorId, IEncinaActor, IActorSystem) and its Orleans adapter with an opt-in tenant verification that fails closed. The maintainer confirmed Dapr actors.
TASK: Create Encina.Dapr.Actors with DaprActorSystem, the actor base, the tenant gate and tests, mirroring the Orleans adapter's rules.
KEY RULES: a tenant in an actor id is wire data, never proof; deny with tenancy on unless verified; run only under a declared identity; the Dapr actor interface requirement is checked and returned as a Left; no actor id or tenant in logs; TryAdd with a DI test; targets never go down.
REFERENCE FILES: docs/plans/virtual-actors-implementation-plan-388.md, src/Encina/Identity/IRequestContextScopeFactory.cs, src/Encina.Dapr.Invocation (after Phase 4).
```

</details>

---

### Phase 7: Documentation and finalization (pull request 15)

<details>
<summary>Tasks</summary>

1. `docs/features/dapr-integration.md` gains the follow-up sections (or a new page `docs/features/dapr-building-blocks.md` when the first page is not on `main`), listing each package, its identity model, its gates and what is not delivered (output bindings, a lock or cache backend, a workflow saga backend unless D2 is B); `docs/INVENTORY.md` rows for the new packages; ROADMAP.md rows; XML documentation on every public API; changelog fragments as listed per phase (through `mechanical-fixer`); no hand-typed coverage figures (covref markers).
2. Per-file coverage targets, each set by the pull request that carries its tests (all files are new, so no manifest row exists on `main`):

   | File (pull request) | Unit | Guard | Contract | Property | Integration | Justification |
   |------|-----:|------:|---------:|---------:|------------:|---------------|
   | `EncinaSendActivity.cs` (2) | 90 | 20 | 50 | 0 | 55 | A substituted scope factory drives every branch; contract covers the failure rule; the real runtime is reached by one integration run |
   | `EncinaWorkflowClient.cs` (2) | 90 | 30 | 0 | 0 | 55 | Success and sidecar-failure branches by unit test; one real start |
   | `DaprSecretProvider.cs` (4) | 92 | 30 | 0 | 0 | 60 | Every mapping branch with a fake client; the file component covers the real read |
   | `MapEncinaDaprBinding` endpoint (6) | 90 | 25 | 0 | 0 | 55 | A test server covers the gates; a cron binding covers the real trigger |
   | Invocation endpoint and registry (8) | 90 | 25 | 60 | 0 | 55 | Gates and mapping by unit and contract tests; two sidecars cover the round trip |
   | `DaprHandlerClient.cs` (9) | 90 | 30 | 60 | 0 | 55 | Status mapping asserted against `ErrorCategoryHttp`; integration through the same two sidecars |
   | `AuditedDaprServiceInvoker.cs`, entry factory (11) | 92 | 30 | 0 | 0 | 0 | Pure mapping over fakes; the audit store is substituted |
   | `DaprActorSystem.cs`, `EncinaDaprActor.cs` (12, 13) | 88 | 25 | 0 | 0 | 55 | Gate and proxy-creation branches by unit test; one actor round trip in Docker |
   | Options, validators, `ServiceCollectionExtensions.cs` of each package | 95 | 40 | 0 | 0 | 0 | Pure data and registration; guard reaches the null checks only |
   | Error-code constants and `Log` files | 100 | 0 | 0 | 0 | 0 | Constants and generated methods, each called by an emitter of its pull request |

3. Verification: `dotnet build --configuration Release` with zero warnings; every flag of every new file at its target; `coverage-report.cs --check-justifications`; the local CRAP gate on every touched method.

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT: The packages of the chosen items are merged.
TASK: Hand the feature page, INVENTORY and ROADMAP rows to docs-writer, the changelog fragments to mechanical-fixer, and run the coverage and CRAP checks.
KEY RULES: documentation never types coverage figures; it states what is not delivered; no private application names; never edit CHANGELOG.md.
REFERENCE FILES: .claude/skills/encina-docs/SKILL.md, changelog.d/README.md, docs/features.
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard / Spec | Relevance | Notes |
|-----------------|-----------|-------|
| `AGENTS.md` sections 1, 3, 5, 6, 7, 9 | Pay-for-what-you-use, gates fail closed, `EncinaError.Message` rule, closed lock and cache sets, 12 functions, EventIds, coverage | All phases |
| SPEC-000 DEC-009 and section 6 | Dapr needs no cloud service; the lock and cache sets are closed | Scope |
| ADR-062, ADR-054 D4 | Error categories R1, R3, R4, R6; tenant tags | All phases |
| Dapr building blocks: workflow, actors, bindings, secrets, service invocation | Item semantics, app API token, caller app id header | Phases 1 to 6 |
| SPEC-002 REQ-061 | Tenancy for what SPEC-002 adds; the invocation tenant gate follows it | Phase 4 |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage in this feature |
|-----------|----------|-----------------------|
| `IRequestContextScopeFactory` | `src/Encina/Identity/IRequestContextScopeFactory.cs` | Declared service identity for activities, bindings, invocations and actors |
| `ISecretReader`, `AddEncinaSecrets<TReader>` | `src/Encina.Security.Secrets/` | The provider contract and registration |
| `IOperationAuditStore`, `OperationAuditEntry`, `OperationAuditOptions` | `src/Encina.Security.Audit/` | The audit entry and the failure mode |
| `ErrorCategoryHttp` | `src/Encina/Errors/ErrorCategoryHttp.cs` | HTTP status of a `Left` at the endpoints and back |
| `Encina.Dapr`, `IDaprServiceInvoker` (planned, #387) | `src/Encina.Dapr/` (not on `origin/main`) | Client, options, invoker, health |
| `Encina.Actors` (planned, #388) | `src/Encina.Actors/` (not on `origin/main`) | The contract of Phase 6 |
| `MultiTenancyMarker`, `IRequestContext.TenantId` | `src/Encina/Abstractions/` | Tenancy signal and ambient tenant |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `DaprCore` (#387) | 80253-80272 | The spare part of the range 80250-80299 that the #387 plan registers (ids 80250-80252 used there). Allocation, packed: workflows 80253-80256, secrets 80257, bindings 80258-80260, invocation 80261-80264, audit 80265, actors 80266-80272 (80266 is spare inside the actors slice and is used by the first actors message; actors needs 80266-80271 and keeps 80272 for the verifier opt-in warning). 80273-80299 stay spare. The registry on `main` has no Dapr row yet (#387 pull request 2 registers the range), so each pull request adds its claim row to "Plan claims inside existing ranges and blocks"; the new assemblies are added to the `DaprCore` entry of `AssemblyRanges` in `EncinaEventIdAllocationTests` (an entry may list several assemblies for one range). #4598 claims `DaprStateStore` 80303, not here. #4593 needs no id |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Production code | about 45 | five packages (six with actors): csproj, options, validator, DI, feature classes, error codes, `Log` |
| Tests | about 50 | unit, guard, contract, integration per package, DI tests |
| Shared edits | about 30 | `Encina.slnx`, `Directory.Packages.props`, test `.csproj` files, manifests, `PublicAPI` files, `EventIdRanges`-related test, registry |
| **Pull request 1** | **11** | csproj, 2 `PublicAPI` files, `Encina.slnx`, `Directory.Packages.props`, options, validator, DI, 2 tests, manifest; about 500 lines |
| **Pull request 2** | **12** | input wrapper, activity, client interface, client, codes, `Log`, DI edit, `PublicAPI` edit, 3 tests, manifest edit; about 900 lines |
| **Pull request 3** | **8** | integration test, contract test, 2 `.csproj` edits, README, fragment, 2 justification files; about 450 lines |
| **Pull request 4** | **13** | csproj, 2 `PublicAPI`, `Encina.slnx`, options, validator, provider, DI, codes, `Log`, 2 tests, manifest; about 800 lines |
| **Pull request 5** | **7** | integration test, `.csproj` edit, README, fragment, 2 justification files, component file; about 300 lines |
| **Pull request 6** | **14** | csproj, 2 `PublicAPI`, `Encina.slnx`, options, validator, endpoint mapping, payload, codes, `Log`, DI, 2 tests, manifest; about 900 lines |
| **Pull request 7** | **7** | integration test, `.csproj` edit, README, fragment, 2 justification files, component file; about 300 lines |
| **Pull request 8** | **14** | csproj, 2 `PublicAPI`, `Encina.slnx`, options, validator, registry, endpoint, audit-sink interface, codes, `Log`, DI, 2 tests, manifest; about 1,000 lines |
| **Pull request 9** | **10** | client interface, client, DI edit, `PublicAPI` edit, 3 tests, guard test, manifest edit, codes edit; about 600 lines |
| **Pull request 10** | **8** | 2-sidecar integration test, contract test, `.csproj` edits, README, fragment, 2 justification files; about 500 lines |
| **Pull request 11** | **13** | csproj, 2 `PublicAPI`, `Encina.slnx`, decorator, sink, entry factory, DI, `Log`, 2 tests, guard test, manifest; about 800 lines |
| **Pull requests 12 to 14** | **12, 13, 8** | actors, only if D5 is A; about 700, 900 and 450 lines |
| **Pull request 15** | **5** | feature page, INVENTORY, ROADMAP, registry doc, changelog index row; about 250 lines |

Implementers and callers: every interface here is new (`IEncinaWorkflowClient`, `IDaprHandlerClient`, `IDaprInvocationAuditSink`) or consumed unchanged (`IDaprServiceInvoker`, `ISecretReader`, `IActorSystem`), so no existing implementer changes; Phase 5 decorates `IDaprServiceInvoker` without changing it. Each pull request builds alone in order; pull requests 9 and 11 use types from pull requests 8 and 8/9, which are earlier. The `tenant_required` code is created by whichever of Phase 1 and Phase 4 merges first; the second reuses it.

---

## Combined AI Agent Prompts

<details>
<summary>Combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina is a pre-1.0 .NET 10 / C# 14 library; no backward compatibility, zero warnings, ROP (Either<EncinaError, T>). #387 delivers Encina.Dapr (client, options, invoker, state-store stores); this plan adds the Dapr items it left out as separate packages.

IMPLEMENTATION OVERVIEW: PR1-3 Encina.Dapr.Workflows; PR4-5 Encina.Security.Secrets.Dapr (read-only); PR6-7 Encina.Dapr.Bindings (input triggers); PR8-10 Encina.Dapr.Invocation (named invocables, callee endpoint, caller client); PR11 Encina.Dapr.Audit; PR12-14 Encina.Dapr.Actors only if the maintainer confirms; PR15 documentation. Dilemmas D1 to D5 are implemented as the maintainer answers, the recommended options until then.

KEY PATTERNS: background Dapr work runs only under a declared service identity through IRequestContextScopeFactory; every gate fails closed with an explicit, logged opt-out; no EncinaError.Message, name, id, tenant or payload in logs, errors, tags or workflow history; named ADR-062 categories; cancellation never a Left; time through TimeProvider; TryAdd with a DI test (ValidateOnBuild, ValidateScopes); a singleton never holds a scoped service; EventIds only inside 80253-80272 of DaprCore; at most 15 files per pull request; targets never go down; CRAP <= 10.

REFERENCE FILES: docs/plans/dapr-integration-implementation-plan-387.md, docs/plans/dapr-pubsub-implementation-plan-242.md, docs/plans/virtual-actors-implementation-plan-388.md, src/Encina/Identity/IRequestContextScopeFactory.cs, src/Encina.Security.Secrets.AzureKeyVault, src/Encina.Security.Audit.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | No state-store cache backend: the caching set is the eight providers of AGENTS.md section 5. Secrets caching is `Encina.Security.Secrets`' own decorator. |
| 2 | OpenTelemetry | ✅ | Spans per entry point through the `Encina.Dapr` source and meter of #387; tenant tag only with tenancy on (ADR-054 D4). |
| 3 | Structured Logging | ✅ | Ids 80253-80272 of `DaprCore`; error codes only. |
| 4 | Health Checks | ❌ | The sidecar check is #387's; no new dependency to check. |
| 5 | Validation | ✅ | Options validators at startup; invocable names and binding names validated; inbound payloads deserialized only to registered types. |
| 6 | Resilience | ⏭️ | Dapr's own resiliency policies and the invoker timeout of #387 apply; Encina decorators are #4363's and #742's concern. |
| 7 | Distributed Locks | ❌ | The lock set stays closed (AGENTS.md section 5); workflows and actors bring their own concurrency. |
| 8 | Transactions | ❌ | No unit of work; a workflow activity runs one request, atomicity is the handler's. |
| 9 | Idempotency | ✅ | Workflow instance ids are caller-chosen and idempotent starts are the workflow runtime's; invocation and binding retries rely on handlers being idempotent (documented). |
| 10 | Multi-Tenancy | ✅ | Tenant carried in the workflow input, the binding mapping and the invocation header; with tenancy on a missing tenant denies (Design Choices 3, 6 and 7). |
| 11 | Module Isolation | ⏭️ | Module context follows when #747 and #761 land; the entry points have no module today. |
| 12 | Audit Trail | ✅ | Phase 5 audits every invocation in both directions. |

---

## Prerequisites & Dependencies

- **Blocking**: #387 pull requests 1 to 3 (`Encina.Dapr`, `AddEncinaDapr`, the invoker) for every phase; #388 pull request 1 (`Encina.Actors`) for Phase 6; Phase 4 for Phase 5.
- **Related, not blocking**: #242 (pub/sub), #4598 (tenant-aware state stores), #4593 (Event Mesh Dapr adapter), #382 (`SendToService`, the general protocol that D4 option B waits for), #720 (saga compensation, the saga model of D2), #4363 (tenant and module metadata of new transports), #3420 (denials answered as server errors: the endpoints map categories with `ErrorCategoryHttp` and follow that fix when it lands).
- **Sibling plans**: #4592, #4593 and #4598 do not edit any package of this plan.

---

## Next Steps

1. Ask the maintainer D1 to D5 when work on #4597 starts; record the answers in `## Maintainer Decisions`.
2. The orchestrator splits each phase into worker-sized sub-issues (at most 15 files, AGENTS.md section 11) in the issue's order: workflows, secrets, bindings, invocation, audit, then actors if confirmed.
3. Pull requests 1 to 3 first (workflows), after #387 pull requests 1 and 2.
4. Pull request 15 last: documentation and finalization.
