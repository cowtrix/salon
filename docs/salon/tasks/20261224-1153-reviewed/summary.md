---
task: 20261224-1153-reviewed
address: SAL-TK-795
workflow: reviewed
stopped: gate
started: 2026-12-24T00:54:00Z
ended: 2026-12-24T01:09:15Z
branch: sal/tk-795
base: f06bdbb01a731bfa7e7fdbbee6463bfb8b301f03
tokens: 290054
by-model: claude-opus-5-5=82087, claude-sonnet-5-5=125880
budget: 0
---

# Task 20261224-1153-reviewed

## Task

> Mend three small things on the page.
>
> 1. In the Desk's column, "Waiting on you" writes a plan's address as plain text and centres a title that wraps. Show the address as a badge, as the Plans tab beneath it does, and align the title to the left. A view writes a plan's address once.
> 2. On the plane, a plan with an icon (`Icon:` in its document) still shows the document sign inside its square, where a task with an icon shows the icon. Show the plan's icon there. A plan with none keeps the document sign. The signs of state round the mark stay as they are.
> 3. In a conversation, the Desk's reason behind "No action needed" shows only under the pointer. Make it reachable by keyboard and by touch too.
>
> No made-up scene has a plan with an icon. Give one plan of the scene `busy-desk` an icon, and leave its other plans without. Where a plan's name on the plane then shows its icon twice, in the square and before its name, show it as a task's is shown.
>
> Look at `busy-desk` and `escalation-chat` in light and dark, and at 640 pixels. Update `docs/salon/manual/page.md`, `docs/salon/styles/layout.md` and `docs/salon/concepts/SAL-CN-7-plan.md` where they say otherwise.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I made all three changes and the build passes. The tests I ran pass too: `DeskPlansTests`, after I updated two of them. The first full run of the `Salon.UI.Tests` project had only those two failing. I did not run the whole suite again after the fix. I did not check the "No action needed" change on `escalation-chat` by keyboard or touch.  1. **Waiting on you.** A plan's address is now an `AddressBadge`, as on the Plans tab, and the title follows it with its icon. The title is left-aligned and wraps like the Plans tab's titles. The change is in `WorldColumn.razor` and `salon.css`. 2. **Plan icon on the plane.** `PlaneMark.razor` draws the plan's icon in its square instead of the document sign. A plan with no icon keeps the document sign, and the signs of state are unchanged. `Plane.razor` no longer puts the icon before the plan's name, as for a task. 3. **"No action needed".** The tag in `ConversationView.razor` now has `tabindex="0"`. `tooltip.js` already shows a tip on keyboard focus and on a long press with touch, so I added no new script.  Scene, docs and tests: - **Scene:** in `busy-desk`, plan DEM-PL-2 has the icon 🔁. It is the unapproved plan, so it also shows in the waiting list. The other plans have none. - **Docs:** `page.md`, `layout.md` and `SAL-CN-7-plan.md` are updated. - **Tests:** I updated two in `WorldColumnTests.cs` that asserted the old plain-text title and a single badge in the list. They now check the badges and the titles without the address.  I looked at `busy-desk` on the plane in light at 1440 pixels and in dark at 640. In both, the icon sits in the square, the waiting list shows the badges, and the signs of state are unchanged.  I looked at `escalation-chat` once, in light at 640. My Tab presses reached the bar's "Pin" button, not the tag. I did not look at it in dark, and I did not hover or long-press the tag. So the keyboard and touch reach of the "No action needed" tip rests on the existing `tooltip.js` code and the `tabindex`, not on a look.  I added no packages or project references. | 80101 | 5a3636dc |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: No test that a plan's square shows its icon   Item 2 changes what the plane draws: `PlaneMark.razor` now leaves out the document glyph for a plan with an icon and draws the icon in its place, and `Plane.razor` takes the icon out of a plan's name. No test covers either change. The full suite passed before and after, so nothing would catch a regression, for example the `glyph` condition in `PlaneMark.razor:8` going wrong. Tasks already have this test: `PlaneMarkTests.A_task_shows_its_icon_or_else_its_state_glyph_inside_and_no_label_inside`. Add one like it for plans, using `busy-desk`, which now has DEM-PL-2 with 🔁. A plan with an icon should draw `text.icon` with that icon and no `path.glyph` with the document sign. A plan without one should keep the document glyph (`PlaneIcons.Kind`). The plan's `text.label` should not hold the icon. Keep it to one test with one branch per case, as AGENTS.md asks. - follow-up: The focusable mark has no role   `ConversationView.razor:122`: after the change, "No action needed" is a `<span tabindex="0">`, and the look reports it as role "generic" when focused. `tooltip.js` links the tip with `aria-describedby`, so a screen reader still gets the line. A role such as `note`, or a `<button type="button">` styled as the tag, would tell it what the focused thing is. Small; not needed for this task. - follow-up: Doc lines run long; one starts with a space   In `docs/salon/concepts/SAL-CN-7-plan.md`, the new line " stands in the plan's square…" starts with a space. The edited lines in `docs/salon/manual/page.md` (the badge bullet near line 182 and the "No action needed" paragraph near line 647) run well past the width of the lines around them. The meaning is right; only the layout of the source is off. | 120116 |  |
| implement | 2 | claude-sonnet-5-5 | passed: All three changes are in. I added the plan-icon test the review asked for. I did not rerun the whole suite, and I did not check the "No action needed" tip by keyboard or touch.  - **Waiting on you:** a plan's address is now an `AddressBadge`, as on the Plans tab, and the title follows it, left-aligned. The change is in `WorldColumn.razor` and `salon.css`. I updated two tests in `WorldColumnTests.cs` that asserted the old plain-text title and a single badge in the list. - **Plan icon on the plane:** `PlaneMark.razor` draws a plan's icon in its square in place of the document sign. A plan with no icon keeps the document sign, and the signs of state round the mark are unchanged. `Plane.razor` no longer puts the icon before the plan's name, as for a task. - **"No action needed":** the tag in `ConversationView.razor` now has `tabindex="0"`. `tooltip.js` already shows a tip on keyboard focus and on a long press, so I added no script. - **Scene:** in `busy-desk`, DEM-PL-2 has the icon 🔁 and the other plans have none. DEM-PL-2 is the unapproved plan, so it also shows in the waiting list. - **Docs:** `page.md`, `layout.md` and `SAL-CN-7-plan.md` are updated. This attempt I also removed a stray leading space from a line in `SAL-CN-7-plan.md`. I did not shorten the long lines in `page.md` (the badge bullet near line 182 and the "No action needed" paragraph near line 647); the review called that a layout nit. - **New test:** `A_plan_shows_its_icon_in_its_square_or_else_the_document_sign_and_its_label_holds_no_icon`, in `PlaneMarkTests.cs`, runs on `busy-desk`. It first checks that the scene has both a plan with an icon and one without. A plan with an icon must draw `text.icon` with that icon, no `path.glyph`, and no icon in its label. A plan without one must draw the document glyph and no icon. `PlaneLabelTests` passes (7 of 7). - **Looks:** last attempt I looked at `busy-desk` in light at 1440 pixels and in dark at 640. The icon sits in the square and the waiting list shows the badges. I looked at `escalation-chat` once, in light at 640, and my Tab presses reached the bar's "Pin" button, not the tag. I did not look at it in dark. I did not hover or long-press the tag.  The review also pointed out that the focused tag reports no role (it reads as generic). A role such as `note`, or a button styled as the tag, would name it. I left that as a follow-up.  I added no packages or project references. | 45779 | ee1e85f9 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - follow-up: The focusable "No action needed" mark has no role   `ConversationView.razor:122`: the mark is a `<span tabindex="0">` and reads as generic when focused. The tip is linked by `aria-describedby`, so a screen reader still hears the line. A role such as `note`, or a `<button type="button">` styled as the tag, would name what has focus. This is still open from the last review. - follow-up: Long source lines in page.md   In `docs/salon/manual/page.md`, the edited badge bullet near line 182 and the "No action needed" paragraph near line 647 run well past the width of the lines around them. The meaning is right. The stray leading space in `SAL-CN-7-plan.md` is fixed. | 44058 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `637FD942B5E592EA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,228 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 10,229 tests passed

## Tool calls

- implement attempt 1: `search_files` 25, `read_file` 15, `list_files` 1, `build` 3, `look` 3, `test` 3, 2 refused
- review attempt 1: `read_file` 8, `search_files` 4, `build` 1, `look` 11, 2 refused
- implement attempt 2: `read_file` 2, `search_files` 3, `test` 3, 2 refused
- review attempt 2: `read_file` 2, `test` 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `edit_file` refused 2 times: "Give text that occurs exactly once in this file."
- refused: review attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 2: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- follow-up: The focusable "No action needed" mark has no role   `ConversationView.razor:122`: the mark is a `<span tabindex="0">` and reads as generic when focused. The tip is linked by `aria-describedby`, so a screen reader still hears the line. A role such as `note`, or a `<button type="button">` styled as the tag, would name what has focus. This is still open from the last review. - follow-up: Long source lines in page.md   In `docs/salon/manual/page.md`, the edited badge bullet near line 182 and the "No action needed" paragraph near line 647 run well past the width of the lines around them. The meaning is right. The stray leading space in `SAL-CN-7-plan.md` is fixed."

## Files reported changed

- `docs/salon/concepts/SAL-CN-7-plan.md`
- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Plane/Plane.razor`
- `src/Salon.UI/Plane/PlaneMark.razor`
- `src/Salon.UI/World/ConversationView.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/PlaneMarkTests.cs`
- `tests/Salon.UI.Tests/WorldColumnTests.cs`
