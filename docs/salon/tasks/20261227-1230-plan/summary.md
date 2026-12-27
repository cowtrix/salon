---
task: 20261227-1230-plan
address: SAL-TK-999
workflow: plan
stopped: gate
started: 2026-12-27T01:30:32Z
ended: 2026-12-27T01:41:59Z
branch: sal/tk-999
base: 520405039fb05640c985367dec4bcb99cd51c0e9
tokens: 1090572
by-model: claude-opus-5-6=320064, claude-sonnet-5-6=450444
budget: 0
---

# Task 20261227-1230-plan

## Task

> Write one new, small plan that takes over two steps of the approved plan SAL-PL-86. Neither step is built.
>
> - SAL-PL-86p, "An answer settles other questions". The Desk gets `withdraw`, the tool a Specialist already has, to take back a question of its own that no longer needs an answer. The standing texts of the Desk and of a Specialist say that when an answer arrives, the agent checks its other open questions, withdraws those the answer settles, and says which.
> - SAL-PL-86s, "A Specialist's hold is recorded". A Specialist gets a tool that records a wait on a task by the task's address. The wait ends when that task lands or is declined, and that gives the Specialist a turn. The Specialist's node and its Status tab say which task it waits on. Such a wait shows no sign that something waits on the person, and adds to no count of what does.
>
> The full lines, with their files and tests, are the lines `[[p]]` and `[[s]]` of `docs/salon/plans/SAL-PL-86-recorded-friction-fixes.md`. Read both in full. The new plan must keep everything they ask for, or say what it leaves out and why.
>
> Why a new plan: SAL-PL-86 has used all 23 letters a plan may have, so it has no room for the step in which the person tries SAL-PL-86w. Its last gate, SAL-PL-86x, cannot open until p and s are built or dropped.
>
> What the plan must do:
>
> 1. Check both steps against the code as it is now. Both were written before several other plans landed. Say what has changed and correct their file lists. Places to start:
>    - For p: `ForkAnswers.Withdraw` in `src/Salon.Engine/ForkAnswers.cs`, its use in `src/Salon.Engine/SpecialistRoom.cs`, the name of the tool in `src/Salon.Core/SpecialistAgent.cs`, the tool `Withdraw` in `src/Salon.Tools.Mcp/McpToolServer.cs`, the Desk's tools in `src/Salon.Core/Desk.cs` and `src/Salon.Engine/DeskRoom.cs`, and `desk.md` and `specialist.md` in `src/Salon.Core/Texts`. The Desk already has `withdraw_proposal` and `withdraw_draft`, but nothing for its own questions.
>    - For s: `src/Salon.Core/WaitRule.cs`, `src/Salon.Core/SpecialistListening.cs`, `src/Salon.Core/Specialists.cs` and `src/Salon.Engine/SpecialistEvents.cs`. A built-in listener already tells a Specialist when a task of its own lands or is declined. Establish what a recorded wait adds to that, for example a wait on a task that is not the Specialist's own, and plan only what is missing. Make sure that one landing does not give two turns.
> 2. Keep each able to land without the other. Neither step waits on the other, and each has its own gate. A gate lands whatever the plan's branch holds at the time, so no gate's text may assume that the other step is absent.
> 3. Follow the new rule for gates. A gate asks the person only for what they can judge from what the gate shows: checks, reviews, quoted text and choices. Where a proof needs the person to use the work, put it in a `human` step after the gate that lands the work. The person does that step on the installed build, and records a bad result with Fail step. Another step waits on such a step only if it relies on its verdict.
> 4. Deal with the hold. In SAL-PL-86 both steps wait on the human step SAL-PL-86z, "Release the held steps", which the person has not marked done. Do not wait on SAL-PL-86z or on any other step of SAL-PL-86. Do not add a new step that holds the work. Say near the top of the plan that approving it lets both steps start, and that the person can drop either one.
> 5. Weigh the open plans that change the same files, in particular SAL-PL-79, SAL-PL-86 and SAL-PL-91, whose documents are in `docs/salon/plans`. Name the shared files under the steps, and add a wait only where one step needs another's work.
>
> Keep the plan small: the two pieces of work, their gates, and trials only where a trial shows something the checks cannot. Split SAL-PL-86s only if it is too large for one task.
>
> Not part of this task:
> - Do not edit the document of SAL-PL-86 or of any other plan. Once the new plan has its address, the owner of SAL-PL-86 proposes the change that takes p and s out there and makes z the trial of SAL-PL-86w.
> - Do not plan any change to the limit of 23 letters. That is a separate matter.
>
> It is done when the new plan covers both steps as they stand against today's code, each with its own gate and with no wait on the other or on SAL-PL-86.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-6 (high) | passed: I wrote the new plan, `SAL-PL-93`, in `docs/salon/plans/SAL-PL-93-settled-questions-and-recorded-waits.md`. It keeps everything the two old lines ask. Neither step waits on the other or on `SAL-PL-86`, and you can drop either one with its gate and trial.  \| Step \| What it is \| \|---\|---\| \| a, b \| The Desk gets `withdraw` for its own choices, then a gate. \| \| c \| You try it: answer one of two linked choices and see the Desk take back the other. \| \| d, e \| A Specialist records a wait on a task (large), then a gate. \| \| f \| You try it: record a wait, then land or decline the task and see the Specialist take one turn. \|  **What the code showed** - **The Desk:** it still can't take back its own choices. The existing withdraw code also doesn't stop one checkout's Desk taking back a choice another checkout's Desk put, so step a adds that refusal. - **Waits:** a Specialist already gets a turn when its own task lands or is declined. A recorded wait adds that turn for tasks it didn't start, and shows which tasks it is waiting on. - **File lists:** both old lists missed `McpToolServer.cs`, and each missed other files. Two files listed for the wait step need no change.  **Choices I made that you might change** - A wait ends when the task merges. For a plan's task, that means into the plan's branch, not yet the repository's. - The new tool `wait_on_task` can also take a wait back, so a wait that no longer matters doesn't stay on show. - The Specialist's node names the task in its tip and its spoken name, not as extra text under the node.  **Still to do, outside this task** - `SAL-PL-86`'s owner needs to take p and s out of that plan and make z the trial of `SAL-PL-86w`. - Three steps of `SAL-PL-91` still refer to `SAL-PL-86p` and `86s` by their old addresses.  I couldn't run the plan check or any tests here, so the code findings come from reading the files. The plan check runs next. | 293043 | c91098f6 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: SAL-PL-93a: server.md has no such sentence to remove   SAL-PL-93a says the sentence that the Desk cannot withdraw a fork goes "in `Desk.cs`, in `server.md` and in `page.md`". I searched `docs/salon/manual/server.md` and found no such sentence. It says only that the Desk may put a fork with `choose` ("The Desk"), and that `withdraw` is a Specialist's ("What a Specialist asks"). The plan's own "What is there already" names `desk.md`, `Desk.cs` and `page.md` only, so the two parts disagree. What `server.md` needs is an addition. Say that `server.md`, "The Desk", gains what the Desk's `withdraw` does and refuses, beside `withdraw_proposal`, and that the old sentence goes from `desk.md`, `Desk.cs` and `page.md`. Name `desk.md` in place of "there", which leaves the reader to guess the file. - to fix: SAL-PL-93d names no layout.md rule for the node   SAL-PL-93d draws in two places: the Specialist's node (its tip and the name read aloud) and the Status tab. For the node it names no rule that it checked, though `docs/salon/styles/layout.md` has rules that bear on it. "The plane" says "A mark's tip gives the whole name", and "The page" says "Everything that waits on the person shows as a sign on a mark, a count on a repository and a group in the list". The second is the reason such a wait shows no sign and adds to no count. The old line SAL-PL-86s cited `layout.md` for that, and the new step states the result without the rule. The step also updates only "The right-hand column", so `layout.md` would not say that a Specialist's tip names what it waits on. Name both rules in the step, and either have the step add the tip's new content to "The plane" or say why that line stands as it is. - to fix: The display title is a list of two features   `Display title: Settled questions, recorded waits` lists the plan's two features, as the heading does. The line is meant to give the change in a few words. Proposed: `Display title: What agents still wait on`, which covers both a question that no longer waits and a wait that is recorded. - to fix: `Same file:` items name steps without addresses   Three places name other plans' steps other than by full address. SAL-PL-93a says "`SAL-PL-79` and `SAL-PL-89` write other parts of the two manual pages". SAL-PL-93d says "`SAL-PL-91`'s open page steps" and "`SAL-PL-89` writes other parts of `server.md`". The first is also untrue of `SAL-PL-89`: its territory and its steps' files hold `server.md` and never `page.md`. Give the open steps by address. From the plans as they stand: `SAL-PL-79j` and `SAL-PL-79m`; `SAL-PL-89k`, `SAL-PL-89m`, `SAL-PL-89n` and `SAL-PL-89q` for `server.md` only; and for the page, those of `SAL-PL-91g`, `SAL-PL-91h`, `SAL-PL-91k` and `SAL-PL-91w` whose `Files:` items share a file with the step. | 358530 |  |
| plan | 2 | claude-sonnet-5-6 (high) | passed: The plan is revised and my report is filed, so here is the full account.  I wrote the new plan, `SAL-PL-93`, in `docs/salon/plans/SAL-PL-93-settled-questions-and-recorded-waits.md`. It keeps everything the old lines `SAL-PL-86p` and `SAL-PL-86s` ask. Neither piece of work waits on the other or on any step of `SAL-PL-86`, and you can drop either one with its gate and trial.  \| Step \| What it is \| \|---\|---\| \| `SAL-PL-93a`, `93b` \| The Desk gets `withdraw` for its own choices, then a gate. \| \| `SAL-PL-93c` \| You try it: answer one of two linked choices and see the Desk take back the other. \| \| `SAL-PL-93d`, `93e` \| A Specialist records a wait on a task (large), then a gate. \| \| `SAL-PL-93f` \| You try it: record a wait, then land or decline the task and see the Specialist take one turn. \|  **What the code showed** - **The Desk:** it still can't take back its own choices. The existing withdraw code also doesn't stop one checkout's Desk taking back a choice another checkout's Desk put, so `SAL-PL-93a` adds that refusal. - **Waits:** a Specialist already gets a turn when a task it started lands or is declined. A recorded wait adds that turn for tasks it didn't start, and shows which tasks it is waiting on. - **File lists:** both old lists missed `McpToolServer.cs`, and each missed other files. Two files listed for the wait step need no change.  **What the review asked for, now fixed** - **`server.md`:** it never said the Desk can't withdraw, so it now gains a new description. The old sentence goes from `desk.md`, `Desk.cs` and `page.md`. - **Layout rules:** `SAL-PL-93d` now names both rules for the node, and adds to "The plane" that a Specialist's tip names what it waits on. - **Display title:** it is now "What agents still wait on". - **Shared files:** the notes now give other plans' open steps by address.  **Choices I made that you might change** - A wait ends when the task merges. For a plan's task, that means into the plan's branch, not yet the repository's. - The new tool `wait_on_task` can also take a wait back, so a wait that no longer matters doesn't stay on show. - The Specialist's node names the task in its tip and its spoken name, not as extra text under the node.  **Still to do, outside this task** - `SAL-PL-86`'s owner needs to take p and s out of that plan and make z the trial of `SAL-PL-86w`. - Four steps of `SAL-PL-91` (m, n, q and r) still name `SAL-PL-86p` or `86s`. I posted this on the board for that plan's owner.  I couldn't run the plan check or any tests here, so what the plan says about the code comes from reading it. The plan check runs next. | 157401 | 33db0f8b |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: SAL-PL-93d misstates what SAL-PL-91m and 91n share   A `Same file:` item of SAL-PL-93d says that `SAL-PL-91m`, `SAL-PL-91n` and `SAL-PL-91p` write other parts of `server.md`. `SAL-PL-91n` does not: its `Files:` item has no `server.md`, and its text updates `desk.md` and the concept. What `SAL-PL-91m` and `SAL-PL-91n` do share with SAL-PL-93d is `McpToolServer.cs`, `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`, `docs/salon/concepts/**` and, by their glob, `src/Salon.Core/Texts/**`. The item does not say so. No order between steps and no instruction to the builder rests on the item, so it does not hold the plan. - follow-up: ServerTests lists every tool, and no check runs it   SAL-PL-93d adds the tool `wait_on_task`. `EveryTool` in `tests/Salon.Tools.Mcp.Tests/ServerTests.cs` lists every tool by name, and `SAL-PL-91m` records that the class is in the `process` tier and runs at no task's check. The step's `tests/**` covers the file, but its text does not mention the list, as `SAL-PL-91m` and `SAL-PL-91n` do for theirs. The builder of SAL-PL-93d is to add `wait_on_task` there by hand, or the process tier fails before an install. - follow-up: server.md also lists a Specialist's tools elsewhere   SAL-PL-93d names two sections of `server.md` to update, "Listeners" and "What a Specialist hears". The section "A Specialist's conversation" says "The only tools salon gives a Specialist are" and names each one, which `wait_on_task` makes untrue. "Listeners" says "four intrinsic listeners", which `salon:waits` makes five, and that section is named. `server.md` is in the step's files, so the builder of SAL-PL-93d can mend the tool list in the same step. | 281598 |  |

