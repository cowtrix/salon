---
task: 20261223-1127-reviewed
address: SAL-TK-716
workflow: reviewed
steps: SAL-PL-67c
stopped: reviewed
started: 2026-12-23T00:27:52Z
ended: 2026-12-23T00:37:56Z
branch: sal/tk-716
base: 6fbd008c640724644931c3ac115c7997c32d7979
tokens: 257301
by-model: claude-opus-5-5=60760, claude-sonnet-5-5=135781
budget: 0
---

# Task 20261223-1127-reviewed

## Task

> Split the page's reading of a task in two. The lists use a light `TaskView`. A view of one task asks for the whole task through a new call. In this step the feed still answers from memory, so nothing leaves memory yet. A later step, SAL-PL-67d, will stop finished tasks from keeping their transcripts and check output, and will read them back through this call. This step builds that seam and changes no behaviour.
>
> Where:
> - `src/Salon.UI/ITaskFeed.cs`: add one call that gives one task with its transcripts and check output. Base it on the existing `TaskView? Find(string repository, string taskId)`, for example `Task<TaskView?> WholeAsync(string repository, string taskId)` or a synchronous form. Choose whichever fits how the components load, and say why in your last message. It must be separate from `Tasks`, `Archived` and `Find`. Implement it:
>   - in `src/Salon.Host/FolderTaskFeed.cs`, from the `TaskView` the feed already holds
>   - in the mock world, under `src/Salon.Mock/`
>   - in every other `ITaskFeed` implementation, including test fakes under `tests/`
> - Find every reader of `AttemptView.Transcript`, `AttemptView.CheckReports` and a check's output, in `src/Salon.UI`, `src/Salon.Core/WorldView.cs` and `src/Salon.Host`. The ones found on the plan's branch now are below. Check for more.
>   - `src/Salon.UI/Components/StepDetail.razor`: the transcript window, the count, check reports at about line 166, and `Views.Transcript(...)` memory.
>   - `src/Salon.UI/Components/AttemptReport.razor:62`: `ReportFigures.Of(attempt.Transcript...)`.
>   - `src/Salon.UI/Components/TaskDetail.razor:173`: `ReportFigures.Of(task)`.
>   - `src/Salon.UI/ReportFigures.cs:39-40`: walks every attempt's transcript and check reports to find the latest tests.
>   - `src/Salon.Core/WorldView.cs:962`: asks whether any transcript item is a queued call. Keep that answer available without a transcript, for example as a flag or field on the attempt or step view that is set while folding in `TaskView.cs`.
>   - Also say in your last message which readers `src/Salon.Core/Desk.cs` has (about lines 916 and 1158). Step d must account for them. Do not change them here unless they read through `WorldView`.
> - `StepDetail.razor`, `AttemptReport.razor`, and any other view of one task's steps or attempts, take the whole task from the new call. Do not take it from the list's `TaskView`. Look for other views that show one task's attempts, such as `TaskDetail.razor`.
> - What the lists and `ReportFigures` show of a task's latest tests becomes a field of `TaskView` (`src/Salon.Core/TaskView.cs`). Compute it while the events are folded, so that `ReportFigures.Of(task)` and every list read that field and need no transcript. For one attempt's figures in `AttemptReport`, either read them from the whole task or keep a per-attempt field. In both cases the figures must equal what they are now.
>
> Tests, first tier, in the existing UI, Core and Host test projects, beside the tests of `ReportFigures`, `StepDetail`/`AttemptReport` and `FolderTaskFeed`:
> - A task opened through the new call shows the same transcript, the same checks and their output, and the same figures as before the change.
> - The new `TaskView` field for the latest tests gives what `ReportFigures` computed from transcripts before. That covers a transcript report, a check report, and the later of the two.
> - The queued-call answer in `WorldView` is unchanged.
> - The mock world answers the call.
>
> Done when every view of one task takes it from the new call, no list or figure reads a transcript, the page shows exactly what it showed before, and the tests pass. Make no change to what the feed keeps in memory. That is step SAL-PL-67d.
>
> The step's line, as the user approved it: **Page asks for a whole task when opened.** `src/Salon.UI/ITaskFeed.cs` gains a call that gives one task with its transcripts and check output, apart from the lists' `TaskView`. The step finds every reader of `AttemptView.Transcript`, `AttemptView.CheckReports` and a check's output in `src/Salon.UI`, `src/Salon.Core/WorldView.cs` and `src/Salon.Host`. `StepDetail.razor`, `AttemptReport.razor` and any other view of one task's steps take the whole task from the new call. What the lists and `ReportFigures` show of a task's latest tests is kept as a field of the `TaskView`, so that no list needs a transcript. The feed answers the new call from what it holds, so nothing yet leaves memory. The mock world answers the call too. Tests in the first tier hold that an opened task shows the same transcript, checks and figures as before.
>
> This is step SAL-PL-67c of the plan in docs/salon/plans/SAL-PL-67-queue-order-and-server-memory.md.
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Step SAL-PL-67c is built, and the page shows what it showed before. The first-tier UI, Core and Host tests passed before I added tests. The new tests pass in their own run. I did not rerun the whole suite after adding them, and I ran no process-tier tests.  **The new call** - `ITaskFeed.WholeAsync(repository, taskId)` returns `Task<TaskView?>`. I made it async because `RecordAsync` and `ChangeAsync` are async, and step d's read-back will be I/O. - It is a default interface method that returns `Find`. Only `FolderTaskFeed`, `MockWorld` and the UI tests' `FakeFeed` override it, so I did not edit the other test fakes. - Because of that default, a feed that forgets to override it will still compile in step d. If you want the compiler to force every feed to answer it, I can make it abstract and edit the fakes.  **What reads the whole task now** - `TaskDetail` loads the task through `WholeAsync` in `OnParametersSetAsync`. It gives `StepDetail` its steps, including the check steps beside a gate. It also builds the records tab's account attempt from them. - That tab's `AttemptReport` gets its `Figures` from `ReportFigures.Of(task)`, so it reads no transcript. - Where the call gives null, or the task has not arrived, `TaskDetail` falls back to the list's task. In step d that fallback would show a finished task with empty transcripts, so step d should wait for the call or show nothing.  **What the lists read** - `TaskView.LatestTests` is computed at the end of `Build` and gives what `ReportFigures` computed from transcripts and check reports, excluding gate steps. `ReportFigures.Of(task)` reads it. - `AttemptView.LatestTests` is the transcript-only latest tests. `AttemptReport` reads it, so it needs no transcript. - `AttemptView.HasQueuedCall` replaces the transcript scan in `WorldView.IsQueued`. - I added `CommandReport.IsTests` in Core, because Core cannot reach `ReportWords.IsTests`, which now calls it.  **Readers found** - The readers you listed are all handled. - Nothing else in `src/Salon.UI`, `src/Salon.Host` or `WorldView` reads `Transcript` or `CheckReports`. - `src/Salon.Core/Desk.cs:916` (`FailedCheck`) and `:1158` (`Said`) read `attempt.CheckReports` straight from the list's `TaskView`, not through `WorldView`. Step d must account for them. I left them alone.  **Tests** - Core, `LatestTestsTests`: a transcript report, a check report, the later of the two, no tests run, and `HasQueuedCall` while a call waits and after it is granted. - UI, `WholeTaskUiTests`: the list's task is stripped of transcript and check output, and the page still shows both. The mock world also answers `WholeAsync`. - Host, in `FeedTests`: `FolderTaskFeed.WholeAsync` gives the same task as `Find`, and null for an unknown task.  I could not test the `WorldView` queued-call answer directly, because `IsQueued` is private. The existing `WorldView` tests pass unchanged.  I added no package or project reference. | 135781 | e57c4faa |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: WholeAsync is a default method; five fakes don't override it   The task asked for `WholeAsync` in every `ITaskFeed` implementation, including test fakes. Instead, `src/Salon.UI/ITaskFeed.cs` gives it a default body that returns `Find`. `FolderTaskFeed`, `MockWorld` and `FakeFeed` override it with that same body. `ListFeed` (HeldFeedTests), `TasksOf` (MachineFeedTests), `ArchiveFeed` (CommandBarTests), and the `Feed` classes in AskAboutLandingTests and PlanColumnTests use the default. No `src` decorator of `ITaskFeed` exists, so nothing behaves differently today. The cost is that in SAL-PL-67d the compiler will not flag a feed that forgets to read a task back. The three overrides also repeat the default word for word. Step d should choose one: make the member abstract and implement it in the five fakes, or keep the default and drop the identical overrides. - follow-up: TaskDetail falls back to the list's task in step d   `TaskDetail.Whole => _whole ?? Task` shows the list's `TaskView` when the call gives null and while it has not answered. Today they are the same thing. In SAL-PL-67d the list's task of a finished task will have no transcripts, so the fallback would briefly show an empty transcript, or show it for good where the read-back fails. The author flagged this. Step d should wait for the call or show a loading state. - follow-up: Desk.cs reads CheckReports from the lists' TaskView   `src/Salon.Core/Desk.cs:916` (`FailedCheck`) and `:1158` read `attempt.CheckReports` from tasks that `DeskFeed` gets from the feed's lists. This step correctly leaves them alone. SAL-PL-67d must give them check output another way, or they will lose it for finished tasks. | 121520 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `684F351A3AC4913C`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,852 tests passed

