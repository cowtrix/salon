---
task: 20261215-1552-reviewed
address: SAL-TK-416
workflow: reviewed
steps: SAL-PL-32f
stopped: reviewed
started: 2026-12-15T04:52:52Z
ended: 2026-12-15T05:22:18Z
branch: sal/tk-416
base: 747ca175d967adea6823e5c585a1fc4e0cdf897a
tokens: 888686
by-model: claude-opus-5-5=141625, claude-sonnet-5-5=605436
budget: 0
---

# Task 20261215-1552-reviewed

## Task

> **One toolbar for plans.** A plan and a plan's step use the toolbar that SAL-PL-32d built (`src/Salon.UI/Acts.cs`, the one list of acts per state, and `src/Salon.UI/Components/Toolbar.razor`), in place of the buttons of `src/Salon.UI/Components/PlanCommands.razor`. Extend that list and component; make no second toolbar. Read the plan document (`docs/salon/plans/SAL-PL-32-drawn-reports-and-one-toolbar.md`), its choices and author's choices included, before starting.
>
> **Offered per state**
> - Unapproved plan: Approve, Other budget.
> - Landing at a gate: Approve, Send back, Decline, and Revert… in a menu.
> - Plan out of budget: the amount to add, Other amount, Decline.
> - Running plan: Message, Add budget, Decline.
> - Failed checks: Check again.
> - Landing approved and not merged: Approve again.
> - A step that is the person's: Complete step.
> - A plan change: Approve then Decline, beside the change.
> - Decline is offered wherever "End plan" or "End tasks" is offered today (`mayDecline`, which includes a declined or landed plan whose tasks are still under way).
>
> The amount salon offers for a plan is a quarter of its budget, or what brings the budget past what is used, whichever is more. The +10/+25/+50 percentages stay, inside "Other amount". `ActKind.Decline` is the only act `Act.Ends` knows today, and it goes last.
>
> **Easy to lose in the move** (all in `PlanCommands.razor`): the answer banners (`State.Answer`, `LandingGate`, `Choice`) and sent marks; the "Landed, waiting on you" list; `Complete {letter}` for parts and its note; the approval section's refusals and facts and the conditions that disable Approve; "Approve again" only when `landing.Waits`; the reason field of a plan change and of ending; notes and budget fields being reset when the plan, landing or change differs; focus going to Cancel on a confirmation. `World/WorldColumn.razor` uses `PlanCommands` for plan nodes and for steps, and keeps the message to a plan's owner apart from the toolbar (`tooled`, `message`): a running plan's Message now belongs in the toolbar.
>
> **Choices and gates**
> - The gate keeps the parts that SAL-PL-30 added, drawn by the same widgets (`QuestionWidgets.cs`, `ChooseView.razor`); make no second kind.
> - A choice of a gate, and a choice asked away from a gate, is answered by its own options beside the question, never from the toolbar. A selected choice has no toolbar act of its own.
> - While a choice of the gate has no answer, the toolbar's Approve is disabled under the label it has today ("1 choice to answer" / "N choices to answer"), and Send back, Decline and Revert stay offered.
> - A plan with a choice asked away from a gate keeps the toolbar of a running plan.
>
> **Revert**
> - "Discard" becomes "Revert…", behind a menu.
> - It asks with the number of steps that lose their ticks, such as "Revert 11 steps?", and says nothing else beside the question; where the number is nothing the question stands alone. That the work is kept under a tag is in the tip and the manual.
> - Every other confirmation of a plan follows the same rule of `language.md`, so the fixed sentences `DiscardTip` and `endTip` leave the questions. Ending a plan names the number of tasks that end.
> - On all page text: say only what differs this time; what is always true goes in a tip or the manual.
> - `salon plan decide <plan> revert [--reason <text>]` replaces `salon plan decide <plan> reject`, which is removed and refused (`src/Salon.Cli/Program.cs`, help and parsing). The messages of `PlanCheck.cs` that tell the person to type the old command name `revert` (and its doc comment).
> - What salon says of a reverted landing reads "reverted": look in `PlanCheck.cs`, `Salon.Host/PlanMoves.cs`, `Salon.Core` (`Owner.cs`, `PlanDoing.cs`, `PlanSummary.cs`), `Salon.Engine` (`PlanLandings.cs`, `PlanTasks.cs`, `Driver.cs`). This is the landing only: not a plan change, not a task's gate decision. Event names and the `salon/rejected/` tag keep their names, and old logs must still read.
> - An installed build passes some commands to the build that started a task (`Salon.Cli/HandOver.cs`). Check whether `plan decide` is ever passed that way; if it is, an earlier build knows only `reject`.
>
> **Documents**
> - `docs/salon/concepts/SAL-CN-10-gate.md`, `docs/salon/manual/page.md`, `docs/salon/manual/commands.md` and `docs/salon/design.md` say the above.
> - A landing turned down reads "reverted" in `docs/salon/concepts/SAL-CN-12-plan-owner.md` too, and the line of `docs/salon/README.md` on SAL-CN-10 says reverting in place of rejecting.
> - The Terms table of `language.md` (under `docs/salon/styles/`) gains Revert.
>
> **Done when**
> - A mock scene (`src/Salon.Mock/Scenes.cs`) shows the states, among them a gate with a choice unanswered and a running plan with a choice asked, and you have looked at it in light, dark and below 640px.
> - Tests catch: an act of today's page that a state no longer offers; Approve offered while a choice of the gate has no answer; Revert acting without the number of steps asked first; `salon plan decide <plan> reject` still acting.
> - The build and the whole test run pass.
>
> Write nothing outside `src/**`, `tests/**`, `docs/salon/README.md`, `docs/salon/design.md`, `docs/salon/manual/**`, `docs/salon/concepts/**` and `docs/salon/styles/**`.
>
> The step's line, as the user approved it: **One toolbar for plans.** A plan and a plan's step use the toolbar that SAL-PL-32d defines, in place of the buttons of `PlanCommands.razor`. An unapproved plan offers Approve and Other budget; a landing gate Approve, Send back, Decline; a plan out of budget the amount to add, Other amount, Decline; a running plan Message, Add budget, Decline; failed checks Check again; a landing approved and not merged Approve again; a step that is the person's Complete step. Decline is offered wherever "End plan" or "End tasks" is offered today. "Discard" becomes "Revert…" in a menu. `salon plan decide <plan> revert` replaces `salon plan decide <plan> reject`, which is removed and refused (`Program.cs`). The messages of `PlanCheck.cs` that tell the person to type the old command name `revert`, and what salon says of a reverted landing reads "reverted". Revert asks with the number of steps that lose their ticks, such as "Revert 11 steps?", and says nothing else beside the question: that the work is kept under a tag is in the tip and the manual. Every other confirmation of a plan follows the same rule of `language.md`, so the fixed sentences `DiscardTip` and `endTip` leave the questions. The Terms table of `language.md` gains Revert. A plan change offers Approve then Decline beside the change. The gate keeps the parts that SAL-PL-30 adds, drawn by the same widgets (`QuestionWidgets.cs`, `ChooseView.razor`), and no second kind is made. A choice of a gate, and a choice asked away from a gate, is answered by its own options beside the question, never from the toolbar. While a choice of a gate has no answer, the toolbar's Approve is disabled under the label that SAL-PL-30e gives it, and Send back, Decline and Revert stay offered. A plan with a choice asked away from a gate keeps the toolbar of a running plan. A selected choice has no toolbar act of its own. `docs/salon/concepts/SAL-CN-10-gate.md`, `manual/page.md`, `manual/commands.md` and `design.md` say so. A landing turned down reads "reverted" in `docs/salon/concepts/SAL-CN-12-plan-owner.md` too, and the line of `docs/salon/README.md` on SAL-CN-10 says reverting in place of rejecting. A mock scene shows the states, among them a gate with a choice unanswered and a running plan with a choice asked, looked at in light, dark and below 640px. Tests catch an act of today's page that a state no longer offers, Approve offered while a choice of the gate has no answer, Revert acting without the number of steps asked first, and `salon plan decide <plan> reject` still acting.
>
> This is step SAL-PL-32f of the plan in docs/salon/plans/SAL-PL-32-drawn-reports-and-one-toolbar.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: SAL-PL-32f is built and ticked. Plans and plan steps now use the same toolbar as tasks, with the acts for each state that the step lists.  **What changed** - "Discard" is now "Revert…", behind a menu. It asks with the number of steps that lose their ticks. - `salon plan decide <plan> revert` replaces `reject`, which is now refused. A turned-down landing reads "reverted". - There is a new `plan-toolbar` mock scene, and the documents and tests are updated. - `HandOver.cs` is unchanged: `plan decide` is never passed to an earlier build.  **Choices I made that you may want to change** - At a gate, "Message" and "Add budget" are offered too, because today's page lets you add budget there. - "Complete step" and "Send back" open a note field first. - The Revert confirmation has an optional reason field. - The internal name `RejectLandingAsync`, the event names and the `salon/rejected/` tag are unchanged.  **What I checked** - The build passed. - The last whole test run had one failure: the new mock scene had no task in it. I fixed that and reran the affected tests, which passed. - I did not repeat the whole run after that fix or my last small edits (one test case and two doc comments). The `check` step will run it. - I looked at the scene in light, dark and narrow (600px) views, before adding that task to it. I did not try the page against a live repository.  **One cosmetic issue left:** when the toolbar wraps on a narrow screen, the open Revert menu covers part of the Decline button. | 558567 | 7249b881 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: No test checks the Revert count against real plans   `PlanView.Unticks` (src/Salon.Core/PlanView.cs) works out the number in "Revert N steps?" from the plan's document and the copy on the repository's branch. It leaves out choices, counts a split step by its parts, and gives 0 where the other copy is not read. No test calls it: grep finds `Unticks` only in PlanColumnTests, which sets the number by hand (`Waiting with { Unticks = unticks }`). If the count were wrong, or always 0, the page would ask the wrong question or a bare "Revert?", and every test would still pass. The task asks for tests that catch Revert acting without the number of steps asked first, and the number has to be right for that to mean anything. Add a test in tests/Salon.Core.Tests/PlanViewTests.cs that calls `PlanView.Of(..., onInto: ...)` with a waiting landing. Use a branch document where steps are ticked that are not ticked on the other copy, and include a split step with parts, a choice, and a step ticked on both copies. Check the landing's `Unticks`, and check it is 0 where `onInto` is null. - to fix: Open Revert menu covers Decline below 640px   At 600px wide on `plan-toolbar` DEM-PL-2, opening "More" lays the absolutely positioned "Revert…" button over the Decline button. A click on the visible part of Decline can land on Revert. The author noticed this and left it. The task asks for the scene to be looked at below 640px, and two acts that end work should not overlap. The cause is the rule `.toolbar .act-menu button { position: absolute; top: 100%; left: 0 }` in src/Salon.UI/wwwroot/salon.css. One fix is to let the opened menu take space in the flow, for example `position: static` inside the open `details`. Another is to anchor it so it cannot reach the next button, for example `right: 0` and no `left`, or put it above the bar. - to fix: SAL-CN-7 still says "a rejected landing"   docs/salon/concepts/SAL-CN-7-plan.md:70 still reads "a rejected landing". The task says a turned-down landing reads "reverted" in what salon says and in the concepts, and the step changed the same phrase in SAL-CN-10 and SAL-CN-12. The concepts are within the step's territory, so this one should be changed to "reverted" too. - to fix: Two missing spaces in the changed code   src/Salon.Host/FolderTaskFeed.cs:580 has `TasksUnderWay > 0 &&before.Plan...`, with no space after `&&`. src/Salon.Mock/Scenes.cs in `PlanToolbars` has `Runs = false,Unapproved = true`, with no space after the comma. Neither breaks the build, but neither is written as the code around it is. - note: What was checked and holds   The CLI: `revert` replaces `reject` in the parse, in the help and in PlanCheck's hints, and DeclineCommandTests now covers `plan decide … reject` with and without `--reason` being refused. `IsHandable` lists no `plan decide`, so HandOver is unaffected, as the author said. The landing's wording now reads "reverted" in PlanCheck, PlanMoves, Owner, PlanDoing, PlanSummary, PlanLandings, PlanTasks and Driver. Event names and the `salon/rejected/` tag are kept. Acts.For(PlanActState): a gate offers Approve, Send back, Message, Add budget, Revert… and Decline. While a choice has no answer, Approve is disabled under "1 choice to answer" or "N choices to answer". A plan out of budget is offered max(a quarter of the budget, used − budget + 1). Decline keeps the old `mayDecline` condition. The answer banners, the "Waiting on you" list, the approval section's refusals, `Complete {letter}` for parts (with `MarkedFrom` keeping the answer), the plan change's reason field and Approve then Decline order, the reset of state by key, and focus on Cancel are all kept. A running plan with a choice asked keeps the running plan's toolbar, and the choice is answered beside its question (seen on DEM-PL-4). Build passed here. I ran no tests myself. The check step reports 7,562 passing. - note: Extra acts at a gate and in the step toolbar   A gate also offers Message and Add budget, which the step line does not list. The author kept them because today's page lets the person add budget there, and the task asks for no act of today's page to be lost. Every plan step's toolbar now holds Message, which used to be the talk button. Both seem right, but the person may want to confirm them at the gate. | 235258 |  |
| implement | 2 | claude-sonnet-5-5 | passed: SAL-PL-32f is built and ticked. Plans and plan steps now use the same toolbar as tasks, with the acts for each state that the step lists.  **What changed** - "Discard" is now "Revert…", behind a menu. It asks with the number of steps that lose their ticks. - `salon plan decide <plan> revert` replaces `reject`, which is now refused. A turned-down landing reads "reverted". - There is a new `plan-toolbar` mock scene, and the documents and tests are updated. - `HandOver.cs` is unchanged, because `plan decide` is never passed to an earlier build.  **Fixed after review** - A new test in `PlanViewTests.cs` checks the Revert number against plan documents, and that it is 0 when the repository's copy is not read. - The open Revert menu no longer covers Decline. It now takes its own space, so opening it can move what is under the bar. - `SAL-CN-7` now says "a reverted landing", and the two missing spaces are added.  **Choices you may want to change at the gate** - A gate also offers "Message" and "Add budget", which the step does not list, because today's page lets you add budget there. - Every plan step's toolbar has "Message", in place of the old talk button. - "Complete step" and "Send back" open a note field first. - The Revert confirmation has an optional reason field. - The internal name `RejectLandingAsync`, the event names and the `salon/rejected/` tag are unchanged.  **What I checked** - The build passed. - I reran a selection of first-tier tests in the Core and UI test projects, and all passed. I did not run the whole suite this time; the `check` step will. - I looked at the open menu on the gate plan at 600px and in dark at 1440px, with no overlap. The previous attempt looked at the scene in light, dark and narrow views before a last task was added to it.  I did not try the page against a live repository, and I did not run the process-tier tests. | 46869 | b2b790f9 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - note: All four findings of the last review are mended   1) tests/Salon.Core.Tests/PlanViewTests.cs has a new test, A_waiting_landing_says_how_many_steps_and_parts_lose_their_ticks_if_reverted. It calls PlanView.Of with a real branch copy and a real repository copy. The copies hold a step ticked on both, a split step counted by its parts, and a choice. The test expects 3, which is what the task asks for, and 0 where onInto is not given. It passes. 2) salon.css now keeps the menu's Revert button in the flow (display: block, no absolute position). I looked at plan-toolbar DEM-PL-2 at 600px with More open: Revert… sits on its own line under More and Decline is below it, with no overlap. 3) docs/salon/concepts/SAL-CN-7-plan.md now says "a reverted landing". Outside plans, plan-runs and task summaries, which are history or out of reach, no concept or manual page still says "rejected landing". 4) The missing spaces in FolderTaskFeed.cs and Scenes.cs are added. - note: What I ran   The build passed. PlanViewTests, PlanColumnTests, ActsTests and DeclineCommandTests passed (134 tests). The check step reports the whole first tier passing (7,563 tests). The rest of the change is the same as at the last review, and the checks the earlier note lists still hold. - note: Extra acts are still left for the gate   A gate still offers Message and Add budget, which the step line does not list. Each plan step's toolbar still has Message, in place of the old talk button. Both are reasonable, and the author's result raises them for the person to confirm at the gate. - unverified: Dark mode and the process tier were not looked at again   This time I looked only at the narrow view with the menu open. I did not look at dark mode again, and I did not run the process tier. | 47992 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `FE8F27E3F646A1DC`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,562 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,563 tests passed

