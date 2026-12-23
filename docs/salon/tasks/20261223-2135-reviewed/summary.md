---
task: 20261223-2135-reviewed
address: SAL-TK-745
workflow: reviewed
steps: SAL-PL-70d
stopped: escalated
started: 2026-12-23T10:35:33Z
ended: 2026-12-23T11:12:25Z
branch: sal/tk-745
base: c426c9b554d8f717496ea4af0c8c0413a1f87193
tokens: 57634
by-model: claude-sonnet-5-5=57634
budget: 0
---

# Task 20261223-2135-reviewed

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
> Telling the two apart: nothing in `PlanDoing` says this today, and the line must not match on `What`'s text. The clean way is one flag on `PlanDoing`, set by `Mended`'s `Stops` branch, which the line reads. That needs `src/Salon.Core/PlanDoing.cs`. A proposal to add that file to the plan's territory is with the person. If the territory you are given lists `src/Salon.Core/PlanDoing.cs`, add the flag there. If it does not, change nothing outside the territory: stop with the verdict "needs you", and say what you found.
>
> Tests (first tier):
> - In `tests/Salon.UI.Tests/PlanColumnTests.cs`, copy the case near line 556 that builds `new PlanDoing(PlanDoingKind.Stopped, "Gate d waits on you")`. Assert that the line's `path.sign-shape` `d` equals `PlaneIcons.Sign(NodeState.AwaitingHuman).Path` for a cause that is the person's, and `PlaneIcons.Stalled` for a stop of the owner's mend.
> - If you add the flag, add a test beside the existing tests of `PlanDoing` in `tests/`, showing which causes set it.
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
| implement | 1 | claude-sonnet-5-5 | failed: The step needs a flag on PlanDoing set in src/Salon.Core/PlanDoing.cs (Mended's Stops branch), and that file is not in the plan's territory. Add src/Salon.Core/PlanDoing.cs to the territory and rerun. Owner's mends, which keep the two bars: landing reverted, conflict with the repository's branch, failed check on the plan's branch, landing sent back with no mend yet, and a check failed for a landing. The person's causes get the Waiting-on-you sign. | 16991 |  |
| implement | 2 | claude-sonnet-5-5 | failed: The work needs a flag on PlanDoing set in Mended's Stops branch in src/Salon.Core/PlanDoing.cs. That file is not in the plan's territory (src/Salon.UI/**, src/Salon.Host/FolderTaskFeed.cs, tests/**, and some docs). The task forbids matching on What's text, so the line cannot tell the person's causes from the owner's mends without the flag. Add src/Salon.Core/PlanDoing.cs to the territory of SAL-PL-70 and rerun. Mends that keep the two bars, from my reading and not yet checked in code: reverted landing, conflict with the repository's branch, failed check on the plan's branch, landing sent back with no mend yet, and a check failed for a landing. The person's causes get the Waiting-on-you sign, taken from PlaneIcons.Sign(NodeState.AwaitingHuman).Path. | 14653 |  |
| implement | 3 | claude-sonnet-5-5 | failed: Salon refused my write to src/Salon.Core/PlanDoing.cs. The exact refusal was: "Refused: This path is outside where the step may write, or protected." My "Where you may write" list this attempt is still src/Salon.UI/**, src/Salon.Host/FolderTaskFeed.cs, tests/**, and some docs. It does not include src/Salon.Core/PlanDoing.cs, so the approved change to the territory has not reached this step's write scope. The line cannot tell the person's causes from the owner's mends without a flag on PlanDoing, and the brief forbids matching on What's text. What has to change: the SAL-PL-70 territory enforced by salon must really include src/Salon.Core/PlanDoing.cs. Then rerun. Planned flag: `bool OwnerMends` on PlanDoing. It is set in Mended's no-limit Stops branch and in UnderPause's StoppedOn branch. Mends that keep two bars: reverted landing, conflict with the repository's branch, failed check on the plan's branch (task or taking-in escalation), landing sent back with no mend yet, and a check failed for the landing. The person's causes get PlaneIcons.Sign(NodeState.AwaitingHuman).Path: a gate not approved, branch checked out, an approved landing refused, a change waiting, budget used up, "Your step … is next", and "Choice … waits on you". | 25990 |  |

## Tool calls

- implement attempt 1: `read_file` 1
- implement attempt 3: `read_file` 2, `search_files` 1, 3 refused

## Escalations

- implement: Cannot be done as asked: The step needs a flag on PlanDoing set in src/Salon.Core/PlanDoing.cs (Mended's Stops branch), and that file is not in the plan's territory. Add src/Salon.Core/PlanDoing.cs to the territory and rerun. Owner's mends, which keep the two bars: landing reverted, conflict with the repository's branch, failed check on the plan's branch, landing sent back with no mend yet, and a check failed for a landing. The person's causes get the Waiting-on-you sign.
- implement: Cannot be done as asked: The work needs a flag on PlanDoing set in Mended's Stops branch in src/Salon.Core/PlanDoing.cs. That file is not in the plan's territory (src/Salon.UI/**, src/Salon.Host/FolderTaskFeed.cs, tests/**, and some docs). The task forbids matching on What's text, so the line cannot tell the person's causes from the owner's mends without the flag. Add src/Salon.Core/PlanDoing.cs to the territory of SAL-PL-70 and rerun. Mends that keep the two bars, from my reading and not yet checked in code: reverted landing, conflict with the repository's branch, failed check on the plan's branch, landing sent back with no mend yet, and a check failed for a landing. The person's causes get the Waiting-on-you sign, taken from PlaneIcons.Sign(NodeState.AwaitingHuman).Path.
- implement: Cannot be done as asked: Salon refused my write to src/Salon.Core/PlanDoing.cs. The exact refusal was: "Refused: This path is outside where the step may write, or protected." My "Where you may write" list this attempt is still src/Salon.UI/**, src/Salon.Host/FolderTaskFeed.cs, tests/**, and some docs. It does not include src/Salon.Core/PlanDoing.cs, so the approved change to the territory has not reached this step's write scope. The line cannot tell the person's causes from the owner's mends without a flag on PlanDoing, and the brief forbids matching on What's text. What has to change: the SAL-PL-70 territory enforced by salon must really include src/Salon.Core/PlanDoing.cs. Then rerun. Planned flag: `bool OwnerMends` on PlanDoing. It is set in Mended's no-limit Stops branch and in UnderPause's StoppedOn branch. Mends that keep two bars: reverted landing, conflict with the repository's branch, failed check on the plan's branch (task or taking-in escalation), landing sent back with no mend yet, and a check failed for the landing. The person's causes get PlaneIcons.Sign(NodeState.AwaitingHuman).Path: a gate not approved, branch checked out, an approved landing refused, a change waiting, budget used up, "Your step … is next", and "Choice … waits on you".

## What the human did

- after implement escalated, had implement run again
- after implement escalated, had implement run again: Change 1 to plan SAL-PL-70 has been approved and written into the plan's document on the plan's branch. The territory now reads: src/Salon.UI/**, src/Salon.Host/FolderTaskFeed.cs, src/Salon.Core/PlanDoing.cs, tests/**, docs/salon/manual/page.md, docs/salon/manual/architecture.md, docs/salon/styles/visual.md, docs/salon/plans/SAL-PL-70-page-review-fixes.md. Add the flag to `PlanDoing` in src/Salon.Core/PlanDoing.cs, set by `Mended`'s `Stops` branch, and do the rest of the step as the brief says. If salon itself still refuses your write to that file, stop and quote salon's exact refusal in your reason.
- declined the task: The task keeps the territory it started with, so no retry can write the file the step needs. A new task takes the step.

## Friction

- stopped: implement attempt 1: escalated: "Cannot be done as asked: The step needs a flag on PlanDoing set in src/Salon.Core/PlanDoing.cs (Mended's Stops branch), and that file is not in the plan's territory. Add src/Salon.Core/PlanDoing.cs to the territory and rerun. Owner's mends, which keep the two bars: landing reverted, conflict with the repository's branch, failed check on the plan's branch, landing sent back with no mend yet, and a check failed for a landing. The person's causes get the Waiting-on-you sign."
- waited: implement attempt 1: the escalation stood 16 min until it was acted on
- stopped: implement attempt 2: escalated: "Cannot be done as asked: The work needs a flag on PlanDoing set in Mended's Stops branch in src/Salon.Core/PlanDoing.cs. That file is not in the plan's territory (src/Salon.UI/**, src/Salon.Host/FolderTaskFeed.cs, tests/**, and some docs). The task forbids matching on What's text, so the line cannot tell the person's causes from the owner's mends without the flag. Add src/Salon.Core/PlanDoing.cs to the territory of SAL-PL-70 and rerun. Mends that keep the two bars, from my reading and not yet checked in code: reverted landing, conflict with the repository's branch, failed check on the plan's branch, landing sent back with no mend yet, and a check failed for a landing. The person's causes get the Waiting-on-you sign, taken from PlaneIcons.Sign(NodeState.AwaitingHuman).Path."
- waited: implement attempt 2: the escalation stood 1 min until it was acted on
- refused: implement attempt 3: `edit_file` refused 3 times: "This path is outside where the step may write, or protected."
- repeated: implement attempt 3: `edit_file` refused or broken off 3 times for the same selection: "src/Salon.Core/PlanDoing.cs"
- stopped: implement attempt 3: escalated: "Cannot be done as asked: Salon refused my write to src/Salon.Core/PlanDoing.cs. The exact refusal was: "Refused: This path is outside where the step may write, or protected." My "Where you may write" list this attempt is still src/Salon.UI/**, src/Salon.Host/FolderTaskFeed.cs, tests/**, and some docs. It does not include src/Salon.Core/PlanDoing.cs, so the approved change to the territory has not reached this step's write scope. The line cannot tell the person's causes from the owner's mends without a flag on PlanDoing, and the brief forbids matching on What's text. What has to change: the SAL-PL-70 territory enforced by salon must really include src/Salon.Core/PlanDoing.cs. Then rerun. Planned flag: `bool OwnerMends` on PlanDoing. It is set in Mended's no-limit Stops branch and in UnderPause's StoppedOn branch. Mends that keep two bars: reverted landing, conflict with the repository's branch, failed check on the plan's branch (task or taking-in escalation), landing sent back with no mend yet, and a check failed for the landing. The person's causes get PlaneIcons.Sign(NodeState.AwaitingHuman).Path: a gate not approved, branch checked out, an approved landing refused, a change waiting, budget used up, "Your step … is next", and "Choice … waits on you"."
- waited: implement attempt 3: the escalation stood 15 min until it was acted on
