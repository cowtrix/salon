---
task: 20261226-2103-docs
address: SAL-TK-944
workflow: docs
stopped: gate
started: 2026-12-26T10:03:22Z
ended: 2026-12-26T10:05:15Z
branch: sal/tk-944
base: 99cc895b27b344f76d653306498df2cbf1921531
tokens: 308635
by-model: claude-opus-5-6=113725, claude-sonnet-5-6=81185
budget: 0
---

# Task 20261226-2103-docs

## Task

> What is wrong. `docs/salon/manual/architecture.md`, section "Explaining a step", ends its first paragraph with "Nothing is written or started." The paragraph covers both `salon explain` and `salon measure`. For `salon explain` the first half is not always true, and `docs/salon/manual/commands.md` already says so, in its own section "Explaining a step" and in "Inside a task's step".
>
> What the code does. For a task that a Specialist delegated, `ExplainCommand.Run` in `src/Salon.Cli/ExplainCommand.cs` calls `TodaysWriting.Bounds` in `src/Salon.Engine/TodaysWriting.cs`. Where the repository's configuration can be read, that asks `SpendingLimit.Grant` in `src/Salon.Engine/SpendingLimit.cs`, which calls `SpecialistActivations.Look` in `src/Salon.Engine/SpecialistActivations.cs`. `Look` takes the lock on `specialists.json` in salon's data folder, and writes the file only where a record there has fallen behind what is committed.
>
> What is wanted. Correct that sentence so that architecture.md agrees with commands.md and with the code:
> - Neither command starts anything.
> - `salon measure` writes nothing. Check this in the code before you keep saying it.
> - `salon explain` writes nothing, with the one exception above. Name the members that lead to it, as that page does elsewhere, and link to commands.md instead of repeating it at length.
>
> A sentence or two is enough. commands.md is right and stays as it is. Change no code: whether `salon explain` should read the grant without writing is a separate question.
>
> How to tell it is done. The two pages no longer disagree, each statement is true of the code named above, and nothing else in architecture.md has changed.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| write | 1 | claude-sonnet-5-6 (high) | passed: I corrected the last sentence of the first paragraph under "Explaining a step" in `docs/salon/manual/architecture.md`. It now agrees with `commands.md` and the code. I changed nothing else.  The paragraph now ends:  > Neither command starts anything, and `salon measure` writes nothing. Nor does `salon explain`, except for a task that a Specialist delegated, where the configuration can be read: `TodaysWriting.Bounds` calls `SpendingLimit.Grant`, whose `SpecialistActivations.Look` takes the lock on `specialists.json` and writes the file where a record there has fallen behind what is committed ([commands.md](commands.md#explaining-a-step)).  **Checked in the code** - **`salon measure`:** all three forms (plain, `--attempts`, `--turns`) only read files and print to the terminal. I found no write and no lock. - **The exception for `salon explain`:** `ExplainCommand.Run` reaches `specialists.json` as the task described. The file is replaced only if the records differ from what was read. - **"Starts anything":** this means what `commands.md` lists: no provider, check, server or working copy. Both commands still use git to read the repository.  I did this by reading the code; I had no shell, so neither command was run. | 81185 | e4d12448 |
| review | 1 | claude-opus-5-6 (high) | passed: pass | 227450 |  |

## Texts that judged

- review attempt 1: role `F8F8C9B6EB895510`, templates `DC4856A0FFCAAB4B`

## Tool calls

- write attempt 1: `search_files` 12, `read_file` 11
- review attempt 1: `read_file` 10, `search_files` 13

## Friction

None the log has.

## Files reported changed

- `docs/salon/manual/architecture.md`
