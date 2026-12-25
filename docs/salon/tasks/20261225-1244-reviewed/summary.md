---
task: 20261225-1244-reviewed
address: SAL-TK-865
workflow: reviewed
steps: SAL-PL-78d
stopped: reviewed
started: 2026-12-25T01:44:14Z
ended: 2026-12-25T02:09:20Z
branch: sal/tk-865
base: 838d929e7b9174f63845eda3e3ff46a482686457
tokens: 517516
by-model: claude-opus-5-6=157849, claude-sonnet-5-6=201818
budget: 0
---

# Task 20261225-1244-reviewed

## Task

> SAL-PL-78c is merged: a step granted `search` has the tool, and its log keeps the URLs that came back. This task lets such a step read those pages with `fetch`. Where to start, and why (a start, no limit on where to look):
>
> **Code**
> - `src/Salon.Engine/StepTools.cs`: `FetchAsync` refuses where `WebReadGrant` or `_config.Rights.WebRead` is null, then builds `WebFetchRules` from them. `SearchAsync`, just below it, is where this attempt's URLs come back (`result.Hits`). The constructor's `fetched` and `searched` show how counts of earlier attempts come in; the URLs found earlier come in the same way.
> - `src/Salon.Core/TaskState.cs`: `Fetches` and `Searches` are folded by step id from `ToolCallStarted`. The found URLs fold from `ToolCallFinished.Urls` (`src/Salon.Core/Events.cs`), also by step id.
> - `src/Salon.Engine/Driver.cs`: `RunOnProviderAsync` passes `fetched:` and `searched:` from `State`. `src/Salon.Engine/Factories.cs`: `StepToolsFactory.For` hands them on.
> - `src/Salon.Engine/WebFetcher.cs`: `RunAsync` checks every hop with `ParseUrl`, `CheckHost` and `ResolveCheckedAsync`. Only what `CheckHost` allows changes for a found URL. `FetchAsync` first refuses everything where any host is wanted and `AllowAny` is off.
> - `src/Salon.Core/Rights.cs`: `ToolsOf` adds `FetchTool` and `SearchTool` in two separate `if`s.
> - `src/Salon.Core/ToolAccount.cs`: `web` and `search` are both null where the config cannot be read, and `most` adds `fetch` where `web` is null. `fetch` is now undecided where either is null, and is to be named once. `tests/Salon.Engine.Tests/StepToolAccountTests.cs` covers this account.
> - `src/Salon.Core/SalonConfig.cs`: `WebReadConfig` has the defaults, through `FetchesOrDefault`, `MaxBytesOrDefault` and `TimeoutSecondsOrDefault`.
>
> **Text**
> - `src/Salon.Core/Texts/web-search.md` says today that `fetch` reads only granted hosts. `src/Salon.Core/Texts/desk-rights-search.md` is filled in `src/Salon.Core/Desk.cs`, near the name of the template.
> - `src/Salon.Tools.Mcp/McpToolServer.cs`: the description of `Fetch`. `src/Salon.UI/World/Widgets/ProposalView.razor`: the `Rights.Search` tooltip in `RightNote`; keep what it says of queries.
> - `docs/salon/manual/server.md`, "Rights": the items on `web-read` and `search`.
>
> **Settled**
> - The comparison is ordinal, on the URL text as the service returned it. Do not normalise case, a trailing slash, escapes or `http`/`https`. The trim of outer spaces that `FetchAsync` does today may stay.
> - A found URL is allowed by what this step's own searches returned, never by what a page or a title says.
> - The host that a redirect of a found URL is measured against is that of the URL first asked for, not of the last hop. With or without `www.` means exactly that one prefix, and no other subdomain.
> - A page reached by a redirect does not make its URL a found one.
> - A found URL with a query string is still refused. That is decided, so do not loosen it. The template should let the step expect it, so that it picks another result.
> - Granted hosts are, as today, those that the step was granted and `salon.json` still offers; any host needs both too. Where a step was granted any host and `salon.json` no longer offers it, a found URL is still read, under the rule for a step without that grant.
> - A step with only `web-read` behaves exactly as before.
> - No test reaches the network.
>
> **Tests**: `Make(...)` of `tests/Salon.Engine.Tests/FetchToolTests.cs` has the fake transport and `FakeResolver`, and `Make(...)` of `tests/Salon.Engine.Tests/SearchToolTests.cs` has the fake search. The new `SearchThenFetchTests.cs` needs both. `The_query_limit_is_for_the_step_over_all_its_attempts` in `SearchToolTests.cs` shows how a second attempt is built from the folded log of the first; copy it for the retry.
>
> **Not in this task**: keeping the text of pages as files under `sources/` (SAL-PL-78h).
>
> Done when the solution builds, the tests pass, and each failure the step names has a test that catches it.
>
> The step's line, as the user approved it: **`fetch` reads a page a search found.** `Rights.ToolsOf` adds `fetch` once for a step holding `search`, `web-read` or both, whether or not `salon.json` offers `web-read`. `StepTools.FetchAsync` reads a URL that equals, character for character, a URL returned by a `search` of the same step in any attempt, without the URL's host being granted. `TaskState` holds the returned URLs from the field of `ToolCallFinished` that SAL-PL-78c defines. Any other URL is held to the hosts that `web-read` grants, and is refused where the step has no `web-read`. `WebFetcher` follows a redirect of a found URL only to the found URL's own host, with or without `www.`, or to a host that `web-read` grants, or to any host where the step was granted `any`. `WebFetcher` refuses every other redirect of a found URL, and the refusal names the target URL. A URL that is not found keeps the redirect rule of today. `WebFetcher` still refuses a query string, credentials and a local or private address, at the first request and at every redirect. Every fetch counts toward one count, under the limits of `rights.web-read`, or the defaults of `WebReadConfig` where `salon.json` offers no `web-read`. The description of `fetch` in `McpToolServer.cs` and the account of tools in `ToolAccount.cs` cover a step that holds only `search`. The template `web-search.md` tells the step to give a found URL as returned. The template `desk-rights-search.md` and the tooltip in `ProposalView.razor` say that a step granted `search` reads the pages found. The "Rights" section of `docs/salon/manual/server.md` says which URLs such a step reads, where a redirect may go, and which limits hold. Tests copy `tests/Salon.Engine.Tests/FetchToolTests.cs` and catch a step granted only `search` given no `fetch`, a found URL refused, a URL altered by one character read, a URL that only another step's search returned read, a found URL refused on a retry, a redirect of a found URL to another host that is not granted followed, and a redirect between a host and its `www.` form or to a granted host refused.
>
> This is step SAL-PL-78d of the plan in docs/salon/plans/SAL-PL-78-web-search-for-steps.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A step granted `search` now has `fetch` and can read the pages its own searches found (SAL-PL-78d, ticked in the plan). The build passes, and the tests I ran by name pass with the slower tiers left out. The workflow's checks run the rest of that first tier.  **What changed** - **Offering:** `fetch` is offered once to a step holding `search`, `web-read` or both. - **Found URLs:** the step's log keeps what its searches returned, so a retry can still read them. Matching is exact, apart from trimming outer spaces. - **Redirects:** a found URL may redirect to its own host, with or without `www.`, or to a host the step was granted. A refusal names the target URL. - **Limits:** where `salon.json` offers no `web-read`, the default fetch limits apply. - **Words:** the `fetch` description, the two text templates, the tooltip and "Rights" in `server.md` say the same. - **Tests:** they are in the new `SearchThenFetchTests.cs`. I also added one test to `StepToolAccountTests.cs`, which the plan does not list for this step, to cover `fetch` for a search-only step when the config cannot be read.  **Choices to check** - A found URL is read only while the step still holds `search`, meaning `salon.json` still offers it. - A URL that was not found, on a step without `web-read`, is refused and does not count toward the fetch limit. - The retry test runs through the driver and uses a found URL with a query string. The fetch is then refused before any request, so the test reaches no network.  **Not verified** - No real search or fetch was made, so I don't know how often Tavily's URLs will be refused for query strings or redirects. - I did not run the process tier or look at the tooltip in a browser. | 153852 | 01ee0eb8 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: Some refused redirects do not name their target   The approved step says `WebFetcher` refuses every other redirect of a found URL, "and the refusal names the target URL". The person's choice 592 says the same: "Any other is refused, naming the target."      In `WebFetcher.RunAsync` (`src/Salon.Engine/WebFetcher.cs`), the `target` prefix is built only after `ParseUrl` has succeeded. The branch `if (uri is null) return WebFetchResult.Refused(refusal!)` returns without it. So a found URL that redirects to another host that is not granted, such as `https://login.example.org/start?return=guide`, gets only "A URL with a query string is refused." The same holds for a target with credentials and for a scheme that is not http or https.      The step gave a URL with no query string, so this answer reads as a complaint about its own URL. Neither the step nor the log can tell that a redirect happened or where it went. Redirects to a login or consent page often carry a query string, so this is a likely case. The author's last message does not mention it.      Fix: for a found URL, on any hop after the first, have the refusals of `ParseUrl` name the redirect's target too. Escape the target, as is done now with `AbsoluteUri`, and leave out the user name and password of a target with credentials. Leave the messages for a URL that is not found, and for the first request, as they are.      Test: `A_redirect_of_a_found_url_elsewhere_is_refused_and_names_the_target` has no row with a query string. `A_redirect_of_a_found_url_to_its_own_host_is_still_held_to_the_url_rules` asserts only the reason. Add a row for another host with a query string, and assert that the refusal names the target. - follow-up: No test redirects a found URL twice   The task settles that a redirect is measured against the host of the URL first asked for, not of the last hop. The code does this: `foundHost` is set only at hop 0. No test would catch a change to the last hop's host, because `FakeTransport` in `SearchThenFetchTests.cs` redirects only the first request. A test could redirect the found URL to the granted `docs.example.com`, then to `www.docs.example.com`, and expect a refusal. It is cheap to add along with the fix. | 159544 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: A step granted `search` now has `fetch` and can read the pages its own searches found. SAL-PL-78d is ticked in the plan. The build passes, and the 112 tests I selected by name pass with the slower tiers left out.  **What the work does** - **Offering:** `fetch` is offered once to a step holding `search`, `web-read` or both. - **Found URLs:** the step's log keeps what its searches returned, so a retry can still read them. Matching is exact, apart from trimming outer spaces. - **Redirects:** a found URL may redirect to its own host, with or without `www.`, or to a host `web-read` grants the step (any host, where it was granted `any`). Every hop is measured against the URL first asked for. - **Limits:** where `salon.json` offers no `web-read`, the default fetch limits apply. - **Words:** the `fetch` description, the two text templates, the tooltip and "Rights" in `server.md` match this.  **Changed since the review** - **Refusals name the target:** when a found URL redirects to a target with a query string, credentials, or a scheme other than http or https, the refusal now says it was a redirect and where to. Credentials are left out. Messages for other URLs and for the first request are unchanged. - **Tests:** I added cases for those targets, and a test that redirects twice to check the second hop is still measured against the first URL. - **One gap:** if a redirect target can't be parsed as a URL at all and contains a `?`, the refusal mentions only the query string.  **Choices to check** - A found URL is read only while the step still holds `search`, which means `salon.json` still offers it. - On a step without `web-read`, a URL that was not found is refused and doesn't count toward the fetch limit. - The retry test runs through the driver with a found URL that has a query string, so the fetch is refused before any request and no network is reached.  **A file the plan doesn't list:** I added one test to `StepToolAccountTests.cs`, to cover `fetch` for a search-only step when the config can't be read.  **Not verified** - No real search or fetch was made, so I don't know how often Tavily's URLs will be refused for query strings or redirects. - I did not run the process tier or look at the tooltip in a browser. | 47966 | 64943dcd |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: How often Tavily's URLs can be read is not known   No real search or fetch was made, and no test may reach the network. A found URL with a query string, or one that redirects to another host that is not granted, is refused by decision. Such a refusal still uses one of the step's fetches (20 by default), because `StepTools.FetchAsync` counts before `WebFetcher` applies its rules, as it did before this change. The first real use will show how many of the 20 are lost this way. | 156154 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `BA6D06D093C4535A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,683 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 10,686 tests passed

## Tool calls

- implement attempt 1: `read_file` 21, `search_files` 13, `build` 2, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 10, `search_files` 9, `test` 1
- implement attempt 2: `read_file` 2, `search_files` 3, `build` 1, `test` 1
- review attempt 2: `read_file` 10, `search_files` 4, `test` 1

## Loops

- review back to implement, iteration 1

## Friction

- waited: 5 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- unverified: How often Tavily's URLs can be read is not known   No real search or fetch was made, and no test may reach the network. A found URL with a query string, or one that redirects to another host that is not granted, is refused by decision. Such a refusal still uses one of the step's fetches (20 by default), because `StepTools.FetchAsync` counts before `WebFetcher` applies its rules, as it did before this change. The first real use will show how many of the 20 are lost this way."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Core/Rights.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/Texts/desk-rights-search.md`
- `src/Salon.Core/Texts/web-search.md`
- `src/Salon.Core/ToolAccount.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.Engine/WebFetcher.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `src/Salon.UI/World/Widgets/ProposalView.razor`
- `tests/Salon.Engine.Tests/SearchThenFetchTests.cs`
- `tests/Salon.Engine.Tests/StepToolAccountTests.cs`
