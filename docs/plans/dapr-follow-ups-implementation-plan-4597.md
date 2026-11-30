# Implementation Plan: Dapr follow-ups, workflows, secrets, bindings, cross-service handler invocation, invocation audit and actors

> **Issue**: [#4597](https://github.com/dlrivada/Encina/issues/4597)
> **Type**: Feature
> **Verified against**: origin/main `9bfcaedf5` (2026-11-30)
> **Complexity**: High (7 phases, 21 pull requests of at most 15 files each, listed by name in Estimated File Count; the actors phase, 4 pull requests, is conditional on a Dilemma)
> **Estimated Scope**: about 1,900 lines of production code and about 3,600 lines of tests across five new packages (six with actors)
> **Family**: Dapr (#387 core and state stores, #242 pub/sub, #4598 tenant-aware state stores, #4593 Event Mesh Dapr adapter). Related: #388 (virtual actors), #382 (`SendToService`), #4363 (tenant and module metadata of new transports).

---

## Summary

The plan of #387 delivers `Encina.Dapr` (sidecar client, health check, service invocation with an allow-list) and the state-store Outbox, Inbox and Saga stores, and records as omissions the items its duplicates (#420, #450) listed. This issue delivers them: Dapr Workflows, a Dapr provider for `Encina.Security.Secrets`, bindings as triggers, cross-service handler invocation, an audit of invocations, and Dapr Actors (conditional). State of `origin/main` (`9bfcaedf5`):

- No Dapr code exists: `src/` has no `Encina.Dapr` (case-insensitive grep for `dapr` over `src` finds nothing), and `Directory.Packages.props` pins only `Dapr.Client` and `Dapr.AspNetCore` at 1.16.1 (no `Dapr.Workflow`, no `Dapr.Actors`, no `Dapr.Messaging`). `Encina.Dapr`, `EncinaDaprOptions` (with `AllowedAppIds` and `InvocationTimeout`), `IDaprServiceInvoker` and the EventId range `DaprCore` 80250-80299 (ids 80250-80252 used) are the plan of #387, merged and not implemented; every phase here starts after #387 pull requests 1 to 3 (Prerequisites). #387 pull request 1 raises the `Dapr.Client` pin to the current 1.19.x line; the packages added here (`Dapr.Workflow`, `Dapr.Actors`) are pinned at the same line in their skeleton pull requests, so no two Dapr SDK versions mix. No file of #387 is edited by this plan.
- Existing code this plan builds on, verified on `main`: `IRequestContextScopeFactory` (`src/Encina/Identity/IRequestContextScopeFactory.cs`: `RunAsServiceAsync`, `RunAsPrincipalAsync`, `RunInboundAsync`, `RunRestoredAsync`; refusals are `Left` values) and `IdentityScopeOptions(string? TenantId = null, bool AllowOverInbound = false)`; `ISecretReader` (`src/Encina.Security.Secrets/Abstractions/ISecretReader.cs`) and `AddEncinaSecrets<TReader>` (`src/Encina.Security.Secrets/ServiceCollectionExtensions.cs` line 109), the pattern of `src/Encina.Security.Secrets.AzureKeyVault`, plus `InjectSecretAttribute` and `SecretInjectionPipelineBehavior` in the same package, which resolve secrets through whatever `ISecretReader` is registered (so the issue's "secrets by attribute" works with the Dapr reader and needs no code of its own); `IOperationAuditStore.RecordAsync(OperationAuditEntry, ...)` with `OperationAuditEntry` (required `Id`, `CorrelationId`, `Action`, `EntityType`, `Outcome`, `TimestampUtc`, `StartedAtUtc`, `CompletedAtUtc`) and `OperationAuditOptions.FailureMode` (`src/Encina.Security.Audit/OperationAuditOptions.cs` line 87); `ErrorCategoryHttp.GetStatusCode(EncinaError)` (`src/Encina/Errors/ErrorCategoryHttp.cs` line 96). `ITenantContext` does not exist (grep of `src`); the tenancy signal is `MultiTenancyMarker` and the ambient tenant is `IRequestContext.TenantId`.
- The Dapr APIs each item uses (workflows through `Dapr.Workflow`, actors through `Dapr.Actors`, the secrets and input-binding building blocks) exist in the 1.19.x SDK line that #387 verified on NuGet on 2026-11-20 for `Dapr.Workflow` and `Dapr.Actors`; every phase starts with a probe test, recorded in its pull request, that confirms the pinned SDK's member shapes (as #242 does for its subscribe seam). The Dapr secrets building block exposes get and bulk-get only; no write.
- The actors contract is #388's `Encina.Actors` (`ActorId`, `IEncinaActor`, `IActorSystem.GetActor<TActor>(ActorId)`, runtime-neutral so a Dapr adapter can implement it); the remote handler protocol is the open question of `SendToService` in the #382 plan (its Design Choice 5 defers it to the transports and #1233).

Delivered: five packages, `Encina.Dapr.Workflows`, `Encina.Security.Secrets.Dapr`, `Encina.Dapr.Bindings`, `Encina.Dapr.Invocation` and `Encina.Dapr.Audit`, and (if the maintainer chooses it) `Encina.Dapr.Actors`; each registers every option and dependency it resolves with a DI test, runs Dapr entry-point work under an identity (Design Choice 3), fails closed, and carries its own unit, guard, contract and `daprd` integration tests. No lock provider and no cache provider is added (the sets of AGENTS.md section 5 stay closed). Under Design Choice 1 option A the issue's criterion "each item has its own plan" is not met (one umbrella plan covers all items); the pull requests are separate per item.

**Provider category**: none of the Encina categories (Dapr building blocks are not database, cache, lock, transport or validation providers). The secrets provider joins the `Encina.Security.Secrets` provider family beside AzureKeyVault, AwsSecretsManager, GoogleCloudSecretManager and HashiCorpVault; the transport rule is met by #242.

**Shared pieces and order**: #387 owns `Encina.Dapr`, `EncinaDaprOptions`, the invoker and its error-code and log files; this plan adds new packages only. Each package owns its error codes (no code is shared between packages). #388 owns `Encina.Actors` and its error codes. Order: workflows, secrets, bindings, invocation, audit (the audit decorates the invoker and the endpoint of the invocation package), then actors if chosen, then documentation.

---

## Design Choices

<details>
<summary><strong>1. One umbrella plan or one plan per item (Dilemma D1)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) This plan covers all six items as phases, each phase detailed enough to brief a worker; the orchestrator splits each phase into the worker-sized pull requests listed (at most 15 files)** | One place for the shared decisions (identity, EventIds, order, package layout); the family stays consistent | A long plan; its Dilemmas are answered together when the first item starts; the issue's criterion "each item has its own plan" is not met |
| **B) One plan per item, written when the item is picked up (the issue's "one plan per item, in this order")** | Each plan is short and current when work starts; meets the criterion | Shared decisions are repeated or drift; the issue stays without a plan on `main` meanwhile |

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
<summary><strong>3. The identity of Dapr entry-point work (Dilemma D6)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A declared service identity: `RunAsServiceAsync(serviceId, work, new IdentityScopeOptions(TenantId: tenant, AllowOverInbound: true), ct)` in the HTTP entry points (the bindings and invocation endpoints, and Dapr actor calls, which also arrive as HTTP requests on `/actors/...` routes through the Encina context middleware; `AllowOverInbound` is required because the middleware has already opened an inbound scope and the scope factory refuses `RunAsServiceAsync` inside it with `ScopeConflict`, `RequestContextScopeFactory.cs` lines 92 and 448) and without `AllowOverInbound` in workflow activities, which the Dapr workflow worker runs outside any HTTP request (a probe test in W2 confirms there is no inbound scope; if there is, the flag is added); the service is declared with `AddEncinaServiceIdentity` and named in the options** | The identity carries declared roles and permissions, so authorization gates work; an undeclared name is refused as a `Left` | `AllowOverInbound: true` lets an inbound request elevate into a service identity (logged at Warning, EventId 10074): the app-token gate (on the bindings, invocation and actor routes alike, run before any elevation) and the caller allow-list become the only protection, so the endpoints are tested to refuse without them and tested to be refused by the scope factory without the flag; `AllowOverInbound` never opens over a user identity (`CheckChain` refuses any scope when the chain holds a user, `RequestContextScopeFactory.cs` lines 439 and 448), so a request that carries an authenticated user is refused too, and a test covers it |
| **B) `RunInboundAsync` with an `InboundRequestInfo` built from the validated caller (the caller app id as the principal)** | No elevation; the scope is the standard inbound one | Inside an endpoint the Encina context middleware has already opened an inbound scope and `CheckInbound` refuses a second one (`ScopeConflict`), so B works only if the Dapr endpoints are mapped outside that middleware, which is a hosting constraint on the application; the caller has no declared roles or permissions, so handlers behind authorization gates deny |
| **C) `RunRestoredAsync(PersistedRequestIdentity, ...)` from an identity persisted in the workflow input or binding mapping (the originating actor)** | The handler runs as the original actor, the SPEC-002 REQ-015 model; the contract exists on `main` (`PersistedRequestIdentity` at `src/Encina/Identity/PersistedRequestIdentity.cs` line 25, `RunRestoredAsync` at `IRequestContextScopeFactory.cs` line 193, `ToPersisted` in the example at `PersistedRequestIdentity.cs` line 21) | A restored user identity carries no roles or permissions of a declaration, so handlers behind role gates depend on what the persisted identity holds; #1164 (open, no plan on `main`) is the persisting side for background messages, so workflows and bindings would persist the identity themselves; the starter must trust whatever persisted it |

