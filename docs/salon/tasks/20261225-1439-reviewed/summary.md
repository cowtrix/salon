---
task: 20261225-1439-reviewed
address: SAL-TK-876
workflow: reviewed
steps: SAL-PL-84a
stopped: reviewed
started: 2026-12-25T03:40:01Z
ended: 2026-12-25T04:01:36Z
branch: sal/tk-876
base: 2cb5a75395d699d2e27c4a84812daea88886913a
tokens: 352225
by-model: claude-opus-5-6=92548, claude-sonnet-5-6=167129
budget: 0
---

# Task 20261225-1439-reviewed

## Task

> The person wants to see how many web searches salon sent, on the Usage page and in the facts of a task. The figure is called "Searches", never credits or cost. Show no money, price, limit or warning, and ask Tavily nothing: Tavily's own figures are a later step.
>
> Where to start:
> - `src/Salon.Core/TaskView.cs`: `Build` folds the log, and `Spending` is the pattern for a list of times on the view. The existing case for `ToolCallStarted` applies only where `Find(x.StepId)?.Latest` finds an attempt. `TaskState.Searches` (`src/Salon.Core/TaskState.cs`, read only) counts every `ToolCallStarted` with `Rights.SearchTool`, without that condition. The view's count should agree with it. `WithoutLogs` empties transcripts, so do not derive the searches from the transcript: the lists on the Usage page use stripped views.
> - `StepTools.SearchAsync` in `src/Salon.Engine/StepTools.cs` (read only) shows what is logged. A refused search writes no `ToolCallStarted`. A sent one writes it before the request, whether it then completes, fails or is stopped.
> - `src/Salon.UI/Usage.cs`: `Usage.Entries` takes `feed.Tasks` and `feed.Archived` for each repository. Do the same for searches. Only tasks have searches here; a Desk has none.
> - `src/Salon.UI/Pages/UsagePage.razor`: the range is `_range`, with `Local` and `today`. Use the same rule of days, in the feed's zone, for searches.
> - `src/Salon.UI/Components/TaskFacts.razor`: the "Usage" heading and its `dl`, which holds "Tokens" today.
> - `src/Salon.Mock/Scenes.cs`: the method `Usage` makes the scene, and the list of scenes above it holds the scene's description. Other scenes record `ToolCallStarted` and `ToolCallFinished` with `task.Record`. Give the scene searches in more than one range and in more than one repository, so that switching the range changes the panel.
>
> Three places in `UsagePage.razor` where the page as it is would get in the way:
> - With no tokens reported, the page takes the branch `all.Count == 0`, which draws no range selector. Where any search exists, the selector must be there too, or the person cannot reach searches older than today. Keep "No tokens reported yet." in that case.
> - Where tokens exist but none in the range, the branch `shown.Count == 0` says "Nothing spent in this range." and draws no panels. A range with searches still shows "Web searches".
> - Without an `IUsageFeed`, `now` is the time of the last spending, and `default` where there is none. With searches and no tokens, `default` would put every search in the wrong range, and `today.AddDays(-7)` would throw. Take the last search into account.
>
> Tests:
> - `tests/Salon.Core.Tests/TaskViewSearchTests.cs` is new. Copy the workflow and the way of writing a log from `AttemptEvidenceTests.cs`. Besides what the step's line names, cover searches over two attempts, and the times kept by `WithoutLogs`.
> - In `tests/Salon.UI.Tests/UsagePageTests.cs`, copy the helpers `Task`, `Rows`, `Footer` and `Range`, and the tests `Seven_days_holds_today_and_the_six_days_before_and_all_holds_everything` and `Archived_tasks_and_the_desk_count_in_what_is_shown`. `With_no_spending_it_says_no_tokens_were_reported_and_shows_no_tables` must still pass: with neither tokens nor searches the page has no tables and no selector.
> - In `tests/Salon.UI.Tests/PageTests.cs`, `The_header_shows_the_description_state_branch_commits_and_tokens` shows how the facts of a task are read. Test a task that searched and one that did not.
>
> Documents: in `docs/salon/manual/page.md`, the entry that begins "**Usage** (`/usage`)" and the line on the scene `usage` under "`serve --mock <scene>`"; in `docs/salon/styles/layout.md`, "Usage", with "The right-hand column" to be followed for the facts.
>
> The step's line, as the user approved it: **Searches on Usage and in task facts.** `TaskView` in `src/Salon.Core/TaskView.cs` holds the time of each search sent, taken from `ToolCallStarted` with `Rights.SearchTool`, and keeps the times in `WithoutLogs`. The Usage page gains a panel "Web searches" after "By day", which lists for each repository the searches in the range of Today, 7 days or All, with a total, over every task, archived or not. The panel is drawn where the range holds a search, also where no tokens were reported. `TaskFacts.razor` shows "Searches" beside "Tokens" for a task that sent a search, counted over all attempts. A task that sent none has no "Searches" line. "Searches" stands under "Usage" in the opened facts, and the folded line keeps workflow, branch and start time, as "The right-hand column" of `docs/salon/styles/layout.md` says. The scene `usage` of `src/Salon.Mock/Scenes.cs` gets tasks that searched, and the step looks at the page. The entry "Usage" of `docs/salon/manual/page.md` says what the panel counts, and that a failed or stopped search is counted and a refused one is not. The line on the scene `usage` under "`serve --mock <scene>`" in `page.md` names the tasks that searched. The "Usage" section of `docs/salon/styles/layout.md` names web searches among the figures that the range filters. A test of `TaskView` copies the logs of `tests/Salon.Core.Tests/AttemptEvidenceTests.cs` and catches a refused search counted and a failed or stopped search left out. Tests of the page copy `tests/Salon.UI.Tests/UsagePageTests.cs` and catch a search shown in the wrong range, a search of an archived task left out, and a "Searches" line on a task that did not search.
>
> This is step SAL-PL-84a of the plan in docs/salon/plans/SAL-PL-84-web-search-costs.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The work is finished and the plan step is ticked. I'm writing up the result now.  I built SAL-PL-84a: the Usage page and a task's facts now show how many web searches salon sent. The build passes, and the tests I selected pass; I did not run the slower `process` tier.  **What changed** - **Task view:** `TaskView.Searches` holds the time of each search sent, over all attempts, and `WithoutLogs` keeps it. Failed, stopped and unfinished searches count; refused ones do not. - **Usage page:** a "Web searches" panel after "By day" lists searches by repository with a total, for Today, 7 days or All, including archived tasks. The range selector now appears even when there are searches but no tokens. - **Task facts:** "Searches" appears beside "Tokens" only when a task sent a search. - **Mock scene and documents:** the `usage` scene now has searches in `demo` and `atlas`. `page.md` and `layout.md` describe the new figures. - **Tests:** they cover what counts, the three ranges, archived tasks, searches without tokens, and the facts line.  Every file I changed is on the plan's list for this step.  **Checked on the page:** in the `usage` scene, the totals are 3 for Today, 6 for 7 days and 10 for All. The panel fits at 390 pixels wide, and `DEM-TK-1` shows 2 searches beside its tokens.  **One choice to check:** if a range has searches but no token use, the page still says "Nothing spent in this range." above the "Web searches" panel. "Spent" there means tokens, as elsewhere on the page, but a reader could take it to include searches. Changing it is a one-line edit.  **Not verified:** I made no real search, so the counts have only been checked against made-up and test logs. | 167129 | 132a3687 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: "Nothing spent" stands above a panel of searches   In src/Salon.UI/Pages/UsagePage.razor, a range that holds searches but no tokens, on a machine that has reported tokens at another time, shows "Nothing spent in this range." directly above "Web searches". The task quoted that sentence and asked only that the panel still be drawn, so this is as asked. A reader may take "spent" to include the searches. "No tokens in this range." would match "No tokens reported yet." The person can judge the wording at the gate SAL-PL-84b. - unverified: No count was checked against a real search's log   The counts were checked with made-up logs in the tests and with the scene `usage`. By reading StepTools.SearchAsync, a sent search writes ToolCallStarted before the request and each refusal there returns before it, which agrees with what TaskView.Build counts. No real search was sent, and the process tier was not run. | 185096 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `1734C45C2D936A94`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,750 tests passed

