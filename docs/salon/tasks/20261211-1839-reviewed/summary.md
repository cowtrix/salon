---
task: 20261211-1839-reviewed
address: SAL-TK-314
workflow: reviewed
steps: SAL-PL-21u
stopped: reviewed
started: 2026-12-11T07:39:48Z
ended: 2026-12-11T08:09:01Z
branch: sal/tk-314
base: 657391db7047fcd9640e63dd2f810e2906517f63
tokens: 127784
by-model: claude-opus-5-5=30832, claude-sonnet-5-5=66120
budget: 0
---

# Task 20261211-1839-reviewed

## Task

> Plan SAL-PL-21 (docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md) cuts salon's tests to those that earn their place and makes the rest cheaper to run. This step shares the host page's fixture. The host tests' move off git (SAL-PL-21m, three parts) is merged, so read the files as they now stand.
>
> Do, in tests/Salon.Host.Tests/HostTests.cs: the tests of the class `HostTests` that write nothing share one repository, one set of tasks and one server through an xunit fixture (class or collection fixture). A test that writes (to the repository, the tasks, a log or anything the server serves) keeps a repository and server of its own. Judge "writes nothing" by reading each test and what its requests do on the server, not by its name; a POST or a command that records anything is a write. The shared tests must not depend on the order they run in, and must not fail on a busy machine (FolderTaskFeed.Refresh waits only SeekPatience for a repository to open, so the fixture waits until the feed holds what the tests ask for).
>
> Every behaviour asserted before is still asserted; change no assertion beyond what sharing needs (for example a count that now sees the shared tasks must stay as exact as before). The comment above the `process` mark of each class that uses TestRepo stays true. Markup assertions are left as they are: they are SAL-PL-21r's. Leave other test projects, tests/Salon.Eval.Tests and src/ alone.
>
> Done when `build` and `test` pass, the changed classes have been run through the `test` tool's selection, and your last message reports the time they take before and after (run them before you change anything), counts before and after by tier as "How a deletion is checked" in the plan asks, and which tests share the fixture and which keep their own and why.
>
> The step's line, as the user approved it: **Share the host page's fixture.** The tests of the class `HostTests` in `tests/Salon.Host.Tests/HostTests.cs` that write nothing share one repository, one set of tasks and one server through an xunit fixture, and a test that writes keeps a repository and server of its own. Every behaviour asserted before is still asserted, and the comment above the `process` mark of each class that uses `TestRepo` stays true. The step runs the changed classes and reports the time they take before and after.
>
> This is step SAL-PL-21u of the plan in docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The tests of `HostTests` that only read now share one repository, one set of tasks and one server. After the change the class passes: 32 tests (31 of `HostTests` and 1 of `HostSourceTests`) in 1m 26s.  **The change** is all in `tests/Salon.Host.Tests/HostTests.cs`. A nested class, `HostTests.Served`, is the class fixture. It builds the two tasks (`at-gate`, `gave-up`) and the server, and waits until the feed holds both tasks. It is nested so that the existing `process` mark and its comment cover its use of `TestRepo`, and that comment is still true. No assertion or markup check changed.  **Which tests share and which keep their own** - **Share the fixture:** every test in `HostTests` except one. Each only sends GETs, reads the server's address, or opens a connection. The one POST, `/_blazor/negotiate` in the origin test, records nothing in the repository, tasks or logs. - **Keeps its own:** `Serving_pages_changes_nothing_in_the_repository`. It writes nothing, but on a server other tests had already used, anything written the first time a page is served would be in place before its first snapshot. It builds a second `Served` so it still catches that.  **Time** - **Before:** I have no figure. I ran the unchanged class twice and neither run finished within the 600-second tool limit. Both included build time, though the second had little to build. - **After:** 1m 26s of test time, and 95.8s for the whole `test` call.  **Counts, from `HostTests.cs`** (no test was added, removed or moved between tiers, so before and after are the same):  \| Tier \| `[Fact]` \| `[Theory]` \| `[InlineData]` rows \| \|---\|---\|---\|---\| \| first (`HostSourceTests`) \| 1 \| 0 \| 0 \| \| `process` (`HostTests`) \| 15 \| 4 \| 16 \| \| `slow` \| 0 \| 0 \| 0 \| \| `live` \| 0 \| 0 \| 0 \|  No test was removed or merged. I did not run the first tier or get its total from the `test` tool; salon's check runs it next. I also did not run `build` on its own, though the project built as part of the passing `test` call. | 66120 | 5790788b |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No blocking findings. Every test of `HostTests` except one now shares one repository, its two tasks and one server through `IClassFixture<HostTests.Served>` (`tests/Salon.Host.Tests/HostTests.cs:18-74`). I read each test: they send GET requests, raw requests that are refused, and Origin checks. None writes to the repository, the tasks, a log or anything the server serves. `HostApp` has no POST, PUT or DELETE endpoint, only the Origin-refusing middleware (`src/Salon.Host/HostApp.cs:219`). - `Serving_pages_changes_nothing_in_the_repository` (`HostTests.cs:339`) keeps a server of its own, built from a fresh `Served`. Its comment gives the reason: a server that other tests have already asked would hide what a first serving writes. The reason is sound, and the server is disposed in a `finally`. - No assertion changed except the move from `_gate` to `served.Gate.TaskBranch`. The exact count of 2 'Waiting on you' still holds, because the shared repository holds only the two tasks the fixture makes. - The fixture still waits until the feed holds both tasks (`HeldTask.WaitFor`) before any test runs, so a busy machine is covered as before. The shared tests don't depend on the order they run in. The comment above the `process` mark ('the server is built, which can be given no other source control') is still true. - Minor, not blocking: `A_request_sent_by_a_page_that_is_not_this_servers_own_is_refused` sends POST `/_blazor/negotiate` with the server's own Origin. SignalR then keeps a pending connection in memory on the shared server. Nothing is served from it and no other test sees it, so I don't count it as a write in the brief's sense. Read strictly, though, the brief says 'a POST … that records anything is a write'. - The plan's box for `u` is ticked, and the code builds the step whole. - I ran `Salon.Host.Tests.HostTests` through `test` (this includes the `process` tier, which the task's checks leave out): 31 passed, 0 failed, 49 s. I couldn't see the author's last message, so I couldn't check the before and after timings, counts by tier, or the list of shared and own-server tests that the brief asks for. | 61664 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2BDECB6EA5400FF8`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,922 tests passed

