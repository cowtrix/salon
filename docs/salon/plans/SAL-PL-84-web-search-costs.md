# The Usage page shows what web searches cost

The task SAL-TK-870 asks, on 25 December 2026, for "a plan for how salon shows the
person what web searches cost". The task is also the trial run of SAL-PL-78g, the first
real use of `search` and `fetch`.

This document is a draft. Choices 90 and 91 of SAL-TK-870 are with the person, and the
steps are written once both are answered.

Territory: src/Salon.Core/**, src/Salon.Engine/**, src/Salon.Host/**, src/Salon.UI/**, tests/**, docs/salon/manual/page.md, docs/salon/manual/server.md, docs/salon/styles/layout.md

Icon: 🧾

## What is there already

- `WebSearcher` (`src/Salon.Engine/WebSearcher.cs`) sends one `POST` to
  `https://api.tavily.com/search` with `search_depth` `basic`. The request does not send
  `include_usage`, and the answer is read for `results[].url` and `title` only.
  `IWebSearchTransport` can only `POST`.
- `StepTools.SearchAsync` (`src/Salon.Engine/StepTools.cs`) refuses a search before it
  is sent where the step lacks the right, the query is not one or is too long, the
  step's number of queries is used up, or no key is set. Otherwise the method writes
  `ToolCallStarted` before the request and `ToolCallFinished` after the request, as
  completed, failed or stopped.
- `TaskState.Searches` (`src/Salon.Core/TaskState.cs`) counts per step the searches
  sent over all attempts, from `ToolCallStarted`. A refused search is not counted. A
  failed or stopped search is counted.
- The key is read from `SALON_SEARCH_KEY` and given to the drivers that run steps.
  `rights.search` in `salon.json` (`SearchConfig`) holds a provider and a number of
  queries, and no price.
- The Usage page (`src/Salon.UI/Pages/UsagePage.razor`, `src/Salon.UI/Usage.cs`,
  `src/Salon.Host/UsageFeed.cs`) shows tokens only. A page with no tokens shows "No
  tokens reported yet." and no panel. The totals come from the logs of this machine.
- A task's facts (`src/Salon.UI/Components/TaskFacts.razor`, "Usage") show "Tokens".

## What the web says

All pages were read on 25 December 2026 with `fetch`. Quoted words are the page's own,
without its Markdown marks.

### The price of a search and of a credit

Page: <https://docs.tavily.com/documentation/api-credits.md>

- "Basic Search (`basic`): Each request costs 1 API credit." An advanced search costs
  "2 API credits".
- "Pay-as-you-go: $0.008 per credit (allows you to be charged per credit once your
  plan's credit limit is reached)."
- "Monthly plans: $0.0075 - $0.005 per credit"
- The page's table of plans, copied as figures:

  | Plan | Credits a month | Price a month | Price a credit |
  |---|---|---|---|
  | Researcher | 1,000 | free | |
  | Project | 4,000 | $30 | $0.0075 |
  | Bootstrap | 15,000 | $100 | $0.0067 |
  | Startup | 38,000 | $220 | $0.0058 |
  | Growth | 100,000 | $500 | $0.005 |
  | Pay as you go | per use | | $0.008 |

  The table also names an Enterprise plan with custom pricing.

Page: <https://help.tavily.com/articles/8298987937-billing-credits-usage-limits>

- "a basic search uses 1 credit and an advanced search uses 2."
- "existing customers get advance notice of any self-serve price change"

### The free allowance and when the allowance renews

- <https://docs.tavily.com/documentation/api-credits.md>: "You get 1,000 free API
  Credits every month. No credit card required."
- <https://help.tavily.com/articles/3116968635-when-do-my-monthly-api-credits-reset>:
  "Your API credits reset on the first day of each month, regardless of the billing
  date."
- <https://help.tavily.com/articles/6846808029-understanding-api-credits-reset>: "This
  reset happens on a calendar-based schedule, which means it is not tied to your billing
  cycle."
- <https://help.tavily.com/articles/3950309978>: "For Pay-As-You-Go users, credits reset
  on the first day of every calendar month."
- The time zone of the reset: not found. Tried the three help pages above and
  <https://docs.tavily.com/faq/faq.md>.

### What the API reports

A search's answer reports what that search used, not what is left.

Page: <https://docs.tavily.com/documentation/api-reference/endpoint/search.md>

- `include_usage`: "Whether to include credit usage information in the response.",
  default `false`.
- `usage`: "Credit usage details for the request.", with the example `credits: 1`.
- Status 432 is "Key limit or Plan Limit exceeded" and status 433 is "PayGo limit
  exceeded".

A request of its own reports what is used and the limit, for the key and for the
account.

Page: <https://docs.tavily.com/documentation/api-reference/endpoint/usage.md>

- "Get API key and account usage details": `GET /usage` on `https://api.tavily.com/`,
  with "Bearer authentication header in the form Bearer <token>, where <token> is your
  Tavily API key". An `X-Project-ID` header is optional.
- `key.usage`: "Total credits used for this API key during the current billing cycle"
- `key.limit`: "Usage limit for the API key. Returns null if unlimited"
- `key.search_usage`: "Search endpoint credits used for this API key during the current
  billing cycle"
- `account.current_plan`: "The current subscription plan name"
- `account.plan_usage`: "Total credits used for this plan during the current billing
  cycle"
- `account.plan_limit`: "Usage limit for the current plan"
- `account.paygo_usage`: "Current pay-as-you-go usage count"
- `account.paygo_limit`: "Pay-as-you-go usage limit"
- The page lists the answers 200, 401 and 429.

The page says "current billing cycle", and the help pages above say that credits reset
on the first day of the month regardless of the billing date. No page read says which of
the two the figures of `/usage` count from.

Page: <https://docs.tavily.com/documentation/rate-limits.md>

- "The usage endpoint has a separate rate limit of 10 requests per 10 minutes."
- "All API keys in the same organization or account share one limit"

### Not found

- Whether asking `/usage` costs credits. Tried the usage, rate limits and credits pages.
- Whether a search that failed, timed out or was stopped is charged. Tried the credits
  page and the billing help page. The billing help page asks that very question and
  answers: "Tavily's credits documentation at docs.tavily.com explains how requests are
  billed, and you can check per-request usage in your dashboard. If you think you were
  charged for a failed request, contact support@tavily.com." The credits page says so
  of failed Extract and Map requests, and says nothing of the kind for Search.

### Compared with `research_notes/tavily_search_api.md`

The note of 24 December 2026 agrees with the pages on 1 credit for a basic search, 1,000
free credits a month, $0.008 a credit, the field `include_usage` and the shared rate
limit. The note is silent on the prices of the monthly plans, the reset on the first of
the month, `GET /usage`, and the limit on asking `GET /usage`. No difference was found.

## Decided

- SAL-TK-870, 25 December 2026: "salon shows the person what web searches cost", and
  "Do not add one unasked" of a warning or a limit. No warning and no limit is planned.
- SAL-PL-78, "Decided": Tavily is the one provider, the key is the environment variable
  `SALON_SEARCH_KEY`, and salon writes the key nowhere.

## Open

- Choice 90 of SAL-TK-870: what salon shows. The steps wait on the answer.
- Choice 91 of SAL-TK-870: where the figures are shown and over which period. The steps
  wait on the answer.

## Steps

The steps are written once choices 90 and 91 are answered.
