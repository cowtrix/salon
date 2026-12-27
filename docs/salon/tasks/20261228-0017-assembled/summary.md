---
task: 20261228-0017-assembled
address: SAL-TK-1055
workflow: assembled
stopped: gate
started: 2026-12-27T13:17:49Z
ended: 2026-12-27T14:13:38Z
branch: sal/tk-1055
base: eca68e00545bf7b47ca75b45088f2137ef766c70
tokens: 182152
by-model: claude-opus-5-6=44104, claude-sonnet-5-6=93944
budget: 0
---

# Task 20261228-0017-assembled

## Task

> The person reported (feedback 7, 2026-12-27) that "Check again" and "Check all again", two buttons in a plan's toolbar on salon's page, are "confusingly equivalent and the difference is not explained".
>
> How they differ (`src/Salon.Engine/PlanRechecks.cs`):
> - "Check again" (`ActKind.CheckAgain`, `src/Salon.UI/Acts.cs`, in the `state.FailedChecks` branch) shows only where checks failed. It runs the check that failed and those the failure left unrun, on the commit it failed at. Checks that were carried are not run. The button has no tip.
> - "Check all again" (`ActKind.CheckAllAgain`, same file, in the `state.MayCheckAll` branch) shows on an approved plan with no checks running. It runs every check at the tip of the plan's branch, those carried or passed too. Its tip is "Runs every check at the tip".
>
> Wanted:
> 1. The labels themselves say the difference, since a phone shows no tip on hover: "Rerun failed checks" and "Rerun all checks".
> 2. Each has a tip of a few words that says which checks run and on which commit. For example "Runs what failed or was left unrun, on the commit that failed" and "Runs every check at the tip, passed ones too". Better words are welcome where they stay true to the code and to `docs/salon/styles/language.md`.
> 3. `docs/salon/manual/page.md`, in the paragraph on a plan's toolbar (it names "Check again" and "Check all again"), uses the new labels and says the difference in a sentence.
> 4. The tests that name the old labels name the new ones: `tests/Salon.UI.Tests/PlanColumnTests.cs` and `tests/Salon.UI.Tests/ToolbarTests.cs`. One test holds that each of the two buttons has a tip and that the tips differ.
>
> Search `src`, `tests` and `docs/salon/manual` for any other use of the old labels. Leave finished plans, plan runs and task summaries as they are, since they are history.
>
> Unchanged: what each button does, when it shows, their order and which act has the main place, the names in `ActKind`, and the command `salon plan recheck <address> [--all]`.
>
> It is done when no text of the page or the manual uses the old labels, both buttons have a true tip, and the UI tests pass. Say in your report whether the longer labels still fit a plan's toolbar at phone width, and how you know.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I've finished the changes and filed the report; here is the result. A plan's two buttons are now **"Rerun failed checks"** and **"Rerun all checks"**, and each has a tip saying which checks it runs.  \| Button \| Tip \| \|---\|---\| \| Rerun failed checks \| Runs what failed or was left unrun, on the commit that failed \| \| Rerun all checks \| Runs every check at the tip, passed ones too \|  **What changed** - **Page:** the new labels and tips are in `src/Salon.UI/Acts.cs`. What the buttons do, when they show and their order are unchanged. - **Manual:** the plan toolbar paragraph in `docs/salon/manual/page.md` uses the new labels and explains the difference. - **Tests:** `ToolbarTests.cs` and `PlanColumnTests.cs` use the new labels. One new test checks that both buttons have a tip and that the tips differ.  I found no other use of the old labels in `src`, `tests`, `docs/salon/manual` or `docs/salon/concepts`. The only similar wording is "ran the whole check again" in check result text, which isn't either button.  **Checks** - The build passed. - The 164 UI tests I selected (`ActsTests`, `PlanColumnTests`, `ToolbarAskingTests`) passed. The workflow's `check` step runs the wider set.  **Phone width:** the longer labels still fit. I viewed a plan showing both buttons (scene `plan-toolbar`, `DEM-PL-6`) at 360px and at 320px. Each label stays on one line, the toolbar wraps onto further rows, and nothing is clipped. I also hovered both buttons at desktop width and both tips appeared. These were browser windows at those widths, not a real phone.  Nothing is left undone. | 93944 | b0948972 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: pass | 88208 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,997 tests passed

## Tool calls

- implement attempt 1: `search_files` 11, `read_file` 19, `build` 1, `test` 1, `look` 4, 3 refused
- review attempt 1: `read_file` 8, `search_files` 5, `build` 1, `look` 2, `test` 1

## Friction

- waited: 46 min in all to start or for the machine's resources
- refused: implement attempt 1: `read_file` refused 3 times: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.UI/Acts.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
- `tests/Salon.UI.Tests/ToolbarTests.cs`
