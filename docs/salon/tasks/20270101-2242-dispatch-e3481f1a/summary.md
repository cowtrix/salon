---
task: 20270101-2242-dispatch-e3481f1a
address: SAL-TK-1297
workflow: reviewed
stopped: gate
started: 2027-01-01T11:42:46Z
ended: 2027-01-01T12:18:58Z
branch: sal/tk-1297
base: 3cdbaf843ea7b53123d52bb8e2232f306771ba86
tokens: 517084
by-model: claude-opus-5-6=117835, claude-sonnet-5-6=281414
budget: 0
---

# Task 20270101-2242-dispatch-e3481f1a

## Task

> Replace type and corner values in the stylesheet with the `:root` variables they already equal. Nothing on the page may look different.
>
> Background: `docs/salon/styles/visual.md` says a rule names a variable and writes no value of its own. `tests/Salon.UI.Tests/StyleVariableTests.cs` holds this; `tests/Salon.UI.Tests/older-styles.txt` lists the older declarations that still break it (818 lines when this was written). This is a part of step V4 of `docs/salon/plans/styles_plan.md`.
>
> Change only `src/Salon.UI/wwwroot/salon.css` and `tests/Salon.UI.Tests/older-styles.txt`.
>
> For the declarations on the list, replace a value that exactly equals a variable (check each in `:root` first); about 194 by a text search:
> - font-size: 1.45rem --size-title, 1.05rem --size-heading, 1rem --size-body, 0.85rem --size-small, 0.8rem --size-label, 0.72rem --size-caption, 0.87em --size-inline
> - font-weight: 400 --weight-plain, 600 --weight-strong, 700 --weight-heavy
> - line-height: 1.45 --leading, 1.25 --leading-tight, 1 --leading-none
> - letter-spacing: 0.05em --tracking-caps, only where the text is uppercase
> - border-radius and single corners: 4px --corner-mark, 6px --corner-control, 10px --corner-panel, 999px --corner-pill; a value of several parts only when every part is one of these or 0
>
> Then delete exactly the mended lines from the list, and add none.
>
> Leave alone: values only near a variable (such as 0.06em or 0.9rem) and `border-radius: 50%`, which are for later tasks; padding, margin, gap, colours, shadows and every other property; the variables themselves; and the order, selectors, comments and layout of the file, because other work has it open.
>
> Done when no type or corner declaration on the list exactly equals a variable, apart from letter-spacing on text that is not uppercase; the tests of `tests/Salon.UI.Tests` pass; and the summary gives the list's line count before and after, and any exact match left and why. If you can look at the page, check that a few scenes in light and dark look the same; if you cannot, say so in the summary.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The type and corner values in `salon.css` that exactly equalled a `:root` variable now use the variable. `older-styles.txt` went from **818 lines to 622**, with 196 mended lines deleted and none added.  **Exact matches left:** none for type or corners on the list. All the `0.05em` letter spacing was on uppercase text, so it was replaced too.  **Left for later tasks:** values that are only near a variable stay as they were, including `code, pre { font-size: 0.87rem }` (the variable is `0.87em`, a different unit). So do the `50%` radii.  **Tests:** the UI tests ran without the slow, process, live and flaky tiers, with 5297 passing and 1 failing. The failure was my mistake: I had removed `th { font-size: 0.75rem }` from the list, although that value wasn't mended. I put the line back and reran `StyleVariableTests`, which passed 4 of 4; I did not rerun the rest. The build passed.  **Appearance:** I looked at the plane and the task list in light and dark, and nothing looked broken. I took no pictures before the change, so I haven't compared before and after. | 281414 | c6d14eeb |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: No before-and-after pictures of the page   Neither the author nor I have a picture of the page from before the change (commit 3cdbaf843ea7), so sameness rests on reading, not on a comparison. By reading: each replaced value in the diff equals the variable put in its place, and no type or corner variable is given a second value, in the dark :root or anywhere else in src. To confirm by eye, serve the scenes `plans` and `actions` with `serve --mock` from 3cdbaf843ea7 and from this branch, in light and dark. Expect no difference but the build's commit in the top bar. - follow-up: styles_plan.md still says 818 older declarations   Step V4 in docs/salon/plans/styles_plan.md, line 198, says "Left: the 818 older declarations". The list now holds 622. The file was outside what this task might change, so whoever next edits the plan should correct the figure. | 235670 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `DF5324D104E7C1F4`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 14,094 tests passed

## Tool calls

- implement attempt 1: `read_file` 25, `search_files` 11, `delete` 1, `test` 3, `build` 1, `look` 2, 2 refused
- review attempt 1: `read_file` 16, `search_files` 6, `build` 1, `test` 1, `look` 4

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `edit_file` refused once: "This path is outside where the step may write, or protected."
- refused: implement attempt 1: `search_files` refused once: "Give 1 to 16 queries."
- waited: 11 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: No before-and-after pictures of the page   Neither the author nor I have a picture of the page from before the change (commit 3cdbaf843ea7), so sameness rests on reading, not on a comparison. By reading: each replaced value in the diff equals the variable put in its place, and no type or corner variable is given a second value, in the dark :root or anywhere else in src. To confirm by eye, serve the scenes `plans` and `actions` with `serve --mock` from 3cdbaf843ea7 and from this branch, in light and dark. Expect no difference but the build's commit in the top bar. - follow-up: styles_plan.md still says 818 older declarations   Step V4 in docs/salon/plans/styles_plan.md, line 198, says "Left: the 818 older declarations". The list now holds 622. The file was outside what this task might change, so whoever next edits the plan should correct the figure."

## Files reported changed

- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/older-styles.txt`
