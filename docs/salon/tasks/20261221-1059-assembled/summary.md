---
task: 20261221-1059-assembled
address: SAL-TK-647
workflow: assembled
stopped: gate
started: 2026-12-20T23:59:22Z
ended: 2026-12-21T00:32:55Z
branch: sal/tk-647
base: 723203306bedc0efb7d84dc8263a48f75e2dd97a
tokens: 176814
by-model: claude-opus-5-5=33144, claude-sonnet-5-5=110526
budget: 0
---

# Task 20261221-1059-assembled

## Task

> Implementers often have their session compressed by the provider, and the Desk cannot see it without searching raw logs. Salon already records each one (`SessionCompressed` in `src/Salon.Core/Events.cs`), folds them per attempt (`Compressions` in `src/Salon.Core/TaskView.cs`), and shows them on the page and in `summary.md`. Make the Desk's tools show them too. File and line numbers are from reading `main`; nothing was run.
>
> ## 1. Task status
> In `src/Salon.Core/Desk.cs`:
> - The status of a task lists its steps (about line 810). Where any attempt of a step was compressed, say on that step's line how many times in all and in how many attempts. Say nothing where there were none.
> - `StepStatus` (about line 933) lists every attempt. On each attempt that was compressed, say how many times, and the size in tokens before each compression where the record gives it.
>
> ## 2. Friction
> In `src/Salon.Core/Friction.cs`, add a kind named `compressed`: one item for each attempt of a step whose session was compressed twice or more.
> - The item stands at the second compression, and gives the step, the attempt, the count in `Count`, and the sizes before each compression in `What` where known.
> - A single compression is not friction: about half of recent tasks have one, and listing them all would bury the rest.
> - Keep the threshold as a named constant beside `Repeats` and `RoundsAttempt`.
> - A resumed attempt keeps its number. Decide whether compressions before and after the resume count together, do it the same way in the status and in friction, and test it.
> - `Friction.Of` feeds `summary.md`, the plan's summary, `salon friction`, `list_friction` and the friction page. Check that each shows the new kind properly. `PlanSummary` orders kinds by their enum value, so place the new one with that in mind, and check whether the value is stored or sent anywhere before changing the order of the others.
>
> ## 3. Manual
> In `docs/salon/manual/architecture.md`, add the kind to the table under "### Friction", and say under "## A compressed session" where the count is shown. Do not change `compressAt` or anything about when a session is compressed.
>
> ## Tests
> Model on `FrictionTests` and `DeskFrictionTests` in `tests/Salon.Core.Tests`: none, one, two in one attempt, one in each of two attempts (not friction), an unknown size, and a resumed attempt. Test both status texts with and without compressions.
>
> Done when the above holds, the repository's checks pass, and your closing words say how you treated a resumed attempt.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The Desk's status text and friction now show session compressions. The selected tests pass: `FrictionTests`, `DeskFrictionTests`, `DeskTests` and `TextRulesTests`. I didn't run the whole suite, so salon's checks are still to run, and I didn't look at the page or `salon friction` output.  **A resumed attempt:** its compressions before and after the resume count together, per attempt number. A resumed attempt appears twice in a step's attempt list with the same number, so the status groups by number. `StepStatus` says the count once, on the later entry. In friction a resumed attempt has the same step and attempt number, so it groups by that pair. A test covers this in both places.  - **Task status:** a step's line gets `, session compressed N time(s) in M attempt(s)` where there were any, and nothing where there were none (`src/Salon.Core/Desk.cs`). - **Step status:** each compressed attempt gets `Its session was compressed N time(s); tokens before each: 90000, unknown`. A size the record doesn't give reads `unknown`. - **Friction kind `compressed`:** it adds one item per attempt with two or more compressions, standing at the second one. `Count` is the total and `What` holds the sizes. The threshold is `Friction.CompressedTimes = 2`, beside `Repeats` and `RoundsAttempt`. - **Page, `list_friction`, `salon friction`, summaries:** these show the new kind with no change of their own. They go through `Friction.Name` and `FrictionText.Line`, and `What` holds no free text. The page's friction list shows `compressed` as it shows the other kinds. - **Enum order:** I put the value just before `Said`, so only `Said` moved. No `src` code stores, casts or sends `FrictionKind` as a number. Only `PlanSummary` orders by it, so `compressed` now sits after `review finding` and before `said` in the plan's friction summary. I didn't check the tests, evals or other docs for numeric uses. - **Manual:** `docs/salon/manual/architecture.md` has the new table row and, under "A compressed session", where the count is shown. I also named `task_status` given a step as the `StepStatus` tool, since there is no separate `step_status` tool. `compressAt` and when a session is compressed are untouched. - **Tests:** they cover none, one, two in one attempt, one in each of two attempts, an unknown size and a resumed attempt, in both status texts and in friction.  I added no package or project reference. | 76042 | bdfb252c |
| check | 1 | driver | failed: check failed: test: 2 tests failed: `Salon.Core.Tests.DeskStatusTests.A_status_gives_each_steps_…` and 1 more | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: Both failing tests now pass; the rest of the work is as before. I fixed the two `DeskStatusTests` that failed the last check, and the selected tests (`DeskStatusTests`, `DeskFrictionTests`, `FrictionTests`) pass. I haven't rerun the whole suite, so salon's checks still need to run. I also haven't looked at the page or the `salon friction` output.  **Why the check failed:** the shared fixture `TaskViewTests.View` already has one compression on `implement` attempt 1. The new status text therefore added a compression note to lines the two old tests matched exactly. The code was right, so I changed the two expectations in `tests/Salon.Core.Tests/DeskTests.cs`: - The task status line is now `Passed, 2 attempt(s), session compressed 1 time(s) in 1 attempt(s), may write src/**`. - The step status now has `Its session was compressed 1 time(s); tokens before each: 90` under `Attempt 1`.  **A resumed attempt:** its compressions before and after the resume count together, per attempt number. - **Status:** a resumed attempt appears twice in a step's attempt list with the same number, so the status groups by number. `StepStatus` says the count once, on the later entry. - **Friction:** friction groups by step and attempt number, so a resumed attempt is one item. - **Tests:** a test covers this in both places.  **What was built:** - **Task status:** a step's line gets `, session compressed N time(s) in M attempt(s)` where there were any, and nothing where there were none. - **Step status:** each compressed attempt gets `Its session was compressed N time(s); tokens before each: 90000, unknown`. A size the record doesn't give reads `unknown`. - **Friction kind `compressed`:** one item per attempt with two or more compressions, standing at the second one. `Count` is the total and `What` holds the sizes. The threshold is `Friction.CompressedTimes = 2`, beside `Repeats` and `RoundsAttempt`. - **Other surfaces:** `summary.md`, the plan's summary, `salon friction`, `list_friction` and the friction page need no change of their own. They go through `Friction.Name` and `FrictionText.Line`, and `What` holds no free text. - **Enum order:** I put `compressed` just before `Said`, so only `Said` moved. No `src` code stores, casts or sends `FrictionKind` as a number. `PlanSummary` orders by value, so `compressed` now sits after `review finding` and before `said`. I didn't check the tests, evals or other docs for numeric uses. - **Manual:** `docs/salon/manual/architecture.md` has the new table row and, under "A compressed session", where the count is shown. I also named `task_status` given a step as the `StepStatus` tool, since there is no separate `step_status` tool. `compressAt` and when a session is compressed are untouched. - **Tests:** they cover none, one, two in one attempt, one in each of two attempts (not friction), an unknown size and a resumed attempt, in both status texts and in friction.  I added no package or project reference. | 34484 | f2c12c3c |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - unverified: Friction page and `salon friction` output not seen   I didn't open the friction page with look, and I didn't run `salon friction`. From reading the code, both show the new kind through `Friction.Name` and `FrictionText.Line`, which gives a line like `compressed: implement attempt 1: session compressed 3 times; tokens before each: …`. `FrictionItems.razor` also uses `Friction.Name`. No `src` code stores `FrictionKind` as a number. - follow-up: One step-status assertion is weak   In `A_steps_status_gives_each_compressed_attempt_its_count_and_sizes` (DeskFrictionTests), `Assert.Contains("Attempt 1: ", told)` doesn't check that the compression line sits under attempt 1 rather than attempt 2. The exact-match change in DeskStatusTests (`Attempt 1: failed\n  Its session was compressed…`) does pin the placement, so nothing needs fixing now. | 66288 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `6F10EE8D6795D397`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 2 tests failed: `Salon.Core.Tests.DeskStatusTests.A_status_gives_each_steps_…` and 1 more. It was run twice: Salon.Core.Tests.DeskStatusTests.A_status_gives_each_steps_write_scope_the_files_changed_and_the_budget, Salon.Core.Tests.DeskStatusTests.A_steps_status_gives_what_every_attempt_of_it_said_and_is_null_for_no_such_step alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 9,390 tests passed

