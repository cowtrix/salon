---
task: 20261229-0048-reviewed
address: SAL-TK-1119
workflow: reviewed
steps: SAL-PL-104b
stopped: reviewed
started: 2026-12-28T13:48:28Z
ended: 2026-12-28T14:08:54Z
branch: sal/tk-1119
base: b9236db8cdf6008d28cde4448b0786c39e6ecaaa
tokens: 718502
by-model: claude-opus-5-6=168689, claude-sonnet-5-6=381124
budget: 0
---

# Task 20261229-0048-reviewed

## Task

> Where to start
>
> - `src/Salon.Engine/PlanCarry.cs`, `Carried`: the carry rule as the step before this one left it. For each check it builds `stood` and walks by ancestry to the `newest` commits behind the one checked. The skip needs the same answer ("did the newest run fail?"), so take the walk out into something both use. Two walks would drift apart. Which records a merge, a taking in and a landing read stays as it is.
> - `src/Salon.Engine/PlanBranches.cs`: `RunAsync` (carried, then what is left, then `Resumed`, then `leaveOut`), and its callers `CheckAsync` and `CheckLandingAsync`, which write `BranchChecked` and `LandingChecked`. `TakeIn` in the same file shows the ancestry test on `plan.Conflict`.
> - `src/Salon.Engine/Driver.cs`: `CheckPlanBranchAsync` does the same for a task's merge, with its own code. `ChangedFromBase` is the rule of a task's check step: it shows which exceptions mean "cannot be read", after which every check runs. Mirror it.
> - `src/Salon.Engine/PlanHolds.cs`, `BearingOnChecks`: use it, do not write another.
> - `src/Salon.Engine/PlanRechecks.cs`, `Unpassed`: it takes the names in the failed run's `Carried` out. `BeginRecheckAll` does not go through `RunAsync`, so it runs everything already; keep it so.
> - `src/Salon.Core/PlanRun.cs`: `BranchChecked`, `LandingChecked`, `PlanState.Holds`, `PlanState.Conflict`, and `WithRun` with its callers in `Apply`. `src/Salon.Core/PlanChecks.cs`: `ChecksBegun`.
>
> Settled
>
> - A carry goes before a skip: a check that can be carried is recorded as carried, not as skipped.
> - A check with no earlier run at all can be skipped. That is the case of a plan's first merge.
> - A pass that needed a rerun is not a failure. It is carried to no other commit, but it does not stop a skip. An advisory check that did not pass (`CheckRun.Unpassed`) counts as a failure, as it does for the carry.
> - Where the newest runs behind the commit are several, on separate lines, any one that failed has the check run.
> - `docs/salon/salon.json` gets no special case. Changed on the plan's branch, it is a path no check ignores, so the checks run. Changed only on the repository's branch and taken in, it is on both sides of the comparison and does not stop a skip.
>
> Easy to get wrong
>
> - Take the skipped names out before `Resumed` and before `leaveOut`. Otherwise an advisory check that is skipped at an approved landing is recorded as `LeftOut`, or a check is listed in `ChecksBegun.Checks` that will never run.
> - A run with nothing left to run must still write its result. A merge without its `BranchChecked` stays unchecked, and a taking in without one keeps `Owed`.
> - `PlanState` passes `noneRan` to `WithRun` where `Passed` is empty, and `CarriedRun` then says that every check was carried. With some checks skipped that is untrue, so the state must not claim it.
> - A new list on a record must read from a log written before it existed. The optional lists beside it use `JsonIgnore(WhenWritingNull)`.
> - `RunOf` and `OnRerunOnly` must not come to read a skip as a pass or as a run.
>
> Tests
>
> Copy from `tests/Salon.Engine.Tests/PlanCarryTests.cs`: `Ignoring`, `Merged`, `Checks`, `TookIn`, `NoWorktrees` and `checks.Table.CommandLines` are the fixture. The nearest patterns are `Where_every_check_is_carried_nothing_runs_no_worktree_is_made_and_the_gate_is_shown`, `An_approved_landing_whose_checks_are_all_carried_lands` and `A_merge_of_documents_after_a_code_tasks_merge_runs_no_check_and_names_the_first_task`. `PlanTaskCarryTests.cs` has the merges of a real driver.
>
> - The plan's own document and its tasks' records differ from the repository's branch too. A test in which nothing is to run needs `docs/salon/plans/**` and `docs/salon/tasks/**` in `ignores`, as the config `TaskCarries` has.
> - `Merged` starts its task with `Script(Passing)`. For a plan of documents only, give the script's `Files` an ignored path, as the third pattern does.
> - Also cover: a mend's merge judged against `Conflict.From` before its taking in is recorded; a commit that does not descend from `Conflict.From` judged against `Holds`; and a comparison that cannot be read, after which the check runs.
>
> By reading, not by a run, these existing tests may now see a skip where they expect a run, because their check ignores all that differs: in `PlanCarryTests.cs`, `A_pass_on_a_commit_that_is_not_an_ancestor_is_not_carried`, `A_pass_of_the_branchs_checks_is_carried_to_a_landing_but_a_check_for_landings_only_runs` and `Nothing_is_carried_from_a_run_that_was_stopped`; in `PlanTaskCarryTests.cs`, `A_check_the_step_skipped_runs_on_the_merge`. Keep what each is about: change its setup so that a path the check reads differs, rather than turning its assertion round. Where the skip is now the right answer to the very case a test names, change the test and say so in your report.
>
> Documents
>
> Change the three places the step names. In "A check's ignores" of `docs/salon/manual/workflows.md`, also make one sentence exact while you are there: a carried entry counts as a pass "by the task whose check step passed it there". An entry that comes from a run of the plan's own branch names no task, so it should say "where one did".
>
> Not in this step
>
> - How a skipped check is worded or drawn in `salon plan show`, the summary, `read_log` and the page. A later step does that. Here it is enough that the records hold the names and that no existing text calls a skipped check passed or carried.
> - Two runs at one commit sharing their passes, and any new lock. The next step does that.
>
> The step's line, as the user approved it: **A plan's branch skips unread checks.** A check of a plan's branch is skipped where three things hold: no pass is carried to the commit, the newest run of the check behind the commit did not fail, and every path that differs between the repository's commit and the commit checked is in the check's `ignores`. Salon's catalogue is left out of those paths, as `BearingOnChecks` in `src/Salon.Engine/PlanHolds.cs` leaves it out. The repository's commit is `PlanState.Conflict.From` where the commit checked descends from it, so that a mend's merge is judged before its taking in is recorded, and otherwise `PlanState.Holds`. Where that commit is unknown or the paths cannot be read, the check runs. The rule stands in `PlanCarry.cs` beside the carry. `BranchChecked`, `LandingChecked` and `ChecksBegun` record the names of skipped checks apart from `Passed` and `Carried`, and no skip is ever a source of a carry. The rule applies after a task's merge (`CheckPlanBranchAsync`), after a taking in and at a landing (`PlanBranches.RunAsync`), to advisory checks too. A run with every check carried or skipped makes no working copy, and its gate is shown and can be approved. `salon plan recheck --all` still runs every check, and `Unpassed` in `PlanRechecks.cs` treats a skipped check as it treats a carried one. Tests in the pattern of `PlanCarryTests.cs` count the check commands. A plan of documents only merges its tasks and lands with none run. A code task taken into such a plan from the repository's branch has none run. A code path of the plan's own has the check run. A failure at an earlier commit has the check run although only documents differ. A change of `docs/salon/salon.json` on the plan's branch has the checks run. A check with no `ignores` runs. The step updates "A check's ignores" in `docs/salon/manual/workflows.md`, the rule in `docs/salon/concepts/SAL-CN-10-gate.md`, and in `docs/salon/concepts/SAL-CN-9-plan-branch.md`, "Taking in", the sentence "Every check a task runs is then run on the commit that left", which is to say that a carried or skipped check is not run.
>
> This is step SAL-PL-104b of the plan in docs/salon/plans/SAL-PL-104-branch-checks-over-document-changes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I built SAL-PL-104b: a check of a plan's branch that reads nothing the branch changed is now skipped. The build passes, and the first-tier plan, carry, rerun and skip tests pass on the simulated repository.  **What it does** - A check is skipped only when no pass can be carried to the commit, its newest run behind the commit did not fail, and every path differing from the repository's commit is in its `ignores`. - This applies after a task's merge, after a taking in and at a landing. Carry and skip share one walk in `PlanCarry.cs`. - `BranchChecked`, `LandingChecked` and `ChecksBegun` record skipped names apart from passed and carried ones. Nothing is carried from a skip. - `salon plan recheck` leaves skipped checks unrun; with `--all` they run. - I added `PlanSkipTests.cs` and updated the manual section and both concepts.  **Existing tests** Four tests (three in `PlanCarryTests.cs`, one in `PlanTaskCarryTests.cs`) would have seen a skip where they expect a run. I changed only their setup, so a path the check reads differs, and left their assertions as they were.  **Files outside the plan's list** - `src/Salon.Cli/PlanCheck.cs`: `salon plan show` said a waiting landing "passed the landing's checks" even when some were skipped. It now says "is past the landing's checks". - `src/Salon.Core/PlanSummary.cs`: the summary could have said no check was run and all were carried, when some had been skipped.  **Not verified or left** - I ran no slow or process tests, and nothing against real Git. The rest of the first tier is left to the check step. - The mend case is tested by asking the rule directly with a recorded conflict, not by running a mend task. - A run where every check is skipped still shows on the page as passed, with no checks listed. The later step that words and draws skips should cover this. | 381124 | 861736e4 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: A mend's skip is not run through a real mend task   `A_mend_is_judged_against_the_commit_it_takes_in_before_that_is_recorded` asks `PlanBranches.NotRun` directly, on a merge commit made by hand with a recorded `BranchConflicted`. It does tell `Conflict.From` from `Holds`: against `Holds`, `src/theirs.cs` would differ and nothing would be skipped. No test takes a mend through `CheckPlanBranchAsync` and counts its commands. By reading, `Conflict` is cleared only by `BranchTookIn` or a rejected landing, so it still stands when the driver asks. To see it, mend a conflict in a plan of documents only: the task's `BranchChecked` should name every check with matching `ignores` under `skipped`, and no command should run. - follow-up: Three passages still speak of carrying only   They lie outside the three places the step names, and the step that words skips could mend them. (1) `docs/salon/concepts/SAL-CN-10-gate.md`, on advisory checks at an approved landing: "One that can be carried is carried as usual" should add that one that can be skipped is skipped and is not named as left out. (2) `docs/salon/concepts/SAL-CN-3-escalation.md`: the checks of a mend's merge and of the landing "carry by the same rule as any other"; they now skip by it too. (3) `docs/salon/manual/commands.md`, `salon plan recheck --all`: "ignoring what was carried" should say carried or skipped. - follow-up: Show still says 'is past' after a full recheck passes   `PlanCheck.cs` line 636 reads `Skipped` from the last `LandingChecked` at the tip. After `salon plan recheck --all` has run and passed every check there, `salon plan show` still says the branch "is past the landing's checks" instead of "passed". That is not false, and `LandingCarried` outlives a full recheck in the same way. The step that words skips should let a later `BranchRechecked` with `All` at that commit replace both. `Showing_a_plan_does_not_say_a_skipped_check_passed_or_was_carried` pins the interim phrase, so it will change with that step. | 337378 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `D6FCBA3692F9235D`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,568 tests passed

