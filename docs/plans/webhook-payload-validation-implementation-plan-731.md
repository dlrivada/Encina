# Implementation Plan: `Encina.Webhooks` ingestion core, validation of inbound webhook payloads

> **Issue**: [#731](https://github.com/dlrivada/Encina/issues/731)
> **Type**: Feature
> **Complexity**: High (8 pull requests, 1 new package, no new database store)
> **Estimated Scope**: ~1,400 lines of production code + ~2,100 lines of tests and documentation
> **Family**: aspnet-api-3 webhooks. This plan owns the inbound pieces. Typed handlers and the outbound sender ([#202](https://github.com/dlrivada/Encina/issues/202)) are not planned here; their planning waits for [#3389](https://github.com/dlrivada/Encina/issues/3389).
>
> **Amended 2026-12-16** ([#5148](https://github.com/dlrivada/Encina/issues/5148)): the replay key components are encoded, so two different triples cannot share a key.

---

## Summary

Implements the provider-neutral webhook ingestion core of SPEC-002 REQ-036 / AC-036: a bounded raw-body read, a signature verifier that is configured per source (Stripe-, Meta-, Redsys- and Google-style presets are data, not SDKs), a timestamp window read through `TimeProvider`, replay refusal through `INonceStore`, per-tenant secrets that fail closed, payload validation through `ValidationOrchestrator`, and dispatch of an `IIdempotentRequest` command through the Inbox.

- **Affected packages**: new `Encina.Webhooks`; one range added to `src/Encina/Diagnostics/EventIdRanges.cs`. It consumes `Encina.Security.AntiTampering` (`INonceStore`), `Encina.AspNetCore` (`ToProblemDetails`) and `Encina.Messaging` (Inbox).
- **Provider category**: Validation (3: FluentValidation, DataAnnotations, MiniValidator) through `IValidationProvider`, with no new provider code. Database: no new store; the Inbox round trip is proven on all 10 database providers.
- **Facts verified on `main` (`dbb991983`)**: `src/` has no webhook receiver, `IWebhookHandler` or ingestion code. `INonceStore.TryAddAsync` is documented as atomic, `InMemoryNonceStore` honours that, and `DistributedCacheNonceStore` is check-then-set ([#3432](https://github.com/dlrivada/Encina/issues/3432)). The Inbox can run a handler twice on a concurrent redelivery ([#2401](https://github.com/dlrivada/Encina/issues/2401)). `ValidationOrchestrator` is registered only by the three validation packages (singleton in DataAnnotations and MiniValidator, scoped in FluentValidation). `ErrorCategory` has no "payload too large" value.
- **Gate**: the home of the core and the caller identity are the two Dilemmas of [#3388](https://github.com/dlrivada/Encina/issues/3388). This plan records recommendations only; no code starts until the maintainer answers them.

---

## Design Choices

<details>
<summary><strong>1. Home of the ingestion core and ownership across #731, #734 and #202</strong></summary>

**Class:** Dilemma (recommended, pending the maintainer; [#3388](https://github.com/dlrivada/Encina/issues/3388) D1)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) New `Encina.Webhooks` package that references `Encina.AspNetCore`; #731 builds the inbound core, #734 closes with its inbox pull request, #202 can later add handlers and the sender** | One owner for the webhook boundary; applications that receive no webhooks get no webhook code or AntiTampering reference | A package the original #731 body does not name; it still needs the ASP.NET Core stack |
| **B) Inbound core inside `Encina.AspNetCore`; `Encina.Webhooks` (#202) only for handlers and the sender** | No new package for the v0.14.0 gate; matches the #731 body ("Integrate with `Encina.AspNetCore`") | Every ASP.NET Core user gets the AntiTampering reference; the contract is split between two packages |
| **C) Verification core with no ASP.NET Core reference plus an ASP.NET Core adapter** | The verifier can be reused by the AWS Lambda and Azure Functions adapters without the ASP.NET Core endpoint code | Two packages now for hosts nobody has asked to support |

### Chosen Option: **A, new `Encina.Webhooks`** (recommended, pending the maintainer)

### Rationale

- A wins when webhooks are an opt-in capability (`AGENTS.md` section 1, pay-for-what-you-use); B wins if the v0.14.0 gate must not create a package; C wins if serverless receivers are a 1.0 need.
- Under B the file paths below move to `src/Encina.AspNetCore/Webhooks/`; the phases keep their content.
- Ownership under A: this plan owns signature, timestamp, replay, secrets, event id, inbox key, provider presets and the HTTP answer (the whole AC-036). Whatever #202 later adds consumes these pieces.

</details>

<details>
<summary><strong>2. How a vendor scheme is expressed</strong></summary>

**Class:** Settled
**Settled by:** SPEC-002 REQ-036 ("a configurable signature verifier (header, prefix, hex or Base64, canonical form such as `timestamp.body`, tolerance, several active secrets)") and SPEC-002 DEC-016 (vendor presets are configuration, not SDK dependencies).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) One `WebhookSignatureScheme` record (signature location, prefix, encoding, hash, canonical form, timestamp source, key derivation, comparison mode) and one verifier** | A new vendor needs configuration only (AC-036) | The record has to cover the unusual cases |
| **B) A verifier class per vendor** | Each class is small | A vendor not shipped needs code; contradicts "by configuration alone" |

### Chosen Option: **A, one declarative scheme and one verifier**

### Rationale

- Two unusual cases the record must carry: the Redsys signed-redirect scheme takes its signature from a form field and derives a per-order key from the merchant key, and the Google calendar push scheme sends a shared token (no body signature) in a header. Both must be checked against the vendor documentation when the preset is written.
- The comparison is always constant-time (`CryptographicOperations.FixedTimeEquals`), including the shared-token mode.

</details>

<details>
<summary><strong>3. Which HMAC algorithms the verifier supports (#202 D2)</strong></summary>

**Class:** Dilemma (recommended, pending the maintainer)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) HMAC-SHA256 and HMAC-SHA512 only** | No weak primitive in a security component; covers the four presets of SPEC-002 DEC-016 | A vendor that signs only with HMAC-SHA1 cannot be received |
| **B) Also HMAC-SHA1, behind an explicit per-source opt-in that is logged** | Such a vendor can be received by configuration | Ships a weak primitive that users can select |

### Chosen Option: **A, SHA-256 and SHA-512 only** (recommended, pending the maintainer)

### Rationale

- B wins when the reference application must receive from a SHA-1-only vendor; no such vendor is named in SPEC-002 section 4.3 or DEC-016. A wins otherwise.

</details>

<details>
<summary><strong>4. Order of the ingestion steps and failure behaviour</strong></summary>

**Class:** Settled
**Settled by:** SPEC-002 AC-036 (a body over the size limit is rejected before the signature is computed), [#3434](https://github.com/dlrivada/Encina/issues/3434) (verify before any nonce is stored), `AGENTS.md` section 3 (gates fail closed).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Size, raw body, signature, timestamp window, event key, replay check, parse, validate, dispatch; each step returns a `Left` that stops** | Untrusted input is not parsed (except the declared bounded read below) or stored before it is authenticated | The body is buffered (bounded) before verification |
| **B) Parse first, then verify** | Parse errors reported first | Parses unauthenticated input and can store state for it |

### Chosen Option: **A, authenticate before anything else**

### Rationale

- **The one declared exception**: a scheme whose key derivation needs a value from the request (the Redsys signed-redirect scheme, whose per-order key needs the order number inside the Base64 parameter field) may do a bounded decode before verification. It runs after the size limit, reads only the fields the scheme declares (parameter field, signature field, derivation field), uses the value only to derive the key, and stores, logs and dispatches nothing. AC-036 requires Redsys-style verification, so this read cannot be avoided; the derivation is confirmed against vendor documentation before the preset ships. The exception never selects a tenant, secret or source.
- The event key is read only from content that has been verified (choice 14).
- `Content-Length` above `MaxBodyBytes` (default 1 MiB, 1,048,576 bytes, per the #731 issue sample) is refused without reading; a chunked body is read through a counting buffer that stops at the limit.
- No signature configured for a source, no secret, no tenant when `MultiTenancyMarker` is registered, or a lookup failure: deny. The only opt-out is `DisablePayloadValidation` (see choice 8), explicit and logged.
- The timestamp window is symmetric around `TimeProvider.GetUtcNow()`, default 5 minutes. A scheme without a timestamp (Meta, GitHub) has no window and relies on replay refusal. A shared-token scheme (Google) has no signed replay protection at all (choice 16).

</details>

<details>
<summary><strong>5. Where webhook secrets come from</strong></summary>

**Class:** Dilemma (recommended, pending the maintainer)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `IWebhookSecretResolver` returning the active secrets of a source and tenant, with a default over options for single-tenant hosts; a later adapter to the reference-based resolver of [#1257](https://github.com/dlrivada/Encina/issues/1257)** | Usable before #1257 ships; rotation (several active secrets) is part of the contract | A second secret contract until the adapter exists |
| **B) Wait for `ITenantConfigurationResolver<TConfig>` of the #1257 plan** | One contract | Blocks the v0.14.0 gate on a v0.18.0 issue whose own design is still pending |

### Chosen Option: **A, own resolver, fail closed** (recommended, pending the maintainer)

### Rationale

- A wins because AC-036 is a v0.14.0 gate; B wins if the maintainer moves the gate after #1257.
- Under both options, and settled by `AGENTS.md` section 3 and SPEC-002 REQ-061: the secret property is `[JsonIgnore]`, the options class overrides `ToString()`, a missing tenant secret returns `Left` (never another tenant's), and the options default is refused at startup when `MultiTenancyMarker` is registered.

</details>

<details>
<summary><strong>6. Identity of the caller (#3388 D2)</strong></summary>

**Class:** Dilemma (recommended, pending the maintainer; [#3388](https://github.com/dlrivada/Encina/issues/3388))

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A declared service identity per source: `IRequestContextScopeFactory.RunAsServiceAsync` with `IdentityScopeOptions(TenantId, AllowOverInbound: true)` after verification** | Authorization and ABAC stay active; tenant scoping works | One service identity to declare per source; the idempotency key through the scope is unproven ([#3390](https://github.com/dlrivada/Encina/issues/3390)) |
| **B) The command carries `[AllowAnonymous]` and only the signature authenticates** | No identity setup | Switches off authorization and ABAC for that command; no caller in the audit trail |
| **C) A dedicated webhook identity kind** | Webhook callers distinguishable from jobs | New concept in the identity model (#1705) |

### Chosen Option: **A, declared service identity per source** (recommended, pending the maintainer)

### Rationale

- A wins when handlers need authorization or tenant-scoped data; B when handlers only record events; C when an auditor must tell webhooks from jobs.
- Under A an unknown or undeclared service identity refuses the delivery (the factory returns `Left`).

</details>

<details>
<summary><strong>7. How the tenant of an anonymous vendor request is resolved</strong></summary>

**Class:** Dilemma (recommended, pending the maintainer)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A tenant segment in the route; the tenant's own secret must verify the signature** | The claim is authenticated by the secret before anything else; one registration per source | The vendor must be configured with a URL per tenant |
| **B) One route per tenant declared at startup** | No tenant text from the caller | Tenants added at run time need a restart |

### Chosen Option: **A, route segment verified by the tenant secret** (recommended, pending the maintainer)

### Rationale

- A wins for run-time tenants; B for a fixed tenant list.
- Reading the tenant from the unverified payload is not an option: choice 4 forbids parsing unauthenticated input beyond a scheme's key derivation, and the tenant selects whose key is used.
- **No tenant oracle.** For a tenant taken from the route, any failure to obtain that tenant's secret (unknown tenant, no secret, resolver `Left`) runs the same verifier against a random throw-away secret and returns the error that verifier returns for that very request: `webhooks.signature_missing` with no signature, `webhooks.malformed_request` for an undecodable one, `webhooks.signature_invalid` otherwise, with the same status and body a known tenant would give. The result is forced to `Left`; success is impossible on this path. The same code runs for known and unknown tenants, so the work done is similar (not a timing guarantee). The real cause is logged internally at Error by code (`webhooks.secret_unavailable`), so a broken secret store is visible; the vendor retries a non-2xx answer. The window check runs only after a signature matches (choice 4), so a stale timestamp is reported only to a caller who holds a valid secret.

</details>

<details>
<summary><strong>8. Payload validation</strong></summary>

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 (validation uses the orchestrator pattern; gates fail closed, the only opt-out is explicit and logged) and section 5 (validation category: all 3 providers).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Deserialize into `TPayload`, then `ValidationOrchestrator.ValidateAsync<TPayload, Unit>`; startup fails when no orchestrator is registered unless `DisablePayloadValidation` is set** | The three providers work unchanged; no silent skip | One opt-out to document |
| **B) A webhook-only `IWebhookPayloadValidator<TPayload>`** | Webhook-specific hooks | A second validation abstraction, against `AGENTS.md` section 3 |

### Chosen Option: **A, the orchestrator**

### Rationale

- Schema conformance is strict deserialization (unknown JSON is allowed by default because vendors add fields; required members are enforced) plus the provider's rules.
- The orchestrator error message can echo payload values: it is never logged and never returned outside what `ToProblemDetails` allows in Development.

</details>

<details>
<summary><strong>9. When a nonce or event id is recorded in <code>INonceStore</code></strong></summary>

**Class:** Dilemma (recommended, pending the maintainer)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Check with `ExistsAsync` after verification; record with `TryAddAsync` only after the dispatch returns `Right`** | A failed delivery can be retried by the vendor even when the retry is byte-identical (schemes without a timestamp) | Two concurrent replays both pass the check; only the Inbox claim of #2401 stops the second |
| **B) Record with `TryAddAsync` right after verification** | One atomic refusal for concurrent replays (with an atomic store) | A failed delivery retried with identical bytes is refused, so the event is lost; an identical redelivery arriving while the first is still running is refused by the nonce store before the Inbox, so the AC-036 in-progress answer cannot be produced |
| **C) Record at verification and remove on failure** | Both properties | `INonceStore` has no remove; changing it changes every implementation |

### Chosen Option: **A, record after success** (recommended, pending the maintainer)

### Rationale

- A wins for schemes whose retries are identical (Meta, GitHub); B wins for timestamped schemes, where every retry carries a new signature; C wins if the maintainer accepts a new `INonceStore` member.
- Keys are namespaced `webhook:{source}:{tenant}:{value}`, each component encoded so that a `:` inside one cannot shift a boundary, so sources and tenants never collide; `value` is defined by choice 14 and its lifetime by choice 15. Multi-instance hosts need the distributed store and its atomicity fix ([#3432](https://github.com/dlrivada/Encina/issues/3432)).

</details>

<details>
<summary><strong>10. Answer to a duplicate of an already processed event</strong></summary>

**Class:** Dilemma (recommended, pending the maintainer)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) 200 with no dispatch (acknowledge)** | The vendor stops retrying; matches the #734 acceptance item | A replayed request is not visible as an error to its sender |
| **B) 409 Conflict** | A replay is visibly refused; matches the AC-036 wording "refused" | Vendors that treat non-2xx as failure keep retrying and may disable the endpoint |
| **C) Configurable per source, default 200** | Both | One more option |

### Chosen Option: **C, configurable, default 200** (recommended, pending the maintainer)

### Rationale

- The event is not processed again under any option; the question is only the answer. A duplicate that is still in progress is a different case: SPEC-002 AC-036 asks for a configured 200 or 409, default 409 (ADR-062 `Conflict`).

</details>

<details>
<summary><strong>11. Status of an oversized body</strong></summary>

**Class:** Dilemma (recommended, pending the maintainer)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) The endpoint writes 413 where it detects the limit, with an `InvalidRequest` error (`ToProblemDetails` `statusCode` argument)** | Correct HTTP semantics; no change to ADR-062 | One status that does not come from the category table |
| **B) Add a `PayloadTooLarge` category to `ErrorCategory`** | All statuses come from one table | Changes core, every protocol table and their property tests |

### Chosen Option: **A, explicit 413 at the point of detection** (recommended, pending the maintainer)

### Rationale

- No error code is parsed, so ADR-062 is respected. B wins if a second host needs the same status.
- Every other status comes from the category: `Unauthenticated` (401, `WWW-Authenticate`) for a missing or bad signature, a stale timestamp, and a route tenant whose secret cannot be obtained (choice 7), `Validation` and `InvalidRequest` (400), `Internal` (500) for a missing configured secret of a source with no route tenant (ADR-062 R1: a configuration lookup).

</details>

<details>
<summary><strong>12. Fast acknowledgement</strong></summary>

**Class:** Dilemma (recommended, pending the maintainer)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Dispatch synchronously through the Inbox; slow work is moved out of the handler by publishing through the Outbox (documented pattern)** | No new moving part; the in-progress outcome of #3440 applies directly | Fast only if the handler is written that way |
| **B) Persist the delivery as a scheduled or outbox message, answer 200, process in the background** | The core guarantees a fast answer | Needs a background processor and a duplicate check at accept time; the vendor never learns of a processing failure |
| **C) Per-source mode offering both** | Covers both | Two paths to test and document |

### Chosen Option: **A, synchronous with a documented hand-off** (recommended, pending the maintainer)

### Rationale

- A wins for the reference scenario (the handler records and publishes); B wins for vendors with very short timeouts and slow handlers; C when both exist. SPEC-002 REQ-036 lists "fast acknowledgement": under A the guide must state that it is the handler's responsibility, and the maintainer may judge that B or C is needed to claim it.

</details>

<details>
<summary><strong>13. Modules the receiver requires</strong></summary>

**Class:** Settled
**Settled by:** `AGENTS.md` section 3 and ADR-050 (a module may require others only from its closed list, enforced by startup validation; an in-memory default never satisfies a requirement outside Development).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Require Inbox, a validation provider (unless opted out) and a nonce store; add the row to ADR-050; startup validation, with an in-memory nonce store accepted only in Development** | The guarantees are real; misconfiguration fails at startup | An ADR amendment and a distributed cache for production |
| **B) Run without them and skip the step** | Simple setup | Idempotency or replay protection silently absent, against fail closed |

### Chosen Option: **A, declared requirements with startup validation**

### Rationale

- The Inbox row of ADR-050 already requires Transactions; the webhook row inherits it through the Inbox.

</details>

<details>
<summary><strong>14. What the replay key and the inbox key derive from</strong></summary>

**Class:** Settled
**Settled by:** SPEC-002 AC-036 (a replayed nonce or a seen event id is refused) and `AGENTS.md` section 3 (gates fail closed): a key the sender can change without breaking the signature refuses nothing, so an unsigned value cannot be the key.

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) For signed schemes, keys derive from verified content only: the nonce is a hash of the signed bytes; the event key is an event id read from the verified content (JSON pointer into the body, or a header that the scheme's canonical form signs) or, when the source declares it, the hash of the signed body** | A captured delivery cannot be made new by editing a header | Sources must declare where the event key comes from |
| **B) Event id from any header** | Matches how some vendors document delivery ids | A captured body and signature replayed with a new header value runs the handler again |

### Chosen Option: **A, verified content only**

### Rationale

- An unsigned header id (for example a GitHub-style delivery id) may be added to the telemetry or used as an extra key, never as the only one.
- Each source declares its event key (a pointer, a signed header, or the signed-body hash); startup fails when none is declared, and a delivery without the declared event id is refused (`webhooks.malformed_request`).
- For signed schemes the nonce value is the SHA-256 of the signed bytes; the inbox key is the SHA-256 of source, tenant and event key. A timestamped vendor retry therefore has a new nonce and the same event key.
- Shared-token schemes sign nothing, so this choice cannot apply to them; choice 16 governs them.

</details>

<details>
<summary><strong>15. How long replay entries live</strong></summary>

**Class:** Dilemma (recommended, pending the maintainer)

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) `ReplayRetention` per source, default equal to `InboxOptions.MessageRetentionPeriod` (30 days today), never below twice the tolerance** | One horizon for both defences; simple to explain | A larger nonce store than a timestamped scheme needs |
| **B) Default twice the tolerance for timestamped schemes and 30 days for schemes without a timestamp** | Small store where the window already refuses old requests | Two defaults |
| **C) A very long default (a year) for schemes without a timestamp** | Shrinks the residual window of Meta-style schemes | Large store; the Inbox entry is still purged earlier |

