---
title: "ADR-065: Security Boundary of Outbound Webhooks"
layout: default
parent: ADRs
grand_parent: Architecture
---

# ADR-065: Security Boundary of Outbound Webhooks (Proposed)

This record is for contributors who plan the webhook sender ([#202](https://github.com/dlrivada/Encina/issues/202)) or scheduled message notifications ([#160](https://github.com/dlrivada/Encina/issues/160)), and for the maintainer who decides the open choices. It records why the sender needs a boundary of its own, what is already fixed by existing rules, and which choices are still open. The testable requirements (OWH-R ids) are in [outbound webhook requirements](../outbound-webhook-requirements.md).

## Status

**Proposed**. Written for spike [#3389](https://github.com/dlrivada/Encina/issues/3389). The fixed parts have only one option that complies with the cited rules; the further rules under "Proposed by this record" are its own and bind only if it is accepted; the Dilemmas D1 to D18 are not decided. Encina is pre-1.0: no outbound webhook API exists in `src/`. Inbound ingestion, its home and caller identity belong to [#3388](https://github.com/dlrivada/Encina/issues/3388) and are out of scope.

## Context

Issue #202 proposes `SendAsync(string webhookUrl, ...)`, and #160 proposes to store a URL and headers on each scheduled message and to send a payload with `ErrorMessage`. In both, data chosen outside the process decides where the server connects. That is server-side request forgery (SSRF), described for webhooks in the [OWASP SSRF Prevention Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Server_Side_Request_Forgery_Prevention_Cheat_Sheet.html) and in the [Standard Webhooks specification](https://github.com/standard-webhooks/standard-webhooks/blob/main/spec/standard-webhooks.md).

What the code has today:

| Piece | Evidence | What it does not cover |
| --- | --- | --- |
| `EndpointValidator`, `EndpointPolicy` ([#852](https://github.com/dlrivada/Encina/issues/852), PR [#1586](https://github.com/dlrivada/Encina/pull/1586)) | `src/Encina/Validation/EndpointValidator.cs`: scheme, loopback, link-local, metadata, unspecified, private, CGNAT, IPv4 embedded in IPv6 | It sees the literal host only, so DNS rebinding passes (lines 29-31). Multicast, reserved, broadcast and benchmarking ranges classify as `Public` (lines 264-314). Private networks are allowed unless `RejectPrivateNetworks` is set (`EndpointPolicy.cs:39`). It does not reject user information in a URL |
| AntiTampering signing | `SignatureComponents.cs:105-118`: `Method\|Path\|PayloadHash\|Timestamp\|Nonce`; `HMACSigner.cs`, HMAC-SHA256 by default | The host is not signed. The client signs path and query (`Http/RequestSigningClient.cs:94`) while the verifying behavior uses the path only (`Pipeline/HMACValidationPipelineBehavior.cs:310`) |
| Outbox retry | `OutboxRetryBackoff.cs` (exponential, capped, jitter); `OutboxOptions.MaxRetryDelay`, `MaxRetryAfter` | Delivers notifications, not HTTP calls |
| Scheduling retry and dead letter | `ExponentialBackoffRetryPolicy.cs:57-62`; `SchedulerOrchestrator.cs:534-553` | No jitter; retries the scheduled message itself |
| Dead letter queue ([ADR-046](046-persistent-dead-letter-queue.md)) | `IDeadLetterStore`; `DeadLetterSourcePatterns.cs` | No webhook source; replay under the stored tenant is open in [#2013](https://github.com/dlrivada/Encina/issues/2013) |
| Secrets | `ISecretReader.GetSecretAsync(string, CancellationToken)` | No tenant parameter; [#1257](https://github.com/dlrivada/Encina/issues/1257) is open |
| Response size cap precedent | `src/Encina.Compliance.Attestation/ServiceCollectionExtensions.cs:147-149` | Applies to one configured endpoint |
| Outbox dispatch | `Outbox/OutboxBatchProcessor.cs:121-128` publishes a batch one message at a time | A slow handler delays every message behind it, for all tenants |
| NAT64 and metadata classification | `EndpointValidator.cs:319-351` knows the `64:ff9b::/96` prefix only; `:304` names one IPv6 metadata address | Other NAT64 prefixes classify as `Public` or `Private`; other IPv6 metadata addresses in `fc00::/7` classify as `Private` |

No `SocketsHttpHandler` connect-time check exists for attestation or for any sender.

## Decision

### Fixed

| Question | Fixed rule | Source |
| --- | --- | --- |
| Public destinations (OWH-R02) | By default only globally reachable addresses are reached (D12 asks whether any exception exists) | [AGENTS.md](../../../AGENTS.md) section 3 (gates fail closed); OWASP SSRF Prevention Cheat Sheet (public-address verification of webhook targets) |
| Never unlocked (OWH-R04) | Link-local, cloud metadata and unspecified addresses have no opt-out | `EndpointPolicy` remarks ([#852](https://github.com/dlrivada/Encina/issues/852)) |
| Connect-time check (OWH-R05, R11) | The client connects only to addresses that were checked, on every new connection | OWASP SSRF Prevention Cheat Sheet (domain allow-lists do not stop DNS rebinding) |
| Failures (OWH-R18) | A failed delivery is never reported as success | `AGENTS.md` section 3 (background errors are never swallowed) |
| Secret-bearing types (OWH-R24) | `[JsonIgnore]` and a `ToString()` override | `AGENTS.md` section 3 |
| Error message (OWH-R25, R27) | `EncinaError.Message` never reaches logs, activity tags, health results or plaintext storage | `AGENTS.md` section 3 |
| Missing tenant or secret (OWH-R10, R23) | A missing tenant (where tenancy applies, D18) or signing secret, or a failed secret lookup or decryption, denies the send; a delivery that must be signed is never sent unsigned or signed with another key | `AGENTS.md` section 3 (a gate denies when context is missing or a lookup fails; the only opt-out is explicit and logged) |
| Time (OWH-R19) | Retry timing is taken from `TimeProvider` | `AGENTS.md` section 3 |

### Proposed by this record

The following are the record's own proposal, to be accepted or changed with it. Where a row extends an existing rule, the row says so; the part that an existing rule already requires is in the Fixed table.

| Rule | Reason |
| --- | --- |
| `https` without user information by default (OWH-R01) | Credentials and payloads cross public networks |
| Only the operator, through application configuration, can relax a destination rule or add allow-list entries; never a message, a send option or tenant data (OWH-R04, R09) | An opt-out that the untrusted party sets is no gate |
| IPv6 forms that carry an IPv4 address are judged by it (OWH-R03) | Otherwise a forbidden address passes in another notation |
| No redirect is followed unchecked (OWH-R07) | A redirect is a new destination that nobody checked |
| No HTTP/3, and no shared pool across different exceptions (OWH-R06) | Either would bypass the connect-time check |
| The receiver contract is documented (OWH-R13) | Replay and timing defences live in the receiver |
| Caller headers cannot set protected headers (OWH-R15) | Header injection would forge the signature or the framing |
| Capped backoff with jitter that honours `Retry-After` (OWH-R19) | Retries must not flood a receiver |
| A failed webhook does not fail the business message, and the trigger is recorded atomically (OWH-R21); delivery is at least once (OWH-R22) | A third party must not decide the outcome of a business operation |
| Ports and the sender's own addresses are restricted as D16 decides (OWH-R31) | Delivery status must not expose local services or open ports |
| Stored deliveries and dead letters have a finite default retention and are reachable by erasure and legal hold, extending [SPEC-002](../../specifications/SPEC-002-eu-regulatory-readiness.md) REQ-001 to REQ-004 to the sender's stores (OWH-R32) | Payloads can carry personal data, and a delivery history would otherwise keep it indefinitely |
| Denials, opt-outs, destination changes and outcomes are audited (OWH-R33) | A relaxed or refused destination must be traceable |
| A circuit breaker per tenant and destination; a per-host one counts only connection failures (OWH-R34) | A receiver that keeps failing must not consume attempts and workers, and one tenant's failing URL must not stop another tenant on a shared host |
| One forbidden address in a DNS answer denies the whole name (OWH-R05) | DNS64 synthesizes a public-looking `AAAA` from a private `A` record; filtering would connect to it |
| The environment proxy is never used (OWH-R08) | An implicit proxy moves the address check out of the sender without a trace |
| Finite size, time and response limits by default (OWH-R16, R17) | Bounds resource use; see [OWASP API4](https://owasp.org/API-Security/editions/2023/en/0xa4-unrestricted-resource-consumption/) |
| Retries survive a restart and end in the dead letter queue ([ADR-046](046-persistent-dead-letter-queue.md)); only 2xx is success (OWH-R18, R20) | Standard Webhooks treats every other status as a failure |
| The delivery id is inside the signed content (OWH-R12) | Receivers deduplicate by it, so an unsigned id allows replay under a new id |
| A delivery for one destination or tenant is never accepted as another's, and no receiver can forge one that another destination accepts (OWH-R14, D13) | A shared symmetric key allows exactly that |
| Tenant and destination rules of [SPEC-002](../../specifications/SPEC-002-eu-regulatory-readiness.md) REQ-061 and DEC-009 (b) apply to the sender; the tenant travels with the delivery (OWH-R23; single-tenant mode is D18) | REQ-061 is written for SPEC-002 capabilities |
| Payloads carry no `EncinaError.Message`, exception message or stack trace (OWH-R26) | They carry internal and personal data to a third party |
| URLs and caller headers are not stored in plaintext (OWH-R27) | A token in a path, query or header is a credential |
| Per-tenant and per-destination limits, and no slow receiver delays other traffic (OWH-R28, R29) | A tarpit receiver stalls a shared sequential loop, and retries can flood a third party |
| A policy change takes effect on the next attempt, pooled connections included (OWH-R30) | A pooled connection skips the connect-time check |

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
| (a) Raw URL and headers per message (#160 as written) | No registry; ad hoc callbacks | Each row needs encryption at rest; no endpoint identity to key a secret on, so D13 (a) needs a key provisioned per URL | Each message has a distinct callback |
| (b) Registered endpoint per tenant; messages store its id | One place to validate, rotate, disable and protect | A new store, on the 10 providers if persisted | Receivers are few and long-lived |

Recommendation: (b).

#### D3: Signing scheme

| Option | Pros | Cons | Wins when |
| --- | --- | --- | --- |
| (a) Standard Webhooks (`webhook-id`, `webhook-timestamp`, `webhook-signature`; HMAC-SHA256 symmetric) | Published format with receiver libraries; several signatures for rotation | A second canonical form in Encina; destination not signed in the symmetric form (see D13) | Receivers are third parties |
| (b) AntiTampering canonical form | Reuses `IRequestSigner`; Encina receivers verify it today | Receivers need Encina's format; host not signed; a stable id used as nonce makes the receiver refuse a retry | Sender and receiver are both Encina applications |
| (c) HTTP Message Signatures ([RFC 9421](https://www.rfc-editor.org/rfc/rfc9421)) | IETF standard; signs authority and chosen headers | No implementation in Encina; many parameters to get wrong | A receiver requires it |
| (d) Stripe-style `timestamp.body` header, with the delivery id as a body field | Simple; familiar to many receivers | Meets OWH-R12 only if the payload always carries the id | Receivers already verify this shape |

Every option uses SHA-256 or stronger. Recommendation: (a). An asymmetric variant wins when receivers must not hold a key that can forge; it is offered as D13 (b).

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
| (a) A delivery notification through the existing outbox | Retry, backoff, dead letter and 10 providers exist; enqueue is atomic with state | The batch is sequential, so it cannot meet OWH-R29 without an outbox change; shares the retry budget; one handler per delivery or a retry repeats the others; no attempt history; retention, erasure and legal hold (OWH-R32) must be built for the outbox and dead letter rows that hold payload copies | Receivers are few and trusted, and the outbox gains isolation |
| (b) A dedicated delivery store and processor | Isolation, per-endpoint pacing, history, disable on 410 | Schema, processor and tests on the 10 providers; retention, erasure and legal hold (OWH-R32) must be built for the new store, whose history holds payload copies | Tenants register receivers; operators need delivery logs |

Recommendation: (b), because of OWH-R28 and R29.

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

#### D12: Exceptions for loopback, private and plain HTTP

Under every option the default denies them and metadata stays unreachable.

| Option | Pros | Cons | Wins when |
| --- | --- | --- | --- |
| (a) No exception | Nothing to misconfigure | Internal and local development receivers are impossible | Tenants register receivers freely |
| (b) Operator exception per pair of host and address range, logged | Reaches only the named hosts at the named addresses. A host-only exception would let whoever controls the name's DNS point it at any private address | Configuration to maintain | Some receivers are internal |
| (c) Operator exception for the whole application, logged | One switch, as in `EndpointPolicy` | Opens every destination at once | Development, or a closed network |

Recommendation: (b).

#### D13: How signing keys separate destinations

| Option | Pros | Cons | Wins when |
| --- | --- | --- | --- |
| (a) One symmetric key per tenant and destination | Works with every D3 option | Many keys to provision and rotate | Receivers expect a shared secret |
| (b) Asymmetric key with the destination id inside the signed content | One key pair for many destinations; receivers cannot forge | Needs a D3 form that supports it (Standard Webhooks asymmetric, RFC 9421) | Many destinations, capable receivers |

Recommendation: (a).

#### D14: How network-specific NAT64 prefixes are known

The well-known and local-use (`64:ff9b:1::/48`, [RFC 8215](https://www.rfc-editor.org/rfc/rfc8215)) prefixes are covered by OWH-R02 and R03. Other prefixes ([RFC 6052](https://www.rfc-editor.org/rfc/rfc6052)) cannot be recognized from the address.

| Option | Pros | Cons | Wins when |
| --- | --- | --- | --- |
| (a) Operator configures the prefix; an unset prefix is logged at start-up | Explicit, testable | A forgotten setting leaves addresses under the prefix unchecked, literal ones and an `AAAA` record that an attacker publishes under the operator's prefix with no `A` record | The network team knows the prefix |
| (b) Discovery ([RFC 7050](https://www.rfc-editor.org/rfc/rfc7050)) | No setting | Trusts the resolver; discovery can fail | Platforms where the prefix changes |

Recommendation: (a).

#### D15: 6to4 and Teredo addresses

| Option | Pros | Cons | Wins when |
| --- | --- | --- | --- |
| (a) Deny both ranges | No decoding to get wrong; IANA does not mark them globally reachable as a range | Rejects the rare real receiver | Receivers use ordinary addresses |
| (b) Judge by the embedded IPv4, as `ClassifyAddress` does | Accepts them when the IPv4 is public | More paths to test | Some receiver is only reachable that way |

Recommendation: (a).

#### D16: Ports and the sender's own addresses

| Option | Pros | Cons | Wins when |
| --- | --- | --- | --- |
| (a) Port 443 and operator-listed ports only; the host's own interface addresses denied | Removes port scanning and calls back to local services | Receivers on other ports need configuration | Destinations are untrusted |
| (b) Any port; the host's own addresses denied | No port setup | Delivery status reveals open ports on public hosts | Receivers use varied ports |
| (c) No extra restriction | Nothing to build | Host services exposed on a public interface are reachable | A network firewall already covers both |

Recommendation: (a).

#### D17: What `SendAsync` does

| Option | Pros | Cons | Wins when |
| --- | --- | --- | --- |
| (a) Enqueues and returns a delivery id | Retry, dead letter and isolation apply to every send | The caller does not learn the outcome in the call; differs from #202 | Deliveries must not be lost |
| (b) One synchronous attempt, returning the result | Matches #202 | No retry or dead letter | Interactive test or ping sends |
| (c) Both, as separate members | Serves both uses | Two paths to secure and test | Both uses exist |

Recommendation: (a).

#### D18: How single-tenant mode is recognised

[SPEC-002](../../specifications/SPEC-002-eu-regulatory-readiness.md) REQ-061 says that with tenancy off a fixed default tenant applies, and its constraints (section 8) say single-tenant applications need no tenant configuration. [ADR-046](046-persistent-dead-letter-queue.md) Decision 5 infers whether tenancy is in use from the `AddEncinaTenancy` registration marker.

| Option | Pros | Cons | Wins when |
| --- | --- | --- | --- |
| (a) An explicit single-tenant setting; with neither it nor a tenancy registration, the send is denied | No gate is relaxed by an omission | One setting that SPEC-002 does not ask for (the maintainer would have to accept that a single switch is not tenant configuration); differs from ADR-046 Decision 5 | A forgotten tenancy registration must never send ungated |
| (b) Inferred from the absence of `AddEncinaTenancy` | Matches SPEC-002 and ADR-046 Decision 5; a single-tenant application configures nothing | An application that forgets to register tenancy runs without the tenant check, which has to be weighed against `AGENTS.md` section 3 | Consistency with the existing tenant gates matters most |

Recommendation: (a).

## Consequences

- A string URL handed to a default `HttpClient` follows redirects, resolves DNS unchecked and may use an environment proxy, so #202 and #160 need these rules before a plan.
- The fixed rules need a connect-time check that does not exist yet; `EndpointValidator.ClassifyAddress` is public and is the place to start, with a stricter rule for caller-supplied destinations.
- Internal receivers are reachable only if D12 allows an exception.
- The cloud metadata addresses `fd20:ce::254` (GCP) and `fd00:ec2::23` (EKS Pod Identity) come from vendor knowledge and were not verified against vendor documentation; a plan must verify the set.
- [SPEC-002](../../specifications/SPEC-002-eu-regulatory-readiness.md) REQ-036 and AC-036 cover inbound webhooks only, and no requirement or acceptance criterion covers the outbound sender, its signing secrets or its destinations. An amendment that adds them is recommended; spike #3389 does not edit the specification.
- Accepting this ADR requires D1 to D18 to be decided and recorded here.

## Date

2026-12-14
