---
task: 20261231-2032-reviewed
address: SAL-TK-1234
workflow: reviewed
steps: SAL-PL-117a
stopped: reviewed
started: 2026-12-31T09:32:26Z
ended: 2026-12-31T10:00:54Z
branch: sal/tk-1234
base: 575ba2f86fc604918ebe305094399a86e49c714c
tokens: 439476
by-model: claude-opus-5-6=108956, claude-sonnet-5-6=221564
budget: 0
---

# Task 20261231-2032-reviewed

## Task

> Build a measuring tool that the person runs by hand, as administrator, in `SAL-PL-117c` and again in `SAL-PL-117h`. No agent can run the script or take a trace. The `build` check proves only that the program compiles, so say in your account what you could not try.
>
> **Read first**
> - The plan, `docs/salon/plans/SAL-PL-117-engine-test-processor-time.md`: "What the figures show", "The stop rule" and "Open" say what the summary is used for. The lines of `SAL-PL-117c` and `SAL-PL-117h` give the exact command lines that the script must accept.
> - `docs/salon/plans/done/SAL-PL-100-construction-guard-trial-and-test-cost.md`, "How to measure": the measuring code to copy unchanged. It is a whole script with its own `param`, so a file of its own in `tests/TestCost/`, called from `measure.ps1`, keeps it unchanged.
> - `docs/salon/manual/plugins/evidence.md`, "Figures taken for SAL-PL-100": the form that recorded figures have. The script writes to this page later. This step does not edit it.
> - `tests/QueueProbe/QueueProbe.csproj`: a small console project under `tests/` to copy the form from. `TestCost.csproj` needs no reference to a project of salon's.
> - `Directory.Build.props`, `Directory.Packages.props` and `nuget.config`: warnings are errors, package versions are central, and nuget.org is the only source. The package is `Microsoft.Diagnostics.Tracing.TraceEvent`, referenced by this program alone. A version that does not exist, or a restore warning, fails the build. Whether the package builds under these settings is open, and this step finds out.
>
> **Settled, where the line leaves room**
> - With two checkouts, every kind of run is made for each: the three measured runs in turn, then the run with one collection at a time, then the ETW run. `SAL-PL-117j` needs the class figures, the tests and the profile of both sides.
> - In `SAL-PL-117h` the script runs from a third worktree that is not in `-Tree` and has not been built. So the script builds and runs the program from its own folder, and does not rely on a checkout's build of it.
> - A test run that exits other than 0 is a failed command: the script stops and names the command. The summary is appended only when everything has run, so a stopped run leaves `evidence.md` as it was.
> - The heading "Figures taken for SAL-PL-117" is made at the first run. A later run adds its summary, under its own label, at the end of that section, which may no longer be the end of the file.
>
> **Traps**
> - "PowerShell as administrator" may be Windows PowerShell 5.1, so the script must work there as well as in 7. In 5.1 a script without a byte order mark is not read as UTF-8, so keep the script to ASCII. `evidence.md` is UTF-8 with characters beyond ASCII, and the default encodings of 5.1 for reading and writing files would damage it. In 5.1, redirecting a native command's error stream under `$ErrorActionPreference = 'Stop'` can stop the script, and a native command's failure does not stop it: check the exit code.
> - `-Tree` and `-Record` may be relative. Resolve them before the script changes folder. The measured command runs in the checkout's folder, and its filter holds `&`, so its quotes must reach `cmd.exe` intact.
> - Read each checkout's commit and changed files at the start, before the script writes anything.
> - One collection at a time: `tests/Salon.Engine.Tests` has no `xunit.runner.json` and no `CollectionBehavior` attribute. The runner is `xunit.runner.visualstudio` 3.1.4 with xunit 2.9.3, and run settings after `--` are the likely way to give it the setting. That has not been tried, which is why the script compares the summed durations with the elapsed time.
> - Start the ETW session before `dotnet test`, so that the runtime's method events of the test host are all seen. Precompiled framework methods may need more than the JIT's events to get names. Follow the processes that the run started by parent process, and tell the test host from the rest.
> - The checkout may be on a Dev Drive (ReFS) and the temporary folder on `C:` (NTFS). The file system kind therefore covers the drivers of both, the filter manager and the virus scanner's filter. Module names are enough for these.
> - The garbage collector is inside the runtime's own native module, while the JIT is a module of its own. Telling garbage collection from the rest of the runtime therefore needs native symbols or the runtime's GC events. Choose one, and have the summary say so where it did not work. The same holds for events that the session lost.
> - Async methods, lambdas and iterators appear as nested types that the compiler made. Take the outermost declaring type before deciding whether a frame is a test class or a test helper, and give the method a name that a reader can find in the source.
> - Test names and method names go into a committed file: check that none carries a path of the machine.
> - `tests/Salon.Core.Tests/TempFolderUseTests.cs` scans every `.cs` file under `tests/` and fails on a call of `Directory.CreateTempSubdirectory`. Let the script make the folder and pass it to the program.
>
> **Done when** `dotnet build -m:6` builds the program through `Salon.slnx` with no warning, the existing tests pass, and a reader can follow each item of the summary that the step's line lists to the code that writes it. In the account, list what only the person's run can show: at least the collection setting, the names of runtime methods and the naming of garbage collection.
>
> The step's line, as the user approved it: **Engine test cost script.** A script `tests/TestCost/measure.ps1` and a console program `tests/TestCost/TestCost.csproj` are added, and `Salon.slnx` lists the program. The script takes a label, one or two checkouts of the repository and the path of `evidence.md`. The script runs unattended, refuses at its start a shell that is not elevated, and stops with the failing command where a command fails. For each checkout the script runs `dotnet build -m:6`, then measures `dotnet test tests/Salon.Engine.Tests --no-build` with the filter of the `test` check, read from `docs/salon/salon.json`, three times, taking two checkouts in turn. The measuring code is that of "How to measure" in `docs/salon/plans/done/SAL-PL-100-construction-guard-trial-and-test-cost.md`, unchanged. The script then makes one run with one test collection at a time and a TRX logger, and says that the class figures are not to be used where the tests' summed durations exceed the elapsed time. The script then makes one run under an ETW session with CPU samples, image loads, processes and the runtime's method events, and the program summarises the samples of the processes that the run started. The script appends one summary under the heading "Figures taken for SAL-PL-117" of `evidence.md`, and keeps traces and TRX files in a folder under the machine's temporary folder. The summary holds: the `MEASURED` lines; the date, the commit and changed files of each checkout, processors, memory, the drives of the checkout and of the temporary folder, and whether the virus scanner's real-time protection was on; the number of tests by outcome; each class with at least 1% of the summed time with its number of tests, and one line for the rest; the sampled seconds of the test host and of the other processes; a table of owner against kind of work; the 40 methods of salon and of the test helpers with the largest share of samples in or below them, each once for a sample, with the main callers of the first ten; the 25 methods with the largest share of their own; and the share of samples with no method name. The owner is the innermost frame of `Salon.Engine`, `Salon.Core`, `Salon.SourceControl.Simulated`, another project of `src`, a test class (a type of the test project whose name ends in `Tests`) or a test helper (any other type of the test project), and otherwise the test runner and runtime. The kind is garbage collection, JIT, JSON, file system (kernel file and filter drivers included) or other. With two checkouts the script also names each test whose outcome differs between them, and each test that only one of them has. No summary holds a path of the machine beyond the drive letters. The step adds no test: the `build` check compiles the program, the review reads the script, and `SAL-PL-117c` runs both.
>
> This is step SAL-PL-117a of the plan in docs/salon/plans/SAL-PL-117-engine-test-processor-time.md.
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I've added the measuring tool in `tests/TestCost/` and ticked `SAL-PL-117a`. `dotnet build -m:6` builds it with no warnings or errors, so `TraceEvent` works under the project's settings. **Neither the scripts nor the program has been run**, and PowerShell has not even parsed the two `.ps1` files.  **What is there** - **`measure.ps1`:** the script for the command lines in `SAL-PL-117c` and `SAL-PL-117h`. It gathers the machine and checkout facts, builds and runs everything, and adds the summary to `evidence.md` only after all runs have passed. - **`job.ps1`:** the measuring code from `SAL-PL-100`, unchanged. - **The program:**   - The TRX figures, including tests that differ between two checkouts, are in `TestResults.cs`.   - The ETW session is in `Profile.cs`.   - The owner, kind and method tables are in `Samples.cs`.   - Readable method names come from `MethodNames.cs`, and path removal from `Scrub.cs`.  I ran `TempFolderUseTests`, `AgentsFileTests`, `TestTierTests` and `RealUseTests`: 39 passed. The full `test` check is left to the next step.  **Package:** `tests/TestCost` references `Microsoft.Diagnostics.Tracing.TraceEvent` 3.1.28, which starts the ETW session and reads the trace. No other project references it. The changed files are all in the step's list.  **Only your run in `SAL-PL-117c` can show** - Whether both scripts run, in Windows PowerShell 5.1 or 7. - Whether the test runner accepts the setting for one collection at a time. - Whether runtime methods get names, especially precompiled framework ones, and whether salon's methods are attributed correctly. - Whether garbage collection is named. - Whether the tests still pass in an elevated shell. The script stops if they don't.  **Choices I made where the step left room** - **Garbage collection** is recognised from the runtime's native symbols, not its GC events. The program downloads them from Microsoft's public symbol server, so the machine needs network access. The server receives the names and ids of modules that show up in samples, which can include third-party drivers such as a virus scanner's. - **File system** covers the kernel's file and filter drivers, and also .NET's `System.IO` file types. - **Main callers** are the nearest salon or test method above, not the runtime frame directly above. An async method resumed by the thread pool shows none. - **Virus scanner:** the summary reports Microsoft Defender's real-time protection only. | 221564 | 03193856 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: Neither script nor the program has been run   I read `tests/TestCost/measure.ps1`, `job.ps1` and every `.cs` file, and `dotnet build -m:6` passed in my worktree. Nobody has parsed or run the two scripts, or taken a trace. The person runs the command line of `SAL-PL-117c` in an elevated PowerShell. Expected: it ends with `Added run first to ...`, `evidence.md` gains `## Figures taken for SAL-PL-117` with `### Run first, <date>` at its end, and the rest of the file is unchanged in `git diff`. A stop before that line leaves `evidence.md` as it was and names the failing command. It also has to show that the engine tests pass in an elevated shell, since a failed test stops the script. - unverified: One collection at a time: setting not tried   `measure.ps1` passes `xUnit.ParallelizeTestCollections=false` and `xUnit.MaxParallelThreads=1` after `--`. In the summary, under "Tests and classes", the summed durations should be no more than the elapsed time. If the setting was ignored, the line "The class figures are not to be used" appears (`TestResults.Classes`). - unverified: Names of precompiled runtime methods   `Profile.cs` asks for the runtime's Jit, NGen and Loader events and no rundown, and `Samples.LoadSymbols` asks Microsoft's symbol server for the rest. Whether this names precompiled framework methods such as those of `System.Private.CoreLib` shows only in a real trace. Look at "Samples with no method name" and the modules listed after it: a large share for `System.Private.CoreLib` means it did not work. The file system kind partly depends on it, as `FileTypes` matches managed `System.IO` names. - unverified: Garbage collection named from native symbols   `Samples.KindOf` tells garbage collection by the names of coreclr's native symbols, which needs network access to msdl.microsoft.com during the run. Expected: the garbage collection column is above zero and the bold line "Garbage collection was not told from the rest of the runtime" is absent. That line appears only where no coreclr frame at all got a name. - follow-up: Summary does not say what "file system" counts   The kind "file system" also takes managed frames of `System.IO.File`, `FileStream`, `Directory` and similar types (`FileTypes` in `Samples.cs`), as well as the kernel's file and filter drivers. The author's account says so, but the text under the owner table does not. `SAL-PL-117d` reads the summary, so its record should state this, or a sentence could be added in `Samples.Table`. - follow-up: Script does not say it calls a symbol server   The profile step sends the names and ids of modules seen in the samples, third-party drivers included, to Microsoft's public symbol server. Only the author's account and a comment in `Samples.cs` say so. A line in the header comment of `measure.ps1` would tell the person who runs it as administrator. | 217912 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2335C7A7A982841B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,398 tests passed

