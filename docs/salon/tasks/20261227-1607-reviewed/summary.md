---
task: 20261227-1607-reviewed
address: SAL-TK-1018
workflow: reviewed
steps: SAL-PL-94b
stopped: reviewed
started: 2026-12-27T05:07:46Z
ended: 2026-12-27T05:48:32Z
branch: sal/tk-1018
base: ab7784e4d299c3ce266f6148dda21eb99d8a2acb
tokens: 1384454
by-model: claude-opus-5-6=388298, claude-sonnet-5-6=607858
budget: 0
---

# Task 20261227-1607-reviewed

## Task

> Read these headings of `docs/salon/plans/SAL-PL-94-records-of-ended-tasks-and-plans.md` first: "Decided", "The author's choices" and "What a task's record holds". They settle the design. Later steps move the readers over. This step adds the record, its writing, its removal and `TaskRecords`, and changes no everyday reader.
>
> ## Starting files
>
> - `src/Salon.Engine/EventStore.cs`: `Append` is where the removal goes. `ReadAll`, `ReadFrom`, `ReadIdentified` and `HighestSkippedSeq` each open the log, so the count for tests has to cover all four.
> - `src/Salon.Engine/KeptReplies.cs`: keeps `replies.jsonl` in the same task folder through an `EventStore`, and appends without the task's lock.
> - `src/Salon.Engine/TaskLock.cs`: `Take`, `Driver`, `DriverGone`, `Dispose`.
> - `src/Salon.Engine/Driver.cs`: in the nested class `Work`, `LetGo` is where the driver lets a task go; `LeaveAsync`, `DisposeAsync` and `DriveAsync` call it. `RecordKept` also appends to a log, outside `Work`.
> - `src/Salon.Engine/PlanLog.cs`: `Append`, under the plan's lock.
> - `src/Salon.Core/TaskView.cs`: `Build` and `WithoutLogs`, which says what a stripped view leaves out.
> - `src/Salon.Core/TaskState.cs`: `Finished`, `LastSeq`, and what `MergeReopened` resets.
> - `src/Salon.Engine/TaskArchive.cs`: how a task's files are found, and `IsPlainFile`, since nothing is read through a link.
> - `src/Salon.Engine/LandedWork.cs`: takes a task's squashed commits from `SquashMade` and from `Merged` with `Squashed`. The record has to answer the same.
> - `src/Salon.Engine/DeskRoom.cs`: `Tasks()` is how the Desk builds its views today, with the configuration and the weights.
> - `src/Salon.Cli/Composition.cs`, `src/Salon.Engine/EngineServices.cs`: the registrations.
>
> ## Settled, and easy to get wrong
>
> - **Only the task's own log.** The removal of `record.json` and the count of opened logs apply to a task's `events.jsonl` alone. A reply kept in `replies.jsonl` must not remove the record, and reading `replies.jsonl` must not count as an opened log. A view from a record shows kept moves through `TaskView.WithKept`, as now.
> - **Removal comes first.** `EventStore.Append` removes the record before it writes any byte, the repair of the tail included, and throws where it cannot remove it. `PlanLog.Append` removes a plan's record only once `decide` has decided on an event. No build writes a plan's record yet; the removal is needed from this landing on all the same.
> - **Reading must not block removal.** On Windows a file open without `FileShare.Delete` cannot be deleted or replaced. Open `record.json` for reading as `EventStore.ReadFrom` opens a log.
> - **The writer's lock.** A reader that writes a record holds `task.lock`, writes no `task.owner`, and deletes neither the owner file nor the driving and aborting marks. If the lock is not free it writes nothing and still gives the view. It reads the log that it makes the record from after it has the lock.
> - **`TaskLock.Take` meeting that writer.** Today `Take` tries the lock once, then only waits for an owner's name, and refuses. It must try the lock again where no owner is written, and also where the owner written down is a process that has ended, since a driver that died leaves its owner file. Where a living owner holds the lock it refuses as now. Keep the wait bounded. This matters most in `Driver.AnswerAsync`: a refusal there leaves the reply only kept, with no driver to take it in.
> - **The driver's own writing.** The driver writes the record in `LetGo`, after the look for pending replies and before the lock is released. A record that cannot be written does not fail the task: the next reader writes it.
> - **What ended means.** Given up, or finished with no merge waiting. A task finished and waiting on its merge gets no record. `TaskState.Finished` keeps its meaning. Do not fold "ended" into it: callers filter on `Finished` alone.
> - **No freshness check.** Nothing compares the record with the log's length or time. A record that is missing, unreadable or of another version counts as none.
> - **A log that cannot be read to its end** gives no record.
> - **Weights are the reader's.** Store each token report unweighted, with time, provider, model and cached input. Every weighted figure of the view, each step's among them, is worked out at reading.
> - **Whether records may be written.** `TaskRecords` is told. In `Composition`, decide it with `StepMark.Marked` over the registered `Variables`, not the process's environment, so that `Composition.Inside` and tests can set it. `InsideStep.Refusal` shows the call.
>
> ## Open: settle it from the code
>
> `TaskView.LatestTests` and `AttemptView.LatestTests` come from the check readers in the configuration given to `Build`, and the output they were read from is not in a record. Find what the page shows of them for an ended task (`src/Salon.UI/ReportFigures.cs`, `AttemptReport.razor`), choose so that a view from a record shows the same as one from the log, and say in your last message what you chose. Whoever makes the record must have the configuration that the choice needs.
>
> The plan's table is a start and not a limit. Go through every member of `TaskView`, `StepView` and `AttemptView`. A later step that finds a field missing has to raise the record's version, so a gap is cheapest to close here. A member that a record leaves out on purpose goes in your last message, with the reason.
>
> ## Tests
>
> New file `tests/Salon.Engine.Tests/TaskRecordTests.cs`.
>
> - Copy the fixture of `DeclineAndTagTests`: `SimulatedTestRepo`, `RepoWithIgnoreRules`, `AtGate`, and `DriverWithChecks` with a `FakeProvider`. Its tests show a task rejected at its gate, given up at its gate and given up after an escalation; `ApprovedHeld` leaves a merge waiting. That fixture's `.gitignore` names run-state files one by one, so add `record.json` in yours. The repository's real `docs/salon/.gitignore` ignores it already.
> - For a merge, and for a reopened merge, copy from `MergeBackTests`: `A_merge_already_held_for_a_conflict_is_resolved_when_tried_again` ends in a `MergeReopened`. That task had no record while its merge waited, so to show the removal, also append to the log of a task that has a record.
> - Compare the view from the record with the view from the whole log after `WithoutLogs`, member by member, so that a field added to `TaskView` later and left out of the record fails the test. Compare the lines of `status` and of the Desk, and the spending, as well.
> - Show too: a kept reply leaves the record in place; a change of weights changes the weighted figures with no log opened; with writing off, no file appears; `TaskLock.Take` gets the lock once a record's writer lets go, also with a dead driver's owner file there; and a living driver is still refused as busy.
>
> Existing tests that list a task's folder or the uncommitted files may now meet `record.json`. Where one fails only for that, name the new file in its fixture.
>
> ## Documents
>
> In "Project state" of `docs/salon/manual/architecture.md`, two bullets change: "Only the driver writes a task's log and records" and "Once a task has started, salon does not delete its folder or its records". The list of what a task's folder holds, just above them, needs `record.json`. In `AGENTS.md` the sentence is "Only the driver writes under `tasks/`", in the bullet on what agents never write; the rest of that bullet stands.
>
> The step's line, as the user approved it: **Write a record when a task ends.** New `TaskRecord` in `src/Salon.Core` holds the fields of the table above and gives a `TaskView` marked `Stripped`, weighing tokens with the weights of the reader. `TaskRecord` also answers what readers ask of a `TaskState` today: whether the task is finished, ended unmerged or merged, the branch and commit of the merge, and the last sequence number. New `TaskRecords` in `src/Salon.Engine` is the one way to read an ended task: it gives the record, or reads the log, gives the view and writes the record where the task's lock is free. `EventStore.Append` removes `record.json` beside a log before writing, and `PlanLog.Append` does the same beside a plan's log. The section "Project state" of `docs/salon/manual/architecture.md` describes the record, and says that a build from before this plan does not know the record: once salon is updated, the person restarts the server and does not use an older build to take an ended task further, since lists and `status` would go on showing the task as ended until a newer build acts on it. The same section says today that only the driver writes a task's log and records, and that salon does not delete a started task's records. The step rewords both rules: only the driver writes the log, a reader may write `record.json` under the task's lock, salon removes `record.json` before writing a line to the log, and a step can change neither file. The invariant of `AGENTS.md` that only the driver writes under `tasks/` will say that `record.json` is the exception, which any reader of salon may write under the task's lock. `TaskRecords` is given whether it may write records, and the registrations in `Salon.Cli` let it write none where `SALON_STEP` is set. `Driver` writes the record before it lets go of an ended task. Taking the lock to write a record names no driver, and `TaskLock.Take` that meets it tries again instead of refusing the task as busy. `EventStore` lets a test count the task logs opened. A test ends tasks in each way (merged, approved with nothing to merge, rejected at a gate, given up) and compares the view from the record with the view from the whole log: the page's graph, the lines of `status` and of the Desk, and the spending must be the same. The test also shows that a retry or a reopened merge removes the record.
>
> This is step SAL-PL-94b of the plan in docs/salon/plans/SAL-PL-94-records-of-ended-tasks-and-plans.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I've built `SAL-PL-94b`: salon now writes `record.json` when a task ends, and no everyday reader uses it yet. The plan step is ticked and the report is sent.  **What's in place** - **The record:** `TaskRecord` and `TaskRecords` read it, or make it from the log and write it under the task's lock. - **Removal:** appending to a task's or a plan's log removes the record first. A kept reply does not. - **Driver and lock:** the driver writes the record before letting an ended task go. `TaskLock.Take` now waits up to about 5 seconds for a record's writer, and still refuses a living driver as busy. - **Writing off:** inside a step (`SALON_STEP` set) no record is written. - **Documents:** `architecture.md` and `AGENTS.md` say the new rules.  **Tests** - The 11 new tests in `TaskRecordTests.cs` pass. - The whole first tier ran once and two tests in `RecordsTests` failed, only because `record.json` showed up as an untracked file. I added it to their fixture, and `RecordsTests` and `TaskRecordTests` then passed in every tier. I didn't rerun the whole first tier after that. - The other process, slow and live tests were not run. - No test holds `record.json` open while a line is appended to the log.  **Latest test results:** the page shows them for the task and for each attempt, so the record stores both. It therefore needs the configuration's check readers, and `TaskRecords` writes no record if the configuration can't be loaded.  **Left out of the record on purpose**  \| Left out \| Why \| \|---\|---\| \| `Repository`, `DrivenBy`, `LastWords`, `Worktree`, `PausedBy`, `PauseProblem`, `Problem` \| each reader sets them when it reads \| \| `WeightedTokens`, `WeightedByModel`, each step's weighted tokens \| worked out with the reader's weights \| \| transcripts, check reports, check output and both rerun outputs \| a stripped view drops them already \| \| `QuestionsNotRecorded` \| comes from the kept replies when read \|  **Files changed outside the plan's list** - `src/Salon.Engine/Factories.cs`: the driver's factory has to pass it `TaskRecordsFactory`. - `src/Salon.Cli/StatusCommand.cs`: `Line` is now `internal`, so the test can compare the `status` lines. - `tests/Salon.Engine.Tests/RecordsTests.cs`: the fixture change above. | 460294 | 073671bd |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: The rule on deleting a task's records is not reworded   docs/salon/manual/architecture.md:212 still says "Once a task has started, salon does not delete its folder or its records." The diff does not touch it. It now contradicts line 200 of the same section, which says that salon removes `record.json` before it writes a line to the log. The step SAL-PL-94b says "The step rewords both rules", and the task names this bullet as one of the two to change. The step is ticked whole. Reword the bullet so that `record.json` is the exception. - to fix: No compared task has a test report or a question   tests/Salon.Engine.Tests/TaskRecordTests.cs, `The_record_of_an_ended_task_says_what_its_log_says`: every case uses `new SimulatedTestRepo()`, whose default configuration names no `CheckReaders`, and the scripts put no question. So `TaskView.LatestTests` and `AttemptView.LatestTests` are null and `Questions` is empty on both sides, and the comparison of these members would pass if the record dropped them. `LatestTests` is the point the task left open for this test to settle. `QuestionPutConverter` in src/Salon.Core/SalonJson.cs exists only to carry questions through the record, and no test writes or reads one with it. By reading, both look right; nothing shows it.   Add a case with a check reader and a check whose output that reader knows (`CommandReportWordingTests.Reading` shows how, with `CheckReaders` for `test`), and one that ends a task with an asked question and a fork, with a reply. For attempts, `LatestTests` comes from a test call in the transcript, not from a check (LatestTestsTests.cs:36-46), so that needs a call too. Assert first that the members are not null or empty, then compare. - to fix: No reopened merge is run through the driver   The task says to copy `MergeBackTests.A_merge_already_held_for_a_conflict_is_resolved_when_tried_again`, and also to append to the log of a task that has a record. TaskRecordTests.cs does only the second: it appends a bare `MergeReopened` to a merged task. Nothing shows that a task whose merge waited, was reopened and was then merged by the driver ends with a record that agrees with its log. Add that as a case of the comparison. A retry needs no such case: `Driver.RetryAsync` refuses a finished or given-up task, so a task with a record cannot be retried, and the append covers the removal. - to fix: Removal while record.json is open is not tested   Two settled rules have no test: that a reader which has `record.json` open does not stop an append (it is opened with `FileShare.Delete`), and that `EventStore.Append` throws and writes no byte where the record cannot be removed. Both can be shown in TaskRecordTests.cs on Windows: hold the file open with `FileShare.ReadWrite \| FileShare.Delete` and append; then hold it with `FileShare.Read`, assert that the append throws and that the log's bytes are unchanged. The code reads right in both. - follow-up: The driver reads the whole log each time it lets go   src/Salon.Engine/Driver.cs:1410 calls `TaskRecords.WriteHeld` at every `LetGo`, also for a task that stops at a gate, escalates or pauses. `WriteHeld` loads the configuration, reads the log and builds the view before it finds that the task has not ended. The driver has `State` at hand and could skip the call where the task is neither given up nor finished with no merge waiting. - follow-up: Some exceptions could pass WriteHeld and fail the task   `WriteHeld` is documented as never failing the holder, but it catches only IO, access, JSON and setup exceptions, each in its own part. `TaskRecordsFactory.For`, called in `LetGo`, opens the repository and can throw `GitException` (SourceRepositories.cs:20), and an exception of another type from building or serialising the view would pass too. I found no case that causes one. One catch around the call in `LetGo` would make the rule hold whatever is thrown. | 496492 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: `SAL-PL-94b` is built: salon now writes `record.json` when a task ends, and no everyday reader uses it yet. The whole first tier passed after the last changes, including the 16 tests in `TaskRecordTests.cs`.  **What's in place** - **The record:** `TaskRecord` holds it, and `TaskRecords` reads it, or makes it from the log and writes it under the task's lock. A missing, unreadable or other-version record counts as none. - **Removal:** writing to a task's or a plan's log removes the record first. A kept reply does not. - **Driver and lock:** the driver writes the record before letting an ended task go. `TaskLock.Take` waits up to about 5 seconds for a record's writer, and still refuses a living driver as busy. - **Writing off:** inside a step (`SALON_STEP` set) no record is written. - **Documents:** `architecture.md` and `AGENTS.md` state the new rules. - **Plan:** the step is ticked.  **Since the review** - **Deletion rule:** the manual now says `record.json` is the one record of a started task that salon deletes. - **New comparison cases:** a task with test reports from a call and a check, one with a question and a fork replied to, and a merge reopened and then completed by the driver. - **Removal tests:** an open record that allows deletion doesn't stop a log write. One that can't be removed stops the write, and the log is unchanged (checked on Windows only). - **Driver:** it now reads the log for a record only when the task finished or was given up. No error from writing the record can fail the task.  **Latest test results:** the page shows these for the task and for each attempt, so the record stores both. Making a record therefore needs the configuration's check readers, and none is written if the configuration can't be loaded. If the readers are changed later, a record already written keeps the old results.  **Left out of the record on purpose**  \| Left out \| Why \| \|---\|---\| \| `Repository`, `DrivenBy`, `LastWords`, `Worktree`, `PausedBy`, `PauseProblem`, `Problem` \| each reader sets them when it reads \| \| `WeightedTokens`, `WeightedByModel`, each step's weighted tokens \| worked out with the reader's weights \| \| transcripts, check reports, check output and both rerun outputs \| a stripped view drops them already \| \| `QuestionsNotRecorded` \| comes from the kept replies when read \|  **Files changed outside the plan's list** - `src/Salon.Engine/Factories.cs`: the driver's factory has to pass it `TaskRecordsFactory`. - `src/Salon.Cli/StatusCommand.cs`: `Line` is now `internal`, so the test can compare the `status` lines. - `tests/Salon.Engine.Tests/RecordsTests.cs`: its ignore rules now name `record.json`.  **Not verified:** the process, slow and live tests were not run. To check the process tier, run `dotnet test -m:1 --filter "Tier=process"` and expect it to pass.  **Worth a follow-up:** salon writes no ignore file for a repository. Another repository whose `.gitignore` names run-state files one by one will show `record.json` as untracked until that line is added. | 147564 | a4bff1d2 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: Process tier not run over the new driver writing   The driver now writes `record.json` in `LetGo` and `TaskLock.Take` waits up to about 5 seconds where no living owner is written down. The process tier starts real git, `salon` and the server over both, and no check of this task runs it. The person is to run `dotnet test -m:1 --filter "Tier=process"` before an install and expect it to pass. A failure that names an unexpected `record.json` in a task's folder or among untracked files would only need the file named in that test's fixture. - follow-up: No test shows a plan's record.json being removed   src/Salon.Engine/PlanLog.cs:100 deletes `record.json` in the plan run's folder after `decide` has given an event and before the log is opened. It reads right, but no test holds it, and the later landings rely on it from this one on. The test of SAL-PL-94k is to show that a line in the log brings a plan back to being read. It should also show that an append whose `decide` gives no event leaves the record in place. - follow-up: Other repositories may show record.json as untracked   This repository's docs/salon/.gitignore hides the whole task folder but the two committed files. A repository whose ignore rules name the run-state files one by one, as the test fixtures do, will list `record.json` as untracked for every ended task once records are written. The manual's "Project state" could name the line to add. | 280104 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `6AC869F870C4D1CC`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,836 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,841 tests passed

