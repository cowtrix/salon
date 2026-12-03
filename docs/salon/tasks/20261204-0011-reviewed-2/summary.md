---
task: 20261204-0011-reviewed-2
address: SAL-TK-134
workflow: reviewed
steps: SAL-PL-9d
stopped: reviewed
started: 2026-12-03T13:11:55Z
ended: 2026-12-03T13:26:20Z
branch: sal/tk-134
base: a914f16d97579a459f2b84cc6d0829d2949c11ea
tokens: 144122
budget: 0
---

# Task 20261204-0011-reviewed-2

## Task

> Wanted: a plan's landing can be decided from the gate step it waits at. The plan is docs/salon/plans/SAL-PL-9-page-observations.md. The person said: "selecting a gate within a plan does not offer the ability to approve the gate, despite it being the natural entry point for this control. … we have an \"About\" section which should be tooltips on the buttons themselves explaining what happens when you click them. We also have both a \"Reject\" and a \"Decline...\" control, and it is somewhat ambigious what the distinction there is." They decided: the landing's Reject is shown as Discard…, and the plan's Decline… as End plan…, set apart from the landing; the commands keep their names (IPlanMoves, the CLI and the engine are not renamed).
>
> Where: src/Salon.UI/Components/PlanCommands.razor draws all of a plan's moves, and only for the plan's node (src/Salon.UI/World/WorldColumn.razor, `case NodeKind.Plan`; `case NodeKind.PlanStep` draws a selected step, whose title is its heading since step b). The landing is `PlanView.Landing` (`PlanLandingView.Gate` is the gate step's letter).
>
> What to build:
> 1. Selecting the step the landing waits at (its letter is `Plan.Landing.Gate`, of a plan that runs) shows the landing's moves, the same as the plan's node does, with what belongs to them: the note field, carried checks, "Approved, not yet merged." and "Approve again" where those apply, and the answer to the last move. Share one component or part between the two rather than copying. The move state is the plan's (`MovesOn(planNodeId)`), so that busy and the answer agree wherever the move was made. A note typed for one plan or landing must not be sent for another when the selection changes. On the gate step, do not repeat the step's title and text where the column already shows them, if it reads as a repeat. Other steps, and a gate with no landing, show no landing moves. The rest of PlanCommands (approval, failed checks, change, Add budget, End plan) stays on the plan's node only.
> 2. The landing's buttons are Approve, Send back and Discard…, each with its tip (the `data-tip` attribute, as used elsewhere) in these approved words:
>    - Approve: "Lands this work on the repository's branch."
>    - Send back: "Keeps the work and gives the owner your note."
>    - Discard…: "Throws away this stretch's work and holds the plan."
>    "Approve again" takes Approve's tip. Make a tip reachable to a screen reader as other tipped controls in this UI do (see the Desk's About button in WorldColumn.razor for one way). The closed "About" under the landing's buttons is removed.
> 3. Discard… asks to be confirmed in the same way End plan… does: the buttons give way to an alertdialog that says what will happen, with the confirming button and Cancel, focus on Cancel; only confirming calls `RejectLandingAsync`, with the note as before.
> 4. The plan's Decline… is shown as End plan…, with the tip "Ends the plan and every task of it still running.", on the plan's node only and set visibly apart from the landing's section. Its confirmation speaks of ending the plan, not declining, in what is shown; `DeclineAsync` stays. It is also offered for a declined or finished plan with tasks still under way (`mayDecline`): keep that, with wording that stays true there.
>    The change section's own Approve and Reject buttons are not the landing's and keep their names.
>
> Done when: tests in tests/Salon.UI.Tests (see PlanColumnTests.cs and the other tests that press "Reject" or "Decline…", which will need updating) cover: the gate step with a waiting landing shows Approve, Send back and Discard… with those tips, and each move reaches the right command; other steps do not; Discard… sends nothing until confirmed and Cancel sends nothing; there is no About in the landing; End plan… appears on the plan's node and not on the gate step. Build and tests pass. If the project's `look` tool is available to you, look at a mock scene with a waiting landing on both nodes. Write only within src/** and tests/**, apart from ticking your step with the tool given for that. Do not change the Add budget control (step e does).
>
> The step's line, as the user approved it: **The gate decides its landing.** Selecting the step a landing waits at shows the landing's moves, as the plan's node does. They are Approve, Send back and Discard…, each with its tip from the words above, and Discard… asks to be confirmed as End plan… does; the "About" is gone. End plan… is on the plan's node only, apart from the landing. Tests in `Salon.UI.Tests`.
>
> This is step SAL-PL-9d of the plan in docs/salon/plans/SAL-PL-9-page-observations.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Selecting the step a landing waits at now shows the landing's moves, as the plan's node does. I've ticked step `SAL-PL-9d`. The build passes, and all 3255 tests in `Salon.UI.Tests` passed. I didn't run the rest of the suite.  ## What changed - **One shared component:** `PlanCommands.razor` takes an optional `Step`. For a gate step it draws only the landing and the last answer. Both places use the plan's move state, so busy and the answer match. - **Landing buttons:** they are now Approve, Send back and Discard…, with your tips, also exposed to screen readers. "Approve again" takes Approve's tip. The "About" is gone. - **Discard…:** it asks to be confirmed, with focus on Cancel. A typed note or an open question is cleared if a different landing (another gate or commit) takes its place. - **End plan…:** it appears on the plan's node only, below a dividing line. Command names are unchanged. - **Gate step heading:** it just says "Landing", because the column already shows the step's title and text. - **Answer after the landing goes:** after Send back or Discard, the gate step keeps showing the answer. `PlanMoveState` now records which gate the last landing move was for.  ## A wording choice to check For a declined or finished plan that still has tasks under way, the button still reads **End plan…**. Its tip says "Ends every task of it still running.", the confirmation asks "End its tasks?", and the confirming button reads "End tasks". If "End plan…" reads wrong on a plan that has already ended, the label could change too.  ## The look check No mock scene has a waiting landing. I temporarily set step `e` of the `plans` scene to "at a gate", looked at both the plan's node and the gate step, then reverted it. Both looked right. The pictures don't show hover tips or the Discard confirmation; the tests cover the tip attributes and the confirmation, but not the actual focus move to Cancel. A permanent mock scene with a waiting landing may be worth adding, perhaps for step `f`'s landing or `g`'s look at the page.  No packages or project references were added. | 113621 | 4fc0d256 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Pass: the change does what step SAL-PL-9d asks. `PlanCommands.razor` gains a `Step` parameter. When it is set, the component draws only the landing that waits at that step: its note field, carried checks, the approved state with Approve again, and the answer. Approval, failed checks, change, Add budget and End plan… stay on the plan's node only. The gate step uses the plan's move state (`MovesOn(planNode)`). A note or an open Discard… question is cleared when the landing changes (repository, address, gate, commit), and each node gets its own component through `@key`. On the gate step the title and text are not repeated: the section's heading is just "Landing". - Pass: Approve, Send back and Discard… each carry the approved words in `data-tip`, and a hidden span linked by `aria-describedby` gives the same words to a screen reader, as the Desk's About button does. Approve again takes Approve's tip. The closed "About" is gone. Discard… opens an alertdialog with Discard and Cancel, puts focus on Cancel, and only confirming calls `RejectLandingAsync` with the note. - Pass: Decline… is now End plan…, with the approved tip and a confirmation that speaks of ending the plan. It is set apart from the landing by a top border in `salon.css`. For a declined or finished plan with tasks still under way, the tip becomes "Ends every task of it still running." and the confirmation "End its tasks?" / "End tasks", which stays true there. `DeclineAsync` and the commands keep their names, the change section keeps its own Approve and Reject, and Add budget is untouched. - Pass: the tests in `PlanColumnTests` cover every point the task asks for. They check the gate step's moves and each command they reach, the tips and their screen-reader text on both nodes, that Discard… and Cancel send nothing, that other steps and a gate with no landing show no moves, Approve again from the step, that busy and the answer are shared and outlast the landing, that a note is not carried to a new landing, and that End plan… is on the plan's node but not on the gate step. Older tests that pressed Reject or Decline… on a plan were updated. Their remaining matches are other controls (a task's gate, intervening banners, a plan's change). The build and the first tier of tests passed (6,435). The plan's tick of d matches what was built. - Minor, not blocking: on the gate step, `answered` shows the plan's last answer whenever a landing is shown there, not only after a landing move. So an Add budget answer from the plan's node also appears on the gate step. This is defensible because the move state is the plan's. - Not checked: I did not use `look` to view a mock scene in the browser. I did not run the process-tier tests; the change does not touch anything that starts git, salon or a server. | 30501 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,435 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 1, `look` 1, `plan_step` 1

## Files reported changed

- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/Components/PlanMoveState.cs`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
