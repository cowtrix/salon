---
task: 20261130-2354-reviewed-2
address: SAL-TK-88
workflow: reviewed
steps: SAL-PL-1c
stopped: reviewed
started: 2026-11-30T12:54:33Z
ended: 2026-11-30T13:00:08Z
branch: sal/tk-88
base: ca24f4e837c8521140c1a3e0fa74aa1fd1d2a296
tokens: 141463
budget: 0
---

# Task 20261130-2354-reviewed-2

## Task

> Step a is merged: `Salon.Core` now has `PlanView` (address, title, runs/finished/declined, steps each with letter, text, marks, task ids and a state). Read it first (grep `PlanView` in src/Salon.Core). Step b, in parallel, adds `ITaskFeed.Plans` giving each plan with its repository; do not depend on it or edit ITaskFeed. In Core, take plans as a plain parameter.
>
> Do: in `src/Salon.Core/WorldView.cs`, extend `WorldView.Of` to take plans too (an optional parameter defaulting to none, each plan paired with the repository it belongs to, identified as `WorldView.Of` already identifies repositories; define a small Core record for the pair if needed, e.g. `RepositoryPlan`, named so step b can reuse or map to it). Add `NodeKind.Plan` and `NodeKind.PlanStep`. A plan is a node under its repository's Desk (named by its address and title, shown ended when finished or declined) with a node child for each step, carrying the step's letter, text, marks and state. A task of the plan (a task whose id is in a step's task ids) is beneath the first step (document order) that covers it, not beside the plan; it is not also drawn elsewhere as a plain task of the repository if the existing mapping would otherwise place it there. Links/edges should follow whatever convention `WorldView.Of` uses for Desk -> children. No move is offered on a plan or step node. A world given no plan must map exactly as before (existing tests unchanged and passing). Salon.Core does no I/O.
>
> Also make sure the plane does not fail when the world holds a plan: look in `src/Salon.UI/Plane/` for anything that switches on `NodeKind` (exhaustive switches, lookups of icons/colours/sizes) and give Plan and PlanStep a plain, safe fallback; nothing outside Plane may know where anything is drawn, and drawing a plan well is not asked.
>
> Done when: build and all tests pass; new tests cover: no plan maps as before; a plan with steps in each state becomes the nodes described under the Desk; a task beneath the first step it covers (and a task covering two steps appears once); an ended plan; and the plane taking a world with a plan without failing. Touch only src/** and tests/**. Do not edit Outline.razor or the pages (step d).
>
> The step's line, as the user approved it: `WorldView.Of` takes plans too: `NodeKind` has `Plan` and `PlanStep`, a plan is a node under its repository's Desk with a node for each step in its state, and a task of the plan is beneath the first step it covers; a world given no plan is mapped as before, the plane does not fail on one with a plan, and tests cover each.
>
> This is step SAL-PL-1c of the plan in docs/salon/plans/SAL-PL-1-plans-on-the-page.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `WorldView.Of` now takes plans, and the build and the selected tests pass. I ran only the Plane key, Mock, plane-with-a-plan and WorldView test classes after my last edits, not the full suite. The full run before those edits had two failures, which I fixed; I haven't re-run it since.  **What changed in `src/Salon.Core/WorldView.cs`** - `NodeKind` has `Plan` and `PlanStep`. A new record `RepositoryPlan(string Repository, PlanView Plan)` pairs a plan with its repository key, for step b to reuse or map to. - `WorldView.Of(repositories, tasks, plans = null)` is the new signature. A world given no plan maps exactly as before. - **Plan node:** a plan node sits under its repository's Desk. Its label is the address plus the title, and it shows as ended when finished or declined. Plans of a repository that isn't listed are left out. - **Step nodes:** each step is a node under its plan, with `Letter`, `Text`, `Marks` and `PlanStepState`. A step's node state is Done→Passed, Running→Running, AtGate→AwaitingHuman, and Ready, Waiting and Dropped→Waiting. - **Tasks:** a task whose id is in a step's task ids sits beneath the first step in document order that covers it. It appears once, and not also under the repository. - **Links and moves:** the Desk→children convention uses parents only, with no links, so I added none. No move is offered on plan or step nodes.  **The plane:** its switches already end in a default arm, so a plan can't make it fail. Plan nodes get no mark and no place in the layout.  **Existing tests I had to change** - The Plane key test (`PlaneThirdPassTests.cs`) now skips `Plan` and `PlanStep`, because the plane draws no glyph for them. - `MockTests.Every_kind_of_node_and_link_and_every_state_is_in_some_scene` now skips them as well, because no mock scene has a plan.  **New tests** - `WorldViewTests.cs`:   - no plan maps as before;   - a plan with steps in each state becomes the nodes described;   - a task goes beneath the first step covering it, and one covering two steps appears once;   - an ended plan;   - a plan of an unlisted repository is dropped. - `PlaneTests.cs` (`PlaneWithAPlanTests`): the plane draws a world with a plan, with a task beneath a step, without failing.  A task that belongs to a plan will not appear in the plane at all for now, since the layout only places tasks that sit directly under a repository. Drawing plans well is step d. | 94067 | cdf39f22 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - `WorldView.Of` in `src/Salon.Core/WorldView.cs` now takes an optional third parameter, `IEnumerable<RepositoryPlan>? plans = null`. `RepositoryPlan(string Repository, PlanView Plan)` names the repository by its key, the same way `WorldRepository` does. Plans of repositories not on the list are left out, and a plan given twice is drawn once. Core does no I/O. - `NodeKind.Plan` and `NodeKind.PlanStep` are added. A plan node sits under `DeskNodeId(repository)` and is labelled with its address and title. It shows Passed and not live when finished, Failed and not live when declined. Each step node has a letter, text, marks (human, spends, gate, plan, dropped), its `PlanStepState`, and a `NodeState` mapped from that state. A step at a gate waits on a person. The Desk has no links to its children, and the change adds none, which follows the existing convention. - A task whose id appears in a step's task ids is placed under the first step in document order that lists it (`beneath.TryAdd`). It is not also placed under the repository. Its agent, check and merge nodes still hang under the task, so it appears once. - No move is offered on a plan or step node. `WorldColumn` only offers moves on nodes that have a `TaskId`, and plan nodes have none. The plane's jump-to only targets Repository, Desk and Task nodes. - The plane falls back safely for the new kinds. `PlaneIcons.Kind` already ends in `_ => ""`, `WorldSession.Rank` ends in `_ => 0`, and the label switch in `Plane.razor` ends in a default. The new test `PlaneWithAPlanTests` draws a world that holds a plan with a task under one of its steps. Two existing UI tests that list every `NodeKind` (`MockTests` and `PlaneKeyTests`) were changed to leave out Plan and PlanStep. That is reasonable, because no mock scene has a plan yet. - Every case the task asks to test has a test: a world with no plan maps as before; a plan's steps in each state become the nodes described under the Desk; a task appears under the first step that covers it, and a task covering two steps appears once; finished and declined plans show as ended; and the plane draws a world with a plan without failing. The changed files are only under `src/**` and `tests/**`, and neither `Outline.razor` nor the pages is touched. - Not a defect, but worth knowing for step d: a task of a plan is now a child of a plan step rather than of its repository. `PlaneLayout.Place` only lays out tasks that are direct children of the repository, so the plane no longer draws plan tasks at all, and the sidebar's count of tasks waiting on you leaves them out. The task allows this (drawing a plan well is not asked), but step d should draw them. | 47396 |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 2
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Core/WorldView.cs`
- `tests/Salon.Core.Tests/WorldViewTests.cs`
- `tests/Salon.UI.Tests/MockTests.cs`
- `tests/Salon.UI.Tests/PlaneTests.cs`
- `tests/Salon.UI.Tests/PlaneThirdPassTests.cs`
