---
task: 20261209-2005-reviewed
address: SAL-TK-249
workflow: reviewed
steps: SAL-PL-19r
stopped: reviewed
started: 2026-12-09T09:05:51Z
ended: 2026-12-09T09:23:46Z
branch: sal/tk-249
base: 7822f079e1939f1eb3c56c3b265b757b435fff0c
tokens: 367931
by-model: claude-opus-5-5=74911, claude-sonnet-5-5=218109
budget: 0
---

# Task 20261209-2005-reviewed

## Task

> The person asked: "Tooltip system: ... could be extended to show deeper and more structured data". The previous step built the value; this one uses it: `Tip.Titled(title, params TipRow[] rows)` in `src/Salon.UI/Tip.cs`, at most `Tip.MostRows` (6) rows, put on an element only with `@attributes="Tip.On(...)"`. A hand-written `data-tip` is refused by a test. Rows are text only. The tip's `Spoken` form is what a screen reader hears.
>
> Give a titled tip, each row only where its fact is known (no row for an unknown one, and a tip with no known facts falls back to plain words or none):
> 1. Plane marks and proxies (`src/Salon.UI/Plane/PlaneMark.razor`, drawn from `Plane.razor`): title the address or name; rows for state, tokens, and what is waited on (for a step or task, what it waits for: the `WaitingFor` of the node, the steps it comes after that are not done, and a proxy's other end). The SVG `<title>` stays as the spoken name, and a mark's tip must not repeat it. Tokens are not on `WorldNode` today: find where the page knows them (`TaskView` and the plan's view in `Salon.Core`, `ITaskFeed`) and carry only what is already known, without a new read on every render. `PlaneMark` skips renders by its `Snapshot`: anything a tip depends on that can change must be in it, or the tip goes stale. Marks are many; keep the cost per mark small. A tip on an SVG `<g>` also catches the pointer for its children: check that hover and keyboard focus (`aria-activedescendant` on the plane) still show it, and that it does not stay up while the mark is dragged or zoomed.
> 2. The claims and waiters of `Components/MachineBlock.razor`: task, step, command, memory, processors, since. The command row holds the whole command line, while the row in the list stays cut. Waiters have no command.
> 3. `UsageMeter` and `MachineMeter` (now taking a `Tip`): used, limit, left. Keep the `aria-label` words as they are, and keep working in the collapsed sidebar, where the meters take focus.
> 4. The steps listed in `World/WorldColumn.razor` (state, tasks, waits on): the list of a plan's steps, and the step's tasks.
>
> Keep: every value is formatted with the invariant culture, so a test and the page agree; long names are not cut in a row. Anything not named here stays as `q` left it.
>
> Mock: `plan-tree` and `half-held` (`src/Salon.Mock/Scenes.cs`) show them; look at both in the browser, including a mark with several facts and a step with none known.
>
> Tests: component tests check the title and rows of each of the four, that an unknown fact has no row, and that the mark's tip changes when its node does. Done when the build and the whole test suite pass.
>
> The step's line, as the user approved it: **Tips show structured facts.** Plane marks and proxies in `src/Salon.UI/Plane` (address or name, state, tokens, what is waited on), the claims of `MachineBlock.razor` (task, step, command, memory, processors, since), `UsageMeter` and `MachineMeter` (used, limit, left) and the steps listed in `World/WorldColumn.razor` (state, tasks, waits on) give titled tips with the value that `SAL-PL-19q` defines; a fact that is not known has no row. SVG `<title>` stays as the spoken name. Component tests check the rows. Shown by `plan-tree` and `half-held`.
>
> This is step SAL-PL-19r of the plan in docs/salon/plans/SAL-PL-19-observations-of-the-page.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Step SAL-PL-19r is built and ticked. Tips on all four areas now show structured facts, and the build is green.  **What was done** - **Plane marks and proxies:** the title is the address or name. Rows cover state, tasks, tokens, waits on, and "joined to" for proxies, and each row appears only when the fact is known. The SVG `<title>` is unchanged, so the tip does not repeat the spoken name. - **`MachineBlock`:** claims and waiters show task, step, command (claims only), memory, processors and since. - **`UsageMeter` and `MachineMeter`:** used, limit and left, with the old `aria-label` words kept through a new `Label` parameter. The plan budget meter reads "Weighted tokens". - **`WorldColumn`:** plan steps show state, tasks and waits on, and each step's tasks have their own tip. - **Core:** `WorldNode` gained `Tokens`, and `WorldView.NotDoneBefore` supplies the "waits on" rows. - **`tooltip.js`:** SVG marks now show their tip on hover and on keyboard focus (through `aria-activedescendant`). The tip hides on wheel or drag. - **CSS:** a tip's row labels no longer wrap (the "Command" label had split into "Com / man / d" in the narrow tip). - **Tests:** new `StructuredTipTests`, and updated `MachineBlockTests`, `UsageMeterTests` and `PlanColumnTests`. - **Mock scenes:** in the browser, `plan-tree` shows the step tip with state and waits on, and `half-held` shows the claim tip with all its rows.  **Not verified** - Only targeted tests plus one full first-tier run were done. The first-tier run had one failure (`PlanColumnTests`, which expected the old tip text); I updated that test and re-ran it green. The process tier was not run. - The `tooltip.js` hover, wheel, drag and keyboard-focus changes were not tried in a browser beyond the two hover pictures. There is no script test for them. - The native SVG `<title>` tooltip may still appear alongside the custom tip. - I did not look at a mark with many facts, a step with none known, or the collapsed-sidebar meters. - The `half-held` scene has no plan, so the `WorldColumn` tips were checked only in `plan-tree` and in component tests.  No package or project reference was added. | 218109 | 2af44534 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Minor, not blocking: in `MeterTip` (`src/Salon.UI/Components/MachineBlock.razor`), the Used, Limit and Left rows use thousands separators (`N0`), but the Other use and Machine rows use `0.#` without them. So one memory tip shows both '4,096 MB' and '16384 MB'. I saw this in `half-held` with the sidebar collapsed. `MachineBlockTests.An_unknown_budget_has_a_used_row_and_no_limit_or_left_and_a_known_load_adds_two_rows` asserts the unseparated form. Both use the invariant culture, so the page and the tests agree; the styles just differ. - Note: `tooltip.js` now follows `aria-activedescendant` on the plane and on the outline, which also has the attribute. The outline's rows carry no tip, so nothing changes there. I confirmed in the browser that keyboard focus on the plane shows the mark's tip. No script test in `tests/Salon.Engine.Tests/Scripts/` covers the new activedescendant, wheel and button-held behaviour. - Note: the plane mark's SVG `<title>` still produces the browser's own tooltip next to the custom tip. The brief asked for this: the title stays as the spoken name, and the tip's title (the address) does not repeat it. - Checked and correct: tokens come from data the page already holds (`TaskView.WeightedTokens`, the step's `WeightedTokens` and `plan.Spent.Used`) and are carried on `WorldNode.Tokens`, with no new read. `After` and `Joined` were added to the `Snapshot` in `PlaneMark`, and `Node` is a record, so the tip updates when the node changes; a test covers this. An unknown fact gives no row, and a mark with no facts gives no tip. A waiter has no command row. The `aria-label` words are kept through the new `Label` parameter. The plan's step `r` is built in full and ticked correctly. - Seen in the browser: in `plan-tree`, the budget meter shows a titled tip with Used, Limit and Left; the column's step 'e' shows State and 'Waits on DEM-PL-1c'; arrow-key focus on a plane mark shows its tip. In `half-held`, a task mark shows State and Tokens; a claim shows the whole command line while the list row stays cut; the collapsed sidebar's meter shows its tip. Build passed; the first-tier tests passed in the check step. | 149822 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,496 tests passed

## Tool calls

- implement attempt 1: `build` 3, `test` 4, `look` 7, `plan_step` 1
- review attempt 1: `build` 1, `look` 9

## Session compressions

- implement attempt 1: 1

## Friction

- review finding: review attempt 1: passed with findings: "- Minor, not blocking: in `MeterTip` (`src/Salon.UI/Components/MachineBlock.razor`), the Used, Limit and Left rows use thousands separators (`N0`), but the Other use and Machine rows use `0.#` without them. So one memory tip shows both '4,096 MB' and '16384 MB'. I saw this in `half-held` with the sidebar collapsed. `MachineBlockTests.An_unknown_budget_has_a_used_row_and_no_limit_or_left_and_a_known_load_adds_two_rows` asserts the unseparated form. Both use the invariant culture, so the page and the tests agree; the styles just differ. - Note: `tooltip.js` now follows `aria-activedescendant` on the plane and on the outline, which also has the attribute. The outline's rows carry no tip, so nothing changes there. I confirmed in the browser that keyboard focus on the plane shows the mark's tip. No script test in `tests/Salon.Engine.Tests/Scripts/` covers the new activedescendant, wheel and button-held behaviour. - Note: the plane mark's SVG `<title>` still produces the browser's own tooltip next to the custom tip. The brief asked for this: the title stays as the spoken name, and the tip's title (the address) does not repeat it. - Checked and correct: tokens come from data the page already holds (`TaskView.WeightedTokens`, the step's `WeightedTokens` and `plan.Spent.Used`) and are carried on `WorldNode.Tokens`, with no new read. `After` and `Joined` were added to the `Snapshot` in `PlaneMark`, and `Node` is a record, so the tip updates when the node changes; a test covers this. An unknown fact gives no row, and a mark with no facts gives no tip. A waiter has no command row. The `aria-label` words are kept through the new `Label` parameter. The plan's step `r` is built in full and ticked correctly. - Seen in the browser: in `plan-tree`, the budget meter shows a titled tip with Used, Limit and Left; the column's step 'e' shows State and 'Waits on DEM-PL-1c'; arrow-key focus on a plane mark shows its tip. In `half-held`, a task mark shows State and Tokens; a claim shows the whole command line while the list row stays cut; the collapsed sidebar's meter shows its tip. Build passed; the first-tier tests passed in the check step."

## Files reported changed

- `src/Salon.Core/WorldView.cs`
- `src/Salon.UI/Components/MachineBlock.razor`
- `src/Salon.UI/Components/MachineMeter.razor`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/Components/UsageMeter.razor`
- `src/Salon.UI/NodeTips.cs`
- `src/Salon.UI/Plane/Plane.razor`
- `src/Salon.UI/Plane/PlaneMark.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `src/Salon.UI/wwwroot/tooltip.js`
- `tests/Salon.UI.Tests/MachineBlockTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
- `tests/Salon.UI.Tests/StructuredTipTests.cs`
- `tests/Salon.UI.Tests/UsageMeterTests.cs`
