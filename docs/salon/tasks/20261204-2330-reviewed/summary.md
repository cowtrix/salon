---
task: 20261204-2330-reviewed
address: SAL-TK-195
workflow: reviewed
steps: SAL-PL-18ab
stopped: reviewed
started: 2026-12-04T12:30:30Z
ended: 2026-12-04T12:40:34Z
branch: sal/tk-195
base: 09e7cefde4278e571afe1c4287ab4598ebdba074
tokens: 265434
by-model: claude-opus-5-5=59540, claude-sonnet-5-5=146354
budget: 0
---

# Task 20261204-2330-reviewed

## Task

> Build your step as its line says; the line is the requirement, this is where to look. Read in the plan's branch, nothing run.
>
> Code:
> - `src/Salon.Engine/HeadlessBrowser.cs`: `StartAsync(executable, profile, started, token)` creates the profile folder, starts the browser with `Process.Start`, and connects. The tree is ended only by `DisposeAsync` -> `EndAsync` (`Kill(entireProcessTree: true)`), and the profile removed by `DiscardAsync`, which tries five times and then gives up silently. Nothing ties the browser to the starting process, and nothing looks for profiles left behind.
> - Callers: `src/Salon.Engine/PageLooker.cs` (profile `look-{call}-browser` under `job.Folder`, disposal in a `finally`) and `tests/Salon.Engine.Tests/Scripts/ScriptFixture.cs`, `BrowserAsync` (profile `salon-scripts-<guid>` in the temp folder, ended by `DisposeAsync`).
> - `look` profiles lie in many job folders, so a later start cannot find them by looking in one place. Work out how a start knows which folders salon made, whose process is gone, and which are in use. Never remove by name pattern anything whose owner may still run.
>
> Job objects already in the repository: `src/Salon.Cli/ChildProcesses.cs` (kill on close, puts the current process in the job), `src/Salon.Engine/CommandMeasure.cs` (named jobs for measuring, with assignment of a started process), `tests/QueueProbe/Program.cs` (a probe that does what ChildProcesses does). The starting process may be in such a job already. Children the browser starts before it is put in a job must not escape it. A reused process id must not make a gone owner look alive, nor the reverse.
>
> Tests:
> - `Tier=process`, in `tests/Salon.Engine.Tests`. `Scripts/ScriptFixtureTests.cs` has the existing tests of disposal and of a start that is stopped; keep them passing. `tests/Salon.Core.Tests/TestTierTests.cs` lists `HeadlessBrowser.StartAsync(` among what starts a process.
> - Hold each: a process that started a browser is killed without disposing it and no process of the browser's tree remains; a profile left so is removed at the next start; the profile of a living browser stays.
> - For a process to kill, a helper under `tests/` is allowed. `Salon.slnx` is outside where you may write, so prefer extending an existing helper such as `tests/QueueProbe` (see `QueueProbes` in `ResourceQueueTests.cs` for how it is found and run) over adding a project; `HeadlessBrowser` is internal. A test must leave no browser or profile behind, also when it fails.
>
> Do not change `docs/salon/design.md`. In your last message say what was built and tested on which system, where a system cannot give the guarantee, and anything you could not verify. Why the browser found on 2026-12-04 was left running is not established; do not claim a cause you have not shown.
>
> The step's line, as the user approved it: **Leave no headless browser behind.** The person, 2026-12-04, of headless Edge processes found left running: "this sounds like we've failed to clean up". Found: a headless Edge tree of ten processes, started at 18:21 with `--user-data-dir` `salon-scripts-<guid>` in the temp folder, was still running at 23:20, five hours on, with its profile folder. That profile name is made only in `tests/Salon.Engine.Tests/Scripts/ScriptFixture.cs` (SAL-PL-16). `ScriptFixture.DisposeAsync` ends the browser, so one is left only where the test process ends first: killed at a check's timeout, by an abandon, or by a crash. Which it was is not established. The same may hold of the browser `look` starts through `HeadlessBrowser`. Read in the code on 2026-12-04, nothing run, in a checkout that did not yet hold `HeadlessBrowser.cs` or `ScriptFixture.cs`: `PageLooker` ends its browser and removes its profile only in a `finally`; `ChildProcesses.EndWithThisProcess` in `src/Salon.Cli` ties what a driver starts to the driver with a job that kills on close. Wanted: a browser that `HeadlessBrowser` starts, with every process of its tree, does not outlive the process that started it, however that process ends: on Windows a job object that kills on close or the like, also where that process is in a job already, and elsewhere what the system offers. Where a system cannot give this, the step says so in its last message. A profile folder left by a process that is gone is removed at the next start of a browser, the script tests' folders and `look`'s alike; the folder of a browser whose process still runs is never touched, and nothing salon did not make is removed. A folder that cannot be removed fails no start. Files: `HeadlessBrowser.cs`, and `PageLooker.cs` as needed, in `src/Salon.Engine`; `ScriptFixture.cs` and other tests in `tests/Salon.Engine.Tests`, with a helper process under `tests/` where a test needs one to kill. `design.md` is not changed. Tests, `Tier=process`, hold each: a process that started a browser is killed without disposing it, and no process of the browser's tree remains; a profile left so is removed at the next start; the profile of a living browser stays.
>
> This is step SAL-PL-18ab of the plan in docs/salon/plans/SAL-PL-18-loose-faults.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built step SAL-PL-18ab and ticked it in the plan. A headless browser now ends with the process that started it, and a later browser start removes the profile that process left behind. I built and tested this on Windows 11 only.  ## What was built - **Tie on Windows** (`src/Salon.Engine/BrowserProcess.cs`): the browser is created directly inside its own kill-on-close job, so nothing it starts can slip out before the job applies. The job nests inside any job the starter is already in. The browser inherits none of the starter's handles. - **Tie on Linux and macOS** (same file): a small `/bin/sh` watcher waits on a pipe from the starter. When the pipe closes, it kills the browser and its descendants. - **Profile cleanup** (`src/Salon.Engine/BrowserProfile.cs`):   - Each profile is recorded in `salon-browsers` in the temp folder (`salon-browsers-<user>` elsewhere), so `look`'s profiles in any job folder are found.   - The starter holds its record locked while it lives, so a reused process id cannot confuse whether the owner is gone.   - A folder is removed only if its owner is gone, its browser process is not running, and it holds the `salon-browser` file naming that record.   - A folder that cannot be removed fails no start and is tried again at the next one. - **Existing files:** `HeadlessBrowser.cs` uses both. `PageLooker.cs`, `ScriptFixture.cs` and `design.md` are unchanged. - **Tests:** `HeadlessBrowserTests.cs` is `Tier=process`, and `tests/QueueProbe` gained a `browser` mode as the process to kill. For that I added `InternalsVisibleTo` for `queue-probe` in `Salon.Engine.csproj`, and made `QueueProbes.Track` public. No package or project reference was added.  ## Tested The build passed. I ran `HeadlessBrowserTests`, `ScriptFixtureTests`, `PageLookerTests`, `TestTierTests`, `ResourceQueueTests` and `ArchitectureTests`, and all passed. The new tests show that: - killing the starter leaves no process of the browser's tree; - the next start removes the left profile, while living browsers' profiles stay; - a profile that cannot be removed fails no start and is removed later; - a replaced folder is left alone.  ## Where the guarantee does not hold - **Windows:** if the system refuses to create the job or start the browser in it, the browser is started untied, as `ChildProcesses` does when refused. I did not provoke that path. I also did not separately test a starter that is already in a job. - **Linux and macOS:** this is best effort. A process that has left the browser's tree is not found, for example a helper that detaches itself (I expect the crash handler does), or children left after the main browser process has already exited. If the watcher itself is killed, nothing ends the browser; its profile is then kept while the main browser process runs.  ## Not verified - The Linux and macOS watcher script has never been run. - Profiles left by the earlier code, including the one found on 2026-12-04, have no record, so they are **not** removed. Removing them by name could hit a folder whose owner still runs, so any that remain need deleting by hand. I did not check whether that old browser is still running. - Why that browser was left running is still not established. - I could not look inside the temp folder to check that the test runs left no records or profiles behind. | 146354 | 0beb9425 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Built and tested on Windows 11 only. I ran HeadlessBrowserTests, ScriptFixtureTests and TestTierTests, which include the process tier, and they passed: 4 tests in Core and 16 in Engine. PageLooker, ResourceQueueTests and BrowserTab also passed (33 tests). The salon checks for build and the first test tier passed. - Windows (src/Salon.Engine/BrowserProcess.cs): the browser is started with CreateProcessW and PROC_THREAD_ATTRIBUTE_JOB_LIST. That puts it in a job that kills on close from its first instant, so nothing it starts can escape the job. The job nests inside any job the starter is already in. The job handle is not inherited and is closed in DisposeAsync. I checked the struct layouts against the Windows definitions and they match. If the system refuses to make the job, the browser is started untied. This gap is stated in the class comment. - Elsewhere (Linux and macOS): a /bin/sh watcher waits on a pipe from the starting process. When the pipe closes, it stops and then kills the browser's process tree, using the start time to make sure the process id has not been reused. No test ran on Linux or macOS, so this is unverified. As the class comment says, a descendant that has already left the browser's tree is not found, so this is weaker than the Windows job. - Profiles left behind (src/Salon.Engine/BrowserProfile.cs): each profile gets a record file in one per-user temp folder, so a start finds left profiles of both `look` and the script tests. The owning process holds its record open exclusively, so whether the owner is gone does not rest on a process id. The browser counts as alive by its id and start time; where no start time was recorded, a live process with that id counts as alive, which errs towards keeping the folder. A folder is removed only if its marker file holds the record's id. A folder that cannot be removed is skipped and does not fail the start. The new HeadlessBrowserTests cover a folder that cannot be removed and one replaced by another's. - Not blocking: no test runs the starter inside a job it already has. The probe's `browser` mode never calls Job.EndWithThisProcess, so job nesting is held by reading the code only. It is exercised in practice only when salon's own checks run the tests inside the driver's job. - Not blocking: each start retries an unremovable left folder 5 times with a 200 ms pause between tries. A folder that stays stuck adds up to about a second to every later start until it can be removed. - Not blocking: a profile with an empty record is removed only an hour after the record was written, even though its owner is gone. Only a process that ends between making the record and writing its first line leaves one. - Profile folders from before this change carry no record or marker, so they are never removed. That is correct under the rule that nothing salon did not make is removed. - References: the only one added is InternalsVisibleTo for queue-probe in Salon.Engine.csproj, so the probe can reach the internal HeadlessBrowser. QueueProbe already referenced Salon.Engine. No package or project reference was added. design.md is not changed. PageLooker.cs and ScriptFixture.cs needed no change, because both start their browsers through HeadlessBrowser.StartAsync. - Plan: step ab is ticked whole, which matches what was built. The change claims no cause for the browser found on 2026-12-04. | 119080 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,889 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `test` 2

## Files reported changed

- `src/Salon.Engine/BrowserProcess.cs`
- `src/Salon.Engine/BrowserProfile.cs`
- `src/Salon.Engine/HeadlessBrowser.cs`
- `src/Salon.Engine/Salon.Engine.csproj`
- `tests/QueueProbe/Program.cs`
- `tests/Salon.Engine.Tests/HeadlessBrowserTests.cs`
- `tests/Salon.Engine.Tests/ResourceQueueTests.cs`