### Chosen Option: **A, retention equal to the Inbox retention** (recommended, pending the maintainer)

### Rationale

- A wins for a single understandable horizon; B for high-volume timestamped sources; C where vendors cannot sign a timestamp and the risk of a very late replay matters.
- The value is the `expiry` passed to `INonceStore.TryAddAsync`.
- **Residual window**: once both the nonce entry and the Inbox entry have expired, a captured request of a scheme without a timestamp is accepted again. The guide states it.

</details>

<details>
<summary><strong>16. Shared-token schemes, which sign nothing</strong></summary>

**Class:** Settled
**Settled by:** SPEC-002 DEC-016 (the Google calendar push preset ships) and `AGENTS.md` section 3 (gates fail closed; the only opt-out is explicit and logged).

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) A shared-token source starts only with an explicit, logged opt-in (`AcceptWithoutSignedReplayProtection`); each delivery is identified by its channel id and message number** | The Google preset works; the operator accepts the limit knowingly; two notifications are told apart | Replay protection against a holder of the token does not exist |
| **B) The preset enables the mode with no opt-in** | One setting less | A weaker gate switched on silently, against fail closed |

### Chosen Option: **A, explicit logged opt-in**

### Rationale

- To be confirmed against vendor documentation: Google calendar push sends an empty body, with the token, channel id and message number in headers.
- Replay protection that a forger cannot bypass is impossible here: nothing binds the headers to a signature, so whoever holds the token (for example from a captured request) can send any message number. What remains is refusal of a **verbatim** redelivery.
- Per-delivery value, used both as nonce and as event key: SHA-256 of the channel id and the message number. A content hash is never used (the signed content is empty and would be the same for every delivery). A delivery missing either header is refused.
- Without the opt-in, startup fails. The token is compared in constant time and the guide states the residual risk and that transport security and token rotation are the protection.

