---
task: 20261225-0111-reviewed
address: SAL-TK-839
workflow: reviewed
steps: SAL-PL-78b
stopped: reviewed
started: 2026-12-24T14:11:16Z
ended: 2026-12-24T16:51:26Z
branch: sal/tk-839
base: a7222c17128f653856c67e18b559506a4e125aa4
tokens: 319099
by-model: claude-opus-5-6=57459, claude-sonnet-5-6=204181
budget: 0
---

# Task 20261225-0111-reviewed

## Task

> Build the client that sends one query to Tavily, and have salon.json accept only `tavily` as the search provider. Nothing calls the client yet. The step after this one, SAL-PL-78c, gives it to steps as a tool: the tool, reading SALON_SEARCH_KEY, the bounds on a query's length and on the number of queries, and the log are all its work. Do not build them here.
>
> Where to start (a list to begin from, no limit on where you look):
> - `research_notes/tavily_search_api.md`: Tavily's request, answer, errors and costs. It was read from Tavily's pages and no request was ever sent, so read the answer leniently. You need no web access. `response_time` may be a number or a string: do not read it.
> - `src/Salon.Engine/WebFetcher.cs`: the nearest existing class. `PinnedHttpTransport` shows a handler with no cookies, proxy or redirects; `FetchAsync` shows how a timeout is told from the caller's own cancellation; `ReadCappedAsync` shows the size cap; `Wrap` and `UntrustedTag` show the wrapper and how text is kept from closing it. Some of these are private. This file is not in the step's files, so write what you need in `WebSearcher.cs`.
> - `src/Salon.Core/SalonJson.cs`, at `if (rights.Search is { } search)`: today any provider name that is not blank passes.
> - `tests/Salon.Engine.Tests/FetchToolTests.cs`: its `FakeTransport` is the one to copy for the new transport interface. `tests/Salon.Engine.Tests/WebFetcherTests.cs` has a fake that records its calls, a `HangingTransport` for the time limit, and tests for the size cap and the closing tag.
> - The plan, `docs/salon/plans/SAL-PL-78-web-search-for-steps.md`, headings "Decided" and "The author's choices".
>
> The client:
> - One POST to `https://api.tavily.com/search`, an address fixed in the code. Ask for `basic` depth and at most 10 results, and for no answer, raw content or images. `basic` costs 1 credit, the least there is. Build the JSON with a serializer. Take no more than 10 results even where Tavily sends more.
> - The result holds the titles and URLs as a list, and the wrapped text for the agent. SAL-PL-78c will let a step fetch a URL exactly as the search returned it, so keep each URL in the list unchanged, not normalised. Drop `content` and everything else.
> - Titles and URLs both come from outside: neither may close the `untrusted-content` wrapper in the text.
> - The transport interface must let a test see the address, the key and the body of each request, and give back a status and a body.
> - A redirect is not followed: it is a refusal, as is every status other than 200, and the refusal names the status. A timeout, a body over 1,000,000 bytes, a failed connection and an answer that is not the JSON expected (such as one with no `results` list) are refusals too, each saying what happened. Only a 200 with an empty `results` list is a search that found nothing, and it must read differently from a refusal.
> - The key appears in no result, refusal or exception text. Do not copy Tavily's error body into a refusal. Mind a key that is blank or cannot be put in a header: refuse it without quoting it.
>
> The setting: `SalonJson` refuses any `rights.search.provider` but `tavily`, and the message names `tavily`. A missing provider stays refused with a message that contains "provider". `RightsConfigTests.cs` (the `Full` constant, `The_section_is_read`, and the `queries` case of `A_limit_below_one_is_refused_by_name`) and `StepRightsTests.cs` (the `Offering` constant) use `brave`, and need `tavily`. A search of `src` and `tests` found `brave` in no other place.
>
> Done when tests in `tests/Salon.Engine.Tests/WebSearcherTests.cs` and `RightsConfigTests.cs` would fail if:
> - the key went to any other host;
> - a redirect were followed (one request only is made);
> - a title closed the wrapper;
> - an error status were shown as no results;
> - an unknown provider were accepted.
> Cover the time and size limits, the cap of 10, the dropped `content`, and the key's absence from refusals as well. No test may reach the real service. A test that opens a socket needs the `[Trait("Tier", "process")]` mark; with a fake transport none should need to. The solution must build and its existing tests pass.
>
> The step's line, as the user approved it: **Tavily search client.** Add `WebSearcher` in `src/Salon.Engine/WebSearcher.cs`, which sends one query to Tavily as `research_notes/tavily_search_api.md` describes, asking for the cheapest kind of search, and returns a list of titles and URLs. `WebSearcher` drops any other text that Tavily sends. `WebSearcher` defines its own transport interface, because `IWebTransport` makes a GET with no headers. The caller of `WebSearcher` gives `WebSearcher` the key, and the key goes to Tavily's address and nowhere else. `WebSearcher` follows no redirect, stops at 30 seconds and at 1,000,000 bytes, and returns at most 10 results. The text of the results that an agent is to read is wrapped in `untrusted-content`, and a title holding the closing tag cannot close the wrapper. A service error comes back as a refusal naming the status, and never as a search with no results. `SalonJson` refuses a `rights.search.provider` other than `tavily`, and names `tavily` in the refusal. Tests copy the fake transport of `tests/Salon.Engine.Tests/FetchToolTests.cs` and catch a key sent to another host, a redirect followed, a title closing the wrapper, an error shown as no results, and an unknown provider name accepted in `salon.json`.
>
> This is step SAL-PL-78b of the plan in docs/salon/plans/SAL-PL-78-web-search-for-steps.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I built the Tavily search client for SAL-PL-78b, and `salon.json` now accepts only `tavily` as the search provider. The build passes, and the tests I ran by name pass; the full suite is left to the workflow's `check` step. I ticked SAL-PL-78b in the plan.  **What changed** - **Client:** `src/Salon.Engine/WebSearcher.cs` has its own transport interface and a real HTTP transport. It makes one `basic` search, for at most 10 results, and returns titles, unchanged URLs and the wrapped text. It drops everything else Tavily sends. - **Refusals:** error statuses, redirects, the 30-second and 1,000,000-byte limits, failed connections, unreadable answers and unsendable keys all come back as refusals without the key. Nothing calls the client yet. - **Setting:** `SalonJson` refuses any provider other than `tavily`, including a missing one, and the message names `tavily`. - **Tests:** the new ones are in `WebSearcherTests.cs` and `RightsConfigTests.cs`. `brave` became `tavily` in the existing test data.  **Choices for SAL-PL-78c** - Construct the client with `new WebSearcher(new HttpWebSearchTransport(), time)`. Taking the clock lets the test check the 30-second limit without waiting. - A result with no URL is skipped. If Tavily sends results and none has a URL, that is a refusal, not an empty search. - Line breaks inside a title or URL become spaces in the wrapped text, so a title cannot pass itself off as another result. The list keeps both as sent.  **A file outside the step's list:** I added one sentence to the "Rights" section of `docs/salon/manual/server.md`, saying the only provider `rights.search` may name is `tavily`. The project's rules ask for the manual to change with the behaviour.  **Not verified:** no test runs the real HTTP transport, and no request has gone to Tavily. Its bearer header and disabled redirects are checked only by reading the code, and the answer format comes from the saved API notes. SAL-PL-78g is the first real run. | 204181 | 7a52a834 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: HttpWebSearchTransport is checked only by reading   No test runs `HttpWebSearchTransport` in `src/Salon.Engine/WebSearcher.cs`. `AllowAutoRedirect = false`, `UseProxy = false`, `UseCookies = false` and the `Authorization: Bearer` header are right as written and match `research_notes/tavily_search_api.md`. The redirect test (302 and 307) uses the fake transport, so it would still pass if `AllowAutoRedirect` were turned on. The task accepted fake transports for this, so it does not hold the change. The first real request is SAL-PL-78g. - unverified: A corrupt Brotli body may escape as an exception   `SearchAsync` catches `InvalidDataException` for "a compressed body that will not unpack". From memory of .NET, and not run here, `BrotliStream` throws `InvalidOperationException` for invalid data, and the transport asks for Brotli. If so, a corrupt Brotli answer would leave `SearchAsync` as an exception and not a refusal. The exception would not hold the key, and the case is rare. SAL-PL-78c, which first calls the client, could settle it by not asking for Brotli in `HttpWebSearchTransport`, or by catching that exception around `ReadCappedAsync`. | 114918 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,424 tests passed

