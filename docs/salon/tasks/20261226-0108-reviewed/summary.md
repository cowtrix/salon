---
task: 20261226-0108-reviewed
address: SAL-TK-906
workflow: reviewed
stopped: gate
started: 2026-12-25T14:08:49Z
ended: 2026-12-25T14:23:33Z
branch: sal/tk-906
base: b7663540e429f25a037bb5c4a34a0cdc0b80ccf7
tokens: 217088
by-model: claude-opus-5-6=55229, claude-sonnet-5-6=106630
budget: 0
---

# Task 20261226-0108-reviewed

## Task

> What happened: on 26 December 2026 the machine's `resource-queue.json` (in salon's local data folder) was found to begin with a 0x00 byte. Every `build` and `test` of every task on the machine was then refused with "cannot be understood ... Mend it or delete it", and SAL-TK-902 escalated. The running steps had stopped shortly before with no end recorded. The likely cause, inferred and not proven, is that the computer stopped suddenly and a file that had been moved into place without being flushed to disk was left as zeros.
>
> Where: `QueueFiles.Replace` in `src/Salon.Engine/QueueFiles.cs` writes the pending file with `File.WriteAllText` and then moves it over the real one, with no flush to disk. `ResourceQueue`, `CommandRuns`, `UnchangedPassStore` and `CheckTurn`, all in `src/Salon.Engine`, write through it.
>
> What is wanted:
>
> 1. `QueueFiles.Replace` flushes the pending file's contents to disk before it moves it into place, as `EventStore`, `PlanLog` and `ProjectBoard` do with `stream.Flush(flushToDisk: true)`. Keep the bytes written the same as now (UTF-8 without a byte order mark) and keep its present handling of a move that fails.
>
> 2. A file that holds nothing but 0x00 bytes, of any length above zero, is read as a missing file is: an empty queue, no turns, no runs, no passes. The next write replaces it. This holds for all four readers, for a read as well as for a change, and is decided in one shared place, not four times. The reason it is safe: such a file is what a lost write leaves, it holds nothing to recover, and the commands it counted ended with the machine. Say this in a short comment.
>
> What must not change: any other file that cannot be understood is still refused with a message that names it, because it may hold claims of commands still running. That includes a file with some 0x00 bytes and some other text, and an empty file. The tests that pin the refusal stay as they are: `ResourceQueueTests.A_file_that_cannot_be_understood_is_refused_with_a_message_naming_it`, `CommandRunsTests.A_file_that_cannot_be_understood_is_refused_naming_it`, and those in `tests/Salon.Host.Tests/MachineFeedTests.cs` and `MachineBlockTests.cs`.
>
> Tests, in `tests/Salon.Engine.Tests`: for each of the four files, one made only of 0x00 bytes reads as empty, and a change then succeeds and leaves a file that reads back; for the resource queue, 0x00 bytes followed by text are still refused. A flush cannot be shown by a unit test, so say in the report that it was checked by reading only. Do not add an interface or a hook to production code just to observe it.
>
> If the manual or a concept page says what to do about a queue file that cannot be understood, bring it into line; otherwise change no documentation.
>
> Done when: both parts are in, the new tests pass, the tests named above pass unchanged, and `build` and `test` pass.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Both parts are in. `build` passed, and so did the test classes I ran by name, including the process-tier ones in them.  **What changed** - **Flush:** `QueueFiles.Replace` now flushes the pending file to disk before moving it into place. It writes the same UTF-8 bytes with no byte order mark, and handles a failed move as before. - **Zeroed files:** a new `QueueFiles.Read` treats a file holding only 0x00 bytes as missing, and a short comment says why that is safe. The resource queue, command runs, passes and check turns all read through it. - **Still refused:** an empty file, and 0x00 bytes followed by text, are not treated as missing. - **Tests:** the new ones are in `tests/Salon.Engine.Tests/LostQueueFileTests.cs`. They run in the first tier, so the task's `test` check includes them. The existing refusal tests pass unchanged. - **Documentation:** no manual or concept page says what to do about a broken queue file, so I changed none.  **Not verified** - The flush was checked by reading only, since a unit test cannot show it. - I did not see the broken `resource-queue.json`. This fix would only have covered it if it held nothing but 0x00 bytes. - I ran selected test classes, not the whole first tier; the `check` step runs that.  **Left for another task** Four other files write through `QueueFiles.Replace`, so their new writes are now flushed, but their readers are unchanged: - A zeroed `check-times.json` or `base-results.json` silently keeps nothing until someone deletes it. - A zeroed `pauses.json` or `specialists.json` is refused. Reading lost pauses as none would lift them without telling anyone, so that needs its own decision.  It is worth looking for zeroed copies of these four in this machine's data folder after the sudden stop. | 106630 | 86b9042a |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: The flush in QueueFiles.Replace was checked by reading only   `QueueFiles.Replace` writes the pending file, calls `stream.Flush(flushToDisk: true)` and closes it before the first `File.Move`. No test shows this, as the task expected. The bytes are still UTF-8 without a byte order mark, and the retry of a failed move and the delete in `finally` are unchanged. - unverified: Whether the file of 26 December held only zeros   The task says that `resource-queue.json` began with a 0x00 byte, not that it held nothing else. The change covers it only if every byte was 0x00. A file with zeros and then text is still refused, as the task asks. - follow-up: Four other files written by Replace still fail on zeros   `check-times.json`, `base-results.json`, `pauses.json` and `specialists.json` are also written through `QueueFiles.Replace`, so their writes are now flushed. Their readers do not use `QueueFiles.Read`. I read this in `CheckTimes.cs` and `Pauses.cs`; for `BaseResultStore.cs` and `SpecialistActivations.cs` I saw only the write, and take the reading from the author's report. A zeroed `check-times.json` is not understood and is left as it is, so no times are kept until someone deletes it. For `pauses.json`, SAL-CN-15 says that a file that cannot be understood is never read as nothing paused, so that file needs its own decision. All of this is outside the four files the task names. - follow-up: The summary of QueueFiles does not name the shared read   The class summary in `src/Salon.Engine/QueueFiles.cs` still says "The lock and the write shared by the files of the machine's queue". The class now holds their read too. It could say "The lock, the read and the write" when the file is next changed. | 110458 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `758FC2A2AAB7693E`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,035 tests passed

