---
task: 20261225-1747-reviewed
address: SAL-TK-886
workflow: reviewed
steps: SAL-PL-85b
stopped: reviewed
started: 2026-12-25T06:47:15Z
ended: 2026-12-25T06:58:16Z
branch: sal/tk-886
base: 05a7d5588c29a7f3e4702c7976d19558fb63b8e7
tokens: 319617
by-model: claude-opus-5-6=81121, claude-sonnet-5-6=157375
budget: 0
---

# Task 20261225-1747-reviewed

## Task

> Later steps of the plan read these figures to price cache writes, to tell whether an author's session has expired and to choose from what size a session is compressed. This step only records them. It changes no budget, prompt or behaviour.
>
> Start here:
> - `src/Salon.Engine/Driver.cs`, `RunOnProviderAsync`, `case AgentUsage usage`: builds `UsageReported` and drops the session's size, `KeptFor` and `FirstCallFresh`. `ConversationHost.cs` does the same job for `TurnUsage` and passes them on; copy its shape. Conversations need no change here.
> - `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`: `Finish` makes `AgentUsage` in two ways, from the result's `usage` and, with no result, from `_calls`. Both need the two write counts. `_calls` keeps one `Written` figure for each call. `WrittenFor` already reads `ephemeral_5m_input_tokens` and `ephemeral_1h_input_tokens` of `cache_creation`; the result's `usage` holds the same object (see `tests/Salon.Providers.ClaudeCode.Tests/Fixtures/edit.jsonl`).
> - `src/Salon.Core/Events.cs`, `UsageReported`; and `TurnUsage` in `src/Salon.Core/Conversation.cs`, for how the like fields are declared and described.
> - `src/Salon.Core/TaskState.cs`, `Counting(UsageReported)`: where a report is applied.
> - `src/Salon.Providers.Fake/FakeProvider.cs`: `FakeReply` has `SessionTokens`, `KeptFor` and `FirstCallFresh`, and `FakeAttempt` has none. `RunStepAsync` sends usage only where input or output is above zero; `RunTurnAsync` shows the wider condition.
>
> Settled:
> - The write counts cover the same calls as `InputTokens`, a subagent's among them, as they price what was spent. `KeptFor` and `FirstCallFresh` stay those of the session's own calls.
> - Unknown is null, and zero means the provider said zero. Where a run wrote to its cache and gave no `cache_creation`, both counts are null, not zero. `AgentUsage.SessionTokens` is zero where the provider cannot say, so the log records no size then, and `TaskState` does not take it as a size.
> - When the size was reported is the event's own `At`.
> - Codex reports none of these. `CodexStream` needs no change.
>
> Tests:
> - `SessionSizeTests.cs` in `tests/Salon.Engine.Tests` is new. For a task run by the fake provider on `SimulatedTestRepo`, copy `OlderTaskTests` (its `Provider()` and `A_task_an_older_build_wrote_is_continued_...`). The same class's `Each_kind_of_event_...` has the bare `usageReported` line of an old log: hold that all five read as absent.
> - For the adapter, copy the `Usage(...)` and `Call(id, fiveMinutes, hour)` helpers in `StreamAndCommandTests.cs`. Several tests there compare a whole `AgentUsage`, so their expected values gain the new counts. Cover both ways through `Finish`.
>
> Documents: `providers.md` says `KeptFor` and `FirstCallFresh` only under "The duties of a conversation". A step's adapter now reports them too, with the size and the two write counts, so say so for steps, and what null means. In `architecture.md`, "A compressed session" is the nearest section to name the fields `UsageReported` records.
>
> The step's line, as the user approved it: **Record session size and cache writes.** `AgentUsage` gains the tokens written to the cache, those kept five minutes and those kept an hour apart, which `ClaudeStream` reads from the provider's `cache_creation` and the fake provider can give. `UsageReported` in `src/Salon.Core/Events.cs` gains the two, and `SessionTokens`, `KeptFor` and `FirstCallFresh`, and `Driver.RunOnProviderAsync` fills all five from `AgentUsage`. `InputTokens` still includes the written tokens, so budgets count as before. A log written before reads as before, with none of the five, and a missing count is not read as zero. `TaskState` holds, for each step, the last size and when it was reported. Tests with the fake provider catch a size or a write that does not reach the log, an adapter test catches an hour's write counted as five minutes', and a test catches an old log that no longer reads. `docs/salon/manual/architecture.md` names the new fields and `providers.md` says what an adapter reports.
>
> This is step SAL-PL-85b of the plan in docs/salon/plans/SAL-PL-85-persistent-implementers.md.
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: SAL-PL-85b is done: a step's session size and cache writes are now recorded in the task's log. No budget, prompt or behaviour changes. I ticked the step in the plan.  **What changed** - `AgentUsage` and `UsageReported` gain `FiveMinuteWriteTokens` and `HourWriteTokens`. `UsageReported` also gains `SessionTokens`, `KeptFor` and `FirstCallFresh`, and `Driver.RunOnProviderAsync` fills all five. - `ClaudeStream` reads the write counts from `cache_creation`, both from the result and, with no result, from the individual model calls. A subagent's writes are included. - `TaskState.SessionSizes` holds each step's last size and when it was reported. - The fake provider's step attempts can give all five. Conversations are unchanged. - `architecture.md` and `providers.md` describe the new fields.  **Choices I made where the task didn't say** - **A later attempt with no size:** the step keeps the earlier size and its time. SAL-PL-85j and 85k should not assume that size belongs to the latest session. - **A written total of zero with no `cache_creation`:** both counts are zero, as the provider said nothing was written. With no total either, both are null. - **One model call that wrote without saying for how long:** in a run with no result, both counts for the whole run are null.  **A file outside the plan's list:** I added one assertion to `tests/Salon.Engine.Tests/OlderTaskTests.cs`. It already reads the bare `usageReported` line of an old log, so it now also checks that all five read as absent.  **Tests:** the build passes, and so do the selected first-tier tests and the Claude Code adapter's process tests I ran. I did not run the whole first tier or the engine's process tests.  **Not verified:** I made no live run. The recorded fixtures only contain five-minute writes, so one-hour writes are tested on hand-written lines. | 157375 | eb2ef413 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: A closing error message wipes the session's size   In `ClaudeStream.Assistant` (src/Salon.Providers.ClaudeCode/ClaudeStream.cs, `_sessionTokens = input + written + read`), a message the harness writes itself, such as of an error, counts no tokens and sets the size to zero. `_firstCallFresh` just below is guarded against this; the size is not. This was so before the change, but steps now record the figure. An attempt whose last message is such a one logs no `SessionTokens`, and `TaskState.SessionSizes` keeps the size and time of an earlier attempt, or none. The steps that read the size to judge expiry or compression (SAL-PL-85c, SAL-PL-85j, SAL-PL-85k) would then use an old size or miss one. Setting the size only where the call counted tokens would mend it. It also changes what conversations record, so it is outside this step. - follow-up: A `cache_creation` without its counts reads as zero   `ClaudeStream.Writes` takes any `cache_creation` object as an answer and reads an absent `ephemeral_5m_input_tokens` or `ephemeral_1h_input_tokens` as 0 through `Number`. A usage with `cache_creation_input_tokens` 47 and `cache_creation` `{}`, or with only a lifetime of another name, would log 0 and 0, although the provider did not say zero. The recorded lines I read in edit.jsonl, verdict.jsonl and compaction.jsonl all give both counts, so nothing known today meets it. Null where the two counts do not add up to a written total above zero would keep the later pricing honest if the format changes. - unverified: An hour's write in a real Claude Code result   The fixture lines I read hold only five-minute writes. That a real result's `cache_creation` splits an hour's writes, and covers a subagent's calls as its `cache_creation_input_tokens` does, rests on hand-written lines. The probe of SAL-PL-85a or the figures of SAL-PL-85e would show it. | 162242 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `B8ECC5D56FFAD58E`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,912 tests passed

