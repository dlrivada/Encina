---
title: "Audit Attestation"
layout: default
parent: "Features"
---

# Audit Attestation

## Overview

The `Encina.Compliance.Attestation` module provides tamper-evident audit attestation — cryptographic proof that an audit record existed at a specific point in time, and that it has not been modified since. This addresses compliance requirements across multiple regulations:

- **EU AI Act (Art. 13)**: Transparency and traceability of high-risk AI system decisions
- **GDPR (Art. 5.2)**: Accountability principle — demonstrating compliance with data protection rules
- **NIS2 (Art. 23)**: Incident reporting evidence with verifiable timestamps

## Architecture

```
Application Code
    │
    ▼
[AttestDecision] attribute (declarative)
    │
    ▼
IAuditAttestationProvider
    ├── InMemoryAttestationProvider  (testing)
    ├── HashChainAttestationProvider (self-hosted production)
    └── HttpAttestationProvider      (external endpoint implementing the provider's JSON contract)
```

All providers implement the same `IAuditAttestationProvider` interface, returning `Either<EncinaError, T>` for Railway Oriented error handling.

## Provider Selection Guide

| Scenario | Provider | Rationale |
|----------|----------|-----------|
| Unit/integration tests | `InMemory` | Fast, no external dependencies |
| Self-hosted compliance | `HashChain` | Zero cost, tamper-evident, no network calls |
| Regulatory audit trail | `Http` (a service you or a third party run) | An anchor outside your process; its guarantees are those of the service behind the [contract](#http-attestation-provider--rest-contract) |
| Enterprise compliance | `Http` (custom API) | Integrate with existing GRC tooling |

## Hash Chain Mechanics

The `HashChainAttestationProvider` implements a cryptographic hash chain:

1. **Genesis**: First entry uses `"genesis"` as the previous signature
2. **Chain link**: `signature = HMAC(key, contentHash + ":" + previousSignature + ":" + chainIndex)` (default: HMAC-SHA256; configurable via `HashChainOptions.HashAlgorithm`)
3. **Verification**: Recompute the HMAC and compare using constant-time comparison — any mismatch indicates tampering
4. **Full chain audit**: `VerifyChainIntegrity()` walks the entire chain from genesis

Properties:
- **Append-only**: New entries can only be added at the end
- **No gaps**: Each entry references its predecessor
- **Tamper-evident**: Modifying any entry breaks the chain from that point forward
- **Idempotent**: Attesting the same `RecordId` twice returns the original receipt
- **HMAC-signed**: Signatures require knowledge of the secret key, preventing forgery by database-level attackers

### HMAC Key Management

| Scenario | Configuration | Trade-off |
|----------|--------------|-----------|
| Development / testing | Use `InMemoryAttestationProvider` | No key management needed |
| Single-process production | Omit `HmacKey` (ephemeral) | Chain integrity within process lifetime only; warning logged at startup (EventId 9608) |
| Multi-process / persistent | Provide stable `HmacKey` via secrets manager + external store or `HttpAttestationProvider` | A stable key alone is not sufficient — chain data is in-memory and lost on restart |
| Regulatory / external audit | Use `HttpAttestationProvider` with an external service that implements the contract | External trust anchor independent of key management |

**Important**: When using an ephemeral key (default), all previously attested receipts become unverifiable after a process restart. The provider logs a `Warning` (EventId 9608) at startup to make this visible to operators. For compliance-critical deployments, always provide a persistent key.

**Key rotation**: The current implementation does not support key rotation within a chain. Rotating the key starts a new chain. If key rotation is required, use the HTTP provider with an external service that manages key lifecycle independently.

## Configuration

### InMemory (Testing)

```csharp
services.AddEncinaAttestation(options => options.UseInMemory());
```

### HashChain (Production)

```csharp
services.AddEncinaAttestation(options =>
{
    options.UseHashChain(hc =>
    {
        hc.HashAlgorithm = HashAlgorithmName.SHA256;
    });
    options.AddHealthCheck = true;
});
```

The chain is kept in memory and is lost on restart. `HashChainOptions.StoragePath` is reserved and not implemented; persistent hash-chained storage is tracked in #1240.

### HTTP (External)

```csharp
services.AddEncinaAttestation(options =>
{
    options.UseHttp(http =>
    {
        http.AttestEndpointUrl = new Uri("https://attest.example.com/attest");
        http.VerifyEndpointUrl = new Uri("https://attest.example.com/verify");
        http.AuthHeader = "Bearer <token>";
    });
});
```

The host names are placeholders for a service that implements the contract below. HTTPS is required unless `AllowInsecureHttp` is set, which also allows loopback and private-network endpoints; use it for development only.

## HTTP Attestation Provider — REST Contract

`HttpAttestationProvider` works with a service that implements the contract below. It is not a client for the API of any particular product: it posts its own payload, so it cannot submit a Rekor entry. Rekor, or any other specific service, needs an adapter in front of it, and none ships with Encina.

Both calls are HTTP `POST` requests with a JSON body in `snake_case`. `AuthHeader`, when set, is sent as the `Authorization` header. Property names are case-sensitive.

### Attest

`POST` to `AttestEndpointUrl`:

```json
{
  "record_id": "11111111-2222-3333-4444-555555555555",
  "record_type": "ModelDecision",
  "content_hash": "<receipt digest, version 1>",
  "occurred_at_utc": "2026-01-02T03:04:05.678+00:00"
}
```

Response, any 2xx status, with a JSON object:

```json
{
  "attestation_id": "99999999-8888-7777-6666-555555555555",
  "signature": "string",
  "proof_metadata": { "log_index": "42" }
}
```

| Response field | Rule |
| -------------- | ---- |
| `attestation_id` | Required. A string holding a GUID. Otherwise `Left` with `attestation.provider_unavailable` |
| `signature` | Required. A non-blank string. Otherwise `Left` with `attestation.provider_unavailable` |
| `proof_metadata` | Optional object. A value that is not an object is ignored |

A non-2xx status is `Left` with `attestation.http_endpoint_error`, with one exception: if it has a body and its `Content-Type` names a charset .NET cannot use, reading that body fails and `AttestAsync` throws (`InvalidOperationException` for an unknown name) instead of returning a `Left` ([#5242](https://github.com/dlrivada/Encina/issues/5242)).

A response string that is read (`attestation_id`, `signature`, a `proof_metadata` name or string value) and is not valid UTF-16, because it holds an unpaired surrogate escape, makes the response unreadable: `Left` with `attestation.provider_unavailable`.

### Verify

`POST` to `VerifyEndpointUrl`:

```json
{
  "attestation_id": "99999999-8888-7777-6666-555555555555",
  "audit_record_id": "11111111-2222-3333-4444-555555555555",
  "content_hash": "<receipt digest, recomputed from the presented receipt>",
  "signature": "string"
}
```

Response:

```json
{
  "is_valid": true,
  "failure_reason": "string, optional",
  "proof_metadata": { "log_index": "42" }
}
```

| Situation | Result |
| --------- | ------ |
| 2xx, `"is_valid": true`, and `proof_metadata` matches the receipt | `Right`, `IsValid = true` |
| 2xx, `"is_valid": true`, but `proof_metadata` does not match the receipt | `Right`, `IsValid = false` with a reason |
| 2xx, `"is_valid": false` or `is_valid` absent | `Right`, `IsValid = false`, with `failure_reason` when it is a string |
| Non-2xx status, or no `VerifyEndpointUrl` configured | `Right`, `IsValid = false` |
| 2xx whose verdict cannot be read (empty, not JSON, not an object, `is_valid` not a boolean) | `Left`, `attestation.provider_unavailable` |
| 2xx where a string that is read (`failure_reason`, or a `proof_metadata` name or string value) holds an unpaired surrogate escape, so it is not valid UTF-16 | `Left`, `attestation.provider_unavailable` |
| `is_valid: true` with a `proof_metadata` that is neither an object nor `null`, when the receipt carries remote entries | `Left`, `attestation.provider_unavailable` |
| 2xx whose `Content-Length` exceeds 1 MB | `Left`, `attestation.http_response_too_large` |

A network failure, a timeout or a cancelled request is `Left` with `attestation.provider_unavailable` in both operations.

### What the service must do

1. At attest, store `record_id`, `content_hash`, the `attestation_id` it issues, the `signature` and any `proof_metadata`.
2. At verify, answer `is_valid: true` only if `attestation_id`, `audit_record_id`, `content_hash` and `signature` all match what it stored. The digest does not cover `attestation_id` or `signature`, so only the service can check them.
3. If it returned `proof_metadata` at attest, return exactly the same `proof_metadata` at verify. If it returned none, return none.
4. Treat a repeated `record_id` at attest as a new, independent attestation, with its own `attestation_id` and stored digest. Never return or overwrite another attestation: the [digest](#the-receipt-digest-content_hash) includes the attestation time, so a later call for the same record sends a different `content_hash`, and either the new receipt or the earlier one would stop verifying.

The provider compares `proof_metadata` after `is_valid: true`. Each value is compared as a string: a JSON string without its quotes; a number, object or array as its JSON text; `true` as `True`, `false` as `False`, and `null` as an empty string (so `null` and `""` compare equal). Use string values: a number or a nested object that is re-serialized differently no longer matches. A missing entry, a changed entry or an extra entry gives `IsValid = false`. The key `transport` is reserved: the provider adds `transport = http` to the receipt itself, checks it locally and ignores a `transport` entry from the service.

### The receipt digest (`content_hash`)

The reason for the digest is in the [ADR-022 amendment](../architecture/adr/022-provider-agnostic-attestation.md#amendment-2026-12-22-receipt-field-binding-in-the-http-provider).

`content_hash` in both requests is not the plain hash of the record. It is a version 1 digest of the whole receipt: the lower-case hexadecimal SHA-256 of the UTF-8 bytes of one JSON object with no whitespace and these properties in this order.

| Order | Property | Value |
| ----- | -------- | ----- |
| 1 | `v` | The number `1` |
| 2 | `record_id` | `AttestationReceipt.AuditRecordId` |
| 3 | `content_hash` | `AttestationReceipt.ContentHash`: the lower-case hexadecimal SHA-256 of `AuditRecord.SerializedContent` |
| 4 | `correlation_id` | `CorrelationId` |
| 5 | `attested_at_utc` | `AttestedAtUtc` |
| 6 | `provider_name` | `ProviderName` (`"Http"`) |
| 7 | `expires_at_utc` | `ExpiresAtUtc` |

Encoding rules:

- GUIDs are lower-case and hyphenated.
- Instants are in UTC, formatted `yyyy-MM-ddTHH:mm:ss.fffZ`.
- Absent values are JSON `null`.
- Strings are escaped as in RFC 8785: only the quotation mark, the backslash and the control characters below U+0020 are escaped (`\b`, `\t`, `\n`, `\f`, `\r` in short form, the others as `\u00xx` in lower case). Every other character is written literally.
- RFC 8785 rejects unpaired surrogates. Writing one as `\udxxx` is Encina's own rule, not part of the RFC.

`AttestedAtUtc` is truncated to milliseconds when the receipt is issued, and the digest truncates both `AttestedAtUtc` and `ExpiresAtUtc` the same way. **A change below one millisecond in either is therefore not detected.**

`record_type` and `occurred_at_utc` are sent at attest but are not part of the digest.

#### Test vector

For a record with content `{"a":1}` (whose SHA-256 is `015abd7f...f862`), record id `11111111-2222-3333-4444-555555555555`, correlation id `corr-1`, attestation time `2026-01-02T03:04:05.678Z` and no expiry, the text that is hashed is:

```text
{"v":1,"record_id":"11111111-2222-3333-4444-555555555555","content_hash":"015abd7f5cc57a2dd94b7590f04ad8084273905ee33ec5cebeae62276a97f862","correlation_id":"corr-1","attested_at_utc":"2026-01-02T03:04:05.678Z","provider_name":"Http","expires_at_utc":null}
```

and its SHA-256 is:

```text
27881d56af7f45e2bb874ae12485f6a41de62cbbeb80783e1ed720332012ea20
```

To reproduce it in PowerShell:

```powershell
$text = '{"v":1,"record_id":"11111111-2222-3333-4444-555555555555","content_hash":"015abd7f5cc57a2dd94b7590f04ad8084273905ee33ec5cebeae62276a97f862","correlation_id":"corr-1","attested_at_utc":"2026-01-02T03:04:05.678Z","provider_name":"Http","expires_at_utc":null}'
$bytes = [System.Text.Encoding]::UTF8.GetBytes($text)
[System.Convert]::ToHexString([System.Security.Cryptography.SHA256]::HashData($bytes)).ToLowerInvariant()
```

### Keeping the receipt

The HTTP provider keeps no receipt store: `GetReceiptAsync` returns `attestation.receipt_not_found` and `GetReceiptsAsync` returns an empty list. Your application must persist every receipt it wants to verify later, with all its fields, `ProofMetadata` included. `AttestationReceipt` round-trips through `System.Text.Json`, `ProofMetadata` included.

The `[AttestDecision]` attribute does not give you the receipt: its pipeline behavior discards what `AttestAsync` returns and generates the record id itself, so an attestation made through the attribute cannot be looked up or verified later. When you need to verify, call `AttestAsync` yourself and persist the receipt.

### Limits

- `VerifyAsync` receives only the receipt and never reads your audit record. To detect a changed record, compare `AttestationHasher.ComputeContentHash(record)` with `receipt.ContentHash` yourself.
- No option protects against a service that answers `is_valid: true` to everything.
- The digest cannot cover data that the service itself creates, so detecting removed or changed `proof_metadata` depends on the service returning at verify what it returned at attest ([rule 3](#what-the-service-must-do)). A receipt whose remote entries were all removed, keeping `transport`, verifies as valid against a service that returns no `proof_metadata` at verify. Such a service breaks rule 3.
- `ExpiresAtUtc` is part of the digest, but the HTTP provider never sets it and nothing enforces expiry.
- A receipt is not a qualified electronic timestamp.

### Security Recommendations

The following are recommended practices when implementing an HTTP-based attestation provider:

- Use HTTPS by default; require an explicit opt-in flag (e.g., `AllowInsecureHttp`) for HTTP endpoints in local or development scenarios
- Avoid logging authorization headers or secrets; sensitive fields such as `AuthHeader` should be excluded from serialization (e.g., via `[JsonIgnore]`) and redacted from `ToString()` output
- Truncate error response bodies in user-facing logs (e.g., to 500 characters); emit full bodies only at Debug level
- Apply reasonable response size limits (e.g., via `MaxResponseContentBufferSize`) to reduce the risk of memory exhaustion
- Apply SSRF safeguards in configuration and validation (e.g., validating base URLs against an allowlist)

## Third-Party Attestation Services

No third-party service is verified against the [contract](#http-attestation-provider--rest-contract) above. A service with a different API, including a transparency log such as Rekor, needs an adapter that implements the contract.

## Observability

The module instruments all operations with OpenTelemetry:

- **Activities**: `Attestation.Attest` and `Attestation.Verify` with semantic tags
- **Metrics**: 5 instruments tracking attestation volume, success/failure rates, and latency
- **Logging**: 9 structured events in the 9600-9608 EventId range using `[LoggerMessage]` source generator

## Testing

Property-based tests (FsCheck) verify the core hash chain invariants:
- Append-only: N records produce N receipts with sequential chain indices
- No gaps: Each receipt's HMAC chain link matches its predecessor
- Tamper detection: Modified content hashes fail verification
- Idempotency: Same RecordId returns identical receipts
- Determinism: Same content always produces the same hash
