---
task: 20261219-0316-reviewed
address: SAL-TK-590
workflow: reviewed
steps: SAL-PL-54b
stopped: reviewed
started: 2026-12-18T16:16:12Z
ended: 2026-12-18T16:31:51Z
branch: sal/tk-590
base: ec7ec56a0005fb656fb58f12c0db3fb019e9f8da
tokens: 235510
by-model: claude-opus-5-5=44616, claude-sonnet-5-5=146278
budget: 0
---

# Task 20261219-0316-reviewed

## Task

> Build on step a, already merged. It added `SavedTask`, `StepSelection` and `StepRecord` (`NotRun`, `GateRecord`, `AttemptRecord`, `StartRecord`) in `src/Salon.Core/StepSelection.cs`, and the read-only loader `TaskArchive.Saved` in Engine. This step adds a pure Core explanation of the selected step's origin. It covers the step's place in the workflow, its inputs, its kind, its role and its model. Writes, grants and tools belong to later steps. So do the CLI command and the docs. Do not add them here.
>
> Read the plan document `docs/salon/plans/SAL-PL-54-explain-the-present-system.md`, the sections "The command" (from "Lead with the step's purpose") and the table "Where did the step come from?". Keep the three kinds of answer apart in the result type, so that later steps and the CLI can render them distinctly:
> - Recorded: each fact carries its source, such as `workflow.json`, `task.json`, or a `StepStarted` at a given seq and attempt.
> - Under today's rules: something that follows from current inputs. Say which inputs come from today's repository or build.
> - Unknown: name the missing evidence.
>
> What to explain:
> - **Purpose first.** Give the step's place in the workflow and its inputs and kind. For a review, name the steps it judges. For a check, name the checks. For a gate, say who decides and whether the Desk gets a turn, using the saved workflow's fields. Step a's `GateRecord` keeps only `GateOpened`/`GateDecided`, so a gate that was sent back reads as unanswered. Include `GateSentBack`, which is in Events.cs, among the gate's recorded moves, and test that case.
> - **Origin.** `Step.Library` and the role kept beside it, `Workflow.Assembled`, the saved workflow id, and the `RoleMark`/`TextsMark`/`BuildVersion` of the selected start. The role text is the saved `Step.Role` only. It is given only when asked for, so expose it behind an option the CLI will map to `--role`. When the saved role is empty, say it is unavailable. Never rebuild it from a current file, a template or a prompt. A saved id never proves the source of a workflow, so the file or built-in it came from is Unknown unless a record keeps it. Describing how a name or path resolves today (`Templates.Resolve` in `src/Salon.Engine/Setup.cs`) counts as "under today's rules". Keep that resolution in Engine and pass Core only its result.
> - **Model.** Keep three things apart: the model requested at step start (`StepStarted.Model`/`Provider`), the saved step's choice (`Step.Model`, `Assignment`, `ModelFallback`, `SelectedModel`, the workflow's `StepModels`), and any model a provider reported (the `ModelsReported` event; see how `TaskView` uses `ModelsReported.Unlike`). A reported model is never presented as the requested one, and the reverse holds too. Where neither is in the log, both are Unknown.
> - **Older records.** Missing marks, library or assembled flags are gaps in evidence. They are not errors.
>
> Tests, first tier, in the simulated repository, with no git, live agent or new process. Create the tasks through the real selection paths: `Templates.Resolve`, the CLI's `LoadWorkflow` and `Assembly.Build` in `src/Salon.Core/Assembly.cs`, then start them through the driver as existing simulated tests do.
> 1. A built-in workflow, a repository workflow and a Desk-assembled workflow. Assert which origin facts each one retains and which it reports as unknown.
> 2. A built-in name, and then an explicit path to a different workflow with the same id. Assert that the name selected the built-in and the path selected the file, and that the explanation does not claim a source from the saved id alone.
> 3. Change or delete the source workflow file or role after the start. The explanation still gives the saved role and mark that were used, and changes only the "under today's rules" part.
> 4. A log in which the provider's reported model differs from the requested one, and an old log with no model, marks or library. They give distinct results.
> 5. A review, a check and a gate, including a gate that was sent back, each lead with the right purpose.
>
> Write only within the plan's territory. Done when the build and the tests pass and no existing test breaks.
>
> The step's line, as the user approved it: **Trace the workflow and role.** Explain the saved step's place, inputs, kind, role and model as above. Follow a built-in workflow, a repository workflow and a Desk assembly through the real selection paths. Test the origins each retains. Pass a built-in name and then an explicit path to a different workflow with that same id. The name selects the built-in and the path selects the file. Neither saved id alone proves its source. Change the source after start and check that the explanation still identifies the instructions used. Where the record loses the origin, report the gap. Distinguish a model reported by a provider from one requested at step start.
>
> This is step SAL-PL-54b of the plan in docs/salon/plans/SAL-PL-54-explain-the-present-system.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `SAL-PL-54b` is built and ticked. The build passes, and so do the new tests and the tests I selected alongside them. I did not run the whole suite; salon's checks will.  **What was added** - **The explanation** (`src/Salon.Core/StepExplanation.cs`): `StepExplanation.Of` starts with the step's purpose, which is its place, inputs, kind, judged steps, checks and whether the Desk gets a turn at a gate. It then keeps three separate lists:   - **Recorded:** each fact names its source, either `workflow.json` or a logged event with its sequence number and attempt.   - **Today:** what the saved workflow id names now, and whether that comes from this build or the repository.   - **Unknown:** what evidence is missing. - **Role text:** it is returned only when asked for, and only from the saved step. - **Models:** the requested model, the saved step's choice and the provider-reported model are separate facts. - **Today's resolution:** `Templates.Today` in `src/Salon.Engine/Setup.cs` looks up the built-in and any repository workflow files with that id, and passes Core only the result. - **Gates:** a gate's recorded moves now include `GateSentBack`, so a gate that was sent back no longer reads as unanswered.  **Choices you might question** - **Source file:** it is always reported unknown, because no record keeps the name or path the workflow was loaded from. - **Assembled flag:** where it is absent, I report "unknown" rather than "not assembled", since an older record may simply lack it. - **Today's lookup:** it goes by the saved id only. A source file that declares a different id from the saved one will not be listed.  As the task asked, writes, grants, tools, the CLI command and the docs are left for later steps. | 146278 | c4321384 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Today lists files by declared id, not by how names resolve   `Templates.Today` (src/Salon.Engine/Setup.cs) lists this build's built-in with the saved id and every `docs/salon/workflows/*.json` whose declared id matches. The plan's table asks for "how a name or path resolves today". The CLI's `LoadWorkflow` and `DeskRoom` resolve a built-in name to the built-in and anything else to a path or file name. Matching by declared id is a related lookup, and it is clearly marked as today's and never claims the source, so I am not failing the change on it. When the CLI step (SAL-PL-54 later steps) renders this, it should say which candidate a bare name would select today (the built-in wins), and it should also report files it could not read. Right now those are dropped silently, so they cannot be told apart from absent files. - follow-up: Source unknown is said the same way for a Desk assembly   `StepExplanation.Of` always adds `Fact.SourceWorkflow` to Unknown with "No record keeps the name, path or built-in the workflow was loaded from". For an assembled workflow, `Assembled` is recorded, so the CLI may want to phrase that gap differently. This is a rendering matter for a later step. | 89232 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `9AAA0C8087A4A285`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,655 tests passed