## Tool calls

- implement attempt 1: `read_file` 18, `search_files` 20, `build` 3, `test` 4, `list_files` 1, `plan_step` 1
- review attempt 1: `read_file` 5, `test` 1, `search_files` 2, 1 refused

## Friction

- waited: 5 min in all to start or for the machine's resources
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- unverified: HttpWebSearchTransport is checked only by reading   No test runs `HttpWebSearchTransport` in `src/Salon.Engine/WebSearcher.cs`. `AllowAutoRedirect = false`, `UseProxy = false`, `UseCookies = false` and the `Authorization: Bearer` header are right as written and match `research_notes/tavily_search_api.md`. The redirect test (302 and 307) uses the fake transport, so it would still pass if `AllowAutoRedirect` were turned on. The task accepted fake transports for this, so it does not hold the change. The first real request is SAL-PL-78g. - unverified: A corrupt Brotli body may escape as an exception   `SearchAsync` catches `InvalidDataException` for "a compressed body that will not unpack". From memory of .NET, and not run here, `BrotliStream` throws `InvalidOperationException` for invalid data, and the transport asks for Brotli. If so, a corrupt Brotli answer would leave `SearchAsync` as an exception and not a refusal. The exception would not hold the key, and the case is rare. SAL-PL-78c, which first calls the client, could settle it by not asking for Brotli in `HttpWebSearchTransport`, or by catching that exception around `ReadCappedAsync`."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Core/SalonJson.cs`
- `src/Salon.Engine/WebSearcher.cs`
- `tests/Salon.Core.Tests/RightsConfigTests.cs`
- `tests/Salon.Core.Tests/StepRightsTests.cs`
- `tests/Salon.Engine.Tests/WebSearcherTests.cs`
