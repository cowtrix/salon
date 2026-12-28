---
task: 20261228-1044-reviewed
address: SAL-TK-1072
workflow: reviewed
steps: SAL-PL-98b
stopped: reviewed
started: 2026-12-27T23:44:22Z
ended: 2026-12-28T01:41:11Z
branch: sal/tk-1072
base: a2a57533bfceb7be95fde96764dc99b7979c5479
tokens: 1470107
by-model: claude-opus-5-6=359887, claude-sonnet-5-6=750333
budget: 0
---

# Task 20261228-1044-reviewed

## Task

> Your step's line in the plan says what is wanted. This brief says where to start, what is settled, and traps found by reading the code as SAL-PL-98a left it. Nothing was built or run for it.
>
> ## Settled by the person
>
> Read "Decided" and "The author's choices" in `docs/salon/plans/SAL-PL-98-forks-hold-work-and-stale-ones-close.md`. Two answers govern this step:
> - Q123, "Only the certain cases": "Salon closes a draft whose subject no longer waits (it can never be sent), and a fork once everything it holds has ended. Where what a fork is only about lands or ends, salon tells the agent, which withdraws or keeps it." So here salon closes no fork.
> - Q124, "Only if the fork waits on you": "A turn where the fork still counts as waiting on you, so it is closed or kept promptly; news of advice waits for the next turn. Costs about one extra agent turn per such landing."
>
> `holds`, `blocks` on `choose`, advice, Dismiss, Release and salon closing forks are later steps' work.
>
> ## Recording: about, who and why
>
> - `src/Salon.Core/Desk.cs`: `ForkPut` gains the addresses. `ForkWithdrawn` has only `Id`; copy `DraftWithdrawn` (`By`, `Reason`) and `Draft.Withdrawal`. One difference: an old `ForkWithdrawn` may be a Desk's or a Specialist's, so without `By` it must not name the wrong agent.
> - `src/Salon.Core/Conversation.cs`: the fold of `ForkWithdrawn`, after that of `DraftWithdrawn`.
> - `src/Salon.Engine/ForkAnswers.cs`: the two `ForkAnswers.Withdraw` overloads write the event.
> - `src/Salon.Tools.Mcp/McpToolServer.cs`: `Ask`, `Choose`, `Withdraw`. For the reason copy the tool `WithdrawDraft` and the check in `DeskRoom.WithdrawDraft`.
> - Trap: these tools pass a positional string array. `SpecialistRoom` dispatches by its length (`ask` 3 or 4, `choose` 5 or 6, `withdraw` 1), and `Put` takes the last item as `sources`. A task's author calls the same `ask` and `choose`. `about` must not be read as `sources` or the reverse, and an author's call must do what it does now.
> - Trap: in `DeskRoom.Choose` an option's draft has an `about` of its own (`offered.About`), which names a problem. Keep the two apart in code and in the tools' descriptions.
>
> ## Finding and judging an address
>
> - `ProposalWaits.StateOf` in `src/Salon.Engine/ProposalWaits.cs` judges a task, a proposal or a step. A proposal's `after` relies on its answer of Unknown for a whole plan, so leave that, and add a separate member of the class for a whole plan. `PlanSideBySide.Ended` tells whether a plan has ended; a declined plan ended without landing.
> - Trap: `ProposalWaits` reads the proposals of the Desk's log only, not scoped by checkout, so a Specialist's own proposal is Unknown. Either make it judged or refuse it plainly; never record an address that the round can never judge. For another checkout's proposal, see `DeskRoom`'s refusal "it is a proposal of another checkout's Desk".
> - The line refuses only an address that salon cannot find. Do not refuse work that has ended already when the fork is put; say in your account what happens then.
>
> ## Telling once, in the server's round
>
> - For the new `src/Salon.Engine/ForkNews.cs` copy `DraftClosings.Close` in `DraftSubjects.cs`: it reads with `ToldTo(checkout)`, returns early where nothing is open, and one unreadable thing keeps no other from being judged. `ProposalWaitsFactory.Drafts` in `Factories.cs` makes it; `PlanRunner.CloseDrafts` calls it.
> - In `PlanRunner.RunOnceAsync` tell the news before `PassAsync` and `SpecialistsAsync`, so that the turn comes in the same round. A pause stops the turn, not the telling.
> - `OwnerNews.Tell` in `src/Salon.Engine/OwnerNews.cs` tells a line under a key, and `TellRequests` there tells a Specialist once per key. The file is not in your `Files:`, but you may write there. Make the key of the fork and the address together: a restarted server then repeats nothing, and two forks about one task are both told of.
> - The line told names the fork, the address and how the work ended, and says to withdraw the fork with a reason or keep it.
> - Desk: `OwnerNews.Pass` gives one turn for all waiting told keys that `Escalations.Wakes` accepts, and leaves out a paused Desk. Give the new keys their own prefix beside `HeldKeys` in `src/Salon.Core/Escalations.cs`. Not `plan:` or `specialist:`: `DeskRoom.ActCause` and `ActSubject` take those for an escalation or a Specialist's matter, which brings the warning. `ActCause` stays null for fork news alone; a turn that also answers a true escalation is still warned.
> - Specialist: `SpecialistTurns.Waiting` already counts a told key not yet passed, and `OwnerNews.SpecialistTurnsDue` leaves out a paused Specialist.
> - Trap: a Specialist hears of a task's end by this news, by a wait (`wait_on_task`), and by its own task's `task-landed` or `task-declined`. `SpecialistEvents.AddHeard` joins the last two, but only within one look. Fork news goes through the conversation and the others through the inbox's batches, so one end can arrive in either order and in different rounds. Told one way, it must not be told another way or give a second turn. Where a wait or its own task tells it, the Specialist must still see that its fork is about that task.
>
> ## The page and the texts
>
> - `src/Salon.UI/QuestionWidgets.cs`, `Of(Fork fork, string from)`, builds the widgets of these forks; `AskWidget` and `ChooseWidget` are in `IWorldFeed.cs`. The other `Of` members serve tasks and plans and stay.
> - `ChooseView.razor` and `AskView.razor` say nothing for a withdrawn item. Copy `DraftView.razor`: `Withdrawal`, given as `Said`, is cut on the one line, and the body has the whole reason. A task's withdrawn question uses the same views and has no reason.
> - `layout.md` already says of an ended item that it "says who ended it and why where that is recorded". Change it only if that is not true of forks.
> - `src/Salon.Mock/Scenes.cs`: copy its ended drafts for an ended fork with a reason.
> - `src/Salon.Core/Texts/desk.md`: the item on `{{withdraw}}`. `specialist.md`: the end of "Asking the person". Say there also what `about` is for.
> - `server.md`: "The Desk", "What a Specialist hears", "A Specialist's turns", "What a Specialist asks".
>
> ## Tests
>
> - `tests/Salon.Engine.Tests/DeskForkWithdrawTests.cs`: fixture `NoteDesk`, helper `Put`. Its calls of `withdraw` will need a reason.
> - `tests/Salon.Host.Tests/DraftClosingTests.cs`: helper `Round` runs one look on real logs; copy it for `ForkNewsTests`.
> - `tests/Salon.Engine.Tests/SpecialistEventsTests.cs`: copy `A_wait_on_its_own_task_adds_nothing_to_what_its_outcome_tells` for the single telling, in both orders.
> - `tests/Salon.Host.Tests/SpecialistTurnTests.cs` and `PlanRunnerTests.cs` drive `PlanRunner.RunOnceAsync`. Show through it, not only through the new class, that a landing gives one turn, that the next round and a new runner give none, and that work not ended gives none.
> - `tests/Salon.Core.Tests/ConversationTests.cs`: add an old `ForkWithdrawn` with neither field, and a turn for fork news alone that is not warned.
>
> ## Your account
>
> Say how the single telling to a Specialist works and which addresses `about` refuses: the gate after this step is judged from it.
>
> The step's line, as the user approved it: **Forks say what they are about.** `choose` and `ask` of a Desk and a Specialist (`src/Salon.Tools.Mcp/McpToolServer.cs`, `DeskRoom.Choose`, `SpecialistRoom`) take `about`: addresses of tasks, plans, plan steps or proposals. `ForkPut` records them, and salon refuses an address it cannot find. A task's author's questions are unchanged. `withdraw` takes a reason, `ForkWithdrawn` records who closed the fork and why, and `ChooseView` and `AskView` show both on the ended item. The ended item is in the Desk's or the Specialist's conversation in the bar, and is the one greyed line that `SAL-PL-98a` adds to the pending item's shape in `layout.md`. An old `ForkWithdrawn` with no reason still reads. The server's round tells the agent once, for each address a fork is about, that the work landed or ended. A task or a proposal is judged as `ProposalWaits.StateOf` judges it, and so is a step. A whole plan is judged by the same class, without changing what a proposal's `after` accepts. An address that cannot be judged tells nothing. The news of a fork that waits on the person gives the Desk or Specialist a turn, one turn for all the news of a round; a pause of the agent holds the turn. The Desk's turn is given as other news gives one: the news is told under a key that `Escalations.Wakes` in `src/Salon.Core/Escalations.cs` accepts. A Specialist that also hears of the same end from `wait_on_task` or from its own tasks is told of the end once, and takes one turn. A turn given for this news alone is not warned for giving the person no way to act. In this step every open fork waits on the person; `SAL-PL-98d` adds advice, whose news waits for the agent's next turn. `src/Salon.Core/Texts/desk.md` and `specialist.md` say to look at the open forks also when work lands, ends or is settled another way. The step updates `server.md` and `page.md`, and keeps the shape of the pending item in `layout.md`. A test is to catch an agent told twice of one landing, one never told, and a turn given for work that has not ended.
>
> This is step SAL-PL-98b of the plan in docs/salon/plans/SAL-PL-98-forks-hold-work-and-stale-ones-close.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: SAL-PL-98b is built whole and ticked in the plan. The last build passed, and so did the selected tests (92, none failed). I left the full filtered suite to the `check` step.  `choose` and `ask` now take `about`, and `withdraw` takes a reason. The ended item says who withdrew the fork and why. The server tells the Desk or Specialist when the work lands or ends, with one turn per round. `desk.md`, `specialist.md`, `server.md` and `page.md` are updated, and `layout.md` needed no change.  **Telling a Specialist once** - The Specialist's inbox records the ends it has heard (`Ends`) and the ends told through a fork (`ForkEnds`). - Before the server tells a fork's news, it rescans what the Specialist's waits and own tasks have to say, so those are heard first. - If one of them already carries that end, no separate fork news is sent. The line naming the end also names the open fork, so it is one telling and one turn. - If the fork news goes first, `ForkEnds` stops a later wait or own task from telling the same end again. - A fork put after the Specialist has already heard of the end is not told again. - The Desk needs none of this.  **What `about` refuses** - Anything that is not the address of a task, plan, plan step or proposal. - Another checkout's Desk proposal. - Anything salon can't judge: not found, unreadable, or a plan step that no gate carries.  Work that has already ended is accepted, and is normally told at the next round. A task's author who passes `about` is refused, and their questions are otherwise unchanged.  **Not verified** - No test pauses an agent to check that the pause holds this turn. - A whole plan that *landed* has no test (only a declined one does), and neither does `about` through `ask`. - In the `desk-drafts` scene I saw the greyed ended line with who and why, but I couldn't open it to check the body.  **Changed files the plan doesn't list**  \| File \| Why \| \| --- \| --- \| \| `SpecialistInbox.cs` \| Records the ends, so each is told once \| \| `SpecialistTurns.cs` \| Names the open fork in the line about an end \| \| `Factories.cs` \| Builds the new `ForkNews` and passes the waits to `SpecialistRoom` \| \| `MockWorld.cs` \| Lets the scene show a withdrawn fork \| \| `SpecialistAskTests.cs`, `SpecialistFeedTests.cs`, `SpecialistDefinitionNewsTests.cs` \| Updated for changed signatures \| \| `SpecialistEventsTests.cs`, `SpecialistTurnTests.cs` \| New tests for the single telling and the server's round \| | 567837 | dd833228 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: No test has the fork news tell an end first   The brief asks for the single telling to be tested in both orders. `tests/Salon.Engine.Tests/SpecialistEventsTests.cs:213`, `A_merge_that_a_wait_and_an_open_fork_both_await_is_told_once_whichever_looks_first`, says it does so and does not. `ForkTells` (`src/Salon.Engine/SpecialistEvents.cs:136`) begins with `Rescan`, so with `waitLooksFirst: false` the wait still hears the merge first, records it in `Ends`, and the news is refused. Both rows take the same branch. By reading, both would still pass if the `ForkEnds` filter in `SpecialistInbox.Add` (`src/Salon.Core/SpecialistInbox.cs:62`) or the recording of `ForkEnds` were removed. No file under `tests/` names `ForkEnds` or `ForkTells`.      The other order can happen, by reading: while an active Specialist cannot run (its definition cannot be used), `Rescan` answers `Unable` and keeps nothing, `ForkTells` then records the end in `ForkEnds` and the news is told. Once the definition is confirmed, the kept wait hears the same end, and only that filter stops a second telling and a second turn.      To fix: add a test where the news tells first and a later look by the wait, and one by the Specialist's own task, adds no reason. A test of `SpecialistInbox.Add` with `ForkEnds` set for the merged and unmerged matches would guard the filter; the case above would guard the whole path. Rename the present test or its rows so they say what they show. - to fix: No test for a fork about a whole plan that landed   The step's line asks that a whole plan is judged for a fork, and the judging is new code (`StateOfAbout` and `OfWholePlan` in `src/Salon.Engine/ProposalWaits.cs`). The author's account says no test covers a whole plan that landed. A fault there would leave the agent never told, which the step names as a thing the tests must catch. I found no fault by reading. To fix: a test in `ForkNewsTests` with a fork about a plan, told nothing while the plan runs and told once that it landed. - follow-up: server.md promises news a Specialist may not get   `docs/salon/manual/server.md:448` says that ended work given as `about` is accepted and told in the next round. A Specialist that already heard that end from a wait or its own task is not told again, which is right by the design. One clause saying so would make the page true. - follow-up: Comment in ForkTells is not true of an archived one   `src/Salon.Engine/SpecialistEvents.cs:141` says that one that is not active has no inbox. `SpecialistActivations.Archive` sets `Archived` and `Active` and keeps the inbox. The behaviour is not affected as far as I read; the comment misleads. - follow-up: No test that a pause holds the turn for fork news   The author's account says this has no test. Existing tests show that a paused Specialist and a paused repository are given no turn for other causes (`SpecialistTurnTests`), so the risk is small. A case with fork news as the only cause would settle it. - follow-up: No test gives about through ask   The author's account says `about` is tested through `choose` only. The dispatch for `ask` reads as sound. | 433256 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: SAL-PL-98b is built and ticked, and the gaps the review found are now tested. The build passes, and 150 selected tests pass. The full filtered suite is left to the `check` step.  `choose` and `ask` now take `about`, and `withdraw` takes a reason. The ended item says who withdrew the fork and why. The server tells the Desk or Specialist when the work lands or ends, with one turn per round. `desk.md`, `specialist.md`, `server.md` and `page.md` are updated; `layout.md` needed no change.  **Telling a Specialist once** - The Specialist's inbox records the ends it has heard (`Ends`) and the ends told through a fork (`ForkEnds`). - Before the server tells a fork's news, it rescans the Specialist's waits and own tasks, so those are heard first. - If one of them already carries that end, no separate fork news is sent. The line naming the end also names the open fork, so it is one telling and one turn. - If the fork news goes first, which happens while the Specialist cannot run, `ForkEnds` stops a later wait or own task from telling the same end again. - A fork put after the Specialist has already heard of the end is not told again. - The Desk needs none of this.  **What `about` refuses** - Anything that is not the address of a task, plan, plan step or proposal. - Another checkout's Desk proposal. - Anything salon can't judge: not found, unreadable, or a plan step that no gate carries.  Work that has already ended is accepted and is normally told at the next round. A task's author who passes `about` is refused, and their questions are otherwise unchanged.  **Added in this attempt, after the review** - **News first:** a new test has the fork news tell an end first, then checks that neither a wait nor the Specialist's own task repeats it. Both cases fail when the `ForkEnds` filter is removed. - **Renamed test:** the earlier "whichever looks first" test now says what it shows. - **Other tests:** a whole plan that landed, a paused Desk, and `about` through `ask`. - **Text:** `server.md` now says a Specialist already told of an end is not told again, and a wrong comment in `ForkTells` is fixed.  **Not verified** - On the page, I opened a withdrawn choice and saw who withdrew it and why. No scene has a withdrawn open question (`AskView`), so that one was not seen in a browser.  **Changed files the plan doesn't list**  \| File \| Why \| \| --- \| --- \| \| `SpecialistInbox.cs` \| Records the ends, so each is told once \| \| `SpecialistTurns.cs` \| Names the open fork in the line about an end \| \| `Factories.cs` \| Builds the new `ForkNews` and passes the waits to `SpecialistRoom` \| \| `MockWorld.cs` \| Lets the scene show a withdrawn fork \| \| `SpecialistAskTests.cs`, `SpecialistFeedTests.cs`, `SpecialistDefinitionNewsTests.cs` \| Updated for changed signatures; `SpecialistAskTests.cs` also has the `ask` test \| \| `SpecialistEventsTests.cs`, `SpecialistTurnTests.cs` \| Tests for the single telling and the server's round \| | 182496 | ac616c65 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: A withdrawn open question was not seen in a browser   I looked at a withdrawn choice in the scene `desk-drafts`: one greyed line, 'Withdrawn by the Desk: …', cut short. No scene has a withdrawn question, so `AskView` was judged by reading only; its markup matches that of `ChooseView`. `SpecialistFeedTests` covers the words the widget holds, not the view. To settle it, withdraw an open question of a Specialist in a running salon and expect the same greyed line, opening to the whole reason. - follow-up: An open fork already told by a wait is rescanned each round   Where a wait or an own task told the end, `ForkNews.Tell` (`src/Salon.Engine/ForkNews.cs`) returns false and records no `OwnerTold` key. While the Specialist keeps that fork open, each round of the server therefore calls `SpecialistEvents.ForkTells` again. That makes a full `Rescan` and takes the activations' lock, which the background overload of `Rescan` is written to avoid where nothing changed. Nothing is told twice, so the behaviour is right and only work is wasted. Looking at `Ends` before rescanning, or recording that the pair of fork and address is settled, would end it. I found this by reading and measured no time. - follow-up: The single telling does not join a plan's step to its task   `ProposalWaits.TaskOf` gives a task only for a task's or a proposal's address. If a Specialist's fork is about a plan's step or a whole plan, and that Specialist also waits on the task that lands it, it can be told both that the task merged and that the step or plan is done. The brief speaks of a task's end, and `server.md` says 'A task's end', so this is within what was asked. The gate SAL-PL-98c, which judges how an agent learns of ended work, should know of the limit. I found this by reading and did not run it. | 286518 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,365 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 12,370 tests passed

