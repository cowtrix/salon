---
plan: SAL-PL-84
outcome: landed
approved: 2026-12-25T03:37:37Z
ended: 2026-12-25T06:14:35Z
branch: sal/pl-84
into: main
base: 2cb5a75395d699d2e27c4a84812daea88886913a
tokens: 1384111
budget: 2276063
---

# Plan SAL-PL-84

Landed: its last gate, e, landed in main. At that landing these waited on the person to be marked done: SAL-PL-84f.

## Steps

- **a** **Searches on Usage and in task facts.** `TaskView` in `src/Salon.Core/TaskView.cs` holds the time of each search sent, taken from `ToolCallStarted` with `Rights.SearchTool`, and keeps the times in `WithoutLogs`. The Usage page gains a panel "Web searches" after "By day", which lists for each repository the searches in the range of Today, 7 days or All, with a total, over every task, archived or not. The panel is drawn where the range holds a search, also where no tokens were reported. `TaskFacts.razor` shows "Searches" beside "Tokens" for a task that sent a search, counted over all attempts. A task that sent none has no "Searches" line. "Searches" stands under "Usage" in the opened facts, and the folded line keeps workflow, branch and start time, as "The right-hand column" of `docs/salon/styles/layout.md` says. The scene `usage` of `src/Salon.Mock/Scenes.cs` gets tasks that searched, and the step looks at the page. The entry "Usage" of `docs/salon/manual/page.md` says what the panel counts, and that a failed or stopped search is counted and a refused one is not. The line on the scene `usage` under "`serve --mock <scene>`" in `page.md` names the tasks that searched. The "Usage" section of `docs/salon/styles/layout.md` names web searches among the figures that the range filters. A test of `TaskView` copies the logs of `tests/Salon.Core.Tests/AttemptEvidenceTests.cs` and catches a refused search counted and a failed or stopped search left out. Tests of the page copy `tests/Salon.UI.Tests/UsagePageTests.cs` and catch a search shown in the wrong range, a search of an archived task left out, and a "Searches" line on a task that did not search.
  Size: unmarked. SAL-TK-876 (352,225 weighted tokens): merged.
- **b** **Search counts land.** Approve when the Usage page shows the searches of each repository for Today, 7 days and All, and the facts of a task that searched show how many searches the task sent. Salon asks Tavily nothing new at this gate.
  Landed 2026-12-25T04:58:42Z.
- **c** **Tavily usage client.** `src/Salon.Engine/SearchUsageReader.cs` sends one `GET` to `https://api.tavily.com/usage` with the key as bearer token, and defines its own transport interface and HTTP transport, because `IWebSearchTransport` only posts. The reader returns `key.usage`, `key.limit`, `account.plan_usage`, `account.plan_limit`, `account.paygo_usage` and `account.paygo_limit` as "What the web says" quotes them. A figure that is absent stays absent, and a `key.limit` of null means no limit. The reader follows no redirect, stops at 30 seconds and at 1,000,000 bytes, as `WebSearcher` does, and may share that code with `WebSearcher`. A status other than 200, an answer that is not the JSON expected and a key that cannot be sent in a header come back as a refusal, never as figures. No result and no refusal holds the key. Tests copy the fake transport of `tests/Salon.Engine.Tests/WebSearcherTests.cs` and catch a key sent to another host, a redirect followed, an absent figure read as 0, an error status read as figures, and the key quoted in a refusal.
  Size: small. SAL-TK-878 (176,812 weighted tokens): merged.
- **d** **Tavily's figures on the Usage page.** `src/Salon.UI/Usage.cs` defines an interface for a feed of Tavily's figures, and `OptionalParts.cs` offers the feed to the page. `src/Salon.Host/SearchUsageFeed.cs` implements the feed over the reader of SAL-PL-84c. The feed asks Tavily only when the Usage page is opened, at most once in 5 minutes whether the ask succeeded or not, and never two asks at once. The feed is not a `HeldFeed`, which reads every 2 seconds. `ServeAsync` in `src/Salon.Cli/Program.cs` reads `SALON_SEARCH_KEY` through `Variables` and registers the key for `HostApp`, only where the key is set and not blank. The type that carries the key is not a `record`, so that no printing of the type shows the key. The key is written to no log or file and is not sent to the browser. The Usage page shows a panel "Reported by Tavily" after "This period" and before the range, also where no tokens were reported, with credits used and the limit for this key, for the account's plan and, where "The author's choices" say so, for pay-as-you-go, and with the age of the figures. The page is drawn without waiting for Tavily, and "The author's choices" say what the page shows where an answer is missing or failed. A server with no key shows no such panel. `MockWorld` implements the new feed, the method `Usage` of `src/Salon.Mock/Scenes.cs` gives the scene `usage` made-up figures of Tavily's through `MockWorld`, and the step looks at the page. The line on the scene `usage` under "`serve --mock <scene>`" in `docs/salon/manual/page.md` names the figures. The entry "Usage" of `docs/salon/manual/page.md` says that these figures are Tavily's, of the key and the account, how they differ from the count of searches, and what the age means. The "Usage" section of `docs/salon/styles/layout.md` says where the panel stands, and that the panel does not follow the range. "Rights" in `docs/salon/manual/server.md` says that the server sends the key to Tavily's usage address when the Usage page is opened. Tests of the feed, in the first tier with a fake transport and a fake clock, catch a second ask within 5 minutes, also after a failure, an ask made while no page is open, and figures lost or shown with a new age after a failed ask. Tests of the page copy `tests/Salon.UI.Tests/UsagePageTests.cs` and catch an absent figure shown as 0 and a panel drawn for a server with no key.
  Size: unmarked. SAL-TK-880 (375,004 weighted tokens): merged.
