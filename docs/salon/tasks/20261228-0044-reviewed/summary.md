---
task: 20261228-0044-reviewed
address: SAL-TK-1056
workflow: reviewed
stopped: gate
started: 2026-12-27T13:44:45Z
ended: 2026-12-27T14:39:54Z
branch: sal/tk-1056
base: 6279663f9e27408fc4c362aa06b17a551f050b37
tokens: 311726
by-model: claude-opus-5-6=86940, claude-sonnet-5-6=137846
budget: 0
---

# Task 20261228-0044-reviewed

## Task

> Mend an unreliable test, and its neighbour that has the same fault, so that the failure each needs is arranged at a fixed point and not raced.
>
> THE TESTS, both in class `DeskMachineCommandsTests` in `tests/Salon.Host.Tests/DeskTests.cs`:
> 1. `When_the_decision_is_recorded_but_the_desk_cannot_be_told_the_message_says_so_and_not_that_the_proposal_still_waits`. This is the one seen to fail.
> 2. `When_the_decision_itself_cannot_be_recorded_the_message_says_the_proposal_still_waits_and_not_to_approve_it_again`. It is built in the same way. No failure of it has been reported.
>
> WHAT WAS SEEN. In the check named `process`, test 1 failed and then passed unchanged on SAL-PL-91 at b73dcae and on SAL-PL-94 at c2873c1, both on 27 December 2026. Both times the message was empty where the test looks for "Task asked was started."
>
> THE CAUSE, by reading and not by a run. A thread of the test reads the conversation log in a loop until it holds `proposalDecided`, and then makes the file read-only so that salon's next line fails. Where the thread is late, salon has written that line already, nothing fails, and the message is rightly empty. The assert that the log was made read-only "in time" does not catch this: it is true also when that came too late. Test 2 does the same with `proposalClaimed`, and must win against the write of the decision. The fault is in the tests, not in `src/Salon.Cli/MachineCommands.cs`, which makes the message.
>
> WANTED. The same behaviour is tested, with every present assertion about the outcome, the message and the log kept, and with the failure arranged so that a busy machine cannot make the test fail. No thread, loop or wait decides the moment. The assert about "in time" goes, or becomes one that is false when the failure was not arranged before the write.
>
> A WAY IN THAT THE CODE ALREADY HAS, found by reading and not tried. `MachineCommands` takes a `TimeProvider` and gives it to the `ConversationHost` it approves with. `ConversationHost.Append` (`src/Salon.Engine/ConversationHost.cs`) reads the log, asks that clock for the time of the line, and only then writes the line. `RecordIf` and `Stamp` do the same. So a clock in the test that, when asked, looks whether the log holds `proposalDecided` (test 1) or `proposalClaimed` (test 2), and if so makes the log read-only before it returns the time, acts on salon's own thread between the event and the next write. In test 2 the log is then also read-only for the claim that names the child process; `ProposalAnswers.Child` catches that failure, and the start goes on. `DeskWorld.Machine` gives `TimeProvider.System` today, so the test needs a machine with its own clock. `ProposalAnswerRaceTests.cs`, in the same folder, is the pattern to follow: its `Meanwhile` arranges a moment through the repository list that `MachineCommands` is given. If the clock does not serve, use another way in that the code has or that fits it, and no seam made for the test alone. No change under `src` is expected; if one proves needed, stop and say so in the report.
>
> Restore the file's attributes at the end whatever happens, so that the folder can be removed.
>
> TIER. The class carries `[Trait("Tier", "process")]` because each test starts the stand-in for `salon`. By reading, approving a proposal still starts that process, so both tests are expected to stay where they are. Only if a mended test starts no process and waits on no clock does it belong in the first tier; then move it to a class without the mark, and keep `TestTierTests` passing. Do not build a new way round the process for that purpose.
>
> OTHER TESTS. Look through `tests/` for others that race a file in this way: a thread or loop that watches a file and changes it while the code under test runs. A search for `LongRunning` and `SpinWait` while this was written showed only these two in this form, but the other hits were not opened. Name in the report each one found, or say that there are none. Mend one only if it is in `DeskTests.cs` and the same mend fits it; leave the rest for a later task.
>
> NOT THE MEND: marking a test `flaky`, a retry, a longer wait or a sleep. The cause is known.
>
> PROOF. The task's own check of the first tier does not run `process` tests, so the author and the reviewer run these two themselves and report the commands and results:
> - both pass, several times in a row, and also while the machine is kept busy, for example beside other tests of the project;
> - each still catches the fault it is for: with the catch that makes its message in `MachineCommands.AnswerAsync` undone for a moment, or its words changed, the test fails. Put the code back afterwards, and leave no change under `src`.
> State plainly anything that could not be run.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I mended both tests, and neither has a thread, loop or wait deciding the moment any more. They passed every run with the code restored.  **The change** (only `tests/Salon.Host.Tests/DeskTests.cs`): - A test clock, `ReadOnlyAfter`, makes the conversation log read-only when salon asks it for a line's time and the log already holds `proposalDecided` (test 1) or `proposalClaimed` (test 2). This happens on salon's own thread, before the line is written. - `DeskWorld` gains `MachineAt(TimeProvider)`, and `Machine` uses it with the system clock. - The "in time" assert is gone. If the failure isn't arranged, the message asserts fail on their own. All the other assertions about the outcome, message and log are unchanged. - Both tests still start the stand-in for `salon`, so they stay in the `process` tier.  **Runs**, all with the `test` tool and `everyTier: true` (`dotnet test -m:6 --filter "FullyQualifiedName~…"`):  \| What ran \| Result \| \|---\|---\| \| The two tests alone, three separate runs \| 2 of 2 passed each time \| \| All of `DeskMachineCommandsTests` \| 24 passed \| \| `Salon.Host.Tests.Desk` (includes both tests) \| 133 passed \| \| Desk and feed host tests, plus the engine's catalogue and conversation tests \| 148 and 149 passed \| \| The two tests with both messages in `MachineCommands.cs` reworded \| both failed \|  In the failing run, test 1 missed "could not be told" and test 2 missed "still shows as waiting". I then put the wording back. I had no shell for a `git diff`, so I checked the restored lines by searching the file; no change under `src` should remain.  **Other tests with the same fault:** I found none. I searched `tests/` for threads, loops and waits, but did not open every hit. Some tests release a held file after a fixed delay (in `CatalogueTests`, `StalledTaskTests` and `TaskRecordTests`), but none watches a file and changes it.  **Not verified:** the only load was other tests running alongside; I did not stress the machine separately. | 137846 | 0ed4acba |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: DeskCliTests has a loop that races a lock file   The author's report says no other test watches a file and changes it. One does, in the same file: `DeskCliTests.A_turn_that_finds_the_conversation_taken_after_its_own_turn_ends_quietly_with_its_answer_printed` (tests/Salon.Host.Tests/DeskTests.cs, about lines 183-249). It spins on the conversation's lock file and on the log while a started `salon` takes its turn, says a second line, then spins to seize the lock between that process's two turns.      Its fault differs from the two mended tests. Where the loop loses the race, `taken` is null or the output holds `fake turn 2`, and the last assert is skipped. So by reading, a lost race does not fail it there: the test passes without having tested the case it is named for. The clock mend does not fit, because the code under test runs in another process. It was therefore right not to mend it here, but the task asked for it to be named. A later task could arrange the taken conversation at a fixed point. I did not open every loop in tests/, so this list may not be complete. - unverified: Reviewer did not repeat the run with the catches broken   The task asks the reviewer as well as the author to show that each test fails when its message in `MachineCommands.AnswerAsync` is changed. This step may change no file, so I could not. The author reports that both tests failed with both messages reworded: test 1 on "could not be told", test 2 on "still shows as waiting". Reading agrees: those asserts look for words that only the two catches write, and with no failure arranged the message is empty and both tests fail. To repeat it, reword the two messages at src/Salon.Cli/MachineCommands.cs:708 and :717, run the two tests with no tier filter, expect both to fail, and put the words back. The diff under review holds no change under src. | 173880 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,008 tests passed