## Tool calls

- implement attempt 1: `read_file` 80, `search_files` 72, `build` 8, `test` 3, `look` 7, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 21, `build` 3, `search_files` 17, `test` 1, `look` 1
- implement attempt 2: `search_files` 32, `list_files` 1, `read_file` 13, `test` 3, `build` 1, `look` 5
- review attempt 2: `read_file` 16, `build` 1, `search_files` 14, `test` 1, `look` 1, 1 refused

## Session compressions

- implement attempt 1: 3
- review attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "This file has 1 part(s). Give part from 1."
- compressed: implement attempt 1: session compressed 3 times; tokens before each: 177952, 165050, 167005
- waited: 1 h 0 min in all to start or for the machine's resources
- refused: implement attempt 1: `look` refused once: "Give a view: the name of what the project is to serve."
- refused: review attempt 2: `read_file` refused once: "This file has 7 part(s). Give part from 1."
- review finding: review attempt 2: passed with findings: "- unverified: A withdrawn open question was not seen in a browser   I looked at a withdrawn choice in the scene `desk-drafts`: one greyed line, 'Withdrawn by the Desk: …', cut short. No scene has a withdrawn question, so `AskView` was judged by reading only; its markup matches that of `ChooseView`. `SpecialistFeedTests` covers the words the widget holds, not the view. To settle it, withdraw an open question of a Specialist in a running salon and expect the same greyed line, opening to the whole reason. - follow-up: An open fork already told by a wait is rescanned each round   Where a wait or an own task told the end, `ForkNews.Tell` (`src/Salon.Engine/ForkNews.cs`) returns false and records no `OwnerTold` key. While the Specialist keeps that fork open, each round of the server therefore calls `SpecialistEvents.ForkTells` again. That makes a full `Rescan` and takes the activations' lock, which the background overload of `Rescan` is written to avoid where nothing changed. Nothing is told twice, so the behaviour is right and only work is wasted. Looking at `Ends` before rescanning, or recording that the pair of fork and address is settled, would end it. I found this by reading and measured no time. - follow-up: The single telling does not join a plan's step to its task   `ProposalWaits.TaskOf` gives a task only for a task's or a proposal's address. If a Specialist's fork is about a plan's step or a whole plan, and that Specialist also waits on the task that lands it, it can be told both that the task merged and that the step or plan is done. The brief speaks of a task's end, and `server.md` says 'A task's end', so this is within what was asked. The gate SAL-PL-98c, which judges how an agent learns of ended work, should know of the limit. I found this by reading and did not run it."

