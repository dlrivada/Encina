# Implementation Plan: webhook support, typed handlers and a secured outbound sender

> **Issue**: [#202](https://github.com/dlrivada/Encina/issues/202)
> **Type**: Feature
> **Complexity**: High (7 pull requests, extends `Encina.Webhooks`, no new database store)
> **Estimated Scope**: ~1,100 lines of production code + ~1,800 lines of tests and documentation
> **Family**: aspnet-api-3 webhooks. The shared inbound pieces are **owned by the #731 plan** (`docs/plans/webhook-payload-validation-implementation-plan-731.md`). Implementation order: #731 phases 1 to 5 first, then this plan.

---

## Summary

Adds what #202 needs on top of the ingestion core: a typed `IWebhookHandler<TPayload>` that runs through the Encina pipeline (so the Inbox, validation and authorization apply), one more vendor preset, and an outbound sender with server-side request forgery (SSRF) protection, mandatory signing, resilience and durable retry with dead-letter through the existing Outbox.

- **Affected packages**: `Encina.Webhooks` (created by #731); one range added to `src/Encina/Diagnostics/EventIdRanges.cs`.
- **Not rebuilt here**: signature verification, timestamp window, replay refusal, secrets resolver, event id, inbox key, payload validation, HTTP answers and size limits (all in the #731 plan).
- **Provider category**: no new store. The durable path uses the Outbox and the dead letter queue (`IDeadLetterStore`, ADR-046), which exist for the 10 database providers; it is proven on all 10 with integration tests.
- **Gate**: [#3389](https://github.com/dlrivada/Encina/issues/3389) asks for a written outbound requirements note before any plan and is still open. This plan states its proposed answers as Dilemmas (choices 4 to 7); the sender phases (2 to 6) must not start until the note or the maintainer's answers exist. Home and caller identity are #731 plan choices 1 and 6 ([#3388](https://github.com/dlrivada/Encina/issues/3388)). The HMAC-SHA1 question (D2 of #202) is #731 plan choice 3.

---

## Design Choices

<details>
<summary><strong>1. How a typed handler is executed</strong></summary>

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (operations return `Either<EncinaError, T>`, errors are never swallowed) and the #202 acceptance item "Inbox pattern integration", together with the #202 decision register item 4 (a `Left` fails the delivery).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The handler is invoked by an internal `WebhookDeliveryCommand<TPayload>` (`ICommand<Unit>`, `IIdempotentRequest`) dispatched with `IEncina.Send`** | Inbox, authorization, validation, transaction and audit behaviors apply with no new code | One generic command type per payload |
| **B) The endpoint calls the handler directly** | Fewer types | Skips the pipeline, so no Inbox idempotency |

### Chosen Option: **A, an internal command through the pipeline**

### Rationale

- The handler signature is `Task<Either<EncinaError, Unit>> HandleAsync(TPayload payload, WebhookContext context, CancellationToken cancellationToken)`.
- `WebhookContext` carries source, tenant and event id, never headers with secrets.

</details>

<details>
<summary><strong>2. How handlers are registered</strong></summary>

**Class:** Dilemma (recommended, pending the maintainer)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Explicit `AddEncinaWebhookHandler<TPayload, THandler>()` plus `MapEncinaWebhookHandler<TPayload>(source, pattern)`** | Route and source visible in the host; no assembly scanning at startup | Two lines per webhook |
| **B) A `[Webhook("stripe", Path = ...)]` attribute discovered by scanning, as in the issue sample** | One declaration next to the handler | Routes hidden in attributes; scanning; a duplicate path found only at run time |

### Chosen Option: **A, explicit registration** (recommended, pending the maintainer)

### Rationale

- B wins for applications with many webhooks and module-style discovery; A for a small number of sources. B can be added later on top of A.
- The `[IdempotentWebhook]` attribute of the issue is not needed under either option: idempotency is always on (#731 plan, choice 13).

</details>

<details>
<summary><strong>3. Durable retry and dead-letter for outbound deliveries</strong></summary>

**Class:** Dilemma (recommended, pending the maintainer)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `IWebhookSender` makes one attempt; `IWebhookPublisher` stores an `OutboundWebhookNotification` in the Outbox, whose handler calls the sender; the Outbox backoff, `Retry-After` support and dead-letter capture apply** | Survives restarts; atomic with business data; no new store on 10 providers | Durable delivery requires the Outbox; dead letters carry the `Outbox` source pattern |
| **B) The sender retries in process (resilience pipeline) and writes a dead letter with a new `Webhook` source pattern** | Works without the Outbox | Attempts are lost on restart; a new `DeadLetterSourcePatterns` value; a second retry engine |
| **C) A new delivery-attempt store** | Per-attempt history | A new store on 10 providers |

### Chosen Option: **A, one attempt plus the Outbox** (recommended, pending the maintainer)

### Rationale

- A wins when delivery must not be lost; B for hosts without a database; C if an application needs a queryable delivery history.
- Under A the sender adds no retry of its own, so retries are not multiplied.

</details>

<details>
<summary><strong>4. Egress policy (#3389 question 1)</strong></summary>

**Class:** Dilemma (recommended, pending the maintainer)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Refuse private, loopback, link-local, metadata and unspecified addresses by default, with an explicit host allow-list that is logged** | Any public receiver works without configuration | The application must keep the allow-list narrow |
| **B) Allow-list only: nothing is sent to a host that is not listed** | Strongest control | Unusable when subscribers register their own URLs without an approval step |

### Chosen Option: **A, deny-list by default with explicit exceptions** (recommended, pending the maintainer)

### Rationale

- A wins for tenant-registered subscriber URLs; B for a fixed set of partners. Both fail closed for internal addresses.

</details>

<details>
<summary><strong>5. Redirects (#3389 question 2)</strong></summary>

**Class:** Dilemma (recommended, pending the maintainer)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Never follow; a 3xx is a failed delivery** | No second destination to control; the signed request is not replayed elsewhere | Receivers that move need a URL update |
| **B) Follow up to a small limit, re-running the egress check on every hop** | Tolerates moved endpoints | Signed body sent to a host the sender did not choose |

### Chosen Option: **A, never follow** (recommended, pending the maintainer)

### Rationale

- B wins when receivers are outside the application's control and redirect routinely.

</details>

<details>
<summary><strong>6. Signature of outgoing requests (#3389 question 3)</strong></summary>

**Class:** Dilemma (recommended, pending the maintainer)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Timestamped HMAC over `timestamp.body` (the Stripe-style scheme of the #731 plan)** | The Encina verifier checks it by configuration; common among receivers | Not the AntiTampering format |
| **B) The `Encina.Security.AntiTampering` canonical scheme** | Existing signer for Encina-to-Encina calls | Third-party receivers cannot easily verify it |

### Chosen Option: **A, timestamped HMAC** (recommended, pending the maintainer)

### Rationale

- A wins for third-party subscribers; B when every receiver is an Encina service already using AntiTampering.
- A delivery id header stays the same across retries so receivers can deduplicate.

</details>

<details>
<summary><strong>7. Payload size and timeout limits (#3389 question 4)</strong></summary>

**Class:** Dilemma (recommended, pending the maintainer)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Global options with safe defaults (body 256 KiB, attempt timeout 10 s, response read cap 64 KiB)** | One place to reason about | A slow subscriber cannot get a longer timeout |
| **B) Per-tenant overrides on top of the defaults** | Fits mixed subscribers | More configuration and tests; needs the #1257 per-tenant configuration |

### Chosen Option: **A, global safe defaults** (recommended, pending the maintainer)

### Rationale

- B wins when subscribers differ widely. The numbers are proposals for the #3389 note.

</details>

<details>
<summary><strong>8. Where the destination is checked</strong></summary>

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (security gates fail closed) and [#852](https://github.com/dlrivada/Encina/issues/852); `EndpointValidator` itself documents that a literal-host check cannot detect DNS rebinding, and [#3389](https://github.com/dlrivada/Encina/issues/3389) lists redirects and DNS rebinding among the SSRF cases to test.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Check the URI before sending and every resolved address at connect time (`SocketsHttpHandler.ConnectCallback`, `EndpointValidator.ClassifyAddress`), with proxy use off by default** | A name that resolves to an internal address is refused | A custom connect callback to test |
| **B) Check only the URI** | Simple | DNS rebinding passes |

### Chosen Option: **A, check at connect time too**

### Rationale

- HTTPS is required unless `AllowInsecureHttp` is set (`EndpointPolicy.ForHttps`). A proxy would hide the real address from the check, so enabling one requires an explicit, logged option.

</details>

<details>
<summary><strong>9. Secrets and unsigned sends</strong></summary>

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (key material is `[JsonIgnore]` and `ToString()` is overridden; gates fail closed) and SPEC-002 REQ-061 (secrets resolve per tenant).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The delivery names a secret; `IWebhookSecretResolver` resolves it for the tenant at send time; no secret means no send; an unsigned send needs an explicit logged option** | Secrets never stored in the Outbox row or logs | The resolver is called on every attempt |
| **B) The secret travels with the delivery request** | Simple | Secrets persisted in the Outbox table |

### Chosen Option: **A, resolve by name at send time**

### Rationale

- With `MultiTenancyMarker` registered, a delivery without a tenant fails (`Left`) and is retried or dead-lettered, never sent with another tenant's secret.

</details>

---

## Implementation Phases

Each phase is one pull request (at most 15 files and 1,500 lines) that builds alone; there are 7. Prerequisite: #731 phases 1 to 5 merged.

### Per-file coverage targets

| File (under `src/Encina.Webhooks/`) | unit | guard | contract | property | integration | Justification |
|---|:-:|:-:|:-:|:-:|:-:|---|
| `Handlers/*.cs` | 95 | 35 | 60 | 0 | 0 | Dispatch adapter; contract proves handler `Left` fails the delivery |
| `Hosting/WebhookHandlerEndpointExtensions.cs` | 90 | 35 | 0 | 0 | 0 | TestServer unit tests |
| `Outbound/WebhookEgressGuard.cs` | 95 | 40 | 0 | 80 | 0 | Security decision; invariants over arbitrary addresses |
| `Outbound/WebhookSigner.cs` | 100 | 50 | 0 | 80 | 0 | Round trip with the verifier |
| `Outbound/WebhookOutboundOptions.cs`, `WebhookSendOptions.cs`, `WebhookDeliveryResult.cs` | 100 | 50 | 0 | 0 | 0 | Options and records |
| `Outbound/WebhookOutboundErrors.cs` | 100 | 0 | 0 | 0 | 0 | Factories without checked parameters |
| `Outbound/HttpWebhookSender.cs` | 90 | 35 | 50 | 0 | 0 | Fake HTTP handler; no external dependency in tests |
| `Outbound/OutboundWebhookNotification*.cs`, `OutboxWebhookPublisher.cs`, `IWebhookPublisher.cs` | 95 | 35 | 50 | 0 | 70 (phase 6) | Outbox round trip proven on real databases |
| `Diagnostics/*.cs` | 90 | 0 | 0 | 0 | 0 | Log and metric wrappers, internal |

Interface files without executable lines declare 0 in every flag (no coverable lines).

### Phase 1: Typed handlers

<details>
<summary>Tasks</summary>

Pull request 1, 13 files (paths under `src/Encina.Webhooks/` unless stated):

1. `Handlers/IWebhookHandler.cs`: `public interface IWebhookHandler<in TPayload>` and `public sealed record WebhookContext(string Source, string? TenantId, string EventId)`
2. `Handlers/WebhookDeliveryCommand.cs`
3. `Handlers/WebhookDeliveryCommandHandler.cs`
4. `Hosting/WebhookHandlerEndpointExtensions.cs`: `MapEncinaWebhookHandler<TPayload>` over the core `MapEncinaWebhook<TPayload, TCommand>`
5. `ServiceCollectionExtensions.cs`: `AddEncinaWebhookHandler<TPayload, THandler>()` registering handler and command handler
6. `Signatures/WebhookSignaturePresets.cs`: `GitHub()`
7. `PublicAPI.Unshipped.txt`
8. `.github/coverage-manifest/Encina.Webhooks.json`
9. `tests/Encina.UnitTests/Webhooks/WebhookHandlerTests.cs`
10. `tests/Encina.UnitTests/Webhooks/WebhookHandlerRegistrationTests.cs` (`ValidateOnBuild`, `ValidateScopes`)
11. `tests/Encina.GuardTests/Webhooks/WebhookHandlerGuardTests.cs`
12. `tests/Encina.ContractTests/Webhooks/WebhookHandlerContractTests.cs`
13. `changelog.d/202-webhook-handlers.added.md`

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina.Webhooks (from #731) maps a webhook to a command that implements IIdempotentRequest.
TASK: Add IWebhookHandler<TPayload>, the delivery command and handler, endpoint mapping, registration and the GitHub
preset, exactly the 13 files of the phase 1 list.
KEY RULES: dispatch only through IEncina.Send; a Left is never answered with success; the command handler is
registered by AddEncinaWebhookHandler (registration completeness); vendor header names checked against vendor docs.
REFERENCE FILES: src/Encina/Abstractions/CqrsContracts.cs, src/Encina.Messaging/Inbox/InboxPipelineBehavior.cs,
docs/plans/webhook-payload-validation-implementation-plan-731.md.
```

</details>

### Phase 2: Egress guard and signer

<details>
<summary>Tasks</summary>

Pull request 2, 10 files. Gate: choices 4, 5, 6, 7 answered.

1. `Outbound/WebhookOutboundOptions.cs`
2. `Outbound/WebhookEgressGuard.cs`: `Either<EncinaError, Unit> CheckUri(Uri destination)` and `ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken cancellationToken)`
3. `Outbound/WebhookSigner.cs` (reuses the scheme record of #731; `TimeProvider` timestamp)
4. `PublicAPI.Unshipped.txt`
5. `.github/coverage-manifest/Encina.Webhooks.json`
6. `tests/Encina.UnitTests/Webhooks/WebhookEgressGuardTests.cs` (loopback, 169.254.169.254, private, IPv4-mapped IPv6, a name resolving to a private address, allow-list)
7. `tests/Encina.UnitTests/Webhooks/WebhookSignerTests.cs`
8. `tests/Encina.PropertyTests/Webhooks/WebhookOutboundPropertyTests.cs`
9. `tests/Encina.GuardTests/Webhooks/WebhookEgressGuardTests.cs`
10. `changelog.d/202-webhook-egress-guard.added.md`

</details>

<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: The verifier and scheme record exist. Outbound requirements are answered.
TASK: Add outbound options, the egress guard and the signer, exactly the 10 files of the phase 2 list.
KEY RULES: fail closed; classify every resolved address with EndpointValidator.ClassifyAddress and connect only to
the checked address (no second resolution); no proxy unless explicitly enabled and logged; secrets never in
messages; inject the DNS resolution so the tests are deterministic.
REFERENCE FILES: src/Encina/Validation/EndpointValidator.cs, src/Encina/Validation/EndpointPolicy.cs.
```

</details>

### Phase 3: Outbound errors, logging and metrics

<details>
<summary>Tasks</summary>

Pull request 3, 10 files:

1. `src/Encina/Diagnostics/EventIdRanges.cs`: `WebhooksOutbound = (13250, 13299)`
2. `src/Encina/PublicAPI.Unshipped.txt`
3. `docs/engineering/eventid-block-registry.md`
4. `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs` (add the range to `Encina.Webhooks`)
5. `src/Encina.Webhooks/Diagnostics/WebhookOutboundLog.cs` (13250-13256: sent, failed, destination refused, secret unavailable, insecure option used, queued, queue failed)
6. `src/Encina.Webhooks/Diagnostics/WebhookDiagnostics.cs` (counter `encina.webhooks.outbound` tagged `outcome`)
7. `src/Encina.Webhooks/Outbound/WebhookOutboundErrors.cs`: `webhooks.destination_refused`, `webhooks.payload_too_large_outbound` (`InvalidRequest`), `webhooks.delivery_failed` (`UpstreamFailure`), `webhooks.delivery_rate_limited` (`RateLimited`, with `EncinaErrorMetadataKeys.RetryAfter`), `webhooks.delivery_timeout` (`Timeout`)
8. `src/Encina.Webhooks/PublicAPI.Unshipped.txt`
9. `.github/coverage-manifest/Encina.Webhooks.json`
10. `tests/Encina.UnitTests/Webhooks/WebhookOutboundErrorsTests.cs`

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: EventIds 13200-13249 belong to #731. This phase reserves 13250-13299.
TASK: Register the range and add outbound logs, metrics and errors, exactly the 10 files of the phase 3 list.
KEY RULES: re-check the range against the registry, src, docs/plans and open pull request diffs; pack ids; log host
name and error code only, never the full URL (it can carry tokens), payload, secret or EncinaError.Message.
REFERENCE FILES: docs/engineering/eventid-block-registry.md, src/Encina/Errors/ErrorCategory.cs,
src/Encina/Errors/EncinaErrorMetadataKeys.cs.
```

</details>

### Phase 4: Sender

<details>
<summary>Tasks</summary>

Pull request 4, 13 files:

1. `Outbound/IWebhookSender.cs`: `Task<Either<EncinaError, WebhookDeliveryResult>> SendAsync(Uri destination, ReadOnlyMemory<byte> body, WebhookSendOptions options, CancellationToken cancellationToken = default)`
2. `Outbound/WebhookSendOptions.cs` (secret name, tenant, delivery id)
3. `Outbound/WebhookDeliveryResult.cs` (status code and duration; never the response body)
4. `Outbound/HttpWebhookSender.cs`
5. `ServiceCollectionExtensions.cs`: `AddEncinaWebhookSender()` registering options, guard, signer, resolver, named `HttpClient` with timeout and circuit breaker per host
6. `Encina.Webhooks.csproj` (reference `Microsoft.Extensions.Http.Resilience`)
7. `PublicAPI.Unshipped.txt`
8. `.github/coverage-manifest/Encina.Webhooks.json`
9. `tests/Encina.UnitTests/Webhooks/HttpWebhookSenderTests.cs` (2xx, 3xx, 4xx, 429, 5xx, timeout, refused destination, missing secret)
10. `tests/Encina.UnitTests/Webhooks/WebhookSenderRegistrationTests.cs` (`ValidateOnBuild`, `ValidateScopes`)
11. `tests/Encina.GuardTests/Webhooks/WebhookSenderGuardTests.cs`
12. `tests/Encina.ContractTests/Webhooks/WebhookSenderContractTests.cs`
13. `changelog.d/202-webhook-sender.added.md`

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Guard, signer, errors and logs exist.
TASK: Add IWebhookSender and HttpWebhookSender with registration, exactly the 13 files of the phase 4 list.
KEY RULES: AllowAutoRedirect per choice 5; no retry inside the sender (choice 3); non-2xx is a Left; response read
is capped and discarded; CancellationToken everywhere; sign after size check; TimeProvider.
REFERENCE FILES: Directory.Packages.props, src/Encina.Webhooks/Outbound/, AGENTS.md section 3.
```

</details>

### Phase 5: Durable delivery through the Outbox

<details>
<summary>Tasks</summary>

Pull request 5, 14 files:

1. `Outbound/OutboundWebhookNotification.cs` (destination, body, secret name, tenant, delivery id)
2. `Outbound/OutboundWebhookNotificationHandler.cs` (calls the sender; returns its `Left`)
3. `Outbound/IWebhookPublisher.cs`: `Task<Either<EncinaError, Unit>> EnqueueAsync(Uri destination, object payload, WebhookSendOptions options, CancellationToken cancellationToken = default)`
4. `Outbound/OutboxWebhookPublisher.cs` (uses `OutboxOrchestrator.AddAsync`; checks the destination before enqueueing; the sender checks again at send time)
5. `ServiceCollectionExtensions.cs`
6. `Hosting/WebhookStartupValidator.cs` (the publisher requires the Outbox)
7. `PublicAPI.Unshipped.txt`
8. `.github/coverage-manifest/Encina.Webhooks.json`
9. `tests/Encina.UnitTests/Webhooks/OutboxWebhookPublisherTests.cs`
10. `tests/Encina.UnitTests/Webhooks/OutboundWebhookNotificationHandlerTests.cs`
11. `tests/Encina.GuardTests/Webhooks/WebhookPublisherGuardTests.cs`
12. `tests/Encina.ContractTests/Webhooks/WebhookPublisherContractTests.cs`
13. `docs/architecture/adr/050-modules-may-require-modules.md` (publisher requires the Outbox; `docs-writer`)
14. `changelog.d/202-webhook-durable-delivery.added.md`

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: IWebhookSender makes one attempt. The Outbox processor retries a handler Left and captures exhausted
messages in the dead letter queue.
TASK: Add the notification, its handler, IWebhookPublisher and its Outbox implementation, exactly the 14 files of
the phase 5 list.
KEY RULES: no secret in the notification; a Left fails the message; check how the retry classifier treats a refused
destination (InvalidRequest) and never report it as sent; the tenant comes from the persisted context (#1164).
REFERENCE FILES: src/Encina.Messaging/Outbox/OutboxOrchestrator.cs,
src/Encina.Messaging/Outbox/OutboxBatchProcessor.cs, src/Encina.Messaging/DeadLetter/DeadLetterOptions.cs.
```

</details>

### Phase 6: Integration tests on the 10 database providers

<details>
<summary>Tasks</summary>

Pull request 6, 14 files (tests and manifest only):

1. `tests/Encina.IntegrationTests/Webhooks/WebhookDeliveryScenarioBase.cs` (enqueue, processed once against a fake HTTP handler, failure retried, exhaustion reaches the dead letter queue with source `Outbox`, secret absent from the stored row)
2. to 11. `tests/Encina.IntegrationTests/Webhooks/WebhookDelivery{AdoSqlServer,AdoPostgreSql,AdoMySql,DapperSqlServer,DapperPostgreSql,DapperMySql,EfSqlServer,EfPostgreSql,EfMySql,MongoDb}Tests.cs`
12. `.github/coverage-manifest/Encina.Webhooks.json`
13. `tests/Encina.LoadTests/Webhooks/WebhookDelivery.md` (justification: throughput is the Outbox processor's, already load tested or justified there)
14. `tests/Encina.BenchmarkTests/Webhooks/WebhookDelivery.md` (justification: network-bound)

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: Phases 1 to 5 are merged.
TASK: Add the Outbox and dead letter round-trip tests for the 10 database providers and the justification files,
exactly the 14 files of the phase 6 list.
KEY RULES: shared [Collection] fixtures, ClearAllDataAsync, FakeTimeProvider for backoff, no justification instead
of a database integration test.
REFERENCE FILES: docs/testing/integration-tests.md.
```

</details>

### Phase 7: Documentation

<details>
<summary>Tasks</summary>

Pull request 7, 5 files, written by `docs-writer`: `docs/features/webhooks-outbound-and-handlers.md` (handlers, sender, egress policy, signing, retry and dead letter, no ordering guarantee), `docs/architecture/adr/` new ADR for the egress policy (number assigned when the ADR pull request opens), `docs/INVENTORY.md`, `ROADMAP.md` (correct the #202 description), `src/Encina.Webhooks/README.md`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT: Handlers and sender are merged.
TASK: Write the guide and the ADR, update inventory, roadmap and README.
KEY RULES: encina-docs skill, identifiers verified in src, DNS and proxy limits stated honestly.
REFERENCE FILES: .claude/skills/encina-docs/SKILL.md, this plan.
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | What it requires |
|--------|------------------|
| SPEC-000 DEC-009 | #202 is in 1.0 (v0.18.0) |
| SPEC-002 REQ-036 | Inbound core (delivered by the #731 plan) |
| SPEC-002 REQ-061 | Secrets per tenant, fail closed |
| ADR-046 | Dead letter queue on the 10 providers |
| ADR-062 | Error categories |
| #3389 | SSRF, redirects, signing, size, timing, secrets questions |
| Stripe and GitHub webhook guides (cited in #202) | Timestamped HMAC, constant-time comparison |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `Encina.Webhooks` core | created by the #731 plan | Verifier, schemes, secrets, endpoint |
| `EndpointValidator`, `EndpointPolicy` | `src/Encina/Validation/` | URI and address classification |
| `OutboxOrchestrator.AddAsync`, `OutboxBatchProcessor` | `src/Encina.Messaging/Outbox/` | Durable retry, `Retry-After` |
| `DeadLetterOptions.IntegrateWithOutbox` | `src/Encina.Messaging/DeadLetter/` | Exhausted deliveries |
| `Microsoft.Extensions.Http.Resilience` | `Directory.Packages.props` | Timeout, circuit breaker |
| `MultiTenancyMarker` | `src/Encina/Abstractions/MultiTenancyMarker.cs` | Fail closed without tenant |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Webhooks` | 13250-13299 `WebhooksOutbound` | 13200-13249 is `Webhooks` in the #731 plan; 13000-13099 are claimed by #4786 and #4787. No use found on 2026-12-03 in the registry, `src/`, `docs/plans` or the open pull request diffs checked; re-check before registering |

### Estimated File Count

| Category | Files | Notes |
|----------|:-----:|-------|
| Production code | ~17 | Handlers, outbound, diagnostics |
| Core, registry, manifest, PublicAPI, ADR-050 | ~7 | |
| Tests and justifications | ~30 | 10 per-provider classes |
| Documentation and changelog | ~10 | |

---

## Combined AI Agent Prompts

<details>
<summary>Combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina, .NET 10, ROP, pre-1.0. Rules in AGENTS.md. Encina.Webhooks and its inbound core come from
the #731 plan.
IMPLEMENTATION OVERVIEW: typed handlers; egress guard and signer; outbound diagnostics; sender; Outbox delivery;
integration tests on 10 database providers; documentation. 7 pull requests.
KEY PATTERNS: handlers run through the pipeline with the Inbox; SSRF check at connect time; signed by default;
secrets resolved per tenant by name; no retry in the sender; Left fails the message; EventIds 13250-13299; no URL,
payload, secret or EncinaError.Message in logs; numeric per-file targets.
REFERENCE FILES: docs/plans/webhook-payload-validation-implementation-plan-731.md, src/Encina/Validation/,
src/Encina.Messaging/Outbox/, src/Encina.Messaging/DeadLetter/.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Nothing to cache; secrets caching is the secret provider's concern |
| 2 | OpenTelemetry | ✅ | Outbound counter and activity, phases 3 and 4 |
| 3 | Structured Logging | ✅ | 13250-13256, phase 3 |
| 4 | Health Checks | ⏭️ | The backlog is visible through the existing `OutboxHealthCheck`; a sender or secret check is a follow-up issue to be created |
| 5 | Validation | ✅ | Inbound handlers use the #731 orchestrator step; outbound validates destination and size |
| 6 | Resilience | ✅ | Timeout and circuit breaker in the sender, retries in the Outbox |
| 7 | Distributed Locks | ❌ | No new background loop; multi-instance Outbox claiming is existing Outbox behaviour |
| 8 | Transactions | ✅ | Enqueue participates in the caller's Outbox transaction |
| 9 | Idempotency | ✅ | Inbox for handlers (#731); stable delivery id outbound |
| 10 | Multi-Tenancy | ✅ | Tenant in notification and secret lookup, fail closed |
| 11 | Module Isolation | ❌ | A handler belongs to its module through the dispatched command; the sender holds no module data |
| 12 | Audit Trail | ✅ | Handler commands are audited by the pipeline; outbound attempts are recorded by Outbox and dead letter records, not by a new audit store |

---

## Prerequisites & Dependencies

| Issue | State | Effect |
|-------|-------|--------|
| #731 plan (`webhook-payload-validation-implementation-plan-731.md`) | planned | Owns every shared inbound piece; implement first |
| [#3389](https://github.com/dlrivada/Encina/issues/3389) | open | Gates phases 2 to 6 |
| [#3388](https://github.com/dlrivada/Encina/issues/3388) | open | Package home and caller identity |
| [#2401](https://github.com/dlrivada/Encina/issues/2401), [#3437](https://github.com/dlrivada/Encina/issues/3437), [#3440](https://github.com/dlrivada/Encina/issues/3440) | open | Inbound idempotency guarantees (via #731 phase 5) |
| #1164 | open | Tenant restored for background delivery |
| [#1257](https://github.com/dlrivada/Encina/issues/1257) | open | Reference-based per-tenant secrets, later adapter |
| [#160](https://github.com/dlrivada/Encina/issues/160) | open | Scheduled-message webhooks should use this sender; not part of this plan |

---

## Next Steps

1. Close #3389 (or answer choices 4 to 7) and #3388.
2. Implement the #731 plan, then phase 1 here; phases 2 to 6 after the outbound answers.
3. Propose to #160 that its delivery uses `IWebhookPublisher`.
4. Open the health check follow-up issue named in the matrix.
