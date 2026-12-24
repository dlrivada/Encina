---
title: "ADR-022: Provider-Agnostic Attestation via `IAuditAttestationProvider`"
layout: default
parent: ADRs
grand_parent: Architecture
---

# ADR-022: Provider-Agnostic Attestation via `IAuditAttestationProvider`

## Status

Accepted (amended 2026-12-22, see [Amendment](#amendment-2026-12-22-receipt-field-binding-in-the-http-provider))

## Date

2026-03-21

## Context

Issue #803 introduces tamper-evident audit attestation as a compliance primitive for the Encina framework. The requirement is to produce cryptographically verifiable records that a specific audit event occurred at a specific time — supporting EU AI Act Art. 12 (record-keeping), Art. 17 (logging for high-risk AI), and general audit integrity for regulated deployments.

### The Core Design Question

Should attestation be implemented as a direct integration with a specific backend, or abstracted as a provider?

**Candidate backends considered:**

| Backend | Approach | Properties |
|---------|----------|------------|
| Rekor (Sigstore) | HTTP to public transparency log | Public, append-only, cryptographic proofs |
| RFC 3161 TSA | HTTP to trusted timestamp authority | Standard, widely accepted, centralized |
| Local hash chain | SHA-256 append-only linked list | Air-gapped, self-contained, no external dependency |
| Blockchain | On-chain transaction | Immutable, decentralized, high cost |
| None (in-memory) | Runtime-only map | Dev/test only, no persistence |

### Relevant Constraints

1. **Deployment diversity**: Encina targets enterprise deployments ranging from air-gapped on-premise environments (where Rekor or any external TSA is unreachable) to cloud-native deployments where public transparency logs are acceptable.

2. **Regulatory evolution**: EU AI Act implementing acts are still being finalized. Prescribing a specific attestation backend today risks non-compliance if the acceptable methods list changes in future delegated acts.

3. **Existing framework pattern**: Encina already abstracts pluggable concerns via provider interfaces — `ICacheProvider` ([ADR-003](003-caching-strategy.md)), `IOperationAuditStore` (audit trail), `ISubjectKeyProvider` (crypto-shredding, see [ADR-020](020-temporal-crypto-shredding-audit-store.md)). Consumers integrate these without coupling to a specific implementation.

4. **Testability**: Integration with external transparency logs is not suitable for unit or contract tests. Any design must support a deterministic, in-process implementation for the test tier.

5. **Separation from `IOperationAuditStore`**: `IOperationAuditStore` records *what happened* (audit trail). `IAuditAttestationProvider` proves *that the record has not been tampered with* (integrity proof). These are distinct concerns — a record can be audited without being attested, and an attestation receipt is meaningful only in conjunction with the original record.

## Decision

Introduce `IAuditAttestationProvider` as a provider interface following Encina's standard extensibility pattern ([ADR-007](007-extensibility-strategy-v2.md)).

### Interface Contract

```csharp
public interface IAuditAttestationProvider
{
    string ProviderName { get; }

    ValueTask<Either<EncinaError, AttestationReceipt>> AttestAsync(
        AuditRecord record, CancellationToken ct = default);

    ValueTask<Either<EncinaError, AttestationVerification>> VerifyAsync(
        AttestationReceipt receipt, CancellationToken ct = default);

    ValueTask<Either<EncinaError, AttestationReceipt>> GetReceiptAsync(
        Guid recordId, CancellationToken ct = default);

    ValueTask<Either<EncinaError, IReadOnlyList<AttestationReceipt>>> GetReceiptsAsync(
        IEnumerable<Guid> recordIds, CancellationToken ct = default);
}
```

`AuditRecord` is content-addressed: the provider computes a SHA-256 hash of the record payload before attesting. This ensures the receipt is bound to the record content, not just its identifier.

### Bundled Providers

Three providers ship with `Encina.Compliance.Attestation`:

| Provider | Class | Use Case |
|----------|-------|----------|
| In-memory | `InMemoryAttestationProvider` | Development, unit tests, contract tests |
| Hash chain | `HashChainAttestationProvider` | Air-gapped, self-hosted, or offline deployments |
| HTTP | `HttpAttestationProvider` | External services that implement the provider's contract |

The `HttpAttestationProvider` is deliberately generic: it speaks its own `POST` contract (one endpoint to attest, one to verify), described in the [feature reference](../../features/audit-attestation.md#http-attestation-provider--rest-contract), not Rekor's API or that of any other product. Using Rekor requires an adapter that implements the contract (no adapter ships); it can be built without modifying the core abstraction.

### Deliberate Exclusions

The following were evaluated and deferred:

- **RFC 3161 TSA provider**: Deferred to a future issue. A service that implements the HTTP provider's contract can front a TSA; a first-class TSA provider would add ASN.1 parsing and certificate chain validation — out of scope for this iteration.
- **Blockchain provider**: Deferred. Cost and throughput characteristics are not suitable for high-frequency audit events. A future provider could batch receipts and submit a Merkle root.
- **`IOperationAuditStore` integration**: Attesting on every `IOperationAuditStore.AppendAsync` call is not automatic. Consumers opt in via the `[AttestDecision]` attribute or explicit `IAuditAttestationProvider` injection. This keeps the audit trail path unconditionally fast.

### DI Registration

```csharp
services.AddEncinaAttestation(options => options.UseInMemory());   // dev/test
// or options.UseHashChain()                                       // in-memory chain, self-hosted
// or options.UseHttp(http => http.AttestEndpointUrl = new Uri("https://attest.example.com/attest"))
```

Only one provider is registered at a time. The choice is a deployment-time configuration decision, not a compile-time one.

## Alternatives Considered

### A. Direct Rekor Integration

Implement `AttestAsync` as a direct call to the log-entries API of the public Rekor instance.

**Rejected because:**
- Couples the compliance module to a single vendor's availability SLA
- Breaks air-gapped deployments unconditionally
- The Rekor API returns a `logIndex` — a meaningful proof only if the verifier also trusts the Sigstore root of trust. This is an acceptable assumption for open-source projects but not for regulated enterprise contexts where the trust anchor must be configurable.

### B. Extend `IOperationAuditStore` with an `AttestAsync` Overload

Add `AttestAsync(OperationAuditEntry entry)` directly to `IOperationAuditStore`.

**Rejected because:**
- `IOperationAuditStore` is already implemented by 13 database providers. Adding attestation would require each to implement or stub attestation logic.
- Audit storage and attestation have different failure semantics: a storage write failure should surface immediately; an attestation failure may be acceptable to log-and-continue depending on the compliance posture.
- Violates the single-responsibility principle at the interface level.

### C. Timestamp-Only (RFC 3161)

Issue a trusted timestamp for each audit record without a full attestation receipt.

**Rejected as the primary design**, but not excluded as an implementation strategy. RFC 3161 timestamps prove *when* a record existed but do not prove it has not been modified since. The `AttestationReceipt` model is a superset of a timestamp — it includes a content hash, receipt identifier, and an optional provider-specific payload that can carry a TSA response.

## Consequences

### Positive

- **Deployment flexibility**: InMemory for tests, HashChain for air-gapped production, Http for an external service that implements its contract (Rekor only through an adapter) — same application code, different DI configuration.
- **Testability**: `AttestationProviderContractTests` validates all three bundled providers against a shared contract. No external services required in CI.
- **Future-proof**: When EU AI Act implementing acts specify acceptable attestation methods more precisely, a compliant provider can be added without touching the interface or existing consumers.
- **Consistent with framework patterns**: Consumers already familiar with `ICacheProvider` or `IDistributedLockProvider` registration will find `IAuditAttestationProvider` registration immediately recognizable.

### Negative

- **Compliance-grade ambiguity**: The provider pattern does not prevent a consumer from registering `InMemoryAttestationProvider` in production. Documentation and health checks (`AttestationHealthCheck`) mitigate this but cannot enforce it.
- **No automatic cross-provider receipt portability**: A receipt issued by `HashChainAttestationProvider` cannot be verified by `HttpAttestationProvider` — the verifier must use the same provider that issued the receipt. This is by design (receipts are provider-scoped) but must be documented clearly to avoid operational confusion.

## Security Considerations

### Signature Model: HMAC-SHA256 over Plain SHA-256

`HashChainAttestationProvider` uses HMAC-SHA256 rather than plain SHA-256 hashing for chain signatures. Plain SHA-256 proves content integrity (the hash matches the data) but does not prove origin — anyone who knows the data can recompute the hash. HMAC-SHA256 binds each signature to a secret key, so only a party possessing the key can produce valid chain entries. This prevents an attacker with database write access from silently replacing audit records and recomputing valid hashes.

Each chain entry's signature is computed as `HMAC-SHA256(key, contentHash + ":" + previousSignature + ":" + chainIndex)`, forming an append-only linked structure where retroactive modification of any entry invalidates all subsequent signatures.

When no key is provided, a cryptographically random 32-byte key is generated via `RandomNumberGenerator.GetBytes(32)` at startup. This provides per-process isolation but means the chain cannot be verified after a restart. For cross-process or persistent verification, consumers must supply a stable key via `HashChainOptions.HmacKey`.

### Constant-Time Comparison

All signature comparisons (and other security-sensitive cryptographic verifications) use `CryptographicOperations.FixedTimeEquals()` to help prevent timing side-channel attacks. A variable-time comparison (e.g., `==` or `SequenceEqual`) leaks information about how many leading bytes match, potentially allowing an attacker to forge signatures incrementally. This applies to both chain signature verification and receipt validation in `InMemoryAttestationProvider`.

### SSRF Protection for `HttpAttestationProvider`

`HttpAttestationOptionsValidator` enforces HTTPS and denylist-based network restrictions for the attestation endpoint URL at DI registration time — an invalid endpoint configuration fails fast rather than at first attestation:

- **HTTPS required** by default (`AllowInsecureHttp` must be explicitly enabled for development)
- **Loopback blocked**: `localhost`, `127.0.0.0/8`, `::1`
- **Private networks blocked**: RFC 1918 ranges (`10.0.0.0/8`, `172.16.0.0/12`, `192.168.0.0/16`), IPv6 ULA (`fc00::/7`), link-local (`169.254.0.0/16`, `fe80::/10`)

At runtime, `HttpAttestationProvider` enforces a separate response size guard: responses larger than 1 MB are rejected via an internal `MaxResponseContentBytes` constant (with an additional `MaxHttpResponseBytes` cap on the underlying `HttpClient`) to prevent memory exhaustion.

### Threat Model

**What attestation protects against:**

| Threat | Mitigation |
|--------|-----------|
| Retroactive audit record modification | Comparing the content hash in the receipt with a hash of the current record detects a change; `VerifyAsync` does not read your record |
| Silent record deletion | Hash chain gap (missing chain index) is detectable during verification |
| Receipt forgery | HMAC signature requires knowledge of the secret key |
| Timing attacks on verification | Constant-time comparison prevents incremental forgery |

**What attestation does NOT protect against:**

| Threat | Reason |
|--------|--------|
| Key compromise | An attacker with the HMAC key can forge valid chain entries. Key management is the consumer's responsibility. |
| Complete chain replacement | If an attacker replaces the entire chain (including all signatures) with a new key, there is no external anchor to detect the swap. Use `HttpAttestationProvider` with an external service that implements its contract (a transparency log needs an adapter) for this threat class. |
| Denial of attestation | An attacker with infrastructure access can prevent attestation from running. The `[AttestDecision]` attribute's `FailureMode` (log-and-continue vs fail-closed) determines the impact. |
| Real-time tampering before attestation | Records modified between creation and attestation are attested in their modified form. Minimize this window by attesting synchronously in the pipeline behavior. |

### Key Management Guidance

| Scenario | Recommendation |
|----------|---------------|
| Development / testing | Use `InMemoryAttestationProvider` — no key management needed |
| Single-process production | Omit `HmacKey` — ephemeral key provides chain integrity within the process lifetime |
| Multi-process / persistent verification | Provide a stable `HmacKey` via secrets manager (Azure Key Vault, AWS Secrets Manager, etc.) |
| Regulatory / external audit | Use `HttpAttestationProvider` with an external service that implements its contract (a transparency log such as Rekor needs an adapter) — the external service acts as an independent trust anchor |

**Key rotation**: The current implementation does not support key rotation within a chain. Rotating the key starts a new chain. If key rotation is required, use the HTTP provider with an external service that manages key lifecycle independently.

## Amendment (2026-12-22): receipt field binding in the HTTP provider

Issue #5241. The HTTP provider keeps no copy of the receipt, so it can only detect a changed receipt through what the remote service stored.

**Decision.** The `content_hash` field of both requests carries a versioned digest of the whole receipt (record id, content hash, correlation id, attestation time, provider name and expiry) instead of the hash of the record alone. Verification recomputes it from the presented receipt, and the remote `proof_metadata` entries of the receipt must be returned and match. This keeps the request fields, needs no new key and does not send the correlation id in clear.

**Consequences.** The remote service must store the digest and compare it, together with `attestation_id` and `signature`, which the digest does not cover. The attestation time and the expiry are digested to the millisecond, so a change below one millisecond is not detected. A service that answers valid to everything is not detected. The digest cannot cover data that the service itself creates, so detecting removed or changed `proof_metadata` depends on the service returning at verify what it returned at attest (rule 3 of the [service requirements](../../features/audit-attestation.md#what-the-service-must-do)). A receipt whose remote entries were all removed, keeping `transport`, verifies as valid against a service that returns no `proof_metadata` at verify; such a service breaks that rule. Because the digest includes the attestation time, the service must treat a repeated `record_id` as a new, independent attestation, with its own `attestation_id` and stored digest, and never return or overwrite another one (rule 4 of the same requirements); otherwise either the new receipt or the earlier one would stop verifying.

The encoding, the test vector and the response rules are in the [feature reference](../../features/audit-attestation.md#the-receipt-digest-content_hash).

## References

- Issue #803: [FEATURE] Encina.Compliance.Attestation - Provider-Agnostic Tamper-Evident Audit Attestation
- PR #849: feat(attestation): provider-agnostic tamper-evident audit attestation
- [ADR-002](002-dependency-injection-strategy.md): Dependency Injection Strategy
- [ADR-003](003-caching-strategy.md): Caching Strategy
- [ADR-007](007-extensibility-strategy-v2.md): Extensibility Strategy v2 (provider pattern)
- [ADR-018](018-cross-cutting-integration-principle.md): Cross-Cutting Integration Principle
- [ADR-020](020-temporal-crypto-shredding-audit-store.md): Temporal Crypto-Shredding for Marten-Based Audit Store
