---
task: 20261205-1627-reviewed
address: SAL-TK-238
workflow: reviewed
steps: SAL-PL-20g
stopped: reviewed
started: 2026-12-05T05:27:12Z
ended: 2026-12-05T05:44:09Z
branch: sal/tk-238
base: ee833c0ce2fbf1ec84e541bd98ab328ae4812caa
tokens: 209855
by-model: claude-opus-5-5=30248, claude-sonnet-5-5=149359
budget: 0
---

# Task 20261205-1627-reviewed

## Task

> Make a task's log say which text judged. Read `docs/salon/plans/SAL-PL-20-evals-of-salons-agents.md`. A later step (SAL-PL-20h) reads these marks from logs to count reviews by mark, role and model.
>
> Marks (`src/Salon.Core`)
> - One function gives the mark of a role's instructions (`Step.Role`, which for some library steps such as `review-plan` is a template of `Texts`), and one gives the mark of all templates under `Texts` (`Texts.cs`, the `.md` files of `Salon.Core/Texts`). A mark changes when the text changes and is the same on every machine: line endings must not change it, and the mark of all templates must not depend on the order they are listed in, while a template added, removed or renamed changes it.
> - Marks of this kind exist already: `Marks.Of` in `src/Salon.Eval/Marks.cs` and the mark of a standing text in `ConversationHost.cs`. Keep one form where that changes no mark already recorded or saved (`StandingMark`, eval results and baselines are compared with later ones). `Salon.Core` stays free of I/O.
>
> Recording
> - Add fields to `StepStarted` in `Events.cs` for the two marks and the build's version, where the build knows one. A log from before reads with them empty.
> - `Driver.cs` records them when it appends `StepStarted`. The role mark is of the instructions that attempt's agent is given.
> - The version is known in `Salon.Cli` (`Program.Version`, `Program.Revision`, `Program.BuildLabel`) and the engine cannot see it, so it has to be handed in. See that it reaches the driver by every way a real task is run (command line, page, plans), not only `Program.cs` near where `Driver` is made. A build that knows no version leaves the field empty.
>
> Summary
> - `SummaryWriter.cs`: the task summary names the marks of each reviewing step's (kind `Verify`) last attempt. The summary is still made from the log and the workflow alone, so the same log gives the same text; it must not compute marks from the running build. A log without marks gives no made-up ones.
> - If the summary's head or body is read back by other code or tests, keep that working.
>
> Tests and documents
> - Tests cover: a changed instruction giving a changed mark; a changed set of templates giving a changed mark, as far as the function allows; the fields being recorded by the driver; an old log reading with them empty; what the summary names, with more than one attempt of a reviewing step. A test that starts a process needs the trait `TestTierTests` requires.
> - Say what is recorded and what the summary names under "Task summary" in `docs/salon/design.md`.
>
> Done when `dotnet build` has no warnings or errors and the tests of what you changed pass.
>
> The step's line, as the user approved it: **Logs say which text judged.** SAL-PL-20g defines in `src/Salon.Core` one function giving the mark of a role's instructions and one giving the mark of all templates under `Texts`; `Driver.cs` records both marks and the build's version, where the build knows one, on `StepStarted` in `Events.cs`, and a log from before reads with them empty; the task summary names the marks of each reviewing step's last attempt; tests cover a changed instruction giving a changed mark and an old log reading; SAL-PL-20g says what is recorded and what the summary names under "Task summary" in `docs/salon/design.md`.
>
> This is step SAL-PL-20g of the plan in docs/salon/plans/SAL-PL-20-evals-of-salons-agents.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A task's log now records which text judged, and the task summary names it. `build` passed, and so did the selected tests (329 across five test projects) and the one `process`-tier CLI test I changed. I did not run the whole suite or the rest of the `process` tier. I ticked SAL-PL-20g in the plan.  **Marks** - The new `src/Salon.Core/TextMarks.cs` gives the mark of a role's instructions (`OfRole`, trimmed as the prompt holds them) and of any set of templates (`OfTemplates`). `OfBuiltInTemplates` is the mark of all templates under `Texts`. - A mark is a 16-character shortened SHA-256. Line endings and the order templates are listed in don't change it. Adding, removing, renaming or editing a template does. - `Salon.Eval`'s `Marks.Of` now calls the Core function and gives the same values as before. - The standing-text mark in `ConversationHost.cs` uses the same hash but still leaves line endings as they are (`OfAsWritten`). Normalising them could have changed marks already saved.  **Recording** - `StepStarted` has three new fields: `RoleMark`, `TextsMark` and `BuildVersion`. All are empty in older logs, and `RoleMark` is also empty for check steps, which have no agent. - The version reaches the driver through a new `Driver.BuildVersion` property, set in `Program.NewDriver`. That is the only place in `src` that makes a `Driver`, and from reading the code, the page and plans start tasks by launching the command line. - An installed build records its version, and a source build records `dev <commit>`. A source build with no known commit records nothing.  **Summary and documents** - A new `## Texts that judged` section names the role and templates marks of each reviewing step's last attempt, taken only from the log. If that attempt has no marks, the step is left out rather than showing an earlier attempt's. - The section sits in the body, so nothing that reads the summary's head is affected. It does not name the build version, which is only in the log. - "Task summary" in `docs/salon/design.md` says what is recorded and what the summary names.  I added no package or project references. The assertion added to the CLI test assumes the tests are built from a git checkout, so that the build knows its commit. | 149359 | 8631fed0 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - I found nothing that needs fixing. The change is correct and complete for SAL-PL-20g. - Marks: `src/Salon.Core/TextMarks.cs` adds `OfRole` for a role's instructions and `OfTemplates`/`OfBuiltInTemplates` for all the `Texts` templates. `OfRole` marks `Step.Role.Trim()`, which is what `PromptBuilder.cs:39` puts in the prompt. Line endings are made alike before marking. The templates are sorted by name before marking, so the order they are listed in does not count, and each template's name is part of the mark, so adding, removing or renaming one changes it. - Marks already recorded keep their values. `Marks.Of` in `src/Salon.Eval/Marks.cs` now calls `TextMarks.Of`, which hashes exactly as before. `ConversationHost` uses `OfAsWritten`, which matches the old standing-text mark byte for byte (no line-ending change), so `StandingMark` values already saved still compare equal. - Recording: `StepStarted` gains `RoleMark`, `TextsMark` and `BuildVersion`, each defaulting to empty, so a log from before reads with them empty. A test parses such a log line to show this. `Driver.cs` records all three when it appends `StepStarted`; the role mark is empty for a step with no agent. - The version reaches the driver on every route. The only `new Driver` in `src` is `Program.NewDriver`, which both run and continue use. The page and plans start tasks as `salon` processes through `TaskLauncher`, so they go through it too. `KnownBuild` leaves the field empty for a source build whose commit is not known. - Summary: `SummaryWriter` adds a section, `## Texts that judged`, built from the log and the workflow alone. For each `Verify` step it names the marks of that step's last attempt. It skips a step whose last attempt has no marks, and leaves out the section when no step is left. A test covers two attempts of the reviewing step, and another covers a log without marks. - The new section in `docs/salon/design.md` says what is recorded and what the summary names. Ticking step g in the plan is justified: the code does everything the step's line says. - Tests: I ran `TextMarksTests`, `StepMarksTests` and `BuildLabelTests` by name and all passed. The workflow's own check also passed (7,500 tests). - Not verified: I did not run the process-tier CLI test (it starts processes, so it is outside the first tier the check runs). It asserts that a source build with a known commit records `dev <commit>` in each `StepStarted`. | 60496 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,500 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 2, `plan_step` 1
- review attempt 1: `test` 2

