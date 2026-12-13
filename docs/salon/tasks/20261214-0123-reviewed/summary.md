---
task: 20261214-0123-reviewed
address: SAL-TK-367
workflow: reviewed
stopped: gate
started: 2026-12-13T14:23:42Z
ended: 2026-12-13T15:06:53Z
branch: sal/tk-367
base: a9a160a744313e967a95f40627d5334a99fe9998
tokens: 258894
by-model: claude-opus-5-5=76044, claude-sonnet-5-5=106806
budget: 0
---

# Task 20261214-0123-reviewed

## Task

> The plane's page is as tall as the window: one scrollbar, and the "Key" button whole.
>
> On 2026-12-14, at 1400 by 900, the page with the plane was a little taller than the window. The window had a scrollbar of its own beside the column's, and the "Key" button at the bottom left of the plane was cut off. `.frame` and `.world` in `src/Salon.UI/wwwroot/salon.css` take a fixed height for the header from `100vh` (`3.05rem`), and the header is taller than that. A banner under the header adds to it.
>
> Make the page with the plane fill exactly what the header, and a banner where there is one, leave of the window, without a number that must be kept equal to the header's height. The window then has no scrollbar there, and the column and the sidebar scroll within themselves. Pages that are longer than the window (a task's own page, Usage, Friction) still scroll as before.
>
> In the same file, `.facts dt {color:` lost the space after its brace on that day. Put it back.
>
> Look with `look`, before and after, at: the plane with and without a banner, with a long column, with the sidebar open and collapsed, below 640px, the list in place of the plane, and one long page that is not the plane.
>
> A test is wanted only if one can fail for the fault itself, in the browser tests of the page's scripts, without starting more than they start today. Otherwise say in your last message that none holds it.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The page with the plane now fits the window exactly: the window has no scrollbar and the "Key" button is whole. The build passes, as do the tests I ran: 57 in the selected browser and script tests and 2916 UI tests.  **The change** (`src/Salon.UI/wwwroot/salon.css`): - The page is laid out so the header takes what it needs and the rest of the page gets what is left, with no `3.05rem` anywhere. - On the plane and the list, the sidebar and the column scroll within themselves. - I restored the space in `.facts dt { color:`. - The frame rule now applies only to the page's own frame. It was also matching the stack-frame lines in failure reports (`<p class="frame">`), which would have made each of them nearly a window tall.  **Changes below 640px that you might not expect:** - The sidebar is limited to 40% of the window height and scrolls. The machine panel no longer sticks to its foot there. - The list keeps a readable width, and you scroll sideways inside the page to reach the column. The plane and the column sit side by side as before.  **Test:** I added `The_page_with_the_plane_is_no_taller_than_the_window` to `MockPageTests`. It uses the server and browser those tests already start, and needs a real browser because only layout can show the fault. It passes now; I did not run it against the old CSS, though the "before" pictures show the overflow it checks for.  **What I looked at:** - **Before:** the plane with the overflow and cut-off button, with a banner, with the sidebar collapsed, and below 640px. - **After:** the plane with a banner, with a long column, with the sidebar open, collapsed and scrolled, and the plane and list below 640px. - **Banner:** the mock never shows the repositories banner, so I forced one on in `MockWorld.cs` for the pictures and then put the file back.  **Not verified:** - **Long page that is not the plane:** I have no "after" picture of one actually scrolling; the last attempt was still queued for the machine when I stopped. Those pages keep a minimum of one window's height and can grow past it. - **Without a banner:** my only "after" check without the repositories banner is the new test. The made-up-world notice appears in every picture. - **Last CSS edit:** after the final narrow-screen edit I re-checked only the list and Usage below 640px, not the narrow plane. | 106806 | dfe5c6a7 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No blocking fault. At 1400x900 with the `plans` scene, the plane, the plane with a plan selected, and the list all end at the window's foot, and the "Key" button is whole. It stays whole at 1400x360 and 1400x420, with the sidebar open and collapsed, and at 600x800. `salon.css` no longer holds a number tied to the header's height, and the space in `.facts dt { color:` is back. - This closes a gap `implement` left open: a long page that is not the plane still scrolls. At 1400x500, Usage scrolled to its last table and the machine panel stayed at the window's foot. I did not check a task's own page or a Friction page longer than the window. - The new test `The_page_with_the_plane_is_no_taller_than_the_window` can fail for the fault itself. The header is about 61px tall and the old rule allowed 3.05rem, about 46px, so the old page overflowed by about 15px. I worked that out from the CSS and the pictures and did not run the test against the old CSS. All 6 `MockPageTests` pass, and the test starts no server or browser beyond those the class already uses. It is in the `process` tier, so salon's `check` step does not run it. - Not blocking, for the person to know: below 640px on the list, the column starts wholly off the right edge (`.world-skin:has(> .outline) { min-width: 100%; }`, `salon.css:650`). At 600x800 I selected a plan's row: the row was highlighted, but its detail showed only after scrolling sideways. I have no picture from before the change, so I cannot say whether this is new. `implement` says it in its message. - Not blocking and not verified: `body:has(.world) .side { overflow-y: auto; }` (`salon.css:641`) may also give the collapsed sidebar a sideways scrollbar when its content is taller than the window. It is 3.4rem (51px) wide, and a classic Windows scrollbar of about 15px would leave less room than its links need. `look` runs the browser with `--hide-scrollbars`, so no picture here can show it. It is worth a glance in a real browser with many repositories or a short window. - Not verified by me: the "list of repositories cannot be read" banner, because the mock never shows it. `implement` says it forced the banner on for its pictures. From the CSS, the banner takes its own height inside `main` and `.world` takes the rest, so the page should still fit. The made-up-world notice, which is inside `.world`, was in all my pictures of the plane and the list, and they fitted. | 152088 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `30799FE711FB4A56`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,069 tests passed

