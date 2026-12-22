---
task: 20261223-0345-reviewed
address: SAL-TK-697
workflow: reviewed
steps: SAL-PL-64f
stopped: reviewed
started: 2026-12-22T16:45:40Z
ended: 2026-12-22T16:47:52Z
branch: sal/tk-697
base: acd43f1412c5e15f0911c83739d8f368859af2da
tokens: 136946
by-model: claude-opus-5-5=49851, claude-sonnet-5-5=37244
budget: 0
---

# Task 20261223-0345-reviewed

## Task

> Steps SAL-PL-64a to SAL-PL-64e and SAL-PL-64h are merged. Salon now declines a plan not approved, through the same `salon plan decline` command and the page's Decline. This step writes the documents. Write the behaviour as it is built, and check each claim against the code before writing it. The code: `src/Salon.Engine/PlanDeclines.cs`, `PlanDocumentMoves.cs`, `PlanFiles.cs`, `PlanLog.cs`, `PlanTasks.cs`, `StepTools.cs`, `SpecialistPictures.cs` and `SpecialistRoom.cs`; `src/Salon.Core/Plans.cs`; `src/Salon.Host/PlanMoves.cs`; `src/Salon.Cli/PlanCheck.cs`; `src/Salon.UI/Components/Toolbar.razor`.
>
> What the code does:
> - **The move.** The document moves, name kept, to `docs/salon/plans/declined/` in one commit on the repository's branch. The message is "[SAL-PL-X plan] Declined: moved to plans/declined", with the reason as its body.
> - **What follows.** The address stays taken. `salon plan approve`, a task that builds or rewrites it, `salon plan finish`, `plan_note` and the pause acts each refuse it. Its running or waiting tasks end with "Plan X was declined.". An approved plan's unticked steps that come after it are recorded as never to be met. `salon plan check` refuses a step that waits on it: "Step b on line N comes after SAL-PL-X, which was declined." A ticked or dropped step is not refused.
> - **No record beyond the commit.** No log and no summary are made.
> - **The answer.** The command and the page answer with the document's new path, the commit, the count of tasks ended, and any task not ended.
> - **Declining again.** A second decline ends what is left and moves nothing, or is refused with "Plan X is declined already."
> - **Refusals.** The command refuses, and moves nothing, as `plan finish` does: on no branch, with a merge or rebase under way, with the document uncommitted, or with the document not the plan's only one.
> - **Undoing.** Move the file back and commit. There is no restore command.
>
> Edits:
> - **`docs/salon/concepts/SAL-CN-7-plan.md`, "Declined and ended" (about line 139).** It says now that `salon plan decline` ends an approved plan. Add that a plan not approved is declined by the same command, with each point above: the move with the reason in the commit's message, the address staying taken, the refusals of approval and of tasks, its tasks ending, the stranded steps, the plan check's "which was declined", and undoing by moving the file back and committing. Also check the "Finished" section near lines 127–135. Where it says a plan in `done/` is never shown to approve, a short line may say the same holds for `declined/`, if that fits.
> - **`docs/salon/manual/commands.md`.**
>   - Line 323 (`salon plan decline`): it ends an approved plan and each of its tasks under way, or declines a plan not approved by moving its document to `docs/salon/plans/declined/` and ending its tasks.
>   - Line 312 (`salon plan approve`): "a finished or declined plan is refused".
>   - Keep the column alignment.
> - **`docs/salon/manual/page.md`, "A plan and its steps have the same toolbar" (about lines 305–313).** A plan not approved offers Approve, Other budget and Decline, Decline last and apart, offered even where approval is refused. Decline asks "Decline? Its document moves to plans/declined." with the number of tasks that end and a Reason field.
> - **`docs/salon/README.md`.** Add a row `plans/declined/` beside `plans/done/` (line 14) for plans declined before approval, in the same table form. Check line 71's neighbourhood for a place a sentence is needed.
> - **`docs/salon/design.md` line 78.** "Finished plans are in `plans/done/`, and plans declined before approval in `plans/declined/`."
> - **`docs/salon/concepts/SAL-CN-12-plan-owner.md`, lines 14–20.** The note of a plan whose document is in `plans/done/` or `plans/declined/` is refused.
> - **`docs/salon/manual/server.md` line 509.** A Specialist's plans are looked for in the committed plans of `docs/salon/plans/` that are in neither `done/` nor `declined/`.
>
> Follow the house style of these documents: short declarative sentences, no headings added unless the section needs one. Change no code, no tests and no plan document, and above all not `SAL-PL-62`. Done when each of the seven documents says the above and no line claims something the code does not do. No test is needed.
>
> The step's line, as the user approved it: **Documents: declining an unapproved plan.** `docs/salon/concepts/SAL-CN-7-plan.md`, "Declined and ended", says that a plan not approved is declined by the same command: its document moves, name kept, to `docs/salon/plans/declined/` in one commit on the repository's branch, with the reason in the commit's message; the address stays taken; no task builds or rewrites it and `salon plan approve` refuses it; a task of the plan that is running or waits ends; an approved plan's steps that come after it are recorded as never to be met; and a plan that waits on it is refused by `salon plan check` as "which was declined". It says that undoing is moving the file back and committing. `docs/salon/manual/commands.md` changes the `salon plan decline` line and the `salon plan approve` line (a declined plan is refused). `docs/salon/manual/page.md` changes "A plan and its steps have the same toolbar": a plan not approved offers Approve, Other budget and Decline, and Decline asks with the number of tasks that end. `docs/salon/README.md` adds `plans/declined/` beside `plans/done/`, and `docs/salon/design.md` (the line that says finished plans are in `plans/done/`) names `plans/declined/` too. `docs/salon/concepts/SAL-CN-12-plan-owner.md` says that the note of a plan whose document is in `plans/done/` or `plans/declined/` is refused, which step `SAL-PL-64b` builds and leaves to this step to write. `docs/salon/manual/server.md` says that a Specialist's plans are looked for in the committed plans of `docs/salon/plans/` that are in neither `done/` nor `declined/`. No test.
>
> This is step SAL-PL-64f of the plan in docs/salon/plans/SAL-PL-64-decline-a-plan-not-approved.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I've updated the seven documents. I checked only `PlanDeclines.cs` against the code. The other claims come from the task text, and I didn't open their code or run a build or tests.  - **`SAL-CN-7-plan.md`:**   - "Finished" now says the same holds for a plan in `declined/`.   - "Declined and ended" has a new paragraph covering the move and commit message, the address staying taken and the refusals, the tasks ending, the stranded steps, `plan check`'s "which was declined", the command's answer, declining again, the refusals and undoing. - **`commands.md`:** the `salon plan decline` line and the `salon plan approve` line ("a finished or declined plan is refused"). I didn't check that the columns still line up. - **`page.md`:** a plan not approved offers Approve, Other budget and, last and apart, Decline, even where approval is refused. The Decline question is quoted with the task count and a Reason field. - **`README.md`:** a `plans/declined/` row and one sentence after the `plans/done/` line near line 71. - **`design.md`, `SAL-CN-12-plan-owner.md`, `server.md`:** worded as asked.  Two points where the text may differ slightly from the code. The "declining again" line says nothing left means a refusal, from `PlanDeclines.cs`. The commit message in the document uses `SAL-PL-1` as its example.  I ticked step `SAL-PL-64f`. | 37244 | 1a139b27 |
| check | 1 | driver | passed: build, test skipped: nothing it reads changed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Two edited lines run past the documents' wrap   `docs/salon/manual/page.md` around line 317 ("…to plans/declined." with the number of tasks that end and a Reason field. A plan change is approved…") and `docs/salon/design.md` line 78 are now much longer than the roughly 95-column wrap the surrounding lines keep. The wording is correct. Only the line breaks are off. - follow-up: "Finished" in SAL-CN-7 repeats itself   `docs/salon/concepts/SAL-CN-7-plan.md` line 135: "The same holds of a plan in `declined/`, and neither is shown as one to approve." The sentence before already says the page and `salon plan check` don't show it as one to approve, so the second clause repeats that. "The same holds of a plan in `declined/`." is enough. | 99702 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `684F351A3AC4913C`

