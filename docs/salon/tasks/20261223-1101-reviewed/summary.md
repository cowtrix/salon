---
task: 20261223-1101-reviewed
address: SAL-TK-713
workflow: reviewed
steps: SAL-PL-61a.2
stopped: reviewed
started: 2026-12-23T00:01:41Z
ended: 2026-12-23T00:13:17Z
branch: sal/tk-713
base: 31e28600a77e496604ee2d30a2fe7a5647bfa186
tokens: 93352
by-model: claude-opus-5-5=15484, claude-sonnet-5-5=62384
budget: 0
---

# Task 20261223-1101-reviewed

## Task

> Read the recorded order and times of SessionCompressed and the next ToolCallStarted in the compressed attempts of the real task logs, and count the compressions that had a call recorded before them, as evidence and not proof.
>
> This is part SAL-PL-61a.2 of step SAL-PL-61a of the plan in docs/salon/plans/SAL-PL-61-compression-note-and-brief-rule.md. The step's line, as the user approved it: **Test the order of compression and result.** Find whether the event `AgentSessionCompressed` is always read by `src/Salon.Engine/Driver.cs` before the tool server answers the next call in `src/Salon.Engine/StepTools.cs` (`CallAsync`). Read both paths. Then read the recorded order and times of `SessionCompressed` and the next `ToolCallStarted` in the compressed attempts of the task logs, as evidence and not proof. Add a first-tier test, in `tests/Salon.Engine.Tests/`, that runs the fake provider with a compression followed at once by a tool call, and holds the order the code gives. State in the account which of "always before", "can be late" and "cannot tell from the code" holds, by what evidence, and how many logged compressions had a call recorded before them. The step changes tests and no source. Where the order cannot be held, the step says what a stand-in for the provider would need.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | failed: Step SAL-PL-61a.2 asks me to read the recorded order and times of SessionCompressed and the next ToolCallStarted in the real task logs, and to count the compressions that had a call recorded before them. I cannot read those logs. The events.jsonl files are gitignored, and docs/salon/tasks/ in the worktree holds only summary.md and outcome.md per task. I have no shell. read_log accepts only tasks the description cites, and this one cites none (SAL-TK-709 was refused). The summaries give compression counts per attempt but no order or times. The code reading and the first-tier test (CompressesThenCalls and A_compression_a_provider_yields_is_recorded_before_the_call_it_makes_at_once_after in tests/Salon.Engine.Tests/PromptAndScratchTests.cs) already exist from SAL-PL-61a.1, so there is nothing to add there. To go on, someone must read the data folder's events.jsonl files, for example through ExplainCommand or StepSelection, or the task description must cite the logs so read_log can read them. | 44749 |  |
| implement | 2 | claude-sonnet-5-5 | passed: I changed no source or tests, and I ticked SAL-PL-61a.2. That also completed step SAL-PL-61a, since every part of it is now ticked. For the order in the code, the answer is **"can be late"**. No late case appears in the logs.  **Log evidence.** I could not read the task logs myself, because `events.jsonl` is gitignored. The figures below came from a Claude Code session running beside salon, and no task checked them. They are from 2026-12-23 at about 11:02, over all `docs/salon/tasks/*/events.jsonl`, and the same figures are on board post 52. They cover all steps and builds, not only first implement attempts of reviewed tasks. - There were 309 `sessionCompressed` events in 242 tasks. Calls were matched by step and attempt, and times are when each event was recorded. - A `toolCallStarted` was recorded after the compression in 289 cases. The shortest gap was 1.16 s, the median 15.2 s, and 49 gaps were under 2 s. - A `toolCallStarted` was recorded before the compression in 191 cases. The nearest was 25.6 s earlier, the median 63.1 s, and only 2 were under 30 s. - Of the 309 logged compressions, none had a call recorded within 25 s before it. Nothing recorded looks like a compression read late.  **These are evidence, not proof.** The code can still be late, as SAL-TK-709 found for Claude Code: the compression arrives on the provider process's output, while `CallAsync` in `StepTools.cs` is reached through the tool server. Nothing orders the two. I did not re-read the two code paths in this attempt. I relied on SAL-TK-709's finding and on the existing test.  **First-tier test.** It already exists from SAL-PL-61a.1, so I added nothing. It is `A_compression_a_provider_yields_is_recorded_before_the_call_it_makes_at_once_after` in `tests/Salon.Engine.Tests/PromptAndScratchTests.cs`, and it uses the `CompressesThenCalls` fake provider. I did not run it in this attempt.  **Not done.** I did not check the figures against the logs. The fake provider yields the compression in order, so it holds the order the code gives when the compression arrives first. It cannot hold the late case. To hold that, a stand-in would need to deliver a tool call through the tool server before it emits the compression on its output. | 17635 | a4a9783b |
| check | 1 | driver | passed: build, test skipped: nothing it reads changed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - unverified: Log figures were taken from the outside session   The figures (309 compressions in 242 tasks, 289 calls after and 191 before, nearest earlier call 25.6 s) came from a Claude Code session outside salon, as the note of 2026-12-23 directed. The account says so and says no task checked them. I could not check them either, because events.jsonl is not in the worktree. The account's mention of 'board post 52' is also unchecked. - unverified: Neither path nor the a.1 test was re-read or re-run   The author relied on SAL-TK-709's reading of Driver.cs and StepTools.cs.CallAsync, and on the existing test A_compression_a_provider_yields_is_recorded_before_the_call_it_makes_at_once_after. Neither was changed here. The check skipped build and test because nothing they read changed. | 30968 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `684F351A3AC4913C`

