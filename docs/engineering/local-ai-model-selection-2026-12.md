---
nav_exclude: true
---

# Local AI model selection, December 2026

> The record of the blind A/B that chose the free local model (Muse Glimmer 30B) on 2026-12-08, written for a maintainer or contributor who wants to know why the model changed, how it was measured, and how to repeat the measurement. Issue: #4923. The routing of work between the local and the paid model is in [`ai-task-routing.md`](ai-task-routing.md); the setup steps are in [`REPLICATION-GUIDE.md`](REPLICATION-GUIDE.md) §6.

## 1. Why this comparison was run

The free local model drafts, classifies and summarizes for the project (see [`ai-task-routing.md`](ai-task-routing.md)). Until this run, production was Qwen 3.8 27B served by `llama-server`. Newer local models were available, and the maintainer wanted to check them before the 1.0 push instead of staying with the incumbent by habit.

The question was narrow: which model, in which configuration, gives the fewest missing facts, wrong facts and skipped instructions on the tasks the project really gives the local model, at an acceptable speed?

## 2. Hardware and rules of the run

| Item | Value |
|---|---|
| GPU | One RTX 4090, 24 GB |
| CPU / RAM | i9-13900KS, 64 GB |
| OS | Windows 11 |
| Test server | `llama-server` on port 8090, one server and one configuration at a time |
| Production server | Port 8080, stopped for the run and restarted at the end |

Rules the harness enforces:

1. Strictly sequential: stop the production `llama-server` on 8080 first, check with `nvidia-smi` that the GPU is freed, then run one server and one configuration at a time on port 8090. Restart production at the end.
2. Each model is tuned from its own model card and vendor guides. The Qwen 3.8 production flags are never copied to another model.
3. One request at a time (`-np 1`); results are written to disk as each case ends, so a run can be resumed.

## 3. Candidates and configurations

