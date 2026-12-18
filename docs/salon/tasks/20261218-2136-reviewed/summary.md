---
task: 20261218-2136-reviewed
address: SAL-TK-564
workflow: reviewed
stopped: gate
started: 2026-12-18T10:36:37Z
ended: 2026-12-18T10:57:58Z
branch: sal/tk-564
base: 4d505388feb81b098d6284e983b1a42b6fed6383
tokens: 435440
by-model: claude-opus-5-5=52605, claude-sonnet-5-5=330230
budget: 0
---

# Task 20261218-2136-reviewed

## Task

> A plan has at most 26 steps, lettered a to z.
>
> The person, 2026-12-18: "We should perhaps consider the choice to letter plan steps alphabetically a-z being a suggestion on restraint on plan size as well - if a plan needs more than 26 steps, it's probably more than one plan."
>
> Why: Nova's NOV-PL-3 reached its approval gate with 53 steps lettered from NOV-PL-3b to NOV-PL-3cj, out of order, because revisions kept old letters and gave new steps new ones (NOV-PL-3h comes before NOV-PL-3e, and there is no NOV-PL-3a). A reader cannot tell a step's place or count the plan from its letters. Read `docs/salon/tasks/20261218-2130-plan-size/summary.md` first.
>
> What to change:
> - The plan check refuses a plan with more than 26 steps and choices together, or with a letter outside a to z. The refusal says how many steps the plan has and that work of this size is more than one plan: propose several plans, each with its own address.
> - What a planner is told (`src/Salon.Core/Texts/`: the plan and plan-review texts, and wherever step letters are explained) says the limit and what to do past it.
> - A plan's steps are lettered in order. Where a planner revises a plan before it is approved, the steps are lettered again a, b, c in their order, and `after` follows. Once a plan is approved, a step's letter is its address in commits, ticks and logs: decide whether a plan change (SAL-CN-11) may still re-letter, and say which in your last message.
> - A plan already past z, approved or not, keeps working: it is read, shown, ticked and landed as now. Only a new plan, or a plan change that adds steps past the limit, is refused.
> - Change SAL-CN-7 (plan), SAL-CN-8 (plan step) and SAL-CN-11 (plan change) to say the rule, in the same commit.
>
> Lettering is in `src/Salon.Core/Addresses.cs`, `PlanStepTool.cs` and the plan check's callers; find the rest.
>
> Tests: first tier, per AGENTS.md "What to test": one for the refusal, one for a plan past z that still reads, one for re-lettering. No process tests.
>
> Not in scope: splitting NOV-PL-3, and the plan view at large sizes (another task).

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | failed: The task asks for SAL-CN-7, SAL-CN-8 and SAL-CN-11 to change in the same commit, but this step may write only `src/**` and `tests/**`; an edit to `docs/salon/concepts/SAL-CN-7-plan.md` was refused. I should have caught this before starting on the code.  To fix: start the task again with `docs/salon/concepts/**` writable, or drop the concept bullet.  Notes for the next attempt (none built or tested): - Keep the limit out of `Plans.Check`, which would refuse unapproved plans already past z. Use a separate rule (refuse when steps and choices, parts not counted, exceed 26 and outnumber what was there; refuse new letters outside a-z unless the old plan had some). Call it from `Plans.Report`, `Engine/PlanChanges.Read` and `PlanAddressing`. `salon plan check` and `approve` then would not refuse a hand-addressed large plan. - Re-lettering: the planner does it, and `Plans.Report` refuses letters out of order, except where a step is ticked, another plan waits on a step, or the plan is already past the limit. - Proposed: a plan change never re-letters an approved plan. - `StepLetters.Alphabet` skips i, l, o, and `plan.md` forbids them, leaving 23 single letters. Use a-z and update `PlanTests`. - Update `plan.md`, `review-plan.md`, `owner-tool-propose-change.md`. - Open: a choice added at a gate (`GateAdditions.FreeLetter`) still goes to `aa` on a full plan.  Concept text: - CN-7: "A plan has at most 26 steps and choices together, lettered a to z in the order written. Work that needs more is more than one plan. A plan already past z is read, shown, ticked and landed as any other; only what adds steps to it is refused." - CN-8: "Before approval a rewrite letters steps again in order; from approval a step's letter is its address and does not change." - CN-11: "A change re-letters nothing, gives a new step an unused letter, and adds no step past 26." | 160920 |  |
| implement | 2 | claude-sonnet-5-5 | passed: A plan is now limited to 23 steps and choices together, one for each letter of the alphabet without `i`, `l` and `o`. Parts don't count, and plans already past 23 keep working. The build passes, and the first-tier tests I selected pass across all five test projects.  **What is refused** - **Planning task:** its `plans` check refuses a new plan over 23, or with a new two-letter or other non-standard letter. The refusal gives the count and says to propose several plans, each with its own address. - **Plan change or choice added at a gate:** refused if it takes a plan past 23, or adds steps to one already past it. `FreeLetter` now skips `i`, `l` and `o` too. - **Letters out of order:** a planning task's check also refuses these, so the planner re-letters and updates `after`. It doesn't where a step is ticked, another plan waits on a step, or the plan is already past 23.  The rule is in the new `src/Salon.Core/PlanSize.cs`, and the planner, plan-review, plan-change and show-at-gate texts now state the limit. A planner can't give out addresses, so its text says to name the other plans and write only the first.  **Re-lettering after approval:** a plan change never re-letters an approved plan. A new step takes an unused letter.  **What's left** - **Hand-written plans:** `salon plan check`, `salon plan approve` and `salon plan address` don't apply the limit. From the document alone they can't tell a new plan from one that already existed. That's why this is "partly done". - **NOV-PL-3:** if it is sent back at its approval gate, the task that wrote it still counts it as new. The revision will be refused until it is split. - **Not tested:** no test runs the gate-choice or plan-change refusal end to end, only the rule they call. I ran no process tests.  **Concepts** (for the docs task) - **SAL-CN-7 (plan):** "A plan has at most 23 steps and choices together, one for each letter from a to z without i, l and o. Parts do not count. Work that needs more is more than one plan, each with its own address. A plan already past 23 is read, shown, ticked and landed as any other; only a new plan, or a change that adds steps to it, is refused." - **SAL-CN-8 (plan step):** "Steps and choices are lettered in the order written. Before approval a revision letters them again, and `after` and `at` follow. A letter is kept where a step is ticked, another plan waits on a step, or the plan is already past 23. From approval a step's letter is its address and does not change." - **SAL-CN-11 (plan change):** "A change re-letters nothing. A new step takes a letter that no step or choice has. A change adds no step past 23." | 169310 | a6d2a9f8 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Hand-written plans escape the 23-step limit   `Plans.Oversize` is called only from the planning task's `plans` check (`Plans.Report`), `PlanChanges` and `GateShowing.Refusals`. A plan written by hand and approved with `salon plan approve` is not refused. This gap is defensible: `approve` cannot tell a new plan from one already past z that must still be approved, and NOV-PL-3 is one of those. The author reported it. A later task could refuse at `salon plan address` time, or record the plan's size when it is first addressed. - follow-up: Choice at gate still gets a two-letter letter   `Plans.FreeLetter` (`GateAdditions.cs:77`) still returns `aa` on a full plan, and the call is then refused by `Oversize` in `GateShowing.Refusals`. The refusal is what the note asked for. The two-letter letter is never written, but the doc comment has to explain it. Refusing the choice before `FreeLetter` is called would be clearer. - unverified: Gate and plan-change refusal not run end to end   The new tests call `Plans.Oversize` directly on a `FreeLetter` choice. No test goes through `GateShowing.Add` or `PlanChanges` to show that the refusal reaches the owner. I read both call sites and the wiring is right: `was` is the standing document and `after` is the changed one. | 105210 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `0043A8C18ABB9E01`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,536 tests passed

