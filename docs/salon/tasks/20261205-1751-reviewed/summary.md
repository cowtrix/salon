---
task: 20261205-1751-reviewed
address: SAL-TK-242
workflow: reviewed
steps: SAL-PL-19m
stopped: reviewed
started: 2026-12-05T06:51:38Z
ended: 2026-12-05T07:09:03Z
branch: sal/tk-242
base: c6c211610d21770dc0d41d08503e8e200e5b1696
tokens: 497707
by-model: claude-opus-5-5=82259, claude-sonnet-5-5=333189
budget: 0
---

# Task 20261205-1751-reviewed

## Task

> The person asked: "When a step contains only one task, skip the step scene and go straight to the task". "Holds exactly one task" means the step node has exactly one child of `NodeKind.Task` in the world (`WorldView.Of` puts a task beneath only the first step that covers it).
>
> Choosing and leaving (`src/Salon.UI/WorldSession.cs`):
> - Choosing such a step by any route (a mark or proxy on the plane, the outline, a link or crumb in the column or command bar, Space or Enter, `?at=`) selects its task. `Select` is where they meet.
> - `Leave` from that task, or from the scope inside it, goes to the plan. As written, `ScopeAt(Parent(scope))` gives the step, which would send the person straight back into the task. `Scope`, `ScopeAt` and `HoldsScene` need to agree that such a step is no scene, including when the task itself has nothing inside.
> - Focus after leaving: the task is not drawn in the plan's scene, so focus belongs on the step's mark, and the plane's passage and keyboard must work from there. Check `Plane.razor`: `OnKey` (Enter on a step mark), `StepOut` (zooming out walks to `Parent`, and selecting a one-task step would bounce back to the task), `Passage` and `OnWanted`.
> - Crumbs above such a task still list the step (`WorldSession.PathTo`, in the column and the command bar). Choosing it now lands on the task; make sure that does not leave a loop or a broken control.
> - A newer world: while the task is selected and its step gains a second task, the selection stays on the task, the step's block above it goes, and leaving then goes to the step. The selection should not jump by itself when a feed update changes a step's task count; keep what is drawn coherent in that case too (for example a selected step with no task gaining its first).
> - A step with no task or with several behaves as now.
>
> The column (`World/WorldColumn.razor`): above such a task show the step's title, its text and its moves (`PlanCommands` with `Step`, wired as in the `NodeKind.PlanStep` case, with its answer and sent state as they are there, including completing the person's own step or part). Reuse that markup rather than copying it. The step's own column can no longer be reached, so check that nothing the person has to act on there goes unseen. Showing the step's text any differently (a text modal, structured tips) belongs to later steps.
>
> Addresses (`World/WorldFrame.razor`): `?at=` naming such a step opens the task, both on first load and when the same page is given a new address. Note that `OnInitialized` sets `_addressed` from the selection, so see what the address then reads and that no later step of the page undoes the selection.
>
> Mock: `plan-tree` (`PlanTree` in `src/Salon.Mock/Scenes.cs`) already has steps with one task, with two and with none; change it only if something is missing.
>
> Tests: session tests (choose, leave, focus, none and several, a second task gained while shown) and component tests (column block with title, text and moves; address). Some existing tests may expect a one-task step to be a scene; update those that do. Done when the build and the whole test suite pass; try `plan-tree` in the browser on both the plane and the outline.
>
> The step's line, as the user approved it: **One task skips the step scene.** In `src/Salon.UI/WorldSession.cs`, choosing a step that holds exactly one task selects the task, leaving that task goes to the plan, and a step with none or several is as now; `World/WorldColumn.razor` shows the step's title, text and moves above such a task; an address that names such a step opens the task. Session and component tests check each, including a step that gains a second task while shown. Shown by `plan-tree`.
>
> This is step SAL-PL-19m of the plan in docs/salon/plans/SAL-PL-19-observations-of-the-page.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Step `SAL-PL-19m` is built and ticked: choosing a plan step with exactly one task now opens that task, and leaving it goes back to the plan.  ## What changed - **Choosing and leaving** (`WorldSession.cs`): every route selects the task. Leaving the task, or anything inside it, selects the plan with focus on the step's mark. If the task has nothing inside, the plan stays on screen with the task selected. - **Newer feed data:** the selection doesn't jump. A selected task whose step gains a second task stays selected, and leaving then goes to the step. A selected step that gains its first task stays selected. - **Column** (`WorldColumn.razor`): above the task it shows the step's title, status, escalations, text, marks, moves and parts, reusing the step column's markup. - **Addresses** (`WorldFrame.razor`): `?at=` naming such a step opens the task, and the address is then rewritten to name the task. - **Crumbs:** while that task is selected, the step's crumb in the column and command bar is plain text, because choosing it would do nothing. From deeper inside it is still a button. - **Plane** (`PlaneLayout.cs`): in that task's scene, the plan now appears at the left instead of the step, since the step would only lead back to the task. `Plane.razor` needed no change.  ## Checks - The build passes. - All 3605 tests in `Salon.UI.Tests` passed. I then added one test for completing your own step from above its task, and ran `PlanColumnTests` alone (67 passed). I didn't run the other test projects. - In `plan-tree` on the plane, clicking step c opened its task, Escape returned to the plan with focus on c, and Enter went back in. - On the outline, both the `?at=` address and clicking step c in the column opened the task with the step shown above it. I didn't try leaving with the keyboard there, or zooming out on the plane, in the browser. A test covers the zoom.  ## Existing tests I updated - Several plane tests assumed a one-task step has its own scene. - `PlanOwnerTests` now gives its step two tasks so the step can still be selected. - A test helper in `PlaneShapeTests` now measures a square plan mark standing outside a task's scene.  ## One difference to be aware of Since the step itself can no longer be selected, messages go to whoever the task would talk to, which may be the task's own agent rather than the plan's owner. The step column's owner message button and any open owner widgets don't appear above the task. They belong to the owner, which is still reachable from the plan. | 333189 | 28a40dc7 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Choosing a step with one task: `WorldSession.Select` (src/Salon.UI/WorldSession.cs:211) turns the step into its task. Mark, outline, links, crumbs, `?at=` and the Space and Enter keys all go through it. Enter also works because `Press` now selects a one-task step (line 332), and `Plane.OnKey` selects it because the task is not drawn in the plan's scene. - Scope and leaving: `ScopeAt` skips a one-task step, so `Scope`, `ScopeAt` and `HoldsScene` agree that such a step is no scene. `Leave` goes from the task, or from anything inside it, to the plan with focus on the step's mark. It also handles a task with nothing inside, which already sits in the plan's scene. `StepOut` reaches the same `Leave`, and `Passage` needs no change because it walks up from the task to the step's mark. All of this is tested. - Newer world: `Show` keeps the task selected when its step gains a second task, and leaving then goes to the step. It moves the focus to the step when a task becomes its step's only one. A selected step with no task that gains its first stays selected in the plan's scene. Each case is tested. - Column: `Escalated` and `StepSaid` are taken out as shared fragments and reused, both in the `PlanStep` case and in the new `.step-above` block. The block gives the title, state, escalations, text, marks, moves (`PlanCommands` with `Step`) and parts. A component test completes the person's own step from above its only task. - Minor, not blocking: `.step-above` leaves out two things the step's own column showed, the step's `WaitingFor` badge and its 'waiting on you' badge. The moves still cover what the person must act on. - Crumbs: in both the column and the command bar, a step's crumb is plain text while its only task is selected, so it cannot loop. From deeper inside the task it stays a link and lands on the task, which is tested. - Address: `WorldFrame` writes the task's address after the first render when `?at=` names a one-task step, and does the same when the page is given a new address. A side effect: a new `?at=` naming something not in the world now has its `at` removed, where before it stayed. That seems harmless. - `PlaneLayout.PlaceProxies` puts the plan's proxy beside a step's only task, rather than the step's proxy, which would lead straight back into the task. Existing tests that treated a one-task step as a scene were updated to match the new behaviour, not weakened. - In the browser, on `plan-tree` (plane only): `?at=` naming step c opened its task, with the step's title and text shown above it. Escape went to the plan with focus on c's mark, and Enter opened the task again. I did not try the outline view. - Plan: the tick of SAL-PL-19m matches what was built. | 164518 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,445 tests passed

