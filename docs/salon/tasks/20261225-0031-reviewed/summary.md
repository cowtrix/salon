---
task: 20261225-0031-reviewed
address: SAL-TK-836
workflow: reviewed
steps: SAL-PL-79a
stopped: reviewed
started: 2026-12-24T13:31:43Z
ended: 2026-12-24T21:59:38Z
branch: sal/tk-836
base: 86c8bd93a3c915da5447e63b3ad42e2e9c298fa5
tokens: 1267052
by-model: claude-opus-5-6=275588, claude-sonnet-5-6=715876
budget: 0
---

# Task 20261225-0031-reviewed

## Task

> ## What is wanted
>
> The page's Approve, Decline, Send back and Revert say today only "the gate of this task" or "the landing of this plan". If the work was sent back and arrived at the gate again after the page was drawn, the person decides on work they never saw. Make each such decision carry the name of what the page showed, and refuse it, recording nothing, where something else waits now. The refusal says in plain words that the work has changed since it was shown. The step's line is the whole of the scope.
>
> The files below are where I started reading. They are a start and no limit within the step's files.
>
> ## Two paths, each with its own place to compare
>
> **A task's gate** is decided by a separate `salon` process: `src/Salon.UI/Components/Toolbar.razor` -> `ITaskCommands` -> `src/Salon.Host/FreshCommands.cs` -> `src/Salon.Cli/MachineCommands.cs` -> `src/Salon.Cli/TaskLauncher.cs` -> the argument switch of `src/Salon.Cli/Program.cs` -> `src/Salon.Engine/Driver.cs`.
>
> - `Toolbar.razor`: `DecideAsync` (approve and decline) and `SendBackAsync`. The send back does not use `ITaskCommands.DecideAsync`: it goes through `InterveneAsync` with `Intervention.SendBack`, so that route needs the name too.
> - `TaskView.GateRecord` is the sequence number of the last `GateOpened`. `DraftActs.GateSubject(step, record)` in `src/Salon.Core/Desk.cs` already makes a gate's name from it, and `Driver.RequireDraftSubject` already works out the name of the gate that waits. Follow these.
> - `Program.cs`: `--subject` is matched today only together with `--draft`, and `DraftActs.Send` ties a subject to a draft's id. A name with no draft needs its own matches, for approve, decline (with and without `--reason`) and revise. No draft id may be recorded for it. The draft's route stays as it is.
> - `Driver.DecideAsync` and `Driver.SendBackAsync`: compare while the task is held, before anything is recorded. In `DecideAsync` that means before `Settle()`, which can itself record. `RequireDraftSubject`'s messages speak of a draft, so the toolbar's refusal needs its own words.
> - **The refusal must come before `Driving` is invoked.** `TaskLauncher.LaunchAsync` tells the page "done" as soon as the child prints its `driving ` line, and otherwise gives the child's error output.
>
> **A landing** is decided inside the server's process: `Toolbar.razor` (`PressPlanAsync`, `SendLandingBackAsync`, `ConfirmPlanAsync`) -> `IPlanMoves` -> `src/Salon.Host/PlanMoves.cs` -> `src/Salon.Engine/PlanLandings.cs`. The name is `PlanLandingView.Commit`.
>
> - `PlanLandings.Revise` already compares a draft's subject inside `log.Append(...)`. Copy that place for `Approve`, `Revise` and `Reject`: a comparison made before the append leaves a gap.
> - `Approve` returns early inside the append where `state.Approving == landing`. Compare before that return.
> - `Reject` tags and moves the plan's branch. Compare before either. It also resumes a revert that was cut off after the branch was set back (`Waiting(..., setBack: true)`); that must go on working when the named commit is the landing's.
> - `PlanMoves.ApproveLandingAsync` has a `catch ... when (...State().Approving is not null)` that answers "The approval is recorded, and the landing is not known to be merged". A refusal because the landing changed must not come out as that message.
> - The terminal reaches the same `PlanLandings` methods through `src/Salon.Cli/PlanCheck.cs`, which names nothing. That file is not among the step's files, so leave the name optional in `PlanLandings`.
>
> ## Things that are easy to miss
>
> - `ITaskCommands.InterveneAsync` and all of `IPlanMoves` have default bodies that answer "This server cannot do that." If a signature changes, a class still holding the old one **compiles and silently stops implementing it**. Search for every implementation by name, in `src/Salon.Mock` and in the fakes of the test projects, and do not rely on the compiler.
> - What is sent must be what was on the screen. `Toolbar.OnParametersSet` clears a typed note or an open question for a plan when the landing's commit changes, but for a task its key (`_shown`) holds only the task and how it stands, not the gate's record. So a Decline question or a send-back note opened for one gate opening can stay open over the next one. Make sure that such a press does not name a gate the person was not looking at when they opened it.
> - `salon decide <task-id> revise` also works on a task already merged into its plan's branch, where no gate waits (the `PlanHere().SendBack` match in `Program.cs`, described in `docs/salon/concepts/SAL-CN-10-gate.md`). Keep that as it is for a command that names no gate.
> - Ending a task by `Intervention.GiveUp`, declining a whole plan, retries and the sends of the Desk's drafts are not changed.
>
> ## Documents
>
> - `docs/salon/concepts/SAL-CN-10-gate.md`: under "Choices and Read lines", and at the end of "Rules", where the page's acts at a gate are described.
> - `docs/salon/manual/commands.md`: the passage that describes `--subject` as an internal option.
> - `docs/salon/manual/page.md`: the bullets "One toolbar holds every act" and "A plan and its steps have the same toolbar".
>
> The step's line says what each is to say.
>
> ## Tests
>
> The test that matters most: the work is shown, sent back, and arrives at the gate again; an approval naming the first arrival is refused, the log is as long as before, and an approval naming the second goes through. Have it for a task and for a plan.
>
> - Task, in the driver: copy `A_note_written_for_one_gate_opening_is_refused_at_the_next_and_leaves_the_log_as_it_was` in `tests/Salon.Engine.Tests/DraftSubjectTests.cs`, with its `Late` workflow and `GateNow` helper. Cover approve, decline and send back.
> - Task, across the processes: copy `A_send_back_from_a_draft_of_an_earlier_gate_opening_is_refused_by_the_launched_command_and_nothing_is_recorded` in `tests/Salon.Host.Tests/InterveneLauncherTests.cs` (fixture `SimulatedLaunch`). Check the arguments passed, and with `StandIn.NeverDriving(output)` that the refusal came before the `driving` line.
> - Plan: `tests/Salon.Engine.Tests/PlanMovesTests.cs`, with `Shown()`, `Moves(...)`, `Refused` and `Done`. Cover approve, send back and revert; for the revert, check that the branch and tags are untouched after the refusal.
> - Page: a test in `tests/Salon.UI.Tests` that the toolbar passes the shown gate record and the shown landing commit.
> - A decision that names nothing, as typed in a terminal, still goes through for a task and for a landing.
>
> ## Done when
>
> Every decision made from the page's toolbar on a task's gate or a landing carries its name through to the comparison, the tests above pass with the rest of the suite, and the three documents say what the step's line asks.
>
> The step's line, as the user approved it: **Decisions name what was shown.** A decision made on the page names what the page showed: `ITaskCommands.DecideAsync` and the send back of a task's gate take the `TaskView.GateRecord`, and `IPlanMoves.ApproveLandingAsync`, `SendBackLandingAsync` and `RejectLandingAsync` take the `PlanLandingView.Commit`. For a task's gate, the server passes the name on to the `salon` process that decides, in an internal option as `--subject` is passed for a draft, and `src/Salon.Engine/Driver.cs` compares the name. `src/Salon.Engine/PlanLandings.cs` compares a landing's name where the decision is appended to the plan's log. Salon refuses the decision, records nothing and says that the work has changed, where the gate or the landing that waits is another one. `salon decide` and `salon plan decide` typed in a terminal name nothing and act as now, and declining a whole plan is not changed. The step updates three documents. `docs/salon/concepts/SAL-CN-10-gate.md` says that the page's Approve, Send back and Revert of a landing are refused where another landing waits than the one shown; a choice with no answer still refuses approving alone. `docs/salon/manual/commands.md` says, where `--subject` is described, that the server also passes what was shown for an approval, a decline or a send back of a task's gate, that the command is refused where another gate waits, and that a command typed by the person names no gate. `docs/salon/manual/page.md` says what a gate's toolbar does where the work has changed. A test is to catch the approval of a landing the person never saw, after a send back and a second arrival at the gate, for a task and for a plan.
>
> This is step SAL-PL-79a of the plan in docs/salon/plans/SAL-PL-79-reaching-salon-from-a-phone.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Decisions made on the page now name the gate or landing that was drawn. Where another one is waiting, salon refuses, records nothing and says: "The work has changed since it was shown, so nothing is decided. Look at it again." The build passes, and so do the test classes I selected, including the slow process tests. I didn't run the whole suite; the check step does that.  - **Task gates:** Approve, Decline and Send back pass the gate's number to the `salon` process as `--subject`, and it is refused before the `driving` line. - **Landings:** Approve, Send back and Revert are compared where the decision is appended to the plan's log. - **Open notes and questions:** one left open on a task's gate now closes when a new gate is drawn. - **Terminal commands:** they name nothing and act as before, and declining a whole plan is unchanged. - **Documents and plan:** the three documents are updated and `SAL-PL-79a` is ticked.  One behaviour to know about: a press from a stale page when nothing is waiting any more, such as after the landing has merged, now gets the "work has changed" message rather than "No landing waits".  Not verified: - I didn't watch a refusal on a live page. If the page was behind and the task is already running again, the message may disappear as soon as the page catches up. - No new test resumes a cut-off revert with a named landing.  The made-up world in `Salon.Mock` accepts the names but doesn't compare them. All changed files are among those the plan lists, and I added no package or project references. | 472536 | 1e42e93f |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.Host.Tests.HostSourceTests.The_host_writes_no_file_an…` | 0 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: Decisions made on the page now name the gate or landing that was drawn. Where another one is waiting, salon refuses, records nothing and says: "The work has changed since it was shown, so nothing is decided. Look at it again."  - **Task gates:** Approve, Decline and Send back pass the gate's record number to the `salon` process as `--subject`. It is refused before the `driving` line. - **Landings:** Approve, Send back and Revert are compared where the decision is appended to the plan's log. A cut-off revert can still be finished by naming its landing. - **Open notes and questions:** one left open on a task's gate now closes when a new gate is drawn. - **Terminal commands:** they name nothing and act as before. Declining a whole plan is unchanged. - **Documents and plan:** the three documents are updated and `SAL-PL-79a` is ticked.  **The failed check:** the server's source may not mention `Driver`, and my refusal message was a constant on that class. I moved it to `SalonSetupException` in `src/Salon.Engine/Setup.cs`. The plan's file list for the step doesn't include that file; I changed it so the server and engine can share the message. I also added a test for finishing a cut-off revert from the page.  **Checks:** the build passes. All the Host tests pass, as do the draft-subject, plan-move, plan-gate, intervene-launcher and toolbar test classes. I didn't run the whole suite this time; the check step does that.  **One behaviour to know about:** a press from an out-of-date page when nothing is waiting any more, such as after the landing has merged, now gets the "work has changed" message rather than "No landing waits".  **Not verified:** I didn't watch a refusal on a live page. If the page was behind and the task is already running again, the message may disappear as soon as the page catches up.  The made-up world in `Salon.Mock` accepts the names but doesn't compare them. I added no package or project references. | 158242 | 2f998873 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: A refused send-back note reopens over the next gate   `src/Salon.UI/Components/Toolbar.razor`, `Restore()` (about line 698). Adding `Task?.GateRecord` to `_shown` closes an open note when a new gate opening is drawn, but `Restore()` puts it back once the refusal arrives. Found by reading the code; I could not run it, as a reviewer may add no test.      The sequence:   1. The page draws gate record 7. The person types a send-back note and presses Send back, which names 7.   2. While the `salon` process starts, the feed (read every 500 ms) reads that the work was sent back and is at the gate again, record 12. `OnParametersSet` sees another `_shown`, clears `_open` and `_note`, and sets `_restoredDecision` to null.   3. The command answers with the WorkChanged refusal. `SentMoves.SendAsync` takes `stood` for a refused move at the time of the answer, so it already matches the new gate and `Sent.On(DecideKey)` keeps the refusal.   4. `OnMoveChanged` calls `Restore()`. `_note` is empty and the held move is a refused `Decision`, so it sets `_note = decision.Note` and `_open = ActKind.SendBack`.      The form with the note written for gate 7 is now open over gate 12, and its Send back button captures `gateRecord` 12. One more press sends the old note, naming a gate the person was not looking at when they opened it, and it is accepted. The task rules this out: 'Make sure that such a press does not name a gate the person was not looking at when they opened it.' It also makes the new sentence in `docs/salon/manual/page.md` untrue ('A note or a question left open closes once the page draws the new gate'). The same happens where the person leaves the task and comes back while the refusal is held. For a refused Decline the reason is put back into `_note` too, though its question is not reopened.      A way to mend it: keep the gate's record in the `Decision` that is sent, and in `Restore()` put the note back only where that record is the one now drawn. The refusal's message should still be shown. A refusal for another cause at the same gate must go on restoring the note.      `A_note_typed_for_one_gate_opening_is_not_left_to_be_sent_to_the_next` covers only a note never sent. Add a test with `FakeCommands.Pending`: send back at record 7, render record 12 while the move waits, refuse it, then assert that no note field is open and that the refusal is shown. - unverified: The refusal may vanish when the feed lags the command   Where the feed has not yet read the new gate when the `salon` process answers, the refusal is held against the old `SentMoves.Standing`. `FreshCommands` then asks for a refresh, the standing changes (the count of attempts differs), and `SentMoves.On` drops the refusal. The person would see the new gate with little or no sight of 'The work has changed since it was shown'. The author names a like case as not verified. The feed reads every 500 ms and a process start probably takes longer, so I expect this to be rare, but I did not see it on a live page: the made-up world does not compare the names. It concerns a task's gate only. `PlanMoveState` gives no standing, so a landing's refusal stays until the next move. | 301824 |  |
| implement | 3 | claude-sonnet-5-6 (high) | passed: Decisions made on the page now name the gate or landing that was drawn. Where another one is waiting, salon refuses, records nothing and says: "The work has changed since it was shown, so nothing is decided. Look at it again."  - **Task gates:** Approve, Decline and Send back pass the gate's record number to the `salon` process as `--subject`. It is refused before the `driving` line. - **Landings:** Approve, Send back and Revert are compared where the decision is appended to the plan's log. A cut-off revert can still be finished by naming its landing. - **Notes and questions on a task's gate:** an open one closes when a new gate is drawn. - **The review finding:** a refused send-back note or decline reason used to come back over the next gate, where one more press would send it. It now comes back only if the gate it was written for is still drawn, and the refusal still shows. A new test covers the send back both ways. - **Terminal commands:** they name nothing and act as before. Declining a whole plan is unchanged. - **Documents and plan:** the three documents are updated and `SAL-PL-79a` is ticked.  **A file outside the step's list:** the refusal message is in `SalonSetupException` in `src/Salon.Engine/Setup.cs`, so that the server and engine can share it. The server's source may not mention `Driver`, where the message first was.  **One behaviour to know about:** a press from an out-of-date page when nothing is waiting any more, such as after the landing has merged, gets the "work has changed" message rather than "No landing waits".  **Checks:** the build passes, as do all the UI tests, the draft-subject and plan-move tests, the Host source test and the intervene-launcher tests (including the process tier). After this attempt's fix I didn't rerun the plan-gate tests or the rest of the suite.  **Not verified:** - I didn't watch a refusal on a live page, because the made-up world in `Salon.Mock` accepts the names but doesn't compare them. - If the page hasn't yet read the new gate when a task's decision is refused, the message may disappear as soon as the page catches up. I expect this to be rare, and nothing is recorded either way.  I added no package or project references. | 85098 | 171c3104 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: A task's refusal may vanish when the feed lags   Carried over from the last review; the author names it too. `FreshCommands.FreshAsync` returns the refusal and only then does the feed read the task again. `SentMoves.SendAsync` measures a refused move from the feed's state at the time of the answer. Where the feed had not yet read the new gate opening, `SentMoves.Standing` then differs (the count of attempts) and `SentMoves.On` drops the refusal, so the person may barely see 'The work has changed since it was shown'. Nothing wrong is recorded: the decision is refused either way and the new gate is drawn. It needs a process start to finish inside the feed's reading interval, so it should be rare. I could not watch it, because the made-up world takes the names and does not compare them. A landing's refusal is not affected: `PlanMoveState` gives no standing. - follow-up: Blank line between `}` and `else if` in TaskLauncher   `src/Salon.Cli/TaskLauncher.cs` lines 450 to 452, in `InterveneAsync`: the new `else if (what == Intervention.SendBack)` stands after a blank line, apart from the `if (draft is not null)` block it belongs to. It reads as a separate statement. Take the blank line out when the file is next changed. | 249352 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.Host.Tests.HostSourceTests.The_host_writes_no_file_an…`. It was run twice: Salon.Host.Tests.HostSourceTests.The_host_writes_no_file_and_starts_no_process alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 10,386 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 10,388 tests passed