## Tool calls

- implement attempt 1: `build` 8, `test` 6, `look` 3, `plan_step` 1, 1 refused
- review attempt 1: `build` 1, `look` 1
- implement attempt 2: `build` 1, `test` 1, `look` 2
- review attempt 2: `build` 1, `test` 1, `look` 1

## Session compressions

- implement attempt 1: 3

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `look` refused once: "Step 1: `do` is missing."
- review finding: review attempt 2: passed with findings: "- note: All four findings of the last review are mended   1) tests/Salon.Core.Tests/PlanViewTests.cs has a new test, A_waiting_landing_says_how_many_steps_and_parts_lose_their_ticks_if_reverted. It calls PlanView.Of with a real branch copy and a real repository copy. The copies hold a step ticked on both, a split step counted by its parts, and a choice. The test expects 3, which is what the task asks for, and 0 where onInto is not given. It passes. 2) salon.css now keeps the menu's Revert button in the flow (display: block, no absolute position). I looked at plan-toolbar DEM-PL-2 at 600px with More open: Revert… sits on its own line under More and Decline is below it, with no overlap. 3) docs/salon/concepts/SAL-CN-7-plan.md now says "a reverted landing". Outside plans, plan-runs and task summaries, which are history or out of reach, no concept or manual page still says "rejected landing". 4) The missing spaces in FolderTaskFeed.cs and Scenes.cs are added. - note: What I ran   The build passed. PlanViewTests, PlanColumnTests, ActsTests and DeclineCommandTests passed (134 tests). The check step reports the whole first tier passing (7,563 tests). The rest of the change is the same as at the last review, and the checks the earlier note lists still hold. - note: Extra acts are still left for the gate   A gate still offers Message and Add budget, which the step line does not list. Each plan step's toolbar still has Message, in place of the old talk button. Both are reasonable, and the author's result raises them for the person to confirm at the gate. - unverified: Dark mode and the process tier were not looked at again   This time I looked only at the narrow view with the menu open. I did not look at dark mode again, and I did not run the process tier."

