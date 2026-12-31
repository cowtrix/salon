---
task: 20261231-1108-reviewed
address: SAL-TK-1194
workflow: reviewed
steps: SAL-PL-115b
stopped: reviewed
started: 2026-12-31T00:08:07Z
ended: 2026-12-31T01:09:41Z
branch: sal/tk-1194
base: 2bfc7589ad28021de97bc2021fc46e3553e88411
tokens: 299858
by-model: claude-opus-5-6=78298, claude-sonnet-5-6=143262
budget: 0
---

# Task 20261231-1108-reviewed

## Task

> Appending to a conversation, and looking at one, now read and fold the whole log each time. After this step they read only what was added. What a writer writes, and what `ConversationHost.Read` gives, stay as they are, but for the one numbering point under "Numbers".
>
> Start here
> - `src/Salon.Engine/ConversationHost.cs`
>   - `Append`, `RecordIf` and `SayDrafted`: under `HoldLog` each calls `store.ReadAll()`, and the first two then `HighestSkippedSeq()`, so a log is read whole twice for one event.
>   - `Read`, `HoldsDraft` and every `ConversationState.Fold(All(store))` in the turn's methods: `All` is `ReadFrom(0).Events`, which leaves out an unfinished last line and stops silently at a bad one.
> - `src/Salon.Engine/EventStore.cs`: `ReadAll`, `HighestSkippedSeq`, `ReadFrom` with `Parsed` and `Missing`, `Append` with `RepairTail`, and `LogsOpened` with `CountOpened`, the pattern for the count of bytes. `ReadFrom` does not yet say what numbers the passable lines it skipped had.
> - `src/Salon.Engine/TaskStates.cs`, `ReadWithRecords`: how task logs are already followed with `ReadFrom`. It notices only a shorter log, so it is a model for the shape and not for the checks.
> - `src/Salon.Engine/LogIdentity.cs`: the hash of a log's first line. `OfFile` reads up to 65,536 bytes whatever the line's length, so using it as it is makes the cost depend on the log's length up to that size. The reader knows how long the first line was and need read no more than that.
> - `src/Salon.Core/Conversation.cs`, `ConversationState.Fold` and `Apply`: to be read, not changed. The state is an immutable record and keeps no draft ids.
>
> Settled: starting again
> - The plan's "The author's choices" names three cases: the file is shorter than what was read, the first line differs, or the last line read is no longer at its place. A log rewritten so that all three still hold is not noticed, and that is accepted.
> - Make the checks and the read on one open handle, shared as `ReadFrom` shares it, so that a log replaced between them is not mixed with the old one.
> - Where the log is gone, its kept state is dropped and the conversation reads as empty.
>
> Settled: what is kept, and what an append counts
> - Only complete lines go into the kept state. An append may count a last line without its newline, but that line must not enter what the reader keeps: `RepairTail` may cut it off, or give it its newline, after which it is read as a complete line. Folding it twice is the fault to look for.
> - `ReadAll` and `ReadFrom` differ, and following a log must not change what a writer does:
>   - `ReadAll` ignores a last line without its newline that is damaged, counts one that parses, and throws on an unknown type that is not passable, even there.
>   - `ReadFrom` also reports a line whose member is null where its type says never null (`Missing`). `ReadAll` accepts that line.
> - So where the reader meets a line it cannot read, an append falls back to `ReadAll` and `HighestSkippedSeq` over the whole log, and succeeds or throws as today. That one case may cost a whole read.
> - If folding throws, the kept state stays as it was before.
>
> Settled: numbers
> - Keep the highest skipped number beside the state, not in the kept state's `LastSeq`. `Append` and `RecordIf` take the larger of the two only for the event they number, and `RecordIf` gives `holds` the state with that larger number, as now. `Read` gives `LastSeq` without it, as now.
> - `SayDrafted` today does not look at skipped numbers, so it can give a number that a skipped line already has. The person's rule is that "numbers stay unique and above skipped passable lines", so it takes the larger too. Test it.
> - `RecordIf` writes up to three events under one lock, and its later numbers follow from its earlier ones.
>
> Settled: threads
> - One reader serves the whole process, keyed by the folder's full path, with case ignored as `Opened` in `EventStore` does.
> - Do not hold one lock for all folders while a log is read. The order is `log.lock` first and the reader's own lock after it. A look takes no `log.lock`, and nothing waits for `log.lock` while it holds the reader's lock.
> - What the reader hands out never changes afterwards, the draft ids included.
>
> Tests
> - Copy the fixture of `tests/Salon.Engine.Tests/HeardConversationsTests.cs`: `TempFolder`, `TestEngine.Conversations()` and a `ConversationSettings` on the folder.
> - For hand-written logs and skipped lines, copy `A_conversation_event_after_a_skipped_last_line_takes_a_seq_no_other_line_has` in `tests/Salon.Engine.Tests/PartsTests.cs`. The `EventStoreTests` there hold today's rules for bad and cut lines, and should pass unchanged.
> - Count bytes by log or folder, since the count is the process's and tests run side by side. For the short and the long log, use the same first line, the same last line and the same event, so that equal counts mean something. Let the reader have read each log once before counting.
> - For the log replaced by a longer one, cover both a different first line, and the same first line with other lines after it.
> - Compare the followed state with a fresh fold of the same log after each case, not only the number of lines.
>
> Documentation
> - In `docs/salon/manual/server.md`, change the sentence in the item before "The plan runner and Specialists": "Each Specialist's conversation is read at every refresh, as a Desk's is, and held for the page." It should say that each is looked at at every refresh and only what was added is read.
> - Leave the item "A plan round's reads" alone. The next step changes it.
>
> Left for others
> - `HeardConversations` and the classes that use it stay. The next step removes them, and until then they go on calling `ConversationHost.Read`.
> - `SpendingLimit` still reads a changed log whole, since it needs events and not the state.
> - Task logs, and the callers of `HighestSkippedSeq` in `Driver.cs` and `PauseMoves.cs`, stay as they are.
> - Do not pass a reader into the callers of `ConversationHost.Read`. That restructuring was ruled out.
>
> The step's line, as the user approved it: **Read conversations by what was added.** A new reader in `src/Salon.Engine/ConversationLogs.cs`, beside `EventStore.ReadFrom` and shared by the process, keeps for each conversation folder the folded `ConversationState`, the offset after the last complete line, the highest number of a skipped passable line and the ids of drafts said. The reader reads only what follows the offset, and starts again from the beginning in the cases "The author's choices" of this plan names. `ConversationHost.Read`, and in `ConversationHost` also `Append`, `SayDrafted`, `RecordIf`, `HoldsDraft` and the reads of a turn, take their state from the reader. `ConversationHost.Read` gives the state folded from complete lines up to any bad line, as today. The reader is safe to call from several threads. An append, under `log.lock`, counts a last line without its newline as `ReadAll` and `HighestSkippedSeq` do today. An append that meets a line the reader cannot read goes on as `ReadAll` decides today. The reader counts the bytes it reads from each log, as `EventStore.LogsOpened` counts openings. Tests in `tests/Salon.Engine.Tests/` count those bytes, never time: one append costs the same with a short log and with a very long one, and a look after one append by another writer reads only the new line and the fixed checks. Further tests hold each rule: another writer appends between two events of a host, two writers at once get unique numbers, a number stays above a skipped passable line, a last line is cut short or lacks its newline, and a log is shortened or is replaced by a longer one. The writer standing for another process writes with `EventStore.Append`, past the reader. The step updates the passage of `docs/salon/manual/server.md` that says each Specialist's conversation is read at every refresh.
>
> This is step SAL-PL-115b of the plan in docs/salon/plans/SAL-PL-115-less-memory-conversations-and-workers.md.
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-115b` is built and ticked. Appending to a conversation and looking at one now read only what was added, plus the first and last lines already read to check the log wasn't replaced.  **What changed** - **New reader:** `src/Salon.Engine/ConversationLogs.cs` is one reader for the whole process, with a separate lock for each folder. - **Host:** `Read`, `Append`, `SayDrafted`, `RecordIf`, `HoldsDraft` and the reads of a turn in `ConversationHost` all take their state from it. - **Event store:** `EventStore` now reports the numbers of the skipped lines and reads an unfinished last line the way `ReadAll` does. - **Numbering:** `SayDrafted` now numbers above skipped passable lines, as the task asked. - **Tests and docs:** the new tests are in `tests/Salon.Engine.Tests/ConversationLogsTests.cs`, and I updated the Specialists passage in `docs/salon/manual/server.md`.  All changed files are on the step's list, and no package or project reference was added.  **Cost that remains** If a log has a complete line the reader can't read, each append to it reads the whole log, as the plan allows. Each look reads again from that line onwards. The byte count used by the tests leaves out that whole-log read.  **Checks** - The build passed. - A wide selection of conversation-related and source-rule tests passed (2,651 tests across five projects). - After that I made small edits: a method rename, a comment and a fixed clock in one test. The build and the 79 reader, event store and conversation host tests then passed. `EventStoreTests` passed unchanged. - I didn't run the process tier, since nothing that starts git, salon or a server changed. | 143262 | 97c8d6da |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Replaced-log row does not isolate the first-line check   tests/Salon.Engine.Tests/ConversationLogsTests.cs, A_log_replaced_by_a_longer_one_is_read_again_from_its_start: in the row "Another first line." the new first line is 13 characters longer and line 2 is also replaced, so the last line read is no longer at its place either. The last-line check alone makes the row pass, and a wrong comparison of the first line in ConversationLogs.StillHolds would not be noticed. Only the byte count in A_look_after_another_writers_append_... shows that the first line is read at all; no test shows that a difference in it restarts the reading. By reading, the comparison is right. To hold the rule: replace the log with a first line of the same length (such as "Other!" for "Words."), keep lines 2 and 3 byte for byte, and add line 4. SAL-PL-115c changes the reader's tests and could take this in. - follow-up: The reader's file handle still fills a 4,096-byte buffer   src/Salon.Engine/ConversationLogs.cs, Follow: the FileStream is opened with its default buffer, so a check of a first or last line shorter than 4,096 bytes takes up to 4,096 bytes from the file, while BytesRead counts only the bytes asked for. The cost is still bounded and does not grow with the log beyond that size, so the step's rule holds. bufferSize: 0 would make the count equal what is read from the file. | 156596 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8425C62CCAB4854F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,080 tests passed

## Tool calls

- implement attempt 1: `read_file` 12, `search_files` 11, `build` 3, `test` 4, `plan_step` 1
- review attempt 1: `read_file` 6, `search_files` 4, `test` 3

## Friction

- waited: 43 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: Replaced-log row does not isolate the first-line check   tests/Salon.Engine.Tests/ConversationLogsTests.cs, A_log_replaced_by_a_longer_one_is_read_again_from_its_start: in the row "Another first line." the new first line is 13 characters longer and line 2 is also replaced, so the last line read is no longer at its place either. The last-line check alone makes the row pass, and a wrong comparison of the first line in ConversationLogs.StillHolds would not be noticed. Only the byte count in A_look_after_another_writers_append_... shows that the first line is read at all; no test shows that a difference in it restarts the reading. By reading, the comparison is right. To hold the rule: replace the log with a first line of the same length (such as "Other!" for "Words."), keep lines 2 and 3 byte for byte, and add line 4. SAL-PL-115c changes the reader's tests and could take this in. - follow-up: The reader's file handle still fills a 4,096-byte buffer   src/Salon.Engine/ConversationLogs.cs, Follow: the FileStream is opened with its default buffer, so a check of a first or last line shorter than 4,096 bytes takes up to 4,096 bytes from the file, while BytesRead counts only the bytes asked for. The cost is still bounded and does not grow with the log beyond that size, so the step's rule holds. bufferSize: 0 would make the count equal what is read from the file."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Engine/ConversationHost.cs`
- `src/Salon.Engine/ConversationLogs.cs`
- `src/Salon.Engine/EventStore.cs`
- `tests/Salon.Engine.Tests/ConversationLogsTests.cs`
