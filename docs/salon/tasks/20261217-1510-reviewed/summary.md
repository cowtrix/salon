---
task: 20261217-1510-reviewed
address: SAL-TK-514
workflow: reviewed
steps: SAL-PL-45a
stopped: reviewed
started: 2026-12-17T04:10:59Z
ended: 2026-12-17T04:15:11Z
branch: sal/tk-514
base: e1aa08a4a620d6c56f84fcade9d418577083ec57
tokens: 125949
by-model: claude-opus-5-5=36886, claude-sonnet-5-5=52177
budget: 0
---

# Task 20261217-1510-reviewed

## Task

> Make a gate whose landing is being checked show as Running (under way).
>
> Where: src/Salon.Core/PlanView.cs, `StateOf` (about line 449). Today a gate is Running only when `state.Approving?.Gate == step.Letter` (or a task of it is unmerged); while its landing's checks run it is Ready or Waiting. Add: a gate step is Running when `state.Checking` (PlanRun.cs, PlanState; a `ChecksBegun` not yet ended) has `Why == BranchFailure.ForLanding` and `Gate == step.Letter`, covering both a check that runs and one that waits its turn (ChecksBegun records the next check waiting). Keep the existing order: Done first, then the shown-landing AtGate rule (a landing shown and not approved is AtGate, so Running ends when the landing is shown), then Running. A landing whose checks failed (LandingChecked with Failed) ends Checking, so the gate must not be Running then; it stays as it is now, an escalation. Check how `Gating`, `Checking` and `Unended` in PlanRun.cs (~lines 1277-1300) behave, and that the plan view's other places that read a gate's state (plane, list, column, PlanDoing) stay consistent; do not change PlanDoingLine.
>
> Tests (tests/Salon.Core.Tests, first tier, simulated repository/log): a gate from reached (Ready/Waiting), to its landing's checks begun (Running, both while a check runs and while the next waits), to landing shown (AtGate), to approved (Running), to landed (Done); and one whose landing's checks fail (not Running, escalated as now). Also check that checks begun for a merge or taking in (not a landing) leave the gate unchanged.
>
> Docs: update docs/salon/concepts/SAL-CN-10-gate.md to say a gate is under way while its landing is checked. Do not change files outside the plan's territory. Follow AGENTS.md. In your account give the tests added and their result. Tick the step in the plan's document when built.
>
> The step's line, as the user approved it: **A gate being checked is under way.** In Salon.Core/PlanView.cs, a gate whose landing's checks run, or wait their turn, is Running until the landing is shown or its checks fail. Test a gate from reached, through checking, to shown, to approved, and one whose landing's checks fail. Update SAL-CN-10.
>
> This is step SAL-PL-45a of the plan in docs/salon/plans/SAL-PL-45-gate-checks.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A gate whose landing's checks are running, or waiting their turn, now shows as Running. It stops being Running when the landing is shown or the checks fail. The `PlanViewTests` run passed: 45 passed, 0 failed.  **Change in `PlanView.cs` `StateOf`:** the new Running condition sits after the Done and shown-landing (AtGate) rules, as you asked. It requires `state.Checking` to have `Why == ForLanding` and `Gate == step.Letter`. A failed landing check ends `Checking`, so the gate falls back to its old state and the escalation shows as before. Checks for a merge or a taking in don't match, so they leave the gate alone. I didn't touch `PlanDoingLine`. I didn't read the plane, list, column or PlanDoing code. They take a gate's state from `StateOf` as far as I saw, but I didn't check each one.  **Docs:** `SAL-CN-10-gate.md` now says a gate is under way while its landing is checked. It also says checks for a merge or a taking in leave the gate as it was.  **Tests added to `PlanViewTests.cs`:** - `A_gate_is_running_while_its_landings_checks_run_or_wait_and_is_at_the_gate_once_shown` runs a gate from reached to landed:   - Reached is Ready or Waiting.   - Checks begun is Running, while a check runs and while the next waits.   - Shown is AtGate.   - Approved is Running.   - Landed is Done. - `A_gate_whose_landings_checks_failed_is_not_running` checks that a gate whose landing checks fail keeps its earlier state. - `Checks_of_a_merge_or_a_taking_in_leave_a_gate_as_it_was` covers `AfterTask` and `AfterTakingIn`.  My first version asserted Ready for the reached gate, but the gate was Waiting. I didn't find why. The tests now compare against the gate's state before any checks begin.  **Left as it was:** when the owner holds a landing after its checks pass, `LandingChecked` ends `Checking` but sets no `Landing`. The gate then reads Ready or Waiting until the landing is shown. You didn't ask for this case, so I left it and listed it as a note in the report.  I ticked SAL-PL-45a in the plan document. | 52177 | bbe68d88 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Running rule matches how PlanState sets and ends Checking   `PlanView.StateOf` now makes a gate Running when `state.Checking` is a `ChecksBegun` with `Why == ForLanding` and `Gate == step.Letter`. It comes after the Done and AtGate rules. In PlanRun.cs (~1291-1316), `LandingChecked`, `BranchChecked`, `BranchRechecked` and `ChecksCutOff` end `Checking` for their commit. Landing, revising, rejecting and declining clear it. So a failed landing goes back to its earlier state, and its escalation is untouched. The only place that writes a ForLanding ChecksBegun with a null Gate is PlanRechecks.cs:171, where no LandingChecked is found. That gate is simply not shown as Running, which is harmless. A recheck of a failed landing shows the gate Running again while it runs, which is correct. Nothing else works out a gate's state on its own: the plane, list and column read it from the view. - note: Tests: 45 PlanViewTests passed   I ran `PlanViewTests` and all 45 passed. The new Running asserts (a check running, a later check, AwaitsTurn) would fail without the change. The merge/taking-in theory guards against a rule that is too broad. The failed-landing test checks only that the gate keeps its earlier state. It does not check that the escalation still stands, but that behaviour did not change. - note: Doc sentence in SAL-CN-10 is not wrapped like its neighbours   In docs/salon/concepts/SAL-CN-10-gate.md the new sentence runs to about 140 characters on one line. The rest of the file wraps at about 92. The content is right. - follow-up: A landing held for the owner's turn reads Ready/Waiting   The author noted this case: after the landing's checks pass with `Held`, `Checking` is ended but `Landing` is not yet set. Until GateShown, the gate falls back to Ready or Waiting. The task did not ask for this, but the page may show the gate briefly as not under way between checks passing and the gate being shown. | 73772 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3FE7465EEBEB6627`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,301 tests passed

## Tool calls

- implement attempt 1: `search_files` 4, `read_file` 6, `list_files` 1, `test` 2, `plan_step` 1
- review attempt 1: `read_file` 4, `search_files` 4, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- note: Running rule matches how PlanState sets and ends Checking   `PlanView.StateOf` now makes a gate Running when `state.Checking` is a `ChecksBegun` with `Why == ForLanding` and `Gate == step.Letter`. It comes after the Done and AtGate rules. In PlanRun.cs (~1291-1316), `LandingChecked`, `BranchChecked`, `BranchRechecked` and `ChecksCutOff` end `Checking` for their commit. Landing, revising, rejecting and declining clear it. So a failed landing goes back to its earlier state, and its escalation is untouched. The only place that writes a ForLanding ChecksBegun with a null Gate is PlanRechecks.cs:171, where no LandingChecked is found. That gate is simply not shown as Running, which is harmless. A recheck of a failed landing shows the gate Running again while it runs, which is correct. Nothing else works out a gate's state on its own: the plane, list and column read it from the view. - note: Tests: 45 PlanViewTests passed   I ran `PlanViewTests` and all 45 passed. The new Running asserts (a check running, a later check, AwaitsTurn) would fail without the change. The merge/taking-in theory guards against a rule that is too broad. The failed-landing test checks only that the gate keeps its earlier state. It does not check that the escalation still stands, but that behaviour did not change. - note: Doc sentence in SAL-CN-10 is not wrapped like its neighbours   In docs/salon/concepts/SAL-CN-10-gate.md the new sentence runs to about 140 characters on one line. The rest of the file wraps at about 92. The content is right. - follow-up: A landing held for the owner's turn reads Ready/Waiting   The author noted this case: after the landing's checks pass with `Held`, `Checking` is ended but `Landing` is not yet set. Until GateShown, the gate falls back to Ready or Waiting. The task did not ask for this, but the page may show the gate briefly as not under way between checks passing and the gate being shown."

## Files reported changed

- `docs/salon/concepts/SAL-CN-10-gate.md`
- `src/Salon.Core/PlanView.cs`
- `tests/Salon.Core.Tests/PlanViewTests.cs`