## Tool calls

- implement attempt 1: `search_files` 46, `read_file` 54, `build` 1, `test` 2, `plan_step` 1, 3 refused
- implement attempt 2: `search_files` 21, `read_file` 14, `build` 3, `test` 4, 3 refused
- review attempt 1: `read_file` 19, `search_files` 13, `test` 2, 1 refused
- implement attempt 3: `read_file` 3, `search_files` 11, `build` 1, `test` 3, 1 refused
- review attempt 2: `read_file` 20, `search_files` 11, `build` 1, `test` 2, 1 refused

## Session compressions

- implement attempt 1: 2

## Loops

- check back to implement, iteration 1
- review back to implement, iteration 1

## Budget

- stopped at twice its step's estimate: 538197 of 523294 weighted tokens
- stopped at twice its step's estimate: 932602 of 823294 weighted tokens

## What the human did

- raised the budget by 300000 weighted tokens
- raised the budget by 300000 weighted tokens

## Friction

- refused: implement attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- compressed: implement attempt 1: session compressed 2 times; tokens before each: 168193, 167029
- waited: 39 min in all to start or for the machine's resources
- refused: implement attempt 2: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- stopped: stopped at twice its step's estimate
- waited: the budget stop stood 30 min until it was acted on
- refused: implement attempt 2: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- stopped: stopped at twice its step's estimate
- waited: the budget stop stood 4 h 24 min until it was acted on
- refused: implement attempt 3: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- unverified: A task's refusal may vanish when the feed lags   Carried over from the last review; the author names it too. `FreshCommands.FreshAsync` returns the refusal and only then does the feed read the task again. `SentMoves.SendAsync` measures a refused move from the feed's state at the time of the answer. Where the feed had not yet read the new gate opening, `SentMoves.Standing` then differs (the count of attempts) and `SentMoves.On` drops the refusal, so the person may barely see 'The work has changed since it was shown'. Nothing wrong is recorded: the decision is refused either way and the new gate is drawn. It needs a process start to finish inside the feed's reading interval, so it should be rare. I could not watch it, because the made-up world takes the names and does not compare them. A landing's refusal is not affected: `PlanMoveState` gives no standing. - follow-up: Blank line between `}` and `else if` in TaskLauncher   `src/Salon.Cli/TaskLauncher.cs` lines 450 to 452, in `InterveneAsync`: the new `else if (what == Intervention.SendBack)` stands after a blank line, apart from the `if (draft is not null)` block it belongs to. It reads as a separate statement. Take the blank line out when the file is next changed."