Said by agents, in their own words:

- implement attempt 1:
  > Two build/test calls each waited about 5 minutes in the queue, a third of the step's 30 minutes. Showing the queue position, or letting a call wait without counting against the step's time, would have spared it. Separately, `look` has no way to click one of several like elements (`.ended-line` matched 6) when its title is cut short in the page.

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/Conversation.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Escalations.cs`
- `src/Salon.Core/SpecialistInbox.cs`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Core/Texts/specialist.md`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/ForkAnswers.cs`
- `src/Salon.Engine/ForkNews.cs`
- `src/Salon.Engine/ProposalWaits.cs`
- `src/Salon.Engine/SpecialistEvents.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `src/Salon.Engine/SpecialistTurns.cs`
- `src/Salon.Host/PlanRunner.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `src/Salon.UI/IWorldFeed.cs`
- `src/Salon.UI/QuestionWidgets.cs`
- `src/Salon.UI/World/Widgets/AskView.razor`
- `src/Salon.UI/World/Widgets/ChooseView.razor`
- `tests/Salon.Core.Tests/ConversationTests.cs`
- `tests/Salon.Engine.Tests/DeskForkWithdrawTests.cs`
- `tests/Salon.Engine.Tests/ForkNewsTests.cs`
- `tests/Salon.Engine.Tests/SpecialistAskTests.cs`
- `tests/Salon.Engine.Tests/SpecialistDefinitionNewsTests.cs`
- `tests/Salon.Engine.Tests/SpecialistEventsTests.cs`
- `tests/Salon.Host.Tests/SpecialistFeedTests.cs`
- `tests/Salon.Host.Tests/SpecialistTurnTests.cs`
