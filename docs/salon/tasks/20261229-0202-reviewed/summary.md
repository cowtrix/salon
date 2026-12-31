---
task: 20261229-0202-reviewed
address: SAL-TK-1125
workflow: reviewed
steps: SAL-PL-104d
stopped: reviewed
started: 2026-12-28T15:02:17Z
ended: 2026-12-28T15:18:45Z
branch: sal/tk-1125
base: 316af88d50214bc2396faa7f560568e45cec88a0
tokens: 571330
by-model: claude-opus-5-6=139054, claude-sonnet-5-6=293222
budget: 0
---

# Task 20261229-0202-reviewed

## Task

> The records exist already: `BranchChecked`, `LandingChecked` and `ChecksBegun` each have `Skipped`, a list of names, null where none was skipped. Nothing draws it yet. This step changes what is said, not which checks run.
>
> ## Where to start
>
> - `src/Salon.Core/PlanChecksRun.cs`: `Under`, both first `Ended` and `Finished` make rows from `Carried` only. Add the skipped rows there. A recheck's `Kept` takes over the rows it was not asked for, so skipped ones follow by themselves.
> - `src/Salon.Core/PlanRun.cs`: `CarriedRun`, `CarriedAt`, `WithRun`, `LeftOutAt` and `RecheckedAll`. The state holds what was carried to a commit, and nothing of what was skipped. `WithRun` drops a run that carried nothing, so a run with every check skipped leaves no trace. `NoneRan` is false wherever a check was skipped.
> - `src/Salon.Core/PlanView.cs`: `PlanLandingView` has `Carried` and `LeftOut`, filled where `CarriedAt` and `LeftOutAt` are called. Its hand-written equality must compare the skipped checks too, or an open page is not drawn again.
> - `src/Salon.Cli/PlanCheck.cs`: `Show` (the failed check, the waiting landing and the approved landing each call `WriteCarried`), and `WriteChecks`, whose last arm would call an unknown state "still to run".
> - `src/Salon.Core/PlanSummary.cs`: `Landing`, `TookIn` and `TaskMerge` write a line only where something was carried, so a run with skipped checks alone has none.
> - `src/Salon.Core/CitedLogs.cs`: the `BranchChecked` and `LandingChecked` arms, with the helpers `Checked`, `Carried` and `Kept`.
> - `src/Salon.UI/Components/PlanChecksSection.razor` and `PlanCommands.razor` (the `plan-carried` list).
> - `src/Salon.UI/Components/StepDetail.razor`, to read: a task's skipped check is a `CheckLine` with the class `skipped`, the sign `↷` and the words "skipped: " and `CheckSkipped.Why`. Draw the plan's the same way.
>
> ## Settled, and easy to get wrong
>
> - Take the reason from the constant `CheckSkipped.Why`, everywhere.
> - The class of a carried row is `passed carried`. A skipped row must not have `passed`.
> - "No check was run" holds where every check was carried or skipped, in any mix. An advisory check that ran, or one left out of an approved landing, still makes it untrue, as `NoneRan` has it today. Name the carried and the skipped checks each under their own word.
> - `PlanChecksSection` gives the state of the whole run as "Passed" from `PlanRunEnd.Passed`. Where no check ran it must say that instead, and why.
> - In `read_log`, a run that passed nothing says "none failed". Where none ran, say so.
> - After a full `recheck --all` at a commit, what was carried or skipped there no longer describes it: every check has run. Today `PlanCheck.cs` still says "is past the landing's checks" after such a run passed, and the carried list stays too, because `RecheckedAll` leaves the carried runs as they are. Mend both for that kind of run at that commit, in the state, so that `salon plan show` and the page agree. A recheck of failed checks only leaves carried and skipped ones as they were.
> - Once the state holds the skipped checks, the read of the log for `Skipped` in `Show` can go.
> - Logs written before `Skipped` was recorded read as today.
>
> ## Tests
>
> - `tests/Salon.Core.Tests/PlanChecksRunTests.cs`: `Fold`, `Rows` and `A_run_where_every_check_is_carried_is_the_latest_though_none_began`. Rows under way and ended, and after a recheck of each kind.
> - `tests/Salon.Engine.Tests/PlanShowTests.cs`: `Shown` and `A_merge_whose_checks_were_all_carried_from_a_task_names_the_task_and_the_commit_and_says_no_check_ran`. All skipped, and carried with skipped.
> - `tests/Salon.Engine.Tests/PlanSkipTests.cs`: `Showing_a_plan_does_not_say_a_skipped_check_passed_or_was_carried` holds the wording that was put there for now; change it with the wording. `Asking_again_runs_a_skipped_check_only_where_every_check_is_asked_for` shows how to run a recheck, for the case of a waiting landing after `--all` passed.
> - `tests/Salon.Engine.Tests/PlanSummaryTests.cs`: `The_cited_log_names_the_checks_kept_from_before_a_restart_only_where_some_were`, for the summary and `read_log` from a list of events.
> - `tests/Salon.UI.Tests/PlanChecksSectionTests.cs`: `Draw` and `Landing`. `tests/Salon.UI.Tests/PlanColumnTests.cs`: `A_landing_names_each_carried_check_with_the_commit_it_passed_at`.
>
> ## The scene
>
> `src/Salon.Mock/Scenes.cs`: copy `LandingChecks` and `LandingRefused`. They show a run with `ShowRun` and a landing with `ShownAs`. The scene is a landing that waits for approval, with a carried and a skipped check, so that both the Checks section and the landing's lists are seen. Look at it at the width of a phone too.
>
> ## Documents
>
> - `docs/salon/manual/page.md`: the item "The plan's latest run of checks is drawn as a Checks section", with the scene's name.
> - `docs/salon/manual/commands.md`: the paragraph that begins "`salon plan show` heads the checks with why the run was made", and the line of `salon plan recheck`, whose `--all` ignores what was skipped as well as what was carried.
> - `docs/salon/concepts/SAL-CN-10-gate.md`: how a skipped check is shown. Also the paragraph on a landing approved already: "One that can be carried is carried as usual" is to say that one that can be skipped is skipped, and is not named as left out.
> - `docs/salon/concepts/SAL-CN-3-escalation.md`: "The checks of such a merge, and the landing's, carry by the same rule as any other" speaks of carrying only, and is to name skipping too.
>
> The review of an earlier step found passages that speak only of carrying. Search the manual and the concepts for others that describe a plan's checks.
>
> The step's line, as the user approved it: **Show which checks were skipped.** A skipped check is shown as skipped, with the reason in the words of `CheckSkipped.Why`, and never as passed. This holds for `salon plan show` (`WriteChecks` and the line of a waiting landing in `src/Salon.Cli/PlanCheck.cs`), for the plan's summary (`src/Salon.Core/PlanSummary.cs`), for `read_log` (`src/Salon.Core/CitedLogs.cs`) and for the plan's page. On the page, `PlanCheckState` in `src/Salon.Core/PlanChecksRun.cs` gains a skipped state, drawn by `PlanChecksSection.razor` and listed by `PlanCommands.razor` beside the carried checks. The rule of `docs/salon/styles/layout.md` is kept: "A plan's checks and a gate's checks are drawn as a task's checks are." A run in which no check ran says so and why, and names carried and skipped checks apart. A scene in `src/Salon.Mock` shows a landing with a skipped check, so that the reviewer can look at the page. Tests from a log with skipped checks show that the rows, the summary and the output of `salon plan show` do not report a pass. The step updates `docs/salon/manual/page.md` and `commands.md` where they describe a plan's checks, and `docs/salon/concepts/SAL-CN-10-gate.md`.
>
> This is step SAL-PL-104d of the plan in docs/salon/plans/SAL-PL-104-branch-checks-over-document-changes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Skipped checks are now shown as skipped, with "nothing it reads changed", and never as passed. This holds on the plan's page, in `salon plan show`, in the plan's summary and in `read_log`. The build passes, and so do the tests I selected by name. I didn't run the whole suite or the process and slow tiers.  - **When nothing ran:** each of those places says no check was run, and names the carried and skipped checks apart. - **After `recheck --all`:** the page and `plan show` stop naming as carried or skipped any check that has since run at that commit. A recheck of failed checks only leaves them as they were. - **Mock scene:** `landing-skipped` shows a waiting landing with one carried and one skipped check. I looked at it on desktop and at phone width. - **Plan and documents:** step `SAL-PL-104d` is ticked, and the manual and gate concept are updated.  One case can still read as a pass. It needs an approved landing that left an advisory check out, then had its approval withdrawn, with every other check carried or skipped. The Checks section then says "Passed" although nothing ran. That follows the task's rule that a left-out check means "no check was run" isn't said, and I've reported it as a follow-up.  I changed three files the plan doesn't list: - `tests/Salon.UI.Tests/PlanChecksSectionTests.cs` and `PlanColumnTests.cs`, to test what the page shows. The task text points to both. - `docs/salon/concepts/SAL-CN-3-escalation.md`, which spoke only of carrying. The task text asks for this change. | 293222 | 3221d71f |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: A recheck after a failed --all may skip the failed check   Found by reading, not run, and older than this change. `Unpassed` in src/Salon.Engine/PlanRechecks.cs takes what was carried or skipped from the last LandingChecked or BranchChecked at the commit, and removes those names from the checks to run. It does not look at a later BranchRechecked with All. So where a landing skipped or carried `test`, `salon plan recheck --all` then ran `test` and it failed, a plain `salon plan recheck` leaves `test` out. Where `test` is the last check, the list is empty, the recheck records no failure, and the gate can be shown again with `test` still failing. PlanSkipTests.After_every_check_was_run_on_asking_nothing_is_said_to_be_skipped_there(passes: false) sets up exactly that state; a plain recheck after it would show the fault. This step was told to change what is said and not which checks run, so it is not for this change. It should have a task before SAL-PL-104e is judged. The state now holds what is still carried or skipped after a full run (`PlanState.CarriedAt`), which `Unpassed` could read in place of the log. - follow-up: Left-out advisory check: a run of nothing still says passed   Where an approved landing left an advisory check out and every other check was carried or skipped, `NoneRan` is false, as the task settled. PlanChecksSection then gives the state "Passed", `salon plan show` says the branch "passed the landing's checks that were run" where one was skipped, and `read_log` says "none failed", though nothing ran. The skipped rows and lists themselves are right. The implement step reported the page's part of this. Mending it needs a decision on what to say there, such as "No check was run" with the advisory check named as left out. - follow-up: No test for skipped in Same, nor for carried after --all   Both work by reading, but neither would be caught if it broke. (1) `PlanLandingView.Same` in src/Salon.Core/PlanView.cs now compares `Carried.Skipped`; the test of `Same` at tests/Salon.Core.Tests/PlanCarriedTests.cs:211 has rows for carried checks only, so a row with two landings that differ only in `Skipped` is missing. (2) `WithoutRan` in src/Salon.Core/PlanRun.cs drops carried checks after a full recheck, but the new tests (PlanChecksRunTests.A_recheck_leaves_a_skipped_check_as_it_was_unless_it_asked_for_every_check and the one in PlanSkipTests) have only a skipped check, so the carried list staying after `--all` would not fail a test. | 278108 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `D6FCBA3692F9235D`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,610 tests passed