</details>

---

## Implementation Phases

Each phase is one pull request (at most 15 files and 1,500 lines) that builds alone; there are 8. Phases 1 to 4 need Design Choices 1, 3, 5, 6, 7, 9, 11, 12 and 15 answered; phase 5 also needs [#3437](https://github.com/dlrivada/Encina/issues/3437), [#3440](https://github.com/dlrivada/Encina/issues/3440), [#2401](https://github.com/dlrivada/Encina/issues/2401) and, for multi-instance replay refusal, [#3432](https://github.com/dlrivada/Encina/issues/3432).

### Per-file coverage targets

| File (under `src/Encina.Webhooks/`) | unit | guard | contract | property | integration | Justification |
|---|:-:|:-:|:-:|:-:|:-:|---|
| `Signatures/WebhookSignatureScheme.cs` | 100 | 60 | 0 | 50 (from phase 2a) | 0 | A record that validates its reference arguments; the signature properties build schemes |
| `Signatures/WebhookSignaturePresets.cs` | 100 | 0 | 0 | 50 (from phase 2a) | 0 | Factories take no parameters, so guard tests reach nothing to check; the signature properties build every preset |
| `Signatures/WebhookSignatureVerifier.cs` | 95 | 40 | 0 | 80 (from phase 2a) | 0 | Security logic; invariants over arbitrary bodies |
| `WebhookErrors.cs` | 100 | 0 | 0 | 0 | 0 | Factories without checked parameters; each has a test in phase 1 |
| `Secrets/OptionsWebhookSecretResolver.cs`, `Replay/WebhookReplayGuard.cs`, `Health/WebhookHealthCheck.cs` | 95 | 40 | 0 | 0 | 0 | Fail-closed branches; guards reach constructors |
| `Secrets/IWebhookSecretResolver.cs` | 0 | 0 | 0 | 0 | 0 | Interface, no coverable lines |
| `WebhookIngestionOptions.cs`, `WebhookSourceOptions.cs` | 100 | 50 | 0 | 0 | 0 | Options with validated setters |
| `Ingestion/WebhookIngestionProcessor.cs` | 95 | 35 | 40 (from phase 5) | 0 | 70 (from phase 6) | The phase 5 contract test runs the processor with the three validation providers |
| `Ingestion/WebhookRequestData.cs` | 100 | 50 | 0 | 0 | 0 | Records that validate their reference arguments |
| `Ingestion/WebhookEventIdExtractor.cs` | 95 | 50 | 0 | 0 | 0 | Verified-content extraction |
| `Ingestion/WebhookInboxKey.cs` | 100 | 50 | 0 | 100 (phase 5) | 0 | Key composition with its own property test |
| `Hosting/WebhookEndpointExtensions.cs`, `Hosting/WebhookHttpResults.cs`, `Hosting/WebhookStartupValidator.cs`, `ServiceCollectionExtensions.cs` | 90 | 30 | 0 | 0 | 60 (from phase 6) | TestServer unit tests; the phase 6 scenarios go through the endpoint and registration; no second implementation to contract-test |
| `Hosting/WebhookRejectionAuditor.cs` | 95 | 50 | 0 | 0 | 0 | Unit and guard tests in phase 5; no integration scenario registers `IOperationAuditStore`, whose providers have their own tests |
| `Diagnostics/*.cs` | 90 | 0 | 0 | 0 | 0 | Log and metric wrappers, internal |

A flag with a later phase is set to 0 in the manifest until that phase raises it; no test of that flag exists before then. Guard tests live only in `tests/Encina.GuardTests/Webhooks/`.

### Phase 1: Package, signature scheme and verifier

<details>
<summary>Tasks</summary>

Pull request 1, 15 files:

1. `src/Encina.Webhooks/Encina.Webhooks.csproj` (new; references `Encina`; `InternalsVisibleTo` for UnitTests, GuardTests, ContractTests, PropertyTests, IntegrationTests)
2. `src/Encina.Webhooks/PublicAPI.Shipped.txt`
3. `src/Encina.Webhooks/PublicAPI.Unshipped.txt`
4. `src/Encina.Webhooks/README.md`
5. `src/Encina.Webhooks/Signatures/WebhookSignatureScheme.cs`: `public sealed record WebhookSignatureScheme` plus `WebhookSignatureEncoding { Hex, Base64, Base64Url }`, `WebhookHashAlgorithm { Sha256, Sha512 }`, `WebhookSignatureMode { Hmac, SharedToken }`
6. `Signatures/WebhookSignatureVerifier.cs`: `Either<EncinaError, WebhookSignatureMatch> Verify(WebhookSignatureScheme scheme, ReadOnlySpan<byte> body, IReadOnlyDictionary<string, string> headers, IReadOnlyList<string> activeSecrets, TimeProvider timeProvider, TimeSpan tolerance)`
7. `WebhookErrors.cs`: codes `webhooks.signature_missing`, `webhooks.signature_invalid`, `webhooks.timestamp_out_of_window` (`Unauthenticated`), `webhooks.secret_unavailable` (`Internal`), `webhooks.payload_too_large`, `webhooks.malformed_request` (`InvalidRequest`), `webhooks.duplicate` (`Conflict`), each created with `EncinaErrors.Create(code, category, message)`
8. `Signatures/WebhookSignaturePresets.cs`: `Stripe()`, `Meta()`, `GoogleChannelToken()` (Redsys in phase 2)
9. `Encina.slnx`
10. `.github/coverage-manifest/Encina.Webhooks.json`
11. `tests/Encina.UnitTests/Webhooks/WebhookSignatureVerifierTests.cs` (valid, bad, stale with `FakeTimeProvider`, two active secrets, retired secret, and one test per `WebhookErrors` factory)
12. `tests/Encina.UnitTests/Encina.UnitTests.csproj`
13. `tests/Encina.GuardTests/Webhooks/WebhookSignatureGuardTests.cs`
14. `tests/Encina.GuardTests/Encina.GuardTests.csproj`
15. `changelog.d/731-webhook-signature-verification.added.md`

</details>

<details>
<summary>Prompt for AI Agents — Phase 1</summary>

```text
CONTEXT: Encina (.NET 10) has no webhook code. SPEC-002 REQ-036 asks for a configurable signature verifier.
Maintainer answers to Design Choices 1 and 3 of docs/plans/webhook-payload-validation-implementation-plan-731.md are required first.
TASK: Create the Encina.Webhooks package with the declarative signature scheme, the verifier, the error codes and
three presets, exactly the 15 files of the phase 1 task list.
KEY RULES: HMAC only in the chosen algorithms; compare with CryptographicOperations.FixedTimeEquals; time only from
TimeProvider; verification returns Either, never throws for bad input; errors use EncinaErrors.Create with an
ErrorCategory; no secret, signature or body in any message or log; nullable, XML docs, PublicAPI lines, guard tests in
Encina.GuardTests only; vendor header names and formats are checked against vendor documentation before use.
REFERENCE FILES: src/Encina/Results/EncinaErrors.cs, src/Encina/Errors/ErrorCategory.cs,
src/Encina.Security.AntiTampering/HMAC/HMACSigner.cs, .github/coverage-manifest/Encina.AspNetCore.json.
```

</details>

### Phase 2a: Redsys scheme and signature properties

<details>
<summary>Tasks</summary>

Pull request 2, 9 files:

1. `Signatures/WebhookSignatureScheme.cs` (modify: `WebhookKeyDerivation { None, RedsysPerOrder }` and the form-field signature location)
2. `Signatures/WebhookSignatureVerifier.cs` (modify: derived key and form-field signature)
3. `Signatures/WebhookSignaturePresets.cs` (modify: `Redsys()`)
4. `PublicAPI.Unshipped.txt`
5. `.github/coverage-manifest/Encina.Webhooks.json`
6. `tests/Encina.UnitTests/Webhooks/WebhookRedsysSignatureTests.cs`
7. `tests/Encina.PropertyTests/Webhooks/WebhookSignaturePropertyTests.cs` (any body and secret verifies; any flipped byte fails)
8. `tests/Encina.PropertyTests/Encina.PropertyTests.csproj`
9. `changelog.d/731-webhook-redsys-scheme.added.md`

</details>

<details>
<summary>Prompt for AI Agents — Phase 2a</summary>

```text
CONTEXT: Phase 1 shipped the scheme, verifier and three presets.
TASK: Add the Redsys key derivation, form-field signature and preset, plus the signature property tests, exactly the
9 files of the phase 2a list.
KEY RULES: check the derivation and field names against vendor documentation and use a published test vector;
constant-time comparison; nullable, XML docs, PublicAPI lines.
REFERENCE FILES: src/Encina.Webhooks/Signatures/, tests/Encina.PropertyTests.
```

</details>

### Phase 2b: Secrets, source options and replay guard

<details>
<summary>Tasks</summary>

Pull request 3, 13 files:

1. `Secrets/IWebhookSecretResolver.cs`: `ValueTask<Either<EncinaError, IReadOnlyList<string>>> ResolveAsync(string source, string? tenantId, CancellationToken cancellationToken)`
2. `Secrets/OptionsWebhookSecretResolver.cs`
3. `WebhookSourceOptions.cs`: `Name`, `Scheme`, `ActiveSecrets` (`[JsonIgnore]`), event key declaration (choice 14), `Tolerance` (default 5 minutes), `ReplayRetention` (choice 15), `MaxBodyBytes` (default 1,048,576), `CompletedDuplicateStatus`, `InProgressStatus`, `VerifyToken` (Meta-style GET challenge; `[JsonIgnore]`), `AcceptWithoutSignedReplayProtection` (choice 16, default off); overrides `ToString()` so neither the secrets nor the verify token print
4. `Replay/WebhookReplayGuard.cs` (uses `INonceStore`, namespaced keys, values per choice 14, order per choice 9)
5. `Health/WebhookHealthCheck.cs` (`IEncinaHealthCheck`: the nonce store answers a probe `ExistsAsync`; registered in phase 4)
6. `Encina.Webhooks.csproj` (reference `Encina.Security.AntiTampering`, `Encina.Messaging`)
7. `PublicAPI.Unshipped.txt`
8. `.github/coverage-manifest/Encina.Webhooks.json`
9. `tests/Encina.UnitTests/Webhooks/WebhookSecretResolverTests.cs`
10. `tests/Encina.UnitTests/Webhooks/WebhookReplayGuardTests.cs` (a changed unsigned header does not change the key of a signed scheme; two shared-token notifications with different message numbers are both accepted and a verbatim repeat is refused; two different (source, tenant, value) triples that differ only in where a `:` falls give different keys)
11. `tests/Encina.UnitTests/Webhooks/WebhookHealthCheckTests.cs`
12. `tests/Encina.GuardTests/Webhooks/WebhookSecretsGuardTests.cs` (resolver, replay guard, health check and source options)
13. `changelog.d/731-webhook-secrets-replay.added.md`

</details>

<details>
<summary>Prompt for AI Agents — Phase 2b</summary>

```text
CONTEXT: The scheme and verifier exist.
TASK: Add IWebhookSecretResolver with its options default, source options, the replay guard over
Encina.Security.AntiTampering.Abstractions.INonceStore and the health check, exactly the 13 files of the phase 2b list.
KEY RULES: fail closed (no secret or store failure means deny); secrets [JsonIgnore] and ToString override; keys
"webhook:{source}:{tenant}:{value}" (each component encoded so a ':' inside one cannot shift a boundary) with value from verified content only for signed schemes (Design Choice 14) and
from channel id and message number for shared-token schemes (Design Choice 16), never a hash of empty content; expiry from
ReplayRetention (Design Choice 15); record order as answered for Design Choice 9; ArgumentNullException on nulls.
REFERENCE FILES: src/Encina.Security.AntiTampering/Abstractions/INonceStore.cs,
src/Encina.Security.AntiTampering/Nonce/DistributedCacheNonceStore.cs,
docs/plans/multitenancy-spec002-implementation-plan-1257.md.
```

</details>

### Phase 3: Diagnostics and the ingestion processor

<details>
<summary>Tasks</summary>

Pull request 4, 15 files:

1. `src/Encina/Diagnostics/EventIdRanges.cs`: `Webhooks = (60650, 60699)`
2. `src/Encina/PublicAPI.Unshipped.txt`
3. `docs/engineering/eventid-block-registry.md` (registered table and blocks table)
4. `tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs` (`["Encina.Webhooks"]`)
5. `Diagnostics/WebhookLog.cs` (`[LoggerMessage]` 60650-60661: accepted, signature refused, stale, oversize, replay refused, secret unavailable (Error), validation failed, validation disabled, dispatch failed, in progress, rejection audit failed, source accepted without signed replay protection)
6. `Diagnostics/WebhookDiagnostics.cs` (`ActivitySource` and `Meter` named `Encina.Webhooks`; counters `encina.webhooks.deliveries` tagged `source` and `outcome`)
7. `Ingestion/WebhookRequestData.cs` (raw body, headers, form fields, route tenant)
8. `Ingestion/WebhookEventIdExtractor.cs` (header name or JSON pointer)
9. `Ingestion/WebhookIngestionProcessor.cs`: `Task<Either<EncinaError, WebhookDelivery<TPayload>>> IngestAsync<TPayload>(WebhookSourceOptions source, WebhookRequestData request, IRequestContext context, CancellationToken cancellationToken)` running size, secret, signature, window, event key, replay, parse, validate; applies the no-oracle rule of choice 7
10. `PublicAPI.Unshipped.txt`
11. `.github/coverage-manifest/Encina.Webhooks.json`
12. `tests/Encina.UnitTests/Webhooks/WebhookIngestionProcessorTests.cs` (unknown and known route tenant give identical errors with no signature header, a malformed one and a wrong one; missing event id refused; replay with a changed unsigned header refused)
13. `tests/Encina.GuardTests/Webhooks/WebhookIngestionGuardTests.cs`
14. `changelog.d/731-webhook-ingestion.added.md`
15. `src/Encina.OpenTelemetry/ServiceCollectionExtensions.cs` (add the `Encina.Webhooks` activity source and meter to the explicit lists)

`WebhookRequestData` also carries the query parameters.

</details>

<details>
<summary>Prompt for AI Agents — Phase 3</summary>

```text
CONTEXT: Verifier, secrets and replay guard exist. EventIds 60650-60699 are reserved by this plan.
TASK: Register EventIdRanges.Webhooks first, then add the log messages, diagnostics, request data, event-id extractor,
WebhookIngestionProcessor and the OpenTelemetry registration, exactly the 15 files of the phase 3 list.
KEY RULES: re-check 60650-60699 against the registry, src, docs/plans and open pull request diffs before registering;
pack ids sequentially; step order of Design Choice 4; keys only from verified content (Design Choice 14; shared-token exception, Design Choice 16); no tenant
oracle (Design Choice 7); oversize stops before the signature; validation through
ValidationOrchestrator; never log payloads, secrets, signatures or EncinaError.Message (code or ForLogging only).
REFERENCE FILES: docs/engineering/eventid-block-registry.md, src/Encina/Validation/ValidationOrchestrator.cs,
tests/Encina.UnitTests/Testing/Architecture/EncinaEventIdAllocationTests.cs.
```

</details>

### Phase 4: ASP.NET Core endpoint, identity, DI

<details>
<summary>Tasks</summary>

Pull request 5, 14 files:

1. `Hosting/WebhookEndpointExtensions.cs`: `RouteHandlerBuilder MapEncinaWebhook<TPayload, TCommand>(this IEndpointRouteBuilder endpoints, string source, string pattern, Func<WebhookDelivery<TPayload>, TCommand> toCommand) where TCommand : ICommand<Unit>, IIdempotentRequest`; reads the bounded body, runs the processor, opens the identity scope of choice 6, sets `context.WithIdempotencyKey(...)` (SHA-256 hex of source, tenant and event id, within `InboundRequestInfo.MaxIdempotencyKeyLength`) and calls `IEncina.Send(command, context, ct)`
2. `Hosting/WebhookHttpResults.cs` (success, `ToProblemDetails`, the 413 of choice 11)
3. `Hosting/WebhookStartupValidator.cs` (hosted service; fails startup when a mapped source lacks a scheme, secret resolver, `INonceStore`, Inbox, `ValidationOrchestrator` without the explicit opt-out, or the declared service identity)
4. `ServiceCollectionExtensions.cs`: `AddEncinaWebhooks(Action<WebhookIngestionOptions>)` with `TryAdd` for `TimeProvider`, `INonceStore` (in-memory default, so a distributed registration wins in any order), resolver, replay guard, processor
5. `WebhookIngestionOptions.cs`
6. `Encina.Webhooks.csproj` (reference `Encina.AspNetCore`, `Encina.Messaging`)
7. `PublicAPI.Unshipped.txt`
8. `.github/coverage-manifest/Encina.Webhooks.json`
9. `tests/Encina.UnitTests/Webhooks/WebhookEndpointTests.cs` (`Microsoft.AspNetCore.TestHost`)
10. `tests/Encina.UnitTests/Webhooks/WebhookRegistrationTests.cs` (`ValidateOnBuild` and `ValidateScopes`)
11. `tests/Encina.GuardTests/Webhooks/WebhookHostingGuardTests.cs`
12. `README.md`
13. `changelog.d/731-webhook-endpoint.added.md`
14. `docs/architecture/adr/050-modules-may-require-modules.md` (add the webhook receiver row, choice 13; `docs-writer`)

Item 3 also refuses the in-memory nonce store outside Development, a signed source that declares no event key and a shared-token source without `AcceptWithoutSignedReplayProtection` (logged when set, choice 16). Item 4 registers `WebhookHealthCheck`. Item 1 also answers a Meta-style GET verification challenge (verify token compared in constant time) and reads the query parameters a signed redirect may use; both behaviours are confirmed against vendor documentation first, so that those presets work by configuration alone.

`WebhookDelivery<TPayload>` (payload, source, tenant, event id) is declared in `Ingestion/WebhookRequestData.cs` in phase 3.

</details>

<details>
<summary>Prompt for AI Agents — Phase 4</summary>

```text
CONTEXT: The processor exists. Design Choices 6, 7, 11 and 12 are answered.
TASK: Add the endpoint mapping, HTTP results, startup validation, options and registration, exactly the 14 files of
the phase 4 list.
KEY RULES: fail closed at startup and at run time; a Left from Send is never answered with success; CancellationToken
everywhere; no body or secret in logs; DI test with ValidateOnBuild and ValidateScopes; RunAsServiceAsync needs
IdentityScopeOptions with AllowOverInbound because the context middleware binds an inbound anonymous context.
REFERENCE FILES: src/Encina.AspNetCore/ProblemDetailsExtensions.cs, src/Encina/Identity/IRequestContextScopeFactory.cs,
src/Encina.Messaging/Inbox/InboxPipelineBehavior.cs, src/Encina.AspNetCore/HttpContextInboundRequestExtensions.cs.
```

</details>

### Phase 5: In-progress and completed duplicates, validation contract (Refs #734)

<details>
<summary>Tasks</summary>

Pull request 6, 14 files. Gate: #3437, #3440, #2401 and #3432 merged (until #3432, replay refusal on multiple instances is not claimed).

1. `Hosting/WebhookHttpResults.cs` (modify: the #3440 in-progress outcome answered with the source's 200 or 409; completed duplicate per choice 10)
2. `Hosting/WebhookEndpointExtensions.cs` (modify)
3. `Ingestion/WebhookInboxKey.cs` (new: the key composition extracted from the endpoint)
4. `PublicAPI.Unshipped.txt`
5. `.github/coverage-manifest/Encina.Webhooks.json`
6. `tests/Encina.UnitTests/Webhooks/WebhookDuplicateTests.cs`
7. `tests/Encina.PropertyTests/Webhooks/WebhookInboxKeyPropertyTests.cs` (distinct triples give distinct keys; length bound)
8. `tests/Encina.ContractTests/Webhooks/WebhookPayloadValidationContractTests.cs` (runs `WebhookIngestionProcessor`: same refusals with `AddEncinaFluentValidation`, `AddDataAnnotationsValidation` and `AddMiniValidation`)
9. `tests/Encina.ContractTests/Encina.ContractTests.csproj`
10. `tests/Encina.GuardTests/Webhooks/WebhookInboxKeyGuardTests.cs`
11. `changelog.d/731-webhook-duplicates.added.md`
12. `Hosting/WebhookRejectionAuditor.cs` (new: when `IOperationAuditStore` is registered, records each refused delivery with source, tenant, outcome and error code, never body or secret; a failed write is logged by code and never turns a refusal into success)
13. `tests/Encina.UnitTests/Webhooks/WebhookRejectionAuditorTests.cs`
14. `tests/Encina.GuardTests/Webhooks/WebhookRejectionAuditorGuardTests.cs`

</details>

<details>
<summary>Prompt for AI Agents — Phase 5</summary>

```text
CONTEXT: The endpoint dispatches through the Inbox. #3437, #3440, #2401 and #3432 are merged.
TASK: Surface the in-progress and completed duplicate answers, audit refused deliveries and add the validation
contract tests, exactly the 14 files of the phase 5 list.
KEY RULES: never parse error code text to choose a status (ADR-062); use the typed outcome of #3440; the contract test
runs the three real providers.
REFERENCE FILES: docs/plans/inbox-in-progress-outcome-implementation-plan-3440.md,
src/Encina.Messaging/Inbox/InboxOrchestrator.cs, src/Encina.FluentValidation/ServiceCollectionExtensions.cs.
```

</details>

### Phase 6: Integration tests on the 10 database providers

<details>
<summary>Tasks</summary>

Pull request 7, 15 files (tests and manifest only):

1. `tests/Encina.IntegrationTests/Webhooks/WebhookInboxScenarioBase.cs` (valid, duplicate, in-flight redelivery, bad signature, stale, two tenants with one event id; reference scenario S5)
2. to 11. `tests/Encina.IntegrationTests/Webhooks/WebhookInbox{AdoSqlServer,AdoPostgreSql,AdoMySql,DapperSqlServer,DapperPostgreSql,DapperMySql,EfSqlServer,EfPostgreSql,EfMySql,MongoDb}Tests.cs` (shared `[Collection]` fixtures, `ClearAllDataAsync` in `InitializeAsync`)
12. `tests/Encina.IntegrationTests/Encina.IntegrationTests.csproj`
13. `.github/coverage-manifest/Encina.Webhooks.json` (integration targets)
14. `tests/Encina.LoadTests/Webhooks/WebhookIngestion.md` (justification: concurrency is the Inbox claim, tested under #2401 and #3418)
15. `tests/Encina.BenchmarkTests/Webhooks/WebhookIngestion.md` (justification: HMAC over a bounded body is runtime cost)

</details>

<details>
<summary>Prompt for AI Agents — Phase 6</summary>

```text
CONTEXT: Phases 1 to 5 are merged.
TASK: Add the Inbox round-trip integration tests for the 10 database providers plus the two justification files,
exactly the 15 files of the phase 6 list.
KEY RULES: [Trait("Category", "Integration")], shared collections only, no IClassFixture, no justification instead of
a database integration test, assert the handler ran exactly once.
REFERENCE FILES: docs/testing/integration-tests.md, the Collections.cs files of tests/Encina.IntegrationTests.
```

</details>

### Phase 7: Documentation

<details>
<summary>Tasks</summary>

Pull request 8, 5 files, written by `docs-writer`: `docs/features/webhooks-inbound.md` (configuration per preset, rotation, status table, no ordering guarantee, at-least-once until #2401, hand-off pattern of choice 12), `docs/architecture/adr/` new ADR (number assigned when the ADR pull request opens), `docs/INVENTORY.md`, `ROADMAP.md`, `src/Encina.Webhooks/README.md`.

</details>

<details>
<summary>Prompt for AI Agents — Phase 7</summary>

```text
CONTEXT: The ingestion core is merged.
TASK: Write the guide, the ADR recording the maintainer's answers, and update inventory, roadmap and README.
KEY RULES: English, encina-docs skill, every identifier exists in src, state provider coverage, no hand-typed figures.
REFERENCE FILES: .claude/skills/encina-docs/SKILL.md, this plan, SPEC-002 REQ-036.
```

</details>

---

## Research

### Relevant Standards & Specifications

| Source | What it requires |
|--------|------------------|
| SPEC-002 REQ-036 / AC-036 | Raw body, configurable verifier, replay through `INonceStore`, event id, inbox key, 200/409, size limit, rotation, fast acknowledgement, 4 presets, scenario S5 |
| SPEC-002 REQ-061 | Webhook secrets per tenant, fail closed |
| SPEC-002 DEC-016 | Presets: Stripe-style, Redsys-style, Meta, Google |
| ADR-062 | Error category to status; `Internal` for configuration lookups |
| RFC 9110 section 15.5.2 | 401 carries `WWW-Authenticate` |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `INonceStore`, `InMemoryNonceStore`, `AddDistributedNonceStore` | `src/Encina.Security.AntiTampering/` | Replay refusal |
| `InboxPipelineBehavior`, `IIdempotentRequest`, `IInboxStore` | `src/Encina.Messaging/Inbox/` | Idempotent dispatch |
| `ValidationOrchestrator`, `IValidationProvider` | `src/Encina/Validation/` | Payload validation |
| `ToProblemDetails`, `ErrorCategoryHttp` | `src/Encina.AspNetCore/`, `src/Encina/Errors/` | Responses |
| `IRequestContextScopeFactory`, `IdentityScopeOptions` | `src/Encina/Identity/` | Caller identity |
| `MultiTenancyMarker` | `src/Encina/Abstractions/MultiTenancyMarker.cs` | Fail closed without tenant |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Webhooks` | 60650-60699 `Webhooks` | Observability and platform area: ADR-021 lists ASP.NET Core there, and the package is an ASP.NET Core HTTP receiver (Cloud and integration covers serverless and cloud service integrations, Transports message transports). Tail-first pick (#4790 option A, maintainer decision of 2026-12-03, pull request #4803): free from 60350, with 60350-60549 claimed by merged plans, 60550-60599 by `ApiVersioning` (#4820, #4821) and 60600-60649 by `AspNetCoreWebApi` (the #190, #191 and #193 plans, #4824 to #4826), so 60650 is the next packed 50 slot. Ids 60650-60661 used. No use of 60650-60699 found in the registry, `src/`, `docs/plans` on `main`, the remote `docs/plan-*` branches or the open pull request diffs on 2026-12-03; re-check before registering |

### Estimated File Count

| Category | Files | Notes |
|----------|:-----:|-------|
| Production code | ~18 | New package |
| Core, registry, manifest, slnx, PublicAPI | ~8 | |
| Tests and justifications | ~32 | 10 of them per-provider integration classes |
| Documentation and changelog | ~10 | |

---

## Combined AI Agent Prompts

<details>
<summary>Combined prompt for all phases</summary>

```text
PROJECT CONTEXT: Encina, .NET 10, ROP (Either<EncinaError, T>), pre-1.0, no compatibility layers. Rules in AGENTS.md.
IMPLEMENTATION OVERVIEW: Package Encina.Webhooks in 8 pull requests: scheme and verifier; Redsys; secrets and replay;
diagnostics and processor; ASP.NET Core endpoint, identity and DI; duplicate outcomes; integration tests on 10
database providers; documentation. Maintainer answers to every Dilemma are required before the dependent phase.
KEY PATTERNS: fail closed; verify before parsing or storing; constant-time comparison; TimeProvider; secrets
[JsonIgnore] with ToString override; ValidationOrchestrator; Inbox through IIdempotentRequest and an explicit
idempotency key; keys only from verified content (shared-token sources: explicit opt-in, Design Choice 16); no tenant oracle; EventIds 60650-60699; no payload, secret or EncinaError.Message in logs; per-file numeric targets.
REFERENCE FILES: src/Encina.Security.AntiTampering/, src/Encina.Messaging/Inbox/, src/Encina/Validation/,
src/Encina/Identity/, src/Encina.AspNetCore/ProblemDetailsExtensions.cs.
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Inbound events are never cached; the nonce store is replay state, not a cache of results |
| 2 | OpenTelemetry | ✅ | Activity per delivery and counters, phase 3 |
| 3 | Structured Logging | ✅ | `[LoggerMessage]` 60650-60661, phase 3 |
| 4 | Health Checks | ✅ | `WebhookHealthCheck` over the nonce store, phases 2b and 4 |
| 5 | Validation | ✅ | `ValidationOrchestrator`, 3 providers, phases 3 and 5 |
| 6 | Resilience | ❌ | Inbound only; the vendor retries. Outbound delivery is not part of this plan |
| 7 | Distributed Locks | ❌ | Concurrent duplicates are the Inbox atomic claim of #2401, not a lock |
| 8 | Transactions | ✅ | Per ADR-048 the Inbox processed mark is atomic with the business effect only inside the Transaction pattern; the guide and sample use a command with `ITransactionalCommand` or `[Transaction]`, and the integration scenarios of phase 6 do the same |
| 9 | Idempotency | ✅ | Inbox with key of source, tenant and event id; nonce store replay refusal |
| 10 | Multi-Tenancy | ✅ | Per-tenant secrets and keys, fail closed |
| 11 | Module Isolation | ❌ | Sources are application configuration; the dispatched command belongs to its module and the existing module behaviors apply |
| 12 | Audit Trail | ✅ | The command runs in the pipeline under the declared identity, so existing audit behaviors record it; refused deliveries are recorded in `IOperationAuditStore` by `WebhookRejectionAuditor`, phase 5 |

---

## Prerequisites & Dependencies

| Issue | State | Effect |
|-------|-------|--------|
| [#3388](https://github.com/dlrivada/Encina/issues/3388) | open | Answers choices 1 and 6 before any code |
| [#3390](https://github.com/dlrivada/Encina/issues/3390) | open | Proves the identity scope keeps the idempotency key; before phase 4 |
| [#2401](https://github.com/dlrivada/Encina/issues/2401), [#3437](https://github.com/dlrivada/Encina/issues/3437), [#3440](https://github.com/dlrivada/Encina/issues/3440) | open | Gate phase 5; until then delivery is at-least-once |
| [#3432](https://github.com/dlrivada/Encina/issues/3432) | open | Gates phase 5: needed for multi-instance replay refusal |
| [#3389](https://github.com/dlrivada/Encina/issues/3389) | open | Outbound only; no effect on this plan, and #202 planning waits for it |
| [#3434](https://github.com/dlrivada/Encina/issues/3434) | open | Same ordering rule in the AntiTampering behaviour; not a code dependency |
| [#734](https://github.com/dlrivada/Encina/issues/734) | open | No plan of its own; phase 5 is recorded as delivering it under choice 1 option A |
| [#1257](https://github.com/dlrivada/Encina/issues/1257) | open | Later adapter for choice 5 |

---

## Next Steps

1. The maintainer answers Design Choices 1, 3, 5, 6, 7, 9, 10, 11, 12 and 15 when work starts.
2. Run #3390, then phases 1 to 4; phases 5 and 6 after the Inbox issues and #3432.
