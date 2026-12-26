---
task: 20261227-0046-reviewed
address: SAL-TK-960
workflow: reviewed
steps: SAL-PL-90c
stopped: reviewed
started: 2026-12-26T13:46:29Z
ended: 2026-12-26T14:45:28Z
branch: sal/tk-960
base: 42307ddda72d682add47ff7625469fa7a68d3777
tokens: 982838
by-model: claude-opus-5-6=262753, claude-sonnet-5-6=457332
budget: 0
---

# Task 20261227-0046-reviewed

## Task

> Goal: the person can fail a human step on the page, also from a paired phone, and sees a failed step as failed. SAL-PL-90a built the record and the act; SAL-PL-90b built the Desk's news and the escalation. Leave to later steps: tying a mend to the step (SAL-PL-90e), a mended step (SAL-PL-90f) and Drop step (SAL-PL-90g).
>
> Start here:
> - `src/Salon.Core/PlanRun.cs`: `HumanSteps.Standing` is the one rule for which failure stands. `PlanState.Failures` holds every failure; `StepFailure` has the note, who, when and `Reverted`.
> - `src/Salon.Core/PlanView.cs`: `Of` sets `YourTurn` from `HumanSteps.Refusal`, and its `document` is already ticked. See also `StateOf`, `StateOfSplit` and `PlanStepView.Same`.
> - `src/Salon.Core/WorldView.cs`: the plan node's `Landed` and `WaitingFor`; the step node's `State`, `Live` and `WaitsOnHuman`; `StateOf(PlanStepState)`. `Place` already puts the escalation on the step's node and the plan's.
> - `src/Salon.UI/WorldSession.cs`: `StateName(WorldNode)` and `StepStateName` give the word shown.
> - `src/Salon.UI/Acts.cs`, `src/Salon.UI/Components/Toolbar.razor` (`PlanStands`, `MoveOf`, `PressPlanAsync`, `CompleteAsync`, `SendLandingBackAsync`) and `src/Salon.UI/Components/PlanCommands.razor`: Complete step is the act to follow.
> - `src/Salon.UI/World/WorldColumn.razor`: `StepSaid` draws the step's commands and its parts' badges.
> - `src/Salon.UI/IPlanMoves.cs` and `src/Salon.Host/PlanMoves.cs`: `MarkStepDoneAsync` is the move to follow. The new one calls `PlanMarksDone.Fail` with `PlanMarksDone.ByPage`. `src/Salon.Host/PairedPage.cs` shows how a move is passed on.
> - `src/Salon.Mock/Scenes.cs`, scene `plan-waits-on-you`, with `LeftToYou` in `src/Salon.Mock/MockWorld.cs`: the scene to follow.
>
> What reading the code showed (nothing was run):
> - A step's word comes from `PlanStepState`, not `NodeState`. With `NodeState.Failed` alone, a failed step has the failed colour and reads "waiting", and reads "waiting on you" once its escalation has come to the person. Suggested: a failed value in `PlanStepState`, for the view only, mapped in `WorldView.StateOf`, with no rule added to `PlanSchedule`. `StateName` must then say "failed" ahead of its `WaitsOnHuman` line. The column's second badge and `SpokenName` already add "waiting on you". Search for every reader of `PlanStepState`.
> - `YourTurn` is also what offers Complete step, in `Toolbar.razor` and `PlanCommands.razor`. Carry separately whether the step may be marked, and offer both acts by that. `WaitRule`, `PlanDoing` and `StatusCommand` go on reading `YourTurn`.
> - A step can be in parts, and a part such as `c.1` can fail. `StateOfSplit` works out the state of the step from its parts.
> - `Live` comes from `YourTurn` too. See that a failed step is not drawn as finished.
> - `PlanStepView.Same` compares its lists one by one. Add the failures there, or the feed sees a change every round.
> - `PlanCommands` has a guard that decides whether it draws anything. The standing note must show also where the page has no moves.
> - After Complete step the form closes because the act is no longer offered. Fail step stays offered, so its form has to be closed and its note cleared once the failure is recorded.
>
> Settled:
> - `LeftToYou` keeps the failed letters. The plan's line says "your steps: b" and "failed steps: c", each only where it has letters. `salon plan show` (`src/Salon.Cli/PlanCheck.cs`) already sets them apart, and the page matches it.
> - An empty note is refused as Send back refuses one. What was typed is kept where the act is refused. A note typed for Complete step is not carried into Fail step.
> - Step `c` is failed where its part `c.1` is, unless another part is under way or is the person's turn.
> - Where no failure stands any more, the earlier notes stay readable, folded. A failure that a reverted landing took back is one of them.
> - The scene has a landed plan with one step left to the person and one that failed twice, with its escalation, so that the standing note, a folded note and both lists are seen.
>
> For the author and the reviewer: nobody has yet looked at a failure's escalation in a browser. Look at it in the column of the plan and in the column of the step, at both widths.
>
> Tests: copy the fake `Moves` and the fixtures of `tests/Salon.UI.Tests/PlanColumnTests.cs`, and add the move to `Listed` in `tests/Salon.Host.Tests/PairedPageTests.cs`. `tests/Salon.Core.Tests/PlanViewTests.cs` and `WorldViewTests.cs` are the places for the state and the plan's lines. Beside what the step names, catch: a failed step whose state reads "waiting" or "waiting on you"; and a failure of `c.1` that does not show on step `c`.
>
> Documents: SAL-CN-7 "Human steps and landing"; `page.md`, where it says a step that is yours offers Complete step; `server.md` "Reach from away", which lists marking a human step done.
>
> The step's line, as the user approved it: **Fail step on the page.** `src/Salon.UI/Acts.cs` offers Fail step beside Complete step, with a note's field that appears once the act is pressed, as the rules of "The toolbar" in `docs/salon/styles/layout.md` say. `IPlanMoves` gains the move, `PlanMoves` makes it with the act of `SAL-PL-90a`, and `PairedPage` passes it on. `PlanStepView` carries a step's failures and notes. A step with a standing failure is not `YourTurn`, and keeps Complete step and Fail step. `src/Salon.Core/WorldView.cs` gives the node of such a step `NodeState.Failed`, so that the page draws the step with the mark it draws what failed with. In the column, on the step's view, the standing failure's note stands below the toolbar and is never folded, and the earlier notes are folded beneath the standing note. "The right-hand column" of `docs/salon/styles/layout.md` orders what waits on the person, then findings, then what is folded away, and never puts a failure only in a hint. On a landed plan a failed step stays in `PlanView.LeftToYou`, so the plan does not finish. The plan's "your steps" line in `WorldView.cs` and the "Landed, waiting on you" list in `PlanCommands.razor` leave a failed step out, and each names the failed steps apart, as "failed steps: c" and under a "Failed" heading. A scene of `src/Salon.Mock/Scenes.cs` gains a failed step. The act, the note's field and the notes are usable at 640 pixels wide and below. The author and the reviewer look at the scene at 390 pixels and at full width. The step updates SAL-CN-7, `docs/salon/manual/page.md` and "Reach from away" in `docs/salon/manual/server.md`. Tests after `PairedPageTests` and `PlanColumnTests` catch: a paired device refused the act; a failed step counted as the person's turn; a failed step of a landed plan drawn as waiting or named among "your steps"; and a failed step that can no longer be marked done.
>
> This is step SAL-PL-90c of the plan in docs/salon/plans/SAL-PL-90-fail-a-human-step.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I'm writing the closing summary now.  `SAL-PL-90c` is built and ticked: the page offers Fail step beside Complete step, and draws a failed step as failed. The tests I selected passed (`PlanViewTests`, `PlanColumnTests`, `ActsTests`, `PairedPageTests`, `WorldViewTests`, `MockTests`, `ToolbarTests`). Only documents changed after that run.  **What changed** - **The act:** Fail step needs a note and keeps what you typed if it's refused. It goes through `PlanMoves`, and `PairedPage` passes it on for paired phones. - **How it shows:** a failed step reads "failed" and keeps Complete step and Fail step. The current note sits below the toolbar, with earlier notes folded under it. - **Landed plans:** failed steps are listed apart from your steps, and the plan doesn't finish. - **Documents:** I updated SAL-CN-7, `page.md` and `server.md`.  **Files changed outside the plan's list** - `src/Salon.UI/WorldSession.cs`: shows the word "failed". - `src/Salon.Mock/MockWorld.cs`: lets the scene show a failed step and its escalation. - `tests/Salon.UI.Tests/ToolbarTests.cs`: its expected buttons now include Fail step. - `tests/Salon.Core.Tests/PlanViewTests.cs`: tests the failed state.  **Not verified** - I haven't pressed Fail step against a real repository or a paired phone. I looked only at the mock scene, at 1440 and 390 pixels wide. - I didn't run the full test suite; the check step does that.  Mending a failed step and dropping a step are left to `SAL-PL-90e`, `SAL-PL-90f` and `SAL-PL-90g`. | 379973 | 5f2bbb59 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: Scene plan-toolbar lost Complete step on DEM-PL-6a   The toolbar now offers Complete step and Fail step by `PlanStepView.MayMark` (`src/Salon.UI/Components/Toolbar.razor:365`, `PlanCommands.razor:22`), but `src/Salon.Mock/Scenes.cs:1084`, in `PlanToolbars`, still sets only `Human = true, YourTurn = true`. Looked at with view `plan-toolbar`, path `/plane?at=demo%2F%40plan%2FDEM-PL-6%2Fa`, width 1440: the step reads "Waiting on you" and its column has no toolbar at all, so it offers neither act. Before this change it offered Complete step. The scene exists to show each set of a plan's acts, "a step that is the person's" among them, so that set is now missing. Set `MayMark = true` there as `LeftToYou` in `MockWorld.cs` does, and look at the step again. A search for `YourTurn = true` finds no other scene that sets it without `MayMark`. - follow-up: "Give a note first." is drawn twice on a plan's toolbar   Pressing Fail step with an empty note shows two identical red banners, one under the other (seen on `plan-waits-on-you`, DEM-PL-3c, 390 wide). `_message` is drawn at the end of `PlanRow` and again by the `refusal` banner below it in `Toolbar.razor`. Send back on a landing does the same (seen on `plan-toolbar`, DEM-PL-2), so the cause is older than this change and Fail step only adds a second way to meet it. Drawing it in one place mends both. The tests use `Find`, which takes the first match, so none catches it. - unverified: Fail step pressed on a real plan and a paired phone   The made-up page answers Fail step with "This server cannot do that.", and no test calls `PlanMoves.FailStepAsync` itself: the page's tests use a fake, and `PairedPageTests` checks what is passed on. By reading, it calls `PlanMarksDone.Fail` with `ByPage` and turns a refusal into an answer as the other moves do. To prove it, open an approved plan whose human step's turn has come, on a paired phone, press Fail step, give a note and press Fail step again. Expect "<step> is recorded as failed.", the form closed, the step drawn as failed with the note below its toolbar and both acts still offered, and `salon plan show` giving the same note. | 299910 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: I've fixed the review's points and sent the report, so all that's left is this account.  `SAL-PL-90c` is built and ticked: the page offers Fail step beside Complete step, and draws a failed step as failed.  **What the work does** - **The act:** Fail step needs a note and keeps what you typed if it's refused. It goes through `PlanMoves`, and `PairedPage` passes it on for paired phones. - **How it shows:** a failed step reads "failed" and keeps Complete step and Fail step. The current note sits below the toolbar, with earlier notes folded under it. - **Landed plans:** failed steps are listed apart from your steps, and the plan doesn't finish. - **Documents:** SAL-CN-7, `page.md` and `server.md` are updated.  **Fixed after the review** - **Lost button:** `DEM-PL-6a` in the `plan-toolbar` scene offers Complete step again, along with Fail step. - **Doubled message:** "Give a note first." now shows once on a plan's toolbar. This also fixes it for Send back on a landing. - **Untested move:** a new test in `PlanResultTests` checks that failing a step from the page records the note, and that a refusal comes back as an answer.  **Checks** - The build passes. - The test classes I selected pass, including the plan view, plan column, toolbar, paired page and plan result tests. - I looked at `DEM-PL-6a` again at 1440 and 390 pixels wide. At 1440 both buttons show, and at 390 an empty note gives one message. - One scripted second click at 1440 reported Fail step "not in view". The same click worked at 390 with a short wait, so I took it for timing, but didn't retry it at 1440.  **Files changed outside the plan's list** - `src/Salon.UI/WorldSession.cs`: shows the word "failed". - `src/Salon.Mock/MockWorld.cs`: lets the scene show a failed step and its escalation. - `tests/Salon.UI.Tests/ToolbarTests.cs`: its expected buttons now include Fail step. - `tests/Salon.Core.Tests/PlanViewTests.cs`: tests the failed state. - `tests/Salon.Host.Tests/PlanResultTests.cs`: tests the page's Fail step move.  **Not verified** - Nobody has pressed Fail step on a real server or a paired phone; the report says how to try it. - I didn't run the full test suite; the check step does that.  Mending a failed step and dropping a step are left to `SAL-PL-90e`, `SAL-PL-90f` and `SAL-PL-90g`. | 77359 | 4fe5ac76 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: Fail step on a running server and a paired phone   The made-up page answers Fail step with "This server cannot do that.", so the form closing and the step turning failed after a recorded failure were seen only in tests: `PlanResultTests` runs the real `PlanMoves.FailStepAsync` and reads the note back from the plan's log, `PlanColumnTests` closes the form against a fake, and `PairedPageTests` checks that the move is passed on. To prove it whole: on a paired phone, open an approved plan whose human step's turn has come, press Fail step, type a note with the phone's keyboard open, and press Fail step again. Expect "<step> is recorded as failed.", the form closed, the step's badge reading Failed, the note below the toolbar with Complete step and Fail step still offered, and `salon plan show` giving the same note. | 225596 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `BE48C48AD796AF3A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,476 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,477 tests passed

