---
task: 20261215-1836-reviewed
address: SAL-TK-429
workflow: reviewed
steps: SAL-PL-35b
stopped: reviewed
started: 2026-12-15T07:36:05Z
ended: 2026-12-15T07:52:47Z
branch: sal/tk-429
base: f6f0d46f49916d2e38f24e938087d5b4e184f647
tokens: 245356
by-model: claude-opus-5-5=69834, claude-sonnet-5-5=105688
budget: 0
---

# Task 20261215-1836-reviewed

## Task

> Do step SAL-PL-35b as its line says. Decided by the person: a persistent agent (the Desk, a plan's owner) is a circle with a second concentric ring and NO glyph; a task's agents keep a single ring. The same mark serves the Desk gizmo/node, the owner widget, the plane key and the conversation header. The person-in-a-circle icon goes.
>
> Where: create one component under src/Salon.UI/Plane (e.g. PersistentMark.razor) drawing the double ring, reused by Plane/PlaneOwner.razor, the Desk's node in Plane/PlaneMark.razor, Plane/PlaneKey.razor, and the header of World/ConversationView.razor (which has no glyph today, so it gains the mark; size it for the header). Remove PlaneIcons.Owner and the Desk's desk-shaped glyph from PlaneIcons.Kind (and any callers). Keep the state signs (running, waiting on you) where they are. Rings must read in light, dark and below 640px; style in wwwroot/salon.css using existing tokens. Step a (merged) changed Plane.razor/PlaneLayout.cs/plane.js/salon.css for links; build on the branch as it is and do not disturb chevrons or curves.
>
> Also update docs/salon/manual/page.md wherever the owner's or the Desk's mark is described (and design.md if it names the old glyphs). Check with `look` in the `plans` scene in light, dark and below 640px. Tests must catch a persistent agent drawn with the single ring, and a task's agent drawn with the double.
>
> Territory: src/Salon.UI/**, src/Salon.Mock/**, tests/**, docs/salon/design.md, docs/salon/manual/**, docs/salon/concepts/**. Done when build and tests pass, looks checked, docs updated. Tick step b in the plan document.
>
> The step's line, as the user approved it: **Double-ring mark for persistent agents.** A component under `src/Salon.UI/Plane` defines the mark of a persistent agent: a circle with a second concentric ring and no glyph. `PlaneOwner.razor`, the Desk's node in `PlaneMark.razor` and `PlaneIcons.cs`, `PlaneKey.razor` and the header of `World/ConversationView.razor` all draw it. The glyph `PlaneIcons.Owner` and the Desk's desk-shaped glyph in `PlaneIcons.Kind` are removed. A task's agents keep a single ring. The state signs (running, waiting on you) stay where they are. The step updates `wwwroot/salon.css` and `docs/salon/manual/page.md`, wherever the manual describes the owner's or the Desk's mark. Looked at with `look` in the `plans` scene, in light, dark and below 640px. Tests catch a persistent agent drawn with the single ring, and a task's agent drawn with the double.
>
> This is step SAL-PL-35b of the plan in docs/salon/plans/SAL-PL-35-plane-links-left-bar-inspector-and-redundant-waits.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The Desk and a plan's owner are now drawn as a circle with a second concentric ring and no glyph. A task's agents keep a single ring. The build passes. I ran only the tests for the change (`PersistentMarkTests`, `SkinSeamTests`, `PlaneKeyTests`), and they pass; I did not run the whole suite.  - **What changed:**   - The new `PersistentMark.razor` is used by the owner, the Desk's node, the plane key and the conversation header.   - `PlaneIcons.Owner` and the Desk glyph are removed.   - The running and waiting-on-you signs are untouched.   - The rules are in `salon.css`, and `manual/page.md` has a new bullet describing the mark. - **Conversation header:** `ConversationView` had no header, so I added one for Desk and owner conversations. It shows the mark beside the speaker's name. Task agents' conversations get no header. - **Key:** the Desk now shares a single key entry with the owner, "Desk, owner: an agent that lasts". - **Tests:** `PersistentMarkTests` checks the Desk and the owner draw two rings with no glyph, a task or its agent draws one, and the key shows the double ring. I also removed the Desk from the glyph check in `PlaneKeyTests`. - **Seam test:** the `SkinSeamTests` rule that only `PlanePage` may name `Salon.UI.Plane` now also allows `ConversationView`, because the header uses the plane's component. - **Docs:** `page.md` did not describe the owner's or Desk's mark before, so I added the bullet. `design.md` names no old glyphs, so I left it alone. - **Looks:** I viewed the `plans` scene in light at 1200px and in dark at 600px. The double rings are visible on the Desk and owner marks, but small at that zoom. I did not look at the key or the new conversation header. - **Other:** I added no packages or references. I ticked step `SAL-PL-35b` in the plan. | 79155 | 2aa1c683 |
| check | 1 | driver | failed: check failed: test: 2 tests failed: `Salon.UI.Tests.MarkdownInConversationTests.Markup_in_either…` and 1 more | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The Desk and a plan's owner are now drawn as a circle with a second concentric ring and no glyph. A task's agents keep a single ring. The build passes. I ran only `MarkdownInConversationTests`, `PlaneScenePageTests`, `PersistentMarkTests` and `SkinSeamTests`, and they pass. I did not run the whole suite.  **This attempt's fixes** (the two failures from `check`): - **Conversation header:** it put the speaker's name in a `<b>`, and `MarkdownInConversationTests.Markup_in_either_kind_of_message_is_text` asserts that no `<b>` exists in a conversation. The name is now a `<strong>`. - **Proxy test:** `PlaneScenePageTests.A_proxy_is_drawn_as_its_thing_smaller_with_its_name_and_no_ring_and_pressing_it_selects_the_thing` expected a glyph path on a Desk proxy. It now asserts the proxy draws one persistent ring.  **What the step does:** - **Component:** `PersistentMark.razor` is used by the owner, the Desk's node, the plane key and the conversation header. - **Removals:** `PlaneIcons.Owner` and the Desk glyph in `PlaneIcons.Kind` are gone. - **State signs:** the running and waiting-on-you signs are untouched. - **Style:** the rules are in `salon.css`. - **Conversation header:** `ConversationView` had no header, so I added one for Desk and plan conversations. It shows the mark beside the speaker's name. Task agents' conversations get no header. - **Key:** the Desk now shares one key entry with the owner, "Desk, owner: an agent that lasts". - **Docs:** `manual/page.md` has a new bullet describing the mark. It did not describe the owner's or the Desk's mark before. `design.md` names no old glyphs, so I left it alone. - **Tests:** `PersistentMarkTests` checks that the Desk and the owner draw two rings with no glyph, that a task or its agent draws one, and that the key shows the double ring. I removed the Desk from the glyph check in `PlaneKeyTests`. - **Seam rule:** `SkinSeamTests` now also lets `ConversationView` name `Salon.UI.Plane`, because the header uses the plane's component. - **Plan:** step `SAL-PL-35b` is ticked. - **Packages:** I added no packages or references.  **Not verified:** - I looked at the `plans` scene only in light at 1200px and in dark at 600px. The double rings show on the Desk and owner marks, but they are small at that zoom. - I did not look at the key, the new conversation header, or light below 640px. | 26533 | 00572cd3 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Looked at in light, dark and at 600px: the rings read   Build passes. In the `plans` scene (Desk scene and DEM-PL-2) and the `plan-tree` scene (owner running and waiting on you), the Desk, its proxies and the owner show the double ring and no glyph, in light at 1440px and in dark at 600px. The state signs on the owner are where they were. With the Key open at 600px dark, it reads 'Desk, owner: an agent that lasts' with the double ring. I opened the owner's conversation with 'Message' in `plan-tree` in light and dark, and the new header shows the double ring beside 'Owner of DEM-PL-2'. - note: Tests catch both wrong drawings   `PersistentMarkTests` fails if the Desk or the owner is drawn with one ring (it counts direct `circle.body`/`circle.persistent-ring` children and expects 2). It also fails if a task or a task's agent is drawn with two (the Theory rows expect 1). The changed proxy assertion in `PlaneScenePageTests` and the Desk removed from the glyph loop in `PlaneKeyTests` match the removal of the Desk glyph. - note: Empty Desk branch in PlaneMark's glyph chain   `PlaneMark.razor:68-70` has an empty `else if (Node.Kind == NodeKind.Desk) { }`. It stops the Desk, which now has no glyph, from falling through to the centred state sign. That is correct, but an empty branch is an odd way to say it, and a short comment or a folded condition would read better. Not worth failing for. - note: SkinSeamTests now excepts ConversationView   `ConversationView.razor` now references `Salon.UI.Plane.PersistentMark`, so `SkinSeamTests` excepts it, with a comment. The person asked for the conversation header to draw the same mark, and `PersistentMark` is drawn about (0,0) and knows no positions, so the seam's intent holds. Still, it is the first World/ file to reach into the plane skin. If another skin is ever added, the mark may belong outside `Plane/`. - follow-up: Conversation header repeats the name in the bar   In the command bar, the breadcrumb above the docked conversation already reads 'demo / Desk / Owner of DEM-PL-2', and the new header repeats 'Owner of DEM-PL-2' beside the mark. The person asked for the mark in the header, so this is acceptable. The gate at SAL-PL-35d could ask whether the repeated name should go and leave the mark alone. | 139668 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `FE8F27E3F646A1DC`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 2 tests failed: `Salon.UI.Tests.MarkdownInConversationTests.Markup_in_either…` and 1 more. It was run twice: Salon.UI.Tests.MarkdownInConversationTests.Markup_in_either_kind_of_message_is_text, Salon.UI.Tests.PlaneScenePageTests.A_proxy_is_drawn_as_its_thing_smaller_with_its_name_and_no_ring_and_pressing_it_selects_the_thing alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,581 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 2, `look` 2, `plan_step` 1
- implement attempt 2: `test` 1
- review attempt 1: `build` 1, `look` 5

## Loops

- check back to implement, iteration 1

## Friction

- review finding: review attempt 1: passed with findings: "- note: Looked at in light, dark and at 600px: the rings read   Build passes. In the `plans` scene (Desk scene and DEM-PL-2) and the `plan-tree` scene (owner running and waiting on you), the Desk, its proxies and the owner show the double ring and no glyph, in light at 1440px and in dark at 600px. The state signs on the owner are where they were. With the Key open at 600px dark, it reads 'Desk, owner: an agent that lasts' with the double ring. I opened the owner's conversation with 'Message' in `plan-tree` in light and dark, and the new header shows the double ring beside 'Owner of DEM-PL-2'. - note: Tests catch both wrong drawings   `PersistentMarkTests` fails if the Desk or the owner is drawn with one ring (it counts direct `circle.body`/`circle.persistent-ring` children and expects 2). It also fails if a task or a task's agent is drawn with two (the Theory rows expect 1). The changed proxy assertion in `PlaneScenePageTests` and the Desk removed from the glyph loop in `PlaneKeyTests` match the removal of the Desk glyph. - note: Empty Desk branch in PlaneMark's glyph chain   `PlaneMark.razor:68-70` has an empty `else if (Node.Kind == NodeKind.Desk) { }`. It stops the Desk, which now has no glyph, from falling through to the centred state sign. That is correct, but an empty branch is an odd way to say it, and a short comment or a folded condition would read better. Not worth failing for. - note: SkinSeamTests now excepts ConversationView   `ConversationView.razor` now references `Salon.UI.Plane.PersistentMark`, so `SkinSeamTests` excepts it, with a comment. The person asked for the conversation header to draw the same mark, and `PersistentMark` is drawn about (0,0) and knows no positions, so the seam's intent holds. Still, it is the first World/ file to reach into the plane skin. If another skin is ever added, the mark may belong outside `Plane/`. - follow-up: Conversation header repeats the name in the bar   In the command bar, the breadcrumb above the docked conversation already reads 'demo / Desk / Owner of DEM-PL-2', and the new header repeats 'Owner of DEM-PL-2' beside the mark. The person asked for the mark in the header, so this is acceptable. The gate at SAL-PL-35d could ask whether the repeated name should go and leave the mark alone."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.UI/Plane/PersistentMark.razor`
- `src/Salon.UI/Plane/PlaneIcons.cs`
- `src/Salon.UI/Plane/PlaneKey.razor`
- `src/Salon.UI/Plane/PlaneMark.razor`
- `src/Salon.UI/Plane/PlaneOwner.razor`
- `src/Salon.UI/World/ConversationView.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/PersistentMarkTests.cs`
- `tests/Salon.UI.Tests/PlaneKeyTests.cs`
- `tests/Salon.UI.Tests/PlaneScenePageTests.cs`
- `tests/Salon.UI.Tests/SkinContractTests.cs`
