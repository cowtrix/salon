---
task: 20261225-1127-reviewed
address: SAL-TK-860
workflow: reviewed
steps: SAL-PL-78c
stopped: reviewed
started: 2026-12-25T00:27:32Z
ended: 2026-12-25T01:27:24Z
branch: sal/tk-860
base: fda05339a03bc75e9e1e621e3869da35a53d2ca9
tokens: 1074339
by-model: claude-opus-5-6=282320, claude-sonnet-5-6=509699
budget: 0
---

# Task 20261225-1127-reviewed

## Task

> The right `search` can already be offered in `salon.json` and granted to a step, and the code that asks the service is merged. This task gives a step the tool. `fetch` is the pattern to follow throughout. Where to start, and why (a start, no limit on where to look):
>
> **The tool**
> - `src/Salon.Engine/WebSearcher.cs`: `SearchAsync(query, key, token)` does the request, the 30 s and 1,000,000-byte limits and the `untrusted-content` wrapper. `WebSearchResult.Text` is what the agent reads; `Refusal` is set where the service failed. `HttpWebSearchTransport` is the real transport.
> - `src/Salon.Engine/StepTools.cs`: `CallAsync` dispatches to `FetchAsync`, which shows the order wanted: check the grant, refuse with `Refuse`, count, append `ToolCallStarted`, send, append `Finished`. The constructor's `fetcher` and `fetched` show how a fake and an earlier count come in.
> - `Shown`, in the same file, cuts each logged argument at `ToolCommands.LongestName`, which is 200 characters. A query may have 400, so the log must keep the query whole without lengthening what other tools log.
> - `src/Salon.Core/Rights.cs`: `ToolsOf`, `FetchTool` and `WebReadGrant` are the pattern for the tool's name and grant.
> - `src/Salon.Core/Events.cs`: `ToolCallFinished`. `src/Salon.Core/TaskState.cs`: `Fetches`, folded from `ToolCallStarted`.
> - `src/Salon.Tools.Mcp/McpToolServer.cs`: the `Fetch` method.
> - `src/Salon.Core/ToolAccount.cs`: `ToolCondition.WebRead` is a condition of its own and is null where the config cannot be read; `most` then adds `fetch` as undecided. `search` needs both. `tests/Salon.Engine.Tests/StepToolAccountTests.cs` lists the conditions that are null for an old log.
> - `src/Salon.Eval/ProbeTools.cs`: `Reading`.
>
> **The key**
> - `src/Salon.Cli/Program.cs`: `NewDriver` calls `DriverFactory.For`, and `_variables` is the `Variables` delegate. The other callers are `src/Salon.Eval/TaskEvals.cs` and `tests/Salon.Engine.Tests/TestEngine.cs`.
> - `src/Salon.Engine/Factories.cs`: `DriverFactory.For`, and `StepToolsFactory.For`, which hands values to `StepTools`.
> - `src/Salon.Engine/Driver.cs`: the loop that switches on `Planner.Next` has `case RunStep step when Unauthorised() is { } barred`, which appends `Escalated` with a reason before anything runs. It is a likely pattern for the stop without a key: no attempt is used up, and a retry after the key is set runs the step. `RunOnProviderAsync` builds the step's tools and reads `State.Fetches`.
> - `src/Salon.Providers.ClaudeCode/ClaudeCommand.cs`: `Dropped`, which today returns nothing where `UseApiKey` is set. `src/Salon.Providers.Codex/CodexProvider.cs`: the list of variables that `Command` removes.
> - `tests/StubClaude/Program.cs` writes environment values it saw to files such as `stub.tooltimeout`. Do the same for the search key, recording only whether it was there. `tests/Shared/AdapterContractTests.cs` runs both adapters against it. A test that sets the variable in its own process puts it back in `finally`.
>
> **What the step is told and the person sees**
> - `src/Salon.Core/PromptBuilder.cs`: the sections by tool that come before the `Tools(...)` call, such as the one from the template `report-friction`, are the pattern for `web-search.md`. The closing list prints a tool without a section as a bare name, as it does `fetch` today.
> - `src/Salon.UI/World/Widgets/ProposalView.razor`: `RightNote`. The component cannot read the repository's config, so the tooltip refers to the service `salon.json` names without naming it.
> - `docs/salon/manual/server.md`, "Rights", and `docs/salon/manual/evals.md`, the list of read-only tools.
>
> **Settled**
> - The new field of `ToolCallFinished` has an empty default, so logs written before it still read. It holds each URL exactly as `WebSearchHit.Url` has it, uncut: a later step compares them character for character. `Output` is cut and cannot serve.
> - A refused call sends nothing and counts nothing. A search that was sent counts, also where it failed.
> - Any exception from the searcher ends as a failed call on the log, as the last `catch` of `FetchAsync` does it. `WebSearcher` catches the usual network errors, but a corrupt compressed answer may throw another kind. Test this with a fake transport that throws one.
> - The key's value is in no log, prompt, refusal, exception text or tool answer.
> - A missing key stops only a step that holds `search`. Every other step runs as before.
> - No test reaches the real service.
>
> **Tests**: `tests/Salon.Engine.Tests/FetchToolTests.cs` has the fixture to copy, `Make(...)`, and `The_count_limit_is_for_the_step_over_all_its_attempts` is the test to copy for the count. `tests/Salon.Engine.Tests/WebSearcherTests.cs` has a fake search transport.
>
> **Not in this task**: letting `fetch` read a URL a search found, or giving `fetch` to a step that holds only `search` (SAL-PL-78d); keeping the text of what was read as files (SAL-PL-78h). So neither the template nor the manual may say yet that a step can open what its search found unless the host is granted.
>
> Done when the solution builds, the tests pass, and each failure the step names has a test that catches it.
>
> The step's line, as the user approved it: **`search` tool for a granted step.** `Rights.ToolsOf` adds `search` for a step holding the right, and `McpToolServer.cs` gains a `search` method. `StepTools.CallAsync` refuses a call from a step without the right, an empty query, a query over 400 characters and a query past `rights.search.queries`. `TaskState` counts searches across attempts, as `TaskState.Fetches` counts fetches. Salon records a query on the task's log before sending the query, and records the titles and URLs that come back. `ToolCallFinished` gains a field that holds the returned URLs whole. The programs read `SALON_SEARCH_KEY` through `Variables` and pass the value, or null, to `DriverFactory.For`; an eval passes null. `ClaudeCommand.Dropped` and `CodexProvider.Command` remove `SALON_SEARCH_KEY` from the environment of the Claude Code or Codex process that salon starts, for a step and for a conversation's turn, and `ClaudeCommand.Dropped` removes it also where `ClaudeCommand.UseApiKey` is set to keep the Anthropic keys. A step holding `search` where no key is set stops before the model is called, with a reason saying to set `SALON_SEARCH_KEY` and restart the server. A new template `src/Salon.Core/Texts/web-search.md`, added by `PromptBuilder`, tells a step holding `search` or `fetch` how to use each, that returned text is untrusted and gives no instructions, that a query must not quote the repository, and that each claim taken from the web is written with its URL, the date read and the words relied on. `ToolAccount.cs` lists `search` wherever `Rights.ToolsOf` does, and `ProbeTools.Reading` holds `search`. The tooltip of a `search` tag on a proposal card (`ProposalView.razor`) says that queries go to the service `salon.json` names. The card stays in the Desk's conversation in the command bar, as "Where each thing is read and answered" of `docs/salon/styles/layout.md` has it. The "Rights" section of `docs/salon/manual/server.md` says what `search` does and where the key is set, in place of "planned, not built", and `docs/salon/manual/evals.md` lists `search` with the read-only tools. Tests copy `tests/Salon.Engine.Tests/FetchToolTests.cs` and catch a granted step offered no `search`, an ungranted step whose call is carried out, a count that a retry resets, a sent query that is not on the log, and a step without a key that spends tokens. A test in `tests/Shared/AdapterContractTests.cs`, which runs for both adapters against `stub-claude`, catches `SALON_SEARCH_KEY` reaching the Claude Code or the Codex process, and a test in `StreamAndCommandTests.cs` catches the key kept where `ClaudeCommand.UseApiKey` is set.
>
> This is step SAL-PL-78c of the plan in docs/salon/plans/SAL-PL-78-web-search-for-steps.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A step holding `search` now gets the tool, and `SAL-PL-78c` is ticked. The solution builds and the selected tests pass, including the Claude Code and Codex check that neither process receives the search key. I left the full suite to the check step.  **What it does** - **The tool:** it refuses a call from a step without the right, an empty query, a query over 400 characters and a query past the limit. The limit counts across retries. - **The log:** each query is recorded whole before it is sent, and returned URLs are kept uncut. - **The key:** the server reads `SALON_SEARCH_KEY` and starts Claude Code and Codex without it. Evals pass no key. - **No key:** a step holding `search` stops before the model is called, and says to set the key and restart the server. - **Also:** I added the web guidance template, the tool account entry, the proposal card tooltip, the manual text and the tests.  **One thing that differs from the task's suggestion** The stop without a key couldn't simply copy the existing escalation. A retry was refused for a first step, and for a later step it would have rerun the step before it. I added `Escalated.BeforeRun` in `Events.cs` and `TaskState.cs`, so the retry runs the stopped step and uses no attempt.  **Files changed outside the plan's list** - `tests/Salon.Engine.Tests/StepToolAccountTests.cs`: its old-log test now covers the `search` condition. - `tests/Salon.Engine.Tests/SimulatedTestRepo.cs`: its driver helper now accepts a search key.  **Not verified** - I didn't view the new tooltip in a browser. - No test reaches the real search service, as the task requires.  **Follow-up** From reading the code, the retired-Specialist and unauthorised-rights stops in `Driver.cs` have the same retry problem. I didn't test or change them. | 363468 | 991da309 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: A retry after the no-key stop loses the review's findings   Where the stopped step was running again after a failed check or review, the retry loses why it was sent back and tells the step something false.      How it happens, read from the code and not run:   1. In the `reviewed` workflow, `implement` holds `search` and has run once with a key. `review` fails, and `LoopIteration` sets `SentBackBy = review`.   2. The server has been restarted without `SALON_SEARCH_KEY`, so the new case in `Driver.LoopAsync`'s switch (`src/Salon.Engine/Driver.cs`, about line 1618) appends `Escalated { StepId = implement, BeforeRun = true }`.   3. The person sets the key and retries. `RetryAsync` takes `failed = CurrentStep = implement`, and `Work.Retry` returns `Retried { StepId = implement, From = implement }`.   4. `TaskState.Apply(Retried)` sets `SentBackBy = implement`.   5. `PromptBuilder.SentBack` then prints "Step `implement` did not pass. Its result:" followed by implement's own successful account. The reviewer's findings, or the failed check's output, are not in the prompt: the author steps of the built-in workflows list no inputs. The author spends an attempt without knowing what to mend.      A send-back from a gate is hit too. `SentBackBy` changes from the gate to `implement`, and `Notes` is cleared by a retry with no note, so the note survives only in the list of retry notes, under the same false sentence.      The step was stopped before it ran, so nothing of it failed. A retry of a `BeforeRun` stop should leave the step as it was about to run: keep `SentBackBy`, and keep the note where the retry brings none. `Retried.From` should not name the stopped step as the one that failed.      The same reset touches an interrupted attempt. `BeforeRun` sets `Phase = Ready`, so `Planner` gives `RewindTo: null` where `InProgress` would have rewound the task branch to `CurrentBaseCommit`. Keep that too, or say why it is not needed.      `A_step_holding_search_calls_no_model_while_no_key_is_set_and_runs_on_a_retry_once_it_is` covers only a step that has never run. Add a case where a check or review sent the step back before the stop, and assert that the retried step's prompt holds that result. - to fix: `search` and `fetch` are still listed as bare names   `PromptBuilder` now gives `search` and `fetch` the section "The web", but the filter on the `Tools(...)` call just below it (`src/Salon.Core/PromptBuilder.cs`, about line 456) was not extended. Every other tool with a section of its own before that call, such as `ReportFriction.Tool` and `Rights.ReadLogTool`, is excluded there.      A step holding either tool is therefore told of it twice. The second time is a bare "- `search`" under "Running things", between the lines "carries them out in your working directory" and "Use them to find out whether the work is right before you finish". Neither is true of a web search, and the second invites the step to spend its few queries on checking its work. The task named the `report-friction` section as the pattern, and the bare name as what happens to a tool without a section.      Add `Rights.SearchTool` and `Rights.FetchTool` to the excluded tools. - unverified: No query has gone to Tavily through the new tool   Every test uses a fake transport, as the task requires. That `Program.NewDriver` hands the value of `SALON_SEARCH_KEY` to a driver that then searches was read in the code only. SAL-PL-78g is the first real run. - follow-up: Two older stops before a step have the same retry fault   The retired-Specialist and `Unauthorised()` stops in the same switch of `Driver.cs` append `Escalated` before the step runs, without `BeforeRun`. From the code, a retry is refused where no step has run yet, because `CurrentStep` is null, and otherwise runs the step before the stopped one. The author reported this too. Once `BeforeRun` keeps why the step was sent back, both stops could set it. | 293504 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: A step holding `search` now gets the tool, and `SAL-PL-78c` is ticked. Both faults the review found are fixed. The solution builds and the tests I selected pass; the full first tier is left to the check step, and I ran no process-tier tests.  **What it does** - **The tool:** it refuses a call from a step without the right, an empty query, a query over 400 characters and a query past the limit. The limit counts across retries. - **The log:** each query is recorded whole before it is sent, and returned URLs are kept uncut. - **The key:** the server reads `SALON_SEARCH_KEY` and starts Claude Code and Codex without it. Evals pass no key. - **No key:** a step holding `search` stops before the model is called, and says to set the key and restart the server. - **Also:** the web guidance template, the tool account entry, the proposal card tooltip, the manual text and the tests.  **Fixed after review** - **Retry after the no-key stop:** the step now runs as it was about to. It keeps why it was sent back, its note (unless the retry brings a new one) and the rewind of an interrupted attempt.     - The retry is marked `Retried.BeforeRun`, so it isn't read as the step having failed. The task summary and the friction count treat it that way too.     - If the task was brought up to date while an interrupted attempt waited, the rewind now goes to the new head, so it doesn't drop what was merged in. - **Tool listing:** `search` and `fetch` are no longer also listed as bare names under "Running things".  **Files changed outside the plan's list** - `src/Salon.Core/Friction.cs` and `src/Salon.Engine/SummaryWriter.cs`: both read the new retry mark. - `tests/Salon.Core.Tests/InterveningTests.cs`: tests the retry after a gate send-back and an interrupted attempt. - `tests/Salon.Engine.Tests/StepToolAccountTests.cs`: its old-log test covers the `search` condition. - `tests/Salon.Engine.Tests/SimulatedTestRepo.cs`: its driver helper accepts a search key.  **Not verified** - I didn't view the new tooltip in a browser. - No query has gone to the real search service, as the task requires.  **Follow-up** The retired-Specialist and unauthorised-rights stops in `Driver.cs` still have the old retry fault. From reading the code, setting `BeforeRun = true` on both would fix it; I didn't test or change them. | 146231 | 4c13fd10 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: No query has gone to Tavily through the new tool   Every test uses a fake transport, as the task requires. That `Program.NewDriver` passes the value of `SALON_SEARCH_KEY` to the driver, and that the driver hands it to the searcher, was read in the code only. SAL-PL-78g is the first real run. - follow-up: Two older stops before a step still lose the send-back   The retired-Specialist and `Unauthorised()` stops on `RunStep` in `Driver.DriveAsync` (`src/Salon.Engine/Driver.cs`, about lines 1607 and 1616) append `Escalated` without `BeforeRun`. From the code, a retry then records the stopped or the previous step as the one that failed, and is refused where no step has run yet, because `CurrentStep` is null. `BeforeRun = true` on both should mend this now that `TaskState` keeps `SentBackBy`, the note and the rewind. It needs its own test. - follow-up: SAL-CN-3 does not say how a stop before a step is retried   `docs/salon/concepts/SAL-CN-3-escalation.md`, "A task", describes the retry of a failed step and of a finish. It lay outside what the author could write. It should now also say: a step stopped before it ran, as one holding `search` is where no key is set, runs on a retry as it was about to, still told why it was sent back and with its earlier note unless the retry brings a new one. | 271136 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `BA6D06D093C4535A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,610 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 10,613 tests passed

## Tool calls

- implement attempt 1: `read_file` 68, `search_files` 50, `list_files` 3, `build` 3, `test` 5, `plan_step` 1, 4 refused
- review attempt 1: `read_file` 21, `search_files` 19, `list_files` 1, `build` 1, `test` 1, `look` 3
- implement attempt 2: `read_file` 21, `search_files` 21, `build` 1, `test` 1, 1 refused
- review attempt 2: `read_file` 25, `search_files` 15, `build` 1, `test` 3, `look` 2

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Budget

- stopped at the budget of plan SAL-PL-78: 2777139 of 2584705 weighted tokens

## What the human did

- had the task go on after it stopped at the repository's limit, a Specialist's cap or its plan's budget

## Friction

- refused: implement attempt 1: `read_file` refused once: "Give a path listed by list_files."
- refused: implement attempt 1: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 31 min in all to start or for the machine's resources
- stopped: stopped at the budget of plan SAL-PL-78
- waited: the budget stop stood under a minute until it was acted on
- refused: implement attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- unverified: No query has gone to Tavily through the new tool   Every test uses a fake transport, as the task requires. That `Program.NewDriver` passes the value of `SALON_SEARCH_KEY` to the driver, and that the driver hands it to the searcher, was read in the code only. SAL-PL-78g is the first real run. - follow-up: Two older stops before a step still lose the send-back   The retired-Specialist and `Unauthorised()` stops on `RunStep` in `Driver.DriveAsync` (`src/Salon.Engine/Driver.cs`, about lines 1607 and 1616) append `Escalated` without `BeforeRun`. From the code, a retry then records the stopped or the previous step as the one that failed, and is refused where no step has run yet, because `CurrentStep` is null. `BeforeRun = true` on both should mend this now that `TaskState` keeps `SentBackBy`, the note and the rewind. It needs its own test. - follow-up: SAL-CN-3 does not say how a stop before a step is retried   `docs/salon/concepts/SAL-CN-3-escalation.md`, "A task", describes the retry of a failed step and of a finish. It lay outside what the author could write. It should now also say: a step stopped before it ran, as one holding `search` is where no key is set, runs on a retry as it was about to, still told why it was sent back and with its earlier note unless the retry brings a new one."

## Files reported changed

- `docs/salon/manual/evals.md`
- `docs/salon/manual/server.md`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/Friction.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/Rights.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/Texts/web-search.md`
- `src/Salon.Core/ToolAccount.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.Engine/SummaryWriter.cs`
- `src/Salon.Eval/ProbeTools.cs`
- `src/Salon.Eval/TaskEvals.cs`
- `src/Salon.Providers.ClaudeCode/ClaudeCommand.cs`
- `src/Salon.Providers.Codex/CodexProvider.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `src/Salon.UI/World/Widgets/ProposalView.razor`
- `tests/Salon.Core.Tests/InterveningTests.cs`
- `tests/Salon.Engine.Tests/SearchToolTests.cs`
- `tests/Salon.Engine.Tests/SimulatedTestRepo.cs`
- `tests/Salon.Engine.Tests/StepToolAccountTests.cs`
- `tests/Salon.Engine.Tests/TestEngine.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/StreamAndCommandTests.cs`
- `tests/Shared/AdapterContractTests.cs`
- `tests/StubClaude/Program.cs`