## Tool calls

- implement attempt 1: `read_file` 38, `search_files` 36, `build` 3, `test` 5, `report` 2, `look` 2, `plan_step` 1
- review attempt 1: `read_file` 18, `build` 1, `search_files` 12, `look` 2, `test` 1, 1 refused

## Session compressions

- implement attempt 1: 1

## Friction

- refused: review attempt 1: `read_file` refused once: "This file has 5 part(s). Give part from 1."
- review finding: review attempt 1: passed with findings: "- follow-up: A recheck after a failed --all may skip the failed check   Found by reading, not run, and older than this change. `Unpassed` in src/Salon.Engine/PlanRechecks.cs takes what was carried or skipped from the last LandingChecked or BranchChecked at the commit, and removes those names from the checks to run. It does not look at a later BranchRechecked with All. So where a landing skipped or carried `test`, `salon plan recheck --all` then ran `test` and it failed, a plain `salon plan recheck` leaves `test` out. Where `test` is the last check, the list is empty, the recheck records no failure, and the gate can be shown again with `test` still failing. PlanSkipTests.After_every_check_was_run_on_asking_nothing_is_said_to_be_skipped_there(passes: false) sets up exactly that state; a plain recheck after it would show the fault. This step was told to change what is said and not which checks run, so it is not for this change. It should have a task before SAL-PL-104e is judged. The state now holds what is still carried or skipped after a full run (`PlanState.CarriedAt`), which `Unpassed` could read in place of the log. - follow-up: Left-out advisory check: a run of nothing still says passed   Where an approved landing left an advisory check out and every other check was carried or skipped, `NoneRan` is false, as the task settled. PlanChecksSection then gives the state "Passed", `salon plan show` says the branch "passed the landing's checks that were run" where one was skipped, and `read_log` says "none failed", though nothing ran. The skipped rows and lists themselves are right. The implement step reported the page's part of this. Mending it needs a decision on what to say there, such as "No check was run" with the advisory check named as left out. - follow-up: No test for skipped in Same, nor for carried after --all   Both work by reading, but neither would be caught if it broke. (1) `PlanLandingView.Same` in src/Salon.Core/PlanView.cs now compares `Carried.Skipped`; the test of `Same` at tests/Salon.Core.Tests/PlanCarriedTests.cs:211 has rows for carried checks only, so a row with two landings that differ only in `Skipped` is missing. (2) `WithoutRan` in src/Salon.Core/PlanRun.cs drops carried checks after a full recheck, but the new tests (PlanChecksRunTests.A_recheck_leaves_a_skipped_check_as_it_was_unless_it_asked_for_every_check and the one in PlanSkipTests) have only a skipped check, so the carried list staying after `--all` would not fail a test."

## Files reported changed

- `docs/salon/concepts/SAL-CN-10-gate.md`
- `docs/salon/concepts/SAL-CN-3-escalation.md`
- `docs/salon/manual/commands.md`
- `docs/salon/manual/page.md`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Core/CitedLogs.cs`
- `src/Salon.Core/PlanChecks.cs`
- `src/Salon.Core/PlanChecksRun.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanSummary.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/PlanChecksSection.razor`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Core.Tests/PlanChecksRunTests.cs`
- `tests/Salon.Engine.Tests/PlanShowTests.cs`
- `tests/Salon.Engine.Tests/PlanSkipTests.cs`
- `tests/Salon.Engine.Tests/PlanSummaryTests.cs`
- `tests/Salon.UI.Tests/PlanChecksSectionTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