## Tool calls

- implement attempt 1: `read_file` 12, `search_files` 11, `list_files` 1, `test` 1, 5 refused
- implement attempt 2: `read_file` 2, `search_files` 4, `test` 1
- review attempt 1: `read_file` 2, `search_files` 4, `test` 1, 1 refused

## Loops

- check back to implement, iteration 1

## Friction

- refused: implement attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `read_file` refused 3 times: "Choose part (optionally whole), line with lines, or after or offset with count."
- waited: 14 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- unverified: Friction page and `salon friction` output not seen   I didn't open the friction page with look, and I didn't run `salon friction`. From reading the code, both show the new kind through `Friction.Name` and `FrictionText.Line`, which gives a line like `compressed: implement attempt 1: session compressed 3 times; tokens before each: …`. `FrictionItems.razor` also uses `Friction.Name`. No `src` code stores `FrictionKind` as a number. - follow-up: One step-status assertion is weak   In `A_steps_status_gives_each_compressed_attempt_its_count_and_sizes` (DeskFrictionTests), `Assert.Contains("Attempt 1: ", told)` doesn't check that the compression line sits under attempt 1 rather than attempt 2. The exact-match change in DeskStatusTests (`Attempt 1: failed\n  Its session was compressed…`) does pin the placement, so nothing needs fixing now."

## Files reported changed

- `docs/salon/manual/architecture.md`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Friction.cs`
- `tests/Salon.Core.Tests/DeskFrictionTests.cs`
- `tests/Salon.Core.Tests/DeskTests.cs`
- `tests/Salon.Core.Tests/FrictionTests.cs`
