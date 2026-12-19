---
task: 20261219-0035-reviewed
address: SAL-TK-574
workflow: reviewed
steps: SAL-PL-50e
stopped: reviewed
started: 2026-12-18T13:35:58Z
ended: 2026-12-18T14:17:46Z
branch: sal/tk-574
base: e478c8dd246db6afcd38a262682e29040099f1bc
tokens: 230251
by-model: claude-opus-5-5=45063, claude-sonnet-5-5=140125
budget: 0
---

# Task 20261219-0035-reviewed

## Task

> Make `SpecialistEvents.Changes` (`src/Salon.Engine/SpecialistEvents.cs`, ~line 206) work when work lands as a squash. What a Specialist's own tasks landed must still be left out of the changes the Specialist hears of. Another's work in the same squash must still be heard.
>
> Background, as the plan's branch now stands:
> - With `"landAs": "squash"`, a task of no plan lands on the repository's branch as one single-parent commit. Its log records `SquashMade` and then `Merged { Squashed = true }`.
> - A plan's gate can land as one squash commit too. `LandingMerged` in `src/Salon.Core/PlanRun.cs` then has `Commit` (the squash), `Stretch` (the plan-branch commit whose files were squashed) and `Join`.
> - The task's head is therefore never behind the squash commit.
> - `Changes` today relies on ancestry in three places:
>   - the `landing` filter, `!IsAncestor(t.Head, from)`;
>   - the skip of commits between a task's base and head;
>   - the subtraction of a task's `PathsChanged(Base, Head)` from the commit at which `t.Head` first becomes an ancestor.
>   After a squash the last of these never fires, so the Specialist is told of its own work.
> - `LandedWork` (`src/Salon.Engine/LandedWork.cs`) is the one lookup for this. `In(repository)` returns `(commit, tip) => bool`, which is true when the commit's work is in the tip by ancestry or by a recorded squash. It caches what it reads per log file. See how `OutsideMet`, `DeskRoom` and `PlanLandings` get their instance, and get one the same way.
>
> What to change:
> - In `Changes`, use the lookup in place of `IsAncestor` where the question is whether an own task's work is in a commit:
>   - the `landing` filter (`t.Head` in `from`);
>   - the per-commit test that the task's head first landed at this commit: in `commit` and not in `parent`.
> - At a squash commit that carries an own task's head, subtract that task's `PathsChanged(Base, Head)` as is done today for a merge. Paths the squash changed for other tasks or other work in the same landing stay heard.
> - Leave the first-parent walk and the baseline check (`lost`) as they are.
>
> Tests (see the existing SpecialistEvents tests under `tests/` for the harness). Use logs that record a squash, written directly where needed: `SquashMade`/`Merged` with `Squashed`, and `LandingMerged` with `Stretch` and `Join`, with commits made to match in the simulated repository. Step SAL-PL-50d, which writes these for plan landings, may not be merged yet. Each test must fail without the change. Cover:
> - a squashed task of no plan that is the Specialist's own, with no change heard;
> - a squashed plan landing that carries one task of the Specialist's and one of another's: the Specialist is not woken about its own paths, and is told of the other's.
> Keep a test that a merged landing behaves as before.
>
> Docs: update `docs/salon/manual/server.md` where it says how a Specialist's own landed work is left out of what it hears, to cover squashed landings.
>
> Done when the build and the whole test suite pass and those tests exist. Change only files under `src/`, `tests/` and `docs/salon/manual/`.
>
> The step's line, as the user approved it: **Specialist events after a squash.** `SpecialistEvents.Changes` uses the lookup that `SAL-PL-50c` defines, so that what a Specialist's own tasks landed by a squashed commit is left out of the changes the Specialist hears of, while another's work in the same landing is still heard. Tests with a squashed task of no plan and a squashed plan landing catch a Specialist woken about its own work and one not told of another's. The step updates `docs/salon/manual/server.md`.
>
> This is step SAL-PL-50e of the plan in docs/salon/plans/SAL-PL-50-squash-landing.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `SpecialistEvents.Changes` now works when work lands as a squash. A Specialist no longer hears what its own tasks landed that way, and still hears another's work in the same squash. SAL-PL-50e is ticked in the plan.  **What changed** - **Lookup:** the two places you named now use `LandedWork` instead of `IsAncestor`: the `landing` filter and the test for where a task's head first landed. The first-parent walk and the baseline check are unchanged. - **Wiring:** `SpecialistEvents` now takes `LandedWork` in its constructor. So `OwnerNews`, `SpecialistRoom`, `SpecialistControls`, `SpecialistCommands`, their factories and `HostApp` pass it through, and the existing tests that build these were updated to match. No package or project references were added. - **Tests:** `SpecialistEventsTests` has a new squashed case for a task of no plan, and a new test for a squashed plan landing carrying the Specialist's task and another's. The merged and declined cases are still there. - **Docs:** `docs/salon/manual/server.md` now covers squashed landings.  If the Specialist's task and other work in the same squash changed the same file, that file is still left out, as already happens with a merge. The manual says so.  **Checks** - The build passes. - The 102 tests in my selected Specialist, landed-work and registration classes passed. - With the old ancestry checks put back temporarily, both new squash tests failed because the Specialist heard its own `src/watched/made.txt`. I then restored the fix and rebuilt, but did not rerun the tests.  **Not verified:** I did not run the process tier, so the changed registration in `HostApp` has not been exercised on a started server. I also did not run the whole suite, which salon's check step does next. | 140125 | b3ef2a83 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: pass | 90126 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `0043A8C18ABB9E01`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,649 tests passed

## Tool calls

- implement attempt 1: `read_file` 17, `search_files` 14, `build` 3, `test` 8, `plan_step` 1
- review attempt 1: `read_file` 6, `search_files` 3, `test` 1

## Brought up to date

- e478c8dd on sal/pl-50 merged into its work as 4669431e, and its base from there

## Friction

- broke off: implement attempt 1: `test` could not be carried out: "Another salon is changing the resource queue at C:\Users\seand\AppData\Local\salon\resource-queue.json. Try again."
- broke off: implement attempt 1: `test` could not be carried out: "Another salon is changing the resource queue at C:\Users\seand\AppData\Local\salon\resource-queue.json. Try again."
- waited: 20 min in all to start or for the machine's resources

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/SpecialistActivations.cs`
- `src/Salon.Engine/SpecialistEvents.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Host/SpecialistCommands.cs`
- `tests/Salon.Engine.Tests/SpecialistDispatchTests.cs`
- `tests/Salon.Engine.Tests/SpecialistEventsTests.cs`
- `tests/Salon.Host.Tests/NovaMigrationRehearsalTests.cs`
- `tests/Salon.Host.Tests/SpecialistTurnTests.cs`
