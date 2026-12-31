---
task: 20261229-1157-reviewed
address: SAL-TK-1141
workflow: reviewed
steps: SAL-PL-104g
stopped: reviewed
started: 2026-12-29T00:57:26Z
ended: 2026-12-29T01:13:00Z
branch: sal/tk-1141
base: dc910d875d2babf606479286b31bdb0e387ba546
tokens: 396960
by-model: claude-opus-5-6=123794, claude-sonnet-5-6=149372
budget: 0
---

# Task 20261229-1157-reviewed

## Task

> The fault: two members decide whether a run of a plan branch's checks ran none, and both answer "no" as soon as a landing left an advisory check out. A left out check did not run either, so that answer is wrong.
>
> Where to start
> - `src/Salon.Core/PlanRun.cs`, `CarriedRun.Of(LandingChecked)`: `LeftOut: null` in the pattern is the first fault. Keep `Advised: null`: it is what leaves a landing where an advisory check ran as it is.
> - `src/Salon.Core/PlanChecksRun.cs`, `NoneRan` and `LeftOutAdvisory`: `!LeftOutAdvisory` is the second. A left out check has no row in `Checks`, and the bool gives no name, so the run has to give the names for `salon plan show` and the page to name them.
> - `src/Salon.Core/CitedLogs.cs`, the `LandingChecked` arm (what `read_log` shows): it reads `CarriedRun.NoneRan` and never names `LeftOut`. `Carried(...)`, `Skipped(...)` and `Kept(...)` near the end of the file are the form to follow.
> - `src/Salon.Cli/PlanCheck.cs`: the `stands` switch of a landing at the tip and the "Advisory, not run on this commit" line after it; the arm of an approved landing, which writes only `WriteCarried`; and `WriteChecks`, which writes the "No check was run" heading.
> - `src/Salon.UI/Components/PlanChecksSection.razor`, `State`, and `src/Salon.UI/Components/PlanCommands.razor`, the landing's lists of carried, skipped and left out checks.
>
> Settled
> - A left out check is neither carried, skipped nor passed. Keep the words already used for it, "Advisory, not run on this commit", on the page and in `salon plan show`.
> - `CarriedRun.NoneRan` and `PlanChecksRun.NoneRan` give the same answer for the same landing, and the three places read them and do not decide it themselves. Correct the doc comments of what you change.
>
> Easy to get wrong
> - Words with "all" become untrue where a check was left out: "all carried", "all skipped", "some carried, the rest skipped", "All carried:", "All skipped:", and "has the landing's checks carried to it". Where none was left out these stay as they are.
> - The case arises on an approved landing whose branch took the repository's branch in. `PlanCheck.Show` writes that in the approved arm and through `WriteChecks`, not only in the arm of a landing that waits. After the approval is withdrawn it is shown at the tip, by the first arm.
> - `PlanSummary` also reads `CarriedRun.NoneRan`, through `Said()`, so the plan's summary will now say "No check was run there." for such a landing. That is right.
> - After `salon plan recheck --all` ran a check at the commit, `WithoutRan` sets `NoneRan` to false. Keep that.
> - `PlanChecksRun.NoneRan` needs at least one row, and `WithRun` drops a run that carried and skipped nothing. The step is about landings with at least one check carried or skipped; do not widen it to a landing that names only a left out check.
> - `SAL-PL-102j`, a step of another plan, also adds to the landing's section in `PlanCommands.razor`. If its change is there, keep it; keep the three lists either way.
>
> Tests, and what to copy
> - `PlanChecksRunTests.cs`: replace `A_run_that_left_an_advisory_check_out_does_not_say_that_none_ran`. Its `LandingChecked` with `Skipped = ["test"], LeftOut = ["lint"]` is the case, now with the opposite answer and the left out name. Assert `CarriedRun.Of` of the same event too.
> - `PlanCarriedTests.cs`: `A_landing_where_an_advisory_check_ran_is_not_one_where_no_check_ran` must still pass unchanged. `Two_readings_of_a_landing_are_the_same_only_where_they_carried_the_same` is where two landings that differ only in `Skipped` go.
> - A carried check no longer listed after `recheck --all`: follow `A_recheck_leaves_a_skipped_check_as_it_was_unless_it_asked_for_every_check` in `PlanChecksRunTests.cs`, asserting through `CarriedAt(BranchFailure.ForLanding, commit)`. By reading, this and the `Skipped` comparison already work and need no change in `src`; if a test shows otherwise, say so in your report.
> - `salon plan show`: `A_merge_whose_checks_were_all_skipped_or_carried_says_no_check_ran_and_which_was_which` in `PlanShowTests.cs`. `ApprovedAndTakenIn` in `PlanCarryTests.cs` shows how a real landing comes to leave a check out; there `build` runs, so it is not this case as it stands.
> - `read_log`: `A_summary_and_the_cited_log_name_a_skipped_check_as_skipped_and_say_where_no_check_ran` in `PlanSummaryTests.cs`.
> - The page: the theory on `State` in `PlanChecksSectionTests.cs`, and the theories on the landing's carried and skipped lists in `PlanColumnTests.cs`.
> In each of the three places cover carried with left out and skipped with left out, and assert that the carried, skipped and left out names stand apart.
>
> Documents: three passages
> - `docs/salon/manual/commands.md`, the `salon plan show` paragraph, the sentences "Where every check of a run was carried or skipped, the heading says that no check was run" and "A landing that waits names the advisory checks not run on its commit."
> - `docs/salon/manual/page.md`, the item "The plan's latest run of checks is drawn as a Checks section".
> - `docs/salon/concepts/SAL-CN-10-gate.md`, the sentence "Where every check of a run was carried or skipped, each of these says that no check was run", and the last paragraph on advisory checks, which names the left out checks only where an approval was withdrawn.
>
> Done when the three places and both members agree on a landing with a left out check, a landing where an advisory check ran is shown as before, and the documents say what is shown.
>
> The step's line, as the user approved it: **Say when a landing ran no check.** Where an approved landing left an advisory check out and every other check was carried or skipped, no check ran, but the page says "Passed", `salon plan show` says that the branch "passed the landing's checks", with "that were run" where one was skipped, and `read_log` says "none failed". Each now says that no check was run, and names the carried, the skipped and the left out checks apart. `NoneRan` of `CarriedRun` in `src/Salon.Core/PlanRun.cs` and of the run in `src/Salon.Core/PlanChecksRun.cs` give the one answer that all of them read. A landing in which an advisory check ran is shown as today. Tests cover the page, `salon plan show` and `read_log` for such a landing, and replace `A_run_that_left_an_advisory_check_out_does_not_say_that_none_ran` in `tests/Salon.Core.Tests/PlanChecksRunTests.cs`. Two tests that the review of `SAL-PL-104d` found missing are added: `PlanLandingView.Same` tells apart two landings that differ only in `Skipped`, and a carried check is no longer listed as carried at a commit once `recheck --all` has run it there. The step updates `docs/salon/manual/commands.md`, `docs/salon/manual/page.md` and `docs/salon/concepts/SAL-CN-10-gate.md` where they say when a run is said to have run no check.
>
> This is step SAL-PL-104g of the plan in docs/salon/plans/SAL-PL-104-branch-checks-over-document-changes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I built `SAL-PL-104g`. A landing that left an advisory check out and ran nothing now says that no check was run, on the page, in `salon plan show` and in `read_log`. The build and the selected first-tier tests pass, and the step is ticked.  **What changed** - **The two members:** `CarriedRun.Of` and `PlanChecksRun.NoneRan` now give the same answer. A landing that only left checks out, with nothing carried or skipped, is still not counted as "none ran". - **Left out names:** `PlanChecksRun` now holds the names instead of the `LeftOutAdvisory` yes/no. The Checks section and `salon plan show` name them as "Advisory, not run on this commit". `salon plan show` also names them for an approved landing that is not yet merged. - **`read_log`:** it names them as "advisory, not run there". - **"All":** where a check was left out, the page no longer says "all carried", "all skipped" or "the rest skipped". `salon plan show` says the branch "had no check run on it for the landing" instead of "has the landing's checks carried to it". - **Recheck:** beyond what was asked, rechecking a failed check still names the advisory checks left out. Without this the names disappeared from the Checks section. - **Tests and documents:** I replaced the old test and added the two the `SAL-PL-104d` review found missing; both pass without a change in `src`. I updated the three documents.  All files changed are on the plan's list.  **Not verified** - I did not look at the new line in the Checks section in a browser, because no mock scene has a left-out check.  **Left for later** - A landing that only left checks out still reads as "none failed" in `read_log`, and `salon plan show` says it "passed the landing's checks". The task said not to widen the step to that case. | 149372 | 739fb349 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: The left out line in the Checks section was not seen drawn   No scene of src/Salon.Mock has a landing with a left out check, so neither the author nor I could look at the new line beneath the rows of PlanChecksSection.razor. Its words and place are held by A_run_of_none_that_left_an_advisory_check_out_names_it_apart_and_does_not_say_all. To see it, open the plan's page for an approved landing that took the repository's branch in and has an advisory check that can be neither carried nor skipped. Expect 'Advisory, not run on this commit: <name>' in muted text under the last check. The scene landing-skipped, where nothing was left out, still reads 'some carried, the rest skipped'. - follow-up: A landing that only left checks out still reads as passed   Where every check of an approved landing is advisory and left out, with none carried or skipped, both NoneRan members are false. read_log then says 'none failed', the page says 'Passed', and salon plan show says the branch 'passed the landing's checks' at the tip, though no check ran. Each of them does name the left out checks. The task settled that this step does not widen to that case, so it is no fault of this change. | 247588 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `D6FCBA3692F9235D`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,751 tests passed