## Tool calls

- implement attempt 1: `read_file` 59, `search_files` 77, `build` 2, `test` 4, `plan_step` 1
- review attempt 1: `read_file` 24, `search_files` 24, `test` 1, 1 refused
- implement attempt 2: `read_file` 11, `search_files` 28, `list_files` 1, `test` 2, 1 refused
- review attempt 2: `read_file` 20, `test` 1, `search_files` 10

## Session compressions

- implement attempt 1: 2
- review attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- compressed: implement attempt 1: session compressed 2 times; tokens before each: 158427, 163041
- refused: review attempt 1: `search_files` refused once: "Give 1 to 16 queries."
- refused: implement attempt 2: `read_file` refused once: "Give a path listed by list_files."
- waited: 5 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- unverified: Process tier not run over the new driver writing   The driver now writes `record.json` in `LetGo` and `TaskLock.Take` waits up to about 5 seconds where no living owner is written down. The process tier starts real git, `salon` and the server over both, and no check of this task runs it. The person is to run `dotnet test -m:1 --filter "Tier=process"` before an install and expect it to pass. A failure that names an unexpected `record.json` in a task's folder or among untracked files would only need the file named in that test's fixture. - follow-up: No test shows a plan's record.json being removed   src/Salon.Engine/PlanLog.cs:100 deletes `record.json` in the plan run's folder after `decide` has given an event and before the log is opened. It reads right, but no test holds it, and the later landings rely on it from this one on. The test of SAL-PL-94k is to show that a line in the log brings a plan back to being read. It should also show that an append whose `decide` gives no event leaves the record in place. - follow-up: Other repositories may show record.json as untracked   This repository's docs/salon/.gitignore hides the whole task folder but the two committed files. A repository whose ignore rules name the run-state files one by one, as the test fixtures do, will list `record.json` as untracked for every ended task once records are written. The manual's "Project state" could name the line to add."

## Files reported changed

- `AGENTS.md`
- `docs/salon/manual/architecture.md`
- `src/Salon.Cli/Composition.cs`
- `src/Salon.Cli/StatusCommand.cs`
- `src/Salon.Core/SalonJson.cs`
- `src/Salon.Core/TaskRecord.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/EngineServices.cs`
- `src/Salon.Engine/EventStore.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/PlanLog.cs`
- `src/Salon.Engine/TaskArchive.cs`
- `src/Salon.Engine/TaskLock.cs`
- `src/Salon.Engine/TaskRecords.cs`
- `tests/Salon.Engine.Tests/RecordsTests.cs`
- `tests/Salon.Engine.Tests/TaskRecordTests.cs`
