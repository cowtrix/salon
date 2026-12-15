---
plan: SAL-PL-38
outcome: finished
approved: 2026-12-15T12:21:55Z
ended: 2026-12-15T13:14:13Z
branch: sal/pl-38
into: main
base: 3dd65baedc5e66ceb2f2b11e5e98b30cb8caaa4c
tokens: 393913
budget: 1991693
---

# Plan SAL-PL-38

Finished: its last gate, e, landed in main.

## Steps

- **a** **Plan check: redundant wait refused.** In `src/Salon.Core/Plans.cs`, `PlanProblemCode` gains `RedundantWait`, and `Plans.Check` returns one problem for each wait of a step on a letter of its own plan that the step also reaches through another of its written waits, as set out under "The author's choices" (which waits count, exempt steps, parts, the shortest path and the wording). A wait on a letter that is a gate, a choice or dropped, and a step that is a gate or a choice, are not examined, and nor is a path through one. A circle is left to `Circles` and a wait on an unknown letter to `UnknownStep`: the new rule does not repeat them and does not loop on a circle. Tests in `tests/Salon.Core.Tests/PlanTests.cs` catch: C after A and B with B after A is refused naming A and the path; a path of three steps is named whole; the same with a gate or a choice between is not refused, and C written as a gate is not refused; two plans' steps and a wait on another plan are not examined; C after B and A where B is not after A is not refused; a part's redundant wait is refused. The step runs `Plans.Check` on no plan file of the repository, and says in its account which plans of `docs/salon/plans/` it believes are now refused, from reading their `Steps` lines.
  Size: unmarked. SAL-TK-452 (166,998 weighted tokens): merged.
- **b** **Approved plans may keep redundant waits.** In `tests/Salon.Engine.Tests/ApprovedPlanRulesTests.cs`, a test shows a plan approved before the rule with a redundant wait is not refused by `salon plan check` or the `plans` check, and a change to an approved plan that adds one is refused by `Plans.Brought` while one that leaves an old one alone is not. The case of a plan not yet approved is tested in `SAL-PL-38a` and is not repeated. It follows the file's existing tests for a title too long. It changes no other file.
  Size: small. SAL-TK-454 (71,208 weighted tokens): merged.
- **c** **Planner texts: no redundant waits.** In `src/Salon.Core/Texts/plan.md`, one line under "Steps" says that a step does not come after a step that it already comes after through another, names the check's refusal of it, and says to leave the earlier step out; the example is the note's: C after A and B, B after A, C writes `after b`. `review-plan.md`, `owner.md` and `desk-plan-rewrite.md` are changed only where they tell an agent how to write or judge `after`. Each changed template passes `tests/Salon.Core.Tests/TextRulesTests.cs` and `docs/salon/styles/language.md`; no test is written for wording.
  Size: small. SAL-TK-455 (61,435 weighted tokens): merged.
- **d** **Documents: the redundant-wait rule.** The step updates `docs/salon/concepts/SAL-CN-7-plan.md` and `SAL-CN-8-plan-step.md` where they say what the plan's check refuses and what a step comes after, and `docs/salon/design.md` with a new item that records the rule: the 2026-12-15 choice 13, what is exempt (gates, choices, other plans, split steps), and that it is held as item 12 holds a rule of one plan. `docs/salon/manual/workflows.md` and `manual/commands.md` are changed only where either lists what the check refuses. It changes no code and no page document.
  Size: small. SAL-TK-456 (76,203 weighted tokens): merged.
- **e** **Redundant-wait check landed.** The person reads the rule, its problem's wording and the planner's text before it lands, and says whether the wording is plain.
  Landed 2026-12-15T13:14:13Z.

## Landings

- 2026-12-15T13:14:08Z gate e: approved by cowtrix.
- 2026-12-15T13:14:13Z gate e: landed.

## Escalations

Nothing went above the plan's owner.

## Budget

393,913 of 1,991,693 weighted tokens used: 375,844 by its tasks, 18,069 by its owner's turns.
- Approved with 1,991,693 weighted tokens by cowtrix.

## Friction

By task, as each task's log shows it:

- SAL-TK-452: waited 1, review finding 1.
- SAL-TK-454: waited 1, review finding 1.
- SAL-TK-455: review finding 1.
- SAL-TK-456: review finding 1.