## Tool calls

- implement attempt 1: `read_file` 23, `search_files` 21, `list_files` 2, 2 refused
- implement attempt 2: `read_file` 24, `search_files` 23, `build` 1, `test` 2
- review attempt 1: `read_file` 7, `search_files` 7, `test` 1

## Escalations

- implement: Cannot be done as asked: The task asks for SAL-CN-7, SAL-CN-8 and SAL-CN-11 to change in the same commit, but this step may write only `src/**` and `tests/**`; an edit to `docs/salon/concepts/SAL-CN-7-plan.md` was refused. I should have caught this before starting on the code.

To fix: start the task again with `docs/salon/concepts/**` writable, or drop the concept bullet.

Notes for the next attempt (none built or tested):
- Keep the limit out of `Plans.Check`, which would refuse unapproved plans already past z. Use a separate rule (refuse when steps and choices, parts not counted, exceed 26 and outnumber what was there; refuse new letters outside a-z unless the old plan had some). Call it from `Plans.Report`, `Engine/PlanChanges.Read` and `PlanAddressing`. `salon plan check` and `approve` then would not refuse a hand-addressed large plan.
- Re-lettering: the planner does it, and `Plans.Report` refuses letters out of order, except where a step is ticked, another plan waits on a step, or the plan is already past the limit.
- Proposed: a plan change never re-letters an approved plan.
- `StepLetters.Alphabet` skips i, l, o, and `plan.md` forbids them, leaving 23 single letters. Use a-z and update `PlanTests`.
- Update `plan.md`, `review-plan.md`, `owner-tool-propose-change.md`.
- Open: a choice added at a gate (`GateAdditions.FreeLetter`) still goes to `aa` on a full plan.

Concept text:
- CN-7: "A plan has at most 26 steps and choices together, lettered a to z in the order written. Work that needs more is more than one plan. A plan already past z is read, shown, ticked and landed as any other; only what adds steps to it is refused."
- CN-8: "Before approval a rewrite letters steps again in order; from approval a step's letter is its address and does not change."
- CN-11: "A change re-letters nothing, gives a new step an unused letter, and adds no step past 26."

