---
task: 20261227-1904-reviewed
address: SAL-TK-1033
workflow: reviewed
steps: SAL-PL-92r
stopped: reviewed
started: 2026-12-27T08:04:27Z
ended: 2026-12-27T08:19:29Z
branch: sal/tk-1033
base: c21a82d40c8f2dc64a8a48cf1e9ccc787e6ee62f
tokens: 156209
by-model: claude-opus-5-6=49929, claude-sonnet-5-6=56351
budget: 0
---

# Task 20261227-1904-reviewed

## Task

> Start in these places:
> - `src/Salon.Core/PlanRun.cs`, `PointerConflict.Told(pointers, ours, theirs)`: the shared message. It has two endings, one for two diverged commits and one for a side with no pointer. Both say to merge "the branches here by hand" and name no direction.
> - `src/Salon.Core/Owner.cs`, where the plan's conflict is worded (`byHand`): this text is both what the owner is told and the plan's escalation. It adds that no step of the plan starts while the conflict stands.
> - `src/Salon.Engine/PlanTasks.cs`, `ForMend`: the refusal of `--mend`, which is the message alone.
>
> In both callers `ours` is the plan's branch (`state.Branch`) and `theirs` is the repository's branch (`state.Into`).
>
> Settled:
> - `Told` has a third caller, `Driver.TakeInConflict`, for a task's own conflict. There the direction is already said after the shared message, and that escalation keeps its text exactly. So the direction is for the plan's conflict only. Word it once in `PlanRun.cs`, beside `Told`, and let the two callers of the plan use it, so that they cannot drift apart.
> - The direction must read right after both endings of the message.
> - Say the reason in a few words too: the other way round lands the plan's work without its gate.
> - No command records the merge. The server finds it on the plan's branch by itself (`docs/salon/concepts/SAL-CN-9-plan-branch.md`, "The plan's branch and the repository's"). So do not carry over the words about `salon update` and a retry from the task's escalation.
>
> Tests to change:
> - `tests/Salon.Engine.Tests/OwnerMendTests.cs`: the test that builds `PointerConflict.Told(conflicted.Pointers, branch, into)` and looks for it in `SaidBySalon`.
> - `tests/Salon.Engine.Tests/SubmoduleTests.cs`: `A_plans_pointer_conflict_is_recorded_with_its_commits_and_is_not_mended_by_hand`. It asserts twice that the refusal of `ForMend` equals `Told`, and it runs for both endings.
> - In each, assert the direction with the two branch names in their order, written out in the test. A comparison with the production text alone would pass with the names swapped.
> - `A_task_that_moves_a_pointer_moved_elsewhere_escalates_to_be_merged_by_hand` in `SubmoduleTests` holds the task's own escalation, and should pass unchanged.
>
> `SubmoduleTests` is in the `process` tier, which no check of this task runs. Run the class with the `test` tool and `everyTier` true, and say in your account what it answered.
>
> The step's line, as the user approved it: **Pointer conflict names the direction.** Where the repository's branch conflicts with the plan's branch in a submodule's pointer, what the owner is told, the plan's escalation and the refusal of `salon task <workflow> --mend` say to merge the repository's branch into the plan's branch, both by name, in one merge commit, and not the plan's branch into the repository's, which would land the plan's work without its gate. Today they say "merge the branches here by hand". The escalation of a task's own conflict already names the direction and keeps its words. The tests in `OwnerMendTests` and `SubmoduleTests` catch a message of a plan's conflict that lacks the direction.
>
> This is step SAL-PL-92r of the plan in docs/salon/plans/SAL-PL-92-git-submodules.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-92r` is built and ticked. A plan's pointer conflict now says which way to merge, with both branches by name. The build passes, and all 26 tests in `SubmoduleTests` and `OwnerMendTests` passed with `everyTier` true, including the `process` tier.  **What changed** - `PointerConflict.ToldOfPlan` in `PlanRun.cs` adds this after the shared message: "That merge is of {into} into {branch}, in one merge commit, and not of {branch} into {into}, which would land the plan's work without its gate." - The owner's news and the plan's escalation (`Owner.cs`), and the `--mend` refusal (`PlanTasks.ForMend`), now use it. - A task's own escalation still uses `Told`, so its wording is unchanged. Its test passed without edits. - The tests in `OwnerMendTests` and `SubmoduleTests` write out the direction with the branch names in order, so swapped names would fail them.  **Files the plan doesn't list** I also changed `docs/salon/manual/workflows.md` and `docs/salon/concepts/SAL-CN-9-plan-branch.md`. Both describe how to merge this conflict by hand, and neither gave the direction for a plan.  **Left as it was** If the owner asks for a mend of such a conflict, the refusal in `OwnerRoom.cs` still says only "That merge is the user's to make by hand: pass it up." It gives no merge instruction, and the owner already gets the direction with the news of the conflict. | 56351 | 98b92060 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: "That merge" can point at the library's merge   `PointerConflict.ToldOfPlan` in `src/Salon.Core/PlanRun.cs` opens its sentence with "That merge is of …". After the ending for two diverged commits, the words just before it are "with the pointer at the library's merge.", so "That merge" can first be read as the merge in the library's repository. The same message already uses "it is that merge" for the library's merge. The two branch names, and the reason about the gate, settle the meaning, so the direction is not wrong. An opening that names the merge would read at once after both endings, such as "Here, merge {into} into {branch}, in one merge commit, and not {branch} into {into}, which would land the plan's work without its gate." The strings written out in `OwnerMendTests` and `SubmoduleTests` would change with it. | 99858 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `4479FB3B385C022F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,927 tests passed

## Tool calls

- implement attempt 1: `search_files` 9, `read_file` 6, `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 8, `search_files` 5, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: "That merge" can point at the library's merge   `PointerConflict.ToldOfPlan` in `src/Salon.Core/PlanRun.cs` opens its sentence with "That merge is of …". After the ending for two diverged commits, the words just before it are "with the pointer at the library's merge.", so "That merge" can first be read as the merge in the library's repository. The same message already uses "it is that merge" for the library's merge. The two branch names, and the reason about the gate, settle the meaning, so the direction is not wrong. An opening that names the merge would read at once after both endings, such as "Here, merge {into} into {branch}, in one merge commit, and not {branch} into {into}, which would land the plan's work without its gate." The strings written out in `OwnerMendTests` and `SubmoduleTests` would change with it."

## Files reported changed

- `docs/salon/concepts/SAL-CN-9-plan-branch.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Core/Owner.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Engine/PlanTasks.cs`
- `tests/Salon.Engine.Tests/OwnerMendTests.cs`
- `tests/Salon.Engine.Tests/SubmoduleTests.cs`
