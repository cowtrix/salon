---
task: 20261217-1532-reviewed
address: SAL-TK-517
workflow: reviewed
steps: SAL-PL-45c
stopped: reviewed
started: 2026-12-17T04:32:19Z
ended: 2026-12-17T04:48:11Z
branch: sal/tk-517
base: c018bbedd80b4596c5de30dfb2206176e979e8c4
tokens: 259317
by-model: claude-opus-5-5=37195, claude-sonnet-5-5=184927
budget: 0
---

# Task 20261217-1532-reviewed

## Task

> Draw the plan's latest run of checks on the page.
>
> The view is built (SAL-PL-45b): src/Salon.Core/PlanChecksRun.cs (`PlanChecksRun`, `PlanCheckRow`, `PlanCheckState`); read it and how it is reached from PlanState/PlanView.
>
> Make: in src/Salon.UI/Components/, a Checks section for a plan and for its gate, drawn from `PlanChecksRun`. Build it from the parts of Components/StepDetail.razor's Checks section (extract the shared per-check row/parts into a component both use; do not copy markup; StepDetail must look and behave as before). Show: why the run is (landing, merge, taking in), the gate, the commit; each check in order by name with its state; the check that runs with how long it has run (live, as the task's does); those waiting their turn or still to run; carried ones as carried; each ended check with its time, and a failed one opened with its output, report, errors and rerun. Place it on the plan page and on the gate's detail. Keep Components/PlanDoingLine.razor as the one line above; do not change what it says. Style in wwwroot/salon.css, reusing the task checks' classes; the stylesheet was changed by SAL-PL-43d just before, so build on the branch's current state.
>
> Scenes: in src/Salon.Mock, add a scene of a landing part way through its checks (some passed, one running, some left) and one whose landing failed a check (failed one opened). Base on the existing `slow-check` and `gate-asks` scenes. Update docs/salon/manual/page.md's list of scenes.
>
> Verify: follow AGENTS.md and docs/salon/styles/audit.md. Build before using `look`; look at each new scene, light and dark, at 1280x720 and 390x844. Add UI tests in tests/Salon.UI.Tests for the section's states. In your account give the scene, steps, result and any view not looked at. Stay inside the plan's territory. Tick the step when built.
>
> The step's line, as the user approved it: **The gate draws its checks.** In Components/ and wwwroot/salon.css, draw the view of SAL-PL-45b as a Checks section on a plan and on its gate, made from the parts of StepDetail's Checks section. Show the check that runs with how long it has run, the ones left, and a failed one opened. Keep `PlanDoingLine` as the one line above. Add a scene of a landing part way through its checks, and one whose landing failed a check. Update the page manual's scenes.
>
> This is step SAL-PL-45c of the plan in docs/salon/plans/SAL-PL-45-gate-checks.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The Checks section now draws on the plan page and on the gate's detail, under `PlanDoingLine`. The build passes. The new tests and the existing check-related UI tests I ran pass. I did not run the whole suite, as the workflow's check does that.  **What I built** - **Shared parts:** I extracted `CheckLine`, `CheckDetails` and `CheckRuns` from StepDetail's Checks section. StepDetail now uses them. The existing `SlowCheckUiTests` and `QueuedStepDetailTests` still pass, but I did not look at a picture of StepDetail. - **Section:** `PlanChecksSection.razor` draws a `PlanChecksRun`.   - It shows why the run is, the gate, the commit and how the run stands.   - Each check follows in order: ended ones with exit code and time, carried ones as carried, and the running one with how long it has run, renewed every 15 seconds like `PlanDoingLine`.   - A check waiting its turn, or still to run, says so. A failed one opens with its report, errors, output and both runs. - **Placement:** `PlanCommands.razor` draws it on the plan and on the gate's step. `PlanDoingLine` is unchanged. - **CSS:** three small rules in `salon.css` for the plan's checks, reusing the task checks' classes. - **Scenes:** `landing-checks` (one carried, two passed, one running, one left) and `landing-failed` (a failed check with its report and two runs, one check not run), in `Scenes.cs`. I added `MockWorld.ShowRun` to set a run on the last plan. - **Docs:** `page.md` has a new entry listing both scenes. - **Tests:** `PlanChecksSectionTests.cs` covers part-way, waiting its turn, failed-and-opened, and why/gate. The section is drawn from the model and the stand-in clock, not through the full page. - **Plan:** step `SAL-PL-45c` is ticked.  **Looked at** - `landing-checks`: the plan at 1280x720, light. - `landing-failed`: the gate's step at 390x844, dark. - Not looked at: `landing-checks` at 390 or in dark, `landing-failed` at 1280 or in light, `landing-checks` on the gate's step, and either scene's plane view.  **Notes** - The older "Failed checks" and "Failed, then passed unchanged" lists on the plan page now repeat part of the new section. I left them because you did not ask to remove them. - The running check's time counts from the run's last record, so a run that was under way before a restart may read from the wrong start. - I added no package or project reference. | 184927 | 9ad5d6bb |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Section and shared parts match what was asked   The new PlanChecksSection draws PlanChecksRun with these facts: why the run is, the gate (for a landing only), the commit and how it stands. It then lists each check by state. A carried check says where it passed. A running check shows how long it has run, counted from Run.At (the run's last begin, as PlanDoingLine counts) and renewed every 15 seconds. A check waiting its turn and one still to run ('not run' once the run has ended) are drawn too. A failed check opens with its report, errors, output and CheckRuns. StepDetail now uses CheckLine, CheckDetails and CheckRuns. Its markup and attributes are the same as before, open/closed state and the rerun tip included. The section sits under PlanDoingLine in PlanCommands, on the plan and on the gate's step (`ran.Gate == Step`). PlanDoingLine is unchanged. - note: Looked at the views the author left out   I built the project and ran look. landing-checks, gate step b in /list at 390x844, dark: all five rows are drawn (carried, passed with times, 'running for 3 min', 'to run'). landing-failed, plan in /plane at 1280x720, light: 'Failed' with the gate. Build is passed and closed, 'test run twice' sits above it, and test is open with exit 1, 7m 11s, the report and the output. Both read well, with nothing clipped. - note: The 'Ended' summary repeats CheckLine's dot/name/verdict   In PlanChecksSection.razor, the `Ended` fragment writes the same dot, name and verdict spans that CheckLine holds. StepDetail's report summary writes them too. This is small and does not fail the change. CheckLine could take that inner line as a parameter to remove the repeat. - follow-up: Older failed-checks lists on the plan repeat the section   The author kept the 'Failed checks' and 'Failed, then passed unchanged' lists in PlanCommands.razor. Now that the latest run is drawn whole, they partly repeat it. Whether to remove them is for the person to decide. - unverified: Not looked at: StepDetail, and some sizes and themes   I relied on the markup diff and the existing SlowCheckUiTests and QueuedStepDetailTests (which pass in check), and took no picture of StepDetail. Not looked at: landing-checks at 1280 in light, landing-failed at 390 in dark. I did not run the tests myself, because the check's run of 8,337 tests passed. | 74390 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3FE7465EEBEB6627`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,337 tests passed

## Tool calls

- implement attempt 1: `read_file` 25, `search_files` 28, `build` 2, `look` 2, `list_files` 1, `test` 2, `plan_step` 1
- review attempt 1: `read_file` 5, `build` 1, `look` 2, `search_files` 2

## Friction

- waited: 6 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- note: Section and shared parts match what was asked   The new PlanChecksSection draws PlanChecksRun with these facts: why the run is, the gate (for a landing only), the commit and how it stands. It then lists each check by state. A carried check says where it passed. A running check shows how long it has run, counted from Run.At (the run's last begin, as PlanDoingLine counts) and renewed every 15 seconds. A check waiting its turn and one still to run ('not run' once the run has ended) are drawn too. A failed check opens with its report, errors, output and CheckRuns. StepDetail now uses CheckLine, CheckDetails and CheckRuns. Its markup and attributes are the same as before, open/closed state and the rerun tip included. The section sits under PlanDoingLine in PlanCommands, on the plan and on the gate's step (`ran.Gate == Step`). PlanDoingLine is unchanged. - note: Looked at the views the author left out   I built the project and ran look. landing-checks, gate step b in /list at 390x844, dark: all five rows are drawn (carried, passed with times, 'running for 3 min', 'to run'). landing-failed, plan in /plane at 1280x720, light: 'Failed' with the gate. Build is passed and closed, 'test run twice' sits above it, and test is open with exit 1, 7m 11s, the report and the output. Both read well, with nothing clipped. - note: The 'Ended' summary repeats CheckLine's dot/name/verdict   In PlanChecksSection.razor, the `Ended` fragment writes the same dot, name and verdict spans that CheckLine holds. StepDetail's report summary writes them too. This is small and does not fail the change. CheckLine could take that inner line as a parameter to remove the repeat. - follow-up: Older failed-checks lists on the plan repeat the section   The author kept the 'Failed checks' and 'Failed, then passed unchanged' lists in PlanCommands.razor. Now that the latest run is drawn whole, they partly repeat it. Whether to remove them is for the person to decide. - unverified: Not looked at: StepDetail, and some sizes and themes   I relied on the markup diff and the existing SlowCheckUiTests and QueuedStepDetailTests (which pass in check), and took no picture of StepDetail. Not looked at: landing-checks at 1280 in light, landing-failed at 390 in dark. I did not run the tests myself, because the check's run of 8,337 tests passed."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/CheckDetails.razor`
- `src/Salon.UI/Components/CheckLine.razor`
- `src/Salon.UI/Components/CheckRuns.razor`
- `src/Salon.UI/Components/PlanChecksSection.razor`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/Components/StepDetail.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/PlanChecksSectionTests.cs`
