---
task: 20261225-0846-reviewed
address: SAL-TK-850
workflow: reviewed
stopped: gate
started: 2026-12-24T21:46:02Z
ended: 2026-12-24T22:25:30Z
branch: sal/tk-850
base: e1a056f35a60e231774a3dc348370355bf2731e5
tokens: 227759
by-model: claude-opus-5-6=49980, claude-sonnet-5-6=127799
budget: 0
---

# Task 20261225-0846-reviewed

## Task

> Stop Windows from opening an error box when the launcher starts a damaged version
>
> `src/Salon.Launcher/Program.cs` starts the installed version of salon with `Process.Start`. Where that version's executable is damaged, Windows opens a box titled "Unsupported 16-Bit Application" and the launcher waits until a person closes it. Only then is the `Win32Exception` caught and the launcher's own line written: "salon <version> could not be started from <path>: ...".
>
> Seen on 25 December 2026: the test `A_version_that_cannot_be_started_is_reported_in_one_line` in `tests/Salon.Host.Tests/InstallTests.cs` puts such a file in place. When salon's server ran the process tier for a landing, the launcher stood for over 20 minutes with that box open and no child process, and the check was stopped at its limit. Three boxes were open at once, from three runs. Run from another shell the same tests took 45 seconds, probably because a process inherits its error mode from the one that started it. That was not tested, so confirm it.
>
> Wanted:
> - On Windows the launcher opens no such box, whatever error mode it was started with. It writes its one line at once and returns 4. Setting the process's error mode (`SetErrorMode` with `SEM_FAILCRITICALERRORS`, kept together with the flags already set) before starting the version is the likely way; check it against Windows' documentation.
> - The installed version is not left with a changed error mode as a side effect if that can be avoided simply. If it cannot, say so in your last message and say what it changes.
> - Nothing changes on other systems.
> - A test fails without the fix even when the shell that runs the tests has already turned such boxes off. It must not hang when the fix is missing: it gives up after some seconds and ends what it started, so that no box is left on a person's screen.
> - Look for other places in `src` and `tests` that start a file which may not be a program, and say in your last message which may open the same box. Do not change them.
>
> Keep it small. Add no package. The tests concerned are in the process tier; run that class.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: On Windows the launcher no longer opens an error box for a damaged version. It writes its one line and returns 4, even when started with error boxes on. The build passes, and `LauncherTests` passes with the process tier included (the selection ran 60 tests).  **The change** - **Fix** (`src/Salon.Launcher/Program.cs`): before starting the version, the launcher adds `SEM_FAILCRITICALERRORS` to the flags already set, using `SetThreadErrorMode` rather than `SetErrorMode`. This affects only the launcher's thread, so the installed version's error mode is not changed. Other systems are unaffected. - **Test** (`InstallTests.cs`): the existing test now starts the launcher with error boxes turned on, and kills it after 30 seconds. With the fix disabled it failed with that message, although the test run itself had boxes off.  **What I confirmed with temporary probes, since removed** - **Your guess was right:** the launcher inherits its error mode. With `SEM_FAILCRITICALERRORS` set by its parent, the unfixed launcher exited by itself in about 2 seconds. With it clear, it hung. - **Killing the launcher closes its box**, so a failing test leaves nothing on screen. - **The version inherits the launcher's starting mode exactly** (tried with 0, 2, 3 and 0x8000).  **For you to do** - **Replace your installed launcher:** after merging, delete `salon/bin` and install again. An install does not replace an existing launcher. - **Close the old boxes:** four "Unsupported 16-Bit Application" boxes from earlier runs were still open when I looked. I left them alone. My probes and the failing test run opened boxes briefly and closed them by killing their launchers.  **Other places that may open the same box (not changed, and not run)**  \| Where in `src` \| What it starts \| \|---\|---\| \| `Installer.cs:263`, `:400` \| the newly published salon \| \| `TaskLauncher.cs:526` \| salon's own executable \| \| `BrowserProcess.cs:95`, and its `CreateProcessW` path \| the browser, including `tools.look.browser` \| \| `ClaudeCodeProvider.cs:97`, `CodexProvider.cs:109` \| `claude-path`, `codex-path` \| \| `ToolProcess.cs:30`, `PageLooker.cs:104` \| a damaged program named in a `salon.json` command \| \| `TaskEvals.cs:288` \| an eval case's command \| \| `GitProcess.cs:50` \| `git` from the path \|  These inherit the server's error mode, so setting it once when salon starts would probably cover them.  In `tests`, the launcher test is the only one I found that deliberately starts a file that is not a program. The `Commands.Run` helper starts built programs, so it would only meet this if a build produced a damaged one.  **Not verified** - I couldn't open Windows' documentation from here. The choice of call rests on my knowledge of it and on the runs above, on this Windows 11 machine only. - I did not run the slow tier, so the published, installed launcher is untested. Nothing was run on another system. | 127799 | b951b96a |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: The test failing without the fix was not re-run   I may not change files, so I could not take the fix out of `src/Salon.Launcher/Program.cs` and see `A_version_that_cannot_be_started_is_reported_in_one_line` fail. By reading, the test sets its own process's error mode to 0 just before it starts the launcher and puts it back after, so a shell with boxes off does not hide the fault. It kills the launcher after 30 seconds. That the test then fails, and that killing the launcher closes the box, rests on the author's run. - unverified: SetThreadErrorMode not checked against Windows' docs   The task asked for the call to be checked against Windows' documentation. Neither the author nor I could open it here. As I know it, `SetThreadErrorMode` takes the same `SEM_FAILCRITICALERRORS` flag for the calling thread only, and a child inherits the process's mode, not the thread's. That fits the code and the author's probes. The launcher makes the call and `Process.Start` on the same thread, with no await between them. - follow-up: The launcher already installed keeps the fault   `salon install` builds the launcher only where `salon/bin` has none (`hasLauncher` in `src/Salon.Cli/Installer.cs:122-143`; `docs/salon/manual/installing.md` says the same). After the merge, delete `salon/bin` in the data folder and install again, or the `salon` on the path still opens the box. - follow-up: Other starts in src can still open the same box   The author's list of other `Process.Start` places matches what I found in `src`, except that it leaves out `src/Salon.Cli/EvalCommand.cs:481`, which starts `git` from the path. The likeliest are those whose program a person's settings name: `ToolProcess.cs:30`, `PageLooker.cs:104`, `BrowserProcess.cs:95` and `:384`, `ClaudeCodeProvider.cs:97` and `CodexProvider.cs:109`. The task said not to change them. One task could set the error mode once where the `salon` program starts, but every process it starts, agents and checks among them, would then inherit it. | 99960 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,425 tests passed

