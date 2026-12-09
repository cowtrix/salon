---
task: 20261205-1433-reviewed
address: SAL-TK-227
workflow: reviewed
steps: SAL-PL-20b
stopped: reviewed
started: 2026-12-05T03:33:20Z
ended: 2026-12-05T03:49:36Z
branch: sal/tk-227
base: b5e4b0c8f7dfe9174d7b0514a5db5c7785538b61
tokens: 237735
by-model: claude-opus-5-5=42981, claude-sonnet-5-5=151773
budget: 0
---

# Task 20261205-1433-reviewed

## Task

> Tell an agent that gave no answer apart from one that failed. Salon's evals count a result with no answer as `blocked`, neither right nor wrong. Today it cannot be told from a fail. Read `docs/salon/plans/SAL-PL-20-evals-of-salons-agents.md` ("The verdict" and the author's choices). Build only this step.
>
> Provider contract
> - Add a flag to `AgentFinished` in `src/Salon.Providers.Abstractions/IAgentProvider.cs` that says the agent gave no answer. Document it there. `Succeeded` stays false wherever it is set.
> - `src/Salon.Providers.ClaudeCode/ClaudeStream.cs` sets it for: a missing or malformed verdict; a process that broke or was stopped (stopped at its time, a non-zero exit, a reported error); a session that ended with no result; and the provider's usage limit it already recognises (`Limit`). A `fail` verdict that was given, and an ordinary successful result, leave it unset.
> - `src/Salon.Providers.Fake/FakeProvider.cs` can be scripted to set it, for a step's attempt and for a conversation reply. Where the fake ends at a scripted limit it sets it too, as `ClaudeStream` does. Existing scripts keep their meaning.
>
> Engine and log
> - Add a field to `StepFinished` in `src/Salon.Core/Events.cs`, written only when set, as its neighbours such as `Faulted` are. A log from before reads it as unset.
> - `src/Salon.Engine/Driver.cs` records the provider's flag in it, on each `StepFinished` that can follow the agent's run (look at every one after the provider's events are read, including the ones for `cannot_do` and for scope violations). A provider that threw, or whose stream ended with no `AgentFinished`, gave no answer either.
> - The engine still counts such a step as failed. Loops, escalation, the limit's `ProviderLimitReached` path and what is shown do not change.
>
> Tests
> - ClaudeCode: each case above in `tests/Salon.Providers.ClaudeCode.Tests`, and that a given `fail` verdict does not set it.
> - Fake: the scripted flag for a step and a reply, and the limit. The fake's tests are among those that use it, e.g. in `tests/Salon.Engine.Tests`.
> - `tests/Salon.Engine.Tests`: the field is recorded, and the step still counts as failed.
> - `tests/Salon.Core.Tests`: the field is written and read back, and an old log without it reads as unset.
> - Existing assertions that compare whole `AgentFinished` records may need the flag. Mark any test that starts a process with its tier (`TestTierTests`).
>
> Document
> - Under "Adapter contract" in `docs/salon/design.md`, say what the flag and the field mean. British spelling, plain short sentences.
>
> Done when `dotnet build` has no warnings or errors, and the tests of what you changed pass, including the process-tier ones for the Claude Code adapter and the driver that you touched or added.
>
> The step's line, as the user approved it: **No answer is told apart.** SAL-PL-20b adds to `AgentFinished` in `IAgentProvider.cs` a flag saying that the agent gave no answer, which `ClaudeStream` sets for a missing or malformed verdict, a process that broke or was stopped, a session with no result and the provider's limit that SAL-PL-18g recognises, and which `FakeProvider` can be scripted to set; `Driver.cs` records the flag in a new field of `StepFinished` in `Events.cs`, which a log from before reads as unset; the engine still counts such a step as failed; tests in the tests of both providers cover each case, and tests in `Salon.Engine.Tests` and `Salon.Core.Tests` cover the field being recorded and an old log being read; SAL-PL-20b says what the flag and the field mean under "Adapter contract" in `docs/salon/design.md`.
>
> This is step SAL-PL-20b of the plan in docs/salon/plans/SAL-PL-20-evals-of-salons-agents.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built SAL-PL-20b: salon can now tell an agent that gave no answer from one that failed. The build passed with no warnings, the tests I ran now pass, and I ticked the step in the plan.  ## What changed - **Provider contract:** `AgentFinished` has a new `NoAnswer` flag, and `Succeeded` is false wherever it is set. - **Claude Code adapter:** `ClaudeStream` sets it for a missing or malformed verdict, a stopped or broken process, a non-zero exit, a reported error, a session with no result, and the usage limit. A verdict of `fail` that was given, and an ordinary success, leave it unset. - **Fake provider:** `FakeAttempt` and `FakeReply` can be scripted with `NoAnswer`. It also sets the flag at a scripted limit, for an attempt scripted as `TimedOut`, and for a conversation session it has lost or already holds, to match what the Claude Code adapter does. - **Log and driver:** `StepFinished.NoAnswer` is written only when set, and old logs read it as unset. The driver records it for normal finishes, `cannot_do` and scope violations. It is also set when the provider throws or ends without an `AgentFinished`. Loops, escalation and the usage limit path are unchanged. - **Document:** I added a "No answer" paragraph under "Adapter contract" in `design.md`.  ## One addition beyond the brief When the person stops a task while a provider step is running, the `StepFinished` written then also carries the flag. Without it, a stopped review would look like a given fail. Check steps don't get it.  ## Tests - I added tests in the Core, Engine and Claude Code test projects, including the fake's, and updated the assertions that compare whole `AgentFinished` records. - I widened the test helper `SimulatedTestRepoDrivers.Driver` to take any `IAgentProvider`, so a test can use a provider that never finishes. - All Claude Code adapter tests passed, including the ones that start processes. So did the selected engine tests, including the `cannot_do` and provider limit driver tests, and all of `Salon.Core.Tests`. - The one failure along the way was `TestTierTests` flagging my new engine test for the text `new Driver(`. I fixed it, and it passed on the rerun. - I did not run the whole suite; salon's checks do that next.  I added no package or project references. | 151773 | b8337c9c |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Minor, cosmetic: `src/Salon.Engine/Driver.cs:2421` lost a space by accident: `endpoint =tools.Names.Count > 0 ...` should read `endpoint = tools.Names.Count > 0 ...`. It changes no behaviour, and the build does not catch it. The plan's owner or the next task should put the space back. - Goes beyond the brief, and seems right: `GiveUpAsync` (`Driver.cs:771-772`) now records `NoAnswer` when someone stops a step that runs on a provider while it is running. The design doc says so. This does not change what is shown or how the step counts. - The rest is correct and complete. `AgentFinished.NoAnswer` is documented, and `Succeeded` is false wherever it is set. `ClaudeStream` sets it for: a missing or malformed verdict; a process stopped at its time, with a non-zero exit, or reporting an error (all through `Failed`); a session with no result; and the usage limit. A `fail` verdict that was given, and an ordinary success, leave it unset. - `FakeProvider` can be scripted to set the flag for a step attempt and for a reply. It sets the flag at the limit and on a timeout, as `ClaudeStream` does. The fake's own lost-session and session-already-held endings now set it too, and the test assertions were updated to match. Scripts that do not use the flag end as before, except that these endings now carry the flag. - `StepFinished.NoAnswer` is written only when set (`WhenWritingDefault`), and an old log reads it as unset. The driver records it on every `StepFinished` that can follow the run: `cannot_do`, every scope violation, and the normal finish. It starts as true, so a provider that threw or never sent `AgentFinished` counts as no answer. The limit path and the counting of failures are unchanged. - Tests cover each case in ClaudeCode (`StreamTests`, plus the process-tier `ProviderTests` and `ProviderLimitTests`), the Fake (`FakeProviderTests`, `FakeConversationTests`), the Engine and Core (`NoAnswerTests`). I ran all of these by name, including the process-tier tests of the Claude Code adapter, and 155 passed. - The design doc section is under "Adapter contract" in section 5. The plan's step b is ticked, and it was built whole. | 85962 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,375 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 2, `plan_step` 1
- review attempt 1: `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- Minor, cosmetic: `src/Salon.Engine/Driver.cs:2421` lost a space by accident: `endpoint =tools.Names.Count > 0 ...` should read `endpoint = tools.Names.Count > 0 ...`. It changes no behaviour, and the build does not catch it. The plan's owner or the next task should put the space back. - Goes beyond the brief, and seems right: `GiveUpAsync` (`Driver.cs:771-772`) now records `NoAnswer` when someone stops a step that runs on a provider while it is running. The design doc says so. This does not change what is shown or how the step counts. - The rest is correct and complete. `AgentFinished.NoAnswer` is documented, and `Succeeded` is false wherever it is set. `ClaudeStream` sets it for: a missing or malformed verdict; a process stopped at its time, with a non-zero exit, or reporting an error (all through `Failed`); a session with no result; and the usage limit. A `fail` verdict that was given, and an ordinary success, leave it unset. - `FakeProvider` can be scripted to set the flag for a step attempt and for a reply. It sets the flag at the limit and on a timeout, as `ClaudeStream` does. The fake's own lost-session and session-already-held endings now set it too, and the test assertions were updated to match. Scripts that do not use the flag end as before, except that these endings now carry the flag. - `StepFinished.NoAnswer` is written only when set (`WhenWritingDefault`), and an old log reads it as unset. The driver records it on every `StepFinished` that can follow the run: `cannot_do`, every scope violation, and the normal finish. It starts as true, so a provider that threw or never sent `AgentFinished` counts as no answer. The limit path and the counting of failures are unchanged. - Tests cover each case in ClaudeCode (`StreamTests`, plus the process-tier `ProviderTests` and `ProviderLimitTests`), the Fake (`FakeProviderTests`, `FakeConversationTests`), the Engine and Core (`NoAnswerTests`). I ran all of these by name, including the process-tier tests of the Claude Code adapter, and 155 passed. - The design doc section is under "Adapter contract" in section 5. The plan's step b is ticked, and it was built whole."

## Files reported changed

- `docs/salon/design.md`
- `src/Salon.Core/Events.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Providers.Abstractions/IAgentProvider.cs`
- `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`
- `src/Salon.Providers.Fake/FakeProvider.cs`
- `tests/Salon.Core.Tests/NoAnswerTests.cs`
- `tests/Salon.Engine.Tests/ConversationHostChecksTests.cs`
- `tests/Salon.Engine.Tests/ConversationHostTests.cs`
- `tests/Salon.Engine.Tests/NoAnswerTests.cs`
- `tests/Salon.Engine.Tests/PartsTests.cs`
- `tests/Salon.Engine.Tests/SimulatedTestRepo.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/ProviderLimitTests.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/ProviderTests.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/StreamAndCommandTests.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/TurnTests.cs`