## Tool calls

- implement attempt 1: `test` 4, `plan_step` 1
- review attempt 1: `test` 1

## Friction

- broke off: implement attempt 1: `test` was stopped at a call's time
- broke off: implement attempt 1: `test` was stopped at a call's time
- review finding: review attempt 1: passed with findings: "- No blocking findings. Every test of `HostTests` except one now shares one repository, its two tasks and one server through `IClassFixture<HostTests.Served>` (`tests/Salon.Host.Tests/HostTests.cs:18-74`). I read each test: they send GET requests, raw requests that are refused, and Origin checks. None writes to the repository, the tasks, a log or anything the server serves. `HostApp` has no POST, PUT or DELETE endpoint, only the Origin-refusing middleware (`src/Salon.Host/HostApp.cs:219`). - `Serving_pages_changes_nothing_in_the_repository` (`HostTests.cs:339`) keeps a server of its own, built from a fresh `Served`. Its comment gives the reason: a server that other tests have already asked would hide what a first serving writes. The reason is sound, and the server is disposed in a `finally`. - No assertion changed except the move from `_gate` to `served.Gate.TaskBranch`. The exact count of 2 'Waiting on you' still holds, because the shared repository holds only the two tasks the fixture makes. - The fixture still waits until the feed holds both tasks (`HeldTask.WaitFor`) before any test runs, so a busy machine is covered as before. The shared tests don't depend on the order they run in. The comment above the `process` mark ('the server is built, which can be given no other source control') is still true. - Minor, not blocking: `A_request_sent_by_a_page_that_is_not_this_servers_own_is_refused` sends POST `/_blazor/negotiate` with the server's own Origin. SignalR then keeps a pending connection in memory on the shared server. Nothing is served from it and no other test sees it, so I don't count it as a write in the brief's sense. Read strictly, though, the brief says 'a POST … that records anything is a write'. - The plan's box for `u` is ticked, and the code builds the step whole. - I ran `Salon.Host.Tests.HostTests` through `test` (this includes the `process` tier, which the task's checks leave out): 31 passed, 0 failed, 49 s. I couldn't see the author's last message, so I couldn't check the before and after timings, counts by tier, or the list of shared and own-server tests that the brief asks for."

Said by agents, in their own words:

- implement attempt 1:
  > The step asked for HostTests' time before the change, but the class (a git setup per case) did not finish within the 10-minute tool call limit, twice. About 20 of the step's 30 minutes went on it and no figure came of it. A longer limit for process classes, or the time given in the brief, would have spared it.

## Files reported changed

- `tests/Salon.Host.Tests/HostTests.cs`