## What the human did

- after implement escalated, had implement run again: Two changes to the task, from the person (2026-12-18): 1. The concepts are not yours to write: this step may write only src/** and tests/**, as AGENTS.md says. Leave SAL-CN-7, SAL-CN-8 and SAL-CN-11 alone and give in your last message, under "Concepts", the words each should now say. A docs task will make that change. 2. Keep the alphabet: step letters still skip i, l and o (Addresses.Alphabet). The limit is therefore 23 steps and choices together, the single letters of that alphabet, not 26. The texts and the refusal say 23. A choice added at a gate (GateAdditions.FreeLetter) on a full plan is refused with the same reason, not given a two-letter address. Your notes from attempt 1 stand otherwise.

## Friction

- refused: implement attempt 1: `edit_file` refused once: "This path is outside where the step may write, or protected."
- refused: implement attempt 1: `cannot_do` refused once: "Give the reason in at most 2000 characters."
- stopped: implement attempt 1: escalated: "Cannot be done as asked: The task asks for SAL-CN-7, SAL-CN-8 and SAL-CN-11 to change in the same commit, but this step may write only `src/**` and `tests/**`; an edit to `docs/salon/concepts/SAL-CN-7-plan.md` was refused. I should have caught this before starting on the code.  To fix: start the task again with `docs/salon/concepts/**` writable, or drop the concept bullet.  Notes for the next attempt (none built or tested): - Keep the limit out of `Plans.Check`, which would refuse unapproved plans already past z. Use a separate rule (refuse when steps and choices, parts not counted, exceed 26 and outnumber what was there; refuse new letters outside a-z unless the old plan had some). Call it from `Plans.Report`, `Engine/PlanChanges.Read` and `PlanAddressing`. `salon plan check` and `approve` then would not refuse a hand-addressed large plan. - Re-lettering: the planner does it, and `Plans.Report` refuses letters out of order, except where a step is ticked, another plan waits on a step, or the plan is already past the limit. - Proposed: a plan change never re-letters an approved plan. - `StepLetters.Alphabet` skips i, l, o, and `plan.md` forbids them, leaving 23 single letters. Use a-z and update `PlanTests`. - Update `plan.md`, `review-plan.md`, `owner-tool-propose-change.md`. - Open: a choice added at a gate (`GateAdditions.FreeLetter`) still goes to `aa` on a full plan.  Concept text: - CN-7: "A plan has at most 26 steps and choices together, lettered a to z in the order written. Work that needs more is more than one plan. A plan already past z is read, shown, ticked and landed as any other; only what adds steps to it is refused." - CN-8: "Before approval a rewrite letters steps again in order; from approval a step's letter is its address and does not change." - CN-11: "A change re-letters nothing, gives a new step an unused letter, and adds no step past 26.""
- waited: implement attempt 1: the escalation stood 3 min until it was acted on
- review finding: review attempt 1: passed with findings: "- follow-up: Hand-written plans escape the 23-step limit   `Plans.Oversize` is called only from the planning task's `plans` check (`Plans.Report`), `PlanChanges` and `GateShowing.Refusals`. A plan written by hand and approved with `salon plan approve` is not refused. This gap is defensible: `approve` cannot tell a new plan from one already past z that must still be approved, and NOV-PL-3 is one of those. The author reported it. A later task could refuse at `salon plan address` time, or record the plan's size when it is first addressed. - follow-up: Choice at gate still gets a two-letter letter   `Plans.FreeLetter` (`GateAdditions.cs:77`) still returns `aa` on a full plan, and the call is then refused by `Oversize` in `GateShowing.Refusals`. The refusal is what the note asked for. The two-letter letter is never written, but the doc comment has to explain it. Refusing the choice before `FreeLetter` is called would be clearer. - unverified: Gate and plan-change refusal not run end to end   The new tests call `Plans.Oversize` directly on a `FreeLetter` choice. No test goes through `GateShowing.Add` or `PlanChanges` to show that the refusal reaches the owner. I read both call sites and the wiring is right: `was` is the standing document and `after` is the changed one."

## Files reported changed

- `src/Salon.Core/Addresses.cs`
- `src/Salon.Core/GateAdditions.cs`
- `src/Salon.Core/PlanSize.cs`
- `src/Salon.Core/Plans.cs`
- `src/Salon.Core/Texts/owner-tool-propose-change.md`
- `src/Salon.Core/Texts/owner-tool-show-at-gate.md`
- `src/Salon.Core/Texts/plan.md`
- `src/Salon.Core/Texts/review-plan.md`
- `src/Salon.Engine/GateShowing.cs`
- `src/Salon.Engine/PlanAddressing.cs`
- `src/Salon.Engine/PlanChanges.cs`
- `tests/Salon.Core.Tests/PlanWorkflowTests.cs`
