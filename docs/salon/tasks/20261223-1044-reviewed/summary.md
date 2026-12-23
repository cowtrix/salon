---
task: 20261223-1044-reviewed
address: SAL-TK-709
workflow: reviewed
steps: SAL-PL-61a
stopped: reviewed
started: 2026-12-22T23:44:48Z
ended: 2026-12-22T23:57:16Z
branch: sal/tk-709
base: afe7567b070553f62b34d6b7e2f003507d0ec10a
tokens: 204246
by-model: claude-opus-5-5=50915, claude-sonnet-5-5=102416
budget: 0
---

# Task 20261223-1044-reviewed

## Task

> Find out whether salon always records a session compression before the tool server answers the agent's next tool call. Record the answer in a test and in your account. Do not change any source: this step changes only `tests/`.
>
> Where to start (from `sal/pl-61` as it stands):
> - `src/Salon.Engine/Driver.cs`, around line 3289: the `await foreach` over `provider.RunStepAsync(request, ...)`. The `case AgentSessionCompressed` branch (about 3309) appends `SessionCompressed`. This is the path that reads the event.
> - `src/Salon.Engine/StepTools.cs`, `CallAsync` (line 278): the path that answers a tool call. Work out which thread or channel calls it for a real provider (through the tool server) and for the fake provider (called directly). Check whether anything orders it against the Driver's loop.
> - `src/Salon.Providers.ClaudeCode/ClaudeStream.cs` (about line 79): where `compact_boundary` becomes `AgentSessionCompressed`. The event comes from the process's output stream, and tool calls reach salon's tool server on another channel. Say whether anything makes the stream line arrive before the next call does.
> - `src/Salon.Providers.Fake/FakeProvider.cs`, `RunStepAsync` (about 211–233): the fake runs all of an attempt's `ToolCalls` first and yields `Compressions` only afterwards, so as written it cannot script a compression followed by a call. You may not change it. Put a small stand-in `IAgentProvider` in the test project instead. The stand-in yields `AgentSessionCompressed` and then at once calls `request.Tools.CallAsync(...)`. Model it on the fake's own loop. That stand-in is the "fake provider" run the step's line asks for. If you find a way to do it with `FakeProvider` unchanged, use that.
> - Test to copy: `tests/Salon.Engine.Tests/PromptAndScratchTests.cs`, `A_compressed_session_is_recorded_and_counted_in_the_summary` (about line 473). It uses `SimulatedTestRepo`, runs a compressed attempt and reads `repo.Events(task.TaskId)`. Your test asserts the order of `SessionCompressed` and the following `ToolCallStarted` in the log, whatever order the code actually gives, and its name says which order that is.
> - Log evidence: read the repository's task archive the way `src/Salon.Cli/ExplainCommand.cs` and `src/Salon.Core/StepSelection.cs` do. In each attempt that has a `SessionCompressed`, compare its position and time with the `ToolCallStarted` events next to it. Count the logged compressions, and how many had a tool call recorded shortly before them, which suggests the call may have been answered before the event was read. Treat this as evidence, not proof. Read only; write nothing to the archive.
>
> Settled, do not reopen: salon will not hold back a tool result. The later note goes on the first result sent after the event has been read. `compressAt` is not changed.
>
> Done when: `dotnet build` passes and the first tier passes with the new test in `tests/Salon.Engine.Tests/`. The account must:
> - state one of "always before", "can be late" or "cannot tell from the code", with the code paths that show it
> - give the number of logged compressions examined and how many had a call recorded before them
> - if a test cannot hold the order, say what a stand-in provider would need for it to.
>
> The step's line, as the user approved it: **Test the order of compression and result.** Find whether the event `AgentSessionCompressed` is always read by `src/Salon.Engine/Driver.cs` before the tool server answers the next call in `src/Salon.Engine/StepTools.cs` (`CallAsync`). Read both paths. Then read the recorded order and times of `SessionCompressed` and the next `ToolCallStarted` in the compressed attempts of the task logs, as evidence and not proof. Add a first-tier test, in `tests/Salon.Engine.Tests/`, that runs the fake provider with a compression followed at once by a tool call, and holds the order the code gives. State in the account which of "always before", "can be late" and "cannot tell from the code" holds, by what evidence, and how many logged compressions had a call recorded before them. The step changes tests and no source. Where the order cannot be held, the step says what a stand-in for the provider would need.
>
> This is step SAL-PL-61a of the plan in docs/salon/plans/SAL-PL-61-compression-note-and-brief-rule.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I added a first-tier test and it passes, but I did not do the log-evidence part of the step. The answer is "can be late" for a real provider, and "always before" only for a provider that calls the tool server directly.  **Test.** In `tests/Salon.Engine.Tests/PromptAndScratchTests.cs` I added a stand-in provider, `CompressesThenCalls`. It yields `AgentSessionCompressed`, at once calls `request.Tools.CallAsync(delete_files, ...)`, then delegates to `FakeProvider`. The test is `A_compression_a_provider_yields_is_recorded_before_the_call_it_makes_at_once_after`. It asserts that `SessionCompressed` comes before `ToolCallStarted` in the task log. I changed no source. I ran only `PromptAndScratchTests` (21 passed), not the whole first tier or a separate build.  `FakeProvider` cannot script this on its own. `RunStepAsync` (`FakeProvider.cs` around lines 211–233) runs all `ToolCalls` first and yields `Compressions` afterwards, so the stand-in is needed.  **Code paths.** - **In-process provider:** `Driver.cs` around line 3289 loops with `await foreach` over `provider.RunStepAsync`. It appends `SessionCompressed` before the enumerator is resumed. A provider that calls `CallAsync` straight after yielding therefore cannot get a call logged first. - **ClaudeCode:** `ClaudeStream.cs` around line 79 makes `AgentSessionCompressed` from the process's output stream. Tool calls arrive on salon's tool server, on another channel. `StepTools.CallAsync` (line 278) takes only its own `_turn` semaphore, which orders it against other tool calls, not against the Driver's loop. Nothing orders the stream line against the next call, so a result can be sent before the event is read.  **Log evidence.** I examined 0 logged compressions, so I cannot say how many had a call recorded before them. `docs/salon/tasks/` in the worktree holds only `summary.md` and `outcome.md` per task, with no event logs, and I have no shell to read the archive elsewhere. The summaries give per-attempt compression counts only (about 40 attempts, mostly 1, a few 2–3), with no order or times. The step needs a read of the real archive, for example through `ExplainCommand` or `StepSelection`, by someone who can run it.  **What a test would need to hold the order for the real provider.** A stand-in would need two channels: an output stream whose line can be delayed, and a tool endpoint answered independently. It would need to hold the stream line back and fire the call first. The in-process fake cannot do that.  I ticked `SAL-PL-61a` as asked, although the log-evidence part is not done. The plan owner may want to reopen it. I added no packages or project references. | 76890 | 1e3394a6 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: SAL-PL-61a ticked though the log evidence is not done   The diff ticks `[x] [[a]]` in docs/salon/plans/SAL-PL-61-compression-note-and-brief-rule.md. But the step asks for the recorded order and times of `SessionCompressed` and the next `ToolCallStarted` in the logged compressed attempts, and for the count of compressions that had a call recorded before them. The account says it examined 0. The reason holds: docs/salon/.gitignore keeps only summary.md and outcome.md of each task, so the worktree has no events.jsonl. Still, a step built in part may not be ticked. Use `plan_step` to split SAL-PL-61a. One part covers what was built: reading the two paths, the answer "can be late" for a real provider, and the first-tier test, ticked. The other part reads the events.jsonl files of the real archive and counts compressions with a call recorded shortly before them, left unticked (probably human, or for a step that can read the data folder). Between them the parts must say what the step said and nothing more. Or leave the step unticked. - unverified: No logged compression was examined   Neither the author nor this review could read the task event logs. events.jsonl is gitignored and is not in the worktree. read_log is refused for SAL-TK-709. So nothing confirms or refutes "can be late" from evidence. The verdict rests on the code alone: ClaudeStream yields `compact_boundary` from the process's stdout, and the MCP tool server calls `StepTools.CallAsync`. `CallAsync` waits only on its own `_turn` semaphore, which orders calls against each other and not against the Driver's `await foreach` (Driver.cs ~3289). I checked both and agree with that reading. | 62898 |  |
| implement | 2 | claude-sonnet-5-5 | passed: **Answer: "can be late" for a real provider. "Always before" holds only for a provider that calls the tool server in-process.** This rests on the code alone, because I could not read the logs.  **Code paths** - **In-process provider:** `Driver.cs` (about line 3289) loops with `await foreach` over `provider.RunStepAsync`. The `case AgentSessionCompressed` branch appends `SessionCompressed` before the enumerator is resumed. A provider that calls `request.Tools.CallAsync` straight after yielding cannot get its call logged first. - **Claude Code:**   - `ClaudeStream.cs` (about line 79) turns `compact_boundary` into `AgentSessionCompressed`. It reads this from the process's output stream.   - Tool calls reach salon's tool server on another channel and run `StepTools.CallAsync` (line 278). That method waits only on its own `_turn` semaphore, which orders calls against each other and not against the Driver's loop.   - Nothing orders the stream line against the next call, so a result can be sent before the event is read.   - I did not run a real provider, so this is a reading of the code, not an observed late event.  **Test.** `PromptAndScratchTests.cs` now has a stand-in provider, `CompressesThenCalls`. It yields `AgentSessionCompressed`, at once calls `request.Tools.CallAsync(delete_files, ...)`, then delegates to `FakeProvider`. The new test is `A_compression_a_provider_yields_is_recorded_before_the_call_it_makes_at_once_after`. It asserts that `SessionCompressed` comes before `ToolCallStarted` in the task log. - **Why a stand-in:** `FakeProvider` cannot script this itself. It runs all `ToolCalls` first and yields `Compressions` afterwards. - **Not run this attempt:** I did not run the build or the test suite. In attempt 1 I ran only `PromptAndScratchTests` (21 passed), so the full first tier is left to the workflow's checks. - **No source change:** I changed only the test file, and added no packages or project references.  **Log evidence: 0 logged compressions examined, so 0 had a call recorded before them.** The `events.jsonl` files are gitignored and not in the worktree. `read_log` is refused for this task, and I have no shell to read the archive elsewhere. The task summaries give per-attempt compression counts only, with no order or times.  **What would hold the real-provider order:** a stand-in with two channels. One is an output stream whose line can be delayed, and the other is a tool endpoint answered on its own. The stand-in would hold the stream line back and fire the call first. The in-process fake cannot do this.  **Plan.** This attempt's review found step `SAL-PL-61a` ticked although the log evidence was not done. I unticked it and split it: - `SAL-PL-61a.1` is ticked: the code reading, the answer and the test. - `SAL-PL-61a.2` is left open: reading the real archive for the order and times, and counting compressions with a call recorded before them. Someone who can read the data folder, for example through `ExplainCommand` or `StepSelection`, needs to do it. | 25526 | 78236623 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - unverified: No logged compression was examined   events.jsonl is gitignored and not in the worktree, so neither the author nor this review could read the order or times of SessionCompressed against ToolCallStarted. The answer "can be late" for Claude Code rests on the code alone. I agree with that reading: ClaudeStream reads compact_boundary from the process's stdout, and the MCP tool server calls StepTools.CallAsync. CallAsync waits only on its own _turn semaphore, and nothing orders it against the Driver's await foreach. This open work is now SAL-PL-61a.2, left unticked. - follow-up: SAL-PL-61b waits on the unticked SAL-PL-61a.2   SAL-PL-61b is marked {after a}, and a stays open until someone who can read the data folder does a.2. The plan's owner should decide whether b must wait for that log evidence or may start after a.1. | 38932 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `684F351A3AC4913C`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,738 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 9,738 tests passed

