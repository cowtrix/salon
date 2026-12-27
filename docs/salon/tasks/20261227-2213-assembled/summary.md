---
task: 20261227-2213-assembled
address: SAL-TK-1047
workflow: assembled
stopped: gate
started: 2026-12-27T11:13:24Z
ended: 2026-12-27T12:46:13Z
branch: sal/tk-1047
base: 7187cf40170a4ea6e562d87a00f53274b6268b5d
tokens: 320421
by-model: claude-opus-5-6=89441, claude-sonnet-5-6=141539
budget: 0
---

# Task 20261227-2213-assembled

## Task

> ## What is wrong
>
> Where `dotnet test` runs and no test project can be built, the run gets no report. The author of SAL-TK-1041 saw it: with a compile error in `Salon.Core`, the output of this .NET version holds no "Build FAILED" line. `ReadText` in `src/Salon.Core/DotnetTestReader.cs` gives its result `BuildFailed` ("the build failed, so no tests ran") only where that line is present, and otherwise returns null. The test `A_build_that_failed_before_the_tests_is_a_run_broken_off` in `CommandReaderTests.cs` does not catch it, because its hand-written output has the line.
>
> SAL-TK-1041 has already made `ReadText` collect the build's own error lines in `buildErrors`, and added `CommandReport.UnbuiltProjects`. It uses them only where some project ran or a test failed. Build on that.
>
> ## What is wanted
>
> **1. A run where nothing ran and the build failed**, which is one with no project's result, no failed test, not aborted and not stopped, and with at least one line that `DotnetBuildReader.IsBuildError` takes:
>
> - `End` is `Failed`, and `Reason` is `DotnetTestReader.BuildFailed`. This is a change: today that result is `BrokenOff`. A compile error is a failure of the code, and a run where only some projects did not build is `Failed` already. Give output that has the "Build FAILED" line the same end, and change the old test and its name to match.
> - `UnbuiltProjects` names each project whose errors were printed, and `Errors` lists each error once. Do not guess at projects that were not built because they depend on one of these: the output does not name them.
> - The text for an agent (`ReportText.Full`) says that the build failed and no tests ran, names the projects and lists the errors. This matters because `Describe` in `src/Salon.Engine/StepTools.cs` gives an agent the report in place of the output: a report without the errors would hide them.
> - The one-line forms say that no tests ran: `Line` and `Tally` in `src/Salon.Core/ReportText.cs`, and `Line` in `src/Salon.UI/ReportWords.cs`, which would otherwise say "1 project did not build, 0 passed". For example: "Salon.Core.csproj did not build, so no tests ran".
> - Output with the "Build FAILED" line whose errors are not in the shape `IsBuildError` takes still gets the result, as now.
>
> **2. xUnit's own log lines.** `DotnetBuildReader.IsBuildError` takes no line that begins with `[xUnit.net`. At the console logger's normal verbosity, xUnit is said to log a failed test's message with that prefix, so an error the message quotes would be taken as real. That shape was not observed, so a hand-written line is enough for the test.
>
> **3. An error that was left out.** Where a line that `IsBuildError` takes stands in a failed test's message, trace or captured output, the reader passes it over, since the test may only quote it. It may be a real error of another project. Count such lines, each different one once and none that `Errors` has already, and let `ReportText.Full` say in one line that so many possible build errors were left out and that the log has them. It changes nothing else: not `End`, not `Errors`, not `UnbuiltProjects`, not the one-line forms. The page needs no change for it, since it shows the whole log.
>
> ## What depends on the result
>
> - `src/Salon.Core/CheckFaults.cs`, `Of`: `neverBegan` goes by the reader and the reason, not the end, so it should hold as it is. A compile error is no fault. A build that crashed before any test ran is one, and with the real output it is now recognised.
> - `src/Salon.Core/BaseFailures.cs`, `Of`: `all` takes `BrokenOff` to mean a run that never began. Change that to the new form, or a base that does not compile is no longer seen to have all of the task's failures.
> - `src/Salon.Core/CommandReport.cs`: the comments on `Reason`, `UnbuiltProjects` and `Errors` say when each is filled. Correct them.
>
> Runs that built and ran tests, and runs that were aborted, hung or stopped, read as before, apart from the line of point 3. A reader never throws and never guesses.
>
> ## The recording
>
> The main test reads real output. Put a compile error into a new file of `src/Salon.Core`, call `test`, keep the whole output, then take the file out again. The run has no report today, so the call's answer gives the output itself. Save it as a new file beside the others in `tests/Salon.Core.Tests/Recorded/`, with the repository's folder written as `C:\salon`; the project embeds every `.txt` there. If the real output differs from what is said here, go by the output and say so in the account.
>
> ## Tests
>
> - `tests/Salon.Core.Tests/RecordedOutputTests.cs`: copy `A_recorded_failed_build_gives_its_error_and_its_warning`. The new recording gives the end, the reason, the project and its error once. This test must fail before the change.
> - `tests/Salon.Core.Tests/CommandReaderTests.cs`: the old test, changed; a quoted error on an `[xUnit.net` line gives no build error; `A_compile_error_that_a_failed_test_quotes_is_no_build_error` extended with the count of what was left out.
> - `tests/Salon.Core.Tests/ReportTextTests.cs`: the full text and the one-line forms where nothing ran, and the line on errors left out.
> - `tests/Salon.Core.Tests/CheckFaultsTests.cs`: without a "Build FAILED" line, a compile error is no fault and a crashed build is one.
> - `tests/Salon.Core.Tests/BaseFailuresTests.cs`: a task and a base that both fail to build with the same error, and run no tests, share all their failures.
> - `tests/Salon.UI.Tests/CommandReportUiTests.cs`: such a check is drawn as failed and not as broken off, says that no tests ran, and names the project and its error.
>
> ## The manual
>
> In `docs/salon/manual/workflows.md`, "Check reports": what a report holds, and under "Readers" what `dotnet-test` does. It now says that a run is broken off where the build failed and no test ran. Correct that, and say in a sentence that possible build errors left out are counted.
>
> ## Done when
>
> A `dotnet test` run where nothing could be built has a report that says so and shows the build's errors, held by the recording, and the tests above pass.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A `dotnet test` run where nothing could be built now gets a report that says so and shows the build's errors. The new tests and the related ones I selected pass.  **The recording.** `tests/Salon.Core.Tests/Recorded/test-unbuilt.txt` is real output, taken with a compile error in a temporary file of `Salon.Core`, which I removed afterwards. It matches your description: no "Build FAILED" line, only the two restore lines and the error. The recording test failed before the change.  **What changed** - **Nothing ran:** the run is `Failed` with the reason "the build failed, so no tests ran", and lists the projects and errors. Output with a "Build FAILED" line gets the same result, and I changed the old test and its name to match. - **One-line forms:** they read like "Salon.Core.csproj did not build, so no tests ran". The page uses the same line. - **xUnit log lines:** a line starting `[xUnit.net` is no longer taken as a build error. That line shape is still unobserved, so its test is hand-written. - **Errors left out:** errors that only stand in what a test printed are counted, and the report's text says the log has them. - **Base comparison:** a base that doesn't compile is still seen to share all the task's failures. - **Manual:** "Check reports" in `workflows.md` is updated.  **Choices you might change** - The line about left-out errors also appears in the brief form of the report, because it is built the same way as the full one. - `CommandReport` has two new members, `NoTestsRan` and `PossibleErrorsLeftOut`.  **Not verified.** I didn't run `dotnet build` on its own or the whole first test tier; the workflow's `check` step does both. I also didn't look at the page in a browser; the new UI test covers how such a check is drawn.  **Follow-up.** If output has "Build FAILED" but its errors aren't in a recognised shape, the agent's report lists none, and they are only in the log. It behaved this way before, and I kept it as the task asked. | 141539 | c1f85376 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Unrecognised build errors stay hidden from the agent   Where `dotnet test` output has "Build FAILED" and errors that `IsBuildError` does not take (for example an error line with no `[…csproj]` suffix), the report has the reason and no errors. `Describe` in src/Salon.Engine/StepTools.cs gives an agent the report in place of the output and adds the log's end only for a cut-short run, so the agent sees no error unless it asks `report` for the log. This was so before the change, and the task asked to keep that result. `Describe` could add the log's end where `NoTestsRan` is true and `Errors` is empty. | 178882 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,986 tests passed