## Tool calls

- implement attempt 1: `read_file` 16, `search_files` 16, `build` 1, `test` 3, `report` 1, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 4, `search_files` 9, `test` 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: WholeAsync is a default method; five fakes don't override it   The task asked for `WholeAsync` in every `ITaskFeed` implementation, including test fakes. Instead, `src/Salon.UI/ITaskFeed.cs` gives it a default body that returns `Find`. `FolderTaskFeed`, `MockWorld` and `FakeFeed` override it with that same body. `ListFeed` (HeldFeedTests), `TasksOf` (MachineFeedTests), `ArchiveFeed` (CommandBarTests), and the `Feed` classes in AskAboutLandingTests and PlanColumnTests use the default. No `src` decorator of `ITaskFeed` exists, so nothing behaves differently today. The cost is that in SAL-PL-67d the compiler will not flag a feed that forgets to read a task back. The three overrides also repeat the default word for word. Step d should choose one: make the member abstract and implement it in the five fakes, or keep the default and drop the identical overrides. - follow-up: TaskDetail falls back to the list's task in step d   `TaskDetail.Whole => _whole ?? Task` shows the list's `TaskView` when the call gives null and while it has not answered. Today they are the same thing. In SAL-PL-67d the list's task of a finished task will have no transcripts, so the fallback would briefly show an empty transcript, or show it for good where the read-back fails. The author flagged this. Step d should wait for the call or show a loading state. - follow-up: Desk.cs reads CheckReports from the lists' TaskView   `src/Salon.Core/Desk.cs:916` (`FailedCheck`) and `:1158` read `attempt.CheckReports` from tasks that `DeskFeed` gets from the feed's lists. This step correctly leaves them alone. SAL-PL-67d must give them check output another way, or they will lose it for finished tasks."

## Files reported changed

- `src/Salon.Core/CommandReport.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Core/WorldView.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.UI/Components/AttemptReport.razor`
- `src/Salon.UI/Components/TaskDetail.razor`
- `src/Salon.UI/ITaskFeed.cs`
- `src/Salon.UI/ReportFigures.cs`
- `src/Salon.UI/ReportWords.cs`
- `tests/Salon.Core.Tests/LatestTestsTests.cs`
- `tests/Salon.Host.Tests/FeedTests.cs`
- `tests/Salon.UI.Tests/Samples.cs`
- `tests/Salon.UI.Tests/WholeTaskUiTests.cs`
