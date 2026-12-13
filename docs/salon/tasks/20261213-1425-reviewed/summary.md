---
task: 20261213-1425-reviewed
address: SAL-TK-351
workflow: reviewed
steps: SAL-PL-29f
stopped: reviewed
started: 2026-12-13T03:25:27Z
ended: 2026-12-13T03:56:31Z
branch: sal/tk-351
base: 64a59112c2d7a44dfb9fb5dd7c773cc8c083e15d
tokens: 213973
by-model: claude-opus-5-5=53878, claude-sonnet-5-5=106217
budget: 0
---

# Task 20261213-1425-reviewed

## Task

> `DotnetTestReader` and `DotnetBuildReader` (`src/Salon.Core`) are tested only on captures written by hand (`tests/Salon.Core.Tests/CommandReaderTests.cs`). Try them on recorded output of this project's own `dotnet build` and `dotnet test`.
>
> - Record and keep as test data under `tests/Salon.Core.Tests`: a passing test run, a failed test, a run whose test host crashed, and a build with an error and a warning. Salon runs the checks here as `dotnet build -m:6` and `dotnet test -m:6 --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky"` (`docs/salon/salon.json`).
> - Make the faults only for as long as the recording takes, and undo them. No deliberate fault, warning or crash may be left in your change.
> - The outputs of SAL-TK-4 and SAL-TK-5 are used instead where they can still be read. They are probably not in your working copy.
> - The data must be the output as the command printed it, whole. The `build` and `test` tools give you a report, and `report` with `log` gives only a tail of the log, so these may not be enough. One way is a temporary test or helper that starts `dotnet` as a child process and writes its output to a file, removed afterwards. Do not write captures by hand and call them recorded. If some output cannot be recorded, say which and why.
> - Take this machine's paths and the user's name out of everything that is kept. Search the kept files for them before you end.
> - Add tests that run both readers on the recorded outputs and check what they read: the outcome, the failed test's name and message, the crash, and the error and warning. A reader that misreads one is mended.
>
> Done when the build succeeds and the tests pass with no fault left behind.
>
> The step's line, as the user approved it: **Readers tried on recorded output.** The output of this project's own `dotnet build` and `dotnet test` is recorded and kept as test data under `tests/Salon.Core.Tests`: a passing run, a failed test, a run whose test host crashed, and a build with an error and a warning. The task makes the faults for as long as the recording takes and undoes them. Paths of this machine and the user's name are taken out of what is kept. The outputs of SAL-TK-4 and SAL-TK-5 are used instead where they can still be read. Tests run `DotnetTestReader` and `DotnetBuildReader` on the recorded outputs, and a reader that misreads one is mended.
>
> This is step SAL-PL-29f of the plan in docs/salon/plans/SAL-PL-29-small-mends-and-source-control-seam.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I recorded the four outputs from this project's own `dotnet build -m:6` and `dotnet test -m:6` (with the checks' filter) and added tests that run both readers on them. Neither reader needed mending. The new tests, `CommandReaderTests` and `TestTierTests` pass (36 in all), and SAL-PL-29f is ticked.  **What is kept** (`tests/Salon.Core.Tests/Recorded/`):  \| File \| What the reader reads \| \|---\|---\| \| `test-passing.txt` \| Passed, six projects with tests \| \| `test-failed.txt` \| Failed: the test's name, message and file and line \| \| `test-crashed.txt` \| Broken off: `Test host process crashed : Process terminated` \| \| `build-error-and-warning.txt` \| Failed: one `CS0103` error and one `CS0168` warning \|  The tests are in `RecordedOutputTests.cs`. I also updated the header comment of `CommandReaderTests.cs`, which said no recorded output was available.  **How they were recorded** - A temporary test copied the project to my scratch folder, put each fault in the copy and ran the commands there. The worktree never held a fault, and the temporary test is deleted. - The warning needed `WarningsNotAsErrors` for `CS0168` in the copy, because this project turns warnings into errors. - The only change to the output is the folder path, now `C:\salon`. A search of the kept files found no user name or machine path. - Salon discards files a test call leaves unchanged, so I renamed the path placeholder in each file by hand to keep them. - SAL-TK-4 and SAL-TK-5 have no task folders in this copy, so their outputs were not used.  **What the recordings show about a crash** - No running test is named, because the check command does not use `--blame`. - The crashed project still prints `Passed! … Passed: 32` before `Test Run Aborted.`. The reader reports the run as broken off and keeps that count. - The crash's stack trace stops partway through a line, and that is how the file has it.  **Not verified:** I did not run the whole suite myself, the `process` tier included; salon's checks run the first tier next. | 106217 | f00d430e |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No fault found that blocks the change. All four outputs are kept under tests/Salon.Core.Tests/Recorded, and RecordedOutputTests.cs runs DotnetTestReader on the three test runs and DotnetBuildReader on the build. The tests check the outcome, the failed test's name, message and place, the crash, and the error and warning. I ran RecordedOutputTests, CommandReaderTests and TestTierTests: 36 passed. The expected values agree with the text of the recordings, and I found nothing a reader misreads, so leaving the readers unchanged is right. - No fault is left behind. RecordedFault, RecordedError and RecordedWarning appear only in the recordings and in the tests' expected values. WarningsNotAsErrors appears nowhere in the project. The diff holds no temporary helper. A search of the kept files for the user's name, user folders, AppData, Temp, scratch and worktree paths found nothing. - Not verifiable from here: that the files are the output exactly as the commands printed it. I have only the kept text and the author's account. The text is consistent with real runs: the passing run's 7,047 tests plus the four new ones make the 7,051 of salon's check, and the failed run has one more test in Salon.Core.Tests than the passing run. The crash's stack trace stops partway through a line in test-crashed.txt; the author says it was recorded so, and I could not confirm that. - Note, no change needed: the build recording was made with CS0168 exempted from warnings-as-errors in the copy. The author's message says so, but the summary comment of RecordedOutputTests.cs does not. Someone recording it again from that comment alone would get an error in place of the warning. - Left out because it lay outside where the author could write: docs/salon/plans/open_steps_triage.md (row A1) still says the readers are not tested on recorded output, and docs/salon/plans/command_reports_plan.md is the plan that row refers to. Whoever may write them should bring them up to date. - The tick on SAL-PL-29f is right: the step is built whole. SAL-TK-4 and SAL-TK-5 were not used because, the author says, their task folders are not in the working copy; the step allows for that. | 107756 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `30799FE711FB4A56`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,051 tests passed

