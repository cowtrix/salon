---
task: 20261214-0739-reviewed
address: SAL-TK-378
workflow: reviewed
steps: SAL-PL-30h
stopped: reviewed
started: 2026-12-13T20:39:42Z
ended: 2026-12-13T21:55:44Z
branch: sal/tk-378
base: 03ab5b737d47513e2353a3c116ea30690b2f67c2
tokens: 1483010
by-model: claude-opus-5-5=433907, claude-sonnet-5-5=615196
budget: 0
---

# Task 20261214-0739-reviewed

## Task

> Let the plan's owner add to a gate what the work found: do what the step's line says. Read the plan first, `docs/salon/plans/SAL-PL-30-gates-show-and-ask.md` ("Decided", "What the check proves", "The author's choices"). SAL-PL-30a to 30g and 30m are merged.
>
> Where the code stands:
> - A gate's record is made by `src/Salon.Engine/GateQuoting.cs` (`Record`, the `GateQuoted` event), called from both `PlanBranches.cs` and `PlanRechecks.cs` when checks pass. `GateQuoting.Quote` quotes `Read:` references; `OtherPlansTicks.Quoted` fills a choice of ticks.
> - Holding a ready step for its brief is the pattern to follow: `src/Salon.Engine/OwnerNews.cs`, `OwnerRoom.cs` (the owner's tools and their refusals), `src/Salon.Core/Owner.cs` (tool names, what the owner is told) and `src/Salon.Host/PlanRunner.cs`.
>
> Traps:
> - A held gate is not shown anywhere: the page, `salon plan show`, approve and `salon plan answer` must not treat its landing as waiting. See `Waiting` in `PlanLandings.cs` and `LandingOf` in `PlanView.cs`.
> - Holding the gate must not let the repository's branch be taken into the plan's branch (`PlanScheduler.cs`, `PlanHolds.cs`), or the landing goes round again.
> - An added choice and its waits are only in the plan's log until the landing's commit, while the schedule, the asked and answered choices, `Plans.ForTask` (`PlanTasks.cs`), what a step's task is told and the views all read the plan's document from the branch. Each must see the addition. Its letter must stay free, also from a later change to the plan.
> - Besides the rules of `Plans.Check` and `CheckTogether`, hold the `Does:` rule (`Plans.DoesAdded`, used in `PlanChanges.cs`) against a choice of ticks the owner adds: the rules skipped for an approved plan would let it name a step that is ticked, missing or of an approved plan.
> - What was added must survive the gate being shown again, as answers do, and only a rejected landing drops it.
> - Where the turn cannot be given (no owner, budget used up, a failed or cut-off turn), the gate is still shown. It must never stay held.
>
> Done when the line's behaviour holds, including the texts and concepts it names, section 2 point 13 of `docs/salon/design.md`, `docs/salon/manual/page.md`, the scene `gate-asks` and the tests it lists; changed texts pass `TextRulesTests`; you have looked at the scene with `look`; and the build and tests pass.
>
> The step's line, as the user approved it: **The owner adds what the work found.** When a gate's checks pass in a plan that has an owner, the owner is told, and is given a tool `show_at_gate` with which the owner adds quotations, by the references of SAL-PL-30a, short findings in the owner's own words, marked on the page as the owner's, and choices at the gate. With each choice the owner names the steps that wait on it, or says that the choice is `unawaited`. Salon gives the choice the next free letter, and refuses the call, saying why, where the plan's graph with the choice and the new waits added fails a rule that SAL-PL-30a holds against an approved plan, or where a named step is ticked or has a task. The two rules that SAL-PL-30a keeps to a plan not yet approved do not apply, because everything that a gate waits on is ticked by the time the owner adds a choice at the gate. The added choice and waits are kept in the plan's log, are shown at the gate with the steps they hold, hold the scheduler at once, and are written into the plan's document by the landing's commit. A rejected landing drops them. The tool's text says that a choice asks only about what the work found or what the person can judge only by seeing the work. The gate is held from being shown for that one owner turn, as a ready step is held for its brief: where the turn ends without a call, fails or cannot be given, the gate is shown with what the plan's lines name. While the gate is held, the repository's branch is not taken into the plan's branch. The step updates section 2, point 13 of `docs/salon/design.md`, which says a landing that passed has its gate shown. The step changes `src/Salon.Core/Owner.cs`, the owner's tools and `PlanScheduler.cs` in `src/Salon.Engine`, `src/Salon.Core/Texts/owner.md`, a new `owner-tool-show-at-gate.md`, the landing section of `PlanCommands.razor` and the scene `gate-asks`. SAL-CN-12, SAL-CN-10, SAL-CN-11 and `docs/salon/manual/page.md` say so. Tests on the simulated repository check a refused choice, a step held by an added choice, what the plan's document holds after the approval, and what `salon plan show` shows after a turn without a call and after a failed turn. A further test moves the repository's branch while the gate is held and checks that the gate is shown for the commit that passed. The step looks at the scene with `look`.
>
> This is step SAL-PL-30h of the plan in docs/salon/plans/SAL-PL-30-gates-show-and-ask.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built `SAL-PL-30h` and ticked it, but the full test run didn't finish, so parts of it are unverified.  **What it does now** - When a gate's checks pass on a plan with an owner, the gate is held for one owner turn. The repository's branch isn't taken in meanwhile. - With `show_at_gate`, the owner can add quotations, findings marked as the owner's, and choices with the steps they hold. - The gate is shown when that turn ends or fails. The code also shows it if the turn can't be given. - Additions are kept in the plan's log, written into the plan's document by the landing's commit, and dropped if the landing is rejected. - A later change to the plan can't reuse an added choice's letter. - I updated `design.md` point 13, `page.md`, the three concept files, `owner.md`, the new tool text and the `gate-asks` scene.  **What I verified** - The five new tests in `GateShowTests.cs` pass. They cover the step's listed cases, including a failed turn and the repository's branch moving while the gate is held. - I looked at the scene. The owner's finding shows correctly, but the added choice's card is below where the picture cuts off, so I haven't seen it.  **What I couldn't verify** - **Full test run:** it was stopped at about 10 minutes. It left processes locking `Salon.Host.Tests`' output, so the last full `build` calls failed on file copies. - **Host tests:** they need a clean run. One, `StopTaskHostTests.Abandoning_a_task_at_its_gate_declines_it…`, timed out after a minute. It concerns a task's gate, which I believe this change doesn't touch, but I haven't confirmed that. - **Core tests:** `TextRulesTests` passed with the new tool text, but didn't run again after my later edit to `owner.md`. - **Not tested:** the server's loop that drives the hold, the tool call over MCP beyond its listing, and release when the budget is used up or a turn is cut off.  **One limitation:** `salon plan recheck` from the command line shows the gate at once, without holding it for the owner. `SAL-CN-10` says so. The page's recheck does hold it when the server has a data folder. | 468915 | 340e453c |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - src/Salon.Engine/OwnerNews.cs:63-103, ShowGates: a gate can stay held, which the task forbids ("It must never stay held"). One catch surrounds both telling the owner and appending GateShown. If the owner's conversation cannot be read or written (Begun, Tell or TaskLock.Driver throws IOException, JsonException or UnauthorizedAccessException), the exception is swallowed before GateShown is appended. Nothing is logged, and the same happens on every round while the fault lasts. A turn that cannot be given must still lead to the gate being shown, so a failure in the owner part should fall through to the append. - src/Salon.Engine/PlanChanges.cs:46-90: a later change to the plan is checked against the added choices only for a clash of letters. `after`, and both the Brought and PlanRuns.Refusals checks, read changedText without state.WithAdded. The plan as it will really run is therefore never checked. A change can make the gate, or a step before it, wait on a step that waits on the added choice. That is a circle once the addition is laid over, and it is not refused. A change also cannot name the added choice in `after`, since the checked document does not hold it. The task asks that each reader of the plan sees the addition. - src/Salon.Engine/PlanLandings.cs:194, AwayFromGate: the document is read with Plans.Read(plan, text), without state.WithAdded, while the scheduler and `salon plan show` use WithAdded. GateShowing.Add accepts any unticked letter in `waits`, so an added choice may hold a choice written away from a gate. `salon plan answer` then takes an answer to that choice while `plan show` says it is not asked yet. The task names asked and answered choices as a place that must see the addition. - src/Salon.Core/PlanRun.cs:1143, 1206, 1214 and 1256, Apply: TaskMerged, StepMarkedDone on the plan's branch, BranchConflicted and PlanDeclined clear Landing but not HeldGate. ShowGates does not check that the plan still runs or that the branch is still at the held commit, so it later appends GateShown and sets Landing again. For a plan declined while its gate is held, Live is null, so the gate is shown at once. Landing is then set on a declined plan, and Escalations.DeskNews (src/Salon.Core/Escalations.cs:64) tells the Desk the plan waits at that gate for the user. After a human step is marked done while the gate is held, Landing is set for a commit the branch has left, with the same false news. Clear HeldGate in these events. - src/Salon.Tools.Mcp/McpToolServer.cs:257, ShowAtGate: `choices` is passed on with choices?.GetRawText(). The other tools that take JSON (look, plan_step, choose) use the helper Raw(...) at line 405, which unwraps an array given as a JSON string. An owner that gives `choices` as a string is refused with "`choices` is not an array of choices", where `choose` accepts the same form. Use Raw(choices) ?? "". - src/Salon.Engine/GateShowing.cs:68-71: a choice of ticks has `Does:` lines in place of options, but a choice given with `does` and no `options` is refused with "Every choice has a `question` and its `options`." Neither src/Salon.Core/Texts/owner-tool-show-at-gate.md nor the MCP description says that an empty `options` must be sent. The owner is thus misled about the form the task asks for. Accept missing options where `does` is given. - src/Salon.Engine/GateShowing.cs:109: `recommended` counts only when it is exactly the option's letter. Any other value, such as the option's label or `A`, is dropped without a word, so the user sees no recommendation and the owner is not told. The tool's text and the MCP description do not say that a letter is wanted. Say so, and refuse a value that names no option. - src/Salon.Core/Owner.cs:112-113, GateText: there is no space between the two joined strings. The owner is told "...when this turn ends.Call `show_at_gate` to add...". - tests/Salon.Engine.Tests/GateShowTests.cs:84, A_refused_choice_adds_nothing: the test asserts only that nothing was added and that the question is not shown. It never checks that the call was refused for naming a step that is done. It would pass if the tool were not wired at all, or refused every call, so it does not test the rule. Assert the refusal's reason. - tests/Salon.Engine.Tests/GateShowTests.cs: the traps the task names are mostly untested. No test there covers the gate being shown when the budget is used up, when the owner's conversation cannot be used, or when a turn is cut off. None covers the Does rule on an added choice, additions surviving a gate shown again, a rejected landing dropping them, or a later change that takes an added letter. The test at line 95 checks the printed `Holds:` line and the merged document, but never asks the scheduler whether step c is kept from starting while the choice is unanswered. - Minor: a space is missing after a comma in src/Salon.Cli/PlanCheck.cs:224 (`string folder,string address`) and :243 (`state.WithAdded(text)),state`), and in src/Salon.Engine/PlanBranches.cs:322 (`Failed = ran.Failed,Passed`). - How this was checked: the defects above come from reading the code, and none was reproduced by a run. I ran the build, which passed, and looked at the scene `gate-asks` on the plan's page: the owner's finding and the gate's three choices are shown. I ran no tests; salon's earlier run is reported as passing. Nothing was found to be left out because it lay outside what the author could write. | 451536 |  |
| implement | 2 | claude-sonnet-5-5 | passed: I fixed the reviewer's points on `SAL-PL-30h`, which remains ticked. The last test run passed everything except two `PlanRunnerTests` host tests.  **What it does** - When a gate's checks pass in a plan with an owner, the gate is held for one owner turn. The repository's branch isn't taken in meanwhile. - With `show_at_gate`, the owner can add quotations, findings marked as the owner's, and choices with the steps that wait on them. - The gate is shown when the turn ends or fails, or when it can't be given. - Additions are kept in the plan's log and written into the plan's document by the landing's commit. A rejected landing drops them. - I updated `design.md` point 13, `page.md`, the three concept files, `owner.md`, the new tool text and the `gate-asks` scene.  **Fixed since the review** - A gate is now shown even if the owner's conversation can't be read or written. - Later changes to the plan, and answers to choices asked away from a gate, now take the added choices into account. - A held gate is dropped when a task is merged, a step is marked done on the plan's branch, the branch conflicts, the plan is declined, or a task's checks fail. - `choices` is accepted as a JSON string. A choice of ticks needs no `options`, and a `recommended` that names no option is refused. The tool text says both. - I fixed the missing spaces. - `GateShowTests` now checks why a choice is refused, including the `Does:` rule. It also covers additions surviving a gate shown again or being dropped by a rejection, a taken letter, a cut-off turn, an unwritable conversation and a held step.  **Test results** - All the Core, Engine, UI and Eval tests I selected passed, including `GateShowTests` and `TextRulesTests`. - **Two host tests failed:** `The_server_starts_a_ready_step_once_…` and `The_server_starts_a_mend_for_a_branch_in_conflict_…` each timed out after a minute waiting for a task to finish. The first also failed when run alone. - I don't know why they fail. The first one sets up no plan owner, so the gate hold is off in it. I didn't run either without my change, so salon's checks may fail on them.  **Not verified** - No test covers releasing the gate when the budget is used up, the server loop that drives the hold, or the tool call over MCP. - I didn't run `look` again this attempt. The review saw the finding and the three choices on the scene.  **Behaviour to know about** - While a gate is reached, the scheduler starts no steps at all. An added choice's hold on a step therefore only takes effect once something, such as a plan change, lets steps start again. - `salon plan recheck` from the command line shows the gate at once, without holding it for the owner. `SAL-CN-10` says so. | 146281 | 305890f9 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - Last review's findings: all those about behaviour are mended, as read in the code. A held gate is shown when the owner cannot be reached. Changes to the plan and PlanLandings.AwayFromGate are checked with the owner's additions. HeldGate is cleared with the landing. The choices argument, `does` without `options`, and `recommended` are handled or refused with a reason. The refused-choice tests now assert the reason. - Minor, not fully mended: the spacing finding. A missing space remains or was newly made in lines of this change: src/Salon.Cli/PlanCheck.cs:243 (`state,PlanMarksDone.OnInto`), src/Salon.Core/PlanRun.cs:1217 and :1259 (`HeldGate = null,Approving = null`), and the doc comment at src/Salon.Engine/OwnerNews.cs:125, where 'to be started: with' became 'to be started:with'. None changes behaviour. - Minor: src/Salon.Engine/OwnerNews.cs:117 shows the gate at once where the conversation has a turn left open by an earlier cut-off and no process holds it, even if that turn began before the owner was told of this gate. The owner then loses its turn at that gate. It errs towards showing the gate, never towards keeping it held. From reading only; not reproduced. - Minor: Plans.WithAdded (src/Salon.Core/GateAdditions.cs:56) adds the choice to a step's `after` without looking whether it is there. If an approved change rewrites a waiting step and already names the added choice, the mark is written twice. From reading only; not reproduced. - Host tests fail here, and the cause is not established. PlanRunnerTests.The_server_starts_a_ready_step_once_and_its_task_is_merged_into_the_plans_branch failed in two runs and PlanRunnerTests.The_server_starts_a_mend_for_a_branch_in_conflict_and_the_steps_once_its_merge_is_checked in the one run that had it, each with 'Waited a minute for task ... to come to rest'. As a control I ran TaskLauncherTests.A_task_is_started_with_its_description_unchanged_and_goes_on_to_its_gate_by_itself, which starts a plain task with no plan, and it failed the same way. That points to the machine or to starting tasks in this worktree, not to the held gate. I could not run them without the change, so a failure from before it is likely but not proven. They are in the `process` tier, which salon's own checks leave out. - Not covered by a test: showing the gate when the plan's budget is used up (OwnerNews.cs:98, correct as read), the server's loop driving a hold from start to end, and a show_at_gate call made over MCP. - What was run: build passed. GateShowTests and the rest of the selected engine tests passed, 14 of 14. The gate-asks scene was looked at and shows the owner's finding and the choices at the gate. I did not run the whole suite; salon reports its own test check passed. | 416278 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `30799FE711FB4A56`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,182 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,191 tests passed

## Tool calls

- implement attempt 1: `build` 6, `test` 7, `look` 2, `report` 1, `plan_step` 1, 1 refused
- review attempt 1: `build` 1, `look` 1, 1 refused
- implement attempt 2: `test` 5, `report` 1
- review attempt 2: `build` 1, `test` 2, `report` 1, `look` 1, 1 refused

## Session compressions

- implement attempt 1: 2
- review attempt 1: 1
- review attempt 2: 1

## Loops

- review back to implement, iteration 1

## Friction

- broke off: implement attempt 1: `test` was stopped at a call's time
- refused: implement attempt 1: `look` refused once: "The height is a whole number from 240 to 2160."
- refused: review attempt 1: `look` refused once: "The height is a whole number from 240 to 2160."
- nothing new: implement attempt 2: changed no file that its earlier attempts had not; 146281 weighted tokens
- refused: review attempt 2: `look` refused once: "The height is a whole number from 240 to 2160."
- review finding: review attempt 2: passed with findings: "- Last review's findings: all those about behaviour are mended, as read in the code. A held gate is shown when the owner cannot be reached. Changes to the plan and PlanLandings.AwayFromGate are checked with the owner's additions. HeldGate is cleared with the landing. The choices argument, `does` without `options`, and `recommended` are handled or refused with a reason. The refused-choice tests now assert the reason. - Minor, not fully mended: the spacing finding. A missing space remains or was newly made in lines of this change: src/Salon.Cli/PlanCheck.cs:243 (`state,PlanMarksDone.OnInto`), src/Salon.Core/PlanRun.cs:1217 and :1259 (`HeldGate = null,Approving = null`), and the doc comment at src/Salon.Engine/OwnerNews.cs:125, where 'to be started: with' became 'to be started:with'. None changes behaviour. - Minor: src/Salon.Engine/OwnerNews.cs:117 shows the gate at once where the conversation has a turn left open by an earlier cut-off and no process holds it, even if that turn began before the owner was told of this gate. The owner then loses its turn at that gate. It errs towards showing the gate, never towards keeping it held. From reading only; not reproduced. - Minor: Plans.WithAdded (src/Salon.Core/GateAdditions.cs:56) adds the choice to a step's `after` without looking whether it is there. If an approved change rewrites a waiting step and already names the added choice, the mark is written twice. From reading only; not reproduced. - Host tests fail here, and the cause is not established. PlanRunnerTests.The_server_starts_a_ready_step_once_and_its_task_is_merged_into_the_plans_branch failed in two runs and PlanRunnerTests.The_server_starts_a_mend_for_a_branch_in_conflict_and_the_steps_once_its_merge_is_checked in the one run that had it, each with 'Waited a minute for task ... to come to rest'. As a control I ran TaskLauncherTests.A_task_is_started_with_its_description_unchanged_and_goes_on_to_its_gate_by_itself, which starts a plain task with no plan, and it failed the same way. That points to the machine or to starting tasks in this worktree, not to the held gate. I could not run them without the change, so a failure from before it is likely but not proven. They are in the `process` tier, which salon's own checks leave out. - Not covered by a test: showing the gate when the plan's budget is used up (OwnerNews.cs:98, correct as read), the server's loop driving a hold from start to end, and a show_at_gate call made over MCP. - What was run: build passed. GateShowTests and the rest of the selected engine tests passed, 14 of 14. The gate-asks scene was looked at and shows the owner's finding and the choices at the gate. I did not run the whole suite; salon reports its own test check passed."

Said by agents, in their own words:

- implement attempt 1:
  > A test call stopped at 603 s left five .NET Host processes running. They locked tests/Salon.Host.Tests' salon.dll and Salon.Core.dll, so later build calls failed and Host and Core tests could not be rebuilt for the rest of the attempt. Ending a stopped call's child processes would have spared it.

## Files reported changed

- `docs/salon/concepts/SAL-CN-10-gate.md`
- `docs/salon/concepts/SAL-CN-11-plan-change.md`
- `docs/salon/concepts/SAL-CN-12-plan-owner.md`
- `docs/salon/design.md`
- `docs/salon/manual/page.md`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Core/GateAdditions.cs`
- `src/Salon.Core/Owner.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Core/Texts/owner-tool-show-at-gate.md`
- `src/Salon.Core/Texts/owner.md`
- `src/Salon.Engine/GateQuoting.cs`
- `src/Salon.Engine/GateShowing.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/OwnerRoom.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanChanges.cs`
- `src/Salon.Engine/PlanLandings.cs`
- `src/Salon.Engine/PlanRechecks.cs`
- `src/Salon.Engine/PlanScheduler.cs`
- `src/Salon.Engine/PlanTasks.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Host/PlanMoves.cs`
- `src/Salon.Host/PlanRunner.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `src/Salon.UI/Components/PlanCommands.razor`
- `tests/Salon.Engine.Tests/GateShowTests.cs`
- `tests/Salon.Engine.Tests/OwnerNewsTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
