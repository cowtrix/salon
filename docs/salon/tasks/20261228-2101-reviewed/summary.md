---
task: 20261228-2101-reviewed
address: SAL-TK-1101
workflow: reviewed
steps: SAL-PL-85k
stopped: reviewed
started: 2026-12-28T10:01:10Z
ended: 2026-12-28T10:43:38Z
branch: sal/tk-1101
base: 6a6742b83e70fd2dff93294945393c1068d9c2cd
tokens: 1028584
by-model: claude-opus-5-6=265641, claude-sonnet-5-6=497302
budget: 0
---

# Task 20261228-2101-reviewed

## Task

> An author that was sent back can already go on in its session (`authorSessions: kept`). This step adds the value `compressed`. The person chose the line: **150,000 tokens**, at or over which a session is compressed. Make it a constant in `StepSessions.cs`, not a setting. `trial` stays refused; a later step adds it.
>
> **Start here**
> - `src/Salon.Core/StepSessions.cs`, `AuthorSession` and `Decide`: the choice to compress belongs beside them. `SalonConfig.KeepsAuthorSessions` is true only for `kept`, and `SalonJson.cs` refuses every value but `fresh` and `kept`.
> - `src/Salon.Core/TaskState.cs`: `StepStarted` replaces the step's `AuthorSession`, so what the attempt before left must be read before it is appended, as `Driver.RunStepAsync` does with `before`. `Counting` shows how `KeptFor` is kept on the session. `SessionSizes` keeps an older size where the last attempt reported none, so do not decide by it: keep the last attempt's size, and the session's totals, on `AuthorSession`.
> - `src/Salon.Engine/Driver.cs`: `RunStepAsync`; `RunOnProviderAsync` (events to log, `differing`); `RunningAsync` (lost session); `Prompted`, which passes `compressed: false` to `PromptBuilder.BuildContinued`, which already knows what to give a compressed author; `DueBack` (salon's own send-back); `RemoveSessionAsync`.
> - `src/Salon.Providers.Abstractions/IAgentProvider.cs`, `ISessionCompressor`: nothing implements it, so its shape is free.
> - `src/Salon.Providers.ClaudeCode/`: `ClaudeCommand.Arguments`, `ClaudeCodeProvider.RunAsync`, and `ClaudeStream` (`compact_boundary`; `result`, which reads only the model names from `modelUsage`; `Finish`).
> - `src/Salon.Providers.Fake/FakeProvider.cs`: `KeepAsync` and `RunStepAsync`.
> - `src/Salon.Core/StepSelection.cs`, `AttemptOf`: maps each event to its attempt, so the new one needs an entry. `StartRecord.Of` below it takes usage or a compression as a sign that the start's request reached the model: a compression alone must not make an author's run that never started look delivered.
>
> **Settled**
> - Compress only where the author is to go on and was sent back. An author that goes on after an answered question or a time-out is not compressed, and neither is a session of unknown size.
> - The compression runs after `StepStarted`, in the step's folder, before the prompt is built, with a time limit of its own. It is part of the attempt.
> - It is done where the run printed the boundary line of a requested compression (trigger `manual`), even if the run then ended badly: the summary is then in the session, so the author gets the whole prompt. Otherwise the failure is recorded and the author gets the ordinary continued prompt. A hang, an exception, the provider's limit and a lost session are failures of this kind. The author's own run then meets the limit or the loss, which the driver already handles. A cancelled or interrupted driver is not a failed compression.
> - The closing `AgentFinished` of a compression is not the step's.
> - The totals are summed over every model in `modelUsage`: input, cache written, cache read and output, each kept apart. The compression's usage is the difference in each, with all writes as five-minute ones and no `KeptFor` or `SessionTokens`. Its report carries the totals after it, as the next compression needs those of the run directly before: where that run gave none, they are unknown, and older ones are not used. Where they are unknown, never report the session's totals as the call's. A failed call's tokens count too.
> - `/compact` and the words go in on standard input as one line: only that form was probed. Keep the model, effort, `--resume`, `--restricted` and `--strict-mcp-config` of the author's run, and leave out `--autocompact`. Give it the author's tool endpoint, so that the cached start of the session has the best chance to match. No run has shown that it does match: say so in your account.
> - `sessionCompressed` is marked passable, which holds only while no fold of `TaskState` acts on it (`docs/salon/manual/installing.md`, on the mark). So the driver acts on what the call gave, and `TaskState` does not fold that event. Do not mark the new failure event passable.
> - Mark salon's own send-back with a field on `GateSentBack` that `DueBack` sets and that is left out of the log when false. Old logs read as before.
> - Of the changed files, leave out only this task's own folder, `docs/salon/tasks/<task id>/`.
>
> **Tests**
> - `CompressedSessionTests.cs` is new. Copy the workflow, `Provider`, `Wrote`, `Authored`, `Starts` and the use of `FakeScript.Sessions` from `AuthorSessionTests.cs`. The fake needs a scripted compression that works, is refused, or throws, and session totals.
> - `StepSessionsTests.cs` has `State`, `Started`, `Finished` and `Decide` for the rules. `RecordedReplyTests.cs` (`A_reply_code_cannot_write_sends_the_work_back_…`) and `QuestionAnswerTests.cs` (`A_further_reply_at_the_gate_…`) show salon's own send-back.
> - Adapter: in `StreamAndCommandTests.cs`, the compaction tests and the `Usage` and `Call` helpers. `Fixtures/compaction.jsonl` has recorded `compact_metadata` with `post_tokens`, and its last line a `modelUsage` with the names of its counts. `SessionMode` in `tests/StubClaude/Program.cs` can stand in for `/compact`: refused when `--disable-slash-commands` is given, as the real one is, with the text "/compact isn't available in this environment." and exit code 0.
> - `OlderTaskTests.cs` in `tests/Salon.Engine.Tests` holds one log line for each kind of event: add the new one.
>
> **Manual**
> - `architecture.md`: "A compressed session" ends by saying that of these figures only the time a session is kept is acted on, and "What a step is given" says what an author that goes on is not given. Both must stay true.
> - `providers.md`: the duty goes under "The duties of a step", beside the paragraphs on `StepRequest.Session` and `ISessionRemover`.
>
> Quote `keep-on-compression.md` whole in your last message: the person reads it there at a gate.
>
> The step's line, as the user approved it: **Compress a large session first.** With `authorSessions` set to `compressed`, an author that was sent back with a session at or over the line that SAL-PL-85f chose has the session compressed before the attempt, with words from a template `src/Salon.Core/Texts/keep-on-compression.md` that ask to keep decisions and their reasons, what was tried and failed, the files that matter and the open findings, and no contents of files. SAL-PL-85a found that `/compact` followed by words works in a headless run only without `--disable-slash-commands`. So `ISessionCompressor.CompressAsync` takes those words and what else the run needs, and gives the run's events, and the Claude Code and fake adapters implement it. The Claude Code adapter resumes the session with `/compact` and the words, and leaves `--disable-slash-commands` out of that run alone. A compression counts as done only where the run prints a `compact_boundary` line, since a refused `/compact` ends with exit code 0 and no error. `AgentSessionCompressed` and `SessionCompressed` gain the size after, from `post_tokens`, as the last exchange may be kept whole whatever the words say. The call's tokens are counted on the task. The `usage` of its result line is all zeros, so they are the difference between that line's `modelUsage`, which adds up over the session, and the totals of the session's run before, which `UsageReported` records from this step on. Where the totals before are not known, the call's usage is marked as a lower bound (`AtLeast`). The compression writes its own cache for five minutes, which is priced as such and is not taken as the time the session's cache is kept. A compression that fails is recorded by a new event in `src/Salon.Core/Events.cs`, with the step, the attempt and the reason, and the author goes on uncompressed. Tests catch a small session compressed, a refused `/compact` taken as done, a failure that stops the step, a call whose tokens are not counted or are counted with the session's earlier ones, and another run given slash commands. The section "An author that goes on" in `architecture.md` gains the value `compressed`, the line and what happens when a compression fails, and the sentence under "Providers" that says Claude Code runs with its slash commands off names this one exception. The paragraph of `workflows.md` that begins "An author run again" gains that a compressed author is given its own result again. `providers.md` says what an adapter must do for `CompressAsync`. The step also mends two things SAL-PL-85j left. A `GateSentBack` that salon makes by itself because a person's reply is not yet in the plan does not count as a send-back when `StepSessions.cs` decides whether an author is stuck, as an answered question keeps the session. The files an author that goes on is told have changed leave out the task's own records under `docs/salon/tasks/`, which salon commits. Tests catch both, and also a session left with the provider that made it after the step moved to another, and a removal that throws and fails the task.
>
> This is step SAL-PL-85k of the plan in docs/salon/plans/SAL-PL-85-persistent-implementers.md.
>
> The choices this step waits on, each with the person's answer:
>
> - SAL-PL-85f: **Compression line.** From what session size is a sent-back author's session compressed before it goes on? The figures of SAL-PL-85e give the share of sent-back sessions at or over each size offered.
>   Answer: option d, "150,000 tokens"
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: SAL-PL-85k is built and ticked in the plan. With `authorSessions: compressed`, an author sent back with a session of 150,000 tokens or more has it compressed before the attempt. If that fails, salon records `SessionCompressionFailed` and the author goes on uncompressed.  The two SAL-PL-85j mends are in: - Salon's own send-back no longer marks the author as sent back, so it counts neither towards "stuck" nor towards compression. - The changed-files list leaves out the task's own records folder. I checked that the new test fails without this filter.  The other two cases, a session made by another provider and a removal that throws, already worked, so they only gained tests. `architecture.md`, `providers.md` and `workflows.md` are updated.  The build passed, and so did the test classes I selected, including the adapter's compression tests. I did not run the whole suite; the check step runs its filtered set.  **`src/Salon.Core/Texts/keep-on-compression.md`, whole:**  ``` In the summary, keep each decision you made and the reason for the decision. Keep what you tried and what failed, with the reason for each failure. Keep the paths of the files that matter to the task. Keep each review finding and each check failure that is still open. Leave out the contents of files. You can read a file again. ```  **Choices I made that you might change:** - The compression has a time limit of 10 minutes. - If the session totals are unknown, or their difference comes out negative, the usage is recorded as the run reported it and marked `AtLeast`. - A failed compression that reports no usage records none.  **Files changed that the plan does not list:**  \| File \| Why \| \|---\|---\| \| `src/Salon.Core/StepSelection.cs` \| Places the new event in its attempt, and stops a compression alone from making a run that never started look delivered \| \| `src/Salon.Core/SalonConfig.cs` \| Adds the `compressed` value \| \| `tests/Salon.Engine.Tests/OlderTaskTests.cs` \| Adds a log line for the new event \| \| `tests/Salon.Engine.Tests/QuestionAnswerTests.cs` \| Checks that salon's own send-back is marked \|  **Not verified:** - **Real Claude Code:** no real run has shown a requested compression working, or that `modelUsage` totals add up across resumed runs. The token count depends on that. - **Cache match:** no run has shown that the compression run's cached session start matches the author run's.  My report says how to check both in a real run. It also raises a follow-up: friction and the measures now count salon's requested compressions along with automatic ones. | 412260 | 1203209c |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: SessionTotals makes the Claude Code adapter reference Core   `ProviderTests.The_adapter_references_only_the_provider_contract` (tests/Salon.Providers.ClaudeCode.Tests/ProviderTests.cs:211) now fails, twice out of two runs: expected `[Salon.Providers.Abstractions]`, actual `[Salon.Providers.Abstractions, Salon.Core]`. `ClaudeStream.Totals` constructs `Salon.Core.SessionTotals`. Before this change the adapter used only the constant `Rights.SearchKeyVariable` from Core, which the compiler inlines, so its assembly held no reference to Core. The class is in the `process` tier, so the `check` step did not run it. The new compression test is in the same class.      Mend it in the code, not by loosening the test. For example, declare the totals that `AgentUsage` carries as a record in `Salon.Providers.Abstractions`, and have the driver turn them into Core's `SessionTotals` where it writes `UsageReported` and in `CompressionUsage`. Then run `ProviderTests` with `everyTier` true. - to fix: A compression that is cut off leaves no usage record   `Driver.CompressAsync` appends `UsageReported` only `if (used is not null \|\| done)`. A `/compact` run stopped at ten minutes, or one that dies before its result line, has no `result` and prints no assistant call. `ClaudeStream.Finish` then gives no `AgentUsage`, and with no boundary line `done` is false. Nothing is recorded, so the task's tokens look exact although the call may have used many. The brief says a failed call's tokens count too, and that a call whose use is not known is marked `AtLeast`. The new text in architecture.md says the same: "Where either figure is unknown, salon records what the run itself reported and marks the usage as a lower bound". That is not true of this case.      Record the `AtLeast` usage for a failed compression that reported none too, as is already done where the boundary line came first. Assert it in the thrown row of `A_compression_that_compresses_nothing_is_recorded_and_the_author_goes_on_uncompressed`. - to fix: The heldTo doc comment now sits on CompressionTime   src/Salon.Engine/Driver.cs, about line 3692: the new members were put between `/// <param name="heldTo">Where the attempt goes on in its session, …` and the method it describes, `RunOnProviderAsync`. The param line now heads the summary of the field `CompressionTime`, and `RunOnProviderAsync` has lost its comment. Move the line back above `RunOnProviderAsync`. Its new parameter `compressing` can be described there: the session as the attempt before left it, where it is to be compressed first; otherwise null. - unverified: No real run shows the token difference or a cache match   The compression's tokens are the difference between the `modelUsage` of two separate runs of one session. The tests use hand-written totals and a stub, so they do not show that the real `modelUsage` adds up across `--resume`, nor that the compression run reads the cached start of the author's session.      To check: with `authorSessions` set to `compressed`, let a task's author reach 150,000 tokens and send it back once. In the task's log expect, for attempt 2, a `sessionCompressed` with trigger `requested` and a `tokensAfter`, then a `usageReported` with `compression` true and no `atLeast`. Each count in its `totals` should be no smaller than in the `usageReported` of attempt 1. An `atLeast` there means the totals went down or were missing. A `cachedInputTokens` near the session's size means the cache matched. - follow-up: No test holds the delivery rule for a compression alone   `StartRecord.Of` in src/Salon.Core/StepSelection.cs now ignores a requested `SessionCompressed` and a `UsageReported` with `Compression` true. By reading, that is right. No test fails if either condition is taken out, though the brief settled the behaviour. One row in `StepSelectionTests` would hold it: a start followed only by those two events has `Delivery.Unknown`. - follow-up: Friction counts salon's own compressions   `Friction.Compressed` reports an attempt with two or more `SessionCompressed` events, whatever their trigger. An attempt that salon compressed on purpose and that the provider then compressed once by itself is now reported as friction. The count in a task's summary and in `task_status` does not tell the two apart either. Decide this before the trial arms of SAL-PL-85m are compared. | 343154 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: SAL-PL-85k is built and ticked in the plan. With `authorSessions: compressed`, an author sent back with a session of 150,000 tokens or more has it compressed before the attempt. If that fails, salon records `SessionCompressionFailed` and the author goes on uncompressed.  The two SAL-PL-85j mends are in: - Salon's own send-back no longer counts towards "stuck" or towards compression. - The list of changed files leaves out the task's own records folder.  The other two cases, a session made by another provider and a removal that throws, already worked, so they only gained tests. `architecture.md`, `providers.md` and `workflows.md` are updated.  **Mended after the review:** - **Adapter reference:** the Claude Code adapter no longer references `Salon.Core`. The totals are now `AgentSessionTotals` in `Salon.Providers.Abstractions`, and the driver turns them into Core's `SessionTotals`. - **Cut-off compression:** a usage record is now written for every compression attempt. Where the run gave no figures, it is marked `AtLeast`. - **Doc comment:** the `heldTo` line is back on `RunOnProviderAsync`, with a line for `compressing`. - **Delivery test:** a new test checks that a compression alone does not show a run's request reached the model.  One effect of the second mend: a compression that fails before it starts, for example because the program cannot be launched, also marks the task's tokens as "at least".  The build passed, and so did the test classes I selected with every tier included, `ProviderTests` among them. I did not run the whole suite; the check step runs its filtered set.  **`src/Salon.Core/Texts/keep-on-compression.md`, whole:**  ``` In the summary, keep each decision you made and the reason for the decision. Keep what you tried and what failed, with the reason for each failure. Keep the paths of the files that matter to the task. Keep each review finding and each check failure that is still open. Leave out the contents of files. You can read a file again. ```  **Choices I made that you might change:** - A compression has a time limit of 10 minutes. - If the session totals are unknown, or their difference comes out negative, the usage is recorded as the run reported it and marked `AtLeast`.  **Files changed that the plan does not list:**  \| File \| Why \| \|---\|---\| \| `src/Salon.Core/StepSelection.cs` \| Places the new event in its attempt, and applies the delivery rule above \| \| `src/Salon.Core/SalonConfig.cs` \| Adds the `compressed` value \| \| `tests/Salon.Core.Tests/StepSelectionTests.cs` \| Holds the delivery test \| \| `tests/Salon.Engine.Tests/OlderTaskTests.cs` \| Adds a log line for the new event \| \| `tests/Salon.Engine.Tests/QuestionAnswerTests.cs` \| Checks that salon's own send-back is marked \|  **Not verified:** - **Real Claude Code:** no real run has shown a requested compression working through salon, or that `modelUsage` totals add up across resumed runs. The token count depends on that. - **Cache match:** no run has shown that the compression run reads the cached start of the author's session.  My report says how to check both in a real run. It also has one follow-up: friction and the measures now count salon's requested compressions along with automatic ones. | 85042 | b74eab55 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: No real run shows the token difference or a cache match   The compression's tokens are the difference between the `modelUsage` of two separate runs of one session. The tests use hand-written totals and a stub, so they do not show that the real `modelUsage` adds up across `--resume`, that `/compact` works with the exact flags salon now gives, or that the compression run reads the cached start of the author's session.      To check: with `authorSessions` set to `compressed`, let a task's author reach 150,000 tokens and send it back once. In the task's log expect, for attempt 2, a `sessionCompressed` with trigger `requested` and a `tokensAfter`, then a `usageReported` with `compression` true and no `atLeast`. Each count in its `totals` should be no smaller than in the `usageReported` of attempt 1. An `atLeast` there means the totals went down or were missing. A `cachedInputTokens` near the session's size means the cache matched. - follow-up: Friction and measures count salon's own compressions   `Friction.Compressed` (src/Salon.Core/Friction.cs, about line 474), `CompressionMeasure` (line 263) and the summary's "Session compressions" (src/Salon.Engine/SummaryWriter.cs:88) read every `SessionCompressed`, whatever its trigger. An attempt that salon compressed on purpose, and that the provider then compressed once by itself, is reported as friction. Decide how the two are told apart before SAL-PL-85m compares its arms. - follow-up: Two `using Salon.Core;` lines are left over   This task added `using Salon.Core;` at src/Salon.Providers.Abstractions/IAgentProvider.cs:1 and src/Salon.Providers.Fake/FakeProvider.cs:3 for `SessionTotals`. The totals there are now `AgentSessionTotals` in `Salon.Providers`, and I found no other use of a Core type that the change added to either file. Both lines can go. The build does not warn of them. | 188128 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,549 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 12,550 tests passed

## Tool calls

- implement attempt 1: `read_file` 61, `search_files` 52, `list_files` 2, `build` 4, `test` 7, `report` 1, `plan_step` 1, 9 refused
- review attempt 1: `read_file` 27, `search_files` 20, `test` 2
- implement attempt 2: `search_files` 12, `read_file` 12, `build` 1, `test` 2
- review attempt 2: `read_file` 15, `build` 1, `test` 1, `search_files` 5

## Session compressions

- implement attempt 1: 2

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused 3 times: "line and lines do not go with count. Choose part (optionally whole), line with lines, or after or offset with count."
- refused: implement attempt 1: `edit_file` refused 6 times: "Give text that occurs exactly once in this file."
- repeated: implement attempt 1: `edit_file` refused or broken off 4 times for the same selection: "src/Salon.Core/TaskState.cs"
- compressed: implement attempt 1: session compressed 2 times; tokens before each: 165670, 168841
- waited: 6 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- unverified: No real run shows the token difference or a cache match   The compression's tokens are the difference between the `modelUsage` of two separate runs of one session. The tests use hand-written totals and a stub, so they do not show that the real `modelUsage` adds up across `--resume`, that `/compact` works with the exact flags salon now gives, or that the compression run reads the cached start of the author's session.      To check: with `authorSessions` set to `compressed`, let a task's author reach 150,000 tokens and send it back once. In the task's log expect, for attempt 2, a `sessionCompressed` with trigger `requested` and a `tokensAfter`, then a `usageReported` with `compression` true and no `atLeast`. Each count in its `totals` should be no smaller than in the `usageReported` of attempt 1. An `atLeast` there means the totals went down or were missing. A `cachedInputTokens` near the session's size means the cache matched. - follow-up: Friction and measures count salon's own compressions   `Friction.Compressed` (src/Salon.Core/Friction.cs, about line 474), `CompressionMeasure` (line 263) and the summary's "Session compressions" (src/Salon.Engine/SummaryWriter.cs:88) read every `SessionCompressed`, whatever its trigger. An attempt that salon compressed on purpose, and that the provider then compressed once by itself, is reported as friction. Decide how the two are told apart before SAL-PL-85m compares its arms. - follow-up: Two `using Salon.Core;` lines are left over   This task added `using Salon.Core;` at src/Salon.Providers.Abstractions/IAgentProvider.cs:1 and src/Salon.Providers.Fake/FakeProvider.cs:3 for `SessionTotals`. The totals there are now `AgentSessionTotals` in `Salon.Providers`, and I found no other use of a Core type that the change added to either file. Both lines can go. The build does not warn of them."

## Files reported changed

- `docs/salon/manual/architecture.md`
- `docs/salon/manual/providers.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/SalonConfig.cs`
- `src/Salon.Core/SalonJson.cs`
- `src/Salon.Core/StepSelection.cs`
- `src/Salon.Core/StepSessions.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/Texts/keep-on-compression.md`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Providers.Abstractions/IAgentProvider.cs`
- `src/Salon.Providers.ClaudeCode/ClaudeCodeProvider.cs`
- `src/Salon.Providers.ClaudeCode/ClaudeCommand.cs`
- `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`
- `src/Salon.Providers.Fake/FakeProvider.cs`
- `tests/Salon.Core.Tests/StepSelectionTests.cs`
- `tests/Salon.Core.Tests/StepSessionsTests.cs`
- `tests/Salon.Engine.Tests/AuthorSessionTests.cs`
- `tests/Salon.Engine.Tests/CompressedSessionTests.cs`
- `tests/Salon.Engine.Tests/OlderTaskTests.cs`
- `tests/Salon.Engine.Tests/QuestionAnswerTests.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/ProviderTests.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/StreamAndCommandTests.cs`
- `tests/StubClaude/Program.cs`
