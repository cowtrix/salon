---
task: 20261225-1342-plan
address: SAL-TK-870
workflow: plan
stopped: gate
started: 2026-12-25T02:42:33Z
ended: 2026-12-25T03:26:01Z
branch: sal/tk-870
base: 6c72ecd7958effb2eb8895a97a6d1bfa828f63ff
tokens: 1206069
by-model: claude-opus-5-6=351002, claude-sonnet-5-6=504065
budget: 0
---

# Task 20261225-1342-plan

## Task

> Write a plan for how salon shows the person what web searches cost. This task is also the trial run of SAL-PL-78g (docs/salon/plans/SAL-PL-78-web-search-for-steps.md): the first real use of `search` and `fetch`. So look the facts below up on the web, although a saved note holds some of them.
>
> WHAT TO LOOK UP, with `search`, then `fetch` on the pages found. Prefer Tavily's own pages.
> 1. Tavily's current prices: what one basic search costs in credits, and what a credit costs, pay-as-you-go and on the monthly plans.
> 2. Its free monthly allowance, and when that allowance renews if a page says so.
> 3. Whether its API reports how much is left: by a field of a search's answer, by a request of its own, or not at all. If it does: the address, the fields, whether the figure is for the key or for the whole account, any limit on asking, and whether asking costs credits.
>
> HOW TO RECORD THEM. Put the facts in a section of the plan of their own. Give each fact the URL of the page it came from, the date read and the exact words relied on. A search result's title is not a source: cite only a page you fetched. Where no page you could read states a fact, write "not found" and what you tried. Do not fill a gap from memory. `research_notes/tavily_search_api.md` was read on 24 December 2026 and gives figures for cost and allowance and a field `include_usage`. Do not cite it as the source of a fact; compare with it, and say where it differs or is silent. The reviewer has no web access and can check only what the plan quotes. The person will check at least one fact against its page.
>
> QUERIES. A query leaves this machine. Put in it only general words about Tavily's pricing and API. Never put in the name of the person, of this project or repository, an email address, a path, a key, or text from the repository. You have 10 queries over all attempts, so plan them. `fetch` refuses a URL with a query string.
>
> WHAT THE PLAN IS TO SETTLE, asking the person where the choice is theirs:
> - What is shown: the number of searches, credits, money, what is left of the allowance, or some of these. Say which figures salon knows by itself (what it sent), which Tavily reports, and which are estimates from a price that can change. An estimate must not look like a reported figure.
> - Where it is shown: for example the Usage page, a task's facts, or both, and over which period. Tavily's month and salon's limit period are different things.
> - Where a price or an allowance is kept, if one is needed, and how it is corrected when Tavily changes it.
> - If the API reports what is left: when salon asks, what the page shows when the answer is missing or old, and that the key goes only to Tavily and is written nowhere.
> - What counts as a search that cost something, where a search was refused by salon, failed or was stopped.
> - Whether a warning or a limit is wanted. Do not add one unasked.
> Prefer a small first stretch that is useful alone. If the facts show that a count of searches is enough, say so and plan only that.
>
> WHERE TO START READING
> - `src/Salon.Engine/WebSearcher.cs`: the one request sent. It asks for a `basic` search and keeps only titles and URLs, so any usage in the answer is dropped today.
> - `src/Salon.Engine/StepTools.cs`, `SearchAsync`: where a search is counted and logged, with `ToolCallStarted` before it is sent and `ToolCallFinished` after.
> - `src/Salon.Core/TaskState.cs`, `Searches`: searches per step over all attempts, already replayed from the log. Refused calls are not in it.
> - `src/Salon.Core/SalonConfig.cs`, `SearchConfig`: what `rights.search` in `salon.json` holds today, a provider and a number of queries.
> - `src/Salon.UI/Pages/UsagePage.razor` and `src/Salon.UI/Usage.cs`: what the Usage page shows now, all of it in tokens.
> - `src/Salon.UI/Components/TaskFacts.razor`, "Usage": a task's tokens.
> - `docs/salon/styles/layout.md`, "Usage", and `docs/salon/manual/page.md`, the entry "Usage" and the entry before it on words that cost the reader: the rules a new figure must keep. A step that changes what the page shows also changes these.
> - `docs/salon/manual/server.md`, "Rights": what is said of `search` and its key.
>
> SETTLED ALREADY
> - Tavily is the one search provider, the key is the environment variable `SALON_SEARCH_KEY`, and salon writes it nowhere (SAL-PL-78, "Decided").
> - SAL-PL-78 is approved and unfinished. Do not edit it. Its step h changes `StepTools.cs` and "Rights" in `server.md`, and its step j also changes `StepTools.cs`. Where a step of the new plan touches the same files, order it after them with `after`, or say why the two do not meet.
>
> DONE WHEN the plan answers the three questions with a source for each fact, or says plainly that it was not found; settles the points above; and has steps with their files, their tests and a gate, that pass the plan check. At the end of your account, say how many queries and fetches you used, and what in `search` or `fetch` got in your way, since this is their first real run.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-6 (high) | asked: The web research is done and `docs/salon/plans/SAL-PL-84-web-search-costs.md` exists as a **draft with no steps**. It waits on two choices from you.  **What needs your answer**  \| Choice \| Question \| My recommendation \| \|---\|---\|---\| \| 90 \| What salon shows: its own search count, also Tavily's reported usage, or also a money estimate \| Count plus Tavily's usage \| \| 91 \| Where: the Usage page only, or also each task's facts \| Both \|  **What the pages say** (read 25 December 2026; URLs and quotes are in the plan)  - **Price:** a basic search costs 1 credit. Pay-as-you-go is $0.008 a credit, and monthly plans run from $0.0075 to $0.005. - **Free allowance:** 1,000 credits a month, renewing on the first of the month. - **What is left:** `GET /usage` reports credits used and the limit, for both the key and the account, at most 10 times in 10 minutes. A search's answer can also report what that search used.  **Not found on any page I read**  - Whether calling `/usage` costs credits. - Whether a failed, timed-out or stopped search is charged. - The time zone of the monthly reset.  The usage page also speaks of a "current billing cycle", while the help pages say credits reset on the first of the month whatever the billing date. I couldn't tell which period its figures cover.  **Compared with the research note:** I found no differences. The note says nothing about monthly plan prices, the reset date or `GET /usage`.  **Left undone:** the steps, their files, tests and gate. The draft isn't ready for the plan check, and I didn't run it.  **First real run of `search` and `fetch`:** I used 8 of 10 queries and made 12 fetch calls. Ten pages were read, one was too large to read, and one was correctly refused because no search had returned its URL yet. What got in the way:  - Tavily's help pages came back as raw HTML, tens of thousands of characters for a sentence or two. - The oversized page was saved to a file this step can't open, and `fetch` can't ask for part of a page. - Search results have no snippets, so finding which page holds a fact is guesswork. - `fetch` refuses the query strings that results often carry, which cost extra searches. | 215284 | d7b1a7fb |
| plan | 2 | claude-sonnet-5-6 (high) | passed: I've finished the plan in `docs/salon/plans/SAL-PL-84-web-search-costs.md`, built on your two answers.  **The plan**  \| Step \| What it does \| \|---\|---\| \| SAL-PL-84a \| Shows the number of searches salon sent: a "Web searches" panel on Usage (by repository, for Today, 7 days and All) and a "Searches" line in a task's facts \| \| SAL-PL-84b \| Gate: the search counts land, with no new request to Tavily \| \| SAL-PL-84c \| Adds the client for Tavily's `GET /usage` \| \| SAL-PL-84d \| Shows a "Reported by Tavily" panel with credits used and the limit, and how old the figures are \| \| SAL-PL-84e \| Gate: Tavily's figures land \| \| SAL-PL-84f \| You compare the figures with Tavily's dashboard \|  **Choices I made that you might change** - Salon asks Tavily at most once every 5 minutes, and only when you open Usage. - A search that failed or was stopped is counted; one salon refused is not. The page says "Searches", never credits or cost. - Tavily's panel sits below "This period" and doesn't follow Today, 7 days or All. - A server with no key shows no Tavily panel. - No money estimate, price, warning or limit is added. - I added SAL-PL-84f because no agent has called `/usage`, so only a real call can show that it works as documented.  **What Tavily's pages say** (read 25 December 2026; URLs and exact words are in the plan) - **Price:** a basic search costs 1 credit. Pay-as-you-go is $0.008 a credit, and monthly plans run from $0.0075 to $0.005. - **Free allowance:** 1,000 credits a month, renewing on the first of the month. - **What is left:** `GET /usage` reports credits used and the limit for the key and the account, at most 10 times in 10 minutes. A search's answer can also report what that search used. - **Compared with the research note:** I found no differences. The note says nothing about monthly plan prices, the reset date or `GET /usage`.  **Could not verify** - No page I read says whether calling `/usage` costs credits. - No page says whether a failed, timed-out or stopped search is charged. - The time zone of the monthly reset was not found. - The usage page says "current billing cycle", but the help pages say credits reset on the first of the month whatever the billing date. The plan names no period on the page. - I couldn't run the plan check; salon runs it next.  **First real run of `search` and `fetch`:** I used 8 of 10 queries and made 12 fetch calls, all in the earlier attempt. Ten pages were read, one was too large to read, and one was correctly refused because no search had returned its URL yet. What got in the way: - Help pages came back as raw HTML, tens of thousands of characters for a sentence or two. - The oversized page was saved to a file this step can't open, and `fetch` can't ask for part of a page. - Search results have no snippets, so finding which page holds a fact is guesswork. - `fetch` refuses the query strings that results often carry, which cost extra searches.  I also posted these problems on the project board for the owner of SAL-PL-78 and the Desk. No code was changed. | 157318 | 5caba345 |
| check | 1 | driver | failed: check failed: plans | 0 |  |
| plan | 3 | claude-sonnet-5-6 (high) | passed: I've finished the plan in `docs/salon/plans/SAL-PL-84-web-search-costs.md`, built on your two answers. The last plan check refused it because SAL-PL-84c shares a test folder with SAL-PL-79a and didn't say why that's safe. I added the reason: SAL-PL-84c only adds a new test file of its own.  **The plan**  \| Step \| What it does \| \|---\|---\| \| SAL-PL-84a \| Shows how many searches salon sent: a "Web searches" panel on Usage (by repository, for Today, 7 days and All) and a "Searches" line in a task's facts \| \| SAL-PL-84b \| Gate: the search counts land, with no new request to Tavily \| \| SAL-PL-84c \| Adds the client for Tavily's `GET /usage` \| \| SAL-PL-84d \| Shows a "Reported by Tavily" panel with credits used, the limit and how old the figures are \| \| SAL-PL-84e \| Gate: Tavily's figures land \| \| SAL-PL-84f \| You compare the figures with Tavily's dashboard \|  **Choices I made that you might change** - Salon asks Tavily at most once every 5 minutes, and only when you open Usage. - A search that failed or was stopped is counted; one that salon refused isn't. The page says "Searches", never credits or cost. - Tavily's panel sits below "This period" and doesn't follow Today, 7 days or All. - A server with no key shows no Tavily panel. - There's no money estimate, price setting, warning or limit. - I added SAL-PL-84f because no agent has called `/usage`, so only a real call can show that it works as documented.  **What Tavily's pages say** (read 25 December 2026; the plan has the URLs and exact words) - **Price:** a basic search costs 1 credit. Pay-as-you-go is $0.008 a credit, and monthly plans run from $0.0075 to $0.005. - **Free allowance:** 1,000 credits a month, renewing on the first of the month. - **What is left:** `GET /usage` reports credits used and the limit for the key and the account, at most 10 times in 10 minutes. A search's answer can also report what that search used. - **Compared with the research note:** I found no differences. The note says nothing about monthly plan prices, the reset date or `GET /usage`.  **Could not verify** - No page I read says whether calling `/usage` costs credits. - No page says whether a failed, timed-out or stopped search is charged. - I didn't find the time zone of the monthly reset. - The usage page says "current billing cycle", but the help pages say credits reset on the first of the month whatever the billing date. The plan names no period on the page. - I couldn't run the plan check here; salon runs it next. From reading the check's code, I expect the fix to clear it.  **First real run of `search` and `fetch`:** I used 8 of 10 queries and made 12 fetch calls, none in this attempt. Ten pages were read, one was too large to read, and one was correctly refused because no search had returned its URL yet. What got in the way: - Help pages came back as raw HTML, tens of thousands of characters for a sentence or two. - The oversized page was saved to a file this step can't open, and `fetch` can't ask for part of a page. - Search results have no snippets, so finding which page holds a fact is guesswork. - `fetch` refuses the query strings that results often carry, which cost extra searches.  I also posted these problems on the project board for the owner of SAL-PL-78 and the Desk. No code was changed. | 58767 | 6e4b2d87 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: SAL-PL-84a names no rule for a task's facts   SAL-PL-84a draws a "Searches" line in a task's facts (`TaskFacts.razor`), which stand in the right-hand column. The step names only the "Usage" section of `docs/salon/styles/layout.md`. That document also has a rule for the facts, under "The right-hand column": "A task's facts are one line below the toolbar: workflow, branch and start time. The line opens in place into the rest." The plan does not name this place's rule or show that it was checked, so a builder could put the count in the folded line.      Add a sentence to SAL-PL-84a: "Searches" stands under "Usage" in the opened facts, and the folded line keeps workflow, branch and start time, as "The right-hand column" of `docs/salon/styles/layout.md` says. - to fix: SAL-PL-84d leaves `Scenes.cs` out of `Files:`   SAL-PL-84d says that `MockWorld` gives the scene `usage` made-up figures of Tavily's, and lists `src/Salon.Mock/MockWorld.cs` alone. What belongs to that scene (its time zone, limits, Desk spending and unchanged passes) is set in the method `Usage` of `src/Salon.Mock/Scenes.cs`, through members of `MockWorld`. Giving figures to that one scene therefore changes `Scenes.cs` too.      Add `src/Salon.Mock/Scenes.cs` to the step's `Files:` item, and let its `Same file:` item cover the open steps of other plans that list the file, such as SAL-PL-79a and SAL-PL-81j. If every mock scene is to show the figures instead, say so in the step. - unverified: Quotations from Tavily's pages were not checked   This review had no access to the web, and `read_log` refused the log of SAL-TK-870 because the task's description does not cite it. The prices, the reset date, the fields of `GET /usage` and the limit of 10 requests in 10 minutes were therefore not compared with their pages. `research_notes/tavily_search_api.md` agrees on 1 credit a basic search, 1,000 free credits a month, $0.008 a credit, `include_usage` and the shared rate limit. It does not cover `GET /usage`. The two pages to open are https://docs.tavily.com/documentation/api-reference/endpoint/usage.md and https://docs.tavily.com/documentation/rate-limits.md, since SAL-PL-84c and SAL-PL-84d are built on them. - follow-up: Scene list in `page.md` may need the new figures   The list of mock scenes in `docs/salon/manual/page.md` (about line 609) says what the scene `usage` shows. SAL-PL-84a adds tasks that searched to the scene, and SAL-PL-84d adds Tavily's figures. Both steps already list `page.md`, but name only its entry "Usage". The builder can bring the scene's line up to date in the same change. | 445760 |  |
| plan | 4 | claude-sonnet-5-6 (high) | passed: I've fixed both gaps the review found in `docs/salon/plans/SAL-PL-84-web-search-costs.md`:  - **Task facts:** SAL-PL-84a now says "Searches" sits under "Usage" in the opened facts, and the folded line stays as it is. - **Scenes file:** SAL-PL-84d now lists `src/Salon.Mock/Scenes.cs` and says why it doesn't clash with other open plans. - **Scene list:** SAL-PL-84a and SAL-PL-84d now also update the `usage` scene's description in `page.md`.  **The plan**  \| Step \| What it does \| \|---\|---\| \| SAL-PL-84a \| Shows how many searches salon sent: a "Web searches" panel on Usage (by repository, for Today, 7 days and All) and a "Searches" line in a task's facts \| \| SAL-PL-84b \| Gate: the search counts land, with no new request to Tavily \| \| SAL-PL-84c \| Adds the client for Tavily's `GET /usage` \| \| SAL-PL-84d \| Shows a "Reported by Tavily" panel with credits used, the limit and how old the figures are \| \| SAL-PL-84e \| Gate: Tavily's figures land \| \| SAL-PL-84f \| You compare the figures with Tavily's dashboard \|  Your two choices, showing searches plus Tavily's usage, on the Usage page and each task, are recorded under "Decided".  **Choices I made that you might change** - Salon asks Tavily at most once every 5 minutes, and only when you open Usage. - A search that failed or was stopped is counted; one that salon refused isn't. The page says "Searches", never credits or cost. - Tavily's panel sits below "This period" and doesn't follow Today, 7 days or All. - A server with no key shows no Tavily panel. - There's no money estimate, price setting, warning or limit. - I added SAL-PL-84f because no agent has called `/usage`, so only a real call can show that it works as documented.  **What Tavily's pages say** (read 25 December 2026; the plan has the URLs and exact words) - **Price:** a basic search costs 1 credit. Pay-as-you-go is $0.008 a credit, and monthly plans run from $0.0075 to $0.005. - **Free allowance:** 1,000 credits a month, renewing on the first of the month. - **What is left:** `GET /usage` reports credits used and the limit for the key and the account, at most 10 times in 10 minutes. A search's answer can also report what that search used. - **Compared with the research note:** I found no differences. The note says nothing about monthly plan prices, the reset date or `GET /usage`.  **Could not verify** - No page I read says whether calling `/usage` costs credits. - No page says whether a failed, timed-out or stopped search is charged. - I didn't find the time zone of the monthly reset. - The usage page says "current billing cycle", but the help pages say credits reset on the first of the month whatever the billing date. The plan names no period on the page. - The reviewer had no web access, so nobody else has checked the quotes. When you check a fact, start with the [usage endpoint](https://docs.tavily.com/documentation/api-reference/endpoint/usage.md) or [rate limits](https://docs.tavily.com/documentation/rate-limits.md) page. - I couldn't run the plan check after these edits; salon runs it next.  **First real run of `search` and `fetch`:** I used 8 of 10 queries and made 12 fetch calls over all attempts, none in this one. Ten pages were read, one was too large to read, and one was correctly refused because no search had returned its URL yet. What got in the way: - Help pages came back as raw HTML, tens of thousands of characters for a sentence or two. - The oversized page was saved to a file this step can't open, and `fetch` can't ask for part of a page. - Search results have no snippets, so finding which page holds a fact is guesswork. - `fetch` refuses the query strings that results often carry, which cost extra searches.  No code was changed. | 72696 | 98275391 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: Quotes from Tavily's pages are still unchecked   This review has no web access, so the prices, the reset on the first of the month, the fields of `GET /usage` and its limit of 10 requests in 10 minutes were not compared with their pages. `research_notes/tavily_search_api.md` agrees on `include_usage` and does not cover `GET /usage`. The pages that matter most are https://docs.tavily.com/documentation/api-reference/endpoint/usage.md and https://docs.tavily.com/documentation/rate-limits.md, because SAL-PL-84c and SAL-PL-84d are built on them. The plan's first real call to that address is the person's, at SAL-PL-84f, after the gate SAL-PL-84e. - follow-up: SAL-PL-84a: `TaskFactsTests.cs` suits the facts' test   SAL-PL-84a lists `tests/Salon.UI.Tests/PageTests.cs`, whose test near line 203 reads the facts on a task's page. `tests/Salon.UI.Tests/TaskFactsTests.cs` renders `TaskFacts` by itself. A builder may find that the simpler place for the test that a task with no search has no "Searches" line. The plan need not change for this. | 256244 |  |

