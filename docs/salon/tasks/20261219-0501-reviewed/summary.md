---
task: 20261219-0501-reviewed
address: SAL-TK-601
workflow: reviewed
steps: SAL-PL-52c
stopped: reviewed
started: 2026-12-18T18:01:04Z
ended: 2026-12-18T23:50:30Z
branch: sal/tk-601
base: 217902bc785931be4c91ed2710fb7a16f57c06bf
tokens: 1030391
by-model: claude-opus-5-5=273458, claude-sonnet-5-5=483475
budget: 0
---

# Task 20261219-0501-reviewed

## Task

> This is plan SAL-PL-52: pause, resume and abort. Read the plan first: `docs/salon/plans/SAL-PL-52-pause-resume-and-abort.md`, especially "Decided" (choices 93, 94, 95 and 306) and "The author's choices". The pause concept is `docs/salon/concepts/SAL-CN-15-pause.md`.
>
> What the earlier steps built:
> - **SAL-PL-52a, the rule and the store.**
>   - `src/Salon.Core/Pauses.cs` has `PauseNode`, `PauseSubject.Plan/Desk/Owner/Specialist/Repository/Task` and `PauseHolds` with `Held`, `Own`, `Parents` and `ResumeRefusal`.
>   - `src/Salon.Engine/Pauses.cs` has `IPauses` and `PauseFile`. They are given through `PausesMaker` in `EngineServices.cs`, `Factories.cs` and `src/Salon.Cli/Program.cs`.
>   - A Specialist's pause is the `Paused` of its activation.
> - **SAL-PL-52b, the driver.** A task's driver now stops at a pause, and a paused task is in the state Paused.
>
> This step makes the server and the agents' turns hold at a pause. Each item below is a requirement of the step.
>
> 1. **`PlanRunner` (`src/Salon.Host/PlanRunner.cs`).** Under a paused plan or repository, `PlanRunner` must do none of these:
>    - start a ready step;
>    - resume a stalled task (`ResumeStalledAsync`);
>    - resume a task whose provider limit has reset;
>    - act on what an owner or the Desk asked for (`brief`, `mend`, `retry_task`, `add_budget`, `update_task` and the like);
>    - run the checks of a plan's branch or landing (`CheckAsync` → `PlanScheduler.CheckAsync`);
>    - give an owner or a Specialist a turn.
>
>    A paused repository also gives no Desk turn. A landing the person approved still merges.
>
> 2. **Commands.** `salon desk turn`, `salon desk say`, `salon plan owner`, `salon specialist turn` and `salon specialist say` hold the same way (`src/Salon.Cli/Program.cs`).
>
> 3. **A pause holds a turn as a used-up spending limit does.** The Desk's, owners' and Specialists' turns are already held back by a refusal from the spending limit: see `SpendingLimit.StandingRefusal` (`src/Salon.Engine/SpendingLimit.cs`) and how `DeskRoom`, `OwnerRoom`, `SpecialistRoom` and `OwnerNews.cs` treat it. Follow that path. While a turn is held:
>    - a message to the held agent is kept, and answered after Resume;
>    - no turn is recorded as refused;
>    - nothing is passed up because a turn was not given.
>
>    A paused Specialist's matters still pass up, as today. So do the matters of a Desk or an owner that is paused on its own.
>
> 4. **What waited is done after Resume, each thing once.**
>    - A held turn is told what it would have been told.
>    - A ready step starts.
>    - The checks that were owed run.
>    - Nothing is recorded as refused or failed because of the pause.
>    - A step's owner brief is not given up because of a pause. In `OwnerNews` (Holds and Briefed, SAL-CN-12), a ready step and a gate wait for an owner's turn. A plan or repository pause must keep that wait, not time it out or fall back to the step's line.
>
> 5. **The Desk or one plan's owner paused on its own** (`PauseKind.Desk`, `PauseKind.Owner`) gets no turn, from the server or from a command.
>    - The tasks and ready steps of the repository and the plan go on.
>    - No ready step and no gate waits for a paused owner. The step starts with its approved line, and the gate is put to the person, as happens today where an owner's turn cannot be given.
>    - What happened meanwhile is told to the owner after Resume.
>    - A proposal of a paused Desk can still be approved.
>
> 6. **A pauses file that cannot be read** stops new work and turns with its reason. It is never read as "nothing is paused". Do not let `catch (SalonSetupException)` blocks swallow it.
>
> 7. **Docs.** Update `docs/salon/manual/server.md`, `docs/salon/concepts/SAL-CN-7-plan.md` and `docs/salon/concepts/SAL-CN-12-plan-owner.md`. Touch SAL-CN-15 only if it disagrees with what you build.
>
> Out of scope, done by later steps:
> - the `salon pause` and `salon abort` commands, and killing processes (steps d and e);
> - the page (steps f and g).
>
> Do not edit `src/Salon.UI`. Do not edit the views or feeds that step f changes, unless a compile change forces it.
>
> Use `InMemoryPauses` for first-tier tests where it fits.
>
> **Done when:**
> - The solution builds, and all existing tests pass.
> - New tests on the simulated repository show each of the following held under a pause and then done once after Resume:
>   - a ready step;
>   - a stalled task;
>   - a task whose provider limit reset;
>   - an owner's request;
>   - the checks of a branch;
>   - an owner turn, a Specialist turn and a Desk turn, from the server and from the commands.
> - The same tests show that nothing is recorded as refused or failed.
> - They show that an owner's brief is not given up under a plan pause.
> - They show that a paused owner's plan still starts its ready steps with their lines, and puts its gates to the person.
> - They show that a Desk paused on its own gets no turn while the repository's tasks go on.
> - They show that a new server over the same files still holds all of these.
>
> The step's line, as the user approved it: **Server and agent turns hold at a pause.** Under a paused node `PlanRunner` starts no ready step, resumes no stalled task and no task whose provider limit has reset, does nothing an owner or the Desk asked for, runs no checks of a plan's branch or landing, and gives no owner or Specialist turn. A paused repository also gives no Desk turn, from the server or from `salon desk turn` and `say`; `salon plan owner` and `salon specialist turn` and `say` are held the same way. What waited is done after Resume, each thing once: a held turn is told what it would have been told, a ready step starts, and nothing is recorded as refused or failed. A step's owner brief is not given up because of a pause. A landing the user approved still merges. A Desk paused on its own gets no turn, from the server or from a command, and a plan's owner paused on its own gets none either, while tasks and ready steps of the repository and the plan go on. No ready step and no gate waits for a paused owner: the step starts with its line and the gate is put to the person. What happened meanwhile is told to the owner after Resume. Tests on the simulated repository show each of these held and then done, that a paused owner's plan still starts its ready steps, and that a new server over the same files still holds them. Updates `docs/salon/manual/server.md`, `SAL-CN-7` and `SAL-CN-12`.
>
> This is step SAL-PL-52c of the plan in docs/salon/plans/SAL-PL-52-pause-resume-and-abort.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: SAL-PL-52c is built: the server and the Desk, owner and Specialist commands now hold at a pause. The full test run passed. I've reported it as **partly done** because some of the tests the step asks for are missing.  **What it does** - Under a paused repository or plan, nothing new starts and no owner or Specialist gets a turn. A paused repository also stops Desk turns. - Held work isn't recorded as refused or failed, and happens after Resume. Approved landings still merge. - A Desk or owner paused on its own gets no turn, while tasks and ready steps carry on. - If `pauses.json` can't be read, everything is held and the reason is given. - I updated the server manual, SAL-CN-7 and SAL-CN-12, and ticked SAL-PL-52c in the plan.  **Left undone** - No test shows that a branch's checks wait through a pause, although SAL-PL-52c asks for one. The behaviour is built. I stopped before writing it to stay near the step's time limit.  **Not covered by a test** - A gate going to the person, or a matter passing up, while a Desk or owner is paused on its own, and both waiting under a paused plan. - Retry waits and the Desk's budget increase. - `salon specialist say`, and the page's Specialist retry while the repository is paused. - A restarted server still holding anything other than a ready step. | 321287 | 76c3fb80 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: A paused plan's ready steps starve other plans   `PlanScheduler.Next` orders ready steps by plan approval and returns `ready.Take(room.Value)` (src/Salon.Engine/PlanScheduler.cs, `Next`). The pause is asked only afterwards, in `PlanRunner.RunOnceAsync`, which skips the paused plan's steps. So a paused plan approved first, with as many ready steps as there is room for (3 by default, fewer while tasks run), takes every place at every look, and no ready step of a later, unpaused plan starts until Resume. A pause of one plan must hold only what is under it. Leave a paused plan's steps out before the room is shared out: `Ready` already drops steps that wait after a failed start, and the scheduler already has `Paused`. Do not cache that in `_read`, since a pause moves no log and no branch. Add a test with two approved plans, the first paused, and `Running` = 1: the second plan's step starts. Found by reading; not reproduced by a run. - to fix: No test that a branch's checks wait through a pause   The step's "Done when" names the checks of a branch among what tests must show held and then done once after Resume. None does, and the author says so. Nothing would fail if the `Paused` conditions in `PlanRunner`'s loop over `scheduler.Owed` and in `PlanScheduler.CheckAsync` were removed. Cover an owed branch check and a landing's checks: not run under a plan or repository pause, run once after Resume, with no check failure recorded. `PlanRunner.Scheduling` and `Checks` exist for answering and awaiting these in a first-tier test. Also show that a landing the person approved merges while the plan is paused, which the step requires and no test of this change shows. - to fix: No test of gates or a pending brief under a pause   "Done when" asks that tests show a paused owner's plan puts its gates to the person, and that an owner's brief is not given up under a plan pause. (1) No test reaches the new branch of `OwnerNews.AwaitsOwner`: show that a held gate is shown when the owner is paused on its own, and stays held under a plan or repository pause. (2) `A_ready_step_and_its_owners_turn_wait_through_a_pause_and_happen_after_resume` pauses before the owner was ever told of the step, so `Holds` is never asked under the pause. Pause after the owner has been told and before its turn, then show that the step has not started, that the owner gets its turn after Resume, and that the step starts with the brief the owner gave. - to fix: Owner's request is tested only under a task's own pause   `What_an_owner_asked_for_is_done_after_resume` pauses `PauseNode.Task("failed")`. The requirement is that nothing an owner asked for is done under a paused plan or repository. Removing `Paused(repository, PauseSubject.Plan(...))` from the first condition in `PlanRunner.DoAsync` leaves the test passing for a plan-level request such as `mend`, which has no task to be held by. Run it under the plan's and the repository's pause, and assert that the request is still unsettled during the pause and is settled as done, once, after Resume. - to fix: New server and Desk-alone cases are not shown   "Done when" asks that a new server over the same files still holds all the listed things, and that a Desk paused on its own gets no turn while the repository's tasks go on. Only the ready-step test looks with a second server, and it looks before Resume only. The stalled task, limited task, owner's request, checks, and Specialist and Desk turns are never looked at by a new server under the pause. The `PauseKind.Desk` row of `What_is_said_to_a_held_desk_...` uses a world with no plan and no task, and asserts that nothing at all was asked for, so it cannot show that work goes on. Add a Desk pause over a repository with a ready step or a resumable task and assert that it starts while no Desk turn is given. - to fix: Held commands are only partly tested   "Done when" asks for turns held and then done from the commands as well as the server. `salon specialist say` has no test under a pause. `salon desk turn` is run only after Resume, never while held. `A_held_owner_keeps_what_is_said_to_it_and_records_nothing_as_refused` never resumes, so nothing shows that the kept message is answered, nor that `salon plan owner` is held when only the owner is paused (`PauseKind.Owner`). Complete these, checking after Resume that the turn is told what was said. - to fix: SAL-PL-52c is ticked though part of it is not built   The plan's document ticks step c whole, but its line includes "Tests on the simulated repository show each of these held and then done ... and that a new server over the same files still holds them". The author reports the step partly done and lists these tests as missing. Write the tests, or split the step so that what is left stands unticked. - to fix: A task held at the Desk's budget raise is never resumed   In `PlanRunner.DoAsync`, `news.DeskRaise(ask)` adds the budget and records the ask as settled, then returns the tasks that had stopped at the plan's budget. The new `if (PausedTask(repository, task)) continue;` drops a held one, and nothing keeps it: the ask is not seen again after Resume. This happens where the plan is not paused but the task is, by its own pause or by the pause of the Specialist that delegated it. A task with its own pause goes on when a person resumes it by name. One held by its Specialist stays stopped at the budget after the Specialist is resumed. The step says what waited is done after Resume. Keep such tasks and resume them once nothing holds them, as `_stalled` does, in a way a new server can find too, with a test. Found by reading; not reproduced by a run. - unverified: A pause that falls between the look and the command   After a start that fails, `PlanRunner` asks the pause again before recording the failure. It does not do so for owners' requests (`news.Settled(..., false, ...)`) or for `SpecialistRefused`, `Refused` and `DeskRefused`. A pause recorded between the first check and the command could then be recorded as a refusal, for example a `mend` whose `StartStepAsync` is refused because the plan has just been paused. I did not run this race. | 279778 |  |
| implement | 2 | claude-sonnet-5-5 | passed: SAL-PL-52c is built: the server and the Desk, owner and Specialist commands now hold at a pause. The review's findings are fixed, and the missing tests are written.  **What it does** - Under a paused repository or plan, nothing new starts, nothing an owner or the Desk asked for is done, no branch or landing checks run, and no owner or Specialist gets a turn. A paused repository also stops Desk turns. - Held work isn't recorded as refused or failed, and happens after Resume. - A Desk or owner paused on its own gets no turn, while tasks and ready steps carry on. - If `pauses.json` can't be read, everything is held and the reason is given. - The server manual, SAL-CN-7 and SAL-CN-12 are updated. SAL-PL-52c stays ticked in the plan.  **Fixed since the review** - A paused plan's ready steps no longer take the places for running tasks, so other plans start. - A task held when the Desk raises a plan's budget is now resumed once nothing holds it, including by a new server. - A pause that arrives after the server has asked for something, but before it fails, is no longer recorded as a refusal. - New tests cover branch and landing checks, gates, a brief pending through a pause, owner requests, a paused Desk, held commands and new servers.  **Two behaviours to know about** - An approved landing merges under a pause if it can merge as it stands. If the repository's branch has moved, so that the landing needs its checks again, it waits for Resume. - A new server resumes any task still stopped at the budget of a plan the Desk added to, if the plan now has budget left. This applies even if no pause had held the task.  **Tests** The solution builds, and the last run of the scheduler, server, pause, Specialist, budget and owner-news test classes passed. I did not run the whole first-tier suite or the process tier; salon's checks run the first tier next.  **Not verified** - No test times a pause to fall between the server asking for something and it failing. - No test shows matters still passing up from a paused Specialist, or from a Desk or owner paused on its own. | 162188 | d5d8d8c3 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - unverified: A pause that falls between the look and the command   PlanRunner now asks the pause again after a failed owner's request, owner turn, Desk turn, Specialist turn or step start, and records no refusal where one holds. I checked this by reading. No test times a pause to fall there. - unverified: Matters passing up from a paused owner or Desk   OwnerNews.Pass passes a matter on as failed where the owner or the Desk is paused on its own, and AtSpecialist lets a Specialist's own pause fall through to SpendingLimit.NewWorkRefusal, which refuses it. By reading, each matter passes up, and under a repository or plan pause it waits. No test of this change covers either side. The step's "Done when" does not list it. - follow-up: server.md still says a paused Specialist's tasks go on   docs/salon/manual/server.md line 200, under "Pause, resume, rescan and archive", says "Tasks already running go on and keep their own controls". Line 581 of the same file, and the code since SAL-PL-52b, say its tasks stop at their next safe point. This change did not write the sentence. A later step that edits server.md should correct it. - follow-up: Test what a paused owner is told after Resume   OwnerNews.Due still tells a paused owner what happens and only withholds its turn, so it answers after Resume. That is right by reading. The test of a paused owner's plan stops once the step has started and never resumes the owner, so nothing would fail if the telling were lost. | 267138 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `9AAA0C8087A4A285`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,665 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 8,676 tests passed

