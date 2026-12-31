---
task: 20261231-1241-dispatch-59968fc9
address: SAL-TK-1204
workflow: docs
stopped: gate
started: 2026-12-31T01:41:30Z
ended: 2026-12-31T01:43:40Z
branch: sal/tk-1204
base: 9c30f48503216e61f0e7e525156ec789c425ad3f
tokens: 159418
by-model: claude-opus-5-6=49956, claude-sonnet-5-6=59506
budget: 0
---

# Task 20261231-1241-dispatch-59968fc9

## Task

> Make four small changes to the two documents under `docs/salon/manual/plugins/`: `evidence.md` and `design.md`. Change nothing else in them. Follow the documentation style in `AGENTS.md`: plain short sentences, British spelling.
>
> 1. `evidence.md`, "How the figures of 30 December were taken": the link to "How to measure" points at `../../plans/SAL-PL-100-construction-guard-trial-and-test-cost.md#how-to-measure`. The plan has finished and its document moved. Point the link at `../../plans/done/SAL-PL-100-construction-guard-trial-and-test-cost.md#how-to-measure`.
>
> 2. `design.md`, "What a package's check can establish": the link for SAL-PL-92 points at `../../plans/SAL-PL-92-git-submodules.md`. That document moved too. Point it at `../../plans/done/SAL-PL-92-git-submodules.md`.
>
> 3. `design.md`, "How we would decide", the bullet "Measure the server first": it compares processor time, allocation, peak memory, reads and delay. Add two measures: what each capability keeps in memory while it has nothing to do, and how much a capability reads as its log grows older. Say that SAL-PL-115 (`docs/salon/plans/SAL-PL-115-less-memory-conversations-and-workers.md`) plans to record the server's live memory by capability (tasks, plans, conversations, Specialists, page), and that no such figure has been recorded yet. Read that plan before you write, and link it. Do not say that its reading of conversations has landed. Keep the addition to two or three sentences.
>
> 4. `evidence.md`, "What verification costs", under "The `test` command with and without its build": add a short finding on how the elapsed time has moved, marked as the document marks its findings. The facts:
>    - `docs/salon/plans/test_tiers_plan.md` (status paragraph and A4) records the first tier on 29 November 2026 as 4,219 tests in 12 seconds. That plan says the figure is its own and was not measured again by a reader.
>    - The `test` command with `--no-build` took a median of 90.0 seconds elapsed on 30 December 2026, and `Salon.Engine.Tests` run alone took 71.3 seconds. Both are in `evidence.md` already.
>    Say that the two dates were not measured by the same method, that the number of tests on 30 December was not recorded, and that the cause of the rise is not established. The filter differs too: the later one also leaves out `Tier=flaky`. Give no cause and recommend nothing.
>
> It is done when both links open files that exist in the checkout, the two measures are in the bullet, the finding in 4 gives its sources and its limits, and no other statement in the two documents has changed.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| write | 1 | claude-sonnet-5-6 (high) | passed: I've made all four changes and filed the change description and report; I'm just writing up the final summary now.  I made all four changes in `docs/salon/manual/plugins/`; no other statement in either document changed.  1. **`evidence.md` link:** "How to measure" now points at `../../plans/done/SAL-PL-100-construction-guard-trial-and-test-cost.md#how-to-measure`. 2. **`design.md` link:** SAL-PL-92 now points at `../../plans/done/SAL-PL-92-git-submodules.md`. 3. **`design.md`, "Measure the server first":** the bullet now includes idle memory per capability and how much a capability reads as its log grows older. It links SAL-PL-115, which plans to record live memory by capability, and says no figure has been recorded yet. It says nothing about the conversation reading having landed. 4. **`evidence.md`, the `test` command section:** I added a **Measured** finding on the rise from 12 seconds to 90.0 seconds (71.3 for `Salon.Engine.Tests` alone), with its sources and limits. It gives no cause and recommends nothing.  **One addition beyond your facts:** the finding says the 30 December run also left out `RegisteredConstructionTests`, as well as `Tier=flaky`. The recorded commands in `evidence.md` show this.  **Checks:** both linked files are in the checkout, as are the other two documents I linked (SAL-PL-115 and the test tiers plan), and the "How to measure" heading exists. I couldn't render the Markdown, so I haven't clicked through the links. | 59506 | 130179e8 |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: evidence.md's opening does not date the new finding   docs/salon/manual/plugins/evidence.md line 3 says "Recorded 28 December 2026, with figures and a decision added on 30 December". The new finding under "The `test` command with and without its build" was added on 31 December and also uses a figure of 29 November. The task forbade changing any other statement, so the author was right to leave the opening alone. A later edit of the document could add the date. | 99912 |  |

## Texts that judged

- review attempt 1: role `F8F8C9B6EB895510`, templates `2335C7A7A982841B`

## Tool calls

- write attempt 1: `list_files` 3, `read_file` 3, `search_files` 2
- review attempt 1: `read_file` 8, `search_files` 6, `list_files` 3

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: evidence.md's opening does not date the new finding   docs/salon/manual/plugins/evidence.md line 3 says "Recorded 28 December 2026, with figures and a decision added on 30 December". The new finding under "The `test` command with and without its build" was added on 31 December and also uses a figure of 29 November. The task forbade changing any other statement, so the author was right to leave the opening alone. A later edit of the document could add the date."

## Files reported changed

- `docs/salon/manual/plugins/design.md`
- `docs/salon/manual/plugins/evidence.md`
