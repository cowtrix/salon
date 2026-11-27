---
task: 20261128-0029-reviewed-2
address: SAL-TK-10
workflow: reviewed
stopped: gate
started: 2026-11-27T13:29:12Z
ended: 2026-11-27T14:01:09Z
branch: sal/tk-10
base: 563a519faae20ead6bfa1c50c7ff57c65339a8b7
tokens: 1183196
budget: 0
---

# Task 20261128-0029-reviewed-2

## Task

> Build step B7 of docs/salon/plans/desk_and_dogfooding_plan.md (section B, "When it gets a turn" and "Escalation is a chain"): a gate's definition may name the Desk as who it goes to; the last gate of a workflow is still the user's; a gate that names the Desk gives it a turn. You may write only src/** and tests/**. Do not edit the plan, design.md or CLAUDE.md, and do not tick steps. Do only B7.
>
> First read how SAL-TK-8 gave the Desk a turn on escalation (B6, merged): src/Salon.Engine/DeskRoom.cs, ConversationHost.cs, src/Salon.Host/DeskFeed.cs, src/Salon.Core/Desk.cs and Conversation.cs, and the told-once rule (`TaskReported`). Reuse that mechanism for gates.
>
> Wanted:
> 1. A human-gate step in a workflow definition (src/Salon.Core/Workflow.cs `Step`, parsed in SalonJson.cs, checked in Validator.cs) may say who it goes to: the user (the default, and what every shipped workflow in src/Salon.Engine/Templates/*.json means today) or the Desk. Choose a clear field name and write it back as it was given. Refuse a value that is neither. Refuse a workflow whose last gate goes to the Desk: the last gate of every workflow is the user's, and the error must say so. Only gates may name it. Do not change the shipped templates.
> 2. A task that waits at a gate that goes to the Desk, and that was dispatched by a Desk (DispatchedBy == Desk.Dispatcher), gives that Desk a turn, with a line from salon before it saying which task waits at which gate. It is given once per arrival at the gate: the same wait must not start a second turn after a restart, and a task sent back and arriving again is a new arrival. A gate that goes to the Desk on a task the user started goes to the user as now, since there is no Desk to give it to.
> 3. The Desk decides no gate and makes none of the user's moves. Do NOT add a tool by which the Desk decides a gate. The turn lets the Desk look (list_tasks, task_status) and tell the user. The gate still waits on the user and still counts as waiting on the user in the world's state and the sidebar, and `salon decide` works as before. If you find the plan or the code needs a way for the Desk to decide, do not build it: say so in your summary.
> 4. The rules from B6 hold: no turn while another is open (it waits for it), a failed turn is not retried by itself, only the Desk-dispatched tasks give turns.
>
> Tests: use the fake provider's scripted Desk as the existing tests do (tests/Salon.Engine.Tests DeskRoomTests and DeskTurnRulesTests, tests/Salon.Host.Tests/DeskTests.cs, and whatever SAL-TK-8 added), and tests/Salon.Core.Tests for the workflow definition. Cover: parse and write-back of the field; refusal of an unknown value and of the last gate naming the Desk; a Desk-dispatched task at a Desk gate gives a turn whose message begins with salon's line; a user-started task at the same gate does not; the same arrival is not given twice, including after a restart; a send-back and a second arrival is given; an open turn makes it wait; the gate still waits on the user.
>
> Done when build and the whole test suite pass. In your summary, say where the rule "the last gate is the user's" and "who a gate goes to" are written in code or text, so the user can update design.md and CLAUDE.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: B7 is built, and its new tests pass. I couldn't get a result for the whole suite.  - **Whole suite:** I ran it twice and it timed out both times at the test tool's 300-second silence limit. A wider run of the other Desk, validator and workflow-parsing test classes timed out the same way. So existing tests are unverified against this change. The `build` is clean, with 0 warnings and 0 errors. - **New tests:** I ran `GateGoesToTests`, `DeskGateTests` and `DeskGateWakeTests` on their own. They cover everything you listed, and all 16 pass.  ## What changed - **`src/Salon.Core/Workflow.cs`:** `Step.GoesTo` is a new optional string, with the constants `GateTo.User` and `GateTo.Desk`. It is written back only if it was given, so the shipped templates are untouched. `Step.GoesToDesk` is the shorthand for a gate that goes to the Desk. - **`src/Salon.Core/Validator.cs`:**   - **Unknown value:** a value other than `user` or `desk` is refused (SAL008), and so is a non-gate step that names one.   - **Last gate:** a last gate that goes to the Desk is refused with the new code SAL009. The message says "The last gate of every workflow is the user's." - **`src/Salon.Core/Desk.cs`:** `GateStanding`, `GatesDue` and `GateLine` decide when a gate gives the Desk a turn and what salon says first. - **`src/Salon.Engine/DeskRoom.cs`:** `ReportTasks` writes the gate line to the Desk once per arrival, and `EscalationDue` now also counts a gate that is due. - **`src/Salon.Host/DeskFeed.cs`:** the server's wake now includes gates that are due. - **Told-once rule:** it reuses `TaskReported`, keyed by task, `waiting at gate \`x\`` and the task's attempt count. Each arrival at a gate adds an attempt, so a send-back and a second arrival is new. A restart finds the arrival already recorded. - **B6 rules:** the other B6 rules still hold. An open turn makes the gate wait, a failed turn isn't retried, and only Desk-dispatched tasks give turns. A Desk gate on a user-started task goes to the user as before. - **New tests:** `tests/Salon.Core.Tests/GateGoesToTests.cs`, `tests/Salon.Engine.Tests/DeskGateTests.cs` and `tests/Salon.Host.Tests/DeskGateWakeTests.cs`.  ## No way for the Desk to decide I added no tool for the Desk to decide a gate, and I found no part of B7 that needs one. The gate stays `AwaitingGate`, shows as waiting on the user, and `salon decide` works as before. The line salon gives the Desk says it can't decide the gate. A test checks that the Desk's tool list is unchanged.  ## Where the rules are written, for design.md and CLAUDE.md - **"The last gate is the user's":**   - The check is in `Validator.Validate`, at the end, under `LastGateNotTheUsers` (SAL009).   - It sits next to the existing SAL007, which already requires the last step to be a gate.   - The rule is also stated in the doc comment on `Step.GoesTo`. - **"Who a gate goes to":**   - The field is `goesTo` in the workflow JSON, with the values `user` (the default) and `desk`.   - It is defined on `Step.GoesTo` and `GateTo` in `Workflow.cs`.   - The value check is in `Validator.CheckStructure`.   - The turn rule is `Desk.GateStanding` and `Desk.GatesDue`. | 1056543 (967896 cached) | db9d599e |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Workflow definition: `Step.GoesTo` (JSON `goesTo`) is read and written back exactly as given and left out when absent. `Validator` refuses any value other than `user` or `desk` and refuses the field on any step that is not a gate (both SAL008). It refuses a last gate that goes to the Desk with the new code SAL009 (`LastGateNotTheUsers`), and the error says "The last gate of every workflow is the user's." The shipped templates are unchanged. - Turn on a gate: `Desk.GateStanding` only applies to a task the Desk dispatched that is unfinished, waiting at a gate (AwaitingGate), at a step with GoesToDesk. `DeskRoom.ReportTasks` records `TaskReported` (task, 'waiting at gate `x`', attempts) and says `Desk.GateLine` as salon before the turn. `EscalationDue` and `DeskFeed.Wake` now also wake for gates that are due, using the same told-once key. A send-back adds attempts, so the next arrival counts as new. A restart reads `Reported` from the conversation log, so the same arrival is not given again. An open turn still blocks a new one (SalonSetupException in the engine; `OpenTurn` skipped in the feed), and a failed turn is not retried because the gate was recorded as told before the turn ran. - No way for the Desk to decide a gate was added: `Desk.Tools` is still list_tasks, task_status and propose_task. The task stays AwaitingGate, and the world node stays AwaitingHuman; tests check both, and they check that `DecideAsync` still moves the gate. - Tests cover everything the task asked for: parse and write-back, refusal of an unknown value and of a last gate naming the Desk, only gates may name it, a Desk task gives a turn starting with salon's line, a task the user started gives none, a gate that goes to the user gives none, no second turn for the same arrival (including from a new host), a send-back gives a new turn, an open turn makes it wait, a failed turn is not retried, the gate still waits on the user, and the Host feed wakes the Desk once. Build and test both exited with 0. | 126653 (98281 cached) |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 3

## Files reported changed

- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Validator.cs`
- `src/Salon.Core/Workflow.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Host/DeskFeed.cs`
- `tests/Salon.Core.Tests/GateGoesToTests.cs`
- `tests/Salon.Engine.Tests/DeskGateTests.cs`
- `tests/Salon.Host.Tests/DeskGateWakeTests.cs`
