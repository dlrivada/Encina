---
title: "EU AI Act Compliance in Encina"
layout: default
parent: "Features"
---

# EU AI Act Compliance in Encina

This guide explains how to enforce EU AI Act (EU 2024/1689) requirements declaratively at the CQRS pipeline level using the `Encina.Compliance.AIAct` package. Compliance validation operates independently of the transport layer, ensuring consistent enforcement across all entry points.

## Table of Contents

1. [Overview](#overview)
2. [The Problem](#the-problem)
3. [The Solution](#the-solution)
4. [Quick Start](#quick-start)
5. [HighRiskAI Attribute](#highrisk-ai-attribute)
6. [RequireHumanOversight Attribute](#requirehumanoversight-attribute)
7. [AITransparency Attribute](#aitransparency-attribute)
8. [Risk Classification](#risk-classification)
9. [Prohibited Practices](#prohibited-practices)
10. [Human Oversight](#human-oversight)
11. [Transparency Obligations](#transparency-obligations)
12. [Data Quality Validation](#data-quality-validation)
13. [Technical Documentation](#technical-documentation)
14. [Auto-Registration](#auto-registration)
15. [Configuration Options](#configuration-options)
16. [Enforcement Modes](#enforcement-modes)
17. [Observability](#observability)
18. [Health Check](#health-check)
19. [Error Handling](#error-handling)
20. [Best Practices](#best-practices)
21. [Testing](#testing)
22. [FAQ](#faq)

---

## Overview

Encina.Compliance.AIAct provides attribute-based EU AI Act compliance enforcement at the CQRS pipeline level:

| Component | Description |
|-----------|-------------|
| **`[HighRiskAI]` Attribute** | Marks request types as high-risk AI operations with category and system ID (Art. 6) |
| **`[RequireHumanOversight]` Attribute** | Declares that a request needs human oversight (Art. 14) |
| **`IHumanOversightGate`** | Your approval check, asked before a request that needs oversight runs |
| **`[AITransparency]` Attribute** | Declares transparency obligations with disclosure text (Art. 13/50) |
| **`AIActCompliancePipelineBehavior`** | Pipeline behavior that evaluates all AI Act attributes and compliance checks |
| **`IAIActClassifier`** | Risk classification, prohibited practice detection, and compliance evaluation |
| **`IAISystemRegistry`** | Central registry for AI system registrations with reclassification history |
| **`IAIActComplianceValidator`** | Generic validation across request types with attribute-based system ID resolution |
| **`IHumanOversightEnforcer`** | Review-requirement check and human decision recording |
| **`IDataQualityValidator`** | Training data quality assessment with bias detection (Art. 10) |
| **`IAIActDocumentation`** | Technical documentation generation and updates (Art. 11) |
| **`AIActOptions`** | Configuration for enforcement mode, auto-registration, health check |

### Why Pipeline-Level AI Act Compliance?

| Benefit | Description |
|---------|-------------|
| **Automatic enforcement** | Compliance is validated whenever a decorated request enters the pipeline |
| **Declarative** | AI Act requirements live with the request types, not scattered across services |
| **Transport-agnostic** | Same compliance enforcement for HTTP, message queue, gRPC, and serverless |
| **Prohibited practices blocked** | A practice (Art. 5) declared on the system registration is blocked in both Block and Warn mode |
| **Pluggable** | Replace any default service (registry, classifier, oversight) with custom implementations |
| **Observable** | Every check emits OpenTelemetry traces, metrics, and structured log events |

---

## The Problem

The EU AI Act (EU 2024/1689) mandates that AI systems be classified by risk level, with specific obligations for each tier. High-risk systems require human oversight, transparency disclosures, technical documentation, and data quality guarantees. Prohibited practices must never be deployed.

Without a framework-level solution, compliance logic scatters across controllers, services, and middleware — creating gaps, inconsistencies, and audit risks.

## The Solution

Encina.Compliance.AIAct centralizes AI Act compliance at the CQRS pipeline level:

1. **Decorate** request types with `[HighRiskAI]`, `[RequireHumanOversight]`, `[AITransparency]`
2. **Configure** enforcement mode (Block/Warn/Disabled) and auto-registration
3. **The pipeline** validates compliance before request execution
4. **Non-compliant requests** return `EncinaError` (Block mode) or log warnings (Warn mode)
5. **Prohibited practices** declared on the system registration are blocked in Block and Warn mode (`Disabled` skips all checks)

---

## Quick Start

```csharp
// 1. Register services in Program.cs / Startup.cs
services.AddEncinaAIAct(options =>
{
    options.EnforcementMode = AIActEnforcementMode.Block;
    options.AutoRegisterFromAttributes = true;
    options.AssembliesToScan.Add(typeof(Program).Assembly);
});

// Your approval check (see Human Oversight); without one, step 3 is refused
services.AddScoped<IHumanOversightGate, MyOversightGate>();

// 2. Decorate your request types
[HighRiskAI(Category = AISystemCategory.EmploymentWorkersManagement, SystemId = "cv-screener")]
[RequireHumanOversight(Reason = "Employment decisions require human review")]
[AITransparency("This screening result was generated by AI.")]
public sealed record ScreenCandidateCommand(string CandidateId) : ICommand<ScreeningResult>;

// 3. Send the command — it runs only if the gate approves it
var result = await encina.Send(new ScreenCandidateCommand("C-001"));
result.Match(
    Right: screening => /* compliant, proceed */,
    Left: error => /* refused: error.GetCode() is an "aiact." code or your gate's own code */
);
```

---

## HighRiskAI Attribute

Marks a request type as a high-risk AI operation per Art. 6 and Annex III.

```csharp
// Basic usage with category
[HighRiskAI(Category = AISystemCategory.CriticalInfrastructure)]
public sealed record MonitorPowerGridCommand(string GridId) : ICommand<GridStatus>;

// With explicit system ID (overrides auto-generated ID based on type name)
[HighRiskAI(Category = AISystemCategory.BiometricIdentification, SystemId = "face-match-v2")]
public sealed record IdentifyPersonCommand(byte[] FaceData) : ICommand<IdentityMatch>;
```

### AI System Categories (Annex III)

| Category | Description |
|----------|-------------|
| `BiometricIdentification` | Biometric identification and categorization |
| `CriticalInfrastructure` | Management of critical infrastructure |
| `EducationVocationalTraining` | Education and vocational training |
| `EmploymentWorkersManagement` | Employment, workers management, self-employment |
| `EssentialServices` | Access to essential private/public services |
| `LawEnforcement` | Law enforcement |
| `MigrationAsylumBorderControl` | Migration, asylum, and border control |
| `JusticeAndDemocracy` | Administration of justice and democratic processes |
| `SafetyComponentOfProduct` | Safety component of a product |
| `GeneralPurposeAI` | General-purpose AI systems |
| `EmotionRecognition` | Emotion recognition systems |
| `BiometricCategorisation` | Biometric categorization systems |

---

## RequireHumanOversight Attribute

Declares that a request needs human oversight before it is executed (Art. 14). See [Human Oversight](#human-oversight) for how the pipeline enforces it.

```csharp
[HighRiskAI(Category = AISystemCategory.EssentialServices, SystemId = "loan-approver")]
[RequireHumanOversight(Reason = "Loan decisions above €50k require human approval")]
public sealed record ApproveLoanCommand(string ApplicationId, decimal Amount) : ICommand<LoanDecision>;
```

The attribute alone is enough: in Block mode, a request type that carries it is held for oversight, with or without `[HighRiskAI]` or a `SystemId`. If you set a `SystemId`, register that system in `IAISystemRegistry` (auto-registration reads only `[HighRiskAI]`): with the default validator, an unregistered system is a violation, refused in Block mode before the gate is asked.

Human decisions are recorded via `IHumanOversightEnforcer`. Recording a decision does not by itself let a request through: the pipeline only asks `IHumanOversightGate`.

```csharp
var enforcer = serviceProvider.GetRequiredService<IHumanOversightEnforcer>();

// Record a human decision
await enforcer.RecordHumanDecisionAsync(new HumanDecisionRecord
{
    DecisionId = Guid.NewGuid(),
    SystemId = "loan-approver",
    ReviewerId = "reviewer-42",
    ReviewedAtUtc = DateTimeOffset.UtcNow,
    Decision = "approved",
    Rationale = "Risk assessment within acceptable parameters"
});
```

A gate must not base its decision on `IHumanOversightEnforcer.HasHumanApprovalAsync`. The default enforcer returns `true` when a decision with that ID exists, without reading its outcome, so a rejected decision also returns `true`. The method takes only a decision ID, so it does not bind the decision to a system or a request.

---

## Human Oversight

A request requires human oversight when its type carries `[RequireHumanOversight]` or its compliance result asks for it. In Block mode, such a request runs only when the registered `IHumanOversightGate` returns `Right`. No gate is registered by default, so the request is refused with `aiact.human_oversight_not_configured` (category Internal). A `Left` from your gate is returned to the caller unchanged. A system registered as high risk requires oversight, so `[HighRiskAI]` alone (auto-registered as high risk) also needs the gate.

A failed oversight lookup denies the request: the default `IAIActComplianceValidator` asks `IHumanOversightEnforcer.RequiresHumanReviewAsync` for a registered, non-prohibited system (a prohibited one is denied with `aiact.prohibited_use` without asking), and if a custom enforcer returns `Left` there, the pipeline returns `aiact.validator_error` in Block and Warn mode alike.

This example approves only `ApproveLoanCommand` and refuses every other request type; your gate must handle each request that needs oversight, such as the Quick Start's `ScreenCandidateCommand`.

`HumanOversightGateContext` carries no tenant or user, so the gate takes them from `IRequestContextAccessor.RequestContext` and refuses when either is missing. The person who sends the request must not be its approver. The library does not check this: the gate enforces it, here by passing the requester's ID to the approvals store, which must ignore approvals given by that user. For a service or background job the ID is `service:<name>`, so excluding it does not exclude a person who started the work. The example assumes a multi-tenant application: without a tenant it refuses every request.

```csharp
// ILoanApprovals is an application interface, not part of Encina
public sealed class MyOversightGate(
    ILoanApprovals approvals,
    IRequestContextAccessor contextAccessor) : IHumanOversightGate
{
    public async ValueTask<Either<EncinaError, Unit>> EnsureApprovedAsync(
        HumanOversightGateContext context,
        CancellationToken cancellationToken)
    {
        var caller = contextAccessor.RequestContext;

        // Refuse without a tenant or a user. Otherwise spend one approval of this tenant,
        // application and amount that someone other than the requester gave.
        if (caller?.TenantId is { Length: > 0 } tenantId
            && caller.UserId is { Length: > 0 } requesterId
            && context.Request is ApproveLoanCommand command
            && await approvals.TryConsumeAsync(
                tenantId, command.ApplicationId, command.Amount,
                excludedApproverId: requesterId, cancellationToken))
        {
            return Unit.Default;
        }

        return EncinaErrors.Create(
            code: "loan.approval_missing",
            category: ErrorCategory.Forbidden,
            message: "No human approval for this request.");
    }
}

services.AddScoped<IHumanOversightGate, MyOversightGate>();
```

`HumanOversightGateContext` carries `Request`, `SystemId`, `RequestTypeName`, `CorrelationId` and `Reason`. Binding an approval to the request, and making it single use, are the gate's responsibility. A later pipeline step or the handler can still fail after a single-use approval has been consumed, so decide whether a retry needs a new approval. The review workflow is planned in [#839](https://github.com/dlrivada/Encina/issues/839).

Warn mode lets such a request run without calling the gate and logs it at Warning with the code `aiact.human_oversight_required`. Disabled mode checks nothing.

---

## AITransparency Attribute

Declares transparency obligations per Art. 13 and Art. 50. They are informational: the pipeline logs them and never refuses a request because of them.

```csharp
// AI-generated content disclosure
[AITransparency("This content was generated by AI.")]
public sealed record GenerateReportCommand(string Topic) : ICommand<Report>;

// Deepfake disclosure
[AITransparency("This image has been synthetically generated.",
    ObligationType = TransparencyObligationType.Deepfakes)]
public sealed record GenerateImageCommand(string Prompt) : ICommand<Image>;

// Chatbot interaction disclosure
[AITransparency("You are interacting with an AI assistant.",
    ObligationType = TransparencyObligationType.ChatbotInteraction)]
public sealed record ChatCommand(string Message) : ICommand<ChatResponse>;
```

---

## Prohibited Practices

The `ProhibitedPractice` enum has 11 members, one for every point of Art. 5(1) as amended by Regulation (EU) 2026/1744. The `GetArticlePoint()` extension method returns the point of a member. A practice is blocked when the application declares it on the registered `AISystemRegistration.ProhibitedPractices`; this happens in Block and Warn mode (see [Enforcement Modes](#enforcement-modes)).

| Practice | Art. 5(1) point | Description | Applies from |
|----------|-----------------|-------------|--------------|
| `SubliminalManipulation` | (a) | Subliminal or manipulative/deceptive techniques | 2 Feb 2025 |
| `VulnerabilityExploitation` | (b) | Exploiting vulnerabilities due to age, disability or social/economic situation | 2 Feb 2025 |
| `NonConsensualIntimateDeepfakes` | (ba) | Generating or manipulating intimate content of an identifiable person without consent | 2 Dec 2026 |
| `ChildSexualAbuseMaterial` | (bb) | Generating or manipulating child sexual abuse material | 2 Dec 2026 |
| `SocialScoring` | (c) | Social scoring | 2 Feb 2025 |
| `PredictivePolicing` | (d) | Individual predictive policing based solely on profiling | 2 Feb 2025 |
| `UntargetedFacialScraping` | (e) | Untargeted scraping of facial images from the internet or CCTV | 2 Feb 2025 |
| `EmotionRecognitionWorkplace` | (f) | Emotion recognition in the workplace | 2 Feb 2025 |
| `EmotionRecognitionEducation` | (f) | Emotion recognition in educational institutions | 2 Feb 2025 |
| `BiometricCategorisation` | (g) | Biometric categorisation inferring sensitive attributes | 2 Feb 2025 |
| `RealTimeBiometricPublicSpaces` | (h) | Real-time remote biometric identification in public spaces for law enforcement | 2 Feb 2025 |

The library has no date logic: the dates above are legal context, and the application decides when to declare a practice on a registration.

---

## Configuration Options

```csharp
services.AddEncinaAIAct(options =>
{
    // Enforcement mode
    options.EnforcementMode = AIActEnforcementMode.Block;

    // Auto-registration from [HighRiskAI] attributes
    options.AutoRegisterFromAttributes = true;
    options.AssembliesToScan.Add(typeof(Program).Assembly);

    // Health check registration
    options.AddHealthCheck = true;
});
```

---

## Enforcement Modes

| Mode | Non-Compliant Behavior | Prohibited Practices |
|------|----------------------|---------------------|
| **Block** | Returns `EncinaError` (request rejected) | Declared practice blocked |
| **Warn** | Logs warning, request proceeds | Declared practice blocked |
| **Disabled** | No compliance checks (passthrough) | Not checked |

A request that requires human oversight is also refused in Block mode unless the gate approves it; Warn mode logs it and lets it run (see [Human Oversight](#human-oversight)).

Requests without an AI Act attribute are skipped in every mode. A declared prohibited practice is blocked only for a registered AI system that the request resolves to; an unresolvable system id or an unregistered system is not checked for prohibited practices.

---

## Observability

### OpenTelemetry Tracing

Activities are created under the `Encina.Compliance.AIAct` ActivitySource:

- `aiact.pipeline` — Full pipeline behavior execution
- `aiact.classify` — Risk classification
- `aiact.evaluate` — Compliance evaluation

### Metrics

Instruments under the `Encina.Compliance.AIAct` Meter:

- `aiact.pipeline.total` — Total pipeline invocations
- `aiact.pipeline.blocked` — Blocked requests (violations or prohibited)
- `aiact.pipeline.duration` — Pipeline execution duration (ms)

### Structured Logging

EventIds 9500-9599 registered in `EventIdRanges.ComplianceAIAct`:

- Pipeline start/complete/skip
- Compliance check results
- Prohibited use detection
- Enforcement mode warnings

---

## Health Check

The `AIActHealthCheck` evaluates:

| Check | Healthy | Degraded | Unhealthy |
|-------|---------|----------|-----------|
| AIActOptions configured | ✅ | — | ❌ Missing |
| IAISystemRegistry registered | ✅ | — | ❌ Missing |
| Registry has ≥1 system | ✅ | ⚠️ Empty | — |
| IAIActClassifier registered | ✅ | ⚠️ Missing | — |
| Enforcement mode enabled | ✅ | ⚠️ Disabled | — |

Enable via:

```csharp
options.AddHealthCheck = true;
```

Tags: `encina`, `aiact`, `compliance`, `ready`

---

## Error Handling

All errors follow the Railway Oriented Programming pattern with `Either<EncinaError, T>`:

```csharp
var result = await encina.Send(new ScreenCandidateCommand("C-001"));
result.Match(
    Right: screening => HandleSuccess(screening),
    Left: error => error.GetCode().IfNone("") switch
    {
        "aiact.prohibited_use" => HandleProhibitedUse(error),
        "aiact.compliance_validation_failed" => HandleViolations(error),
        "aiact.human_oversight_not_configured" => HandleMissingGate(error),
        "aiact.validator_error" => HandleValidatorFailure(error),
        "loan.approval_missing" => HandleOversightRequired(error), // your gate's own code
        _ => HandleGenericError(error)
    }
);
```

`aiact.human_oversight_required` appears in the Warning log when oversight is skipped (Warn mode); the pipeline does not return it.

---

## Best Practices

1. **Start with Warn mode** during development, switch to Block for production
2. **Always use explicit SystemId** on `[HighRiskAI]` for stable registry keys
3. **Combine attributes** — a single request can have `[HighRiskAI]` + `[RequireHumanOversight]` + `[AITransparency]`
4. **Never bypass Art. 5 on purpose** — a prohibited practice is blocked when it is declared on a registered AI system that the request resolves to. Nothing is detected in `Disabled` mode, for a request with no AI Act attribute, for a request whose system id cannot be resolved, or for a system that is not registered, so do not rely on those paths to get around a prohibited practice (see [Enforcement Modes](#enforcement-modes)). A custom `IAIActComplianceValidator` decides for itself, so it must keep blocking declared prohibited practices
5. **Register custom implementations** before calling `AddEncinaAIAct()` to override defaults (TryAdd semantics)
6. **Use auto-registration** for consistent registry population across deployments

---

## Testing

```csharp
// Use InMemoryAISystemRegistry for unit tests
// FakeTimeProvider comes from package Microsoft.Extensions.TimeProvider.Testing
// using Microsoft.Extensions.Time.Testing;
// A parameterless FakeTimeProvider starts at 2000-01-01, so pass an explicit start
var registry = new InMemoryAISystemRegistry(new FakeTimeProvider(TimeProvider.System.GetUtcNow()));
await registry.RegisterSystemAsync(new AISystemRegistration
{
    SystemId = "test-system",
    Name = "Test System",
    Category = AISystemCategory.EmploymentWorkersManagement,
    RiskLevel = AIRiskLevel.HighRisk,
    RegisteredAtUtc = DateTimeOffset.UtcNow
});

// Use DefaultHumanOversightEnforcer for in-memory oversight tracking
var enforcer = new DefaultHumanOversightEnforcer();

// Mock IAIActComplianceValidator with NSubstitute for pipeline behavior tests
var validator = Substitute.For<IAIActComplianceValidator>();
```

---

## FAQ

**Q: Can I disable prohibited practice blocking?**
A: Not in Block or Warn mode: a prohibited practice declared on a registered AI system that the request resolves to is blocked in both. Setting `EnforcementMode` to `Disabled` skips all AI Act checks, including this one, so use it only where the AI Act does not apply (for example in tests).

**Q: What happens if a request has no AI Act attributes?**
A: It bypasses all compliance checks with zero overhead. The pipeline behavior short-circuits immediately.

**Q: Can I use this without the pipeline behavior?**
A: Yes. The `IAIActClassifier`, `IAISystemRegistry`, and `IHumanOversightEnforcer` interfaces can be used directly for programmatic compliance checks.

**Q: Does this require a database?**
A: No. The default `InMemoryAISystemRegistry` uses `ConcurrentDictionary`. For production, implement `IAISystemRegistry` with your preferred persistence layer.
