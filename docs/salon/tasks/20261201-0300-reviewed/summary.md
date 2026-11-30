---
task: 20261201-0300-reviewed
address: SAL-TK-95
workflow: reviewed
steps: SAL-PL-2c
stopped: reviewed
started: 2026-11-30T16:00:57Z
ended: 2026-11-30T16:06:28Z
branch: sal/tk-95
base: 6d6ef96f4255235b2c5f81d0a51a53dcb590f3e0
tokens: 228551
budget: 0
---

# Task 20261201-0300-reviewed

## Task

> Why: the page shows a plan and offers the user nothing. Step b (merged into the branch you start from) defined `IPlanMoves` in `Salon.UI` and implemented it in `Salon.Host`. This step draws the moves.
>
> Read first: `IPlanMoves` and its signatures. Use it, and define no other interface for the moves. The user's rules: a page does nothing itself, it asks through that interface; the page and the `salon plan` command cannot differ.
>
> Where (check against your branch):
> - `src/Salon.UI/World/WorldColumn.razor`: the right-hand column. It switches on `node.Kind` and has no case yet for `NodeKind.Plan`. Services are looked up from `IServiceProvider`, so the column works where none is registered.
> - `src/Salon.Core/PlanView.cs`, `ITaskFeed.Plans`, `RepositoryPlan` (in `Salon.Core`, use it and define no other pair), and `NodeKind.Plan` in `src/Salon.Core/WorldView.cs`. As far as I can tell `PlanView` may not carry whether a landing or a change waits, the change's number, its line (`Why`) and its difference. Whatever of that is missing, add it to `PlanView`, made from `PlanState` the way `PlanCheck.Show` (`src/Salon.Cli/PlanCheck.cs`) reads it, and keep `Salon.Core` free of I/O.
> - `src/Salon.UI/Components/DecideCommands.razor` and `InterveneCommands.razor` show how a move is offered, run and answered on the page today. `src/Salon.Mock` holds the mock host, which refuses each move.
>
> What is wanted, in the right-hand column for a selected plan, only the moves that apply:
> - Where a landing waits: Approve, Send back and Reject, with a field for the note or reason. `PlanCheck.Show` is the guide to when one waits: the landing is at the branch's tip, and one already approved and not merged is not offered for deciding as new (`PlanCheck.Decide` and `Show` say what may be done then; match the engine).
> - Where a change waits: Approve and Reject, with its line and its difference shown. The move must carry the number of the change that is shown.
> - Add budget.
> - Decline, behind a confirmation.
> - A plan that has ended (declined or finished) is offered none that no longer apply. A declined plan with tasks not yet ended may be declined again by the command; follow what `IPlanMoves` and the engine allow.
> - What the move answered (the `CommandOutcome` message, done or refused) is shown. An outcome from one plan must not stay showing on another, and a move under way should not be sent twice.
>
> Labels are short and usual: Approve, Send back, Reject, Add budget, Decline. What needs explaining goes behind a disclosure, not in a paragraph. Nothing outside `Salon.UI/Plane/` knows where anything is drawn; the plane need not draw this well, only not fail.
>
> Done when: a test renders each case (landing waits, change waits, add budget, decline with its confirmation, the answer shown, and no moves where none apply or no `IPlanMoves` is registered), and all tests pass. A test that starts git, salon or a server is marked `[Trait("Tier", "process")]`.
>
> The step's line, as the user approved it: The right-hand column, for a selected plan, offers the moves that apply, using the `IPlanMoves` step b defined and defining no other: Approve, Send back and Reject where a landing waits, with a field for the note or reason; Approve and Reject where a change waits, with its line and its difference shown; Add budget; and Decline behind a confirmation; what the move answered is shown, and a test renders each case.
>
> This is step SAL-PL-2c of the plan in docs/salon/plans/SAL-PL-2-a-plan-on-the-page-may-be-acted-on.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The right-hand column now offers a selected plan's moves through `IPlanMoves`, with no new interface for them. The build passes and the test tool's run, which skips the process, slow and live tiers, had no failures. I didn't run those tiers or look at the page in a browser.  **What the column offers** (`Components/PlanCommands.razor`):  \| Plan state \| Offered \| \|---\|---\| \| Landing waits \| Approve, Send back and Reject, with one note or reason field. What Send back and Reject do is behind an "About" disclosure. \| \| Landing approved, not merged, still at the branch's tip \| "Approve again" only, as the command allows. \| \| Landing approved, branch moved \| The status line, no buttons. \| \| Change waits \| Its line and difference, with Approve and Reject (optional reason). Both send the number shown. \| \| Running plan \| Add budget, and Decline behind a confirmation. \| \| Declined or finished plan \| Decline only if a task hasn't ended, or the last decline didn't go through. Otherwise nothing. \| \| No `IPlanMoves` registered \| Nothing. \|  Each answer is shown only on its own plan. While a move is under way that plan's buttons are disabled, even if you select something else and come back. This lasts as long as the column does; moving to another page starts it fresh.  **Added to `PlanView`:** the landing, the waiting change and whether any task is still under way. `FolderTaskFeed` passes in the branch's tip and now refreshes the page when any of the three changes.  **Choices you might want changed:** - A finished plan shows no waiting change. The command would still let you reject one, but it could never be approved. - An empty note or token count is sent as it is, so the refusal you see is the same one the command gives.  The new tests are in `PlanColumnTests.cs`, with two more in `PlanViewTests.cs`. | 175401 | 2715cbe5 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - PlanView gains Landing (waits only when state.Landing is at the branch's tip; an approval not merged is shown with Waits/Approved), Change (number, Why, Difference) and TasksUnderWay. This matches PlanCheck.Show and the PlanState fold, and Salon.Core still does no I/O: the tip is passed in from FolderTaskFeed. - PlanCommands uses only IPlanMoves and defines no new interface. It offers Approve/Send back/Reject with a note for a landing that waits. For an approved landing that is not merged, it offers only 'Approve again' while the landing is at the tip, and nothing once the branch has moved. That matches PlanLandings.Approve, which accepts a repeat approval and tries the merge again, and Decide's 'Approve again once that is mended'. - A change is approved or rejected by the number of the change on screen, and its Why and difference are shown. A reject reason typed for one change is cleared when the change number changes. - Decline sits behind an alertdialog confirmation. An ended plan is offered Decline only while tasks are under way, or after a decline that did not go through. This matches the engine, which offers declining again for tasks it could not end, using the same !Dropped && Merged is null test. - Move state (Busy, Answer) is kept per plan node, and the component is keyed by node. Tests confirm that an answer does not carry over to another plan and that a move under way is not sent twice. - The tests cover every case the task asks for, including the case where no IPlanMoves is registered. Build and test checks exited 0. - Small points, not blocking: an empty Send back note or a token count of 0 is sent to the host, which refuses it and shows the refusal; fields are not cleared after a move is done. | 53150 |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 2

## Files reported changed

- `src/Salon.Core/PlanView.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/Components/PlanMoveState.cs`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Core.Tests/PlanViewTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
