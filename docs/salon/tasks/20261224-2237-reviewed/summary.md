---
task: 20261224-2237-reviewed
address: SAL-TK-823
workflow: reviewed
steps: SAL-PL-77g
stopped: reviewed
started: 2026-12-24T11:37:19Z
ended: 2026-12-24T11:44:09Z
branch: sal/tk-823
base: 2f4a15f822695982ceddf4f8874e8b18e063b402
tokens: 195941
by-model: claude-opus-5-6=68153, claude-sonnet-5-6=59635
budget: 0
---

# Task 20261224-2237-reviewed

## Task

> Only text changes, in four files. No code, no test.
>
> ## Why
>
> A plan once landed while a slow test failed, and nobody knew, because no check runs those tests. This plan's earlier steps gave salon the advisory landing check: a check in `salon.json` with `"landing": true, "advisory": <minutes>`. The code is on this branch. The texts below still say that nothing runs those tests, or that any failing landing check holds the gate.
>
> ## How it behaves (the texts must agree with this)
>
> Read these first:
> - `src/Salon.Engine/PlanBranches.cs`, `RunChecksAsync`: how the checks of a landing run.
> - `src/Salon.Core/SalonJson.cs`, `ReadAdvisory` and its call: the mark is a whole number of minutes from 1, and is refused without `"landing": true`.
> - `src/Salon.Engine/CheckReruns.cs`, `RunAsync`: when a check is run a second time.
> - `docs/salon/manual/page.md`, the item "The plan's latest run of checks is drawn as a Checks section", and `docs/salon/manual/commands.md`, the paragraph beginning "`salon plan show` heads the checks". Both already describe the result. Use their words ("failed", "timed out", "does not hold the gate").
>
> In short:
> - It runs among the landing's checks, in the order `landing` names them. Its result is shown there, in the Checks section and in `salon plan show`.
> - Its failure or timeout holds nothing and is not carried to a later run.
> - The minutes are its own limit. Only its run counts, not its wait for a turn.
> - The gate is shown only after it ends, so it can delay a gate though it cannot fail one. Like any check it is run once more after some failures (a fault, or a few named tests that failed), so the delay can reach about twice its minutes, and its waits come on top.
> - An ordinary check that fails ends the run, so an advisory check after it does not run.
>
> ## What to change
>
> 1. `docs/salon/concepts/SAL-CN-10-gate.md`, "Rules", first paragraph.
>    - After the sentence on `{ "run": "...", "landing": true }`, say that such a check may be advisory, give the form of the mark, and say the points above briefly, including the possible delay.
>    - The sentence "When they pass the landing is recorded ... and when one fails none is and it is an escalation" now holds only for checks that are not advisory. Make it true with the fewest words.
>    - Do not use the words "process tier". The existing example `"landing": ["build", "process"]` holds a check's name and may stay.
>
> 2. `AGENTS.md`, "Build and test". Replace "No check of a task or a plan's landing runs the process tier: it is run by hand before an install." Say that no check of a task runs it; that a plan's landing shows its result where `salon.json` marks its check advisory; that a failure there is shown and does not hold the gate; and that the tier is still run by hand before an install. Leave the sentences around it. This file goes into the prompt of every task here, so keep it to a sentence or two.
>
> 3. `CLAUDE.md`, "Build and test", the item "Install with `salon install`". Replace "no check of a task or a landing runs it" with the same facts, briefly. Keep the command and the advice to run it while the machine is quiet.
>
> 4. `docs/salon/manual/installing.md`, the item "Run the process tier before installing". Say the same without the words "process tier": call it the slow tests that this repository's `salon.json` marks advisory. Keep the command `dotnet test -m:1 --filter "Tier=process"`, and keep the reason: a merge may have broken a test that starts git, salon or a server.
>
> ## Settled
>
> - `docs/salon/salon.json` does not hold the mark yet. A person adds it after this plan's landing, and agents may not write that file. So word `AGENTS.md` and `CLAUDE.md` as conditional ("where `salon.json` marks its check advisory"), and in `installing.md` do not claim that a landing already shows the result.
> - The words "process tier" stay in `AGENTS.md`, `CLAUDE.md` and this repository's `salon.json` only. Do not add them elsewhere.
> - Leave "Looking at the page" in `AGENTS.md`, and leave `page.md` and `commands.md`, as they are.
> - Write no test for these texts.
>
> ## Done when
>
> - The four texts agree with each other, with `page.md` and `commands.md`, and with the code named above.
> - No sentence in the four files still says that no landing runs these tests, or that any failing landing check holds the gate.
> - A search for "process tier", ignoring case and also across a line break, finds nothing in `installing.md` and `SAL-CN-10-gate.md`.
> - The four files are the only ones changed, apart from the task's own records.
>
> The step's line, as the user approved it: **Document advisory landing checks.** In `docs/salon/concepts/SAL-CN-10-gate.md`, near line 116, say that a landing-only check may be advisory: it runs, its result is shown in the landing's section, and its failure holds nothing and is not carried. In `AGENTS.md` ("Build and test") and `CLAUDE.md` (line 58), which are this repository's own texts, say that a plan's landing shows the result of the process tier where `salon.json` marks its check advisory, that a failure there is shown and does not hold the gate, and that the tier is still run by hand before an install. In `docs/salon/manual/installing.md` (line 21), a manual of salon, say the same without the words "process tier": name it as the slow tests that this repository's `salon.json` marks advisory. SAL-CN-10 likewise does not use the words. The words stay in `AGENTS.md`, `CLAUDE.md` and this repository's `salon.json` only.
>
> This is step SAL-PL-77g of the plan in docs/salon/plans/SAL-PL-77-long-conversation-scene-and-advisory-landing-check.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I've edited all four texts and ticked `SAL-PL-77g`; I'm writing up the result now.  I changed only the four files the plan lists for `SAL-PL-77g`, and no code or tests:  - **`docs/salon/concepts/SAL-CN-10-gate.md`:** a new paragraph in "Rules" gives the form of the mark and how an advisory check behaves, including the possible delay to a gate. The earlier "when one fails" sentence now applies only to checks that aren't advisory. The new paragraph also says an advisory failure isn't counted wherever the document speaks of a landing's checks failing. That covers the later sentence about a failure withdrawing an approval. - **`AGENTS.md`, `CLAUDE.md`:** no check of a task runs the process tier. Where `salon.json` marks its check advisory, a plan's landing shows the result and a failure doesn't hold the gate. It's still run by hand before an install. - **`docs/salon/manual/installing.md`:** the same facts, calling them the slow tests, with the command and the reason kept.  A search ignoring case finds no "process tier" in `installing.md` or `SAL-CN-10-gate.md`, including split across a line break. I checked the behaviour against `RunChecksAsync`, `ReadAdvisory`, `CheckReruns.RunAsync` and the carry rule in `PlanCarry.cs`. I ran no build or tests, since only text changed.  **Still to do, by a person:** `docs/salon/salon.json` doesn't hold the advisory mark yet, so no landing shows these results until someone adds it after this plan lands. | 59635 | 15447766 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: providers.md still says "process tier"   `docs/salon/manual/providers.md:67` says "They are in the process tier." The task settles that these words stay only in `AGENTS.md`, `CLAUDE.md` and this repository's `salon.json`. The line was there before this task and the file is outside the plan's territory, so the author could not change it. It needs the same rewording that `installing.md` got. | 136306 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,373 tests passed

## Tool calls

- implement attempt 1: `read_file` 5, `search_files` 12, `plan_step` 1
- review attempt 1: `read_file` 12, `search_files` 7

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: providers.md still says "process tier"   `docs/salon/manual/providers.md:67` says "They are in the process tier." The task settles that these words stay only in `AGENTS.md`, `CLAUDE.md` and this repository's `salon.json`. The line was there before this task and the file is outside the plan's territory, so the author could not change it. It needs the same rewording that `installing.md` got."

## Files reported changed

- `AGENTS.md`
- `CLAUDE.md`
- `docs/salon/concepts/SAL-CN-10-gate.md`
- `docs/salon/manual/installing.md`
