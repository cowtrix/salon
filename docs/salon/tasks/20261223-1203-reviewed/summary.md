---
task: 20261223-1203-reviewed
address: SAL-TK-719
workflow: reviewed
steps: SAL-PL-61c
stopped: reviewed
started: 2026-12-23T01:03:49Z
ended: 2026-12-23T01:20:10Z
branch: sal/tk-719
base: 4a2ad86047476e0dfc39ada802d699f83b79b26b
tokens: 315352
by-model: claude-opus-5-5=76801, claude-sonnet-5-5=161750
budget: 0
---

# Task 20261223-1203-reviewed

## Task

> Add the read-only command `salon measure [--since <date>] [--until <date>] [--build <id>]...`. It prints what `CompressionMeasure` (merged in step SAL-PL-61b) counts over this repository's task archive. Then document it.
>
> **Where to start.** These files are where to start, not a limit on where to look.
> - `src/Salon.Cli/Program.cs`:
>   - the usage text, about line 51, and the description lines, about line 115
>   - the dispatch `["explain", ...] => Explain(...)`, about line 355
>   - `Explain(...)` and `ArchiveHere()`, about line 404
>   
>   Register `measure` the same way: usage, description and dispatch. Unlike `ExplainCommand`, `MeasureCommand` takes no provider and no spending.
> - `src/Salon.Cli/ExplainCommand.cs`: how a command reads the archive and writes to `Out` and `Error`. Copy that shape.
> - `src/Salon.Core/CompressionMeasure.cs`: everything the command prints comes from here.
>   - `MeasuredTask.Of(SavedTask)` gives a task and its brief.
>   - `CompressionMeasure.Of(tasks)` selects the first implement attempt of each `reviewed` task through `StepSelection`.
>   - `CompressionReport` gives `Unfinished`, `Excluded` (missing, unidentifiable or mixed build), `Comparable`, `Incomplete` (missing sizes), `ByBuild` and `Combined(builds)`.
>   - `CompressionSplit` and `CompressionFigures` give the figures overall, compressed against not compressed, and by size band.
>   - `CompressionMeasure.OverviewConsumption` is "unrecorded".
>   
>   Don't count anything again in the CLI. Where Core lacks something the command needs, add it to Core with a test.
> - `docs/salon/plans/SAL-PL-61-compression-note-and-brief-rule.md`: the sections "How the comparison is counted", "Observation periods" and "Which build ran" hold the definitions. They are settled.
>
> **What the command does**
> - **Dates** only bound which records are searched. `--since` is inclusive and `--until` exclusive. Apply them to the start time of the task's first implement attempt, and say in the output which time was used.
> - **Builds:** each `--build` selects one exact recorded `StepStarted.BuildVersion`.
>   - With one or more builds, print each selected build's figures and then their combined totals.
>   - With no `--build`, print every build group.
>   - Always print missing, unidentifiable and mixed-build attempts, and unfinished attempts, apart. Keep them out of the comparisons.
> - **Print** the definitions used, the sample size beside each figure, and the dates and builds. Flag size bands with fewer than 20 attempts as weak evidence. List missing evidence by task id.
> - **Cut paths:** `StepTools.Shown` cuts long logged paths. Where a read path was likely cut, so that it matches no brief and no changed file, also report that attempt as missing evidence. SAL-TK-717's review raised this.
> - **Read only:** write nothing and start no provider. A bad date or flag gives a short refusal on `Error` and a non-zero exit.
>
> **Tests** go in the first tier, on a simulated archive. Copy the shape of `tests/Salon.Engine.Tests/ExplainCommandTests.cs`. Test:
> - an older build that ran after a newer change landed, still grouped by its recorded build
> - two selected builds, printed apart and combined
> - unknown and missing versions, printed apart and excluded
> - a restart of attempt 1 on a different build, printed as mixed
> - a date range that would let in a task outside it
> - a task of another workflow getting into the sample
> - the command writing a file: compare the archive and the working folder before and after.
>
> **Docs**
> - Add a section "Measuring compression" to `docs/salon/manual/commands.md`, beside "Explaining a step". Write the definitions there once: sample, compressed, read file, whole-file share, rereading, changed file, named in the brief, size bands, builds, dates, missing evidence, and overviews unrecorded.
> - In `docs/salon/manual/architecture.md`, change only the explaining section's sentence that names what the commands read, so it covers `salon measure` too.
> - Both texts pass `docs/salon/styles/language.md`.
>
> **Done when:** `dotnet build` and the first tier pass, and running `salon measure --help` or `salon` with no command shows the usage.
>
> The step's line, as the user approved it: **Add the salon measure command.** `src/Salon.Cli` defines `MeasureCommand`, registered in `src/Salon.Cli/Program.cs`, usage and flags included: `salon measure [--since <date>] [--until <date>] [--build <id>]...`. `MeasureCommand` reads the repository's task archive as `ExplainCommand` does, uses `StepSelection` to pick the first implement attempt of each `reviewed` task, and prints with `CompressionMeasure`: the definitions it used, the sample size of each figure, the dates, builds and missing evidence. Each repeated `--build` includes one exact recorded build. With no build filter show all groups. Test an older build running after a landing, two selected builds, unknown versions and a restart on a different build. `MeasureCommand` writes nothing, and takes no provider. A first-tier test on a simulated archive catches a range that includes a task outside it, a task of another workflow in the sample, and a command that writes a file. The step updates `docs/salon/manual/commands.md` with a section "Measuring compression", which holds the definitions once, and `docs/salon/manual/architecture.md` where the explaining section names what the commands read.
>
> This is step SAL-PL-61c of the plan in docs/salon/plans/SAL-PL-61-compression-note-and-brief-rule.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I added `salon measure [--since <date>] [--until <date>] [--build <id>]...`, with its tests and docs. The build passes, and so do the tests I ran. The full first tier is left to the check step. I did not run the `salon` binary. I ticked SAL-PL-61c in the plan.  The tests I ran are the new `MeasureCommandTests`, `CompressionMeasureTests`, `TextRulesTests`, `RealUseTests` and `RegisteredThingsSourceTests`.  - **Command:** `src/Salon.Cli/MeasureCommand.cs` is registered in `Program.cs` with usage, a description and the dispatch. It takes no provider. It prints:   - the dates, with a line saying the time used is when the first implement attempt started;   - the builds;   - unfinished attempts and attempts of no single known build, apart from the figures;   - missing evidence by task id;   - figures per build, and combined when builds are selected;   - the definitions, with a weak-evidence flag under 20 attempts. - **`--help` and bad input:** `salon measure --help` and `salon` with no command both print the usage. A bad date or flag gives a short refusal and exit code 1. - **Core changes:** I added two fields to `MeasuredAttempt`, `Started` (for the date bounds) and `CutReadPaths`. `CutReadPaths` holds read paths as long as the log keeps (200 characters) that match no brief and no changed file. The command lists those attempts as missing evidence, which covers the cut-path point from SAL-TK-717's review. - **Tests:** the new `MeasureCommandTests` run on a simulated archive. They cover:   - an older build running after a newer one, still grouped by its own build;   - two selected builds, apart and combined;   - a missing build and an unidentifiable one;   - an unfinished attempt;   - a restart on another build, shown as mixed;   - date bounds;   - a task of another workflow;   - bad flags;   - the command writing nothing to the archive or working folder.    `CompressionMeasureTests` has one new test for cut paths. - **Docs:** `commands.md` has a "Measuring compression" section with the definitions written once. `architecture.md` has one sentence added to the explaining section, as asked.  - **Cut-path test:** it is a guess from path length. A real path of exactly 200 characters that is neither named in the brief nor changed would be flagged too. - **Unfinished attempts:** the command prints them whatever `--build` selects, and shows each one's build beside its task id.  I added no packages or project references. | 137847 | 5bf087dc |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: measure lines in Program.cs carry one extra space   Every line the change adds to `src/Salon.Cli/Program.cs` is indented one space deeper than its neighbours: the usage line `salon measure [--since <date>] ...` (line 52), the three description lines starting ` measure counts, over this repository's tasks...` (about lines 118-120), and the two dispatch rows `["measure", "--help"]` and `["measure", .. var rest]` (lines 360-361). `UsageTemplate` is a raw string literal, so the extra space is printed. In the output of `salon measure --help` and of `salon` with no command (the output the task's 'Done when' names), the measure line and its description sit one column right of every other line. Remove the extra space on all six lines. - unverified: The real salon binary was not run   I did not run `salon measure` against this repository's real archive. The tests run it in process on a simulated archive only. | 90842 |  |
| implement | 2 | claude-sonnet-5-5 | passed: This attempt fixed the extra space the review found. I removed it from all six `measure` lines in `src/Salon.Cli/Program.cs`: the usage line, the three description lines and the two dispatch rows. They now line up with their neighbours, and `dotnet build` passes.  I did not re-run the tests after the whitespace fix. I did not run the `salon` binary, so `salon measure --help` and `salon` with no command were not run. I also did not run `salon measure` against this repository's real archive. The tests run the command in process on a simulated archive only.  **What the work now holds** - **Command:** `src/Salon.Cli/MeasureCommand.cs` is registered in `Program.cs` with usage, a description and dispatch. It takes no provider and writes nothing. A bad date or flag gives a short refusal and exit code 1. - **Output:** it prints the dates and the time used (when the first implement attempt started), and the builds. It prints unfinished attempts and attempts of no single known build apart from the figures, and lists missing evidence by task id. It then prints figures per build, plus combined totals when builds are selected, with the definitions and a weak-evidence flag under 20 attempts. - **Core change:** `MeasuredAttempt` gained `Started`, which the date bounds use, and `CutReadPaths`. `CutReadPaths` holds read paths of the full logged length (200 characters) that match no brief and no changed file. The command reports those attempts as missing evidence. - **Tests:** `MeasureCommandTests` covers every case the task listed. `CompressionMeasureTests` has one new test for cut paths. - **Docs:** `commands.md` has a "Measuring compression" section with the definitions written once. `architecture.md` has one sentence changed in the explaining section. - **Plan:** SAL-PL-61c is ticked.  **Limits** - **Cut-path test:** it guesses from path length. A real path of exactly 200 characters that is neither named in the brief nor changed would also be flagged. - **Unfinished attempts:** the command prints them whatever `--build` selects, with each one's build beside its task id. - **Dependencies:** I added no packages or project references. | 23903 | f31b0904 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - unverified: The real salon binary was not run   I did not run `salon measure`, `salon measure --help` or `salon` with no command as the built binary, and did not run it on this repository's real archive. The tests run the command in process on a simulated archive only. The usage lines in `src/Salon.Cli/Program.cs` now line up with their neighbours in the source. | 62760 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `684F351A3AC4913C`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,881 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 9,881 tests passed

## Tool calls

- implement attempt 1: `read_file` 15, `search_files` 29, `list_files` 1, `build` 1, `test` 3, `report` 1, `plan_step` 1, 11 refused
- review attempt 1: `read_file` 3, `search_files` 4
- implement attempt 2: `search_files` 2, `read_file` 1, `build` 1, 6 refused
- review attempt 2: `read_file` 2

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: implement attempt 1: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `edit_file` refused 7 times: "Give text that occurs exactly once in this file."
- repeated: implement attempt 1: `edit_file` refused or broken off 7 times for the same selection: "src/Salon.Cli/Program.cs"
- refused: implement attempt 2: `edit_file` refused 6 times: "Give text that occurs exactly once in this file."
- repeated: implement attempt 2: `edit_file` refused or broken off 6 times for the same selection: "src/Salon.Cli/Program.cs"
- review finding: review attempt 2: passed with findings: "- unverified: The real salon binary was not run   I did not run `salon measure`, `salon measure --help` or `salon` with no command as the built binary, and did not run it on this repository's real archive. The tests run the command in process on a simulated archive only. The usage lines in `src/Salon.Cli/Program.cs` now line up with their neighbours in the source."

## Files reported changed

- `docs/salon/manual/architecture.md`
- `docs/salon/manual/commands.md`
- `src/Salon.Cli/MeasureCommand.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/CompressionMeasure.cs`
- `tests/Salon.Core.Tests/CompressionMeasureTests.cs`
- `tests/Salon.Engine.Tests/MeasureCommandTests.cs`
