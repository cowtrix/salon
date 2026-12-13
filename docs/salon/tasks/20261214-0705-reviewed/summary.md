---
task: 20261214-0705-reviewed
address: SAL-TK-377
workflow: reviewed
steps: SAL-PL-30g
stopped: reviewed
started: 2026-12-13T20:05:17Z
ended: 2026-12-13T20:28:29Z
branch: sal/tk-377
base: ea4167e265e39dcc78d40da065bb386fc2453883
tokens: 426606
by-model: claude-opus-5-5=112575, claude-sonnet-5-5=201456
budget: 0
---

# Task 20261214-0705-reviewed

## Task

> Let the page pick several ticks at once: do what the step's line says. Read the plan first, `docs/salon/plans/SAL-PL-30-gates-show-and-ask.md` ("Decided", including "Words on the page"). SAL-PL-30e (the page offers choices) and SAL-PL-30f (choices of ticks) are merged; build on them.
>
> Where the code stands:
> - `src/Salon.UI/Components/PlanChoiceList.razor` draws a plan's choices with `ChooseView.razor` (`src/Salon.UI/World/Widgets`), through `QuestionWidgets.Of(PlanChoiceView, ...)` in `src/Salon.UI/QuestionWidgets.cs`. A choice of ticks has no options there; its raw `Does:` lines are printed, which the boxes should replace. `ChooseView` also draws tasks' choices, which stay as they are.
> - What a box offers is `GateChoice.Ticks` (`PlanTick` in `src/Salon.Core/PlanTicks.cs`: `Letter`, `Name`, `Line`, `LastOpen`; `Line` is empty where the step was not found). The sent set is `ChoiceAnswered.Picked`; an empty list is "none", null is no pick.
> - Ticks are filled in when a gate records its choices, and in `PlanLandings` when an answer is given. `PlanView.Asked` builds a choice asked away from a gate with `GateChoice.Of` alone, so it has no `Ticks` and would draw no box. The page needs them there too (see `src/Salon.Engine/OtherPlansTicks.cs`, which quotes them), and `PlanChoiceView.Same` must notice a change in what is drawn.
> - An answer goes through `IPlanMoves.AnswerChoiceAsync(..., option, words)` to `PlanLandings.Answer`, where `PickedOf` reads letters (apart or comma separated) or `none`, and takes what follows as words. Words typed on the page must not be read as picks, and must not lose the boxes picked.
> - `MayAnswer` already says whether an answer may still be changed.
>
> Done when the line's behaviour holds, with the seven-option choice in the scene `gate-asks` (`src/Salon.Mock`), `docs/salon/manual/page.md` and a test that picks two boxes and checks the answer the page sends; you have looked at the scene with `look`; and the build and tests pass.
>
> The step's line, as the user approved it: **The page ticks several at once.** The choice that SAL-PL-30f defines is drawn by `ChooseView.razor` with a box for each option and one button that sends the set, an empty set being an answer. A set already sent can be changed until the gate is decided. Words follow "Words on the page" under "Decided". The scene `gate-asks` gains such a choice with seven options. `docs/salon/manual/page.md` says so. A test picks two boxes and checks the answer the page sends. The step looks at the scene with `look`.
>
> This is step SAL-PL-30g of the plan in docs/salon/plans/SAL-PL-30-gates-show-and-ask.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The page now draws a choice of ticks with a box for each step it offers and one button that sends the set (`SAL-PL-30g`, ticked in the plan). Sending with no box ticked is an answer ("Send none"), and a sent set can be changed until the gate is decided. The build passed and the tests I selected passed.  - **Where it shows:** the boxes replace the raw `Does:` lines. This works for choices at a gate and for plan choices asked away from one, which until now carried no ticks. Tasks' choices look as before. - **Notes:** a note sent with the boxes is kept apart and is never read as picks. - **Added beyond the step line:** a step already ticked is tagged "Ticked". The only unticked step left in a file is tagged "Last open step", with a tip saying it stays where it is. A step that isn't found says "Not found". - **Scene, manual and tests:** `gate-asks` has the seven-option choice, and `docs/salon/manual/page.md` describes the boxes. One test picks two boxes and checks the answer the page sends, then changes it to none. Two more cover notes and choices asked away from a gate.  I looked at `gate-asks` in the light theme at 1440 wide. I ticked a box and sent it: the choice showed "Answered", the box stayed ticked and Send was disabled. I looked again after a last change to how file names are shown, without repeating the send. I did not look at the dark theme or a narrow window. I ran selected test classes only, not the whole suite. | 201456 | 10e000c8 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No blocking finding. SAL-PL-30g is built whole and rightly ticked: a box for each step, one button that sends the set, an empty set sent as `none`, and a sent set that can be changed while `MayAnswer` holds. The raw `Does:` lines are gone and tasks' choices are drawn as before. - Checked by running: the build passed, and so did the selected tests (PlanColumnTests, PlanMovesTests, PlanTickFeedTests and others). In `gate-asks` I ticked two boxes and sent them in the dark theme: the choice showed Answered, the boxes stayed ticked and Send was disabled. In the light theme I sent none, then ticked a box on the answered choice and opened its note. - Checked by reading: `PlanLandings.Answer` takes the page's note through `apart`, after the picks are read, so a note such as `a` is never a pick. `PlanLandings.WithTicks` quotes ticks for choices away from a gate, and `PlanChoiceView.Same` compares ticks and picks. The three new tests would each fail without the change. - Minor, not blocking: `ChooseView.razor` draws the whole of `PlanTick.Line`, which `Plans.StepAsWritten` joins from the step's line and all the indented lines beneath it. For steps as long as this repository's own, each box would carry a long unfolded paragraph. The scene has only short lines, so it does not show this. Folding a long line, as gate quotations are, would help. - Minor, not blocking: in `ChooseView.razor` `_picked` is reset only when the answer changes. If an unanswered choice's `Does:` lines change while the page is open, boxes already ticked stay ticked by letter and may then stand for other steps. This is from reading the code; I did not reproduce it. - Not verified: the tick choice at a narrow width. At 600 wide the picture ended above it, and my attempts to scroll to it failed. I also did not send a note through the browser, or run the process tier. | 225150 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `30799FE711FB4A56`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,177 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 2, `look` 3, `plan_step` 1, 1 refused
- review attempt 1: `build` 1, `look` 6, `test` 1, 1 refused

