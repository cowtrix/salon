---
task: 20261219-0441-reviewed
address: SAL-TK-599
workflow: reviewed
steps: SAL-PL-54e
stopped: reviewed
started: 2026-12-18T17:41:35Z
ended: 2026-12-18T18:10:29Z
branch: sal/tk-599
base: cff27214fb77a5e2ac0ef6739327802f10680095
tokens: 388836
by-model: claude-opus-5-5=64460, claude-sonnet-5-5=259916
budget: 0
---

# Task 20261219-0441-reviewed

## Task

> Steps a to d are merged. They built the Core explanation (`StepSelection`, `StepExplanation`, the writing account, `ToolAccount`/`ToolsToday`) and the read-only Engine loader `TaskArchive.Saved`. This step puts it on the command line as `salon explain <task-id> <step-id> [--attempt <n>] [--role]` in `src/Salon.Cli`. Model it on the existing read-only commands. Look at how `ValidateCommandTests`/`SummaryAndCliTests` in `tests/Salon.Engine.Tests` drive the CLI in-process. Put the tests there. Add help, errors and examples to `docs/salon/manual/commands.md`. Architecture and plugin-design docs belong to the next step and are not part of this one.
>
> Read the plan document `docs/salon/plans/SAL-PL-54-explain-the-present-system.md`, "The command".
>
> **Output**
> - Lead with the step's purpose.
> - Keep "Recorded", "Under today's rules" and "Unknown" as visibly separate sections. Give each recorded fact its source, down to the attempt or start. Give each today's fact the input it came from.
> - Show every start of the selected attempt in log order, separated by sequence, marking unfinished starts and unknown delivery.
> - Show the role text only with `--role`. When the saved role is empty, say it is unavailable.
> - Never print task text, prompts, call arguments, raw refusals, results, environment values or credentials.
>
> **Rendering points left by earlier reviews.** Each of these must be visible in the output:
> 1. **Today's workflow list.** `Templates.Today` lists today's built-in and repository workflows whose declared id matches the saved id. Label it as files declaring that id today. It is not how a name or path would resolve.
> 2. **Unknown source of an assembled workflow.** Where `Assembled` is recorded, say that the Desk assembled the workflow for this task, and that no file or built-in was its source. Do not use the generic "no record keeps the name, path or built-in" wording.
> 3. **Unreadable `salon.json`.** The writing account falls back to this build's built-in protected paths, marked as from the build. The output must name this build as their source.
> 4. **Partial list of refused changes.** `WritingToday.Refused` omits the drafting task's rule of exactly one definition file and judges the plan document by its path only. Say so where it applies, so the list is not taken as the driver's whole decision.
> 5. **Tools under a broken configuration.** When the configuration cannot be read, the tools that only it can turn on (`build`, `test`, `report`, `look`) must show as undecided, not as ruled out. Fix this in `ToolsToday.Of` (src/Salon.Core/ToolAccount.cs) if needed. A null config must not be treated as an empty config.
> 6. **Uses logged as their own events.** Naming, describe_change, findings reports, friction and questions are logged as their own events (for example `TaskNamed`), not as `ToolCallStarted`. Show them as recorded uses, linked to their start by step, attempt and sequence, without their contents. If you cannot, state plainly that they are not counted.
> 7. **Address naming a task with missing files.** An address names a task whose `workflow.json` or `events.jsonl` is missing. `TaskIdOf` only sees complete tasks, so this gives `TaskNotFound`. Make the diagnostic say the task may exist but lack those files, or resolve the address so the missing-file diagnostic is given. Keep the existing lookup's behaviour for other commands.
>
> **Behaviour**
> - Read the saved evidence even when today's configuration cannot be loaded. Report the today's parts as Unknown with the reason.
> - Unknown task, unknown step, an attempt that is not positive, an attempt with no start, and `--attempt` on a gate each fail with a diagnostic naming the selector. Unreadable records fail naming the task and the file.
> - The command is strictly read-only. It does not resume, repair, take the driving lock or append.
>
> **Tests**, in-process, first tier, in the simulated repository with the real driver. There is no live agent, real git or new process.
> - Follow a review back to the author step it judged.
> - Distinguish two attempts of one step after a settings change between them.
> - Address lookup.
> - A missing role, with and without `--role`.
> - A broken `salon.json`: the saved facts are still shown, and points 3 and 5 hold.
> - Each of the errors above.
> - Each run of explain leaves the task folder's files byte-for-byte unchanged. Check also that no provider, check command, server or worktree is started. Use the simulated provider, command runner and source control to assert that they received nothing.
>
> Write only within the plan's territory. Done when the build and the tests pass, no existing test breaks and `commands.md` documents the command.
>
> The step's line, as the user approved it: **Offer explain on the command line.** Wire the read-only command through the CLI, including `--role`, help, errors and examples in `docs/salon/manual/commands.md`. Read the saved evidence even if current configuration cannot be loaded. Test through the in-process command that a person can follow a review back to its author and distinguish two attempts after a settings change. Cover address lookup, a missing role and a broken configuration. Check the task files are unchanged and no provider, check, server or worktree is started by inspection.
>
> This is step SAL-PL-54e of the plan in docs/salon/plans/SAL-PL-54-explain-the-present-system.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I've added `salon explain <task-id> <step-id> [--attempt <n>] [--role]` for SAL-PL-54e. The build and the full test run pass.  **What it does** - It leads with the step's purpose, then shows three separate sections: Recorded, Under today's rules and Unknown. - It only reads. The tests check that every run leaves the task folders byte for byte unchanged and sends no provider request. They also check that it runs no check command, starts no tool server and leaves branches and working copies alone. - It's documented in `docs/salon/manual/commands.md`, with errors and examples. The new tests are in `tests/Salon.Engine.Tests/ExplainCommandTests.cs`.  **Changes outside the command** - A task missing `workflow.json` or `events.jsonl` can now be found by its address, so the error names the missing file. - When `salon.json` can't be read, `build`, `test`, `report` and `look` now show as undecided rather than ruled out. - Naming, change descriptions, reports, friction and questions now show as recorded uses, without their contents.  **The "settings change" test** A task keeps the models it started with, so changing them in settings doesn't change what a later attempt asks for. The test therefore checks that the two attempts are told apart and that neither shows the new model.  **Not verified** - I haven't run it on a real local task, which SAL-PL-54 asks for before the plan is called done. I had no shell. - No test covers the line for Desk-assembled workflows, the recorded uses, the two warnings on the refused-files list or a gate's recorded decisions.  The architecture and plugin-design docs are left for SAL-PL-54f. I ticked SAL-PL-54e in the plan, and added no package or project reference. | 259916 | 97658576 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Recorded uses and the naming window have no test   This change adds two pieces of Core behaviour that no test covers: `StepExplanation.UsedBy`, which shows naming, describe_change, reports, friction, questions and cannot_do as recorded uses, and the rule in `StepSelection.Select` that gives a `TaskNamed` event to the first agent step's first attempt, before that attempt's finish (src/Salon.Core/StepSelection.cs:75-82). I read the code and think it is right: `TaskNamed` comes only from `StepTools`, `QuestionAsked` and `ChoicesOffered` reach a start through `QuestionPut`, and `NamingOffered` matches the window rule. Still, a regression here would go unnoticed. A Core test in `StepSelectionTests` or `StepToolAccountTests` should log a naming and a report in a start and check that each appears once under that start, with its seq and attempt, and that a naming after the finish is not counted. - follow-up: Rendering points 2 and 4 are not tested through output   No test runs the command on a Desk-assembled workflow and checks for the `Source: the Desk assembled the workflow…` line, or checks that the generic SourceWorkflow gap is suppressed. No test checks the two notes saying the refused-files list is not the driver's whole decision (drafting, and the plan's document). Reading `ExplainCommand.Recorded`, `Unknown` and `LoggedPaths`, all three are printed in the right places. The author named this gap. A plan task with a changed file and a task with `Assembled` set would each need one row. - unverified: Not run against a real local task   SAL-PL-54 asks for explain to be run on a real task before the plan is called done. Neither the author nor I could do this: there is no shell, and only the in-process tests ran. | 128920 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `9AAA0C8087A4A285`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,678 tests passed

