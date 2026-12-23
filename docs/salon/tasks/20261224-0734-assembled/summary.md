---
task: 20261224-0734-assembled
address: SAL-TK-786
workflow: assembled
stopped: gate
started: 2026-12-23T20:34:04Z
ended: 2026-12-23T20:55:02Z
branch: sal/tk-786
base: ff4a2d8b97dd2c2eb9b3d50be8c1841b646d8191
tokens: 221084
by-model: claude-opus-5-5=64741, claude-sonnet-5-5=91602
budget: 0
---

# Task 20261224-0734-assembled

## Task

> A task's agent chooses an emoji to stand for the task (`TaskNamed.Icon`, src/Salon.Core/Events.cs about line 293; the `name_task` tool, src/Salon.Core/TaskNames.cs), and the page shows it before the task's name. Plans have no icon. Let a plan choose one the same way, from its planner, and show it wherever a plan's title is shown.
>
> What is wanted:
> - The plan document gains an optional line of its own, outside any step, such as `Icon: 🧭`, beside the `Territory:` and `Display title:` lines. `Plans.Read` in src/Salon.Core/Plans.cs (the `Asked` local function, about line 500, reads `Territory:` and `Display title:`) reads it onto `PlanDocument`. A second `Icon:` line, or one that is not a single emoji, is a plan problem, as a second display title is (`PlanProblemCode.BadAsking`, about line 516).
> - The planner is told to choose one: src/Salon.Core/Texts/plan.md, beside the `Display title:` bullet at line 12. Say what the icon is for, in the same plain style as the lines around it. Read src/Salon.Core/Texts/review-plan.md and add a line only if it checks the display title.
> - The plan's node in src/Salon.Core/WorldView.cs gets the icon in `Icon` (line 79, today set only for tasks, about line 749). The page already draws `Node.Icon` where it is set (src/Salon.UI/Plane/PlaneMark.razor about line 75, src/Salon.UI/Format.cs `Title` line 18, src/Salon.UI/World/WorldColumn.razor about line 129). Check that each place a plan's title is shown takes it, and that a plan with no icon looks as it does today.
> - docs/salon/concepts/SAL-CN-7-plan.md, where the `Display title:` line is described (line 26), describes the `Icon:` line too.
>
> Tests: copy the tests of the `Display title:` line (search tests/ for `DisplayTitle`) for the parse and its problems. Add a test that a plan node carries the document's icon, next to the existing WorldView tests of plan nodes.
>
> Done when: a plan whose document has an `Icon:` line shows it before its title on the plane and in the lists, the planner is told to choose one, SAL-CN-7 describes it, and the build and tests pass.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A plan can now have an optional `Icon:` line, and the plane and the lists show it before the plan's title. The build passes. I ran `PlanViewTests`, `PlanTerritoryTests` and `TextRulesTests`, and they pass. I did not run the full suite. I did not look at the page, and no mock scene sets a plan icon.  - **Parse:** `Plans.Read` reads the `Icon:` line onto `PlanDocument.Icon`. A second `Icon:` line, or a value that is not one emoji, is a `BadAsking` plan problem. I made `TaskNames.IsOneEmoji` public so the plan check judges an emoji the same way `name_task` does. A line inside a fence is ignored, as for the other asking lines. - **Node:** `PlanView.Icon` carries it from the document, and `WorldView` sets `Icon` on the plan's node. - **Planner text:** `plan.md` has a new bullet after `Display title:`. It says the icon stands for the plan, the page shows it before the title, and the planner should pick one no other plan of the repository uses. I left `review-plan.md` alone, because it checks the display title but nothing about an icon. - **Page, three changes:**   - The plane's label for a plan, in `Plane.razor`, now puts the icon before the cut label.   - The plane's bound name for a plan now uses `Format.Title`.   - The Desk's "Active plans" list in `WorldColumn.razor` now uses `Format.Title`. - **Already showing it:** the outline uses `Format.Title`, and the selected plan's heading in `WorldColumn.razor` already put the icon first. - **No icon:** a plan with no icon draws as before, since each place adds nothing when `Icon` is empty. - **Plane mark:** a plan's mark keeps its glyph, because the mark only draws `Node.Icon` where no glyph is set. - **Concept:** `SAL-CN-7-plan.md` describes the `Icon:` line and its problems. - **Tests:** three new rows in `PlanTerritoryTests` for a second line, a word, and two emoji. One new theory in `PlanViewTests` checks that the plan node carries the document's icon, or none when the line is absent or fenced.  I did not look at the breadcrumb (`Crumb` in `WorldColumn.razor`), which still shows a plan's label without the icon. I added no packages or project references. | 65826 | 6dcc43cf |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: Plans in "Waiting on you" are listed without icon   src/Salon.UI/World/WorldColumn.razor:302, the repository's "Waiting on you" list, still writes `one.Label` for every kind except tasks and plan steps. Plans are listed there: the comment below it says a plan in the list may be not approved, or running. So a plan with an `Icon:` line is shown here without its icon. The task asks that every place a plan's title is shown takes the icon, including the lists. Use `Format.Title(one)` for a plan, as the "Active plans" list at line 321 now does. A plan with no icon would look as it does today. The breadcrumb (`Crumb`, line 522) also uses the bare label, but it does the same for tasks, so it can stay as it is. - to fix: SAL-CN-7: icon lines split the display title's   In docs/salon/concepts/SAL-CN-7-plan.md the new `Icon:` sentences sit between the `Display title:` sentences and the two that belong to them: "Addresses do not change with it. A second such line is refused." Those two now seem to be about the icon. The second also repeats the icon's own rule on a second line. Move the `Icon:` sentences after "A second such line is refused." so that each line's rules stay together. - unverified: Page not seen with a plan icon   No scene in src/Salon.Mock/Scenes.cs gives a plan an icon, so I did not use `look`. I checked the plane label (Plane.razor:698), the bound name (Plane.razor:571), the outline, the selected plan's heading and the "Active plans" list by reading the code only. | 76936 |  |
| implement | 2 | claude-sonnet-5-5 | passed: A plan can now have an optional `Icon:` line, and the plane and the lists show it before the plan's title. The build passes. I ran no tests this attempt. The earlier attempt ran `PlanViewTests`, `PlanTerritoryTests` and `TextRulesTests`, and they passed. I did not run the full suite.  **What is done** - **Parse:** `Plans.Read` reads the `Icon:` line onto `PlanDocument.Icon`. A second `Icon:` line, or a value that is not one emoji, is a `BadAsking` plan problem. I made `TaskNames.IsOneEmoji` public so the plan check judges an emoji the same way `name_task` does. A line inside a fence is ignored, as for the other asking lines. - **Node:** `PlanView.Icon` carries the icon from the document, and `WorldView` sets `Icon` on the plan's node. - **Planner text:** `plan.md` has a new bullet after `Display title:`. It says the icon stands for the plan and the page shows it before the title. It tells the planner to pick one that no other plan of the repository uses. I left `review-plan.md` alone, because it checks the display title but nothing about an icon. - **Page:**   - The plane's label and bound name for a plan show the icon.   - The Desk's "Active plans" list shows it.   - The "Waiting on you" list now uses `Format.Title` for plans too, which fixes the review's first finding.   - The outline and the selected plan's heading already showed it.   - A plan with no icon draws as before.   - The breadcrumb (`Crumb`) still shows a plan's label without the icon, as it does for tasks. - **Concept:** `SAL-CN-7-plan.md` describes the `Icon:` line and its problems. This attempt I moved the `Icon:` sentences after the `Display title:` rules, so each line's rules stay together. I also changed "written into that line" to "written into the `Territory:` line", because "that line" would otherwise have pointed at the icon. - **Tests:**   - `PlanTerritoryTests` has three new rows: a second `Icon:` line, a word, and two emoji.   - `PlanViewTests` has one new theory: the plan node carries the document's icon, or none when the line is absent or fenced.  **Not verified** - I did not look at the page. No scene in `src/Salon.Mock/Scenes.cs` gives a plan an icon, so `look` would show nothing new. I checked the page changes by reading the code.  I added no packages or project references. | 25776 | fb9442a3 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - follow-up: SAL-CN-7 says "shown as before"   docs/salon/concepts/SAL-CN-7-plan.md: "A plan with no icon is shown as before." A concept describes how salon behaves now, so "as before" points at history that a reader does not have. "A plan with no icon is shown by its title alone" says the same thing without that. This is wording only, so it does not block the change. - unverified: Page not seen with a plan icon   No scene in src/Salon.Mock/Scenes.cs gives a plan an icon, so `look` would not have shown one. I checked each place by reading the code. The plane label (Plane.razor:698) puts the icon before the label. The plan's mark keeps its plan glyph, because PlaneIcons.Kind returns a path for Plan, so the icon is not drawn twice. The bound name (Plane.razor:571), the outline (Outline.razor:152/184, Format.Title), the selected heading (WorldColumn.razor:129), the "Waiting on you" list (:302) and "Active plans" (:321) all show it. Format.Title falls back to the bare label, so a plan with no icon draws as it does today. | 52546 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,105 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 1 test passed. It failed, then passed unchanged: run again were Salon.Host.Tests.MachineQueueViewTests.The_running_feed_notices_a_change_by_itself alone.