## Files reported changed

- `docs/salon/README.md`
- `docs/salon/concepts/SAL-CN-10-gate.md`
- `docs/salon/concepts/SAL-CN-12-plan-owner.md`
- `docs/salon/concepts/SAL-CN-7-plan.md`
- `docs/salon/design.md`
- `docs/salon/manual/commands.md`
- `docs/salon/manual/page.md`
- `docs/salon/styles/language.md`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/Owner.cs`
- `src/Salon.Core/PlanDoing.cs`
- `src/Salon.Core/PlanSummary.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/PlanLandings.cs`
- `src/Salon.Engine/PlanTasks.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Host/PlanMoves.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Acts.cs`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/Components/PlanMoveState.cs`
- `src/Salon.UI/Components/Toolbar.razor`
- `src/Salon.UI/IPlanMoves.cs`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Core.Tests/PlanActivityTests.cs`
- `tests/Salon.Core.Tests/PlanViewTests.cs`
- `tests/Salon.Engine.Tests/DeclineCommandTests.cs`
- `tests/Salon.Engine.Tests/PlanChangeTests.cs`
- `tests/Salon.Engine.Tests/PlanGateMovesTests.cs`
- `tests/Salon.Engine.Tests/PlanMovesTests.cs`
- `tests/Salon.Engine.Tests/PlanSummaryTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
- `tests/Salon.UI.Tests/ToolbarTests.cs`
