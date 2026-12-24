---
task: 20261225-0033-reviewed
address: SAL-TK-837
workflow: reviewed
stopped: gate
started: 2026-12-24T13:33:09Z
ended: 2026-12-24T14:08:41Z
branch: sal/tk-837
base: b4a8b437e807a06f3a424d943230d6bdf2a8464a
tokens: 346398
by-model: claude-opus-5-6=91454, claude-sonnet-5-6=163490
budget: 0
---

# Task 20261225-0033-reviewed

## Task

> Measure what a `look` takes of the machine, so that it claims what it needs.
>
> How it is now. A build, a test and a check are measured as they run, and the next one of that kind claims the largest of its last five runs and a quarter more (SAL-CN-6). A `look` is never measured, so each one claims a third of the budget: 8,113 MB and 7 processors on the user's machine of 32 GB. The first waiter that does not fit holds all the others, so one look at the head of the line stops every build, test and check on the machine. Seen on 25 December 2026: two looks, of two repositories, waiting with a claim of 8,113 MB each. The headless browser alone was measured by hand at about 470 MB on Windows. The server that a look starts was not measured.
>
> The user, 2026-12-25: "we should probably note this `look` friction and see if we can improve that - 8gb seems like a lot more than it would actually use."
>
> What is wanted
> - A look that runs to its end is recorded as a run of its kind in its repository, with the peak memory and processor time of the server it starts, the browser, and all that those two start. The next look then claims from its recent runs, as a build does. `StepTools.CallAsync` already calls `MeasuredClaims.Record` for a look, but the result that `Looked` makes has no `Usage`.
> - The record of the call on the task's log then holds the same figures, as for a build.
> - While a look holds its claim, what it holds now can be read by the claim's name, as for a build (`CommandMeasure.NameFor`, `CommandMeasure.HoldsMb`, `CommandMeasure.CpuMs`), so that admission does not count its whole estimate and the page's machine panel shows a reading.
> - A look that did not serve its page, was stopped or ran out of time leaves no record: its low figure would make the next claim too small. Say in your account what a look counts as when it served the page and one step of it failed.
> - `salon.json` may still give the tool `claims`, which are then used as they are. Off Windows nothing is measured, as now.
>
> Where to look. `src/Salon.Engine/PageLooker.cs` starts the server with `Process.Start` and the browser through `HeadlessBrowser` and `BrowserProcess.cs`, which already holds the browser in a job object of its own that is closed with the browser. `src/Salon.Engine/CommandMeasure.cs` measures by a job object, and jobs nest. The server and the browser are two trees started apart. The peak wanted is of both together: two peaks added are an upper bound and may be used if one job for both cannot be had without a risk to how the browser is ended; say which you chose and why. The first look in a repository, with nothing measured, may claim a third as now.
>
> Another task, SAL-TK-830 (SAL-PL-80a), is changing other parts of `StepTools.cs`. Keep the change there small.
>
> How to tell that it is done
> - A test shows that after one finished look, the next look claims from what that look took and not a third of the budget. Copy the nearest tests in `ToolQueueTests` and `LookToolTests`.
> - A test shows that a failed or stopped look leaves no record.
> - A test against a real server and browser, of the process tier, shows that the recorded peak counts both: extend an existing test of the page looker that starts them already.
> - Your account gives the peak that a real look at a made-up scene of this repository recorded, in MB, and the claim that follows from it.
>
> You cannot write under `docs/`. Say in your account what SAL-CN-6 should now say in place of its words that a look always claims a third of the budget.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A `look` is now measured and recorded like a build. A real look at this repository's `plans` scene peaked at **526 MB** and **535 MB** in two runs, against the 8,113 MB it claims today.  **What the next look claims** (the largest recent run and a quarter more):  \| Scene \| Recorded peak \| Next claim \| \|---\|---\|---\| \| `plans` (`/plane`, `/list`), run 1 \| 526 MB \| 658 MB, 1 processor \| \| `plans`, run 2 \| 535 MB \| 669 MB, 2 processors \| \| `long-conversation`, chat panel open \| 621 MB \| 777 MB, 2 processors \|  The first look in a repository still claims a third of the budget, so two unmeasured looks in the line still claim 8,113 MB each until one finishes.  **One job, not two peaks added.** The server's job is named after the claim, and the browser is born in it, with its own kill-on-close job nested inside. The browser is ended exactly as before. If Windows refuses the nesting, the browser starts in its own job as it does now, and that look records nothing.  **What gets recorded** - **A step failed:** a look that served its page but had a step that could not be done **counts as a run**. The server and browser were both up, and a build that fails is recorded too. - **Nothing recorded:** a look that was not served, loaded no page, was stopped or ran out of time leaves no run record. Its log entry holds no memory or processor figures, unlike a failed build's. - **Declared claims:** `claims` in `salon.json` are still used as they are.  **Changes** - The measuring is in `PageLooker.cs`, `BrowserProcess.cs`, `HeadlessBrowser.cs` and `CommandMeasure.cs`. - `StepTools.cs` changes only the job name passed to the looker and which looks keep their figures, to keep clear of SAL-TK-830. - There are new tests in `LookToolTests`, and the made-up-page test in `PageLookerTests` now checks that the server and browser are both in the measured job. No new packages.  **Tests:** the last selected run passed all 322 tests, including process-tier ones. The task's checks don't run the process tier.  **Not verified** - I took the figures by running the looker from a test with this worktree's build, not through an installed salon. So I haven't seen a real look's log record, queue claim or machine panel reading. The test does show that the job can be read by the claim's name. - Nothing is measured off Windows, as before, and I didn't run anything there.  **For SAL-CN-6** (I can't write under `docs/`), replace "A kind never measured claims a third of the budget, as does a look and every command off Windows." with:  > A kind never measured claims a third of the budget, as does every command off Windows. A look is a kind like any other, measured as the server it starts, the browser and all that both start, together. A look is recorded where it served its page and reached its end, also where one of its steps could not be done. A look that showed no page, was stopped or ran out of time is not recorded. | 163490 | f27c6f4d |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: SAL-CN-6 still says a look claims a third   docs/salon/concepts/SAL-CN-6-claim.md, lines 19-20, says "A kind never measured claims a third of the budget, as does a look and every command off Windows." With this change that is untrue once one look in the repository has finished on Windows. The step could not write under docs/. The replacement in the author's account matches the code and can be put in as it stands. - unverified: No look seen through an installed salon   I ran the looker's process-tier tests against this worktree's build, and they passed: the browser and the served process are both in the job named after the claim, and the job is read by that name while the look runs. I did not see a real look's entry in command-runs.json, the smaller claim in the real queue, or the machine panel's reading. The `look` tool here is served by the installed salon, which does not have this change. The author's peaks (526, 535 and 621 MB) are the author's own measurements; I checked only that the claims given follow from them (658, 669 and 777 MB). | 182908 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,383 tests passed

## Tool calls

- implement attempt 1: `read_file` 15, `search_files` 9, `list_files` 1, `test` 3, `build` 1, 1 refused
- review attempt 1: `read_file` 11, `search_files` 4, `build` 1, `test` 1

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 22 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: SAL-CN-6 still says a look claims a third   docs/salon/concepts/SAL-CN-6-claim.md, lines 19-20, says "A kind never measured claims a third of the budget, as does a look and every command off Windows." With this change that is untrue once one look in the repository has finished on Windows. The step could not write under docs/. The replacement in the author's account matches the code and can be put in as it stands. - unverified: No look seen through an installed salon   I ran the looker's process-tier tests against this worktree's build, and they passed: the browser and the served process are both in the job named after the claim, and the job is read by that name while the look runs. I did not see a real look's entry in command-runs.json, the smaller claim in the real queue, or the machine panel's reading. The `look` tool here is served by the installed salon, which does not have this change. The author's peaks (526, 535 and 621 MB) are the author's own measurements; I checked only that the claims given follow from them (658, 669 and 777 MB)."

## Files reported changed

- `src/Salon.Engine/BrowserProcess.cs`
- `src/Salon.Engine/CommandMeasure.cs`
- `src/Salon.Engine/HeadlessBrowser.cs`
- `src/Salon.Engine/PageLooker.cs`
- `src/Salon.Engine/StepTools.cs`
- `tests/Salon.Engine.Tests/LookToolTests.cs`
- `tests/Salon.Engine.Tests/PageLookerTests.cs`
