---
task: 20261201-1022-reviewed
address: SAL-TK-97
workflow: reviewed
steps: SAL-PL-2f
stopped: reviewed
started: 2026-11-30T23:22:24Z
ended: 2026-11-30T23:38:06Z
branch: sal/tk-97
base: 68d12ac731f9102eba8b6b2378306cf3b46278e5
tokens: 362104
budget: 0
---

# Task 20261201-1022-reviewed

## Task

> Why: `salon plan show` says what of a plan is with the Desk or waits on the user, with what each agent said. The page does not.
>
> Where (check against your branch, which also holds step e's work on talking to the owner):
> - `src/Salon.Core/Escalations.cs`: `PlanEscalation` (Key, About, Text), `EscalationPass`, `Escalations.With` (who has it now), `Escalations.Passing` (one passing as a sentence).
> - `src/Salon.Core/Owner.cs` `Escalations(state, waiting, spent)`, and `All` beneath it, show what stands and what its `About` is: `budget`, `branch`, `conflict`, a task's reference, or a step's address.
> - `src/Salon.Engine/PlanEscalations.cs` `Current` and `Waiting`. `PlanCheck.Show` (`src/Salon.Cli/PlanCheck.cs`) is how `salon plan show` reads them with `PlanState.Passes` and the spending.
> - `src/Salon.Core/PlanView.cs`; `PlanView.Of` is called in `src/Salon.Host/FolderTaskFeed.cs`. The mock host makes its own plans.
> - `src/Salon.Core/WorldView.cs`: the plan, step and task nodes, `WaitsOnHuman`. `src/Salon.UI/World/WorldColumn.razor`: the right-hand column.
>
> What is wanted:
> 1. `PlanView` carries each escalation of the plan that stands, with what it is about, who it is now with (the owner, the Desk or the user) and what each agent said in passing it, read as `salon plan show` reads it, with the same engine code. That is every one that stands, including one still with the owner that has no passing yet (the command prints only those passed up).
> 2. The world puts one about a task on that task's node, one about the branch or the budget on the plan's node, and one about a step on that step's node. A conflict is of the plan's branch. Where the node it is about is not in the world, it must not be lost: put it on the plan's node.
> 3. A node with one that waits on the user is marked as waiting on the user (and not otherwise because of it). Do not undo a mark a node has for another reason.
> 4. The right-hand column shows the passings for the selected node.
>
> Things to get right:
> - The feed re-reads a plan only when the plan's log or its branch tip moves (or something outside is unmet). Escalations also depend on the tasks' own logs and on what has been spent, so the page must follow those changing too, without reading everything on every tick. The comparison that decides whether a plan changed must include the new data.
> - `Salon.Core` does no I/O: the host reads and `PlanView` is made by a pure function. A task or spending that cannot be read must not drop the plan from the page.
> - A declined or finished plan: show only what the engine says still stands, and mark nothing that the user can no longer act on.
> - Labels short and usual; longer explanation behind a disclosure. Nothing outside `Salon.UI/Plane/` knows where anything is drawn; the plane need only not fail. Context size and turn duration in the chat are step g: not here.
>
> Done when: tests cover each place (task, plan for branch and for budget, step), who each is with, the waiting-on-you mark, and the passings in the right-hand column; all tests pass. A test that starts git, salon or a server is marked `[Trait("Tier", "process")]`.
>
> The step's line, as the user approved it: What has gone up is shown where it began: `PlanView` carries each escalation of the plan that stands, with what it is about, who it is now with (the owner, the Desk or the user) and what each agent said in passing it, read as `salon plan show` reads it; the world puts one about a task on that task's node, one about the branch or the budget on the plan's node, and one about a step on that step's node, a node with one that waits on the user is marked as waiting on the user, and the right-hand column shows the passings; tests cover each place.
>
> This is step SAL-PL-2f of the plan in docs/salon/plans/SAL-PL-2-a-plan-on-the-page-may-be-acted-on.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The default test run and the process-tier classes I selected all pass, and I'm writing up the result now.  The plan page now shows each standing escalation of a plan: what it's about, who has it (the owner, the Desk or you), and what each agent said when passing it up. It uses the same engine code as `salon plan show`.  - **Where it appears:** a task's escalation is on the task's node and a step's on the step's node. Branch, conflict and budget escalations are on the plan's node, as is any whose own node isn't in the world. - **Waiting mark:** a node is marked as waiting on you only when an escalation has reached you on a plan that is still going. Existing marks stay, and a task you gave up isn't marked. - **Ended plans:** whatever the engine says still stands is listed, labelled "Plan ended", with no mark. - **Right-hand column:** an Escalations section shows the passings for the selected node, with the full text behind an "About" disclosure. - **Staying current:** the page follows changes to task logs and to the plan owner's spending, and re-reads a log's spending only when that log changes. If reading fails, the plan stays on the page with the last escalations it had, and a warning is logged.  I also changed `SpendingLimit` in `Salon.Engine` to support this. The host isn't allowed to touch files directly, so the log size and timestamp checks live there.  **Tests:** the last default run passed with no failures. It leaves out the process, slow and live tiers. I separately ran a selection of related classes, including the new feed test, and they passed. I did not run the whole process tier, and I haven't looked at the new section in a browser. The mock host's made-up plans have no escalations, so it won't show there. | 304611 | a676169a |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The plan view gets the same list of open escalations that `salon plan show` gets. In `FolderTaskFeed.ReadEscalations`, `PlanEscalations.Current` is called with `SpendingLimit.ForPlans(root, dataFolder, key)`, and that function uses the same owner-log folder as `SpendingLimit.Listed`. Who holds each escalation and what was said in passing it come from `Escalations.With` and `Escalations.Passing`, as the command uses them. Escalations still with the owner and not yet passed up are kept too. - Each escalation goes to the right node. One about a task is matched on the `task:<id>:` key prefix, and one about a step is read from `stranded:<letter>:`. Those about the budget, the branch (including `branch:task:`, `branch:sent-back:` and the others) or a conflict carry no task or step, so they go on the plan's node. If the task or step node is missing, `WorldView.Place` puts the escalation on the plan's node instead. - A node is marked as waiting on the user only when an escalation there is with the user, its plan is still running (`Open`), and the node is not a task the user has given up. The marks use OR, so a mark a node already has for another reason stays. Escalations of declined or finished plans are still listed, labelled 'Plan ended', and mark nothing. - The feed now notices changes in the task logs and the owner's log as well as the plan's log and branch tip. It checks each log's size and last-write time and re-reads only the escalations when those change. Spending totals are kept per log and recounted only when that log changes. If reading fails, the last reading stays on the page, the read is tried again after `UnmetLook`, and the plan is not dropped. The check for whether a plan changed (`Same`) now compares the escalations and their passings. - `Salon.Core` still does no I/O: `PlanView.EscalationsOf` and `WorldView.Place` are pure functions. - In the right-hand column, an Escalations section shows a short name, a status badge saying who holds it, each passing, and the longer text inside a `details` element. Nothing outside the plane skin places anything on screen. - Tests cover every requirement: task, branch, budget, conflict and step placement, the fallback to the plan's node, who holds each escalation, the waiting-on-user mark and when it is not set, keeping existing marks, a given-up task, a declined plan, the feed following task logs (in a process-tier class), and the column's rendering. The build and tests pass. | 57493 |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `build` 2, `test` 4

## Session compressions

- implement attempt 1: 1

## Files reported changed

- `src/Salon.Core/PlanView.cs`
- `src/Salon.Core/WorldView.cs`
- `src/Salon.Engine/SpendingLimit.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Core.Tests/PlanViewTests.cs`
- `tests/Salon.Core.Tests/WorldViewTests.cs`
- `tests/Salon.Host.Tests/FeedTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
