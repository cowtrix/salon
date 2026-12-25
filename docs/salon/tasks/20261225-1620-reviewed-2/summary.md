---
task: 20261225-1620-reviewed-2
address: SAL-TK-882
workflow: reviewed
steps: SAL-PL-79h
stopped: reviewed
started: 2026-12-25T05:20:24Z
ended: 2026-12-25T05:42:00Z
branch: sal/tk-882
base: 42c23536c5ac73b7802fdddc7158c9d89bd129f8
tokens: 323594
by-model: claude-opus-5-6=90070, claude-sonnet-5-6=143454
budget: 0
---

# Task 20261225-1620-reviewed-2

## Task

> Where to start
> - `src/Salon.Cli/Program.cs`: the command table has the `["serve"]` arms (about line 369), and `UsageTemplate` at the top lists each command and says what it does. `ServeAsync` shows how a build of the source tree is known: `Version == SalonHome.Dev`. `ReachOn` and `ReachOff` are the pattern for a small on and off command and its output.
> - `src/Salon.Cli/Composition.cs`: `Services()` registers what the real program is made of, and `Inside(...)` replaces what must not touch the machine in a test. Register the interface to the entry in both, with a stand-in in `Inside` that never reaches the registry. `Program` takes its parts in its constructor.
> - `src/Salon.Launcher/Program.cs` is the `salon` that stands on the path, in `bin` of the data folder (`InstalledBuilds.Bin` in `src/Salon.Cli/SalonHome.cs`). It reads the version in use at each start, so an entry that starts it needs no change after an install. It is a console program, waits for the version it started and passes on its exit code. `src/Salon.Cli/Installer.cs` tells the person to add `bin` to the path, and may not have it there.
>
> Settled
> - The entry belongs to the logged-on user and is kept in that user's part of the registry, so no administrator is asked. It never names a folder under `versions`.
> - `on` twice leaves one entry. `off` with no entry is no error. `off` removes the entry the same salon made, and touches no other program's.
> - Neither `on` nor `off` starts or stops a server that runs now. The output says what was done and that it takes effect at the next logon.
> - A refusal writes nothing, prints one message and exits with `SetupFailed`, as the other refusals of `serve` do. Arguments the command does not know print the usage, as now.
>
> Yours to settle, and to say in the account
> - How no console window is left open, given that both the launcher and the version it starts are console programs. A window that flashes and goes is allowed by the line; one that stays is not. State what you actually tried on Windows and what you did not. No agent can log off and on, and the person does that in the trial SAL-PL-79p.
> - What `on` does where `salon` is not on the user's path: the entry would then start nothing, and the person must be told. Decide between refusing and warning.
> - `Version` is a static property of `Program` that comes from the build, so a test run is always a source build. A test of `on` succeeding needs the build's version, and the system, to be given from outside. Make that the smallest change that lets the command itself be tested, not only the class behind the interface.
>
> Documents
> - `docs/salon/manual/server.md`: the command list at the top, and a short section on starting at logon, with how to stop the machine sleeping in Windows settings and that a machine off or asleep is not reached. Put it outside the text of "Reach from away" as far as possible: SAL-PL-79k may change a line there at the same time. A link from there is enough.
> - `docs/salon/manual/commands.md`: `serve` is not described there now. "Reach from away" shows how a command with on and off is written up.
>
> Tests, in a new `tests/Salon.Host.Tests/AtLogonTests.cs`
> - Run the command with `InProcessSalon.RunAsync` (`tests/Salon.Engine.Tests/InProcessSalon.cs`), whose `register` argument replaces a service with a recording stand-in. Copy the shape of `A_taken_reach_port_is_the_one_named_also_where_it_was_given_as_the_servers_own` in `tests/Salon.Host.Tests/ServeTests.cs`: `SimulatedTestRepo`, `DataFolder`, exit code and output.
> - Cover: a source build refused with no entry made; a system other than Windows refused with no entry made; `on` making one entry that starts the `salon` on the path with `serve` and names no version; `on` then `off` leaving none; `off` leaving another program's entry alone; and no server started by either.
> - No test writes the real registry, and none depends on the machine having salon installed.
>
> Done when those tests and the existing tests of `Salon.Host.Tests` pass.
>
> The step's line, as the user approved it: **Server starts at logon.** `salon serve --at-logon on` makes an entry of the logged-on Windows user that starts the installed `salon serve` at logon, with no administrator and no console window left open, and `off` removes the entry. The entry starts the `salon` on the path, so a later install is what runs. A build of the source tree and a system other than Windows are refused with a message. The entry is made behind an interface this step defines in `src/Salon.Cli`, and no test writes the real registry. The manual says how to stop the machine sleeping in Windows settings, and that a machine off or asleep is not reached. A test is to catch a source build registered at logon, and `off` that leaves the server starting.
>
> This is step SAL-PL-79h of the plan in docs/salon/plans/SAL-PL-79-reaching-salon-from-a-phone.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I built `salon serve --at-logon on\|off` and ticked SAL-PL-79h. The build passes, all 518 tests in `Salon.Host.Tests` pass (including the new `AtLogonTests`), and so do the source and architecture tests I picked.  **What it does** - `on` writes a value named `salon` under your own `Run` key, so no administrator is needed. It runs `conhost.exe --headless "<data folder>\bin\salon.exe" serve`. That is the launcher, so a later install is what runs. - `off` removes the entry only if it starts this salon's launcher. - The registry sits behind `ILogonEntries` in `src/Salon.Cli/LogonEntries.cs`. Tests run against an in-memory stand-in.  **Choices I made** - **No console window:** the headless console host gives the server a console with no window. This needed no change to the launcher, which an install doesn't replace once it exists. - **`salon` not on your path:** `on` neither refuses nor warns, because the entry names the launcher by its full path. It refuses only if no launcher is there, since the entry would then start nothing. - **Another `salon` entry:** if a value named `salon` runs something else, `on` refuses and `off` leaves it alone. - **`off` refusals:** like `on`, `off` is refused from a source build and on systems other than Windows.  **What I tried on Windows 11:** I used a temporary test, since deleted, with the launcher and server built from source in a folder with a space in its path. - Started directly, a Windows Terminal window stayed open. - Under `conhost.exe --headless`, the server listened and no new visible window appeared. - A decoy program at the shorter path did not run, so the plain quoting is right.  That test briefly opened a console window on your desktop, and ran a server on a temporary data folder that it then stopped.  **Not verified** - **A real logon:** I never wrote the registry and couldn't log off and on. That is the trial SAL-PL-79p. I also didn't try an installed build or Windows 10. - **Security tools:** `--headless` is not documented by Microsoft, and some security tools flag it in a `Run` entry because malware uses it to hide windows.  **For later:** a server started at logon has no window, so after an install or `salon reach on` you have to end it in Task Manager or log off. The manual says so; a command to stop the server would be worth adding.  All changed files are within the ones the plan lists. I added no package or project reference. | 143454 | b77b79b1 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: The entry was not tried at a real logon   No agent wrote the Run key or logged off and on. I read the command line `"<system>\conhost.exe" --headless "<data folder>\bin\salon.exe" serve` and did not run it. That it leaves no window rests on the author's own run on Windows 11, with a launcher and server built from source and started by a test, not by Windows at logon. `RunKey` in src/Salon.Cli/LogonEntries.cs, the only code that reaches the registry, has been run by nothing. The author says `--headless` is undocumented and that some security tools flag it in a Run entry. In the trial SAL-PL-79p, look for a window left open, for a warning from a security tool, and that `off` removes the value. - follow-up: `on` may not undo a switch-off in Startup apps   Windows lets a person turn a Run entry off in Settings or Task Manager, under Startup apps, and as far as I know keeps that choice in a separate key (Explorer\StartupApproved\Run), leaving the Run value in place. `AtLogon` in src/Salon.Cli/Program.cs reads and writes only the Run value. So after such a switch-off, `on` would say salon starts from the next logon when it would not. I did not try this. A line in the manual under "Starting at logon" that names Startup apps would be enough, or `on` could read that key and say so. - follow-up: `on` with SALON_HOME set in one terminal misleads   With an installed salon and SALON_HOME set only in that terminal, `on` names the launcher in that folder's `bin`. At logon the variable is absent, so that launcher (src/Salon.Launcher/Program.cs, `SalonHome.Current()`) looks in the machine's own data folder and starts the version in use there, or fails unseen where there is none. server.md hints at this in one sentence; the command's output says nothing. `on` could warn where the data folder is not the machine's (`SalonHome.IsMachineFolder`). - follow-up: No command stops a server that has no window   A server started at logon can be ended only in Task Manager or by logging off, yet `salon reach on` tells the person to start the server again, and a newly installed version runs only after a restart. server.md says how to end it, by the process that `salon serve` names. A command that stops the running server would spare that. | 180140 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `ED2BFECACF86C526`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,851 tests passed

