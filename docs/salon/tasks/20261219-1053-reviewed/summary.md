---
task: 20261219-1053-reviewed
address: SAL-TK-605
workflow: reviewed
steps: SAL-PL-52d
stopped: reviewed
started: 2026-12-18T23:53:24Z
ended: 2026-12-19T01:05:11Z
branch: sal/tk-605
base: b3005b582ecc05614150d42b171c8dc0d2561105
tokens: 990924
by-model: claude-opus-5-5=230515, claude-sonnet-5-5=529894
budget: 0
---

# Task 20261219-1053-reviewed

## Task

> This is plan SAL-PL-52: pause, resume and abort. Read the plan first: `docs/salon/plans/SAL-PL-52-pause-resume-and-abort.md`, especially "Decided" (choices 94, 95, 96 and 306) and "The author's choices". The concept is `docs/salon/concepts/SAL-CN-15-pause.md`.
>
> What exists already:
> - The rule, in `src/Salon.Core/Pauses.cs`: `PauseNode`, `PauseSubject.*`, and `PauseHolds` with `Held`, `Own`, `Parents`, `Reasons` and `ResumeRefusal`.
> - The store, in `src/Salon.Engine/Pauses.cs`: `IPauses` and `PauseFile`. It does not store a Specialist's pause, which is the `Paused` of its activation and is moved by `SpecialistControls` (`src/Salon.Engine/SpecialistActivations.cs`).
> - The driver stops a held task and appends `TaskPaused` (`src/Salon.Engine/Driver.cs`, near line 1534). `Driver.ResumeAsync` (line 529) has `liftPause`.
> - `PlanRunner` and the agents' turns hold under a pause.
>
> What is wanted:
>
> 1. **Targets.** `salon pause <target>` and `salon resume <target>` take:
>    - a task id or address;
>    - a plan address;
>    - a Specialist's name;
>    - `repository`, for the one you are in;
>    - `desk`, for the repository's Desk;
>    - `owner <plan address>`, for a plan's owner.
>
>    Refuse, with a reason: a target that names no node; a finished task; a plan that is not approved, is finished or is declined; and a name that fits two nodes, such as a Specialist called `desk` or `repository`. Put the resolving of a target in one place that step SAL-PL-52e can use for `salon abort`.
>
> 2. **Pause.**
>    - Record the pause first, so nothing new starts.
>    - Then record as paused each task under the node that no process drives though it should be running (a stalled one). Take the task's lock to do so. Leave a driven task to its own driver, and a task that waits on the person as it is.
>    - Say what will still run to its safe point.
>    - Pausing the Desk or an owner touches no task.
>
> 3. **Resume.**
>    - Refuse under a paused parent, with `ResumeRefusal`, and lift nothing.
>    - Otherwise lift the node's own pause and no other.
>    - Start a detached process of its own for each task under the node that is paused or stalled and that no other pause holds. A task paused by itself stays paused.
>    - A task the server leaves stalled for the person (`TaskView.LeftStalled`) stays so.
>    - The existing budget, limit and running stops apply to each resumed task. One task that cannot be resumed does not stop the others, and is named.
>    - `salon resume <task-id>` keeps all it does today for stalled tasks and for tasks stopped at a budget or limit.
>    - With a server running, each task is driven once. `PlanRunner` also resumes stalled tasks and tasks whose provider limit has reset, so a second start must end harmlessly at the task's lock.
>
> 4. **Only a person's resume lifts a pause.** Today `salon resume <id>` always passes `liftPause: true` (`src/Salon.Cli/Program.cs`, line 281). `TaskLauncher` starts that same command (line 357) for callers that are not a person resuming that task: the server's automatic resumes through `MachineCommands.ResumeTaskAsync`, and a Specialist's repeated dispatch of a stalled task (`TaskLauncher.cs`, near line 267). Each could lift a pause the person set on the task. The processes that resuming a parent starts have the same risk. Give such callers a form that does not lift, so that only a person's own resume of that task lifts its pause.
>
> 5. **Specialists.** The pause and resume of a Specialist from `salon` and from the page's `src/Salon.Host/SpecialistCommands.cs` go through the same code, so resuming from either makes its delegated tasks go on.
>
> 6. **An unreadable `pauses.json`** refuses the command with the file's reason.
>
> 7. **Manual.** Update `docs/salon/manual/commands.md`.
>
> Out of scope: `salon abort` and the killing of processes (step SAL-PL-52e), and the toolbar (step SAL-PL-52g). Step SAL-PL-52f is changing the views of `src/Salon.Core`, `src/Salon.UI`, the feeds of `src/Salon.Host`, `SpecialistPictures.cs` and `src/Salon.Mock` at the same time, so leave those alone unless the build forces a change. The test double `InMemoryPauses` is in `tests/Salon.Engine.Tests`.
>
> Done when the solution builds, all existing tests pass, and new tests show:
> - each kind of target paused and resumed, and each refusal above;
> - a stalled task under a paused node recorded as paused, and a driven one named as still running to its safe point;
> - a resume under a paused parent refused with the parent named and nothing lifted;
> - resuming a plan starts its paused and stalled tasks, but not one paused by itself, held by another pause or left stalled for the person;
> - a budget or limit stop still holding a resumed task;
> - a repeated Specialist dispatch, and an automatic resume by the server, not lifting a task's own pause;
> - a Specialist resumed from the command and from `SpecialistCommands` both making its tasks go on;
> - a plan's owner paused, something happening in its plan meanwhile, and after `salon resume owner <plan address>` the owner being given its turn and told of it once.
>
> The step's line, as the user approved it: **Pause and resume commands.** `salon pause <target>` and `salon resume <target>` take the targets of Choice 96, `desk` for the repository's Desk and `owner <plan address>` for a plan's owner. A target that names no node, a finished task, a plan not approved, finished or declined, and a name that fits two nodes are refused. `pause` records the pause, records as paused each task under the node that no process drives though it should be running, and says what will still run to its safe point. `resume` is refused under a paused parent, lifts the node's own pause, and starts a process of its own for each task under the node that is paused or stalled and that no other pause holds; a task the server leaves stalled for the person stays so. The existing budget, limit and running stops apply to each resumed task. The pause and resume of a Specialist from `salon` and from the page's `SpecialistCommands` go through the same code, so a resumed Specialist's tasks go on. Changes `src/Salon.Cli`, `src/Salon.Engine`, `src/Salon.Host/SpecialistCommands.cs` and tests; updates `docs/salon/manual/commands.md`.
>
> This is step SAL-PL-52d of the plan in docs/salon/plans/SAL-PL-52-pause-resume-and-abort.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I've built `salon pause <target>` and `salon resume <target>` (step `SAL-PL-52d`) and ticked the step in the plan. The solution builds and the whole test run the check step uses passes.  - **Targets:** you can name a task, a plan, a Specialist, `repository`, `desk` or `owner <plan address>`. The refusals you listed are in place, including an unreadable `pauses.json`. The resolving lives in `src/Salon.Engine/PauseMoves.cs`, so `SAL-PL-52e` can reuse it for `salon abort`. - **Pause and resume:** stalled tasks under a paused node are recorded as paused. Resuming a node starts its paused and stalled tasks, each in its own detached process. - **A person's pause:** automatic server resumes and repeated Specialist dispatches now pass `--keep-pause`, so they no longer lift a pause you set on a task. - **Specialists:** the command and the page now pause and resume them through the same code. - **Manual:** `docs/salon/manual/commands.md` describes all of this.  **Not verified:** - No test drives a resumed paused task into a budget or spending limit. The tests only show that resuming a parent doesn't start tasks already stopped at a limit. - I didn't run real detached resume processes for a parent resume, with or without a server. The tests check the launched command through a stand-in.  `salon abort` (`SAL-PL-52e`) and the toolbar (`SAL-PL-52g`) were out of scope and are untouched. | 394874 | f84aa992 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: One bad plan log stops a resume after the pause is lifted   `PauseMoves.ResumeAsync` lifts the node's pause first and only then calls `Under(node)`. For each task of a plan, `Under` calls `SetAside`, which reads `new PlanLog(Root, plan).State()` with no guard. `PlanLog.Read` throws `JsonException` for a line it cannot parse, and `IOException` or `UnauthorizedAccessException` for a file it cannot read. So one unreadable log of any plan with an unfinished task makes `salon resume repository` (or a Specialist's resume) fail with the pause already lifted and no task started. Every paused task then stays Paused with nothing holding it. The server does not mend that: `StalledTasks` takes only Running tasks. Running the command again fails in the same way, and for a Specialist it is refused with "is not paused". The task asks that one task that cannot be resumed does not stop the others and is named.      `Pause` has the same fault: it records the pause and then throws from `Under`. An I/O error in `Record`, which catches only `TaskBusy`, also leaves the remaining stalled tasks unrecorded and the driven ones unnamed.      `StalledTasks.Due` guards this same read for each task. Do likewise here: catch per task, name the task, set `Failed`, and go on. Add a test with one unreadable plan log beside a task that should still be started. Found by reading the code, not by running it. - to fix: No test that a budget or limit holds a resumed task   The task's "Done when" asks for a new test showing "a budget or limit stop still holding a resumed task", and the author says there is none. `Resuming_a_plan_starts_its_paused_and_stalled_tasks_and_no_other` shows something else: tasks already at `BudgetExceeded` or `ProviderLimitReached` are not started. `TaskPauseTests` has no such case either.      Add a first-tier test on the simulated repository: a task is recorded as Paused, its budget or the spending limit is used up, the pause is lifted, and the resume ends in `BudgetExceeded` with no further agent step. - to fix: Owner test causes no news and checks none is told   The "Done when" asks for a plan's owner paused, something happening in its plan meanwhile, and after `salon resume owner <plan address>` the owner being given its turn and told of it once. `PauseHoldTests.A_paused_owner_is_given_its_turn_once_after_salon_resumes_it` has nothing happen in the plan. The fake `Asked` only notes `start TST-PL-1a` and writes nothing to the plan's log, so after the resume step a is still ready and the turn is the ordinary brief for a ready step. The test counts calls of `OwnerTurnAsync` and never looks at what the owner was told.      Make something happen while the owner is paused, such as a task of the plan escalating. After the resume and two looks of the server, assert through the test's `Owners` state that this matter was told exactly once. - to fix: A task target is not shown resumed, nor named by address   The "Done when" asks for each kind of target paused and resumed. `Each_kind_of_target_is_paused_and_resumed_by_the_command` leaves out the task. `A_task_is_paused_by_its_id_...` pauses one by id and then shows only that `--keep-pause` is refused. No test runs a person's `salon resume <task-id>` on a task with its own pause and sees the pause lifted and the task driven on. `TaskPauseTests` covers only `Driver.ResumeAsync(liftPause: true)`, below the routing this change added in `Program.ResumeNodeAsync`. No test pauses a task by its address, which `PauseMoves.Resolve` handles in a branch of its own.      Extend the existing task test: after the refused `--keep-pause`, run `resume t --wait` and assert that the pause is gone and `TaskResumed` is recorded. Add a pause by task address. - follow-up: A Specialist's pause or resume cannot be repeated   `PauseMoves` takes a second pause or resume of a plan or the repository and goes through its tasks again. For a Specialist it returns the refusal of `SpecialistControls` ("is already paused", "is not paused") before looking at any task. So where a Specialist's resume could not start one of its tasks, that task can only be resumed by its id, while the same command on a plan would try again. SAL-PL-52e wants a repeated abort to try again, so it will meet this too. - follow-up: resume hides why a target could not be resolved   `Program.ResumeNodeAsync` swallows every exception from `Resolve` where one word is given, and passes the command on as the resume of a task. Where `specialists.json` cannot be understood, `salon resume repository` is therefore treated as the resume of a task called `repository`, and the file's own reason is lost. `salon pause repository` does say it. The same method tells refusals apart by how their text begins ("'x' names no", "Task '"), so rewording a message would change the routing. - unverified: Real detached resumes beside a running server   I ran the process-tier tests of `PauseCommandLaunchTests` with the pause, launcher and Specialist turn tests, and all passed. They check the launched arguments through the stand-in. Nothing run here starts real processes for several tasks while a server also resumes them. That each task is driven once rests on reading the task's lock. | 292406 |  |
| implement | 2 | claude-sonnet-5-5 | passed: `salon pause <target>` and `salon resume <target>` are built (step `SAL-PL-52d`, ticked in the plan), and the four "to fix" findings from review are dealt with. The solution builds, and the pause, limit and Specialist turn tests I selected pass. I didn't run the whole suite.  **What the commands do** - **Targets:** a task id or address, a plan, a Specialist, `repository`, `desk` or `owner <plan address>`. The refusals you listed are in place, including an unreadable `pauses.json`. The resolving lives in `src/Salon.Engine/PauseMoves.cs`, so `SAL-PL-52e` can reuse it for `salon abort`. - **Pause and resume:** pausing records stalled tasks as paused and names the ones still running to their safe point. Resuming starts paused and stalled tasks, each in its own detached process. - **A person's pause:** automatic server resumes and repeated Specialist dispatches pass `--keep-pause`, so they don't lift a pause you set on a task. - **Specialists:** the command and the page pause and resume them through the same code. - **Manual:** `docs/salon/manual/commands.md` describes all of this.  **Fixed since review** - **Unreadable plan log:** one bad log no longer stops a pause or resume part-way. The affected task is named, the command reports failure, and the other tasks are still handled. - **Limit after a pause:** a new test shows a resumed task stopping at a spending limit used up while it was paused, with no further agent step. - **Owner test:** a task of the plan now escalates while the owner is paused. The test checks the owner gets its turn and is told of it once. - **Task target:** the test now shows your own `salon resume <task-id>` lifting the pause and driving the task on, and pausing by task address.  **Not verified:** no test starts real detached resume processes while a server is also resuming. The launched command is checked through a stand-in.  **Left undone** (review follow-ups, not needed for this step) - A Specialist that's already paused or resumed refuses a repeat, so a task it failed to start has to be resumed by id. This will matter for `SAL-PL-52e`. - If `specialists.json` is unreadable, `salon resume repository` loses the file's reason and is treated as resuming a task called `repository`.  `salon abort` (`SAL-PL-52e`) and the toolbar (`SAL-PL-52g`) were out of scope and are untouched. | 135020 | 4f823c50 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - follow-up: A Specialist's pause or resume cannot be repeated   `PauseMoves` goes through the tasks again on a second pause or resume of a plan or the repository. For a Specialist it returns the refusal of `SpecialistControls` ("is already paused", "is not paused") before looking at any task. A task its resume could not start can then only be resumed by its id. SAL-PL-52e wants a repeated abort to try again, so it has to settle this. - follow-up: resume hides why a target could not be resolved   `Program.ResumeNodeAsync` swallows every exception where one word is given and passes the command on as the resume of a task. With an unreadable `specialists.json`, `salon resume repository` therefore speaks of a task called `repository`, while `salon pause repository` gives the file's reason. The method also tells refusals apart by how their text begins, so rewording a message in `PauseMoves.Resolve` would change the routing. - follow-up: A task whose own log is unreadable is passed over unnamed   The new guard names a task whose plan's log cannot be read. Where the task's own `events.jsonl` cannot be read, `TaskStates.Read` gives null and `PauseMoves.Under` leaves the task out, so neither `salon pause repository` nor `salon resume repository` mentions it and the exit code is 0. The other tasks are still seen to. For the repository, such a task could be named. Found by reading the code. - follow-up: SAL-CN-15 still says pause is not built   `docs/salon/concepts/SAL-CN-15-pause.md` opens with "Not built yet: SAL-PL-52 builds it". Pause and resume now work from the command line. SAL-PL-52e updates this concept and should correct the line when abort is built. - unverified: Real detached resumes beside a running server   The process-tier `PauseCommandLaunchTests` pass, and check the launched arguments through the stand-in. No test run here starts real processes for several tasks while a server also resumes them. That each task is driven once rests on reading `Driver.ResumeAsync`, which takes the task's lock first. | 168624 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `9AAA0C8087A4A285`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,697 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 8,699 tests passed

