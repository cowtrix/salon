---
task: 20261225-1817-reviewed
address: SAL-TK-889
workflow: reviewed
steps: SAL-PL-85g
stopped: reviewed
started: 2026-12-25T07:17:07Z
ended: 2026-12-25T07:36:19Z
branch: sal/tk-889
base: 3b0d356a9ce11b3cbde023b45e0e49335f322d06
tokens: 300772
by-model: claude-opus-5-6=81666, claude-sonnet-5-6=137440
budget: 0
---

# Task 20261225-1817-reviewed

## Task

> An adapter today keeps a session only for a conversation's turns. This step gives a step's run the same, and a way to remove a session. No caller uses it yet: deciding when an author goes on, minting the id, removing sessions at a task's end and all of `Driver.cs` are SAL-PL-85j. Compressing on request (`ISessionCompressor`) is SAL-PL-85k. Leave both alone.
>
> **Where to start**
> - `src/Salon.Providers.Abstractions/IAgentProvider.cs`: `StepRequest` gains the optional session. `TurnRequest.SessionId` and `First` are the pattern, words included. Correct the summary of `AgentSessionLost`, which speaks only of a turn.
> - `src/Salon.Providers.ClaudeCode/ClaudeCommand.cs`: `Arguments` has `--no-session-persistence` as its last fixed argument. Put `--session-id <id>` or `--resume <id>` in that place, as `TurnArguments` does. Everything else stays, `--disable-slash-commands` included.
> - `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`: `Finish` already gives `AgentSessionLost` from the result's `errors`, and `KeptFor` from the run's own calls, for steps and turns alike. It probably needs no change.
> - `src/Salon.Providers.ClaudeCode/ClaudeCodeProvider.cs`: implements the removal.
> - `src/Salon.Providers.Fake/FakeProvider.cs`: `RunTurnAsync` shows how the fake keeps, continues and loses a session through `FakeScript.Sessions`. `RunStepAsync` knows no session.
>
> **Settled**
> - Offer the removal as an interface of its own beside `ISessionCompressor`, taking the session id. Do not add a member to `IConversationProvider`: about seven test providers in the Engine, Eval and Host tests implement it and would no longer compile.
> - The id is a UUID that salon mints anew for each session it begins. Removal refuses an id that is not a whole UUID, before it touches the disk. An empty id joined to a path would name the whole folder, and a wildcard or a separator would reach other sessions. Join the exact names `<id>.jsonl` and `<id>` under each folder directly in `projects`; do not search by pattern.
> - It is no error where `projects`, the file or the folder is missing. One of the two may be there without the other. A file still held is tried again a few times, as `Remove(mcpDirectory)` does, but a removal that fails in the end must be told to the caller, not swallowed as there.
> - Removal removes only the session's file and its folder, not the project folder they were in, even if that is left empty.
> - The user profile must be replaceable by a test, for instance by an optional constructor parameter after `executable`, so that existing calls still compile. No test may read or write the real profile. If the removal is a class of its own that takes the `projects` folder, its tests start no process and need no mark. `tests/Salon.Core.Tests/TestTierTests.cs` demands `[Trait("Tier", "process")]` of any test that holds `new ClaudeCodeProvider(`.
> - The Claude Code adapter honours the session on any kind of step. That reviewers begin fresh is the caller's rule.
> - Codex has no `Resume` and does not change.
>
> **The fake**
> - A step and a turn share one way of keeping sessions. A lost session is told before any file is written, any tool called, and before the "no script for this step" ending; as for a turn, `AgentSessionLost` and then a failed `AgentFinished` with `NoAnswer`. Beginning an id it already holds fails, as for a turn.
> - Its events for a step without a session stay exactly as they are; many tests read them. With a session, let its text say which run of the session this is, as "fake turn 2:" does, so that SAL-PL-85j's tests can tell.
> - Without `FakeScript.Sessions` every session is held, as its comment says, but one that was removed is then lost.
> - The step lists no test project for the fake; SAL-PL-85j's tests use it.
>
> **Tests**
> - `tests/Shared/AdapterContractTests.cs` is compiled into the Codex tests too. The new tests apply to a provider that has `ProviderCapabilities.Resume` and must pass for Codex without a change there. Copy the form of `Usage_is_counted_once`, with `Request` and `RunAsync`.
> - `tests/StubClaude/Program.cs` needs a mode that really keeps a session, since a stub that only echoes its arguments would not catch a step that begins anew. Keep it in the test's own `[out:...]` folder, by id: `--session-id` begins it, `--resume` goes on and says so in its text, `--resume` of an unknown id prints a result line like `Turns.LostLine` in `TurnTests.cs` and exits with 1, and with neither flag nothing is kept. `Result` in the stub has no `errors`, so that line needs a form of its own.
> - The contract tests: begin, then continue under the same id, and the second run knows of the first; continue an id never begun, and `AgentSessionLost` comes, the run fails, and no agent text comes.
> - `CommandTests` in `tests/Salon.Providers.ClaudeCode.Tests/StreamAndCommandTests.cs`: the whole command line for a session begun and for one continued, each without `--no-session-persistence`. The existing tests of a step with no session must pass unchanged.
> - Removal: file and folder both gone; the file alone; the folder alone; nothing there; a session under another folder of `projects`; another id's file and folder in the same folder untouched, one of them an id that begins alike; an id that is no UUID refused with nothing deleted.
>
> **`docs/salon/manual/providers.md`**
> - "The duties of a step" gains the session, with its rows in the table naming the new contract tests, and the removal. Say that the time in `KeptFor` is what each run reported and that none is assumed, and that a provider without `Resume` is given no session.
> - Under "The duties of a conversation", the paragraph "No shared test holds these duties yet" must stay true: the shared tests now hold a step's session, still not a conversation's turn, nor the isolation.
> - The isolation bullet there is about the person's own sessions in the working directory. A step runs in a working copy salon made, so it needs no `HomeDirectory`; say so in a sentence.
>
> **Done** when the tests above pass with the rest of the suite, a step given no session gives the same command line as before, and `providers.md` says the duties. In your report, say that removal looks only under the user profile, as the plan's line says, and that no test ran the real Claude Code.
>
> The step's line, as the user approved it: **Adapters keep a step's session.** `StepRequest` gains an optional session: its id and whether this run begins it. `ClaudeCommand.Arguments` then passes `--session-id` or `--resume` in place of `--no-session-persistence`, and reports `AgentSessionLost` for a session it no longer has. A step given no session runs as now. The probe of SAL-PL-85a, with Claude Code 2.1.358, found that `--resume` finds a session by its id from its own folder and from another, so the adapter does not refuse a session for its folder. The probe's runs wrote their cache for one hour, on a subscription within its usage, and the provider's documents say five minutes past that limit, so the adapter reports the time each run gives (`KeptFor`) and assumes none. A provider with `Resume` honours the session and offers a way to remove one by id. Claude Code keeps a session in `<user profile>/.claude/projects/<folder path with separators turned to dashes>/<id>.jsonl`, and a compressed one also has a folder `<id>` beside that file. Removing a session removes both, finds them by the id under any folder of `projects`, touches nothing of another id, and is no error where nothing is left. The fake provider keeps and removes sessions too. A provider without `Resume` is given none. Contract tests in `tests/Shared/AdapterContractTests.cs` catch a continued step that begins anew and a lost session not reported. Adapter tests catch a removed session's file or folder left behind, and another session's removed. `docs/salon/manual/providers.md` says these duties.
>
> This is step SAL-PL-85g of the plan in docs/salon/plans/SAL-PL-85-persistent-implementers.md.
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: SAL-PL-85g is built and ticked in the plan: a step's run can now keep a session, and a session can be removed. Nothing calls either yet. The build passes, and so do the tests I ran by name, process-tier ones included; I didn't run the whole suite.  **What changed** - **Request:** `StepRequest` has an optional `Session` (`StepSession(SessionId, First)`). The summary of `AgentSessionLost` now covers steps as well as turns. - **Claude Code command:** `--session-id` or `--resume` takes the place of `--no-session-persistence`. A step with no session gives the same command line as before. `ClaudeStream` needed no change. - **Removal:** `ISessionRemover` is a new interface beside `ISessionCompressor`. Claude Code implements it through a new `ClaudeSessions.cs`, and `ClaudeCodeProvider` takes an optional `userProfile` so tests can replace it. - **Fake:** steps and turns keep sessions the same way, and both can be removed. With a session, a step's text reads "fake run 2: implement attempt 2". Without `FakeScript.Sessions`, every run counts as the first, as turns already do, so SAL-PL-85j's tests need that folder to tell runs apart. - **Tests and manual:** I added a `session` mode to the stub, two contract tests, command and removal tests, and the duties in `providers.md`. The test that a held file is reported only checks anything on Windows.  All changed files are among those the plan lists for the step, apart from the plan's own tick.  **Limits** - Removal looks only under the user profile, as the plan's line says. If `CLAUDE_CONFIG_DIR` moves Claude Code's folder on a machine, removal would find nothing and report no error. - No test ran the real Claude Code, so the lost-session line and the file layout are not confirmed here. - The fake's session behaviour has no test of its own; SAL-PL-85j's tests will use it. | 137440 | 19b7ef0f |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: Real Claude Code's lost line and session files not run   The contract tests run against tests/StubClaude, whose 'session' mode prints the line 'No conversation found with session ID' that ClaudeStream looks for. The file and folder layout under .claude/projects comes from the plan's line. Neither was confirmed against the real program here. - follow-up: No test reaches removal through the provider   SessionRemovalTests builds ClaudeSessions directly, as the task allows. Nothing calls ClaudeCodeProvider.RemoveSessionAsync or passes its userProfile parameter, so that one-line hand-over is held only by reading (src/Salon.Providers.ClaudeCode/ClaudeCodeProvider.cs:18 and :50). SAL-PL-85j, which first calls removal, can cover it. - follow-up: Removal does not follow CLAUDE_CONFIG_DIR   Removal looks only under <user profile>/.claude/projects, as the plan's line says. The author notes that where CLAUDE_CONFIG_DIR moves Claude Code's folder, removal would find nothing and report no error, so sessions would stay on disk. I did not check that variable's effect. Worth deciding before SAL-PL-85j relies on removal at a task's end. - follow-up: Fake numbers runs only with FakeScript.Sessions set   Without that folder a continued step's text says 'fake run 1', as a turn's says 'fake turn 1'. FakeScript.Sessions' comment says so. SAL-PL-85j's tests must set the folder to tell a continued run from a new one. | 163332 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `B8ECC5D56FFAD58E`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,934 tests passed

