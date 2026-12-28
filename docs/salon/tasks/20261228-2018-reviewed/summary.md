---
task: 20261228-2018-reviewed
address: SAL-TK-1092
workflow: reviewed
steps: SAL-PL-98f
stopped: reviewed
started: 2026-12-28T09:18:19Z
ended: 2026-12-28T13:09:56Z
branch: sal/tk-1092
base: 345a1ce13049fcad100e732fad57fd3ff9ccba66
tokens: 1657857
by-model: claude-opus-5-6=391716, claude-sonnet-5-6=874425
budget: 0
---

# Task 20261228-2018-reviewed

## Task

> Read step SAL-PL-98f whole in `docs/salon/plans/SAL-PL-98-forks-hold-work-and-stale-ones-close.md`: it has three paragraphs, and the last names the failures your tests must catch. Read "The author's choices" there too.
>
> ## What is settled
>
> - What a fork stops in a running task (question 120): "The step running now finishes and no further step starts, the same safe point a pause uses. The task says which fork holds it, and goes on by itself once the fork is answered or closed."
> - Approving held work (question 121): "Approve is refused and names the fork and leads to it. Send back, decline and drop still work." A plan's first approval stays allowed. Gates and landings are refused, "since approving them merges work at once". Approving a change to a plan is not held.
> - When a hold ends: "after the person answers a fork, what it held stays held until the turn in which the agent is given that answer has ended".
> - Nothing is written to `pauses.json`: the hold is read from the conversation logs. `salon resume` cannot pass a fork.
>
> Not in this step: Dismiss, Release, counting a hold as waiting on the person, and closing overtaken forks. Those are SAL-PL-98g.
>
> ## Start here
>
> `src/Salon.Engine/ForkHolds.cs`, merged by SAL-PL-98e, already judges what a fork holds. Use it; add no second rule and no second wording.
> - `OnTask(taskId)` covers the task, its plan, its plan step and the proposal it started from. It throws where the conversations cannot be read. As with a pauses file, unreadable must never be taken as "not held".
> - `Look()` reads once and answers for many addresses. It is not asked about a task's address, so see what `OnTask` adds before using it for tasks. A server round should read once, not once per task, and only where there is something to ask about.
> - `ForkHoldWords` has the words, including those for a fork answered but not yet acted on.
> - `ForkHoldsFactory` (`Factories.cs`) makes the reader. `src/Salon.UI/Components/ForkWaits.razor` draws the addresses that open a fork in the bar.
>
> `RegisteredThingsSourceTests` failed the last step's first attempt: do not read the system clock directly, and make these classes only through their registered factories.
>
> ## The driver (`src/Salon.Engine/Driver.cs`)
>
> It has no fork reader yet.
> - `DriveAsync`: the first case of the switch pauses before a `RunStep` where `PausedBy()` holds. The fork's hold belongs beside it. A pause and a fork may hold at the same time.
> - `ResumeAsync`: refuse with the fork's address before the task's own pause is lifted and before anything is recorded. Its later branches also resume after a limit, a raised budget or a merge; none may pass a fork.
> - `DecideAsync`: the `if (approve)` block refuses before the decision is recorded, so the gate stays open. The fork's refusal goes there, and sending back and declining do not pass through it.
> - I did not read the places where a task waits for its turn or for the machine. A pause is noticed there (see the tests below), so find them and treat a fork the same.
> - `TaskPaused` (`Events.cs`) carries `Held` and `Aborted`; `TaskState` keeps neither. The state must be able to tell a task that forks alone paused from one a person paused or aborted. Old logs must still fold.
>
> ## Going on by itself
>
> `PauseMoves.ResumeAsync` starts the paused and stalled tasks under a node when its pause is lifted. It must not start one a fork holds. Mind this case: a person pauses a plan, a fork then opens on its task, and the person resumes the plan. The task stays held by the fork, its log says only that a pause stopped it, and nobody will resume it unless the round does once the fork lets go.
>
> `src/Salon.Host/PlanRunner.cs` needs the new resume of tasks a fork held.
> - It runs `salon resume`, which lifts a task's own pause. So never ask it for a task a pause holds (`PausedTask`) or one the person aborted.
> - Space repeated asks with `PlanScheduler.Patience`, as the neighbouring resumes do.
> - `ResumeAsync` (limits), `ResumeStalledAsync` and the raised-budget resumes check `PausedTask` only, as does `AskHeld` for an owner's retry, update and added budget. Look at each for a fork. `ResumeStalledAsync` asks for a task once and then drops it from its list, so a held task asked for there would be lost.
>
> ## Landings
>
> `PlanLandings.Approve` has no fork reader. Refuse beside the `Unanswered` refusal, which comes after the return for a landing that is already approved: such a landing must still merge. Both a fork on the whole plan and one on a step being landed count. It has two callers: `PlanCheck.cs` in `src/Salon.Cli` and `PlanMoves.cs` in `src/Salon.Host`.
>
> ## The page and the words
>
> The second paragraph of the step says what is shown and where. Beyond it:
> - These say what a paused task waits for, and would mislead for a fork: `Desk.cs` ("paused, waiting to be resumed"), `Acts.cs`, `TaskDetail.razor`, `PausedBy` in `WorldView.cs`, `ITaskCommands.cs` (archiving), and what `Program.cs` prints when a run ends paused.
> - `FolderTaskFeed` keeps a view while nothing moved. In SAL-PL-98e that left a stale reason after a fork was answered, until it looked again where an answered fork holds. The same can happen for tasks and gates.
> - The mock scene `held-by-fork` (`Scenes.cs`) shows held proposals and steps. Add a held task, a held gate, a held landing and one whose fork is answered but not acted on. Look at them in a browser, in the light and dark themes and a narrow window, and press an address to see that the fork opens.
>
> While in those files, put right the comments left by SAL-PL-98e that still say only the Desk's proposals are held: two in `PlanRunner.cs` (near the top and near line 435) and the summary of `StartHeldAsync` in `MachineCommands.cs`.
>
> ## Tests to copy
>
> - `tests/Salon.Engine.Tests/TaskPauseTests.cs`: `A_step_under_way_ends_and_the_next_waits_until_the_task_is_resumed_by_name`, `A_task_waiting_to_start_is_paused_where_it_waits`, `A_check_waiting_for_the_machine_is_paused_where_it_waits_and_runs_after_the_resume`, `A_pauses_file_that_cannot_be_read_stops_the_task_with_its_reason`. `A_gate_is_approved_and_merged_while_the_task_is_paused` shows the difference: a pause does not stop a gate, and must go on not stopping it; a fork does.
> - `tests/Salon.Engine.Tests/ForkHoldsTests.cs`: its fixture sets up the time between an answer and the end of the agent's turn.
> - `tests/Salon.Host.Tests/PauseHoldTests.cs`: `A_stalled_task_and_one_whose_limit_reset_are_resumed_once_after_resume` and `A_landings_checks_and_its_gate_wait_through_a_pause_and_an_approved_landing_still_merges`.
> - `StatusPauseTests.cs` for `salon status`, and `tests/Salon.UI.Tests/PauseToolbarTests.cs` for the toolbar.
>
> ## Done when
>
> - Each failure named in the step's third paragraph has a test that would fail on it, and so does the case above of a plan resumed while a fork holds its task.
> - The documents the step names say what the code now does.
> - Your account says what you saw in a browser and what you did not.
>
> The step's line, as the user approved it: **Holds on running tasks and approvals.** `Driver` stops a held task before its next step, where it looks for a pause, and records `TaskPaused` with the fork's address as a reason and in a field of its own. A task is held by a fork that names the task, its plan, or a step in its `PlanSteps`. The server's round resumes a task that was paused for forks alone, once none holds it, so not before the agent's turn on an answer has ended well. A task that the person paused or aborted stays paused. A held task, gate or landing whose fork is answered also says that the agent has still to act on the answer, and why no turn is coming. `Driver.DecideAsync` refuses to approve the gate of a held task, and `PlanLandings.Approve` refuses a landing whose plan or landed steps are held; each refusal names the fork. Sending back and declining still work. `salon status` says of a held task which fork holds it, and `salon resume` of a task that a fork holds says the same and resumes nothing.
>
> This is step SAL-PL-98f of the plan in docs/salon/plans/SAL-PL-98-forks-hold-work-and-stale-ones-close.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: SAL-PL-98f is built and ticked. Forks now hold running tasks, gates and landings, and the 5,299 tests in the last selected run passed.  - **Running tasks:** a held task stops before its next step, and the server's round resumes it once no fork holds it. A task you paused or aborted stays paused. - **Approvals:** approving a held gate or landing is refused and names the fork. Send back and decline still work. - **What you see:** `salon status`, the refusal from `salon resume`, and the page say "Held by". - **Tests and documents:** each failure named in the step has a test, including a plan resumed while a fork holds its task. The documents the step names are updated.  **A bug I found in the browser:** "Approve" on a held gate was still clickable, because the task toolbar ignored an act's disabled state. It's fixed and has a test.  **In the browser**, using the `held-by-fork` scene, I saw:  \| View \| Theme and width \| \| --- \| --- \| \| Held landing \| light, wide \| \| Held task \| light, wide \| \| Held gate, fork answered but not acted on \| light wide, dark at 390px \|  Pressing a fork address opened that choice in the bar. I didn't look at the held task or landing in the dark theme or a narrow window.  **Not verified:** - **No test yet:**   - the server leaving a held task alone after a limit reset, a stall, a raised budget, or an owner's retry, update or added budget;   - the `salon status` line for a held task;   - the page refreshing after a fork is answered. - **Not run for real:** `salon status`, `salon resume` and the server's round ran only against simulated repositories. Tests tagged `process`, `slow`, `live` or `flaky` didn't run.  Checks on a plan's branch still wait only for pauses, not forks. I left that because the step is about tasks, and the landing those checks lead to is refused while held. | 706640 | dddc1394 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: `salon resume` leaves out why no turn is coming   `ForkHolds.StoppingTask` (src/Salon.Engine/ForkHolds.cs:150) reads with `stalls: false`, and its result is what the person is shown: `Driver.ResumeAsync` (Driver.cs:599) and `PauseMoves.ResumeAsync` (PauseMoves.cs:621-623 and 677-680) print `ForkHoldWords.HeldBy(...)` of it. Where the fork is answered and the agent's turn failed, `salon status` says "answered; the agent has still to act on the answer, and no turn is coming: its turn failed", and `salon resume` stops after "answer". The step says that `salon resume` of a held task "says the same", and commands.md ("A task that a fork holds...") now promises it. The same reason is missing from the refusal of a gate (Driver.cs:687-690) and of a landing (PlanLandings.cs:69, `conversations.Look()`). Read the stalls where the result is shown to a person. The checks at safe points and the 2 s polling in `Stopped()` need only the addresses and can stay as they are. Add an assertion on the reason in the refusal: ForkHoldDriverTests checks only for "Held by". - to fix: Wrong advice when a pause and a fork both hold a task   src/Salon.Cli/Program.cs:1851-1853 prints "salon's server resumes it once no fork holds it" whenever `result.Forks` is set. `Stopped()` (Driver.cs:1787-1791) sets `Forks` also when a person's pause, or a paused parent, holds the task as well. Such a task is not `ForForksAlone`, so `ForkHolds.Released()` leaves it out and the server never resumes it. The person is told to wait for something that does not come, and the pause is not mentioned. Print that sentence only for a task that forks alone paused; otherwise name the pause too and say that it must be resumed. - to fix: An unreadable conversation is not read again   In `ReadForks` (src/Salon.Host/FolderTaskFeed.cs, about 1340-1395), when the conversations cannot be read `look.On(id)` gives nothing to name, so the last known holds are kept, but `_forksRead` is still set to the current stamp. The next rounds then return early until a conversation's log or a task moves, or the 5 s look applies, which it does only where an answered fork was already shown. After one brief read failure, a task newly held by an open fork can go without "Held by", with "Approve" on, for as long as nothing else is written. The engine still refuses the approval, so nothing merges wrongly. Do not keep the stamp when the read failed. - follow-up: Parts of the server's round and page have no test   The author says so too. No test covers: the round leaving a held task alone after a limit resets, after a stall, after a raised budget or at an owner's ask; the "Held by" line of `salon status` for a task; the page changing when a fork is answered; or a fork that arrives while a task waits for its turn or a check waits for the machine (`AdmitAsync` and `WatchWaitAsync` in Driver.cs). By reading, each of these does check forks. The failures the step names in its last paragraph do have tests. - follow-up: Holds are read in full, often   `ForkHolds.OnTask` makes a new `TaskStates` on every call, so it folds the task's whole log each time. `ReadForks` does this for every unfinished task whenever any task moves, as often as every 500 ms, and twice for a held one (`Holds`, then `On`). A driver that waits for its turn or for the machine reads all conversations again every 2 s. I did not measure the cost. Sharing one `TaskStates` per look, as `Released()` does, would remove most of it. | 445946 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: SAL-PL-98f is built and ticked: forks now hold running tasks, gates and landings. The build passes, and the 570 tests I last selected passed.  **What it does** - **Running tasks:** a held task stops before its next step, and the server's round resumes it once no fork holds it. A task you paused or aborted stays paused, and so does the case where you resume a plan while a fork holds its task. - **Approvals:** approving a held gate or landing is refused and names the fork. Send back and decline still work. - **What you see:** `salon status`, `salon resume` and the page say "Held by". The documents the step names are updated.  **Fixed after the review** - **Why no turn is coming:** refusals from `salon resume`, gate approval and landing approval now give the reason for an answered fork, such as "its turn failed". - **Pause and fork together:** the message after a run no longer says the server will resume the task. It names the pause and says it must be resumed too. - **Unreadable conversation:** the task page now reads it again on the next look, instead of waiting for something new to be written. I checked that its test fails without the fix.  The review's follow-up about missing tests is partly covered: the `salon status` "Held by" line and the task page updating after an answer are now tested.  **Seen in a browser** (scene `held-by-fork`, during the first attempt; this attempt didn't change the page's layout or scripts):  \| View \| Theme and width \| \| --- \| --- \| \| Held landing \| light, wide \| \| Held task \| light, wide \| \| Held gate, fork answered but not acted on \| light and wide; dark at 390px \|  Pressing a fork address opened that choice in the bar. There I found that "Approve" on a held gate could still be clicked; that is fixed and has a test. I didn't look at the held task or landing in the dark theme or a narrow window.  **Not verified** - **No test:**   - The server leaving a held task alone after a limit reset, a stall, a raised budget, or an owner's retry, update or added budget.   - A fork arriving while a task waits for its turn, or a check waits for the machine. - **Not run for real:** `salon status`, `salon resume` and the server's round ran only against simulated repositories. Tests tagged `process`, `slow`, `live` or `flaky` didn't run.  **Left as it was** - Checks on a plan's branch still wait only for pauses, not forks. The step is about tasks, and the landing those checks lead to is refused while held. - Fork holds are read in full quite often. I haven't measured the cost, and it is in the report as a follow-up. | 167785 | 73a49505 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: Server's round leaving held tasks alone has no test   Still open from the last review, and the author says so. No test covers `PlanRunner` leaving a fork-held task alone after a limit resets (`ResumeAsync`), after a stall (`ResumeStalledAsync`), after a raised budget, or at an owner's retry, update or added budget (`AskHeld`). Nor is there one for a fork that arrives while a task waits for its turn (`AdmitAsync`) or a check waits for the machine (`WatchWaitAsync`) in `Driver.cs`. By reading, each of them asks for forks, and a held stalled or raised task stays on its list. `PauseHoldTests` and `TaskPauseTests` have the pause versions to copy. - follow-up: A task log that cannot be read hides a plan's fork   `ForkHolds.OnTask` (src/Salon.Engine/ForkHolds.cs) takes the task's plan and steps from `TaskStates.Read`, which answers null where the task's log cannot be read. The task is then judged only by its own address and its proposal, so a fork on its plan or step counts as not holding it. Unreadable conversations are refused properly; this is the one unreadable input that is not. It needs a failed read of a log the driver has just read itself, so it is unlikely. `OnTask` came with SAL-PL-98e, but the driver and the gate now rely on it. Refusing where the state is null would close it. - follow-up: Each look at a task's forks folds its whole log   Still open from the last review; not measured. `OnTask` makes a new `TaskStates` for each call. `ReadForks` in `FolderTaskFeed.cs` does this for every unfinished task whenever any task moves, and twice for a held one (`Holds`, then `On`). A driver that waits for its turn or for the machine reads every conversation again at each poll. Sharing one `TaskStates` per look, as `Released()` keeps one, would remove most of it. - unverified: Holds were not run with a real salon and server   The tests use the simulated repository, and the page was seen only as the made-up scene `held-by-fork`. No tool here starts a real server. To check on an installed build: have a Desk put a fork that holds a running task. Expect the task to stop after its present step, and `salon status` and `salon resume <task>` to say "Held by" with the fork's address. Answer the fork: expect the task to stay paused until the Desk's turn has ended well, and then to go on by itself. SAL-PL-98j asks the person for much of this. | 337486 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `D6FCBA3692F9235D`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 2 tests passed. It failed, then passed unchanged: run again were Salon.UI.Tests.FeedbackModalTests.The_dialog_opens_before_it_is_known_whether_a_repository_is_named_and_sends_if_that_fails alone.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 12,528 tests passed

