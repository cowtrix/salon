---
task: 20261227-1832-reviewed
address: SAL-TK-1028
workflow: reviewed
steps: SAL-PL-94f
stopped: reviewed
started: 2026-12-27T07:32:57Z
ended: 2026-12-27T07:54:27Z
branch: sal/tk-1028
base: 049e87953315b32528277bbe9d85a1123d1534c5
tokens: 526464
by-model: claude-opus-5-6=134833, claude-sonnet-5-6=256798
budget: 0
---

# Task 20261227-1832-reviewed

## Task

> **The Desk lists from records.** `DeskRoom.Tasks` takes ended tasks from `TaskRecords`. `list_tasks`, the checks for escalations and gates that are due, and whether merged work is in the last commit open no ended task's log. `task_status`, `task_changes` and the report of a task that has just ended read that one task's log. `ForkAnswers.StartedTask` finds a proposal's task by the records. A test counts the logs opened by `list_tasks` and by the checks for what is due. The bullet "The Desk's list" under "How the feed reads" in `docs/salon/manual/server.md` ends "Each task's log is read at each call." The bullet will say that each call reads an ended task's record and an open task's log.
>
> This is step SAL-PL-94f of the plan in docs/salon/plans/SAL-PL-94-records-of-ended-tasks-and-plans.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-94f` is built and ticked. The Desk now lists ended tasks from their records, so `list_tasks` and the checks for due escalations and gates don't open an ended task's log. The build and the selected tests passed; the whole suite is left to the check step.  **What changed** - **Listing:** an ended task with no record has its log read once and its record written. Open tasks are read from their logs as before. - **One task's log:** `task_status`, `task_changes` and the report of a just-ended task read that one log, because records leave out transcripts and check output. If it can't be read, `task_status` and `task_changes` say so and ask the Desk to try again, and a due report waits for a later turn. - **Proposals:** `ForkAnswers.StartedTask` now finds a proposal's task by the records. - **Manual:** the "The Desk's list" bullet in `server.md` now says what each call reads.  **Tests:** the new `DeskRecordTests.cs` has two tests: - One counts log openings over two declined tasks (one starting without a record), a merged task and an open one. It also checks that the merged task still shows its work is in the last commit. - The other checks that `task_status` on an ended task still reports the failed check, which only its log holds.  **A file outside the step's list:** I changed `src/Salon.Engine/Factories.cs` so that `DeskRoomFactory` passes the task records to `DeskRoom` through the normal registrations.  **Not verified:** I didn't time `list_tasks` on a repository with many ended tasks. | 256798 | e1f78161 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: No test holds the ended task's report to its log   `DeskRoom.ReportTasks` now passes `Whole(task)` to `Desk.Report`, so that a task declined after escalating still says `Its check ... failed: ...`, which a record leaves out. I found no test that would fail if the listed (stripped) view were passed instead: `DeskRecordTests` covers `task_status` only, the ended-task report tests in `DeskRoomTests` use a room with no configuration, so no check report exists either way, and `CommandReportWordingTests` calls `Desk.Report` directly on an escalated task that has not ended. The code reads right. One more assertion in `The_status_of_an_ended_task_still_tells_what_only_its_log_holds`, after `room.ReportTasks(desk.Host)`, would hold it. - follow-up: No test shows a proposal's task found by its record   `ProposalAnswers.StartedTask` in `src/Salon.Engine/ForkAnswers.cs` takes the proposal from `record.json` where there is one. The tests that reach it (`StuckProposalTests`, `ReleasedStartTests`) start the task and never decline or approve it, and none asserts that a record stands or counts openings of the log. A row in `StuckProposalTests` that gives the task up before `Settle`, and compares `EventStore.LogsOpened` before and after, would hold it. By reading, `TaskRecord.Proposal` is the same first `TaskStarted.Proposal` that the log gives. - unverified: Time of list_tasks over many ended tasks   Neither the author nor I timed `list_tasks` on a repository with many ended tasks. The test counts openings of logs, not time. To check, on a build that holds this step, call the Desk's `list_tasks` twice on salon's own repository: the first call may write missing records, and the second should be clearly quicker than on the build before. | 269666 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `4479FB3B385C022F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,927 tests passed

## Tool calls

- implement attempt 1: `read_file` 31, `search_files` 43, `build` 1, `test` 4, `report` 2, `plan_step` 1
- review attempt 1: `read_file` 15, `search_files` 16, `test` 2

## Session compressions

- implement attempt 1: 1

## Brought up to date

- 049e8795 on sal/pl-94 merged into its work as 55281471, and its base from there

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: No test holds the ended task's report to its log   `DeskRoom.ReportTasks` now passes `Whole(task)` to `Desk.Report`, so that a task declined after escalating still says `Its check ... failed: ...`, which a record leaves out. I found no test that would fail if the listed (stripped) view were passed instead: `DeskRecordTests` covers `task_status` only, the ended-task report tests in `DeskRoomTests` use a room with no configuration, so no check report exists either way, and `CommandReportWordingTests` calls `Desk.Report` directly on an escalated task that has not ended. The code reads right. One more assertion in `The_status_of_an_ended_task_still_tells_what_only_its_log_holds`, after `room.ReportTasks(desk.Host)`, would hold it. - follow-up: No test shows a proposal's task found by its record   `ProposalAnswers.StartedTask` in `src/Salon.Engine/ForkAnswers.cs` takes the proposal from `record.json` where there is one. The tests that reach it (`StuckProposalTests`, `ReleasedStartTests`) start the task and never decline or approve it, and none asserts that a record stands or counts openings of the log. A row in `StuckProposalTests` that gives the task up before `Settle`, and compares `EventStore.LogsOpened` before and after, would hold it. By reading, `TaskRecord.Proposal` is the same first `TaskStarted.Proposal` that the log gives. - unverified: Time of list_tasks over many ended tasks   Neither the author nor I timed `list_tasks` on a repository with many ended tasks. The test counts openings of logs, not time. To check, on a build that holds this step, call the Desk's `list_tasks` twice on salon's own repository: the first call may write missing records, and the second should be clearly quicker than on the build before."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/ForkAnswers.cs`
- `tests/Salon.Engine.Tests/DeskRecordTests.cs`