## Tool calls

- implement attempt 1: `read_file` 25, `search_files` 19, `build` 2, `test` 2, `look` 4, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 15, `build` 1, `search_files` 10, `look` 4, `test` 1, 1 refused

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 9 min in all to start or for the machine's resources
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: "Nothing spent" stands above a panel of searches   In src/Salon.UI/Pages/UsagePage.razor, a range that holds searches but no tokens, on a machine that has reported tokens at another time, shows "Nothing spent in this range." directly above "Web searches". The task quoted that sentence and asked only that the panel still be drawn, so this is as asked. A reader may take "spent" to include the searches. "No tokens in this range." would match "No tokens reported yet." The person can judge the wording at the gate SAL-PL-84b. - unverified: No count was checked against a real search's log   The counts were checked with made-up logs in the tests and with the scene `usage`. By reading StepTools.SearchAsync, a sent search writes ToolCallStarted before the request and each refusal there returns before it, which agrees with what TaskView.Build counts. No real search was sent, and the process tier was not run."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/TaskFacts.razor`
- `src/Salon.UI/Pages/UsagePage.razor`
- `src/Salon.UI/Usage.cs`
- `tests/Salon.Core.Tests/TaskViewSearchTests.cs`
- `tests/Salon.UI.Tests/PageTests.cs`
- `tests/Salon.UI.Tests/UsagePageTests.cs`