### Chosen Option: **A, a declared service identity** (recommended, pending the maintainer)

### Rationale

A wins because it gives handlers declared roles and permissions with a single scope call, at the price of the explicit elevation above; B wins when the maintainer will not allow any elevation from an HTTP entry point and accepts policy-only authorization; C wins for workflows that must act as the originating user and accept that they carry only the persisted identity's rights. A workflow's tenant in `EncinaWorkflowInput` is chosen by whoever schedules the workflow: Encina's starter fills it from the ambient tenant, but anyone who can call the Dapr workflow API of the sidecar directly can schedule with any tenant, so the sidecar's API token and network exposure are the trust boundary (documented, not enforceable here). Anonymous execution is excluded by every option: every gate denies it (AGENTS.md section 3). The tenant of the scope is never taken from a payload: a binding's tenant is a registration-time value (below), a workflow's tenant travels in the typed input wrapper the starter filled, and an invocation's tenant is a header asserted by an allow-listed peer (Design Choice 7).

**Class:** Dilemma

</details>

<details>
<summary><strong>4. The secrets provider is read-only</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `DaprSecretProvider` implements `ISecretReader` only (`GetSecretAsync`, `GetSecretAsync<T>`), through `DaprClient.GetSecretAsync(storeName, key)`; no `ISecretWriter` or `ISecretRotator`** | Matches the building block, which has get and bulk-get and no write; no method that can only fail | An application that rotates secrets uses the cloud providers for that |
| **B) Also implement `ISecretWriter` and `ISecretRotator` by returning a "not supported" error** | Satisfies the AzureKeyVault shape | Methods that always fail are dead code, which AGENTS.md section 3 forbids |

### Chosen Option: **A, read-only**

### Rationale

The Dapr secrets API reference defines get and bulk-get; the existing providers implement the interfaces they can honor (`AzureKeyVaultSecretProvider` implements all three because Key Vault writes). `AddEncinaSecrets<TReader>` constrains only `ISecretReader` (`ServiceCollectionExtensions.cs` line 109).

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
<summary><strong>6. Bindings: the endpoint token gate</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The binding endpoint requires the Dapr app API token header, compared in constant time (`CryptographicOperations.FixedTimeEquals`); with no token configured it denies unless the explicit opt-out `AllowUnauthenticatedBindings` is set, which is logged once at start (EventId 80261)** | Fails closed; reachable only through a sidecar that holds the token | The application sets an app API token on the sidecar |
| **B) No token check, network trust only** | Nothing to configure | Any in-cluster caller can post a request under the endpoint's identity |

### Chosen Option: **A, token gate with a logged opt-out**

### Rationale

AGENTS.md section 3 makes compliance and security gates fail closed, with an explicit and logged opt-out as the only exception; B is the opt-out itself. The same rule applies to the invocation endpoint (`AllowUnauthenticatedInvocation`, logged at start, EventId 80266).

**Class:** Settled
**Settled by:** AGENTS.md section 3 (compliance and security gates fail closed; the only opt-out is explicit and logged)

</details>

<details>
<summary><strong>7. Bindings: input triggers only or also output bindings (Dilemma D7)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Input bindings as triggers only: `MapEncinaDaprBinding<TRequest>(this IEndpointRouteBuilder, string bindingName, Func<DaprBindingPayload, TRequest> mapper, string? tenantId = null)` registers `POST /{bindingName}` and the `OPTIONS` probe the sidecar sends; the tenant is the registration-time `tenantId` (never the payload; with tenancy on and none given the trigger is denied, `encina.dapr.binding_tenant_required`, `InvalidRequest`, R3)** | The issue's wording is "bindings as scheduled message triggers"; no second allow-list design | Output bindings (`InvokeBindingAsync`) stay out |
| **B) Also output bindings through an allow-listed `IDaprBindingInvoker`** | The whole building block | Not asked for; a second allow-list and error design; no trigger semantics |