## Tool calls

- implement attempt 1: `read_file` 18, `list_files` 4, `search_files` 8, `test` 5, `delete` 1, `build` 2, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 9, `search_files` 9, `test` 3, 3 refused

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 8 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused 2 times: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- unverified: The entry was not tried at a real logon   No agent wrote the Run key or logged off and on. I read the command line `"<system>\conhost.exe" --headless "<data folder>\bin\salon.exe" serve` and did not run it. That it leaves no window rests on the author's own run on Windows 11, with a launcher and server built from source and started by a test, not by Windows at logon. `RunKey` in src/Salon.Cli/LogonEntries.cs, the only code that reaches the registry, has been run by nothing. The author says `--headless` is undocumented and that some security tools flag it in a Run entry. In the trial SAL-PL-79p, look for a window left open, for a warning from a security tool, and that `off` removes the value. - follow-up: `on` may not undo a switch-off in Startup apps   Windows lets a person turn a Run entry off in Settings or Task Manager, under Startup apps, and as far as I know keeps that choice in a separate key (Explorer\StartupApproved\Run), leaving the Run value in place. `AtLogon` in src/Salon.Cli/Program.cs reads and writes only the Run value. So after such a switch-off, `on` would say salon starts from the next logon when it would not. I did not try this. A line in the manual under "Starting at logon" that names Startup apps would be enough, or `on` could read that key and say so. - follow-up: `on` with SALON_HOME set in one terminal misleads   With an installed salon and SALON_HOME set only in that terminal, `on` names the launcher in that folder's `bin`. At logon the variable is absent, so that launcher (src/Salon.Launcher/Program.cs, `SalonHome.Current()`) looks in the machine's own data folder and starts the version in use there, or fails unseen where there is none. server.md hints at this in one sentence; the command's output says nothing. `on` could warn where the data folder is not the machine's (`SalonHome.IsMachineFolder`). - follow-up: No command stops a server that has no window   A server started at logon can be ended only in Task Manager or by logging off, yet `salon reach on` tells the person to start the server again, and a newly installed version runs only after a restart. server.md says how to end it, by the process that `salon serve` names. A command that stops the running server would spare that."

## Files reported changed

- `docs/salon/manual/commands.md`
- `docs/salon/manual/server.md`
- `src/Salon.Cli/Composition.cs`
- `src/Salon.Cli/LogonEntries.cs`
- `src/Salon.Cli/Program.cs`
- `tests/Salon.Host.Tests/AtLogonTests.cs`
- `tests/Salon.Host.Tests/TempHeadlessProbe.cs`
