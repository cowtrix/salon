---
task: 20261203-2020-plan
address: SAL-TK-127
workflow: plan
stopped: gate
started: 2026-12-03T09:20:19Z
ended: 2026-12-03T09:37:55Z
branch: sal/tk-127
base: 137ff0edf4bacc659b0ad5a5570c34d9a8ef43f2
tokens: 496283
budget: 0
---

# Task 20261203-2020-plan

## Task

> Write a plan that makes plans resilient to steps that collide, and to a brief or note that cannot be acted on.
>
> The human, 2026-12-03: "make sure to document this failure so we can build more resilient workflows. For instance, would a planning agent have caught this lack of dependency?" Then, of the fixes listed below: "Yes, write SAL-PL-11 through the planner".
>
> What happened, on 2026-12-03:
>
> - SAL-PL-10a, SAL-PL-10f and SAL-PL-10g had no `after`, so the server started all three at once; SAL-PL-10b started once a was merged. b, f and g each changed `src/Salon.Engine/PlanBranches.cs`. SAL-TK-118 (f) merged first. SAL-TK-120 (b) and SAL-TK-119 (g) then passed their reviews and escalated at their end, their work conflicting with `sal/pl-10` (63 lines in five places for b, 26 in two for g). g also no longer compiled against f's changed `RunAsync`, though git merged that part cleanly.
> - The owner could do nothing: `salon update` refuses a merge that conflicts (`Driver.BringUpToDate`), and a retry stays on the old base. Both went up to the Desk and then the user.
> - SAL-TK-120 was declined, about 201,000 tokens thrown away, and the owner proposed its step again after f and g. SAL-TK-119 was kept by a merge made by hand, committed as salon's "bring SAL-TK-119 up to date" so that `salon update` would record it.
> - Separately, SAL-TK-121 (SAL-PL-8a) built its step, but the owner's brief asked it to edit `CLAUDE.md`, outside the plan's territory (`src/**, tests/**`). The reviewer failed it for that edit alone. The owner retried with a note withdrawing the edit; the note reached the author but not the reviewer, who judges by the brief, so it stopped again on the same finding. It was mended by the user making the edit on the plan's branch by hand.
>
> Would a planning agent have caught it? Not as `src/Salon.Core/Texts/plan.md` and `review-plan.md` stand: they say how to write `after`, and the reviewer asks that "each step names what it comes after, where it comes after anything", which is what a step needs, not what it collides with. Nothing tells the planner that steps with nothing between them start at once, each on a branch of its own.
>
> The fixes to plan, in the order of what each would have saved:
>
> 1. A task whose work conflicts with its plan's branch resolves the conflict itself. The server already begins a mend with the marks left in the files and has its author resolve them (`PlanScheduler`, the mend's text, `Driver.MarksLeft`). Do the same for a plan task whose work conflicts at its end: bring it up to date with the marks left, run its author on them, then its checks and review again, before escalating.
> 2. `salon update` takes a merge resolved by hand: the person merges and resolves on the task's branch, and salon records it, without matching salon's own commit message.
> 3. The planner is told that steps run side by side: `plan.md` says steps with no `after` between them start at once on branches of their own, so steps that change the same files come after one another; `review-plan.md` makes a finding of two such steps.
> 4. `salon plan check` says which steps of a plan may run side by side, as it says which plans' steps follow one another's, so the person sees it at the approval.
> 5. The owner may hold a ready step until another step's task is merged, through its `brief`.
> 6. A brief that asks for a path outside the plan's territory is refused when the owner records it, with the territory named.
> 7. A retry's note reaches the reviewer as well as the author, so a review is judged against what is now asked.
>
> Decide with the user which of these the plan takes, and in what order; some may not be worth their cost. Ask where the code does not settle it.
>
> Mind what else is under way, and do not collide with it yourself: SAL-PL-8 (approved, running) changes `plan.md`, `review-plan.md` and the plan's check; SAL-PL-10 (approved, running) changes `PlanBranches.cs` and `PlanRechecks.cs`; SAL-PL-9 (not approved) changes `plan.md` (its step c) and `PlanBranches.cs` (its step i). Where a step of this plan changes the same files as a step of those, put it after that step or that plan. Within this plan, name for each step the files it will change, and order steps that share one.
>
> The territory is `src/**, tests/**`. Write the budget you reckon under "The author's choices", with how you reckoned it.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | passed: I wrote SAL-PL-11 in `docs/salon/plans/SAL-PL-11-steps-that-collide.md` and left a note for its owner. I changed no code. I couldn't run anything, so `salon plan check` hasn't been run on it yet.  ## Would a planning agent have caught the missing `after`? No. `plan.md` and `review-plan.md` say how to write `after`, but neither says that steps with nothing between them start at once. The plan records this, along with the rest of the 2026-12-03 failure.  ## Steps  \| Step \| What it does \| Fix \| Waits on \| \|---\|---\|---\|---\| \| a \| The reviewer sees retry notes, and is told what the author was allowed to write \| 7, part of 6 \| nothing \| \| b \| The owner is told the plan's territory \| part of 6 \| SAL-PL-9i \| \| c \| A plan task resolves its own conflict, at most twice \| 1 \| a, SAL-PL-9i \| \| d \| `salon update` records a merge resolved by hand \| 2 \| c \| \| e \| The planner and its reviewer are told that steps run side by side \| 3 \| SAL-PL-8d, SAL-PL-9c \| \| f \| `salon plan check` and `salon plan approve` list steps that may run side by side \| 4 \| SAL-PL-8c, SAL-PL-9i, SAL-PL-10c \| \| g \| Landing (gate) \| \| a–f \|  I reckoned the budget at 3,500,000 tokens; the plan shows how.  ## Waiting on you I put five choices to you and wrote the plan on the option I favoured in each:  \| Choice \| Question \| Plan assumes \| \|---\|---\|---\| \| 51 \| Which of fixes 1–4 and 7, and in what order \| All five: 7, then 1, then 2; 3 and 4 when their waits allow \| \| 52 \| Fix 5: the owner holds a step through `brief` \| Left out \| \| 53 \| Fix 6: a brief asking for a path outside the territory \| Not refused; the owner and reviewer are told the territory \| \| 54 \| Whether to wait for SAL-PL-9 \| Wait \| \| 55 \| The new wording for `plan.md` and `review-plan.md` \| As written under "The words" \|  **Choice 54 matters most.** SAL-PL-9 isn't approved, so if we wait, only step a can start until it is approved and lands. If it is declined, b, c, e and f need a change to this plan, and d waits behind c. If you don't mean to approve it soon, choose not to wait.  ## What I couldn't verify - **Overlaps with SAL-PL-9:** its step i doesn't name its files. That it changes `Driver.cs` and `OwnerNews.cs` is my reading of its text. - **SAL-PL-10:** `PlanRechecks.cs` isn't in this worktree, so I relied on your description of what that plan changes. - **The incident:** the task numbers, line counts and token figure come from your request; I didn't check them against task logs. | 180801 | abb77ff8 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - "The author's choices" settles how far fix 4 reaches without asking the person: "The side-by-side list is said by `salon plan check` and `salon plan approve`, not by the page, as the request names the check." The request asks for this "so the person sees it at the approval", and the page has an Approve of its own (SAL-PL-8c names "the page's Approve"; see `PlanCheck.Approve` beside the page's move). Someone who approves on the page would never see the list. The request and the code point two ways here, and the choice decides whether fix 4 does its job. Put it to the person as a question under "Open" or have step f cover the page too. It should not stay an author's choice. - Step c says "The page and the task's summary say that it was done", but the only display file it names is `src/Salon.Core/TaskView.cs`. The page draws a task in `src/Salon.UI/` (for example `Components/TaskDetail.razor`, which shows a task's escalation and retry), and no file under `src/Salon.UI/` is named. The request asks that each step name the files it will change. Without them, nobody can check whether c collides with SAL-PL-9's page steps (a, b, d, e, h). c waits only for SAL-PL-9i. Name the page files c changes and put c after any SAL-PL-9 step that shares one. | 53470 |  |
| plan | 2 | claude-sonnet-5-5 | passed: I revised `docs/salon/plans/SAL-PL-11-steps-that-collide.md` to answer both review findings, and updated the owner's note. I changed no code. I couldn't run anything here, including `salon plan check`.  **Review findings** - **Fix 4 on the page:** step f now covers the page as well as `salon plan check` and `salon plan approve`. A plan awaiting approval shows the pairs under "Side by side", next to its territory and budget. I didn't put this to you as a question, because "so the person sees it at the approval" points to wherever you approve. The choice is recorded under "The author's choices".     - f now also changes `PlanView.cs` and `PlanCommands.razor`.     - It now waits on SAL-PL-9b, 9d and 9e too, as well as 8c, 9i and 10c. - **Page files for step c:** the page change is now specific. A task's "Details" lists the files under "Conflicts resolved", in `src/Salon.UI/Components/TaskDetail.razor`. c still waits only on a and SAL-PL-9i. SAL-PL-9 names few files, so my view that none of its steps changes what `TaskDetail.razor` shows comes from reading its step text against the code.  **Budget:** it rises from 3,500,000 to 3,900,000 because f is now a medium step rather than a small one.  **Still waiting on you:** questions 51–55 have no answer, so nothing is recorded under "Decided" for them. They are listed under "Open", and the plan is written on the option I elevated for each:  \| Question \| What the plan assumes \| \|---\|---\| \| 51: which fixes \| Fixes 1, 2, 3, 4 and 7 \| \| 52: owner holding a ready step (fix 5) \| Left out \| \| 53: brief asking for a path outside the territory (fix 6) \| Not refused; the owner and reviewer are told the territory \| \| 54: waiting for SAL-PL-9 \| Steps that share its files wait, so only a can start until SAL-PL-9 is approved and lands \| \| 55: wording for the planner and its reviewer \| The proposed words \|  Please answer these before approving, since approving the plan doesn't answer them. If SAL-PL-9 is declined, steps b, c, e and f will need a change to this plan. | 78609 | 952bc1f1 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | failed: - Step c (docs/salon/plans/SAL-PL-11-steps-that-collide.md, step [[c]]) adds a page section, 'Conflicts resolved' under the task's 'Details' in src/Salon.UI/Components/TaskDetail.razor, with summary lines and TaskView changes to carry it. Fix 1 in the request asks for none of this, and the request does not settle anything about the page. It is a choice of how far the work reaches, with page words the person would approve, and it was neither put to the person nor recorded under 'The author's choices'. Ask it, or take it out of step c. - Step c adds 'a new template in src/Salon.Core/Texts/' for what the author is told when resolving a conflict, but the plan gives neither the template's words nor a question about them. Question 55 put fix 3's template words to the person; the existing mend text is PlanScheduler.MendText, a method, not a template. The new file and its words are the person's to approve and were not put to them. - 'The author's choices' says the side-by-side list shows on the page 'under "Side by side"', and step f repeats it. Showing it at `salon plan approve` and on the page follows from the request's 'so the person sees it at the approval'. But the label is page wording the person is to approve, recorded as the author's choice and not put to them. - 'What is there already' says that where the task's branch has moved, Driver.BringUpToDate takes it 'only' as a two-parent merge with salon's author and message. It also accepts a moved branch where the task had no work yet and the tip is already in the target (src/Salon.Engine/Driver.cs:1363). Step d is written against this sentence, so it should state the code exactly. | 58462 |  |
| plan | 3 | claude-sonnet-5-5 | passed: I fixed the plan for all four review findings. It is in `docs/salon/plans/SAL-PL-11-steps-that-collide.md`, I changed no code, and I replaced the owner's note.  **The four findings** - **Page section in step c:** I took out "Conflicts resolved", the summary lines and the `TaskView` changes, because fix 1 asks for none of them. This is recorded under "The author's choices". - **New template words:** step c now names two new templates, `step-conflict.md` (for the author) and `review-conflict.md` (for the reviewer). Their draft words are under "The words", and I put them to you as choice 177. - **Page label:** "Side by side" is now your decision, as choice 178. The plan is written with that label for now. - **`Driver.BringUpToDate`:** "What is there already" now gives both cases in which a moved branch is accepted. Step d says the case of a task with no work yet is kept.  **Still waiting on you**  None of these has an answer yet. The plan is written on the option I put forward in each, and lists them all under "Open". The approval takes the plan as written, so please answer them before you approve.  \| Choice \| Question \| What the plan assumes \| Steps held up \| \|---\|---\|---\|---\| \| 51 \| Which of fixes 1, 2, 3, 4 and 7 to take \| All five \| All \| \| 52 \| Fix 5: may the owner hold a ready step? \| Left out \| None; taking it would add a step \| \| 53 \| Fix 6: a brief asking for a path outside the territory \| Not refused; the owner and reviewer are told the territory \| b and part of a \| \| 54 \| Whether to wait for SAL-PL-9, which is not approved \| Wait \| b, c, d, e, f \| \| 55 \| Words for `plan.md` and `review-plan.md` \| As drafted \| e \| \| 177 \| The two new templates and their words \| Both, as drafted \| c \| \| 178 \| The page label \| "Side by side" \| Part of f \|  Because of the wait in choice 54, only step a can start until SAL-PL-9 is approved and lands. If SAL-PL-9 is declined, steps b, c, e and f need a change to this plan.  I could not run `salon plan check` or any build or tests here. | 54007 | e73122b6 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 3 | claude-opus-5-5 | passed: - Not blocking: step b says 'the description of `brief`' changes, and names only `src/Salon.Core/Owner.cs` (the tool line in `Owner.ToolLine`). The brief tool has a second description, the `[Description]` on `Brief` at `src/Salon.Tools.Mcp/McpToolServer.cs:213`. A reviewer of step b cannot tell whether that one is meant to change too. - Not blocking: 'What is there already' leaves out that the owner's `retry_task` already takes `after` (`Owner.ToolLine` at `src/Salon.Core/Owner.cs:291`, and the `WaitSet` event). With it, an escalated task waits until another task is merged, is brought up to date, and is then retried. This is close to fix 5, and the person may want to know it when they answer choice 52. | 70934 |  |

## Checks

- check attempt 1: `plans` exited 0
- check attempt 2: `plans` exited 0
- check attempt 3: `plans` exited 0

## Tool calls

- plan attempt 1: `plan_note` 1
- plan attempt 2: `plan_note` 1
- plan attempt 3: `plan_note` 1

## Loops

- review back to plan, iteration 1
- review back to plan, iteration 2

## Files reported changed

- `docs/salon/plans/SAL-PL-11-steps-that-collide.md`
