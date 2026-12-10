---
task: 20261210-1157-plan
address: SAL-TK-266
workflow: plan
stopped: gate
started: 2026-12-10T00:57:03Z
ended: 2026-12-10T01:02:23Z
branch: sal/tk-266
base: 1a009b7bbff3bac7b83adbb706d61ebbe5282e0f
tokens: 407446
by-model: claude-opus-5-5=105672, claude-sonnet-5-5=196102
budget: 0
---

# Task 20261210-1157-plan

## Task

> Show on the page what a reached gate holds.
>
> The person, 2026-12-10: "I feel like the dependency tree here in the plane plan-view is not quite clear on this gate. It seems, with the current tree hierarchy, that the gate connects to the end-point, but doesn't connect to any of the other f-w steps, so that those should execute in parallel or at least not be blocked by that gate."
>
> What is so now: SAL-CN-10 says a plan at a gate starts no step. PlanSchedule.Ready in src/Salon.Core/PlanRun.cs returns nothing while PlanSchedule.Reached finds a gate, so that what a landing shows does not grow. The plane's plan view draws only the links a step's afters give (PlanTree.Of and PlaneLayout in src/Salon.UI/Plane/), and PlanView in src/Salon.Core/PlanView.cs gives a step held only by a reached gate the state Waiting, the same as one whose afters are unmet. So in SAL-PL-21, at gate x, steps SAL-PL-21f and SAL-PL-21n have every after met and are held only by the gate, yet the tree shows x leading only to the plan's end and nothing tells the person why they wait.
>
> Wanted: while a gate is reached (its landing being checked, shown, or approved and not yet merged), a step that would otherwise be ready is shown as held by that gate, both in its state (and what the page says of it, in a tip of a few words) and in the tree, for example a link of its own kind from the gate to each held step. A step waiting on an unmet after stays shown as it is. Steps' afters, scheduling and the hold itself do not change. SAL-CN-10 or docs/salon/manual/page.md says what the page shows. Tests are first tier, of the view and layout's computed behaviour, not of wording. Look at the page with look on a mock scene that has a reached gate with a step it holds; add one to src/Salon.Mock/Scenes.cs if none has.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | passed: I wrote the plan `SAL-PL-24` in `docs/salon/plans/SAL-PL-24-a-reached-gate-shows-what-it-holds.md`. It changes no code and asks you no questions.  **The steps** - **a:** a step that only the reached gate keeps from starting shows as "held by a gate". The tree gets a dashed link from the gate to that step, and the step's tip names the gate under "Waits on". The step also adds a `held-by-gate` mock scene, updates `docs/salon/manual/page.md` and adds first-tier tests. - **b (gate):** you look at the scene, and at a plan of your own that stands at a gate.  **Choices to check before you approve** - **Held steps move down.** While the gate is reached, each held step and the steps after it sit below the gate, then move back once the gate lands. The alternative was to keep them in place and draw links across or upwards, which the current tree drawing cannot do. - **When steps count as held:** whenever the gate is reached. Besides your three cases, that covers a gate waiting for tasks to finish, failed landing checks and a landing sent back for revision. - **Other holds on the plan's branch:** a held step still shows as held if the branch also has a conflict or a failed check. Otherwise the marking would disappear partway through a landing. - **Where it is documented:** `page.md`, not SAL-CN-10, because the gate's rule does not change.  The gate's own state does not change, so a gate whose landing is still being checked will look "waiting" while its links show what it holds.  I did not run `salon plan check` (salon runs it next), and I have not seen the proposed tree drawn. The main risk is that a dashed link from the gate shares part of its path with a solid link and becomes hard to read, so step a has to check that with `look`. | 179101 | f2b600d3 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - SAL-PL-24a has no size mark, so it counts as the middle size, but its text describes a large step. It adds a member to `PlanSchedule` and changes `Ready` (`src/Salon.Core/PlanRun.cs`). It adds a step state and `HeldBy` (`PlanView.cs`) and a new `LinkKind.Holds`, which `NotDoneBefore` follows (`WorldView.cs`). In `src/Salon.UI/Plane/` it changes `PlaneTree` row placement, `PlaneRouter` routing, `Flow` and proxies. It also changes `salon.css` (a new dash), `WorldSession.cs` (wording), adds a new mock scene and updates `docs/salon/manual/page.md`. It adds first-tier tests in two test projects and a light and dark look. That is more than SAL-PL-19h, which was marked `large` for the router alone. Mark SAL-PL-24a `large`, or split it, for example into a Core step (schedule, view and world link) and a page step after it (layout, router, styles, wording, scene, docs). | 96678 |  |
| plan | 2 | claude-sonnet-5-5 | passed: I've marked `SAL-PL-24a` as `large`, which was the review's only objection, and updated the plan note and change description. I'm just finishing the step's result now.  I marked step `SAL-PL-24a` in `docs/salon/plans/SAL-PL-24-a-reached-gate-shows-what-it-holds.md` as `large`, and changed nothing else in the plan. The review also offered splitting it into a Core step and a page step. I kept it as one, so that the new held state and link don't land before the page can draw and word them.  I couldn't run `salon plan check` or any build or test, as this step has no shell; salon runs the plan check next. | 17001 | e601896d |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: pass | 114666 |  |

## Checks

- check attempt 1: `plans` exited 0
- check attempt 2: `plans` exited 0

## Tool calls

- plan attempt 1: `plan_note` 1
- plan attempt 2: `plan_note` 1

## Loops

- review back to plan, iteration 1

## Friction

- nothing new: plan attempt 2: changed no file that its earlier attempts had not; 17001 weighted tokens

## Files reported changed

- `docs/salon/plans/SAL-PL-24-a-reached-gate-shows-what-it-holds.md`
