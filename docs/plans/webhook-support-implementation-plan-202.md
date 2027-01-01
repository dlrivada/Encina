# Implementation Plan: webhook support, typed handlers and a secured outbound sender

> **Issue**: [#202](https://github.com/dlrivada/Encina/issues/202) | **Type**: Feature | **Complexity**: High (24 pull requests in 7 phases, counting 7b and 11b; phases 5 and 6 are alternatives selected by D5; the recommended set D5 (b) plus D2 (b) adds an endpoint-store phase E of about 8 pull requests sized like phase 6, so about 30 in total)
> **Family**: aspnet-api-3 webhooks. Inbound pieces are **owned by the #731 plan** (`docs/plans/webhook-payload-validation-implementation-plan-731.md`; #734 residue in `webhook-idempotency-implementation-plan-734.md`). Resumes the first draft of pull request #4800 (closed): its typed-handler, egress and signing parts are kept, its choices 3 to 7 are now the Dilemmas D1 to D18 of ADR-065, and its stale EventId range 13250-13299 (claimed by other plans) is replaced.

---

## Summary

Adds what #202 needs on top of the ingestion core: a typed `IWebhookHandler<TPayload>` run through the Encina pipeline (Inbox, validation, authorization), and an outbound sender that satisfies every requirement OWH-R01 to OWH-R34 and test T01 to T37 of SPIKE [#3389](https://github.com/dlrivada/Encina/issues/3389) ([outbound webhook requirements](../architecture/outbound-webhook-requirements.md) and [ADR-065](../architecture/adr/065-outbound-webhook-security.md), on `main` since #5151).

- **Affected packages**: `Encina.Webhooks` (created by #731; its home is a Dilemma of [#3388](https://github.com/dlrivada/Encina/issues/3388)); `Encina.Messaging` under D5 (a) (store filter) and D5 (b) (the dead letter source of PR 11b); the 10 database provider packages only under D5 (b); `src/Encina/Diagnostics/EventIdRanges.cs`.
- **No Dilemma is decided here.** D1 to D18 of ADR-065 stay open; Design Choices 4 to 6 and 8 say what each option leads to, and choice 7 (Settled) holds under every option. Phases 5 and 6 are never both built.
- **Gate**: phases 2 to 7 are not briefed until ADR-065 is Accepted with D1 to D18 recorded ("Accepting this ADR requires D1 to D18 to be decided"; #3389 itself is closed); phase 1 needs #731 phases 1 to 4 and the answers to choices 2 and 3 (it builds the registration style and the package home).
- **Provider category**: Database (10) applies only if D5 (b) adds a delivery store (phase 6, every provider); under D5 (a) the Outbox and dead letter stores are reused and proven on all 10 (phase 5).

---

## Design Choices

<details>
<summary><strong>1. How a typed handler is executed</strong></summary>

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (operations return `Either<EncinaError, T>`; a `Left` from `IEncina.Send` in background infrastructure fails the operation, never reports success) and the #202 acceptance item "Inbox pattern integration".
### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) The handler runs inside an internal `WebhookDeliveryCommand<TPayload>` (`ICommand<Unit>`, `IIdempotentRequest`) sent with `IEncina.Send`** | Inbox, authorization, validation, transaction and audit behaviors apply with no new code | One generic command type per payload |
| **B) The endpoint calls the handler directly** | Fewer types | Skips the pipeline, so no Inbox idempotency |

### Chosen Option: **A**
### Rationale
- Signature `Task<Either<EncinaError, Unit>> HandleAsync(TPayload payload, WebhookContext context, CancellationToken cancellationToken)`; `WebhookContext` holds source, tenant and event id, never headers.
</details>
<details>
<summary><strong>2. How handlers are registered</strong></summary>

**Class:** Dilemma (recommended, pending the maintainer)
### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) `AddEncinaWebhookHandler<TPayload, THandler>()` plus `MapEncinaWebhookHandler<TPayload>(source, pattern)`** | Routes visible in the host; no scanning | Two lines per webhook |
| **B) A `[Webhook("stripe", Path = ...)]` attribute discovered by scanning, as in the issue sample** | One declaration beside the handler | Routes hidden; a duplicate path found only at run time |

### Chosen Option: **A** (recommended, pending the maintainer)
### Rationale
- B wins with many webhooks and module-style discovery and can be added over A later. `[IdempotentWebhook]` is not needed: idempotency is always on (#731 plan).
</details>
<details>
<summary><strong>3. Package home, ownership split and presets (#3388, #3405)</strong></summary>

**Class:** Dilemma (recommended, pending the maintainer; the split with #731 and #734 is a Dilemma of [#3388](https://github.com/dlrivada/Encina/issues/3388), not decided here)
### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) New `Encina.Webhooks` (#731 plan option A): handlers and sender in `Handlers/` and `Outbound/`** | One webhook package; apps without webhooks pay nothing | The package needs the HTTP resilience reference |
| **B) Inbound in `Encina.AspNetCore`; handlers and sender in `Encina.Webhooks`** | Matches the #731 body | Two packages; `Handlers/` reaches the inbound core across packages |
| **C) Sender in its own package (`Encina.Webhooks.Outbound`)** | Receive-only apps get no sender code | A third package; its home is still [#3405](https://github.com/dlrivada/Encina/issues/3405)'s |

### Chosen Option: **A** (recommended, pending the maintainer, following the #731 plan)
### Rationale
- Every path below is written for A; under B or C paths move and phase content stays. The GitHub preset of the first draft is dropped: presets are the #731 plan's, and whether #202 adds any is the same #3388 Dilemma. #160 will use this sender wherever #3405 places it; no phase here depends on #160.
</details>
<details>
<summary><strong>4. Destination, egress and network rules (D1, D2, D6, D10, D11, D12, D14, D15, D16)</strong></summary>

**Class:** Dilemma (every row open; recommendations are ADR-065's, pending the maintainer)
### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **D1 egress policy: (a) allow-list mandatory; (b) allow-list default plus logged "any public" mode; (c) any public by default** | (a) smallest surface; (b) safe default that still serves open registration; (c) no setup. Leads to: (a) phase 2 ships only the list matcher; (b) both modes, T14 under each; (c) list optional, same matcher | (a) unusable with open tenant URLs; (b) two modes to test; (c) a forgotten setting leaves egress open |
| **D2 destination: (a) raw URL and headers per message; (b) registered endpoint per tenant, messages store its id** | (a) no registry; (b) one place to validate, rotate, disable. Leads to: (a) every outbox, delivery, scheduled and dead letter row needs encryption at rest (R27, T26) and D13 needs a key per URL; (b) a new `IWebhookEndpointStore` on the 10 providers, an added phase E sized like phase 6, opened as a sub-issue of #202 if D2 = (b) | (a) no endpoint identity; (b) a new store |
| **D6 proxy: (a) none; (b) explicit, logged proxy enforcing R02 to R05** | (a) the sender checks the address itself; (b) restricted networks. Leads to: (b) a `Proxy` option, a startup log, T12 plus a proxy-enforcement test | (a) unusable behind a mandatory proxy; (b) the proxy cannot be verified |
| **D10 redirects: (a) never follow, 3xx fails; (b) follow, re-applying policy, address check and signature on every hop** | (a) OWASP and Standard Webhooks advice; (b) tolerates moved receivers. Leads to: (a) `AllowAutoRedirect=false` only; (b) an own hop loop, T11 per hop, header stripping | (a) receivers update URLs; (b) code to write; payload reaches an unregistered host |
| **D11 validate also at acceptance: (a) send time only; (b) acceptance and send** | (a) one gate; (b) the caller gets a `Left` at once. Leads to: (b) the validator is also called by the registration or scheduling path (R11) | (a) forbidden values stored; (b) two places in step |
| **D12 exceptions: (a) none; (b) per host and address range, logged; (c) whole-application switch, logged** | (a) nothing to misconfigure; (b) reaches only named hosts; (c) one switch. Leads to: (a) no option; (b) an exceptions list; (c) one flag; T04 and T21 hold under all | (a) no internal receivers; (b) configuration; (c) opens every destination |
| **D14 NAT64 prefixes: (a) operator configures, unset logged at start; (b) RFC 7050 discovery** | (a) explicit, testable; (b) no setting. Leads to: (a) a `Nat64Prefix` option; (b) a resolver-trusting discovery component | (a) a forgotten prefix leaves addresses unchecked; (b) trusts the resolver |
| **D15 6to4 and Teredo: (a) deny; (b) judge by the embedded IPv4** | (a) no decoding; (b) accepts public embedded addresses. Leads to: (a) two prefix rows; (b) a decoder and more T06 cases | (a) rejects rare receivers; (b) more paths |
| **D16 ports and own addresses: (a) 443 plus listed ports, own addresses denied; (b) any port, own denied; (c) none** | (a) no port scan; (b) no port setup; (c) nothing to build. Leads to: (a) `AllowedPorts` and an interface-address check; (b) the interface check only; (c) none; T33 per option | (a) other ports need configuration; (b) reveals open ports; (c) host services reachable |

### Chosen Option: **D1 (b), D2 (b), D6 (b), D10 (a), D11 (b), D12 (b), D14 (a), D15 (a), D16 (a)** (all recommended, pending the maintainer)
### Rationale
- Each winning condition is in ADR-065. Phase 2 ships only the branches the maintainer chooses; choice 7 holds under every row.
</details>
<details>
<summary><strong>5. Signing, secrets, failure detail and limits (D3, D4, D7, D8, D9, D13)</strong></summary>

**Class:** Dilemma (every row open; recommendations are ADR-065's, pending the maintainer)
### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **D3 scheme: (a) Standard Webhooks; (b) AntiTampering canonical form; (c) RFC 9421; (d) Stripe-style `timestamp.body`** | (a) published format; (b) reuses `IRequestSigner`; (c) IETF, signs authority; (d) simple. Leads to: one `WebhookSigner` branch per option; (d) fails R12 unless the payload always carries the delivery id (T23, T32) | (a) a second canonical form; (b) host not signed, a stable nonce makes receivers refuse a retry; (c) new code; (d) id inside the body |
| **D13 key separation: (a) one symmetric key per tenant and destination; (b) asymmetric key, destination id signed** | (a) works with every D3; (b) one key pair, receivers cannot forge. Leads to: (b) needs D3 (a) asymmetric or (c); the T22 expectation differs | (a) many keys; (b) limits D3 |
| **D7 secret resolution: (a) `ISecretReader` with built names; (b) a `IWebhookSigningKeyProvider(tenant, endpoint)` returning all active secrets; (c) encrypted field in the endpoint store** | (a) reuses providers; (b) isolation and rotation in the contract; (c) runtime registration. Leads to: (a) a naming convention carries isolation, rotation needs a second name; (c) needs D2 (b) and key management | (a) one value per name; (b) one abstraction; (c) key management |
| **D8 failure detail: (a) code only; (b) code and exception type; (c) code and application text** | (a) leaks nothing; (b) diagnosis; (c) readable alerts. Leads to: the payload record shape and T27 | (b) internal type names; (c) the application can add personal data |
| **D9 signing: (a) always; (b) default with a logged per-destination opt-out; (c) opt-in** | (a) no unsigned traffic; (b) serves token-in-URL receivers; (c) least setup. Leads to: (b) an audited opt-out (R33, T36) | (b) the opt-out can spread; (c) spoofable |
| **D4 limits: (a) 20 KiB and 15 s; (b) 256 KiB and 30 s; (c) per-tenant override under an application maximum** | (a) tight; (b) fewer surprises; (c) unequal tenants. Leads to: (c) per-tenant settings stored and tested | (b) a slow receiver holds a worker; (c) configuration |

### Chosen Option: **D3 (a), D13 (a), D7 (b), D8 (a), D9 (b), D4 (a)** (all recommended, pending the maintainer)
### Rationale
- D13 (a) works with D3 (a) in its symmetric form; a D13 (b) answer forces D3 (a) asymmetric or (c). Both pairings are tested under their option.
</details>
<details>
<summary><strong>6. Delivery mechanism and tenancy (D5, D17, D18)</strong></summary>

**Class:** Dilemma (recommended, pending the maintainer)
### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **D5 (a) delivery notification through the existing Outbox (phase 5, no new store)** | Retry, backoff and dead letter on the 10 providers exist; enqueue atomic with state. Leads to: the sequential batch cannot meet R29, so choice 8 applies; dead letters carry source `Outbox`; no attempt history | One handler per delivery; shared retry budget; R32 built for outbox and dead letter payload copies |
| **D5 (b) dedicated delivery store and processor (phase 6, all 10 providers)** | Isolation, per-endpoint pacing, history, disable on 410. Leads to: schema in every `000_CreateAllTables.sql`, every real SELECT list, factories, fakes | Schema, processor and tests on 10 providers; R32 built for the new store |
| **D17 `SendAsync`: (a) enqueues and returns a delivery id; (b) one attempt; (c) both members** | (a) retry and isolation always; (b) matches #202; (c) both uses. Leads to: the public `IWebhookSender` facade in pull request 8 or 11 is (a) the enqueue, (b) the attempt sender, (c) both | (a) outcome not in the call; (b) no retry; (c) two paths |
| **D18 single-tenant mode: (a) explicit setting; (b) inferred from the absence of `AddEncinaTenancy`** | (a) no gate relaxed by omission; (b) matches SPEC-002 and ADR-046 Decision 5. Leads to: T34 per option; the `WebhookTenantResolver` branch | (a) a switch SPEC-002 does not ask for; (b) a forgotten registration runs ungated |

### Chosen Option: **D5 (b), D17 (a), D18 (a)** (recommended, pending the maintainer)
### Rationale
- D5 (a) wins when receivers are few and trusted; (b) when tenants register receivers and operators need logs. Pull request 6 builds the single-attempt engine both need.
</details>
<details>
<summary><strong>7. Fixed rules that hold under every option</strong></summary>

**Class:** Settled
**Settled by:** the Fixed table of [ADR-065](../architecture/adr/065-outbound-webhook-security.md) rows "Never unlocked", "Failures", "Secret-bearing types", "Error message" and "Time", which cite `AGENTS.md` section 3 (background errors never swallowed; `EncinaError.Message` never reaches logs; secret-bearing types `[JsonIgnore]` plus `ToString()`; time from `TimeProvider`) and [#852](https://github.com/dlrivada/Encina/issues/852) (`EndpointPolicy` remarks); ADR-062 (existing `ErrorCategory` values only; no `FailedPrecondition` before #3420).
### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) Unconditional rules only: link-local, metadata and unspecified addresses are never reachable (R04); a failed delivery is never success; `EncinaError.Message` is never logged or stored in plaintext; secret-bearing types are `[JsonIgnore]` with `ToString()`; time from `TimeProvider`; existing error categories only** | Holds under every Dilemma answer | Says nothing on the conditional rules |
| **B) Also fix the conditional rules: public-only addresses, connect-time check, denial on a missing tenant or secret** | One list | False under D12 (b, c), D6 (b), D16 (c), D18 (b), D9 (b, c) |

### Chosen Option: **A**
### Rationale
- The conditional rules are ADR-065 Fixed rows with their own conditions ("by default", "where tenancy applies", "a delivery that must be signed") and stay governed by choices 4 to 6; they are not Settled here. Denial maps to `Forbidden`, malformed or oversized to `InvalidRequest`, receiver failure to `UpstreamFailure`, 429 to `RateLimited` with `EncinaErrorMetadataKeys.RetryAfter`, a deadline to `Timeout`.

</details>
<details>
<summary><strong>8. Meeting R29 under D5 (a)</strong></summary>

**Class:** Dilemma (recommended, pending the maintainer; only if D5 (a))
### Options Considered
| Option | Pros | Cons |
|--------|------|------|
| **A) A webhook lane: `GetPendingMessagesAsync` gains a notification-type filter (a new `IOutboxStore` member on the 10 providers, an added phase 5b), the business batch skips webhook notifications, and a separate processor runs each webhook message in its own DI scope and store with a per-message deadline** | A tarpit receiver never delays business messages; no store shared across tasks | A store member and tests on 10 providers |
| **B) Per-message scope, deadline and bounded concurrency inside the existing batch** | One processor, no store change | The cycle still waits for the slowest receiver (`OutboxBatchProcessor.cs` lines 121-150), so R29 and T25 are not met |
| **C) Accept that D5 (a) cannot meet R29** | Nothing to build | R29 fails; this pushes the maintainer to D5 (b) |

### Chosen Option: **A** (recommended, pending the maintainer)
### Rationale
- A wins when D5 (a) is chosen for its 10-provider reuse; C is the honest answer when it is not worth the store member. Ordering, counters and the processor's own scope are tested for T25 at 10 providers.

</details>
---

## Implementation Phases

Each phase is one or more pull requests of at most 15 files and 1,500 lines; the table lists every file. Prerequisite: #731 phases 1 to 4 merged.

New types: `IWebhookHandler`, `WebhookDeliveryCommand`, `WebhookDeliveryCommandHandler`, `WebhookEgressOptions`, `WebhookAddressPolicy`, `WebhookDestinationValidator`, `WebhookConnectGuard`, `WebhookSigner`, `IWebhookSigningKeyProvider`, `SecretReaderSigningKeyProvider`, `WebhookSendOptions`, `WebhookRequestBuilder`, `IWebhookAttemptSender`, `HttpWebhookAttemptSender`, `WebhookDeliveryLimiter`, `WebhookCircuitBreaker`, `IWebhookSender`, `OutboundWebhookNotification`, `OutboundWebhookNotificationHandler`, `OutboxWebhookPublisher`, `IWebhookDeliveryStore`, `WebhookDeliveryProcessor`, `WebhookDeliveryOptions`, `InMemoryWebhookDeliveryStore`, `IWebhookEndpointStore`, `WebhookTenantResolver`, `WebhookErasureStrategy`, `WebhookDeliveryHealthCheck`, `WebhookOutboundAuditor`.

New files: `src/Encina.Webhooks/Handlers/IWebhookHandler.cs`, `src/Encina.Webhooks/Handlers/WebhookDeliveryCommand.cs`, `src/Encina.Webhooks/Handlers/WebhookDeliveryCommandHandler.cs`, `src/Encina.Webhooks/Hosting/WebhookHandlerEndpointExtensions.cs`, `src/Encina.Webhooks/ServiceCollectionExtensions.cs`, `src/Encina.Webhooks/Encina.Webhooks.csproj`, `src/Encina.Webhooks/Outbound/WebhookEgressOptions.cs`, `src/Encina.Webhooks/Outbound/WebhookAddressPolicy.cs`, `src/Encina.Webhooks/Outbound/WebhookDestinationValidator.cs`, `src/Encina.Webhooks/Outbound/WebhookOutboundErrors.cs`, `src/Encina.Webhooks/Outbound/WebhookConnectGuard.cs`, `src/Encina.Webhooks/Outbound/WebhookNameResolver.cs`, `src/Encina.Webhooks/Outbound/WebhookHttpClientConfigurator.cs`, `src/Encina.Webhooks/Outbound/WebhookSigner.cs`, `src/Encina.Webhooks/Outbound/WebhookRequestBuilder.cs`, `src/Encina.Webhooks/Outbound/IWebhookSigningKeyProvider.cs`, `src/Encina.Webhooks/Outbound/SecretReaderSigningKeyProvider.cs`, `src/Encina.Webhooks/Outbound/WebhookSendOptions.cs`, `src/Encina.Webhooks/Diagnostics/WebhookOutboundLog.cs`, `src/Encina.Webhooks/Diagnostics/WebhookDiagnostics.cs`, `src/Encina.Webhooks/Outbound/IWebhookAttemptSender.cs`, `src/Encina.Webhooks/Outbound/HttpWebhookAttemptSender.cs`, `src/Encina.Webhooks/Outbound/WebhookDeliveryResult.cs`, `src/Encina.Webhooks/Outbound/WebhookDeliveryLimiter.cs`, `src/Encina.Webhooks/Outbound/WebhookCircuitBreaker.cs`, `src/Encina.Webhooks/Outbound/OutboundWebhookNotification.cs`, `src/Encina.Webhooks/Outbound/OutboundWebhookNotificationHandler.cs`, `src/Encina.Webhooks/Outbound/IWebhookSender.cs`, `src/Encina.Webhooks/Outbound/OutboxWebhookPublisher.cs`, `src/Encina.Webhooks/Delivery/IWebhookDeliveryStore.cs`, `src/Encina.Webhooks/Delivery/WebhookDeliveryRecord.cs`, `src/Encina.Webhooks/Delivery/WebhookDeliveryProcessor.cs`, `src/Encina.Webhooks/Delivery/WebhookDeliveryOptions.cs`, `src/Encina.ADO.SqlServer/Webhooks/WebhookDeliveryStoreADO.cs`, `src/Encina.ADO.PostgreSQL/Webhooks/WebhookDeliveryStoreADO.cs`, `src/Encina.ADO.MySQL/Webhooks/WebhookDeliveryStoreADO.cs`, `src/Encina.Dapper.SqlServer/Webhooks/WebhookDeliveryStoreDapper.cs`, `src/Encina.Dapper.PostgreSQL/Webhooks/WebhookDeliveryStoreDapper.cs`, `src/Encina.Dapper.MySQL/Webhooks/WebhookDeliveryStoreDapper.cs`, `src/Encina.EntityFrameworkCore/Webhooks/WebhookDeliveryStoreEF.cs`, `src/Encina.EntityFrameworkCore/Webhooks/WebhookDeliveryConfiguration.cs`, `src/Encina.MongoDB/Webhooks/WebhookDeliveryStoreMongoDB.cs`, `src/Encina.Webhooks/Outbound/WebhookTenantResolver.cs`, `src/Encina.Webhooks/Retention/WebhookErasureStrategy.cs`, `src/Encina.Webhooks/Audit/WebhookOutboundAuditor.cs`, `src/Encina.Webhooks/Health/WebhookDeliveryHealthCheck.cs`, `src/Encina.Webhooks/Retention/WebhookPersonalDataLocator.cs`, `src/Encina.Webhooks/Delivery/InMemoryWebhookDeliveryStore.cs`, `src/Encina.Messaging/Outbox/WebhookOutboxLaneProcessor.cs`, `src/Encina.Webhooks/Delivery/WebhookRetryPolicy.cs`, `src/Encina.Webhooks/Delivery/WebhookDeadLetterRedactor.cs`, `src/Encina.ADO.SqlServer/Webhooks/WebhookDeliveryMessage.cs`, `src/Encina.ADO.SqlServer/Webhooks/WebhookDeliveryMessageFactory.cs`, `src/Encina.ADO.PostgreSQL/Webhooks/WebhookDeliveryMessage.cs`, `src/Encina.ADO.PostgreSQL/Webhooks/WebhookDeliveryMessageFactory.cs`, `src/Encina.ADO.MySQL/Webhooks/WebhookDeliveryMessage.cs`, `src/Encina.ADO.MySQL/Webhooks/WebhookDeliveryMessageFactory.cs`, `src/Encina.Dapper.SqlServer/Webhooks/WebhookDeliveryMessage.cs`, `src/Encina.Dapper.SqlServer/Webhooks/WebhookDeliveryMessageFactory.cs`, `src/Encina.Dapper.PostgreSQL/Webhooks/WebhookDeliveryMessage.cs`, `src/Encina.Dapper.PostgreSQL/Webhooks/WebhookDeliveryMessageFactory.cs`, `src/Encina.Dapper.MySQL/Webhooks/WebhookDeliveryMessage.cs`, `src/Encina.Dapper.MySQL/Webhooks/WebhookDeliveryMessageFactory.cs`, `src/Encina.EntityFrameworkCore/Webhooks/WebhookDeliveryMessage.cs`, `src/Encina.EntityFrameworkCore/Webhooks/WebhookDeliveryMessageConfiguration.cs`, `src/Encina.EntityFrameworkCore/Webhooks/WebhookDeliveryMessageFactory.cs`, `src/Encina.MongoDB/Webhooks/WebhookDeliveryMessage.cs`, `src/Encina.MongoDB/Webhooks/WebhookDeliveryMessageFactory.cs`.

### Pull request split
| PR | Files | Lines |
|----|-------|-------|
| 1 handlers | `src/Encina.Webhooks/Handlers/IWebhookHandler.cs`, `src/Encina.Webhooks/Handlers/WebhookDeliveryCommand.cs`, `src/Encina.Webhooks/Handlers/WebhookDeliveryCommandHandler.cs`, `src/Encina.Webhooks/Hosting/WebhookHandlerEndpointExtensions.cs`, `src/Encina.Webhooks/ServiceCollectionExtensions.cs`, `src/Encina.Webhooks/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Webhooks.json`, `tests/Encina.UnitTests/Webhooks/WebhookHandlerTests.cs`, `tests/Encina.UnitTests/Webhooks/WebhookHandlerRegistrationTests.cs`, `tests/Encina.GuardTests/Webhooks/WebhookHandlerGuardTests.cs`, `tests/Encina.ContractTests/Webhooks/WebhookHandlerContractTests.cs`, `changelog.d/202-webhook-handlers.added.md` | 700 |
| 2 address policy | `src/Encina.Webhooks/Outbound/WebhookEgressOptions.cs`, `src/Encina.Webhooks/Outbound/WebhookAddressPolicy.cs`, `src/Encina.Webhooks/Outbound/WebhookDestinationValidator.cs`, `src/Encina.Webhooks/Outbound/WebhookOutboundErrors.cs`, `src/Encina.Webhooks/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Webhooks.json`, `tests/Encina.UnitTests/Webhooks/WebhookAddressPolicyTests.cs`, `tests/Encina.UnitTests/Webhooks/WebhookDestinationValidatorTests.cs`, `tests/Encina.UnitTests/Webhooks/WebhookOutboundErrorsTests.cs`, `tests/Encina.PropertyTests/Webhooks/WebhookAddressPolicyPropertyTests.cs`, `tests/Encina.GuardTests/Webhooks/WebhookEgressGuardTests.cs`, `changelog.d/202-webhook-address-policy.added.md` | 1200 |
| 3 connect guard | `src/Encina.Webhooks/Outbound/WebhookConnectGuard.cs`, `src/Encina.Webhooks/Outbound/WebhookNameResolver.cs`, `src/Encina.Webhooks/Outbound/WebhookHttpClientConfigurator.cs`, `src/Encina.Webhooks/ServiceCollectionExtensions.cs`, `src/Encina.Webhooks/Encina.Webhooks.csproj`, `src/Encina.Webhooks/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Webhooks.json`, `tests/Encina.UnitTests/Webhooks/WebhookConnectGuardTests.cs`, `tests/Encina.UnitTests/Webhooks/WebhookHttpClientConfiguratorTests.cs`, `tests/Encina.UnitTests/Webhooks/WebhookEgressRegistrationTests.cs`, `tests/Encina.GuardTests/Webhooks/WebhookConnectGuardGuardTests.cs`, `changelog.d/202-webhook-connect-guard.added.md` | 1000 |
| 4 signing | `src/Encina.Webhooks/Encina.Webhooks.csproj`, `src/Encina.Webhooks/Outbound/WebhookSigner.cs`, `src/Encina.Webhooks/Outbound/WebhookRequestBuilder.cs`, `src/Encina.Webhooks/Outbound/IWebhookSigningKeyProvider.cs`, `src/Encina.Webhooks/Outbound/SecretReaderSigningKeyProvider.cs`, `src/Encina.Webhooks/Outbound/WebhookSendOptions.cs`, `src/Encina.Webhooks/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Webhooks.json`, `tests/Encina.UnitTests/Webhooks/WebhookSignerTests.cs`, `tests/Encina.UnitTests/Webhooks/WebhookRequestBuilderTests.cs`, `tests/Encina.UnitTests/Webhooks/SigningKeyProviderTests.cs`, `tests/Encina.PropertyTests/Webhooks/WebhookSignerPropertyTests.cs`, `tests/Encina.UnitTests/Webhooks/WebhookReceiverContractTests.cs`, `tests/Encina.GuardTests/Webhooks/WebhookSigningGuardTests.cs`, `changelog.d/202-webhook-signing.added.md` | 1200 |
| 5 diagnostics | `src/Encina/Diagnostics/EventIdRanges.cs`, `src/Encina/PublicAPI.Unshipped.txt`, `docs/engineering/eventid-block-registry.md`, `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs`, `src/Encina.Webhooks/Diagnostics/WebhookOutboundLog.cs`, `src/Encina.Webhooks/Diagnostics/WebhookDiagnostics.cs`, `src/Encina.Webhooks/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Webhooks.json`, `tests/Encina.UnitTests/Webhooks/WebhookOutboundDiagnosticsTests.cs`, `tests/Encina.UnitTests/Webhooks/WebhookOutboundLeakTests.cs`, `changelog.d/202-webhook-outbound-diagnostics.added.md` | 600 |
| 6 attempt sender | `src/Encina.Webhooks/Outbound/IWebhookAttemptSender.cs`, `src/Encina.Webhooks/Outbound/HttpWebhookAttemptSender.cs`, `src/Encina.Webhooks/Outbound/WebhookDeliveryResult.cs`, `src/Encina.Webhooks/ServiceCollectionExtensions.cs`, `src/Encina.Webhooks/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Webhooks.json`, `tests/Encina.UnitTests/Webhooks/HttpWebhookAttemptSenderTests.cs`, `tests/Encina.UnitTests/Webhooks/WebhookSenderRegistrationTests.cs`, `tests/Encina.GuardTests/Webhooks/WebhookSenderGuardTests.cs`, `tests/Encina.ContractTests/Webhooks/WebhookSenderContractTests.cs`, `changelog.d/202-webhook-attempt-sender.added.md` | 900 |
| 7 limits | `src/Encina.Webhooks/Outbound/WebhookDeliveryLimiter.cs`, `src/Encina.Webhooks/Outbound/WebhookCircuitBreaker.cs`, `src/Encina.Webhooks/Outbound/WebhookEgressOptions.cs`, `src/Encina.Webhooks/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Webhooks.json`, `tests/Encina.UnitTests/Webhooks/WebhookDeliveryLimiterTests.cs`, `tests/Encina.UnitTests/Webhooks/WebhookCircuitBreakerTests.cs`, `tests/Encina.GuardTests/Webhooks/WebhookLimitsGuardTests.cs`, `changelog.d/202-webhook-limits.added.md` | 800 |
| 7b tenant, audit | `src/Encina.Webhooks/Encina.Webhooks.csproj`, `src/Encina.Webhooks/Outbound/HttpWebhookAttemptSender.cs`, `src/Encina.Webhooks/Outbound/WebhookTenantResolver.cs`, `src/Encina.Webhooks/Audit/WebhookOutboundAuditor.cs`, `src/Encina.Webhooks/ServiceCollectionExtensions.cs`, `src/Encina.Webhooks/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Webhooks.json`, `tests/Encina.UnitTests/Webhooks/WebhookTenantResolverTests.cs`, `tests/Encina.UnitTests/Webhooks/WebhookOutboundAuditorTests.cs`, `tests/Encina.UnitTests/Webhooks/WebhookTenantAuditRegistrationTests.cs`, `tests/Encina.GuardTests/Webhooks/WebhookTenantAuditGuardTests.cs`, `changelog.d/202-webhook-tenant-audit.added.md` | 800 |
| 8 outbox delivery (D5 a) | `src/Encina.Webhooks/Outbound/OutboundWebhookNotification.cs`, `src/Encina.Webhooks/Outbound/OutboundWebhookNotificationHandler.cs`, `src/Encina.Webhooks/Outbound/IWebhookSender.cs`, `src/Encina.Webhooks/Outbound/OutboxWebhookPublisher.cs`, `src/Encina.Webhooks/ServiceCollectionExtensions.cs`, `src/Encina.Webhooks/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Webhooks.json`, `tests/Encina.UnitTests/Webhooks/OutboxWebhookPublisherTests.cs`, `tests/Encina.UnitTests/Webhooks/OutboundWebhookNotificationHandlerTests.cs`, `tests/Encina.GuardTests/Webhooks/WebhookPublisherGuardTests.cs`, `tests/Encina.ContractTests/Webhooks/WebhookPublisherContractTests.cs`, `changelog.d/202-webhook-outbox-delivery.added.md` | 900 |
| 9 webhook outbox lane (D5 a, choice 8 A) | `src/Encina.Messaging/Outbox/IOutboxStore.cs`, `src/Encina.Messaging/Outbox/OutboxBatchProcessor.cs`, `src/Encina.Messaging/Outbox/OutboxOptions.cs`, `src/Encina.Messaging/Outbox/WebhookOutboxLaneProcessor.cs`, `src/Encina.Messaging/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Messaging.json`, `tests/Encina.UnitTests/Messaging/Outbox/OutboxBatchIsolationTests.cs`, `tests/Encina.UnitTests/Messaging/Outbox/WebhookOutboxLaneProcessorTests.cs`, `tests/Encina.GuardTests/Messaging/Outbox/OutboxIsolationGuardTests.cs`, `changelog.d/202-outbox-webhook-lane.changed.md` | 900 |
| 10 outbox integration (D5 a) | `tests/Encina.IntegrationTests/Webhooks/WebhookOutboxScenarioBase.cs`, `tests/Encina.IntegrationTests/Webhooks/WebhookOutboxAdoSqlServerTests.cs`, `tests/Encina.IntegrationTests/Webhooks/WebhookOutboxAdoPostgreSqlTests.cs`, `tests/Encina.IntegrationTests/Webhooks/WebhookOutboxAdoMySqlTests.cs`, `tests/Encina.IntegrationTests/Webhooks/WebhookOutboxDapperSqlServerTests.cs`, `tests/Encina.IntegrationTests/Webhooks/WebhookOutboxDapperPostgreSqlTests.cs`, `tests/Encina.IntegrationTests/Webhooks/WebhookOutboxDapperMySqlTests.cs`, `tests/Encina.IntegrationTests/Webhooks/WebhookOutboxEfSqlServerTests.cs`, `tests/Encina.IntegrationTests/Webhooks/WebhookOutboxEfPostgreSqlTests.cs`, `tests/Encina.IntegrationTests/Webhooks/WebhookOutboxEfMySqlTests.cs`, `tests/Encina.IntegrationTests/Webhooks/WebhookOutboxMongoDbTests.cs`, `.github/coverage-manifest/Encina.Webhooks.json`, `tests/Encina.LoadTests/Webhooks/WebhookOutbox.md`, `tests/Encina.BenchmarkTests/Webhooks/WebhookOutbox.md` | 1000 |
| 11 store core (D5 b) | `src/Encina.Webhooks/Delivery/IWebhookDeliveryStore.cs`, `src/Encina.Webhooks/Delivery/WebhookDeliveryRecord.cs`, `src/Encina.Webhooks/Delivery/WebhookDeliveryProcessor.cs`, `src/Encina.Webhooks/Encina.Webhooks.csproj`, `src/Encina.Webhooks/Delivery/WebhookDeliveryOptions.cs`, `src/Encina.Webhooks/Delivery/InMemoryWebhookDeliveryStore.cs`, `src/Encina.Webhooks/Outbound/IWebhookSender.cs`, `src/Encina.Webhooks/ServiceCollectionExtensions.cs`, `src/Encina.Webhooks/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Webhooks.json`, `tests/Encina.UnitTests/Webhooks/WebhookDeliveryProcessorTests.cs`, `tests/Encina.UnitTests/Webhooks/InMemoryWebhookDeliveryStoreTests.cs`, `tests/Encina.GuardTests/Webhooks/WebhookDeliveryGuardTests.cs`, `tests/Encina.ContractTests/Webhooks/WebhookDeliveryStoreContractTests.cs`, `changelog.d/202-webhook-delivery-store.added.md` | 1300 |
| 11b retry and dead letter (D5 b) | `src/Encina.Messaging/DeadLetter/DeadLetterSourcePatterns.cs`, `src/Encina.Messaging/DeadLetter/DeadLetterOptions.cs`, `src/Encina.Messaging/DeadLetter/DeadLetterSourceCapture.cs`, `src/Encina.Messaging/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Messaging.json`, `src/Encina.Webhooks/Delivery/WebhookRetryPolicy.cs`, `src/Encina.Webhooks/Delivery/WebhookDeadLetterRedactor.cs`, `src/Encina.Webhooks/Delivery/WebhookDeliveryProcessor.cs`, `src/Encina.Webhooks/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Webhooks.json`, `tests/Encina.UnitTests/Webhooks/WebhookRetryPolicyTests.cs`, `tests/Encina.UnitTests/Webhooks/WebhookDeadLetterCaptureTests.cs`, `tests/Encina.GuardTests/Webhooks/WebhookRetryPolicyGuardTests.cs`, `changelog.d/202-webhook-retry-dead-letter.added.md` | 900 |
| 12 ADO SqlServer store (D5 b) | `src/Encina.ADO.SqlServer/Webhooks/WebhookDeliveryMessage.cs`, `src/Encina.ADO.SqlServer/Webhooks/WebhookDeliveryMessageFactory.cs`, `src/Encina.ADO.SqlServer/Webhooks/WebhookDeliveryStoreADO.cs`, `src/Encina.ADO.SqlServer/Scripts/031_CreateWebhookDeliveriesTable.sql`, `src/Encina.ADO.SqlServer/Scripts/000_CreateAllTables.sql`, `src/Encina.ADO.SqlServer/ServiceCollectionExtensions.cs`, `src/Encina.ADO.SqlServer/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.ADO.SqlServer.json`, `tests/Encina.TestInfrastructure/Schemas/SqlServerSchema.cs`, `tests/Encina.UnitTests/Webhooks/Providers/WebhookDeliveryStoreAdoSqlServerTests.cs`, `tests/Encina.GuardTests/Webhooks/WebhookDeliveryStoreAdoSqlServerGuardTests.cs`, `changelog.d/202-webhook-delivery-store-ado.added.md` | 1000 |
| 13 ADO PostgreSQL store (D5 b) | `src/Encina.ADO.PostgreSQL/Webhooks/WebhookDeliveryMessage.cs`, `src/Encina.ADO.PostgreSQL/Webhooks/WebhookDeliveryMessageFactory.cs`, `src/Encina.ADO.PostgreSQL/Webhooks/WebhookDeliveryStoreADO.cs`, `src/Encina.ADO.PostgreSQL/Scripts/031_CreateWebhookDeliveriesTable.sql`, `src/Encina.ADO.PostgreSQL/Scripts/000_CreateAllTables.sql`, `src/Encina.ADO.PostgreSQL/ServiceCollectionExtensions.cs`, `src/Encina.ADO.PostgreSQL/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.ADO.PostgreSQL.json`, `tests/Encina.TestInfrastructure/Schemas/PostgreSqlSchema.cs`, `tests/Encina.UnitTests/Webhooks/Providers/WebhookDeliveryStoreAdoPostgreSqlTests.cs`, `tests/Encina.GuardTests/Webhooks/WebhookDeliveryStoreAdoPostgreSqlGuardTests.cs` | 1000 |
| 14 ADO MySQL store (D5 b) | `src/Encina.ADO.MySQL/Webhooks/WebhookDeliveryMessage.cs`, `src/Encina.ADO.MySQL/Webhooks/WebhookDeliveryMessageFactory.cs`, `src/Encina.ADO.MySQL/Webhooks/WebhookDeliveryStoreADO.cs`, `src/Encina.ADO.MySQL/Scripts/030_CreateWebhookDeliveriesTable.sql`, `src/Encina.ADO.MySQL/Scripts/000_CreateAllTables.sql`, `src/Encina.ADO.MySQL/ServiceCollectionExtensions.cs`, `src/Encina.ADO.MySQL/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.ADO.MySQL.json`, `tests/Encina.TestInfrastructure/Schemas/MySqlSchema.cs`, `tests/Encina.UnitTests/Webhooks/Providers/WebhookDeliveryStoreAdoMySqlTests.cs`, `tests/Encina.GuardTests/Webhooks/WebhookDeliveryStoreAdoMySqlGuardTests.cs` | 1000 |
| 15 Dapper SqlServer store (D5 b) | `src/Encina.Dapper.SqlServer/Webhooks/WebhookDeliveryMessage.cs`, `src/Encina.Dapper.SqlServer/Webhooks/WebhookDeliveryMessageFactory.cs`, `src/Encina.Dapper.SqlServer/Webhooks/WebhookDeliveryStoreDapper.cs`, `src/Encina.Dapper.SqlServer/Scripts/031_CreateWebhookDeliveriesTable.sql`, `src/Encina.Dapper.SqlServer/Scripts/000_CreateAllTables.sql`, `src/Encina.Dapper.SqlServer/ServiceCollectionExtensions.cs`, `src/Encina.Dapper.SqlServer/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Dapper.SqlServer.json`, `tests/Encina.UnitTests/Webhooks/Providers/WebhookDeliveryStoreDapperSqlServerTests.cs`, `tests/Encina.GuardTests/Webhooks/WebhookDeliveryStoreDapperSqlServerGuardTests.cs`, `changelog.d/202-webhook-delivery-store-dapper.added.md` | 900 |
| 16 Dapper PostgreSQL store (D5 b) | `src/Encina.Dapper.PostgreSQL/Webhooks/WebhookDeliveryMessage.cs`, `src/Encina.Dapper.PostgreSQL/Webhooks/WebhookDeliveryMessageFactory.cs`, `src/Encina.Dapper.PostgreSQL/Webhooks/WebhookDeliveryStoreDapper.cs`, `src/Encina.Dapper.PostgreSQL/Scripts/031_CreateWebhookDeliveriesTable.sql`, `src/Encina.Dapper.PostgreSQL/Scripts/000_CreateAllTables.sql`, `src/Encina.Dapper.PostgreSQL/ServiceCollectionExtensions.cs`, `src/Encina.Dapper.PostgreSQL/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Dapper.PostgreSQL.json`, `tests/Encina.UnitTests/Webhooks/Providers/WebhookDeliveryStoreDapperPostgreSqlTests.cs`, `tests/Encina.GuardTests/Webhooks/WebhookDeliveryStoreDapperPostgreSqlGuardTests.cs` | 900 |
| 17 Dapper MySQL store (D5 b) | `src/Encina.Dapper.MySQL/Webhooks/WebhookDeliveryMessage.cs`, `src/Encina.Dapper.MySQL/Webhooks/WebhookDeliveryMessageFactory.cs`, `src/Encina.Dapper.MySQL/Webhooks/WebhookDeliveryStoreDapper.cs`, `src/Encina.Dapper.MySQL/Scripts/030_CreateWebhookDeliveriesTable.sql`, `src/Encina.Dapper.MySQL/Scripts/000_CreateAllTables.sql`, `src/Encina.Dapper.MySQL/ServiceCollectionExtensions.cs`, `src/Encina.Dapper.MySQL/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Dapper.MySQL.json`, `tests/Encina.UnitTests/Webhooks/Providers/WebhookDeliveryStoreDapperMySqlTests.cs`, `tests/Encina.GuardTests/Webhooks/WebhookDeliveryStoreDapperMySqlGuardTests.cs` | 900 |
| 18 EF Core store, one package for 3 databases (D5 b) | `src/Encina.EntityFrameworkCore/Webhooks/WebhookDeliveryMessage.cs`, `src/Encina.EntityFrameworkCore/Webhooks/WebhookDeliveryMessageConfiguration.cs`, `src/Encina.EntityFrameworkCore/Webhooks/WebhookDeliveryMessageFactory.cs`, `src/Encina.EntityFrameworkCore/Webhooks/WebhookDeliveryStoreEF.cs`, `src/Encina.EntityFrameworkCore/ServiceCollectionExtensions.cs`, `src/Encina.EntityFrameworkCore/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.EntityFrameworkCore.json`, `tests/Encina.UnitTests/Webhooks/Providers/WebhookDeliveryStoreEfTests.cs`, `tests/Encina.GuardTests/Webhooks/WebhookDeliveryStoreEfGuardTests.cs`, `changelog.d/202-webhook-delivery-store-ef.added.md` | 800 |
| 19 MongoDB store (D5 b) | `src/Encina.MongoDB/Webhooks/WebhookDeliveryMessage.cs`, `src/Encina.MongoDB/Webhooks/WebhookDeliveryMessageFactory.cs`, `src/Encina.MongoDB/Webhooks/WebhookDeliveryStoreMongoDB.cs`, `src/Encina.MongoDB/MongoDbIndexCreator.cs`, `src/Encina.MongoDB/EncinaMongoDbOptions.cs`, `src/Encina.MongoDB/ServiceCollectionExtensions.cs`, `src/Encina.MongoDB/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.MongoDB.json`, `tests/Encina.UnitTests/Webhooks/Providers/WebhookDeliveryStoreMongoTests.cs`, `tests/Encina.GuardTests/Webhooks/WebhookDeliveryStoreMongoGuardTests.cs`, `changelog.d/202-webhook-delivery-store-mongodb.added.md` | 900 |
| 20 store integration (D5 b) | `tests/Encina.IntegrationTests/Webhooks/WebhookDeliveryScenarioBase.cs`, `tests/Encina.IntegrationTests/Webhooks/WebhookDeliveryAdoSqlServerTests.cs`, `tests/Encina.IntegrationTests/Webhooks/WebhookDeliveryAdoPostgreSqlTests.cs`, `tests/Encina.IntegrationTests/Webhooks/WebhookDeliveryAdoMySqlTests.cs`, `tests/Encina.IntegrationTests/Webhooks/WebhookDeliveryDapperSqlServerTests.cs`, `tests/Encina.IntegrationTests/Webhooks/WebhookDeliveryDapperPostgreSqlTests.cs`, `tests/Encina.IntegrationTests/Webhooks/WebhookDeliveryDapperMySqlTests.cs`, `tests/Encina.IntegrationTests/Webhooks/WebhookDeliveryEfSqlServerTests.cs`, `tests/Encina.IntegrationTests/Webhooks/WebhookDeliveryEfPostgreSqlTests.cs`, `tests/Encina.IntegrationTests/Webhooks/WebhookDeliveryEfMySqlTests.cs`, `tests/Encina.IntegrationTests/Webhooks/WebhookDeliveryMongoDbTests.cs`, `.github/coverage-manifest/Encina.Webhooks.json`, `tests/Encina.LoadTests/Webhooks/WebhookDelivery.md`, `tests/Encina.BenchmarkTests/Webhooks/WebhookDelivery.md` | 1100 |
| 21 erasure, retention, health | `src/Encina.Webhooks/Encina.Webhooks.csproj`, `src/Encina.Webhooks/Retention/WebhookErasureStrategy.cs`, `src/Encina.Webhooks/Retention/WebhookPersonalDataLocator.cs`, `src/Encina.Webhooks/Health/WebhookDeliveryHealthCheck.cs`, `src/Encina.Webhooks/ServiceCollectionExtensions.cs`, `src/Encina.Webhooks/PublicAPI.Unshipped.txt`, `.github/coverage-manifest/Encina.Webhooks.json`, `tests/Encina.UnitTests/Webhooks/WebhookErasureStrategyTests.cs`, `tests/Encina.UnitTests/Webhooks/WebhookPersonalDataLocatorTests.cs`, `tests/Encina.UnitTests/Webhooks/WebhookErasureRegistrationOrderTests.cs`, `tests/Encina.UnitTests/Webhooks/WebhookDeliveryHealthCheckTests.cs`, `tests/Encina.GuardTests/Webhooks/WebhookCompliancePiecesGuardTests.cs`, `changelog.d/202-webhook-tenancy-retention-audit.added.md` | 1200 |
| 22 documentation | `docs/features/webhooks-outbound-and-handlers.md`, `docs/INVENTORY.md`, `ROADMAP.md`, `src/Encina.Webhooks/README.md` | 500 |

### Per-file coverage targets

| File (under `src/Encina.Webhooks/`) | unit | guard | contract | property | integration | Justification |
|---|:-:|:-:|:-:|:-:|:-:|---|
| `Handlers/WebhookDeliveryCommandHandler.cs` | 95 | 35 | 60 | 0 | 0 | Precedent `Outbox/OutboxOrchestrator.cs` (95/85/-/-/85); contract proves a handler `Left` fails the delivery; no integration path of its own |
| `Hosting/WebhookHandlerEndpointExtensions.cs` | 90 | 30 | 0 | 0 | 0 | Precedent `MessagingServiceCollectionExtensions.cs` (95/60/-/-/70); TestServer unit tests, integration is the #731 scenarios |
| `Outbound/WebhookAddressPolicy.cs` | 98 | 40 | 0 | 80 | 0 | Security decision; invariants over arbitrary addresses; precedent `Outbox/OutboxBatchProcessor.cs` unit 99 |
| `Outbound/WebhookDestinationValidator.cs`, `Outbound/WebhookConnectGuard.cs` | 95 | 40 | 0 | 0 | 0 | Fail-closed branches, resolver and sockets faked; precedent `DeadLetter/DeadLetterOptions.cs` (95/65) |
| `Outbound/WebhookSigner.cs`, `Outbound/WebhookRequestBuilder.cs` | 100 | 50 | 0 | 80 | 0 | Round trip with a verifier and header-injection invariants |
| `Outbound/WebhookEgressOptions.cs`, `Outbound/WebhookSendOptions.cs` | 100 | 100 | 0 | 0 | 0 | Validated setters; precedent `Inbox/InboxOptions.cs` (100/100) |
| `Outbound/WebhookOutboundErrors.cs` | 100 | 0 | 0 | 0 | 0 | Factories with no checked parameters; precedent `DeadLetter/DeadLetterErrorCodes.cs` (unit only) |
| `Outbound/HttpWebhookAttemptSender.cs` | 92 | 35 | 50 | 0 | 0 | Fake HTTP handler; the whole chain is proven by phase 5 or 6 scenarios |
| `Outbound/WebhookDeliveryLimiter.cs`, `Outbound/WebhookCircuitBreaker.cs` | 95 | 40 | 0 | 0 | 0 | `FakeTimeProvider`, no external dependency |
| `Outbound/OutboxWebhookPublisher.cs`, `Outbound/OutboundWebhookNotificationHandler.cs` (D5 a) | 95 | 35 | 50 | 0 | 70 | Outbox round trip on real databases; precedent `OutboxOrchestrator.cs` integration 85 |
| `Delivery/WebhookDeliveryProcessor.cs` (D5 b) | 95 | 35 | 40 | 0 | 70 | Shared store contract test; integration on 10 providers |
| `Retention/WebhookErasureStrategy.cs`, `Retention/WebhookPersonalDataLocator.cs`, `Delivery/WebhookRetryPolicy.cs`, `Delivery/WebhookDeadLetterRedactor.cs`, `Audit/WebhookOutboundAuditor.cs`, `Health/WebhookDeliveryHealthCheck.cs`, `Outbound/WebhookTenantResolver.cs` | 95 | 40 | 0 | 0 | 0 | Fail-closed lookups with fakes; no scenario registers the audit store |
| `Diagnostics/WebhookOutboundLog.cs` | 0 | 0 | 0 | 0 | 0 | Source-generated logging, no parameters; precedent `DeadLetter/DeadLetterLog.cs` (unit 0); behaviour is covered by the T19 leak test |
| `Diagnostics/WebhookDiagnostics.cs` | 90 | 0 | 0 | 0 | 0 | Meter wrapper with no parameters to guard |
| `Outbound/IWebhookSender.cs`, `Outbound/IWebhookAttemptSender.cs`, `Outbound/IWebhookSigningKeyProvider.cs`, `Handlers/IWebhookHandler.cs`, `Delivery/IWebhookDeliveryStore.cs` | 0 | 0 | 0 | 0 | 0 | Interfaces, no coverable lines |
| `Handlers/WebhookDeliveryCommand.cs`, `Outbound/WebhookDeliveryResult.cs`, `Outbound/OutboundWebhookNotification.cs`, `Delivery/WebhookDeliveryRecord.cs`, `Delivery/WebhookDeliveryOptions.cs` | 100 | 50 | 0 | 0 | 0 | Records and options; guards reach validated constructors; precedent `Inbox/InboxOptions.cs` (100/100) |
| `Outbound/WebhookNameResolver.cs`, `Outbound/WebhookHttpClientConfigurator.cs`, `Delivery/InMemoryWebhookDeliveryStore.cs`, `ServiceCollectionExtensions.cs` | 95 | 30 | 0 | 0 | 0 | Faked DNS and clock; DI tests with `ValidateOnBuild`; precedent `MessagingServiceCollectionExtensions.cs` (95/60/-/-/70) |

Provider files of phase 6, from the dead letter store precedents in the provider manifests (`DeadLetterStoreADO` in `Encina.ADO.SqlServer.json` 95/10/-/-/92; `DeadLetterStoreEF` in `Encina.EntityFrameworkCore.json` 100/10/-/-/90; `DeadLetterStoreMongoDB` in `Encina.MongoDB.json` 100/13/-/-/80): `WebhookDeliveryStoreADO.cs` and `WebhookDeliveryStoreDapper.cs` 95/10/0/0/90, `WebhookDeliveryStoreEF.cs` 100/10/0/0/90, `WebhookDeliveryStoreMongoDB.cs` 100/13/0/0/80; `WebhookDeliveryMessage*.cs`, `WebhookDeliveryMessageFactory.cs` and the EF `WebhookDeliveryMessageConfiguration.cs` 100/0/0/0/0 (plain entity, mapper and mapping, no checked parameters); each provider `ServiceCollectionExtensions.cs` edit keeps its manifest row and adds nothing below it. PR 9 raises `Outbox/OutboxBatchProcessor.cs` from 99/15/-/-/80 to 99/20/-/-/85 and gives `WebhookOutboxLaneProcessor.cs` 95/30/0/0/80 (T25 at 10 providers). Targets never go down; a flag with a later phase stays 0 until that phase.

### Requirement and test map

| Phase (PR) | Requirements | Tests |
|---|---|---|
| 1 (1) | #202 handler and Inbox acceptance | handler, registration and contract tests |
| 2 (2, 3) | OWH-R01 to R11, R30, R31 | T01 to T14 (T11 redirects in PR 3), T18, T20, T21, T29 (policy store, `WebhookDestinationValidatorTests`), T30, T33 |
| 3 (4, 5) | OWH-R12 to R16, R24 to R26 | T15, T16 (size, PR 4), T22, T23, T27, T28, T32; R13 `WebhookReceiverContractTests`; R26 `WebhookRequestBuilderTests` |
| 4 (6, 7, 7b) | OWH-R17, R18, R23, R28, R33, R34 (R19 classification only) | T16 (deadline, headers, body; PR 6), T19 and T31 (PR 6), T17, T34, T36 (PR 7b, through the send), T25 (unit, PR 7) |
| 5 or 6 (8 to 11b, 12 to 20) | OWH-R19 to R22, R27, R29 | T18, T24, T25, T26, T35, T37; R19 to R22 are the named scenarios of `WebhookOutboxScenarioBase` or `WebhookDeliveryScenarioBase` and `WebhookRetryPolicyTests` |
| 7 (21, 22) | OWH-R32; R13 in the guide | T35 (erasure, hold, registration orders, PR 21) |
| E and 5b | If D2 = (b), the endpoint store (phase E) is opened as a sub-issue of #202; if D5 = (a), the store members (filter, redact, find-by-subject; phase 5b) are opened as a sub-issue of #202 | E before PR 7b (T17 needs to know whose endpoint it is); 5b before PR 9; neither is built by this plan's PRs |

R19 to R22 are proven by the phase 5 or 6 scenarios; the phase 4 engine only classifies outcomes.

### Phase 1: Typed handlers

<details>
<summary>Tasks</summary>

Pull request 1: `IWebhookHandler<in TPayload>` and `WebhookContext(string Source, string? TenantId, string EventId)`; `WebhookDeliveryCommand<TPayload>` (`IIdempotentRequest`) and its handler; `MapEncinaWebhookHandler<TPayload>` over the #731 mapper; `AddEncinaWebhookHandler<TPayload, THandler>()` registering handler and command handler, proven by a DI test with `ValidateOnBuild` and `ValidateScopes`.
</details>
<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina.Webhooks (#731) maps a webhook to a command that implements IIdempotentRequest.
TASK: Add the typed handler, its delivery command, mapping and registration: the 12 files of pull request 1.
KEY RULES: dispatch only through IEncina.Send; a Left is never answered with success; register the command handler in
AddEncinaWebhookHandler; no vendor preset here (a #3388 Dilemma); guard tests in Encina.GuardTests only.
REFERENCE FILES: src/Encina/Abstractions/CqrsContracts.cs, src/Encina.Messaging/Inbox/InboxPipelineBehavior.cs, docs/plans/webhook-payload-validation-implementation-plan-731.md.
```
</details>
### Phase 2: Destination policy and connect-time guard

<details>
<summary>Tasks</summary>

Pull requests 2 and 3. PR 2: address classification stricter than `EndpointValidator.ClassifyAddress` (multicast, broadcast, reserved, documentation, benchmarking, `64:ff9b:1::/48`, the metadata set of OWH-R04, whose `fd20:ce::254` and `fd00:ec2::23` entries are verified against vendor documentation first, since `EndpointValidator` holds only `fd00:ec2::254`; D14, D15, D16 branches), URI rules (R01, R09), errors; an unset NAT64 prefix under D14 (a) and a configured proxy under D6 (b) are logged at start (R03, R08). PR 3: `ConnectCallback` that resolves, checks every answer and connects to the checked `IPAddress` (R05), no proxy, no redirect (D10 (a); (b) adds the hop loop), no HTTP/3, a pool per exception (R06, R30), default `IHttpClientFactory` loggers removed and the built-in HTTP instrumentation checked for `url.full` (R25; the T19 capture test runs in PR 6, where a real send exists). D11 (b) adds the acceptance-time call; D1 and D12 choose the branches that ship.
</details>
<details>
<summary>Prompt for AI Agents — Phase 2</summary>

```text
CONTEXT: The package and its options exist; ADR-065 D1 to D16 are decided and a plan amendment names the branches.
TASK: Add the address policy, destination validator, errors, connect guard and HTTP client configuration: the files of
pull requests 2 and 3, implementing only the branches the maintainer chose.
KEY RULES: fail closed; one forbidden address in a DNS answer denies the name; exceptions only from application
configuration, never from a message; link-local and metadata never unlocked; certificate validation never disabled;
inject DNS and clock so tests are deterministic; no new ErrorCategory (ADR-062).
REFERENCE FILES: src/Encina/Validation/EndpointValidator.cs, src/Encina/Validation/EndpointPolicy.cs, docs/architecture/outbound-webhook-requirements.md.
```
</details>
### Phase 3: Signing, secrets and diagnostics

<details>
<summary>Tasks</summary>

Pull requests 4 and 5. PR 4: one signer for the D3 scheme and D13 key design, request builder (protected headers R15, size R16 checked before signing), key provider per D7 returning all active secrets with collision-free key names (length-prefixed parts, so "a"+"b-c" differs from "a-b"+"c", R14, in `WebhookSignerPropertyTests`), a payload that never carries `EncinaError.Message`, exception text or CLR type names (R26, asserted in `WebhookRequestBuilderTests`), `[JsonIgnore]` and `ToString()` on secret-bearing types; `WebhookReceiverContractTests` runs a reference receiver against R13 (tolerance window, constant-time compare, dedup by delivery id, destination id under D13 (b)). PR 5: register `WebhooksOutbound = (80750, 80799)` first, then `WebhookOutboundLog` (80750-80763: sent, failed, destination refused, secret unavailable, opt-out used, policy store failed, breaker open, limit hit, queued, queue failed, retention purged, audit failed, NAT64 prefix unset, proxy configured) and outbound counters in the existing `WebhookDiagnostics`; host name and error code only, never the URL.
</details>
<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: The policy exists. The #731 plan owns 60650-60699 and the Encina.Webhooks activity source and meter.
TASK: Add the signer, request builder, key provider, outbound logs and counters: the files of pull requests 4 and 5.
KEY RULES: sign the delivery id, a fresh timestamp and the exact bytes; the same delivery id on every attempt; a missing
or undecryptable secret for a delivery that must be signed is a Left, never an unsigned send; re-check 80750-80799
against the registry, docs/plans and origin/docs/* branches before registering; pack ids; no URL, header, payload,
secret or EncinaError.Message in logs, tags or metrics.
REFERENCE FILES: docs/engineering/eventid-block-registry.md, src/Encina.Security.Secrets/Abstractions/ISecretReader.cs, src/Encina.Security.AntiTampering/HMAC/HMACSigner.cs.
```
</details>
### Phase 4: Attempt sender and limits

<details>
<summary>Tasks</summary>

Pull requests 6, 7 and 7b. PR 6: `IWebhookAttemptSender` makes one attempt with a total deadline; response headers and body are bounded and discarded; only 2xx is success and every other outcome is a coded `Left` with `http.status`, `http.retry_after` and `transient` (R17, R18); T19 (log, trace and metric capture) and T31 (secret provider failure) run through this real send. PR 7: per-tenant and per-destination concurrency and rate limits, circuit breaker keyed on tenant and destination (R28, R34), finite defaults. PR 7b: `WebhookTenantResolver` (R23, D18) and `WebhookOutboundAuditor` (R33) are called from `HttpWebhookAttemptSender`, so T17, T34 and T36 run through the send path (the csproj gains the Audit and tenancy references).
</details>
<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: Policy, signer and diagnostics exist. The attempt engine is shared by phases 5 and 6.
TASK: Add the single-attempt sender, limiter, circuit breaker, tenant resolver and auditor: pull requests 6, 7 and 7b.
KEY RULES: no retry inside the attempt (retry belongs to the mechanism D5 selects); a breaker holds deliveries back and
never reports success; the response body is never stored, logged or returned; CancellationToken everywhere; TimeProvider.
REFERENCE FILES: src/Encina/Errors/ErrorCategory.cs, src/Encina/Errors/EncinaErrorMetadataKeys.cs, src/Encina.Messaging/Outbox/OutboxRetryBackoff.cs.
```
</details>
### Phase 5: Durable delivery through the Outbox (only if D5 (a))

<details>
<summary>Tasks</summary>

Pull requests 8 to 10. PR 8: the notification, its handler calling the attempt sender and returning its `Left`, the `IWebhookSender` facade per D17, a publisher using `OutboxOrchestrator.AddAsync` in the caller's transaction (R21) that calls the tenant resolver and the auditor, startup validation that the Outbox is registered (ADR-050). PR 9 (choice 8 A): a notification-type filter on `IOutboxStore.GetPendingMessagesAsync`, the business batch skipping webhook notifications, and `WebhookOutboxLaneProcessor` running each message in its own scope and store with a per-message deadline (R29); the filter's implementation on the 10 providers (and the redact and find-by-subject members of PR 21, with their fakes and in-memory store) is the added phase 5b, briefed from an amendment and merged before PR 9 so that PR 9 compiles. PR 10: the 10-provider scenarios (a tarpit webhook beside business messages, T25) and the Load and Benchmark justification files.
</details>
<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: The Outbox retries a handler Left and captures exhausted messages in the dead letter queue.
TASK: Add the Outbox-based delivery and the processor isolation change: the files of pull requests 8 to 10.
KEY RULES: no URL, header or secret in plaintext in the stored notification (R27) or its dead letter row; the tenant
travels with the message; a refused destination is never reported as sent; shared [Collection] fixtures on all 10
providers; no .md justification instead of a database integration test.
REFERENCE FILES: src/Encina.Messaging/Outbox/OutboxOrchestrator.cs, src/Encina.Messaging/DeadLetter/DeadLetterOptions.cs, docs/testing/integration-tests.md.
```
</details>
### Phase 6: Dedicated delivery store (only if D5 (b))

<details>
<summary>Tasks</summary>

Pull requests 11 to 20. PR 11: store interface (with redact and `FindBySubjectAsync` members), record, in-memory default, processor with per-endpoint pacing and disable on 410, a purge that asks `ILegalHoldService` first, the tenant resolver and auditor calls, the facade per D17; under D2 (b) phase E (the endpoint store, tenant-filtered queries, open questions: who manages endpoints, how the stored URL is protected, whether a URL change forces a new key; phase E audits destination changes, R33) merges before PR 7b. PR 11b: a `Webhook` source and `IntegrateWithWebhooks` flag (`DeadLetterSourceCapture` rejects a source without one), capped exponential backoff with jitter and `Retry-After` (R19), and a dead letter row that holds the delivery id, tenant id and error code, not the payload (R20, T18). PRs 12 to 19, one provider each (EF Core covers its 3 databases): entity, factory, store with every real SELECT list, numbered script plus `000_CreateAllTables.sql`, registration, the `TestInfrastructure` schema (shared by ADO and Dapper of one database, so it ships with the ADO PR), unit and guard tests; MongoDB adds the index creator and options flag, EF Core the configuration. Each store is about 300 to 400 lines (the dead letter stores are 297 to 389). Script numbers are the next free ones on `main`; the pending plans 3003 (MySQL 030) and 4411 (031) claim the same numbers, so the first PR to merge keeps its number and the others renumber at briefing. Changelog fragments ship once per family (PRs 12, 15, 18, 19). PR 20: scenario base and 10 provider classes, including T35 (retention, erasure, legal hold) and T37 on the 10 providers.
</details>
<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: The attempt sender exists; D5 (b) is decided.
TASK: Add the delivery store, its processor and every provider implementation: the files of pull requests 11 to 20.
KEY RULES: all 10 providers or none; the store holds no URL or header in plaintext (a reference or encryption, per D2);
a tenant column and filter on every query; TimeProvider; async with CancellationToken; the store wins over an in-memory
default in any registration order; stores named WebhookDeliveryStore{Provider}.
REFERENCE FILES: src/Encina.ADO.SqlServer/DeadLetter/DeadLetterStoreADO.cs, src/Encina.EntityFrameworkCore/DeadLetter/DeadLetterStoreEF.cs, src/Encina.MongoDB/DeadLetter/DeadLetterStoreMongoDB.cs.
```
</details>
### Phase 7: Tenancy, retention, audit, health and documentation

<details>
<summary>Tasks</summary>

Pull request 21 (adds the csproj references to the DataSubjectRights, Retention and health abstractions packages; PR 4 adds `Encina.Security.Secrets`, PR 7b the Audit and tenancy ones). Prerequisite: PR #5256 (closes #5216, both still open when this plan was written) is merged to `main` before PR 21 starts, since it makes the default strategy fail closed. Erasure (R32) must not fail open, because `DefaultDataErasureExecutor` takes a single `IDataErasureStrategy`: `WebhookErasureStrategy` routes by entity type, erases only `WebhookDelivery` and delegates every other type to the previously registered strategy as `CryptoShredRoutingErasureStrategy` does through its inner-strategy key, and fails on a type it cannot classify; with Marten GDPR the startup check fails unless the resolved strategy is `CryptoShredRoutingErasureStrategy`, so `AddEncinaMartenGdpr` registers last (mandatory order, tested); tests in both registration orders with and without Marten. `WebhookPersonalDataLocator` (`IPersonalDataLocator`) is composed through `CompositePersonalDataLocator` so that the last registration cannot hide the application's own locator (tests in both orders without Marten) and maps a data subject to delivery locations (entity `WebhookDelivery`, delivery id, field `Payload`) through `IWebhookDeliveryStore.FindBySubjectAsync` over a subject id that the sender copies from `WebhookSendOptions` (a send without one must declare "no personal data" explicitly, else it is refused, so no delivery falls outside erasure), and `WebhookErasureStrategy` redacts that field; under D5 (b) the store gains the redact member in PR 11 and the providers; under D5 (a) the outbox and dead letter copies have no erase or redact member (`IOutboxStore`, `IDeadLetterStore`), so R32 needs a store member on the 10 providers in the added phase 5b, a dependency stated here and not built by PR 21; finite retention through the options and the purge of `WebhookDeliveryProcessor`; legal hold through `ILegalHoldService.HasActiveHoldsAsync`, which erases nothing when the lookup fails; a health check of backlog, dead letters and secret provider with no probe of caller URLs. Pull request 22, by `docs-writer`: the guide (including the receiver contract of R13 and the honest DNS and proxy limits), inventory, roadmap line of #202, package README.
</details>
<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT: Delivery (phase 5 or 6) is merged.
TASK: Add the erasure strategy, personal data locator and health check (pull request 21); then the guide (pull request 22).
KEY RULES: a delivery without a tenant is denied outside single-tenant mode; a failed hold lookup erases nothing; audit
records carry codes only; health results never carry a URL; encina-docs skill for the guide, coverage only via covref.
REFERENCE FILES: src/Encina.Compliance.DataSubjectRights/Abstractions/IDataErasureStrategy.cs, src/Encina.Compliance.Retention/Abstractions/ILegalHoldService.cs, src/Encina.Security.Audit/Abstractions/IOperationAuditStore.cs.
```

</details>
---

## Research

### Relevant Standards & Specifications

| Source | What it requires |
|--------|------------------|
| SPEC-000 DEC-009; SPEC-002 REQ-036, REQ-061 | #202 is in 1.0; inbound core (#731); secrets per tenant, fail closed |
| ADR-018, ADR-046, ADR-062, ADR-065 (SPIKE #3389, on `main`) | Cross-cutting check; dead letter; error categories; R01 to R34, T01 to T37, D1 to D18 |
| OWASP SSRF Prevention Cheat Sheet, Standard Webhooks | Connect-time address check; signing and retry advice |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `EndpointValidator`, `EndpointPolicy` | `src/Encina/Validation/` | Starting point of address classification |
| `OutboxOrchestrator`, `OutboxBatchProcessor`, `OutboxRetryBackoff` | `src/Encina.Messaging/Outbox/` | D5 (a) durable retry |
| `ISecretReader` | `src/Encina.Security.Secrets/Abstractions/` | D7 (a) and (b) |
| `IDataErasureStrategy`, `ILegalHoldService`, `IOperationAuditStore` | Compliance and Audit packages | Phase 7 |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Webhooks` | 80750-80799 `WebhooksOutbound` | Cloud and integration area (external HTTP integration; #731's 60650-60699 is Observability and platform). Core and messaging 12200-13999 are claimed by plans on `main`, and plans claim 80000-80749. The registry lists 80000-80149 (#4007 reserved) only. Ids 80750-80763 used. No use of 80750-80799 found on 2026-12-17 in the registry, `src/`, `docs/plans` or the diffs of `origin/docs/*` (`plan-2478`, `plan-5260-...`); re-check before registering |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Always (PRs 1 to 7, 7b, 21, 22) | ~100 | Production ~30, tests ~55, manifest, changelog, docs |
| If D5 (a) (PRs 8 to 10, plus phase 5b) / If D5 (b) (PRs 11 to 20) | 31 / 110 | The second covers 10 providers; D2 (b) adds an endpoint-store phase of about 8 PRs |

---

## Combined AI Agent Prompts

<details>
<summary>Combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina, .NET 10, ROP, pre-1.0. Rules in AGENTS.md. Encina.Webhooks and its inbound core come from the
#731 plan; the outbound requirements are OWH-R01..R34 and T01..T37 of SPIKE #3389.
IMPLEMENTATION OVERVIEW: typed handlers; destination policy and connect-time guard; signer; diagnostics; attempt sender;
limits; Outbox delivery (D5 a) or a dedicated store on 10 providers (D5 b); tenancy, retention, audit, health; docs.
KEY PATTERNS: fail closed; check every resolved address at connect; secrets as D7 decides; a Left fails the message;
EventIds 80750-80799; no URL, payload, secret or EncinaError.Message in logs; numeric per-file targets; build only the
branches the maintainer decided.
REFERENCE FILES: docs/plans/webhook-payload-validation-implementation-plan-731.md, src/Encina/Validation/,
src/Encina.Messaging/Outbox/.
```

</details>
---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | The policy is evaluated on every attempt (R09, R30); secret caching is the provider's |
| 2 | OpenTelemetry | ✅ | Per-attempt activity and counter, no URL (phase 3) |
| 3 | Structured Logging | ✅ | 80750-80763, phase 3 |
| 4 | Health Checks | ✅ | Backlog, dead letters, secret provider (phase 7) |
| 5 | Validation | ✅ | R01 to R04, R15, R16 (phases 2 and 3) |
| 6 | Resilience | ✅ | Deadline, backoff, breaker per destination (phases 4 to 6) |
| 7 | Distributed Locks | ⏭️ | Multi-instance claiming is [#1251](https://github.com/dlrivada/Encina/issues/1251) and [#716](https://github.com/dlrivada/Encina/issues/716); R22 allows duplicates meanwhile |
| 8 | Transactions | ✅ | Enqueue atomic with the trigger (R21, phase 5 or 6) |
| 9 | Idempotency | ✅ | Inbox for handlers; stable delivery id outbound |
| 10 | Multi-Tenancy | ✅ | R23, phase 7; shared pieces in [#1257](https://github.com/dlrivada/Encina/issues/1257) |
| 11 | Module Isolation | ⏭️ | [#747](https://github.com/dlrivada/Encina/issues/747) adds `ModuleId` to messaging entities |
| 12 | Audit Trail | ✅ | R33, phase 7 |

---

## Prerequisites & Dependencies

| Issue | State | Effect |
|-------|-------|--------|
| #731 and #734 plans | planned | Own every shared inbound piece; implement first |
| [#3389](https://github.com/dlrivada/Encina/issues/3389) | closed | The gate is ADR-065 Accepted with D1 to D18 recorded; gates phases 2 to 7 |
| [#3388](https://github.com/dlrivada/Encina/issues/3388), [#3405](https://github.com/dlrivada/Encina/issues/3405) | open | Package home, ownership split, presets (choice 3) |
| [#2013](https://github.com/dlrivada/Encina/issues/2013), [#160](https://github.com/dlrivada/Encina/issues/160) | open | Dead letter replay tenant; #160 will use this sender |

## Next Steps
1. The maintainer accepts ADR-065 with D1 to D18 and answers #3388; then implement the #731 and #734 plans and brief phase 1 after #731 phase 4 and choices 2 and 3.
2. Amend this plan after D1 to D18: keep the chosen branches, drop phase 5 or 6, and open phase E (if D2 = (b)) and phase 5b (if D5 = (a)) as sub-issues of #202.

## Maintainer Decisions
None yet: choices 2 to 6 and 8 are open (2026-12-17).
