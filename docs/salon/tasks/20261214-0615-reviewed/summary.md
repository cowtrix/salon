---
task: 20261214-0615-reviewed
address: SAL-TK-375
workflow: reviewed
steps: SAL-PL-30e
stopped: reviewed
started: 2026-12-13T19:16:07Z
ended: 2026-12-13T19:55:51Z
branch: sal/tk-375
base: 5f4e43dc36314b1b7d0f962a34e44e8af706f497
tokens: 828341
by-model: claude-opus-5-5=238866, claude-sonnet-5-5=350609
budget: 0
---

# Task 20261214-0615-reviewed

## Task

> Let the person answer a plan's choices on the page: do what the step's line says. Read the plan first, `docs/salon/plans/SAL-PL-30-gates-show-and-ask.md` ("Decided", including "Words on the page", and "The author's choices"). SAL-PL-30a to 30d and 30m are merged.
>
> Where the code stands:
> - Gate choices: the gate's record holds them (`PlanState.ChoicesOf`, `AnswerTo`, `GateChoice` in `src/Salon.Core/PlanRun.cs`). `PlanLandingView` (`src/Salon.Core/PlanView.cs`) carries quotations but no choices.
> - Choices asked away from a gate: `PlanView.AskedOfYou` holds only the letters of unanswered ones. The page also needs each asked choice's text, options, why, answer, whether it may still be changed, and the steps it holds, including answered ones that may still change. `PlanSchedule.Asked` and `BegunAfter`, and `PlanLandings.Asked`, say what is asked and what is fixed. `salon plan show` (`src/Salon.Cli/PlanCheck.cs`) already does this; the page and it must agree. `PlanView.Steps` leaves choices out, so a step's `after` may name a letter that is no node there.
> - Answer through `PlanLandings.Answer` (`src/Salon.Engine/PlanLandings.cs`), from a new move in `src/Salon.UI/IPlanMoves.cs`, `src/Salon.Host/PlanMoves.cs` and the mock.
> - `src/Salon.Host/FolderTaskFeed.cs` compares plan views field by field to tell a change. New fields must count there, or an answer does not redraw.
> - "Wherever the page shows that something waits on the person": nothing but `salon plan show` and the view's list shows an asked choice yet. Look at `WorldView.cs` (`WaitsOnHuman`, `AsksYou` for plans) and what counts or lists those nodes in `src/Salon.UI`.
>
> A choice of ticks (`Does:` lines, no options) is being given its answers by SAL-PL-30f, which may run beside you, and its boxes on the page are SAL-PL-30g. Here, show it without breaking; do not build its picking. Keep edits to files 30f also touches (`PlanRun.cs`, `PlanView.cs`, `PlanCheck.cs`, `PlanLandings.cs`) narrow.
>
> Done when the line's behaviour holds, with its scene additions, `docs/salon/manual/page.md` and tests; you have looked at the scene with `look`; and the build and tests pass.
>
> The step's line, as the user approved it: **The page offers the choices.** `PlanCommands.razor` draws each choice of a gate, and each choice that SAL-PL-30m asks, with the widgets of `QuestionWidgets.cs` and `ChooseView.razor`, with no way to withdraw a choice, and sends an answer through `IPlanMoves`, carried out by `src/Salon.Host/PlanMoves.cs` with the functions of SAL-PL-30d. An answered choice can be changed on the page for as long as `salon plan answer` allows: `ChooseView.razor` today offers its buttons only while a choice is open. A choice of a task stays as it is. Approve is disabled while a choice of the gate is unanswered, under a short label such as "2 choices to answer". A choice that SAL-PL-30m asks shows the steps it holds, and appears wherever the page shows that something waits on the person. Words follow "Words on the page" under "Decided". The scene `gate-asks` gains a choice with a recommended option, one without, and one asked away from the gate. `docs/salon/manual/page.md` says so. Tests answer on the page, change an answer, and check what the page then shows and offers. The step looks at the scene with `look`.
>
> This is step SAL-PL-30e of the plan in docs/salon/plans/SAL-PL-30-gates-show-and-ask.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built `SAL-PL-30e` and ticked it: a plan's choices can now be answered on the page. The build passes and the full test suite passes.  - **Answering:** a gate's choices are in its landing section, and choices asked away from a gate are on the plan with the steps they hold. You can answer by option or in words, change the answer while `salon plan answer` would allow it, and not withdraw it. A choice of a task works as before. - **Approve:** it is disabled while a gate's choice has no answer, and reads "1 choice to answer" or "2 choices to answer". - **Waiting on you:** a plan with an unanswered choice away from a gate is now marked, counted and listed as waiting on you. - **Ticks:** a choice of ticks shows its `Does:` lines and takes an answer in words. I did not build picking, which belongs to `SAL-PL-30g`. - **Scene and manual:** `gate-asks` has the three new choices, with an added step `f` that waits on the one away from the gate. `docs/salon/manual/page.md` describes all this.  I looked at the plan's view of `gate-asks` in light and dark, and answered one choice by option and another in words.  What I could not verify:  - I did not look at the gate step's own view in the browser. It draws the gate's choices with the same component. - No test calls the real host's new answer move in `PlanMoves.cs`. The function it calls is tested, and the page tests use stand-ins. - No test or scene draws a choice of ticks. | 279840 | dd857d9f |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - Blocking. No test covers how a real gate's choices reach the page. `LandingOf` in `src/Salon.Core/PlanView.cs` fills `PlanLandingView.Choices` from `state.ChoicesOf`, `AnswerTo` and `open`. Every test that shows a gate's choice (`PlanColumnTests`) builds the `PlanLandingView` and its answered successor by hand. If `LandingOf` left `Choices` out, or got `MayAnswer` wrong, all tests would still pass, while the real page showed no choices and offered Approve. The new engine test covers only the choice away from a gate (`PlanView.Choices`). Add a first-tier test on the simulated repository that reaches a gate with a choice (`PlanChoiceWaitTests` already has the `AtGate` text), reads `PlanView.Of(..., tip: ...)`, and checks three things: the choice is there unanswered, it carries its answer after one is given and may still be changed, and it can no longer be changed once the landing is approved and not merged. - Blocking. `PlanMoves.AnswerChoiceAsync` (`src/Salon.Host/PlanMoves.cs:105`) is the move the step asks for, and no test calls it; the author says so too. It has logic of its own: it turns `option` and `words` into the list that `PlanLandings.Answer` reads. `tests/Salon.Engine.Tests/PlanMovesTests.cs` already tests the other landing, change, budget and decline moves in the first tier on the simulated repository, so nothing stood in the way. Add a test there that answers by option, changes the answer to words, and is refused for a choice that is not asked. Also add the move to `Every(...)` in that file, which says every move is refused for an unlisted repository and for what is no plan. - Minor. `src/Salon.Core/WorldView.cs:292` lacks a space after `\|\|`: `plan.AskedOfYou.Count > 0 \|\|plan.Escalations.Any(...)`. - Minor. A refused answer can stay on show after it is out of date. `PlanChoiceList.SendAsync` returns the refusal, which `ChooseView` keeps in `_refusal`, and the list also passes it as `Refused`. After another move on the plan succeeds, `Refused` becomes null, but `Refused ?? _refusal` still shows the old text until that choice is answered again. Hold it in one place. - For information, not a fault: the rest holds. I built the project, and the selected tests pass (`PlanColumnTests`, `PlanChoiceWaitTests`, `PlanMovesTests`). In `gate-asks` I looked at the plan on the plane and in the list, and at the gate step `b`, in light and dark. I answered by option, changed an answer, and answered in words. Approve read "2 choices to answer", then "1 choice to answer", then was enabled. The plan's waiting mark and the sidebar count went once choice `e` was answered. By reading, when an answer may be changed agrees with `PlanLandings.Answer` and `salon plan show`, and `FolderTaskFeed.Same` compares the new fields. A task's choice is unchanged, because `CanChange` is off by default. - Not verified: I did not see a choice of ticks drawn, since no scene or test has one. From the code, it shows its `Does:` lines and takes words. I did not run the real server, and no test checks that `FolderTaskFeed` redraws after an answer. | 326754 |  |
| implement | 2 | claude-sonnet-5-5 | passed: `SAL-PL-30e` is built and ticked: you can now answer a plan's choices on the page. The four review points are fixed. The build passes, as do the affected tests (`PlanColumnTests`, `PlanChoiceWaitTests`, `PlanMovesTests`, `WorldViewTests` and `TextRulesTests`). I did not run the whole suite this time.  - **Answering:** a gate's choices are in its landing section. Choices asked away from a gate are on the plan, with the steps they hold. You can answer by option or in words, and change the answer while `salon plan answer` would allow it, but not withdraw it. A choice of a task works as before. - **Approve:** it is disabled while a gate's choice has no answer, and reads "1 choice to answer" or "2 choices to answer". - **Waiting on you:** a plan with an unanswered choice away from a gate is now marked, counted and listed as waiting on you. - **Ticks:** a choice of ticks shows its `Does:` lines and takes an answer in words. Picking belongs to `SAL-PL-30g`, so I did not build it. - **Scene and manual:** `gate-asks` has the three new choices, plus a step `f` that waits on the one away from the gate. `docs/salon/manual/page.md` describes all this.  Changes since the review:  - **Gate choices test:** a new test covers how a real gate's choices reach the page. The choice is unanswered, then carries an answer that can still change, then is fixed once the landing is approved but not merged. - **Host move test:** a new test answers by option, changes the answer to words, and is refused for a choice that is not yet asked. The move is also in the "every move is refused" test. - **Stale refusal:** a refused answer is now held in one place, so it goes once another move on the plan succeeds. No test covers that clearing. - **Spacing:** the missing space in `WorldView.cs` is added.  Not verified:  - I did not look at the page again after these fixes. In the last attempt I looked at the plan's view of `gate-asks`, and the reviewer also looked at gate step `b`. - No test or scene draws a choice of ticks. - I did not run the real server, and no test checks that the page redraws after an answer (`FolderTaskFeed`). | 70769 | 5bf2c1a5 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - All four findings of attempt 1 are mended. (1) `PlanChoiceWaitTests` now reaches a real gate on the simulated repository and checks that `PlanView.Of` gives the choice unanswered, then answered and changeable, then fixed once the landing is approved and not merged. (2) `PlanMovesTests` covers `PlanMoves.AnswerChoiceAsync` by option, then changed to words, and refused for a choice not yet asked; the move is also in `Every(...)`. (3) The spacing in `src/Salon.Core/WorldView.cs` is fixed. (4) `ChooseView` shows only what `Refused()` gives where its sender holds the refusal, so by reading, a stale refusal goes after the next move. No test covers that clearing, as the author says. - No blocking fault found in the whole change. By reading, when an answer may be given or changed agrees with `PlanLandings.Answer` and `salon plan show`, and `FolderTaskFeed.Same` compares the new choices, both at a gate and away from one. A task's choice keeps its behaviour, because `CanChange` is off by default. The tick of SAL-PL-30e matches what is built. - Checked by running: the build passes, and so do `PlanColumnTests`, `PlanChoiceWaitTests`, `PlanMovesTests` and `WorldViewTests`. In `gate-asks`, in the list view, I answered all three choices and changed one. The disabled button read "2 choices to answer" at first, and Approve was enabled once both gate choices were answered. The plan's "Waiting on you" mark went and the sidebar count fell from 2 to 1. - Minor, not blocking: `docs/salon/concepts/SAL-CN-7-plan.md:60` and `docs/salon/design.md:275` still name only `salon plan answer` as the way to answer a choice. They could now say that the page does it too. The step asked only for `docs/salon/manual/page.md`, which says so. - Not verified: no scene or test draws a choice of ticks; from the code it shows its `Does:` lines and takes an answer in words. I did not run the real server, and no test checks that the page redraws through `FolderTaskFeed` after an answer. | 150978 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `30799FE711FB4A56`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,166 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,168 tests passed

