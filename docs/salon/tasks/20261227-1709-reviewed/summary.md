---
task: 20261227-1709-reviewed
address: SAL-TK-1024
workflow: reviewed
steps: SAL-PL-92j
stopped: reviewed
started: 2026-12-27T06:09:37Z
ended: 2026-12-27T06:54:47Z
branch: sal/tk-1024
base: 759b69bff633350993c6a0296c3aa83d8ba49081
tokens: 529931
by-model: claude-opus-5-6=132314, claude-sonnet-5-6=265303
budget: 0
---

# Task 20261227-1709-reviewed

## Task

> Read "Decided" and "The author's choices" in `docs/salon/plans/SAL-PL-92-git-submodules.md` first: a conflict of two pointers is the person's, and salon never pushes or fetches a submodule.
>
> **What git does, already settled by a test**
> - `Two_moves_of_a_pointer_merge_along_one_line_of_history_and_conflict_along_two` in `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs`: where one library commit contains the other, `Conflicts` is empty and `MergeCommits` gives the further one. Where neither does, `Conflicts` names the pointer and `MergeCommits` answers null.
> - Not settled: what `Conflicts` answers where the main checkout's submodule lacks one of the two commits, or is not initialised. Settle it by a test in `SubmoduleTests`, and say in your account what git answered. If git calls that a conflict although the commits are on one line, the escalation must still be true and of use to the person.
>
> **Finding the pointers**
> - `IRepository.SubmodulesAt(commit, paths)` answers those of the paths that are submodules in that commit, with their ids. Ask it only once `Conflicts` has named files, for both sides. One side may have no pointer at the path, where it removed the submodule or put files there. The record and the message must hold for that too.
>
> **The plan's branch**
> - `PlanBranches.TakeIn` (`src/Salon.Engine/PlanBranches.cs`) makes the `BranchConflicted`. The record and `BranchConflict` are in `src/Salon.Core/PlanRun.cs`, where `Apply` builds the second from the first. The new member is optional, so that an old log reads.
> - `PlanScheduler.Mend` spells out the test that `Mendable` also makes, so both need the pointer. `OwnerNews.MendStep` and `OwnerRoom` call `Mendable` and follow it.
> - `PlanTasks.ForMend` asks `Conflicts` again at the branch's present tip, which may have moved since the record. Refuse where the recorded conflict or the present one holds a pointer, before `MergeMarked`.
> - `Owner.cs`, at `if (state.Conflict is { } conflict)`: keep the event's key `conflict:<commit>` and that it escalates as `Escalations.Conflict`. After the hand merge, `TakeIn` already finds the branch holding the commit and ends the conflict.
> - In the same file, `PlanBranches.RunChecksAsync` calls `FillSubmodules`. That call must stay: no test holds it until SAL-PL-92n.
>
> **A task's own conflict**
> - `Driver.TakeInConflict` (`src/Salon.Engine/Driver.cs`): the local function `Unresolved` holds the words on the merge by hand, and `AfterHandMerge` ends them. Look for pointers after `MergeTicks`, which merges only where the plan's document alone conflicts, and before the limit, the author and `MergeIn`.
> - `ReopenForConflict` leads a held task of no plan to the same place, and needs no change of its own that I can see.
>
> **Texts**
> - `docs/salon/concepts/SAL-CN-9-plan-branch.md`: both parts under "Conflicts and mends". `docs/salon/manual/workflows.md`: "Git submodules".
>
> **Tests**
> - `tests/Salon.Engine.Tests/OwnerMendTests.cs`: copy `A_mend_is_refused_where_nothing_of_the_branch_waits_or_a_conflict_is_the_users_to_merge`, which records a `BranchConflicted` by hand, and `The_server_starts_the_mend_an_owner_asked_for_once` for what the server starts. Give the pointer a path inside the plan's territory, or the old rule already refuses it.
> - `tests/Salon.Engine.Tests/PlanConflictTests.cs` shows how to approve a plan in a test (`Approved`), move its branch while a task runs (`Moving`), and check the words on the merge by hand (`AssertMayBeMergedByHand`). It uses the simulated repository, so take the pattern over to `TestRepo`. Its tests must stay green unchanged.
> - `tests/Salon.Engine.Tests/SubmoduleTests.cs`: `AddSubmodules`, `NewerLibrary`, `Pointer`, `Writing` and the provider `Hands` give a task that moves a pointer. Two diverged commits must both be fetched into the main checkout's `Modules/X`, and each be on a branch of `_library`, or `move_submodule` refuses them.
> - `SubmoduleTests` is in the `process` tier, which no check of this task runs. Run it with the `test` tool and `everyTier` true, and say in your account that you did and what it answered. The person reads that account at the gate.
>
> The step's line, as the user approved it: **Pointer conflicts go to the person.** The person merges a conflict that has a submodule's pointer among its files, and salon starts neither a resolving author nor a mend for it. `PlanBranches.TakeIn` asks the member that `SAL-PL-92f` defines which conflicting files are pointers. `BranchConflicted` and `BranchConflict` (`src/Salon.Core/PlanRun.cs`) gain those files, each with the pointer's id on the plan's branch and on the repository's branch, and a log written without them reads as now. `PlanScheduler.Mend` and `PlanScheduler.Mendable` give no mend for a recorded conflict that holds a pointer, so neither the server nor the owner's `mend` starts one, and `PlanTasks.ForMend` refuses `salon task <workflow> --mend` for it. `Driver.TakeInConflict` asks the same member, for a task of a plan and of no plan, and escalates before it merges anything or opens an author. One message, defined in `PlanRun.cs`, names each submodule and its two commits, and says to merge the two in the library's repository, push, fetch into the submodule, and merge the branches here by hand with the pointer at the library's merge. The driver's escalation and the refusal of `ForMend` give the message. For a task's own conflict, the escalation of `Driver.TakeInConflict` keeps, after the shared message, the words the escalation has today about a merge by hand. Those words say to merge the plan's branch, or the repository's branch for a task of no plan, into the task's branch in one merge commit, to record that commit with `salon update <task>` and then to retry the task, and say what a retry runs (`AfterHandMerge`). `Owner.cs` words the plan's conflict with the message, in place of the words that a mend is awaited or may be asked for, so the owner is told the message and the plan's conflict escalation holds the message. On the page the person reads the escalation's full text, behind its button in the plan's column. Once the escalation waits on the person, the escalation is in the command bar, in the conversation of whoever passed the escalation up. Both places follow `docs/salon/styles/layout.md`: the rule that begins "An escalation shows in the column its title", and the rule on escalations under "Where each thing is read and answered", so no drawing code changes. `salon plan show <address>` prints the escalation's text once the escalation has been passed up, and until then prints which files conflict (`PlanCheck.Show`), so `PlanCheck.cs` does not change. The refusal of an owner's mend in `OwnerRoom.cs` names a pointer among its reasons. A conflict that git resolves by itself lands as today. `SAL-CN-9-plan-branch.md`, "Conflicts and mends", and `workflows.md` say so. The tests in `OwnerMendTests` record a pointer conflict in a plan's log over the simulated repository and catch: a mend of a pointer in the plan's territory started by the server, or accepted from the owner; a message that lacks the submodule or a commit. The tests in `SubmoduleTests` use real git, which alone holds a submodule, and catch: a taking in that records no pointer; a task's work merged with one of two diverged pointers dropped without a word; a task's pointer escalation that does not say to record the hand merge with `salon update <task>` and retry the task, so the person merges and cannot go on; a mend started by hand.
>
> This is step SAL-PL-92j of the plan in docs/salon/plans/SAL-PL-92-git-submodules.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Step `SAL-PL-92j` is built: a conflict of two submodule pointers now goes to the person, and I ticked it in the plan.  **What changes** - **A plan's conflict** records each pointer with its commit on both branches, and old logs still read. The server and the owner start no mend, and `salon task <workflow> --mend` is refused. - **A task's own conflict** escalates before anything is merged or any author is opened. It keeps the existing words about merging by hand, `salon update <task>` and retry. - **One message**, defined in `PlanRun.cs`, names each submodule and its two commits and says how to merge them by hand. - **Docs:** `SAL-CN-9` and `workflows.md` describe this.  **What git answered** where the main checkout's submodule can't show both commits, with the two on one line of history:  \| Main checkout's submodule \| `Conflicts` answers \| \|---\|---\| \| holds both commits \| no conflict \| \| lacks one commit \| `Modules/X` conflicts \| \| deinitialised, repository still under `.git/modules` \| no conflict \| \| never initialised \| `Modules/X` conflicts \|  So git does sometimes call a one-line move a conflict. The message stays true there: it says that where one commit already holds the other, that commit is the merge, and how to initialise the submodule.  **Two files outside the plan's list** - **`GitSourceControl.cs`:** where one side put files at the submodule's path, git named the conflict `Modules/X~<commit>`. The pointer would not have been found, and an author would have been opened. It now reads as `Modules/X`. - **`ISourceControl.cs`:** the doc comment on `Conflicts` now says so.  **Tests** - **`SubmoduleTests`:** I ran it with the `test` tool and `everyTier` true, since no check of this task runs it. It answered 10 passed, 0 failed. No source file changed after that run. - **`OwnerMendTests`:** 12 passed. - **Related classes,** also with `everyTier` true (plan conflicts, escalations, owner news, scheduler, source control, text and architecture rules): 404 passed, 0 failed. - **Build:** passes. I did not run the whole test suite.  **Not verified** - No test makes the hand merge and then runs `salon update` and retry, or has the plan's branch take it in. From reading the code, the check for leftover merge marks ignores a pointer, so it shouldn't block that route. - I did not look at the page, as no drawing code changed.  **Left for later:** a plan in conflict can still read as the owner's to mend (`PlanDoing.cs`) when only the person can merge it. This already happened for conflicts outside the plan's territory. | 265303 | 976f7820 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: No run goes from a hand merge back to a landed task   The tests stop at the pointer escalation. No test merges by hand, runs `salon update <task>` and retries, and none has `TakeIn` find a hand merge of a plan's pointer. By reading, both routes hold: `RecordMerge` calls `Marked`, and `ReadFileAt` answers null for a 160000 entry, so a pointer never counts as a leftover mark; `TakeIn` ends the conflict once the plan's branch holds the repository's commit. To see it: in a repository with a submodule, let a task and the checked-out branch move the pointer to two diverged library commits. Merge as the escalation says, run `salon update <task>` and retry with no note. Expected: the merge is recorded, the check and review run with no author, and the task lands with the pointer at the library's merge. - follow-up: A plan's message does not say which branch to merge into   `PointerConflict.Told` says "merge the branches here by hand", as the approved step words it. A task's escalation then adds the direction (merge the branch into the task's branch in one merge commit). The plan's escalation in `Owner.cs` and the refusal of `PlanTasks.ForMend` add nothing. A person who merges the plan's branch into the repository's would put the plan's work there without its gate. SAL-CN-9 says the merge goes into the plan's branch; the plan's escalation could say so too, and that the plan's branch must not stay checked out, as `TakeIn` moves no branch that is. - follow-up: The owner's `mend` tool text does not name pointers   `src/Salon.Core/Texts/owner-tool-mend.md` ends: do not use the tool for a conflict in a file outside the plan's territory. A pointer inside the territory is now refused too. The refusal in `OwnerRoom.cs` says so and the event the owner is told no longer offers a mend, so at worst a call is wasted. The step did not list this file. - follow-up: The plan's line shows a pointer conflict as the owner's   `PlanDoing.cs` answers any `state.Conflict` with `Mended(...)`, which sets `OwnerMends`, also where the conflict holds a pointer and only the person can merge it. The same was already so for a conflict outside the plan's territory or in the plan's document. One test of the kind `PlanScheduler.Mendable` makes would serve all three; that rule lives in `Salon.Engine`, so it would have to move to Core. | 264628 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `5E01B9C828036F5D`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,827 tests passed

