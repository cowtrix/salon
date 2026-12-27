---
task: 20261227-1930-reviewed
address: SAL-TK-1035
workflow: reviewed
steps: SAL-PL-95a
stopped: reviewed
started: 2026-12-27T08:30:36Z
ended: 2026-12-27T08:58:37Z
branch: sal/tk-1035
base: 197a014f5f882a576434bf6762a27193dfb6add8
tokens: 686174
by-model: claude-opus-5-6=158978, claude-sonnet-5-6=368218
budget: 0
---

# Task 20261227-1930-reviewed

## Task

> The turn on a gap is already built, and its success path is tested. This task closes the ways a gap is left without a turn, and gives one definition of how a matter told to the Desk stands. SAL-PL-95b will draw that standing on the page; draw nothing here. The plan's "The author's choices" says why it is two tries and why only gaps.
>
> ## Where to start
>
> - `src/Salon.Core/Conversation.cs`, `ConversationState.Apply`: the arms for `TurnFinished` and `TurnRefused`, and `FailedUpTo`, `AnsweredUpTo`, `Unspent`. A turn that ends well has two arms: the ordinary one, and the one for a handover (`HandingOver`). Both must keep the turn's `UpTo`.
> - `src/Salon.Core/Escalations.cs`: `Wakes`, `GapDeskKey`, `Ended`. The new rule belongs beside them. `Owner.Waits` is in `src/Salon.Core/Owner.cs`.
> - `src/Salon.Engine/ConversationHost.cs`, `RunTurnAsync`: closes a cut turn as failed before it asks `wakes`, and gives a turn again after a lost session. `Refuse` and three places in `RunTurnAsync` write `TurnRefused`.
> - `src/Salon.Engine/OwnerNews.cs`: `Pass`, `PassSpecialistGaps`, `TellDesk`, `PassSpecialistTasks`, `TellRequests`, `DeskRefused`.
> - `src/Salon.Engine/DeskRoom.cs`: `EscalationDue`, `ActCause`, `ActSubject`.
> - `src/Salon.Host/PlanRunner.cs`: `RunOnceAsync`, `PassAsync`, `_deskAsked`.
> - `src/Salon.Cli/Program.cs`, the loop of `desk turn` that calls `RunTurnAsync`: to read only. It stops after a turn that left a `LastProblem`, so the second try comes from the next `PassAsync`, not from that loop. It needs no change.
>
> ## What the code settles
>
> - **Gap keys.** A gap is `specialist:<name>:gap:<n>`. A Specialist's task of no plan is `specialist:task:<id>:...` and also begins with `SpecialistKeys`; it keeps the rule of `Owner.Waits`.
> - **Which tries count for a gap.** A failed turn whose `UpTo` reaches the line that told the Desk of the gap, and a refusal later in the log than that line. An earlier failure is not a try at it.
> - **Answered stays answered.** The turn that answered is the first that ended well and was told of the line. A later failed turn, such as the follow-up `RunTurnAsync` gives after `ActNudged`, does not undo it.
> - **Lost session.** `SessionLost` clears `SessionId` during the turn, and `RunTurnAsync` tries again where `SessionId` and `Limited` are both null. That first failure is no try. The second turn has no further retry in that call, so its failure is a try even where it lost its session too. Otherwise a session lost every time would be asked about for ever.
> - **Cut turns.** `OwnerNews.Pass` still returns the due turn where the log has an open turn that no process holds. The next `RunTurnAsync` closes it as failed, which is a try, and then asks `EscalationDue`: true after a first try, false after a second. An aborted turn and one at the provider's limit are no tries, and `Unspent` already tells those states apart.
> - **Being answered** needs a process that holds the conversation. Take that as an argument, as `Ended` takes `held`, so that SAL-PL-95b can use the same rule.
> - **The minute.** `Pass` returns null while a process holds the conversation, while a pause holds the Desk and at the usage limit. So the refusal is recorded only where a fresh `Pass` still gives the state that was asked about, a minute or more after the asking, by the runner's `TimeProvider`. A slow turn that still holds the conversation must never be recorded as refused. The refusal is a try, so it changes the state and the next look asks once more.
> - **Order in `Pass`.** `TellDesk` and `PassSpecialistTasks` now run before `PassSpecialistGaps` and read plans or tasks. The gaps go first. Exceptions of a type that the catches there do not list must not lose the due turn at the end of `Pass`; what cannot be read is left for the next look.
> - **`PlanScheduler.Next` seldom throws.** It returns an empty list for `SalonSetupException`, `SourceControlException`, `IOException`, `UnauthorizedAccessException` and `JsonException`. Only another type reaches the catch in `RunOnceAsync`. After such a throw, start no step and run no checks in that repository in that round: `Owed` holds what the last good look found.
>
> ## Tests
>
> - **Engine**, in `SpecialistEscalationTests.cs`: beside the test the step names, `Stamped` writes turn events straight into the Desk's log, and `TaskLock.Take` on the Desk's folder stands for a process that holds it. For the lost session, copy `A_lost_session_is_written_down_then_the_turn_is_given_again_to_a_fresh_one_seeded_from_the_log` in `ConversationHostRunTests.cs`, and the scripted provider there that loses its session each time.
> - **Host, plans that cannot be read.** Two faults need covering. For `Next`: the runner in `PauseHoldTests` takes a `scheduling` action, called after `scheduler.Paused` is set. Setting `scheduler.Paused` there to throw an `InvalidOperationException` makes `Next` throw, because the fixture's plan has steps ready. For `Pass`: give only `TestEngine.OwnerNews` a source control that throws; `Standing` in `DeskListCountsTests.cs` wraps one, and there may be a simpler way. Assert that the gap was told to the Desk and that `desk` was asked for.
> - **Host, a turn asked for and never given.** The `Asked` commands of `PauseHoldTests` report success and do nothing, which is this case. Use a clock moved by hand, `SetTime` in `HeldFeedTests.cs`, for both the runner and its `OwnerNews`. Show that nothing is recorded before the minute, nor while the Desk's folder is locked, and that `desk` is asked for twice and no more.
> - A gap in the host's tests needs only a `PassedUp` with the key `gap:1` in the log of the Specialist's conversation folder (`SpecialistRoom.Folder`).
>
> ## Documents
>
> In `SAL-CN-3-escalation.md`, the gap is described at the end of "Work a Specialist commissioned". In both documents say what a gap does after a failed, refused or cut turn, that it is tried twice at most, and that a message to the Desk then has it answered. Do not describe the page's item: SAL-PL-95b does.
>
> The step's line, as the user approved it: **A gap always gets the Desk's turn.** In `Salon.Core`, the fold of a conversation (`ConversationState`) keeps each failed try at answering: a turn that ended unsuccessfully, neither aborted nor at the provider's limit, with the `UpTo` it was told of and its problem; and a refusal, with its place in the log. The fold also keeps the `UpTo` of each turn that ended well. A failure that lost the session, and that `ConversationHost.RunTurnAsync` gives again at once to a new session, is not a try of its own. `Escalations` defines, from the Desk's conversation and the key a matter is told under, how that matter stands: waiting for the Desk, being answered, answered (with the turn that answered), or not answered (with the latest failed try's reason). A gap's key (`specialist:<name>:gap:<n>`) waits on the Desk until a turn ends well or two tries have failed. Every other key waits as `Owner.Waits` has it now. `OwnerNews.Pass`, `DeskRoom.EscalationDue`, `DeskRoom.ActCause` and `DeskRoom.ActSubject` use that one rule, so a gap whose turn failed, was refused or was cut off is asked about once more and no third time. `PlanRunner.PassAsync` tells one state of the Desk from the next by its failed tries too. Where a `desk turn` that `PassAsync` asked for has recorded nothing a minute later, no process holds the conversation and the same turn is still due, `PassAsync` records the refusal "The Desk was asked for a turn and gave none." (`OwnerNews.DeskRefused`). Gaps are told to the Desk before anything reads plans. `OwnerNews.Pass` returns the due turn also where a plan cannot be read. `PlanRunner.RunOnceAsync` runs `PassAsync` and `SpecialistsAsync` where `PlanScheduler.Next` throws, instead of going to the next repository. A pause and the usage limit hold turns as they do now. Update "A Specialist raises a gap" in `docs/salon/manual/server.md`, and `docs/salon/concepts/SAL-CN-3-escalation.md`. Tests: in `tests/Salon.Engine.Tests/SpecialistEscalationTests.cs`, copying `A_gap_raised_while_the_desks_turn_runs_is_told_at_once_and_starts_no_turn_until_that_one_has_ended`, a gap whose turn failed, was refused or was cut off is due once more, after two such tries no turn is due, and a later turn on the person's message answers it. In `tests/Salon.Host.Tests`, copying the runner in `PauseHoldTests`, a gap gets a turn asked for in a repository whose plans cannot be read, and a turn asked for and never given is recorded as refused and asked for twice at most. In `tests/Salon.Core.Tests`, no matter stands as answered before its turn has ended well.
>
> This is step SAL-PL-95a of the plan in docs/salon/plans/SAL-PL-95-specialist-gaps-get-a-desk-turn.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-95a` is built whole and ticked. A gap whose turn failed, was refused or was cut off is now asked about once more, and no third time.  **What changed** - **One rule:** the conversation's fold now keeps failed tries and turns that ended well. `Escalations.Waits` and `Escalations.Standing` decide from that how a matter stands, and `SAL-PL-95b` can draw from `Standing`. - **Lost session:** a first failure that is given again at once to a new session is not counted as a try. - **Turn never given:** if the Desk records nothing a minute after being asked, and nothing holds its conversation, the server records a refusal. This applies to everything the Desk is asked about, not only gaps. - **Unreadable plans:** gaps are told to the Desk first, and the Desk and Specialists still get their turns. No step is started, and no check run, on plans that could not be read. - **Desk subject:** `DeskRoom.ActSubject` now skips gap keys, so a gap told first no longer hides a Specialist's task address. - **Documents:** I updated `server.md` and `SAL-CN-3-escalation.md`. All changed files are within the plan's list, and `src/Salon.Cli` needed no change.  **Checks** The build passes and every test class I selected passes, including the new ones. I changed two expected values in `EscalationTests.cs` because `Pass` now also returns the number of failed tries. I did not run the full suite; the `check` step does that for the tests outside the excluded tiers.  **Left undone** Nothing from this step. The page display belongs to `SAL-PL-95b`.  **Not verified** I did not run a real `desk turn` process, or the process, slow, live or flaky tests. A real turn that took over a minute just to take the Desk's conversation would be recorded as refused, which counts as a try.  **Follow-up** Logs written before this change don't mark lost-session retries. A gap whose turn and retry both failed that way already counts two tries, so it won't be asked about again until you message the Desk. | 368218 | e96174b9 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: No test holds EndedWell in the handover arm   `ConversationState.Apply` (src/Salon.Core/Conversation.cs:771) rightly adds the turn to `EndedWell` in the arm for a turn that ends well while handing over. `MatterStandingTests` ends its turns only through the ordinary arm. If the handover arm lost that line, `Escalations.Waits` would still be false by `AnsweredUpTo`, and `Standing` would say NotAnswered for a gap the Desk had answered. One more row in `MatterStandingTests`, with a `HandedOver` before the successful `TurnFinished`, holds it. SAL-PL-95b draws from this standing, so it is a good place to add it. - follow-up: ActSubject skipping a gap told first has no test   `DeskRoom.ActSubject` (src/Salon.Engine/DeskRoom.cs:346) now passes over gap keys, so that a gap told before a Specialist's task does not hide the task's address. That is needed, because `Pass` now tells gaps first. `DeskActSubjectTests` tests a gap alone and a task alone, never both. A row that tells `specialist:docs:gap:1` at an earlier line than `specialist:task:SAL-TK-5:waiting:2` and expects `SAL-TK-5` holds it. The summary above the method also lost a word: "else first task of a Specialist's" should read "else the first task of a Specialist's". - unverified: A gap's second try with a real `salon desk turn`   The minute and the two tries are shown with commands that do nothing and a clock moved by hand, not with a server that starts real `desk turn` processes. To see it, on the installed build with the Desk idle, have a Specialist pass up a gap and end the `desk turn` process while its turn runs. Expect the server to ask for one more turn within seconds. End that one too, and expect no third turn. Then send the Desk a message, and expect its turn to answer the gap. No line "The Desk was asked for a turn and gave none." should appear in the Desk's log while a turn was running. | 317956 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `4479FB3B385C022F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,932 tests passed

## Tool calls

- implement attempt 1: `read_file` 44, `search_files` 52, `build` 5, `test` 3, `list_files` 2, `plan_step` 1
- review attempt 1: `read_file` 14, `search_files` 13, `test` 2

## Session compressions

- implement attempt 1: 1

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: No test holds EndedWell in the handover arm   `ConversationState.Apply` (src/Salon.Core/Conversation.cs:771) rightly adds the turn to `EndedWell` in the arm for a turn that ends well while handing over. `MatterStandingTests` ends its turns only through the ordinary arm. If the handover arm lost that line, `Escalations.Waits` would still be false by `AnsweredUpTo`, and `Standing` would say NotAnswered for a gap the Desk had answered. One more row in `MatterStandingTests`, with a `HandedOver` before the successful `TurnFinished`, holds it. SAL-PL-95b draws from this standing, so it is a good place to add it. - follow-up: ActSubject skipping a gap told first has no test   `DeskRoom.ActSubject` (src/Salon.Engine/DeskRoom.cs:346) now passes over gap keys, so that a gap told before a Specialist's task does not hide the task's address. That is needed, because `Pass` now tells gaps first. `DeskActSubjectTests` tests a gap alone and a task alone, never both. A row that tells `specialist:docs:gap:1` at an earlier line than `specialist:task:SAL-TK-5:waiting:2` and expects `SAL-TK-5` holds it. The summary above the method also lost a word: "else first task of a Specialist's" should read "else the first task of a Specialist's". - unverified: A gap's second try with a real `salon desk turn`   The minute and the two tries are shown with commands that do nothing and a clock moved by hand, not with a server that starts real `desk turn` processes. To see it, on the installed build with the Desk idle, have a Specialist pass up a gap and end the `desk turn` process while its turn runs. Expect the server to ask for one more turn within seconds. End that one too, and expect no third turn. Then send the Desk a message, and expect its turn to answer the gap. No line "The Desk was asked for a turn and gave none." should appear in the Desk's log while a turn was running."

## Files reported changed

- `docs/salon/concepts/SAL-CN-3-escalation.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/Conversation.cs`
- `src/Salon.Core/Escalations.cs`
- `src/Salon.Engine/ConversationHost.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Host/PlanRunner.cs`
- `tests/Salon.Core.Tests/ConversationTests.cs`
- `tests/Salon.Engine.Tests/ConversationHostRunTests.cs`
- `tests/Salon.Engine.Tests/EscalationTests.cs`
- `tests/Salon.Engine.Tests/SpecialistEscalationTests.cs`
- `tests/Salon.Host.Tests/DeskTurnOwedTests.cs`
