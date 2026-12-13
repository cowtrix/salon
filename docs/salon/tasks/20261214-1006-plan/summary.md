---
task: 20261214-1006-plan
address: SAL-TK-379
workflow: plan
stopped: gate
started: 2026-12-13T23:07:13Z
ended: 2026-12-13T23:10:28Z
branch: sal/tk-379
base: 81063194e12460ad19a6839140fcfd0204008f8d
tokens: 207689
by-model: claude-opus-5-5=78753, claude-sonnet-5-5=50183
budget: 0
---

# Task 20261214-1006-plan

## Task

> Record the person's three answers in SAL-PL-31, and make the plan wait for SAL-PL-30. This is a small edit, not a new design.
>
> 1. The person answered the three choices of SAL-TK-361 on 2026-12-14. Each answer is the option the plan is already written on:
>    - Choice 59, the tier filter of a selection: option a, the new setting `tools.test.within`, with `everyTier: true` to leave it out.
>    - Choice 60, a task whose base fails: option a, the task stops at once and waits, naming the base commit, with no further attempt and no turn of a loop used.
>    - Choice 61, where a slowdown is shown: option a, one line beside the check on the task's page, and the same line in the Desk's `task_status`.
>    Move all three from "Open" to "Decided" as the person's answers, with the date. "Open" then holds nothing.
> 2. The document of SAL-PL-30 is on main now (`docs/salon/plans/SAL-PL-30-gates-show-and-ask.md`), approved and nearly finished. Read it and replace the paragraph "Beside SAL-PL-30". SAL-PL-31 is to start once SAL-PL-30 has landed, at SAL-PL-30k: give the first steps that wait in `after`, so that code holds the order and not a sentence.
> 3. Keep every step's letter: SAL-PL-32 is being rewritten to name steps of this plan. Change what a step does only where SAL-PL-30 or SAL-TK-365 (merged: a planner's questions all hold the plan) makes its words untrue, and say which you changed.
> 4. If something new is the person's to settle, ask it without `meanwhile`, so that the task waits.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | passed: I've finished the edit to `SAL-PL-31`: the three answers are recorded and `SAL-PL-31a` now waits on `SAL-PL-30k`. I'm writing up the result now.  - **Answers:** Choices 59, 60 and 61 of `SAL-TK-361` are under "Decided" as option a, dated 2026-12-14. "Open" now says "Nothing." I also quoted your request about ordering there. - **Order:** every other step follows `SAL-PL-31a`, so the whole plan waits for `SAL-PL-30` to land. A paragraph "After SAL-PL-30" replaces "Beside SAL-PL-30". - **Steps:** all letters are kept. No step's description changed, as I found nothing that `SAL-PL-30` or `SAL-TK-365` makes untrue. The only step edit is the new `after` on `SAL-PL-31a`. - **Questions:** I found nothing new for you to decide.  **Left as it is:** `SAL-PL-30` wants a gate's decisions written as choices, but the gate `SAL-PL-31j` still asks its four points in words. That isn't untrue, so it was outside this edit.  **Not verified:** - I couldn't run the plan check; salon runs it next. - I spot-checked parts of "What is there already" rather than all of it. The new paragraph says that section was written before `SAL-PL-30` landed. | 50183 | 691b6534 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Choices 59, 60 and 61 of SAL-TK-361 are under "Decided" as option a, with the person and the date 2026-12-14. Each matches the request's wording, and "Open" holds nothing. The entries quote no words of the person's, which is not a fault. The quotation on the order of the plans matches the request. - The order is held by the graph. SAL-PL-31a now waits on SAL-PL-30k, the only gate of SAL-PL-30. Every other step waits on SAL-PL-31a, directly or through other steps. `Plans.CheckTogether` accepts a wait on another plan's gate, and the `plans` check passed. The paragraph "After SAL-PL-30" states this correctly, and the areas it says both plans change match the two documents. - Every step keeps its letter, and the diff changes no step's text except the `after` of SAL-PL-31a. I found nothing in SAL-PL-30, or in the summary of SAL-TK-365, that makes a step's words untrue. - The claims about today's code that I checked still hold: the selected test command in `docs/salon/salon.json`, `CheckOutput.Stopped` and `StoppedRun` with project names only, the time left of zero in `ResourceQueue.Until`, `Driver.StepTime` with `LongestWait`, the escalation of a faulted step in `Planner` without a turn of a loop, and rules 2 and 3 in section 8 of `docs/salon/design.md`. - Not a reason to fail: the gate SAL-PL-31j asks its four points in words, while SAL-PL-30 moves a gate's decisions to choices. SAL-PL-30 says that plans already written are left as they are, so the text is not untrue. The author says the same in their last message. The person may want the gate rewritten as choices later. - Not a reason to fail, and carried over from the last review of this plan: SAL-PL-31g says that `docs/salon/design.md` is updated but names no section. The plan's owner could name the section in the brief. - Not verified: the event log of SAL-TK-361, which is not in the working copy, and this prompt holds no record of the answers, so I checked them against the request only. I also did not check the code that SAL-PL-30 will leave, as its steps are not ticked here, or every claim under "What is there already". | 157506 |  |

## Texts that judged

- review attempt 1: role `08CBA4E4FD3F427B`, templates `30799FE711FB4A56`

## Checks

- check attempt 1: `plans` exited 0

## Tool calls

- plan attempt 1: `plan_note` 1

## Friction

- review finding: review attempt 1: passed with findings: "- Choices 59, 60 and 61 of SAL-TK-361 are under "Decided" as option a, with the person and the date 2026-12-14. Each matches the request's wording, and "Open" holds nothing. The entries quote no words of the person's, which is not a fault. The quotation on the order of the plans matches the request. - The order is held by the graph. SAL-PL-31a now waits on SAL-PL-30k, the only gate of SAL-PL-30. Every other step waits on SAL-PL-31a, directly or through other steps. `Plans.CheckTogether` accepts a wait on another plan's gate, and the `plans` check passed. The paragraph "After SAL-PL-30" states this correctly, and the areas it says both plans change match the two documents. - Every step keeps its letter, and the diff changes no step's text except the `after` of SAL-PL-31a. I found nothing in SAL-PL-30, or in the summary of SAL-TK-365, that makes a step's words untrue. - The claims about today's code that I checked still hold: the selected test command in `docs/salon/salon.json`, `CheckOutput.Stopped` and `StoppedRun` with project names only, the time left of zero in `ResourceQueue.Until`, `Driver.StepTime` with `LongestWait`, the escalation of a faulted step in `Planner` without a turn of a loop, and rules 2 and 3 in section 8 of `docs/salon/design.md`. - Not a reason to fail: the gate SAL-PL-31j asks its four points in words, while SAL-PL-30 moves a gate's decisions to choices. SAL-PL-30 says that plans already written are left as they are, so the text is not untrue. The author says the same in their last message. The person may want the gate rewritten as choices later. - Not a reason to fail, and carried over from the last review of this plan: SAL-PL-31g says that `docs/salon/design.md` is updated but names no section. The plan's owner could name the section in the brief. - Not verified: the event log of SAL-TK-361, which is not in the working copy, and this prompt holds no record of the answers, so I checked them against the request only. I also did not check the code that SAL-PL-30 will leave, as its steps are not ticked here, or every claim under "What is there already"."

## Files reported changed

- `docs/salon/plans/SAL-PL-31-time-goes-on-the-work.md`
