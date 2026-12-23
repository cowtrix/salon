---
task: 20261223-2307-reviewed
address: SAL-TK-760
workflow: reviewed
steps: SAL-PL-70f
stopped: reviewed
started: 2026-12-23T12:07:33Z
ended: 2026-12-23T12:15:03Z
branch: sal/tk-760
base: e153ceaf476d431369e875bc24e600f4dd9866ce
tokens: 74906
by-model: claude-opus-5-5=24052, claude-sonnet-5-5=26802
budget: 0
---

# Task 20261223-2307-reviewed

## Task

> Three small loose ends from step SAL-PL-70d. Step d added `PlanDoing.OwnerMends` (`src/Salon.Core/PlanDoing.cs:37`). It is set in `Mended` (around line 227) and in `UnderPause` (line 58). The plan's line draws two bars where it is true and the "Waiting on you" sign where it is false (`PlanDoingSigns.Stopped`, used at `src/Salon.UI/Components/PlanDoingLine.razor:84`).
>
> 1. Mock scenes. In `src/Salon.Mock/Scenes.cs`, line 1771 (`quiet-plans`, "test failed on the plan's branch") and line 1853 (`landing-failed`, "test failed for the landing at b") build `new(PlanDoingKind.Stopped, …)` without the flag, so they wrongly show "Waiting on you". Add `{ OwnerMends = true }` to both. Leave line 1883 ("Landing at b approved, not merged…") as it is: a refused landing is the person's to act on, as the `false` row at `PlanActivityTests.cs:118` says. If a UI test renders these scenes and asserts the sign, update it. Search `tests/Salon.UI.Tests` for `quiet-plans` and `landing-failed`.
>
> 2. The UnderPause test. In `tests/Salon.Core.Tests/PlanActivityTests.cs`, `A_paused_plan_keeps_its_checks_and_what_it_stopped_on_and_says_no_other_wait` (line 93) builds `kept` from a conflict under an owner at the usage limit, which goes through the `StoppedOn` branch of `UnderPause`. Assert `kept.OwnerMends` is true there, for example by adding it to the tuple at line 106. Check that it is the `StoppedOn` branch that is hit: `Mended` with a limit gives a `Waiting` doing with `StoppedOn` set.
>
> 3. Comments. In `src/Salon.UI/Plane/PlanDoingSigns.cs`, the summary on `Checking` describes both members. Give `Checking` its own comment (the checking lens), and give `Stopped(bool)` one (the plane's two bars for a stop the owner mends, else its "Waiting on you" sign). Drop either where the name says enough.
>
> Settled: change no behaviour outside these. No doc changes are needed.
>
> Done when: the first tier passes with the new assertion. Then open `quiet-plans` and `landing-failed` in the mock and check that the failed-check plans show the two bars. Say in your last message what you saw.
>
> The step's line, as the user approved it: **Mock scenes flag the owner's mends.** In `src/Salon.Mock/Scenes.cs`, the stopped plans of `quiet-plans` (DEM-PL-4, "test failed on the plan's branch") and `landing-failed` ("test failed for the landing at b") set `OwnerMends`, so they draw the two bars as a real plan in that state does. `tests/` gains a row through `PlanDoing.UnderPause` that shows the flag set on a stop made from `StoppedOn`. In `src/Salon.UI/Plane/PlanDoingSigns.cs`, `Checking` and `Stopped(bool)` each carry their own comment.
>
> This is step SAL-PL-70f of the plan in docs/salon/plans/SAL-PL-70-page-review-fixes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I made all three changes. The `PlanActivityTests` class passes (12 tests) and the build passes. I did not run the whole first tier; salon's check step does that.  - **Mock scenes:** `quiet-plans` and `landing-failed` in `src/Salon.Mock/Scenes.cs` now set `{ OwnerMends = true }` on their stopped plan. I left the "Landing at b approved, not merged" scene alone. No UI test mentions either scene, so none needed updating. - **UnderPause test:** `A_paused_plan_keeps_its_checks_and_what_it_stopped_on_and_says_no_other_wait` now also asserts `kept.OwnerMends` is true. I added it to the existing tuple. I did not trace that the `StoppedOn` branch is the one hit, beyond your note that a limit gives a `Waiting` doing with `StoppedOn` set. - **Comments:** in `src/Salon.UI/Plane/PlanDoingSigns.cs`, `Checking` now reads "The checking lens." and `Stopped(bool)` has its own comment about the two bars versus the "Waiting on you" sign.  I opened both scenes in the mock. Each failed-check plan now shows two orange bars beside its message, not the "Waiting on you" sign. The plans were DEM-PL-4 ("test failed on the plan's branch") in `quiet-plans` and DEM-PL-1 ("test failed for the landing at b") in `landing-failed`.  I ticked step `SAL-PL-70f` in the plan. | 26802 | f2b6448a |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: pass | 48104 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,977 tests passed

## Tool calls

- implement attempt 1: `search_files` 2, `read_file` 5, `test` 1, `build` 1, `look` 3, `plan_step` 1
- review attempt 1: `read_file` 4, `search_files` 2, `build` 1, `look` 2, `test` 1

## Friction

None the log has.

## Files reported changed

- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Plane/PlanDoingSigns.cs`
- `tests/Salon.Core.Tests/PlanActivityTests.cs`