## Tool calls

- implement attempt 1: `search_files` 14, `read_file` 20, `build` 2, `test` 2, `plan_step` 1
- review attempt 1: `read_file` 7, `search_files` 7, `build` 1, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: A closing error message wipes the session's size   In `ClaudeStream.Assistant` (src/Salon.Providers.ClaudeCode/ClaudeStream.cs, `_sessionTokens = input + written + read`), a message the harness writes itself, such as of an error, counts no tokens and sets the size to zero. `_firstCallFresh` just below is guarded against this; the size is not. This was so before the change, but steps now record the figure. An attempt whose last message is such a one logs no `SessionTokens`, and `TaskState.SessionSizes` keeps the size and time of an earlier attempt, or none. The steps that read the size to judge expiry or compression (SAL-PL-85c, SAL-PL-85j, SAL-PL-85k) would then use an old size or miss one. Setting the size only where the call counted tokens would mend it. It also changes what conversations record, so it is outside this step. - follow-up: A `cache_creation` without its counts reads as zero   `ClaudeStream.Writes` takes any `cache_creation` object as an answer and reads an absent `ephemeral_5m_input_tokens` or `ephemeral_1h_input_tokens` as 0 through `Number`. A usage with `cache_creation_input_tokens` 47 and `cache_creation` `{}`, or with only a lifetime of another name, would log 0 and 0, although the provider did not say zero. The recorded lines I read in edit.jsonl, verdict.jsonl and compaction.jsonl all give both counts, so nothing known today meets it. Null where the two counts do not add up to a written total above zero would keep the later pricing honest if the format changes. - unverified: An hour's write in a real Claude Code result   The fixture lines I read hold only five-minute writes. That a real result's `cache_creation` splits an hour's writes, and covers a subagent's calls as its `cache_creation_input_tokens` does, rests on hand-written lines. The probe of SAL-PL-85a or the figures of SAL-PL-85e would show it."

## Files reported changed

- `docs/salon/manual/architecture.md`
- `docs/salon/manual/providers.md`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Providers.Abstractions/IAgentProvider.cs`
- `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`
- `src/Salon.Providers.Fake/FakeProvider.cs`
- `tests/Salon.Engine.Tests/OlderTaskTests.cs`
- `tests/Salon.Engine.Tests/SessionSizeTests.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/StreamAndCommandTests.cs`
