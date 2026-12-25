---
task: 20261225-1611-reviewed
address: SAL-TK-880
workflow: reviewed
steps: SAL-PL-84d
stopped: reviewed
started: 2026-12-25T05:11:48Z
ended: 2026-12-25T05:27:43Z
branch: sal/tk-880
base: 11623c97db3a4f459d83b0538343da72a5628281
tokens: 375004
by-model: claude-opus-5-6=92603, claude-sonnet-5-6=189798
budget: 0
---

# Task 20261225-1611-reviewed

## Task

> Read first, in `docs/salon/plans/SAL-PL-84-web-search-costs.md`: "The author's choices", which settles what the panel says in each case, and "What the API reports". The client and the count of searches are built and merged.
>
> The person has also decided choice SAL-PL-84g, on which this step waited: in `UsagePage.razor`, "Nothing spent in this range." becomes "No tokens in this range." `A_range_with_nothing_in_it_says_so_in_place_of_the_tables` in `UsagePageTests.cs` covers that place and checks no words today. Make it check them.
>
> Where to start:
> - `src/Salon.Engine/SearchUsageReader.cs`: `SearchUsageReader.ReadAsync`, `HttpSearchUsageTransport` and the record `SearchUsage`. In it, null means that Tavily gave no figure, and `KeyUnlimited` means that the key has no limit. A limit of none reads "None", as in "This period". A missing figure reads `Format.NoValue`. The figures are `decimal`, and `Format.Tokens` takes a `long`: do not drop a fraction silently.
> - `src/Salon.UI/Pages/UsagePage.razor`: `OnInitialized` and `OnDisposed` show how the page takes feeds and their `Changed`. "This period" is drawn only where tokens were reported. The new panel stands after that block and before the range selector, and does not depend on either.
> - `src/Salon.UI/Usage.cs`: `IUnchangedPassFeed` is the pattern for a small feed interface. `Salon.UI` does not name the engine's types there, so give the interface figures of its own.
> - `src/Salon.Host/HostApp.cs`: `Build` finds what the program registered with `Registers<T>`, and `AddServer` registers what depends on it. Its doc comment lists what the program may register: add the key's type.
> - `src/Salon.Cli/Program.cs`: the instance method `ServeAsync(int port)`. `_variables(Rights.SearchKeyVariable)` is how the key is read elsewhere in the file.
> - `src/Salon.UI/IPageClock.cs`, with `src/Salon.UI/Components/PlanDoingLine.razor` as the pattern for an age that moves on an open page: `Every` in `OnInitialized`, disposed of with the page. The tick only redraws. It never asks Tavily.
>
> Points that are easy to get wrong:
> - Pages are prerendered (`src/Salon.Host/Components/App.razor`), so opening Usage once runs `OnInitialized` twice, and several browsers may open it at the same moment. One ask must come of it. The feed is one for the server, and the check and the start of an ask must be one act under a lock.
> - The page tells the feed that it was opened, and that call returns at once. Reading the figures or subscribing must not ask. `Changed` is raised when the answer or the failure comes, so that the open page draws it.
> - The 5 minutes count from the ask. The age counts from the last answer that held figures, and a failed ask does not touch it.
> - While the very first ask is under way, nothing has failed yet, so do not say "Cannot be read." Say in a word or two that Tavily is being asked. "Cannot be read." is for a first ask that failed.
> - An ask must never end in an unobserved exception or leave the feed unable to ask again.
> - The key: hold it in a plain class whose `ToString` gives nothing of it. Log neither the key nor the class. The interface that the page sees holds no key.
> - `MockApp` in `Program.cs` hands one `MockWorld` to every scene. Only the scene `usage` has figures of Tavily's, so the other scenes must be as a server with no key and show no panel. Make up figures that show a used and a limit for key and plan, and pay-as-you-go. The scene's clock is `SceneClock`, and the age must read sensibly by it.
>
> Tests:
> - `tests/Salon.Host.Tests/SearchUsageFeedTests.cs`, first tier, so without the trait `Tier` that `UsageHostTests.cs` carries. For the transport, copy the fake in `tests/Salon.Engine.Tests/SearchUsageReaderTests.cs`. `HandTime` is in `tests/Salon.Engine.Tests/HandTime.cs`, and `Salon.Host.Tests.csproj` does not link it yet: add a `Compile Include` beside the others there. Besides what the step's line names, cover two openings at once giving one ask, and an opening after 5 minutes asking again.
> - `UsagePageTests.cs`: `FakeUsageFeed` with `Raise` is the pattern for the fake feed, and the class `Clock` in `tests/Salon.UI.Tests/PlanChecksSectionTests.cs` for the page clock. Besides what the line names, cover the panel with no tokens reported, unmoved by the range, earlier figures kept with a note after a failed ask, and pay-as-you-go shown only where it should be.
> - No test sends a real request, and the step needs no key.
>
> Documents: in `page.md`, the entry that begins "**Usage** (`/usage`)" and the line on the scene `usage`; in `layout.md`, "Usage"; in `server.md`, "Rights", the item that begins "The key of the service". Say there when the key is sent, to which address, and at most how often. No page read says whether asking costs credits: do not claim that it is free.
>
> The step's line, as the user approved it: **Tavily's figures on the Usage page.** `src/Salon.UI/Usage.cs` defines an interface for a feed of Tavily's figures, and `OptionalParts.cs` offers the feed to the page. `src/Salon.Host/SearchUsageFeed.cs` implements the feed over the reader of SAL-PL-84c. The feed asks Tavily only when the Usage page is opened, at most once in 5 minutes whether the ask succeeded or not, and never two asks at once. The feed is not a `HeldFeed`, which reads every 2 seconds. `ServeAsync` in `src/Salon.Cli/Program.cs` reads `SALON_SEARCH_KEY` through `Variables` and registers the key for `HostApp`, only where the key is set and not blank. The type that carries the key is not a `record`, so that no printing of the type shows the key. The key is written to no log or file and is not sent to the browser. The Usage page shows a panel "Reported by Tavily" after "This period" and before the range, also where no tokens were reported, with credits used and the limit for this key, for the account's plan and, where "The author's choices" say so, for pay-as-you-go, and with the age of the figures. The page is drawn without waiting for Tavily, and "The author's choices" say what the page shows where an answer is missing or failed. A server with no key shows no such panel. `MockWorld` implements the new feed, the method `Usage` of `src/Salon.Mock/Scenes.cs` gives the scene `usage` made-up figures of Tavily's through `MockWorld`, and the step looks at the page. The line on the scene `usage` under "`serve --mock <scene>`" in `docs/salon/manual/page.md` names the figures. The entry "Usage" of `docs/salon/manual/page.md` says that these figures are Tavily's, of the key and the account, how they differ from the count of searches, and what the age means. The "Usage" section of `docs/salon/styles/layout.md` says where the panel stands, and that the panel does not follow the range. "Rights" in `docs/salon/manual/server.md` says that the server sends the key to Tavily's usage address when the Usage page is opened. Tests of the feed, in the first tier with a fake transport and a fake clock, catch a second ask within 5 minutes, also after a failure, an ask made while no page is open, and figures lost or shown with a new age after a failed ask. Tests of the page copy `tests/Salon.UI.Tests/UsagePageTests.cs` and catch an absent figure shown as 0 and a panel drawn for a server with no key.
>
> This is step SAL-PL-84d of the plan in docs/salon/plans/SAL-PL-84-web-search-costs.md.
>
> The choices this step waits on, each with the person's answer:
>
> - SAL-PL-84g: What should the Usage page say where the chosen range holds web searches but no tokens? Today it says "Nothing spent in this range." directly above the "Web searches" panel.
>   Answer: option a, ""No tokens in this range.""
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The Usage page now has the "Reported by Tavily" panel, and SAL-PL-84d is ticked. The build passes, and the tests I selected for the changed code pass in the first tier.  **What changed** - **Panel:** it sits after "This period" and before the range, also where no tokens were reported. It shows credits used and limits for this key, the account's plan and, where reported, pay-as-you-go, with the age of the figures. Fractions of a credit are kept. - **Asking Tavily:** the new `SearchUsageFeed` asks only when the page is opened, at most once in 5 minutes and never twice at once. A failed ask keeps the earlier figures and their age. The reason for a failure is logged as a warning, without the key. - **States:** the panel says "Asking Tavily…", "Cannot be read." or "The last ask failed." A server with no key shows no panel. - **Key:** `serve` registers it only where `SALON_SEARCH_KEY` is set and not blank. - **Wording:** "Nothing spent in this range." is now "No tokens in this range.", and its test checks the words. - **Scene and documents:** the scene `usage` has made-up figures, and `page.md`, `layout.md` and `server.md` describe the panel and when the key is sent.  I looked at the scene `usage` wide, and narrow in dark mode, and at `three-repositories`, which shows no panel.  **Files the plan does not list** - `tests/Salon.Host.Tests/Salon.Host.Tests.csproj` now links `HandTime.cs`, as the task asked. - `tests/Salon.Engine.Tests/HandTime.cs` gained an optional `From` date, so a test can check the age of the figures. Without it the class behaves as before.  No package or project reference was added.  **One reading to check:** a pay-as-you-go limit that Tavily reports as 0 still counts as a limit, so that line is shown.  **Not verified** - No real request went to Tavily; comparing the live figures is SAL-PL-84f. - No test runs `serve` with the key set, blank or unset, and I did not run the process tier. A temporary test, since deleted, showed that the built server offers the panel's feed only where a key is registered. | 189798 | 6abdcfa0 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: serve with SALON_SEARCH_KEY set, blank or unset   No committed test reaches the lines of ServeAsync in src/Salon.Cli/Program.cs that register SearchKey, nor the searchKeyed branch of AddServer in src/Salon.Host/HostApp.cs. I read both and found them right: a blank key registers nothing, and the feed is made only where SearchKey is registered. The author's temporary test of the built server was deleted. SAL-PL-84f is the first real run of this path. - unverified: What Tavily sends as paygo_limit without pay-as-you-go   UsagePage.razor shows the Pay-as-you-go line for any paygo_limit that is not null, 0 included. That follows the words of "The author's choices". If Tavily sends 0 for an account that has no pay-as-you-go, the page shows a line of 0 and 0. No page read says which it sends. SAL-PL-84f can see it when the figures are compared with the dashboard. | 185206 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `ED2BFECACF86C526`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,818 tests passed

