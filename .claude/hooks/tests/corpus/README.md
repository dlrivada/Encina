# Hook regression corpus

`hook-corpus.json` holds one row for every real hook false positive or evasion recorded in an issue. The runner `../Test-HookCorpus.ps1` replays each row against the real hook, as a child `pwsh` process fed the hook input JSON on stdin, the way Claude Code calls it. Exit 0 means the hook allowed the call, exit 2 means it denied it.

Why it exists: a hook fix PR adds one row instead of editing `../Test-Hooks.ps1`, a file of about 6500 lines that stays as it is. Every defect then has a small, reviewable record that keeps being checked after the fix.

## Run it

```powershell
pwsh -NoProfile -File .claude/hooks/tests/Test-HookCorpus.ps1
```

| Option | Effect |
| --- | --- |
| `-Id <row id> ...` | Run only these rows. |
| `-Quiet` | Print only the rows that are not PASS or XFAIL, plus the summary. |
| `-ShowMessage` | Also print the hook message of every passing row. Use it to find a fragment for `messageContains`. |
| `-MeasurePending` | Judge every row as if it were not pending (PASS or FAIL only). Use it to measure a new row on a base. It always exits 1, so it is not for CI. |
| `-CorpusPath <file>` | Use another corpus file. |
| `-HooksPath <folder>` | Use another hook folder. |

The runner's own self-test uses a stub hook and small corpora, never the real ones:

```powershell
pwsh -NoProfile -File .claude/hooks/tests/corpus/Test-HookCorpus.selftest.ps1
```

## Row fields

An unknown key makes the row malformed.

| Field | Required | Meaning |
| --- | --- | --- |
| `id` | yes | Unique, non-empty string. |
| `hook` | yes | Hook file name in the hooks folder, for example `guard-orchestrator-writes.ps1`. |
| `agent` | no | Who makes the call. `orchestrator` (or omitted) is a main-session call with no agent identity; any other value is a subagent type and is also passed as `-Agent` to the hooks that take it. |
| `tool` | yes | Tool name in the payload, for example `PowerShell`. |
| `command` | yes | The command string in `tool_input.command` (a string, may be empty). |
| `cwd` | no | Working directory in the payload. Defaults to the repository root. |
| `files` | no | Object of file name to content, written before the hook runs (UTF-8, no BOM). Each name must start with `{work}\` and contain no `..`. Names and contents accept the tokens below. |
| `repeat` | no | `{ "text": ..., "count": n }`: `text` repeated `count` times and appended to `command`, for very long commands. |
| `expect` | yes | `allow` or `deny`. |
| `source` | yes | Where the case comes from: starts with `#<issue>` or `PR <n>`, optionally followed by text. |
| `pending` | no | `null` or `#<issue>` (digits only; anything else is a malformed row): the defect is still open. See the rule below. |
| `note` | yes | One sentence on what the row proves. |
| `messageContains` | Deny rows without `pending` | String or list; the hook output must contain each (case-insensitive). A deny row that is not pending must name its rule this way. |
| `messageExcludes` | no | String or list; the hook output must contain none of them (case-insensitive). |

Tokens, replaced in `command`, `cwd` and `files`:

| Token | Value |
| --- | --- |
| `{repo}` | The repository root. |
| `{work}` | A scratch folder private to the row, removed after the run. |
| `{hooks}` | The hooks folder being tested. |

## Results

| State | Meaning | Counts as failure |
| --- | --- | --- |
| PASS | The hook decided as the row expects. | no |
| FAIL | It did not, and the row is not pending: a regression or a wrong row. | yes |
| XFAIL | It did not, and the row is pending: the open defect is still there. | no |
| XPASS | It did, but the row is pending: the defect is fixed and `pending` must be deleted. | yes |

The run exits 1 on any FAIL, XPASS or malformed row, and 0 otherwise.

Every row is also checked for more than its exit code:

- A deny row fails when the output says `analysis budget exceeded`. Such a denial is not a rule.
- An allow row fails when the hook writes anything to stderr.
- A hook that crashes before its try block writes to stderr. A hook that fails inside it exits 0 and writes nothing (#3243), so the allow rows alone prove nothing.

The liveness check covers the last case. Each hook in the run needs at least one passing deny row that is not pending. Without it, the run fails. The check is skipped with `-Id`, because a partial run cannot show it.

## The one-line rule

**A hook fix PR adds its row and removes any `pending` it resolves; a new row for an open issue is added with `pending` set to `"#<issue>"` and measured with `-MeasurePending` first; a hook is never changed to make a pending row pass in the PR that adds the row.**

## Payload data

Rows hold no names, handles, e-mail addresses or private paths. Use the tokens for paths and neutral placeholder text for everything else.