## Friction

- waited: 8 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- I found nothing that needs fixing. The change is correct and complete for SAL-PL-20g. - Marks: `src/Salon.Core/TextMarks.cs` adds `OfRole` for a role's instructions and `OfTemplates`/`OfBuiltInTemplates` for all the `Texts` templates. `OfRole` marks `Step.Role.Trim()`, which is what `PromptBuilder.cs:39` puts in the prompt. Line endings are made alike before marking. The templates are sorted by name before marking, so the order they are listed in does not count, and each template's name is part of the mark, so adding, removing or renaming one changes it. - Marks already recorded keep their values. `Marks.Of` in `src/Salon.Eval/Marks.cs` now calls `TextMarks.Of`, which hashes exactly as before. `ConversationHost` uses `OfAsWritten`, which matches the old standing-text mark byte for byte (no line-ending change), so `StandingMark` values already saved still compare equal. - Recording: `StepStarted` gains `RoleMark`, `TextsMark` and `BuildVersion`, each defaulting to empty, so a log from before reads with them empty. A test parses such a log line to show this. `Driver.cs` records all three when it appends `StepStarted`; the role mark is empty for a step with no agent. - The version reaches the driver on every route. The only `new Driver` in `src` is `Program.NewDriver`, which both run and continue use. The page and plans start tasks as `salon` processes through `TaskLauncher`, so they go through it too. `KnownBuild` leaves the field empty for a source build whose commit is not known. - Summary: `SummaryWriter` adds a section, `## Texts that judged`, built from the log and the workflow alone. For each `Verify` step it names the marks of that step's last attempt. It skips a step whose last attempt has no marks, and leaves out the section when no step is left. A test covers two attempts of the reviewing step, and another covers a log without marks. - The new section in `docs/salon/design.md` says what is recorded and what the summary names. Ticking step g in the plan is justified: the code does everything the step's line says. - Tests: I ran `TextMarksTests`, `StepMarksTests` and `BuildLabelTests` by name and all passed. The workflow's own check also passed (7,500 tests). - Not verified: I did not run the process-tier CLI test (it starts processes, so it is outside the first tier the check runs). It asserts that a source build with a known commit records `dev <commit>` in each `StepStarted`."

## Files reported changed

- `docs/salon/design.md`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/TextMarks.cs`
- `src/Salon.Engine/ConversationHost.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/SummaryWriter.cs`
- `src/Salon.Eval/Marks.cs`
- `tests/Salon.Core.Tests/TextMarksTests.cs`
- `tests/Salon.Engine.Tests/StepMarksTests.cs`
- `tests/Salon.Engine.Tests/SummaryAndCliTests.cs`
- `tests/Salon.Host.Tests/BuildLabelTests.cs`