## Tool calls

- implement attempt 1: `read_file` 22, `search_files` 29, `list_files` 1, `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 2, `search_files` 4, `test` 1, 1 refused

## Friction

- waited: 6 min in all to start or for the machine's resources
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: Today lists files by declared id, not by how names resolve   `Templates.Today` (src/Salon.Engine/Setup.cs) lists this build's built-in with the saved id and every `docs/salon/workflows/*.json` whose declared id matches. The plan's table asks for "how a name or path resolves today". The CLI's `LoadWorkflow` and `DeskRoom` resolve a built-in name to the built-in and anything else to a path or file name. Matching by declared id is a related lookup, and it is clearly marked as today's and never claims the source, so I am not failing the change on it. When the CLI step (SAL-PL-54 later steps) renders this, it should say which candidate a bare name would select today (the built-in wins), and it should also report files it could not read. Right now those are dropped silently, so they cannot be told apart from absent files. - follow-up: Source unknown is said the same way for a Desk assembly   `StepExplanation.Of` always adds `Fact.SourceWorkflow` to Unknown with "No record keeps the name, path or built-in the workflow was loaded from". For an assembled workflow, `Assembled` is recorded, so the CLI may want to phrase that gap differently. This is a rendering matter for a later step."

## Files reported changed

- `src/Salon.Core/StepExplanation.cs`
- `src/Salon.Core/StepSelection.cs`
- `src/Salon.Engine/Setup.cs`
- `tests/Salon.Engine.Tests/StepExplanationTests.cs`