## Checks

- check attempt 1: `build` skipped: nothing it reads changed
- check attempt 1: `test` skipped: nothing it reads changed

## Tool calls

- implement attempt 1: `search_files` 6, `read_file` 5, `list_files` 2, 1 refused
- implement attempt 2: `search_files` 2, `plan_step` 1
- review attempt 1: `read_file` 1

## Escalations

- implement: Cannot be done as asked: Step SAL-PL-61a.2 asks me to read the recorded order and times of SessionCompressed and the next ToolCallStarted in the real task logs, and to count the compressions that had a call recorded before them. I cannot read those logs. The events.jsonl files are gitignored, and docs/salon/tasks/ in the worktree holds only summary.md and outcome.md per task. I have no shell. read_log accepts only tasks the description cites, and this one cites none (SAL-TK-709 was refused). The summaries give compression counts per attempt but no order or times. The code reading and the first-tier test (CompressesThenCalls and A_compression_a_provider_yields_is_recorded_before_the_call_it_makes_at_once_after in tests/Salon.Engine.Tests/PromptAndScratchTests.cs) already exist from SAL-PL-61a.1, so there is nothing to add there. To go on, someone must read the data folder's events.jsonl files, for example through ExplainCommand or StepSelection, or the task description must cite the logs so read_log can read them.

## What the human did

- after implement escalated, had implement run again: You can't read the task logs, and you don't need to. A Claude Code session running beside salon on the same machine read them for you. Use its figures as the evidence for SAL-PL-61a.2. In your account, say they came from that session and that no task checked them.  The session's count, over all docs/salon/tasks/*/events.jsonl on 2026-12-23 at about 11:02: - 309 sessionCompressed events in 242 tasks. - Calls are matched by step and attempt. Times are when each event was recorded. - A toolCallStarted was recorded after the compression in 289 cases. Shortest gap 1.16 s, median 15.2 s, 49 under 2 s. - A toolCallStarted was recorded before the compression in 191 cases. Nearest 25.6 s earlier, median 63.1 s, only 2 under 30 s. - So no compression has a call recorded shortly before it, and nothing recorded looks like a compression read late. - The count covers all steps and builds, not only first implement attempts of reviewed tasks.  Your account must say: - These are evidence, not proof. The code can still be late, as SAL-TK-709 found for Claude Code: the compression arrives on the process's output while CallAsync is reached through the tool server, and nothing orders the two. - The answer for the step therefore stays "can be late" by the code, with no late case seen in the logs. - Of the 309 logged compressions, none had a call recorded within 25 s before it.  Change no source or tests. Tick SAL-PL-61a.2 in docs/salon/plans/SAL-PL-61-compression-note-and-brief-rule.md.

## Friction

- refused: implement attempt 1: `read_log` refused once: "The task's description does not cite SAL-TK-709, so its log is not given."
- stopped: implement attempt 1: escalated: "Cannot be done as asked: Step SAL-PL-61a.2 asks me to read the recorded order and times of SessionCompressed and the next ToolCallStarted in the real task logs, and to count the compressions that had a call recorded before them. I cannot read those logs. The events.jsonl files are gitignored, and docs/salon/tasks/ in the worktree holds only summary.md and outcome.md per task. I have no shell. read_log accepts only tasks the description cites, and this one cites none (SAL-TK-709 was refused). The summaries give compression counts per attempt but no order or times. The code reading and the first-tier test (CompressesThenCalls and A_compression_a_provider_yields_is_recorded_before_the_call_it_makes_at_once_after in tests/Salon.Engine.Tests/PromptAndScratchTests.cs) already exist from SAL-PL-61a.1, so there is nothing to add there. To go on, someone must read the data folder's events.jsonl files, for example through ExplainCommand or StepSelection, or the task description must cite the logs so read_log can read them."
- waited: implement attempt 1: the escalation stood 2 min until it was acted on
- waited: 7 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: Log figures were taken from the outside session   The figures (309 compressions in 242 tasks, 289 calls after and 191 before, nearest earlier call 25.6 s) came from a Claude Code session outside salon, as the note of 2026-12-23 directed. The account says so and says no task checked them. I could not check them either, because events.jsonl is not in the worktree. The account's mention of 'board post 52' is also unchecked. - unverified: Neither path nor the a.1 test was re-read or re-run   The author relied on SAL-TK-709's reading of Driver.cs and StepTools.cs.CallAsync, and on the existing test A_compression_a_provider_yields_is_recorded_before_the_call_it_makes_at_once_after. Neither was changed here. The check skipped build and test because nothing they read changed."
