---
plan: SAL-PL-24
outcome: finished
approved: 2026-12-10T01:17:39Z
ended: 2026-12-10T02:32:16Z
branch: sal/pl-24
into: main
base: 4312e3508671b0ee82d54096a9587b699785a44c
tokens: 375892
budget: 897278
---

# Plan SAL-PL-24

Finished: its last gate, b, landed in main.

## Steps

- **a** **Show held steps.** `src/Salon.Core/PlanRun.cs` defines on `PlanSchedule` what a reached gate holds: the gate that `Reached` finds, and each step or part that `Ready` would return were no gate reached and had the plan's branch no `Owed`, `TookInEscalation`, `TaskEscalation` or `Conflict`. `Ready` shares the per-step conditions with the new member and returns what `Ready` returns now. `src/Salon.Core/PlanView.cs` adds `PlanStepState.Held` and a `PlanStepView.HeldBy` gate letter, set for each held step or part that is not stranded; a split step is `Held` where no part runs or is ready and a part is held. `src/Salon.Core/WorldView.cs` adds `LinkKind.Holds`, one link in the state `Waiting` from the gate's step node to each step node whose state is `Held`, and `NotDoneBefore` follows `Holds` links, so a held step's tip names the gate under "Waits on". In `src/Salon.UI/Plane/`, a `Holds` link counts as a wait between two steps: `PlaneTree` places the held step below the gate, `PlaneRouter` routes the link, no line from what holds the plan runs into a held step, and the scene of a step or of a step's task shows the proxy of the gate or of a held step as the scene shows the proxy of an after. A `Holds` link is drawn with a dash of its own, told from a waiting `ComesBefore` link by shape, both between two steps and on the line to a proxy (`src/Salon.UI/wwwroot/salon.css`). `src/Salon.UI/WorldSession.cs` says "held by a gate" for the state and "holds" for the link. `src/Salon.Mock/Scenes.cs` adds a scene `held-by-gate`, a running plan with a gate shown, a held step with a done after, a held step with no after, a step after a held step, and a later gate. `docs/salon/manual/page.md` says what the page shows of a reached gate and lists the new scene. First-tier tests in `tests/Salon.Core.Tests/` hold that a step is held while the gate's landing is being checked, shown and approved, including while `Owed` is set; that a step with an unmet after, a gate, a `human` step and a `plan` step are not held; that nothing is held once the gate is ticked; that `Ready` is still empty at a reached gate; and that the world has a `Holds` link for each held step and none otherwise. First-tier tests in `tests/Salon.UI.Tests/` hold that `PlaneLayout` places a held step in a row below the gate, gives the `Holds` link a way, and leaves the places as the afters give them where nothing is held. The tests assert no wording. The step is looked at with `look` on the `held-by-gate` scene, light and dark, and the step's result says what was seen.
  Size: large. SAL-TK-267 (339,218 weighted tokens): merged.
- **b** **Look at the held steps.** The person looks at the `held-by-gate` scene and at a plan of their own that stands at a gate, and decides whether the tree makes plain which steps the gate holds.
  Landed 2026-12-10T02:32:16Z.

## Landings

- 2026-12-10T02:32:10Z gate b: approved by cowtrix.
- 2026-12-10T02:32:16Z gate b: landed.

## Escalations

Nothing went above the plan's owner.

## Budget

375,892 of 897,278 weighted tokens used: 339,218 by its tasks, 36,674 by its owner's turns.
- Approved with 897,278 weighted tokens by cowtrix.

## Friction

By task, as each task's log shows it:

- SAL-TK-267: review finding 1.
