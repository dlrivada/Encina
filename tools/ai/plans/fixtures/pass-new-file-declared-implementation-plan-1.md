# Implementation Plan: `Encina.Example` — new files declared by the plan

> **Issue**: self-test fixture
> **Status**: fixture for `tools/ai/plans/check-plan.ps1 -SelfTest`; the plan creates two source files and declares them in a `New files` line and in a `New file` table column, so it passes as a new plan

---

## Summary

Minimal plan whose new files are declared. **Provider category**: none.

New files: `src/Encina.Example/Example.cs`

| New file | Purpose |
|----------|---------|
| `src/Encina.Example/ExampleProcessor.cs` | The processor |

---

## Design Choices

<details>
<summary><strong>1. Package Placement — New package</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) New package** | Clean separation | One more package |
| **B) Extend core** | No new package | Bloats core |

### Chosen Option: **A — New package**

### Rationale

- Every feature is opt-in.

**Class:** Settled
**Settled by:** AGENTS.md section 1 (pay-for-what-you-use)
**Verified:** adversarial-reviewer 2026-10-17

</details>

<details>
<summary><strong>2. Domain Model — Records</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Sealed records** | Immutable | No inheritance |
| **B) Classes** | Flexible | Mutable |

### Chosen Option: **A — Sealed records**

### Rationale

- Entities are named per the naming rules.

Class: Trivial
Settled by: AGENTS.md section 4 (naming)
Verified: adversarial-reviewer 2026-10-17

</details>

<details>
<summary><strong>3. Configuration — Options class</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) Options class** | Standard | More types |
| **B) Fluent only** | Short | Hard to bind |

### Chosen Option: **A — Options class**

### Rationale

- Binds from configuration.

**Class:** Settled
**Settled by:** ADR-018 (cross-cutting integration)
**Verified:** adversarial-reviewer 2026-10-17

</details>

<details>
<summary><strong>4. Registration — Extension method</strong></summary>

### Options Considered

| Option | Pros | Cons |
|--------|------|------|
| **A) AddEncinaExample** | Discoverable | One more method |
| **B) Manual registration** | No method | Error-prone |

### Chosen Option: **A — AddEncinaExample**

### Rationale

- Registration completeness is proven by a DI test.

**Class:** Settled
**Settled by:** AGENTS.md section 3 (registration completeness)
**Verified:** adversarial-reviewer 2026-10-17

</details>

---

## Implementation Phases

### Phase 1: Core Models

<details>
<summary><strong>Tasks</strong></summary>

1. **`Example.cs`** — `src/Encina.Example/Example.cs`
   - Sealed record `Example(string Name)`
   - Used by `src/Encina.Example/ExampleProcessor.cs`, next to the existing `src/Encina.Messaging/Outbox/IOutboxStore.cs`

</details>

<details>
<summary><strong>Prompt for AI Agents — Phase 1</strong></summary>

```
You are implementing Phase 1 of Encina.Example (Issue #1).

CONTEXT:
- New package src/Encina.Example/

TASK:
Create the `Example` record.

KEY RULES:
- XML documentation on every public type

REFERENCE FILES:
- src/Encina/Either.cs
```

</details>

---

## Research

### Relevant Standards & Specifications

| Standard | Requirement | Key Details |
|----------|-------------|-------------|
| Example-1 | Example rule | Fixture only |

### Existing Encina Infrastructure to Leverage

| Component | Location | Usage |
|-----------|----------|-------|
| `Either<L, R>` | `Encina` core | Return type |

### Event ID Allocation

| Package | Range | Notes |
|---------|-------|-------|
| `Encina.Example` | 9990-9999 | Fixture only |

### Estimated File Count

| Category | Files | Notes |
|----------|-------|-------|
| Core | ~2 | Two source files |

### Pull Request Split

| PR | Files | Lines |
|----|-------|-------|
| PR-1 | `src/Encina.Example/Example.cs`, `src/Encina.Example/ExampleProcessor.cs`, `src/Encina.Example/Encina.Example.csproj`, `tests/Encina.UnitTests/Example/ExampleTests.cs`, `docs/plans/example-implementation-plan-1.md` | 250 |

---

## Combined AI Agent Prompts

<details>
<summary><strong>Full combined prompt for all phases</strong></summary>

```
PROJECT CONTEXT:
- Encina is a .NET 10 library.

IMPLEMENTATION OVERVIEW:
Phase 1: the `Example` record.

KEY PATTERNS:
- Either<EncinaError, T> everywhere.

REFERENCE FILES:
- src/Encina/Either.cs
```

</details>

---

## Cross-Cutting Integration Matrix

| # | Function | Status | Notes |
|---|----------|--------|-------|
| 1 | Caching | ❌ | Not applicable: no reads |
| 2 | OpenTelemetry | ✅ | Phase 1 |
| 3 | Structured Logging | ✅ | Phase 1 |
| 4 | Health Checks | ❌ | No dependency to check |
| 5 | Validation | ✅ | Phase 1 |
| 6 | Resilience | ❌ | No external calls |
| 7 | Distributed Locks | ❌ | No shared state |
| 8 | Transactions | ❌ | Single operation |
| 9 | Idempotency | ❌ | No duplicates |
| 10 | Multi-Tenancy | ⏭️ | Deferred to #2 |
| 11 | Module Isolation | ❌ | Not modular |
| 12 | Audit Trail | ❌ | No compliance impact |

---

## Next Steps

1. Review and approve this plan.