## Tool calls

- implement attempt 1: `read_file` 47, `search_files` 36, `build` 2, `test` 3, `list_files` 2, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 20, `search_files` 14, `test` 1, 1 refused

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give limit as a whole number of 1 or more."
- refused: review attempt 1: `read_file` refused once: "This file has 4 part(s). Give part from 1."
- review finding: review attempt 1: passed with findings: "- unverified: A mend's skip is not run through a real mend task   `A_mend_is_judged_against_the_commit_it_takes_in_before_that_is_recorded` asks `PlanBranches.NotRun` directly, on a merge commit made by hand with a recorded `BranchConflicted`. It does tell `Conflict.From` from `Holds`: against `Holds`, `src/theirs.cs` would differ and nothing would be skipped. No test takes a mend through `CheckPlanBranchAsync` and counts its commands. By reading, `Conflict` is cleared only by `BranchTookIn` or a rejected landing, so it still stands when the driver asks. To see it, mend a conflict in a plan of documents only: the task's `BranchChecked` should name every check with matching `ignores` under `skipped`, and no command should run. - follow-up: Three passages still speak of carrying only   They lie outside the three places the step names, and the step that words skips could mend them. (1) `docs/salon/concepts/SAL-CN-10-gate.md`, on advisory checks at an approved landing: "One that can be carried is carried as usual" should add that one that can be skipped is skipped and is not named as left out. (2) `docs/salon/concepts/SAL-CN-3-escalation.md`: the checks of a mend's merge and of the landing "carry by the same rule as any other"; they now skip by it too. (3) `docs/salon/manual/commands.md`, `salon plan recheck --all`: "ignoring what was carried" should say carried or skipped. - follow-up: Show still says 'is past' after a full recheck passes   `PlanCheck.cs` line 636 reads `Skipped` from the last `LandingChecked` at the tip. After `salon plan recheck --all` has run and passed every check there, `salon plan show` still says the branch "is past the landing's checks" instead of "passed". That is not false, and `LandingCarried` outlives a full recheck in the same way. The step that words skips should let a later `BranchRechecked` with `All` at that commit replace both. `Showing_a_plan_does_not_say_a_skipped_check_passed_or_was_carried` pins the interim phrase, so it will change with that step."

## Files reported changed

- `docs/salon/concepts/SAL-CN-10-gate.md`
- `docs/salon/concepts/SAL-CN-9-plan-branch.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Core/PlanChecks.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanSummary.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanCarry.cs`
- `src/Salon.Engine/PlanRechecks.cs`
- `tests/Salon.Engine.Tests/PlanCarryTests.cs`
- `tests/Salon.Engine.Tests/PlanSkipTests.cs`
- `tests/Salon.Engine.Tests/PlanTaskCarryTests.cs`
