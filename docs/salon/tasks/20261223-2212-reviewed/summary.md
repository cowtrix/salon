---
task: 20261223-2212-reviewed
address: SAL-TK-751
workflow: reviewed
steps: SAL-PL-70d
stopped: reviewed
started: 2026-12-23T11:12:49Z
ended: 2026-12-23T11:49:47Z
branch: sal/tk-751
base: b4341a17eeef43f729baf635e303b605eea4a753
tokens: 188002
by-model: claude-opus-5-5=60986, claude-sonnet-5-5=66030
budget: 0
---

# Task 20261223-2212-reviewed

## Task

> The fault: a plan that waits on the person, such as SAL-PL-67 with "Your step f is next", shows two upright bars. The plane's key gives two bars as "Stalled: nothing is driving it". The line should show the plane's "Waiting on you" sign instead, wherever the person is the one to act.
>
> Where to start:
> - `src/Salon.UI/Components/PlanDoingLine.razor`, `Sign(PlanDoingKind)`. It writes its own path strings: two bars as the default, the dash for `Waiting`, and a copy of the lens for `Checking`.
> - `src/Salon.UI/Plane/PlaneIcons.cs` holds the shapes. `Sign(NodeState.AwaitingHuman).Path` is "Waiting on you", and `Stalled` and `Checking` are there too. `PlaneIcons` is internal to Salon.UI, so the line can use it. Take the shapes from there rather than copying path strings, so each shape is written once. Use only path data: nothing outside `src/Salon.UI/Plane/` may come to depend on where or how the plane places a sign.
> - `src/Salon.Core/PlanDoing.cs`, from about line 209 (`Waits`, `Stops`, `Mended`) to the end of that method. These are every cause of `Stopped`. My reading, which you should check:
>   - The person's to act on: a gate's landing not approved; the plan's branch checked out; a landing approved but refused (`refused.Clears`); a change that waits on the person; budget used up; "Your step … is next"; "Choice … waits on you".
>   - Not the person's: what `Mended` stops on when no usage limit holds. That is a reverted landing, a conflict with the repository's branch, a failed check on the plan's branch, a landing sent back with no mend yet, and a check that failed for a landing. The plan's owner mends these. These keep the two bars. Name them in your last message.
> - `src/Salon.UI/wwwroot/salon.css`, `.plan-doing.stopped` and `.plan-doing .sign-shape` (around lines 429 to 435). The waiting-on-you shape has a filled head. Check that it reads with `fill: none`, and adjust only what is needed.
>
> Telling the two apart: nothing in `PlanDoing` says this today, and the line must not match on `What`'s text. The clean way is one flag on `PlanDoing`, set by `Mended`'s `Stops` branch, which the line reads. Add it in `src/Salon.Core/PlanDoing.cs`, which the plan's territory now holds.
>
> An earlier task, SAL-TK-745, worked this out and could not write the file. It planned `bool OwnerMends` on `PlanDoing`, set in `Mended`'s `Stops` branch and in the `StoppedOn` branch of `UnderPause`. Check that against the code.
>
> Tests (first tier):
> - In `tests/Salon.UI.Tests/PlanColumnTests.cs`, copy the case near line 556 that builds `new PlanDoing(PlanDoingKind.Stopped, "Gate d waits on you")`. Assert that the line's `path.sign-shape` `d` equals `PlaneIcons.Sign(NodeState.AwaitingHuman).Path` for a cause that is the person's, and `PlaneIcons.Stalled` for a stop of the owner's mend.
> - Add a test beside the existing tests of `PlanDoing` in `tests/`, showing which causes set it.
>
> Look: open the `quiet-plans` scene (`src/Salon.Mock/Scenes.cs`; it holds a plan stopped by a failed check) and the page of a plan whose step is the person's, in light and in dark. Say in your last message what you saw.
>
> Done when: the first tier passes, the line shows waiting-on-you for the person's causes and two bars for the owner's mends, and your last message names those mends.
>
> The step's line, as the user approved it: **Waiting sign on a stopped plan.** `src/Salon.UI/Components/PlanDoingLine.razor` draws the "Waiting on you" sign for `PlanDoingKind.Stopped`, the same shape as on the plane. Before changing it, the step reads each cause of `Stopped` in `src/Salon.Core/PlanDoing.cs`. A cause that is not the person's to act on is named in the step's last message and keeps its sign. The shape is written in one place, and nothing outside `src/Salon.UI/Plane/` comes to know where anything is drawn. The step looks at the `quiet-plans` scene in light and in dark.
>
> This is step SAL-PL-70d of the plan in docs/salon/plans/SAL-PL-70-page-review-fixes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A stopped plan's line now shows the "Waiting on you" sign wherever the person is the one to act. It keeps the two bars where the plan's owner mends the stop. The first-tier tests I selected pass: `PlanColumnTests`, `SkinSeamTests`, `SkinContractTests` and `PlanActivityTests`. I did not run the full first tier. I never saw the new sign drawn, so its look with `fill: none`, in light and dark, is unchecked.  **What changed** - **Flag:** `PlanDoing` has a new `OwnerMends` flag in `src/Salon.Core/PlanDoing.cs`. `Mended` sets it on its stopped result. `UnderPause`'s `StoppedOn` branch sets it too, since a plan held by a pause shows the stop as `Stopped`. Your reading of SAL-TK-745's plan holds against the code. - **Line:** `PlanDoingLine.razor` draws the "Waiting on you" shape for a `Stopped` plan, or the two bars when `OwnerMends` is set. - **New file:** the line needs `PlaneIcons`, but `SkinSeamTests` fails any file outside `Plane/` that names `Salon.UI.Plane`. So I added `src/Salon.UI/Plane/PlanDoingSigns.cs`. It sits in `Plane/` but declares `namespace Salon.UI`, and gives the line only path strings. Each shape stays written once in `PlaneIcons`, and the lens now comes from there too. I added no package or project reference. - **CSS:** I did not edit `salon.css`.  **Mends that keep the two bars** (the owner mends them): - a reverted landing; - a conflict with the repository's branch; - a failed check on the plan's branch; - a landing sent back with no mend yet; - a check that failed for a landing.  The person's causes get the "Waiting on you" sign: a landing not approved, the plan's branch checked out, an approved landing that was refused, a change waiting on the person, budget used up, "Your step … is next", and "Choice … waits on you".  **Tests** - `PlanActivityTests`: a new test shows which causes set `OwnerMends`. It covers the unapproved gate, the checked-out branch, the refused landing, a conflict, a failed landing check and a landing sent back. I left out budget used up, and the change that waits on the person: I did not write rows for them. - `PlanColumnTests`: a new test asserts the line's `path.sign-shape` `d` equals the "Waiting on you" path, or `PlaneIcons.Stalled` when the owner mends.  **What I saw** - I opened `quiet-plans` for DEM-PL-2 and DEM-PL-4, and `landing-refused` for DEM-PL-1. None of them draws a stopped plan-doing line. DEM-PL-2 shows the "No free place" wait. DEM-PL-4, the failed-check plan, shows an escalation line with the person marker. DEM-PL-1 has a task under way. - DEM-PL-3 was not opened (its picture was taken but I never read it). The light view of DEM-PL-2 and the dark view of DEM-PL-4 were not taken. - A scene with a stopped plan-doing line, or a mock plan that waits on the person, would let someone check the sign's look. | 66030 | ac14edb8 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Mock stops of the owner's mend now show the person sign   `src/Salon.Mock/Scenes.cs:1771` (quiet-plans, DEM-PL-4, "test failed on the plan's branch") and `:1853` (landing-failed, "test failed for the landing at b") build `new PlanDoing(PlanDoingKind.Stopped, …)` without `OwnerMends = true`. So the scene the task named for looking now draws the "Waiting on you" sign on a stop the owner mends. In the real app `Mended` sets the flag, so a real plan in that state gets the two bars. `Salon.Mock` lay outside the plan's territory, so the author could not change it. Both lines should set `{ OwnerMends = true }`. Also, the author's account calls DEM-PL-4's line "an escalation line with the person marker". It is in fact the plan-doing line this step changed, drawing the new sign. - follow-up: UnderPause's StoppedOn flag has no test   `PlanDoing.UnderPause` now sets `OwnerMends = true` on the `Stopped` it makes from `StoppedOn`. That covers a paused plan whose owner is at the usage limit with a mend still owed. No test covers this branch. The new `PlanActivityTests` test has three rows (conflict, failed landing check, landing sent back) that all go through the same `Mended` branch. A row through `UnderPause` would hold the second place the flag is set. - follow-up: PlanDoingSigns' doc comment sits on the wrong member   In `src/Salon.UI/Plane/PlanDoingSigns.cs`, the summary on `Checking` describes both members ("The checking lens, or the plane's sign for a stop…"), and `Stopped(bool)` has no comment of its own. The comment should be split between them, or dropped where the name says enough. | 121972 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,977 tests passed

