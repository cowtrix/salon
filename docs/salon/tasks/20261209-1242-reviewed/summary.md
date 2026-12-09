---
task: 20261209-1242-reviewed
address: SAL-TK-244
workflow: reviewed
steps: SAL-PL-19q
stopped: reviewed
started: 2026-12-09T01:42:22Z
ended: 2026-12-09T02:10:30Z
branch: sal/tk-244
base: 93f7fb5e700e23403603afd1c399c567ddf068aa
tokens: 469580
by-model: claude-opus-5-5=74497, claude-sonnet-5-5=320586
budget: 0
---

# Task 20261209-1242-reviewed

## Task

> The person asked: "Tooltip system: Inconsistent usage, and could be extended to show deeper and more structured data". This step gives the one way; filling tips with deeper data is a later step, so keep every tip's words as they are.
>
> As the code now stands:
> - Tips are `data-tip="..."` written by hand across some thirty components under `src/Salon.UI` (many in `InterveneCommands`, `PlanCommands`, `ProposalView`, `MachineBlock`, `WorldColumn`, `Sidebar`, `CommandBar`). Search for it afresh; the newest are in code merged by recent steps. `UsageMeter` and `MachineMeter` take a `Tip` string that is both `data-tip` and `aria-label`. Several places also write `<span id="tip-..." hidden>` with the same words plus `aria-describedby` (for example `PlanCommands`, the Desk's about button in `WorldColumn`). When a span goes, its `aria-describedby` goes with it; hidden text that says something no tip says stays.
> - The SVG `<title>` elements in `TaskGraph`, `PlaneMark` and `PlaneOwner` are spoken names, not `data-tip`.
> - `wwwroot/tooltip.js` reads the attribute, sets `textContent`, and on reveal adds `aria-describedby` to the target unless its `aria-label` or description already equals the text. `.tooltip` is styled in `wwwroot/salon.css`.
> - `TooltipService` is registered in `src/Salon.Host/HostApp.cs`; search `src/` and `tests/` for every other registration and use. `Layout/Tooltip.razor` injects it.
>
> Points to get right:
> - No tip, or an empty one, puts no attribute on the element, as a null `data-tip` does now. Many tips are conditional or change while shown.
> - A title with rows must travel so that names and values holding quotes, newlines, separators or `<` arrive as written. `tooltip.js` builds it with elements and `textContent` only, never `innerHTML`; malformed data must not break the listeners. More than six rows cannot be made.
> - The "told twice" check and the read-out must work for both forms: a screen reader should hear the title and rows with sensible breaks, not run together.
> - With the hidden spans gone, keyboard focus is how a tip is read out: check that elements which relied on a span can take focus and get the `aria-describedby` then. Keep `aria-label`s that name icon-only controls.
> - The helper must work on SVG and HTML elements and alongside existing attributes and splats.
> - The test that refuses a hand-written `data-tip` should scan the sources (`.razor`, and C# outside the helper), as `NoNativeTitleTests` in `TooltipTests.cs` scans for `title=`. `TooltipServiceTests` and the service parts of `TooltipComponentTests` go. Other test files assert on `data-tip` or the hidden spans (for example `PlanColumnTests`, `ChatStateTests`, `SidebarTests`, `MachineBlockTests`); bring them in line without weakening what they check.
>
> Done when the build and the whole test suite pass. For "read out on keyboard focus", test what the test projects can run, and also try keyboard focus in the browser on a plain tip and, through a mock or temporary case not left in the code, on a rows tip; say in your result what was checked and how.
>
> The step's line, as the user approved it: **Tips are given one way.** `src/Salon.UI` defines one tip value, plain words or a title with up to six rows of name and value, and one helper that puts the value on an element; `wwwroot/tooltip.js` draws both as text, never as markup. Every `data-tip` and `Tip` parameter under `src/Salon.UI` is given through the helper, and hidden spans that repeat a tip are removed. `TooltipService.cs` is removed with its registration in `src/Salon.Host/HostApp.cs` and any other registration under `src/` or `tests/`; `Layout/Tooltip.razor` stays, still placed by `Layout/MainLayout.razor`, still holding the one tip element and starting and stopping `tooltip.js`, and no longer injects or listens to a service; the `show` export of `tooltip.js`, which only the service reaches, is removed. A test refuses a `data-tip` written by hand in a component, `tests/Salon.UI.Tests/TooltipTests.cs` is brought in line, and tests check that a tip is read out on keyboard focus.
>
> This is step SAL-PL-19q of the plan in docs/salon/plans/SAL-PL-19-observations-of-the-page.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Tips are now given one way and the build passes. **One part isn't finished:** I couldn't delete `src/Salon.UI/TooltipService.cs` because I have no tool that deletes files. It is now empty and needs a `git rm`.  **What changed** - **One tip value and helper:** `src/Salon.UI/Tip.cs` holds plain words, or a title with up to six name and value rows. Every tip is put on with `Tip.On(…)`, and its words are unchanged. - **Drawing:** `tooltip.js` builds both forms as text only. It also redraws or hides a tip that changes while shown, and ignores malformed rows. - **Hidden spans:** the repeated ones are gone. Three elements that relied on them (two `<dd>` and one `<b>` in `PlanCommands`) now have `tabindex="0"` so the keyboard can reach them. - **Service:** the `TooltipService` class and its registrations are gone, as is the `show` export. I also removed the `hide` export, which nothing else used. - **Tests:** a new test refuses a hand-written `data-tip`, and the new browser tests are in `TooltipScriptTests.cs`. - **A failure that wasn't from this task:** one `HostTests` check expected the full task summary on the records page. Since the long-text modal change, only its first line is shown there, so I updated the check to match. It is a process-tier test, which the check step skips.  I added no package or project references.  **Plan:** I split step `q` rather than ticking it whole. `q.1` is ticked, and `q.2` (delete the empty file) is left open.  **What was checked** - **Test runs:** I didn't run the whole suite in one go.   - All UI tests and `HostTests` ran, with one failure in each.   - I fixed both and reran the affected tests, which passed.   - All the browser script tests passed (186). - **Keyboard focus, automated:** real Tab presses in a headless browser, covering plain and rows tips. They check the `aria-describedby`, the spoken breaks, that markup stays text, and that nothing is read twice. - **Keyboard focus, by eye:** on the mock page, tabbing showed the plain "Widen" tip. A temporary rows tip on the sidebar drew correctly, with quotes and `<b>` shown as written. I removed it and rebuilt.  **Limits** - I couldn't try a real screen reader. The tests check what the page tells one, not what it actually says. - A disabled button can't take focus, so its tip isn't read while it is disabled. Where a hidden span used to describe such a button, that description is now gone. | 320586 | 1905fd85 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No defect found. `src/Salon.UI/Tip.cs` defines one tip value: plain words, or a title with at most 6 rows (`Titled` throws at 7). Its `Tip.On` helper returns null when there is no tip, so a missing or empty tip adds no attribute. Rows travel as JSON in `data-tip-rows`. A grep of `src/` finds `data-tip` only in `Tip.cs`, `tooltip.js` and a CSS comment. `TooltipService` has no registration or use left under `src/` or `tests/`. `Tooltip.razor` no longer injects a service, and the `show` export is gone from `tooltip.js`. - `tooltip.js` builds the rows with `createElement`, `append` and `textContent` only, never `innerHTML`. Rows it cannot read are dropped and the title still shows. Visually hidden '. ' and ': ' spans make a screen reader hear the title and each row with breaks. The 'told twice' check compares against that same flattened text, which matches `Tip.Spoken`, so meters whose aria-label is `Tip.Spoken` are not described twice. - The hidden spans and their `aria-describedby` are gone from `PlanCommands` and the Desk's about button in `WorldColumn`. The non-focusable `dd` and `b` elements that relied on those spans now have `tabindex="0"`. The `aria-label`s on icon-only buttons are kept. - Tests I ran: `TooltipScriptTests` (new; it runs in the `process` tier, so salon's check does not run it), `TipTests`, `NoHandWrittenTipTests`, `TooltipComponentTests`, `PlanColumnTests` and `MachineBlockTests`, 114 in all, every one passing. The script tests run in headless Chrome. They press Tab onto a plain tip, a `dd`, an SVG circle and a rows tip, and check the read-out text, the `aria-describedby` added and later removed, that markup in names stays text, that malformed rows are survived, and that a tip changing or vanishing while shown is handled. - In the browser, on the `plans` scene, I tabbed onto the Desk's about button and its tip showed. - `TooltipService.cs` is emptied, not deleted, probably because the author had no tool to delete a file. The author split the step honestly: q.1 (ticked, and built in full) removes the class and does the rest of the step; q.2 (unticked) deletes the empty file. Together the two parts say what the step said. A follow-up should delete `src/Salon.UI/TooltipService.cs`. - Out of the step's scope but justified: `tests/Salon.Host.Tests/HostTests.cs:156` now expects the first line of the summary instead of 'stopped: gate'. Step p (long text opens in a modal) now shows only the first line of a long summary and puts the rest in a modal. This is a `process`-tier test that salon's check does not run. I ran `HostTests` and all 31 pass. | 148994 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,469 tests passed

## Tool calls

- implement attempt 1: `build` 3, `test` 3, `report` 1, `look` 2, `plan_step` 1, 1 refused
- review attempt 1: `test` 2, `build` 1, `look` 2

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `look` refused once: "Step 1: `do` is missing."
- review finding: review attempt 1: passed with findings: "- No defect found. `src/Salon.UI/Tip.cs` defines one tip value: plain words, or a title with at most 6 rows (`Titled` throws at 7). Its `Tip.On` helper returns null when there is no tip, so a missing or empty tip adds no attribute. Rows travel as JSON in `data-tip-rows`. A grep of `src/` finds `data-tip` only in `Tip.cs`, `tooltip.js` and a CSS comment. `TooltipService` has no registration or use left under `src/` or `tests/`. `Tooltip.razor` no longer injects a service, and the `show` export is gone from `tooltip.js`. - `tooltip.js` builds the rows with `createElement`, `append` and `textContent` only, never `innerHTML`. Rows it cannot read are dropped and the title still shows. Visually hidden '. ' and ': ' spans make a screen reader hear the title and each row with breaks. The 'told twice' check compares against that same flattened text, which matches `Tip.Spoken`, so meters whose aria-label is `Tip.Spoken` are not described twice. - The hidden spans and their `aria-describedby` are gone from `PlanCommands` and the Desk's about button in `WorldColumn`. The non-focusable `dd` and `b` elements that relied on those spans now have `tabindex="0"`. The `aria-label`s on icon-only buttons are kept. - Tests I ran: `TooltipScriptTests` (new; it runs in the `process` tier, so salon's check does not run it), `TipTests`, `NoHandWrittenTipTests`, `TooltipComponentTests`, `PlanColumnTests` and `MachineBlockTests`, 114 in all, every one passing. The script tests run in headless Chrome. They press Tab onto a plain tip, a `dd`, an SVG circle and a rows tip, and check the read-out text, the `aria-describedby` added and later removed, that markup in names stays text, that malformed rows are survived, and that a tip changing or vanishing while shown is handled. - In the browser, on the `plans` scene, I tabbed onto the Desk's about button and its tip showed. - `TooltipService.cs` is emptied, not deleted, probably because the author had no tool to delete a file. The author split the step honestly: q.1 (ticked, and built in full) removes the class and does the rest of the step; q.2 (unticked) deletes the empty file. Together the two parts say what the step said. A follow-up should delete `src/Salon.UI/TooltipService.cs`. - Out of the step's scope but justified: `tests/Salon.Host.Tests/HostTests.cs:156` now expects the first line of the summary instead of 'stopped: gate'. Step p (long text opens in a modal) now shows only the first line of a long summary and puts the rest in a modal. This is a `process`-tier test that salon's check does not run. I ran `HostTests` and all 31 pass."

Said by agents, in their own words:

- implement attempt 1:
  > No tool deletes a file. The step required removing src/Salon.UI/TooltipService.cs; it could only be emptied, so the plan step had to be split and someone must still delete it. A delete-file tool would have spared this.

## Files reported changed

- `src/Salon.Host/HostApp.cs`
- `src/Salon.UI/Components/AllowMore.razor`
- `src/Salon.UI/Components/ArchiveControl.razor`
- `src/Salon.UI/Components/BudgetPanel.razor`
- `src/Salon.UI/Components/ChangeSign.razor`
- `src/Salon.UI/Components/ChangeView.razor`
- `src/Salon.UI/Components/DecideCommands.razor`
- `src/Salon.UI/Components/FolderPicker.razor`
- `src/Salon.UI/Components/InterveneCommands.razor`
- `src/Salon.UI/Components/MachineBlock.razor`
- `src/Salon.UI/Components/MachineMeter.razor`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/Components/StartTask.razor`
- `src/Salon.UI/Components/StepDetail.razor`
- `src/Salon.UI/Components/TaskDetail.razor`
- `src/Salon.UI/Components/TaskQuestions.razor`
- `src/Salon.UI/Components/UsageMeter.razor`
- `src/Salon.UI/Layout/CommandBar.razor`
- `src/Salon.UI/Layout/Sidebar.razor`
- `src/Salon.UI/Layout/Tooltip.razor`
- `src/Salon.UI/Pages/TaskPage.razor`
- `src/Salon.UI/Pages/UsagePage.razor`
- `src/Salon.UI/Tip.cs`
- `src/Salon.UI/TooltipService.cs`
- `src/Salon.UI/World/ConversationView.razor`
- `src/Salon.UI/World/Outline.razor`
- `src/Salon.UI/World/RepositoryDetail.razor`
- `src/Salon.UI/World/TurnFigures.razor`
- `src/Salon.UI/World/Widgets/AskView.razor`
- `src/Salon.UI/World/Widgets/ChooseView.razor`
- `src/Salon.UI/World/Widgets/ProposalView.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/World/WorldFrame.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `src/Salon.UI/wwwroot/tooltip.js`
- `tests/Salon.Engine.Tests/Scripts/TooltipScriptTests.cs`
- `tests/Salon.Host.Tests/HostTests.cs`
- `tests/Salon.UI.Tests/BarAndArchiveFixTests.cs`
- `tests/Salon.UI.Tests/ChatStateTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
- `tests/Salon.UI.Tests/Samples.cs`
- `tests/Salon.UI.Tests/SidebarTests.cs`
- `tests/Salon.UI.Tests/TooltipTests.cs`
- `tests/Salon.UI.Tests/WorldColumnTests.cs`