## Tool calls

- implement attempt 1: `read_file` 13, `search_files` 16, `list_files` 4, `build` 2, `report` 1, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 15, `search_files` 8, `list_files` 1, `build` 1

## Friction

- waited: 6 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: Neither script nor the program has been run   I read `tests/TestCost/measure.ps1`, `job.ps1` and every `.cs` file, and `dotnet build -m:6` passed in my worktree. Nobody has parsed or run the two scripts, or taken a trace. The person runs the command line of `SAL-PL-117c` in an elevated PowerShell. Expected: it ends with `Added run first to ...`, `evidence.md` gains `## Figures taken for SAL-PL-117` with `### Run first, <date>` at its end, and the rest of the file is unchanged in `git diff`. A stop before that line leaves `evidence.md` as it was and names the failing command. It also has to show that the engine tests pass in an elevated shell, since a failed test stops the script. - unverified: One collection at a time: setting not tried   `measure.ps1` passes `xUnit.ParallelizeTestCollections=false` and `xUnit.MaxParallelThreads=1` after `--`. In the summary, under "Tests and classes", the summed durations should be no more than the elapsed time. If the setting was ignored, the line "The class figures are not to be used" appears (`TestResults.Classes`). - unverified: Names of precompiled runtime methods   `Profile.cs` asks for the runtime's Jit, NGen and Loader events and no rundown, and `Samples.LoadSymbols` asks Microsoft's symbol server for the rest. Whether this names precompiled framework methods such as those of `System.Private.CoreLib` shows only in a real trace. Look at "Samples with no method name" and the modules listed after it: a large share for `System.Private.CoreLib` means it did not work. The file system kind partly depends on it, as `FileTypes` matches managed `System.IO` names. - unverified: Garbage collection named from native symbols   `Samples.KindOf` tells garbage collection by the names of coreclr's native symbols, which needs network access to msdl.microsoft.com during the run. Expected: the garbage collection column is above zero and the bold line "Garbage collection was not told from the rest of the runtime" is absent. That line appears only where no coreclr frame at all got a name. - follow-up: Summary does not say what "file system" counts   The kind "file system" also takes managed frames of `System.IO.File`, `FileStream`, `Directory` and similar types (`FileTypes` in `Samples.cs`), as well as the kernel's file and filter drivers. The author's account says so, but the text under the owner table does not. `SAL-PL-117d` reads the summary, so its record should state this, or a sentence could be added in `Samples.Table`. - follow-up: Script does not say it calls a symbol server   The profile step sends the names and ids of modules seen in the samples, third-party drivers included, to Microsoft's public symbol server. Only the author's account and a comment in `Samples.cs` say so. A line in the header comment of `measure.ps1` would tell the person who runs it as administrator."

## Files reported changed

- `Directory.Packages.props`
- `Salon.slnx`
- `tests/TestCost/MethodNames.cs`
- `tests/TestCost/Profile.cs`
- `tests/TestCost/Program.cs`
- `tests/TestCost/Samples.cs`
- `tests/TestCost/Scrub.cs`
- `tests/TestCost/TestCost.csproj`
- `tests/TestCost/TestResults.cs`
- `tests/TestCost/job.ps1`
- `tests/TestCost/measure.ps1`
