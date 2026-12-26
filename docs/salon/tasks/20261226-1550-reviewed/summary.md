---
task: 20261226-1550-reviewed
address: SAL-TK-932
workflow: reviewed
stopped: gate
started: 2026-12-26T04:50:25Z
ended: 2026-12-26T05:26:42Z
branch: sal/tk-932
base: 84722bd24d76fc6da857b87db7a8584b2de78116
tokens: 297711
by-model: claude-opus-5-6=67663, claude-sonnet-5-6=162385
budget: 0
---

# Task 20261226-1550-reviewed

## Task

> An approval of a Desk's proposal must claim the proposal only in the standing in which it read it. Today an approval in one process can claim a proposal that another process has meanwhile approved to wait, and the claim then sticks.
>
> **What is wrong, from reading the code. Nothing was run**
>
> - `MachineCommands.AnswerAsync` in `src/Salon.Cli/MachineCommands.cs` reads the proposal, finds it open, and later calls `ProposalAnswers.Claim` in `src/Salon.Engine/ForkAnswers.cs`.
> - `Claim` accepts a proposal that is open or waiting (`CanClaim`). So where another process has approved the proposal to wait between the read and the claim, the claim succeeds.
> - The approval then records `ProposalDecided`. `src/Salon.Core/Conversation.cs` applies `ProposalDecided` to an open proposal only, so it is ignored, and the claim is not cleared.
> - `ProposalAnswers.Settle` leaves a claim whose process still runs. Where that process is the server, the proposal cannot be started, dropped or held until the server ends. The Desk is also told twice of the approval. Where the work it waits on is done by then, the task is started, and the proposal still shows as waiting.
>
> `ProposalAnswers.Gate` prevents this within one process only. The command line answers proposals in a process of its own, beside the server, so two processes can now meet.
>
> **What is wanted**
>
> - An approval claims a proposal only where it is still open under the log's lock. The start of a waiting proposal (`MachineCommands.StartHeldAsync`, used by the server's follower and by "Start now") claims it only where it waits. `ProposalAnswers.DecideAsync`, the path of a Specialist's proposal, claims an open one.
> - Where the claim is refused, nothing is written, no task is started, the agent is told nothing, and the caller gets the refusal it gets today for a proposal that no longer waits on them.
> - Every other caller of `Claim`, the command line's among them, says which standing it read.
> - `Child`, `Settle` and `Release` keep their behaviour.
>
> **Tests**
>
> Copy the pattern of `tests/Salon.Host.Tests/WaitingProposalAnswerTests.cs` and of the tests of answers racing each other that SAL-TK-920 adds in the same project. The tests are to catch:
>
> - an approval that read the proposal as open and claims it after it was approved to wait: no claim may be left, and the proposal can still be started, dropped and held;
> - a start of a waiting proposal that claims one which is only open.
>
> It is done when the first test fails on the code as it was and both pass now, and the existing tests of proposals pass with their refusals' words unchanged.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The start of a waiting proposal now claims it only where it waits, and a Specialist's approval only where it is open. The build passes, and so do the proposal test classes I selected, including their slower tests. I left the full suite to `check`.  **The Desk approval was already fixed.** SAL-TK-924, merged before this task began, made it claim only an open proposal. So the new approval test would also pass on the starting commit. With the old open-or-waiting rule put back for one run, it failed: the approval went through with "Proposal TST-PR-1 waits on TST-TK-1."  **What changed** - `ProposalAnswers.Claim` is replaced by `ClaimOpen` and `ClaimWaiting`, so every caller says which standing it read. `Child`, `Settle` and `Release` behave as before. - A refused claim writes nothing and starts no task, and the refusals keep their words. - **One fix you didn't ask for:** SAL-TK-924 had also moved a read of the repository list ahead of the conversation read in `AnswerAsync`. From reading the code, two existing race tests (decline and drop) then passed without testing the race. I restored the order and added a comment saying why it matters.  **Tests** - I added the two you asked for to `ProposalAnswerRaceTests.cs`. One approves a proposal that is moved to waiting mid-answer, then holds it, claims it as a start would and drops it. The other checks that a waiting proposal's start cannot claim an open one. - I removed the narrower approval test in `ProposalCommandTests.cs`, which the first new test covers. - Other tests changed only to use the new method names.  **Not verified or not done** - Nothing was run with two real processes. - No test reaches the moment between a Specialist approval's read and its claim. - I couldn't edit `docs/salon/manual/server.md`. In "The Desk", after the sentence beginning "An approval first records `ProposalClaimed { Id }` the same way", it should add: "An approval claims only a proposal that is still open, and the start of a waiting one only a proposal that still waits." | 162385 | 9b081e27 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Manual does not say which standing a claim needs   docs/salon/manual/server.md, section on the Desk, line 329: after the sentence that begins "An approval first records `ProposalClaimed { Id }` the same way", add: "An approval claims only a proposal that is still open, and the start of a waiting one only a proposal that still waits." The author says they could not edit this file. The text there is not wrong, only silent on this. - follow-up: Race tests pass unseen if AnswerAsync's reads move   tests/Salon.Host.Tests/ProposalAnswerRaceTests.cs, `Meanwhile` acts at the second read of the repository list. As the code stands that is `DeskQuestions.Holder`, straight after the conversation is read, so the race is reached. If a later change moves that list read ahead of the conversation read, as SAL-TK-924 did, the new approval test still passes: the answer then sees a waiting proposal and gives the same refusal. Only the new comment in `AnswerAsync` (src/Salon.Cli/MachineCommands.cs:580) guards against this. A seam that does not depend on counting list reads would hold it better. - unverified: New approval test was not seen to fail on the old rule   The starting commit already used `ClaimOpen` for a Desk's approval (from SAL-TK-924), so the test cannot fail there as the task asks. The author reports that with the open-or-waiting rule put back it failed with "Proposal TST-PR-1 waits on TST-TK-1." I cannot change files to repeat that. By reading, it follows: the list's second read falls between the answer's read and its claim. To repeat it, change `p => p.Open` to `p => p.Open \|\| p.Waiting` in `ProposalAnswers.ClaimOpen` and run `ProposalAnswerRaceTests`: the approval test should fail. Nothing was run with a real server and a real command line answering at once. | 135326 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `87EA5DAA4A0328F6`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 1 test passed. It failed, then passed unchanged: run again were Salon.Engine.Tests.WebPushTests.Starts_at_once_end_with_one_pair alone.