## Session compressions

- implement attempt 1: 1

## Budget

- stopped at the budget of plan SAL-PL-30: 7643310 of 7500000 weighted tokens

## What the human did

- had the task go on after it stopped at the repository's limit or its plan's budget

## Friction

- refused: implement attempt 1: `look` refused once: "The height is a whole number from 240 to 2160."
- stopped: stopped at the budget of plan SAL-PL-30
- waited: the budget stop stood 7 min until it was acted on
- refused: review attempt 1: `look` refused once: "The height is a whole number from 240 to 2160."
- review finding: review attempt 1: passed with findings: "- No blocking finding. SAL-PL-30g is built whole and rightly ticked: a box for each step, one button that sends the set, an empty set sent as `none`, and a sent set that can be changed while `MayAnswer` holds. The raw `Does:` lines are gone and tasks' choices are drawn as before. - Checked by running: the build passed, and so did the selected tests (PlanColumnTests, PlanMovesTests, PlanTickFeedTests and others). In `gate-asks` I ticked two boxes and sent them in the dark theme: the choice showed Answered, the boxes stayed ticked and Send was disabled. In the light theme I sent none, then ticked a box on the answered choice and opened its note. - Checked by reading: `PlanLandings.Answer` takes the page's note through `apart`, after the picks are read, so a note such as `a` is never a pick. `PlanLandings.WithTicks` quotes ticks for choices away from a gate, and `PlanChoiceView.Same` compares ticks and picks. The three new tests would each fail without the change. - Minor, not blocking: `ChooseView.razor` draws the whole of `PlanTick.Line`, which `Plans.StepAsWritten` joins from the step's line and all the indented lines beneath it. For steps as long as this repository's own, each box would carry a long unfolded paragraph. The scene has only short lines, so it does not show this. Folding a long line, as gate quotations are, would help. - Minor, not blocking: in `ChooseView.razor` `_picked` is reset only when the answer changes. If an unanswered choice's `Does:` lines change while the page is open, boxes already ticked stay ticked by letter and may then stand for other steps. This is from reading the code; I did not reproduce it. - Not verified: the tick choice at a narrow width. At 600 wide the picture ended above it, and my attempts to scroll to it failed. I also did not send a note through the browser, or run the process tier."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Engine/PlanLandings.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Host/PlanMoves.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/PlanChoiceList.razor`
- `src/Salon.UI/IWorldFeed.cs`
- `src/Salon.UI/QuestionWidgets.cs`
- `src/Salon.UI/World/Widgets/ChooseView.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/PlanMovesTests.cs`
- `tests/Salon.Host.Tests/PlanTickFeedTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