### Chosen Option: **A, input triggers only** (recommended, pending the maintainer)

### Rationale

A wins on the issue's own sentence and on size; B wins if the application needs to send to external systems through Dapr bindings, which would be its own pull request group reusing the invoker's allow-list pattern. The public names registered by this plan are `MapEncinaDaprBinding`, `AllowUnauthenticatedBindings` and `DaprBindingPayload`.

**Class:** Dilemma

</details>

<details>
<summary><strong>8. Cross-service handler invocation: a Dapr-specific protocol now or the general one later (Dilemma D4)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A Dapr protocol over `IDaprServiceInvoker`: the callee registers named invocables (`AddEncinaDaprInvocable<TRequest, TResponse>("orders.get")`) and maps one endpoint `POST /encina/invoke/{name}`; the endpoint requires the app API token (Design Choice 6) and a caller app id in `AllowedCallerAppIds` (empty denies; a caller in the list with no entry in `CallerServiceIdentities` also denies), runs the request under the identity of Design Choice 3, takes the tenant from a header the caller's invoker sets (ignored when tenancy is off, denied with `encina.dapr.invocation_tenant_required`, `InvalidRequest`, R3, when tenancy is on and it is missing), and maps the `Left` to a status with `ErrorCategoryHttp`; the caller side is `IDaprHandlerClient.SendAsync` over the invoker's allow-list** | Delivers the carried item; names, not type names, cross the wire (no deserialization of arbitrary types); allow-lists on both sides; peers are trusted only through Dapr's token and caller id | Invents the first remote protocol of Encina; allow-listed peers assert the tenant |
| **B) Wait for the general remote protocol that `SendToService` (the #382 plan, its Design Choice 5) leaves to the transports and #1233** | No second protocol to reconcile | The carried item stays open with no date |

### Chosen Option: **A, a Dapr protocol with named invocables** (recommended, pending the maintainer)

### Rationale

A wins because Dapr already provides discovery, mTLS and access policies, which are the hard parts of a protocol, and the invoker of #387 already gives the caller-side allow-list; B wins if the maintainer prefers one protocol for all transports and accepts waiting. Failures keep their ADR-062 categories on the wire only as HTTP statuses from `ErrorCategoryHttp`; the message text never crosses the wire.

**Class:** Dilemma

</details>

<details>
<summary><strong>9. Invocation audit: what a failed audit write does (Dilemma D8)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Follow `OperationAuditOptions.FailureMode` as the audit pipeline does (`FailClosed` by default): a failed audit write fails the invocation** | One failure rule for every audit writer; no new option | For an outbound call or an inbound handler that already ran, the failure is reported after the remote side effect happened, so the caller retries and duplicates the call |
| **B) A fixed Dapr rule: a denial entry (nothing was executed) fails closed, because the denial is returned anyway; an entry written after an executed invocation never changes its result: a failed write is logged at Error by code (EventId 80267) and the call's own result is returned** | No duplicate side effects from an audit outage; the executed call and its real result stay truthful | An audit gap is possible during an audit-store outage, visible only in the log and metrics |

### Chosen Option: **B, no result change after execution** (recommended, pending the maintainer)

### Rationale

B wins for callers that retry non-idempotent calls, which is the common failure of a decorator that fails after the fact; A wins for a deployment that treats a missing audit record as worse than a duplicated call and accepts that. Under both options the entry is one `OperationAuditEntry` per invocation, both directions, with `Id` a new Guid, `CorrelationId` from the request context, `Action` `dapr.invoke.out` or `dapr.invoke.in`, `EntityType` `DaprInvocation`, `EntityId` the target or caller app id, `Outcome` from `AuditOutcome` (Success, Failure, Denied, Error), `TimestampUtc`, `StartedAtUtc` and `CompletedAtUtc` from `TimeProvider`, `TenantId` when present and `Metadata` with the keys `invocable` and `direction`; never the payload. Those names are public choices registered here.

**Class:** Dilemma

</details>

