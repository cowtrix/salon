---
task: 20261223-1429-reviewed
address: SAL-TK-722
workflow: reviewed
stopped: gate
started: 2026-12-23T03:30:02Z
ended: 2026-12-23T03:48:51Z
branch: sal/tk-722
base: 6e28a64181b9d7906385f8820696a158efc78b88
tokens: 312038
by-model: claude-opus-5-5=68278, claude-sonnet-5-5=175482
budget: 0
---

# Task 20261223-1429-reviewed

## Task

> # Record the provider's version with each step's attempt
>
> Salon records the build of salon and the model of each attempt, and not the version of the program that ran it. On
> 2026-12-22 Claude Code was updated by itself from 2.1.353 to 2.1.354, and in the same gap agents began to make about half
> the tool calls for tasks of the same size. Salon's logs could not say which version ran a step. SAL-PL-61m will soon compare
> attempts over days, and needs it. File names are from reading `main`; nothing was run.
>
> ## Wanted
>
> - Each attempt of a step that an agent runs has in the task's log the version its provider reported for that session, such
>   as `2.1.356`. It is the version the session itself reports, not one asked for apart: the program can update between two
>   steps. Start no extra process for it.
> - Claude Code gives it in the `system` line with `"subtype":"init"`, as `claude_code_version`. The fixtures in
>   `tests/Salon.Providers.ClaudeCode.Tests/Fixtures/` hold such lines. `ClaudeStream.cs` reads that stream.
> - For Codex, record the version where its stream already gives one. Where it does not, record nothing and say so in your
>   last message. Do not guess a field.
> - A provider that reports none leaves nothing in the log. That is no error, and no step fails or waits for it.
> - An attempt that was resumed may have run on two versions. Keep both, in the order they came.
>
> Follow how the models a provider reports are carried: `ModelsReported` in `src/Salon.Core/Events.cs`, the provider's event in
> `src/Salon.Providers.Abstractions/IAgentProvider.cs`, and where `Driver.cs` records it (near line 3308). `StepStarted` is
> written before the session starts, so the version cannot be a field of it. `Salon.Core` and `Salon.Engine` name no provider,
> and neither may the event.
>
> An older build must be able to read a log that holds the new event, and this build a log without it. Check how an event of
> an unknown type is read, and say in your last message what an installed older build does with one.
>
> ## Where it is shown
>
> `salon explain` shows it beside the build and the reported model (`src/Salon.Core/StepExplanation.cs`), and says when the log
> records none. Show it nowhere else: not on the page, and not in `summary.md`.
>
> ## Bounds
>
> - `salon measure` is not on `main` yet: it is on the branch of SAL-PL-61. Do not add it or prepare for it. Giving it the
>   versions is later work.
> - The turns of the Desk and of plan owners are out of scope.
> - Bring the manual or a concept up to date where it lists what a task's log records or what an adapter reports:
>   `docs/salon/manual/architecture.md` and `docs/salon/manual/providers.md`.
>
> ## Tests
>
> In the first tier: a Claude Code stream from a fixture gives its version; an attempt's log holds the version its provider
> reported; a resumed attempt that ran on two versions has both; a provider that reports none leaves no event and the step
> passes; `salon explain` shows the version, and says there is none for an older log.
>
> Done when the above holds and the repository's checks pass.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Each attempt's log now records the version its provider's session reported, and `salon explain` shows it. The build passes, and the tests I selected pass. I did not run the whole first tier. The Claude Code, `StepExplanationTests`, `SummaryAndCliTests`, `OlderTaskTests`, `TextRulesTests` and `ArchitectureTests` classes pass. I did not run the process tier.  - **Event:** `ProviderVersionReported` (`stepId`, `attempt`, `version`) in `src/Salon.Core/Events.cs`. `AgentProviderVersion` is the provider's event in `IAgentProvider.cs`. `Driver.cs` writes one event per version event it receives. Neither type names a provider. - **Claude Code:** `ClaudeStream` sends the version from `claude_code_version` on the `system` init line, once per session. That makes no extra process. A session whose init line has no version sends nothing, and no step fails or waits for it. A resumed attempt that ran on two versions gets two events, in the order they came. - **Codex:** I found no version field in `CodexStream.cs` or its tests, and I did not guess one. Codex steps record nothing, and `salon explain` says so for them. - **`salon explain`:** it lists the version as "provider version" beside the reported model, one line per event. Where the log holds none, it says "The log holds no provider report of the version that ran." Nothing else shows the version: not the page, not `summary.md`. - **Fake provider:** I added a scripted `ProviderVersions` list to `FakeAttempt` so tests can supply versions. - **Docs:** `architecture.md` lists the new event. `providers.md` has a new adapter duty. - **Tests:**   - A Claude Code fixture gives `2.1.331`.   - A session with no version reports none.   - An attempt's log keeps two versions in order, and a provider that reports none leaves no event and the task still reaches its gate.   - `salon explain` shows the version and says there is none for an older log.   - `OlderTaskTests` reads the new event with only its required fields. - **Reading across builds:** this build reads a log without the event, since the event is only added. An older build cannot read a log that holds it. An unknown event type makes `SalonJson.ParseEvent` throw, and `EventStore.Parsed` ends the read at that line with a `Problem`. So an installed older build sees the log as unreadable from the first `providerVersionReported` line on. This is how every new event type has behaved. I did not change it, and I filed it as a follow-up finding. - **Not done:** the version is not on the page, in `summary.md`, or for the Desk's and plan owners' turns. I added no `salon measure` support, package or project reference. - **Not verified:** no real Claude Code session ran, so I checked `claude_code_version` only against the fixtures. | 94075 | 8449fa6c |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: The resume test uses a session that cannot happen   The task asks for a first-tier test that "a resumed attempt that ran on two versions has both". `A_steps_log_keeps_each_version_its_provider_reported_in_order_and_none_where_it_reports_none` (tests/Salon.Engine.Tests/SummaryAndCliTests.cs) does not resume anything. It gives one `FakeAttempt` `ProviderVersions = ["2.1.353", "2.1.354"]`, so one session sends two `AgentProviderVersion` events. No adapter does that: Claude Code's stream has one `system` init line per process, and `ClaudeCodeProvider.RunAsync` makes one `ClaudeStream`. AGENTS.md calls this a made-up scene that is no test.      In salon, a resumed attempt is a second `StepStarted` under the same attempt number (see `AttemptRecord.Starts` in StepSelection.cs). That happens, for example, after `ProviderLimitReached` and a resume. Each start is its own session, and `StepExplanation.OfStart` shows each start's version. The behaviour may well hold, but no test shows it.      The fix:   - Script the attempt so it hits a limit (`FakeAttempt.Limit`) with one version.   - Resume the task, and give the rerun a second version.   - Assert that the log holds both versions in order under the same step and attempt. Asserting that `StepExplanation` shows both would be good too.      Then make the fake send at most one version per session. `FakeAttempt.ProviderVersions` (a list) could become a single `string? ProviderVersion`. The doc comments say "one for each session it ran on" (FakeProvider.cs) and "so a resumed step may send two" (`AgentProviderVersion` in IAgentProvider.cs), which suggests that one `RunAsync` call sends two. Change both comments to say one call sends at most one, and a resume is a new call. | 83946 |  |
| implement | 2 | claude-sonnet-5-5 | passed: Each session's version is now recorded in the task's log, and `salon explain` shows it. The first-tier tests I selected pass, but I haven't run the whole tier or the process tier. The selected run showed 6 passed, all in `Salon.Engine.Tests`. I can't tell from that output whether the Claude Code stream tests ran.  **What it does** - **Event:** `ProviderVersionReported` (`stepId`, `attempt`, `version`) is in `src/Salon.Core/Events.cs`. The provider's event is `AgentProviderVersion` in `IAgentProvider.cs`. Neither type names a provider. - **Driver:** `Driver.cs` writes one event per version event it receives. - **Claude Code:** `ClaudeStream` takes `claude_code_version` from the `system` init line, once per session. It starts no extra process. An init line without a version sends nothing, and no step fails or waits for it. - **Codex:** I found no version field in `CodexStream.cs` or its tests, and I didn't guess one. Codex steps record nothing, and `salon explain` says so for them. - **Resume:** a resumed attempt is a new session, so it adds its own version event under the same step and attempt. Both versions stay in the order they came. - **`salon explain`:** it lists "provider version" beside the reported model, one line per event. Where the log holds none, it says "The log holds no provider report of the version that ran." The version appears nowhere else: not on the page, not in `summary.md`. - **Docs:** `architecture.md` lists the new event, and `providers.md` has a new adapter duty.  **What changed since the last attempt** - **Fake provider:** `FakeAttempt.ProviderVersions` (a list) is now `ProviderVersion` (one string or null). One call sends at most one version. - **Doc comments:** the comments on `FakeAttempt` and `AgentProviderVersion` now say one call sends at most one version, and a resume is a new call. - **Resume test:** it now scripts a first attempt that hits a provider limit and reports 2.1.353. It resumes the task, and the second run reports 2.1.354. It asserts both versions in order under `("implement", 1)`. - **Other tests:** a provider that reports none leaves no event, and the task still reaches its gate. A Claude Code fixture gives `2.1.331`. A session with no version reports none. `salon explain` shows the version and says there is none for an older log.  **Reading across builds** - **This build:** it reads a log without the event, because the event is only added. - **Older builds:** an unknown event type makes `SalonJson.ParseEvent` throw. `EventStore.Parsed` then ends the read at that line with a `Problem`. An installed older build therefore sees the log as unreadable from the first `providerVersionReported` line on. Every new event type has behaved this way, and I didn't change it. It is in my report as a follow-up.  **Not done or not verified** - No real Claude Code session ran, so I checked `claude_code_version` only against the fixtures. - I left the Desk's and plan owners' turns alone, and added nothing for `salon measure`. - I added no package or project reference. | 52652 | 9f16bd54 |
| check | 2 | driver | failed: check failed: test: 1 test failed: `Salon.Engine.Tests.SummaryTests.A_steps_log_keeps_each_vers…` | 0 |  |
| implement | 3 | claude-sonnet-5-5 | passed: Each session's provider version is now recorded in the task's log, and `salon explain` shows it. The one failing test from the last check now passes. I ran only the `SummaryTests` selection (47 passed). I didn't run the whole first tier or the process tier.  **Why the test failed** - A resumed attempt keeps `Attempt` 1, and `FakeProvider` picks its scripted attempt by that number. Both runs therefore got the 2.1.353 script. - The test now resumes with a second driver whose fake provider reports 2.1.354. It asserts both versions in order under `("implement", 1)`. - This was a fault in the test, not in the code.  **What the work does** - **Event:** `ProviderVersionReported` (`stepId`, `attempt`, `version`) is in `src/Salon.Core/Events.cs`. The provider's event is `AgentProviderVersion` in `IAgentProvider.cs`. Neither names a provider. - **Driver:** `Driver.cs` writes one event per version event it receives. - **Claude Code:** `ClaudeStream` takes `claude_code_version` from the `system` init line, once per session. It starts no extra process. An init line without a version sends nothing, and no step fails or waits for it. - **Codex:** I found no version field in `CodexStream.cs` or its tests, and I didn't guess one. Codex steps record nothing. - **Fake provider:** `FakeAttempt.ProviderVersion` is one string or null. A provider that reports none leaves no event, and the step still reaches its gate. - **Resume:** a resumed attempt is a new session and adds its own event. Both versions stay in the order they came. - **`salon explain`:** it lists "provider version" beside the reported model, one line per event. Where the log holds none, it says "The log holds no provider report of the version that ran." - **Elsewhere:** the version appears nowhere else, not on the page and not in `summary.md`. - **Docs:** `architecture.md` lists the new event, and `providers.md` has a new adapter duty. - **Other tests:** a Claude Code fixture gives `2.1.331`, and a session with no version reports none. `salon explain` shows the version and says there is none for an older log.  **Reading across builds** - **This build:** it reads a log without the event, because the event is only added. - **Older builds:** an unknown event type makes `SalonJson.ParseEvent` throw. `EventStore.Parsed` then ends the read at that line with a `Problem`. An installed older build therefore sees the log as unreadable from the first `providerVersionReported` line on. Every new event type has behaved this way, and I didn't change it. It is in my report as a follow-up.  **Not done or not verified** - No real Claude Code session ran, so I checked `claude_code_version` only against the fixtures. - I left the Desk's and plan owners' turns alone, and added nothing for `salon measure`. - I added no package or project reference. | 28755 | 09eb668d |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - unverified: claude_code_version only checked against fixtures   No real Claude Code session ran. The field name and the `system` init line were checked only against `tests/Salon.Providers.ClaudeCode.Tests/Fixtures/edit.jsonl`, which gives 2.1.331. I also did not see `salon explain` output a 'provider version' line from a started CLI. `ExplainCommand` prints every recorded fact through `Named(fact.Fact)`, so it should, and `StepExplanationTests` asserts the fact. - follow-up: Older builds stop reading a log at an unknown event   As the author reports, `SalonJson.ParseEvent` throws on an unknown type, so `EventStore.Parsed` stops at the first `providerVersionReported` line with a Problem. An installed older build then sees the rest of a new task's log as unreadable. This is true of every new event type, and the task only asked for it to be reported. A tolerant reader that skips unknown types would let new events be added safely. | 52610 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `E40A50D374F4273B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,882 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 1: 1 test failed: `Salon.Engine.Tests.SummaryTests.A_steps_log_keeps_each_vers…`. It was run twice: Salon.Engine.Tests.SummaryTests.A_steps_log_keeps_each_version_its_provider_reported_in_order_and_none_where_it_reports_none alone did not pass when run again.
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 9,882 tests passed