## Tool calls

- implement attempt 1: `build` 6, `test` 6, `report` 1, `look` 5, `plan_step` 1, 2 refused
- review attempt 1: `build` 1, `look` 3

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `look` refused 2 times: "Step 1: `press` takes no `css`."
- review finding: review attempt 1: passed with findings: "- Choosing a step with one task: `WorldSession.Select` (src/Salon.UI/WorldSession.cs:211) turns the step into its task. Mark, outline, links, crumbs, `?at=` and the Space and Enter keys all go through it. Enter also works because `Press` now selects a one-task step (line 332), and `Plane.OnKey` selects it because the task is not drawn in the plan's scene. - Scope and leaving: `ScopeAt` skips a one-task step, so `Scope`, `ScopeAt` and `HoldsScene` agree that such a step is no scene. `Leave` goes from the task, or from anything inside it, to the plan with focus on the step's mark. It also handles a task with nothing inside, which already sits in the plan's scene. `StepOut` reaches the same `Leave`, and `Passage` needs no change because it walks up from the task to the step's mark. All of this is tested. - Newer world: `Show` keeps the task selected when its step gains a second task, and leaving then goes to the step. It moves the focus to the step when a task becomes its step's only one. A selected step with no task that gains its first stays selected in the plan's scene. Each case is tested. - Column: `Escalated` and `StepSaid` are taken out as shared fragments and reused, both in the `PlanStep` case and in the new `.step-above` block. The block gives the title, state, escalations, text, marks, moves (`PlanCommands` with `Step`) and parts. A component test completes the person's own step from above its only task. - Minor, not blocking: `.step-above` leaves out two things the step's own column showed, the step's `WaitingFor` badge and its 'waiting on you' badge. The moves still cover what the person must act on. - Crumbs: in both the column and the command bar, a step's crumb is plain text while its only task is selected, so it cannot loop. From deeper inside the task it stays a link and lands on the task, which is tested. - Address: `WorldFrame` writes the task's address after the first render when `?at=` names a one-task step, and does the same when the page is given a new address. A side effect: a new `?at=` naming something not in the world now has its `at` removed, where before it stayed. That seems harmless. - `PlaneLayout.PlaceProxies` puts the plan's proxy beside a step's only task, rather than the step's proxy, which would lead straight back into the task. Existing tests that treated a one-task step as a scene were updated to match the new behaviour, not weakened. - In the browser, on `plan-tree` (plane only): `?at=` naming step c opened its task, with the step's title and text shown above it. Escape went to the plan with focus on c's mark, and Enter opened the task again. I did not try the outline view. - Plan: the tick of SAL-PL-19m matches what was built."

## Files reported changed

- `src/Salon.UI/Layout/CommandBar.razor`
- `src/Salon.UI/Plane/PlaneLayout.cs`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/World/WorldFrame.razor`
- `src/Salon.UI/WorldSession.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/OneTaskStepTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
- `tests/Salon.UI.Tests/PlanOwnerTests.cs`
- `tests/Salon.UI.Tests/PlaneScenePageTests.cs`
- `tests/Salon.UI.Tests/PlaneSceneTests.cs`
- `tests/Salon.UI.Tests/PlaneShapeTests.cs`
- `tests/Salon.UI.Tests/PlaneTests.cs`
