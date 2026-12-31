---
task: 20261231-0020-reviewed
address: SAL-TK-1166
workflow: reviewed
steps: SAL-PL-102e
stopped: reviewed
started: 2026-12-30T13:20:12Z
ended: 2026-12-30T15:25:59Z
branch: sal/tk-1166
base: 2b9f86da551a43df846aa647602f33c1a6656390
tokens: 300202
by-model: claude-opus-5-6=100770, claude-sonnet-5-6=98662
budget: 0
---

# Task 20261231-0020-reviewed

## Task

> `look` pictures are already kept in `looks/` of the task's folder, served and drawn as thumbnails. This step lets an author and a reviewer choose some of them in their report, and records the choice. A later step draws the chosen pictures in an approval's summary: draw nothing here, and leave `TaskView` and the page alone.
>
> Where to start
> - `src/Salon.Tools.Mcp/McpToolServer.cs`, `SendReport`: the arguments go on as a list by position: findings, verdict, suggest. `show` is the fourth, with empty strings in the places left out before it. A call without `show` must send the same list as today.
> - `src/Salon.Core/AgentReports.cs`: `Sent` refuses any list longer than three, so it must take the fourth. `Suggested` is the pattern for reading one more argument as JSON, with its refusals; the reading of `show` and its limits belong beside it. An empty third argument already means that no act is suggested.
> - `src/Salon.Engine/StepTools.cs`: `Reported` appends `ReportSent`. `KeepPictures` gets back the list of what `LookStore.Keep` kept or did not keep; `Looked` writes the `Picture:` paths that the agent sees. `Names` says whether the step holds `look`.
> - `src/Salon.Core/Events.cs`: `ReportSent` gets the new list. Follow `ToolCallFinished.Pictures` in the same file: null when absent, with `JsonIgnore(WhenWritingNull)`, so that other reports' lines do not change.
> - `src/Salon.Engine/LookStore.cs`: `RemoveOldest` enforces `LookPicture.MostKept` from the folder alone and knows nothing of the log. It has to be told which names to spare.
> - `src/Salon.Core/TaskState.cs`: `ReportsSent` holds only the latest report of each step, and `StepStarted` clears it, so it cannot say what earlier attempts chose. `BoardPosts`, keyed by step and attempt, is the pattern for a fold that can.
> - `src/Salon.Engine/Factories.cs` (the `For` that makes `StepTools`) and `RunOnProviderAsync` in `src/Salon.Engine/Driver.cs`: `budget: () => State.BoundingBudget` shows how `StepTools` asks the current state for something.
> - `src/Salon.Engine/ConversationHost.cs`, `Report`: the Desk and plan owners send reports through the same tool and the same `AgentReports.Sent`.
> - `src/Salon.Core/PromptBuilder.cs`: the reviewer's text is under "Your verdict", the author's under "Your report", which is filled from `src/Salon.Core/Texts/author-report.md`.
>
> Settled
> - A refused `show` refuses the whole call with the reason. Nothing is recorded, and an earlier report of the attempt stays. This differs from a refused `suggest`, which keeps the report without the act.
> - The path is the full path as `look` gave it, and it must be one that `look` gave in this run of the attempt. An author that goes on in its session still knows the paths of its earlier attempt: those are refused. So is a picture that was not kept, and one that the limit has removed since: say which it was.
> - The log records the picture's name in `looks/`, never the scratch path, with the caption.
> - A caption is one line, trimmed, 1 to 120 characters. Refuse the same picture given twice in one call.
> - An empty `show` array is the same as none. A later report of the attempt without `show` leaves nothing chosen.
> - The limit spares what the last report of each attempt of the task chose, earlier attempts and other steps included. Where an attempt was cut off and is run again under the same number, its earlier choice no longer counts. The oldest picture that is not spared goes first.
> - A conversation has no `look`, so `ConversationHost.Report` refuses `show` with a reason. It must not drop it silently.
> - The prompts ask for pictures only where the step holds both `look` and `send_report`, and only where the work changes what a page shows. They say that the pictures are shown to the person as the agent's own evidence, and are no check. A step without `look` is told nothing of `show`. The tool's own description of `show` says that only a step with `look` may give it.
>
> Manual
> - `docs/salon/manual/workflows.md`: the passage on `look` says "the oldest are removed first", which now has an exception. The passages on a reviewer's and an author's `send_report` are where to say who chooses, the limits, and that a chosen picture is no check.
>
> Tests
> - `tests/Salon.Engine.Tests/LookToolTests.cs`: use its `Make`, `Pictured` and `FakeLooker`. `A_task_keeps_200_pictures_and_the_one_taken_first_goes_first_though_its_name_sorts_later` is the one to copy for the limit. `Make` always builds attempt 1 with a log of its own, so another attempt's picture needs a second `StepTools` for the same task.
> - `tests/Salon.Engine.Tests/SendReportRunTests.cs`: a report through a whole run, for what the driver hands to the tools.
> - `tests/Salon.Core.Tests/EventLogFormatTests.cs`: `A_finished_call_from_before_pictures_were_recorded_reads_and_is_written_back_without_them` and the round trip below it are the pair to copy for `ReportSent`.
> - `tests/Salon.Core.Tests/AgentReportsTests.cs` for the limits on entries and captions, and `tests/Salon.Core.Tests/PromptTests.cs` for a step with and without `look`.
> - `tests/Salon.Tools.Mcp.Tests/ServerTests.cs` for the order of the arguments: `show` given without a verdict and without `suggest`, as a reviewer gives it.
> - Also cover the fold of the state: a later report of the same attempt replaces the choice, a report of another attempt does not, and an attempt run again under the same number begins with none.
>
> The step's line, as the user approved it: **Agents choose pictures to show.** `send_report` in `src/Salon.Tools.Mcp/McpToolServer.cs` gains an optional `show`: at most 4 entries of a picture path, as `look` gave the path, and a caption of at most 120 characters. `StepTools` refuses a path that is not a kept picture of the calling attempt, an empty or longer caption, more than 4 entries, and `show` from a step with no `look` right. `ReportSent` records the chosen names and captions, and a later report replaces them. The 200-picture limit spares chosen pictures. `PromptBuilder` asks an author and a reviewer that hold `look` to choose pictures where the work changes what a page shows. `workflows.md` says who chooses and that a chosen picture is no check. Tests catch: another attempt's picture accepted, a chosen picture dropped by the limit, and an old log that no longer reads.
>
> This is step SAL-PL-102e of the plan in docs/salon/plans/SAL-PL-102-approval-summaries-and-kept-looks.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-102e` is built and ticked in the plan: an author or reviewer can now choose pictures with `send_report`'s new `show`, and the choice is recorded in the log. Nothing is drawn, and `TaskView` and the page are unchanged. My last build passed (before I added one test), and the tests I ran afterwards passed.  **What it does** - `show` takes at most 4 entries, each a path that `look` gave in this run of the attempt and a one-line caption of at most 120 characters. - A refused `show` refuses the whole call, and an earlier report of the attempt stays. - `ReportSent` records each picture's name in `looks/` with its caption. Older logs still read and are written back unchanged. - The 200-picture limit spares what the last report of each attempt chose. - Authors and reviewers that hold both `look` and `send_report` are asked to choose pictures where the work changes what a page shows. The text is in a new template, `src/Salon.Core/Texts/show-pictures.md`. - The Desk and plan owners are refused `show` with a reason. - `docs/salon/manual/workflows.md` says who chooses, the limits and that a chosen picture is no check.  **Tests run** - The classes and Desk report tests I selected from the first tier passed (281 tests). - `ServerTests`, which is in the process tier, passed with the filter left off. This includes the new check that `show` arrives as the fourth argument. - This attempt added one test to `tests/Salon.Engine.Tests/DeskRoomTests.cs`, for the Desk being refused `show`.  **Not run:** the rest of the first tier is left to the `check` step, and the rest of the process tier was not run.  No package or project reference was added. I took no pictures, as the step changes nothing a page shows. | 98662 | 4bb9a247 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: `architecture.md` still says the oldest picture always goes   `docs/salon/manual/architecture.md:274` says "`looks/` holds at most 200 pictures, and salon removes the oldest to make room." Since this step, `LookStore.RemoveOldest` passes over the pictures that a report chose. `workflows.md` was given the exception and this line was not. It should say: "salon removes the oldest that no report chose to make room". The step named only `workflows.md`, and the same paragraph links there, so this does not hold the change. - follow-up: A report refused for its findings logs the `show` paths   In `Reported` of `src/Salon.Engine/StepTools.cs`, a refused `show` is logged with `given.Take(3)`, and the comment says this keeps the scratch paths out. The refusal just above it, where `AgentReports.Sent` takes no findings (a title over 60 characters, or an author with no verdict), still passes the whole of `given` to `Refuse`. A call with such a fault and a `show` therefore writes the scratch path, cut to the longest name, into `ToolCallRefused.Select`. The refusal for a step without `send_report` does the same. The recorded choice is right: `ReportSent` holds only names and captions. The log also holds scratch paths already, in the output of each `look`, so nothing new is exposed. Cutting `given` to three once for all the refusals would make the code do what its comment says. | 201540 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8425C62CCAB4854F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,882 tests passed

## Tool calls

- implement attempt 1: `read_file` 47, `search_files` 56, `build` 10, `test` 5, `list_files` 1, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 17, `search_files` 13, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Give a path listed by list_files."
- waited: 1 h 9 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: `architecture.md` still says the oldest picture always goes   `docs/salon/manual/architecture.md:274` says "`looks/` holds at most 200 pictures, and salon removes the oldest to make room." Since this step, `LookStore.RemoveOldest` passes over the pictures that a report chose. `workflows.md` was given the exception and this line was not. It should say: "salon removes the oldest that no report chose to make room". The step named only `workflows.md`, and the same paragraph links there, so this does not hold the change. - follow-up: A report refused for its findings logs the `show` paths   In `Reported` of `src/Salon.Engine/StepTools.cs`, a refused `show` is logged with `given.Take(3)`, and the comment says this keeps the scratch paths out. The refusal just above it, where `AgentReports.Sent` takes no findings (a title over 60 characters, or an author with no verdict), still passes the whole of `given` to `Refuse`. A call with such a fault and a `show` therefore writes the scratch path, cut to the longest name, into `ToolCallRefused.Select`. The refusal for a step without `send_report` does the same. The recorded choice is right: `ReportSent` holds only names and captions. The log also holds scratch paths already, in the output of each `look`, so nothing new is exposed. Cutting `given` to three once for all the refusals would make the code do what its comment says."

## Files reported changed

- `docs/salon/manual/workflows.md`
- `src/Salon.Core/AgentReports.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/Texts/author-report.md`
- `src/Salon.Core/Texts/show-pictures.md`
- `src/Salon.Engine/ConversationHost.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/LookStore.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Core.Tests/AgentReportsTests.cs`
- `tests/Salon.Core.Tests/EventLogFormatTests.cs`
- `tests/Salon.Core.Tests/PromptTests.cs`
- `tests/Salon.Engine.Tests/DeskRoomTests.cs`
- `tests/Salon.Engine.Tests/LookToolTests.cs`
- `tests/Salon.Engine.Tests/SendReportRunTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