## Tool calls

- implement attempt 1: `read_file` 12, `search_files` 14, `read_board` 1, `list_files` 1, `build` 2, `test` 3, 4 refused
- review attempt 1: `read_file` 6, `search_files` 6, `test` 1

## Friction

- refused: implement attempt 1: `name_task` refused once: "The name is 41 characters long, and the most is 40. Use a few plain words, not a sentence."
- refused: implement attempt 1: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 19 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: Manual does not say which standing a claim needs   docs/salon/manual/server.md, section on the Desk, line 329: after the sentence that begins "An approval first records `ProposalClaimed { Id }` the same way", add: "An approval claims only a proposal that is still open, and the start of a waiting one only a proposal that still waits." The author says they could not edit this file. The text there is not wrong, only silent on this. - follow-up: Race tests pass unseen if AnswerAsync's reads move   tests/Salon.Host.Tests/ProposalAnswerRaceTests.cs, `Meanwhile` acts at the second read of the repository list. As the code stands that is `DeskQuestions.Holder`, straight after the conversation is read, so the race is reached. If a later change moves that list read ahead of the conversation read, as SAL-TK-924 did, the new approval test still passes: the answer then sees a waiting proposal and gives the same refusal. Only the new comment in `AnswerAsync` (src/Salon.Cli/MachineCommands.cs:580) guards against this. A seam that does not depend on counting list reads would hold it better. - unverified: New approval test was not seen to fail on the old rule   The starting commit already used `ClaimOpen` for a Desk's approval (from SAL-TK-924), so the test cannot fail there as the task asks. The author reports that with the open-or-waiting rule put back it failed with "Proposal TST-PR-1 waits on TST-TK-1." I cannot change files to repeat that. By reading, it follows: the list's second read falls between the answer's read and its claim. To repeat it, change `p => p.Open` to `p => p.Open || p.Waiting` in `ProposalAnswers.ClaimOpen` and run `ProposalAnswerRaceTests`: the approval test should fail. Nothing was run with a real server and a real command line answering at once."

## Files reported changed

- `src/Salon.Cli/MachineCommands.cs`
- `src/Salon.Engine/ForkAnswers.cs`
- `tests/Salon.Engine.Tests/DeskRoomTests.cs`
- `tests/Salon.Engine.Tests/ReleasedStartTests.cs`
- `tests/Salon.Engine.Tests/SpecialistProposalTests.cs`
- `tests/Salon.Engine.Tests/StuckProposalTests.cs`
- `tests/Salon.Host.Tests/ProposalAnswerRaceTests.cs`
- `tests/Salon.Host.Tests/ProposalCommandTests.cs`
- `tests/Salon.Host.Tests/WaitingProposalAnswerTests.cs`