## Tool calls

- implement attempt 1: `read_file` 19, `search_files` 9, `build` 3, `test` 2, `plan_step` 1
- review attempt 1: `read_file` 12, `search_files` 13, `build` 1, `test` 1, `look` 2

## Friction

- review finding: review attempt 1: passed with findings: "- unverified: The left out line in the Checks section was not seen drawn   No scene of src/Salon.Mock has a landing with a left out check, so neither the author nor I could look at the new line beneath the rows of PlanChecksSection.razor. Its words and place are held by A_run_of_none_that_left_an_advisory_check_out_names_it_apart_and_does_not_say_all. To see it, open the plan's page for an approved landing that took the repository's branch in and has an advisory check that can be neither carried nor skipped. Expect 'Advisory, not run on this commit: <name>' in muted text under the last check. The scene landing-skipped, where nothing was left out, still reads 'some carried, the rest skipped'. - follow-up: A landing that only left checks out still reads as passed   Where every check of an approved landing is advisory and left out, with none carried or skipped, both NoneRan members are false. read_log then says 'none failed', the page says 'Passed', and salon plan show says the branch 'passed the landing's checks' at the tip, though no check ran. Each of them does name the left out checks. The task settled that this step does not widen to that case, so it is no fault of this change."

## Files reported changed

- `docs/salon/concepts/SAL-CN-10-gate.md`
- `docs/salon/manual/commands.md`
- `docs/salon/manual/page.md`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Core/CitedLogs.cs`
- `src/Salon.Core/PlanChecksRun.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.UI/Components/PlanChecksSection.razor`
- `src/Salon.UI/Components/PlanCommands.razor`
- `tests/Salon.Core.Tests/PlanCarriedTests.cs`
- `tests/Salon.Core.Tests/PlanChecksRunTests.cs`
- `tests/Salon.Engine.Tests/PlanShowTests.cs`
- `tests/Salon.Engine.Tests/PlanSummaryTests.cs`
- `tests/Salon.UI.Tests/PlanChecksSectionTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