- **e** **Tavily's figures land.** Approve when the Usage page of a server with a key shows Tavily's credits used and limits, marked as Tavily's, with their age. The tests use a fake Tavily, so no real request to the usage address has been made.
  Landed 2026-12-25T06:14:35Z.
- **f** **Compare figures with Tavily's dashboard.** With a build installed that holds SAL-PL-84e and `SALON_SEARCH_KEY` set, open the Usage page and compare "Reported by Tavily" with the dashboard of the Tavily account. See which period the dashboard gives for the same figures. Open the page again after 5 minutes with no search in between, and see whether the credits used rose.
  Not done.

## Mends

- SAL-TK-885: merged.

## Landings

- 2026-12-25T04:25:36Z gate b: checks at 22cc36364c7f. Carried, not run there: 'build' passed at 22cc36364c7f (0 paths changed since); 'test' passed at 22cc36364c7f (0 paths changed since).
- 2026-12-25T04:58:35Z gate b: choice g answered by cowtrix: option a, ""No tokens in this range.""
- 2026-12-25T04:58:36Z gate b: approved by cowtrix.
- 2026-12-25T04:58:42Z gate b: landed.
- 2026-12-25T05:52:17Z gate e: checks at fdaf76bde6b5. Carried, not run there: 'build' passed at fdaf76bde6b5 (0 paths changed since); 'test' passed at fdaf76bde6b5 (0 paths changed since).
- 2026-12-25T06:14:28Z gate e: approved by cowtrix.
- 2026-12-25T06:14:35Z gate e: landed.

## Carried after taking in

- 2026-12-25T04:59:46Z checks at 1675574fd8f0. No check was run there. Carried: 'build' passed at 22cc36364c7f (9 paths changed since); 'test' passed at 22cc36364c7f (9 paths changed since).

## Carried after a task's merge

- 2026-12-25T04:01:54Z checks of task 20261225-1439-reviewed's merge at 08fcfa0f28a4. No check was run there. Carried: 'build' passed at 132a36879cc7 in task 20261225-1439-reviewed's check step (2 paths changed since); 'test' passed at 132a36879cc7 in task 20261225-1439-reviewed's check step (2 paths changed since).
- 2026-12-25T05:10:04Z checks of task 20261225-1600-reviewed's merge at 11623c97db3a. No check was run there. Carried: 'build' passed at c230b60b115b in task 20261225-1600-reviewed's check step (2 paths changed since); 'test' passed at c230b60b115b in task 20261225-1600-reviewed's check step (2 paths changed since).
- 2026-12-25T05:28:22Z checks of task 20261225-1611-reviewed's merge at 7f4f8f7eb9dc. No check was run there. Carried: 'build' passed at 6abdcfa09849 in task 20261225-1611-reviewed's check step (2 paths changed since); 'test' passed at 6abdcfa09849 in task 20261225-1611-reviewed's check step (2 paths changed since).
- 2026-12-25T05:41:57Z checks of task 20261225-1628-reviewed's merge at fdaf76bde6b5. No check was run there. Carried: 'build' passed at 61aa3e6b63ff in task 20261225-1628-reviewed's check step (2 paths changed since); 'test' passed at 61aa3e6b63ff in task 20261225-1628-reviewed's check step (2 paths changed since).

## Escalations

Nothing went above the plan's owner.

## Budget

1,384,111 of 2,276,063 weighted tokens used: 1,056,913 by its tasks, 327,198 by its owner's turns.
- Approved with 2,276,063 weighted tokens by cowtrix.

## Friction

- The checks for the landing at gate b were stopped: the branch moved from 08fcfa0f28a4 to 22cc36364c7f.
- main conflicted with the plan's branch in src/Salon.Host/HostApp.cs, src/Salon.UI/OptionalParts.cs.

By task, as each task's log shows it:

- SAL-TK-876: refused 2, waited 1, review finding 1.
- SAL-TK-878: review finding 1.
- SAL-TK-880: refused 1, review finding 1.
- SAL-TK-885: none.
