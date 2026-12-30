---
task: 20261229-0020-reviewed-3
address: SAL-TK-1116
workflow: reviewed
steps: SAL-PL-102a
stopped: reviewed
started: 2026-12-28T13:20:40Z
ended: 2026-12-28T13:36:32Z
branch: sal/tk-1116
base: ffd678a7f2ebb55d29a2b32ad8965afa614cad6b
tokens: 256160
by-model: claude-opus-5-6=65870, claude-sonnet-5-6=124420
budget: 0
---

# Task 20261229-0020-reviewed-3

## Task

> Pictures that agents take with `look` are lost when the step's scratch folder is discarded. This step keeps them and records them. Later steps of the plan remove them after acceptance, serve them, draw them and let agents choose some; do none of that here.
>
> Where to start
> - `src/Salon.Engine/StepTools.cs`: `Looked` turns the `LookResult` into the call's text. Its caller appends `ToolCallFinished` afterwards, with `with { DurationMs = ... }`. The copy belongs between the two, so that a step that crashes or is stopped later still has the pictures. `Looked` returns only a `ToolProcessResult`, so the list needs its own way to the caller. `KeepSource` and `SourcesFolder` in the same file are the pattern for a file kept in the task's folder: the same root, and nothing is kept where `_taskId` is empty.
> - `src/Salon.Engine/PageLooker.cs`: `LookedPage` has the page path and `Files`. Names are `<call>-<page>.png`, or `<call>-<page>-<n>.png` where the call has steps. `<call>` is the sequence number of the call's `ToolCallStarted`, so names are unique within a task.
> - `src/Salon.Core/Events.cs`, `ToolCallFinished`: the new list goes here. Follow the null-when-absent properties with `JsonIgnore(WhenWritingNull)` just above it, so that other calls' lines do not change.
> - `src/Salon.Core/ToolCommands.cs`: `ViewAndPaths` gives the view, and `LookRequest` the width, height and dark actually used. Record those, not the raw arguments: a size out of range is brought to its bound.
> - `src/Salon.Core/TaskView.cs`: `ToolCallView`, and the `ToolCallFinished` case that fills it. Carry the list there, so that the page can read it later.
> - `src/Salon.Core/Feedback.cs`: `FeedbackRules.PictureLimit` and `PictureType`. `PictureType` also accepts JPEG and WebP, so compare with `image/png`. `PictureRefusal` is not the rule here.
> - `src/Salon.Engine/FeedbackStore.cs`: shows how a stored picture's size and type are checked.
>
> Settled
> - The folder is `docs/salon/tasks/<task id>/looks/` in the main checkout, beside `sources/`. Its `.gitignore` holding `*` is there before any picture is.
> - Put the store in a class of its own in `src/Salon.Engine`. Later steps read from it and remove through it.
> - Each picture of the call has an entry in the list, kept or not. One that was not kept says why: too large, not a PNG, or could not be read or copied. One failed picture does not stop the others, and no failure changes the call's exit code or the answer the agent gets.
> - A copy that fails part way leaves no partial file under the picture's name.
> - The scratch copy stays, and `read_file` goes on reading it through `RememberPictures`.
> - "Oldest" for the limit of 200 is the order taken. Sorting names as text is wrong: `10-1.png` comes before `9-1.png`. `.gitignore` is not counted.
> - A picture removed by the limit stays in the log as recorded. A reader finds the file gone. The log is not rewritten.
> - A look that times out or is stopped returns no pages, so it has no pictures to keep. Leave `PageLooker` as it is there.
>
> Tests
> - `tests/Salon.Engine.Tests/LookToolTests.cs`: copy `Only_pictures_returned_by_this_attempts_look_are_readable_from_scratch`, which writes real files into a `TempFolder` scratch and has `FakeLooker` return them. Its four bytes are not a whole PNG signature: `PictureType` needs all eight. `Make` uses the task id `task-1`. Other tests there return files that do not exist, and must pass with their answers unchanged.
> - Besides the three cases in the step's line, cover: a picture over the limit, a missing file beside a good one, the 201st picture with call numbers that cross a digit boundary (9 and 10), and the recorded size of a call whose width was out of range.
> - `tests/Salon.Core.Tests/EventLogFormatTests.cs` holds the shape of the events. The case of an old log fits there: a `ToolCallFinished` line without the list parses, and is written back without it. A round trip with a filled list is worth a test too, since the sample there leaves the list null.
>
> Documents
> - `docs/salon/manual/architecture.md`, "Project state": name `looks/` beside `sources/`, and say that its files are not committed. Leave the line about what salon deletes of a started task's folder: the next step changes it when it adds removal. The limit of 200 does remove pictures, so say that where you describe `looks/`.
> - `docs/salon/manual/workflows.md`, the passage on `look` in `tools`: say what is kept, where, and the limits. Do not say yet that pictures are removed after acceptance or shown on the page.
>
> Done when a picture taken by `look` is in the task's `looks/` after the scratch folder is discarded, its call's `ToolCallFinished` describes it, `git status` in the repository shows nothing of it, and an old log reads as before.
>
> The step's line, as the user approved it: **Keep the pictures of a look.** As `look` returns in `src/Salon.Engine/StepTools.cs`, a new store in `src/Salon.Engine` copies each picture of `LookedPage.Files` into `looks/` of the task's folder under the name `PageLooker` gave, and writes `looks/.gitignore` holding `*`. A picture is kept only where it is at most `FeedbackRules.PictureLimit` and `FeedbackRules.PictureType` calls it a PNG. `ToolCallFinished` gains an optional list of pictures: name, page path, view, width, height, light or dark, and why one was not kept. A log without the list reads as before. A failed copy never fails the `look` call. A task keeps at most 200 pictures, the oldest removed first. `docs/salon/manual/architecture.md` ("Project state") and the `look` passage of `docs/salon/manual/workflows.md` say what is kept. Tests follow `tests/Salon.Engine.Tests/LookToolTests.cs` with its fake looker and catch: a picture gone once the scratch folder is discarded, a file that is not a PNG kept, and an old log that no longer reads.
>
> This is step SAL-PL-102a of the plan in docs/salon/plans/SAL-PL-102-approval-summaries-and-kept-looks.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The pictures from a `look` are now copied into `docs/salon/tasks/<task id>/looks/` and stay there after the scratch folder is discarded. The build passes, and the selected test classes pass (232 tests, none failed).  **What changed** - **The store:** the new `src/Salon.Engine/LookStore.cs` writes `looks/.gitignore` holding `*`, then copies each picture that is a PNG of at most 5 MB. It writes to a temporary file first and renames it, so a cut-off copy leaves nothing under the picture's name. It keeps at most 200 per task and removes the oldest by call, page and picture number. - **The log:** `ToolCallFinished` has an optional `Pictures` list, and `ToolCallView` carries it for the page to read later. Each entry says why a picture was not kept, if it wasn't. A failure changes neither the call's exit code nor the agent's answer. - **Documents:** `architecture.md` ("Project state") and the `look` passage of `workflows.md` say what is kept. - **Tests:** they cover the cases the task listed, plus a copy that fails part way. - **Plan:** `SAL-PL-102a` is ticked. I changed no files outside the plan's list, and `TaskState.cs` did not need a change.  **Not verified** - I did not check `git status` against real git, because the simulated repository ignores nested `.gitignore` files. The test only checks that the file holds `*`. To check by hand, run `git status --untracked-files=all` after a step has used `look`; nothing under `looks/` should be listed.  **For later steps** - `LookStore` is `internal`, so serving the pictures from `Salon.Host` will need it widened, or a way in through `Salon.Engine`. - No test covers `ToolCallView.Pictures` yet, as nothing reads it. | 124420 | 95a1d015 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: Real git leaving out looks/ was not shown   The test only checks that looks/.gitignore holds `*`, as the simulated repository reads only the .gitignore at the top of a checkout. After a step of a task has called `look` with this build, run `git status --untracked-files=all` in the main checkout. Expect no line under docs/salon/tasks/<task id>/looks/, the .gitignore there included. - follow-up: Pictures are copied while the machine claim is held   In src/Salon.Engine/StepTools.cs, KeepPictures runs before `held` and `turn` are disposed. The comment just below says they are let go as soon as the command has ended, not after later work. At most 12 pictures of 5 MB are copied, so the cost is small. Moving the call below the two Dispose calls, still before ToolCallFinished is appended, would keep to the comment. - follow-up: No test covers ToolCallView.Pictures   src/Salon.Core/TaskView.cs fills Pictures from ToolCallFinished, and nothing reads it yet. The step that draws the pictures on the page should test it through what the page shows, including a call from an old log that has no list. | 131740 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `D6FCBA3692F9235D`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,550 tests passed