## Tool calls

- implement attempt 1: `read_file` 42, `search_files` 39, `list_files` 1, `build` 3, `test` 5, `report` 1, `plan_step` 1, 3 refused
- review attempt 1: `search_files` 6, `read_file` 19, `test` 1, 1 refused
- implement attempt 2: `search_files` 24, `read_file` 10, `build` 2, `test` 3, 3 refused
- review attempt 2: `read_file` 11, `test` 1, `search_files` 11, 1 refused

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused 2 times: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 22 min in all to start or for the machine's resources
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 2: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: implement attempt 2: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- unverified: A pause that falls between the look and the command   PlanRunner now asks the pause again after a failed owner's request, owner turn, Desk turn, Specialist turn or step start, and records no refusal where one holds. I checked this by reading. No test times a pause to fall there. - unverified: Matters passing up from a paused owner or Desk   OwnerNews.Pass passes a matter on as failed where the owner or the Desk is paused on its own, and AtSpecialist lets a Specialist's own pause fall through to SpendingLimit.NewWorkRefusal, which refuses it. By reading, each matter passes up, and under a repository or plan pause it waits. No test of this change covers either side. The step's "Done when" does not list it. - follow-up: server.md still says a paused Specialist's tasks go on   docs/salon/manual/server.md line 200, under "Pause, resume, rescan and archive", says "Tasks already running go on and keep their own controls". Line 581 of the same file, and the code since SAL-PL-52b, say its tasks stop at their next safe point. This change did not write the sentence. A later step that edits server.md should correct it. - follow-up: Test what a paused owner is told after Resume   OwnerNews.Due still tells a paused owner what happens and only withholds its turn, so it answers after Resume. That is right by reading. The test of a paused owner's plan stops once the step has started and never resumes the owner, so nothing would fail if the telling were lost."

## Files reported changed

- `docs/salon/concepts/SAL-CN-12-plan-owner.md`
- `docs/salon/concepts/SAL-CN-7-plan.md`
- `docs/salon/manual/server.md`
- `src/Salon.Cli/MachineCommands.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/Escalations.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/EngineServices.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/Pauses.cs`
- `src/Salon.Engine/PlanScheduler.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Host/PlanRunner.cs`
- `tests/Salon.Engine.Tests/PlanBudgetTests.cs`
- `tests/Salon.Engine.Tests/PlanSchedulerTests.cs`
- `tests/Salon.Engine.Tests/TestEngine.Runner.cs`
- `tests/Salon.Host.Tests/NovaMigrationRehearsalTests.cs`
- `tests/Salon.Host.Tests/PauseHoldTests.cs`
- `tests/Salon.Host.Tests/Served.cs`
- `tests/Salon.Host.Tests/SpecialistTurnTests.cs`
