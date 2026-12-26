---
task: 20261226-2323-reviewed
address: SAL-TK-953
workflow: reviewed
stopped: gate
started: 2026-12-26T12:23:10Z
ended: 2026-12-26T13:47:24Z
branch: sal/tk-953
base: eea7698f7792d00c1974eae6ea8f1dc74cda623b
tokens: 265621
by-model: claude-opus-5-6=61883, claude-sonnet-5-6=141855
budget: 0
---

# Task 20261226-2323-reviewed

## Task

> One test in `tests/Salon.Engine.Tests/HeadlessBrowserTests.cs` is marked `flaky`: `HeadlessBrowserKilledStarterTests.A_browser_whose_starter_is_killed_leaves_no_process_of_its_tree`. It failed twice on a busy machine, and its comment says that reading does not show at which of its ends.
>
> A likely cause, not proven. SAL-TK-943 found that Windows keeps Edge's `identity_helper.exe` out of the browser's job. `BrowserProcess.DisposeAsync` now ends such a process, but when the starter is killed nothing disposes: only the job ends its members, and the helper is left to end by itself. The class comment of `src/Salon.Engine/BrowserProcess.cs` says so (lines 15-18). The test waits for the whole tree, so it promises more than the product does. A second possible cause is slowness alone: `KillAndAwaitTree` in the same file allows 180 seconds, since the browser's end has taken over a minute on busy processors, while this test uses the usual wait.
>
> What is wanted.
> - Find which it is first, by a failure brought about on purpose. `A_disposed_browser_leaves_nothing_it_started_outside_its_job` in the same file shows how: a probe stands in for the browser, and `LetBreakAway` puts what it starts outside the job. Nothing in `src` is to change: that a process outside the job is left when the starter is killed is known and accepted.
> - Have the test hold what the product promises: every process that was in the browser's job when the starter was killed ends. `IsProcessInJob` is imported in `HeadlessBrowserTests` already; the job itself belongs to the starter, so say how you tell its members from outside. If that cannot be told simply, leave out by name only the helper you have shown to be outside, with the reason in a comment.
> - When its wait runs out, it names what was left, with names and ids. `HeldTree` and `Running` do this for `KillAndAwaitTree`; share them through the base class `BrowsersStarted` and do not copy them.
> - If the cause is shown and mended, take the mark `flaky` and its comment away and let the test be in the `process` tier. If it is not shown, keep the mark, say so plainly, and keep the better message.
>
> How to tell it is done. Your summary gives the cause and how you brought it about, or the words "not found". Run the test by name at least 10 times alone and 10 times with other test groups running at the same time, and give both counts. The usual test check leaves out this tier.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The cause was found and mended, and the test has left the `flaky` tier for `process`. The test waited for processes the product doesn't promise to end, and it also allowed too little time. I brought each about on purpose, but the two recorded failures named nothing, so which one happened then is not known. Nothing in `src` changed.  **How I brought it about** (with temporary tests, since removed) - **A process outside the job:** a stand-in browser had its job changed with `LetBreakAway`'s setting, then started a child. The starter was killed, and the old 30 s tree wait failed with only that child left. - **Edge's helper:** `identity_helper.exe` is not in the job. In five kills just after it started, it lived another 15.05–15.09 s. Where it had been up longer, it ended within 0.1 s. So on a quiet machine the helper uses half the old 30 s wait but doesn't fail the test by itself. - **Slowness alone:** I put a real browser's processes at idle priority on one processor and kept that processor busy. After the kill, its 15 `msedge` processes took from about 7 s to 74 s to end, and 2 were still running at 100 s. That is past the old 30 s wait.  **What changed** - **What it waits for:** only the processes in the browser's job. The queue probe writes down the job's handle number. The test copies that handle from the starter, asks `IsProcessInJob` of every process, and closes the copy before killing the starter. Outside Windows there is no job, so it waits for the whole tree. - **How long:** 180 s, naming the names and ids of what is left. It shares this wait, `HeldTree` and `Running` with `KillAndAwaitTree` through `BrowsersStarted`. - **Name:** it is now `A_browser_whose_starter_is_killed_leaves_no_process_in_its_job`, still in `HeadlessBrowserKilledStarterTests`.  **Runs** Each set of 10 was a temporary 10-row version of the test in one call.  \| Run \| Result \| \|---\|---\| \| Alone \| 10 of 10 passed. In five of them the test first waited for Edge's helper, so it was running at the kill. \| \| Beside other test groups \| 10 of 10 passed, with the test body as committed. The same run included the other browser tests, `ResourceQueueTests`, `PageLookerTests`, the script tests, and all UI and Core tests (326 Engine, 4171 UI and 2952 Core, all passed). \|  After turning it back into a single `[Fact]`, I built it with no errors but did not run it again.  **Not verified** - Whether 180 s is enough on a machine as starved as in my experiment. - The non-Windows branch: I only ran on Windows with Edge. | 141855 | 71f95b2d |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: The 30 s wait for the browser to start is unchanged   The test can also fail before the kill: StartElsewhere (tests/Salon.Engine.Tests/HeadlessBrowserTests.cs) waits through Probes.WaitForFile for 30 seconds until the probe has its browser up, while the probe allows itself 60 (tests/QueueProbe/Program.cs, `browser`). docs/salon/tasks/20261225-2357-reviewed/summary.md called this wait the likeliest cause of the two recorded failures, though not shown. This task named only the two causes after the kill, and the author mended both but says nothing of this one. So the test, now in the `process` tier, can still fail on a very busy machine. It would then say `Waited 30 seconds for killed.granted.`, which tells it from a browser that is left. Three tests of HeadlessBrowserTests share the wait and are not marked flaky, so it is no reason to hold this change. If that message is ever seen, bring the wait in line with the probe's 60 seconds for all of them. - unverified: The author's experiments and 10-run counts are not repeated   The temporary tests that brought about each cause, and the 10-row versions behind the two counts of 10 of 10, were removed, so I have only the author's account of them. The committed single [Fact], which the author had not run in that form, passed in all 3 of my runs: once alone, once with HeadlessBrowserTests, TestTierTests and RealUseTests, and once beside ResourceQueueTests, PageLookerTests, HeadlessBrowserTests and all the UI and Core tests. To have the full counts on the committed form, run `dotnet test tests/Salon.Engine.Tests --filter "FullyQualifiedName~HeadlessBrowserKilledStarterTests"` 10 times alone and 10 times during another test run; each is expected to pass in seconds. - unverified: The branch for systems other than Windows was not run   Outside Windows the test waits for HeldTree(browser), as KillAndAwaitTree already does there. I read it and found no fault, but this machine is Windows. Running the same filter on Linux or macOS with Chrome or Edge is expected to pass. | 123766 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `BE48C48AD796AF3A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,451 tests passed