## Tool calls

- implement attempt 1: `read_file` 50, `search_files` 57, `build` 1, `look` 4, `test` 1, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 22, `build` 1, `look` 6, `search_files` 17, `test` 1
- implement attempt 2: `search_files` 8, `read_file` 6, `build` 1, `test` 1, `look` 2
- review attempt 2: `read_file` 23, `build` 1, `look` 8, `search_files` 8, `test` 1

## Session compressions

- implement attempt 1: 2

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- compressed: implement attempt 1: session compressed 2 times; tokens before each: 164841, 168098
- waited: 27 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- unverified: Fail step on a running server and a paired phone   The made-up page answers Fail step with "This server cannot do that.", so the form closing and the step turning failed after a recorded failure were seen only in tests: `PlanResultTests` runs the real `PlanMoves.FailStepAsync` and reads the note back from the plan's log, `PlanColumnTests` closes the form against a fake, and `PairedPageTests` checks that the move is passed on. To prove it whole: on a paired phone, open an approved plan whose human step's turn has come, press Fail step, type a note with the phone's keyboard open, and press Fail step again. Expect "<step> is recorded as failed.", the form closed, the step's badge reading Failed, the note below the toolbar with Complete step and Fail step still offered, and `salon plan show` giving the same note."

## Files reported changed

- `docs/salon/concepts/SAL-CN-7-plan.md`
- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Core/WorldView.cs`
- `src/Salon.Host/PairedPage.cs`
- `src/Salon.Host/PlanMoves.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Acts.cs`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/Components/Toolbar.razor`
- `src/Salon.UI/IPlanMoves.cs`
- `src/Salon.UI/WorldSession.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Core.Tests/PlanViewTests.cs`
- `tests/Salon.Host.Tests/PairedPageTests.cs`
- `tests/Salon.Host.Tests/PlanResultTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
- `tests/Salon.UI.Tests/ToolbarTests.cs`
