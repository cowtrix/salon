---
task: 20261204-0315-reviewed
address: SAL-TK-156
workflow: reviewed
steps: SAL-PL-11f
stopped: reviewed
started: 2026-12-03T16:15:32Z
ended: 2026-12-03T16:50:13Z
branch: sal/tk-156
base: 7a93546535083d2872a589a1eca1cc6d4ae4cda4
tokens: 301547
budget: 0
---

# Task 20261204-0315-reviewed

## Task

> Build step SAL-PL-11f, "The approval says what runs side by side", of `docs/salon/plans/SAL-PL-11-steps-that-collide.md`. The step's line as approved is the whole scope; read the plan's "What happened", "What is there already", "The author's choices" and "Decided" too.
>
> Why: steps with nothing between them start at once, each on a branch of its own. Nobody approving a plan is shown which steps those are, so steps that change the same files collided. The person also asked that a plan approved beside a running plan be shown what it may run beside there.
>
> How it stands now (re-read the code, since line numbers may move):
> - `src/Salon.Core/Plans.cs`: `PlanDocument` has `Find`, `PartsOf`, `LastGate`, and `WaitsOn(step)` (written `after` of its own plan, plus everything for the last gate). `PlanStep.After` also names steps of other plans, whole plans and tasks. `Runs` means not the person's and not dropped.
> - `src/Salon.Core/PlanRun.cs`: `PlanSchedule.Ready` shows what a task does (not the person's, dropped, a gate or a planning step; a split step is done through its parts) and that a part comes after what its step does as well as its own.
> - `src/Salon.Cli/PlanCheck.cs`: `Run` reads every addressed plan and prints refusals, missing territory, budgets and the edges between plans. `Approve` prints what it approved.
> - `src/Salon.Core/PlanView.cs`: `OfUnapproved` is given the document and every plan of the checkout.
> - `src/Salon.Host/FolderTaskFeed.cs`: `RefreshUnapproved` builds the unapproved views; approved plans are read separately from their branches, with their state.
> - `src/Salon.UI/Components/PlanCommands.razor`: the `plan-approval` section shows refusals, Territory and Budget above Approve.
>
> What is wanted:
> 1. A new file in `src/Salon.Core/` works out, for a plan, the pairs of steps and parts that a task does, unticked and not dropped, where neither comes after the other, directly or through others; a part also comes after what its step does. "Through others" includes chains that pass through other plans' steps, and a step that waits on a split step or a whole plan waits on what that holds. No I/O in Core.
> 2. The same lines also name each step or part of another plan that is approved and not ended, unticked on that plan's branch (read the document there, not the checkout's copy) and not dropped, where neither step comes after the other, directly or through others. Only what a task does can run beside anything. A declined or finished plan has ended. The plan being approved is not "another plan" to itself.
> 3. The result is one line for each step of the plan, naming those it may run beside, with other plans' steps by their full address.
> 4. `salon plan check` says the lines for each plan not approved that has any. `salon plan approve` says the same of the plan it approves. Nothing is refused for it: exit codes, refusals and the `plans` check of a planning task are unchanged.
> 5. `PlanView.OfUnapproved` carries the same lines. The page shows them under the label "Side by side" (the person's chosen words) beside the territory and budget, above Approve, and shows nothing, label included, where there are none.
>
> Mind in the feed: the unapproved views are cached under a stamp of the checkout's plan files, the logs there are and the head. A running plan's branch moving (a step ticked or split) or a plan ending changes the lines too, so the views must be rebuilt then. If `PlanView` values are compared anywhere, the new list has to be compared by content. A running plan whose log or branch cannot be read should not take the rest off the page or stop `plan check`.
>
> Where: that new Core file, `src/Salon.Core/PlanView.cs`, `src/Salon.Cli/PlanCheck.cs`, `src/Salon.Host/FolderTaskFeed.cs` and `src/Salon.UI/Components/PlanCommands.razor`. SAL-PL-11c may be running at the same time and changes `Events.cs`, `TaskState.cs`, `TaskPlanChanges.cs`, `PromptBuilder.cs`, `Texts/` and `Driver.cs`; stay out of those.
>
> How to tell it is done: tests in `tests/Salon.Core.Tests` (the pairs: direct and indirect order, parts, ticked, dropped, gates and the person's steps left out), `tests/Salon.Host.Tests`, `tests/Salon.UI.Tests` (the label shown, and nothing where there are none) and beside the existing tests of `PlanCheck` (see `Salon.Host.Tests/PlanCheckTests.cs` and the `PlanCheck` tests in `Salon.Engine.Tests`). At least one of the `PlanCheck` tests names a step of another, running plan. If the page's look changes, check it with the `look` tool where you have it.
>
> The step's line, as the user approved it: **The approval says what runs side by side.** `Salon.Core` works out, for a plan, the pairs of steps and parts that a task does, unticked and not dropped, where neither comes after the other, directly or through others, a part also coming after what its step does. `salon plan check` says them for each plan not approved that has any, a line for each step naming those it may run beside, and `salon plan approve` says the same of the plan it approves. `PlanView.OfUnapproved` carries the same lines, and the page shows them under "Side by side" beside the plan's territory and budget, above its Approve, and nothing where there are none. Nothing is refused for it. The same lines also name each step or part of another plan that is approved and not ended, unticked on that plan's branch and not dropped, where neither step comes after the other, directly or through others, so a plan approved beside a running plan is shown what it may run beside. Changes a new file in `src/Salon.Core/`, `src/Salon.Core/PlanView.cs`, `src/Salon.Cli/PlanCheck.cs`, `src/Salon.Host/FolderTaskFeed.cs` and `src/Salon.UI/Components/PlanCommands.razor`. Tests in `Salon.Core.Tests`, `Salon.Host.Tests`, `Salon.UI.Tests` and beside the tests of `PlanCheck`, one of which names a step of another, running plan.
>
> This is step SAL-PL-11f of the plan in docs/salon/plans/SAL-PL-11-steps-that-collide.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built step f of SAL-PL-11, "The approval says what runs side by side", and ticked it. The final build passes. The selected test classes passed: 83 Core, 71 UI, 45 Engine and 76 Host tests. I didn't run the whole suite.  ## What changed - **The pairs:** the new `src/Salon.Core/PlanSideBySide.cs` works out which steps may run side by side. There is one line per step, such as `a: b, TST-PL-2c`, naming the plan's own steps by letter and other running plans' steps by full address. A step with nothing beside it gets no line. - **Command line:** `salon plan check` says the lines for each unapproved plan that has any, and `salon plan approve` says them for the plan it approves. Exit codes and refusals are unchanged. - **Unreadable running plans:** if a running plan's log or branch can't be read, `plan check` and `plan approve` say it is left out. The page leaves it out without saying so. - **Page:** a "Side by side" list sits with the territory and budget, above Approve, and is absent when there are no lines. The feed rebuilds it when a running plan's branch moves or the plan ends. - **Tests:** I added tests in Core, Host, Engine and UI. The Engine test of `plan check` and `plan approve` names steps of another running plan.  ## Look check The mock has no unapproved plan, so I added one temporarily, took a picture and removed it; the build passes after removal. The list lines up with Territory and Budget. A long line wraps without a hanging indent, which I left as it is.  ## Limits - **Task dependencies:** an order that runs only through an `after` on a task, rather than a step or plan, isn't followed. - **Linked worktrees:** `plan check` reads plan logs from the folder it is given, as it already did to decide which plans are approved. Run from a linked worktree without those logs, it names no running plans. - **Long lists:** with several large plans running, each line could name dozens of steps and the list would be hard to read. If that happens, grouping other plans' steps by plan would be a sensible follow-up. | 253418 | 272a301e |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No blocking findings. All five parts of the task are built and tested, and plan step SAL-PL-11f is fairly ticked. - Minor: PlanSideBySide.Ended (src/Salon.Core/PlanSideBySide.cs) finds the last gate from the steps recorded in the plan's log (state.Steps), while PlanView.Finished uses the document on the branch (document.LastGate). The two could disagree in edge cases after an approved change to the plan. - Minor: PlanCheck.Approve (src/Salon.Cli/PlanCheck.cs) takes the side-by-side lines from the checkout's copy of the document, while approval reads the committed one. Its comment says approval refuses changes not committed; I did not confirm that. - Not checked: I did not look at the page. The mock scenes do not fill in SideBySide, so look would not show the new section; the UI tests cover the label and its absence. | 48129 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,572 tests passed

## Tool calls

- implement attempt 1: `build` 4, `test` 2, `look` 2, `plan_step` 1
- review attempt 1: `test` 1

## Session compressions

- implement attempt 1: 1

## Files reported changed

- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Core/PlanSideBySide.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/PlanCommands.razor`
- `tests/Salon.Core.Tests/PlanSideBySideTests.cs`
- `tests/Salon.Engine.Tests/PlanTerritoryTests.cs`
- `tests/Salon.Host.Tests/FeedTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
