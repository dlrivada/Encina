---
title: "ADR-065: Security Boundary of Outbound Webhooks"
layout: default
parent: ADRs
grand_parent: Architecture
---

# ADR-065: Security Boundary of Outbound Webhooks (Proposed)

This record is for contributors who plan the webhook sender ([#202](https://github.com/dlrivada/Encina/issues/202)) or scheduled message notifications ([#160](https://github.com/dlrivada/Encina/issues/160)), and for the maintainer who decides the open choices. It records why the sender needs a boundary of its own, what is already fixed by existing rules, and which choices are still open. The testable requirements are in [outbound webhook requirements](../../security/outbound-webhook-requirements.md).

## Status

**Proposed**. Written for spike [#3389](https://github.com/dlrivada/Encina/issues/3389). The fixed parts have only one option that complies with the cited rules; the Dilemmas D1 to D11 are not decided. Encina is pre-1.0: no outbound webhook API exists in `src/`. Inbound ingestion, its home and caller identity belong to [#3388](https://github.com/dlrivada/Encina/issues/3388) and are out of scope.

## Context

Issue #202 proposes `SendAsync(string webhookUrl, ...)`, and #160 stores a URL and headers on each scheduled message and sends a payload with `ErrorMessage`. In both, data chosen outside the process decides where the server connects. That is server-side request forgery (SSRF), described for webhooks in the OWASP SSRF Prevention Cheat Sheet and in the Standard Webhooks specification.

What the code has today:

| Piece | Evidence | What it does not cover |
| --- | --- | --- |
| `EndpointValidator`, `EndpointPolicy` ([#852](https://github.com/dlrivada/Encina/issues/852), PR [#1586](https://github.com/dlrivada/Encina/pull/1586)) | `src/Encina/Validation/EndpointValidator.cs`: scheme, loopback, link-local, metadata, unspecified, private, CGNAT, IPv4 embedded in IPv6 | It sees the literal host only, so DNS rebinding passes (lines 29-31). Multicast, reserved, broadcast and benchmarking ranges classify as `Public` (lines 264-314). Private networks are allowed unless `RejectPrivateNetworks` is set (`EndpointPolicy.cs:39`). It does not reject user information in a URL |
| AntiTampering signing | `SignatureComponents.cs:105-118`: `Method\|Path\|PayloadHash\|Timestamp\|Nonce`; `HMACSigner.cs`, HMAC-SHA256 by default | The host is not signed. The client signs path and query (`Http/RequestSigningClient.cs:94`) while the verifying behavior uses the path only (`Pipeline/HMACValidationPipelineBehavior.cs:310`) |
| Outbox retry | `OutboxRetryBackoff.cs` (exponential, capped, jitter); `OutboxOptions.MaxRetryDelay`, `MaxRetryAfter` | Delivers notifications, not HTTP calls |
| Scheduling retry and dead letter | `ExponentialBackoffRetryPolicy.cs:57-62`; `SchedulerOrchestrator.cs:534-553` | No jitter; retries the scheduled message itself |
| Dead letter queue ([ADR-046](046-persistent-dead-letter-queue.md)) | `IDeadLetterStore`; `DeadLetterSourcePatterns.cs` | No webhook source |
| Secrets | `ISecretReader.GetSecretAsync(string, CancellationToken)` | No tenant parameter; [#1257](https://github.com/dlrivada/Encina/issues/1257) is open |
| Response size cap precedent | `src/Encina.Compliance.Attestation/ServiceCollectionExtensions.cs:147-149` | Applies to one configured endpoint |

No `SocketsHttpHandler` connect-time check exists for attestation or for any sender.

## Decision

### Fixed

| Question | Fixed rule | Source |
| --- | --- | --- |
| Destinations | HTTPS only; no user information in the URL; destinations that are not globally reachable are denied. Link-local, cloud metadata and unspecified addresses have no opt-out. Loopback, private and plain HTTP have only an explicit, logged opt-out | `AGENTS.md` section 3 (gates fail closed); OWASP SSRF Prevention Cheat Sheet; `EndpointPolicy` |
| Validation at send time | Every new connection checks the resolved addresses and is bound to a checked one; a dead letter replay is a new attempt. Validating only when the destination is accepted is not enough (D11 asks whether to add it) | OWASP SSRF Prevention Cheat Sheet (DNS pinning); `AGENTS.md` section 3 |
| Proxies | A proxy is never taken from the environment implicitly | `AGENTS.md` section 3: an implicit proxy disables the address check without a trace |
| Limits | Payload size, attempt duration and response reading are finite and on by default | `AGENTS.md` section 3; OWASP API Security Top 10, API4 |
| Delivery | A retried delivery survives a restart; exhaustion ends in the dead letter queue; only 2xx is success | `AGENTS.md` section 3 (background failures); [ADR-046](046-persistent-dead-letter-queue.md) |
| Tenant secrets | In a multi-tenant application, signing secrets and destinations are keyed per tenant, and a missing tenant or secret denies the send. A single-tenant application needs no tenant configuration | [SPEC-002](../../specifications/SPEC-002-eu-regulatory-readiness.md) REQ-061, DEC-009 (b), written for SPEC-002 capabilities and applied here to the sender because a secret shared by tenants lets one tenant's receiver forge another's deliveries (`AGENTS.md` section 3, fail closed) |
| Error detail | `EncinaError.Message`, exception messages and stack traces are never sent | `AGENTS.md` section 3 (the delivery is persisted, so this is plaintext storage); SPEC-002 REQ-034 |

### Open

Each Dilemma gives the options, a recommendation and when each option wins. None is chosen.

#### D1: Egress policy

| Option | Pros | Cons | Wins when |
| --- | --- | --- | --- |
| (a) Allow-list mandatory, no other mode | Smallest attack surface | A product whose tenants register any URL cannot use it | Every receiver is a known partner |
| (b) Allow-list by default, explicit and logged "any public destination" mode | Safe default, still serves open registration | Two modes to test | The library serves both kinds of application |
| (c) Any public destination by default, allow-list optional | No configuration | A forgotten setting leaves data egress open | Open tenant registration is the normal use (OWASP case 2) |

Recommendation: (b).

#### D2: Where the destination lives

| Option | Pros | Cons | Wins when |
| --- | --- | --- | --- |
| (a) Raw URL and headers per message (#160 as written) | No registry; ad hoc callbacks | A URL that carries a token is a secret stored on each row; policy changes do not reach stored rows until they run | Each message has a distinct callback |
| (b) Registered endpoint per tenant; messages store its id | One place to validate, rotate, disable and protect | A new store, on the 10 providers if persisted | Receivers are few and long-lived |

Recommendation: (b).

#### D3: Signing scheme

| Option | Pros | Cons | Wins when |
| --- | --- | --- | --- |
| (a) Standard Webhooks (`webhook-id`, `webhook-timestamp`, `webhook-signature`; HMAC-SHA256 symmetric) | Published format with receiver libraries; several signatures for rotation | A second canonical form in Encina; destination not signed, so secrets must be per endpoint | Receivers are third parties |
| (b) AntiTampering canonical form | Reuses `IRequestSigner`; Encina receivers verify it today | Receivers need Encina's format; host not signed; a stable id used as nonce makes the receiver refuse a retry | Sender and receiver are both Encina applications |
| (c) HTTP Message Signatures (RFC 9421) | IETF standard; signs authority and chosen headers | No implementation in Encina; many parameters to get wrong | A receiver requires it |
| (d) Stripe-style `timestamp.body` header | Simple; familiar to many receivers | No delivery id in the signed content, so deduplication relies on the body | Receivers already verify this shape |

Every option uses SHA-256 or stronger. Recommendation: (a). An asymmetric variant wins when receivers must not hold a key that can forge; it is not proposed now.

#### D4: Default limits

| Option | Values | Pros and cons | Wins when |
| --- | --- | --- | --- |
| (a) Tight | 20 KiB payload, 15 s per attempt | Follows the lower end of Standard Webhooks advice; large events need configuration | Payloads are notifications with ids |
| (b) Generous | 256 KiB payload, 30 s per attempt (#160 proposes 30 s) | Fewer surprises; a slow receiver holds a worker longer | Payloads carry whole documents |
| (c) Per tenant | Either default, with a tenant override under an application-wide maximum | Serves unequal tenants; more configuration to store and test | Tenants have very different receivers |

Recommendation: (a), configurable application-wide within finite bounds.

#### D5: Delivery mechanism

| Option | Pros | Cons | Wins when |
| --- | --- | --- | --- |
| (a) A delivery notification through the existing outbox | Retry, backoff, dead letter and 10 providers exist; enqueue is atomic with state | Shares the outbox retry budget and batch; one handler per delivery or a retry repeats the others; no attempt history | The first release needs delivery only |
| (b) A dedicated delivery store and processor | Per-endpoint pacing, history, disable on 410 | Schema, processor and tests on the 10 providers | Operators need delivery logs and per-receiver control |

Recommendation: (a).

#### D6: Explicit proxy support

| Option | Pros | Cons | Wins when |
| --- | --- | --- | --- |
| (a) No proxy | The sender always checks the address itself | Unusable where egress must use a proxy | Direct egress is available |
| (b) Explicit, logged proxy that enforces the address rules | Works in restricted networks; matches the egress proxy advice of Standard Webhooks | The sender cannot verify what the proxy does | An egress proxy such as smokescreen exists |

Recommendation: (b).

#### D7: How a tenant's signing secret is resolved

| Option | Pros | Cons | Wins when |
| --- | --- | --- | --- |
| (a) `ISecretReader` with names built from tenant and endpoint | Reuses the secret providers | Naming convention carries the isolation; one value per name, so rotation needs a second name | Secrets already live in a vault, few endpoints |
| (b) A webhook secret provider taking tenant and endpoint, returning all active secrets | Isolation and rotation in the contract; can wrap (a) | One more abstraction | The application owns endpoint secrets |
| (c) Encrypted field in the endpoint store | Self-service registration works with no vault writes | Needs key management and D2 (b) | Tenants register endpoints at runtime |

Recommendation: (b), with an implementation over `ISecretReader`. Align with #1257.

#### D8: Failure detail in the payload

| Option | Pros | Cons | Wins when |
| --- | --- | --- | --- |
| (a) Error code only | Leaks nothing internal | Receivers must map codes | Receivers are third parties |
| (b) Code and exception type | Easier diagnosis | Exposes internal type names | Receivers are the same team |
| (c) Code and a text the application writes for receivers | Readable alerts | The application can put personal data in it | Alerts go to people (chat channels) |

Recommendation: (a).

#### D9: Is signing mandatory

No binding rule requires outbound signing; Standard Webhooks recommends it, and #202 rejects unsigned webhooks for the receiver only.

| Option | Pros | Cons | Wins when |
| --- | --- | --- | --- |
| (a) Always signed | No unsigned traffic by mistake | A receiver that cannot verify still needs a secret | Encina controls the contract |
| (b) Signed by default, explicit logged opt-out per destination | Serves chat and alert receivers that authenticate by URL token | An opt-out can spread | Such receivers are targets (#160 use cases) |
| (c) Signing opt-in | Least configuration | Spoofable deliveries by default | Every receiver authenticates another way |

Recommendation: (b).

#### D10: Redirects

| Option | Pros | Cons | Wins when |
| --- | --- | --- | --- |
| (a) Never follow; 3xx is a failed delivery | Advised by the OWASP SSRF Prevention Cheat Sheet and Standard Webhooks | A moved receiver must update its URL | Receivers can update registrations |
| (b) Follow, re-applying policy, address checks and signature on every hop | Tolerates moved receivers | Own redirect loop to write and test; payload reaches a destination nobody registered | Receivers redirect and cannot change it |

Recommendation: (a).

#### D11: Also validate when the destination is accepted

| Option | Pros | Cons | Wins when |
| --- | --- | --- | --- |
| (a) At send time only | One gate, one code path | A forbidden destination is stored and fails later | Destinations are set by operators |
| (b) At acceptance (static) and at send | The caller gets a `Left` at once; bad values are never stored | Two places to keep consistent | Users or tenants supply destinations |

Recommendation: (b).

## Consequences

- A string URL handed to a default `HttpClient` follows redirects, resolves DNS unchecked and may use an environment proxy, so #202 and #160 need these rules before a plan.
- The fixed rules need a connect-time check that does not exist yet; `EndpointValidator.ClassifyAddress` is public and is the place to start, with a stricter rule for caller-supplied destinations.
- Some internal receivers need an explicit opt-out.
- Accepting this ADR requires D1 to D11 to be decided and recorded here.

## Date

2026-12-14
