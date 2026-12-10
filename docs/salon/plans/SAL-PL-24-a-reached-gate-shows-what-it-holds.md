# A reached gate shows what it holds

While a gate is reached, the page shows each step that only the gate keeps from starting as held by that gate, in the step's state and in the plan's tree.

The person, 2026-12-10: "I feel like the dependency tree here in the plane plan-view is not quite clear on this gate. It seems, with the current tree hierarchy, that the gate connects to the end-point, but doesn't connect to any of the other f-w steps, so that those should execute in parallel or at least not be blocked by that gate."

Territory: src/Salon.Core/**, src/Salon.UI/**, src/Salon.Mock/**, tests/**, docs/salon/manual/page.md

## What is there already

- `PlanSchedule.Reached` (`src/Salon.Core/PlanRun.cs`) returns the first gate, as written, that is approved, unticked, not dropped and has everything it waits on met. `Reached` returns null for a plan that is not approved, is declined or has a rejected landing.
- `PlanSchedule.Ready`, in the same file, returns nothing while `Reached` finds a gate. `Ready` also returns nothing while the plan's branch has `TookInEscalation`, `TaskEscalation`, `Conflict` or `Owed`. `Owed` is set when the branch takes in the repository's branch, until the checks of that commit pass. Otherwise `Ready` returns each unticked step or part that salon is to do, that is no gate and no `plan` step, that has no parts, that was approved, that no waiting change touches, that no task has begun on, and whose afters are met.
- `PlanView.Of` (`src/Salon.Core/PlanView.cs`) gives each step a `PlanStepState`. A step that only a reached gate keeps back gets `Waiting`, the same as a step whose afters are unmet. A split step takes its state from its parts in `StateOfSplit`. A gate shown and not approved is `AtGate`, an approved one not yet merged is `Running`, and a gate whose landing is being checked is `Waiting`.
- `WorldView.Of` (`src/Salon.Core/WorldView.cs`) makes one `LinkKind.ComesBefore` link for each after of a step, and no other link between steps. `WorldView.NotDoneBefore` follows `ComesBefore` and `HandsOverTo` links.
- `PlaneLayout` (`src/Salon.UI/Plane/PlaneLayout.cs`) places a plan's steps with `PlaneTree.Of` from the `ComesBefore` links alone, so a step's row follows from its afters. `PlaneLayout.BetweenSteps` is true only of a `ComesBefore` link between two steps. `Flow` in `src/Salon.UI/Plane/Plane.razor` draws a line from what holds the plan into each step that no step of the plan comes before.
- `WorldSession.StepStateName` and `WorldSession.SpokenName` (`src/Salon.UI/WorldSession.cs`) give a step's state and a link as words. `NodeTips` (`src/Salon.UI/NodeTips.cs`) gives a node's tip a "State" row and a "Waits on" row, the second from `NotDoneBefore`.
- `src/Salon.Mock/Scenes.cs` writes each step's state by hand. No scene has a step that a reached gate holds. The `plan-tree` scene's gate has afters that are not done.

## Decided

- The person, 2026-12-10: "Show on the page what a reached gate holds."
- What is shown. The request of 2026-12-10: "while a gate is reached (its landing being checked, shown, or approved and not yet merged), a step that would otherwise be ready is shown as held by that gate, both in its state (and what the page says of it, in a tip of a few words) and in the tree, for example a link of its own kind from the gate to each held step."
- What does not change. The request of 2026-12-10: "A step waiting on an unmet after stays shown as it is. Steps' afters, scheduling and the hold itself do not change."
- The document. The request of 2026-12-10: "SAL-CN-10 or docs/salon/manual/page.md says what the page shows."
- The tests and the look. The request of 2026-12-10: "Tests are first tier, of the view and layout's computed behaviour, not of wording. Look at the page with look on a mock scene that has a reached gate with a step it holds; add one to src/Salon.Mock/Scenes.cs if none has."

## The author's choices

- A gate holds steps whenever `PlanSchedule.Reached` finds the gate, which also covers a gate that waits for tasks under way to end, one whose landing checks failed and one sent back for revision. The choice rests on `Ready` starting nothing in all those cases, and on the request's three cases being among them.
- A step counts as held where every condition of `Ready` that concerns the step itself is met. The holds of the plan's branch (`Owed`, `TookInEscalation`, `TaskEscalation`, `Conflict`) are left out of the count, because `Owed` stands while a landing takes in the repository's branch, and the held steps would otherwise stop being shown as held in the middle of the landing. The page already shows the escalations of the branch.
- A gate, a `human` step and a `plan` step are never shown as held, because salon starts a task for none of them.
- The tree places a held step in a row below the gate that holds the step, and steps after the held step move down with the step. The rows go back once the gate is no longer reached. The choice rests on the person's words about the tree hierarchy, and on `PlaneTree` and `PlaneRouter` drawing links downwards only.
- A split step is drawn as held by the gate only where the split step's own state is held. A split step with a part running stays running, and the page's list of parts says which part is held.
- The state's words are "held by a gate", and the tip's "Waits on" row names the gate's address. The words rest on the request's "a tip of a few words" and on the state "at a gate" that the page says now.
- The document changed is `docs/salon/manual/page.md`, not SAL-CN-10, because the rule of SAL-CN-10 does not change and only what the page shows does.

## Open

Nothing.

## Steps

- [x] [[a]] {by SAL-TK-267; large} **Show held steps.** `src/Salon.Core/PlanRun.cs` defines on `PlanSchedule` what a reached gate holds: the gate that `Reached` finds, and each step or part that `Ready` would return were no gate reached and had the plan's branch no `Owed`, `TookInEscalation`, `TaskEscalation` or `Conflict`. `Ready` shares the per-step conditions with the new member and returns what `Ready` returns now. `src/Salon.Core/PlanView.cs` adds `PlanStepState.Held` and a `PlanStepView.HeldBy` gate letter, set for each held step or part that is not stranded; a split step is `Held` where no part runs or is ready and a part is held. `src/Salon.Core/WorldView.cs` adds `LinkKind.Holds`, one link in the state `Waiting` from the gate's step node to each step node whose state is `Held`, and `NotDoneBefore` follows `Holds` links, so a held step's tip names the gate under "Waits on". In `src/Salon.UI/Plane/`, a `Holds` link counts as a wait between two steps: `PlaneTree` places the held step below the gate, `PlaneRouter` routes the link, no line from what holds the plan runs into a held step, and the scene of a step or of a step's task shows the proxy of the gate or of a held step as the scene shows the proxy of an after. A `Holds` link is drawn with a dash of its own, told from a waiting `ComesBefore` link by shape, both between two steps and on the line to a proxy (`src/Salon.UI/wwwroot/salon.css`). `src/Salon.UI/WorldSession.cs` says "held by a gate" for the state and "holds" for the link. `src/Salon.Mock/Scenes.cs` adds a scene `held-by-gate`, a running plan with a gate shown, a held step with a done after, a held step with no after, a step after a held step, and a later gate. `docs/salon/manual/page.md` says what the page shows of a reached gate and lists the new scene. First-tier tests in `tests/Salon.Core.Tests/` hold that a step is held while the gate's landing is being checked, shown and approved, including while `Owed` is set; that a step with an unmet after, a gate, a `human` step and a `plan` step are not held; that nothing is held once the gate is ticked; that `Ready` is still empty at a reached gate; and that the world has a `Holds` link for each held step and none otherwise. First-tier tests in `tests/Salon.UI.Tests/` hold that `PlaneLayout` places a held step in a row below the gate, gives the `Holds` link a way, and leaves the places as the afters give them where nothing is held. The tests assert no wording. The step is looked at with `look` on the `held-by-gate` scene, light and dark, and the step's result says what was seen.
- [ ] [[b]] {after a; gate} **Look at the held steps.** The person looks at the `held-by-gate` scene and at a plan of their own that stands at a gate, and decides whether the tree makes plain which steps the gate holds.
