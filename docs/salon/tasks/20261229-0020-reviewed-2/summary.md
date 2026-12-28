---
task: 20261229-0020-reviewed-2
address: SAL-TK-1115
workflow: reviewed
steps: SAL-PL-98g
stopped: reviewed
started: 2026-12-28T13:20:17Z
ended: 2026-12-28T14:20:40Z
branch: sal/tk-1115
base: a66d02d22520a0dfcb64d2dafa43e542dd3b43c2
tokens: 1507810
by-model: claude-opus-5-6=411335, claude-sonnet-5-6=685140
budget: 0
---

# Task 20261229-0020-reviewed-2

## Task

> The step's line is the whole of what is wanted. This brief says where it lands in the code on the plan's branch, and what is easy to get wrong. It comes from reading; nothing was run, so check a claim before you rely on it.
>
> SETTLED BY THE PERSON (cowtrix; "Decided" in `docs/salon/plans/SAL-PL-98-forks-hold-work-and-stale-ones-close.md`)
> - "A Dismiss button on every open fork, with a reason you may give. All its holds lift, it is recorded as dismissed by you, and the agent is told at its next turn without being given one."
> - Salon closes only the certain cases: "a fork once everything it holds has ended".
> - Read also "The author's choices" there: "Release", "Where the turn does not end well", "A fork that holds work and also says in words what waits", and "Dismiss is on the page only". Add no command to `salon`.
>
> RECORDING
> - `src/Salon.Core/Desk.cs`: `ForkWithdrawn.By` knows `desk` and `specialist`; add the person and salon. An old record with an empty `By` must still read. `Fork.Open` and `Fork.Withdrawn` are what the rest asks; a released fork is answered, not withdrawn. `ForkReleased` needs its line in `src/Salon.Core/Events.cs`, beside `forkWithdrawn`.
> - `src/Salon.Core/Conversation.cs`, the fold of `ForkWithdrawn`: it takes the fork's acts out of `OpenActs`. The fold of `DraftWithdrawn` above it does not when salon closed the draft, "so that closing a draft gives the Desk no turn". A dismissal and salon's closing need the same.
> - `src/Salon.Engine/ForkAnswers.cs`, `ForkAnswers.Withdraw`: copy its `RecordIf` loop, so that an answer in another process cannot come between check and write. It refuses an empty reason, but a person may dismiss without one. Its refusals speak to an agent ("Say why you take it back"). Write the line that tells the agent in the same `RecordIf` as the record, as `ForkAnswers.Record` does.
>
> NO TURN FROM DISMISS OR RELEASE
> - `src/Salon.Cli/MachineCommands.cs`: the Specialist's path calls `ForkAnswers.Record` and then `GiveSpecialistTurnAsync`; the Desk's is `AnswerForkAsync`, which calls `DeskTurnAsync`. Dismiss and Release must return before either.
> - The server gives turns too. A Specialist with a word of the person's pending is found due, and a Desk is for any key that `Escalations.Wakes` accepts. So the new line is said by `ConversationState.Salon`, not `Human`, and under no waking key.
> - After Release the answer itself stays pending, and a turn still owed for the answer may come. Release only adds none.
>
> THE HOLD (`src/Salon.Engine/ForkHolds.cs`)
> - `Holding` and `Standing` each decide which forks still hold. Both must leave out a released fork, or the work goes on while the page still says it is held.
> - `ForkHoldWords` has the words for "the agent has still to act on the answer" and why no turn is coming. Use them; add no second wording.
> - `ForkNews.SayUntold` says an answer again that was kept from a turn. A released fork's answer must still reach its agent.
>
> COUNTING AN ANSWERED FORK
> - `WaitRule.OpenItems` takes a `ConversationState` alone. Whether a turn failed is in that state; whether a Specialist is active is not, and `ForkHolds.Stall` in the engine finds it. Keep one judgement: give the rule what it cannot know, and do not write `Stall` a second time in Core.
> - Its callers are three places in `src/Salon.Host/DeskFeed.cs`: the node's mark, a Specialist's count, and whether a repository waits. All three must agree.
> - `ForkHolds.Stamp` moves only with the conversation logs. Activating a Specialist moves no log, so check that the page's count and words follow an activation.
> - One case found in the review of SAL-PL-98d: when salon's process stops twice during the Desk's turn on an answer, the server does not try a third time. No turn comes without the person then either, so this fork must count as waiting on the person and have "Release". See whether `Stall` recognises it, and give it a test.
> - A paused agent, one at its limit and one whose budget is spent do not make the fork count: their turn comes later by itself.
>
> SALON CLOSES SPENT FORKS (`src/Salon.Engine/ForkNews.cs`)
> - `TellIn` goes through the open forks in each round, and `waits.StateOfAbout` judges an address: `Done` and `EndedUnmerged` have ended, everything else has not. Pass it the proposals as `Tell` does.
> - Close before telling news. Otherwise a fork that is about and holds the same task gives the agent a turn on a fork that salon then closes.
> - A fork with `blocks` words is kept and its agent told, once for each address, also where an address is in both `about` and `holds`.
> - The class summary says "It closes nothing", which will no longer be so.
> - An answered fork cannot be withdrawn, so salon does not close one whose held work has ended.
>
> THE PAGE
> - `src/Salon.UI/World/Widgets/ChooseView.razor` and `AskView.razor`: `CanWithdraw` draws "Withdraw", and `ConversationView.razor` sets it for a task's questions. Those stay. "Dismiss" is for a Desk's and a Specialist's forks, advice included, and shows the reason's field only once pressed. A plan's choices are drawn by `ChooseView` too and get neither button.
> - `PendingItem.razor`: `ActionsBesideLine` and `Stated` are there for an item that is one line and still has a move. `ProposalView.razor` is the example, for a proposal that waits.
> - `src/Salon.UI/QuestionWidgets.cs`, `Of(Fork, ...)`: it names the Desk where `By` is `desk` and the Specialist for anything else, so a dismissal by the person or by salon would be put down to the Specialist. This file is not in the step's `Files:` item, but it is in the territory and must change.
> - `src/Salon.Host/PairedPage.cs`: its wrapper passes `AnswerAsync` on. A new member left out of the wrapper is answered by the interface's default body, so a paired phone would be refused. Going through `AnswerAsync`, as "Drop wait" does with `Widgets.DropWait`, avoids that. Look at `src/Salon.Host/FreshCommands.cs`, which may treat an answered item as past answering.
>
> SEE THESE DRAWN, in `src/Salon.Mock/Scenes.cs`: a dismissed question as well as a dismissed choice, each with and without a reason; an answered fork that still holds, with "Release"; and the "Blocks" line on a choice, which the review of SAL-PL-98d found that no test or scene draws.
>
> TESTS
> - Copy `tests/Salon.Engine.Tests/DeskForkWithdrawTests.cs` for dismissal, `ForkHoldsTests.cs` for a hold after an answer, and `ForkNewsTests.cs` for what the round closes.
> - `src/Salon.Engine/Driver.cs` was merged with the repository's branch just before this step, and only part of the slow tests ran on the result. Run `dotnet test -m:1 --filter "Tier=process"` once near the end and report the result, with the name of any test that fails and whether it fails without your change. If your tools cannot run it, say so in your account.
>
> The step's line, as the user approved it: **Dismiss, Release, close spent forks.** Every open fork and question of a Desk or a Specialist has a "Dismiss" button with a reason the person may give. The fork is an item in the bar, of which `layout.md` says "Open, it has its buttons": "Dismiss" is one of the item's buttons, the field for the reason appears after "Dismiss" is pressed, and a dismissed fork is the one greyed line that `SAL-PL-98a` defines, with the reason. Dismissing records `ForkWithdrawn` by the person with the reason, lifts the holds, and tells the agent at its next turn without giving it one. It goes through the command that answers a fork, so a paired device may dismiss where it may answer. A task's questions keep "Withdraw". An answered fork that still holds work has not ended: under the line with the answer it says that the agent has still to act on it, and why no turn is coming, and it has the button "Release". "Release" records `ForkReleased` by the person, lifts the hold at once, keeps the answer pending for the agent, and tells the agent at its next turn without giving it one. A paired device may release where it may answer. An answered fork that holds work, and whose turn failed or was refused or whose Specialist is not active, counts as waiting on the person, so that held work is not stuck unseen. Once an answered fork holds nothing, it is the one line with the answer, as now. The step changes the line of `layout.md` "Answered, it is one line with the answer and who gave it" to say so. The server's round withdraws, as salon and with a reason that names the ended work, a fork that holds work once everything it holds has landed or ended, judged as `SAL-PL-98b` judges it. A fork that also has `blocks` words is kept, and its agent told as `SAL-PL-98b` tells it. Work that cannot be judged has not ended. The step updates `desk.md`, `specialist.md`, `server.md`, `page.md` and, in the pending item's shape, `layout.md`, to say that a fork and a question have "Dismiss". A test is to catch a fork closed while one thing it holds still lives, a dismissal that gives the agent a turn, work that stays held after "Release", and a failed turn that leaves work held with no "Release" to press and counted nowhere.
>
> This is step SAL-PL-98g of the plan in docs/salon/plans/SAL-PL-98-forks-hold-work-and-stale-ones-close.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-98g` is built and ticked in the plan. The build passes and every test I ran passes, but I could not run the whole process tier.  **What changed** - **Dismiss:** every open fork and question of a Desk or a Specialist has the button, with a reason you may leave empty. It records `ForkWithdrawn` by the person, lifts the holds and gives no turn. The agent is told at its next turn. - **Release:** an answered fork that still holds work says so under its line, with why no turn is coming, and has the button. It records `ForkReleased` and keeps the answer pending. - **Waiting on you:** such a fork is counted when its turn failed or was refused, or its Specialist is not active. - **Closing spent forks:** the server withdraws an open fork once everything it holds has ended. One that also has `blocks` words is kept and its agent told. - **Scene and docs:** I added the mock scene `forks-set-aside` and looked at it in the page. I updated the manual pages, `layout.md` and the two agent texts.  **Not verified** - **Process tier:** I have no shell, so `dotnet test -m:1 --filter "Tier=process"` was not run. I ran the Core and UI test projects whole and the related Host and Engine classes, all tiers. The only two failures were UI tests on my new scene, which had no task. After the fix the UI project passed: 4566 tests. - **Live feed:** no test covers the counts in the running page, or them changing when a Specialist is activated (it looks again after 3 seconds). - **Paired phone:** not tried. Its wrapper passes the same answer command on unchanged.  **Files changed that the step did not list** - `ConversationHost.cs`: keeps the "released" line to the right checkout. - `QuestionWidgets.cs`: would otherwise have credited your dismissal, or salon's closing, to the Specialist. - `DismissMove.razor` (new): the button and reason field, shared by both widgets. - `ConversationView.razor`, `SentMoves.cs`, `salon.css`: show the buttons, notice the change after a press, and style them. - `MockWorld.cs`: the mock's buttons and the new scene. - `DeskTests.cs` (Core), `ForkHoldsTests.cs`, `DeskCommandTests.cs`: the new count signature, and tests that neither button starts a turn.  Listed files I did not need to change: `FolderTaskFeed.cs`, `FreshCommands.cs`, `PairedPage.cs`, `PlanRunner.cs` and `PendingItem.razor`.  **Two small things for later** - A fork marked as waiting on you stays marked while a retry turn is running. - For a kept fork, salon's news says the fork "is about" work that it actually holds. | 541447 | e8d2d296 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: No test covers the count and Release as the page shows them   SAL-PL-98g asks for a test that catches "a failed turn that leaves work held with no Release to press and counted nowhere". None does. `ForkDismissTests.Waiting()` (tests/Salon.Engine.Tests/ForkDismissTests.cs:26) builds the list of stuck forks itself and hands it to `WaitRule.OpenItems`, so it repeats what `DeskFeed` does and never runs `DeskFeed`. No test names `ForkHolding`. By reading: if `DeskFeed.Stuck` returned nothing, or `RefreshHolding` never ran, or `QuestionWidgets.Of` got no holding, no test I found would fail, and the person would see exactly the named fault.      The author's tools could give this proof. `tests/Salon.Host.Tests/SpecialistFeedTests.cs` is in the first tier (18 tests passed when I ran it), has a Desk and two Specialists, a hand clock and `Look()`, and already checks `World`, `Specialist(..).Waiting` and the widgets.      Add there, for a Desk and for a Specialist: an answered fork that holds work and whose turn failed is counted in the world (and in `Specialist(..).Waiting` for the Specialist), its widget has `Holding`, and both end after `ForkAnswers.Release`. Add one for an answered holding fork of a Specialist that is not active: it counts, and stops counting after `Activate` and a `Look()` with nothing written to a conversation. That is the only proof that the count follows an activation. - to fix: Focus is lost on pressing "Dismiss" and "Release"   Seen in the scene `forks-set-aside`. After "Dismiss" is pressed, the button is replaced by the reason's field, and focus falls to the page's body, so a person at the keyboard must find the field again. After "Release" is pressed with Enter, focus is on the body too.      Give the reason's field the focus when it opens, as `StartTask.razor:141` and `Toolbar.razor:932` do with `FocusAsync`. Give "Dismiss" the focus back on "Cancel". After "Release" or a dismissal, put it on the item's own line. - follow-up: A refused dismissal's reason lands in the answer box   By reading, not seen. `OnParametersSet` in `AskView.razor:122` and `ChooseView.razor:226` copies the text of any `SentAnswer` that was not done into `_text`, and a dismissal's reason is sent as a `SentAnswer`. A refused dismissal would leave its reason in the box for the answer, from where it could be sent as an answer. - follow-up: "No turn is coming" stands while a retry runs   The author says this too. While a turn runs that takes up the answer after a failed one, the fork still says that no turn is coming because its turn failed, and still counts as waiting on the person. It rights itself when the turn ends. - follow-up: No test that a Specialist's dismissal gives no turn   `DeskCommandTests` checks that Dismiss and Release of a Desk's fork ask for no turn. The Specialist's way through `MachineCommands` has no such test. By reading it is right: it returns before the turn is given. - unverified: The process tier was not run   No agent of this task can run it, and the change touches `DeskTests.cs`, which has tests of that tier. Run `dotnet test -m:1 --filter "Tier=process"` and expect all to pass. Compare any failure with the branch without this change. - unverified: Dismiss and Release from a paired phone were not tried   By reading, both go through the command that answers a fork, which a paired device may use. On a paired phone, dismiss an open question and release an answered fork that holds work. Expect both to be done, and no turn to start. | 510400 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: `SAL-PL-98g` is built and ticked in the plan, and both points the review sent back are fixed. The build passed, and the Core and UI test projects passed whole (2996 and 4568 tests). The related Host and Engine classes passed too. The process tier was not run.  **What it does** - **Dismiss:** every open fork and question of a Desk or a Specialist has the button, with a reason you may leave empty. It records `ForkWithdrawn` by the person, lifts the holds and gives no turn. The agent is told at its next turn. - **Release:** an answered fork that still holds work says so under its line, with why no turn is coming where that is known, and has the button. It records `ForkReleased`, keeps the answer pending and gives no turn. - **Waiting on you:** such a fork is counted when its turn failed or was refused, or its Specialist is not active. - **Closing spent forks:** the server withdraws an open fork once everything it holds has ended. One that also has `blocks` words is kept and its agent told. - **Scene and docs:** the mock scene `forks-set-aside` shows these states. The manual pages, `layout.md` and the two agent texts are updated.  **Fixed since the review** - **Page tests:** `SpecialistFeedTests` now checks the counts, the hold as drawn and Release, for a Desk and a Specialist. It also checks that activating a Specialist clears the count with nothing written to a conversation. - **Focus:** the reason field takes it when it opens, and "Cancel" gives it back to "Dismiss". After a dismissal or Release it goes to the item's own line. I checked all four by keyboard focus in the page. - **Refused dismissal:** its reason is no longer put back in the answer box. No test covers this. - **Specialist turns:** a test now checks that dismissing or releasing from the page gives a Specialist no turn.  **Not verified** - **Process tier:** I have no shell, so run `dotnet test -m:1 --filter "Tier=process"` and expect all to pass. The change touches `tests/Salon.Core.Tests/DeskTests.cs`, which has tests of that tier. - **Paired phone:** Dismiss and Release were not tried. By reading, both go through the command that answers a fork, so on a phone both should work and no turn should start.  **Left for later** - A fork marked as waiting on you stays marked, and says no turn is coming, while a retry turn is running. - For a kept fork, salon's news says the fork "is about" work that it actually holds.  **Files changed that the step did not list** - `ConversationHost.cs`: keeps the "released" line to the right checkout. - `QuestionWidgets.cs`: would otherwise have credited your dismissal, or salon's closing, to the Specialist. - `DismissMove.razor` (new): the button and reason field, shared by both widgets. - `ConversationView.razor`, `SentMoves.cs`, `salon.css`: show the buttons, keep focus, notice the change after a press, and style them. - `MockWorld.cs`: the mock's buttons and the new scene. - **Tests:** `DeskTests.cs`, `ForkHoldsTests.cs`, `DeskCommandTests.cs`, `SpecialistFeedTests.cs`, `SpecialistAnswerTests.cs` and `ConversationRowsViewTests.cs`.  I did not need to change these listed files: `FolderTaskFeed.cs`, `FreshCommands.cs`, `PairedPage.cs`, `PlanRunner.cs` and `PendingItem.razor`. | 143693 | 48f7b738 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: Only part of the process tier was run   With `everyTier` I ran 22 classes of the slow tests nearest this change: the Desk's commands, turns, races, page and whole run, the chat and mock pages in the browser, and the end-to-end, merge and hardening tests on git. All 115 passed. The brief asks for the whole tier once, because `Driver.cs` was merged just before this step. Run `dotnet test -m:1 --filter "Tier=process"` and expect all to pass. Compare any failure with the branch without this change. - unverified: Dismiss and Release from a paired phone were not tried   By reading, both reach `AnswerAsync`, which `PairedPage.cs:91` passes on. On a paired phone, dismiss an open question and release an answered fork that holds work. Expect both to be done and no turn to start. - follow-up: "No turn is coming" stands while a retry runs   `ForkHolds.Stall` judges by `FailedUpTo` and does not ask whether a live process now gives a turn on the answer. While a retry runs after a failed turn, the fork still says that no turn is coming, still counts as waiting on the person and still offers "Release". It rights itself when the turn ends. - follow-up: News of a kept fork says it "is about" what it holds   `ForkNews.Tell` uses one sentence for `about` and `holds`. A fork kept for its `blocks` words tells its agent "Your open fork X is about SAL-TK-n" of work that it holds. The agent can act on it, but the words are not exact. `ForkAnswers.Release` likewise calls a question a "fork", where `Dismiss` and salon's closing tell the two apart. - follow-up: No test holds a refused dismissal's reason   `ConversationView.razor:518` now sends no text with a dismissal, so a refused one no longer puts its reason in the answer box. This mends the earlier finding by reading. No test fails if that line goes back to sending the reason. | 312270 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `D6FCBA3692F9235D`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,631 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 12,637 tests passed

## Tool calls

- implement attempt 1: `read_file` 84, `search_files` 51, `build` 4, `test` 2, `look` 6, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 30, `build` 1, `search_files` 25, `look` 10, `test` 2, 2 refused
- implement attempt 2: `read_file` 22, `search_files` 20, `list_files` 1, `test` 4, `build` 1, `look` 4, 1 refused
- review attempt 2: `read_file` 21, `build` 1, `search_files` 9, `look` 3, `test` 4

## Session compressions

- implement attempt 1: 2
- review attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "No match for after in this file."
- compressed: implement attempt 1: session compressed 2 times; tokens before each: 172618, 166802
- refused: implement attempt 1: `search_files` refused once: "Give limit as a whole number of 1 or more."
- refused: review attempt 1: `read_file` refused 2 times: "This file has 6 part(s). Give part from 1."
- refused: implement attempt 2: `edit_file` refused once: "Give text that occurs exactly once in this file."
- waited: 5 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- unverified: Only part of the process tier was run   With `everyTier` I ran 22 classes of the slow tests nearest this change: the Desk's commands, turns, races, page and whole run, the chat and mock pages in the browser, and the end-to-end, merge and hardening tests on git. All 115 passed. The brief asks for the whole tier once, because `Driver.cs` was merged just before this step. Run `dotnet test -m:1 --filter "Tier=process"` and expect all to pass. Compare any failure with the branch without this change. - unverified: Dismiss and Release from a paired phone were not tried   By reading, both reach `AnswerAsync`, which `PairedPage.cs:91` passes on. On a paired phone, dismiss an open question and release an answered fork that holds work. Expect both to be done and no turn to start. - follow-up: "No turn is coming" stands while a retry runs   `ForkHolds.Stall` judges by `FailedUpTo` and does not ask whether a live process now gives a turn on the answer. While a retry runs after a failed turn, the fork still says that no turn is coming, still counts as waiting on the person and still offers "Release". It rights itself when the turn ends. - follow-up: News of a kept fork says it "is about" what it holds   `ForkNews.Tell` uses one sentence for `about` and `holds`. A fork kept for its `blocks` words tells its agent "Your open fork X is about SAL-TK-n" of work that it holds. The agent can act on it, but the words are not exact. `ForkAnswers.Release` likewise calls a question a "fork", where `Dismiss` and salon's closing tell the two apart. - follow-up: No test holds a refused dismissal's reason   `ConversationView.razor:518` now sends no text with a dismissal, so a refused one no longer puts its reason in the answer box. This mends the earlier finding by reading. No test fails if that line goes back to sending the reason."

Said by agents, in their own words:

- implement attempt 1:
  > `look` showed an old build: after editing a mock scene, its picture was unchanged until I ran `build` myself. It cost two pictures and a wrong reading that my edit had failed. Building before serving, or saying the picture comes from the last build, would have spared it.

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Cli/MachineCommands.cs`
- `src/Salon.Core/Conversation.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Core/Texts/specialist.md`
- `src/Salon.Core/WaitRule.cs`
- `src/Salon.Engine/ConversationHost.cs`
- `src/Salon.Engine/ForkAnswers.cs`
- `src/Salon.Engine/ForkHolds.cs`
- `src/Salon.Engine/ForkNews.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/IWorldFeed.cs`
- `src/Salon.UI/QuestionWidgets.cs`
- `src/Salon.UI/SentMoves.cs`
- `src/Salon.UI/World/ConversationView.razor`
- `src/Salon.UI/World/Widgets/AskView.razor`
- `src/Salon.UI/World/Widgets/ChooseView.razor`
- `src/Salon.UI/World/Widgets/DismissMove.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Core.Tests/DeskTests.cs`
- `tests/Salon.Engine.Tests/ForkDismissTests.cs`
- `tests/Salon.Engine.Tests/ForkHoldsTests.cs`
- `tests/Salon.Engine.Tests/ForkNewsTests.cs`
- `tests/Salon.Host.Tests/DeskCommandTests.cs`
- `tests/Salon.Host.Tests/SpecialistAnswerTests.cs`
- `tests/Salon.Host.Tests/SpecialistFeedTests.cs`
- `tests/Salon.UI.Tests/ConversationRowsViewTests.cs`