## Tool calls

- implement attempt 1: `read_file` 103, `search_files` 113, `build` 5, `look` 9, `test` 6, `list_files` 1, `plan_step` 1, 3 refused
- review attempt 1: `read_file` 31, `search_files` 21, `build` 1, `test` 1, `look` 11, 1 refused
- implement attempt 2: `read_file` 19, `search_files` 36, `test` 6, `report` 1, `build` 1
- review attempt 2: `read_file` 23, `search_files` 12, `build` 1, `look` 4, `test` 1

## Session compressions

- implement attempt 1: 3
- review attempt 1: 1

## Loops

- review back to implement, iteration 1

## Budget

- stopped at the budget of plan SAL-PL-98: 8767914 of 8125000 weighted tokens

## What the human did

- had the task go on after it stopped at the repository's limit, a Specialist's cap or its plan's budget

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give limit as a whole number of 1 or more."
- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- compressed: implement attempt 1: session compressed 3 times; tokens before each: 170731, 164956, 169744
- refused: implement attempt 1: `read_file` refused once: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- stopped: stopped at the budget of plan SAL-PL-98
- waited: the budget stop stood 2 h 34 min until it was acted on
- refused: review attempt 1: `read_file` refused once: "This file has 7 part(s). Give part from 1."
- review finding: review attempt 2: passed with findings: "- follow-up: Server's round leaving held tasks alone has no test   Still open from the last review, and the author says so. No test covers `PlanRunner` leaving a fork-held task alone after a limit resets (`ResumeAsync`), after a stall (`ResumeStalledAsync`), after a raised budget, or at an owner's retry, update or added budget (`AskHeld`). Nor is there one for a fork that arrives while a task waits for its turn (`AdmitAsync`) or a check waits for the machine (`WatchWaitAsync`) in `Driver.cs`. By reading, each of them asks for forks, and a held stalled or raised task stays on its list. `PauseHoldTests` and `TaskPauseTests` have the pause versions to copy. - follow-up: A task log that cannot be read hides a plan's fork   `ForkHolds.OnTask` (src/Salon.Engine/ForkHolds.cs) takes the task's plan and steps from `TaskStates.Read`, which answers null where the task's log cannot be read. The task is then judged only by its own address and its proposal, so a fork on its plan or step counts as not holding it. Unreadable conversations are refused properly; this is the one unreadable input that is not. It needs a failed read of a log the driver has just read itself, so it is unlikely. `OnTask` came with SAL-PL-98e, but the driver and the gate now rely on it. Refusing where the state is null would close it. - follow-up: Each look at a task's forks folds its whole log   Still open from the last review; not measured. `OnTask` makes a new `TaskStates` for each call. `ReadForks` in `FolderTaskFeed.cs` does this for every unfinished task whenever any task moves, and twice for a held one (`Holds`, then `On`). A driver that waits for its turn or for the machine reads every conversation again at each poll. Sharing one `TaskStates` per look, as `Released()` keeps one, would remove most of it. - unverified: Holds were not run with a real salon and server   The tests use the simulated repository, and the page was seen only as the made-up scene `held-by-fork`. No tool here starts a real server. To check on an installed build: have a Desk put a fork that holds a running task. Expect the task to stop after its present step, and `salon status` and `salon resume <task>` to say "Held by" with the fork's address. Answer the fork: expect the task to stay paused until the Desk's turn has ended well, and then to go on by itself. SAL-PL-98j asks the person for much of this."

