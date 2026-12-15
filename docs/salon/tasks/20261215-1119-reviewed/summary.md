---
task: 20261215-1119-reviewed
address: SAL-TK-409
workflow: reviewed
steps: SAL-PL-31f
stopped: reviewed
started: 2026-12-15T00:19:37Z
ended: 2026-12-15T00:27:13Z
branch: sal/tk-409
base: 0d497b559a035bc4fc464f957e7fab330fe32eb3
tokens: 148215
by-model: claude-opus-5-5=27602, claude-sonnet-5-5=93011
budget: 0
---

# Task 20261215-1119-reviewed

## Task

> **What is there.** SAL-PL-31e, now on the plan's branch, records a slower run of a task's check as `CheckResult.Slower` (`SlowCheck(TakenMs, UsualMs, Projects)` in `src/Salon.Core/Events.cs`). The Desk's `task_status` already says it (`Slow` in `src/Salon.Core/Desk.cs`). The task's page does not.
>
> **What is wanted.** The task's page shows one line beside that check with the time taken and the usual time. The checks are drawn in `src/Salon.UI/Components/StepDetail.razor`, in the "Checks" list. A check there takes one of three shapes (with its two runs where it was run again, with its report, or plain); the line shows whichever it takes, and is seen without opening a collapsed check, since a slower check has usually passed. A check that is not slower adds no words to the page. Format the times as the rest of salon does (`ReportText.Duration`).
>
> **Also.** Update the text in section 5 of `docs/salon/design.md`, under "Built 2026-11-28" ("what a check or a call said is read into a report"), that says what the page shows of a check.
>
> **Done when** UI tests show the line with both times for a slower check, in the shapes above, and nothing added for a check that is not slower. A scene in `src/Salon.Mock` with a slower check lets the page be looked at (`MockTask.cs` records `CheckResult`s); if you have `look`, look at it in light and dark. Change nothing outside `src/**`, `tests/**`, `docs/salon/design.md`, `docs/salon/concepts/**` and `docs/salon/manual/**`.
>
> The step's line, as the user approved it: **Show a slow check on the task's page.** Where SAL-PL-31e has recorded a check as slower, the task's page in `src/Salon.UI` shows one line beside that check with the time taken and the usual time. A check that is not slower adds no words to the page. The step updates the text of section 5 of `docs/salon/design.md` ("Built 2026-11-28") that says what the page shows of a check.
>
> This is step SAL-PL-31f of the plan in docs/salon/plans/SAL-PL-31-time-goes-on-the-work.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The work is done: built, tests run, scene checked in light and dark, and the plan step ticked. I'm writing up the result now.  The task's page now shows a line such as "Took 7m 11s, usually 3m 5s" inside the box of a slower check. You can see it without opening the check, and a check that isn't slower gets no extra words.  **Changes** - **The line:** `StepDetail.razor` puts it in the check's summary, both for a check with a report and for a plain one. A check that was run again uses one of those two boxes, so it gets the line too. - **Time format:** I made `ReportText.Duration` in `Salon.Core` public so the page can use it, and added one CSS rule to `salon.css`. - **Mock scene:** `slow-check` is new, and it's in the scene list in `docs/salon/manual/page.md`. - **Design text:** section 5 of `docs/salon/design.md` ("Built 2026-11-28") now says what the page shows. - **Tests:** `SlowCheckUiTests` covers a slower check with and without a report, each also run twice, and a check that isn't slower. - **Plan:** SAL-PL-31f is ticked.  **Checked** - The build passes. - The tests I selected pass, including the new ones and `CommandReportUiTests`. I didn't run the whole suite; salon's checks will. - I looked at the `slow-check` scene in light and dark, and the line reads clearly under both checks. After that I only corrected the scene's description, and the build still passes.  The line doesn't name which test projects were slower, though that is recorded and the Desk's `task_status` says it. The step asked only for the two times. | 93011 | 7c5e9e2d |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - SAL-PL-31f is built whole, so the tick in the plan's document is correct. In `src/Salon.UI/Components/StepDetail.razor:161-177`, a check recorded as slower now shows the line "Took X, usually Y" (formatted with `ReportText.Duration`). The line sits in the summary of a check with a report and of a plain check. A check that was run again also shows its record in one of those two shapes, so the line appears there too. Because it is in the summary, it can be seen while the check is closed. A check that is not slower adds nothing. - To let the page use `ReportText.Duration`, the change makes it public instead of internal (`src/Salon.Core/ReportText.cs:305`). No reference was added. - The tests in `tests/Salon.UI.Tests/SlowCheckUiTests.cs` cover all four combinations of report or plain, run once or twice. They check that the check is closed, that the line is in the summary with both times, and that there is exactly one line. They also check that a check that is not slower has no line. The expected values come from the format the task asked for, not from the code. Both test classes I ran pass (17 tests). - The new `slow-check` scene (`src/Salon.Mock/Scenes.cs`) is listed in `docs/salon/manual/page.md`. I built it and looked at it in light and dark. The lines are readable and sit inside each check's box beneath its summary. - The design text in section 5 of `docs/salon/design.md` ("Built 2026-11-28") now says what the page shows of a slower check. - Minor, not blocking: in the scene, the rerun of `build` gives a `Fault` ("the build server stopped"), yet the page shows it as "failed, then passed unchanged". That is how the page already labels a rerun that passed, so this change did not introduce it. - As the author said, the line does not name the slower test projects. The step asked only for the two times. | 55204 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3F42FF3CBB9DCE2A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,467 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 1, `look` 7, `plan_step` 1
- review attempt 1: `build` 1, `look` 2, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- SAL-PL-31f is built whole, so the tick in the plan's document is correct. In `src/Salon.UI/Components/StepDetail.razor:161-177`, a check recorded as slower now shows the line "Took X, usually Y" (formatted with `ReportText.Duration`). The line sits in the summary of a check with a report and of a plain check. A check that was run again also shows its record in one of those two shapes, so the line appears there too. Because it is in the summary, it can be seen while the check is closed. A check that is not slower adds nothing. - To let the page use `ReportText.Duration`, the change makes it public instead of internal (`src/Salon.Core/ReportText.cs:305`). No reference was added. - The tests in `tests/Salon.UI.Tests/SlowCheckUiTests.cs` cover all four combinations of report or plain, run once or twice. They check that the check is closed, that the line is in the summary with both times, and that there is exactly one line. They also check that a check that is not slower has no line. The expected values come from the format the task asked for, not from the code. Both test classes I ran pass (17 tests). - The new `slow-check` scene (`src/Salon.Mock/Scenes.cs`) is listed in `docs/salon/manual/page.md`. I built it and looked at it in light and dark. The lines are readable and sit inside each check's box beneath its summary. - The design text in section 5 of `docs/salon/design.md` ("Built 2026-11-28") now says what the page shows of a slower check. - Minor, not blocking: in the scene, the rerun of `build` gives a `Fault` ("the build server stopped"), yet the page shows it as "failed, then passed unchanged". That is how the page already labels a rerun that passed, so this change did not introduce it. - As the author said, the line does not name the slower test projects. The step asked only for the two times."

## Files reported changed

- `docs/salon/design.md`
- `docs/salon/manual/page.md`
- `src/Salon.Core/ReportText.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/StepDetail.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/SlowCheckUiTests.cs`