## Tool calls

- implement attempt 1: `build` 3, `look` 4, `test` 6, `report` 2, `plan_step` 1, 2 refused
- review attempt 1: `build` 1, `look` 3, `test` 1, 1 refused
- implement attempt 2: `build` 1, `test` 1
- review attempt 2: `build` 1, `test` 1, `look` 1, 1 refused

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `look` refused 2 times: "The height is a whole number from 240 to 2160."
- refused: review attempt 1: `look` refused once: "The height is a whole number from 240 to 2160."
- waited: 6 min in all to start or for the machine's resources
- refused: review attempt 2: `look` refused once: "The height is a whole number from 240 to 2160."
- review finding: review attempt 2: passed with findings: "- All four findings of attempt 1 are mended. (1) `PlanChoiceWaitTests` now reaches a real gate on the simulated repository and checks that `PlanView.Of` gives the choice unanswered, then answered and changeable, then fixed once the landing is approved and not merged. (2) `PlanMovesTests` covers `PlanMoves.AnswerChoiceAsync` by option, then changed to words, and refused for a choice not yet asked; the move is also in `Every(...)`. (3) The spacing in `src/Salon.Core/WorldView.cs` is fixed. (4) `ChooseView` shows only what `Refused()` gives where its sender holds the refusal, so by reading, a stale refusal goes after the next move. No test covers that clearing, as the author says. - No blocking fault found in the whole change. By reading, when an answer may be given or changed agrees with `PlanLandings.Answer` and `salon plan show`, and `FolderTaskFeed.Same` compares the new choices, both at a gate and away from one. A task's choice keeps its behaviour, because `CanChange` is off by default. The tick of SAL-PL-30e matches what is built. - Checked by running: the build passes, and so do `PlanColumnTests`, `PlanChoiceWaitTests`, `PlanMovesTests` and `WorldViewTests`. In `gate-asks`, in the list view, I answered all three choices and changed one. The disabled button read "2 choices to answer" at first, and Approve was enabled once both gate choices were answered. The plan's "Waiting on you" mark went and the sidebar count fell from 2 to 1. - Minor, not blocking: `docs/salon/concepts/SAL-CN-7-plan.md:60` and `docs/salon/design.md:275` still name only `salon plan answer` as the way to answer a choice. They could now say that the page does it too. The step asked only for `docs/salon/manual/page.md`, which says so. - Not verified: no scene or test draws a choice of ticks; from the code it shows its `Does:` lines and takes an answer in words. I did not run the real server, and no test checks that the page redraws through `FolderTaskFeed` after an answer."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Core/WorldView.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Host/PlanMoves.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/PlanChoiceList.razor`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/Components/PlanMoveState.cs`
- `src/Salon.UI/IPlanMoves.cs`
- `src/Salon.UI/QuestionWidgets.cs`
- `src/Salon.UI/World/Widgets/ChooseView.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/PlanChoiceWaitTests.cs`
- `tests/Salon.Engine.Tests/PlanMovesTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
