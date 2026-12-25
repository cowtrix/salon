---
task: 20261225-2336-light
address: SAL-TK-896
workflow: light
stopped: gate
started: 2026-12-25T12:36:29Z
ended: 2026-12-25T12:43:02Z
branch: sal/tk-896
base: 5962f486453ddd84fc447f3f2ffd469c8e11c3cd
tokens: 58245
by-model: claude-haiku-5-5=41546, claude-sonnet-5-6=56167
budget: 0
---

# Task 20261225-2336-light

## Task

> On salon's page opened on a phone, the icons of tasks do not show. On the user's Windows machine they do. The cause below was found by reading the stylesheet; it was not reproduced on a phone.
>
> An icon that an agent chose for a task or a plan is one emoji. On the plane it is drawn as SVG text with the class `icon`. The stylesheet has a general rule `.icon`, meant for the line icons of `Icon.razor` (an `<svg class="icon">`), which sets `fill: none; stroke: currentColor; stroke-width: 2`. That rule also reaches the plane's emoji text, and the plane's own rule `.mark .icon` does not set fill or stroke back. So the emoji is text with no fill. The likely explanation is that the browser on the machine draws a colour emoji all the same and the phone's browser does not.
>
> Start here:
> - `src/Salon.UI/wwwroot/salon.css`: the rule `.icon` near the top (fill and stroke), and the rule `.mark .icon` in the plane's part, which sets only `dominant-baseline`, `pointer-events` and `text-anchor`. `.mark .letter`, in the same part, is the pattern for text on a mark: it sets `fill: var(--text)`.
> - `src/Salon.UI/Plane/PlaneMark.razor`: `<PlaneText Class="icon" ...>` draws the emoji. To read only.
> - `src/Salon.UI/Components/Icon.razor`: the line icons, which must look as they do now. To read only.
> - `tests/Salon.UI.Tests/LayerTests.cs`: its helpers `Body(selector)` and `Declared(block, name)` read what a rule of salon.css declares. Copy the way of `A_surface_paints_the_colour_of_its_layer`.
>
> What is wanted:
> 1. First write a test in `LayerTests` that the rule `.mark .icon` declares `fill` as `var(--text)` and `stroke` as `none`, and see it fail. A line in the test says why: the general `.icon` rule leaves text with no fill, and some browsers then draw no emoji.
> 2. Then add `fill: var(--text)` and `stroke: none` to the rule `.mark .icon`. Change no other rule.
>
> Done when the new test failed before the change and passes after it, and the other tests of `Salon.UI.Tests` pass unchanged. If you can look at the plane as drawn, say in your account whether the emoji of a task and of a plan still show. Say plainly that no phone was tried: the user will do that after the merge.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-haiku-5-5 | passed: I added the test first and watched it fail, then made the CSS change and watched it pass. The plane's emoji rule now sets its own fill and stroke. No phone was tried, so the phone fix is unverified.  **What I changed** - `tests/Salon.UI.Tests/LayerTests.cs`: a new `Fact`, `A_plane_icon_is_filled_with_the_text_colour_and_not_stroked`. It checks that `.mark .icon` declares `fill: var(--text)` and `stroke: none`. A comment says why: the general `.icon` rule leaves text with no fill, and some browsers then draw no emoji. - `src/Salon.UI/wwwroot/salon.css`, the rule `.mark .icon` (line 1290): added `fill: var(--text)` and `stroke: none`. Nothing else in the stylesheet changed.  **Verification** - Before the CSS change, the new test failed with "fill is not declared exactly once", which is the expected failure. - After the change, all 29 tests in `LayerTests` pass. - `build` passes. - I also ran `IconTests`, `PlaneMarkTests`, `PersistentMarkTests`, `SkinContractTests`, `PlaneTests`, `PlaneSceneTests` and `AddressBadgeTests`. Across the three projects, Salon.Core 6, Salon.UI 215 and Salon.Engine 9 tests passed. I did not run all of `Salon.UI.Tests` by name, so the full set is left to the workflow's `check` step. - I did not look at the plane as drawn. The emoji for tasks and plans on desktop should be unaffected, since the change only adds a fill colour and removes a stroke from text. I have not seen that in a picture.  **Not verified** - No phone or mobile browser was used. Please check on a phone after the merge. | 2078 | 9d570edf |
| check | 1 | driver | passed: checks passed | 0 |  |
| confirm | 1 | claude-sonnet-5-6 (high) | passed: - unverified: No phone or mobile browser was tried   Whether the emoji of tasks and plans now shows on the phone is unknown. The cause was read from the stylesheet and not reproduced. Try the plane on the phone after the merge. If the icons are still missing, the cause lies elsewhere. On desktop I looked at the scenes `plans` and `busy-desk`: the task emoji (🗑, 👋, 📅) and the plan emoji (🔁) are drawn in colour with the change in place. | 56167 |  |

## Texts that judged

- confirm attempt 1: role `633ED7594A27B64A`, templates `25E93DB08A4A5C33`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,002 tests passed

## Tool calls

- implement attempt 1: `read_file` 2, `search_files` 1, `test` 4, `build` 1, `list_files` 1
- confirm attempt 1: `read_file` 7, `search_files` 11, `build` 1, `test` 1, `look` 3, 1 refused

## Friction

- refused: confirm attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: confirm attempt 1: passed with findings: "- unverified: No phone or mobile browser was tried   Whether the emoji of tasks and plans now shows on the phone is unknown. The cause was read from the stylesheet and not reproduced. Try the plane on the phone after the merge. If the icons are still missing, the cause lies elsewhere. On desktop I looked at the scenes `plans` and `busy-desk`: the task emoji (🗑, 👋, 📅) and the plan emoji (🔁) are drawn in colour with the change in place."

## Files reported changed

- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/LayerTests.cs`
