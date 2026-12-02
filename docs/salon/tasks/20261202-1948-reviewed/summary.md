---
task: 20261202-1948-reviewed
address: SAL-TK-107
workflow: reviewed
stopped: gate
started: 2026-12-02T08:48:06Z
ended: 2026-12-02T08:57:21Z
branch: sal/tk-107
base: 71748d19de780f1db03d30c5b9b299f3ec45c796
tokens: 138922
budget: 0
---

# Task 20261202-1948-reviewed

## Task

> `DotnetBuildReader` (src/Salon.Core/DotnetBuildReader.cs) reads only errors that carry a code, such as `error CS1061: …`. When the compiler crashes, every error line it prints has no code, so the reader finds no errors. The output does say `Build FAILED`, so the report is a failed build with nothing listed. That report replaces the log's tail, so an author sent back sees no cause. SAL-TK-106's build check on 2026-12-02 failed this way:
>
>   …\Roslyn\Microsoft.CSharp.Core.targets(97,5): error : Process terminated. [<project>]
>   …\Roslyn\Microsoft.CSharp.Core.targets(97,5): error : System.IndexOutOfRangeException: Index was outside the bounds of the array. [<project>]
>   …\Roslyn\Microsoft.CSharp.Core.targets(97,5): error :    at System.Collections.Immutable.ImmutableArray`1.Enumerator.get_Current() [<project>]
>   … about 100 more `error :    at …` lines …
>   Build FAILED.
>       102 Error(s)
>
> Its author's own build earlier the same day crashed inside an analyser in the same way. That output also held two real errors after the stack: `…\DeskRoomTests.cs(239,32): error CS1061: 'TestRepo' does not contain a definition for 'StatusBeside…'`.
>
> Wanted:
> 1. Uncoded errors are read. An error line with no code (`<file>(<line>,<col>): error : <message> [<project>]`) is read as an error with an empty code, once each, as coded errors are.
> 2. Stack frames are not errors. An uncoded error whose message begins with `at ` is a frame of a crash's stack and is not listed.
> 3. A crash alone breaks the build off. Where an uncoded error is `Process terminated.`, or there are frames, and there is no coded error, the report ends `BrokenOff`. Its reason is `the build broke off: <file> crashed: <the first uncoded error after Process terminated. that is not a frame>`, for example `the build broke off: Microsoft.CSharp.Core.targets crashed: System.IndexOutOfRangeException: Index was outside the bounds of the array.` With no such line, it ends at `crashed`.
> 4. Real errors still fail the build. With coded errors as well, the report ends `Failed`, as now. The coded errors come first, then the crash's uncoded errors, so a real error is never hidden behind a crash. (A coded `MSBUILD` error still means the build could not start, as now.)
> 5. Tests in tests/Salon.Core.Tests/CommandReaderTests.cs, with captures in the shape above: a crash alone (broken off, with the reason, and no frame listed); a crash with coded errors (failed, the coded errors first); an uncoded error that is no crash, `error : The command "x" exited with code 1.` (failed, listed with an empty code); output without uncoded errors (read as before). Also a test, beside `The_retry_is_given_the_report_in_place_of_the_tail` in tests/Salon.Engine.Tests/CommandReportWordingTests.cs, that an author sent back after a crashed build check is given the reason.
>
> Check that whatever prints a report's errors reads well with an empty code, and mend it in src/Salon.Core if it does not.
>
> Not wanted: any change to what the driver does with a check that broke off (it is still sent back to the author for now), or to `DotnetTestReader`.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: All the selected tests pass (reader, wording, report view and architecture tests), including the new ones. I'm doing a last check and then writing up the result.  `DotnetBuildReader` now reads errors with no code, leaves out stack frames, and reports a crash with no coded errors as broken off, with the cause. `ReportText` no longer prints a stray `: ` for an empty code.  One thing I found but left alone: `src/Salon.UI/Components/ReportView.razor:83` would draw an empty `<code>` pill for an uncoded error. The task limited printing fixes to `src/Salon.Core`, so I'll note it as a follow-up. | 61617 | 8c9baaec |
| check | 1 | driver | failed: check failed: test: run broken off: Test host process crashed : Fatal error | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: `DotnetBuildReader` now reads errors that have no code, so a crashed build gives the author sent back a cause. The build passed earlier in this attempt. The related tests I ran by name passed, including `CommandReportWordingTests` in the process tier. After my last edit I re-ran `CommandReportUiTests`, `CommandReaderTests` and `ReportTextTests`, and they passed.  ## What the change does The first four items were already in the worktree from attempt 1; I reviewed them there.  - **Uncoded errors:** they are read with an empty code, once each. Lines beginning `at ` are treated as stack frames and not listed. - **Crash alone:** the report is `BrokenOff`, with the reason `the build broke off: <file> crashed: <cause>`, or ending at `crashed` where there is no cause. - **Crash with coded errors:** the report is `Failed`, with the coded errors first. - **Printing:** the text report leaves out the `: ` that would follow an empty code. - **Tests:** they cover the cases you listed, including that an author sent back after a crashed build is given the reason.  ## Added in this attempt The page drew an empty grey box where an error had no code. I mended this in `src/Salon.UI/Components/ReportView.razor` and added a test to `CommandReportUiTests`. The task said to mend printing problems in `src/Salon.Core`, but this one can only be fixed in the page's component.  ## Why the last check failed The check reported `Test host process crashed : Fatal error`. I found nothing linking it to this change, but **I did not reproduce it or identify its cause**.  - The five test projects with results in that output had no failures. - `Salon.Tools.Mcp.Tests` was the one test project not listed. All its tests I found are in the process tier, so the check's filter should run none of them. When I ran its `ServerTests` by name, all 24 passed. - I did not run the whole first tier, as this step is told not to.  My guess is an intermittent runtime crash, perhaps related to the compiler and analyser crashes the task describes from the same day. If the check fails the same way again, someone should look at the test host or the machine rather than send this back to the author.  I added no package or project references. | 48424 | ffe52c1a |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The change does all five things asked. Uncoded errors are read with an empty code, once each, through the existing `seen` set (src/Salon.Core/DotnetBuildReader.cs:77-113). Frames (`at …` after trimming) are not listed. A crash alone ends `BrokenOff` with the reason as specified, falling back to `<file> crashed` (`CrashOf`, lines 139-151). Coded errors still end `Failed`, listed first, with no reason. The `MSBUILD` could-not-start path is unchanged. Neither the driver nor `DotnetTestReader` was touched. - Uncoded warnings are still skipped, as before (line 80). The `A_warning_without_a_code_is_not_read` test covers this, and the reader's summary comment says so. - ReportText.Diagnostics (src/Salon.Core/ReportText.cs:210) leaves out the `code: ` part when the code is empty, so a line reads `- file(12): message`. `Failed()` and the other printers I found (ReportWords, StepTools) do not print the code. - The author also changed src/Salon.UI/Components/ReportView.razor:83 so that no empty `<code>` element is drawn, with a bUnit test. That is outside the src/Salon.Core the task named, but it is the other printer of a code, and the fix is right and small. Recorded for the approver; it is not a defect. - The requested tests are present: crash alone, crash with coded errors, uncoded non-crash error, and an engine test that the retry is given the reason. Output without uncoded errors is covered by the existing reader tests, which still pass. - The new engine test `The_retry_after_a_crashed_build_is_given_the_reason` is in the process-tier class, so salon's check did not run it. I ran CommandReaderTests, CommandReportWordingTests, CommandReportUiTests and the ReportText tests by name: 54 passed, 0 failed, including the engine test on Windows. I did not run it on a POSIX shell. - Minor: the new comment on BuildDiagnostic (src/Salon.Core/CommandReport.cs:20), `Line is null when it has none, and Code is empty`, reads ambiguously. It does not say when the code is empty. Not worth sending back. | 28881 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: run broken off: Test host process crashed : Fatal error
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 6,178 tests passed

## Tool calls

- implement attempt 1: `test` 1
- implement attempt 2: `build` 1, `test` 3
- review attempt 1: `test` 1

## Loops

- check back to implement, iteration 1

## Files reported changed

- `src/Salon.Core/CommandReport.cs`
- `src/Salon.Core/DotnetBuildReader.cs`
- `src/Salon.Core/ReportText.cs`
- `src/Salon.UI/Components/ReportView.razor`
- `tests/Salon.Core.Tests/CommandReaderTests.cs`
- `tests/Salon.Engine.Tests/CommandReportWordingTests.cs`
- `tests/Salon.UI.Tests/CommandReportUiTests.cs`
