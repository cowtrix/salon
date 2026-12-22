---
task: 20261222-2102-reviewed
address: SAL-TK-671
workflow: reviewed
stopped: gate
started: 2026-12-22T10:02:31Z
ended: 2026-12-22T10:16:24Z
branch: sal/tk-671
base: 7cdf233416dd32afabaee637a532ca88c929caeb
tokens: 159458
by-model: claude-opus-5-5=39002, claude-sonnet-5-5=81454
budget: 0
---

# Task 20261222-2102-reviewed

## Task

> Accept a person's mark on a plan's human step when the repository's branch holds what the step waits on.
>
> The fault. A human step that comes after another plan's step cannot be marked done until the plan's own branch holds that landing. On 2026-12-22 SAL-PL-59a, which comes after SAL-PL-58f, was refused with "SAL-PL-59a comes after what is not done: SAL-PL-58f." though SAL-PL-58f had landed on main. The page and `salon plan show` offered the step, because they count a wait as met where either the plan's branch or the repository's branch holds it. `PlanMarksDone.Mark` (src/Salon.Engine/PlanMarksDone.cs) asks only the branch it ticks on. Salon takes main into a plan's branch only before an agent's step or at a gate, and every other step came after SAL-PL-59a, so the plan could not go on until the branch was moved by hand.
>
> What to change.
> 1. In `PlanMarksDone.Mark`, a wait on something outside the plan (another plan's step, a whole plan or a task) is met where the plan's branch or the repository's branch holds it, as in the scheduler, `PlanLandings` and `plan show`. The tick is still a commit on the plan's branch until the last gate has landed. The mark does not take the repository's branch in: the scheduler does that before the next agent's step, with its checks and its handling of conflicts.
> 2. `PlanSchedule.StartsAsItIs` (src/Salon.Core/PlanRun.cs) lets a step start without taking the repository's branch in when that was done less than the interval ago. It looks only at the ready step's own waits. With the first change, an agent's step after a ticked human step could start on a branch that lacks what the human step waited on. Make it follow waits back through ticked human steps, and their parts, so that the repository's branch is taken in first where only that branch holds such a thing.
> 3. Update SAL-CN-7, "Human steps and landing", with the rule for a mark, and SAL-CN-8, "How the server starts steps", with the second change.
>
> Tests, in the first tier on the simulated repository:
> - A human step after another plan's step can be marked once that step has landed on the repository's branch, though the plan's branch does not hold the landing.
> - The mark is refused, and nothing is recorded, while the other plan's step has not landed.
> - An agent's step after that human step starts only once the plan's branch holds the landing, though the repository's branch was taken in less than the interval ago.
>
> Bounds. No change to what the page offers, to landings, or to how a conflict is mended.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I made both code changes and added tests, but I did not update SAL-CN-7 or SAL-CN-8. `docs/salon/concepts` is outside this step's write scope. The tests I ran pass: `PlanTakeInIntervalTests`, `PlanMarkDoneTests` and `PlanScheduleTests`. I did not run the whole suite or a separate build; salon's checks cover that.  **Code** - **The mark:** `PlanMarksDone.Mark` now counts a wait outside the plan as met where the plan's branch or the repository's branch holds it. The tick is still a commit on the plan's branch, and the mark does not take the repository's branch in. - **The interval rule:** `PlanSchedule.StartsAsItIs` now also follows waits back through ticked human steps and their parts. It requires the plan's branch to hold what those steps waited on outside the plan. If only the repository's branch holds it, the plan's branch takes the repository's branch in first. This is the new `HumanWaitsHeld` helper in `src/Salon.Core/PlanRun.cs`.  **Tests** The three tests are in `tests/Salon.Engine.Tests/PlanTakeInIntervalTests.cs`, on the simulated repository. - **Refused before landing:** a human step in TST-PL-2 after TST-PL-1a is refused while TST-PL-1 has not landed, and nothing is recorded. - **Accepted after landing:** the same step can be marked once TST-PL-1 has landed on main, though TST-PL-2's branch lacks the landing. - **Agent step waits:** the step after the marked human step does not start while the plan's branch lacks the landing, though a take-in was recorded a moment ago. That round takes main in instead.  **Still to do** - **SAL-CN-7 "Human steps and landing":** it should say a wait outside the plan is met for a mark where the plan's branch or the repository's branch holds it. The tick stays on the plan's branch, and the mark does not take the repository's branch in. - **SAL-CN-8 "How the server starts steps":** it should say `StartsAsItIs` also follows waits back through ticked human steps and their parts, so the repository's branch is taken in first where only it holds what they waited on.  **Not verified** I did not run the third test against the old `StartsAsItIs`, so I have not seen it fail without the fix. It sets up the recent take-in by appending a `BranchTookIn` event by hand.  No package or project references were added. | 81454 | da50cf3b |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: SAL-CN-7 and SAL-CN-8 not updated (item 3)   Item 3 of the task is undone. The `reviewed` workflow's author may write only `src/**` and `tests/**`, so this task could never write `docs/salon/concepts/`, and sending the change back would not fix that. Someone who can write docs still has to update both concepts. SAL-CN-7 "Human steps and landing" should say that, for a mark, a wait outside the plan (another plan's step, a whole plan or a task) is met where the plan's branch or the repository's branch holds it. The tick stays a commit on the plan's branch until the last gate lands, and the mark does not take the repository's branch in. SAL-CN-8 "How the server starts steps" should say that `StartsAsItIs` also follows waits back through ticked human steps and their parts. Where only the repository's branch holds what such a step waited on, the plan's branch takes that branch in before the next step starts. - follow-up: Test comment contradicts the BranchTookIn it writes   In `PlanTakeInIntervalTests.A_step_after_a_marked_human_step_takes_main_in_first_where_only_main_holds_what_that_waited_on`, the comment says the branch was taken in "before the landing". The event it appends sets `From = repo.Head()`, which is main after the landing. The test still works: the scheduler decides whether the branch is behind main from the real commits, and only the recent `TookInAt` matters here. The comment, or `From`, should be changed to match. In `PlanMarksDone.Mark`, `main` is the same commit as `from` once the plan has landed, and `ResolveBranch(into)` is now called twice. This is harmless. | 78004 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `4BC194015DCE37BC`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,637 tests passed

## Tool calls

- implement attempt 1: `read_file` 10, `search_files` 15, `list_files` 1, `test` 2, 3 refused
- review attempt 1: `read_file` 3, `search_files` 3, 2 refused

## Friction

- refused: implement attempt 1: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `read_log` refused once: "The task's description does not cite SAL-TK-671, so its log is not given."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: SAL-CN-7 and SAL-CN-8 not updated (item 3)   Item 3 of the task is undone. The `reviewed` workflow's author may write only `src/**` and `tests/**`, so this task could never write `docs/salon/concepts/`, and sending the change back would not fix that. Someone who can write docs still has to update both concepts. SAL-CN-7 "Human steps and landing" should say that, for a mark, a wait outside the plan (another plan's step, a whole plan or a task) is met where the plan's branch or the repository's branch holds it. The tick stays a commit on the plan's branch until the last gate lands, and the mark does not take the repository's branch in. SAL-CN-8 "How the server starts steps" should say that `StartsAsItIs` also follows waits back through ticked human steps and their parts. Where only the repository's branch holds what such a step waited on, the plan's branch takes that branch in before the next step starts. - follow-up: Test comment contradicts the BranchTookIn it writes   In `PlanTakeInIntervalTests.A_step_after_a_marked_human_step_takes_main_in_first_where_only_main_holds_what_that_waited_on`, the comment says the branch was taken in "before the landing". The event it appends sets `From = repo.Head()`, which is main after the landing. The test still works: the scheduler decides whether the branch is behind main from the real commits, and only the recent `TookInAt` matters here. The comment, or `From`, should be changed to match. In `PlanMarksDone.Mark`, `main` is the same commit as `from` once the plan has landed, and `ResolveBranch(into)` is now called twice. This is harmless."

## Files reported changed

- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Engine/PlanMarksDone.cs`
- `tests/Salon.Engine.Tests/PlanTakeInIntervalTests.cs`
