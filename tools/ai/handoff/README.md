# tools/ai/handoff

Generates the next-session prompt and the handoff note (#5170). Both files come from one versioned template, a data-only state file and private fragments kept outside the repository, so a rule that is no longer true cannot be copied forward from one prompt to the next: the prompt is rebuilt from current data every time.

The workflow around this script (when to run it, the session cycle) is described in the [session-cycle skill](../../../.claude/skills/session-cycle/SKILL.md). The tidy-up scripts that run at the start of a session are in [tools/ai/session](../session/README.md).

## The three steps

1. Update the state file (see [The state file](#the-state-file)): budget, open pull requests, fronts in flight, pending decisions.
2. Generate the files:

   ```powershell
   # Optional first: prints the two paths it would write and writes nothing.
   pwsh tools/ai/handoff/new-handoff.ps1 -State artifacts/handoff/state.json -Date 2026-12-16 -WhatIf

   pwsh tools/ai/handoff/new-handoff.ps1 -State artifacts/handoff/state.json -Date 2026-12-16
   ```

3. Review the diff of the new prompt against the previous one before using it. Anything that changed without a reason in the state is a template or fragment change to check.

Run the generator from the main checkout. It refuses to run from a worktree under `.claude/worktrees`, because the reaper deletes worktrees together with their `artifacts/handoff` folder.

`-Date` (`yyyy-MM-dd`) is optional and overrides the `date` of the state file. When it differs from the state date, the script prints a warning and continues, so check that the state is for that day. The script writes two files and exits 0, or prints `new-handoff: <reason>` to the error stream and exits 1 without writing anything.

| Output | Content |
| --- | --- |
| `prompt-<date>.md` | The prompt that opens the next session. |
| `next-session-<date>.md` | The handoff note. |

Other parameters: `-OutDir` (must stay inside `artifacts/handoff` of this repository, otherwise the run fails), `-Force`, `-CaseSensitivePaths` (see [Path containment](#path-containment)) and `-MaxFragmentAgeDays`.

## The state file

A JSON file that holds data only. A key the script does not know is refused, so free text cannot slip in. Start from [handoff-state.example.json](handoff-state.example.json). The file lives under `artifacts/handoff/` (git-ignored); only the example is committed. The state file must be private (see [Fragments](#fragments) for what that means); the generator refuses a state file that is tracked or not git-ignored inside the repository.

| Key | Type | Meaning |
| --- | --- | --- |
| `schema` | integer | Must be `1`. |
| `date` | text | Session date, `yyyy-MM-dd`. `-Date` overrides it. |
| `budget` | object | `weeklyPercentStart`, `capPercent` and `stopPercent`, all numbers from 0 to 100. `capPercent` below `stopPercent` is rejected, because the stop order lies below the cap. |
| `stateLine` | text | Optional. One line, rendered by `{{state_line}}`. |
| `lanes` | list | Optional. Each entry: `name`, `status` and `next` (one line of text each, without a pipe). Rendered as a table by `{{lanes}}`. |
| `openPrs` | list | Each entry: `number` (integer), `head` (branch, text), `waitsFor` (text). |
| `fronts` | list | Each entry: `name` (text), `issue` (integer), `status` (text). |
| `pendingDecisions` | list | Issue numbers (integers). |
| `fragments` | object | Fragment key to file path, see [Fragments](#fragments). A key matches `[a-z_][a-z0-9_]*`. |
| `fragmentMaxAgeDays` | integer | Optional, not negative. Age limit for the stale-fragment warning. Default 30. |

Text values are one line each.

## The template

[handoff-template.md](handoff-template.md) is the only place where the structure of the prompt and the note is written. Its first line is the version stamp, `<!-- template-version: <n> -->`; two parts follow, introduced by `<!-- part: prompt -->` and `<!-- part: note -->`. Every output starts with the line `<!-- template: handoff-template v<n> -->`, so a generated file says which template version made it. Change the template and raise its version in the same commit.

Only two kinds of placeholder are evaluated, `{{name}}` values computed from the state and `{{include: key}}`:

| Placeholder | Replaced by |
| --- | --- |
| `{{date}}` | The session date. |
| `{{template_version}}` | The version of the template. |
| `{{budget}}` | One sentence built from the `budget` object. |
| `{{open_prs}}` | One list item per entry of `openPrs`, or `- none`. |
| `{{fronts}}` | One list item per entry of `fronts`, or `- none`. |
| `{{pending_decisions}}` | One list item per issue of `pendingDecisions`, or `- none`. |
| `{{state_line}}` | The `stateLine` of the state file, or an empty line when it is absent. |
| `{{lanes}}` | A table with the columns Lane, Status and Next, one row per entry of `lanes`, or `- none`. |
| `{{include: key}}` | The text of the fragment named `key` in the state file. |

The current template includes the keys `opening`, `role`, `budget_notes`, `method`, `collaborators`, `decisions`, `rules`, `standing`, `first_actions`, `board` and `note_extra`; every one needs a fragment in the state file.

A placeholder with an unknown name, a malformed `{{` or `}}`, or an `include` with no matching fragment fails the run. Placeholders are checked before any text is inserted, and the text of a fragment is never scanned again, so braces inside a fragment stay as written.

## Fragments

A fragment is a text file with the part of the prompt that is private or changes rarely (the role, the method, the standing rules and similar). The state file only names its path.

- A fragment must be private, and so must the state file. Private means outside the repository, or inside it but git-ignored and not tracked. The generator decides this with `git check-ignore` and `git ls-files`, not by the name of the folder. Any other fragment inside the repository is refused, so private text cannot be committed by accident.
- A relative path is resolved against the folder of the state file; an absolute path is used as it is.
- A fragment that does not exist fails the run.
- A fragment last written more than `fragmentMaxAgeDays` days ago (default 30; `-MaxFragmentAgeDays` overrides it for one run) produces the warning `fragment '<key>' ... was last written <n> days ago`. The run continues: read the fragment and touch it when it is still right, or fix it.

## Where the files go and overwriting

Output goes only under `artifacts/handoff/`. The script never overwrites an existing output file: it stops and names the files unless `-Force` is given, and `-Force` first copies each file it replaces to the first free name among `<name>.bak`, `<name>.bak1`, `<name>.bak2` and so on, so an earlier backup is never overwritten. Both files are first written as staged files and then moved into place, so a failed run leaves the previous output intact. A staged file is named `<file>.<run id>.tmp`, where the run id is unique to the run, and it is created exclusively, so two runs never share a staged file. A run cleans up only its own staged files and never touches those of another run. If the second file cannot be replaced, the first is rolled back to its previous content (or removed when it was new), so the run leaves the previous output intact. With `-WhatIf` it prints `would write <path>` for both files and writes nothing.

### The lock file

For the publication of the pair in a real run (not `-WhatIf`), the script creates the lock file `.handoff-<date>.lock` in `artifacts/handoff`, exclusively, and removes it when the run ends. A second run for the same date, started while the first holds the lock, stops with a message that names the lock file. A stale lock (left behind and no run active) is removed by deleting that file by hand; then run the generator again.

The first existence check runs before the lock is taken, so it is repeated once the lock is held. A run that lost a race (another run published the pair between its first check and its lock) is refused without `-Force`, with the message `published by another run meanwhile`, and leaves no lock, staged or backup file. The run writes its own id into the lock file and deletes the lock only when the file still holds that id, so it never removes the lock of another run. When creating the lock fails for a reason other than "the file already exists" (permissions, a full disk), the script reports that real I/O error and not the stale-lock message.

### Recovery after a killed run

A run killed between the two moves (the process ended, the machine lost power) can leave a lock, staged files and a pair in which only one file is new. Recover in this order:

1. Delete the lock file `.handoff-<date>.lock` in `artifacts/handoff`.
2. Delete every leftover `*.tmp` file in `artifacts/handoff`.
3. Check the pair `prompt-<date>.md` and `next-session-<date>.md`. If a file was replaced and its previous content is wanted, restore it from its backup: the first free name among `.bak`, `.bak1`, ... holds the content that run replaced, so the newest backup of the file is the one with the highest number. Otherwise regenerate both files with `-Force`.

### Path containment

The script checks that the output folder lies inside `artifacts/handoff` and that a state file or fragment inside the repository is git-ignored and untracked. The comparison of those paths ignores case only on Windows and is case-sensitive on every other system, macOS included, because a macOS volume can be case-sensitive. On a case-insensitive macOS volume the effect is at most a refusal of a path typed with other capitals. The `-CaseSensitivePaths` switch forces the case-sensitive comparison on any system; the self-test uses it. The self-test also checks the default: a path typed with other capitals is accepted on Windows and refused elsewhere.

## Running the self-test

```powershell
pwsh tools/ai/handoff/new-handoff-selftest.ps1
```

The test copies the generator to a throwaway layout under the temp folder, so it never writes to the real `artifacts/handoff/` folder. It checks the golden output; unfilled and malformed placeholders; a missing fragment (path and key); an output folder outside `artifacts/handoff`; an existing file without `-Force` and the `-Force` backups (`.bak`, then `.bak1`); `-WhatIf` and `-Date`; the stale-fragment warnings; git-based privacy (the state file and the fragments must be git-ignored and untracked inside the repository); the schema checks and the budget order; the date warning; the refusal to run from a worktree; case-sensitive containment of the output folder; the publication lock (a stale lock, an interleaved second run and a run that lost the race); the rollback when the second replacement fails (Windows only) and that no `.tmp` or `.lock` file is left behind; and that the real template renders from the example state. It also scans every file of this folder for e-mail addresses, `@` handles (except `@coderabbitai`) and paths under the artifacts tree other than `artifacts/handoff`, and checks that the folder holds exactly the files listed below. It prints `all checks passed` (exit 0) or the number of failed checks (exit 1).

## What is in this folder

| File | Purpose |
| --- | --- |
| `new-handoff.ps1` | The generator. |
| `handoff-template.md` | The versioned template of the prompt and the note. |
| `handoff-state.example.json` | An example state file with the keys the script accepts. |
| `new-handoff-selftest.ps1` | The self-test of the generator. |
| `README.md` | This page. |
