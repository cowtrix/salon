---
task: 20270101-0032-reviewed
address: SAL-TK-1247
workflow: reviewed
steps: SAL-PL-111q
stopped: reviewed
started: 2026-12-31T13:32:15Z
ended: 2026-12-31T13:50:23Z
branch: sal/tk-1247
base: f53e763f86ba977766d404928b1910acfa1a0801
tokens: 136903
by-model: claude-opus-5-6=42691, claude-sonnet-5-6=51521
budget: 0
---

# Task 20270101-0032-reviewed

## Task

> **The cause.** In `src/Salon.UI/World/Outline.razor`, the fragment `Row` gives the class `ended` to every plan whose node is not `Live`. A landed plan is never `Live`, also while its mend runs. `.outline .row.ended` in `src/Salon.UI/wwwroot/salon.css` fades the row and puts it in italics.
>
> **The rule to use.** `WorldSession.UnderWay(WorldNode)` in `src/Salon.UI/WorldSession.cs` is what `GroupOf` uses to put a plan under Active: a live plan, or a landed one with a live task directly beneath it. Use it in place of `node.Live` in that class expression, and keep the test that the node is a plan. Settled: use `UnderWay`, not `GroupOf`, so that an ended plan listed under "Needs attention" with no mend running keeps its look. Change neither `UnderWay`, `GroupOf` nor the CSS. The words of the row's state badge stay as they are.
>
> **The test.** Add it to `tests/Salon.UI.Tests/PlanOutlineTests.cs`.
> - Copy the shape of `A_finished_or_declined_plan_reads_as_ended`, with that file's `WorldWith` and `Listed`. It asserts on the row's `ClassList`. It must still pass unchanged.
> - Copy the data from `A_landed_plan_with_nothing_left_to_you_stays_under_way_until_its_mend_ends` in `tests/Salon.UI.Tests/FollowUpsDialogTests.cs`: a plan with `Landed = true, Finished = true`, and a mend task with `Plan = "TST-PL-1"`. `Samples.Running() with { DrivenBy = 4242 }` is the running mend, which asks nothing of the person. `MergeSamples.Merged()` is the ended one. In `PlanOutlineTests`, check that the task's `Repository` is `FakeFeed.Demo`, as the first test there sets it.
> - Assert that the row has no class `ended` while the mend runs, and has it once the mend is merged. The first assertion must fail without the change.
>
> The scene `plan-waits-on-you` shows the case: in its list, DEM-PL-4 stands under Active and should no longer be faded, while the plans in the history still are.
>
> The step's line, as the user approved it: **Un-grey a landed plan while it mends.** In the list, a landed plan whose mend has not ended stands under Active, but its row is still faded and in italics like an ended plan. Draw its row as that of a plan under way, by the same rule that puts it under Active. Every other ended plan keeps its look. A test covers both.
>
> This is step SAL-PL-111q of the plan in docs/salon/plans/SAL-PL-111-follow-ups-and-landed-plans.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I built SAL-PL-111q: a landed plan is no longer faded or in italics in the list while its mend runs.  **What changed** - `src/Salon.UI/World/Outline.razor`: the `ended` class now goes on a plan where `!Session.UnderWay(node)`, not `!node.Live`. `UnderWay`, `GroupOf`, the CSS and the badge wording are unchanged. - `tests/Salon.UI.Tests/PlanOutlineTests.cs`: added `A_landed_plan_reads_as_ended_only_once_its_mend_has_ended`. The row has no `ended` class while the mend runs, and has it once the mend is merged. - I ticked SAL-PL-111q in the plan.  Both files are ones the plan lists for the step. The manual says nothing about the faded look, so I left it as it was.  **Verification** - With the old condition put back, the new test failed on its first assertion. With the change restored, the 19 tests in `PlanOutlineTests` and `FollowUpsDialogTests` pass, including `A_finished_or_declined_plan_reads_as_ended` unchanged. - The build passes. - In the list on the `plan-waits-on-you` scene, DEM-PL-4 stands under Active and is not faded. DEM-PL-1 and DEM-PL-3 in the history still are.  Nothing is left undone. I did not run the full test suite; the workflow's `check` step does that. | 51521 | 36c40661 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: pass | 85382 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2335C7A7A982841B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,624 tests passed

## Tool calls

- implement attempt 1: `search_files` 4, `read_file` 5, `test` 3, `build` 1, `look` 1, `plan_step` 1
- review attempt 1: `read_file` 4, `search_files` 5, `build` 1, `test` 1, `look` 2

## Friction

- waited: 9 min in all to start or for the machine's resources

## Files reported changed

- `src/Salon.UI/World/Outline.razor`
- `tests/Salon.UI.Tests/PlanOutlineTests.cs`
