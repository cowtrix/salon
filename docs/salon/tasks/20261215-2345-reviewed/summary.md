---
task: 20261215-2345-reviewed
address: SAL-TK-454
workflow: reviewed
steps: SAL-PL-38b
stopped: reviewed
started: 2026-12-15T12:45:51Z
ended: 2026-12-15T12:58:51Z
branch: sal/tk-454
base: 109127ad13ea30bbfc42d40b355149a03d288047
tokens: 71208
by-model: claude-opus-5-5=23318, claude-sonnet-5-5=24572
budget: 0
---

# Task 20261215-2345-reviewed

## Task

> Add tests to tests/Salon.Engine.Tests/ApprovedPlanRulesTests.cs only; change no other file. Follow that file's existing tests for a title too long. `Plans.Check` now has a `RedundantWait` problem code (src/Salon.Core/Plans.cs, merged from SAL-PL-38a); read it and its tests in tests/Salon.Core.Tests/PlanTests.cs first.
> Show: (1) a plan approved before the rule, holding a redundant wait (C after A and B, B after A), is not refused by `salon plan check` or by the `plans` check; (2) a change to an approved plan that adds a redundant wait for a step not already refused for one is refused by `Plans.Brought`; (3) a change that leaves an old redundant wait alone is not refused. Do not test the not-yet-approved case; SAL-PL-38a did. Do not change Plans.Binding or Plans.Brought. Build and run the tests before you finish.
>
> The step's line, as the user approved it: **Approved plans may keep redundant waits.** In `tests/Salon.Engine.Tests/ApprovedPlanRulesTests.cs`, a test shows a plan approved before the rule with a redundant wait is not refused by `salon plan check` or the `plans` check, and a change to an approved plan that adds one is refused by `Plans.Brought` while one that leaves an old one alone is not. The case of a plan not yet approved is tested in `SAL-PL-38a` and is not repeated. It follows the file's existing tests for a title too long. It changes no other file.
>
> This is step SAL-PL-38b of the plan in docs/salon/plans/SAL-PL-38-redundant-waits-in-plan-check.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I added two tests to `tests/Salon.Engine.Tests/ApprovedPlanRulesTests.cs` and changed no other file. The build passes and all 8 tests in `ApprovedPlanRulesTests` pass. I did not run the rest of the suite.  - **`An_approved_plan_is_not_refused_for_a_wait_that_is_now_redundant`**: a plan approved before the rule holds a redundant wait (c after a and b, b after a). Neither `salon plan check` nor the `plans` check refuses it. It follows the existing too-long-title test. - **`A_change_is_refused_for_a_redundant_wait_it_adds_and_not_for_one_that_was_there`**: on the same approved plan, a change adding step e after a and b is refused. A change adding e after c alone is not refused, and it is approved and lands. The old redundant wait on c is still in the plan, so that second case shows an old one is left alone.  I made the added step e a new step with a new letter, rather than editing c. This covers "a step not already refused for one" and avoids reusing c, which was already flagged.  I did not touch `Plans.Binding` or `Plans.Brought`, and I did not test the not-yet-approved case. I ticked `SAL-PL-38b` with `plan_step`. | 24572 | 4417239a |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Both tests depend on the exemption they claim to show   `RedundantText` (c after a and b, b after a) is refused by `Plans.Check` on its own, as the SAL-PL-38a tests show. So `An_approved_plan_is_not_refused_for_a_wait_that_is_now_redundant` passes only because `Plans.Binding` exempts approved plans; it would fail without that. `A_change_is_refused_for_a_redundant_wait_it_adds_and_not_for_one_that_was_there` uses a new letter, e. Because `Plans.Brought` tells problems apart by (code, letter), adding `e {after a, b}` is a new refusal. Adding `e {after c}` leaves the old RedundantWait on c, and that change is approved and lands. Both tests mirror the title-too-long tests line for line. Only ApprovedPlanRulesTests.cs changed, plus the tick of SAL-PL-38b in the plan's document. ApprovedPlanRulesTests ran: 8 passed. | 46636 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `56D428D1E571B8BA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,746 tests passed

## Tool calls

- implement attempt 1: `test` 2, `build` 1, `plan_step` 1
- review attempt 1: `test` 1

## Brought up to date

- 109127ad on sal/pl-38 merged into its work as 5d525b87, and its base from there

## Friction

- waited: 6 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- note: Both tests depend on the exemption they claim to show   `RedundantText` (c after a and b, b after a) is refused by `Plans.Check` on its own, as the SAL-PL-38a tests show. So `An_approved_plan_is_not_refused_for_a_wait_that_is_now_redundant` passes only because `Plans.Binding` exempts approved plans; it would fail without that. `A_change_is_refused_for_a_redundant_wait_it_adds_and_not_for_one_that_was_there` uses a new letter, e. Because `Plans.Brought` tells problems apart by (code, letter), adding `e {after a, b}` is a new refusal. Adding `e {after c}` leaves the old RedundantWait on c, and that change is approved and lands. Both tests mirror the title-too-long tests line for line. Only ApprovedPlanRulesTests.cs changed, plus the tick of SAL-PL-38b in the plan's document. ApprovedPlanRulesTests ran: 8 passed."

## Files reported changed

- `tests/Salon.Engine.Tests/ApprovedPlanRulesTests.cs`
