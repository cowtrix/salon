---
task: 20261204-0348-reviewed
address: SAL-TK-159
workflow: reviewed
steps: SAL-PL-17c
stopped: reviewed
started: 2026-12-03T16:48:42Z
ended: 2026-12-03T17:19:25Z
branch: sal/tk-159
base: 849929a295da0ad264aceccefb0e69f038234eb0
tokens: 125028
budget: 0
---

# Task 20261204-0348-reviewed

## Task

> Step c of plan SAL-PL-17, "A failed check says why" (docs/salon/plans/SAL-PL-17-failed-checks-say-why.md; read it). Build this step only. It is marked small.
>
> What is wanted: `DotnetTestReader` (`src/Salon.Core/DotnetTestReader.cs`) reads a `dotnet test` run ended by `--blame-hang` as `ReportEnd.BrokenOff`, with a reason saying a test hung and `RunningTest` naming that test. `ReportText.Line`, and what is told of a failed check, include that name.
>
> Context:
> - The person is to add `--blame-hang --blame-hang-timeout 5m --blame-hang-dump-type none` to the `process` check in `docs/salon/salon.json` (the plan's step k, theirs, and a protected file: do not edit it). That check runs with `-m:1` over several test projects, so projects before and after the hung one may still print passing summaries.
> - Today the reader takes an aborted run's reason from "The active test run was aborted. Reason: ..." and the running test from `RunningTestLine`. A hang run also carries the Blame data collector's own messages (that the inactivity time elapsed, and which tests were running). Read those so that the reason says a test hung and not only that the run was aborted or the test host crashed. A crash that was not a hang must go on reading as it does now.
> - The name may be on the line after its heading, there may be more than one running test listed, and there may be none. With none, the report still says a test hung and does not invent a name.
> - A hung run that salon also stopped at the check's limit (`CheckOutput.StopOf`, handled in the reader already) must still say it was stopped at its limit, and should not lose the hung test's name or that it hung.
> - `ReportText.Line` already appends `(running: ...)` to a broken-off line, but clips the reason to 100 characters, the name to `NameLimit` (60) and the line to `LineLimit` (200). See that the line of a hang run says it hung and that the name is still recognisable: a full test name is longer than 60 characters, and its method part, at the end, is what tells it apart.
> - `ReportText.Full` prints `RunningTest`. Step b, a separate task that may or may not be merged into what you start from, makes the mend, owner, author and reviewer texts give the report. Rely on `ReportText` so that they carry the name; where b's texts are in your worktree, check that they do.
> - Names can be theories with arguments in parentheses. Keep the name as printed.
> - The reader reads text from the whole output or from one cut in the middle (`CheckOutput.Kept`: 4,000 characters of start, 8,000 of end).
>
> Tests (under tests/**, beside `CommandReaderTests.cs` and `ReportTextTests.cs`): sample output of such a run, with passing projects around the hung one, reads as BrokenOff with the hang reason and the running test; `ReportText.Line` and `Full` include the name; an ordinary crash still reads as before. You can only build and test, so you may not be able to produce real hang output. Base the sample on what VSTest prints, make the matching tolerant of small differences in wording, and say in your result whether the sample came from a real run or not.
>
> Done when the build and tests pass and the above holds. Tick step c with `plan_step`. Update docs/salon/design.md only where it now says something untrue; step j writes the section on this plan.
>
> The step's line, as the user approved it: `DotnetTestReader` reads a run ended by `--blame-hang` as BrokenOff, its reason saying a test hung and its `RunningTest` naming it; `ReportText.Line` and what b's texts show include that name. Tests on sample output of such a run. `small`
>
> This is step SAL-PL-17c of the plan in docs/salon/plans/SAL-PL-17-failed-checks-say-why.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built step c: a `dotnet test` run ended by `--blame-hang` now reads as broken off, says a test hung and names it. The build passes, and the tests I ran by name pass, including the new ones in `tests/Salon.Core.Tests/HungRunTests.cs`. I ticked step c.  **The sample output did not come from a real run.** I wrote it from memory of what VSTest prints and had no way to produce or check real hang output. The matching depends on two things: - a line saying `inactivity time of … has elapsed`, with or without the `Data collector 'Blame' message:` prefix; - a heading such as `The test(s) running when the crash occurred:` (or `hang`), or `while executing following test(s):`.  Check both against the first real hang once step k adds the flag.  **What changed** - **Reason:** it reads `a test hung: no activity for 5 minutes` in place of the crash or abort reason. The run counts as broken off even if the abort lines have been cut from the output. A crash that wasn't a hang gets the same reason and running test as before. - **Stopped at the limit too:** the reason gives the hang first, then the limit, so both survive the 100-character clip in the one-line form. - **Names:** after a hang, only text shaped like a fully qualified test name is taken, so an empty list gives no name. A custom display name containing spaces would be missed. - **Several running tests:** the first is `RunningTest` and the rest are in a new `CommandReport.AlsoRunning`. The one-line form says "and N more", and the full report and the page list them. - **Long names:** the one-line form now cuts a running test's name from the start, keeping the method and then its arguments. This applies to crashes too. A method name longer than the 60-character limit still loses its beginning. - **Blame messages:** they no longer get absorbed into the block of a failed test printed just before them.  **Other places** - Step b's new texts aren't in this worktree, so I couldn't check them. The existing mend, sent-back author and reviewer texts get the name through `ReportText`. - The Desk's task list clips the line to 100 characters, so there it says a test hung but cuts off most of the name. - `docs/salon/design.md` needed no change; I found nothing in it that this makes untrue. - I added no package or project references. I didn't run the full suite or look at the page. | 85742 | fd82e18c |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Correct and complete against SAL-PL-17c. A run with a Blame inactivity message is read as BrokenOff, with the reason 'a test hung: no activity for <time>' in place of 'Test host process crashed'. RunningTest names the first test listed as running, and AlsoRunning holds the others. With no test listed, it gives no name. A run salon stopped at its limit puts the hang first in the reason, then the limit, and keeps the name. A crash that was not a hang reads as before: the existing crash tests in CommandReaderTests are unchanged and pass. - ReportText.Line now shortens a long name from its start, so the method and its opening arguments survive. Full prints the running test and each other one. Step b is not in this worktree, but PromptBuilder, Desk, Driver and SummaryWriter already render through ReportText.Line and ReportText.Full, so they carry the name. ReportView also shows the other running tests. - The tick of step c in the plan document is right: the step is built whole. HungRunTests.cs says its sample is written after what VSTest prints and is not from a real run. I have not checked it against real `--blame-hang` output either. - Minor, src/Salon.Core/DotnetTestReader.cs:209-218: in a hung run, RunningTest is taken only from lines shaped like a dotted test name. A test whose display name has spaces would get no name, even though the older RunningTestLine read had found one. Dropping it is the safe choice, because it avoids taking 'This test may, or may not be…' as the name. Worth knowing if custom display names are ever used. - Minor, src/Salon.Core/DotnetTestReader.cs:41: HangLine only matches at the start of a line, apart from spaces. If dotnet test under MSBuild ever writes the Blame message after a project-path prefix, the hang would not be seen and the run would read as an ordinary crash. Nothing wrong is reported in that case, only less. - Cosmetic, src/Salon.Core/ReportText.cs:198-203: at the limits, a 100-character reason, a 60-character name and ' and N more' can come to slightly over LineLimit. Short then clips the closing characters, but the name stays readable. | 39286 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,572 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Core/CommandReport.cs`
- `src/Salon.Core/DotnetTestReader.cs`
- `src/Salon.Core/ReportText.cs`
- `src/Salon.UI/Components/ReportView.razor`
- `tests/Salon.Core.Tests/HungRunTests.cs`