## Tool calls

- implement attempt 1: `read_file` 56, `search_files` 43, `build` 4, `test` 6, `plan_step` 1, 5 refused
- review attempt 1: `read_file` 15, `search_files` 13, `test` 1, 4 refused
- implement attempt 2: `read_file` 14, `search_files` 31, `list_files` 1, `build` 1, `test` 2, 3 refused
- review attempt 2: `read_file` 11, `test` 2, `search_files` 7, 3 refused

## Session compressions

- implement attempt 1: 2

## Loops

- review back to implement, iteration 1

## Brought up to date

- b3005b58 on sal/pl-52 merged into its work as b7906e51, and its base from there

## Friction

- refused: implement attempt 1: `read_file` refused 3 times: "Give a path listed by list_files."
- refused: implement attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 40 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused 3 times: "This file has 4 part(s). Give part from 1."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 2: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 2: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: review attempt 2: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- follow-up: A Specialist's pause or resume cannot be repeated   `PauseMoves` goes through the tasks again on a second pause or resume of a plan or the repository. For a Specialist it returns the refusal of `SpecialistControls` ("is already paused", "is not paused") before looking at any task. A task its resume could not start can then only be resumed by its id. SAL-PL-52e wants a repeated abort to try again, so it has to settle this. - follow-up: resume hides why a target could not be resolved   `Program.ResumeNodeAsync` swallows every exception where one word is given and passes the command on as the resume of a task. With an unreadable `specialists.json`, `salon resume repository` therefore speaks of a task called `repository`, while `salon pause repository` gives the file's reason. The method also tells refusals apart by how their text begins, so rewording a message in `PauseMoves.Resolve` would change the routing. - follow-up: A task whose own log is unreadable is passed over unnamed   The new guard names a task whose plan's log cannot be read. Where the task's own `events.jsonl` cannot be read, `TaskStates.Read` gives null and `PauseMoves.Under` leaves the task out, so neither `salon pause repository` nor `salon resume repository` mentions it and the exit code is 0. The other tasks are still seen to. For the repository, such a task could be named. Found by reading the code. - follow-up: SAL-CN-15 still says pause is not built   `docs/salon/concepts/SAL-CN-15-pause.md` opens with "Not built yet: SAL-PL-52 builds it". Pause and resume now work from the command line. SAL-PL-52e updates this concept and should correct the line when abort is built. - unverified: Real detached resumes beside a running server   The process-tier `PauseCommandLaunchTests` pass, and check the launched arguments through the stand-in. No test run here starts real processes for several tasks while a server also resumes them. That each task is driven once rests on reading `Driver.ResumeAsync`, which takes the task's lock first."

## Files reported changed

- `docs/salon/manual/commands.md`
- `src/Salon.Cli/Composition.cs`
- `src/Salon.Cli/MachineCommands.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Cli/TaskLauncher.cs`
- `src/Salon.Engine/EngineServices.cs`
- `src/Salon.Engine/PauseMoves.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Host/SpecialistCommands.cs`
- `tests/Salon.Engine.Tests/LimitDrivingTests.cs`
- `tests/Salon.Engine.Tests/PauseMovesTests.cs`
- `tests/Salon.Host.Tests/PauseCommandLaunchTests.cs`
- `tests/Salon.Host.Tests/PauseHoldTests.cs`
- `tests/Salon.Host.Tests/SpecialistTurnTests.cs`
