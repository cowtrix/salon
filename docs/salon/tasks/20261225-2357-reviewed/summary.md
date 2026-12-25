---
task: 20261225-2357-reviewed
address: SAL-TK-898
workflow: reviewed
stopped: gate
started: 2026-12-25T12:57:56Z
ended: 2026-12-25T13:20:34Z
branch: sal/tk-898
base: 8b0ad60d4896cd47a40b7bd3013cef2c31fb59a0
tokens: 638278
by-model: claude-opus-5-6=147397, claude-sonnet-5-6=343484
budget: 0
---

# Task 20261225-2357-reviewed

## Task

> Five tests have failed only while the machine was busy. Find the cause of each by reading, say for each whether the code or the test is wrong, and mend that.
>
> They were seen on Windows with the process tests of seven projects and the first tier running at once. The first three each passed three times alone on the same commit, ad8e6e4c. Do not try to reproduce the load, and the reviewer need not either: reason from the code.
>
> Rules:
>
> - A longer wait alone is no mend.
> - Where the code is wrong, mend the code, with a test that fails without the mend and needs no load.
> - Where the cause cannot be found, say so plainly and mark the test `flaky`, as "Build and test" in `AGENTS.md` says. A class may carry `[Trait("Tier", "process")]` already, and then a method marked `flaky` has both. Make sure the marked test leaves the `Tier=process` run and the first tier.
> - Keep the tests' names; the manual names one.
>
> The leads below come from reading and are not proven. Check each before you act on it.
>
> 1. `A_server_that_was_killed_does_not_block_the_next_nor_leave_it_its_address`, `tests/Salon.Host.Tests/ServeTests.cs`. The second server said `salon is already serving at http://127.0.0.1:56702 (process 179780, version dev)` right after the first was killed.
>    - `ServerLock.Take` in `src/Salon.Cli/ServerLock.cs` answers any `IOException` on the lock file with the owner that `serve.owner` names, at once. It does not ask whether that process is alive, and does not try the lock again. A killed server leaves `serve.owner` behind.
>    - If the lock is let go a moment late, a person who starts salon again at once meets this too, and the fault is in the code.
>    - `ProcessIdentity.IsAlive` in `src/Salon.Engine/ProcessIdentity.cs` tells whether a process lives. The owner file holds no start time, and process ids are given out again. Another build may read the file, so it must stay readable.
>    - A server that truly runs is still refused, promptly and with the same words.
>
> 2. `The_server_starts_a_ready_step_once_and_its_task_is_merged_into_the_plans_branch`, `tests/Salon.Host.Tests/PlanRunnerTests.cs`. `Landing` was null after `await runner.Checks`.
>    - Just before, the test calls `RunOnceAsync` on `runner` and then on a second `PlanRunner`. Each may begin the landing's checks in the background (`_checking` in `src/Salon.Host/PlanRunner.cs`).
>    - `PlanBranches.CheckLandingAsync` returns without a word where another run holds the checks' lock (`TakeChecks`). If the second runner got the lock first, `runner.Checks` ends at once while the second runner's checks still run, and nobody waits for those.
>
> 3. `The_queue_shows_the_command_that_runs_in_a_place_an_earlier_call_asked_for`, case `grantedBetween: False`, `tests/Salon.Engine.Tests/ToolQueueTests.cs`. After the full five minutes `queue.Read().Claims` was empty. This is a first-tier test.
>    - The test gives `callWait` 300 ms on a real clock. If the "Later" call is not granted its place in that time, it is answered that it still waits (`src/Salon.Engine/StepTools.cs`, at `_callWait`), and no command ever runs. The place is kept, granted, and let go after its grace of one minute (`src/Salon.Engine/WaitingPlaces.cs`), which leaves no claim.
>    - `TableCommandRunner.ArrivedAsync` in the same test project returns `SemaphoreSlim.WaitAsync(within)` as a plain `Task`, so a wait that ran out looks like an arrival. It should fail and say so. Other tests call it too.
>
> 4. `Cancelling_a_step_ends_the_run_and_leaves_no_process`, `tests/Shared/AdapterContractTests.cs`. Seen twice, with no error text. One failure on record was in the Claude Code adapter's project.
>    - When a step is cancelled, the `finally` in `src/Salon.Providers.ClaudeCode/ClaudeCodeProvider.cs` kills the process and does not wait for its end. Its own timeout path does wait, and so does `src/Salon.Providers.Codex/CodexProvider.cs` in both cases. The test then allows five seconds.
>    - The helper `StubId` may also read `stub.pid` while the stub is writing it.
>
> 5. `A_browser_whose_starter_is_killed_leaves_no_process_of_its_tree`, `tests/Salon.Engine.Tests/HeadlessBrowserTests.cs`. Seen twice, with no error text.
>    - It could fail in three places: the 30 seconds that `StartElsewhere` waits for the browser to be up, the count of the tree, and the 30 seconds for the tree to end. `QueueProbes.WaitFor` in `ResourceQueueTests.cs` sets the 30 seconds.
>    - `KillAndAwaitTree` in the same file notes that with the starter gone nothing hurries the browser's end, and allows 180 seconds.
>    - `src/Salon.Engine/BrowserProcess.cs` ties the browser to its starter with a job, and raises an ending process's threads in `Hurry` only when salon itself ends the browser.
>
> Where the same fault stands in a neighbouring test of the same file, mend it there too. Go no further.
>
> Run the tests you change by name, the process tests among them: no check of this task runs the process tier.
>
> Done when: your account names, for each of the five, the cause and the lines that show it, whether the code or the test was wrong, and what was mended or why it is marked `flaky`; a cause that is likely but not shown is called that; and the changed tests pass.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: All five are dealt with: four are mended, and the browser test is marked `flaky` because I couldn't find its cause. The build passed, and the changed tests passed when run by name, process tests included. I did not run the whole first tier; the `check` step does that. Nothing was reproduced under load.  **1. Killed server blocks the next (`ServeTests`): code and test both wrong** - **Code:** `ServerLock.Take` named whoever `serve.owner` listed on any `IOException`, without asking whether that process was alive or trying again. - **Mend:** at `src/Salon.Cli/ServerLock.cs:48`, only a living owner is refused at once. Otherwise it retries for up to 2 seconds. The owner file now also holds a start time, and older builds can still read it. - **Test:** `TestHome.StopAsync` waited only with `WaitForExitAsync`, which can return while the killed process still holds its files. It now waits fully (`TestHome.cs:81`). - **Certainty:** the wrong message follows from the code. That a late lock caused this particular failure is likely, not shown. - **Proof:** two new tests. With the retry switched off, both rows of the lock test failed.  **2. Plan runner, `Landing` was null: test wrong** - **Cause:** both runners start the landing's checks. The one that doesn't get the checks' lock returns silently (`PlanBranches.cs:363`), and the test awaited only the first runner. - **Mend:** it now awaits both (`PlanRunnerTests.cs:125`). This is shown by reading.  **3. Tool queue, no claim after five minutes: test wrong** - **Cause:** the "Later" call had to be granted within 300 ms of real time (`StepTools.cs:785`). Otherwise no command ran, and its place was later dropped. - **Mend:** the test and one neighbour with the same fault now end the wait by hand. `ArrivedAsync` now fails when its wait runs out.  **4. Cancelled step leaves a process: code and test both wrong** - **Code:** the Claude Code adapter killed the process on cancel and didn't wait. Codex did wait, but `WaitForExitAsync` returned too early there too. - **Mend:** both now use `KillAndWaitAsync`, which returns once the process has fully ended. - **Proof:** the contract test now checks this with no grace time (`AdapterContractTests.cs:233`). It failed for both adapters before the mend and passes after. - **Test:** the stub wrote `stub.pid` twice into the same folder in the Claude Code tests, so the test could read it half-written. It is now written once, whole. - **Certainty:** both faults are real. Which one caused the two recorded failures is not shown.  **5. Killed browser starter: cause not found, marked `flaky`** - **Likeliest:** the 30-second wait for the browser to start (`HeadlessBrowserTests.cs:230`), while the helper process itself allows 60 seconds. This is not shown, and a longer wait alone is no mend. - **Less likely:** the 30-second wait for the processes to end. An earlier task found that a killed browser process gets its exit code before it finishes closing, and this check only needs the exit code. - **Mend:** none. To leave the `Tier=process` run, the test had to move to its own class, `HeadlessBrowserKilledStarterTests`, with the same test name. The shared setup is now in a base class.  **Left for later** - `src/Salon.Engine/ToolProcess.cs:57` has the same early-return wait after killing a build or test command. I left it and posted it to the board. - Tests that call `ArrivedAsync` with 30 to 120 seconds now fail if that time runs out, where before they carried on. - The adapter timeout test still assumes the stub starts within 3 seconds.  No docs need changing. | 343484 | 747084e4 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: Proofs that tests failed before the mends were not rerun   I may change no file, so I did not switch off a mend to see its test fail. By reading: the old ServerLock.Take named the owner on the first IOException, so both rows of A_lock_let_go_a_moment_after_its_server_ended_is_taken would have thrown; and the Claude Code adapter's cancel path had no wait after Kill, so WaitForExit(0) on a process closing 200,000 handles would have been false. For Codex the proof rests on WaitForExitAsync returning once the exit code is set, which SAL's own record docs/salon/tasks/20261215-0040-reviewed/summary.md also reports. - unverified: InstallTests was compiled but not run   tests/Salon.Host.Tests/InstallTests.cs:272 changed only to pass Thread.Sleep to ServerLock.Take. I built it and did not run it. I ran by name, with every tier: ToolQueueTests, PlanRunnerTests, the Serve classes, HeadlessBrowserTests, HeadlessBrowserKilledStarterTests and both adapter test projects. All passed. The rest of the process tier was not run. - follow-up: ToolQueueTests:345 can still see a place not yet granted   A_call_that_takes_a_place_already_granted_is_not_shown_waiting (tests/Salon.Engine.Tests/ToolQueueTests.cs) waits until queue.Claims.Count == 1. FakeQueue.ClaimAsync adds to Claims just before it returns, so the place's Claim task may not have completed when the second call begins. TellOnce would then record a second ResourceQueued and the test's assertion on it would fail; were the thread held over 200 ms, the call would be answered that it still waits. The window is a few instructions, it was there before this change, and it is mainly another fault than the 300 ms grant that was mended. - follow-up: Installer.cs:307 has the same early-return wait after a kill   src/Salon.Cli/Installer.cs:304-307 kills a process tree and then waits with WaitForExitAsync alone, which may return while the process still holds its files. It is the same pattern as src/Salon.Engine/ToolProcess.cs:57, which the author already reported. Both lie outside this task; one step could mend them together. - follow-up: The adapter timeout test needs its stub up in 3 seconds   A_step_that_outlives_its_timeout_ends_as_timed_out_and_leaves_no_process (tests/Shared/AdapterContractTests.cs:238) gives the step 3 seconds and then reads StubId()!.Value. On a busy machine the stub may be killed before it has written stub.pid, and the test then fails on a null. The author named this and left it, as it is another fault than the one in the cancelling test. | 294794 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `25E93DB08A4A5C33`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,028 tests passed