## Tool calls

- implement attempt 1: `search_files` 22, `read_file` 18, `list_files` 1, `build` 1, `test` 2, 1 refused
- review attempt 1: `read_file` 3, `search_files` 12, `test` 1
- implement attempt 2: `search_files` 8, `read_file` 3, `test` 1, 1 refused
- implement attempt 3: `read_file` 2, `search_files` 4, `test` 1
- review attempt 2: `read_file` 2, `search_files` 3, `test` 1

## Loops

- review back to implement, iteration 1
- check back to implement, iteration 1

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 2: `edit_file` refused once: "Give text that occurs exactly once in this file."
- review finding: review attempt 2: passed with findings: "- unverified: claude_code_version only checked against fixtures   No real Claude Code session ran. The field name and the `system` init line were checked only against `tests/Salon.Providers.ClaudeCode.Tests/Fixtures/edit.jsonl`, which gives 2.1.331. I also did not see `salon explain` output a 'provider version' line from a started CLI. `ExplainCommand` prints every recorded fact through `Named(fact.Fact)`, so it should, and `StepExplanationTests` asserts the fact. - follow-up: Older builds stop reading a log at an unknown event   As the author reports, `SalonJson.ParseEvent` throws on an unknown type, so `EventStore.Parsed` stops at the first `providerVersionReported` line with a Problem. An installed older build then sees the rest of a new task's log as unreadable. This is true of every new event type, and the task only asked for it to be reported. A tolerant reader that skips unknown types would let new events be added safely."

## Files reported changed

- `docs/salon/manual/architecture.md`
- `docs/salon/manual/providers.md`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/StepExplanation.cs`
- `src/Salon.Core/StepSelection.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Providers.Abstractions/IAgentProvider.cs`
- `src/Salon.Providers.ClaudeCode/ClaudeStream.cs`
- `src/Salon.Providers.Fake/FakeProvider.cs`
- `tests/Salon.Engine.Tests/OlderTaskTests.cs`
- `tests/Salon.Engine.Tests/StepExplanationTests.cs`
- `tests/Salon.Engine.Tests/SummaryAndCliTests.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/StreamAndCommandTests.cs`
