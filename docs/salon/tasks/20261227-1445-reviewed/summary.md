---
task: 20261227-1445-reviewed
address: SAL-TK-1013
workflow: reviewed
steps: SAL-PL-91p
stopped: reviewed
started: 2026-12-27T03:45:25Z
ended: 2026-12-27T04:28:32Z
branch: sal/tk-1013
base: 2a42ca7187bc8329837baddf019623697e05cfdb
tokens: 869555
by-model: claude-opus-5-6=258201, claude-sonnet-5-6=353153
budget: 0
---

# Task 20261227-1445-reviewed

## Task

> **What there is.** Feedback pieces are kept machine-wide by `FeedbackStore` (`src/Salon.Engine/FeedbackStore.cs`); `ReadAll()` gives a `FeedbackListing`, and `ReadingRepository()` names the one repository (`Key`, `Path`; may be null, may throw `FeedbackException`) whose agents read it. `FeedbackState` (`src/Salon.Core/Feedback.cs`) has status, `Work`, `Reason`, `SetBy`. Read the concept `docs/salon/concepts/SAL-CN-19-feedback.md` ("Rules", "The reading repository") first.
>
> **Settled: the shape**
> - One class, `FeedbackStanding` in Engine, takes a `FeedbackListing` and gives it back with the pieces whose work is done reading as done. The Desk's tools and the page both use it, and a Specialist's room will use it in a later step, so nothing in it depends on `DeskRoom`.
> - Only pieces stored as taken up are judged. Where there are none, no repository is opened and no log is read. Pieces naming the same work, and all pieces of one listing, share one reading.
> - It is worked out at each reading and written nowhere. The stored state stays taken up.
> - A piece read as done keeps its `Work`, so it still tells which task or plan did it. The comment on `FeedbackState.Work` ("Null in any other state") must then be put right.
>
> **Settled: when work is done**
> - The work is looked up in the named reading repository, whichever repository's page or Desk asks. `Work` is normally a task's address or id, or a plan's address, but the person may type anything on the page. A name that matches nothing, a step of a plan, or anything else stays taken up.
> - *A task* is done where `TaskState.IsMerged` and its `Merge.Commit` is in the tip of the branch it was merged into (`Merge.Into`), or in the repository's own branch. So a plan's task counts once it is merged into the plan's branch. The log's "merged" alone is not enough: `PlanLandings.Reject` reverts a landing by setting the plan's branch back, and the task's log goes on saying merged. `Merge.Into` may no longer exist; then only the repository's branch is asked. A branch of a declined plan does not count either.
> - *A plan* is finished where its document, as the branch it lands into has it, has no step open (`PlanMarksDone.OnInto(...)` with `Open().Count == 0`, as `PlanFinishing.OfItself` judges it). `OnInto` also finds a document moved to `done/`. It gives null for a plan salon never approved; such a plan is finished where its document is in `plans/done/` at the repository's head. A declined plan is never done: `PlanState.Declined`, or a document in the declined folder (`PlanFiles.IsDeclined`).
> - Ask whether a commit is in a tip only through `LandedWork` (`In` or `Judge`), because a squash landing leaves no ancestry. A person's own `git revert` commit is not detected; do not try to.
> - Whatever cannot be told stays as stored: no repository named, its folder gone, a source control failure, a log that cannot be read. One such piece hides or changes no other, and the listing still comes. Besides `IOException`, `UnauthorizedAccessException`, `JsonException` and `SourceControlException`, catch `NotSupportedException`: Json gives it for a log line that names no kind of event. `TaskStates.Read` does not catch it; `Kept` in `DeskRoom.cs` does.
>
> **Where it goes in**
> - `src/Salon.Engine/DeskRoom.cs`: `ReadingFeedback` hands `_feedback.ReadAll()` to `FeedbackTelling.TryList` and `TryRead`. Apply the standing before that, since `TryList` filters by state, and the filters "done" and "taken up" must agree with what is told. The room has `_landedWork`, `_lastCommit` and `_archive`; the friction listing near line 880 shows `_lastCommit.Forget()` before the head is asked, which you need too, or a merge since the last call is missed.
> - `MarkFeedback` in the same file: `FeedbackStore.Mark` judges the stored state, so it would move a piece that reads as done. An agent may not: refuse it as `Mark` refuses a piece stored as done. The person's own setting and reopening on the page stay as they are. A reopened piece is stored open, so it is not judged.
> - `src/Salon.Host/Feedback.cs`: `PageFeedback.ListAsync`. It is made in `src/Salon.Host/HostApp.cs` (`AddServer`), where `LandedWork`, `ReadingRepositoryFactory` and `TaskArchiveFactory` can be had from the provider. The page shows the listing's state, so it needs no change. `tests/Salon.Host.Tests/FeedbackPageTests.cs` makes a `PageFeedback` directly and must follow its constructor.
> - `src/Salon.Engine/Factories.cs`: `DeskRoomFactory`, if the room is to be handed the class.
>
> **Read as models:** `OutsideMet.Holds` (a task's merge judged against a tip) and `ProposalWaits.OfPlan` and `OfTask` (declined plans, ended tasks). Do not use them for the answer itself: `OfTask` trusts the log alone, and `Holds` asks about the last gate, not whether the plan is finished.
>
> **Tests**, in `tests/Salon.Engine.Tests/FeedbackStandingTests.cs`, over `SimulatedTestRepo`:
> - `ProposalWaitTests.WithTask` starts a task that waits at its gate; `DecideAsync(..., approve: true)` merges it and `approve: false` declines it. Use it for the two cases the step names.
> - `LandedWorkTests` (`Approve`, `Run`, `PlanSquashed`) runs a plan's task and lands it by a squash. Use it for a plan's task before and after a landing, and with `PlanLandings.Reject` for a reverted landing that reads as taken up again.
> - Also: a finished plan and a declined one; a log that cannot be read beside a piece whose work is done; no source control asked where nothing is taken up.
> - `FeedbackToolsTests` (`Room`, `Name`, `Give`, `Told`, `Mark`) is the fixture for the Desk's side: the filters agree with the state told, and marking a piece that reads as done is refused. One test in `FeedbackPageTests` shows that the page's listing is judged too.
>
> **Documents.** In `docs/salon/manual/server.md`: the paragraph on `list_feedback`, `read_feedback` and `mark_feedback` (near line 272) and the section "Feedback's store". In the concept, "Rules": when a taken-up piece reads as done, that this is not stored, that a reverted landing takes it back, and that an agent may not move such a piece.
>
> The step's line, as the user approved it: **Done when the named work lands.** A piece taken up reads as done, to the list page and to the tools, where its named task of the reading repository is merged or its named plan there is finished; a reverted landing reads as taken up again, and a reopened piece is open. Nothing is written for this, and only taken-up pieces cost a read. The step updates `server.md` and the concept. Tests, over the simulated repository, catch: a merged task's piece left open to the person; a declined task's piece read as done.
>
> This is step SAL-PL-91p of the plan in docs/salon/plans/SAL-PL-91-feedback-from-the-page.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: SAL-PL-91p is built and ticked. A piece of feedback that is taken up now reads as done, on the list page and to the Desk's tools, once its named task is merged or its named plan is finished. Nothing extra is stored, so a reverted landing reads as taken up again, and the Desk can't move a piece that reads as done. The build passes and so do the test classes I selected; the whole suite is left to the check step.  Files changed beyond the plan's list: - **`src/Salon.Engine/LandedWork.cs`:** it now also catches `NotSupportedException`. Without this, one bad log line would break the lookup of squash landings, hiding that other pieces are done. - **`src/Salon.Engine/FeedbackStore.cs`:** the refusal message is shared, so marking a piece that reads as done is refused in the same words as a stored done one. - **`src/Salon.Core/Feedback.cs`:** corrected the comments on `Work`, as the task asked, and on `SetBy`. - **`src/Salon.Host/HostApp.cs`:** the page's feedback service is built here and needed the new class. - **`tests/Salon.Host.Tests/FeedbackPageTests.cs`:** follows the new constructor and adds the page test.  One choice to know about: a piece that reads as done shows no agent as having set that state, though the store keeps who took it up. I added no package or project references. | 273633 | 94a08a06 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: No-plan task on a declined plan's branch reads as done   `FeedbackStanding.TaskDone` (src/Salon.Engine/FeedbackStanding.cs, `var given = Addresses.Parse(task.Plan) is { } plan && ...`) decides whether the branch is a declined plan's from `task.Plan`, not from `Merge.Into`. The task settles it by the branch: "A branch of a declined plan does not count either."      A task of no plan has a null `Plan`, yet it can be merged into a plan's branch: `Driver.MergeBack` merges into whatever `Repo.CheckedOutBranch()` gives, and refuses no plan's branch. `LandedWork.In` provides for the same case ("A task of no plan squashed onto a plan's branch"). When that plan is then declined, its branch is tagged and stays. `given` is false, `BranchExists(into)` and `isIn` hold, and the piece reads as done though the work was given up. This also contradicts the sentence this change adds to SAL-CN-19: "nor has a task merged only into a declined plan's branch".      Judge the plan whose branch `into` is (`Address.Branch` gives `sal/pl-1` for SAL-PL-1). For a plan's own task that is the same plan, so one question covers both. The repository's branch must still be asked afterwards, as now. Found by reading; I did not run a case of it. - to fix: No test holds the rule on a declined plan's branch   In tests/Salon.Engine.Tests/FeedbackStandingTests.cs no task is merged into a plan's branch whose plan is then declined. `A_plan_reads_as_done_once_no_step_of_it_is_open_on_its_branch_and_never_once_declined` takes up only the plan, a step and free words, and runs no task. Taking `!given &&` out of `TaskDone` would leave every test passing, though that condition is a settled rule and the concept now states it.      Add the case: approve the plan, run its task (reads as done), `PlanDeclines.Decline`, then the task's piece reads as taken up. Add a row for a task of no plan merged while the plan's branch was checked out, which is the fault above. - to fix: The unreadable task log in the test is never read   In `A_plans_task_reads_as_done_on_the_plans_branch_and_still_once_a_squash_landed_it_and_the_branch_is_gone`, `Unreadable(Path.Combine(_repo.TasksDirectory, "broken", "events.jsonl"))` writes only `events.jsonl`. `TaskArchive.TaskIds()` lists only folders that also hold `workflow.json` (`TaskListing.HoldsBoth`), so `broken` is no task to salon. `Take("broken")` stays taken up because the name matches nothing, and neither `TaskDone` nor the squash lookup opens the log. That half of the test would pass whatever the code did with an unreadable task log. The plan log half (TST-PL-3) is sound.      Make it a real task whose log is damaged. Best is a task that was merged, with an unreadable line put after its `merged` event: the piece must then read as taken up because the log has a `Problem`, not because no merge was found. | 340466 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: SAL-PL-91p is built and ticked. A piece of feedback that is taken up now reads as done, on the list page and to the Desk's tools, once its named task is merged or its named plan is finished in the reading repository.  **How it behaves** - Nothing extra is stored, so a reverted landing reads as taken up again, and a reopened piece is open. - Work merged only into a declined plan's branch does not count. - A name that matches no task or plan, including a plan's step, stays taken up. So does anything salon cannot read. - The Desk can't move a piece that reads as done, and such a piece no longer shows which agent set its state. - Only taken-up pieces cause the repository to be read. - The concept SAL-CN-19 and `server.md` describe this.  **Fixed after review** - **Declined plans:** the check now looks at the branch a task was merged into, not the plan the task belonged to. A task of no plan merged into a plan's branch no longer reads as done once that plan is declined. - **Missing tests:** I added one for a plan's task and one for a task of no plan, both merged into a plan's branch that is then declined. - **Damaged log:** the test now uses a copy of a merged task with a bad line added to its log, so the log is really read.  **Checks:** the build passes, and so do the test classes I selected, within the first-tier filter. The rest of the suite is left to the check step. I did not run the process tier, since nothing that starts git, salon or a server changed.  **One limit, untested:** "the repository's own branch" means whatever branch the reading repository has checked out. If that is a declined plan's branch, work on it reads as done until someone switches away.  **Files changed beyond the plan's list** - `src/Salon.Engine/LandedWork.cs`: also catches `NotSupportedException`, so one bad log line can't break the lookup of squash landings. - `src/Salon.Engine/FeedbackStore.cs`: shares its refusal message, so both kinds of done piece are refused in the same words. - `src/Salon.Core/Feedback.cs`: corrects the comments on `Work` and `SetBy`. - `src/Salon.Host/HostApp.cs`: the page's feedback service is built here and needs the new class. - `tests/Salon.Host.Tests/FeedbackPageTests.cs`: follows the new constructor and adds the page test.  I added no package or project references. | 79520 | badc96c0 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: Declined plan's branch counts while it is checked out   `FeedbackStanding.TaskDone` ends with `\|\| isIn(commit, repository.Head())`, and `Head()` is whatever the reading repository has checked out. A task of no plan gets onto a plan's branch exactly by that branch being checked out, so if the plan is then declined before the person switches away, the piece still reads as done until they do. SAL-CN-19 says a task merged only into a declined plan's branch has not landed. The author names this limit in the step's result, and the test switches to `main` first. The task asks for the repository's own branch as well, so this is no fault against it. A mend would skip the head where `CheckedOutBranch()` is a declined plan's branch. Found by reading; not run. - follow-up: Unused pattern variable `task` in TaskDone   In src/Salon.Engine/FeedbackStanding.cs, `TaskState.Fold(read.Events) is not { Merge: { ... } } task` still names `task`, which nothing uses since the plan is read from `Merge.Into` and no longer from `task.Plan`. Drop the name when the file is next changed. - follow-up: Two readers of a plan's address from a branch name   `FeedbackStanding.PlanOf` and the private `Catalogue.IsOfAnAddress` (src/Salon.Engine/Catalogue.cs, near line 198) both split a branch at `/`, upper-case it, parse the address and compare `Address.Branch`. One helper beside `Address.Branch` in src/Salon.Core/Addresses.cs would keep the two in step if the form of a branch name changes. | 175936 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `6AC869F870C4D1CC`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,807 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,809 tests passed

## Tool calls

- implement attempt 1: `read_file` 31, `search_files` 41, `build` 2, `test` 2, `plan_step` 1, 3 refused
- review attempt 1: `read_file` 21, `search_files` 14, `test` 1
- implement attempt 2: `read_file` 8, `search_files` 12, `build` 1, `test` 1
- review attempt 2: `read_file` 7, `search_files` 15, `test` 1

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused 3 times: "Give a path listed by list_files."
- waited: 13 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- follow-up: Declined plan's branch counts while it is checked out   `FeedbackStanding.TaskDone` ends with `|| isIn(commit, repository.Head())`, and `Head()` is whatever the reading repository has checked out. A task of no plan gets onto a plan's branch exactly by that branch being checked out, so if the plan is then declined before the person switches away, the piece still reads as done until they do. SAL-CN-19 says a task merged only into a declined plan's branch has not landed. The author names this limit in the step's result, and the test switches to `main` first. The task asks for the repository's own branch as well, so this is no fault against it. A mend would skip the head where `CheckedOutBranch()` is a declined plan's branch. Found by reading; not run. - follow-up: Unused pattern variable `task` in TaskDone   In src/Salon.Engine/FeedbackStanding.cs, `TaskState.Fold(read.Events) is not { Merge: { ... } } task` still names `task`, which nothing uses since the plan is read from `Merge.Into` and no longer from `task.Plan`. Drop the name when the file is next changed. - follow-up: Two readers of a plan's address from a branch name   `FeedbackStanding.PlanOf` and the private `Catalogue.IsOfAnAddress` (src/Salon.Engine/Catalogue.cs, near line 198) both split a branch at `/`, upper-case it, parse the address and compare `Address.Branch`. One helper beside `Address.Branch` in src/Salon.Core/Addresses.cs would keep the two in step if the form of a branch name changes."

## Files reported changed

- `docs/salon/concepts/SAL-CN-19-feedback.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/Feedback.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/FeedbackStanding.cs`
- `src/Salon.Engine/FeedbackStore.cs`
- `src/Salon.Engine/LandedWork.cs`
- `src/Salon.Host/Feedback.cs`
- `src/Salon.Host/HostApp.cs`
- `tests/Salon.Engine.Tests/FeedbackStandingTests.cs`
- `tests/Salon.Host.Tests/FeedbackPageTests.cs`
