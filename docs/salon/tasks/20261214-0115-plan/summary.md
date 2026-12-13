---
task: 20261214-0115-plan
address: SAL-TK-366
workflow: plan
stopped: gate
started: 2026-12-13T14:15:25Z
ended: 2026-12-13T14:24:10Z
branch: sal/tk-366
base: c3dab1ea51c2010b035ee9816924a431dc3cc279
tokens: 649889
by-model: claude-opus-5-5=231761, claude-sonnet-5-5=186367
budget: 0
---

# Task 20261214-0115-plan

## Task

> Rewrite SAL-PL-30 so that no work of a plan is built on a choice the person has not made.
>
> The person answered the choices of SAL-TK-360 on 2026-12-14, after that task had ended:
>
> - **Choice 51, who gathers what a gate shows:** option a, both. The planner names it in the plan, and the owner adds what the work found.
> - **Choice 52, another answer than the plan was written on:** neither option. "This is a failure in our planning - we shouldn't be building work on ambiguity. It is only when a plan's questions are answered that the work should begin. Perhaps we could consider a human choices gate between the planner and reviewer or something, so that the planner writes the first draft, sends it off to the gate, the user answers and sends it back, second draft and if there are no more open questions it skips that gate and goes to the review?"
> - **Choice 53, the ticks of other plans:** option a, in the landing's merge.
> - **Choice 54, approving with a choice unanswered:** option a in effect. The person: "we should probably block approval on plans without necessary choices made so we don't just automatically pick the recommended option".
> - **Choice 55, answering from the terminal:** option a, a new command `salon plan answer`.
>
> Write them under "Decided" and leave nothing of them under "Open".
>
> The task "A plan is reviewed and approved only when every question its planner asked the person is answered", started on 2026-12-14 with the id 20261214-0114-reviewed, makes a planner's choices hold the planning task before the review. Plans written from then on reach approval with no choice open. So in this plan:
>
> 1. Take out what only served choices left open at approval: offering a plan's "Open" entries at its first gate, refusing approval where an answer differs from what the plan was written on, and carrying that answer to the owner for a mend. SAL-PL-30d and SAL-PL-30e should come out smaller.
> 2. A plan's gate still asks the person what could not be asked before: what the work found, what the person can judge only by seeing it, and which steps of other plans to tick. No step that depends on such an answer runs before it: it comes after the gate. Say how the plan's check or its reviewer finds a step that breaks this.
> 3. Where an answer at a gate means that work must change, the person sends the landing back or the owner proposes a change to the steps after it, as today. No new way of mending is wanted for this.
> 4. Approve at a gate waits until each of its choices is answered. Ticking none is an answer.
> 5. Keep the rest as it is. Keep the letters of the steps that stay: SAL-PL-32 is being written to come after this plan.
>
> SAL-PL-32 (task SAL-TK-363) moves the acts of `PlanCommands.razor` into one toolbar, renames Reject to Decline and renames Discard to "Revert…". Do not do that work here. A rule of the person's from the same day holds for every text this plan adds to the page: say only what differs this time, and put what is always true in a tip or the manual.
>
> If something is still the person's to settle, ask it so that the task waits for the answer. Do not set `meanwhile`.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | passed: I rewrote `SAL-PL-30` around your five answers. All of them are under "Decided", "Open" now reads "Nothing.", and I had nothing new to ask you.  **What changed** - **Removed:** gates no longer offer a plan's "Open" entries. Approve is no longer refused because an answer differs from what the plan was written on, and salon no longer carries that answer to a mend. `SAL-PL-30d` and `SAL-PL-30e` are no longer marked large. - **Approving:** approve waits until every choice at the gate is answered, including the choice of other plans' ticks, where "none" counts. - **Steps that run too early:**     - The plan check refuses a step that waits on a tick the gate offers (`Does:`) without coming after that gate.     - The check can't tell what a `Choose:` answer would change, so the plan's reviewer is told to look (`SAL-PL-30j`). - **Kept:** the step letters are unchanged, and none of `SAL-PL-32`'s toolbar or renaming work is in this plan.  **Choices I made that you might change** - The plan owner is told your gate answers, so they can brief later steps or propose a change. Salon starts no mend by itself. - If a gate is shown again, your answers are kept and you can change them. If you reject the landing, they are dropped. - Choices the owner adds at a gate get no check from salon or a reviewer. Only the tool's instructions stop the owner asking something an earlier step depends on. - Plans already written with a choice still open are left as they are, and no gate will offer it. - The last gate, `SAL-PL-30k`, still asks whether task gates should work the same way, now worded as something to judge after using this one. - I lowered my rough cost estimates for `SAL-PL-30d` and `SAL-PL-30e`, bringing the total to about 4.7 million weighted tokens.  **Not verified** - I couldn't run `salon plan check`, a build or tests. - The task that holds a planner's choices before review (`20261214-0114-reviewed`) isn't in my copy of the project. I relied on your description of it, and no step waits on it. | 136283 | 78d997d4 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - SAL-PL-30j changes behaviour that `docs/salon/design.md` describes, and the step does not say that it updates that document. SAL-PL-30j gives the plan's reviewer two new findings in `review-plan.md`: a step not after a gate that another answer to a `Choose:` would change, and a `Choose:` the person could have answered when the plan was written. It also gives the planner a new rule in `plan.md`. `docs/salon/design.md` lines 538-565 (the bullets on the `plan` workflow and on SAL-TK-211) say what the planner is told and what the reviewer holds a plan to and fails it for. After SAL-PL-30j those bullets would leave out the two findings and the rule. `docs/salon/design.md` is already in the `Territory:` line, so only the step's text needs to change: say that SAL-PL-30j updates that passage. SAL-PL-30j comes after SAL-PL-30h, so the two steps' edits of `design.md` do not collide. - Minor, and not a reason to fail by itself: SAL-PL-30e does not say whether the page lets the person change an answer. SAL-PL-30d says answers may be changed until the gate is decided. `ChooseView.razor`, which SAL-PL-30e reuses, shows its Choose buttons and its 'Something else' form only while a choice is open, and an answered choice takes only follow-up words. A reviewer of SAL-PL-30e could not tell whether a page with no way to change an answer is finished. Say in SAL-PL-30e that an answered choice can be changed on the page until the gate is decided, or that it is changed only with `salon plan answer`. - Checked, with no finding: the five answers to choices 51 to 55 are under 'Decided' with the date and match the request, quoting the person wherever the request does, and 'Open' holds nothing. The offering of 'Open' entries at a gate, the refusal for a differing answer and the carrying of that answer to a mend are gone. The step letters are kept. The claims under 'What is there already' that I read against `PlanCommands.razor`, `PlanLandings.cs`, `PlanQuestions.cs`, `Questions.cs`, `Owner.cs`, `plan.md` and `review-plan.md` hold. Not verified: I had no log of SAL-TK-360 to compare the answers with, only the request's account of them, and I did not read `PlanScheduler.cs`, `PlanFinishing.cs` or `PlanMoves.cs`. | 249734 |  |
| plan | 2 | claude-sonnet-5-5 | passed: I rewrote `SAL-PL-30` so that no work of a plan is built on a choice you haven't made, and fixed both points the review raised. I had nothing new to ask you.  **What the plan now says** - **Your answers:** your five answers to choices 51 to 55 are under "Decided", and "Open" reads "Nothing." - **Removed:** gates no longer offer a plan's "Open" entries. Approve is no longer refused because an answer differs from what the plan was written on, and salon no longer carries that answer to a mend. `SAL-PL-30d` and `SAL-PL-30e` are no longer marked large. - **Approving:** Approve waits until every choice at the gate is answered. That includes the choice of which other plans' steps to tick, where "none" counts. - **Steps that run too early:**     - The plan check refuses a step that waits on a tick the gate offers (`Does:`) without coming after that gate.     - The check can't tell what a `Choose:` answer would change, so the plan's reviewer is told to look (`SAL-PL-30j`). - **Kept:** the step letters are unchanged, and none of `SAL-PL-32`'s toolbar or renaming work is in this plan.  **Changed since the review** - `SAL-PL-30j` now says it updates the passage of `docs/salon/design.md` about the `plan` workflow, adding the planner's new rule and the reviewer's two new findings. - `SAL-PL-30e` and `SAL-PL-30g` now say that you can change an answer on the page until the gate is decided. Today the page offers no way to change an answered choice, so `SAL-PL-30e` adds that for gate choices only.  **Choices I made that you might change** - The plan owner is told your gate answers, so it can brief later steps or propose a change. Salon starts no mend by itself. - If a gate is shown again, your answers are kept and you can change them. If you reject the landing, they are dropped. - Choices the owner adds at a gate get no check from salon or a reviewer. Only the tool's instructions stop the owner asking something that an earlier step depends on. - Plans already written with a choice still open are left as they are, and no gate will offer it. - The last gate, `SAL-PL-30k`, still asks whether task gates should work the same way, now worded as something to judge after using this one. - My rough cost estimate totals about 4.7 million weighted tokens.  **Not verified** - I couldn't run `salon plan check`, a build or tests. - I didn't find the task that holds a planner's choices before review (`20261214-0114-reviewed`) in my copy of the project. I relied on your description of it, and no step waits on it. | 50084 | 4e488732 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - Mended: SAL-PL-30j now says that it updates section 3 of `docs/salon/design.md`, the bullets on the `plan` workflow and on SAL-TK-211, with the planner's new rule and the reviewer's two new findings. Those bullets are there and say what the step claims. The document is in the `Territory:` line, and SAL-PL-30j comes after SAL-PL-30h, which edits the same file. - Mended: SAL-PL-30e now says that an answered choice of a gate can be changed on the page until the gate is decided, and asks for a test of it. SAL-PL-30g says the same for a set of ticks. What SAL-PL-30e says of `ChooseView.razor` today is true: the Choose buttons and 'Something else' are drawn only while a choice is open. - Checked, no finding: the answers to choices 51 to 55 are under 'Decided' with the date and agree with the request, and 'Open' reads 'Nothing.' The parts that served choices left open at approval are gone. Approve waits for every choice, and `none` is an answer. The plan says how its check finds a step that runs before a `Does:` tick (SAL-PL-30a) and how its reviewer finds one that runs before a `Choose:` answer (SAL-PL-30j). The step letters are kept, and the work of SAL-PL-32 is not in the plan. - Checked, no finding: the changed claims under 'What is there already' hold against `PlanQuestions.cs`, `Owner.cs` and `plan.md`, and the claims about the page hold against `PlanCommands.razor`. I found no two steps with nothing between them that name the same file to change. - Not verified: I had no log of SAL-TK-360, so I compared the five answers only with the request's account of them. I did not find the task 20261214-0114-reviewed in the documents of this working copy, so what the plan says of it rests on the request. I did not read `PlanScheduler.cs` or the whole of `PlanFinishing.cs`, and I did not judge the token estimates. | 213788 |  |

