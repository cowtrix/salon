---
task: 20270101-1307-reviewed
address: SAL-TK-1263
workflow: reviewed
steps: SAL-PL-119a
stopped: reviewed
started: 2027-01-01T02:08:03Z
ended: 2027-01-01T02:35:45Z
branch: sal/tk-1263
base: fd03e673677b9f69e8fa92f13dfb6d774b3224a3
tokens: 414569
by-model: claude-opus-5-6=118960, claude-sonnet-5-6=176649
budget: 0
---

# Task 20270101-1307-reviewed

## Task

> Why: a landing takes up to minutes because it asks git, for each task of the plan, about every squash any log recorded, and does so twice. It runs inside the server's round and under the lock of the plan's log.
>
> Start here:
> - `src/Salon.Engine/PlanLandings.cs`: `Land`, `Unauthorised` and `Squashed`. The last two each hold the same filter: `task.Merged is { } merged && repository.IsAncestor(merged, at) && !isIn(merged, from)`. This is what to find once and give to both.
> - `src/Salon.Engine/LandedWork.cs`: `Judge` (whole histories, a fixed number of questions, null for not known) and `In`, which it must agree with.
> - `src/Salon.SourceControl.Abstractions/ISourceControl.cs`: `Behind` and `Present`. `Behind([at])` is the one question in place of `IsAncestor(merged, at)` for each task.
> - `src/Salon.Engine/PlanScheduler.cs`, `TryLand`: to read only. It catches `SourceControlException`, and the landing is tried again at a later look.
>
> Settled:
> - Find the tasks where `Unauthorised` is called today, after the landing is known to be at the head and its choices answered, so that a landing that ends earlier asks nothing new. `at` and `from` do not change between the two uses.
> - Ask `Judge` only of the merges that are behind `at`, and with `from` as the tip. Keep the order of `state.Tasks`, which the commit's body follows.
> - `Judge` throws nothing where git fails: it gives null. If any commit asked about is null, throw a `SourceControlException` inside the `log.Append` callback of `Land`, before anything is withdrawn, squashed or moved. That is how a failure of `LandedWork.In` ends a landing today, for the scheduler and for an approval from the page or a command. Do not count null as not landed: that could withdraw the person's approval over one failed question. Do not count it as landed: that could let through work a Specialist may no longer land.
> - A log that cannot be opened is passed over by both `In` and `Judge`. Leave that as it is.
> - `LandedWork.In` stays for its other callers. `PlanFinishing`, `SpecialistEvents` and `OutsideMet` are not changed here, though they ask it too. `DelegatedWork.Refusal` still reads the changes of each delegated task that the landing carries: that is not the question of what has landed.
> - `LandedWork.cs` may need no change.
>
> Tests, in `tests/Salon.Engine.Tests`:
> - `PlanSquashLandingTests.cs` has the fixture to copy: `Shown`, `Start`, `Show`, `Approve`, and `The_body_of_a_squash_lists_the_tasks_its_landing_carried_by_address` for a task landed by an earlier gate.
> - `DelegatedAuthorityTests.cs`: `A_plan_does_not_land_work_the_grant_no_longer_allows` and `Work_landed_at_an_earlier_squashed_gate_does_not_refuse_the_next_gate` hold what is refused and what is not. They should pass unchanged.
> - `LandedWorkTests.cs`: `SquashedLanding.Of` writes a squashed landing into the repository and a plan's log, for more squashes recorded.
> - `RecordingSourceControl` in `DriverSourceControlSeamTests.cs` lists the calls made on an opened repository, and what its `Before` throws is what the call throws: use it both to count and to fail a question.
> - `tests/Salon.Host.Tests/DeskListCountsTests.cs` shows the shape of both: the calls of a small world equal to those of a large one, and a failure at the nth call of `Behind` or `Present`.
>
> For the count, compare a landing of few tasks and squashes with one of many. Three things would blur it:
> - Use a gate that is not the plan's last, as the last one also writes the plan's summary and runs `PlanFinishing`, which still uses `In`.
> - Use tasks that are not delegated.
> - Have at least one recorded squash in the repository's branch in both worlds, as `Judge` skips a question where there is none.
>
> For a failed question, cover the one about the plan's tip and each one in `Judge` that is reached. After each, the log holds no new `LandingWithdrawn`, `LandingSquashed` or `LandingMerged`, no branch has moved, and the approval stands. The same landing then merges once git answers. Include a case with a delegated task that an earlier gate landed by a squash and whose grant has narrowed since: taking null for not landed would withdraw the approval there.
>
> Done when those tests pass, each fails if its fault is put back, and the existing landing tests pass with their expectations unchanged.
>
> In your account, say for the gate that follows: how many questions a landing now asks and what, if anything, still grows with tasks or squashes; whether a landing could let through what it refused before; and what happens to an approval when a question fails.
>
> The step's line, as the user approved it: **Ask in bulk what has landed.** In `PlanLandings.Land`, the tasks whose merge the plan's tip holds and the repository's branch does not are found once, for `Unauthorised` and `Squashed` both: what is behind the plan's tip with one question in place of `IsAncestor` for each task, and what has landed with one call of `LandedWork.Judge` in place of `LandedWork.In` for each. Where `Judge` does not know of one of them, the landing ends as it does today when git fails: nothing is merged, withdrawn or recorded, and it is tried again. What a landing carries, refuses and names in its commit stays the same. Tests on the simulated repository count the questions a landing asks, and catch a count that grows with the tasks of the plan or with the squashes recorded, a task landed by an earlier gate named again, a task's work carried by a squash taken for not landed, and an approval withdrawn or a landing merged where the question failed.
>
> This is step SAL-PL-119a of the plan in docs/salon/plans/SAL-PL-119-quicker-landings.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-119a` is built and ticked. A landing now finds the tasks it carries once, in a new `Carried` method in `src/Salon.Engine/PlanLandings.cs`, and uses that list for both the grant check and the commit's body. `LandedWork.cs` needed no change.  The build passes, as do the landing tests and the other test classes I selected. I did not run the whole first tier; the `check` step does.  **Tests** - **Count:** in `PlanSquashLandingTests.cs`, a landing with 1 task and 1 recorded squash asks the same calls as one with 4 tasks and 5 squashes. The count leaves out `MainRootFolder` and `RootFolder`, which only say where the repository is. - **Failed question:** in `DelegatedAuthorityTests.cs`, each of the five questions is failed in turn, after an earlier squashed gate and under a narrowed grant. I moved the setup of `Work_landed_at_an_earlier_squashed_gate_does_not_refuse_the_next_gate` into a shared helper; its expectations are unchanged. - **Faults put back:** I restored each fault in turn and a test failed every time. The existing body and grant tests already catch a task named again, or squash-carried work taken for not landed, so I added none for those.  **For the gate** - **Questions asked about what has landed:** at most five, once: four `Behind` and one `Present`. With no squash on the repository's branch it is at most three. - **What still grows:**   - The history git lists to answer `Behind`, and the ids given to `Present`.   - The log and record files read from disk.   - The grant check's questions for each delegated task carried.   - At the plan's last gate only, `PlanFinishing`, which still asks git about recorded squashes after the merge. - **Could it let through what it refused before:** no, as far as reading the code shows. `Judge` agrees with `In` wherever it has an answer, and any unknown answer stops the landing. One difference: if a question fails after every task is already settled, the landing now goes ahead. - **When a question fails:** the approval stays. Nothing is merged, withdrawn or recorded as squashed, and no branch moves. The server tries again at a later look, and the plan keeps its place in the queue as before. An approval from the page or a command shows an error.  **Not verified:** how long a landing now takes on real git. The tests count questions on the simulated repository, and `SAL-PL-119g` looks at real landings. | 176649 | 35cf9848 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: Time a landing now takes on real git   The tests count questions on the simulated repository, and no tool here times a landing on git. SAL-PL-119g covers this: with a build that holds this change installed, look at the next five or so landings. Each should merge within about 30 seconds of having its approval, its passed checks and the head of the queue. The plan measured about 250 seconds in two landings that this step may not explain. - unverified: Putting each fault back was not repeated   The author says that each fault was restored in turn and a test failed every time. A reviewer may change no file, so I checked this by reading only. In PlanSquashLandingTests the count compares all calls but the two folder properties, so a question for each task or each squash would make the two worlds differ. In DelegatedAuthorityTests the failed-question cases expect a throw, no withdrawal and unmoved branches, so taking null for landed or for not landed would fail them. - follow-up: A plan's last gate still asks git for each squash   PlanFinishing.OfItself runs at the end of PlanLandings.Land, after the merge is recorded, and still uses LandedWork.In. The task leaves it out on purpose. The line that SAL-PL-119b records for a slow landing gives the time after the gate's tick, which will show whether it is worth changing. | 237920 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `ACF917A978FD6256`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,793 tests passed

## Tool calls

- implement attempt 1: `read_file` 9, `search_files` 18, `build` 3, `test` 10, `plan_step` 1
- review attempt 1: `read_file` 7, `search_files` 12, `test` 1, 1 refused

## Friction

- waited: 10 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused once: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- unverified: Time a landing now takes on real git   The tests count questions on the simulated repository, and no tool here times a landing on git. SAL-PL-119g covers this: with a build that holds this change installed, look at the next five or so landings. Each should merge within about 30 seconds of having its approval, its passed checks and the head of the queue. The plan measured about 250 seconds in two landings that this step may not explain. - unverified: Putting each fault back was not repeated   The author says that each fault was restored in turn and a test failed every time. A reviewer may change no file, so I checked this by reading only. In PlanSquashLandingTests the count compares all calls but the two folder properties, so a question for each task or each squash would make the two worlds differ. In DelegatedAuthorityTests the failed-question cases expect a throw, no withdrawal and unmoved branches, so taking null for landed or for not landed would fail them. - follow-up: A plan's last gate still asks git for each squash   PlanFinishing.OfItself runs at the end of PlanLandings.Land, after the merge is recorded, and still uses LandedWork.In. The task leaves it out on purpose. The line that SAL-PL-119b records for a slow landing gives the time after the gate's tick, which will show whether it is worth changing."

## Files reported changed

- `src/Salon.Engine/PlanLandings.cs`
- `tests/Salon.Engine.Tests/DelegatedAuthorityTests.cs`
- `tests/Salon.Engine.Tests/PlanSquashLandingTests.cs`