## Tool calls

- implement attempt 1: `read_file` 9, `search_files` 8, `list_files` 1, `test` 2, `plan_step` 1, 3 refused
- review attempt 1: `read_file` 3, `list_files` 1, `search_files` 2, 1 refused
- implement attempt 2: `search_files` 1, `plan_step` 2
- review attempt 2: `read_file` 1, `test` 1, `search_files` 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `read_log` refused once: "The task's description does not cite SAL-TK-709, so its log is not given."
- review finding: review attempt 2: passed with findings: "- unverified: No logged compression was examined   events.jsonl is gitignored and not in the worktree, so neither the author nor this review could read the order or times of SessionCompressed against ToolCallStarted. The answer "can be late" for Claude Code rests on the code alone. I agree with that reading: ClaudeStream reads compact_boundary from the process's stdout, and the MCP tool server calls StepTools.CallAsync. CallAsync waits only on its own _turn semaphore, and nothing orders it against the Driver's await foreach. This open work is now SAL-PL-61a.2, left unticked. - follow-up: SAL-PL-61b waits on the unticked SAL-PL-61a.2   SAL-PL-61b is marked {after a}, and a stays open until someone who can read the data folder does a.2. The plan's owner should decide whether b must wait for that log evidence or may start after a.1."

## Files reported changed

- `tests/Salon.Engine.Tests/PromptAndScratchTests.cs`