## Texts that judged

- review attempt 2: role `08CBA4E4FD3F427B`, templates `30799FE711FB4A56`

## Checks

- check attempt 1: `plans` exited 0
- check attempt 2: `plans` exited 0

## Tool calls

- plan attempt 1: `plan_note` 1
- plan attempt 2: `plan_note` 1

## Loops

- review back to plan, iteration 1

## Friction

- nothing new: plan attempt 2: changed no file that its earlier attempts had not; 50084 weighted tokens
- review finding: review attempt 2: passed with findings: "- Mended: SAL-PL-30j now says that it updates section 3 of `docs/salon/design.md`, the bullets on the `plan` workflow and on SAL-TK-211, with the planner's new rule and the reviewer's two new findings. Those bullets are there and say what the step claims. The document is in the `Territory:` line, and SAL-PL-30j comes after SAL-PL-30h, which edits the same file. - Mended: SAL-PL-30e now says that an answered choice of a gate can be changed on the page until the gate is decided, and asks for a test of it. SAL-PL-30g says the same for a set of ticks. What SAL-PL-30e says of `ChooseView.razor` today is true: the Choose buttons and 'Something else' are drawn only while a choice is open. - Checked, no finding: the answers to choices 51 to 55 are under 'Decided' with the date and agree with the request, and 'Open' reads 'Nothing.' The parts that served choices left open at approval are gone. Approve waits for every choice, and `none` is an answer. The plan says how its check finds a step that runs before a `Does:` tick (SAL-PL-30a) and how its reviewer finds one that runs before a `Choose:` answer (SAL-PL-30j). The step letters are kept, and the work of SAL-PL-32 is not in the plan. - Checked, no finding: the changed claims under 'What is there already' hold against `PlanQuestions.cs`, `Owner.cs` and `plan.md`, and the claims about the page hold against `PlanCommands.razor`. I found no two steps with nothing between them that name the same file to change. - Not verified: I had no log of SAL-TK-360, so I compared the five answers only with the request's account of them. I did not find the task 20261214-0114-reviewed in the documents of this working copy, so what the plan says of it rests on the request. I did not read `PlanScheduler.cs` or the whole of `PlanFinishing.cs`, and I did not judge the token estimates."

## Files reported changed

- `docs/salon/plans/SAL-PL-30-gates-show-and-ask.md`