## Tool calls

- implement attempt 1: `read_file` 28, `search_files` 25, `build` 5, `test` 4, `delete` 2, `look` 3, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 13, `build` 1, `look` 4, `search_files` 7, `test` 2

## Friction

- refused: implement attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- unverified: serve with SALON_SEARCH_KEY set, blank or unset   No committed test reaches the lines of ServeAsync in src/Salon.Cli/Program.cs that register SearchKey, nor the searchKeyed branch of AddServer in src/Salon.Host/HostApp.cs. I read both and found them right: a blank key registers nothing, and the feed is made only where SearchKey is registered. The author's temporary test of the built server was deleted. SAL-PL-84f is the first real run of this path. - unverified: What Tavily sends as paygo_limit without pay-as-you-go   UsagePage.razor shows the Pay-as-you-go line for any paygo_limit that is not null, 0 included. That follows the words of "The author's choices". If Tavily sends 0 for an account that has no pay-as-you-go, the page shows a line of 0 and 0. No page read says which it sends. SAL-PL-84f can see it when the figures are compared with the dashboard."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Host/SearchUsageFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/OptionalParts.cs`
- `src/Salon.UI/Pages/UsagePage.razor`
- `src/Salon.UI/Usage.cs`
- `tests/Salon.Engine.Tests/HandTime.cs`
- `tests/Salon.Host.Tests/Salon.Host.Tests.csproj`
- `tests/Salon.Host.Tests/SearchUsageFeedTests.cs`
- `tests/Salon.Host.Tests/TempWiringTests.cs`
- `tests/Salon.UI.Tests/UsagePageTests.cs`
