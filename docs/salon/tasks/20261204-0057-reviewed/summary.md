---
task: 20261204-0057-reviewed
address: SAL-TK-140
workflow: reviewed
steps: SAL-PL-9h
stopped: reviewed
started: 2026-12-03T13:57:57Z
ended: 2026-12-03T14:06:31Z
branch: sal/tk-140
base: f462135efed39a97f2411bde008ed4f85e0feb4a
tokens: 124771
budget: 0
---

# Task 20261204-0057-reviewed

## Task

> Why: the person said "we approved PL-7, but the gate still shows the escalated orange state".
>
> What is there now:
> - `StateOf` in `src/Salon.Core/PlanView.cs` gives a gate step `PlanStepState.AtGate` whenever `state.Landing?.Gate` or `state.Approving?.Gate` is its letter.
> - `src/Salon.Core/WorldView.cs` draws `AtGate` as `NodeState.AwaitingHuman` with `WaitsOnHuman`, and the "Waiting on you" counts (Sidebar.razor, Plane.razor, Outline.razor) are made from that flag.
> - The folding is in `src/Salon.Core/PlanRun.cs`: `LandingApproved` sets `Approving`; `BranchTookIn` clears `Landing` and moves `Approving` to the new commit; a passing `LandingChecked` sets `Landing` again with `Approving` still standing; `LandingMerged`, `LandingWithdrawn` and the like clear both, and a failed check of the branch can clear `Approving`.
>
> Build: a gate whose landing is approved and not yet merged, including while the server takes in the repository's branch and runs the checks again (and once those have passed and the merge is still to be made), is drawn as running, not as waiting on the person, and is not counted under "Waiting on you". A landing withdrawn shows as it did before this change. A gate shown and not yet approved still waits on the person. Check what else reads `AtGate` or the landing view (links, labels, the landing section in `src/Salon.UI/Components/PlanCommands.razor`) so that nothing about an approved gate still says it waits on the person because of its step state. An escalation that itself waits on the user still marks its node as now.
>
> Done when: tests in `Salon.Core.Tests` cover the gate's step state and its world node (not `WaitsOnHuman`) right after approval, after the taking in, after the checks pass again, and after a withdrawal. Update tests that expected the old state. Build and tests pass. Write only within src/** and tests/**, apart from ticking your step with the tool given for that.
>
> The step's line, as the user approved it: **An approved landing waits on no one.** A gate whose landing is approved and not yet merged, while the server takes in the repository's branch and runs the checks again, is drawn as running, not as waiting on the person, and is not counted under "Waiting on you"; a landing withdrawn shows as it did before. Tests in `Salon.Core.Tests`.
>
> This is step SAL-PL-9h of the plan in docs/salon/plans/SAL-PL-9-page-observations.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: An approved landing's gate is now drawn as running and is no longer counted under "Waiting on you". That holds right after approval, after the repository's branch is taken in, and after the checks pass again. I ticked step h of SAL-PL-9.  **Changes** - **Gate state** (`src/Salon.Core/PlanView.cs`): an approved, unmerged gate is `Running`, so its node and incoming links show as running. A shown, unapproved landing is still `AtGate`. So is a landing shown at a different commit from the approved one, because the landing section offers Approve for it. I updated the doc comments on both states. - **Desk news** (`src/Salon.Core/Escalations.cs`): this goes a little beyond the step's line. Once the checks passed again on an approved landing, the Desk would have been told the plan "waits at gate … for the user to approve its landing". It is no longer told that for an approved landing. - **Escalations:** one that waits on the user still marks its node, as before.  **Checked, left as it was** - The landing section in `PlanCommands.razor` says "Approved, not yet merged." and offers "Approve again" when the merge can be retried. Neither comes from the step's state. - `salon plan show` already says an approved landing is approved and not merged.  **Tests:** I added one test in `PlanViewTests` covering the step state and world node when shown, approved, taken in, re-checked and withdrawn, plus the Desk news. No existing test needed changing. The build passes, as do all of `Salon.Core.Tests` (2030), the `PlaneTests`, `PlanColumnTests`, `PlanOutlineTests` and `DeclinedUiTests` UI classes, and `PlanBudgetTests`. I did not look at the page, since I found no mock scene with an approved landing, and did not run the process or slow tiers. | 89546 | 89abb75f |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The change is correct. `StateOf` in `src/Salon.Core/PlanView.cs:298-306` now returns `AtGate` only when the gate's shown landing is not the one approved. A gate whose landing is approved and not yet merged is `Running`. That holds right after approval, after `BranchTookIn` (which clears `Landing` and moves `Approving` to the new commit) and after a passing `LandingChecked` on that commit. `WorldView` therefore draws it as `NodeState.Running` with `WaitsOnHuman` false, so it drops out of the "Waiting on you" counts. - A withdrawn landing shows as it did before. `LandingWithdrawn` clears both `Landing` and `Approving`, so the gate falls through to Ready or Waiting as it always did. If the branch moves after approval and a different commit is checked, that landing is `AtGate` again, which is right because the person has not approved it. - Escalations still mark their nodes. `WorldView.Place` ORs `WaitsOnYou` onto the node whatever its step state. - `Escalations.DeskNews` no longer tells the Desk that a gate waits on the user when the landing shown is the approved one (`src/Salon.Core/Escalations.cs:64`). This goes slightly beyond the step's wording, but the old message was false, so it fits what the task asks. - I checked the other readers. In `PlanCommands.razor` the landing section depends on `PlanLandingView.Approved`, not on the step state, and still says "Approved, not yet merged." `MockWorld` builds a landing only for `AtGate` steps, as unapproved, which is consistent. Links treat `Running` as live, as they did `AtGate`. - The new test `An_approved_landings_gate_runs_and_waits_on_no_one_until_it_is_withdrawn` covers what the task asks for. It checks the step state, the node state and `WaitsOnHuman` when the landing is shown, after approval, after the taking in, after the checks pass again and after a withdrawal. It also covers a newly shown commit and the Desk news. No existing test expected the old state for an approved gate. - Tests: `PlanViewTests`, `WorldViewTests`, `EscalationsTests` and `PlanColumnTests` pass (88 in Core, 59 in UI); the full first-tier check passed with 6,510 tests. - Plan step h is ticked and was built in full; it did not need splitting. | 35225 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,510 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 2, `plan_step` 1
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Core/Escalations.cs`
- `src/Salon.Core/PlanView.cs`
- `tests/Salon.Core.Tests/PlanViewTests.cs`