## Tool calls

- implement attempt 1: `read_file` 15, `list_files` 4, `search_files` 10, `build` 2, `test` 8, `report` 2, `delete` 1, 1 refused
- review attempt 1: `read_file` 4, `search_files` 9, `test` 1

## Friction

- waited: 28 min in all to start or for the machine's resources
- refused: implement attempt 1: `read_file` refused once: "The requested line is past the end of the file."
- review finding: review attempt 1: passed with findings: "- unverified: The test failing without the fix was not re-run   I may not change files, so I could not take the fix out of `src/Salon.Launcher/Program.cs` and see `A_version_that_cannot_be_started_is_reported_in_one_line` fail. By reading, the test sets its own process's error mode to 0 just before it starts the launcher and puts it back after, so a shell with boxes off does not hide the fault. It kills the launcher after 30 seconds. That the test then fails, and that killing the launcher closes the box, rests on the author's run. - unverified: SetThreadErrorMode not checked against Windows' docs   The task asked for the call to be checked against Windows' documentation. Neither the author nor I could open it here. As I know it, `SetThreadErrorMode` takes the same `SEM_FAILCRITICALERRORS` flag for the calling thread only, and a child inherits the process's mode, not the thread's. That fits the code and the author's probes. The launcher makes the call and `Process.Start` on the same thread, with no await between them. - follow-up: The launcher already installed keeps the fault   `salon install` builds the launcher only where `salon/bin` has none (`hasLauncher` in `src/Salon.Cli/Installer.cs:122-143`; `docs/salon/manual/installing.md` says the same). After the merge, delete `salon/bin` in the data folder and install again, or the `salon` on the path still opens the box. - follow-up: Other starts in src can still open the same box   The author's list of other `Process.Start` places matches what I found in `src`, except that it leaves out `src/Salon.Cli/EvalCommand.cs:481`, which starts `git` from the path. The likeliest are those whose program a person's settings name: `ToolProcess.cs:30`, `PageLooker.cs:104`, `BrowserProcess.cs:95` and `:384`, `ClaudeCodeProvider.cs:97` and `CodexProvider.cs:109`. The task said not to change them. One task could set the error mode once where the `salon` program starts, but every process it starts, agents and checks among them, would then inherit it."

## Files reported changed

- `src/Salon.Launcher/Program.cs`
- `tests/Salon.Host.Tests/InstallTests.cs`
- `tests/Salon.Host.Tests/ProbeTemp.cs`
- `tests/StubSalon/Program.cs`
