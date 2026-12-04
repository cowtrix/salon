---
task: 20261204-0001-reviewed
address: SAL-TK-132
workflow: reviewed
steps: SAL-PL-9b
stopped: reviewed
started: 2026-12-03T13:01:22Z
ended: 2026-12-03T13:10:53Z
branch: sal/tk-132
base: aae5ca7e7d06213fad6ebd6aeb7a7d73a8f67402
tokens: 323173
budget: 0
---

# Task 20261204-0001-reviewed

## Task

> Wanted: steps of a plan have short titles. The plan is docs/salon/plans/SAL-PL-9-page-observations.md. The person said: "Steps within plans are labeled a, b, c, etc. but really need a short title (like we create for tasks) that appends to the letter, so that when we select a step it has a good, one sentence summary of its role, as well as a slightly longer paragraph." They decided that the title is written first in the step's text, in bold, ending in a full stop.
>
> What to build:
> 1. Reading (src/Salon.Core/Plans.cs, `PlanStep`): a step or part whose text begins with a bold run ending in a full stop (`**Retry after a merge.** The rest...`) has that as its title, without the bold marks and the full stop. One without has its first words, cut at 40 characters, as its title. A part takes a title the same way, and none is asked of it. `PlanStep` and `PlanStepView` (src/Salon.Core/PlanView.cs) carry the title.
>    Keep `Text` as the whole written text. `Plans.Render` (PlanChanges.cs) writes a step from `Text`; proposals, the approved steps (`ApprovedStep`, `PlanChanges.AsApproved`) and `PlanStepTool` splitting depend on that, so a title derived from `Text` is safest. `StepLine()` reads the label as `[[a]]`, and `BoldStep()` matches only the old form with a bold label; a bold title after the label and marks must not be taken for it. Marks still come before the title.
> 2. Plan check (`Plans.Check`): refuse a written title longer than 40 characters, or not on one line, with a message that gives the reason and the right form. A title is not required, so plans already approved still pass. A step's continuation lines are joined with a space in `Plans.Read`, so "not on one line" (a bold title begun on one line and closed on a later one) has to be detected from the document's lines, not from the joined `Text`. `TaskPlanChanges` and `PlanRuns.Refusals` also use `Plans.Check`; the existing documents under docs/salon/plans (SAL-PL-9 and SAL-PL-11 use bold titles) must not newly be refused. Check this: run the `plans` check or read them. If one does have a title over 40 characters, do not edit it outside what your step allows; say so. `TaskNames.Longest` is 40 and `TaskNames.NameRefusal` shows what "one line of plain text" means for task names.
> 3. Page (src/Salon.UI, and src/Salon.Core/WorldView.cs, which builds a plan step's `WorldNode` with `Label = step.Letter`): wherever the page showed the letter alone, show the letter and the title. Places to look: `WorldView.Of` (the node's label); World/WorldColumn.razor, the plan's list of steps (now letter plus text cut at 60), a selected step (`case NodeKind.PlanStep`: show the title as a heading and the rest of the text, without the title, beneath it; for a step with no written title the text beneath stays whole), the step's parts list, the Desk's "Waiting on you" list (uses `one.Address`), and the crumbs; Plane/Plane.razor `Label`, `BoundName` and `ProxyLabel`; Plane/PlaneMark.razor, which draws `Node.Letter` inside a small mark and the label along an arc cut to fit (`PlaneShape.Fit`). The letter drawn as a mark's glyph may stay a letter; check nothing ends up saying the letter twice. Also search for other uses of `NodeKind.PlanStep`, such as World/Outline.razor and spoken names (`WorldSession.SpokenTitle` / `SpokenName`). Do not show raw `**` anywhere on the page.
>    The carrying of the title in the view must be included in `PlanStepView.Same` (a record property is covered by it already).
> 4. Mock scenes (src/Salon.Mock/Scenes.cs, the `Step(...)` helper) build `PlanStepView` directly: make sure they show sensible titles, whether the title is derived from `Text` or set.
>
> Limits: do not change src texts for the planner (`plan.md`): that is step c, which comes after this. The landing controls and Add budget are steps d and e, which also edit WorldColumn.razor and come after this, so keep your change there to titles. Write only within src/** and tests/**, apart from ticking your step in the plan's document with the tool given for that.
>
> Done when: tests in tests/Salon.Core.Tests cover reading a written title (step and part), the fallback of first words cut at 40, the check refusing a too-long title and one not on one line with the reason and right form, a plan without titles still passing, and Render keeping the text as written; tests in tests/Salon.UI.Tests cover the letter and title in the plan's list of steps and elsewhere the letter was shown, and a selected step's heading with the rest of its text beneath. Build and tests pass.
>
> The step's line, as the user approved it: **Steps have titles.** A step or part whose text begins with a bold run ending in a full stop has that as its title, without the full stop; `PlanStep` and `PlanStepView` carry it. One without has its first words, cut at 40 characters. The plan check refuses a title longer than 40 characters, or not on one line, with the reason and the right form. The page shows the letter and title wherever it showed the letter alone, the plan's list of steps included, and a selected step shows its title as a heading and the rest of its text beneath. Tests in `Salon.Core.Tests` and `Salon.UI.Tests`.
>
> This is step SAL-PL-9b of the plan in docs/salon/plans/SAL-PL-9-page-observations.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Steps in a plan now have short titles, and I've ticked step `b`. The build passes. The last test run of the selected classes passed: 275 tests in Core, 9 in Host and 329 in UI. I didn't run the whole suite.  **Reading and checking** - A step or part that begins with a bold run ending in a full stop (`**Retry after a merge.**`) has that as its title. Otherwise the title is its first words, at most 40 characters including the "…". - The logic is in the new file `src/Salon.Core/StepTitles.cs`. `PlanStep` and `PlanStepView` work the title out from `Text`, which is unchanged, so `Render` writes steps as before. - The plan check has a new problem code, `BadTitle`. It refuses a written title over 40 characters, or one broken across lines, and says why and what the right form is. - I searched the unfinished plan documents with an address (`*-PL-*.md`) and found no step title that would newly be refused. SAL-PL-11f's title is exactly 40 characters, which passes.  **Page** - **Letter and title:** the plan's list of steps, a selected step's heading (with the rest of its text beneath), its parts, the outline, crumbs, spoken names, the Desk's "Waiting on you" list, the landing heading, and the plane's bound and proxy names. - **Proxy names:** these now read address then title, cut at 28 characters. - **Plane marks:** a step's mark still draws its letter, with only the title along the label, so the letter isn't said twice. A gate draws its diamond, so its label is letter and title. - **Bold marks:** I also removed the `**` from the change difference shown for approval. - **Mock scenes:** most steps now have written titles. A few are left without one, to show the fallback. - **Existing tests:** I updated the ones in `PlaneScenePageTests` that expected the old step labels and proxy names.  **Not verified:** I didn't look at a plan or a selected step in a real browser. The one picture I took of the mock showed only the top level, and I couldn't click into the plan. The new layout and cut lengths are covered only by the page tests.  For steps d and e: my changes in `WorldColumn.razor` are only about titles. I also changed the landing heading and the change difference in `PlanCommands.razor`. | 268416 | 8ed719e8 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Reading is correct. `StepTitles` (src/Salon.Core/StepTitles.cs) takes the bold run ending in a full stop as the title; where there is none, the title is the first words cut at 40 characters with an ellipsis. `PlanStep.Title` and `PlanStepView.Title` are worked out from `Text`, so `Text`, `Render`, proposals and splitting are unchanged. Because `Title` is computed from `Text`, `PlanStepView.Same` covers it. - The check is correct. `Plans.Read` sets `TitleBroken` by looking for the whole bold run on a single line of the document between `read.Line` and `read.Last`, which is the right slice given that `Last` counts from 1 and includes its line. `Plans.Check` refuses a title over 40 characters and one not on one line, giving the reason and `StepTitles.Form`. The tests cover a step, a part, the fallback, Render and a plan without titles. - The existing plans pass. Every bold title in SAL-PL-9, SAL-PL-11 and SAL-PL-12 is on one line and at most 40 characters. The longest is SAL-PL-11f, 'The approval says what runs side by side', at exactly 40. - The page shows the letter and title where it showed the letter alone: the node label in `WorldView` (and with it the heading, crumbs and spoken names), the plan's list of steps, the Waiting on you list, the parts list, the Outline, and in the plane `Label`, `BoundName` and `ProxyLabel`. A selected step shows the rest of its text beneath the heading, or the whole text where no title is written. The mark's glyph stays the letter and its arc label is the title alone; a gate, which draws no letter, shows letter and title. Nothing says the letter twice. - Two small extras outside the listed places, both about titles: the landing heading in PlanCommands.razor now gives the gate's title, and the proposed change's difference is shown through `StepTitles.Plain`, so no `**` reaches the page. This is consistent with the brief. The mock scenes give titles, with c.2 and g left without one to show the fallback. - The tick of SAL-PL-9b in the plan's document matches what was built. Build and the first tier of tests passed in the check step (6,424). I did not re-run them. | 54757 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,424 tests passed

## Tool calls

- implement attempt 1: `build` 3, `test` 2, `look` 2, `plan_step` 1, 1 refused

## Session compressions

- implement attempt 1: 1

## Files reported changed

- `src/Salon.Core/PlanView.cs`
- `src/Salon.Core/Plans.cs`
- `src/Salon.Core/StepTitles.cs`
- `src/Salon.Core/WorldView.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/Plane/Plane.razor`
- `src/Salon.UI/World/Outline.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Core.Tests/StepTitlesTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
- `tests/Salon.UI.Tests/PlanOutlineTests.cs`
- `tests/Salon.UI.Tests/PlaneScenePageTests.cs`
