---
task: 20261230-2000-plan
address: SAL-TK-1153
workflow: plan
stopped: gate
started: 2026-12-30T09:00:42Z
ended: 2026-12-30T09:19:44Z
branch: sal/tk-1153
base: 72530bdf4048f8963198c6e2a1c26c70cc80174c
tokens: 1368875
by-model: claude-opus-5-6=409023, claude-sonnet-5-6=550829
budget: 0
---

# Task 20261230-2000-plan

## Task

> Make a plan's view in the right-hand column useful to decide by and to follow, with each piece of data shown once, in a fixed place that is the same in every state of the plan.
>
> The person's feedback 19 (friction, 2026-12-29, given on a computer at 2269 by 1307 pixels with SAL-PL-111 selected on the plane), whole: "Side-by-side view in a pending plan approval is uselessly complicated and unreadable, and the post-approval view just shows the steps in serial order. Both are not particularly valuable. Budget view in plan is just title and progress bar, with no figures. Budget is for some reason shown above, as is a steps count. A piece of data should be shown once, with a consistent home for it in the layout."
>
> WHAT WAS FOUND (by reading the code on main at c72b61800f4f; nothing was run, so check each point)
>
> 1. Side by side. `src/Salon.UI/Components/PlanCommands.razor`, section `plan-approval`, draws `plan.SideBySide` as raw lines. `PlanSideBySide.Lines` (`src/Salon.Core/PlanSideBySide.cs`) writes one line for each step a task does, naming every step of the same plan and of every other approved, running plan that has no order against it. With about twelve plans running, each line is a long list of addresses such as `a: SAL-PL-85p, SAL-PL-86s, ...`. The list was asked for by the person on 2026-12-03 (SAL-PL-11, choice 178 and the request to add steps of other plans), when few plans ran. Since then a plan's steps carry `Files:` and `Same file:` items about shared files. `salon plan check` and `salon plan approve` print the same lines (`WriteSideBySide` in `src/Salon.Cli/PlanCheck.cs`).
> 2. Steps. `StepMarks` in `src/Salon.UI/World/WorldColumn.razor` draws the steps as a row of buttons holding only the letter. Titles, waits and gates are only in tips. The row says nothing of what waits on what, and the plane draws the same steps when the plan is selected.
> 3. Budget without figures. In `PlanCommands.razor` the group `plan-budget` draws the word Budget and a `UsageMeter`. Used, limit and left are only in the meter's tip and its spoken label. A task's `BudgetPanel.razor` writes "x of y tokens used" in view.
> 4. Budget and steps count above. `ApprovePlanAsync` in `src/Salon.Host/PlanMoves.cs` answers an approval with the facts Steps, Budget and Branch and the details Territory and Budget calculation. `PlanAnswer.razor` draws them under the toolbar and the answer stays with the plan, so the budget stands twice and the steps are counted above their own row.
> 5. The same figure more than once before approval. The section `plan-approval` shows Budget, then Worked out with its total, then "How it is worked out" with the same total as its count.
> 6. The same fault may be elsewhere. `TaskFacts.razor` shows a task's tokens used and its budget, and the Budget tab shows them again, although `docs/salon/styles/layout.md`, "A task's body", says "Each thing is in one tab."
>
> WHAT THE PLAN IS TO ACHIEVE
>
> - The long side-by-side list leaves the page. Say what, if anything, a person needs from it to approve, such as a real clash over the same files that the plan does not account for, and show only that, in words. If nothing is needed, show nothing. Decide whether the command line keeps its lines, and give the reason.
> - The steps have one place in the column, the same before and after approval, that tells the person something the row of letters does not: at least each step's title, state, and what is under way, next or waiting on them. The order of work should be readable: what can run together and what waits on a gate. It must work at the normal column width, widened, and on a phone 390 to 414 pixels wide, for a plan of 3 steps and for one of 20.
> - The budget has one place, with its figures readable without hovering: before approval the budget to be approved and how it was worked out, and after approval used, limit and left, with the bar. It is not repeated in the answer to an approval.
> - The answer to an approval says that the plan was approved, and any warning or next step. Facts that have a home in the column are not repeated there. Consider territory and branch in the same way: give each one home that lasts after the approval, or leave it out for a reason.
> - `docs/salon/styles/layout.md`, "The right-hand column", gains the rule that a piece of data is shown once and has one home, and names the home of each fact of a plan: steps, budget, territory, branch, estimate overruns. It says what may be an exception, such as a figure that explains why work stopped. Its present lines on the Budget meter and on a plan's move being answered in parts are changed to agree.
> - A task's view is checked against the same rule, and the tokens and budget that stand in both the facts and the Budget tab get one home. Look over the Desk's and the Specialist's columns too, and list what breaks the rule. Mend what is small there and state what is left and why.
>
> WHAT TO ASK THE PERSON
>
> The person has said what is wrong but not what the steps should look like. Put that as a choice with worked options, for example a list in the order of work, grouped by the gate that lands each group, against a small drawing of the order, against leaving the order to the plane and listing only what is under way, next and waiting on you. Recommend one. Ask nothing the code or the feedback already answers.
>
> KEEP
>
> - What waits on the person comes first and is never folded behind figures.
> - Refusals before an approval, Over estimate, "Left to do" and "Kept" when a plan is out of budget, and everything a landing shows keep working. Keep them from repeating what the steps' place already says.
> - State is told by words and icon as well as colour, and all of it can be reached by keyboard and read by a screen reader. Exact token figures stay reachable.
> - The other answers `PlanAnswer.razor` draws, for landings, marked steps and changes, keep their warnings and next steps.
>
> OTHER PLANS THAT CHANGE THE SAME VIEWS
>
> Read each on its own branch and set the waits so that nothing is built twice. SAL-PL-111b adds follow-ups to the column and changes `layout.md`, and SAL-PL-111a and SAL-PL-111b change what a landed plan shows. SAL-PL-111h adds follow-up lines to a plan. SAL-PL-102j adds pictures, unsettled findings and the diff to a landing in `PlanCommands.razor`, and SAL-PL-102f adds the summary in a task's Step tab. SAL-PL-103, SAL-PL-105, SAL-PL-108 and SAL-PL-110 may also have open steps that draw in the column. Do not take over their work.
>
> HOW TO TELL IT IS DONE
>
> - On a plan not approved, just approved, running, out of budget, at a gate and landed, no fact stands twice in the column, and each stands in the same place in every state where it applies.
> - The budget's figures and each step's title and state are read without hovering, at desk width and on a phone.
> - With twelve or more plans running, a plan that waits for approval shows no list of addresses.
> - Mock scenes in `src/Salon.Mock/Scenes.cs` cover these states, and the author looks at them in light and dark, at desk width and at 390 pixels.
> - Tests catch a budget or a steps count shown twice after an approval, a budget with no figures in view, and a step missing from the steps' place. `docs/salon/manual/page.md` says the same as `layout.md`.
>
> Keep the plan small. If, once the choice is answered, the work is one building step, stop and give a task's brief instead of a plan with one step, a gate and a look: the person asked for that in feedback 18.
>
> Write this line in the plan's document, on a line of its own:
>
> Specialist: friction

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-6 (high) | asked: I've started the plan, SAL-PL-112, and put one question to you (choice 130): how a plan's column should show its steps and their order. I recommend option a, a list grouped by the gate that lands each group.  **Written so far** (`docs/salon/plans/SAL-PL-112-plan-column-shows-each-fact-once.md`): - **Side-by-side list:** it goes from both the page and the command line. The only thing you need from it is a warning when two steps would change the same file unplanned, and approval already refuses that with a written reason. - **Budget:** one place in the column, with the figures readable without hovering, both before and after approval. A finished or declined plan shows none, as now. - **Territory and branch:** they sit directly under the budget. The branch appears once the plan is approved. - **Approval answer:** it keeps only the verdict, warnings and next step. - **Other repeats:** a task's tokens stay in its Budget tab only, and the Desk's latest commit stays in Commits only.  **A gap I found by reading the code:** if a higher-numbered plan is already running, approving a lower-numbered draft doesn't flag a file they both change. The first step of the plan fixes this.  **Still to do:** the step that draws the steps list, its gate and your look at the page are written once you answer. The work is already more than one building step, so it stays a plan rather than a single task.  **Not verified:** I couldn't run anything, including `salon plan check`, and I haven't seen any of these views on screen. I also didn't check a Specialist's Listeners tab for repeated figures. | 275775 | 04c96d2b |
| plan | 2 | claude-sonnet-5-6 (high) | passed: I finished the plan, `SAL-PL-112`, with your pick: the column lists every step, grouped by the gate that lands it. It is in `docs/salon/plans/SAL-PL-112-plan-column-shows-each-fact-once.md`. I changed no code.  **What the plan does** 1. **`SAL-PL-112a`, then gate `SAL-PL-112b`:** the side-by-side list leaves the page and the command line. The one thing you need from it is a warning when two steps would change the same file unplanned, and approval already refuses that with a written reason. The step also closes a gap: a draft approved beside a running, higher-numbered plan isn't checked for this today. 2. **`SAL-PL-112c`:** the budget gets one place, with figures readable without hovering. Territory and branch go directly under it, and the answer to an approval stops repeating them. A task's tokens stay only in its Budget tab, and the Desk's latest commit only in Commits. 3. **`SAL-PL-112d`:** the grouped step list replaces the row of letters. Each row shows the title, state and what it waits on. 4. **Gate `SAL-PL-112e`, then `SAL-PL-112f`:** you check three plans on a computer and a phone.  **Choices I made that you might notice** - **Two gates:** the list removal waits on nothing, so it can land soon. The budget and step list wait for `SAL-PL-111c`, because `SAL-PL-111` changes what a landed plan shows. - **Group headings:** they say "Lands at gate d" without listing the letters shown in your example, because the rows underneath already show them. - **Titles appear once:** "waiting on you", "failed" and "Over estimate" above the list name a step by its letter only. "Left to do" and "Kept" become counts.  **Not verified** - I couldn't run anything, including `salon plan check`; the task's `check` step runs it next. - I haven't seen any of these views on screen. - I didn't check a Specialist's Listeners tab for repeated figures. - I didn't work out whether any current draft will be newly refused once `SAL-PL-112a` lands. One that is would need a wait or a `Same file:` item. | 183254 | 04a1d5ee |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: The display title names no change   `Display title: The plan's column` names the part of the page and not what changes there, so it could head any later plan about that column. The heading of SAL-PL-112 does say it. Proposal: `Display title: Plan column with steps by gate`. - to fix: Titles of SAL-PL-112a, 112c and 112e   SAL-PL-112c, "Budget, territory and branch.", lists three facts and says nothing of what happens to them. Proposal: "Budget, territory, branch shown once" (35 characters). SAL-PL-112a, "A clash is refused; the list goes.", does not say which clash or which list, and SAL-PL-112d is about another list. Proposal: "File clash refused; side by side goes" (37). The gate SAL-PL-112e, "Land the plan's column.", could head any landing that touches the column. Proposal: "Land the step list and single budget" (36). - to fix: SAL-PL-112c overlooks the merge's column   SAL-PL-112c takes "Tokens" out of `TaskFacts.razor` and requires that "every task view that showed 'Tokens' must have the Budget tab". The column of a task's merge does not meet that. In `src/Salon.UI/World/WorldColumn.razor`, `tooled` includes `NodeKind.Merge`, so `TaskFacts` is drawn there with "Tokens", while `case NodeKind.Merge` draws only the problem, Into and Commit, with no `TaskDetail` and so no tabs. As written, an author must either add a Budget tab to the merge or break the sentence. Say which is meant, for example that a merge's column loses the figure because its task's Budget tab holds it. - to fix: SAL-PL-112c leaves two page.md passages unnamed   SAL-PL-112c says `docs/salon/manual/page.md` "says the same" right after the rules on a plan's budget, territory, branch and a move's answer. Its two other changes also make lines of `page.md` false, and the step names neither. Line 622 says the Desk's Status holds the counts "with the latest commit". Line 642 says a task's facts are "grouped as repository, timing and usage", which is untrue for a task with no searches once "Usage" goes. Name both passages in the step. Also name the lines of `docs/salon/styles/layout.md`, "The right-hand column", that were checked for these two places: "A task's facts are one line below the toolbar" and "Status holds what the Desk is doing". Neither line is broken by the change, but the step does not say so. | 440638 |  |
| plan | 3 | claude-sonnet-5-6 (high) | passed: The plan `SAL-PL-112` is finished and uses your choice: the column lists every step, grouped by the gate that lands it. It is in `docs/salon/plans/SAL-PL-112-plan-column-shows-each-fact-once.md`. I changed no code.  **What the plan does** 1. **`SAL-PL-112a`, then gate `SAL-PL-112b`:** the side-by-side list leaves the page and the command line. All you need from it is a warning when two steps would change the same file unplanned, and approval already refuses that with a written reason. The step also closes a gap: a draft approved beside a running, higher-numbered plan isn't checked for this today. 2. **`SAL-PL-112c`:** the budget gets one place, with figures readable without hovering. Territory and branch go directly under it, and the answer to an approval stops repeating them. A task's tokens stay only in its Budget tab, and the Desk's latest commit only in Commits. 3. **`SAL-PL-112d`:** the grouped step list replaces the row of letters. Each row shows the title, state and what it waits on. 4. **Gate `SAL-PL-112e`, then `SAL-PL-112f`:** you check three plans on a computer and a phone.  **Choices I made that you might notice** - **Two gates:** the list removal waits on nothing, so it can land soon. The budget and step list wait for `SAL-PL-111c`, because `SAL-PL-111` changes what a landed plan shows. - **Group headings:** they say "Lands at gate d" without listing the letters shown in your example, because the rows underneath already show them. - **Titles appear once:** "waiting on you", "failed" and "Over estimate" above the list name a step by its letter only. "Left to do" and "Kept" become counts. - **Merge view:** a task's merge loses its token figure, because it has no Budget tab. The figure is in the task's Budget tab.  **Since the last review** - I renamed the display title to "Plan column with steps by gate", and retitled `SAL-PL-112a`, `SAL-PL-112c` and `SAL-PL-112e` to say what each changes. - `SAL-PL-112c` now says what happens to the merge view, names the two further `page.md` passages it changes, and names the two `layout.md` lines that stay as they are. - I also read a Specialist's Listeners tab, which I had skipped before, and found no repeated figure.  **Not verified** - I couldn't run anything, including `salon plan check`; the task's `check` step runs it next. - I haven't seen any of these views on screen. - I didn't work out whether any current draft will be newly refused once `SAL-PL-112a` lands. One that is would need a wait or a `Same file:` item. | 91800 | 9d601307 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: Drafts that SAL-PL-112a would newly refuse   SAL-PL-112a makes `Plans.CheckSharedFiles` report a clash on the unapproved plan even where the approved plan has the higher number. The checkout does not show me which plans are approved now, and I cannot run the changed check, so I do not know whether an open draft becomes refused when SAL-PL-112a lands. To find out, run `salon plan check` on a build that holds SAL-PL-112a. Expect either no new `SharedFile` refusal, or a refusal on a draft that then needs a wait or a `Same file:` item. | 377408 |  |

## Texts that judged

- review attempt 2: role `3E357EACC4702827`, templates `8425C62CCAB4854F`

## Checks

- check attempt 1: `plans` exited 0
- check attempt 2: `plans` exited 0

## Tool calls

- plan attempt 1: `read_file` 30, `search_files` 49, `list_files` 2, `read_log` 2, `plan_note` 1, 1 refused
- plan attempt 2: `list_files` 1, `read_file` 12, `read_board` 1, `search_files` 19, `delete` 1, `plan_note` 1
- review attempt 1: `read_file` 22, `search_files` 26, `list_files` 1
- plan attempt 3: `list_files` 1, `read_file` 9, `search_files` 12, `read_board` 1, `plan_note` 2
- review attempt 2: `read_file` 18, `search_files` 17

## Session compressions

- plan attempt 1: 1
- review attempt 1: 1
- review attempt 2: 1

## Loops

- review back to plan, iteration 1

## Friction

- refused: plan attempt 1: `read_log` refused once: "The log of SAL-PL-102 has 1 part."
- review finding: review attempt 2: passed with findings: "- unverified: Drafts that SAL-PL-112a would newly refuse   SAL-PL-112a makes `Plans.CheckSharedFiles` report a clash on the unapproved plan even where the approved plan has the higher number. The checkout does not show me which plans are approved now, and I cannot run the changed check, so I do not know whether an open draft becomes refused when SAL-PL-112a lands. To find out, run `salon plan check` on a build that holds SAL-PL-112a. Expect either no new `SharedFile` refusal, or a refusal on a draft that then needs a wait or a `Same file:` item."

## Files reported changed

- `docs/salon/plans/SAL-PL-112-plan-column-shows-each-fact-once.md`