## Tool calls

- implement attempt 1: `read_file` 30, `search_files` 27, `test` 7, `build` 1, `post` 1, 2 refused
- review attempt 1: `read_file` 19, `build` 1, `search_files` 13, `test` 2, 1 refused

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- unverified: Proofs that tests failed before the mends were not rerun   I may change no file, so I did not switch off a mend to see its test fail. By reading: the old ServerLock.Take named the owner on the first IOException, so both rows of A_lock_let_go_a_moment_after_its_server_ended_is_taken would have thrown; and the Claude Code adapter's cancel path had no wait after Kill, so WaitForExit(0) on a process closing 200,000 handles would have been false. For Codex the proof rests on WaitForExitAsync returning once the exit code is set, which SAL's own record docs/salon/tasks/20261215-0040-reviewed/summary.md also reports. - unverified: InstallTests was compiled but not run   tests/Salon.Host.Tests/InstallTests.cs:272 changed only to pass Thread.Sleep to ServerLock.Take. I built it and did not run it. I ran by name, with every tier: ToolQueueTests, PlanRunnerTests, the Serve classes, HeadlessBrowserTests, HeadlessBrowserKilledStarterTests and both adapter test projects. All passed. The rest of the process tier was not run. - follow-up: ToolQueueTests:345 can still see a place not yet granted   A_call_that_takes_a_place_already_granted_is_not_shown_waiting (tests/Salon.Engine.Tests/ToolQueueTests.cs) waits until queue.Claims.Count == 1. FakeQueue.ClaimAsync adds to Claims just before it returns, so the place's Claim task may not have completed when the second call begins. TellOnce would then record a second ResourceQueued and the test's assertion on it would fail; were the thread held over 200 ms, the call would be answered that it still waits. The window is a few instructions, it was there before this change, and it is mainly another fault than the 300 ms grant that was mended. - follow-up: Installer.cs:307 has the same early-return wait after a kill   src/Salon.Cli/Installer.cs:304-307 kills a process tree and then waits with WaitForExitAsync alone, which may return while the process still holds its files. It is the same pattern as src/Salon.Engine/ToolProcess.cs:57, which the author already reported. Both lie outside this task; one step could mend them together. - follow-up: The adapter timeout test needs its stub up in 3 seconds   A_step_that_outlives_its_timeout_ends_as_timed_out_and_leaves_no_process (tests/Shared/AdapterContractTests.cs:238) gives the step 3 seconds and then reads StubId()!.Value. On a busy machine the stub may be killed before it has written stub.pid, and the test then fails on a null. The author named this and left it, as it is another fault than the one in the cancelling test."

## Files reported changed

- `src/Salon.Cli/Program.cs`
- `src/Salon.Cli/ServerLock.cs`
- `src/Salon.Providers.Abstractions/ProcessEnding.cs`
- `src/Salon.Providers.ClaudeCode/ClaudeCodeProvider.cs`
- `src/Salon.Providers.Codex/CodexProvider.cs`
- `tests/Salon.Engine.Tests/HeadlessBrowserTests.cs`
- `tests/Salon.Engine.Tests/TableCommandRunner.cs`
- `tests/Salon.Engine.Tests/ToolQueueTests.cs`
- `tests/Salon.Host.Tests/InstallTests.cs`
- `tests/Salon.Host.Tests/PlanRunnerTests.cs`
- `tests/Salon.Host.Tests/ServeTests.cs`
- `tests/Salon.Host.Tests/TestHome.cs`
- `tests/Shared/AdapterContractTests.cs`
- `tests/StubClaude/Program.cs`
