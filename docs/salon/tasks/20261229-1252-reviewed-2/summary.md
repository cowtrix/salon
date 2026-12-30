---
task: 20261229-1252-reviewed-2
address: SAL-TK-1144
workflow: reviewed
steps: SAL-PL-108b
stopped: reviewed
started: 2026-12-29T01:52:31Z
ended: 2026-12-29T02:20:14Z
branch: sal/tk-1144
base: 82041b838164ea693656388774137feeec61730e
tokens: 573891
by-model: claude-opus-5-6=158481, claude-sonnet-5-6=256929
budget: 0
---

# Task 20261229-1252-reviewed-2

## Task

> A new class lists what salon landed, one piece for each landing, read from the logs. Nothing calls it yet. Later steps of the plan draw one piece at random for a Specialist and show that piece's diff, so a wrong pair of commits would show the Specialist somebody else's work.
>
> Start in:
> - `src/Salon.Engine/LandedWork.cs`: `ReadLogs` shows how to go through the logs of all tasks and plans, and `Recorded` how to keep what a log gave by its length and last write. Take the stamp before the read, as there.
> - `src/Salon.Engine/Driver.cs`, `MergeBack` and `Squash`: every way a task of no plan comes to record `Merged`. Work found in the branch already records the branch's head as `Commit`, which may be an unrelated commit. A squash that would change nothing records the head with `Squashed` and no `SquashMade`.
> - `src/Salon.Engine/PlanLandings.cs`, `Land`: a landing found made already records `Commit` as the plan branch's tip and `From` as the repository branch's tip. `src/Salon.Engine/PlanSquashes.cs`, `Finish`, records a squashed landing.
> - `src/Salon.Core/Events.cs`, `Merged` and `SquashMade`; `src/Salon.Core/PlanRun.cs`, `LandingMerged` and `TaskMerged`.
> - `src/Salon.Core/TaskState.cs`: the fold gives `BaseCommit`, `Head`, `Plan`, `Address`, `Name` and `Description`. `BroughtUpToDate` and a conflict taken in move `BaseCommit`, so the folded value is the right one and the one in `TaskStarted` is not.
> - `src/Salon.SourceControl.Abstractions/ISourceControl.cs`, `IRepository`: `Describe` gives a commit's parents, `PathsChanged` the changed paths, `IsAncestor` whether the tip holds a commit, `FileExistsAt` whether a summary is committed.
>
> Settled:
> - A piece's time is the time of the `Merged` or `LandingMerged` event, not a commit's date.
> - A piece is in the tip only where the tip holds its recorded `Commit`. `LandedWork.In` is not needed for that.
> - `record.json` of an ended task (`src/Salon.Core/TaskRecord.cs`) has no time of the merge, and its `Squashes` joins the commits of `SquashMade` with those of squashed merges, so it cannot tell the squash that changed nothing. Read the log for a merged task. Do not change `TaskRecord`: that raises its version, and every record is made again.
> - The tasks of a plan's landing are those whose `TaskMerged` stands in the plan's log after the `LandingMerged` before it. `PlanState.LandedTasks` counts tasks by when they started, so it does not answer this.
> - A summary is listed only where it is committed in the piece's `Commit`. `Driver.RecordPath` gives the path.
> - A task's title is its `Name`, or its `Description` where it has none. A plan's title is its document's title, and its address is the plan's address.
> - What is kept for a log must not depend on the time or the tip asked for, as both change between calls. A read that failed is not kept as an empty log, so that the log is read once it can be. A commit that is no longer in the repository gives no piece and stops no other.
>
> Tests, in the new `tests/Salon.Engine.Tests/LandedPiecesTests.cs`:
> - `tests/Salon.Engine.Tests/SpecialistEventsTests.cs` has the fixture to copy. `Its_own_tasks_end_is_told_once_and_what_it_landed_is_not_heard_as_a_change` lands a task by a merge and by a squash with another commit in between. `A_squashed_plan_landing_is_heard_for_anothers_work_in_it_and_not_for_its_own` has a landing with two tasks.
> - `tests/Salon.Engine.Tests/LandedWorkTests.cs` has `Approve` and `Run` for a real task of a plan, and `SquashedLanding.Of` for a plan's squashed landing.
> - With no commit in between, the simulated merge moves the branch with no merge commit. Give that case a task of more than one commit, so that a change read from the first parent alone would show only a part. `SimulatedSourceControl.NeverFastForwardOnMerge` gives a merge commit.
> - For the landing found made already, append a `LandingMerged` whose `Commit` is behind its `From`, with later work between the two.
>
> The step's line, as the user approved it: **Read landed pieces from the logs.** A new `src/Salon.Engine/LandedPieces.cs` lists the pieces that salon landed after a given time and that a given tip holds. A piece has its time, its merge commit, the two commits between which its change lies, the changed paths, an address and a title, and the paths of the committed `docs/salon/tasks/<id>/summary.md` files of its work. A task of no plan is one piece, from its `Merged` event (`src/Salon.Core/Events.cs`). Where `Merged` is marked squashed, the change is from the first parent of `Commit` to `Commit`; a `Merged` marked squashed whose `Commit` no `SquashMade` names changed nothing and is no piece. Where `Merged` is not squashed and `Commit` is a merge of the task's `Head` into another commit, the change is from the first parent of `Commit` to `Commit`. In every other case, such as a branch moved with no merge commit or work found merged already, the change is from the task's `BaseCommit` to its `Head`. A plan's landing is one piece, from its `LandingMerged` event (`src/Salon.Core/PlanRun.cs`): the change is from `From` to `Commit`, and the piece's summaries are those of the plan's tasks merged since the landing before it. A `LandingMerged` whose `Commit` is `From` or is behind `From` records a merge found made already (`PlanLandings.Land`), and is no piece. A task of a plan is never a piece of its own. A record with no changed path outside `docs/salon/tasks/` and `docs/salon/plan-runs/` is no piece. A log that has not changed since it was last read is not read again, as `LandedWork.Recorded` keeps squashes; the listing is asked often. A log that cannot be read gives no piece and stops no other. Tests use the simulated repository, as `tests/Salon.Engine.Tests/SpecialistEventsTests.cs` does, and are to catch: a plan's landing counted once for each of its tasks; a squashed and a merged landing that name another work's changes; a task merged with no merge commit that is listed with part of its change or none; a plan's landing found made already that is listed with the changes of later work, reversed; a record that changed nothing being listed; and a landing on another branch being listed.
>
> This is step SAL-PL-108b of the plan in docs/salon/plans/SAL-PL-108-sampling-of-landed-work.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-108b` is built and ticked: `src/Salon.Engine/LandedPieces.cs` now lists what salon landed, one piece per landing, read from the task and plan logs. Nothing calls it yet. The build passes, and all 9 new tests in `tests/Salon.Engine.Tests/LandedPiecesTests.cs` pass. The source-scan and architecture tests I ran alongside them also passed. I didn't run the rest of the test suite.  - **Changed paths:** a piece's paths leave out salon's task and plan-run records. The commit range for the piece still includes them, so whatever later shows the diff must filter them out if they shouldn't appear. - **Not checked:** the new tests use the simulated repository only. Nothing has run this against real git or this repository's own logs, so I don't know how long the first listing takes over a long history.  I changed nothing outside the step's two files, apart from the tick in the plan document. | 256929 | c716567e |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: No test holds that an unchanged log is not read again   The step says a log that has not changed since it was last read is not read again, because the listing is asked often. LandedPieces.Recorded does this by stamp, and by reading I find it right. LandedPiecesTests only shows the opposite: that a changed log is read again. If the lookup in _kept were lost, every test would still pass and each listing would open every task's log. EventStore.LogsOpened already counts opens, so SAL-PL-108d, which asks for the listing often, could hold this in one assertion. - follow-up: No test has a task whose base moved before it landed   The task says that BroughtUpToDate and a conflict taken in move BaseCommit, so the folded value is right and the one in TaskStarted is not. LandedPieces.OfTask uses the folded value, which is correct. No test brings a task up to date and then moves the branch up with no merge commit. A later change to StartCommit would list the other work taken in as the task's own, and no test would fail. - follow-up: The diff of a piece still holds salon's records   LandedPiece.Paths leaves out docs/salon/tasks/ and docs/salon/plan-runs/, as its comment says, but From and To bound the whole change. A diff read between them for SAL-PL-108c shows summary.md and outcome.md files that Paths does not name. SAL-PL-108c should decide whether to show them. - unverified: The first listing's time on this repository's logs   LandedPieces.Since opens every task's and plan's log on its first call, whatever time is asked for, and then asks git several questions for each later landing the tip holds. The tests use the simulated repository, and nothing calls the class yet, so no tool here could time it. Once SAL-PL-108c or SAL-PL-108d calls it, run it on this checkout. Expect a slow first call, and later calls that open only the logs that changed. | 316962 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `D6FCBA3692F9235D`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,681 tests passed

## Tool calls

- implement attempt 1: `read_file` 17, `search_files` 32, `list_files` 2, `test` 8, `report` 2, `build` 1, `plan_step` 1
- review attempt 1: `read_file` 13, `search_files` 15, `test` 2

## Session compressions

- implement attempt 1: 1

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: No test holds that an unchanged log is not read again   The step says a log that has not changed since it was last read is not read again, because the listing is asked often. LandedPieces.Recorded does this by stamp, and by reading I find it right. LandedPiecesTests only shows the opposite: that a changed log is read again. If the lookup in _kept were lost, every test would still pass and each listing would open every task's log. EventStore.LogsOpened already counts opens, so SAL-PL-108d, which asks for the listing often, could hold this in one assertion. - follow-up: No test has a task whose base moved before it landed   The task says that BroughtUpToDate and a conflict taken in move BaseCommit, so the folded value is right and the one in TaskStarted is not. LandedPieces.OfTask uses the folded value, which is correct. No test brings a task up to date and then moves the branch up with no merge commit. A later change to StartCommit would list the other work taken in as the task's own, and no test would fail. - follow-up: The diff of a piece still holds salon's records   LandedPiece.Paths leaves out docs/salon/tasks/ and docs/salon/plan-runs/, as its comment says, but From and To bound the whole change. A diff read between them for SAL-PL-108c shows summary.md and outcome.md files that Paths does not name. SAL-PL-108c should decide whether to show them. - unverified: The first listing's time on this repository's logs   LandedPieces.Since opens every task's and plan's log on its first call, whatever time is asked for, and then asks git several questions for each later landing the tip holds. The tests use the simulated repository, and nothing calls the class yet, so no tool here could time it. Once SAL-PL-108c or SAL-PL-108d calls it, run it on this checkout. Expect a slow first call, and later calls that open only the logs that changed."

## Files reported changed

- `src/Salon.Engine/LandedPieces.cs`
- `tests/Salon.Engine.Tests/LandedPiecesTests.cs`