## Files reported changed

- `docs/salon/concepts/SAL-CN-10-gate.md`
- `docs/salon/concepts/SAL-CN-15-pause.md`
- `docs/salon/concepts/SAL-CN-2-task.md`
- `docs/salon/manual/commands.md`
- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Cli/MachineCommands.cs`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Cli/StatusCommand.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/PlanDoing.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/EngineServices.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/ForkHolds.cs`
- `src/Salon.Engine/PauseMoves.cs`
- `src/Salon.Engine/PlanActivityReading.cs`
- `src/Salon.Engine/PlanLandings.cs`
- `src/Salon.Engine/StalledTasks.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Host/PlanMoves.cs`
- `src/Salon.Host/PlanRunner.cs`
- `src/Salon.Mock/MockTask.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Acts.cs`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/Components/TaskDetail.razor`
- `src/Salon.UI/Components/Toolbar.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `tests/Salon.Engine.Tests/BoardPostsTests.cs`
- `tests/Salon.Engine.Tests/ForkHoldDriverTests.cs`
- `tests/Salon.Engine.Tests/GateShowTests.cs`
- `tests/Salon.Engine.Tests/PlanSummaryTests.cs`
- `tests/Salon.Engine.Tests/PlanTickLandingTests.cs`
- `tests/Salon.Engine.Tests/TestEngine.Plans.cs`
- `tests/Salon.Engine.Tests/TestEngine.cs`
- `tests/Salon.Host.Tests/PlanRunnerTests.cs`
- `tests/Salon.UI.Tests/PauseToolbarTests.cs`