<details>
<summary><strong>10. Dapr Actors, or leave them to Orleans (Dilemma D5, the issue's D2)</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `Encina.Dapr.Actors`: a `DaprActorSystem : IActorSystem` over the Dapr actor proxy and an `EncinaDaprActor<TState>` base that runs requests under a declared identity, with the same fail-closed tenant rule as the Orleans adapter (a tenant in the actor id is wire data until verified); built after #388 delivers `Encina.Actors`** | Dapr users get actors without Orleans; proves `IActorSystem` is runtime-neutral | A second actor runtime to maintain; the tenant-trust design of #388 (its Design Choice 6, pending) must be mirrored |
| **B) No Dapr actors: `Encina.Orleans` (#388) is the actor runtime and the carried item is closed as not planned** | No second runtime; #388 owns actors | Dapr-only deployments have no Encina actors |

### Chosen Option: **A, after #388, the phase only if the maintainer confirms** (recommended, pending the maintainer)

### Rationale

A wins when Dapr is the platform of the deployment and the contract of #388 is merged; B wins when Orleans is acceptable everywhere or the maintainer wants one actor runtime before 1.0. Under B Phase 6 is dropped and nothing else changes.

**Class:** Dilemma

</details>

---

## Implementation Phases

Pull requests are named by phase letter and number (W1, S1, B1, I1, A1, X1, F1) and each is at most 15 files; the full file lists are in Estimated File Count. Every skeleton pull request carries the same 13 files (csproj, `PublicAPI.Shipped.txt`, `PublicAPI.Unshipped.txt`, `Encina.slnx`, `UnitTests.csproj` and `GuardTests.csproj` references, options, validator, `ServiceCollectionExtensions.cs`, manifest, options test, DI test, guard test), plus `Directory.Packages.props` where the package pins an SDK.

### Phase 1: Dapr Workflows (pull requests W1 to W3)

> **Goal**: `Encina.Dapr.Workflows`. Prerequisite: #387 pull requests 1 and 2 (`AddEncinaDapr`). Dilemma D2 answered A (B is a separate plan).

<details>
<summary>Tasks</summary>

1. W1 (skeleton): `Encina.Dapr.Workflows.csproj` (net10.0; `Dapr.Workflow` pinned in `Directory.Packages.props` at the version the probe confirms, on the same 1.19.x line as `Dapr.Client`; project reference `Encina.Dapr`), `EncinaDaprWorkflowOptions` (`ServiceIdentity` required: the name of an identity the application declared; a `Configure` hook for the SDK's runtime options), validator, `AddEncinaDaprWorkflows(configure)` registering options with `ValidateOnStart`, the validator and the SDK's workflow runtime with `TryAdd`.
2. W2 (feature): `EncinaWorkflowInput<T>(T Value, string? TenantId, string? CorrelationId)`, `EncinaSendActivity<TRequest, TResponse>` (a `WorkflowActivity` that runs the request through `IRequestContextScopeFactory.RunAsServiceAsync` per Design Choice 3 without `AllowOverInbound`; on a `Left` it throws a failure whose details are the error code only, so the workflow's retry policy applies; with tenancy on a missing tenant is `encina.dapr.workflow_tenant_required`, `InvalidRequest`, R3), `IEncinaWorkflowClient.StartAsync<TInput>(string workflowName, string instanceId, TInput input, CancellationToken)` returning `Either<EncinaError, string>` (a sidecar failure is `encina.dapr.workflow_start_failed`, `Internal`, R4); `Log` 80253-80256 (scheduled, start failed, activity failed with code, activity denied with code); the claim row `DaprCore | 80253-80274 | #4597` in the registry (through `docs-writer`) and the `AssemblyRanges` entry (`Encina.Dapr.Workflows` mapped to `DaprCore`).
3. W3 (tests and docs): `DaprWorkflowsIntegrationTests` on the `Dapr` collection (a `daprd` with the workflow runtime and an actor-capable state component), a contract subclass for the activity failure rule, README, changelog fragment `changelog.d/4597-dapr-workflows.added.md`, load and benchmark justification files.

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

### Phase 2: A Dapr provider for `Encina.Security.Secrets` (pull requests S1 to S3)

> **Goal**: `Encina.Security.Secrets.Dapr`, a read-only `ISecretReader`. Prerequisite: #387 pull requests 1 and 2.

<details>
<summary>Tasks</summary>

1. S1 (skeleton): csproj (project references `Encina.Security.Secrets` and `Encina.Dapr`), `DaprSecretsOptions` (`SecretStoreName` required; no secret in the options), validator, `AddDaprSecrets(configure)` registering options (the shape of `AddAzureKeyVaultSecrets`).
2. S2 (feature): `DaprSecretProvider : ISecretReader` (singleton over the `DaprClient`; the mapping of Design Choice 5; `GetSecretAsync<T>` reads the entries as JSON), registration through `AddEncinaSecrets<DaprSecretProvider>`; codes `encina.secrets.dapr_ambiguous` (`InvalidRequest`, R3) and `encina.secrets.dapr_read_failed` (`Internal`, R4); `Log` 80257 (read failed, error code, never the name); registry claim row and `AssemblyRanges` entry; unit tests over a substituted client, guard edit.
3. S3 (tests and docs): integration test with `daprd` and the local-file secret store component, README (states that `[InjectSecret]` works through this reader), changelog fragment `changelog.d/4597-dapr-secrets.added.md`, justification files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: Encina.Security.Secrets has ISecretReader, InjectSecretAttribute and AddEncinaSecrets<TReader>; AzureKeyVault is the template. The Dapr secrets API is read-only.
TASK: Create Encina.Security.Secrets.Dapr with DaprSecretProvider (reader only), options, AddDaprSecrets, error codes and tests.
KEY RULES: no ISecretWriter or ISecretRotator; no secret name or value in logs, errors or tags; a missing secret is NotFound (R1), a store failure Internal (R4), ambiguity InvalidRequest (R3); TryAdd with a DI test; constant error messages; cancellation never a Left.
REFERENCE FILES: src/Encina.Security.Secrets.AzureKeyVault, src/Encina.Security.Secrets/Abstractions/ISecretReader.cs, src/Encina.Security.Secrets/ServiceCollectionExtensions.cs.
```

</details>

---

### Phase 3: Bindings as triggers (pull requests B1 to B3)

> **Goal**: `Encina.Dapr.Bindings`, input bindings as request triggers. Prerequisite: #387 pull requests 1 and 2.

<details>
<summary>Tasks</summary>

1. B1 (skeleton): csproj (`FrameworkReference` to `Microsoft.AspNetCore.App`, project reference `Encina.Dapr`), `EncinaDaprBindingsOptions` (`ServiceIdentity` required, `AllowUnauthenticatedBindings` default false), validator, `AddEncinaDaprBindings(configure)`.
2. B2 (feature): `Endpoints/DaprBindingEndpointExtensions.cs` with `MapEncinaDaprBinding<TRequest>` (Design Choice 7: the `POST` and `OPTIONS` routes, the constant-time token check of Design Choice 6 tested with a wrong, a missing and an equal-length-wrong token, the identity scope of Design Choice 3 with `AllowOverInbound: true`, a `Left` mapped to a status with `ErrorCategoryHttp`; an unknown binding is `encina.dapr.binding_unknown`, `Internal`, R1), `DaprBindingPayload.cs`, codes `encina.dapr.binding_tenant_required` and `binding_unknown`, `encina.dapr.binding_token_missing` (`Unauthenticated`, R6: no identity; sets `EncinaErrorMetadataKeys.AuthenticateChallenge` to a Dapr token challenge, because the default 401 challenge `Bearer` does not fit the app token, ADR-062 line 64) and `encina.dapr.binding_token_invalid` (`Forbidden`, R6: a denial); `Log` 80258-80261 (rejected with code, handler failed with code, identity or tenant denied with code, unauthenticated opt-out in use at start); tests include the refusal of the scope factory when `AllowOverInbound` is left off and that the opt-out is logged; registry claim row and `AssemblyRanges` entry.
3. B3 (tests and docs): integration test with `daprd` and a cron input binding component, README, changelog fragment `changelog.d/4597-dapr-bindings.added.md`, justification files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: A Dapr input binding makes the sidecar POST to the app at /{bindingName} (and probe it with OPTIONS). Bindings here are triggers that run an Encina request.
TASK: Create Encina.Dapr.Bindings with the endpoint mapping, the token gate, the identity scope and tests.
KEY RULES: no token means deny unless AllowUnauthenticatedBindings is set (explicit and logged at start); constant-time token comparison; run the request only through RunAsServiceAsync with a declared identity and AllowOverInbound true (the endpoint is an inbound request); the tenant is a registration-time value, never the payload; a Left is a non-success status via ErrorCategoryHttp, never 200; no payload, binding name or tenant in logs; a probe test records the OPTIONS behavior of the pinned sidecar.
REFERENCE FILES: src/Encina/Errors/ErrorCategoryHttp.cs, src/Encina/Identity/IRequestContextScopeFactory.cs, src/Encina.AspNetCore.
```

</details>

---

### Phase 4: Cross-service handler invocation (pull requests I1 to I4)

> **Goal**: `Encina.Dapr.Invocation`, named invocables over Dapr service invocation. Prerequisite: #387 pull request 3 (`IDaprServiceInvoker`).

<details>
<summary>Tasks</summary>

1. I1 (skeleton): csproj, `EncinaDaprInvocationOptions` (`AllowedCallerAppIds`, empty denies; `CallerServiceIdentities` map from caller app id to a declared service identity; `AllowUnauthenticatedInvocation` default false), validator, `AddEncinaDaprInvocation(configure)`.
2. I2 (callee): `AddEncinaDaprInvocable<TRequest, TResponse>(name)` (a registry of names, validator rejecting blank and unsafe names), `MapEncinaDaprInvocation()` (`POST /encina/invoke/{name}`: constant-time token gate, caller id gate, a caller with no identity mapping denied, tenant header gate per Design Choice 8, request deserialization only for the registered type, `RunAsServiceAsync` with `AllowOverInbound: true`, `ErrorCategoryHttp` status, no error text in the body), the optional `IDaprInvocationAuditSink` interface (no implementation here); codes `encina.dapr.invocable_unknown` (`Internal`, R1), `encina.dapr.caller_not_allowed` (`Forbidden`, R6), `encina.dapr.invocation_tenant_required`, `encina.dapr.invocation_token_missing` (`Unauthenticated`, R6: no identity; sets the same `AuthenticateChallenge` metadata) and `encina.dapr.invocation_token_invalid` (`Forbidden`, R6: a denial); with `AllowUnauthenticatedInvocation` set the caller-id header can be forged by any in-cluster caller, so the caller allow-list then authenticates nothing: the opt-out is documented as disabling the caller gate too, and the start log says so; `Log` 80262-80266 (rejected with code, invocable unknown, handler failed with code, tenant denied, unauthenticated opt-out in use at start); tests include a tenant header ignored with tenancy off and denied when missing with tenancy on; registry claim row and `AssemblyRanges` entry.
3. I3 (caller): `IDaprHandlerClient.SendAsync<TRequest, TResponse>(string appId, string invocable, TRequest request, CancellationToken)` over `IDaprServiceInvoker` (the `AllowedAppIds` allow-list of #387 applies; the tenant header is set from the ambient `IRequestContext.TenantId` and omitted when none; a status maps back to an `EncinaError` with the category of its `ErrorCategoryHttp` class and a constant message), DI, tests.
4. I4 (tests and docs): integration test with two `daprd` sidecars and two test hosts (a round trip, a denied caller, a missing tenant with tenancy on), contract test of the status mapping against `ErrorCategoryHttp`, README, changelog fragment `changelog.d/4597-dapr-invocation.added.md`, justification files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: IDaprServiceInvoker (#387) posts JSON to appId/method with an allow-list of app ids. Encina has no remote handler protocol; this is the Dapr one (Design Choice 8 option A).
TASK: Create Encina.Dapr.Invocation: invocable registry, the callee endpoint with its gates, the caller client, error mapping and tests.
KEY RULES: names cross the wire, never CLR type names; empty AllowedCallerAppIds denies and an unmapped caller denies; token, caller and tenant gates fail closed with a logged opt-out; constant-time token comparison; RunAsServiceAsync with AllowOverInbound true only here, tested to be refused without it; the response never carries error text; cancellation never a Left; a probe test records the caller-id header the pinned sidecar sets; named ADR-062 categories; no payload, app id or tenant in logs.
REFERENCE FILES: docs/plans/dapr-integration-implementation-plan-387.md (phase 3), src/Encina/Errors/ErrorCategoryHttp.cs, src/Encina/Identity/IRequestContextScopeFactory.cs, docs/plans/service-configuration-implementation-plan-382.md (design choice 5).
```

</details>

---

### Phase 5: Invocation audit (pull requests A1 to A3)

> **Goal**: `Encina.Dapr.Audit` records every invocation, both directions. Prerequisite: Phase 4 and `Encina.Security.Audit` on `main` (it is).

<details>
<summary>Tasks</summary>

1. A1 (entry factory; the package has no options, so no skeleton of options and DI exists and nothing is registered yet): csproj (project references `Encina.Dapr.Invocation` and `Encina.Security.Audit`), `DaprInvocationAuditEntryFactory` (builds the entry of Design Choice 9 with `TimeProvider`, never the payload), its unit and guard tests, `PublicAPI` files, `Encina.slnx`, test references and manifest.
2. A2 (feature): `AuditedDaprServiceInvoker` (a decorator over `IDaprServiceInvoker`, the mechanism has two parts. When `AddEncinaDaprAudit()` runs after an invoker registration it replaces that last `IDaprServiceInvoker` descriptor with the decorator and keeps the replaced descriptor as the inner service. When it runs before any invoker registration, or the application registers its own invoker afterwards, there is no descriptor to wrap and a later `TryAdd` or `Add` would silently drop the decorator, so `DaprAuditStartCheck` (an `IHostedService` registered with `TryAddEnumerable`, one more file in A2) resolves `IDaprServiceInvoker` at host start and fails the start closed, with the error code only, when the resolved invoker is not the decorator. Lifetimes: the decorator takes the lifetime of the descriptor it replaces (the application's invoker may be scoped, as #387 registers with `TryAdd` and an application may register its own), and the inner invoker is built from that descriptor's implementation type, factory or instance; the start check, a singleton, never resolves the invoker from the root provider: it opens `IServiceScopeFactory.CreateScope()` and resolves inside it, so `ValidateScopes` holds; the DI test adds a scoped application invoker in both orders; a `TryAdd` alone would do nothing once #387 registered the invoker and the audit would silently be missing), `DaprInvocationAuditSink : IDaprInvocationAuditSink` for the callee side, `AddEncinaDaprAudit()` (registers the sink with `TryAdd` and the decorator by replacement; resolves `IOperationAuditStore` per call through `IServiceScopeFactory`, never into a singleton); the failure rule of Design Choice 9; `Log` 80267 (audit write failed after an executed invocation, error code); registry claim row and `AssemblyRanges` entry; tests: entry fields, outcome mapping (Denied for a gate refusal), the two failure rules, a DI test that builds the provider with `ValidateOnBuild` and `ValidateScopes` with `AddEncinaDaprAudit()` called before and after `AddEncinaDapr()`, and before and after the application's own `IDaprServiceInvoker` registration, asserting in each order that the resolved invoker is the decorator or that the start check fails the host, never a plain invoker with no audit; guard tests.
3. A3 (docs): integration test with an in-memory audit store, README, changelog fragment `changelog.d/4597-dapr-audit.added.md`, justification files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: Phase 4 is merged: IDaprServiceInvoker, the callee endpoint and IDaprInvocationAuditSink exist. OperationAuditEntry has required members (Id, CorrelationId, Action, EntityType, Outcome, TimestampUtc, StartedAtUtc, CompletedAtUtc).
TASK: Create Encina.Dapr.Audit with the entry factory, the decorator, the sink, AddEncinaDaprAudit and tests.
KEY RULES: fill every required member; time only through TimeProvider; never the payload; follow the failure rule of Design Choice 9 as the maintainer answers; resolve IOperationAuditStore through a scope, never into a singleton; the decorated call's own Left is never replaced by an audit success; no tenant or app id in logs.
REFERENCE FILES: src/Encina.Security.Audit/OperationAuditEntry.cs, src/Encina.Security.Audit/AuditPipelineBehavior.cs, src/Encina.Security.Secrets/Auditing/AuditedSecretReaderDecorator.cs.
```

</details>

---

### Phase 6: Dapr Actors (pull requests X1 to X4, only if D5 is A)

> **Goal**: `Encina.Dapr.Actors`, a second runtime for `IActorSystem`. Prerequisite: #388 pull request 1 (`Encina.Actors`), Phase 4 for the identity pattern.

<details>
<summary>Tasks</summary>

1. X1 (skeleton): csproj (`Dapr.Actors` and `Dapr.Actors.AspNetCore` pinned in `Directory.Packages.props` after the probe, on the 1.19.x line; project references `Encina.Actors` and `Encina.Dapr`), options (`ServiceIdentity`, `AllowUnauthenticatedActors` default false), validator, `AddEncinaDaprActors`.
2. X2 (system): `DaprActorSystem : IActorSystem` (`GetActor<TActor>(ActorId)` returns `Left` when `TActor` is not a Dapr actor interface, `encina.dapr.actor_interface_required`, `InvalidRequest`, R3 (a package-owned code, so it carries the `encina.dapr.` prefix); the proxy is created through `ActorProxy` with the actor type and the id), DI edit, tests.
3. X3 (actor token gate and actor base). First, a token gate on the `/actors/...` routes that runs before any elevation: an endpoint filter on the group `MapEncinaDaprActors()` returns, with the constant-time app-token check of Design Choice 6 (`CryptographicOperations.FixedTimeEquals`), `encina.dapr.actor_token_missing` (`Unauthenticated`, R6: no identity) or `encina.dapr.actor_token_invalid` (`Forbidden`, R6: a denial); with no token configured it denies unless the explicit opt-out `AllowUnauthenticatedActors` (default false, logged once at start as EventId 80268, as B2 and I2 use 80261 and 80266) is set; a test shows a request without a valid token never reaches the actor and never opens the service scope. What the SDK does by default was not verified here (no network access to its source): the plan assumes `Dapr.Actors.AspNetCore` does NOT validate `APP_API_TOKEN` on the actor routes unless the application adds Dapr authentication and requires it on them, and does not rely on it; the X1 probe test also confirms that an endpoint filter runs on the SDK's actor routes (`MapActorsHandlers` maps plain request handlers, so this is unchecked today); if it does not, the fallback is a middleware scoped to the `/actors` path and placed before the Encina context middleware, which preserves the order gate then elevation; the probe records what the pinned SDK does, and if it validates, the Encina gate stays as a second, independent check. Both token codes set `EncinaErrorMetadataKeys.AuthenticateChallenge` to a Dapr token challenge value (not the default `Bearer`, ADR-062 line 64), as do `binding_token_missing` and `invocation_token_missing`. Then `EncinaDaprActor<TState>` (an `Actor` base: `SendAsync` through `RunAsServiceAsync` with `AllowOverInbound: true`, only after that gate, because Dapr actor calls arrive as HTTP requests through the context middleware (Design Choice 3), tested to be refused without it and with a user identity; state through the actor state manager, explicit `SaveStateAsync`), the tenant rule (a tenant inside an actor id is wire data: with tenancy on the call is denied with the `encina.actors.tenant_not_verified` constant of #388's `ActorErrorCodes` (`Forbidden`, R6, not redeclared here) unless the application registered the tenant verifier #388 defines or the explicit, logged opt-in), `Log` 80268 (opt-out in use at start) and 80269-80274 (the actor messages), registry claim row and `AssemblyRanges` entry, tests.
4. X4 (tests and docs): integration test with `daprd` and an actor-capable state component, README, changelog fragment `changelog.d/4597-dapr-actors.added.md`, justification files.

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: #388 delivered Encina.Actors (ActorId, IEncinaActor, IActorSystem) and its Orleans adapter with an opt-in tenant verification that fails closed. The maintainer confirmed Dapr actors.
TASK: Create Encina.Dapr.Actors with DaprActorSystem, the actor base, the tenant gate and tests, mirroring the Orleans adapter's rules.
KEY RULES: a tenant in an actor id is wire data, never proof; deny with tenancy on unless verified; run only under a declared identity; the Dapr actor interface requirement is checked and returned as a Left; reuse #388's error-code constants; no actor id or tenant in logs; TryAdd with a DI test; targets never go down.
REFERENCE FILES: docs/plans/virtual-actors-implementation-plan-388.md, src/Encina/Identity/IRequestContextScopeFactory.cs, src/Encina.Dapr.Invocation (after Phase 4).
```

</details>

---

### Phase 7: Documentation and finalization (pull request F1)

<details>
<summary>Tasks</summary>

1. F1: `docs/features/dapr-building-blocks.md` (a feature page: each package, its identity model, its gates and what is not delivered: output bindings unless D7 is B, a lock or cache backend, a workflow saga backend unless D2 is B), `docs/INVENTORY.md` rows, `ROADMAP.md` rows; XML documentation on every public API (in each pull request); changelog fragments as listed per phase (through `mechanical-fixer`); no hand-typed coverage figures (covref markers).
2. Per-file coverage targets. Each is set in the manifest edit of the pull request that carries its test file; a Contract or Integration figure is entered in the tests-and-docs pull request of its phase (W3, S3, B3, I4, A3, X4), never earlier. All files are new, so no manifest row exists on `main`. A 0 means no test of that flag is written for the file: internal or pure files are reached by unit tests, and guard 0 applies to files with no public parameter.

   | File (pull request that sets it) | Unit | Guard | Contract | Property | Integration | Justification |
   |------|-----:|------:|---------:|---------:|------------:|---------------|
   | `EncinaSendActivity.cs` (W2; Contract and Integration in W3) | 90 | 20 | 50 | 0 | 55 | A substituted scope factory drives every branch; contract covers the failure rule; one real runtime run reaches the rest |
   | `EncinaWorkflowClient.cs` (W2; Integration in W3) | 90 | 30 | 0 | 0 | 55 | Success and sidecar-failure branches by unit test; one real start |
   | `DaprSecretProvider.cs` (S2; Integration in S3) | 92 | 30 | 0 | 0 | 60 | Every mapping branch with a fake client; the file component covers the real read |
   | `DaprBindingEndpointExtensions.cs` (B2; Integration in B3) | 90 | 25 | 0 | 0 | 55 | A test server covers the gates; a cron binding covers the real trigger |
   | `DaprInvocableRegistry.cs`, `DaprInvocationEndpoint.cs` (I2; Contract and Integration in I4) | 90 | 25 | 60 | 0 | 55 | Gates and mapping by unit tests; the contract test pins the status mapping; two sidecars cover the round trip |
   | `DaprHandlerClient.cs` (I3; Contract and Integration in I4) | 90 | 30 | 60 | 0 | 55 | Status mapping asserted against `ErrorCategoryHttp`; integration through the same two sidecars |
   | `AuditedDaprServiceInvoker.cs`, `DaprInvocationAuditEntryFactory.cs` (A1, A2) | 92 | 30 | 0 | 0 | 0 | Pure mapping over fakes; the audit store is substituted; no contract or integration test is written for a decorator over substituted dependencies |
   | `DaprActorSystem.cs`, `EncinaDaprActor.cs` (X2, X3; Integration in X4) | 88 | 25 | 0 | 0 | 55 | Gate and proxy-creation branches by unit test; one actor round trip in Docker |
   | Options, validators, `ServiceCollectionExtensions.cs` of each package (skeleton pull request) | 95 | 40 | 0 | 0 | 0 | Pure data and registration; guard reaches the null checks only |
   | Error-code constants and `Log` files (the pull request that adds each) | 100 | 0 | 0 | 0 | 0 | Constants and generated methods, each called by an emitter of its pull request; no parameter to guard |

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
| `IRequestContextScopeFactory`, `IdentityScopeOptions` | `src/Encina/Identity/` | Declared service identity for activities, bindings, invocations and actors; `AllowOverInbound` for the two HTTP endpoints |
| `ISecretReader`, `AddEncinaSecrets<TReader>`, `InjectSecretAttribute` | `src/Encina.Security.Secrets/` | The provider contract, registration and the attribute path |
| `IOperationAuditStore`, `OperationAuditEntry`, `OperationAuditOptions` | `src/Encina.Security.Audit/` | The audit entry and the pipeline's failure mode (option A of Design Choice 9) |
| `ErrorCategoryHttp` | `src/Encina/Errors/ErrorCategoryHttp.cs` | HTTP status of a `Left` at the endpoints and back |
| `Encina.Dapr`, `IDaprServiceInvoker` (planned, #387) | `src/Encina.Dapr/` (not on `origin/main`) | Client, options, invoker, health |
| `Encina.Actors` (planned, #388) | `src/Encina.Actors/` (not on `origin/main`) | The contract and error codes of Phase 6 |
| `MultiTenancyMarker`, `IRequestContext.TenantId` | `src/Encina/Abstractions/` | Tenancy signal and ambient tenant |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `DaprCore` (#387) | 80253-80274 | The spare part of the range 80250-80299 that the #387 plan registers (ids 80250-80252 used there). Allocation, packed: workflows 80253-80256, secrets 80257, bindings 80258-80261, invocation 80262-80266, audit 80267, actors 80268-80274 (seven messages, only if D5 is A; if not, 80268-80274 stay spare). 80275-80299 stay spare. The registry on `main` has no Dapr row yet (#387 pull request 2 registers the range), so each pull request that adds a `Log` file adds its claim row to "Plan claims inside existing ranges and blocks" and the `AssemblyRanges` entry of its assembly in `EncinaEventIdAllocationTests` (an entry may list several assemblies for one range). #4598 claims `DaprStateStore` 80303-80304, not here. #4593 needs no id |

### Estimated File Count

| Category | Files | Notes |
|----------|------:|-------|
| Production code | about 45 | five packages (six with actors): csproj, options, validator, DI, feature classes, error codes, `Log` |
| Tests | about 55 | unit, guard, contract, integration per package, DI tests |
| Shared edits | about 40 | `Encina.slnx`, `Directory.Packages.props`, test `.csproj` files, manifests, `PublicAPI` files, `EncinaEventIdAllocationTests`, registry |
| **W1** | **14** | skeleton (13) plus `Directory.Packages.props`; about 500 lines |
| **W2** | **14** | input wrapper, activity, client interface, client, codes, `Log`, DI edit, `PublicAPI.Unshipped.txt` edit, activity test, client test, guard edit, manifest edit, registry claim row, `AssemblyRanges` entry; about 900 lines |
| **W3** | **11** | integration test, contract test, `ContractTests.csproj` and `IntegrationTests.csproj` edits, `Dapr` collection fixture edit, workflow component YAML, README, fragment, 2 justification files, manifest edit; about 450 lines |
| **S1** | **13** | skeleton; about 400 lines |
| **S2** | **10** | provider, DI edit, codes, `Log`, `PublicAPI.Unshipped.txt` edit, provider test, guard edit, manifest edit, registry claim row, `AssemblyRanges` entry; about 600 lines |
| **S3** | **9** | integration test, `IntegrationTests.csproj` edit, fixture edit, secret store component YAML, README, fragment, 2 justification files, manifest edit; about 300 lines |
| **B1** | **13** | skeleton; about 450 lines |
| **B2** | **12** | endpoint extensions, payload, codes, `Log`, DI edit, `PublicAPI.Unshipped.txt` edit, endpoint test, gate test, guard edit, manifest edit, registry claim row, `AssemblyRanges` entry; about 800 lines |
| **B3** | **9** | integration test, `IntegrationTests.csproj` edit, fixture edit, cron binding component YAML, README, fragment, 2 justification files, manifest edit; about 300 lines |
| **I1** | **13** | skeleton; about 450 lines |
| **I2** | **13** | registry, endpoint, sink interface, codes, `Log`, DI edit, `PublicAPI.Unshipped.txt` edit, registry test, endpoint test, guard edit, manifest edit, registry claim row, `AssemblyRanges` entry; about 900 lines |
| **I3** | **9** | client interface, client, codes edit, DI edit, `PublicAPI.Unshipped.txt` edit, client test, status-mapping test, guard edit, manifest edit; about 500 lines |
| **I4** | **10** | 2-sidecar integration test, contract test, `ContractTests.csproj` and `IntegrationTests.csproj` edits, README, fragment, 2 justification files, manifest edit, fixture edit; about 500 lines |
| **A1** | **10** | csproj, 2 `PublicAPI` files, `Encina.slnx`, `UnitTests.csproj` and `GuardTests.csproj` references, entry factory, factory test, factory guard test, manifest; about 350 lines |
| **A2** | **12** | decorator, sink, start check, DI, `Log`, `PublicAPI.Unshipped.txt` edit, decorator test, sink test, guard edit, manifest edit, registry claim row, `AssemblyRanges` entry; about 700 lines |
| **A3** | **6** | integration test, `IntegrationTests.csproj` edit, README, fragment, 2 justification files; about 250 lines |
| **X1** | **14** | skeleton (13) plus `Directory.Packages.props`; about 450 lines |
| **X2** | **8** | `DaprActorSystem`, DI edit, codes, `PublicAPI.Unshipped.txt` edit, system test, registration test, guard edit, manifest edit; about 500 lines |
| **X3** | **13** | actor base, token gate filter, tenant gate, DI edit, codes edit, `Log`, `PublicAPI.Unshipped.txt` edit, actor test, gate test, guard edit, manifest edit, registry claim row, `AssemblyRanges` entry; about 900 lines |
| **X4** | **8** | integration test, `IntegrationTests.csproj` edit, fixture edit, actor state component YAML, README, fragment, 2 justification files; about 450 lines |
| Registry claim rows | one row per package | the row `DaprCore | <ids> | #4597` is added by the first pull request of a package that has a `Log` file and extended by none, so each package has one row |
| **F1** | **4** | feature page, INVENTORY, ROADMAP, registry doc; about 200 lines |

Implementers and callers: every interface here is new (`IEncinaWorkflowClient`, `IDaprHandlerClient`, `IDaprInvocationAuditSink`) or consumed unchanged (`IDaprServiceInvoker`, `ISecretReader`, `IActorSystem`), so no existing implementer changes; Phase 5 decorates `IDaprServiceInvoker` without changing it. Each pull request builds alone in order; I3 and A2 use types from I2 and the invoker of #387, which are earlier. Error codes are owned per package, so no two pull requests declare the same constant.

---

## Combined AI Agent Prompts

<details>
<summary>Combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina is a pre-1.0 .NET 10 / C# 14 library; no backward compatibility, zero warnings, ROP (Either<EncinaError, T>). #387 delivers Encina.Dapr (client, options, invoker, state-store stores); this plan adds the Dapr items it left out as separate packages.

IMPLEMENTATION OVERVIEW: W1-W3 Encina.Dapr.Workflows; S1-S3 Encina.Security.Secrets.Dapr (read-only); B1-B3 Encina.Dapr.Bindings (input triggers); I1-I4 Encina.Dapr.Invocation (named invocables, callee endpoint, caller client); A1-A3 Encina.Dapr.Audit; X1-X4 Encina.Dapr.Actors only if the maintainer confirms; F1 documentation. Dilemmas D1 to D8 are implemented as the maintainer answers, the recommended options until then.

KEY PATTERNS: entry-point work runs under a declared service identity through IRequestContextScopeFactory (AllowOverInbound true only in the HTTP entry points, the bindings and invocation endpoints and the actor routes, each behind its constant-time app-token gate and, for invocation, the caller gate; the token-missing codes set the AuthenticateChallenge metadata); every gate fails closed with an explicit, logged opt-out and a constant-time token comparison; no EncinaError.Message, name, id, tenant or payload in logs, errors, tags or workflow history; named ADR-062 categories; cancellation never a Left; time through TimeProvider; TryAdd with a DI test (ValidateOnBuild, ValidateScopes); a singleton never holds a scoped service; EventIds only inside 80253-80274 of DaprCore; at most 15 files per pull request; targets never go down; CRAP <= 10.

REFERENCE FILES: docs/plans/dapr-integration-implementation-plan-387.md, docs/plans/dapr-pubsub-implementation-plan-242.md, docs/plans/virtual-actors-implementation-plan-388.md, src/Encina/Identity/IRequestContextScopeFactory.cs, src/Encina.Security.Secrets.AzureKeyVault, src/Encina.Security.Audit.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | No state-store cache backend: the caching set is the eight providers of AGENTS.md section 5. Secrets caching is `Encina.Security.Secrets`' own decorator. |
| 2 | OpenTelemetry | ⏭️ | Spans and meters per entry point (and the tenant tag only with tenancy on, ADR-054 D4) are deferred to #4643 ([DEBT] Dapr follow-up packages: spans, meters and the tenant tag); the Log messages and error codes are in this plan. |
| 3 | Structured Logging | ✅ | Ids 80253-80274 of `DaprCore`; error codes only. |
| 4 | Health Checks | ❌ | The sidecar check is #387's; no new dependency to check. |
| 5 | Validation | ✅ | Options validators at startup; invocable names and binding names validated; inbound payloads deserialized only to registered types. |
| 6 | Resilience | ⏭️ | Dapr's own resiliency policies and the invoker timeout of #387 apply; Encina decorators are #4363's and #742's concern. |
| 7 | Distributed Locks | ❌ | The lock set stays closed (AGENTS.md section 5); workflows and actors bring their own concurrency. |
| 8 | Transactions | ❌ | No unit of work; a workflow activity runs one request, atomicity is the handler's. |
| 9 | Idempotency | ✅ | Workflow instance ids are caller-chosen and idempotent starts are the workflow runtime's; invocation and binding retries rely on handlers being idempotent (documented). |
| 10 | Multi-Tenancy | ✅ | Tenant from the workflow input, the binding registration and the invocation header; with tenancy on a missing tenant denies (Design Choices 3, 7 and 8). |
| 11 | Module Isolation | ⏭️ | Module context follows when #747 and #761 land; the entry points have no module today. |
| 12 | Audit Trail | ✅ | Phase 5 audits every invocation in both directions (Design Choice 9). |

---

## Prerequisites & Dependencies

- **Blocking**: #387 pull requests 1 to 3 (`Encina.Dapr`, `AddEncinaDapr`, the invoker) for every phase; #388 pull request 1 (`Encina.Actors`) for Phase 6; Phase 4 for Phase 5.
- **Related, not blocking**: #242 (pub/sub), #4598 (tenant-aware state stores), #4593 (Event Mesh Dapr adapter), #382 (`SendToService`, the general protocol that D4 option B waits for), #720 (saga compensation, the saga model of D2), #1164 (persisted identity, the option C of D6), #4363 (tenant and module metadata of new transports), #3420 (denials answered as server errors: the endpoints map categories with `ErrorCategoryHttp` and follow that fix when it lands).
- **Sibling plans**: #4592, #4593 and #4598 do not edit any package of this plan.

---

## Next Steps

1. Ask the maintainer D1 to D8 when work on #4597 starts; record the answers in `## Maintainer Decisions`.
2. The orchestrator opens the worker-sized sub-issues for the pull requests listed (at most 15 files each, AGENTS.md section 11) in the issue's order: workflows, secrets, bindings, invocation, audit, then actors if confirmed.
3. W1 to W3 first, after #387 pull requests 1 and 2.
4. F1 last: documentation and finalization.