## Texts that judged

- review attempt 2: role `FEDD2CB87A00D9A5`, templates `1734C45C2D936A94`

## Rights granted

- plan attempt 1: `search`
- plan attempt 2: `search`
- plan attempt 3: `search`
- plan attempt 4: `search`

## Checks

- check attempt 1: `plans` exited 1
- check attempt 2: `plans` exited 0
- check attempt 3: `plans` exited 0

## Tool calls

- plan attempt 1: `read_file` 8, `search_files` 11, `search` 8, `fetch` 11, `plan_note` 1, 4 refused
- plan attempt 2: `list_files` 1, `read_file` 15, `search_files` 30, `plan_note` 1, `post` 1
- plan attempt 3: `list_files` 1, `search_files` 4, `read_file` 3, `read_board` 1, `plan_note` 1
- review attempt 1: `read_file` 26, `search_files` 22, 3 refused
- plan attempt 4: `list_files` 2, `read_file` 6, `search_files` 14, `plan_note` 1, 1 refused
- review attempt 2: `read_file` 18, `search_files` 22, 2 refused

## Session compressions

- plan attempt 1: 1
- review attempt 1: 1

## Loops

- check back to plan, iteration 1
- review back to plan, iteration 1

## Escalations

- plan: Step 'plan' holds the right 'search', and no search key is set. Set SALON_SEARCH_KEY and restart the server, then retry.

