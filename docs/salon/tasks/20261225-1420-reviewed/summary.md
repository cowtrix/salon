---
task: 20261225-1420-reviewed
address: SAL-TK-873
workflow: reviewed
steps: SAL-PL-78h
stopped: reviewed
started: 2026-12-25T03:20:15Z
ended: 2026-12-25T03:30:24Z
branch: sal/tk-873
base: bbf2fa6d8eb2ba9a752b105013c886c94a043687
tokens: 236756
by-model: claude-opus-5-6=66040, claude-sonnet-5-6=104676
budget: 0
---

# Task 20261225-1420-reviewed

## Task

> A step's `search` and `fetch` answers reach only the agent today. The log keeps their first 4,000 characters. This task keeps them whole, so that a reviewer can later check a claim against them. Where to start, and why (a start, no limit on where to look):
>
> - `src/Salon.Engine/StepTools.cs`: `FetchAsync` and `SearchAsync`. Each has the whole text in `result.Text`, cuts it with `Head(..., FetchLogLimit)` for the log, and ends in a `catch` that records a failed call. `started.Seq` is the call's number in the task's log.
> - The same file, `TaskAddress()`: how a path in the task's folder is made, from `Driver.TasksDirectory(_repository.RootFolder)` and `_taskId`. `_taskId` is empty where the constructor is given none, as in most tests: write nothing then. `_time` is the clock to take the time from.
> - `src/Salon.Engine/WebFetcher.cs`: `WebFetchResult.FinalUrl` is the URL after redirects. It is null for a refused fetch.
> - `docs/salon/manual/architecture.md`, "Project state", and `docs/salon/manual/server.md`, "Rights", the items on `web-read` and `search`.
>
> **Settled**
> - One file for each call that returned text from the web. A refused or failed call returned none and leaves no file.
> - The file's name holds the step's id and the call's `Seq`. The attempt alone is not enough: a resumed attempt keeps its number. A later step of the plan (SAL-PL-78j) lists the files of given steps, so which step a file belongs to must be plain from the file or its name. Never build the name from a URL, a query or a title.
> - An existing file is never written over.
> - The text is kept as the agent got it, with its `untrusted-content` wrapper. What salon adds, the query or the URL, the final URL and the time, stands before it and is easy to tell from it.
> - The file is written before `ToolCallFinished` is appended, so the log never tells of a finished call whose text is missing. Where the file cannot be written, the existing `catch` ends the call as failed.
> - In the log, the final URL goes in the text that `FetchAsync` records, beside `URL:`. No event gains a field.
> - A final URL does not become a found URL that `fetch` may read by itself.
> - The search key is in no file.
> - `docs/salon/.gitignore` already ignores everything in a task's folder except `summary.md` and `outcome.md`, so nothing is needed to keep `sources/` out of commits.
>
> **Tests**: copy `Make(...)` of `tests/Salon.Engine.Tests/SearchThenFetchTests.cs`, which has a fake search and a fake page transport, and give `StepTools` a `taskId`. Its `Seq` starts again at 1 for each `Make`, which a real task's log does not: for the test of a later attempt, let the second `StepTools` go on with the first one's log.
>
> **Not in this task**: any tool that reads the kept files, and what a reviewer is told of them (SAL-PL-78j).
>
> Done when the solution builds, the tests pass, and each failure the step names has a test that catches it.
>
> The step's line, as the user approved it: **Keep the text of searches and fetches.** `StepTools` writes the whole text that each `search` and each `fetch` returned to a file of its own under `sources/` in the task's folder, with the query or the URL, the final URL after redirects and the time. The task's log keeps the 4,000-character bound and gains the final URL. The "Rights" section of `docs/salon/manual/server.md` says that the whole text of each search and fetch is kept, and where. The passage of "Project state" in `docs/salon/manual/architecture.md` that lists what a task's folder holds gains `sources/`, and says that the files of `sources/` are not committed. Tests catch a page longer than the bound of the log that is not kept whole, a later attempt writing over the file of an earlier attempt, and a redirected fetch recorded only under the URL asked for.
>
> This is step SAL-PL-78h of the plan in docs/salon/plans/SAL-PL-78-web-search-for-steps.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Salon now keeps the whole text of every `search` and `fetch` that returned something from the web. This completes SAL-PL-78h, and I ticked it in the plan. The solution builds, and the selected first-tier tests passed (196 across Core, Host and Engine), including the new ones. I left the full suite to the check step and did not run the process tier.  **What changed** - **Kept files (`StepTools.cs`):** each one is `sources/<step id>-<call Seq>.txt` in the task's folder. It starts with `Query:`, or with `URL:` and `Final URL:`, then `Time:` in UTC. After a blank line comes the text exactly as the agent got it, wrapper included. - **Write safety:** an existing file is never written over, and a failed write leaves no partial file. The file is written before the call is logged as finished, and a write that fails ends the call as failed. - **Found URLs:** a search's URLs now count as found only after its file is written, so a failed search makes nothing readable by `fetch`. - **Log:** a successful fetch's record now has a `Final URL:` line. It keeps the 4,000-character limit. - **Manual:** `server.md` ("Rights") and `architecture.md` ("Project state") say what is kept and where, and that `sources/` is not committed. - **Tests (`KeptSourcesTests.cs`):** they cover the three failures the step names. They also cover calls that leave no file and a file that cannot be written.  **One choice to check:** a search that found nothing leaves no file, because it returned no text from the web. The task's log still holds salon's short "found no results" answer.  All the changed files are on the plan's list for this step, and I added no packages or project references. I did not try it with a real search or fetch; the tests use a fake search service and a fake page transport. | 104676 | de6ce2f4 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: No real search or page was kept   The kept files were checked only through the fake search service and fake page transport of `KeptSourcesTests`. This repository offers no `search` or `web-read` right yet, so no file written by a running driver under `docs/salon/tasks/<task id>/sources/` was seen. From reading the code, `Driver` passes its task id to `StepTools`, and its `Append` returns the stamped event, so the call's number in the file's name is the log's own. - follow-up: SAL-PL-78j: an empty search leaves no file   A search that found nothing writes no file under `sources/`, because its only text, "The search found no results.", is salon's and not the web's. This fits the settled rule, and `server.md` says it. A reviewer who is given only the files of `sources/` cannot then check a claim such as "a search for X found nothing". SAL-PL-78j should tell the reviewer that such a search is only in the task's log, or list it from there. | 132080 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `1734C45C2D936A94`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,706 tests passed

## Tool calls

- implement attempt 1: `read_file` 11, `search_files` 20, `build` 1, `test` 1, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 6, `search_files` 12, `test` 2

## Friction

- refused: implement attempt 1: `read_file` refused once: "Give a path listed by list_files."
- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- unverified: No real search or page was kept   The kept files were checked only through the fake search service and fake page transport of `KeptSourcesTests`. This repository offers no `search` or `web-read` right yet, so no file written by a running driver under `docs/salon/tasks/<task id>/sources/` was seen. From reading the code, `Driver` passes its task id to `StepTools`, and its `Append` returns the stamped event, so the call's number in the file's name is the log's own. - follow-up: SAL-PL-78j: an empty search leaves no file   A search that found nothing writes no file under `sources/`, because its only text, "The search found no results.", is salon's and not the web's. This fits the settled rule, and `server.md` says it. A reviewer who is given only the files of `sources/` cannot then check a claim such as "a search for X found nothing". SAL-PL-78j should tell the reviewer that such a search is only in the task's log, or list it from there."

## Files reported changed

- `docs/salon/manual/architecture.md`
- `docs/salon/manual/server.md`
- `src/Salon.Engine/StepTools.cs`
- `tests/Salon.Engine.Tests/KeptSourcesTests.cs`
