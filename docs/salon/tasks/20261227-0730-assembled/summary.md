---
task: 20261227-0730-assembled
address: SAL-TK-993
workflow: assembled
stopped: gate
started: 2026-12-26T20:30:59Z
ended: 2026-12-26T20:53:41Z
branch: sal/tk-993
base: 114a545b91816b249763c1c322859dd2dee9546f
tokens: 504933
by-model: claude-opus-5-6=120073, claude-sonnet-5-6=264787
budget: 0
---

# Task 20261227-0730-assembled

## Task

> A person who takes the marks of a merge out of a task's files by hand must be able to have salon record it, also where the other branch has not moved since.
>
> THE FAULT, found by a review of SAL-TK-971 and read in the code, not run
> - A task can escalate with "The marks of the merge are still in <files>." By then salon has begun the merge itself, so the task's head already holds the other branch's tip.
> - The person takes the marks out and commits that on the task's branch. `Retry` then refuses, since `RequireBranchAtHead` in `src/Salon.Engine/Driver.cs` finds the branch moved. `salon update` should record the commit, but `BringUpToDate` in the same file records a hand-made commit only where it is a merge whose second parent is a commit the task did not hold (`Repo.IsAncestor(second, target) && !Repo.IsAncestor(second, head)`).
> - So until the other branch gains a commit, the person's fix cannot be recorded. The tests work round this: `MarkedMend` in `tests/Salon.Engine.Tests/PlanConflictTests.cs` adds `docs/notes/later.md` so that there is something to merge. `Marks_taken_out_by_hand_after_an_approved_gate_...` does the same.
> First show the fault with a test that does without that added commit. If it does not fail, say so and stop at the smaller items below.
>
> WHAT IS WANTED
> 1. `salon update` records an ordinary commit made by hand on the task's branch where all of these hold: the task waits because marks of a merge were left in its files; the branch is at one commit whose only parent is the head the task expects; that commit changes only files that had marks left; and no mark is left in them. The task's base stays what it was, as nothing new was taken in. If the other branch has moved as well, the commit is recorded, and what is told says plainly whether the branch's news was taken in too.
> 2. A `salon retry` with no note then runs the checks and the reviews over the person's commit, and no author, as it does today after a recorded merge by hand (SAL-CN-3). An approved gate opens again after them. Nothing recorded this way may reach a merge unchecked.
> 3. Any other commit made by hand is still refused: one that changes another file, one that leaves a mark, several commits, or a branch moved elsewhere. The reason told names which of these it was where that is known, and what the person can do.
> 4. The refusal of a retry over a moved branch says that `salon update` records a fix or a merge made by hand. `RequireBranchAtHead` is called from several places, so give the hint only where `salon update` can help.
> 5. An older log must still be read. If the event `BroughtUpToDate` cannot say this truly, extend it so that old logs keep their meaning. A crash between moving and recording must leave nothing wrong.
> 6. In `Driver.cs` the summary that opens "The retry of an escalated task" stands above the summary of `RequireDraftSubject`, which so has two while `Work.Retry` has none. Move it to `Retry`.
>
> DOCUMENTS
> In `docs/salon/concepts/SAL-CN-3-escalation.md` the sentence "`salon update` records a merge made by hand" should say that it records marks taken out by hand too, under the limits above. Change no other rule there. `docs/salon/manual/commands.md` describes `salon update`; change it only where it would otherwise be untrue.
>
> TESTS
> In `PlanConflictTests.cs`, with the simulated repository: the fix by hand recorded and merged with the other branch unmoved, for a task with no gate and for one past an approved gate; checks that fail on the person's commit escalate; and each refusal of item 3. Keep the tests of a merge by hand. Drop the added commit from `MarkedMend` only where a test does not need it.
>
> It is done when the build and the first tier of tests pass and the account says how each item was met.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I've finished and reported the step; this is the summary.  `salon update` can now record marks you take out by hand, even when the other branch hasn't moved. I showed the fault first: the new test failed because salon left the hand commit unrecorded. The build now passes, as do the first-tier tests in the classes I selected, not the whole suite. All 35 tests in `PlanConflictTests` also pass with the tier filter off.  How each item was met:  1. **Recording the fix:** it is recorded when the task is waiting over marks and there is one commit on the expected head. That commit must change only marked files and leave no mark. The base stays where it was. If the other branch has moved too, its news is then merged in. If that can't be done, the message says the fix was recorded but the news was not taken in. 2. **Retry:** a retry with no note runs the checks and reviews over your commit, with no author. An approved gate opens again after them. 3. **Refusals:** a commit that changes another file, leaves a mark, is one of several, or moves the branch elsewhere is refused. The message says which, and what to do. 4. **Hint on retry:** only the retry refusal now mentions `salon update`. It says "a fix or a merge" where marks are left, and "a merge" otherwise. 5. **Older logs:** `BroughtUpToDate` has a new `MarksTakenOut` flag, so old logs read as before. Recording the fix moves no branch, so a crash there leaves nothing half-done. 6. **Misplaced summary:** it now sits on `Work.Retry`.  I updated the sentence in SAL-CN-3 and left `commands.md`, which is still true. The two existing merge-by-hand tests that relied on the extra commit in `MarkedMend` now add it themselves.  Left open: - **Not checked:** nothing was run against real git, and the new success messages from `salon update` have no test. - **Limit:** if the task escalated for another reason, such as a failed check, while marks are still in its files, a hand fix still can't be recorded. | 264787 | 80951d42 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: No test of what `salon update` prints for a recorded fix   `UpdateAsync` in `src/Salon.Cli/Program.cs` has two new success lines: one for a fix recorded with nothing new to take in, one for a fix recorded with the branch's news taken in as well. I read them as right, but no test runs them. The tests cover only the events and the text of `NotUpToDate`. `An_escalated_task_is_brought_up_to_date_by_its_id_and_a_second_asking_is_refused` in `SummaryAndCliTests.cs` shows how one could be written. The task's list of tests did not ask for it. - follow-up: Update on a checkout that holds the task's own branch   For a task of no plan, `BringUpToDate` in `src/Salon.Engine/Driver.cs` takes `with` from `Repo.CheckedOutBranch()`. Someone who switched the main checkout to the task's branch to commit the fix, and runs `salon update` there, has the fix recorded correctly. But the event's `With` is then the task's own branch, and the command says that branch `had nothing new to take in`, even where the branch the task merges into has moved. A merge by hand had the same source for `with` before this change.      Related: where the other branch has moved, the update now records the fix and then moves the task's branch to a merge. `AdvanceBranch` does that with `git update-ref`, which does not look for a checkout. A person's own worktree still on that branch would then show the merged-in changes as undone. Refusing, or saying so, where the task's branch is checked out would cover both. I found this by reading and did not run it. - follow-up: A fix commit with a merge on top is not called several   `Unrecorded` in `src/Salon.Engine/Driver.cs` chooses its reason by the tip's parents. Where a person commits the fix and then merges the other branch on top, the tip has two parents, so the reason gives the rule for a merge by hand and not `It holds several commits since`. The refusal is right, and the advice to move the branch back still works. Only the named cause is less exact. | 240146 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AF815EFC57074346`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,681 tests passed

## Tool calls

- implement attempt 1: `search_files` 28, `read_file` 32, `test` 4, `build` 1, 2 refused
- review attempt 1: `read_file` 16, `search_files` 11, `test` 2

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `read_file` refused 2 times: "Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- follow-up: No test of what `salon update` prints for a recorded fix   `UpdateAsync` in `src/Salon.Cli/Program.cs` has two new success lines: one for a fix recorded with nothing new to take in, one for a fix recorded with the branch's news taken in as well. I read them as right, but no test runs them. The tests cover only the events and the text of `NotUpToDate`. `An_escalated_task_is_brought_up_to_date_by_its_id_and_a_second_asking_is_refused` in `SummaryAndCliTests.cs` shows how one could be written. The task's list of tests did not ask for it. - follow-up: Update on a checkout that holds the task's own branch   For a task of no plan, `BringUpToDate` in `src/Salon.Engine/Driver.cs` takes `with` from `Repo.CheckedOutBranch()`. Someone who switched the main checkout to the task's branch to commit the fix, and runs `salon update` there, has the fix recorded correctly. But the event's `With` is then the task's own branch, and the command says that branch `had nothing new to take in`, even where the branch the task merges into has moved. A merge by hand had the same source for `with` before this change.      Related: where the other branch has moved, the update now records the fix and then moves the task's branch to a merge. `AdvanceBranch` does that with `git update-ref`, which does not look for a checkout. A person's own worktree still on that branch would then show the merged-in changes as undone. Refusing, or saying so, where the task's branch is checked out would cover both. I found this by reading and did not run it. - follow-up: A fix commit with a merge on top is not called several   `Unrecorded` in `src/Salon.Engine/Driver.cs` chooses its reason by the tip's parents. Where a person commits the fix and then merges the other branch on top, the tip has two parents, so the reason gives the rule for a merge by hand and not `It holds several commits since`. The refusal is right, and the advice to move the branch back still works. Only the named cause is less exact."

## Files reported changed

- `docs/salon/concepts/SAL-CN-3-escalation.md`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/SummaryWriter.cs`
- `tests/Salon.Engine.Tests/PlanConflictTests.cs`