## Tool calls

- implement attempt 1: `read_file` 12, `search_files` 9, `list_files` 1, `build` 1, `test` 1
- review attempt 1: `read_file` 6, `search_files` 11, `test` 2

## Friction

- review finding: review attempt 1: passed with findings: "- unverified: The flush in QueueFiles.Replace was checked by reading only   `QueueFiles.Replace` writes the pending file, calls `stream.Flush(flushToDisk: true)` and closes it before the first `File.Move`. No test shows this, as the task expected. The bytes are still UTF-8 without a byte order mark, and the retry of a failed move and the delete in `finally` are unchanged. - unverified: Whether the file of 26 December held only zeros   The task says that `resource-queue.json` began with a 0x00 byte, not that it held nothing else. The change covers it only if every byte was 0x00. A file with zeros and then text is still refused, as the task asks. - follow-up: Four other files written by Replace still fail on zeros   `check-times.json`, `base-results.json`, `pauses.json` and `specialists.json` are also written through `QueueFiles.Replace`, so their writes are now flushed. Their readers do not use `QueueFiles.Read`. I read this in `CheckTimes.cs` and `Pauses.cs`; for `BaseResultStore.cs` and `SpecialistActivations.cs` I saw only the write, and take the reading from the author's report. A zeroed `check-times.json` is not understood and is left as it is, so no times are kept until someone deletes it. For `pauses.json`, SAL-CN-15 says that a file that cannot be understood is never read as nothing paused, so that file needs its own decision. All of this is outside the four files the task names. - follow-up: The summary of QueueFiles does not name the shared read   The class summary in `src/Salon.Engine/QueueFiles.cs` still says "The lock and the write shared by the files of the machine's queue". The class now holds their read too. It could say "The lock, the read and the write" when the file is next changed."

## Files reported changed

- `src/Salon.Engine/CheckTurn.cs`
- `src/Salon.Engine/CommandRuns.cs`
- `src/Salon.Engine/QueueFiles.cs`
- `src/Salon.Engine/ResourceQueue.cs`
- `src/Salon.Engine/UnchangedPassStore.cs`
- `tests/Salon.Engine.Tests/LostQueueFileTests.cs`