## Tool calls

- implement attempt 1: `read_file` 14, `search_files` 14, `build` 1, `test` 1, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 3, `search_files` 8, `test` 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Give a path listed by list_files."
- waited: 6 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: Real git leaving out looks/ was not shown   The test only checks that looks/.gitignore holds `*`, as the simulated repository reads only the .gitignore at the top of a checkout. After a step of a task has called `look` with this build, run `git status --untracked-files=all` in the main checkout. Expect no line under docs/salon/tasks/<task id>/looks/, the .gitignore there included. - follow-up: Pictures are copied while the machine claim is held   In src/Salon.Engine/StepTools.cs, KeepPictures runs before `held` and `turn` are disposed. The comment just below says they are let go as soon as the command has ended, not after later work. At most 12 pictures of 5 MB are copied, so the cost is small. Moving the call below the two Dispose calls, still before ToolCallFinished is appended, would keep to the comment. - follow-up: No test covers ToolCallView.Pictures   src/Salon.Core/TaskView.cs fills Pictures from ToolCallFinished, and nothing reads it yet. The step that draws the pictures on the page should test it through what the page shows, including a call from an old log that has no list."

## Files reported changed

- `docs/salon/manual/architecture.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Engine/LookStore.cs`
- `src/Salon.Engine/StepTools.cs`
- `tests/Salon.Core.Tests/EventLogFormatTests.cs`
- `tests/Salon.Engine.Tests/LookToolTests.cs`
