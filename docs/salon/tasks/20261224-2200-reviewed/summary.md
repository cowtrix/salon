---
task: 20261224-2200-reviewed
address: SAL-TK-822
workflow: reviewed
steps: SAL-PL-77f
stopped: reviewed
started: 2026-12-24T11:00:55Z
ended: 2026-12-24T11:27:50Z
branch: sal/tk-822
base: 254632ea0d3946d65a82d5f0d7e1167c237ac978
tokens: 259080
by-model: claude-opus-5-6=74408, claude-sonnet-5-6=110264
budget: 0
---

# Task 20261224-2200-reviewed

## Task

> **What is wanted**
>
> A check of `salon.json` may be marked advisory: it runs at a plan's landing, and its failure never holds the gate. The running, the recording and the rows are built (`SAL-PL-77d` and `SAL-PL-77e`). What is left is showing it: the person at the gate, and whoever runs `salon plan show`, must see how an advisory check ended and that it does not hold the gate.
>
> **What is there already**
>
> - `src/Salon.Core/PlanChecksRun.cs`: a `PlanCheckRow` has `Advisory` (an `AdvisedOutcome?`: `Passed`, `Failed`, `TimedOut`; null for any other check). An advisory check that failed or timed out has `State` `Failed` with its exit code, time, output, report and rerun; one that passed has `State` `Passed`. The rows are built from `Advised` in `Under`, `Ended` and `Finished`, in the order the checks ran. A run whose only failure is advisory has `End` `Passed`. So the data reaches the page and the command already, and an advisory failure is drawn now as any failure, with nothing to say that it holds nothing.
> - An advisory check that is running, waiting, still to run or carried has no `Advisory` value. Its line stays as any check's; no mark is wanted there.
> - `src/Salon.Core/PlanSummary.cs` has its own words, and is not part of this step.
>
> So `Advised` itself needs no second list on the page or in the command: read `row.Advisory`.
>
> **The page**
>
> - `src/Salon.UI/Components/PlanChecksSection.razor`: the place. The `Passed` case (21), the `Failed` case (32) and the fragment `Ended` (105), which says "passed" or "failed" with the exit code and time. An advisory row says "passed", "failed" or "timed out", its time, and the added mark "does not hold the gate". The mark is text that can be read, not only a tip or a colour. A failed or timed-out one stays open with its report and output, as a failed check is.
> - A check stopped at its limit has the exit code -1, which is no answer of the check's own. Do not show "exit -1" for one that timed out.
> - "State" in the facts above the rows stays as it is: "Passed" for a landing whose only failure is advisory.
> - `docs/salon/styles/layout.md` line 184 is the rule: "A plan's checks and a gate's checks are drawn as a task's checks are." Use the same parts, `CheckLine`, `CheckDetails` and `CheckRuns` (all in `src/Salon.UI/Components/`), and add nothing but the mark. The rule is not changed. Read that file before drawing.
> - `src/Salon.UI/Components/PlanCommands.razor` lines 18 and 180-183 put the section on the plan and on the gate's step. Check that it is shown at a gate that waits for approval, which is where the person decides. The list "Carried checks" (135) needs no change.
>
> **The command**
>
> - `src/Salon.Cli/PlanCheck.cs`, `WriteChecks` (544). An advisory check's line stands where the check ran, among the others. A failed or timed-out one says which it was and that it does not hold the gate. The line "Its output is on the plan's page." stays for it.
>
> **The scene**
>
> - `src/Salon.Mock/Scenes.cs`, `LandingChecks` (2072): add one row of a failed advisory check, with `Advisory`, an exit code, a time, output and a report. `LandingFailed` (2092) shows how a failed row is made. Put it between `test` and `process`, under a name of its own, and leave `process` as the one that runs. Say it in the scene's description at line 202. Change no other scene.
>
> **Tests**, all of the first tier
>
> - `tests/Salon.UI.Tests/PlanChecksSectionTests.cs`: copy `A_failed_landing_opens_the_failed_check_with_its_report_output_and_both_runs_and_says_the_rest_were_not_run` (99). It catches a failed advisory check that is shown as passed, not shown, or shown without its mark, and one that timed out and is called failed. It also catches the mark on an ordinary failed check.
> - `tests/Salon.Engine.Tests/PlanChecksBegunTests.cs`: `Plan_show_says_where_a_failed_checks_output_is_and_does_not_print_it` (113) is the one to copy for `salon plan show`, with a `LandingChecked` that has `Advised`.
>
> One theory over the outcomes is better than several near copies.
>
> **Manual**
>
> - `docs/salon/manual/page.md`, the item "The plan's latest run of checks is drawn as a Checks section" (189-198): say how an advisory check is drawn, and that the `landing-checks` scene shows one.
> - `docs/salon/manual/commands.md`, the paragraph "`salon plan show` heads the checks with why the run was made" (436): where an advisory line stands, and that a failed one says it does not hold the gate.
>
> **What is settled**
>
> - Say "advisory check". The words "process tier" go in no code, test, scene or manual of salon.
> - How advisory checks run, are recorded, are carried and are timed out is not changed. If you find a fault there, report it.
> - `AGENTS.md`, `CLAUDE.md`, `installing.md` and SAL-CN-10 are the next step's, `SAL-PL-77g`. `docs/salon/salon.json` is changed by the person only.
>
> **How to tell it is done**
>
> - The build has no warnings and the first tier passes.
> - You called `build`, then `look` on the scene `landing-checks`, on the plan and on its gate's step (`AGENTS.md`, "Looking at the page", says how a node is named in a path), in a wide window and at 640 pixels or less. The advisory row is open with its report, its mark can be read, and nothing is clipped.
> - The report says what the pictures showed, and gives the lines that `salon plan show` prints for a failed and for a timed-out advisory check.
>
> The step's line, as the user approved it: **Landing section shows advisory results.** The place is the Checks section (`PlanChecksSection`, from `PlanChecksRun`) on the plan and on the gate's step, and the output of `salon plan show`. The rule kept is `docs/salon/styles/layout.md` line 184, "A plan's checks and a gate's checks are drawn as a task's checks are": an advisory check is drawn by the same `CheckLine`, `CheckDetails` and `CheckRuns` parts as any check, with its name, "passed", "failed" or "timed out", the time taken and, for a failure, its report open, and with one added mark, "does not hold the gate", so that the rule is kept and no rule is changed. Find where `LandingChecked.Carried` is drawn and printed (search `src/Salon.UI`, `src/Salon.Host` and `src/Salon.Cli`) and put `Advised` beside it. The step updates `docs/salon/manual/page.md` (the list of check lines in the Checks section, lines 189–196) with the advisory line, and `docs/salon/manual/commands.md` (the order of check lines in `salon plan show`, line 436) with where an advisory line stands and that a failed one says it does not hold the gate. The `landing-checks` scene (`LandingChecks` in `src/Salon.Mock/Scenes.cs`) gains one failed advisory check, which the author looks at with `look`. A test of the first tier, copying the nearest test of the landing section, catches a failed advisory check shown as passed or not shown.
>
> This is step SAL-PL-77f of the plan in docs/salon/plans/SAL-PL-77-long-conversation-scene-and-advisory-landing-check.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The plan's Checks section and `salon plan show` now say how an advisory check ended and that it does not hold the gate. The build passes with no warnings, and the tests in `PlanChecksSectionTests` and `PlanChecksBegunTests` pass. I did not run the whole first tier; that is left to the `check` step. I ticked `SAL-PL-77f`.  **What changed** - **Page** (`PlanChecksSection.razor`): an ended advisory row reads "passed", "failed" or "timed out", with its time and "does not hold the gate". A timed-out row shows no exit code. A failed or timed-out row stays open with its report and output. - **Command** (`PlanCheck.cs`): a failed or timed-out advisory line says so where the check ran. A passed one reads as any passed check. - **Scene:** `landing-checks` has a failed advisory check, `browser`, between `test` and `process`, and its description says so. - **Tests and manual:** there is one theory over the three outcomes for the page and one for the command. `page.md` and `commands.md` are updated.  These are the lines `salon plan show` prints, as the passing test asserts them:  ```   e2e: failed, exit code 1, 1m 15s, does not hold the gate     Its output is on the plan's page. ``` ```   e2e: timed out, 1m 15s, does not hold the gate     Its output is on the plan's page. ```  **What the pictures showed**  I looked at the plan and at step b on `landing-checks`, at widths 1440 and 600. - The first wide pictures showed "4m 11s· does not hold the gate", with the space missing. I fixed that and rebuilt. - At 600, on both views, the `browser` row is open with its report and output, and reads "✗ failed exit 1 · 4m 11s · does not hold the gate". The mark is readable, nothing is clipped, and the long output scrolls inside its own box. - I did not take the wide pictures again after the spacing fix.  **Not verified** - **A gate waiting for approval:** no scene has one with check rows. By reading `PlanCommands.razor` line 18, the section does show on that gate's step. - **Passed and timed-out rows:** these are covered by the page test only, not by a picture.  **A file outside the plan's list:** I changed `tests/Salon.Engine.Tests/PlanChecksBegunTests.cs` because the task names it as the place for the `salon plan show` test. | 110264 | 735d53ea |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: No picture of a gate that waits for approval   No scene has a landing that waits for approval together with check rows, so the advisory row was not seen there. By reading: `PlanCommands.razor` line 18 takes `plan.ChecksRun` wherever its gate is the step, whether or not the run has ended, and lines 180-183 draw the section; `PlanView.cs` line 404 leaves it out only for a declined plan. So the section should show at a waiting gate. - unverified: Passed and timed-out advisory rows not seen in a picture   `landing-checks` holds only a failed advisory check, as the task asked. The passed and timed-out rows are held by the theory in `PlanChecksSectionTests`, which passes, and by reading `Ended` in `PlanChecksSection.razor`. | 148816 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,356 tests passed

## Tool calls

- implement attempt 1: `read_file` 20, `search_files` 9, `list_files` 1, `build` 2, `test` 2, `look` 3, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 12, `build` 1, `look` 3, `search_files` 5, `test` 1

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 18 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: No picture of a gate that waits for approval   No scene has a landing that waits for approval together with check rows, so the advisory row was not seen there. By reading: `PlanCommands.razor` line 18 takes `plan.ChecksRun` wherever its gate is the step, whether or not the run has ended, and lines 180-183 draw the section; `PlanView.cs` line 404 leaves it out only for a declined plan. So the section should show at a waiting gate. - unverified: Passed and timed-out advisory rows not seen in a picture   `landing-checks` holds only a failed advisory check, as the task asked. The passed and timed-out rows are held by the theory in `PlanChecksSectionTests`, which passes, and by reading `Ended` in `PlanChecksSection.razor`."

## Files reported changed

- `docs/salon/manual/commands.md`
- `docs/salon/manual/page.md`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/PlanChecksSection.razor`
- `tests/Salon.Engine.Tests/PlanChecksBegunTests.cs`
- `tests/Salon.UI.Tests/PlanChecksSectionTests.cs`
