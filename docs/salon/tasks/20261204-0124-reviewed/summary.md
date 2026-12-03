---
task: 20261204-0124-reviewed
address: SAL-TK-147
workflow: reviewed
stopped: gate
started: 2026-12-03T14:24:57Z
ended: 2026-12-03T14:46:15Z
branch: sal/tk-147
base: e68b2fa25fa6c21f948aad3fdb7a664f06218b12
tokens: 137278
budget: 0
---

# Task 20261204-0124-reviewed

## Task

> Two mends to `look`, from `docs/salon/tasks/20261204-0040-look-unfound/summary.md`, "What would help", 2 and 3. Read it first.
>
> 1. `look` says when the page's command could not start what it serves. Where the serving command ends before the page answers, the agent is told what the command printed and, where the command line in `salon.json` has `--no-build`, that `build` must be called first in this worktree. Today the message names a missing file and not the build.
>
> 2. A reviewer is told what the author looked at. A review step offered `look` is told, in its prompt, each `look` call the steps it reviews made in this task: the view and the paths, in order, without the pictures. Where they made none, nothing is said.
>
> Tests in the first tier for each. Change no wording on the page.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I made both mends to `look`. The build passes, and so do the tests I ran by name (112 passed, none failed).  **1. A serving command that ends early** - The agent was already told what the command printed. Where the command ends before the page answers and `tools.look.serve` in `salon.json` has `--no-build`, the result now also says: "That command runs with --no-build: `build` must be called first in this worktree." - The line appears above the printed output. It is not added when the page merely times out with the command still running, or when the command has no `--no-build`. - It appears even if the agent has already built, so a failure with another cause, such as a wrong scene name, carries the line too. The printed output below it shows the real cause. - `LookResult` has a new `ServingEnded` flag in `PageLooker.cs`, and `StepTools.Looked` uses it.  **2. A reviewer is told what the author looked at** - A review step offered `look` now gets a "What was looked at" section in its prompt. It lists one line per call, in order, such as `view plans, paths /plane?at=… /list`. It covers every attempt of the steps it reviews, with no pictures, size or dark setting. - Nothing is said where those steps made no calls. - Calls that failed to produce a picture are listed too, and the list doesn't mark them as failed. Refused calls are left out. So are calls answered "still waiting" in the resource queue, so a retried call is not listed twice. - `TaskState` builds the list from the task's existing log events, so no new event type is needed.  **Tests** - Both mends have first-tier tests, in `LookToolTests` (engine) and `PromptTests`. - I also added one assertion for the new flag to the process-tier `PageLookerTests`, which ran as part of my selection and passed.  I changed no wording on the page and added no packages or references. I did not run the full suite, and I did not try either mend in a live agent step. | 105336 | 53c98480 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Mend 1 is correct. `PageLooker` now records `ServingEnded = server.HasExited` when the page never answered (src/Salon.Engine/PageLooker.cs:95). Where the command ended and `salon.json`'s `serve` has `--no-build`, `StepTools.Looked` adds a line saying `build` must be called first in this worktree (src/Salon.Engine/StepTools.cs:395). What the command printed is still given below it. A command that is still running but never answers gets no such line, which is right. - Mend 2 is correct. `TaskState.Looks` records each `look` call when it starts, keeping its view and paths. A call answered that it still waits is dropped, because its retry is recorded anew. A refused call never appends `ToolCallStarted`, so it is never recorded. `PromptBuilder` gives a review step offered `look` the calls made by the steps it verifies, in order, in a fenced list without pictures. It says nothing where there were none (src/Salon.Core/PromptBuilder.cs:163). The driver passes the offered tools, so the condition holds in real runs. - First-tier tests cover both mends: the `LookToolTests` theory, with a fake looker and no tier trait, and two `PromptTests`. The `PageLookerTests` assertion is in the process tier and adds to that coverage. No wording on the page changed, and no package or project reference was added. - Minor, not blocking: failed `look` calls are listed too, as the doc comment says ('whatever came of them'). A reviewer could repeat a call the author got wrong, such as a view that does not exist. Listing only completed calls would serve the reviewer better, but the task asked for each call, so this is within it. - Minor, not blocking: the heading line names every step in `Verifies`, even where only one of them looked. Where a reviewer checks several steps, the list does not say which step made each call. - Not verified here: my run of the three new tests was still queued for the machine's resources after 5 minutes, so I did not wait. The task's own `test` check passed with 6,412 tests, and these tests are among them. | 31942 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,412 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 1
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/ToolCommands.cs`
- `src/Salon.Engine/PageLooker.cs`
- `src/Salon.Engine/StepTools.cs`
- `tests/Salon.Core.Tests/PromptTests.cs`
- `tests/Salon.Engine.Tests/LookToolTests.cs`
- `tests/Salon.Engine.Tests/PageLookerTests.cs`