## What the human did

- had plan run, which was stopped before it ran

## Friction

- refused: plan attempt 1: `read_file` refused 2 times: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: plan attempt 1: `fetch` refused once: "No search of this step returned this URL, and the step does not hold 'web-read'. Give a URL exactly as search returned it."
- refused: plan attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- stopped: plan attempt 1: escalated: "Step 'plan' holds the right 'search', and no search key is set. Set SALON_SEARCH_KEY and restart the server, then retry."
- waited: plan attempt 1: the escalation stood under a minute until it was acted on
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `read_log` refused once: "The task's description does not cite SAL-TK-870, so its log is not given."
- refused: review attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: plan attempt 4: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 2: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- unverified: Quotes from Tavily's pages are still unchecked   This review has no web access, so the prices, the reset on the first of the month, the fields of `GET /usage` and its limit of 10 requests in 10 minutes were not compared with their pages. `research_notes/tavily_search_api.md` agrees on `include_usage` and does not cover `GET /usage`. The pages that matter most are https://docs.tavily.com/documentation/api-reference/endpoint/usage.md and https://docs.tavily.com/documentation/rate-limits.md, because SAL-PL-84c and SAL-PL-84d are built on them. The plan's first real call to that address is the person's, at SAL-PL-84f, after the gate SAL-PL-84e. - follow-up: SAL-PL-84a: `TaskFactsTests.cs` suits the facts' test   SAL-PL-84a lists `tests/Salon.UI.Tests/PageTests.cs`, whose test near line 203 reads the facts on a task's page. `tests/Salon.UI.Tests/TaskFactsTests.cs` renders `TaskFacts` by itself. A builder may find that the simpler place for the test that a task with no search has no "Searches" line. The plan need not change for this."

Said by agents, in their own words:

- plan attempt 1:
  > fetch gives Tavily help pages as raw HTML: tens of thousands of characters of CSS and script for two sentences. A large page was saved to a file the step cannot read, and fetch cannot ask for a part. Text extraction and paging would have spared many tokens.
- plan attempt 1:
  > search returns only titles and URLs, often with a query string fetch refuses, and fetch reads only URLs a search returned. It cost extra queries of the 10 to get a clean address of a known page. Snippets, and reading a returned URL with its query stripped, would have spared it.

## Files reported changed

- `docs/salon/plans/SAL-PL-84-web-search-costs.md`
