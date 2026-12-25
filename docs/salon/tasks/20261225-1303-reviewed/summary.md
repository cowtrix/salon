---
task: 20261225-1303-reviewed
address: SAL-TK-867
workflow: reviewed
steps: SAL-PL-83e
stopped: reviewed
started: 2026-12-25T02:03:38Z
ended: 2026-12-25T02:48:38Z
branch: sal/tk-867
base: 3c1f39e9589db0d32cb9ed3210abb94e10e7e3d3
tokens: 669011
by-model: claude-opus-5-6=144788, claude-sonnet-5-6=379435
budget: 0
---

# Task 20261225-1303-reviewed

## Task

> Why: a turn of a plan's owner or of the Desk after a long break pays for the whole old session again, because the provider no longer keeps it. In the seven days measured, 47 of 47 judged turns after over an hour did so, and 10 of 566 after shorter breaks. A new session costs about half. SAL-PL-83d is merged: a new session is already told what the person said and decided. This step begins that session at the right time.
>
> ## Settled
> - Both roles get a size of 40,000. `docs/salon/manual/turn-cost-baseline.md`, "Before any change": median fresh tokens of a turn that began a session, owners 31,525 and Desk 37,291; after a break, 74,445 and 94,613. Both medians are under the floor of 40,000 and under the after-break median. A Specialist gets none.
> - No setting in salon.json, no timer, no line on the page.
> - `Salon.Core` and `Salon.Engine` name no provider and no provider's cache. Speak of how long the provider keeps what the turn wrote.
> - Do not change how SAL-PL-83d's kept part is worded or cut.
>
> ## Start here
> - `src/Salon.Engine/ConversationHost.cs`
>   - `ConversationSettings`: `SaidAndDecided` is the pattern for the new init property. `OwnerRoom` (line 55) and `DeskRoom` (line 61) set it, `SpecialistRoom` does not.
>   - `TurnAsync` (338): the check that appends `SessionLost { MovedTo }` where the provider changed is the pattern and the place. The renewal goes beside it, before `ToldTo` and `Message`, so that `first` is true, the opening is given and the unanswered lines stay pending. Do not give up a session where the turn then returns because nothing is pending. The retry after a lost session and the follow-up after a nudge also pass here.
>   - `RunTurnAsync` (204) and `Cut` (320): see the trap below. Use the host's `_time`.
> - `src/Salon.Core/Conversation.cs`: `SessionLost` (205), `TurnUsage`, and their cases in `ConversationState.Apply` (`SessionLost` at 806). The state must hold what the renewal is judged by.
> - `src/Salon.Providers.Abstractions/IAgentProvider.cs:154`, `AgentUsage`: it is built by position in many places, so the new members are optional and last.
> - `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`: `_calls`, `_sessionTokens` and `Finish`, which reports usage from the result, or a lower bound from `_calls`.
> - `src/Salon.Providers.Fake/FakeProvider.cs`: `FakeReply`, and the `AgentUsage` of `RunTurnAsync` (166-169). It is sent only where tokens are given, and gives no session size today, which a test of renewal through the fake needs.
> - `src/Salon.Core/TurnMeasure.cs`: `MeasuredTurn`, `TurnFigures.Of`, `TurnMeasure.Of`. `src/Salon.Cli/MeasureCommand.cs`: `RunTurns` (164), `Turned` (325), `Known`, `TurnDefinitions` (409).
>
> ## Trap: a turn that was cut off
> `RunTurnAsync` closes a turn that was cut off by appending `TurnFinished` at the start of the next run, so its `At` is the time of the next run. `Cut` can be as late. Judged by that time, the break is about zero and an old session is kept. Take the age from the last event that the turn itself left before the late closing (its start, the agent's words, a tool call, its usage). A line said by the person or by salon after the cut is no sign that the session was used. Give this a test.
>
> ## Rules for the renewal
> - "Longer ago than" is strict: at exactly the recorded time the session goes on. At exactly the size it is renewed.
> - The recorded time belongs to the session it was reported for. Clear it when a session is lost, moved to another provider or begun.
> - Where a later turn of the same session reports no time, choose a rule, and give it with the reason in the account.
> - A size of 0 means unknown (after a compression too), and does not renew.
> - No session id is ever begun twice. The theory over `CutOffs` in `ConversationHostChecksTests.cs` holds this.
> - New fields in the log are left out where unknown, and older logs read as before.
>
> ## The Claude Code adapter
> - Usage holds `cache_creation.ephemeral_5m_input_tokens` and `cache_creation.ephemeral_1h_input_tokens`. Take the shortest with a count above zero. Where neither is above zero, report no time.
> - One call comes on several lines with the same message id and repeats its usage: count it once.
> - The first call must be the session's own. Calls with `parent_tool_use_id` are a subagent's: they are no first call, and what they write is not in the session, so their time does not count either. The result's usage may include theirs, so check before taking the time from it.
> - Fresh tokens of the first call are input plus written, without what was read from the cache.
> - The fixtures `compaction.jsonl`, `edit.jsonl` and `verdict.jsonl` in `tests/Salon.Providers.ClaudeCode.Tests/Fixtures` hold these fields, but I know of no recording of a conversation turn. Find whether a conversation turn's stream gives the time, and say in the account what you found and from what, or that you could not confirm it. If it does not give the time, report nothing and put in no constant: the person decides that.
>
> ## The measure
> - A renewed turn is marked as beginning a session, so it has no break and no `SessionBefore`, and stays under "Began a session". Count the sessions given up for age from the marked `SessionLost` events, for each role and within `--since` and `--until`. A lost session or a move to another provider is not one of them.
> - Print the first call's fresh tokens beside `SessionBefore` only where both are recorded. Otherwise print "unknown", never zero.
> - Existing figures and definitions stay, because SAL-PL-83g compares them with the baseline. Add definitions for what is new.
>
> ## Texts
> - `desk.md` in `src/Salon.Core/Texts` already speaks of the hand-over and the size of its session (line 26 and lines 75-81); keep the new words consistent with these.
> - `SAL-CN-12-plan-owner.md`, "Its turns": the first two paragraphs. `server.md`, "The Desk": the item on how a session grows (about line 197).
> - `providers.md`, "The duties of a conversation" (line 73): the time and the first call's tokens are reported where the provider can say, and what follows where it cannot.
> - `commands.md`, "Measuring turns": it says that the command "records nothing new" and counts only what the logs already hold. Correct what is no longer true.
> - Other plans write under other headings of `server.md` and `commands.md`, so leave the rest as it is.
>
> ## Tests
> - `RenewedSessionTests.cs`: `Talk.Scripted` with `Talk.Events(new AgentUsage(..., SessionTokens: ...), ...)` gives usage, and `TestEngine.Conversations(provider, time)` takes a clock. Copy the small `Clock` of `CheckBaseFailureTests.cs:161`.
> - For the sizes of the owner and the Desk and for the Specialist, use the rooms' own `Settings`, as `tests/Salon.Engine.Tests/KeptSessionTests.cs` does. Settings made by hand would not catch a Specialist that is given a size.
> - `A_session_is_not_given_to_another_provider_when_the_role_moves...` in `ConversationHostRunTests.cs` (495) is the nearest existing test.
> - Beyond the tests the step names: the cut-off turn; a time not carried over to a new session; a subagent's call that comes first or writes for a shorter time; the count of sessions given up for age beside one lost and one moved.
> - `tests/Salon.Core.Tests/ConversationTests.cs` holds the round trip of events (`Events`, and the test of a started turn with no cause, for a field left out of the log). It is not among the step's files but is inside the territory; add the new fields there.
>
> ## Done when
> - An owner's or the Desk's session of 40,000 tokens or more, last used longer ago than its recorded time, is replaced by a new one that is told the unanswered words and what was said and decided. In every other case the session goes on.
> - Each new test fails when what it guards is taken out. Try this, and name in the account any that you did not try.
> - The existing tests pass, and the texts and documents say it.
> - The account gives the two sizes with the medians behind them, and what you found about the conversation turn's stream.
>
> The step's line, as the user approved it: **New session after a long break.** `AgentUsage` in `src/Salon.Providers.Abstractions/IAgentProvider.cs` gains how long the provider keeps what the turn wrote, and the fresh tokens of the turn's first model call, each empty where the provider cannot say. The Claude Code adapter reads both from its stream, and takes the shortest time that anything was written for. The fake provider can give both. Other adapters give nothing. `TurnUsage` records both. `ConversationSettings` gains the size from which a session is renewed, which `OwnerRoom` and `DeskRoom` set and a Specialist does not. `ConversationHost.TurnAsync` begins a new session where the last turn ended longer ago than the recorded time and the session holds at least that size, and records `SessionLost` marked as given up for age. Where no time was recorded, the session is continued. Each role's size is the median fresh tokens of a turn that began a session in `docs/salon/manual/turn-cost-baseline.md`, and no less than 40,000. Where that median is not below the median turn after a break, the role gets no size, and the step's account says so. `src/Salon.Core/Texts/owner.md` and `desk.md` say that salon may begin a new session after a long break, what the new session is told, and that a promise or a refusal is to be said in an answer. `salon measure --turns` prints the sessions given up for age, and the first call's fresh tokens beside the earlier session's size where recorded. `docs/salon/concepts/SAL-CN-12-plan-owner.md`, "Its turns", `docs/salon/manual/server.md`, "The Desk", `docs/salon/manual/providers.md`, "The duties of a conversation", and `docs/salon/manual/commands.md`, "Measuring turns", say the same. The table under "The manual" in `docs/salon/README.md` gets a row for `manual/turn-cost-baseline.md`. Tests in `tests/Salon.Engine.Tests/RenewedSessionTests.cs`, copied from `tests/Salon.Engine.Tests/ConversationHostChecksTests.cs`, catch a session renewed within the kept time, a small session renewed, a Specialist's session renewed, a new session that lacks the unanswered words, and a session renewed where the provider gave no time. A test of the Claude Code adapter catches five minutes read as an hour.
>
> This is step SAL-PL-83e of the plan in docs/salon/plans/SAL-PL-83-new-session-after-a-long-break.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Work is finished; I'm writing the final account now.  **`SAL-PL-83e` is built and ticked.** An owner's or the Desk's session of 40,000 tokens or more is now replaced when it was last used longer ago than the time the provider reported. The new session is told the unanswered words and what was said and decided. The build passes, and a last first-tier run of all eight test projects passed before a final round of break-and-restore. After restoring that round, I rebuilt and reran the affected test classes, which passed.  **What changed** - **Renewal:** `ConversationHost.TurnAsync` gives the session up, marked as given up for age. Only `OwnerRoom` and `DeskRoom` set a size. - **Cut-off turns:** the age is taken from what the turn itself recorded, not from when it was closed later. - **Claude Code adapter:** it reports the shortest time written for and the first call's fresh tokens, from the session's own calls only. - **Measure:** `salon measure --turns` prints sessions given up for age. Under each length of break it prints the first call's tokens beside the earlier session's size, or says they are unknown. - **Texts and documents:** `owner.md`, `desk.md`, the four documents and the `README.md` row say the same.  **The two sizes** are both 40,000. From "Before any change" in the baseline:  \| Role \| Median fresh tokens, turn that began a session \| Median fresh tokens, after a break \| \|---\|---\|---\| \| Owners \| 31,525 \| 74,445 \| \| Desk \| 37,291 \| 94,613 \|  **A later turn that reports no time** keeps the session's earlier time. What was written before is still what the session holds, and clearing the time would stop that session ever being renewed.  **The conversation turn's stream: I could not confirm it gives the time.** I found no recording of one and ran no live turn. - The three step fixtures use the same stream format and do carry the fields. - The baseline says the harness's own session records for the Desk and two owners show one-hour writes. Those are not salon's stream. - If the stream gives no time, no session is renewed. No constant is put in. - After landing, look for `keptFor` in a conversation log. `01:00:00` is expected; `00:05:00` would renew large sessions after five minutes.  **Fail-on-removal.** I broke the guarded code and saw the new tests fail for size, strict "longer than", the Specialist, unanswered words, missing time, carried-over time, cut-off turns, the adapter rules and the counting. Not shown to fail: - The new event cases in the save-and-reload test: not tried. - Leaving `keptFor` and `firstCallFresh` out when unknown: removing their attributes alone changes nothing, because event lines already drop empty values. - The printed "First call: 800 …" line: not broken on its own. The "unknown" line was.  **Changed files the plan does not list** - `tests/Salon.Core.Tests/ConversationTests.cs`: the new log fields, as the task asked. - `tests/Salon.Providers.ClaudeCode.Tests/TurnTests.cs`: an existing expectation now includes the first call's tokens. - `tests/Shared/AdapterContractTests.cs`: the shared usage test now ignores the first call's tokens, as it already ignored session size.  `ClaudeCodeProvider.cs` is listed but needed no change. | 379435 | e5c9cfcd |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: No conversation turn's stream was seen to give keptFor   The recordings I found with `cache_creation` times are step fixtures, and the ones I saw show five-minute writes. `ClaudeCodeProvider.RunTurnAsync` uses the same `ClaudeStream` and the same stream-json flags as a step, so the fields are likely there, but no recording of a conversation turn shows it. If the stream gives no time, no session is ever renewed. If it gives five minutes, an owner's or the Desk's session of 40,000 tokens or more is renewed after each break of over five minutes, though turn-cost-baseline.md found only 10 of 566 turns after shorter breaks reading the session again. After landing, look at `keptFor` on a `turnUsage` line of a conversation log: `01:00:00` is what the baseline leads one to expect. - unverified: Tests were not broken again by the reviewer   I may change no file, so I did not repeat the author's removal of guarded code. I read the new tests against the code and ran the affected classes, which passed. The author names three things not shown to fail: the new event cases of the round trip in ConversationTests.cs, the `keptFor` and `firstCallFresh` attributes (null values are already dropped from event lines), and the printed `First call: 800 …` line. - follow-up: desk.md line 26 understates what follows a hand-over   The `{{handOver}}` item in src/Salon.Core/Texts/desk.md says that the new session is told what the Desk is, the note and the end of the conversation, and "Nothing else of this session stays in your memory." Since SAL-PL-83d, every new session of the Desk is also told what the person said and decided, a session after a hand-over among them. The new paragraph on a long break says so, so the two passages now differ. The old sentence was there before this step. - follow-up: Two edited paragraphs were not wrapped again   In docs/salon/manual/commands.md, "Measuring turns", the line that begins "fresh tokens beside the earlier session's size" runs to about 170 characters where its neighbours end near 100. In SAL-CN-12-plan-owner.md, "Its turns", the line that begins "promise and every refusal in an answer" is also longer than its neighbours. Only the source is affected. | 289576 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `BA6D06D093C4535A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,650 tests passed

## Tool calls

- implement attempt 1: `read_file` 40, `search_files` 49, `list_files` 1, `build` 4, `test` 20, `report` 3, `plan_step` 1, 4 refused
- review attempt 1: `read_file` 17, `search_files` 7, `test` 1, 1 refused

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 13 min in all to start or for the machine's resources
- refused: implement attempt 1: `edit_file` refused 2 times: "Give text that occurs exactly once in this file."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- unverified: No conversation turn's stream was seen to give keptFor   The recordings I found with `cache_creation` times are step fixtures, and the ones I saw show five-minute writes. `ClaudeCodeProvider.RunTurnAsync` uses the same `ClaudeStream` and the same stream-json flags as a step, so the fields are likely there, but no recording of a conversation turn shows it. If the stream gives no time, no session is ever renewed. If it gives five minutes, an owner's or the Desk's session of 40,000 tokens or more is renewed after each break of over five minutes, though turn-cost-baseline.md found only 10 of 566 turns after shorter breaks reading the session again. After landing, look at `keptFor` on a `turnUsage` line of a conversation log: `01:00:00` is what the baseline leads one to expect. - unverified: Tests were not broken again by the reviewer   I may change no file, so I did not repeat the author's removal of guarded code. I read the new tests against the code and ran the affected classes, which passed. The author names three things not shown to fail: the new event cases of the round trip in ConversationTests.cs, the `keptFor` and `firstCallFresh` attributes (null values are already dropped from event lines), and the printed `First call: 800 …` line. - follow-up: desk.md line 26 understates what follows a hand-over   The `{{handOver}}` item in src/Salon.Core/Texts/desk.md says that the new session is told what the Desk is, the note and the end of the conversation, and "Nothing else of this session stays in your memory." Since SAL-PL-83d, every new session of the Desk is also told what the person said and decided, a session after a hand-over among them. The new paragraph on a long break says so, so the two passages now differ. The old sentence was there before this step. - follow-up: Two edited paragraphs were not wrapped again   In docs/salon/manual/commands.md, "Measuring turns", the line that begins "fresh tokens beside the earlier session's size" runs to about 170 characters where its neighbours end near 100. In SAL-CN-12-plan-owner.md, "Its turns", the line that begins "promise and every refusal in an answer" is also longer than its neighbours. Only the source is affected."

## Files reported changed

- `docs/salon/README.md`
- `docs/salon/concepts/SAL-CN-12-plan-owner.md`
- `docs/salon/manual/commands.md`
- `docs/salon/manual/providers.md`
- `docs/salon/manual/server.md`
- `src/Salon.Cli/MeasureCommand.cs`
- `src/Salon.Core/Conversation.cs`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Core/Texts/owner.md`
- `src/Salon.Core/TurnMeasure.cs`
- `src/Salon.Engine/ConversationHost.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/OwnerRoom.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `src/Salon.Providers.Abstractions/IAgentProvider.cs`
- `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`
- `src/Salon.Providers.Fake/FakeProvider.cs`
- `tests/Salon.Core.Tests/ConversationTests.cs`
- `tests/Salon.Core.Tests/TurnMeasureTests.cs`
- `tests/Salon.Engine.Tests/MeasureCommandTests.cs`
- `tests/Salon.Engine.Tests/RenewedSessionTests.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/StreamAndCommandTests.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/TurnTests.cs`
- `tests/Shared/AdapterContractTests.cs`