## Tool calls

- implement attempt 1: `read_file` 34, `search_files` 43, `list_files` 2, `build` 2, `test` 3, `report` 1, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 4, `search_files` 12, `list_files` 1, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Give a path listed by list_files."
- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 14 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: Recorded uses and the naming window have no test   This change adds two pieces of Core behaviour that no test covers: `StepExplanation.UsedBy`, which shows naming, describe_change, reports, friction, questions and cannot_do as recorded uses, and the rule in `StepSelection.Select` that gives a `TaskNamed` event to the first agent step's first attempt, before that attempt's finish (src/Salon.Core/StepSelection.cs:75-82). I read the code and think it is right: `TaskNamed` comes only from `StepTools`, `QuestionAsked` and `ChoicesOffered` reach a start through `QuestionPut`, and `NamingOffered` matches the window rule. Still, a regression here would go unnoticed. A Core test in `StepSelectionTests` or `StepToolAccountTests` should log a naming and a report in a start and check that each appears once under that start, with its seq and attempt, and that a naming after the finish is not counted. - follow-up: Rendering points 2 and 4 are not tested through output   No test runs the command on a Desk-assembled workflow and checks for the `Source: the Desk assembled the workflow…` line, or checks that the generic SourceWorkflow gap is suppressed. No test checks the two notes saying the refused-files list is not the driver's whole decision (drafting, and the plan's document). Reading `ExplainCommand.Recorded`, `Unknown` and `LoggedPaths`, all three are printed in the right places. The author named this gap. A plan task with a changed file and a task with `Assembled` set would each need one row. - unverified: Not run against a real local task   SAL-PL-54 asks for explain to be run on a real task before the plan is called done. Neither the author nor I could do this: there is no shell, and only the in-process tests ran."

## Files reported changed

- `docs/salon/manual/commands.md`
- `src/Salon.Cli/ExplainCommand.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/StepExplanation.cs`
- `src/Salon.Core/StepSelection.cs`
- `src/Salon.Core/ToolAccount.cs`
- `src/Salon.Engine/TaskArchive.cs`
- `src/Salon.Engine/TodaysWriting.cs`
- `tests/Salon.Engine.Tests/ExplainCommandTests.cs`