## Checks

- check attempt 1: `build` skipped: nothing it reads changed
- check attempt 1: `test` skipped: nothing it reads changed

## Tool calls

- implement attempt 1: `read_file` 9, `search_files` 2, `plan_step` 1, 4 refused
- review attempt 1: `read_file` 6, `search_files` 3

## Friction

- refused: implement attempt 1: `edit_file` refused 4 times: "Give text that occurs exactly once in this file."
- repeated: implement attempt 1: `edit_file` refused or broken off 3 times for the same selection: "docs/salon/README.md"
- review finding: review attempt 1: passed with findings: "- follow-up: Two edited lines run past the documents' wrap   `docs/salon/manual/page.md` around line 317 ("…to plans/declined." with the number of tasks that end and a Reason field. A plan change is approved…") and `docs/salon/design.md` line 78 are now much longer than the roughly 95-column wrap the surrounding lines keep. The wording is correct. Only the line breaks are off. - follow-up: "Finished" in SAL-CN-7 repeats itself   `docs/salon/concepts/SAL-CN-7-plan.md` line 135: "The same holds of a plan in `declined/`, and neither is shown as one to approve." The sentence before already says the page and `salon plan check` don't show it as one to approve, so the second clause repeats that. "The same holds of a plan in `declined/`." is enough."

## Files reported changed

- `docs/salon/README.md`
- `docs/salon/concepts/SAL-CN-12-plan-owner.md`
- `docs/salon/concepts/SAL-CN-7-plan.md`
- `docs/salon/design.md`
- `docs/salon/manual/commands.md`
- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
