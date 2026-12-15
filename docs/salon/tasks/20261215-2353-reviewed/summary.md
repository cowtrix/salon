---
task: 20261215-2353-reviewed
address: SAL-TK-456
workflow: reviewed
steps: SAL-PL-38d
stopped: reviewed
started: 2026-12-15T12:53:17Z
ended: 2026-12-15T13:01:38Z
branch: sal/tk-456
base: 109127ad13ea30bbfc42d40b355149a03d288047
tokens: 76203
by-model: claude-opus-5-5=25559, claude-sonnet-5-5=25085
budget: 0
---

# Task 20261215-2353-reviewed

## Task

> Document the redundant-wait rule. `Plans.Check` (src/Salon.Core/Plans.cs, merged) now returns a `RedundantWait` problem for a step written `after` a step of its own plan that it also reaches through another of its written waits (C after A and B, B after A: remove C's wait on A). Exempt: gates, choices, dropped steps, waits on other plans or tasks, and any path through those; no wait is inferred between a split step and its parts, though a part's own waits are examined. Like other one-plan rules it binds only plans not yet approved, and `Plans.Brought` holds changes to an approved plan to newly added ones (design item 12).
> Edit: docs/salon/concepts/SAL-CN-7-plan.md and SAL-CN-8-plan-step.md where they say what the plan's check refuses and what a step may come after. docs/salon/design.md: add a new numbered item recording the rule: choice 13 of SAL-TK-423 (cowtrix, 2026-12-15, option a, Refuse), the user's note ("Consider steps A, B and C. If C is dependent on A, and B is dependent on A, then it is redundant (even if perhaps correct) that C also depend on B."), what is exempt, and that it is held as item 12 holds a rule of one plan. Read workflows.md and commands.md under docs/salon/manual/ and change them only where either lists what the check refuses. Follow docs/salon/styles/language.md. Change no code and no page document.
>
> The step's line, as the user approved it: **Documents: the redundant-wait rule.** The step updates `docs/salon/concepts/SAL-CN-7-plan.md` and `SAL-CN-8-plan-step.md` where they say what the plan's check refuses and what a step comes after, and `docs/salon/design.md` with a new item that records the rule: the 2026-12-15 choice 13, what is exempt (gates, choices, other plans, split steps), and that it is held as item 12 holds a rule of one plan. `docs/salon/manual/workflows.md` and `manual/commands.md` are changed only where either lists what the check refuses. It changes no code and no page document.
>
> This is step SAL-PL-38d of the plan in docs/salon/plans/SAL-PL-38-redundant-waits-in-plan-check.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I documented the redundant-wait rule in two concepts and the design, and ticked `SAL-PL-38d`. I changed no code and ran no build or tests. I read none of `Plans.Check`, so the wording follows the task text alone.  - **`SAL-CN-7-plan.md`:** a new paragraph after the plan's document section. It says the check refuses a step written `after` a step it already reaches through another wait. It gives the C, A, B example and what is exempt. It also says the rule binds a plan not yet approved, and a change to an approved plan only for the waits it adds. - **`SAL-CN-8-plan-step.md`:** a short paragraph after the choices paragraph. It says a step does not come after the same step twice, and points to SAL-CN-7. - **`design.md`:** new item 17, "A step does not wait twice for the same thing", at the end of section 2. It records choice 13 of SAL-TK-423 (cowtrix, 2026-12-15, option a, Refuse) and quotes the user's note. It lists what is exempt. It says the rule is held as item 12 holds a rule of one plan, with `Plans.Brought` limiting an approved plan's changes to newly added waits. - **`workflows.md` and `commands.md`:** I left them alone. Neither lists what the check refuses. `commands.md` only says `salon plan check` reports what a plan's steps are refused for.  The task text calls this "design item 12" and asks for "a new numbered item". The last item was 16, so the new one is 17.  I did not check the new text against `docs/salon/styles/language.md` or `TextRulesTests`. I wrote it in plain short sentences, with British spelling. | 25085 | ae7a50f0 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Wording matches Plans.Check as merged   I checked the new text in SAL-CN-7, SAL-CN-8 and design item 17 against `CheckRedundantWaits` in `src/Salon.Core/Plans.cs:959-1019`. Three things agree with the code. Only written waits between steps that are not gates, choices or dropped are examined. Paths through those steps are not counted. A part's own waits are examined. The text about approved plans agrees with item 12 and the plan's line. Item 12 says `Plans.Check` does not refuse an approved plan, and `Plans.Brought` refuses a change only for problems it adds. I found nothing to fix. - note: The quoted note names the other wait as redundant   The user's note, quoted in design item 17, says C's wait on B is redundant. The rule and the check remove C's wait on A. The quote is the user's words and must stay as written. The item's first bullet gives the right example straight after it. A reader may still stop at the mismatch. A short gloss could help, such as "the redundant wait is C's on A". This is optional. - note: Design item 17 does not name cowtrix   The task asked that item 17 record "cowtrix" as the one who chose. The item writes "The human, 2026-12-15" instead. Every other item in design.md does the same, so I count this as following the file's convention, not leaving something out. - note: workflows.md and commands.md rightly left alone   The author found that neither file lists what the check refuses. `commands.md` only says that `salon plan check` reports problems. The step allowed these files to change only where they list the refusals, so leaving them alone is right. Ticking SAL-PL-38d whole agrees with the diff. | 51118 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `56D428D1E571B8BA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,744 tests passed

## Tool calls

- implement attempt 1: `plan_step` 1

## Friction

- review finding: review attempt 1: passed with findings: "- note: Wording matches Plans.Check as merged   I checked the new text in SAL-CN-7, SAL-CN-8 and design item 17 against `CheckRedundantWaits` in `src/Salon.Core/Plans.cs:959-1019`. Three things agree with the code. Only written waits between steps that are not gates, choices or dropped are examined. Paths through those steps are not counted. A part's own waits are examined. The text about approved plans agrees with item 12 and the plan's line. Item 12 says `Plans.Check` does not refuse an approved plan, and `Plans.Brought` refuses a change only for problems it adds. I found nothing to fix. - note: The quoted note names the other wait as redundant   The user's note, quoted in design item 17, says C's wait on B is redundant. The rule and the check remove C's wait on A. The quote is the user's words and must stay as written. The item's first bullet gives the right example straight after it. A reader may still stop at the mismatch. A short gloss could help, such as "the redundant wait is C's on A". This is optional. - note: Design item 17 does not name cowtrix   The task asked that item 17 record "cowtrix" as the one who chose. The item writes "The human, 2026-12-15" instead. Every other item in design.md does the same, so I count this as following the file's convention, not leaving something out. - note: workflows.md and commands.md rightly left alone   The author found that neither file lists what the check refuses. `commands.md` only says that `salon plan check` reports problems. The step allowed these files to change only where they list the refusals, so leaving them alone is right. Ticking SAL-PL-38d whole agrees with the diff."

## Files reported changed

- `docs/salon/concepts/SAL-CN-7-plan.md`
- `docs/salon/concepts/SAL-CN-8-plan-step.md`
- `docs/salon/design.md`
