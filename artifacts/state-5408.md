# State of #5408 (12:42 local, 2027-01-01)

Branch `fix/5408-aiact-oversight-lookup-fails-closed-v5`, rebased on origin/main 0d7af039b.

## Done

- Rebased onto origin/main without conflicts.
- Review fixes (64fc8c431): a prohibited result keeps `RequiresHumanOversight` from `[RequireHumanOversight]`, with a test; knowledge record wording.
- Property test for the attribute system id (869c802c2); manifest figures refreshed (1219e52dc).
- Follow-up issue file copied to `artifacts/issues/aiact-readme-error-codes.md`.
- `adversarial-reviewer`: no blocker, no major, three minors (two fixed, the closed date is left for the merge).

## Verified

- Red on parent (validator file from origin/main), unit filter `DefaultAIActComplianceValidatorTests`: 4 failed, 10 passed.
- AIAct filter with coverage: unit 156, guard 62, contract 30, property 22, all passed.
- SourceRules: 32 passed. `changelog-fragments.cs --check`: OK, 484 fragments.
- coverage-report: validator unit 97.44/95, guard 53.85/50, property 75.64/70; pipeline behavior meets unit, guard, contract. Classifier unit 94.74/98 (file untouched).
- `--check-justifications`: all 2740 justified (before the manifest text refresh).
- crap-gate `--enforce`: no changed method above 10.

## Left

- dotnet format on changed .cs files.
- Reviewer second look at the fixed parts.
- Delete bin/obj.
