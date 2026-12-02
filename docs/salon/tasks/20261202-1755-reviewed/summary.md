---
task: 20261202-1755-reviewed
address: SAL-TK-105
workflow: reviewed
stopped: gate
started: 2026-12-02T06:55:58Z
ended: 2026-12-02T07:05:12Z
branch: sal/tk-105
base: 6c358ef99e93ee80b9b5c92a8962d9274d824d2a
tokens: 145925
budget: 0
---

# Task 20261202-1755-reviewed

## Task

> `salon plan show` reads an approved plan's document on the plan's branch. Where a step line there is not in a form salon reads, the line is dropped without a word, and the count comes out as "0 of 0 steps done". This is how SAL-PL-1 and SAL-PL-2 show now: their branches still hold the old bold form, `- [x] **a**`.
>
> Wanted:
> 1. `salon plan show` (`PlanCheck.Show` in src/Salon.Cli/PlanCheck.cs) says when the document on the plan's branch reads with problems (`PlanDocument.Problems`). After its first line it writes `The document on <branch> has lines salon does not read:`, then each problem's message, indented, as `salon plan check` gives them. A document with no problems is shown as now.
> 2. Where the document is not on the plan's branch, it says `The plan's document is not on <branch>.` in place of the count.
> 3. The machine's feed (src/Salon.Host/FolderTaskFeed.cs) logs a warning when it reads a plan whose document has problems. It warns once, as it already does for a plan it could not read, and names the plan and the first problem. The page is otherwise unchanged.
> 4. Tests, beside the other plan show tests in tests/Salon.Engine.Tests/: a plan whose branch holds a step in the bold form is shown with the problem; a plan with no problems is shown as before; a plan whose document is missing from its branch says so. Add a Host test for the warning if the feed's tests can reach one.
>
> Not wanted: reading the bold form as steps again, or writing to any plan's branch.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `salon plan show` now says when it can't read lines in a plan's document, and the server's feed logs a warning for the same. The build passes with no warnings, and the tests I ran pass; I didn't run the whole suite.  **`salon plan show`** (`src/Salon.Cli/PlanCheck.cs`) - If the document on the plan's branch has problems, the first line is followed by `The document on <branch> has lines salon does not read:` and each problem's message, indented. I gave the message without the plan-address prefix that `salon plan check` puts in front, since the first line already names the plan. - If the document isn't on the branch, the first line reads `<plan> on <branch>, landing in <into>. The plan's document is not on <branch>.` - A document with no problems is shown as before. - A plan still in the bold form, like SAL-PL-1 and SAL-PL-2, will still show "0 of 0 steps done", now followed by the lines that explain why. I didn't run the command against those two plans.  **The feed** (`src/Salon.Host/FolderTaskFeed.cs`) - For an approved plan whose document has problems, it logs one warning naming the plan, repository, branch and first problem. It warns again only if that first problem's message changes, or the problem is fixed and comes back. The page is unchanged. - The warning says the document "reads with problems" rather than "lines salon does not read", because some problems are not unread lines (for example, a ticked step with an unticked part). - Plans that aren't approved get no new warning, as the page already lists why they are refused.  **Tests** - The new `tests/Salon.Engine.Tests/PlanShowTests.cs` covers a bold-form step, a document with no problems and a missing document. - I added one test for the warning to `tests/Salon.Host.Tests/FeedTests.cs`. Like the rest of that class it is in the process tier, so the workflow's `check` step won't run it. All 25 tests matched by `FolderTaskFeedTests` pass. - In an earlier run, the other plan test classes that call `plan show`, along with the new show tests, passed. The only failure there was my new feed test, whose setup was wrong; I fixed it before the 25-test run.  I added no packages or project references. | 107245 | 160f6a11 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No defects found. src/Salon.Cli/PlanCheck.cs: when the document on the plan's branch has problems, `PlanCheck.Show` writes the count line, then `The document on <branch> has lines salon does not read:`, then each `PlanDocument.Problems` message indented by two spaces. When the document is not on the branch, `The plan's document is not on <branch>.` replaces the count. A document with no problems is shown as before. It writes to no branch and does not read the bold form as steps. - src/Salon.Host/FolderTaskFeed.cs: the warning uses the existing `Warn`/`_warned` mechanism under its own key (`<plan> document`), so it is given once per first problem. The key is cleared when the document reads cleanly. The message names the plan, path, branch and first problem. The plan stays on the page, and nothing else on the page changes. - Tests: the new tests/Salon.Engine.Tests/PlanShowTests.cs covers the three cases asked for (bold form, no problems, document missing). A Host test, `A_plan_whose_document_reads_with_problems_is_warned_of_once_and_stays_on_the_page`, is added to FeedTests.cs. That class is in the `process` tier, so the workflow's first-tier check does not run it. I ran it and the existing once-only warning test by name, and they passed. The three PlanShowTests also passed. - Small note, not a defect: the problems are written as `  <message>`, while `salon plan check` writes `<plan>: <message>`. The task asks for each message indented, so this follows the request. - The first targeted test run failed because the Razor source generator in Salon.UI crashed with a NullReferenceException. None of the changed files are in Salon.UI. A rerun built cleanly and all selected tests passed, so I take it to be a passing build fault, not a problem with this change. | 38680 |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 2
- review attempt 1: `test` 2

## Files reported changed

- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `tests/Salon.Engine.Tests/PlanShowTests.cs`
- `tests/Salon.Host.Tests/FeedTests.cs`
