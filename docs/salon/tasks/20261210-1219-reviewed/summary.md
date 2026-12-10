---
task: 20261210-1219-reviewed
address: SAL-TK-267
workflow: reviewed
steps: SAL-PL-24a
stopped: reviewed
started: 2026-12-10T01:19:10Z
ended: 2026-12-10T01:28:54Z
branch: sal/tk-267
base: 4312e3508671b0ee82d54096a9587b699785a44c
tokens: 339218
by-model: claude-opus-5-5=52573, claude-sonnet-5-5=234072
budget: 0
---

# Task 20261210-1219-reviewed

## Task

> Build step a of plan SAL-PL-24. Read `docs/salon/plans/SAL-PL-24-a-reached-gate-shows-what-it-holds.md` first: its "What is there already", "Decided" and "The author's choices" bind this step, and the step's line there, added to this brief, is what to build and how to tell it is done. Why: the person could not tell from the plan's tree that a reached gate keeps back steps with no after on it. Only what the page shows changes; steps' afters, scheduling and the hold itself do not.
>
> Where in the code:
> - `src/Salon.Core/PlanRun.cs`, `PlanSchedule`: `Reached` and `Ready`. Take the per-step conditions out of `Ready` so the new member shares them. The held set leaves out the branch's `Owed`, `TookInEscalation`, `TaskEscalation` and `Conflict`, because `Owed` stands while a landing takes in the repository's branch.
> - `src/Salon.Core/PlanView.cs`: `PlanStepState`, `Of`, `StateOf`, `StateOfSplit`.
> - `src/Salon.Core/WorldView.cs`: `LinkKind`, the links made per after, `NotDoneBefore` (follows `ComesBefore` and `HandsOverTo` now), and the mappings from `PlanStepState` to node and link states.
> - `src/Salon.UI/Plane/`: look at every place that tests `LinkKind.ComesBefore` and decide for each whether `Holds` belongs. Among them: `PlaneLayout.BetweenSteps`; the placing with `PlaneTree.Of` and the routed ways in `PlaneLayout.cs`; the `along` test for the line out of a gate that leads on; the proxies of `PlaceBeforeAndAfter`; and in `Plane.razor`, `Flow`'s set of steps that get no line from what holds the plan.
> - `src/Salon.UI/WorldSession.cs` (state and link words) and `src/Salon.UI/wwwroot/salon.css` (the link's dash). `PlanStepState` and `LinkKind` are also switched on or tested in `PlaneLanes.cs` and `World/WorldColumn.razor`; warnings are errors.
> - `src/Salon.Mock/Scenes.cs` writes each step's state by hand, so the `held-by-gate` scene has to write the held states and `HeldBy` itself.
>
> The tree's links are drawn downwards only, so a held step must sit in a row below its gate; drawing the link without moving rows was considered and dropped.
>
> Tests are first tier, of computed behaviour, never of wording. Finish by looking at the `held-by-gate` scene with `look`, light and dark, and say in your result what you saw.
>
> The step's line, as the user approved it: **Show held steps.** `src/Salon.Core/PlanRun.cs` defines on `PlanSchedule` what a reached gate holds: the gate that `Reached` finds, and each step or part that `Ready` would return were no gate reached and had the plan's branch no `Owed`, `TookInEscalation`, `TaskEscalation` or `Conflict`. `Ready` shares the per-step conditions with the new member and returns what `Ready` returns now. `src/Salon.Core/PlanView.cs` adds `PlanStepState.Held` and a `PlanStepView.HeldBy` gate letter, set for each held step or part that is not stranded; a split step is `Held` where no part runs or is ready and a part is held. `src/Salon.Core/WorldView.cs` adds `LinkKind.Holds`, one link in the state `Waiting` from the gate's step node to each step node whose state is `Held`, and `NotDoneBefore` follows `Holds` links, so a held step's tip names the gate under "Waits on". In `src/Salon.UI/Plane/`, a `Holds` link counts as a wait between two steps: `PlaneTree` places the held step below the gate, `PlaneRouter` routes the link, no line from what holds the plan runs into a held step, and the scene of a step or of a step's task shows the proxy of the gate or of a held step as the scene shows the proxy of an after. A `Holds` link is drawn with a dash of its own, told from a waiting `ComesBefore` link by shape, both between two steps and on the line to a proxy (`src/Salon.UI/wwwroot/salon.css`). `src/Salon.UI/WorldSession.cs` says "held by a gate" for the state and "holds" for the link. `src/Salon.Mock/Scenes.cs` adds a scene `held-by-gate`, a running plan with a gate shown, a held step with a done after, a held step with no after, a step after a held step, and a later gate. `docs/salon/manual/page.md` says what the page shows of a reached gate and lists the new scene. First-tier tests in `tests/Salon.Core.Tests/` hold that a step is held while the gate's landing is being checked, shown and approved, including while `Owed` is set; that a step with an unmet after, a gate, a `human` step and a `plan` step are not held; that nothing is held once the gate is ticked; that `Ready` is still empty at a reached gate; and that the world has a `Holds` link for each held step and none otherwise. First-tier tests in `tests/Salon.UI.Tests/` hold that `PlaneLayout` places a held step in a row below the gate, gives the `Holds` link a way, and leaves the places as the afters give them where nothing is held. The tests assert no wording. The step is looked at with `look` on the `held-by-gate` scene, light and dark, and the step's result says what was seen.
>
> This is step SAL-PL-24a of the plan in docs/salon/plans/SAL-PL-24-a-reached-gate-shows-what-it-holds.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Step `a` of `SAL-PL-24` is built and ticked. While a plan's gate is reached, the steps that only the gate keeps from starting now show as "held by a gate". Their tips name the gate under "Waits on", and the plan's tree draws them below it with a dash-dot link. Scheduling and the hold itself are unchanged.  **What I saw in the `held-by-gate` scene:** - **Light (default and 2400×2000 window):** gate `b` has a landing to approve. `c` (after the done `a`) and `d` (no after) both sit in the row below `b`, each with a dash-dot link from it. The list shows both as "Held by a gate", while `e` and `f` show "Waiting". In the larger picture the dash-dot is easy to tell from the dotted ordinary waiting links. - **Dark (default window only):** the layout and states are the same. At that size the links are faint and the two line styles are hard to tell apart. - **Shared line:** `a`'s link to `c` runs along the same last stretch as `b`'s link to `c`, so the two overlap just above `c`.  **Checks:** the build passes, and the test classes I selected pass (149 core, 586 UI, 5 engine). I did not run the whole suite.  **Not verified:** - **Dash on a proxy line:** I didn't see it, because no step in the scene has a task, so no step has a scene of its own to open. A test checks only that the proxy and its line are there. - **`ServeTests`:** I added `held-by-gate` to its expected scene list, but it did not run.  **One case where a held step is not drawn below its gate:** a gate can wait on a finished part of a split step whose other part it holds. Drawing the held step below the gate would then make the tree go round in a circle, so that link doesn't move any row. A test covers this.  **Other changes you might not expect:** - The scene also has one running task outside the plan, because every mock scene has to change over time. - I updated existing tests for the new scene and for held steps no longer getting a line from what holds the plan. - `docs/salon/manual/page.md` describes the behaviour and lists the new scene. | 234072 | 4570e6d7 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Minor, does not block: `src/Salon.UI/Plane/PlaneLayout.cs:683` is missing a space in `IsWait(link.Kind) &&world.Find(...)`. - Minor, does not block: `PlanStepView.HeldBy` is also set on a split step that has a held part while the step itself is Running (`PlanView.cs`, `parts.Any(p => p.HeldBy is not null)`). The doc comment on `HeldBy` says so, and `WorldView` only draws a `Holds` link where the state is `Held`, so the page shows nothing wrong. The step's line ties `HeldBy` to held steps or parts, though, so this goes a little beyond it. - Checked, no fault: `PlanSchedule.Held` shares `Startable` with `Ready`. Its only check on the plan is `Reached`, which already refuses a plan that is not approved, declined or rejected. So it leaves out just the gate and the branch's holds (`Owed`, `TookInEscalation`, `TaskEscalation`, `Conflict`), as the brief says. `Ready` behaves as before. - Checked, no fault: `StateOf` and `StateOfSplit` add `Held` after `Ready`. Stranded steps are left out. `WorldView` adds one `Holds` link in the state `Waiting` per held step, and `NotDoneBefore` follows those links. `PlanStepState.Held` maps to the node state Waiting by default, which a test holds. - Checked, no fault: in the plane, `IsWait` covers both `ComesBefore` and `Holds`. It is used in `BetweenSteps` (so proxies and the routed ways follow), in the tree's placing, in the `along` test for the line out of a gate, and in `Flow` in `Plane.razor`. A hold that would make the tree go round (a gate after a done part of a split step) places nothing, and a test holds that. `AcrossPlans` in `WorldSession.cs` stays on `ComesBefore`, which is right because a hold never crosses plans. - Checked, no fault: the CSS rule `.link.holds, .join.holds { stroke-dasharray: 14 5 3 5 }` comes after `.link.waiting` and `.join.waiting` with the same specificity, so it wins. A held link is a dash-dot, told apart from the 3 4 dots of a waiting after. Joins now carry their kind as a class. - Tests: the brief's first-tier cases are covered. In `PlanHeldTests`: held while the landing is checked, shown and approved, and while `Owed` is set; not held for an unmet after, a gate, a human step or a plan step; nothing held once the gate is ticked; `Ready` empty; a stranded step not held; a split step held or running; `Holds` links. In `PlaneHeldTests`: the held step's row, the link's way, places unchanged where nothing is held, and the proxies. No test asserts wording. I re-ran `PlanHeldTests`, `PlaneHeldTests` and `MockTests`: all passed. The build passed. - Looked at the `held-by-gate` scene, light and dark. Gate b is at a gate, and c and d sit in a row below it. Dashed links run from b to c and to d, and e is below c. The later gate f has no line from what holds the plan into c or d. The step list shows 'Held by a gate' for c and d. Selecting d shows its state as 'Held by a gate'. At this zoom the dash-dot is hard to tell from the waiting dots by eye. Step b of the plan is a gate where the person judges that. - The plan's tick on step a matches what was built. `page.md` lists the scene and says what a reached gate shows. | 105146 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,787 tests passed

## Tool calls

- implement attempt 1: `build` 3, `test` 3, `look` 3, `plan_step` 1
- review attempt 1: `build` 1, `look` 3, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- review finding: review attempt 1: passed with findings: "- Minor, does not block: `src/Salon.UI/Plane/PlaneLayout.cs:683` is missing a space in `IsWait(link.Kind) &&world.Find(...)`. - Minor, does not block: `PlanStepView.HeldBy` is also set on a split step that has a held part while the step itself is Running (`PlanView.cs`, `parts.Any(p => p.HeldBy is not null)`). The doc comment on `HeldBy` says so, and `WorldView` only draws a `Holds` link where the state is `Held`, so the page shows nothing wrong. The step's line ties `HeldBy` to held steps or parts, though, so this goes a little beyond it. - Checked, no fault: `PlanSchedule.Held` shares `Startable` with `Ready`. Its only check on the plan is `Reached`, which already refuses a plan that is not approved, declined or rejected. So it leaves out just the gate and the branch's holds (`Owed`, `TookInEscalation`, `TaskEscalation`, `Conflict`), as the brief says. `Ready` behaves as before. - Checked, no fault: `StateOf` and `StateOfSplit` add `Held` after `Ready`. Stranded steps are left out. `WorldView` adds one `Holds` link in the state `Waiting` per held step, and `NotDoneBefore` follows those links. `PlanStepState.Held` maps to the node state Waiting by default, which a test holds. - Checked, no fault: in the plane, `IsWait` covers both `ComesBefore` and `Holds`. It is used in `BetweenSteps` (so proxies and the routed ways follow), in the tree's placing, in the `along` test for the line out of a gate, and in `Flow` in `Plane.razor`. A hold that would make the tree go round (a gate after a done part of a split step) places nothing, and a test holds that. `AcrossPlans` in `WorldSession.cs` stays on `ComesBefore`, which is right because a hold never crosses plans. - Checked, no fault: the CSS rule `.link.holds, .join.holds { stroke-dasharray: 14 5 3 5 }` comes after `.link.waiting` and `.join.waiting` with the same specificity, so it wins. A held link is a dash-dot, told apart from the 3 4 dots of a waiting after. Joins now carry their kind as a class. - Tests: the brief's first-tier cases are covered. In `PlanHeldTests`: held while the landing is checked, shown and approved, and while `Owed` is set; not held for an unmet after, a gate, a human step or a plan step; nothing held once the gate is ticked; `Ready` empty; a stranded step not held; a split step held or running; `Holds` links. In `PlaneHeldTests`: the held step's row, the link's way, places unchanged where nothing is held, and the proxies. No test asserts wording. I re-ran `PlanHeldTests`, `PlaneHeldTests` and `MockTests`: all passed. The build passed. - Looked at the `held-by-gate` scene, light and dark. Gate b is at a gate, and c and d sit in a row below it. Dashed links run from b to c and to d, and e is below c. The later gate f has no line from what holds the plan into c or d. The step list shows 'Held by a gate' for c and d. Selecting d shows its state as 'Held by a gate'. At this zoom the dash-dot is hard to tell from the waiting dots by eye. Step b of the plan is a gate where the person judges that. - The plan's tick on step a matches what was built. `page.md` lists the scene and says what a reached gate shows."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Core/WorldView.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Plane/Plane.razor`
- `src/Salon.UI/Plane/PlaneLayout.cs`
- `src/Salon.UI/WorldSession.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Core.Tests/PlanHeldTests.cs`
- `tests/Salon.Host.Tests/ServeTests.cs`
- `tests/Salon.UI.Tests/MockTests.cs`
- `tests/Salon.UI.Tests/PlaneHeldTests.cs`
- `tests/Salon.UI.Tests/PlaneScenePageTests.cs`
