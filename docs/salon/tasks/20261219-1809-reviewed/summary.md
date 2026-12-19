---
task: 20261219-1809-reviewed
address: SAL-TK-625
workflow: reviewed
steps: SAL-PL-55e
stopped: reviewed
started: 2026-12-19T07:09:29Z
ended: 2026-12-19T07:23:22Z
branch: sal/tk-625
base: 9841849e80aa2b05dbb99d852196db328abfc49e
tokens: 416121
by-model: claude-opus-5-5=90379, claude-sonnet-5-5=235363
budget: 0
---

# Task 20261219-1809-reviewed

## Task

> Step SAL-PL-55e: offer profile preview on the command line.
>
> Read first: `docs/salon/plans/SAL-PL-55-resolve-profiles-in-preview.md` ("The person's trial", "What a trial means", "Version 1", step e). The reading, resolving and comparing already exist; this step adds the command, its help, its manual section and its tests.
>
> ## Wanted
>
> Two invocations:
>
> - `salon profile preview <workflow>` compares ordinary selection with the shipped `default` profile and needs no file.
> - `salon profile preview <workflow> --file trial.json --profile second` runs a trial.
>
> `<workflow>` is a built-in name or a file path, as for `salon task`.
>
> A successful run prints:
>
> - the workflow and its source;
> - the steps in workflow order, with the effective provider and model of each agent step, and how the reviewer was chosen (`DescribedModel.Origin`, or the plugin);
> - whether the two sides agree;
> - the declarations involved, each with its source, revision and digest;
> - unchanged checks, rights, write scopes and gates, compactly.
>
> For a trial it also prints, for each difference: the changed step, the author it judges and that author's model, the old and new model and provider, their configured weights, and the chain from the profile to the supplier. A `DifferenceKind.Source` difference is called a change of source only. Say that weights describe relative charges, that token use is unknown, and that no extra turn or access is requested.
>
> Failure is a non-zero exit for bad options, bad input, either side invalid, or default disagreement. An intentional difference in a valid comparison succeeds. Follow the exit code table in `commands.md`: 1 where the command, workflow or trial document is not valid, 4 where the comparison or profile is refused or salon could not be set up. State the codes in the manual.
>
> ## What exists
>
> - `src/Salon.Engine/TrialFile.cs`: `TrialFile.Read(path)` gives a `TrialReading(Document, Diagnostic)`.
> - `src/Salon.Core/ProfileResolver.cs`: `Resolve(profile, document)` gives a `ProfileResolution` (`Lineage`, `Plugins`, `Edges`, `Choices`) or a `ProfileRefusal`. `Resolve("default", null)` is the shipped profile.
> - `src/Salon.Engine/ProfilePreview.cs`: `Compare(workflow, source, config, resolution)` gives a `ProfileComparison` (`src/Salon.Core/ProfileComparison.cs`) with `Agrees`, `Failure` (its `Side`, `Message`, `Choices`, `Shared`) and `Differences`.
> - `src/Salon.Cli/Program.cs`: the command switch, the `Usage` text, `Full`, `ParseFlags`, `LoadWorkflow`, `Fail`, `ArchiveHere()`. `src/Salon.Cli/ExplainCommand.cs` is the pattern for a command in a class of its own.
>
> ## Rules easy to get wrong
>
> 1. Check the options before reading anything. `--file` and `--profile` go together; one alone, a repeated option or an unknown one is refused. `ParseFlags` silently keeps the last of a repeated option.
> 2. Resolve file arguments from the working directory. Read the workflow and the configuration once each and give both sides the same values.
> 3. Use the provider that a task started without naming one would use: `SalonConfig.Provider` as loaded, which is what `TaskLauncher` passes. Add no `--provider` option. Say in the manual that a task started with another provider can select differently.
> 4. Never make a provider, run a check, start a tool server, or create a task, approval or working copy. Write nothing.
> 5. Do not print raw input or configuration secrets. `LoadWorkflow` and `ConfigLoader.Load` both put `JsonException.Message` in their messages, and that can quote input. For preview, report the file, and the JSON path or setting and position where known, without that text. Leave what other commands print as it is.
> 6. No text from a document or configuration may forge a line of output. Step and model names, revisions and paths are verbatim and may hold control characters, newlines included. Two places still let them through:
>    - `ProfileResolver`'s conflict message quotes the step name raw, so a newline in it can imitate a `Chain:` or `Also:` line. Escape the name in the message; `ProfileRefusal.Step` stays verbatim.
>    - `ProfileComparison.WithoutCandidate` copies the ordinary refusal's message and violations unescaped, against the doc comment of `ComparisonFailure.Message`. Escape them as `Of` does for the candidate.
>    Escape every other such value where it is printed.
> 7. Label the failing side. When the ordinary side is invalid, say that the workflow is refused as it stands today, and print nothing that reads as a safe or agreed change. On any failure show the sources involved. For a reviewer on its author's model, name both steps, the supplier and the reason.
> 8. Default disagreement means differences when the resolution has no choices. Decide it from `Differences`, not from the options given, so `--file trial.json --profile default` is held to the same rule. A difference that no plugin supplies is never an intentional one, so it fails too.
> 9. A conflict names both suppliers and the chain to each, and says that selecting a profile that enables only one resolves it.
>
> ## Manual and help
>
> Add the command to `Usage` in `Program.cs`, and a section to `docs/salon/manual/commands.md` near "Explaining a step". It gives both invocations, the example trial document from the plan (saying `other` stands for a configured model name that differs from the usual reviewer and the author), what the output means, what it refuses, and the exit codes. Say that no profile takes effect and the next task is unchanged, that plan territory, delegation and live provider availability are outside the answer, and that a UTF-8 byte order mark at the start of a trial file is skipped. Leave `architecture.md` and `plugin-design.md` to the next step.
>
> ## Tests
>
> First tier, through the in-process CLI with simulated source control, in a temporary repository. `tests/Salon.Engine.Tests/ExplainCommandTests.cs` shows `InProcessSalon.RunAsync` with a fake provider, command runner and tool server, and a before-and-after comparison of what is on disk. Cover:
>
> - both example invocations, with the facts the plan lists for each;
> - a conflict naming both suppliers and their chains;
> - a refusal on the candidate side (a reviewer on its author's model) and one on the ordinary side, each labelled, the latter never presented as a safe change;
> - one option without the other, refused before any file is read;
> - a missing trial file named by path, and malformed input whose content is not echoed;
> - a control character or newline in a step name that forges no line, in a conflict and in an ordinary-side refusal.
>
> Hold every preview run to this: no task or approval appears, nothing is written, and no provider is made or asked and no check is run. Show that an ordinary selection after a successful and after a refused preview is the same as before it, without resolving the trial to get the expected result.
>
> Also add one small test of the code this command relies on: a workflow whose `StepModels` already has an entry for `implement`, with a plugin supplying `review`, shows `review` as the only difference. Nothing holds that `ProfileComparison.Apply` keeps the other entries today.
>
> ## Done when
>
> Both invocations work as the plan describes, the failures above exit non-zero with the side and sources named, the help and manual match the behaviour, and the build and tests pass with no warnings. Change nothing outside `src/Salon.Core`, `src/Salon.Engine`, `src/Salon.Cli`, `tests/Salon.Core.Tests`, `tests/Salon.Engine.Tests` and `docs/salon/manual/commands.md`. If the plan and this brief differ, follow the plan and say so in your report.
>
> The step's line, as the user approved it: **Offer preview on the command line.** Implement the trial, help and examples in `docs/salon/manual/commands.md`. Return success for a valid comparison including an intentional difference. Fail for bad input, either invalid side or default disagreement. Label the failing side and show the sources involved. Never present an invalid baseline as a safe change. In first-tier command tests exercise both example invocations, a conflict and a refusal. Check that a subsequent ordinary selection is unchanged, no task or approval appears and no provider or check runs during preview.
>
> This is step SAL-PL-55e of the plan in docs/salon/plans/SAL-PL-55-resolve-profiles-in-preview.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `SAL-PL-55e` is built and ticked: `salon profile preview <workflow>` now works, both on its own and with `--file trial.json --profile <name>`. The build passed and the full test run had no failures.  - **What it does:** it shows the workflow's steps and models, any change a trial would make with the chain from profile to plugin, and the sources. It reads the trial file, the workflow and `salon.json`, and writes nothing. - **Exit codes:** 0 for a valid comparison, including an intended change. 1 for bad options, or a workflow or trial file that is missing or unreadable. 4 for a refused profile or side, or a setup problem. - **Help and manual:** the command is in the usage text, and `docs/salon/manual/commands.md` has a new "Previewing a profile" section. - **Changes beyond the command:**   - Step names in refusal messages can no longer forge lines of output.   - Configuration and workflow errors now record where the fault is, so preview can name it without repeating file contents. Other commands print the same messages as before.  **Not verified:** I tested the command only in-process with simulated source control, not as a built program in a terminal on a real git repository.  **Limitation:** for an empty `salon.json` document, or an empty value among models, checks or paths, preview names only the file, not the setting.  As the task asked, `architecture.md` and `plugin-design.md` are left for the next step of `SAL-PL-55`. | 235363 | 55b75daa |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: An assertion in the options test is always true   tests/Salon.Engine.Tests/ProfileCommandTests.cs, Options_that_do_not_fit_are_refused_before_any_file_is_read: `Assert.Contains(options.Contains("--provider") ? "--provider" : "--file", output + "--file")` appends the very text it looks for, so for the three rows without --provider it can never fail. The test still holds the behaviour asked for through exit code 1 and the absence of 'nowhere.json' and 'no such file' (TrialFile says 'there is no such file', so reading absent.json would fail it). What is not held is that the refusal names the option at fault, nor that the repeated option is refused as repeated. Assert on `output` alone, with the expected option given per row: --profile for the repeated one. - follow-up: No test holds the escaping in WithoutCandidate itself   A_newline_in_a_step_name_forges_no_line_of_an_ordinary_refusal would also pass without the change to ProfileComparison.WithoutCandidate, because ProfileCommand.Say escapes every line again as it prints. The command's behaviour is held, but the promise in the doc comment of ComparisonFailure.Message is not held for the ordinary side. One assertion in ProfilePreviewTests on Failure.Message and Failure.Violations, for a refused workflow with a newline in a step name, would hold it. - follow-up: An empty value in salon.json is reported without its setting   In SalonJson.ParseConfig the combined check of models, checks, protectedPaths and contextFiles still throws a JsonException with no path, so preview says only that salon.json is not valid. The implementer's report says so too. Splitting the check by setting and throwing through Bad would name it; the message other commands print can stay the same. - unverified: Preview was not run as a built program on real git   Only the in-process command with simulated source control was exercised, by the tests. The output was judged from ProfileCommand.cs and the tests' assertions, not seen in a terminal. | 180758 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `6BC0426A1CE66984`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,269 tests passed

## Tool calls

- implement attempt 1: `read_file` 23, `search_files` 20, `list_files` 1, `build` 2, `test` 2, `plan_step` 1, 5 refused
- review attempt 1: `read_file` 12, `build` 1, `search_files` 6, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `search_files` refused 5 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: An assertion in the options test is always true   tests/Salon.Engine.Tests/ProfileCommandTests.cs, Options_that_do_not_fit_are_refused_before_any_file_is_read: `Assert.Contains(options.Contains("--provider") ? "--provider" : "--file", output + "--file")` appends the very text it looks for, so for the three rows without --provider it can never fail. The test still holds the behaviour asked for through exit code 1 and the absence of 'nowhere.json' and 'no such file' (TrialFile says 'there is no such file', so reading absent.json would fail it). What is not held is that the refusal names the option at fault, nor that the repeated option is refused as repeated. Assert on `output` alone, with the expected option given per row: --profile for the repeated one. - follow-up: No test holds the escaping in WithoutCandidate itself   A_newline_in_a_step_name_forges_no_line_of_an_ordinary_refusal would also pass without the change to ProfileComparison.WithoutCandidate, because ProfileCommand.Say escapes every line again as it prints. The command's behaviour is held, but the promise in the doc comment of ComparisonFailure.Message is not held for the ordinary side. One assertion in ProfilePreviewTests on Failure.Message and Failure.Violations, for a refused workflow with a newline in a step name, would hold it. - follow-up: An empty value in salon.json is reported without its setting   In SalonJson.ParseConfig the combined check of models, checks, protectedPaths and contextFiles still throws a JsonException with no path, so preview says only that salon.json is not valid. The implementer's report says so too. Splitting the check by setting and throwing through Bad would name it; the message other commands print can stay the same. - unverified: Preview was not run as a built program on real git   Only the in-process command with simulated source control was exercised, by the tests. The output was judged from ProfileCommand.cs and the tests' assertions, not seen in a terminal."

## Files reported changed

- `docs/salon/manual/commands.md`
- `src/Salon.Cli/ProfileCommand.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/ProfileComparison.cs`
- `src/Salon.Core/ProfileResolver.cs`
- `src/Salon.Core/SalonJson.cs`
- `tests/Salon.Engine.Tests/ProfileCommandTests.cs`
- `tests/Salon.Engine.Tests/ProfilePreviewTests.cs`
