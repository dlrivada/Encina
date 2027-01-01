---
title: "PII Masking in Encina"
layout: default
parent: "Features"
---

# PII Masking in Encina

Automatic masking of personally identifiable information at the CQRS pipeline level.

## Table of Contents

1. [Overview](#overview)
2. [The Problem](#the-problem)
3. [Quick Start](#quick-start)
4. [Attributes](#attributes)
5. [Masking Strategies](#masking-strategies)
6. [Masking Modes](#masking-modes)
7. [Configuration](#configuration)
8. [Pipeline Integration](#pipeline-integration)
9. [Audit Trail Integration](#audit-trail-integration)
10. [Logging Extensions](#logging-extensions)
11. [Custom Strategies](#custom-strategies)
12. [Observability](#observability)
13. [Health Check](#health-check)
14. [Error Handling](#error-handling)
15. [Testing](#testing)
16. [Troubleshooting](#troubleshooting)

---

## Overview

| Component | Description |
|-----------|-------------|
| **`IPIIMasker`** | Core masking interface — `Mask(string, PIIType)`, `Mask(string, pattern)`, `MaskObject<T>(T)`, `MaskForLog<T>(T)` (log context: also masks class-level and property-level `[MaskInLogs]`, plus everything `[PII]` and `[SensitiveData]` mask) |
| **`IMaskingStrategy`** | Extensible strategy interface for custom masking logic |
| **`PIIMaskingPipelineBehavior`** | Post-handler behavior — masks PII in response objects automatically |
| **`PIIOptions`** | Configuration — modes, strategies, field patterns, health check, tracing |
| **`PIIAttribute`** | Declarative attribute — marks properties with PII type and masking mode |

**Key characteristics**:

- **Attribute-based** — decorate properties with `[PII(PIIType.Email)]`
- **9 built-in strategies** — one per PII type, all customizable
- **JSON deep-copy** — original objects are never mutated
- **Zero overhead** for requests without PII attributes
- **Audit integration** — implements `IPiiMasker` from `Encina.Security.Audit`

---

## The Problem

Without Encina, PII masking requires manual, error-prone code scattered across your application:

```csharp
// Without Encina — manual masking everywhere
public class GetUserHandler
{
    public async Task<UserResponse> Handle(GetUserQuery query)
    {
        var user = await _repository.GetAsync(query.Id);

        // Manual masking — easy to forget, inconsistent
        return new UserResponse
        {
            Email = MaskEmail(user.Email),        // Custom helper
            Phone = MaskPhone(user.Phone),        // Another helper
            SSN = "***-**-" + user.SSN[^4..],     // Inline logic
            Name = user.Name                       // Forgot to mask!
        };
    }
}
```

---

## Quick Start

### 1. Install

```bash
dotnet add package Encina.Security.PII
```

### 2. Register Services

```csharp
services.AddEncinaPII(options =>
{
    options.MaskInResponses = true;     // Mask response objects
    options.MaskInLogs = true;          // Enable log masking (MaskForLog, *Masked helpers)
    options.MaskInAuditTrails = true;   // Mask audit entries
    options.DefaultMode = MaskingMode.Partial;
});
```

### 3. Decorate Properties

```csharp
public sealed record UserResponse
{
    [PII(PIIType.Email)]
    public string Email { get; init; }

    [PII(PIIType.Phone)]
    public string Phone { get; init; }

    [PII(PIIType.SSN)]
    public string SSN { get; init; }

    public string DisplayName { get; init; }  // Not masked
}
```

### 4. Results

The pipeline automatically masks response properties:

| Property | Original | Masked |
|----------|----------|--------|
| Email | `user@example.com` | `u***@example.com` |
| Phone | `555-123-4567` | `***-***-4567` |
| SSN | `123-45-6789` | `***-**-6789` |
| DisplayName | `John` | `John` (unchanged) |

---

## Attributes

### `[PII]` — Primary Attribute

```csharp
// Basic usage — type determines masking strategy
[PII(PIIType.Email)]
public string Email { get; set; }

// With explicit mode (Mode = MaskingMode.Hash needs a HashKey, see "Hash mode and its key")
[PII(PIIType.CreditCard, Mode = MaskingMode.Full)]
public string CardNumber { get; set; }

// With custom pattern (regex)
[PII(PIIType.Custom, Pattern = @"\b\d{3}-\d{2}-\d{4}\b")]
public string CustomField { get; set; }

// With fixed replacement
[PII(PIIType.Custom, Replacement = "[CLASSIFIED]")]
public string TopSecret { get; set; }
```

### `[SensitiveData]` — Lightweight Marker

```csharp
// Defaults to PIIType.Custom + MaskingMode.Full
[SensitiveData]
public string ApiKey { get; set; }

// With explicit mode
[SensitiveData(MaskingMode.Redact)]
public string Password { get; set; }
```

### `[MaskInLogs]` — Log-Only Masking

```csharp
// Masked in log output only; stays readable in responses and audit entries
[MaskInLogs]
public string InternalId { get; set; }

[MaskInLogs(MaskingMode.Hash)]
public string CorrelationToken { get; set; }

// On a class: applies to every string property of the type
[MaskInLogs]
public sealed record InternalNote(string Author, string Text);
```

Behaviour:

- `IPIIMasker.MaskForLog<T>(T)` applies it, and so do `LogMasked` and its wrappers `LogInformationMasked`, `LogWarningMasked` and `LogErrorMasked`. `MaskObject` and `MaskForAudit` do not apply `[MaskInLogs]`.
- The log context masks everything the response context masks (`[PII]`, `[SensitiveData]`) plus the `[MaskInLogs]` properties.
- Precedence: an always-masked attribute (`[PII]`, `[SensitiveData]`) on the property or the class wins over `[MaskInLogs]`, so adding `[MaskInLogs]` never stops masking in responses or audit entries, including through a hiding member (see the failure rule under [Pipeline Integration](#pipeline-integration)). Within each kind, the property-level attribute wins over the class-level one.
- A property decorated directly with `[MaskInLogs]` that is not a `string` makes the log line fail closed. A class-level `[MaskInLogs]` does not: it silently skips non-`string` properties, which stay unmasked (the same limit as `[PII]` and `[SensitiveData]`, tracked in [#3032](https://github.com/dlrivada/Encina/issues/3032)). The fail-closed case: `MaskForLog` logs one warning (EventId 50663) and throws, and the log helpers write the `[MASKING FAILED]` placeholder instead of the object. So does a get-only or computed `string` property, whether decorated directly or covered by a class-level `[MaskInLogs]`: when the deserializer does not populate the property, the copy keeps a value different from the masked one, so the masker throws rather than return the unmasked copy. See [the failure rule](#pipeline-integration) for the exact condition.
- A property decorated `[MaskInLogs]` is located under the JSON key the serializer uses, as for `[PII]` (see [Pipeline Integration](#pipeline-integration)). Nested objects, collections and interface-typed members are not masked: a decorated one fails closed, an undecorated nested one is redacted by the field patterns, in nested objects and in objects that are items of an array, but not verified on the copy (nested members and collection items: [#5671](https://github.com/dlrivada/Encina/issues/5671); an array that is directly an item of another array is not walked, so the objects inside it are not redacted: [#5669](https://github.com/dlrivada/Encina/issues/5669); interface-typed roots: [#5672](https://github.com/dlrivada/Encina/issues/5672)).
- With `PIIOptions.MaskInLogs = false` nothing is masked in the log context; see the [options table](#piioptions-reference).

A Hash attribute (`[PII(..., Mode = MaskingMode.Hash)]` or `[MaskInLogs(MaskingMode.Hash)]`) needs a usable `PIIOptions.HashKey`. Without one (missing or blank, and no `AllowUnkeyedHash`) the value becomes `[REDACTED]`; a key set must be at least 32 UTF-8 bytes to pass validation; a blank key still redacts when `AllowUnkeyedHash` is `true`. See [Hash mode and its key](#hash-mode-and-its-key).

---

## Masking Strategies

### Built-in Strategies

| PIIType | Input | Output (Partial) | Strategy |
|---------|-------|-------------------|----------|
| `Email` | `user@example.com` | `u***@example.com` | Preserves domain, masks local part |
| `Phone` | `555-123-4567` | `***-***-4567` | Shows last 4 digits |
| `CreditCard` | `4111-1111-1111-1111` | `****-****-****-1111` | Shows last 4, preserves dashes |
| `SSN` | `123-45-6789` | `***-**-6789` | Shows last 4, preserves dashes |
| `Name` | `John Doe` | `J*** D**` | Shows first char per word |
| `Address` | `123 Main St, City, ST` | `*** **** **, City, ST` | Masks street, preserves city/state |
| `DateOfBirth` | `01/15/1990` | `**/**/1990` | Preserves year, masks month/day |
| `IPAddress` | `192.168.1.100` | `192.168.***.***` | Masks last two octets |
| `Custom` | `SensitiveData` | `**************` | Full masking fallback |

---

## Masking Modes

| Mode | Description | Example (Email) |
|------|-------------|-----------------|
| **Partial** | Show selected characters | `u***@example.com` |
| **Full** | Replace all characters | `***@example.com` |
| **Hash** | Deterministic keyed hash: HMAC-SHA256, lowercase hex (64 characters), key from `PIIOptions.HashKey` | `a1b2c3d4e5f6...` |
| **Redact** | Fixed replacement text | `[REDACTED]` |

Masking is one-way. For reversible tokenization, use `ITokenizer` and `DefaultTokenizer` from the `Encina.Compliance.Anonymization` package.

### Hash mode and its key

`MaskingMode.Hash` computes HMAC-SHA256 over the UTF-8 value, keyed by `PIIOptions.HashKey` (a UTF-8 string). The same value and key always give the same hash, so you can correlate records. Changing the key changes every hash, so hashes made under different keys do not correlate.

Hash mode fails closed:

- `DefaultMode = MaskingMode.Hash` without a key throws `OptionsValidationException` from `AddEncinaPII` and again at startup (`ValidateOnStart`). An empty or whitespace key is invalid.
- The check inside `AddEncinaPII` sees only the `configure` delegate of that call, so set `HashKey` (and `AllowUnkeyedHash`) in the same delegate. Options bound or configured elsewhere are validated by `ValidateOnStart` instead.
- Masking in Hash mode (selected by an attribute, or by `DefaultMode` when validation was skipped) while no key and no opt-out exist replaces the value with `[REDACTED]`; this covers a property masked through a strategy (no `Pattern` or `Replacement` on its attribute). An error is logged once per `PIIType`, not on every call (EventId 50660).
- A blank (empty or whitespace) key that skipped validation is treated like a missing key: values are redacted, never hashed with it. This holds even when `AllowUnkeyedHash` is `true`: the opt-out covers a missing key (`null`), not a blank one.
- `PIIOptionsValidator` requires a key to be at least `PIIOptions.MinimumHashKeyBytes` (32) UTF-8 bytes, the HMAC-SHA256 output length. A shorter key fails validation at `AddEncinaPII` and at startup (`ValidateOnStart`), whatever the default mode. The length counts UTF-8 bytes, not characters, so a 32-character string with accented or non-Latin characters can be longer than 32 bytes, and 16 such characters can already be enough. The masker itself does not re-check the length: a short key that skipped validation still hashes, so keep validation on.
- Use a random key, for example 32 random bytes encoded as base64 (44 characters), generated once and kept in a secret store.
- The explicit opt-out `PIIOptions.AllowUnkeyedHash = true` keeps a plain, unkeyed SHA-256. One warning is logged per service provider (host), when the options are validated with the opt-out set and no key, whatever the default mode (EventId 50659).

An unkeyed SHA-256 of a low-entropy value (SSN, phone number, date of birth) can be reversed with a dictionary attack. Load the key from a secret store, never from source code. `HashKey` is excluded from JSON serialization and from `ToString()`. `MaskingOptions.HashKey` carries the key to custom `IMaskingStrategy` implementations.

```csharp
services.AddEncinaPII(options =>
{
    options.DefaultMode = MaskingMode.Hash;
    // At least 32 UTF-8 bytes, for example 32 random bytes as base64, read from a secret store
    options.HashKey = configuration["Pii:HashKey"];
});
```

---

## Configuration

### PIIOptions Reference

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `DefaultMode` | `MaskingMode` | `Partial` | Default masking mode for all strategies |
| `HashKey` | `string?` | `null` | Secret key for `MaskingMode.Hash` (HMAC-SHA256); at least `MinimumHashKeyBytes` (32) UTF-8 bytes when set; required when `DefaultMode` is `Hash` unless `AllowUnkeyedHash` is set; never serialized or printed |
| `AllowUnkeyedHash` | `bool` | `false` | Explicit opt-out that lets Hash run without a key using unkeyed SHA-256; logs one warning per service provider when the options are validated without a key |
| `RegexTimeout` | `TimeSpan` | 100 ms | Match timeout for every custom regex (`Mask(value, pattern)` and `[PII(Pattern = ...)]`); must be greater than zero and shorter than about 24 days, checked by `PIIOptionsValidator`. An invalid pattern or a timeout masks the whole value (same length, mask characters), never returns it; a warning with only the pattern length is logged (EventId 50661) |
| `MaskInResponses` | `bool` | `true` | Enable pipeline behavior for responses |
| `MaskInLogs` | `bool` | `true` | Enable log-context masking (`MaskForLog`, used by `PIILoggerExtensions`), including `[MaskInLogs]`. `false` is an explicit opt-out: `MaskForLog` returns the object unmasked and one warning is logged per service provider (EventId 50664) |
| `MaskInAuditTrails` | `bool` | `true` | Enable `MaskForAudit` integration |
| `AddHealthCheck` | `bool` | `false` | Register `PIIHealthCheck` |
| `EnableTracing` | `bool` | `false` | Enable OpenTelemetry tracing |
| `EnableMetrics` | `bool` | `false` | Enable OpenTelemetry metrics |

### Sensitive Field Patterns

Automatically mask fields matching these patterns (convention-based). A pattern matches when the JSON field name contains it, compared case-insensitively.

```csharp
// Default patterns (9):
// password, token, secret, apikey, api_key, creditcard, credit_card, ssn, socialSecurity

// Add custom patterns:
options.AddSensitiveFieldPattern("iban");
options.AddSensitiveFieldPattern("accessKey");
```

The patterns run after the attribute strategies (steps 4 and 5 of the [pipeline](#pipeline-integration)) and win over them. A property decorated `[PII(PIIType.CreditCard)]` whose name matches a default pattern (`CreditCard` matches `creditcard`) ends as `[REDACTED]` with the default options, not as the strategy's partial mask. The post-masking check expects that final value. Patterns match by case-insensitive substring of the JSON field name, that is the key the serializer writes (the name the consumer sees: `[JsonPropertyName]` first, then the camelCase naming policy), not the CLR name. So `ssn` also matches `BusinessName` or `ClassName`; no change of the matching rule is planned here.

Failure rule for a member WITHOUT a masking attribute whose JSON name matches a pattern and whose value is not null or empty:

- With a public setter, `init` or a constructor parameter bound to it, the copy takes the redacted value and the member is `[REDACTED]`.
- Get-only or private-set (computed by its getter or not writable, so the copy recomputes or keeps it), or a `readonly` field the serializer includes: masking fails closed with `InvalidOperationException`, naming the member and type, never a value. This holds in every flow (`MaskObject`, `MaskForAudit<T>`, `MaskForAudit(object)` and `MaskForLog`), including types with no decorated member. A get-only `BusinessName` or `ClassName` therefore fails; with a setter it is redacted as before. Properties and public fields that the serializer includes (`[JsonInclude]`) are located through the serializer contract, so they are verified like properties.
- A root key that the object contract of the type does not map to a member is verified from the JSON. This covers a type with its own `JsonConverter` (not serialized through the object contract), dictionary roots and `[JsonExtensionData]` keys (for the last two the key normally round-trips as `[REDACTED]`, so nothing fails). When such a root key matches a pattern and has a non-empty scalar, array or object value, the copy is serialized again and every matching root key that the contract does not map must hold `[REDACTED]`. A key the copy does not write, or writes as `null` or empty, holds nothing. Otherwise masking fails closed with `InvalidOperationException`, naming only the type, never a key or a value (the key of a converter or a dictionary can be data). The same happens when the copy does not serialize to an object, or when the copy spells the same key differently. A converter that masks its own output with another text also fails closed.
- A null or empty value never fails.

The same check covers an attribute-masked property whose masked value does not take effect on the copy (for example a get-only property). Scope: at the root level, `string` members of an object-contract type (properties and included public fields) and every matching root key with a non-empty scalar, array or object value that the object contract does not map (a type with its own converter, dictionary roots, extension data) are verified. If the serializer returns no copy (for example a converter whose `Read` returns `null`), masking throws `InvalidOperationException` instead of returning the original. The check only sees what the serializer writes: an object whose converter omits the key when it writes can still expose the value to a consumer that reads the property directly; the pattern still redacts matching keys in nested objects and in objects that are items of an array, but those are not verified on the copy; an array that is directly an item of another array is not walked, so its object items are not redacted ([#5669](https://github.com/dlrivada/Encina/issues/5669)). A non-string member whose name matches a pattern has its root key replaced by the string `[REDACTED]` in the JSON copy. When that member is settable or bound by a constructor (for example a `DateTime` or an `int`), deserializing the copy throws a `JsonException`, so the whole operation fails closed (`pii.masking_failed`, `audit.masking_failed` or `[MASKING FAILED]`). A get-only non-string member or `readonly` non-string field of an object-contract type is not bound on the copy, is not verified, and the copy recomputes its value, so it stays unmasked: a documented limit ([#5673](https://github.com/dlrivada/Encina/issues/5673)). The open limits are tracked as: nested members and collection items [#5671](https://github.com/dlrivada/Encina/issues/5671), nested arrays [#5669](https://github.com/dlrivada/Encina/issues/5669), array and non-object roots [#5670](https://github.com/dlrivada/Encina/issues/5670), value-type and interface-typed roots [#5672](https://github.com/dlrivada/Encina/issues/5672), and non-string members matching a pattern [#5673](https://github.com/dlrivada/Encina/issues/5673).

---

## Pipeline Integration

The `PIIMaskingPipelineBehavior` operates as a post-handler behavior:

```mermaid
flowchart LR
    A["Request"] --> B["Handler"]
    B --> C["Response"]
    C --> D["PIIMaskingPipelineBehavior"]
    D --> E["Masked Response"]

    D --- D1["1. Check MaskInResponses option"]
    D --- D2["2. Check for PII attributes on response type"]
    D --- D3["3. JSON deep-copy response"]
    D --- D4["4. Apply strategies to decorated properties"]
    D --- D5["5. Apply sensitive field patterns"]
```

**Skip conditions** (zero overhead):

- `PIIOptions.MaskInResponses = false`
- Response is `Either.Left` (error path)
- Response is a value type (masking of value-type roots: [#5672](https://github.com/dlrivada/Encina/issues/5672))
- Response type has no PII attributes and no sensitive field matches

**Failure behavior (fail closed)**: when masking the response fails, the behavior returns an `EncinaError` with code `pii.masking_failed` (`PIIErrors.MaskingFailed`) instead of the unmasked response. Likewise `IPIIMasker.MaskObject<T>` throws on a serialization or masking failure rather than returning the unmasked object (the exception is redacted). A PII-marked get-only string property is never skipped silently; masking throws `InvalidOperationException` when a masked value cannot be applied to the copy.

**Where a decorated property is located**: a decorated property is located in the serialized JSON under the key the serializer uses: `[JsonPropertyName]` first, then the camelCase naming policy. Inherited and `new`-hidden members are resolved through the serializer's own contract. The sensitive-field-pattern match is tested against that JSON key, not the CLR name.

**Failure rule for a decorated property (fail closed)**: masking throws `InvalidOperationException` (surfacing as `pii.masking_failed`, `audit.masking_failed` or `[MASKING FAILED]`) when a decorated property that applies to the context (a `[MaskInLogs]` one applies only in the log context) had a non-empty value on the original, was not masked and holds a non-empty value on the copy. The message names the property, type and attribute, never a value. Equality with the original is not required:

- `[PII]` plus `[JsonIgnore]` with a setter yields an empty copy and does not fail.
- `[PII]` plus `[JsonIgnore]` computed from a secret fails, because the copy recomputes the value. This is new behavior: before, a computed (get-only) decorated member marked `[JsonIgnore]` was returned without masking and without an error.
- A decorated property whose JSON node is an object or an array (for example through a property-level `[JsonConverter]`) fails whatever its value and regardless of the declared type of the call, including `MaskObject<object>`.
- Accepted cost: an unlocated decorated property whose copy holds a non-empty default (for example from an initializer) also fails, because it cannot be told from a leak. This is also new behavior: before, such a copy was returned without masking and without an error.
- A decorated member of a base class that a derived class hides with `new` is masked as its own member: the serializer writes both members, possibly under different JSON names.
- A member that hides a member of the same name (declared with `new`, at any distance up the hierarchy) takes its masking attribute from the whole hiding chain, the hiding member included. A `[PII]` or `[SensitiveData]` found anywhere in the chain wins over `[MaskInLogs]`; `[MaskInLogs]` is used only when the chain has no `[PII]` or `[SensitiveData]`; within each of those two groups the nearest member wins. So a hiding member that carries only `[MaskInLogs]` over a hidden `[PII]` or `[SensitiveData]` member is still masked in response, audit and log contexts, with the hidden member's treatment. When a hiding member that falls under this treatment cannot be masked (for example it is not a `string`), masking fails with `InvalidOperationException` naming the attribute that applies. An inherited `[PII]` or `[SensitiveData]` wins over a class-level attribute of the derived type, as for an ordinary inherited property; an inherited `[MaskInLogs]` ranks like any property-level `[MaskInLogs]`, so a class-level `[PII]` or `[SensitiveData]` still wins over it. Only base members that are public, protected or internal are considered, not private ones. A field that hides a property is not covered, because the scanner reads properties only. A hiding member that forwards to the base member (for example `public new string X => base.X;`) is not masked: masking fails with `InvalidOperationException` when the base member holds a value, instead of returning it.
- A type with decorated members that applies to the context and is serialized by its own type-level `JsonConverter` (not through the object contract) makes masking fail with `InvalidOperationException`, because its members cannot be located in the JSON.

A computed member under a class-level `[PII]`, `[SensitiveData]` or `[MaskInLogs]` fails closed in the same way.

**Non-string decorated properties (fail closed)**: a property decorated `[PII]` or `[SensitiveData]` whose type is not `string` cannot be masked, so masking fails with `InvalidOperationException` in every context (response, audit and log), whatever the value, `null` or default included. The pipeline returns `pii.masking_failed`, the audit path returns `audit.masking_failed`, and `LogMasked` writes `[MASKING FAILED]`. The audit result holds when the registered `IPiiMasker` is `PIIMasker` (`AddEncinaPII` registers it). With `DefaultSensitiveDataRedactor` the audit path does not consult the `[PII]` and `[SensitiveData]` attributes at all, for `string` properties either; it redacts by JSON field name (case-insensitive substring match against the default patterns, `GlobalSensitiveFields` and `[Auditable(SensitiveFields)]`). The message names the property, the declaring type and the attribute, never a value. The same applies to collections (`List<string>`, `string[]`), nested objects and interface-typed decorated members, which are not masked yet. A class-level `[PII]`, `[SensitiveData]` or `[MaskInLogs]` covers `string` properties only, and non-string members under it stay untouched.

**Limit**: response masking does not cover streamed responses yet; tracked in [#1840](https://github.com/dlrivada/Encina/issues/1840).

Which code path logs which EventId:

| EventId | Logged by |
|---------|-----------|
| 50655 | Serialization or deserialization (`JsonException`) while masking a type that has PII-decorated properties, in `MaskObject<T>`, `MaskForAudit<T>` and `MaskForLog<T>` (which logs 50655 first, then 50663); the exception is rethrown |
| 50652 | `MaskObject<T>` on any failure (including the `JsonException` already logged as 50655, and the `InvalidOperationException` for a value that could not be applied to the copy); the exception is rethrown |
| 50661 | `Mask(value, pattern)` and `[PII(Pattern = ...)]`: invalid pattern, invalid timeout or match timeout; only the pattern length is logged, and the whole value is masked |
| 50662 | `MaskForAudit<T>` and `MaskForAudit(object)` on any failure; the exception is rethrown. A `JsonException` inside the `MaskForAudit<T>` property path logs 50655 first. A get-only or computed `string` property decorated `[PII]` or `[SensitiveData]` (or covered by a class-level one) makes it throw `InvalidOperationException` when the deserializer does not populate the property, so the unmasked copy is never returned; this exception logs only 50662, without 50655 |
| 50663 | `MaskForLog<T>` on any failure, including a non-`string` or get-only `[MaskInLogs]` property; the exception is rethrown and the log helpers write `[MASKING FAILED]`. A `JsonException` in the `MaskForLog<T>` property path logs 50655 first |
| 50664 | `PIIOptionsValidator` when `PIIOptions.MaskInLogs` is `false`; one warning per service provider (an instance flag on the singleton validator, not one per process) |
| 50658 | `PIIMaskingPipelineBehavior` when masking the response fails (see above) |

---

## Audit Trail Integration

`PIIMasker` implements `IPiiMasker` from `Encina.Security.Audit`, enabling automatic PII redaction in audit entries:

```csharp
// Both interfaces resolve to the same singleton instance
var piiMasker = provider.GetRequiredService<IPIIMasker>();
var auditMasker = provider.GetRequiredService<IPiiMasker>();
// piiMasker == auditMasker (same instance)
```

`AddEncinaPII()` registers `PIIMasker` as `IPiiMasker` in either registration order relative to `AddEncinaAudit`. The audit module requires an `IPiiMasker` and stops the host at startup without one (see [Troubleshooting: the host stops at startup](audit-tracking.md#troubleshooting-the-host-stops-at-startup)), so this registration is what satisfies it.

The audit entry factory masks the stored `RequestPayload` and `ResponsePayload` (when `IncludeRequestPayload` or `IncludeResponsePayload` is on) and the payload hash through the registered `IPiiMasker`, including `PIIMasker`.

**Limitation with `PIIMasker`:** only `DefaultSensitiveDataRedactor` masks the payload at the JSON level and honors `[Auditable(SensitiveFields = ...)]` and `OperationAuditOptions.GlobalSensitiveFields`. Any other `IPiiMasker`, including `PIIMasker` from `AddEncinaPII()`, is called as `MaskForAudit(object)` and does not receive those field lists. With `PIIMasker`, a field that is named in `SensitiveFields` or `GlobalSensitiveFields` but is not marked `[PII]` is stored as is in `RequestPayload` and `ResponsePayload`. Mark every personal-data property with `[PII]`, or register `DefaultSensitiveDataRedactor` when you rely on the field lists.

When masking or serialization fails, `MaskForAudit` throws instead of returning the unmasked object (the failure is logged with EventId 50662 and a redacted exception). The audit module fails closed: `DefaultOperationAuditEntryFactory` catches the exception and returns a Left `audit.masking_failed` (`OperationAuditErrors.MaskingFailedCode`; details `requestType` and `cause`, the exception type name only) from `IOperationAuditEntryFactory.Create`, which returns `Either<EncinaError, OperationAuditEntry>`. `AuditPipelineBehavior` logs that Left (EventId 50212), and nothing is stored. Under the default `OperationAuditFailureMode.FailClosed` it also returns the Left as the request's result, but only when the request itself succeeded: a handler's own Left is returned unchanged, and a handler exception or cancellation is rethrown. Under `BestEffort` the handler's result is returned unchanged.

---

## Logging Extensions

Mask PII before it reaches log sinks:

```csharp
// Level-aware — skips masking when log level is disabled
logger.LogInformationMasked(masker, "User registered: {@User}", user);
logger.LogWarningMasked(masker, "Failed login for: {@User}", user);
logger.LogErrorMasked(masker, "Error processing: {@Order}", order);

// Custom level
logger.LogMasked(masker, LogLevel.Debug, "Debug data: {@Data}", data);
```

Each helper calls `IPIIMasker.MaskForLog<T>(T)` on the object before it reaches the logger, so `[MaskInLogs]` properties are masked (see [`[MaskInLogs]`](#maskinlogs--log-only-masking)). The signature is `LogErrorMasked<T>(this ILogger, IPIIMasker, string, T) where T : class`; there is no overload that takes an exception.

**Safety**: If masking fails, the log entry carries `[MASKING FAILED]` instead of the raw data — the unmasked values are never logged, and the log call is not dropped. The one exception is `OutOfMemoryException`: it is the only type the catch clauses of the helper and of `MaskForLog` leave out, so it propagates to the caller and produces neither the `[MASKING FAILED]` entry nor the masking-failure warnings. For every other masking failure, `MaskForLog` logs one warning (EventId 50663: the type name, plus the exception type and stack trace, never its message) and rethrows; the helper catches it and writes a second warning without an EventId, `PII masking failed during logging for type {TypeName}` (again the exception type and stack trace, never the message). Such a line therefore produces the `[MASKING FAILED]` entry plus those two warnings, and one more entry, the 50655 error, when a `JsonException` logs first (four entries in total).

Null data is the one case that differs. `MaskForLog` checks the object for null before its `try` block, so it throws `ArgumentNullException` without the 50663 warning. The helper still catches it, so the line produces the `[MASKING FAILED]` entry plus only the helper's own warning (two entries).

**Limit**: only the `*Masked` helpers mask. A plain `logger.LogInformation("{@Cmd}", cmd)` writes the object unmasked, by design.

---

## Custom Strategies

### Implement `IMaskingStrategy`

```csharp
public sealed class PhoneLastSixStrategy : IMaskingStrategy
{
    public string Apply(string value, MaskingOptions options)
    {
        var digits = new string(value.Where(char.IsDigit).ToArray());
        if (digits.Length < 6) return new string(options.MaskCharacter, value.Length);
        return new string(options.MaskCharacter, digits.Length - 6)
            + digits[^6..];
    }
}
```

### Register via Options

```csharp
services.AddEncinaPII(options =>
{
    options.AddStrategy<PhoneLastSixStrategy>(PIIType.Phone);
});
```

The custom strategy is resolved from DI — register it as a service if it has dependencies.

---

## Observability

### OpenTelemetry Tracing

Activities created under `Encina.Security.PII` ActivitySource:

| Activity | Tags |
|----------|------|
| `PII.MaskObject` | `pii.type_name`, `pii.property_count`, `pii.masked_count`, `pii.outcome` |
| `PII.MaskProperty` | `pii.property_name`, `pii.type`, `pii.strategy` |
| `PII.ApplyStrategy` | `pii.mode`, `pii.type` |

### Metrics

Instruments under `Encina.Security.PII` Meter:

| Instrument | Type | Description |
|------------|------|-------------|
| `pii.masking.operations` | Counter | Total masking operations |
| `pii.masking.properties` | Counter | Properties masked |
| `pii.masking.errors` | Counter | Masking failures |
| `pii.masking.duration` | Histogram | Operation duration (ms) |
| `pii.pipeline.operations` | Counter | Pipeline-level masking operations |

---

## Health Check

```csharp
services.AddEncinaPII(options =>
{
    options.AddHealthCheck = true;
});
```

The `PIIHealthCheck` verifies:

1. **Service resolution** — `IPIIMasker` is resolvable from DI
2. **Strategy availability** — all 9 built-in strategies are registered
3. **Masking probe** — masks a test email and verifies the output differs from input

Returns `Healthy`, `Degraded` (some strategies missing), or `Unhealthy` (critical failure).

---

## Error Handling

| Error Code | Description | Metadata |
|------------|-------------|----------|
| `pii.masking_failed` | Masking the response failed; `PIIMaskingPipelineBehavior` returns this error (`PIIErrors.MaskingFailed`) instead of the unmasked response | `typeName`, `stage` |
| `pii.strategy_not_found` | No strategy for PIIType | `piiType` |
| `pii.invalid_configuration` | Invalid options | `stage` |

---

## Testing

### Unit Testing with Mocks

```csharp
var masker = Substitute.For<IPIIMasker>();
masker.Mask("user@example.com", PIIType.Email).Returns("u***@example.com");
masker.MaskObject(Arg.Any<UserResponse>()).Returns(callInfo =>
{
    var original = callInfo.Arg<UserResponse>();
    return original with { Email = "u***@example.com" };
});
```

### Integration Testing with Real DI

```csharp
var services = new ServiceCollection();
services.AddEncinaPII();
var provider = services.BuildServiceProvider();
var masker = provider.GetRequiredService<IPIIMasker>();

var result = masker.Mask("user@example.com", PIIType.Email);
Assert.Contains("***", result);
Assert.Contains("@example.com", result);
```

---

## Troubleshooting

### Properties Not Being Masked

- Verify the property has a `[PII]` or `[SensitiveData]` attribute (`[MaskInLogs]` masks only in the log context, so it does not apply to responses or audit entries)
- Only `string` properties that the JSON copy can write back (a public setter, `init` or a constructor parameter bound to the property) can be masked. A get-only property, a private-set property, or a computed string member under a class-level `[PII]` or `[SensitiveData]` makes masking fail with `InvalidOperationException` (the pipeline returns `pii.masking_failed`) instead of being ignored. A property renamed with `[JsonPropertyName]` is located under its JSON key and masked; a get-only member without an attribute whose JSON name matches a sensitive field pattern fails the same way when it has a value (see [Sensitive Field Patterns](#sensitive-field-patterns))
- A `[PII]` or `[SensitiveData]` property whose type is not `string` is not skipped: masking fails closed with `InvalidOperationException` in every context (pipeline `pii.masking_failed`, audit `audit.masking_failed`, `LogMasked` writes `[MASKING FAILED]`), whatever the value. The message names the property, declaring type and attribute. Collections (`List<string>`, `string[]`), nested objects and interface-typed decorated members fail the same way. The audit result applies only when the registered `IPiiMasker` is `PIIMasker`; see the audit qualification above. Change the property to `string`, or remove the attribute. A class-level `[PII]`, `[SensitiveData]` or `[MaskInLogs]` covers `string` properties only, and non-string members under it stay untouched; a non-string property with `[PII]` plus `[MaskInLogs]` still fails in all contexts
- The only opt-outs are `PIIOptions.MaskInResponses`, `MaskInAuditTrails` and `MaskInLogs` set to `false`
- `PIIOptions.MaskInResponses` must be `true` (default)
- Check if the response is on the error path (`Either.Left` bypasses masking)

### Performance Considerations

- Property metadata is cached per type via `ConcurrentDictionary` — first access incurs reflection cost, subsequent calls are O(1) lookup
- JSON serialization creates a deep copy — for hot paths with large objects, consider disabling response masking and using `Mask(string, PIIType)` directly
- Hash mode computes HMAC-SHA256 — slightly slower than Partial/Full but deterministic for a given key

### Masking Not Applied in Logs

- Ensure `PIIOptions.MaskInLogs = true`; with `false`, `MaskForLog` returns the object unmasked and one warning (EventId 50664) is logged per service provider
- A `[MaskInLogs]` property is masked only by `MaskForLog` and the `PIILoggerExtensions` methods, never by `MaskObject` or `MaskForAudit`; see [`[MaskInLogs]`](#maskinlogs--log-only-masking)
- A log line that shows `[MASKING FAILED]` means masking threw; the usual causes are a `[MaskInLogs]` property that is not a `string`, or a get-only or computed `string` property that the deserializer does not populate (decorated directly or under a class-level `[MaskInLogs]`). Look for the warning with EventId 50663 (and 50655 before it for a serialization failure) and for the helper's own warning `PII masking failed during logging for type {TypeName}`
- Use `PIILoggerExtensions` methods (`LogInformationMasked`, etc.) — standard `ILogger` methods don't mask, so `logger.LogInformation("{@Cmd}", cmd)` writes the object as is
- If the log level is disabled, masking is skipped for performance

## Performance

<!-- docref-table: bench:security/*-partial -->
<!-- /docref-table -->

<!-- docref-table: bench:security/mask-* -->
<!-- /docref-table -->

*See [security benchmark results](../benchmarks/security-benchmark-results.md) for detailed analysis.*
