---
task: 20270101-0046-assembled
address: SAL-TK-1252
workflow: assembled
stopped: gate
started: 2026-12-31T13:46:22Z
ended: 2026-12-31T13:59:57Z
branch: sal/tk-1252
base: 34714ae908974b01205f84fcd16500568b4bb800
tokens: 245328
by-model: claude-opus-5-6=72875, claude-sonnet-5-6=99578
budget: 0
---

# Task 20270101-0046-assembled

## Task

> Several short texts no longer say what salon does, and one date on the page is wrong. Line numbers are approximate, so find each place by its words. Change nothing beyond this list.
>
> **Texts**
> 1. `docs/salon/concepts/SAL-CN-8-plan-step.md`, near line 33: "Work that conflicts with the plan's branch escalates the task before it ends." This is out of date. `TakeInConflict` in `src/Salon.Engine/Driver.cs` (near line 2708) merges the branch into the task's with the marks left and has an author run again, and escalates only where that cannot be done. Read that member and say it in one or two sentences, with SAL-CN-20 for the queue.
> 2. `src/Salon.Core/Events.cs`, `ConflictBegun` (near line 1200): the summaries of the record, `With` and `Base` speak only of "its plan's branch". A task of no plan resolves conflicts too, with the branch the repository is on. The summary of `MergeReopened`, just above, is right.
> 3. `src/Salon.Core/Events.cs`, `MergeQueued` (near line 680): "The task, of no plan, is not the head". A plan's task queues for its plan's branch as well; see `TurnToMerge` in `Driver.cs` (near line 1954) and SAL-CN-20.
> 4. `src/Salon.Engine/Driver.cs`, `MergeQueues` (near line 221): "Where tasks of no plan take turns to merge". Stale for the same reason.
> 5. `src/Salon.Core/WorldView.cs`, `NotDoneBefore` (near line 267): "and that have not passed". It also gives a mend that is approved and not yet merged. Read how `_notDoneBefore` is built and make the summary true. Do not change what it gives.
> 6. `docs/salon/manual/page.md`, near line 700: the sentence "A Desk's column is ordered as above." stands between "a task's facts in one line ..." and "The line has the workflow, branch, ...", so "The line" seems to belong to the Desk's column. Move the sentence to where it splits nothing, and wrap the lines like those around them.
> 7. `src/Salon.Mock/Scenes.cs`, in the `busy-desk` scene (near line 514): put back the one blank line before the `world.Note("demo", ...` call.
>
> **The date**
> `PlanView.Of` in `src/Salon.Core/PlanView.cs` (near line 513) gives `EndedAt = declined ? state.DeclinedAt : landed ? state.LandedAt : null`. A plan whose last gate landed and that was declined later is `Finished`, so `WorldView` gives its node the state Passed (near line 432) and the archive dialog calls it "Landed", beside the date of the decline. Settled: a landed plan keeps the date it landed, also where it is declined afterwards. A plan declined before its last gate landed keeps the date of the decline. The word stays as it is. Correct the summary of `EndedAt` (near line 341) to match. Add the case to `A_plan_ended_when_its_last_gate_landed_or_when_it_was_declined` in `tests/Salon.Core.Tests/PlanViewTests.cs` (near line 166), which has the helper `Ended(...)` for it.
>
> **Done when** each item is mended, or your account says why it was already right; the new test row fails before the change to `EndedAt` and passes after it; and no behaviour but that date has changed.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: All seven texts are mended and the date is fixed. None of the items turned out to be right already.  **The date** (`src/Salon.Core/PlanView.cs`): a plan whose last gate landed now keeps that date if it is declined afterwards. A plan declined before then still shows the date of the decline. The summary of `EndedAt` says so, and the word "Landed" is unchanged. The new test row failed before the fix (it gave the decline's 12:04 instead of 12:03) and passes after it.  **Texts** 1. `SAL-CN-8`: now says a task resolves its own conflict with the plan's branch, and escalates only where that can't be done. It cites `SAL-CN-20` for the queue and `SAL-CN-9` for the details. 2. `ConflictBegun`: the record, `With` and `Base` now cover tasks of no plan too. 3. `MergeQueued`: now covers a plan's branch as well as the repository's. 4. `Driver.MergeQueues`: now "Where merges into one branch take turns". 5. `NotDoneBefore`: the summary now includes a mend that is approved but not yet merged. What it returns is unchanged. 6. `page.md`: "A Desk's column is ordered as above." now follows the sentence on what is folded, and I re-wrapped the lines around both places. 7. `Scenes.cs`: the blank line is back.  **Checks:** the build passes, and the plan view, world view, archive dialog and mock tests I selected pass (300 tests). The full test run is left to the `check` step. I did not look at the page in a browser.  **Not changed:** `page.md`, near line 508, says "A plan ended when its last gate landed or it was declined". That is still true, but it doesn't say which date wins when both happened. Adding "a plan that landed and was declined later keeps the date it landed" would settle it; I left it because the task limits changes to its list. | 99578 | ea6c97eb |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Two-word line left in page.md by the re-wrap   docs/salon/manual/page.md:725 is now only "small marks,", in the middle of the paragraph on what is folded away. The re-wrap stopped there and did not run on into "each a letter named, as a tip and to a screen reader ...". Item 6 asked for lines wrapped like those around them, and no line near it is this short, though several are ragged. It renders the same, so it does not hold the change. Joining it with the lines below would finish the item. - follow-up: page.md does not say which end date wins   docs/salon/manual/page.md:506 says "A plan ended when its last gate landed or it was declined, as its log has it". For a plan that landed and was declined later, it does not say which date the archive dialog shows. PlanView.EndedAt now settles that: the date it landed. The task limits changes to its list, so the author rightly left the sentence and named it. One clause would do: a plan declined after its last gate landed keeps the date it landed. | 145750 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2335C7A7A982841B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,529 tests passed

## Tool calls

- implement attempt 1: `search_files` 16, `read_file` 15, `test` 2, `build` 1
- review attempt 1: `read_file` 8, `search_files` 10, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: Two-word line left in page.md by the re-wrap   docs/salon/manual/page.md:725 is now only "small marks,", in the middle of the paragraph on what is folded away. The re-wrap stopped there and did not run on into "each a letter named, as a tip and to a screen reader ...". Item 6 asked for lines wrapped like those around them, and no line near it is this short, though several are ragged. It renders the same, so it does not hold the change. Joining it with the lines below would finish the item. - follow-up: page.md does not say which end date wins   docs/salon/manual/page.md:506 says "A plan ended when its last gate landed or it was declined, as its log has it". For a plan that landed and was declined later, it does not say which date the archive dialog shows. PlanView.EndedAt now settles that: the date it landed. The task limits changes to its list, so the author rightly left the sentence and named it. One clause would do: a plan declined after its last gate landed keeps the date it landed."

## Files reported changed

- `docs/salon/concepts/SAL-CN-8-plan-step.md`
- `docs/salon/manual/page.md`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Core/WorldView.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Mock/Scenes.cs`
- `tests/Salon.Core.Tests/PlanViewTests.cs`