The flags of every configuration are in `harness/models.json`; the sources behind each axis are in `TUNING-MATRIX.md`, both in the [raw data archive](#10-raw-data). The model families, as defined in `models.json`:

| Family | Model | Config prefix | Notes |
|---|---|---|---|
| Qwen 3.8 | Qwen 3.8 27B, UD-Q4_K_XL | `q38-*` | The production baseline; production flags, thinking off per request |
| Qwen4 | Qwen4 35B-A3B, UD-IQ4_XS (two shards) | `q4-*` | MTP speculative decoding, lazy loading of the n-gram table |
| Muse | Muse Glimmer 30B, Q4_K_M (plus the Q4_K_XL quant as `mu-xl-*`) | `mu-*` | Reasoning cannot be switched off, only reduced with `reasoning_strength`; DFlash drafter variant |
| Gemma 4 | Gemma 4 31B instruct, Q4_K_M (and a Q3_K_XL quant) | `ge-*` | MTP assistant model as drafter |

The harness holds 19 configurations. The selection ran in three stages:

| Stage | What it did | Source report |
|---|---|---|
| Phase 1 | Built llama.cpp-next (master of 2026-12-07, commit `8387d233a5c1024f236c53ce6d9dea8087deb535`, build 13063; it supports the Qwen4 and DFlash code paths), downloaded and hash-checked the GGUF files, wrote the cases and the harness, defined the 19 configurations | `PHASE1-REPORT.md` |
| Tuning | Ran each configuration on a 6-case L subset (L02, L05, L12, L17, L22, L27) and `llama-bench`, judged blind, ranked all 19 | `TUNING-MATRIX.md`, `TUNING-RESULTS.md`, `blind-tuning/` |
| A/B | Ran the four finalists on the full L, S and P suites, plus a paid baseline | `AB-RESULTS-2026-12-08.md` |

The four finalists, one per model family, plus the paid baseline:

| Config | Model and setting |
|---|---|
| `mu-low-dflash` | Muse Glimmer 30B, `reasoning_strength` low, DFlash drafter |
| `q4-think-mtp2` | Qwen4 35B-A3B, thinking on, MTP depth 2 |
| `ge-nothink-mtp2` | Gemma 4 31B, thinking off, MTP depth 2 |
| `q38-base` | Qwen 3.8 27B, production flags (the baseline) |
| Claude Haiku | Paid baseline through `claude -p --model haiku` |

## 4. The suites

| Suite | Cases | What a case is |
|---|---|---|
| L | 30 | Writing and classification tasks: one prompt with the inputs inlined, one answer |
| S | 10 | Agentic site-steward tasks: the real Encina agent definition, recorded site responses, tool use through opencode |
| P | 10 | Agentic priority-scoring tasks: tool use through opencode |
| M | 0 | Code changes. The cases could not be generated because a hook blocked the generator (#4922), so M was not measured |

Every case folder holds `brief.md`, `inputs/`, `expected.md`, `checklist.json` and `meta.json`. The checklist has three parts: `instruction_points` (what the answer must do), `key_facts` (facts with a regex pattern that must appear) and forbidden patterns (what must not appear).

## 5. The pipeline and the scripts

```mermaid
flowchart LR
    Q[queue.json] --> SEQ[run-sequence.ps1<br/>-StopProduction]
    SEQ -->|stop 8080, check VRAM| SRV[llama-server on 8090]
    SRV --> L[run-L.ps1<br/>direct API]
    SRV --> AG[run-agentic.ps1<br/>opencode]
    L --> R[results/config/suite/case]
    AG --> R
    HK[run-haiku.ps1] --> R
    R --> BS[score-blind.ps1<br/>anonymize + auto checks]
    BS --> RV[4 blind reviewers]
    RV --> REV[score-blind.ps1 -Reveal]
    REV --> SUM[results/summary-suite.csv]
    SEQ -->|at the end| PROD[restart production on 8080]
```

All scripts live in `C:\IA\model-ab\harness\` and are in the archive under `harness/`.

| File | What it does |
|---|---|
| `lib.ps1` | Shared helpers: config lookup, server start and stop (only a `llama-server` on port 8090 is ever stopped), health wait, `nvidia-smi` VRAM checks, the chat request, case discovery |
| `models.json` | The 19 configurations: model file, binary, server flags and per-request extras, with a source for each; also the drafters, the tuning lists and the tuning subset |
| `downloads.json` | The list of GGUF files to download (repo, path, size, SHA-256) |
| `download.ps1` | Downloads those files from the official Hugging Face repositories with resume and a SHA-256 check, logging to `logs/downloads.csv` |
| `gguf-info.ps1` | Reads GGUF header metadata on the CPU, without loading the model |
| `start-model.ps1` | Starts the server for one configuration on port 8090 and waits for `/health`; `-Print` only shows the command; refuses to run if the GPU is in use |
| `bench.ps1` | Runs `llama-bench` (prompt processing and token generation, with and without 8192 tokens of depth) for one configuration |
| `tune.ps1` | Builds and extends the tuning queue (`-Init`, `-Add`), scores tuning steps (`-Score`), queues the full A/B for chosen configurations (`-Promote`) |
| `_aggregate-tuning.ps1` | Joins the blind judgements of the tuning round with the key and the automatic checks into `blind-tuning/aggregate.csv` |
| `_anon-tuning.ps1` | Anonymizes the tuning outputs with labels A to S (the main blind script supports only eight labels) |
| `run-L.ps1` | Runs L cases through the OpenAI-compatible API, one request at a time; skips cases that already have a `meta.json` |
| `run-agentic.ps1` | Runs the agentic suites with opencode against port 8090, one case at a time, in a throwaway folder; records tool calls, tool errors, exit code and timing |
| `run-S.ps1`, `run-P.ps1`, `run-M.ps1` | Thin wrappers that call `run-agentic.ps1` with the suite |
| `run-sequence.ps1` | The queue driver: pre-flight, optional `-StopProduction`, VRAM checks, one server at a time, resumable, restores production at the end or on failure |
| `run-haiku.ps1` | The paid baseline: the same cases through `claude -p --model haiku` in print mode |
| `score-blind.ps1` | Two-step blind scoring: anonymize and run the automatic checks, then `-Reveal` |
| `queue.json` | The ordered list of steps (77 at the end: 57 tuning steps and 20 A/B steps) |
| `state/done/<step>.json` | One marker per finished step; a step with a marker is skipped on re-run |

## 6. How the scoring was blind

1. For each case, `score-blind.ps1` copied the answers to random labels (A to E). The key is in `blind/<suite>/key.json` and was opened only after scoring.
2. The script computed, per label: `missingFacts` (the `key_facts` regexes that did not match), `forbiddenHits`, loops, finish reason, tokens and seconds. In the L classification cases it also computed the agreement with the accepted labels (`classAgreement`).
3. Four independent Claude Sonnet reviewers (cases L01 to L15, L16 to L30, S, P) read each case's checklist and the answers. For each label they filled `omittedInstructionPoints` and `wrongFactsManual` in the case's `sheet.csv` and wrote a `notes.md`, without opening the key.
4. `score-blind.ps1 -Reveal` joined the sheets and the key into `results/summary-<suite>.csv`.

## 7. Incidents during the run and their fixes

Source: `AB-RUN-2026-12-08-DIAG.md`.

| Incident | Cause | Fix |
|---|---|---|
| The first S and P run returned empty results: 0 s, 0 tool calls | `run-agentic.ps1` started opencode through `cmd /c` with a quoting layout that `cmd` mangled, and the script counted the launch failure as a success | Fix 1: launch `%APPDATA%\npm\opencode.cmd` directly with `Start-Process`, and detect a launch failure (empty events file, or an error file with zero tool events). The invalid results were moved aside, not deleted, to `results\_invalid-2026-12-08` and `state\_invalid-2026-12-08` |
| `q4-think-mtp2` S05, S08 and S09 stopped the sequence | opencode exited non-zero although the run had produced tool events: the model session ended in an error state | Fix 2: a non-zero exit that still produced tool events is recorded as `endedWithError=true`, the sequence continues, and the case is scored as it is |
| The tuning subset reappeared in the L results | `run-L.ps1` skips a case that already has a `meta.json`, and six L cases per configuration had been run in the tuning stage with the same flags | Accepted: those six answers are valid and were reused; 24 cases per configuration were new |
| The GPU never reads zero after production is stopped | The desktop keeps about 2.9 GB in use (`logs/sequence.log`: `pre-flight ok (VRAM used 2937 MiB)`) | `run-sequence.ps1` stops production once with `-StopProduction`, then waits until VRAM is at or below 5500 MiB and no other compute process holds the GPU |

## 8. Results

Source: `AB-RESULTS-2026-12-08.md` and `results/summary-*.csv` in the archive. The "avg s" columns are the mean of the per-case `seconds` in each `meta.json`; the `medianSeconds` column of the summary CSVs is not the same figure and should not be read as the average. "Missing" is the automatic count of key facts not found, "omitted" and "wrong" are the manual counts from the blind reviewers. Lower is better in every column; the times are the average seconds per case.

| Config | L missing/270 | L omitted | L wrong | L avg s | S missing/80 | S omitted | S wrong | S avg s | P missing/52 | P omitted | P wrong | P avg s |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| mu-low-dflash | 30 | 14 | 18 | 9.6 | 0 | 5 | 0 | 51.2 | 0 | 6 | 0 | 55.1 |
| q4-think-mtp2 | 14 | 6 | 18 | 15.3 | 16 | 27 | 1 | 86.4 | 29 | 29 | 0 | 58.9 |
| q38-base (previous production) | 51 | 12 | 33 | 7.7 | 1 | 9 | 2 | 116.6 | 2 | 3 | 1 | 190.5 |
| ge-nothink-mtp2 | 68 | 10 | 22 | 9.9 | 4 | 12 | 8 | 78.0 | 11 | 21 | 6 | 47.5 |
| Claude Haiku (paid, about 2.9 USD for 50 cases) | 76 | 37 | 33 | 43.3 | 9 | 19 | 2 | 41.5 | 9 | 14 | 3 | 57.8 |

Classification agreement in L (`classAgreement`): mu-low-dflash 80 %, q4-think-mtp2 80 %, q38-base 77 %, ge-nothink-mtp2 70 %, Haiku 68 %.

Agentic execution, from the run log: `q38-base` used 13 to 19 tools per case in S with no errors and took 19.7 minutes for the suite; its P suite took 31.9 minutes with no errors. `ge-nothink-mtp2` was weak in P: 2 to 5 tools per case, with tool errors in P03, P06 and P09.

### Caveats

- The S forbidden-pattern regex `<site>[^\n]*(STALE|...)` gives false positives when an answer is a single-line JSON snapshot, so `forbiddenHits` in S was not used.
- Haiku ran with `--max-turns 3` and its tools not disabled: L26 hit the turn limit and L28 returned empty text. Its figures understate it.
- M (code changes) was not measured (#4922).
- One GPU and one run per case: small differences are noise.
- The blind reviewers are Claude Sonnet agents and one of the baselines is Claude Haiku, so a same-vendor bias cannot be excluded.

## 9. Conclusion and decision

`mu-low-dflash` is the only configuration with zero missing facts and zero wrong facts in both agentic suites. It has few omissions there (5 in S and 6 in P; only `q38-base` has fewer in P, with 3), and it is 2 to 3.5 times faster than `q38-base` in the agentic suites (51.2 s against 116.6 s in S, 55.1 s against 190.5 s in P). In writing it is second on missing facts (30, after `q4-think-mtp2` with 14) and ties for fewest wrong facts (18), but it has the most omitted instruction points of the four local configurations (14). `q4-think-mtp2` is the best at writing but collapses in agentic work.

The maintainer chose `mu-low-dflash` on 2026-12-08. Production was switched the same day. The other models (Qwen 3.8, Qwen4, Gemma 4 and the Muse XL quant, about 96 GiB of GGUF files) and every Ollama model were deleted; `model-inventory-before-cleanup.csv` in the archive lists what existed. The Ollama models were listed with `ollama list` and removed with `ollama rm` on 2026-12-08 (qwen36-nothink, encina-qwen3.6, Qwen3.6-27B-MTP, Qwen3.6-35B-A3B coder, qwen3.6, qwen2.5, phi4, qwq, deepseek-r1); `model-inventory-before-cleanup.csv` only covers the GGUF folder.

### Production command now

It uses the llama.cpp-next build, which supports `draft-dflash`:

```powershell
C:\IA\llama.cpp-next\build\bin\Release\llama-server.exe -m <models>\Muse-Glimmer-30B-GGUF\Muse-Glimmer-30B-KQuant-17GB-Q4_K_M.gguf --alias muse-glimmer-30b -ngl 99 -c 32768 -fa on -ctk q8_0 -ctv q8_0 -np 1 --jinja --chat-template-kwargs '{"reasoning_strength":"low"}' --spec-type draft-dflash -md <models>\Muse-Glimmer-30B-GGUF\dflash-Muse-Glimmer-30B-Q4_K_M.gguf -ngld 99 --temp 1.0 --top-p 0.95 --top-k 64 -n 8192 --host 127.0.0.1 --port 8080
```

With the context at 32768, `nvidia-smi` read 22,578 MiB of GPU memory in use right after the smoke test on 2026-12-08, about 2.9 GB of which is the desktop's own baseline (see the VRAM row of the incidents table). A smoke test with the old request shape (model `qwen3.8-27b`, `enable_thinking=false`) answered correctly: `llama-server` serves its single model whatever the request names. Both were observed in the orchestrator session that switched production and are not part of the archive.

## 10. Raw data

The archive [`local-ai-ab-2026-12-raw-data.zip`](assets/local-ai-ab-2026-12-raw-data.zip) holds everything needed to audit the numbers. SHA-256: `6C2350F87E572DABF06814BFC7D6471FA0689135C542746B541D48C8C4D784C0`.

| Path in the archive (`local-ai-ab-2026-12/`) | Content |
|---|---|
| `harness/` | The scripts of section 5 |
| `opencode/` | The generated opencode config of each configuration |
| `logs/`, `state/` | Server logs and commands, the sequence log, the step markers |
| `cases/` | The L, S and P cases (without `cases/M/_all.xml`, a 10 MB capture, and `cases/P/_work/_raw`) |
| `results/<config>/<suite>/<case>/` | `meta.json` and `output.md`; for agentic runs also `opencode-events.jsonl` |
| `blind/<suite>/<case>/` | The anonymized answers `A.md` to `E.md`, `sheet.csv`, `notes.md`; `blind/<suite>/key.json` holds the key |
| `blind-tuning/` | The blind judgements of the tuning round, and `blind-tuning-key.json` |
| top level | `AB-RESULTS-2026-12-08.md`, `AB-RUN-2026-12-08-DIAG.md`, `PHASE1-REPORT.md`, `TUNING-MATRIX.md`, `TUNING-RESULTS.md`, `queue.json`, `model-inventory-before-cleanup.csv` |

To repeat the run on a machine with the same layout: queue the steps (`tune.ps1 -Promote <config>,...`), stop production and run the queue with `pwsh -NoProfile -File harness\run-sequence.ps1 -StopProduction`, then score each suite with `score-blind.ps1 -Suite <suite> -Configs <list>` and, after the reviewers have filled the sheets, `score-blind.ps1 -Suite <suite> -Configs <list> -Reveal`.

## Related

- Issues #4922 (the M suite generator blocked by a hook) and #4923 (this record).
- [`ai-task-routing.md`](ai-task-routing.md): what the local model is used for and its known limits.
- [`REPLICATION-GUIDE.md`](REPLICATION-GUIDE.md) §6: starting the server and opencode.
