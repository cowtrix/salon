---
task: 20261225-1944-assembled
address: SAL-TK-892
workflow: assembled
stopped: gate
started: 2026-12-25T08:44:58Z
ended: 2026-12-25T08:56:16Z
branch: sal/tk-892
base: 79c4fc578ee9f33b8634bc49b0c34f024e9ce89a
tokens: 271731
by-model: claude-opus-5-6=81588, claude-sonnet-5-6=108555
budget: 0
---

# Task 20261225-1944-assembled

## Task

> A step with the right `search` gets titles and URLs, and reads a found URL with `fetch`. Two things make found pages hard to use: a found URL with a query string is refused, and a title alone says little of whether a page is worth one of the step's fetches.
>
> Where: `src/Salon.Engine/WebFetcher.cs` (`ParseUrl`, the redirect rules and `WebFetchRules.Found`), `src/Salon.Engine/WebSearcher.cs`, `SearchAsync` and `FetchAsync` in `src/Salon.Engine/StepTools.cs`, the `Fetch` and `Search` tools in `src/Salon.Tools.Mcp/McpToolServer.cs`, the agents' words in `src/Salon.Core/Texts/web-search.md` and `web-sources-review.md`, and "Rights" in `docs/salon/manual/server.md`.
>
> What is wanted:
>
> 1. `fetch` reads a URL with a query string where a `search` of the same step returned that URL, character for character. The ban on query strings keeps a step from putting what it knows into an address; a URL that the search service returned was not written by the step. A redirect of such a found URL may carry a query string too, where the rules for redirects of found URLs already allow its host. Every other URL with a query string is still refused, on a granted host and with any host granted, and so is a redirect of a URL that was not found. Credentials and local or private addresses are refused as before, for found URLs too, at the first request and at every redirect.
>
> 2. `search` gives a short extract with each result. Tavily returns one in the `content` field of each result at the search depth already used, so the request stays as it is. Give at most 300 characters of each, on one line, and nothing where the field is missing or is not text. An extract is untrusted as a title is: it cannot end the mark or start a line that passes for another result. It is kept in the file under `sources/` with the rest of the answer.
>
> 3. The words follow. web-search.md no longer says that a found URL with a query string is refused, and says that an extract helps to choose a page and is no source for a claim. web-sources-review.md says the same to the reviewer: a claim about what a page says still needs the kept text of a `fetch` of that page. The tools' descriptions and server.md say what now holds.
>
> Done when tests show: a found URL with a query string is read, and the same URL with one character changed is refused; a granted host's URL with a query string is refused where no search returned it; a redirect of a found URL to its own host with a query string is followed, and one to another host or a private address is refused; a hostile extract with line breaks and the closing mark stays inside its result. Follow `SearchThenFetchTests`, `WebFetcherTests` and `SearchToolTests` in `tests/Salon.Engine.Tests`, which use no network, and change those that hold the old rule for found URLs.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Both changes are in. The build passes, and the selected first-tier tests pass (187, none failed).  **What changed** - **Query strings:** `fetch` now reads a URL with a query string where the step's own `search` returned it, character for character. A redirect of a found URL may carry one too, to any host those redirect rules already allow. Every other query string is still refused, and so are credentials and private or local addresses. - **Extracts:** each `search` result now has an extract of at most 300 characters on one line. Runs of white space become one space, and the extract can't close the untrusted mark. A missing or unreadable `content` field gives no extract, and the rest of the search still works. - **Words:** `web-search.md`, `web-sources-review.md`, the `fetch` and `search` tool descriptions and "Rights" in `server.md` now say what holds. - **Tests:** they cover each case in your "done when" list. I changed the tests that held the old rule for found URLs. The retry test now uses a `localhost` URL to stop the fetch before it reaches the network.  **Two things you might notice** - **Not asked for:** the `source="…"` label on a fetched page now includes the query string. Without it, `view?id=1` and `view?id=2` would be labelled the same. - **Shorter log view:** the task's log still keeps only the first 4,000 characters of an answer, so with extracts a full set of results will often be cut there. The file under `sources/` and the log's list of found URLs stay whole.  **Not verified:** I made no live Tavily search, so that the `basic` depth returns text in `content` rests on the task's statement. I did not run the `process` tier, as nothing that starts git, salon or a server changed. | 108555 | c00c7490 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: An extract can open its line with a result number   In `WebSearcher.Wrap`, `Quoted` writes the extract as a line of its own, three spaces and then the page's words. An extract whose text begins `2. Official guide https://evil.example/` therefore gives the line `   2. Official guide https://evil.example/`. The indent still sets it apart from a real result, whose number is at the start of the line, and `fetch` reads only the URLs in `Hits`, so nothing is opened by it. But ordinary pages also begin with numbered steps, and a reader may take the line for a result. A fixed word before the text, such as `Extract: `, would settle it. `An_extract_stays_on_one_line_inside_its_own_result` has the number only in the middle of the extract, so a row that begins with one would go with that change. - unverified: Tavily's `content` field was not seen in a real answer   No live search was made by the author or by me. That the `basic` depth sends text in `content` rests on the task's statement. If the field were absent, `WebSearcher` would give titles and URLs with no extract, as before. | 163176 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `B8ECC5D56FFAD58E`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,993 tests passed

## Tool calls

- implement attempt 1: `read_file` 11, `search_files` 9, `build` 1, `test` 1
- review attempt 1: `read_file` 9, `search_files` 12, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: An extract can open its line with a result number   In `WebSearcher.Wrap`, `Quoted` writes the extract as a line of its own, three spaces and then the page's words. An extract whose text begins `2. Official guide https://evil.example/` therefore gives the line `   2. Official guide https://evil.example/`. The indent still sets it apart from a real result, whose number is at the start of the line, and `fetch` reads only the URLs in `Hits`, so nothing is opened by it. But ordinary pages also begin with numbered steps, and a reader may take the line for a result. A fixed word before the text, such as `Extract: `, would settle it. `An_extract_stays_on_one_line_inside_its_own_result` has the number only in the middle of the extract, so a row that begins with one would go with that change. - unverified: Tavily's `content` field was not seen in a real answer   No live search was made by the author or by me. That the `basic` depth sends text in `content` rests on the task's statement. If the field were absent, `WebSearcher` would give titles and URLs with no extract, as before."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Core/Texts/web-search.md`
- `src/Salon.Core/Texts/web-sources-review.md`
- `src/Salon.Engine/WebFetcher.cs`
- `src/Salon.Engine/WebSearcher.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Engine.Tests/SearchThenFetchTests.cs`
- `tests/Salon.Engine.Tests/WebSearcherTests.cs`