## Tool calls

- implement attempt 1: `read_file` 6, `search_files` 7, `read_log` 1, `test` 10, `report` 2, `delete` 1, `build` 2
- review attempt 1: `read_file` 6, `search_files` 5, `test` 3, 1 refused

## Friction

- waited: 49 min in all to start or for the machine's resources
- refused: review attempt 1: `read_log` refused once: "The task's description does not cite SAL-TK-953, so its log is not given."
- review finding: review attempt 1: passed with findings: "- follow-up: The 30 s wait for the browser to start is unchanged   The test can also fail before the kill: StartElsewhere (tests/Salon.Engine.Tests/HeadlessBrowserTests.cs) waits through Probes.WaitForFile for 30 seconds until the probe has its browser up, while the probe allows itself 60 (tests/QueueProbe/Program.cs, `browser`). docs/salon/tasks/20261225-2357-reviewed/summary.md called this wait the likeliest cause of the two recorded failures, though not shown. This task named only the two causes after the kill, and the author mended both but says nothing of this one. So the test, now in the `process` tier, can still fail on a very busy machine. It would then say `Waited 30 seconds for killed.granted.`, which tells it from a browser that is left. Three tests of HeadlessBrowserTests share the wait and are not marked flaky, so it is no reason to hold this change. If that message is ever seen, bring the wait in line with the probe's 60 seconds for all of them. - unverified: The author's experiments and 10-run counts are not repeated   The temporary tests that brought about each cause, and the 10-row versions behind the two counts of 10 of 10, were removed, so I have only the author's account of them. The committed single [Fact], which the author had not run in that form, passed in all 3 of my runs: once alone, once with HeadlessBrowserTests, TestTierTests and RealUseTests, and once beside ResourceQueueTests, PageLookerTests, HeadlessBrowserTests and all the UI and Core tests. To have the full counts on the committed form, run `dotnet test tests/Salon.Engine.Tests --filter "FullyQualifiedName~HeadlessBrowserKilledStarterTests"` 10 times alone and 10 times during another test run; each is expected to pass in seconds. - unverified: The branch for systems other than Windows was not run   Outside Windows the test waits for HeldTree(browser), as KillAndAwaitTree already does there. I read it and found no fault, but this machine is Windows. Running the same filter on Linux or macOS with Chrome or Edge is expected to pass."

## Files reported changed

- `tests/QueueProbe/Program.cs`
- `tests/Salon.Engine.Tests/HeadlessBrowserTests.cs`
- `tests/Salon.Engine.Tests/ZzTemporaryCauseTests.cs`
