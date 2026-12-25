# Web searches counted on Usage, with Tavily's own credit figures

The task SAL-TK-870 asks, on 25 December 2026, for "a plan for how salon shows the
person what web searches cost". The Usage page and a task's facts show the number of
searches salon sent. The Usage page also shows the credits used and the limit that Tavily
reports. The task is also the trial run of SAL-PL-78g, the first real use of `search` and
`fetch`.

Territory: src/Salon.Core/**, src/Salon.Engine/**, src/Salon.Host/**, src/Salon.Cli/**, src/Salon.UI/**, src/Salon.Mock/**, tests/**, docs/salon/manual/page.md, docs/salon/manual/server.md, docs/salon/styles/layout.md

Display title: Web search usage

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
- `src/Salon.Cli/Program.cs` reads `SALON_SEARCH_KEY` where it makes a driver that runs
  steps. `ServeAsync`, in the same file, registers nothing for the server that holds the
  key. `rights.search` in `salon.json` (`SearchConfig`) holds a provider and a number of
  queries, and no price.
- `TaskView` (`src/Salon.Core/TaskView.cs`) holds `Spending`, every report of tokens with
  its time, and holds no list of searches. `Usage.Entries` (`src/Salon.UI/Usage.cs`) takes
  the spending of every task, archived or not, and of every Desk.
- The Usage page (`src/Salon.UI/Pages/UsagePage.razor`) shows "This period", then Today,
  7 days and All, then the figures by model, by repository and by day, then "Passed on
  rerun". Every figure of spending is in tokens. With no tokens reported, the page shows
  "No tokens reported yet." and "Passed on rerun".
- The page gets what tasks do not hold through `IUsageFeed`, which `UsageFeed`
  (`src/Salon.Host/UsageFeed.cs`), `MockWorld` and the fake of
  `tests/Salon.UI.Tests/UsagePageTests.cs` implement. `UsageFeed` is a `HeldFeed`, which
  reads again every 2 seconds.
- `HostApp.Build` (`src/Salon.Host/HostApp.cs`) registers a part of the server where the
  program registered what the part needs, such as `DataFolder`.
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
- **Choice 90 of SAL-TK-870: What salon shows about searches.** The person, 25 December
  2026, took option b, "Searches and Tavily's usage": the number of searches salon sent,
  and "Also shows Tavily's own figures: credits used and the limit, for the key and the
  account. When Usage is opened, the server sends SALON_SEARCH_KEY to
  api.tavily.com/usage, which Tavily limits to 10 asks in 10 minutes." The option also
  said that no page read says whether asking costs credits. The person said: "Tavily
  allows 10 usage checks in 10 minutes, so keep the last answer for a few minutes, show
  how old it is, and label the figures as Tavily's own."
- **Choice 91 of SAL-TK-870: Where the figures are shown.** The person, 25 December 2026,
  took option b, "Usage page and each task": "The same panel, plus a 'Searches' line
  beside 'Tokens' in the facts of a task that searched." The panel is the one of option a:
  "A 'Web searches' panel by repository that follows Today, 7 days and All, like the token
  figures. Tavily's own figures, if wanted, stand apart and are marked as Tavily's, since
  its month is not salon's range."
- **SAL-PL-84g: What should the Usage page say where….** Option a (cowtrix, 2026-12-25): ""No tokens
  in this range."". Leads to: SAL-PL-84d, which changes the same page, also changes this sentence.
  It then matches "No tokens reported yet."

## The author's choices

- **No money, price or allowance.** Choice 90 took no estimate in money, so salon keeps no
  price and no allowance, and nothing has to be corrected when Tavily changes a price. The
  limit on the page is the one Tavily reports.
- **What is counted.** A search is counted when salon sends it, which is when
  `ToolCallStarted` is on the task's log. A search that failed or was stopped is counted. A
  search that salon refused is not counted. The page calls the figure "Searches" and never
  credits or cost, because no page read says whether Tavily charges a failed or stopped
  search. In one case the count is too high: `WebSearcher` refuses a key that cannot be sent
  in a header after `ToolCallStarted` is written.
- **No `include_usage`.** A search's answer can report its own credits. Salon does not ask,
  because a basic search costs 1 credit, and Tavily's figures of choice 90 show the credits
  used. The one request of `WebSearcher` stays as it is.
- **What is left is not calculated.** The page shows Tavily's "used" and "limit" side by
  side. A figure that Tavily did not send is shown as no value, never as 0.
- **Pay-as-you-go.** A pay-as-you-go line is shown where Tavily reports pay-as-you-go use
  above 0 or a pay-as-you-go limit, because those credits are part of what the account used.
- **A few minutes is 5 minutes.** The server asks at most once in 5 minutes, whether the ask
  succeeded or failed. One server then asks at most twice in 10 minutes, under Tavily's 10.
- **The age.** The page gives the age of the figures, such as "3 min ago", and the age on
  an open page stays true. Only opening the Usage page asks Tavily. A page left open does not
  ask again.
- **A missing or failed answer.** The page is drawn without waiting for Tavily. Where no
  answer has ever come, the panel says "Cannot be read.", as "Passed on rerun" does. Where
  the last ask failed and an earlier one succeeded, the earlier figures stay with their age,
  and the panel says that the last ask failed.
- **Who asks.** A server with `SALON_SEARCH_KEY` set asks, whether or not a repository
  offers `search`, because the figures are of the key and the account and of no repository.
  A server with no key shows no panel of Tavily's figures and no words about it.
- **Where Tavily's panel stands.** The panel is headed "Reported by Tavily", stands after
  "This period" and before Today, 7 days and All, and names no period. The panel does not
  follow the range.
- **A first stretch.** The count of searches needs no request to Tavily and is useful alone,
  so it lands at a gate of its own before the work on Tavily's figures.

## Open

- **The period of Tavily's figures.** The usage page says "current billing cycle", and the
  help pages say that credits reset on the first of the month. SAL-PL-84f compares the
  figures with Tavily's dashboard. No work waits, because the page names no period.
- **Whether asking `/usage` costs credits.** SAL-PL-84f looks for it. No work waits,
  because the person chose choice 90 knowing that no page read says so.

## Steps

- [x] [[a]] {by SAL-TK-876} **Searches on Usage and in task facts.** `TaskView` in `src/Salon.Core/TaskView.cs` holds the time of each search sent, taken from `ToolCallStarted` with `Rights.SearchTool`, and keeps the times in `WithoutLogs`. The Usage page gains a panel "Web searches" after "By day", which lists for each repository the searches in the range of Today, 7 days or All, with a total, over every task, archived or not. The panel is drawn where the range holds a search, also where no tokens were reported. `TaskFacts.razor` shows "Searches" beside "Tokens" for a task that sent a search, counted over all attempts. A task that sent none has no "Searches" line. "Searches" stands under "Usage" in the opened facts, and the folded line keeps workflow, branch and start time, as "The right-hand column" of `docs/salon/styles/layout.md` says. The scene `usage` of `src/Salon.Mock/Scenes.cs` gets tasks that searched, and the step looks at the page. The entry "Usage" of `docs/salon/manual/page.md` says what the panel counts, and that a failed or stopped search is counted and a refused one is not. The line on the scene `usage` under "`serve --mock <scene>`" in `page.md` names the tasks that searched. The "Usage" section of `docs/salon/styles/layout.md` names web searches among the figures that the range filters. A test of `TaskView` copies the logs of `tests/Salon.Core.Tests/AttemptEvidenceTests.cs` and catches a refused search counted and a failed or stopped search left out. Tests of the page copy `tests/Salon.UI.Tests/UsagePageTests.cs` and catch a search shown in the wrong range, a search of an archived task left out, and a "Searches" line on a task that did not search.
  - Files: `src/Salon.Core/TaskView.cs`, `src/Salon.UI/Usage.cs`, `src/Salon.UI/Pages/UsagePage.razor`, `src/Salon.UI/Components/TaskFacts.razor`, `src/Salon.Mock/Scenes.cs`, `tests/Salon.Core.Tests/TaskViewSearchTests.cs`, `tests/Salon.UI.Tests/UsagePageTests.cs`, `tests/Salon.UI.Tests/PageTests.cs`, `docs/salon/manual/page.md`, `docs/salon/styles/layout.md`
  - Same file: The steps of SAL-PL-79 change decisions, paired devices, lost connections and notices, and the steps of SAL-PL-81 change the conversation view, its cards and `PlanView`. None of those steps changes the searches of `TaskView`, the figures of the Usage page or the facts of a task.

- [x] [[b]] {after a; gate} **Search counts land.** Approve when the Usage page shows the searches of each repository for Today, 7 days and All, and the facts of a task that searched show how many searches the task sent. Salon asks Tavily nothing new at this gate.
  - Read: account of SAL-PL-84a

- [x] [[c]] {after b; by SAL-TK-878; small} **Tavily usage client.** `src/Salon.Engine/SearchUsageReader.cs` sends one `GET` to `https://api.tavily.com/usage` with the key as bearer token, and defines its own transport interface and HTTP transport, because `IWebSearchTransport` only posts. The reader returns `key.usage`, `key.limit`, `account.plan_usage`, `account.plan_limit`, `account.paygo_usage` and `account.paygo_limit` as "What the web says" quotes them. A figure that is absent stays absent, and a `key.limit` of null means no limit. The reader follows no redirect, stops at 30 seconds and at 1,000,000 bytes, as `WebSearcher` does, and may share that code with `WebSearcher`. A status other than 200, an answer that is not the JSON expected and a key that cannot be sent in a header come back as a refusal, never as figures. No result and no refusal holds the key. Tests copy the fake transport of `tests/Salon.Engine.Tests/WebSearcherTests.cs` and catch a key sent to another host, a redirect followed, an absent figure read as 0, an error status read as figures, and the key quoted in a refusal.
  - Files: `src/Salon.Engine/SearchUsageReader.cs`, `src/Salon.Engine/WebSearcher.cs`, `tests/Salon.Engine.Tests/SearchUsageReaderTests.cs`
  - Same file: `SAL-PL-79a` lists `tests/Salon.Engine.Tests/**` to test what a decision on a gate or a landing names. `SAL-PL-84c` adds `SearchUsageReaderTests.cs`, a new file of its own for the usage client, and changes no test that exists.

- [x] [[d]] {after c, g; by SAL-TK-880} **Tavily's figures on the Usage page.** `src/Salon.UI/Usage.cs` defines an interface for a feed of Tavily's figures, and `OptionalParts.cs` offers the feed to the page. `src/Salon.Host/SearchUsageFeed.cs` implements the feed over the reader of SAL-PL-84c. The feed asks Tavily only when the Usage page is opened, at most once in 5 minutes whether the ask succeeded or not, and never two asks at once. The feed is not a `HeldFeed`, which reads every 2 seconds. `ServeAsync` in `src/Salon.Cli/Program.cs` reads `SALON_SEARCH_KEY` through `Variables` and registers the key for `HostApp`, only where the key is set and not blank. The type that carries the key is not a `record`, so that no printing of the type shows the key. The key is written to no log or file and is not sent to the browser. The Usage page shows a panel "Reported by Tavily" after "This period" and before the range, also where no tokens were reported, with credits used and the limit for this key, for the account's plan and, where "The author's choices" say so, for pay-as-you-go, and with the age of the figures. The page is drawn without waiting for Tavily, and "The author's choices" say what the page shows where an answer is missing or failed. A server with no key shows no such panel. `MockWorld` implements the new feed, the method `Usage` of `src/Salon.Mock/Scenes.cs` gives the scene `usage` made-up figures of Tavily's through `MockWorld`, and the step looks at the page. The line on the scene `usage` under "`serve --mock <scene>`" in `docs/salon/manual/page.md` names the figures. The entry "Usage" of `docs/salon/manual/page.md` says that these figures are Tavily's, of the key and the account, how they differ from the count of searches, and what the age means. The "Usage" section of `docs/salon/styles/layout.md` says where the panel stands, and that the panel does not follow the range. "Rights" in `docs/salon/manual/server.md` says that the server sends the key to Tavily's usage address when the Usage page is opened. Tests of the feed, in the first tier with a fake transport and a fake clock, catch a second ask within 5 minutes, also after a failure, an ask made while no page is open, and figures lost or shown with a new age after a failed ask. Tests of the page copy `tests/Salon.UI.Tests/UsagePageTests.cs` and catch an absent figure shown as 0 and a panel drawn for a server with no key.
  - Files: `src/Salon.UI/Usage.cs`, `src/Salon.UI/OptionalParts.cs`, `src/Salon.UI/Pages/UsagePage.razor`, `src/Salon.Host/SearchUsageFeed.cs`, `src/Salon.Host/HostApp.cs`, `src/Salon.Cli/Program.cs`, `src/Salon.Mock/MockWorld.cs`, `src/Salon.Mock/Scenes.cs`, `tests/Salon.Host.Tests/SearchUsageFeedTests.cs`, `tests/Salon.UI.Tests/UsagePageTests.cs`, `docs/salon/manual/page.md`, `docs/salon/manual/server.md`, `docs/salon/styles/layout.md`
  - Same file: The steps of SAL-PL-79 and SAL-PL-81 change decisions, paired devices and conversations, not the figures of the Usage page, the usage feeds or the usage passages of `page.md` and `layout.md`. In `src/Salon.Mock`, SAL-PL-79a lists the whole folder for what a decision names, SAL-PL-81j removes the flags `Rowed` and `Inline` from the conversations and from the scenes `actions` and `long-conversation`, and SAL-PL-81m passes on the time of a gate's choices, while SAL-PL-84d changes the usage feed of `MockWorld` and the scene `usage`. SAL-PL-83e changes what an agent is given after a break, and reads no search key. In "Rights" of `server.md`, SAL-PL-84d adds to the line on the key, and SAL-PL-78h and SAL-PL-78j write of kept text and of `read_sources`.

- [ ] [[e]] {after d; gate} **Tavily's figures land.** Approve when the Usage page of a server with a key shows Tavily's credits used and limits, marked as Tavily's, with their age. The tests use a fake Tavily, so no real request to the usage address has been made.
  - Read: account of SAL-PL-84c
  - Read: account of SAL-PL-84d
  - Read: `docs/salon/manual/server.md`, "Rights"

- [ ] [[f]] {after e; human} **Compare figures with Tavily's dashboard.** With a build installed that holds SAL-PL-84e and `SALON_SEARCH_KEY` set, open the Usage page and compare "Reported by Tavily" with the dashboard of the Tavily account. See which period the dashboard gives for the same figures. Open the page again after 5 minutes with no search in between, and see whether the credits used rose.
- [x] [[g]] {at b; choice} What should the Usage page say where the chosen range holds web searches but no tokens? Today it says "Nothing spent in this range." directly above the "Web searches" panel.
  - a) (recommended) "No tokens in this range." | SAL-PL-84d, which changes the same page, also changes this sentence. It then matches "No tokens reported yet." | One sentence and its test
  - b) Keep "Nothing spent in this range." | The page stays as it is at this gate. A reader may take the sentence to include the searches listed below it. | One sentence and its test
  - Why: The sentence is about tokens only, and searches can now stand right below it.
