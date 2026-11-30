---
task: 20261201-0007-reviewed
address: SAL-TK-90
workflow: reviewed
steps: SAL-PL-1d
stopped: reviewed
started: 2026-11-30T13:07:32Z
ended: 2026-11-30T13:12:18Z
branch: sal/tk-90
base: 92127b632585682779a64ce5bfc4003a592324a3
tokens: 141800
budget: 0
---

# Task 20261201-0007-reviewed

## Task

> Steps a, b and c are merged. `PlanView` (Salon.Core) describes a plan and its steps with states; `ITaskFeed.Plans` (src/Salon.UI) gives each approved plan with its repository; `WorldView.Of` (src/Salon.Core/WorldView.cs) now takes plans and has `NodeKind.Plan` and `NodeKind.PlanStep` nodes, with a plan's tasks beneath the first step they cover. Read those first.
>
> Do: (1) wherever the pages call `WorldView.Of` (grep in src/Salon.UI and src/Salon.Host for callers), pass the feed's `Plans`; keep the pages working with feeds that give none. (2) In `src/Salon.UI/World/Outline.razor` draw a plan node (its address and title; shown as ended when finished or declined) and beneath it each step with its letter, text and state (done, running, ready, waiting, at a gate, dropped), and a plan's tasks beneath their step, following how the list already draws nodes, indentation, and tasks. State must be readable as text, not by colour alone. Offer no move, button or conversation on a plan or step node. A world with no plan must render exactly as now. Nothing outside src/Salon.UI/Plane/ may know where anything is drawn.
>
> Done when: build and all tests pass, and a test renders the list (use the existing component-test approach in tests/, e.g. bUnit if present) for a world with a plan having steps in several states and a task beneath a step, asserting the plan, steps, states and task appear in the right order and nesting, plus one that a world with no plan renders as before. Touch only src/** and tests/**.
>
> The step's line, as the user approved it: The pages give the feed's plans to `WorldView.Of`, and the list (`World/Outline.razor`) draws a plan and its steps with their states and the tasks beneath them, with a test of the rendered list.
>
> This is step SAL-PL-1d of the plan in docs/salon/plans/SAL-PL-1-plans-on-the-page.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The list now draws plans and their steps, and the pages pass the feed's plans through. The build succeeds and every test I ran passes. That was the first tier only, so the process and slow tiers were not run.  - **Plans reach the pages.** `TaskWorldFeed` was the only real caller of `WorldView.Of`, and it now passes `feed.Plans`. A feed that gives no plans behaves as before. `MockWorld` also calls it, but its scenes have no plans, so I left it alone. - **Plan node.** It shows its address and title. A finished or declined plan reads "finished" or "declined" and carries an `ended` class. - **Step node.** It shows the step's letter and text, and its marks (human, gate, spends, plan, dropped) in muted text. The state is written out as text: done, running, ready, waiting, at a gate or dropped. A plan or step row has no Open link and no conversation, and its only button is the fold twist. A plan's tasks appear under the step that covers them. - **Spoken names.** In `WorldSession.cs` I made `KindName` read a step as "Step". `StateName` now gives a step's own state and a plan's finished, declined or running, so a step's aria-label reads correctly.  A plan sits under the Desk node, so on a closed list it is hidden until the Desk is opened, and its steps until the plan is. I kept the list's usual fold behaviour rather than opening them by default.  The new tests are in `tests/Salon.UI.Tests/PlanOutlineTests.cs`, using the existing bUnit approach:  - **Plan with steps in all six states:** a task is under one step. The test checks the order, the nesting under the Desk, each state's text, and that the rows have no Open links and no buttons except the twist. - **Ended plans:** a finished plan and a declined plan. - **No plan:** a world with no plan renders identical markup to one given an empty plans list. | 93379 | 93fbbb52 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The page code's only call to WorldView.Of is in src/Salon.UI/TaskWorldFeed.cs:29. It now passes feed.Plans, and the cached world is rebuilt when the plans change. No caller exists in Salon.Host. Salon.Mock/MockWorld.cs:536 still uses the call without plans, which works and matches 'feeds that give none'. - src/Salon.UI/World/Outline.razor draws a step's letter (.letter), its text and its marks. A plan row shows its address and title through Format.Title and gets an 'ended' class when it is no longer live. In src/Salon.UI/WorldSession.cs, StateName gives the plan and step states as text: done, running, ready, waiting, at a gate, dropped, and finished or declined for a plan. These appear in a StatusBadge, so state is readable without colour. The list gives plan and step rows no Open link and no extra buttons. WorldColumn has no case for these kinds, so it offers no moves for them either. - Rows of other kinds are unchanged: every new branch checks for Plan or PlanStep, and KindName and StateName changed only for those kinds. - tests/Salon.UI.Tests/PlanOutlineTests.cs renders the Outline with bUnit. It checks the plan row, then six steps in order with letter, text and state, then the task nested under step b, with nothing under a. It also checks that finished and declined plans read as ended. I ran them: 3 passed. The build and the full test check both exited 0. - Minor, not blocking: the no-plan test compares a world built without the plans argument against one built with an empty list. It does not compare against the markup from before the change. Since the change only touches plan kinds, this is adequate. | 48421 |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 3
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.UI/TaskWorldFeed.cs`
- `src/Salon.UI/World/Outline.razor`
- `src/Salon.UI/WorldSession.cs`
- `tests/Salon.UI.Tests/PlanOutlineTests.cs`
