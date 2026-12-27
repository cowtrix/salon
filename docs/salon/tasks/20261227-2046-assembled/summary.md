---
task: 20261227-2046-assembled
address: SAL-TK-1041
workflow: assembled
stopped: gate
started: 2026-12-27T09:46:17Z
ended: 2026-12-27T10:22:56Z
branch: sal/tk-1041
base: 2201b78b0af0ac51885173d277b7ec36f7dda611
tokens: 537172
by-model: claude-opus-5-6=178386, claude-sonnet-5-6=180400
budget: 0
---

# Task 20261227-2046-assembled

## Task

> ## What is wrong
>
> When `dotnet test` runs over several projects and one of them does not compile, the others still run. If their tests pass, salon's report of the run says "The run passed (dotnet-test)", though the command exited with code 1 and the broken project's tests never ran. Agents in six tasks met this (SAL-TK-931, 939, 1003, 1021, 1023, 1032).
>
> The cause is in `src/Salon.Core/DotnetTestReader.cs`, in `ReadText`. Build errors are looked at only where no project gave a result and no test failed. Otherwise the end of the run is taken from the failed tests alone, and `Errors` is never filled.
>
> ## What is wanted
>
> For a run where at least one project gave a result, or a test failed, and at least one project did not build:
>
> - The report's `End` is `Failed`. It is never `Passed`, and never `BrokenOff`: `CheckFaults.Of` (`src/Salon.Core/CheckFaults.cs`) treats most broken-off runs as faults of the machine, and a compile error is a failure of the code.
> - The report names each project that did not build, and lists the build errors, each once. It still lists the projects that ran and every failed test.
> - The one-line forms say both things: that a project did not build, and how many tests failed, if any did. These are `Line` and `Tally` in `src/Salon.Core/ReportText.cs`, and `Line` in `src/Salon.UI/ReportWords.cs`. Today `ReportText.Failed` returns "build failed: N errors" as soon as `Errors` is not empty, which would hide failed tests. `ReportWords.Line` ignores `Errors` for a test report, so it would show a failed run with only passed tests in it.
>
> What stays as it is:
>
> - A run where no project gave a result and the build failed is still `BrokenOff` with the reason "the build failed, so no tests ran".
> - Aborted, hung and stopped runs read as they do now.
> - `CheckFaults.TestsToRunAgain` still returns null beside a coded build error, and `CheckFaults.Of` still finds no fault in a compile error.
> - The reader sees only the text, not the exit code. It does not throw, and does not guess.
>
> ## Things to watch
>
> - An error that is only quoted, in a failed test's message, stack or output, is not a build error. The test reader's main loop already steps over a failed test's block; `DotnetBuildReader` reads the whole output, those blocks included.
> - The project's name is in the `[...csproj]` suffix of an error line, sometimes with `::TargetFramework=...` after it. `src/Salon.Core/DotnetBuildReader.cs` strips that suffix, and `BuildDiagnostic` in `src/Salon.Core/CommandReport.cs` has no field for the project. An error such as NU1101 has the .csproj as its file and no suffix.
> - `src/Salon.Core/BaseFailures.cs` reads build errors from a test run with `DotnetBuildReader`, because the test report did not have them. Its comment near line 34 becomes untrue. An error must not be counted twice there.
> - `Errors` in `CommandReport` is documented as being for a build. Correct that.
>
> ## The real shape of the output
>
> No recording of such a run is in the repository, and it was not checked whether `dotnet test` prints a "Build FAILED" line in one. Do not rely on that line. Get the real output first: put a compile error into one test project, call `test` with `select` over that project and one that passes, read the end of the log with `report` and `log`, then take the error out again. Base the tests' sample on what you saw, either as a recording beside those in `tests/Salon.Core.Tests/Recorded/` (which write the repository's folder as `C:\salon`) or as a short hand-written output of the same shape.
>
> ## Tests
>
> Copy the manner of the tests that are there:
>
> - `tests/Salon.Core.Tests/CommandReaderTests.cs`: one project passes and one has a CS error; the same with a failed test as well; a failed test whose message only quotes a compile error, which gives no build error. `A_build_that_failed_before_the_tests_is_a_run_broken_off` must still pass unchanged.
> - `tests/Salon.Core.Tests/ReportTextTests.cs`: the one-line forms, with and without failed tests.
> - `tests/Salon.Core.Tests/CheckFaultsTests.cs`: the mixed run is no fault, and no test is run again.
> - `tests/Salon.Core.Tests/BaseFailuresTests.cs`: a build error of a mixed run is compared with the base's once.
> - `tests/Salon.UI.Tests/CommandReportUiTests.cs`: the line on the page says that a project did not build.
>
> ## The manual
>
> In `docs/salon/manual/workflows.md`, correct what a report holds (near line 402, where errors are said to be of a build) and what the `dotnet-test` reader does (near line 437), so that both cover a run where some projects did not build. A sentence or two is enough.
>
> ## Done when
>
> A run in which any project did not build never reads as passed, its report names those projects and their errors beside any failed tests, and the tests above show it.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A `dotnet test` run where one project does not compile, while others run or a test fails, now reads as **Failed**, never Passed. The report names each project that did not build and lists its build errors once, beside the projects that ran and every failed test. The selected tests passed; the full check is left to the workflow.  **The real output** (a temporary compile error in `Salon.Eval.Tests`, since removed) had no "Build FAILED" line. The error line was unindented, ended in `[...csproj]` and sat among other projects' output. The reader takes only lines of that shape, plus restore and MSBuild errors.  **What changed** - **Reader:** `DotnetTestReader` fills `Errors` and a new `CommandReport.UnbuiltProjects`, leaving out errors that a failed test only quotes. - **One-line forms:** they read like `A.Tests.csproj did not build; 2 tests failed: …`. The page line reads `1 project did not build, 88 passed`. - **Full report:** build errors now come before the failed tests, so a long list of failures cannot cut them off. - **Page:** `ReportView.razor` also names the projects that did not build. - **Base comparison:** `BaseFailures` still reads errors from the whole output, and only its comment changed. That counts nothing twice and cannot miss a real error. - **Manual:** `workflows.md` describes the new behaviour.  No packages or project references were added.  **Left undone** - **Nothing builds:** with a compile error in `Salon.Core`, the output also had no "Build FAILED" line. So the existing "the build failed, so no tests ran" result does not appear with this .NET version, and the run gets no report. This predates the change, and the task asked to keep that path as it is. It is worth its own task, and the fix must keep the errors visible to agents. - **A rare miss:** if another project's compile error is printed in the middle of a failed test's captured output, it is taken as quoted. The run still reads as Failed, but that project is not named.  **Not verified** - I did not observe real output for a mixed run with failed tests, a restore error, or captured error or debug output. - I did not look at the new page line in a browser, because no mock scene shows it. A UI test covers it. | 180400 | ae83a709 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: xUnit's own log lines can pass a quoted error as real   DotnetBuildReader.IsBuildError takes any line that is not indented, has the shape of an error and ends in [...csproj]. With `--logger "console;verbosity=normal"`, xUnit's runner, as I know it, also logs a failed test's message with each line prefixed, as in `[xUnit.net 00:00:01.05]       C:\x\A.cs(3,5): error CS1002: ; expected [C:\x\A.csproj]`. Such a line stands outside the `Failed ...` block, does not start with a space and matches the pattern, with the prefix taken as part of the file. A quoted error would then name a project that did build. This repository's checks run at the default verbosity, where the recording test-failed.txt shows only the `[FAIL]` line, so they are not affected. Another repository's command could be. Passing over lines that begin with `[xUnit.net` would close it. I found this by reading the pattern and did not run it. - follow-up: An error after a failed test's output is not named   In DotnetTestReader.ReadText, `written` stays set from a `Standard Output Messages:` banner to the next failed test or summary line. A real compile error printed in that stretch is dropped from Errors and UnbuiltProjects. The same happens in ReadFailure to an error printed after a failed test that has a message and no stack trace: it goes into that test's message. The run still reads as Failed, and CheckFaults.TestsToRunAgain and BaseFailures still see the error, because they read the whole output. But the report and its one-line forms name only the failed tests. The text alone does not tell such an error from a quoted one, so leaving it out follows the task's rule not to guess. A line in the report saying that a possible build error was left out would tell the agent to look in the log. - follow-up: A run where nothing builds may get no report   The author saw that `dotnet test` with a compile error in Salon.Core prints no `Build FAILED` line. DotnetTestReader.ReadText gives `the build failed, so no tests ran` only where that line is present, so such a run gets no report at all. The task asked for that path to stay as it is, so this change is right to leave it. The existing test A_build_that_failed_before_the_tests_is_a_run_broken_off uses a hand-written output that has the line. A task of its own could accept IsBuildError lines there. - unverified: No real mixed run with a failed test was read   The author recorded the shape of a real run with one unbuilt project and passing tests. The output with a failed test as well is hand-written in the tests, and I may change no file to make one. To check: put a compile error in tests/Salon.Eval.Tests and a failing assertion in one test of tests/Salon.Core.Tests, then have an agent call `test` with `select` over both. Expect `The run failed (dotnet-test).`, `Salon.Eval.Tests.csproj` under `Projects that did not build`, its CS error once under `Errors`, and the failed test under `Failed tests`. | 356772 |  |

