---
task: 20270101-1617-reviewed
address: SAL-TK-1276
workflow: reviewed
steps: SAL-PL-119e
stopped: reviewed
started: 2027-01-01T05:17:12Z
ended: 2027-01-01T05:29:54Z
branch: sal/tk-1276
base: 5ba93fc0f7871a02869cd13d36001fd448c79c93
tokens: 435793
by-model: claude-opus-5-6=124341, claude-sonnet-5-6=187111
budget: 0
---

# Task 20270101-1617-reviewed

## Task

> Read first, in the plan's document (`docs/salon/plans/SAL-PL-119-quicker-landings.md`), "The stopped mend" under "The author's choices". It is settled that the place is not kept while the mend stands still, and that the landing goes directly behind the head once it takes a place again.
>
> **Where to start**
>
> `src/Salon.Core/MergeQueue.cs`
> - `MergeGate`: the new member needs a default of false, so that the callers that do not set it and a file without it still work. The options in `MergeQueueFile` leave out only nulls, so a false needs its own attribute to stay out of the file. `NeverBegan` in `src/Salon.Core/PlanRun.cs` shows the attribute in use.
>
> `src/Salon.Engine/MergeQueue.cs`
> - `PlanPlace.AtHeadAsLogged`: it already reads the state under the plan log's lock. `PlanState.Mending` (`PlanRun.cs`) is the mend of the conflict that stands, and leaves dropped mends out. The member is true only where a landing is approved and `Mending` is there with no `Merged`.
> - `MergeQueueFile.InOrder` and `Join`: both sort or compare by `Unapproved`, which knows two groups. Give both one rank of three. If only `InOrder` changes, a waiting place whose mend has begun or merged keeps its old position until something else re-sorts the queue, and then does not go to the end of its new group. An unapproved place never ranks first, whatever the file says of its mend. A task's place has no gate and stays with the other approved work.
> - The summaries of `IMergeQueues` and `InOrder` say the order, and change with it.
>
> Who asks for the place
> - `PlanScheduler.Ready` and, for a mend that is resumed, `Driver.PlanTurn` both go through `AtHeadAsLogged`. Each passes only the gate's letter, so neither should need a change.
> - `src/Salon.Engine/PlanLandings.cs` also calls `AtHead` with a `MergeGate` of its own, just before it merges, where the plan's branch already holds the repository's. Check that this call and `AtHeadAsLogged` cannot give one waiting place two ranks in turn. If they can, have both take the member from one rule.
>
> **Documents**
> - SAL-CN-20, "Rules", the paragraph that begins "The first place in a queue is the head". It says "first come, first served within each" of two groups, and what happens to a waiting place whose approval is given or withdrawn. Add what happens when its mend merges.
>
> **Tests**
> - In `MergeQueueTests.cs`, copy `Behind_the_head_approved_landings_and_tasks_go_ahead_of_unapproved_plans_each_group_as_it_came`, `A_waiting_place_whose_approval_changes_goes_to_the_end_of_its_new_group_and_the_head_stays` and `A_file_in_another_order_is_put_right_at_the_next_join`. `Left` there writes a file as an older build would, without the member. Assert too that a false member is not written. Cover two begun mends, which keep the order they came in, and a head whose process has gone with a begun mend behind it.
> - For plans with real logs, `LandingQueueTests.cs` is closer than `PlanSchedulerTests.cs`: it has the queue, `Show`, `Approve`, `MoveMain`, `Mends`, `MendDriver`, `Occupy` and `Holders`. `A_mend_whose_merge_is_held_gives_up_the_head_and_keeps_the_approval` shows a mend that loses the head with its approval kept, and `A_mend_that_stops_for_good_withdraws_the_approval` shows a mend cut off and resumed. The budget case should stop the mend at its budget, let other approved landings queue, then resume it and find it second while the head stays first.
>
> **In your closing account**, answer this for the gate that follows, with the member or test that shows it: can any landing but one whose mend has begun and not merged pass other approved work?
>
> The step's line, as the user approved it: **A begun mend goes next.** `MergeGate` in `src/Salon.Core/MergeQueue.cs` gains whether the approved landing has a mend begun and not merged, left out of the file where false, and `PlanPlace.AtHeadAsLogged` fills it from the plan's log. `MergeQueueFile` orders such places directly behind the head, first come, first served among them, before the other approved work. The head is never displaced. A salon of an older build still reads the file. SAL-CN-20 says the order. Tests copy `tests/Salon.Engine.Tests/MergeQueueTests.cs` and `PlanSchedulerTests.cs`, and catch a mend stopped at its budget that rejoins behind other approved landings, a head displaced, a landing with no mend begun put first, a place that keeps its rank once the mend has merged or the approval is withdrawn, and a file without the new member refused.
>
> This is step SAL-PL-119e of the plan in docs/salon/plans/SAL-PL-119-quicker-landings.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: SAL-PL-119e is built and ticked: an approved landing whose mend has begun and not merged now goes directly behind the head of the merge queue. The build passes, and so do the selected first-tier test classes, including the queue and landing ones. I did not run the whole suite or the process tier, and did not run the new tests against the old code.  **What changed** - `MergeGate.Mending` is new. It is left out of the file where false, so a file without it still reads. - `PlanPlace.GateAsLogged` fills it from the plan's log: a landing is approved, and `PlanState.Mending` is there with no `Merged`. - `MergeQueueFile` ranks places in three: begun mends, then other approved landings and tasks, then unapproved plans. The head stays where it is. - A waiting place whose mend merges moves to the end of the other approved work, and SAL-CN-20 now says so. - New tests in `MergeQueueTests.cs` cover the order. Two in `LandingQueueTests.cs` use real logs: a mend stopped at its budget and resumed, and a mend that has merged.  **A file the plan did not list:** `src/Salon.Engine/PlanLandings.cs`. Its `AtHead` call built its own `MergeGate`, and now uses the same rule as `AtHeadAsLogged`. I found no normal way to reach that call with a mend still unmerged, but could not rule it out, so one shared rule settles it. `PlanScheduler.cs`, which the plan did list, needed no change.  **For the gate, SAL-PL-119f:** can any landing but one whose mend has begun and not merged pass other approved work? **No.** - `MergeQueueFile.Rank` gives the front rank only to an approved place with `Mending`. An unapproved place ranks last whatever the file says of its mend, and a task's place stays with the other approved work. - Only `PlanPlace.GateAsLogged` sets `Mending` in salon's code. - `Landings_whose_mend_has_begun_go_directly_behind_the_head_as_they_came_and_never_displace_it` and `A_landing_whose_mend_has_merged_waits_as_any_approved_landing_does` show it.  Two limits on that answer: - "Begun" means the mend task is recorded in the plan's log, even if its first agent step has not started. - A salon of an older build reads the file, but drops `Mending` when it rewrites it. A mending place then ranks with other approved work until it next asks for its place. | 187111 | cb6c361a |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: workflows.md leaves out the begun mend's place   docs/salon/manual/workflows.md:552 tells the person that approved landings and tasks ready to merge go ahead of plans preparing a gate. That is still true, but it does not say that an approved landing whose mend was stopped goes directly behind the head once it goes on. SAL-CN-20 says it, and the plan's step named only that concept, so nothing is missing from this step. One clause in workflows.md would tell someone who raises a budget what to expect. | 248682 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `ACF917A978FD6256`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,887 tests passed

## Tool calls

- implement attempt 1: `read_file` 13, `search_files` 22, `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 11, `search_files` 11, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: workflows.md leaves out the begun mend's place   docs/salon/manual/workflows.md:552 tells the person that approved landings and tasks ready to merge go ahead of plans preparing a gate. That is still true, but it does not say that an approved landing whose mend was stopped goes directly behind the head once it goes on. SAL-CN-20 says it, and the plan's step named only that concept, so nothing is missing from this step. One clause in workflows.md would tell someone who raises a budget what to expect."

## Files reported changed

- `docs/salon/concepts/SAL-CN-20-merge-queue.md`
- `src/Salon.Core/MergeQueue.cs`
- `src/Salon.Engine/MergeQueue.cs`
- `src/Salon.Engine/PlanLandings.cs`
- `tests/Salon.Engine.Tests/LandingQueueTests.cs`
- `tests/Salon.Engine.Tests/MergeQueueTests.cs`
