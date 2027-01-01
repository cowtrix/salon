---
task: 20270101-2319-plan
address: SAL-TK-1303
workflow: plan
stopped: gate
started: 2027-01-01T12:19:53Z
ended: 2027-01-01T12:58:05Z
branch: sal/tk-1303
base: 11ec505fdd93bd212c423756cb284307ff09ee8e
tokens: 1447259
by-model: claude-opus-5-6=451161, claude-sonnet-5-6=544937
budget: 0
---

# Task 20270101-2319-plan

## Task

> Write a plan that lets a repository's Specialists read salon's dependency graph and add to it. "Dependency graph" here means what salon already records of which work waits on which: a proposal's `after`, a plan step's `{after ...}`, what an open question or choice `holds`, and a Specialist's `wait_on_task`. The plan is not to invent a second record beside these.
>
> The person's words, 2027-01-01: "Yes, proposals and the dependency graph are essentially interwoven, and one without the other is only half working. So let's let specialists access and add to that dependency graph system." They answered an offer to let a Specialist's proposal wait on other work. Earlier, in feedback 42, they said: "Allow our defined specialists to write the kinds of work they need to propose. Passing up to the desk for this is just asking for reduction in task specification fidelity."
>
> WHAT IS WANTED
>
> 1. Add. A Specialist gives `after` with `propose_task`, by the Desk's rules: tasks, proposals, and plan steps or gates; refused for work that is unknown, already done or ended unmerged. Once the person approves, the proposal waits, and its task is made when everything named has merged.
> 2. Across proposers. A proposal of the Desk may wait on a Specialist's proposal, a Specialist's on the Desk's, and one Specialist's on another's, within one checkout. The same holds for what `about` and `holds` may name.
> 3. Hear. When awaited work ends unmerged, the Specialist's waiting proposal is held and the Specialist is told which work ended and how, as the Desk is for its own. The person still has "Start now" and "Drop wait".
> 4. Access. A Specialist can ask what a piece of work waits on and what waits on it, across tasks, proposals, plan steps and open questions, whoever made them, with where each stands. Today the Desk has `list_tasks` and `task_status`, and a Specialist has only `own_tasks`. Decide the smallest read that answers this, and whether the Desk gets the same one. It must be bounded in size, and must not show another checkout's Desk proposals.
> 5. Weigh whether `wait_on_task`, which takes only a task, should also take a proposal or a plan step. A Specialist that waits on a proposal's task today must wait for the approval before it can record the wait. Include it or say why not.
>
> WHAT THE CODE DOES NOW (from reading at main 69920971208d; nothing was run, so check it)
>
> - `src/Salon.Engine/SpecialistRoom.cs`: `DesksAlone` (about line 615) refuses `after` with "A Specialist's proposal waits on no other work, so leave out `after`. Propose it once that work has merged." `ProposeTask` (about 632) records `TaskProposed` without `After`. The room already has a `ProposalWaits`.
> - `src/Salon.Engine/DeskRoom.cs`, `Propose` (about 1436-1479): the Desk's checks of `after`. Share them; do not copy them.
> - `src/Salon.Engine/ProposalWaits.cs`: `Due()` and `Held()` already read the Desk's and this checkout's Specialists' proposals. `StateOf(address)` reads only the Desk's conversation, and `StateOfAbout` adds only the caller's own, so an address of another Specialist's proposal is "not found". That is point 2. `ForkNews.Named` has the same limit.
> - `src/Salon.Cli/MachineCommands.cs`: `AnswerSpecialistAsync` (about 908-1000) makes an approval wait only for a question or choice that holds the proposal, never for `After`; the Desk's approval works this out at about 795-831. `HoldWaitingProposalAsync` (about 198) uses only the Desk's conversation, so a Specialist's proposal cannot be held. `StartWaitingProposalAsync`, `StartHeldAsync`, "Start now" and "Drop wait" seem to work for a Specialist already.
> - `src/Salon.Host/PlanRunner.cs`, `FollowProposalsAsync` (about 530-608), starts and holds waiting proposals of any proposer that `ProposalWaits` returns.
> - `src/Salon.Host/DeskFeed.cs` (`Widget`, about 1416) and `ProposalView.razor` seem to draw waits for any proposer. Confirm this for a Specialist's conversation and its "Waiting" list (`src/Salon.Core/SpecialistAgent.cs`, about 60-134), and have a made-up scene show it.
> - Texts to change: `src/Salon.Core/Texts/specialist.md`, the `propose_task` and `wait_on_task` descriptions in `src/Salon.Tools.Mcp/McpToolServer.cs`, and `docs/salon/manual/server.md` ("A Specialist proposes a task", which lists `after` among the refused arguments; the paragraphs on waiting proposals and on `about` and `holds`).
> - The refusal is tested in `tests/Salon.Engine.Tests/SpecialistProposalTests.cs` (`What_only_the_Desk_may_give_is_refused_by_name_and_records_nothing`); approvals in `tests/Salon.Host.Tests/SpecialistProposalApprovalTests.cs`.
>
> LIMITS
>
> - A Specialist's proposal still starts nothing without the person's approval.
> - A Specialist does not change another agent's waits, or the order of a plan's steps: for a running plan it has `ask_change`.
> - `builds`, `rewrites`, `reshapes`, `mends`, `rights` and `stepModels` stay the Desk's. The person did not ask for them here.
> - Waits must not go round. Now that proposals of different conversations can name one another, consider where a circle could arise, including through a question that holds a proposal.
>
> ORDER WITH OTHER WORK
>
> - `SAL-TK-1302` (a Specialist may assemble a workflow with `steps` and `loops`) changes the same places: `SpecialistRoom.ProposeTask`, `MachineCommands.cs`, `McpToolServer.cs`, `specialist.md`. The building steps come after it has merged.
> - `SAL-PL-121`, approved and running, lets an open proposal be revised; its step `SAL-PL-121c` is about a Specialist's revisions and now leaves `after` to the Desk. Say which of the two comes first and what the later one does, so that a Specialist can also revise and clear `after`, with that plan's refusal of an `after` that goes round. If `SAL-PL-121` must change, name the change in your account: the Specialist friction will ask its owner.
> - `SAL-PL-93d` built `wait_on_task`; its decisions on how a wait ends and is shown stand.
>
> HOW TO TELL IT IS DONE
>
> The plan covers points 1 to 4 and settles point 5, keeps the number of building steps small, and names its tests. They should at least catch: a Specialist's approved proposal that starts before its awaited work has merged; one that never starts afterwards; one whose awaited work was declined and that is neither held nor told; a Desk's proposal that cannot wait on a Specialist's; waits that go round. One human step tries it on the installed build: a Specialist proposes work that waits on a running task, the person approves it, and it starts by itself when that task lands.
>
> Write this line in the plan's document, on a line of its own:
>
> Specialist: friction

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-6 (high) | passed: I've written the plan for `SAL-PL-124` in `docs/salon/plans/SAL-PL-124-specialists-in-the-dependency-graph.md`. It changes no code.  **What it does:** - A Specialist can give `after` on a proposal, and proposals from the Desk and from Specialists can wait on one another. - A new `read_waits` tool, for the Desk and Specialists, answers what a piece of work waits on and what waits on it. It goes one step each way, with at most 20 entries per list. - There are two building steps, a landing gate and one trial on the installed build.  **Choices you may want to change when you approve it:** - **Order:** building waits for `SAL-TK-1302` and for `SAL-PL-121` to land. `SAL-PL-121` needs no change. - **`wait_on_task`:** it stays tasks-only. With `after`, a Specialist can propose follow-on work straight away. It still won't be woken when someone else's proposal or a plan step ends. - **Proposal card:** I added one thing you didn't ask for. A card awaiting your approval would say what the proposal will wait on, which today it doesn't.  **A correction to the task text:** holding a waiting Specialist proposal already works. What's missing is that approving one never records the wait on `after`.  **Not verified:** I only read code and documents. I ran no build, tests or plan check. | 310270 | 92de75e5 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: A hold's line gives a Specialist no turn today   "What is there already" says that after approval little is missing, and that "the line of a hold earns the Specialist a turn (`SpecialistTurns.Waiting`)". The code says otherwise. `HoldWaitingProposalAsync` (`src/Salon.Cli/MachineCommands.cs`, 198-233) says its line as `ConversationState.Salon`. `ConversationHost.Say` appends only a `Said`, and `ProposalAnswers.Hold` (`src/Salon.Engine/ForkAnswers.cs:216`) calls `RecordIf` without `owed`, so no `OwnerTold` is written. `SpecialistTurns.Waiting` (`src/Salon.Engine/SpecialistTurns.cs:23-28`) is true only for a pending line of the person's (`Conversation.Asked`), a request for a hand-over, a listener's reason or an `OwnerTold` key. The line of a hold is none of these, so the Specialist reads it only when something else gives it a turn.      The task asks that the Specialist is told which work ended and how. SAL-PL-124a tells its builder that holding "exist[s] already" and needs only a proof, so its test `A_Specialist_proposal_whose_awaited_work_was_declined_is_held_and_the_Specialist_is_told`, which is to catch "no turn", would fail on code that the step says is finished.      Correct the statement, and have SAL-PL-124a say that it makes the line of a hold give a Specialist a turn. Two ways exist in the code: `StartHeldAsync` and the Specialist's drop-wait line are said as `Human` with `wordedBy: Salon`, and `RecordIf` with `owed` records a `held:` key. Check the lines of a waiting proposal's start in the same way, and say which of them are to give a turn. - to fix: SAL-PL-124a leaves page.md's card text unstated   SAL-PL-124a adds the awaited work to the state line of an open proposal's card (`ProposalView.razor`). `docs/salon/manual/page.md:1031-1050` describes what that card says of waits: the "Waiting on" badge of an approved proposal, and "Held by" on the state line of an open one that a fork holds. The step says of `page.md` only that it lists the scene. Have the step say that it updates this passage with what an open proposal's state line now says of the work it waits on. - to fix: SAL-PL-124b does not update evals.md   SAL-PL-124b adds the tool `read_waits`, which only tells the agent something, and has `src/Salon.Eval/**` in its `Files:`. `docs/salon/manual/evals.md:44-47` lists by name the tools that only tell the agent something, the same list that `src/Salon.Eval/ProbeTools.cs:25` holds in code. The step neither names `evals.md` in its `Files:` nor says that it updates it, so the document would miss the new tool. Add the file and say that the step adds `read_waits` to that list. | 365502 |  |
| plan | 2 | claude-sonnet-5-6 (high) | passed: I've written the plan for `SAL-PL-124` in `docs/salon/plans/SAL-PL-124-specialists-in-the-dependency-graph.md`. It changes no code.  **What it does** - A Specialist can give `after` on a proposal, and later change or clear it. - Proposals from the Desk and from Specialists can wait on one another, within one checkout. Circles are refused. - A new `read_waits` tool, for the Desk and Specialists, shows what a piece of work waits on and what waits on it. It goes one step each way, with at most 20 entries in each list. - There are two building steps, a landing gate and one trial on the installed build.  **Fixed since the review** - **Held proposals:** I had said a hold already gives a Specialist a turn, and it doesn't. The first step now adds that. The other proposal messages (waiting, started, wait dropped) already give a turn. - **`page.md`:** the first step now says what an open proposal's card shows about the work it will wait on. - **`evals.md`:** the second step now adds `read_waits` to the list of tools that only tell the agent something.  **Choices you may want to change when you approve it** - **Order:** building waits for `SAL-TK-1302` and for `SAL-PL-121` to land. `SAL-PL-121` needs no change. - **`wait_on_task`:** it stays tasks-only. With `after`, a Specialist can propose follow-on work straight away. It still won't be woken when someone else's proposal or a plan step ends. - **Turn on a hold:** each held Specialist proposal costs one turn of that Specialist. The Desk still gets no turn when one of its own proposals is held. - **Proposal card:** I added one thing you didn't ask for. A card awaiting your approval would say what the proposal will wait on, which today it doesn't.  **Not verified:** I only read code and documents. I ran no build, tests or plan check; the task's `plans` check runs the last of these. | 103574 | 34ad8aa3 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | failed: - to fix: A new proposal can close a circle through `builds`   "Where a circle can arise" says that a new proposal can only name work that exists and that nothing can name it yet, "So only revising an `after` can close a circle, between proposals of any conversations". The code says otherwise, because a proposal can also be what does an awaited plan step.      Example, with a plan SAL-PL-5 that is not approved:   1. A Specialist proposes S with `after` SAL-PL-5b. `ProposalWaits.OfPlan` (src/Salon.Engine/ProposalWaits.cs) answers NotDone for a plan that is not approved, so the wait is taken.   2. The Desk then makes a new proposal D with `builds` SAL-PL-5b and `after` S. `PlanTasks.ForBuilding` takes steps of a plan that is not approved, and nothing else refuses D.   D waits on S, S waits on step b, and D is to build step b. While D waits, `DeskRoom.Propose` also refuses any other proposal that builds the step. No `after` was revised.      The code already treats the one-proposal form as a circle: `DeskRoom.Propose` (src/Salon.Engine/DeskRoom.cs:1475-1478) refuses an `after` on a step that the proposal builds itself ("it builds {built} itself"). The plan does not mention that check. `mends` gives the same shape: D mends a failed step that S waits on, and D waits on S. Revising `builds` or `mends`, which SAL-PL-121c allows the Desk, can close the circle too, with no change of an `after`.      The task asks that waits do not go round and that the plan considers where a circle could arise. SAL-PL-124a follows the wrong statement: its walk goes only "through proposals of any conversations", over their `after`s, and runs only at a revision and at approval. It would pass D at the proposal and again at approval, and the named test `An_after_that_goes_round_across_conversations_is_refused` would not catch it.      Correct the statement. Have SAL-PL-124a say that the walk also goes from an awaited plan step to an open or waiting proposal that builds or mends that step, by `PlanTasks.Overlaps` as the present check does, and that it runs when a proposal is made as well as at a revision and at approval. Say that the present check of a proposal's own `builds` is kept in the shared function, and have the test cover the case above. If the plan is to leave this circle possible, it must say so and why, in place of saying that it cannot arise. - unverified: SAL-TK-1302's changes were not read   SAL-PL-124a waits on SAL-TK-1302, which changes `SpecialistRoom.ProposeTask`, `MachineCommands.cs`, `McpToolServer.cs` and `specialist.md`. This worktree does not hold that work, so whether the step's text still fits those places after it merges was not checked. The author of SAL-PL-124a is to read them anew once it has merged. Expected: `DesksAlone` still refuses `after`, and `AnswerSpecialistAsync` still makes an approval wait only for a fork. | 293450 |  |
| plan | 3 | claude-sonnet-5-6 (high) | passed: I've fixed the plan and sent my report, and I'm now writing the final account.  I wrote the plan for `SAL-PL-124` in `docs/salon/plans/SAL-PL-124-specialists-in-the-dependency-graph.md`. I changed no code.  **What it does** - A Specialist can give `after` on a proposal, and later change or clear it. - Proposals from the Desk and from Specialists can wait on one another, within one checkout. - Waits that would go round are refused, apart from one case under "Choices". - A new `read_waits` tool, for the Desk and Specialists, shows what a piece of work waits on and what waits on it. It goes one step each way, with at most 20 entries in each list. - There are two building steps, a landing gate and one trial on the installed build.  **Fixed since the last review** - **Circles:** the plan wrongly said only a change to `after` could close one. A new proposal can too, because `builds` or `mends` make it the thing an awaited step waits on. - **Example:** a Specialist's proposal waits on a plan step, and a new Desk proposal builds that step and waits on the Specialist's. From reading the code, this can happen today between two Desk proposals. I did not run it. - **The check:** `SAL-PL-124a` now follows proposals' `after`, the plan's own step order (so gates count), and any proposal that builds or mends an awaited step. It runs when a proposal is made, revised or approved. - **Tests:** the circle test now covers each of those ways round, including your example.  **Choices you may want to change when you approve it** - **One circle is left possible:** if a plan's step order changes after a proposal is approved, nothing checks again. "Drop wait" or "Start now" ends that wait. - **Order:** building waits for `SAL-TK-1302` and for `SAL-PL-121` to land. `SAL-PL-121` needs no change. - **`wait_on_task`:** it stays tasks-only. With `after`, a Specialist can propose follow-on work straight away, but still isn't woken when someone else's proposal or a plan step ends. - **Holds:** each held Specialist proposal costs one turn of that Specialist. The Desk still gets no turn when one of its own proposals is held. - **Proposal card:** I added something you didn't ask for. A card awaiting your approval would say what the proposal will wait on.  **Not verified** - I only read code and documents. I ran no build, tests or plan check; the task's `plans` check runs the last of these. - `SAL-TK-1302` has not merged, so I haven't seen its changes. `SAL-PL-124a` is to reread the places it touches. | 131093 | 3a38bf57 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 3 | claude-opus-5-6 (high) | passed: - unverified: SAL-TK-1302's changes were not read   SAL-PL-124a waits on SAL-TK-1302, which changes `SpecialistRoom.ProposeTask`, `MachineCommands.cs`, `McpToolServer.cs` and `specialist.md`. This worktree does not hold that work, so whether the text of SAL-PL-124a still fits those places was not checked. The plan now says this under "Open" and has SAL-PL-124a read the places anew. Once SAL-TK-1302 has merged, compare `DesksAlone` and `AnswerSpecialistAsync` with "What is there already". Expected: `DesksAlone` still refuses `after`, and `AnswerSpecialistAsync` still makes an approval wait only for a fork. | 243370 |  |

