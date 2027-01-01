---
task: 20270101-1230-assembled
address: SAL-TK-1256
workflow: assembled
stopped: gate
started: 2027-01-01T01:30:04Z
ended: 2027-01-01T01:48:32Z
branch: sal/tk-1256
base: d61feae796a80af20a948fcb966ec821a5f2f4ec
tokens: 422752
by-model: claude-opus-5-6=139058, claude-sonnet-5-6=144636
budget: 0
---

# Task 20270101-1230-assembled

## Task

> A plan's gate lands everything the plan's branch holds, but the landing's section on the page lists only the tasks of the steps the gate waits on. A step that was merged on the plan's branch and that the gate does not wait on is landed unseen, and every later gate then leaves it out as landed. Fix that, and make the landing's size and diff come straight from git instead of from a file. Both parts are settled as below. The person's approval of this task agrees the changed meaning of "landing's tasks".
>
> PART 1. The landing's tasks.
>
> Where: `GateQuoting.LandingTasks` in `src/Salon.Engine/GateQuoting.cs`. It takes `document.ComesAfter(gate)` and lists the tasks of those steps only. `LandingMerged` in `src/Salon.Core/PlanRun.cs` marks every merged task of the plan `Landed`, whichever steps the gate waited on; that is right and stays.
>
> Wanted: a landing's tasks are
> - the tasks in the plan's log that build a step or a part and are merged, and not dropped, discarded or landed; and
> - the tasks named by ticks in the plan's document at the landing's commit that were not in the document at `state.Holds` (the commit the landing's diff starts from), for a task that the log does not hold. The present code already treats those as landed when the tick was there before.
>
> It does not matter whether the gate waits on the step. `PlanLandings.Holding` in `src/Salon.Engine/PlanLandings.cs` already works out what a landing carries in this sense, and is worth reading first.
>
> Keep as now: a task that mends the branch belongs to no step and is left out; each task appears once, under the first of its steps, a part before the step it is a part of; the list is in the order of the document's steps; null where the log has no such landing or the plan cannot be read.
>
> Take care: a step the gate does not wait on can be merged on the plan's branch after the landing's commit. Such a task is not in that landing and must not be listed.
>
> Leave `GateQuoting.Unlisted`, `Added`, the quotations and the owner's findings as they are.
>
> PART 2. The landing's size and diff.
>
> Now: `PlanLandings.WriteDiff` writes `landing-<gate>.diff` and a `.commit` file beside it, and `PlanLandings.ReadDiff` returns the diff only where the `.commit` file names the landing's commit. `FolderTaskFeed.LandingDiffAsync` in `src/Salon.Host/FolderTaskFeed.cs` calls it. Since the file is written after the gate is recorded, `src/Salon.UI/Components/LandingWork.razor` has to ask again when the first answer is null.
>
> Wanted: the feed reads the difference from git, between `state.Holds` and the landing's commit, where the landing is the plan's `Landing` or its `Approving`. `GateQuoting.Added` reads the same difference with `repository.ReadDiff(state.Holds, commit)`. Read it once, count the size from the whole text and cut the shown text with `TaskArchive.Cut`, as `ReadDiff` does now. Null where it cannot be read, so that the page still says "Size cannot be read".
>
> Then remove what only the file served: the `.commit` file, the delete before the write in `WriteDiff`, and the repeated ask in `LandingWork.razor` with any field that only it uses. Keep writing the `.diff` file: `salon plan show` prints its path (`src/Salon.Cli/PlanCheck.cs`). Search for other users of the `.commit` file before you remove it.
>
> CONCEPT. In `docs/salon/concepts/SAL-CN-10-gate.md`, section "What a landing shows", change the paragraph that defines the **landing's tasks** and the paragraph on the size and the diff, so that they say the above. Change nothing else there. `docs/salon/manual/page.md` stays true as it is.
>
> TESTS. Start from `tests/Salon.Engine.Tests/LandingShowsTests.cs`:
> - Beside `A_landing_shows_the_tasks_behind_its_gate_and_none_that_an_earlier_gate_landed`, with its helpers `Approved`, `Ran`, `Ticked`, `Save`, `Record` and `Shown`: a merged step that the gate does not wait on is shown at that gate, and is not shown again at the next gate. It must fail on the old code.
> - A step merged after the landing's commit is not shown at that landing.
> - `A_diff_that_cannot_be_read_gives_none_and_a_long_one_is_counted_whole_and_cut` and `The_pages_feed_reads_the_tasks_and_the_diff_of_a_shown_landing` lay text over the `.diff` file through the helper `Written`, because the simulated repository does not write git's form of a diff. They must now go through the repository. `GitShaped` in `tests/Salon.Engine.Tests/ReadingTests.cs` shows how to replace the answer of `IRepository.ReadDiff`. Also assert that the size is read for a landing that is being approved.
> - `tests/Salon.UI.Tests/LandingWorkTests.cs`: change or remove only what tests the repeated ask.
>
> Done when both parts hold, the tests above pass, and the concept says what the code does. In your account, say which test failed on the old code.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Both parts are done. The build passes, and the tests I selected pass in the first tier.  **Landing's tasks** (`src/Salon.Engine/GateQuoting.cs`) - A landing now lists every task it brings, whether or not its gate waits on the step. - A task from the plan's log counts only if its merge is on the landing's commit, so one merged later isn't listed.  **Size and diff** - The page now reads them from git, for a landing that is shown or being approved. - The `.commit` file, the delete before the write and the repeated ask in `LandingWork.razor` are gone. I found no other user of the `.commit` file. - The `.diff` file is still written for `salon plan show`.  **Concept:** I changed the two paragraphs in `SAL-CN-10-gate.md`.  **Tests** - **Failed on the old code:** `A_merged_step_the_gate_does_not_wait_on_is_shown_there_and_not_again_at_the_next_gate`. I checked by putting the old task selection back for one run. It failed at the first assertion, so the next-gate assertion wasn't reached on the old code. - **Later merges:** `A_step_merged_after_the_landings_commit_is_not_shown_at_that_landing` guards the new merge check. I didn't run it with that check removed. - **Diff tests:** they now read through the repository, using `GitShaped`, which I made `internal`. A new one reads the size of an approved landing after a taking in. - **`LandingWorkTests.cs`:** unchanged, as nothing there tested the repeated ask.  **One risk:** if writing the `.diff` file fails, an earlier landing's file can stay, and `salon plan show` would name it. This follows from removing the delete, as asked. The page isn't affected.  I didn't run the process tier or take a `look`, as the page draws the same things as before. `.commit` files already on disk stay there and nothing reads them. | 144636 | 3a10988a |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: LandingTasks' summary misstates which ticks count   src/Salon.Engine/GateQuoting.cs, the summary of LandingTasks: "those of no plan that a tick new since the last landing or taking in names". After a taking in, state.Holds is the commit of the repository's branch that was taken in, and its document lacks the ticks made on the plan's branch since the last landing. So a tick made before the taking in is still listed, which is right, but the summary reads as if it were left out. The code, the comment inside the method and SAL-CN-10 are right. Suggested words: "and those the log does not hold that a tick names, where the document at the commit the landing's diff starts from did not have the tick". - follow-up: `salon plan show` can name an earlier landing's diff   The task asked for the delete before the write in PlanLandings.WriteDiff to go. Where the same gate is shown again at a newer commit and the write fails, landing-<gate>.diff can keep the earlier landing's text, and src/Salon.Cli/PlanCheck.cs prints its path as what the branch holds now. Before, the path named no file. It needs a failed write, and the page is not affected, as it reads git. The author named this too. If it matters, `plan show` could print the path only where WriteDiff succeeded for that commit. | 278116 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `ACF917A978FD6256`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,654 tests passed

## Tool calls

- implement attempt 1: `read_file` 13, `search_files` 18, `build` 5, `test` 4
- review attempt 1: `read_file` 13, `search_files` 14, `test` 1, `build` 1, `look` 2

## Friction

- waited: 6 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: LandingTasks' summary misstates which ticks count   src/Salon.Engine/GateQuoting.cs, the summary of LandingTasks: "those of no plan that a tick new since the last landing or taking in names". After a taking in, state.Holds is the commit of the repository's branch that was taken in, and its document lacks the ticks made on the plan's branch since the last landing. So a tick made before the taking in is still listed, which is right, but the summary reads as if it were left out. The code, the comment inside the method and SAL-CN-10 are right. Suggested words: "and those the log does not hold that a tick names, where the document at the commit the landing's diff starts from did not have the tick". - follow-up: `salon plan show` can name an earlier landing's diff   The task asked for the delete before the write in PlanLandings.WriteDiff to go. Where the same gate is shown again at a newer commit and the write fails, landing-<gate>.diff can keep the earlier landing's text, and src/Salon.Cli/PlanCheck.cs prints its path as what the branch holds now. Before, the path named no file. It needs a failed write, and the page is not affected, as it reads git. The author named this too. If it matters, `plan show` could print the path only where WriteDiff succeeded for that commit."

## Files reported changed

- `docs/salon/concepts/SAL-CN-10-gate.md`
- `src/Salon.Engine/GateQuoting.cs`
- `src/Salon.Engine/PlanLandings.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.UI/Components/LandingWork.razor`
- `tests/Salon.Engine.Tests/LandingShowsTests.cs`
- `tests/Salon.Engine.Tests/ReadingTests.cs`
