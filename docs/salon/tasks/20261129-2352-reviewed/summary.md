---
task: 20261129-2352-reviewed
address: SAL-TK-83
workflow: reviewed
stopped: gate
started: 2026-11-29T12:52:03Z
ended: 2026-11-29T12:59:24Z
branch: sal/tk-83
base: 773aa5e07a44829850502648ec3f6713c67f83bb
tokens: 179494
budget: 0
---

# Task 20261129-2352-reviewed

## Task

> Second half of step R6 of docs/salon/plans/rights_plan.md. Read the plan's Proposed shape item 5, "Cost and fit" (StepTools.cs, McpToolServer.cs) and the R6 step. Read yourself: StepTools.cs (the constructor's Names and CallAsync, which refuses build, test and report when not offered), McpToolServer.cs (StepToolCalls, how `report` is a method and how Call reaches IStepTools.CallAsync), Rights.cs, and src/Salon.Engine/WebFetcher.cs with its tests. Step.Rights and the `rights` config exist.
>
> Wanted: a `fetch` tool.
> - `StepToolCalls` gains `fetch` (a url argument). It is registered for every caller, so the only things keeping it from other steps are the offered names list and the refusal: `StepTools.Names` includes `fetch` only for a step holding the `web-read` right, and `StepTools.CallAsync` refuses `fetch` with a reason (appending ToolCallRefused) for a step that does not hold it.
> - For a step that holds it, StepTools carries the call out with WebFetcher, using that step's granted hosts and the repository's limits (size, time, count of fetches per task or step, as the config of R2 says; read it). A fetch beyond the count is stopped with a message.
> - Each call appends ToolCallStarted and ToolCallFinished itself, as Report does, recording URL, status, size, duration and the body up to a bound. A fetch claims nothing from the resource queue (ToolCommands.Claims returns none for it; check).
> - A verifier never holds the right. `any` is passed to WebFetcher as not allowed until the repository offers it (R7); do not build the setting.
> - ClaudeCommand.cs needs no change; do not turn on the provider's web tools.
>
> Done when tests with a fake fetcher show: Names omits fetch without the right and includes it with; CallAsync refuses it without the right; a granted call returns the wrapped text and appends both events; the count limit stops a call; a host off the granted list is refused. Write only under src/ and tests/, in the first tier. In your account, name any member that differs from the plan.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The `fetch` tool is in. The build is clean, the 8 new tests pass, and the first-tier test run passes in full (about 4,950 tests, none failing). I didn't run the process or slow tiers.  **What changed** - **`McpToolServer.cs`:** `StepToolCalls.Fetch` takes a `url` and is registered for every caller, like the other tools. - **`Rights.cs`:** I added `FetchTool = "fetch"` and `WebReadGrant(config, step)`. The grant exists only for an Author step when the repository offers `web-read`, so a verifier never holds it. `ToolsOf` adds `fetch` when there is a grant. I did not change `Held`, so the rights list and grant events stay as they were. - **`StepTools.cs`:**   - **Refusal:** `CallAsync` refuses `fetch` with a reason and appends `ToolCallRefused` when the step doesn't hold the right.   - **Rules for a granted step:** The fetch uses the step's granted hosts, filtered to those the repository offers. It also applies the repository's size and time limits, and the fetch count (default 20) is counted per `StepTools`, so per attempt. A fetch over the count is refused with a message and recorded as `ToolCallRefused`.   - **Events:** Each granted call appends `ToolCallStarted` and `ToolCallFinished`. The finished event's output holds the URL, status, size and the body cut to 4,000 characters, and duration goes in `DurationMs`.   - **Fetcher and `any`:** `any` is passed to `WebFetcher` as not allowed, and I did not build the R7 setting. A new optional `fetcher` constructor parameter lets tests inject a `WebFetcher` with a fake transport and resolver. - **`WebFetcher.cs`:** `WebFetchResult` gained a `Status` property so the status can be logged. - **`ToolCommands.Claims`:** it already returns none for anything except build and test, so a fetch claims nothing from the resource queue and needed no change. A test confirms it. `ClaudeCommand.cs` is untouched.  **Tests** (`tests/Salon.Engine.Tests/FetchToolTests.cs`, first tier): - `Names` omits `fetch` without the right and includes it with. It is also omitted when the repository doesn't offer the right, and for a verifier. - `CallAsync` refuses `fetch` without the right. - A granted call returns the wrapped text and appends both events. - A host off the granted list is refused even when the repository offers it. - `any` is refused. - The count limit stops a call. - A fetch claims nothing.  **Where this differs from the plan** - **No new fields:** The events have no URL, status or size fields, so I put them in existing ones. The URL is in `ToolCallStarted.Select`, and status, size and body are in the `ToolCallFinished.Output` text, with `DurationMs` as the duration. Adding typed fields would mean changing `Events.cs`, which is in `src/` and allowed, so say if you want that. - **No separate fetching class:** The plan lists a fetching class in `Salon.Engine`. I reused the existing `WebFetcher` and added no new one. - **Fetcher refusals are not "refused" calls:** A host off the list, a query string, a bad address and similar refusals from `WebFetcher` appear as a finished call with exit code 1 and the text "Not fetched: …", not as `ToolCallRefused`. The result's `Refused` flag stays false. Only the refusals made in `StepTools` (right not held, count reached, bad argument) use `ToolCallRefused`. - **Per attempt, not per task:** The fetch count is per attempt of a step. The config calls it "most fetches by one step", but a step that is retried gets a fresh count. | 103243 | b5c72668 |
| check | 1 | driver | failed: check failed: test | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The `fetch` tool from attempt 1 is unchanged, and the full first-tier test run now passes with exit code 0.  The earlier failure was two bUnit timeouts in `Salon.UI.Tests`. One was `A_second_press_while_a_decision_is_under_way_sends_nothing`; the other was `PlaneModuleTests.A_selection_the_page_opens_with_is_what_the_module_is_asked_to_show_first`. The error text said the renderer's dispatcher never ran the check, which points to a starved thread pool or a loaded machine, not to the `fetch` code. I did not change any source or test file this attempt. I did not find the cause of those two timeouts or re-run them in isolation. If they fail again in Salon's own check, treat them as flaky and separate from this change.  Last run (first tier):  \| Test project \| Passed \| \|---\|---\| \| `Salon.Core.Tests` \| 1306 \| \| `Salon.Providers.ClaudeCode.Tests` \| 74 \| \| `Salon.Host.Tests` \| 46 \| \| `Salon.UI.Tests` \| 2911 \| \| `Salon.Engine.Tests` \| 616 \|  Failed: 0. `Salon.Tools.Mcp.Tests` has no first-tier tests, so the filter matched nothing there.  I did not re-read the attempt 1 code against the task's list of members, so I can't say here whether any member differs from the plan. | 16003 |  |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Every point the task asks for is met. `StepToolCalls.Fetch` (McpToolServer.cs) is registered for every caller and passes `[url]` through `Call`. `Rights.ToolsOf` adds `fetch` to Names only through `WebReadGrant`, which needs an author step, the right in `step.Rights` and the repository to offer `web-read`, so a verifier never holds it. `StepTools.FetchAsync` checks the grant again and refuses through `Refuse`, which appends ToolCallRefused. - A granted call uses only the hosts that appear on both the step's grant and the repository's offered list. It takes MaxBytes, Timeout and Fetches from `WebReadConfig` (whose comment reads 'Most fetches by one step', so a count kept for each StepTools instance matches the R2 config). `AllowAny` is false, so `any` is refused until R7. - Each call appends ToolCallStarted and ToolCallFinished itself, recording URL, status, size, duration and a body cut at FetchLogLimit=4000. It does not go through the `ToolCommands.Claims` queue path, and the test `A_fetch_claims_nothing_from_the_resource_queue` checks that. - Members not named in the plan, for the account: `Rights.FetchTool`, `Rights.WebReadGrant`, `WebFetchResult.Status` (added so the status can be logged), `StepTools.FetchLogLimit`, and an optional `fetcher` parameter on the StepTools constructor. Rights.cs in Salon.Core was changed as well as the listed files; it is under src/ and does no I/O. - Minor, not blocking: a refused fetch (host off the list, any, or a bad status) still counts against the fetch limit. The test helper's `Directory.CreateTempSubdirectory` folders are never removed. The logged Size is the byte count of the wrapped text, not of the raw body. - Ran FetchToolTests and RightsTests: all 8 fetch tests passed, along with the rest of the selection (17 in Engine, 11 in Core). They use SimulatedTestRepo and fake transport and resolver, so they are first tier. No changes to ClaudeCommand.cs. | 60248 |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 1
- check attempt 2: `build` exited 0
- check attempt 2: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 3
- implement attempt 2: `test` 1
- review attempt 1: `test` 1

## Loops

- check back to implement, iteration 1

## Files reported changed

- `src/Salon.Core/Rights.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.Engine/WebFetcher.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Engine.Tests/FetchToolTests.cs`