## Stopped attempts

- review attempt 1: began anew

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,949 tests passed

## Tool calls

- implement attempt 1: `read_file` 19, `search_files` 10, `list_files` 4, `test` 5, `report` 3, `delete` 2
- review attempt 1: `read_file` 24, `search_files` 12, `test` 2, `report` 1, 1 refused

## Friction

- waited: 6 min in all to start or for the machine's resources
- refused: review attempt 1: `read_log` refused once: "The task's description does not cite SAL-TK-1032, so its log is not given."
- review finding: review attempt 1: passed with findings: "- follow-up: xUnit's own log lines can pass a quoted error as real   DotnetBuildReader.IsBuildError takes any line that is not indented, has the shape of an error and ends in [...csproj]. With `--logger "console;verbosity=normal"`, xUnit's runner, as I know it, also logs a failed test's message with each line prefixed, as in `[xUnit.net 00:00:01.05]       C:\x\A.cs(3,5): error CS1002: ; expected [C:\x\A.csproj]`. Such a line stands outside the `Failed ...` block, does not start with a space and matches the pattern, with the prefix taken as part of the file. A quoted error would then name a project that did build. This repository's checks run at the default verbosity, where the recording test-failed.txt shows only the `[FAIL]` line, so they are not affected. Another repository's command could be. Passing over lines that begin with `[xUnit.net` would close it. I found this by reading the pattern and did not run it. - follow-up: An error after a failed test's output is not named   In DotnetTestReader.ReadText, `written` stays set from a `Standard Output Messages:` banner to the next failed test or summary line. A real compile error printed in that stretch is dropped from Errors and UnbuiltProjects. The same happens in ReadFailure to an error printed after a failed test that has a message and no stack trace: it goes into that test's message. The run still reads as Failed, and CheckFaults.TestsToRunAgain and BaseFailures still see the error, because they read the whole output. But the report and its one-line forms name only the failed tests. The text alone does not tell such an error from a quoted one, so leaving it out follows the task's rule not to guess. A line in the report saying that a possible build error was left out would tell the agent to look in the log. - follow-up: A run where nothing builds may get no report   The author saw that `dotnet test` with a compile error in Salon.Core prints no `Build FAILED` line. DotnetTestReader.ReadText gives `the build failed, so no tests ran` only where that line is present, so such a run gets no report at all. The task asked for that path to stay as it is, so this change is right to leave it. The existing test A_build_that_failed_before_the_tests_is_a_run_broken_off uses a hand-written output that has the line. A task of its own could accept IsBuildError lines there. - unverified: No real mixed run with a failed test was read   The author recorded the shape of a real run with one unbuilt project and passing tests. The output with a failed test as well is hand-written in the tests, and I may change no file to make one. To check: put a compile error in tests/Salon.Eval.Tests and a failing assertion in one test of tests/Salon.Core.Tests, then have an agent call `test` with `select` over both. Expect `The run failed (dotnet-test).`, `Salon.Eval.Tests.csproj` under `Projects that did not build`, its CS error once under `Errors`, and the failed test under `Failed tests`."

## Files reported changed

- `docs/salon/manual/workflows.md`
- `src/Salon.Core/BaseFailures.cs`
- `src/Salon.Core/CommandReport.cs`
- `src/Salon.Core/DotnetBuildReader.cs`
- `src/Salon.Core/DotnetTestReader.cs`
- `src/Salon.Core/ReportText.cs`
- `src/Salon.Core/TemporaryBroken.cs`
- `src/Salon.UI/Components/ReportView.razor`
- `src/Salon.UI/ReportWords.cs`
- `tests/Salon.Core.Tests/BaseFailuresTests.cs`
- `tests/Salon.Core.Tests/CheckFaultsTests.cs`
- `tests/Salon.Core.Tests/CommandReaderTests.cs`
- `tests/Salon.Core.Tests/ReportTextTests.cs`
- `tests/Salon.Eval.Tests/TemporaryBroken.cs`
- `tests/Salon.UI.Tests/CommandReportUiTests.cs`
