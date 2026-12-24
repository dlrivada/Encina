---
title: "Message Payload Encryption"
layout: default
parent: "Features"
---

# Message Payload Encryption

## Overview

Encina.Messaging.Encryption provides transparent, payload-level encryption for outbox/inbox messages. Unlike [field-level encryption](field-level-encryption.md) (which encrypts individual properties), message encryption operates on the entire serialized message content, ensuring that sensitive payloads are encrypted at rest in the outbox/inbox tables.

| Component | Description |
|-----------|-------------|
| **`IMessageEncryptionProvider`** | Encrypt/decrypt facade returning `Either<EncinaError, T>` |
| **`EncryptingMessageSerializer`** | Decorator wrapping `IMessageSerializer` with transparent encryption |
| **`EncryptedPayloadFormatter`** | Compact serialization format for encrypted payloads |
| **`MessageEncryptionHealthCheck`** | Roundtrip verification of the encryption pipeline |

**Key characteristics**:

- **AES-256-GCM** (NIST SP 800-38D) via `Encina.Security.Encryption`
- **Railway Oriented Programming**: All operations return `Either<EncinaError, T>`
- **Zero overhead** for unencrypted messages (attribute check short-circuit)
- **Compact format**: `ENC:v{Version}:{KeyId}:{Algorithm}:{Nonce}:{Tag}:{Ciphertext}`
- **Pluggable KMS**: Azure Key Vault, AWS KMS, ASP.NET Core Data Protection
- **Per-tenant payload key**: the default provider passes `MessageEncryptionContext.TenantId` to the field encryptor, which derives the payload key per tenant ([how](field-level-encryption.md#multi-tenancy)). `EncryptingMessageSerializer` sets no tenant until #1164, so a message payload without a tenant is still encrypted when a tenant is required, through an explicit exception that the encryptor logs as a warning (once). The health check probes with a fixed probe tenant, so it stays healthy while a tenant is required
- **Reserved purpose**: `DefaultMessageEncryptionProvider` derives every payload key with the purpose `Encina.Messaging.Payload.v1`, so a message payload and an `[Encrypt]` field never share a key; the field encryptor rejects that purpose on a field with `encryption.reserved_purpose`
- **Pre-1.0 breaking change**: payloads encrypted before the derivation cannot be decrypted

## Architecture

```mermaid
flowchart TD
    A[Outbox Orchestrator] --> B[EncryptingMessageSerializer\n**decorator**]
    B --> C[JsonMessageSerializer]
    B -- encrypt / decrypt --> D[IMessageEncryptionProvider\nDefault · DataProtection\nAzure KV · AWS KMS]
    D -- delegate --> E[IFieldEncryptor\n**AES-256-GCM**]
    E -- key lookup --> F[IKeyProvider\nInMemory · AzureKV · AwsKms]
```

### Serialization Flow

#### Encrypt (Outbox persist)

```mermaid
sequenceDiagram
    participant OO as Outbox Orchestrator
    participant EMS as EncryptingMessageSerializer
    participant JMS as JsonMessageSerializer
    participant MEP as IMessageEncryptionProvider
    participant DB as OutboxMessage.Content

    OO->>EMS: Serialize<T>(message)
    EMS->>JMS: Serialize<T>(message)
    JMS-->>EMS: JSON string
    EMS->>EMS: Check [EncryptedMessage] / EncryptAllMessages
    alt Encryption required
        EMS->>MEP: EncryptAsync(jsonBytes, keyId)
        MEP-->>EMS: Either<EncinaError, EncryptedPayload>
        EMS->>EMS: Format → ENC:v1:keyId:AES-256-GCM:nonce:tag:ciphertext
    end
    EMS-->>OO: formatted string
    OO->>DB: Persist encrypted content
```

#### Decrypt (Inbox consume)

```mermaid
sequenceDiagram
    participant IO as Inbox Orchestrator
    participant EMS as EncryptingMessageSerializer
    participant MEP as IMessageEncryptionProvider
    participant JMS as JsonMessageSerializer

    IO->>EMS: Deserialize<T>(content)
    EMS->>EMS: Check ENC: prefix
    alt Content is encrypted
        EMS->>EMS: Parse EncryptedPayload
        EMS->>MEP: DecryptAsync(payload)
        MEP-->>EMS: Either<EncinaError, byte[]>
    end
    EMS->>JMS: Deserialize<T>(decryptedJson)
    JMS-->>EMS: T message
    EMS-->>IO: deserialized message
```

## Quick Start

### 1. Enable message encryption

```csharp
services.AddEncinaEntityFrameworkCore<AppDbContext>(config =>
{
    config.UseOutbox = true;
    config.UseInbox = true;
});

services.AddEncinaMessageEncryption(options =>
{
    options.EncryptAllMessages = true;
    options.DefaultKeyId = "msg-key-2024";
});
```

### 2. Per-type encryption

```csharp
// Only this message type is encrypted
[EncryptedMessage(KeyId = "orders-key")]
public sealed record OrderPlacedEvent(Guid OrderId, decimal Total, string CustomerEmail);

// This message is NOT encrypted (default when EncryptAllMessages = false)
public sealed record OrderShippedEvent(Guid OrderId, DateTime ShippedAtUtc);
```

## Encrypted Payload Format

Messages are stored in the outbox/inbox with the following format:

```
ENC:v1:msg-key-2024:AES-256-GCM:base64(nonce):base64(tag):base64(ciphertext)
```

| Field | Description |
|-------|-------------|
| `ENC:` | Magic prefix for detection |
| `v1` | Format version (for future changes) |
| `msg-key-2024` | Key ID used for encryption |
| `AES-256-GCM` | Algorithm identifier |
| `base64(nonce)` | 12-byte random nonce (Base64) |
| `base64(tag)` | 16-byte authentication tag (Base64) |
| `base64(ciphertext)` | Encrypted payload (Base64) |

## KMS Providers

### Azure Key Vault

```csharp
services.AddEncinaMessageEncryptionAzureKeyVault(azure =>
{
    azure.VaultUri = new Uri("https://my-vault.vault.azure.net/");
    azure.KeyName = "msg-encryption-key";
});
```

#### Endpoint validation

`VaultUri` is validated by `Encina.Validation.EndpointValidator` (issue #852): it must be an absolute `https` URI and its host must not be loopback, link-local, a cloud metadata endpoint or an unspecified address. Private ranges and custom domains are allowed; no host allow-list is enforced. For a local emulator, set `azure.AllowInsecureHttp = true` and `azure.AllowLocalEndpoints = true`; each logs one warning per options instance at startup. Link-local, metadata and unspecified addresses have no opt-out. Validation throws `Microsoft.Extensions.Options.OptionsValidationException` when `AddEncinaMessageEncryptionAzureKeyVault` is called and runs again at host startup. Only literal hosts are checked, so a DNS name that resolves to an internal address is not detected at configuration time. The same rules apply to the secrets package, see [Azure Key Vault secrets](secrets-management-azurekeyvault.md#endpoint-validation).

### AWS KMS

```csharp
services.AddEncinaMessageEncryptionAwsKms(aws =>
{
    aws.KeyId = "arn:aws:kms:us-east-1:123456789:key/abc-123";
    aws.Region = "us-east-1";
});
```

### ASP.NET Core Data Protection

```csharp
services.AddDataProtection()
    .PersistKeysToAzureBlobStorage(connectionString, containerName, blobName);

services.AddEncinaMessageEncryptionDataProtection(dp =>
{
    dp.Purpose = "Encina.Messaging.Payload";
});
```

### Provider Comparison

| Feature | Default (AES-GCM) | Azure Key Vault | AWS KMS | Data Protection |
|---------|-------------------|----------------|---------|----------------|
| Key storage | Application-managed | HSM-backed | HSM-backed | DPAPI/file/blob |
| Key rotation | Manual | Automatic | Automatic | Automatic (90d) |
| Cloud dependency | None | Azure | AWS | None |
| Best for | Development, testing | Azure production | AWS production | On-premises |

## Observability

### Tracing

Activities under `Encina.Messaging.Encryption` ActivitySource:

| Activity | Tags |
|----------|------|
| `MessageEncryption.Encrypt` | `operation`, `message_type`, `key_id`, `algorithm`, `outcome` |
| `MessageEncryption.Decrypt` | `operation`, `key_id`, `algorithm`, `outcome` |

### Metrics

Instruments under `Encina.Messaging.Encryption` Meter:

| Metric | Type | Unit | Description |
|--------|------|------|-------------|
| `messaging.encryption.operations` | Counter | — | Total encrypt/decrypt operations |
| `messaging.encryption.failures` | Counter | — | Total failed operations |
| `messaging.encryption.duration` | Histogram | ms | Operation duration |
| `messaging.encryption.payload_size` | Histogram | bytes | Encrypted payload size |

### Health Check

```csharp
options.AddHealthCheck = true;
// Registers "encina-message-encryption" health check
// Tags: encina, messaging, encryption, ready
```

The health check performs a full roundtrip: encrypt a probe payload, decrypt it, verify the result matches.

## Error Handling

All errors use the `msg_encryption.*` prefix:

| Code | When |
|------|------|
| `msg_encryption.encryption_failed` | Encryption operation failed |
| `msg_encryption.decryption_failed` | Decryption operation failed |
| `msg_encryption.key_not_found` | Encryption key not found |
| `msg_encryption.invalid_payload` | Malformed encrypted payload |
| `msg_encryption.unsupported_version` | Unknown payload format version |
| `msg_encryption.serialization_failed` | JSON serialization failed |
| `msg_encryption.deserialization_failed` | JSON deserialization failed |
| `msg_encryption.provider_unavailable` | Encryption provider unavailable |

## Compliance

| Regulation | Article/Requirement | How Encina Helps |
|------------|--------------------|--------------------|
| **GDPR** | Article 32 | Encryption at rest for personal data in outbox/inbox |
| **HIPAA** | §164.312(a)(2)(iv) | Encryption of PHI in message payloads |
| **PCI-DSS** | Requirement 3 | Encryption of cardholder data at rest |

## Configuration Reference

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `Enabled` | `bool` | `true` | Global encryption toggle |
| `EncryptAllMessages` | `bool` | `false` | Encrypt all messages by default |
| `DefaultKeyId` | `string?` | `null` | Default key (null = resolve from `IKeyProvider`) |
| `AuditDecryption` | `bool` | `false` | Log decryption for compliance |
| `AddHealthCheck` | `bool` | `false` | Register health check |
| `EnableTracing` | `bool` | `false` | OpenTelemetry tracing |
| `EnableMetrics` | `bool` | `false` | OpenTelemetry metrics |

## Relationship to Field-Level Encryption

| Aspect | Field-Level (`Encina.Security.Encryption`) | Message-Level (`Encina.Messaging.Encryption`) |
|--------|--------------------------------------------|-------------------------------------------------|
| **Scope** | Individual properties (`[Encrypt]`) | Entire serialized message payload |
| **Pipeline** | `EncryptionPipelineBehavior` | `EncryptingMessageSerializer` (decorator) |
| **Storage** | Encrypted fields in entity columns | Encrypted `OutboxMessage.Content` |
| **Use case** | PII protection in domain entities | Message-at-rest encryption in outbox/inbox |
| **Complementary** | Yes — can use both together | Yes — different protection layers |

## Testing

```bash
# Run all message encryption tests
dotnet test --filter "FullyQualifiedName~Messaging.Encryption"
```

The tests span the unit, guard, property and contract projects, plus BenchmarkDotNet benchmarks.