## Tool calls

- implement attempt 1: `read_file` 13, `list_files` 1, `search_files` 2, `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 7, `search_files` 7, `test` 2

## Friction

- waited: 7 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: Real Claude Code's lost line and session files not run   The contract tests run against tests/StubClaude, whose 'session' mode prints the line 'No conversation found with session ID' that ClaudeStream looks for. The file and folder layout under .claude/projects comes from the plan's line. Neither was confirmed against the real program here. - follow-up: No test reaches removal through the provider   SessionRemovalTests builds ClaudeSessions directly, as the task allows. Nothing calls ClaudeCodeProvider.RemoveSessionAsync or passes its userProfile parameter, so that one-line hand-over is held only by reading (src/Salon.Providers.ClaudeCode/ClaudeCodeProvider.cs:18 and :50). SAL-PL-85j, which first calls removal, can cover it. - follow-up: Removal does not follow CLAUDE_CONFIG_DIR   Removal looks only under <user profile>/.claude/projects, as the plan's line says. The author notes that where CLAUDE_CONFIG_DIR moves Claude Code's folder, removal would find nothing and report no error, so sessions would stay on disk. I did not check that variable's effect. Worth deciding before SAL-PL-85j relies on removal at a task's end. - follow-up: Fake numbers runs only with FakeScript.Sessions set   Without that folder a continued step's text says 'fake run 1', as a turn's says 'fake turn 1'. FakeScript.Sessions' comment says so. SAL-PL-85j's tests must set the folder to tell a continued run from a new one."

## Files reported changed

- `docs/salon/manual/providers.md`
- `src/Salon.Providers.Abstractions/IAgentProvider.cs`
- `src/Salon.Providers.ClaudeCode/ClaudeCodeProvider.cs`
- `src/Salon.Providers.ClaudeCode/ClaudeCommand.cs`
- `src/Salon.Providers.ClaudeCode/ClaudeSessions.cs`
- `src/Salon.Providers.Fake/FakeProvider.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/SessionRemovalTests.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/StreamAndCommandTests.cs`
- `tests/Shared/AdapterContractTests.cs`
- `tests/StubClaude/Program.cs`