## Tool calls

- implement attempt 1: `search_files` 13, `read_file` 14, `test` 1, `build` 1, 1 refused
- review attempt 1: `read_file` 8, `search_files` 3
- implement attempt 2: `read_file` 2, `search_files` 1, `build` 1
- review attempt 2: `read_file` 2, `search_files` 4, `test` 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- waited: 5 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- follow-up: SAL-CN-7 says "shown as before"   docs/salon/concepts/SAL-CN-7-plan.md: "A plan with no icon is shown as before." A concept describes how salon behaves now, so "as before" points at history that a reader does not have. "A plan with no icon is shown by its title alone" says the same thing without that. This is wording only, so it does not block the change. - unverified: Page not seen with a plan icon   No scene in src/Salon.Mock/Scenes.cs gives a plan an icon, so `look` would not have shown one. I checked each place by reading the code. The plane label (Plane.razor:698) puts the icon before the label. The plan's mark keeps its plan glyph, because PlaneIcons.Kind returns a path for Plan, so the icon is not drawn twice. The bound name (Plane.razor:571), the outline (Outline.razor:152/184, Format.Title), the selected heading (WorldColumn.razor:129), the "Waiting on you" list (:302) and "Active plans" (:321) all show it. Format.Title falls back to the bare label, so a plan with no icon draws as it does today."

## Files reported changed

- `docs/salon/concepts/SAL-CN-7-plan.md`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Core/Plans.cs`
- `src/Salon.Core/TaskNames.cs`
- `src/Salon.Core/Texts/plan.md`
- `src/Salon.Core/WorldView.cs`
- `src/Salon.UI/Plane/Plane.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `tests/Salon.Core.Tests/PlanViewTests.cs`
- `tests/Salon.Engine.Tests/PlanTerritoryTests.cs`