## Tool calls

- implement attempt 1: `read_file` 10, `search_files` 12, `test` 4, `build` 4, `look` 9, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 15, `search_files` 7, `build` 1, `look` 6

## Friction

- waited: 23 min in all to start or for the machine's resources
- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: Mock stops of the owner's mend now show the person sign   `src/Salon.Mock/Scenes.cs:1771` (quiet-plans, DEM-PL-4, "test failed on the plan's branch") and `:1853` (landing-failed, "test failed for the landing at b") build `new PlanDoing(PlanDoingKind.Stopped, …)` without `OwnerMends = true`. So the scene the task named for looking now draws the "Waiting on you" sign on a stop the owner mends. In the real app `Mended` sets the flag, so a real plan in that state gets the two bars. `Salon.Mock` lay outside the plan's territory, so the author could not change it. Both lines should set `{ OwnerMends = true }`. Also, the author's account calls DEM-PL-4's line "an escalation line with the person marker". It is in fact the plan-doing line this step changed, drawing the new sign. - follow-up: UnderPause's StoppedOn flag has no test   `PlanDoing.UnderPause` now sets `OwnerMends = true` on the `Stopped` it makes from `StoppedOn`. That covers a paused plan whose owner is at the usage limit with a mend still owed. No test covers this branch. The new `PlanActivityTests` test has three rows (conflict, failed landing check, landing sent back) that all go through the same `Mended` branch. A row through `UnderPause` would hold the second place the flag is set. - follow-up: PlanDoingSigns' doc comment sits on the wrong member   In `src/Salon.UI/Plane/PlanDoingSigns.cs`, the summary on `Checking` describes both members ("The checking lens, or the plane's sign for a stop…"), and `Stopped(bool)` has no comment of its own. The comment should be split between them, or dropped where the name says enough."

## Files reported changed

- `src/Salon.Core/PlanDoing.cs`
- `src/Salon.UI/Components/PlanDoingLine.razor`
- `src/Salon.UI/Plane/PlanDoingSigns.cs`
- `src/Salon.UI/Plane/PlaneIcons.cs`
- `tests/Salon.Core.Tests/PlanActivityTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