## Texts that judged

- review attempt 3: role `6B78692D716DC8E8`, templates `DF5324D104E7C1F4`

## Checks

- check attempt 1: `plans` exited 0
- check attempt 2: `plans` exited 0
- check attempt 3: `plans` exited 0

## Tool calls

- plan attempt 1: `search_files` 51, `read_board` 2, `read_file` 30, `plan_note` 1
- review attempt 1: `read_file` 19, `search_files` 25, `list_files` 1
- plan attempt 2: `list_files` 1, `read_file` 16, `search_files` 9, `plan_note` 1
- review attempt 2: `read_file` 21, `search_files` 15, `list_files` 1, 1 refused
- plan attempt 3: `list_files` 1, `read_file` 8, `search_files` 11, `read_board` 1, `plan_note` 1
- review attempt 3: `read_file` 16, `search_files` 11, 1 refused

## Session compressions

- plan attempt 1: 1
- review attempt 1: 1

## Loops

- review back to plan, iteration 1
- review back to plan, iteration 2

## Friction

- waited: 20 min in all to start or for the machine's resources
- refused: review attempt 2: `read_file` refused once: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- refused: review attempt 3: `read_file` refused once: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 3: passed with findings: "- unverified: SAL-TK-1302's changes were not read   SAL-PL-124a waits on SAL-TK-1302, which changes `SpecialistRoom.ProposeTask`, `MachineCommands.cs`, `McpToolServer.cs` and `specialist.md`. This worktree does not hold that work, so whether the text of SAL-PL-124a still fits those places was not checked. The plan now says this under "Open" and has SAL-PL-124a read the places anew. Once SAL-TK-1302 has merged, compare `DesksAlone` and `AnswerSpecialistAsync` with "What is there already". Expected: `DesksAlone` still refuses `after`, and `AnswerSpecialistAsync` still makes an approval wait only for a fork."

## Files reported changed

- `docs/salon/plans/SAL-PL-124-specialists-in-the-dependency-graph.md`