## Tool calls

- implement attempt 1: `test` 3, `delete` 1, `plan_step` 1
- review attempt 1: `test` 1

## Brought up to date

- 64a59112 on sal/pl-29 merged into its work as e833a740, and its base from there

## Friction

- waited: 14 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- No fault found that blocks the change. All four outputs are kept under tests/Salon.Core.Tests/Recorded, and RecordedOutputTests.cs runs DotnetTestReader on the three test runs and DotnetBuildReader on the build. The tests check the outcome, the failed test's name, message and place, the crash, and the error and warning. I ran RecordedOutputTests, CommandReaderTests and TestTierTests: 36 passed. The expected values agree with the text of the recordings, and I found nothing a reader misreads, so leaving the readers unchanged is right. - No fault is left behind. RecordedFault, RecordedError and RecordedWarning appear only in the recordings and in the tests' expected values. WarningsNotAsErrors appears nowhere in the project. The diff holds no temporary helper. A search of the kept files for the user's name, user folders, AppData, Temp, scratch and worktree paths found nothing. - Not verifiable from here: that the files are the output exactly as the commands printed it. I have only the kept text and the author's account. The text is consistent with real runs: the passing run's 7,047 tests plus the four new ones make the 7,051 of salon's check, and the failed run has one more test in Salon.Core.Tests than the passing run. The crash's stack trace stops partway through a line in test-crashed.txt; the author says it was recorded so, and I could not confirm that. - Note, no change needed: the build recording was made with CS0168 exempted from warnings-as-errors in the copy. The author's message says so, but the summary comment of RecordedOutputTests.cs does not. Someone recording it again from that comment alone would get an error in place of the warning. - Left out because it lay outside where the author could write: docs/salon/plans/open_steps_triage.md (row A1) still says the readers are not tested on recorded output, and docs/salon/plans/command_reports_plan.md is the plan that row refers to. Whoever may write them should bring them up to date. - The tick on SAL-PL-29f is right: the step is built whole. SAL-TK-4 and SAL-TK-5 were not used because, the author says, their task folders are not in the working copy; the step allows for that."

Said by agents, in their own words:

- implement attempt 1:
  > Task asked for recorded output kept as files. A temporary test wrote them, but salon discards files a test call leaves unchanged, and the brief's suggested route didn't say so. I had to edit each file (renamed a path placeholder) to keep it. A way to say a test's written files are meant to be kept would spare that.

## Files reported changed

- `tests/Salon.Core.Tests/CommandReaderTests.cs`
- `tests/Salon.Core.Tests/Recorded/build-error-and-warning.txt`
- `tests/Salon.Core.Tests/Recorded/test-crashed.txt`
- `tests/Salon.Core.Tests/Recorded/test-failed.txt`
- `tests/Salon.Core.Tests/Recorded/test-passing.txt`
- `tests/Salon.Core.Tests/RecordedOutputTests.cs`
- `tests/Salon.Core.Tests/Salon.Core.Tests.csproj`
- `tests/Salon.Core.Tests/TemporaryRecorder.cs`
