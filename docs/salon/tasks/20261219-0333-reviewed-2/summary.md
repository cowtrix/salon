---
task: 20261219-0333-reviewed-2
address: SAL-TK-593
workflow: reviewed
steps: SAL-PL-52a
stopped: reviewed
started: 2026-12-18T16:33:23Z
ended: 2026-12-18T17:09:17Z
branch: sal/tk-593
base: dbf4ed39252c7b9dd0f235f55b831886650b52ab
tokens: 368364
by-model: claude-opus-5-5=92675, claude-sonnet-5-5=183014
budget: 0
---

# Task 20261219-0333-reviewed-2

## Task

> This step lays the foundation of plan SAL-PL-52 (pause, resume and abort). Read the plan first: `docs/salon/plans/SAL-PL-52-pause-resume-and-abort.md`, especially "Decided" and "The author's choices". Later steps change the driver, PlanRunner, the commands and the page, so this step must not do those things. Its job is the rule, the store and the concept.
>
> What is wanted:
>
> 1. **The rule, in `Salon.Core`.** Add a pure type that answers "what holds this node?" for a task, a plan, a Specialist, a repository, the Desk and a plan's owner. The answer lists the node's own pause and each parent's pause that holds it, so callers can show and refuse with a name: "held by plan SAL-PL-x", or "its own pause". Parents, as "The author's choices" sets them out:
>    - A task is under its repository, under its plan where it has one, and under the Specialist that delegated it where one did.
>    - A plan is under its repository.
>    - The Desk is under its repository.
>    - A plan's owner is under its plan and its repository.
>    - A Specialist is under its repository and not under the Desk.
>    - The pause of the Desk or of an owner holds no task and no ready step.
>
>    Also give what a resume needs: whether a node may be resumed, which it may not be while a parent holds it, with the parent named, and that lifting a parent's pause leaves a child's own pause in place. Keep this logic free of I/O so the tests can run it directly.
>
> 2. **The store, in `Salon.Engine`.** Keep the pauses of repositories, Desks, plan owners, plans and tasks in one JSON file in salon's data folder, beside `specialists.json`. Write it under a lock, the way `SpecialistActivations` (`src/Salon.Engine/SpecialistActivations.cs`) does. A Specialist's pause is not stored here. Read it from the `Paused` of its activation (`SpecialistActivations.Look`, `src/Salon.Core/SpecialistActivation.cs`), with no migration. The store records and lifts a node's own pause. It answers the Core rule with the Specialists' pauses joined in. Leave room for later steps to record that a task was stopped by an abort, but build no abort.
>    - A file that is missing means nothing is paused.
>    - A file that cannot be understood throws a reason that names the file and says to mend it. Follow the pattern of `ArchivedTasks.cs` and `CommandRuns.cs`. It is never read as "nothing is paused", and the reason must reach any caller that would start new work.
>
>    Make the store a required thing: an interface or service that drivers, commands and the server receive through their constructors or composition, the way other required things are given in `src/Salon.Host` and `src/Salon.Cli`. Give it a fake or in-memory form for first-tier tests. Wire it in so it is available to the driver, the CLI and the server. Do not yet make any of them stop, refuse or hold on a pause. That is steps b to e.
>
> 3. **The concept.** Write `docs/salon/concepts/SAL-CN-<n>-pause.md`. Take the next concept address from salon's catalogue (`src/Salon.Engine/Catalogue.cs`) the way the other concepts in `docs/salon/concepts/` got theirs. Follow their form. The concept says:
>    - pause stops at the next safe point and keeps all work;
>    - resume brings everything back as it was;
>    - abort kills what runs now and leaves the node paused, with Decline a separate move;
>    - which nodes take these moves, and their parents;
>    - a child is not resumed alone while a parent holds it, and a child paused by itself stays paused when its parent is resumed;
>    - pausing the Desk or an owner stops only its turns.
>
> Done when:
> - the solution builds;
> - tests in `tests/**` show that a pause recorded by one store instance is read by a new instance over the same data folder, standing in for a new process;
> - tests show that resuming a parent leaves a child's own pause;
> - tests show that a resume is refused while a parent holds the node, and the refusal names the parent;
> - tests show that a Desk's or owner's pause holds no task;
> - tests show that a Specialist's activation `Paused` holds its delegated task;
> - tests show that a corrupt file throws a reason, not "nothing paused";
> - all existing tests pass;
> - the concept file exists.
>
> Do not change Specialist texts that say "Running tasks go on". That is step b.
>
> The step's line, as the user approved it: **Pause record and concept.** `Salon.Core` defines which pauses hold a task, a plan, a Specialist, a repository, a Desk or a plan's owner: the node's own pause and each parent's, as "The author's choices" sets out, so the pause of a Desk or an owner holds no task and no ready step. A Specialist's pause is read from the `Paused` of its activation. `Salon.Engine` keeps the pauses of repositories, Desks, plan owners, plans and tasks in one file in salon's data folder, written under a lock as the activations are, and gives that file to drivers, commands and the server as a required thing. A file that cannot be understood stops new work with a reason, and is never read as "nothing is paused". A new concept, `docs/salon/concepts/SAL-CN-<n>-pause.md` with an address from salon, says what pause, resume and abort mean, which nodes take them and that a child is not resumed alone. Tests show that a pause survives a new process reading the file, and that resuming a parent leaves a child's own pause.
>
> This is step SAL-PL-52a of the plan in docs/salon/plans/SAL-PL-52-pause-resume-and-abort.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `SAL-PL-52a` is done and ticked: the pause rule, the store and the concept are in place. The solution builds and the first-tier tests I selected pass. Nothing stops or refuses on a pause yet; that is steps b to e.  **What was built** - **Rule** (`src/Salon.Core/Pauses.cs`): for each kind of node it gives the node's own pause and each paused parent, by name. A resume is refused while a parent holds the node, and the refusal names that parent. The Desk's and an owner's pauses hold no task and no plan. - **Store** (`src/Salon.Engine/Pauses.cs`): `IPauses` and `PauseFile`, which keeps `pauses.json` in the data folder and writes it under a lock. A Specialist's pause is read from its activation. A file it cannot understand throws a `SalonSetupException` that names the file and says to mend it. `InMemoryPauses.cs` is the form for tests. - **Wiring:** the store is registered as `PausesMaker`. The driver and the server's `MachineCommands` now receive it through their constructors, and the CLI's `Program` receives the maker. I updated the existing host tests for the new `MachineCommands` parameter. - **Concept:** `docs/salon/concepts/SAL-CN-15-pause.md`. It describes pause, resume and abort as they will work once the plan is built.  **Left for later steps** - A corrupt `pauses.json` stops nothing yet, because no code asks the store before starting work. Some `catch (SalonSetupException)` blocks in `Driver.cs` swallow errors, so step b's pause check must not sit inside one. - `PlanRunner` does not receive the store yet; step c can take `PausesMaker`. - There is room to record an abort stop on an entry in `pauses.json`, but nothing records one. - `docs/salon/manual/server.md` still says a paused Specialist's running tasks go on. That is still true until step b changes it, although the new concept already says otherwise.  **Not verified:** I did not run the process-tier tests, although `salon serve`'s composition changed. | 152993 | 3b579fe6 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: SAL-CN-15 says pause works, but nothing pauses yet   `docs/salon/concepts/SAL-CN-15-pause.md` describes pause, resume and abort in the present tense: "Pause starts nothing new under the node, stops what is under way…", "A Specialist's pause is the Pause of its activation" (and so holds its tasks). After this step none of that happens: no driver, PlanRunner or command asks the store. The concept also contradicts `docs/salon/manual/server.md`, which still says a paused Specialist's running tasks go on. A concept for something not built carries a line under its kind, as SAL-CN-14 does: "Kind `CN`: a project term with an agreed meaning. Not built yet: SAL-PL-51 builds it." Add the same line for SAL-PL-52 ("Not built yet: SAL-PL-52 builds it."), so a reader does not take the concept for what salon does today. The plan's later steps remove the line once pause is built. - unverified: SAL-CN-15 minted by the main catalogue   The worktree's `docs/salon/catalogue.json` still says `"CN": 15`, and so does its `TK` counter, which is behind this task's own SAL-TK-593. That fits the allocator writing to the main checkout's catalogue (`Driver.MintConcept`). I could not read the implement step's log to confirm that the address was minted rather than chosen by hand. - unverified: Process tier not run for the serve composition   `salon serve` now builds `MachineCommands` with `_pauses(_data)`, and `Program`'s constructor takes a `PausesMaker`. The first tier passes, and `Composition` resolves the maker from the registrations. I did not run the process-tier tests that start a real `salon serve`. - follow-up: InMemoryPauses ships in Salon.Engine   `src/Salon.Engine/InMemoryPauses.cs` is a test-only form that ships in the engine. Its only use is a row of `PausesTests` beside the real `PauseFile`. Later steps (b to e) may use it more. If they do not, move it to a test helper project, or drop it and test against `PauseFile` over a temporary folder. | 104082 |  |
| implement | 2 | claude-sonnet-5-5 | passed: `SAL-PL-52a` is done and ticked: the pause rule, the store and the concept are in place. The solution builds, and the pause tests and the `salon serve` tests pass. Nothing stops or refuses on a pause yet; that is `SAL-PL-52b` to `SAL-PL-52e`.  **What was built** - **Rule** (`src/Salon.Core/Pauses.cs`): for each kind of node it gives the node's own pause and each paused parent, by name. A resume is refused while a parent holds the node, and the refusal names that parent. The Desk's and an owner's pauses hold no task and no plan. - **Store** (`src/Salon.Engine/Pauses.cs`): `IPauses` and `PauseFile`, which keeps `pauses.json` in the data folder and writes it under a lock. A Specialist's pause is read from its activation. A file it cannot understand throws a `SalonSetupException` that names the file and says to mend it. `InMemoryPauses.cs` is the in-memory form for tests, which the task asked for. - **Wiring:** the store is registered as `PausesMaker`. The driver and the server's `MachineCommands` receive it through their constructors, and the CLI's `Program` receives the maker. The existing host tests are updated for the new `MachineCommands` parameter. - **Concept:** `docs/salon/concepts/SAL-CN-15-pause.md`.  **Since the review** - **Concept:** it now says "Not built yet: SAL-PL-52 builds it.", as `SAL-CN-14` does for its plan. - **Address:** salon gave `SAL-CN-15` in this step's instructions; it was not chosen by hand. - **Server tests:** I ran the three `salon serve` test classes, including the two in the process tier, and all passed. The rest of the process tier was not run. - **In-memory store:** `InMemoryPauses` stays in the engine, although the reviewer suggested it might move later.  **Left for later steps** - A corrupt `pauses.json` stops nothing yet, because no code asks the store before starting work. Some `catch (SalonSetupException)` blocks in `Driver.cs` swallow errors, so the pause check in `SAL-PL-52b` must not sit inside one. - `PlanRunner` does not receive the store yet; `SAL-PL-52c` can take `PausesMaker`. - There is room to record an abort stop on an entry in `pauses.json`, but nothing records one. - `docs/salon/manual/server.md` still says a paused Specialist's running tasks go on, which stays true until `SAL-PL-52b`. - The "Not built yet" line should be removed once pause is built. | 30021 | 56544185 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - unverified: Process tier not run by this review   `salon serve` now builds `MachineCommands` with `_pauses(_data)`. The author says they ran the three `salon serve` test classes, including the two in the process tier, and that they passed. I ran only `PauseRuleTests` and `PausesTests`: 14 passed. I did not run the process tier myself. - follow-up: InMemoryPauses ships in Salon.Engine   `src/Salon.Engine/InMemoryPauses.cs` is a form for tests that ships in the engine. Its only use so far is one row of `PausesTests.Resuming_a_parent_leaves_a_childs_own_pause`. If SAL-PL-52b to SAL-PL-52e do not use it, move it to a test helper or drop it. - follow-up: Nothing yet stops on a corrupt pauses.json   `PauseFile` throws a `SalonSetupException` that names the file and says to mend it, and the tests show this. No driver or command asks the store yet, so new work does not stop on a corrupt file. The plan's line for SAL-PL-52a, now ticked, says it does. The task gives the stopping to steps b to e. SAL-PL-52b must put its check outside the `catch (SalonSetupException)` blocks in `Driver.cs` that swallow errors, as the author warns. | 81268 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `9AAA0C8087A4A285`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,643 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 8,643 tests passed

