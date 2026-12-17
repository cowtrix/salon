---
task: 20261217-1623-reviewed
address: SAL-TK-522
workflow: reviewed
stopped: gate
started: 2026-12-17T05:23:54Z
ended: 2026-12-17T05:32:31Z
branch: sal/tk-522
base: 792322b1781bcf77acce28bb0e95d0819631ad73
tokens: 176322
by-model: claude-opus-5-5=52220, claude-sonnet-5-5=71882
budget: 0
---

# Task 20261217-1623-reviewed

## Task

> The server can start a Specialist's turn
>
> Nova's Migration Specialist was activated on 2026-12-17 and its first turn failed. `salon specialist show project-nova Migration` gives as the last turn's problem the whole usage text of `salon`.
>
> Why: the server starts a turn with `TaskLauncher.SpecialistTurnAsync`, which runs `salon --detached specialist turn <repository> <name>` (`src/Salon.Cli/TaskLauncher.cs`). `Program.CommandAsync` (`src/Salon.Cli/Program.cs`, the first lines) takes `--detached` only before `task`, `resume`, `decide`, `retry`, `budget`, `decline`, `merge`, `answer`, `desk` or `plan`. `specialist` is not among them, so the command is not recognised and the usage is printed. The tests of SAL-PL-44q and the Nova rehearsal run `salon specialist turn` without `--detached`, so none went the server's way.
>
> Do:
> - Accept `--detached` before `specialist`, as before `desk`.
> - Make sure every command `TaskLauncher` launches with `--detached` is one `CommandAsync` accepts that way, so a command added to the launcher cannot be missed again. Test that in the first tier through the launcher's own list of commands or the arguments it builds, not with a list copied into the test.
> - Check that a turn started the server's way runs, with the stand-ins. A process test only if no first-tier test can reach it; say why if so.
>
> No docs change is expected; if one is, say in your last message what it should say.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `salon --detached specialist turn …` now runs, so the server can start a Specialist's turn. `Program.CommandAsync` was missing `specialist` from the commands it accepts after `--detached`. I ran `DetachedCommandSourceTests` and `SpecialistTurnTests` (6 tests, first tier) and they pass. I did not run the whole suite.  - **Fix:** the list of accepted commands is now one function, `Program.TakesDetached` in `src/Salon.Cli/Program.cs`, with `specialist` added. - **Launcher guard:** `DetachedCommandSourceTests` is a new first-tier test. It finds each command word that follows `Detached,` in `TaskLauncher.cs` and checks `Program.TakesDetached` accepts it, so a new launcher command that isn't accepted fails the build. It reads the launcher's source because no first-tier test can call `TaskLauncher` — every call starts a process. The test would miss a command the launcher builds some other way, such as from a variable. Nothing is copied into the test. - **Server-way run:** the turn tests in `SpecialistTurnTests` now run `specialist turn` with `--detached` first, as the server does. A new test, `A_turn_started_the_servers_way_with_detached_first_is_run`, checks that such a turn runs. No process test was needed. - **Not checked:** I did not start a real `salon` process. - **Docs and packages:** no docs change is needed, and I added no package or project reference. | 71882 | 1b725a41 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Fix and guard are correct   `Program.TakesDetached` (src/Salon.Cli/Program.cs:220) now includes `specialist`, and `CommandAsync` uses it. It still covers every command that `Drives` hands to `DetachAsync`, so the terminal's own detaching is unchanged. `DetachedCommandSourceTests` reads `TaskLauncher.cs`, finds each word after `Detached, "` (all 9 launch sites, including the multi-line `task` list) and checks that `TakesDetached` accepts it. It would have failed before the fix and copies no list. It works by reading the source because `LaunchAsync` starts the process directly, with no runner a first-tier test could catch. Other source tests in the project work this way too. I ran DetachedCommandSourceTests and SpecialistTurnTests: 6 passed. - note: Server-way turn is covered twice   `TurnCommands.SpecialistTurnAsync` now runs `--detached specialist turn`, so every `Tick()` in SpecialistTurnTests goes the server's way. That includes the first assertion of `Activation_and_a_later_commit_…`, which checks 1 turn and "activated". The new `A_turn_started_the_servers_way_with_detached_first_is_run` asserts the same fact again. AGENTS.md says a fact is asserted in one place. The extra test is small and does no harm, so I am not failing the change for it. - note: Doc comment names only the server   The summary on `TakesDetached` says these are the commands the server starts with --detached. A terminal `task`/`resume`/… also comes back through this check by way of `DetachAsync`. This is a wording nuance only. - unverified: No real detached process run   The detached path was tested with the in-process salon and the fake provider. That includes `Detach` turning output to driver.out. A real `salon --detached specialist turn` process started by the server was not run, and the process tier was not run. | 104440 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `5EB3009C17F90AAA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,303 tests passed

## Tool calls

- implement attempt 1: `read_file` 10, `search_files` 8, `test` 1, 1 refused
- review attempt 1: `read_file` 7, `search_files` 6, `test` 1

## Friction

- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- review finding: review attempt 1: passed with findings: "- note: Fix and guard are correct   `Program.TakesDetached` (src/Salon.Cli/Program.cs:220) now includes `specialist`, and `CommandAsync` uses it. It still covers every command that `Drives` hands to `DetachAsync`, so the terminal's own detaching is unchanged. `DetachedCommandSourceTests` reads `TaskLauncher.cs`, finds each word after `Detached, "` (all 9 launch sites, including the multi-line `task` list) and checks that `TakesDetached` accepts it. It would have failed before the fix and copies no list. It works by reading the source because `LaunchAsync` starts the process directly, with no runner a first-tier test could catch. Other source tests in the project work this way too. I ran DetachedCommandSourceTests and SpecialistTurnTests: 6 passed. - note: Server-way turn is covered twice   `TurnCommands.SpecialistTurnAsync` now runs `--detached specialist turn`, so every `Tick()` in SpecialistTurnTests goes the server's way. That includes the first assertion of `Activation_and_a_later_commit_…`, which checks 1 turn and "activated". The new `A_turn_started_the_servers_way_with_detached_first_is_run` asserts the same fact again. AGENTS.md says a fact is asserted in one place. The extra test is small and does no harm, so I am not failing the change for it. - note: Doc comment names only the server   The summary on `TakesDetached` says these are the commands the server starts with --detached. A terminal `task`/`resume`/… also comes back through this check by way of `DetachAsync`. This is a wording nuance only. - unverified: No real detached process run   The detached path was tested with the in-process salon and the fake provider. That includes `Detach` turning output to driver.out. A real `salon --detached specialist turn` process started by the server was not run, and the process tier was not run."

## Files reported changed

- `src/Salon.Cli/Program.cs`
- `tests/Salon.Host.Tests/DetachedCommandSourceTests.cs`
- `tests/Salon.Host.Tests/SpecialistTurnTests.cs`