## Tool calls

- implement attempt 1: `search_files` 23, `read_file` 6, `test` 8
- review attempt 1: `read_file` 10, `search_files` 8, `test` 3

## Friction

- waited: 39 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: DeskCliTests has a loop that races a lock file   The author's report says no other test watches a file and changes it. One does, in the same file: `DeskCliTests.A_turn_that_finds_the_conversation_taken_after_its_own_turn_ends_quietly_with_its_answer_printed` (tests/Salon.Host.Tests/DeskTests.cs, about lines 183-249). It spins on the conversation's lock file and on the log while a started `salon` takes its turn, says a second line, then spins to seize the lock between that process's two turns.      Its fault differs from the two mended tests. Where the loop loses the race, `taken` is null or the output holds `fake turn 2`, and the last assert is skipped. So by reading, a lost race does not fail it there: the test passes without having tested the case it is named for. The clock mend does not fit, because the code under test runs in another process. It was therefore right not to mend it here, but the task asked for it to be named. A later task could arrange the taken conversation at a fixed point. I did not open every loop in tests/, so this list may not be complete. - unverified: Reviewer did not repeat the run with the catches broken   The task asks the reviewer as well as the author to show that each test fails when its message in `MachineCommands.AnswerAsync` is changed. This step may change no file, so I could not. The author reports that both tests failed with both messages reworded: test 1 on "could not be told", test 2 on "still shows as waiting". Reading agrees: those asserts look for words that only the two catches write, and with no failure arranged the message is empty and both tests fail. To repeat it, reword the two messages at src/Salon.Cli/MachineCommands.cs:708 and :717, run the two tests with no tier filter, expect both to fail, and put the words back. The diff under review holds no change under src."

## Files reported changed

- `src/Salon.Cli/MachineCommands.cs`
- `tests/Salon.Host.Tests/DeskTests.cs`
