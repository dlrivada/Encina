# Implementation Plan (WIP): idempotency for write requests forwarded through the BFF

> **Issue**: [#3620](https://github.com/dlrivada/Encina/issues/3620)
> **Type**: Feature
> **Status**: WIP, stopped on the maintainer's order. Research and decision register only; phases, research tables, combined prompt, matrix and coverage targets are not written, so `check-plan` does not pass.

---

## Summary

Carry a client's idempotency key (`X-Idempotency-Key`) to the write steps of an `Encina.BFF` aggregation (#383).

Facts read on `origin/main` (`123625a56`):

- `Encina.BFF` does not exist. The #383 plan composes reads, binds route values only (no body), and gives `[BffRoute]` an optional `Method`.
- A step dispatched inside an aggregator is a nested dispatch and carries no key (`RequestContext.ForNestedDispatch`). `DistributedIdempotencyPipelineBehavior` and `InboxPipelineBehavior` then run it **without** deduplication. A key reaches a step only through an explicit context (`context.WithIdempotencyKey(...)`).
- A non-empty key allows automatic retry of ambiguous failures (`OutboundRetryRules.AllowsAutomaticRetry`, used by `Encina.Polly` `RetryPipelineBehavior`). A key set on a step whose backend never receives it can duplicate a write.
- The cache entry is `{prefix}:{tenant}:{key}`, with no request type, user or payload (#3438, open, `needs-decision`).
- An exception or cancellation leaves a stuck in-progress entry, the claim is not atomic and cache errors fail open (#3439, open). Parallel fan-out cancels sibling steps, so #3439 should merge before this feature.
- `InboundRequestInfo.MaxIdempotencyKeyLength` is 255 and a longer inbound key is dropped silently, so `<clientKey>:<stepName>` can disable deduplication on an Encina backend.
- `<clientKey>:<stepName>` is not injective, and two routes with the same step name would share an entry.

## Design Choices

Draft register. Every Dilemma is recommended, pending the maintainer.

| Id | Choice | Options | Class | Recommendation or citation |
|----|--------|---------|-------|----------------------------|
| D1 | What counts as a forwarded write | A: routes with an unsafe `Method`, route values only. B: also add body binding. C: wait for a write pass-through feature | Dilemma | A |
| D2 | Key a step receives | A: derived per step. B: the client key unchanged | Dilemma | A (the issue's own Dilemma) |
| D3 | Inputs of the derived key | A: tenant (reserved `default` segment when tenancy is off), user, aggregator type, step name, client key. B: client key and step name | Dilemma | A (interacts with #3438) |
| D4 | Format of the derived key | A: fixed-length hash over length-prefixed inputs. B: concatenation, rejecting ambiguous or over-long values | Dilemma | A |
| D5 | Write route with no client key | A: refuse, `encina.bff.idempotency_key_required` (`InvalidRequest`, ADR-062 R3). B: run without deduplication | Dilemma | A |
| D6 | Anonymous caller on a write route | A: refuse (`Unauthenticated`, R6). B: derive without a user | Dilemma | A |
| D7 | How it is enabled | A: global option plus a per-step declaration naming the backend. B: global option only | Dilemma | A |
| D8 | Where the header is added | A: `DelegatingHandler` in `Encina.BFF`, per backend. B: generic handler in `Encina.Refit`. C: each request type | Dilemma | A |
| D9 | When a step gets a key | A: only when its backend has the forwarding handler, else startup fails. B: always | Dilemma | A (retry rule above) |
| D10 | `Optional()` on a write step | A: refused at startup. B: allowed | Dilemma | A |
| D11 | Duplicate-replay counter | A: count keyed steps now, replay counter after the outcome accessor of #334. B: wait for #334 | Dilemma | A |
| T1 | Off by default | One option | Settled | AGENTS.md section 1 (pay for what you use) |
| T2 | The key value is never logged or tagged by the BFF; logs carry route, client type, step and error code | One option | Trivial | #383 plan, Phase 5 task 1 |

## Next Steps

1. Finish the phases. Draft PR cut: (1) key deriver and forwarding handler, not wired, with unit, guard and property tests; (2) wiring in builder, executor, options, DI and endpoint, with a WireMock integration test and the changelog fragment (15 files at most); (3) diagnostics and documentation.
2. EventIds: inside `EventIdRanges.BFF`, from 6861 (6850-6858 are #383, 6859-6860 are #199).
3. Prerequisites: #383 sub-issues merged and its Dilemmas answered; #3439; align with #3438 and #334.
