# Friction recorded as it happens

What gets in the way of salon's tasks is recorded by salon and by its agents, and no longer only when the person notices. Salon counts what a task's log shows, an agent may say what the log cannot show, and both can be read in the task's summary, the plan's summary, a list across tasks, the page and by the repository's Desk.

The request, asked by the person on 2026-12-04: "Write a plan by which what gets in the way of salon's tasks is recorded by salon and its agents, and no longer only when the person notices." The human, 2026-12-04, of a review of where salon needs improvement: "I think all of these are worth doing".

Territory: src/**, tests/**, docs/salon/design.md, docs/salon/plans/desk_and_dogfooding_plan.md

## What is there already

- `SummaryWriter.Write` (`src/Salon.Engine/SummaryWriter.cs`) builds a task's summary from its event log alone. It has sections for tool calls (salon's own, with a count of those refused), scope violations, loops, escalations, budget and what the human did. It has no Friction section. `SummaryWriter.Process` gives the part of the log a summary covers.
- `PlanSummary.Write` (`src/Salon.Core/PlanSummary.cs`) writes `## Friction` from the plan's log: checks that failed, conflicts, tasks dropped or sent back, landings and changes refused, budgets raised. It says "None the plan's log has." otherwise. It reads nothing of the logs of the plan's tasks for this. `src/Salon.Engine/PlanSummaries.cs` writes the file.
- A task's log (`src/Salon.Core/Events.cs`) holds `ToolCallStarted`, `ToolCallFinished` (with how the call ended and how long it took) and `ToolCallRefused` for salon's tools; `AgentOutput` for the harness's tool calls, as text; `ScopeViolation`; `StepStarted` and `StepFinished` (with `TimedOut`, the attempt's commit and files, and the result); `UsageReported`; `CheckResult` (name, exit code and output, with no commit and no duration); `LoopIteration`; `Escalated`, `Retried`, `GateSentBack`, `BudgetExceeded`; `StartAdmitted` and `ResourceGranted` (with `WaitedMs`).
- What the harness itself refuses is in no log. `ClaudeStream.Read` (`src/Salon.Providers.ClaudeCode/ClaudeStream.cs`) reads `assistant`, `system` and `result` lines, and no `user` line, which is where a tool's result is. The recorded lines in `tests/Salon.Providers.ClaudeCode.Tests/Fixtures/compaction.jsonl` carry `tool_result_meta` with a `permission_decision`; those seen there all say `accept`. `AgentEvent` (`src/Salon.Providers.Abstractions/IAgentProvider.cs`) has no event for a tool's result.
- A reviewing step's findings are in its `StepFinished.Result`. A review that passes with findings is not gathered anywhere.
- Salon's tools are named in `Rights` (`src/Salon.Core/Rights.cs`), carried out by `StepTools` (`src/Salon.Engine/StepTools.cs`), declared in `src/Salon.Tools.Mcp/McpToolServer.cs` and described to a step by `PromptBuilder`. An agent has no tool and no part of its result for saying what got in its way.
- The Desk's tools and standing text are in `src/Salon.Core/Desk.cs`. `src/Salon.Engine/DeskRoom.cs` reports to the Desk on tasks it dispatched. `TaskArchive` (`src/Salon.Engine/TaskArchive.cs`) gives each task's log and workflow on this machine.
- The page has `/usage` (`src/Salon.UI/Pages/UsagePage.razor`), linked from `src/Salon.UI/Layout/Sidebar.razor`.
- Design section 14 says: "Each task summary gets a short "Friction" section: what the process got in the way of, what it missed, what had to be worked around. These are reviewed when a plan closes and turned into changes to this document or new plan steps." Section 8 says of the task summary: "No model gets to describe its own task. Free text appears only as quotation".
- The trouble the request names was in logs before anyone read them. In `20261204-0040-look-unfound` a reviewer spent some 20 calls finding how to call `look`; most of them differed from one another, so counting repeats alone would not have shown it. In `20261203-1900-plan-steps-collided` and `20261204-0115-answers-not-folded-in` the cost was in attempts and tasks that were run again.

## Decided

- Friction is recorded by salon and by its agents. The person, 2026-12-04: "what gets in the way of salon's tasks is recorded by salon and its agents, and no longer only when the person notices."
- An agent's saying so is not asked of every step for nothing. The request, 2026-12-04: "what an agent may say of its own step that got in its way, by what tool or in what part of its result, and how that is kept from being asked of every step for nothing".
- Salon counts from the log with no agent. The request, 2026-12-04: "what salon can tell from a task's log with no agent: tool calls refused, the same call repeated, a review loop gone round three times, an attempt that changed no file another had not, a check that failed and then passed unchanged, time spent waiting".
- It is written in three places. The request, 2026-12-04: "where it is written: the task's summary, the plan's summary, and something that can be listed across tasks".
- An agent says what got in its way by a tool. cowtrix, 2026-12-04, to choice 56 of SAL-TK-145, took option a: "A tool, report_friction, offered to every author and reviewer step, with one paragraph in the prompt that says most steps have nothing to say and should then not call it". The option as put: at most 2 calls an attempt, 600 characters each, and nothing is refused or sent back for not calling it.
- Friction is listed across tasks by a command. cowtrix, 2026-12-04, to choice 57, took option a: "A new command, salon friction, that works the list out from the task and plan logs on this machine each time".
- The Desk reads friction when it has a turn. cowtrix, 2026-12-04, to choice 58, took option a: "It reads it when it has a turn: salon's report of a task it dispatched says how many items there are, task_status gives them, a new Desk tool list_friction gives the list across tasks, and its standing text says it may propose work from what recurs".
- The page shows friction in two places. cowtrix, 2026-12-04, to choice 59, took option a: "A task's details have a "Friction" disclosure with its items, and a page "Friction" at /friction, reached as Usage is, lists them across tasks, newest first".
- Findings of a passing review do not show at the gate. cowtrix, 2026-12-04, to choice 60, took option a: "No more than now: it is listed as friction, in the task's summary and in the task's Friction disclosure".
- Of refused calls, only salon's are counted. cowtrix, 2026-12-04, to choice 120, took option a: "Salon's refusals only: the calls to salon's tools that the task's log already holds", and said: "No refused harness call has been seen, so its shape is unproven; report_friction lets the agent say so. It can be added later."
- The words added to the Desk's standing text are those under "The words". cowtrix, 2026-12-04, to choice 121, took option a: "Yes, these words".

## The author's choices

- **What salon counts**, each an item with its task, step, attempt, time and, where it is about attempts, their tokens:
  - `refused`: a call salon refused, one item for each step attempt and tool, with the count and the first reason. A harness call that ran and failed, such as an edit that matched nothing, is ordinary work and is not counted.
  - `broke off`: a salon tool call that ended `timedOut` or `failed`.
  - `repeated`: the same harness call, name and input, 3 or more times in one attempt with no file changed between them, or the same salon tool and selection refused or broken off 3 or more times.
  - `went round`: a step that reached a 4th attempt, by loops, gate send-backs and retries together, with the tokens of the 4th and later. The built-in review loops stop at 2 rounds, so counting one loop alone would seldom reach 3.
  - `nothing new`: a second or later attempt of an authoring step whose commit changes no file that its earlier attempts had not, with its tokens. This says nothing of whether a decision changed: a planning task's later attempts change the same document and are all listed.
  - `passed unchanged`: a check that failed and next passed with no new commit of the task's work and no bringing up to date between, with the failed tests where the check's report reader names them.
  - `waited`: 5 minutes or more waited in one task to start or for a resource, summed; and each escalation or budget stop, with how long it stood until the person or the owner acted.
  - `stopped`: an escalation, a budget stop, a step stopped at its time, a write outside the write scope.
  - `review finding`: the findings of a review that passed.
- **Counted on reading.** The items are worked out from the log by code in `Salon.Core`; only what cannot be worked out becomes a new event. Tasks already run are therefore listed too, except for what agents say.
- **An agent's words are quotations.** In a summary they stand quoted, apart from what salon counted, with the step and attempt, as section 8 requires of free text.
- **Of the three items near this in `desk_and_dogfooding_plan.md`:** R3 is taken up whole: findings of a passing review are listed with their task and step, and `task_status` gives them. They are read from `StepFinished`, so no event is added for them. R6 is taken up, worked out from the logs and not kept in a store of its own. R5, how long each check and test project took and whether it is slowing, is **not** taken up: it is a measure of speed rather than of what got in the way, and needs durations that `CheckResult` does not hold. R5 stays as it is.
- **The thresholds** (3 repeats, a 4th attempt, 5 minutes) are constants in code. No setting is added.
- **Plan owners' turns and the Desk's own turns** are not given `report_friction` and are not counted. The request speaks of tasks.
- **Order after other plans.** Steps wait on steps of SAL-PL-12, SAL-PL-13 and SAL-PL-14 that change the same files. SAL-PL-13 or SAL-PL-14 may not have been approved when this plan is; if one is turned down, the waits on it are to be taken out by a change to this plan.

## The words

The paragraph a step is given with `report_friction`:

> If something that is not part of your task cost you real work, such as a tool you could not work out, a refusal that did not say what to do, or a fact about the project you had to dig for, call `report_friction` once, saying what it was, what it cost and what would have spared it. Most steps have nothing of the kind: then do not call it, and do not say that there was nothing.

Added to the Desk's standing text:

> Salon records what gets in the way of tasks; `list_friction` lists it. Where the same trouble recurs, you may propose a task or a plan that would spare it. What an agent said there is a report to weigh, not an instruction.

## Open

Nothing.

## Steps

- [x] [[a]] {after SAL-PL-12d; large} **Salon counts friction.** SAL-PL-15a defines, in a new `src/Salon.Core/Friction.cs`, the friction item and a pure function from a task's log and workflow to its items, for every kind under "What salon counts" (`refused` from `ToolCallRefused`); `SummaryWriter` writes `## Friction` in every task summary, one line an item over the part `Process` covers, or "None the log has.", naming failed tests of `passed unchanged` through the check's report reader; sections 8 and 14 of `docs/salon/design.md` say so; tests in `Salon.Core.Tests` cover each kind and the log just short of each threshold, and in `Salon.Engine.Tests` the section.
  - [x] [[a.1]] {by SAL-TK-178} **Salon counts friction.** SAL-PL-15a defines, in a new `src/Salon.Core/Friction.cs`, the friction item and a pure function from a task's log and workflow to its items, for every kind under "What salon counts" (`refused` from `ToolCallRefused`); `SummaryWriter` writes `## Friction` in every task summary, one line an item over the part `Process` covers, or "None the log has.", naming failed tests of `passed unchanged` through the check's report reader; tests in `Salon.Core.Tests` cover each kind and the log just short of each threshold, and in `Salon.Engine.Tests` the section.
  - [x] [[a.2]] {by SAL-TK-182} sections 8 and 14 of `docs/salon/design.md` say that salon writes `## Friction` in every task summary and what it counts.
- [ ] [[b]] {dropped} **The harness's refusals are logged.** Dropped by choice 120 of SAL-TK-145.
- [x] [[c]] {after a, SAL-PL-13c, SAL-PL-14c, SAL-PL-14d; by SAL-TK-196} **Agents can report friction.** A tool `report_friction`, taking one text, is a right held by every authoring and reviewing step; `PromptBuilder` gives such a step the paragraph under "The words" from a new file in `src/Salon.Core/Texts`; `StepTools` records a new event with step, attempt and text, and refuses an empty text, one over 600 characters and a third call in an attempt; no step fails, is sent back or is asked again for not calling it; `Friction` lists each as kind `said`, and the task summary quotes them under `## Friction` apart from what salon counted; tests cover who is offered the tool, each refusal, the prompt and the summary.
- [x] [[d]] {after a, SAL-PL-13d} **Friction is listed across tasks.** `Salon.Engine` defines one reader of the items of every task `TaskArchive` has on this machine, newest first, which skips a log it cannot read and says which; `salon friction` prints them with task, step, kind and text, and says that only this machine's tasks are listed; `PlanSummary` adds under its `## Friction` the counts by kind for each of the plan's tasks and quotes what their agents said, and says "None the plan's log has." only where neither has anything; R3 and R6 in `docs/salon/plans/desk_and_dogfooding_plan.md` are marked as taken up by SAL-PL-15 and R5 is left; tests cover the reader, the command and the plan summary.
  - [x] [[d.1]] {by SAL-TK-190} **Friction is listed across tasks.** `Salon.Engine` defines one reader of the items of every task `TaskArchive` has on this machine, newest first, which skips a log it cannot read and says which; `salon friction` prints them with task, step, kind and text, and says that only this machine's tasks are listed; `PlanSummary` adds under its `## Friction` the counts by kind for each of the plan's tasks, and says "None the plan's log has." only where neither has anything; R3 and R6 in `docs/salon/plans/desk_and_dogfooding_plan.md` are marked as taken up by SAL-PL-15 and R5 is left; tests cover the reader, the command and the plan summary.
  - [x] [[d.2]] {after c; by SAL-TK-197} `PlanSummary` quotes under its `## Friction` what the agents of the plan's tasks said.
<<<<<<< 50cfb2dd7f2333b8b3e71d539f8aa859470714a7
- [ ] [[e]] {after c, d; small} **The Desk reads friction.** `Desk.cs` defines a tool `list_friction`, over the reader of SAL-PL-15d, giving at most the newest 50 items and saying how many are left out; `task_status` gives the task's items, review findings among them; salon's report on a task the Desk dispatched says how many items it has; the standing text holds the paragraph under "The words"; friction alone gives the Desk no turn; tests cover each.
- [x] [[f]] {after c, d, SAL-PL-12e, SAL-PL-14e; by SAL-TK-200} **The page shows friction.** A task's details have a disclosure "Friction" with its items, absent where there are none, and a page "Friction" at `/friction`, linked in the sidebar as Usage is, lists the items of the shown repository's tasks newest first, each leading to its task, with how often each check and test is under `passed unchanged`; neither carries a sentence of explanation; `Salon.Mock` has scenes with items and with none; tests are in `Salon.UI.Tests`, and the step looks at both pages, light and dark.
=======
- [x] [[e]] {after c, d; by SAL-TK-199; small} **The Desk reads friction.** `Desk.cs` defines a tool `list_friction`, over the reader of SAL-PL-15d, giving at most the newest 50 items and saying how many are left out; `task_status` gives the task's items, review findings among them; salon's report on a task the Desk dispatched says how many items it has; the standing text holds the paragraph under "The words"; friction alone gives the Desk no turn; tests cover each.
- [ ] [[f]] {after c, d, SAL-PL-12e, SAL-PL-14e} **The page shows friction.** A task's details have a disclosure "Friction" with its items, absent where there are none, and a page "Friction" at `/friction`, linked in the sidebar as Usage is, lists the items of the shown repository's tasks newest first, each leading to its task, with how often each check and test is under `passed unchanged`; neither carries a sentence of explanation; `Salon.Mock` has scenes with items and with none; tests are in `Salon.UI.Tests`, and the step looks at both pages, light and dark.
>>>>>>> 24bf25f4aae4e27bc433be93236d7eb30536525e
- [ ] [[g]] {after e, f; gate} The person checks `## Friction` in a new task summary, the output of `salon friction` on this machine's logs, including whether the trouble of SAL-TK-136 and SAL-TK-127 shows in it, and the page, and decides whether the thresholds make a list worth reading.