## Files reported changed

- `docs/salon/concepts/SAL-CN-10-gate.md`
- `docs/salon/manual/commands.md`
- `docs/salon/manual/page.md`
- `src/Salon.Cli/MachineCommands.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Cli/TaskLauncher.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/PlanLandings.cs`
- `src/Salon.Engine/Setup.cs`
- `src/Salon.Host/FreshCommands.cs`
- `src/Salon.Host/PlanMoves.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.UI/Components/Toolbar.razor`
- `src/Salon.UI/IPlanMoves.cs`
- `src/Salon.UI/ITaskCommands.cs`
- `tests/Salon.Engine.Tests/DraftSubjectTests.cs`
- `tests/Salon.Engine.Tests/PlanMovesTests.cs`
- `tests/Salon.Host.Tests/ArchiveHostTests.cs`
- `tests/Salon.Host.Tests/BoardFeedTests.cs`
- `tests/Salon.Host.Tests/DeskTests.cs`
- `tests/Salon.Host.Tests/HeldRefreshTests.cs`
- `tests/Salon.Host.Tests/InterveneLauncherTests.cs`
- `tests/Salon.Host.Tests/TaskQuestionChatTests.cs`
- `tests/Salon.UI.Tests/ArchiveTests.cs`
- `tests/Salon.UI.Tests/AskAboutLandingTests.cs`
- `tests/Salon.UI.Tests/ChatStateTests.cs`
- `tests/Salon.UI.Tests/CommandBarTests.cs`
- `tests/Salon.UI.Tests/CommandTests.cs`
- `tests/Salon.UI.Tests/DeclinedUiTests.cs`
- `tests/Salon.UI.Tests/DraftItemTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
- `tests/Salon.UI.Tests/ProposalViewTests.cs`
- `tests/Salon.UI.Tests/SentMoveUiTests.cs`
