---
task: 20261205-0010-reviewed
address: SAL-TK-198
workflow: reviewed
steps: SAL-PL-19a
stopped: reviewed
started: 2026-12-04T13:10:48Z
ended: 2026-12-04T13:23:45Z
branch: sal/tk-198
base: d31f3ae6a32d5c637b447bbfeba766a6933b1b03
tokens: 188285
by-model: claude-opus-5-5=15930, claude-sonnet-5-5=156425
budget: 0
---

# Task 20261205-0010-reviewed

## Task

> Wanted: a measurement, not a fix. This is the first step of a pass on the web page's performance; a later step mends whatever your times show to be slow, so change no behaviour under src/.
>
> Add a test under tests/ that builds a large world (fifty live tasks, three hundred agents, a plan of forty steps), times FolderTaskFeed.Refresh, WorldView.Of and PlaneLayout.Of over it, and writes the three times to the test's output.
>
> Where the code is:
> - src/Salon.Host/FolderTaskFeed.cs: reads the repository list, task folders, plan logs and git; public bool Refresh().
> - src/Salon.Core/WorldView.cs: static WorldView.Of(repositories, tasks, plans). src/Salon.UI/TaskWorldFeed.cs shows how the page calls it over what the feed holds (feed.Repositories, feed.Tasks, feed.Plans).
> - src/Salon.UI/Plane/PlaneLayout.cs: static PlaneLayout.Of(world, scope). With no scope it draws the top; with the id of a plan, plan step or task that has children it draws that thing's inside.
> - tests/Salon.Host.Tests already reaches all three (Salon.Host references Salon.UI and Salon.Core). tests/Salon.Host.Tests/FeedTests.cs shows how a test makes a repository with a committed and approved plan (TestRepo, PlanApprovals.Approve, PlanLog) and tasks driven by a fake provider, and builds a FolderTaskFeed over it.
>
> The world should be read by the feed from a real repository on disk, so that Refresh does the reading it does in use, and the mapping and layout should be timed over what that feed holds. Have the test check that the world it built really has the counts named above, so a time is not taken over a smaller world than meant. Say what each time covers: for Refresh, a first read and a later read differ, and for PlaneLayout.Of, the top and the plan's scene differ. Run times vary by machine, so do not make the test pass or fail on how long something took, and keep the time it takes to build the world reasonable for a suite that runs on every change.
>
> Done when: the test passes, and your result states the three times (as measured) and which of the three is slow enough to be felt on the page, or that none is. Bear in mind that the feed refreshes every 500 ms in the background and that the page maps and lays out again on each new world. If the test tool shows no output for a passing test, you may make the test fail on purpose once to read the numbers with the report tool, and remove that before you end.
>
> The step's line, as the user approved it: **The page's work is timed.** A test under `tests/` builds a large world (fifty live tasks, three hundred agents, a plan of forty steps), times `FolderTaskFeed.Refresh`, `WorldView.Of` and `PlaneLayout.Of` over it, and writes the three times to the test's output; the step's result states the times and which of the three is slow enough to be felt.
>
> This is step SAL-PL-19a of the plan in docs/salon/plans/SAL-PL-19-observations-of-the-page.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I added `tests/Salon.Host.Tests/PageTimingTests.cs`, which passes, and ticked SAL-PL-19a. Nothing under `src/` changed. **Only `FolderTaskFeed.Refresh` is slow enough to be felt; `WorldView.Of` and `PlaneLayout.Of` are not.**  ## The world measured The test checks these counts: 50 live tasks, 300 agents, and one approved plan of 40 steps. That comes to 813 nodes, 659 links, 10,132 events and 3.2 MB of task logs.  - **Tasks:** 30 belong to the plan, one per step, and are running. 10 more are running outside it, and 10 wait at their gate. The test process holds all 40 running tasks as their driver. - **How it was built:** the repository and plan are real and on disk, and the feed reads them as it does in use. The task folders are written directly rather than driven, so their logs are made up. They are probably smaller than long real tasks' logs, so reads that depend on log size may cost more in use.  ## Times These are from one run on this Windows machine, using a Debug build.  \| What \| Median (range) \| \|---\|---\| \| `Refresh`, first read by a new feed (opens the repository, reads all logs and the plan; run once, includes compiling the code) \| 1171 ms (1490 ms in an earlier run) \| \| `Refresh`, later read, nothing changed \| **175 ms** (168–206, 10 runs) \| \| `Refresh`, after one new line in a task outside the plan \| **185 ms** (184–212, 5 runs) \| \| `Refresh`, after one new line in a plan task \| **228 ms** (216–235, 5 runs) \| \| `WorldView.Of`, the whole world \| 0.87 ms (0.82–2.50, 30 runs) \| \| `PlaneLayout.Of`, the top (23 marks) \| 0.02 ms (0.02–0.03, 30 runs) \| \| `PlaneLayout.Of`, the plan's scene (40 marks) \| 0.78 ms (0.74–0.93, 30 runs) \|  ## What is felt - **`Refresh`:** a quiet read takes about a third of the 500 ms interval, even when nothing has changed. A change can therefore wait up to about 500 ms for the next tick, then about 200 ms more to be read. The first load takes over a second. An earlier run had one quiet read of 496 ms. - **Mapping and layout:** together they take under 2 ms for each new world. These times do not include Blazor rendering or the browser drawing the page, which I did not measure.  ## Where to look next - **Driver checks are not the cause.** In one temporary run, releasing all 40 driver locks only moved the quiet read from 175 ms to 169 ms. That measurement is not in the committed test. - **Likely causes, from reading the code but not timed separately:**   - Each quiet read appears to start two `git rev-parse` processes: `ResolveBranch` for the approved plan, and `Head` because a plan document is in the checkout.   - For each of the 50 tasks it also checks the files for links, and reads and hashes the start of the log (`TaskArchive.Identity`). - **Plan tasks cost more:** a new line in one took about 40 ms longer than in a task outside the plan. The code re-reads all the plan's task logs in that case.  ## The test - It is marked `Tier=process` because it starts git, so the workflow's `check` step, which runs only the first tier, will not run it. It took about 7–9 seconds here. - No timing can make it fail. - A passing run's output did not show through the test tool, so I made it fail on purpose twice to read the numbers, then removed that. The final version passes along with `TestTierTests`, and the build is clean. - I added no package or project references. | 156425 | 3ba6a92e |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - tests/Salon.Host.Tests/PageTimingTests.cs builds a real repository on disk. It commits and approves a 40-step plan and writes 50 task folders, each with a 6-agent workflow. It times FolderTaskFeed.Refresh, WorldView.Of and PlaneLayout.Of over what the feed holds, the same way TaskWorldFeed calls WorldView.Of. It writes each time to the test's output with a label saying what it covers. - The test checks the counts it was asked to check: 50 live tasks, 300 agents, 40 plan steps and 30 tasks under plan steps. It also checks that every task read without a problem and that the number of tasks marked as held by a driver matches the locks taken. So no time is taken over a smaller world than meant. - The times are labelled as asked. Refresh is timed for a first read, a later read with nothing changed, and later reads after one new log line in a task outside the plan and in a task of the plan. PlaneLayout.Of is timed separately for the top and for the plan's scene. No assertion depends on how long anything took. - The test carries [Trait("Tier", "process")] because it starts git through TestRepo, so the first-tier check run by salon does not include it. That marking is correct under the project's tier rules. Run by name it passed, and its test project took about 7 seconds, which is a reasonable build time. - No file under src/ was changed. The plan line SAL-PL-19a is ticked, and the code covers all of it. - Not verified: the passing test showed no output, so I could not read the measured times. I also could not see whether the author's result states the three times and names which one is slow enough to be felt, as the step requires. | 31860 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,964 tests passed

## Tool calls

- implement attempt 1: `test` 4, `report` 3, `build` 1, `plan_step` 1
- review attempt 1: `test` 1

## Files reported changed

- `tests/Salon.Host.Tests/PageTimingTests.cs`