## Tool calls

- implement attempt 1: `read_file` 34, `search_files` 13, `list_files` 1, `request_address` 1, `build` 3, `test` 2, `plan_step` 1
- review attempt 1: `read_file` 9, `search_files` 7, `list_files` 1, `test` 1, 4 refused
- implement attempt 2: `search_files` 8, `read_file` 5, `build` 1, `test` 2, 2 refused
- review attempt 2: `read_file` 5, `test` 1, 2 refused

## Loops

- review back to implement, iteration 1

## Friction

- waited: 18 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused 3 times: "Give a path listed by list_files."
- refused: review attempt 1: `read_log` refused once: "The task's description does not cite SAL-TK-593, so its log is not given."
- refused: implement attempt 2: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: implement attempt 2: `read_log` refused once: "The task's description does not cite SAL-TK-593, so its log is not given."
- refused: review attempt 2: `read_file` refused 2 times: "Give a path listed by list_files."
- review finding: review attempt 2: passed with findings: "- unverified: Process tier not run by this review   `salon serve` now builds `MachineCommands` with `_pauses(_data)`. The author says they ran the three `salon serve` test classes, including the two in the process tier, and that they passed. I ran only `PauseRuleTests` and `PausesTests`: 14 passed. I did not run the process tier myself. - follow-up: InMemoryPauses ships in Salon.Engine   `src/Salon.Engine/InMemoryPauses.cs` is a form for tests that ships in the engine. Its only use so far is one row of `PausesTests.Resuming_a_parent_leaves_a_childs_own_pause`. If SAL-PL-52b to SAL-PL-52e do not use it, move it to a test helper or drop it. - follow-up: Nothing yet stops on a corrupt pauses.json   `PauseFile` throws a `SalonSetupException` that names the file and says to mend it, and the tests show this. No driver or command asks the store yet, so new work does not stop on a corrupt file. The plan's line for SAL-PL-52a, now ticked, says it does. The task gives the stopping to steps b to e. SAL-PL-52b must put its check outside the `catch (SalonSetupException)` blocks in `Driver.cs` that swallow errors, as the author warns."