## Tool calls

- implement attempt 1: `read_file` 28, `search_files` 36, `test` 7, `build` 1, `plan_step` 1
- review attempt 1: `read_file` 15, `search_files` 14, `test` 2, 1 refused

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 7 min in all to start or for the machine's resources
- refused: review attempt 1: `send_report` refused once: "The title of finding 4 is 61 characters long, and the most is 60. Put the rest in its detail."
- review finding: review attempt 1: passed with findings: "- unverified: No run goes from a hand merge back to a landed task   The tests stop at the pointer escalation. No test merges by hand, runs `salon update <task>` and retries, and none has `TakeIn` find a hand merge of a plan's pointer. By reading, both routes hold: `RecordMerge` calls `Marked`, and `ReadFileAt` answers null for a 160000 entry, so a pointer never counts as a leftover mark; `TakeIn` ends the conflict once the plan's branch holds the repository's commit. To see it: in a repository with a submodule, let a task and the checked-out branch move the pointer to two diverged library commits. Merge as the escalation says, run `salon update <task>` and retry with no note. Expected: the merge is recorded, the check and review run with no author, and the task lands with the pointer at the library's merge. - follow-up: A plan's message does not say which branch to merge into   `PointerConflict.Told` says "merge the branches here by hand", as the approved step words it. A task's escalation then adds the direction (merge the branch into the task's branch in one merge commit). The plan's escalation in `Owner.cs` and the refusal of `PlanTasks.ForMend` add nothing. A person who merges the plan's branch into the repository's would put the plan's work there without its gate. SAL-CN-9 says the merge goes into the plan's branch; the plan's escalation could say so too, and that the plan's branch must not stay checked out, as `TakeIn` moves no branch that is. - follow-up: The owner's `mend` tool text does not name pointers   `src/Salon.Core/Texts/owner-tool-mend.md` ends: do not use the tool for a conflict in a file outside the plan's territory. A pointer inside the territory is now refused too. The refusal in `OwnerRoom.cs` says so and the event the owner is told no longer offers a mend, so at worst a call is wasted. The step did not list this file. - follow-up: The plan's line shows a pointer conflict as the owner's   `PlanDoing.cs` answers any `state.Conflict` with `Mended(...)`, which sets `OwnerMends`, also where the conflict holds a pointer and only the person can merge it. The same was already so for a conflict outside the plan's territory or in the plan's document. One test of the kind `PlanScheduler.Mendable` makes would serve all three; that rule lives in `Salon.Engine`, so it would have to move to Core."

## Files reported changed

- `docs/salon/concepts/SAL-CN-9-plan-branch.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Core/Owner.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/OwnerRoom.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanScheduler.cs`
- `src/Salon.Engine/PlanTasks.cs`
- `src/Salon.SourceControl.Abstractions/ISourceControl.cs`
- `src/Salon.SourceControl.Git/GitSourceControl.cs`
- `tests/Salon.Engine.Tests/OwnerMendTests.cs`
- `tests/Salon.Engine.Tests/SubmoduleTests.cs`
