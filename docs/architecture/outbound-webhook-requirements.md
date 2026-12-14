---
title: "Outbound webhook security requirements"
layout: default
parent: "Architecture"
---

# Outbound webhook security requirements

This page is for contributors who plan or review the outbound webhook features ([#202](https://github.com/dlrivada/Encina/issues/202), [#160](https://github.com/dlrivada/Encina/issues/160)): it lists what an implementation must satisfy and how to test it. None of it is implemented today. The reasons, which rules come from existing policy, and the open choices D1 to D17 are in [ADR-065](adr/065-outbound-webhook-security.md). A requirement or test that names a Dilemma takes its final form from that decision.

## Terms

| Term | Meaning |
| --- | --- |
| SSRF | Server-side request forgery: someone outside the process makes the server connect where it should not |
| CGNAT | The shared carrier-grade NAT range `100.64.0.0/10` |
| NAT64, 6to4, Teredo | IPv6 transition forms that carry an IPv4 address inside an IPv6 address |
| Coded `Left` | The failure side of `Either<EncinaError, T>`, with an error code |

## Requirements

### Destination and connection

| Id | Requirement |
| --- | --- |
| OWH-R01 | A destination is an absolute `https` URI without user information. Plain `http` is refused unless D12 allows an exception |
| OWH-R02 | Only globally reachable unicast addresses are allowed (IANA [IPv4](https://www.iana.org/assignments/iana-ipv4-special-registry/iana-ipv4-special-registry.xhtml) and [IPv6](https://www.iana.org/assignments/iana-ipv6-special-registry/iana-ipv6-special-registry.xhtml) special-purpose registries). This includes denying loopback, private, CGNAT `100.64.0.0/10`, unique local, multicast, broadcast, reserved, documentation and benchmarking ranges |
| OWH-R03 | IPv6 forms that carry an IPv4 address (mapped, compatible, translated, the well-known NAT64 prefix `64:ff9b::/96`) are judged by that address. The local-use prefix `64:ff9b:1::/48` is denied. Network-specific NAT64 prefixes follow D14; 6to4 and Teredo follow D15, which overrides R02 for them. `EndpointValidator.ClassifyAddress` does not cover `64:ff9b:1::/48` or network-specific prefixes |
| OWH-R04 | Never reachable, whatever is configured: unspecified; link-local (`169.254.0.0/16`, `fe80::/10`, which holds `169.254.169.254` and the AWS task and pod credential addresses); and the metadata addresses `100.100.100.200`, `168.63.129.16`, `192.0.0.192`, `fd00:ec2::/32`, `fd20:ce::254` and the metadata host names of `EndpointValidator`. `fd20:ce::254` and the AWS pod address `fd00:ec2::23` are unverified. Today `ClassifyAddress` calls both `Private`. Exceptions for loopback and private addresses (RFC 1918, CGNAT, unique local, site-local) exist only as D12 decides, only from application configuration, never from a message, a send option or tenant data, and are logged; missing configuration denies |
| OWH-R05 | On every new connection all resolved `A` and `AAAA` addresses are checked; if any one is forbidden the whole name is denied; the socket connects only to a checked address. In .NET this is `SocketsHttpHandler.ConnectCallback`: resolve, check, connect to the `IPAddress`; TLS still validates the host name, and certificate validation is never disabled |
| OWH-R06 | Connections that bypass `ConnectCallback` are not used: requests are HTTP/1.1 or HTTP/2 with a version policy that never upgrades to HTTP/3 (never `RequestVersionOrHigher`). Destinations with different exceptions do not share a connection pool |
| OWH-R07 | `AllowAutoRedirect` is `false`, so no redirect is followed unchecked. Under D10 (a) a 3xx answer is a failed delivery; under D10 (b) every hop passes R01 to R05 and R09 |
| OWH-R08 | The environment proxy is never used. Only if D6 (b) is chosen may the application configure a proxy explicitly; `ConnectCallback` then sees the proxy, so R05 does not apply to that route, the proxy must enforce R02 to R05 and the configuration is logged |
| OWH-R09 | The egress policy of D1 is evaluated on every attempt. An allow-list matches the whole host (no suffix or substring match unless written as a subdomain rule) and the port, and never lifts R04 or R05 |
| OWH-R10 | A policy, tenant or name-resolution failure denies the send with a coded `Left` |
| OWH-R11 | The destination is validated on every attempt, dead letter replay included, and also when accepted (registration or scheduling) if D11 (b) is chosen |

### Request, signing and limits

| Id | Requirement |
| --- | --- |
| OWH-R12 | A signed attempt (D9 says which are) uses the scheme of D3 with SHA-256 or stronger over the delivery id, a fresh timestamp and the exact bytes sent; every attempt of a delivery carries the same delivery id |
| OWH-R13 | The receiver contract is documented: tolerance window on the timestamp, constant-time comparison, deduplication by delivery id |
| OWH-R14 | A receiver of one destination or tenant can never verify or forge a delivery meant for another (key design: D13). Several secrets can be active at once so rotation loses no delivery (how they are resolved: D7) |
| OWH-R15 | Caller-supplied headers cannot set `Host`, signature headers, framing headers or hop-by-hop headers, and reject CR and LF |
| OWH-R16 | A payload over the limit (D4) returns `Left` before signing or sending |
| OWH-R17 | Each attempt has a total deadline covering DNS, connect, TLS, send and response headers (D4). Response headers and body are bounded; the body is not needed for the outcome and is never stored, logged or returned |

### Delivery

| Id | Requirement |
| --- | --- |
| OWH-R18 | Only 2xx is success. Every other outcome is a coded `Left` carrying `http.status`, `http.retry_after` and `transient`, never the response body (SPEC-002 REQ-034) |
| OWH-R19 | Retries use capped exponential backoff with jitter, honour `Retry-After` up to a ceiling, and take time from `TimeProvider`. The plan classifies which outcomes are not retried |
| OWH-R20 | Pending retries survive a restart (D5). Exhausted deliveries go to the dead letter queue with tenant id and error code |
| OWH-R21 | A failed webhook never re-runs or fails the business message that triggered it, and the trigger is recorded atomically with that message's outcome |
| OWH-R22 | Delivery is at least once; concurrent processors may send twice with the same delivery id |

R20 to R22 apply to enqueued deliveries; what `SendAsync` does is D17, and R21 applies when a business message triggered the delivery.

### Secrets, data and observability

| Id | Requirement |
| --- | --- |
| OWH-R23 | The tenant is stored with each delivery, restored from it in the background (never from an ambient context), and must own the destination and the secret ([SPEC-002](../specifications/SPEC-002-eu-regulatory-readiness.md) REQ-061; secrets as D7 decides). Single-tenant mode is an explicit setting, never inferred from a missing registration; outside it a delivery without a tenant is denied |
| OWH-R24 | An options or record type holding a secret, token or credential marks it `[JsonIgnore]` and overrides `ToString()` |
| OWH-R25 | URLs, headers, payloads and secrets are treated as secrets in logs, activity tags, metrics and health results. A URL path or query can be a token, so the default `IHttpClientFactory` loggers are removed and built-in HTTP instrumentation is checked for `url.full` |
| OWH-R26 | The payload is minimal. It never carries `EncinaError.Message`, exception messages or stack traces (failure detail per D8), and no CLR assembly-qualified type names |
| OWH-R27 | No destination URL, caller header or credential is stored in plaintext in any outbox, delivery, scheduled or dead letter row: a reference (D2) or encryption at rest. `EncinaError.Message` is never stored in plaintext either |

### Isolation and policy changes

| Id | Requirement |
| --- | --- |
| OWH-R28 | Concurrency and attempt rate, retries included, are limited per tenant and per destination, with finite defaults |
| OWH-R29 | A receiver that holds every attempt to its deadline delays neither other tenants' deliveries nor business outbox messages |
| OWH-R30 | A change of policy or exception takes effect on the next attempt: no connection opened under the old policy is reused |
| OWH-R31 | Ports and the sender's own interface addresses follow D16 |

## SSRF and abuse test cases

Every row is a test that expects no request to reach the forbidden target. DNS and sockets are faked in unit tests so that the outcome is deterministic.

| Id | Case | Expected |
| --- | --- | --- |
| T01 | `https://127.0.0.1/`, `https://localhost/`, `https://[::1]/`, `https://a.localhost/` | Denied |
| T02 | `https://2130706433/`, `https://0x7f000001/`, `https://0177.0.0.1/` | Denied |
| T03 | `10.0.0.1`, `172.16.0.1`, `192.168.1.1`, `100.64.0.1`, `[fd00::1]` | Denied |
| T04 | `169.254.169.254`, `169.254.170.23`, `100.100.100.200`, `168.63.129.16`, `192.0.0.192`, `[fd00:ec2::254]`, `[fd00:ec2::23]`, `[fd20:ce::254]`, `metadata.google.internal` | Denied, with every exception enabled too |
| T05 | `0.0.0.0`, `[::]`, `[fe80::1]` | Denied |
| T06 | `[::ffff:127.0.0.1]`, `[64:ff9b::a9fe:a9fe]`, `[64:ff9b:1::a00:5]`, `[2002:7f00:1::]`, a Teredo address carrying a private client, a private address under the configured NAT64 prefix | Denied |
| T07 | `224.0.0.1`, `255.255.255.255`, `240.0.0.1`, `198.18.0.1`, `192.0.2.1`, `[ff02::1]` | Denied |
| T08 | A public name that resolves to a private address, over `A` and over `AAAA` | Denied at connect |
| T09 | DNS rebinding: public answer at acceptance, private answer at connect | Denied at connect |
| T10 | A name with one forbidden and one public-looking address, including a private `A` with its DNS64 `AAAA` | No connection at all |
| T11 | 301, 302, 303, 307, 308 to a private or metadata address, and to a public one | Private and metadata targets are never reached. The public one: per D10 |
| T12 | `HTTP_PROXY` and `HTTPS_PROXY` set, no proxy configured | Proxy receives nothing |
| T13 | `https://user:pass@host/`, `http://host/`, `file://`, a relative URI | Denied |
| T14 | `allowed.example.evil.test` or `evilallowed.example` against an allow-list of `allowed.example` | Denied |
| T15 | Header value with CR LF; caller header `Host` or a signature header | Denied |
| T16 | Oversized payload; receiver that never answers, drips headers, or returns a huge body | `Left` within the limits |
| T17 | Tenant A sends with tenant B's endpoint id; no tenant in a multi-tenant application | Denied |
| T18 | Retry and dead letter replay after the destination became forbidden, including after an exception is removed while a pooled connection is open | Denied again |
| T19 | Log, trace and metric capture during success and failure with a token in the URL | No token, secret, payload or error message |
| T20 | A response with `Alt-Svc: h3` naming a private authority, followed by another attempt | No QUIC connection; the private target is never reached |
| T21 | A message, send option or tenant registration that asks for a private or plain HTTP exception | Ignored or rejected; denied |
| T22 | A signed delivery for destination A verified with destination B's (or another tenant's) key | Rejected |
| T23 | Change the delivery id, timestamp or one body byte of a signed delivery | Verification fails |
| T24 | A batch with deliveries of two tenants, and no ambient tenant in the processor | Each uses its own destination and secret |
| T25 | One receiver never answers while another tenant and the business outbox have work | They are not delayed; rate and concurrency limits hold |
| T26 | Read the outbox, delivery and dead letter rows of a delivery with a token in URL and header | No token in plaintext |
| T27 | Serialize and `ToString()` every secret-bearing type; inspect a failure payload | No secret; no error message, stack trace or CLR type name |
| T28 | Rotation with two active secrets; oversized response headers | Both verify; `Left` within the limits |

## Acceptance criteria to copy to #202

- [ ] ADR-065 Dilemmas D1 to D17 are decided before the plan is approved.
- [ ] The sender meets OWH-R01 to OWH-R31 of `docs/architecture/outbound-webhook-requirements.md`, as resolved by D1 to D17, and each has a named test.
- [ ] Tests T01 to T28 exist and pass.
- [ ] No destination, caller header or credential is readable in the outbox, delivery or dead letter rows (T26).
- [ ] Integration tests cover durable retry and dead letter on the 10 database providers.
- [ ] Every row of the cross-cutting table is implemented or has its linked issue.

## Acceptance criteria to copy to #160

- [ ] Webhooks are delivered through the outbound sender of #202; #160 opens no HTTP connection of its own.
- [ ] A scheduled message's destination and headers follow D2; no credential is stored in plaintext.
- [ ] A forbidden destination is never reached (T01 to T07, T13); under D11 (b), scheduling it returns `Left` and stores nothing.
- [ ] The destination is checked again at delivery (T09, T18).
- [ ] The payload follows D8 and OWH-R26; `IScheduledMessage.ErrorMessage` is not copied into it unless D8 allows that exact content.
- [ ] A failing webhook does not change the outcome or re-run the scheduled message (OWH-R21).
- [ ] Any new field or store exists on the 10 database providers, tenant-scoped ([#739](https://github.com/dlrivada/Encina/issues/739)).

## Cross-cutting functions (ADR-018)

The twelve functions are those of [ADR-018](adr/018-cross-cutting-integration-principle.md) and [AGENTS.md](../../AGENTS.md) section 6.

| # | Function | Verdict |
| --- | --- | --- |
| 1 | Caching | Not applicable: the policy is evaluated on every attempt (OWH-R09, R30), and secret caching belongs to the secret provider |
| 2 | OpenTelemetry | Integrate: spans and metrics per attempt, without URL or payload |
| 3 | Structured logging | Integrate: `[LoggerMessage]` with a registered EventId range; codes only |
| 4 | Health checks | Integrate: delivery backlog, dead letters and secret provider; no probe of caller-supplied URLs |
| 5 | Validation | Integrate: OWH-R01 to R04, R15, R16 |
| 6 | Resilience | Integrate: deadline, backoff, circuit breaker per destination |
| 7 | Distributed locks | Defer: multi-instance claiming is [#1251](https://github.com/dlrivada/Encina/issues/1251) and [#716](https://github.com/dlrivada/Encina/issues/716); OWH-R22 covers duplicates meanwhile |
| 8 | Transactions | Integrate: OWH-R21 |
| 9 | Idempotency | Integrate: stable delivery id; the receiver deduplicates |
| 10 | Multi-tenancy | Integrate: OWH-R23; shared pieces in [#1257](https://github.com/dlrivada/Encina/issues/1257) |
| 11 | Module isolation | Defer: [#747](https://github.com/dlrivada/Encina/issues/747) adds `ModuleId` to messaging entities |
| 12 | Audit trail | Integrate: destination changes, opt-outs, denials and delivery outcomes |