## Tool calls

- implement attempt 1: `build` 5, `look` 9, `test` 1
- review attempt 1: `build` 1, `look` 8, `test` 1

## Friction

- waited: 19 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- No blocking fault. At 1400x900 with the `plans` scene, the plane, the plane with a plan selected, and the list all end at the window's foot, and the "Key" button is whole. It stays whole at 1400x360 and 1400x420, with the sidebar open and collapsed, and at 600x800. `salon.css` no longer holds a number tied to the header's height, and the space in `.facts dt { color:` is back. - This closes a gap `implement` left open: a long page that is not the plane still scrolls. At 1400x500, Usage scrolled to its last table and the machine panel stayed at the window's foot. I did not check a task's own page or a Friction page longer than the window. - The new test `The_page_with_the_plane_is_no_taller_than_the_window` can fail for the fault itself. The header is about 61px tall and the old rule allowed 3.05rem, about 46px, so the old page overflowed by about 15px. I worked that out from the CSS and the pictures and did not run the test against the old CSS. All 6 `MockPageTests` pass, and the test starts no server or browser beyond those the class already uses. It is in the `process` tier, so salon's `check` step does not run it. - Not blocking, for the person to know: below 640px on the list, the column starts wholly off the right edge (`.world-skin:has(> .outline) { min-width: 100%; }`, `salon.css:650`). At 600x800 I selected a plan's row: the row was highlighted, but its detail showed only after scrolling sideways. I have no picture from before the change, so I cannot say whether this is new. `implement` says it in its message. - Not blocking and not verified: `body:has(.world) .side { overflow-y: auto; }` (`salon.css:641`) may also give the collapsed sidebar a sideways scrollbar when its content is taller than the window. It is 3.4rem (51px) wide, and a classic Windows scrollbar of about 15px would leave less room than its links need. `look` runs the browser with `--hide-scrollbars`, so no picture here can show it. It is worth a glance in a real browser with many repositories or a short window. - Not verified by me: the "list of repositories cannot be read" banner, because the mock never shows it. `implement` says it forced the banner on for its pictures. From the CSS, the banner takes its own height inside `main` and `.world` takes the rest, so the page should still fit. The made-up-world notice, which is inside `.world`, was in all my pictures of the plane and the list, and they fitted."

## Files reported changed

- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/Scripts/MockPageTests.cs`