## Texts that judged

- review attempt 2: role `1896100936511694`, templates `024CB82E181AB89B`

## Checks

- check attempt 1: `plans` exited 0
- check attempt 2: `plans` exited 0

## Tool calls

- plan attempt 1: `search_files` 59, `read_file` 33, `list_files` 1, `plan_note` 1, 1 refused
- review attempt 1: `read_file` 27, `search_files` 30
- plan attempt 2: `list_files` 2, `read_file` 15, `search_files` 25, `read_board` 1, `post` 1, `plan_note` 1
- review attempt 2: `read_file` 18, `search_files` 22

## Session compressions

- plan attempt 1: 1

## Loops

- review back to plan, iteration 1

## Friction

- refused: plan attempt 1: `read_file` refused once: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 2: passed with findings: "- follow-up: SAL-PL-93d misstates what SAL-PL-91m and 91n share   A `Same file:` item of SAL-PL-93d says that `SAL-PL-91m`, `SAL-PL-91n` and `SAL-PL-91p` write other parts of `server.md`. `SAL-PL-91n` does not: its `Files:` item has no `server.md`, and its text updates `desk.md` and the concept. What `SAL-PL-91m` and `SAL-PL-91n` do share with SAL-PL-93d is `McpToolServer.cs`, `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`, `docs/salon/concepts/**` and, by their glob, `src/Salon.Core/Texts/**`. The item does not say so. No order between steps and no instruction to the builder rests on the item, so it does not hold the plan. - follow-up: ServerTests lists every tool, and no check runs it   SAL-PL-93d adds the tool `wait_on_task`. `EveryTool` in `tests/Salon.Tools.Mcp.Tests/ServerTests.cs` lists every tool by name, and `SAL-PL-91m` records that the class is in the `process` tier and runs at no task's check. The step's `tests/**` covers the file, but its text does not mention the list, as `SAL-PL-91m` and `SAL-PL-91n` do for theirs. The builder of SAL-PL-93d is to add `wait_on_task` there by hand, or the process tier fails before an install. - follow-up: server.md also lists a Specialist's tools elsewhere   SAL-PL-93d names two sections of `server.md` to update, "Listeners" and "What a Specialist hears". The section "A Specialist's conversation" says "The only tools salon gives a Specialist are" and names each one, which `wait_on_task` makes untrue. "Listeners" says "four intrinsic listeners", which `salon:waits` makes five, and that section is named. `server.md` is in the step's files, so the builder of SAL-PL-93d can mend the tool list in the same step."

## Files reported changed

- `docs/salon/plans/SAL-PL-93-settled-questions-and-recorded-waits.md`