## Files reported changed

- `docs/salon/concepts/SAL-CN-15-pause.md`
- `src/Salon.Cli/Composition.cs`
- `src/Salon.Cli/MachineCommands.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/Pauses.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/EngineServices.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/InMemoryPauses.cs`
- `src/Salon.Engine/Pauses.cs`
- `tests/Salon.Core.Tests/PauseRuleTests.cs`
- `tests/Salon.Engine.Tests/PausesTests.cs`
- `tests/Salon.Host.Tests/ArchiveHostTests.cs`
- `tests/Salon.Host.Tests/DeskTests.cs`
- `tests/Salon.Host.Tests/FolderTests.cs`
- `tests/Salon.Host.Tests/HeldFeedTests.cs`
- `tests/Salon.Host.Tests/HeldRefreshTests.cs`
- `tests/Salon.Host.Tests/MachineTests.cs`
- `tests/Salon.Host.Tests/PlanChoiceChatTests.cs`
- `tests/Salon.Host.Tests/PlanMovesHostTests.cs`
- `tests/Salon.Host.Tests/PlanRunnerTests.cs`
- `tests/Salon.Host.Tests/ProposalApprovalRightsTests.cs`
- `tests/Salon.Host.Tests/SpecialistAnswerTests.cs`
- `tests/Salon.Host.Tests/SpecialistTurnTests.cs`