## Tool calls

- implement attempt 1: `read_file` 17, `search_files` 9, `list_files` 1, `test` 11, `report` 1, `delete` 1, `build` 1
- review attempt 1: `read_file` 12, `search_files` 11, `build` 1, `test` 1, 1 refused

## Friction

- waited: 1 h 8 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused once: "lines is given without line. Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- follow-up: Unrecognised build errors stay hidden from the agent   Where `dotnet test` output has "Build FAILED" and errors that `IsBuildError` does not take (for example an error line with no `[…csproj]` suffix), the report has the reason and no errors. `Describe` in src/Salon.Engine/StepTools.cs gives an agent the report in place of the output and adds the log's end only for a cut-short run, so the agent sees no error unless it asks `report` for the log. This was so before the change, and the task asked to keep that result. `Describe` could add the log's end where `NoTestsRan` is true and `Errors` is empty."

## Files reported changed

- `docs/salon/manual/workflows.md`
- `src/Salon.Core/BaseFailures.cs`
- `src/Salon.Core/CommandReport.cs`
- `src/Salon.Core/DotnetBuildReader.cs`
- `src/Salon.Core/DotnetTestReader.cs`
- `src/Salon.Core/RecordedError.cs`
- `src/Salon.Core/ReportText.cs`
- `src/Salon.UI/ReportWords.cs`
- `tests/Salon.Core.Tests/BaseFailuresTests.cs`
- `tests/Salon.Core.Tests/CheckFaultsTests.cs`
- `tests/Salon.Core.Tests/CommandReaderTests.cs`
- `tests/Salon.Core.Tests/Recorded/test-unbuilt.txt`
- `tests/Salon.Core.Tests/RecordedOutputTests.cs`
- `tests/Salon.Core.Tests/ReportTextTests.cs`
- `tests/Salon.UI.Tests/CommandReportUiTests.cs`
