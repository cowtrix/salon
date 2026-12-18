---
task: 20261218-1505-reviewed-3
address: SAL-TK-542
workflow: reviewed
steps: SAL-PL-48d
stopped: reviewed
started: 2026-12-18T04:05:48Z
ended: 2026-12-18T04:19:30Z
branch: sal/tk-542
base: 20f71b4c01e17596145b44b7bc7d840d8296863b
tokens: 159840
by-model: claude-opus-5-5=32368, claude-sonnet-5-5=95104
budget: 0
---

# Task 20261218-1505-reviewed-3

## Task

> Reduce refused calls to `look` and `read_file` (friction seen on salon's own tasks).
>
> 1. `src/Salon.Tools.Mcp/McpToolServer.cs`, tool `look` (about line 187):
>  - The `steps` parameter's description names `do`, each of its values and the fields each value needs, with one short example. Take the values and fields from `src/Salon.Core/LookSteps.cs` (click, hover, type, press, wheel, drag, wait, picture) as the code reads them, and keep what the description says now about naming things by `name`, `role` or `css`.
>  - The `width` and `height` descriptions give their ranges (320 to 3840, 240 to 2160) and keep the defaults.
>  - The `view` description says it is required where the step's instructions say so.
> 2. The `read_file` tool's description in the same file says to read part 1 first, whose first line gives the number of parts. The `read_file` line of `PromptBuilder.Tools` in `src/Salon.Core/PromptBuilder.cs` (about line 502) says the same.
> 3. `src/Salon.Core/ToolCommands.cs`, `Looking` (about line 146): a whole-number width or height outside its range is taken as the nearest bound instead of refused, and the answer of `look` says which size was used. A value that is not a whole number is still refused.
> 4. `src/Salon.Engine/StepFiles.cs`, `Read` (about line 129): `read_file` also reads a listed file given with backslashes or a leading `./`. It still reads nothing that is not listed. The full paths of review diffs and pictures, which `read_file` also takes, must keep working as they do, so try the path as given before any other spelling.
>
> Tests cover a size taken at a bound (and the answer saying so) and the two spellings of a path, including that an unlisted path is still refused. Change existing tests that expect the old size refusals.
>
> Update any description of these refusals or of `read_file`'s and `look`'s behaviour in `docs/salon/manual/` that this makes wrong or incomplete (see `docs/salon/manual/workflows.md` about lines 90 to 123).
>
> The step's line, as the user approved it: **Fewer `look`, `read_file` refusals.** In `src/Salon.Tools.Mcp/McpToolServer.cs`, the `steps` description of `look` names `do`, each of its values and the fields each value needs, with one short example. The `width` and `height` descriptions give their ranges, and the `view` description says it is required where the step's instructions say so. The `read_file` description says to read part 1 first, whose first line gives the number of parts, and the `read_file` line of `PromptBuilder.Tools` in `src/Salon.Core/PromptBuilder.cs` says the same. In `src/Salon.Core/ToolCommands.cs`, a whole-number width or height outside the range is taken as the nearest bound, and the answer of `look` says which size was used. In `src/Salon.Engine/StepFiles.cs`, `read_file` reads a listed file given with backslashes or a leading `./`, and still reads nothing that is not listed. Tests cover the size taken at a bound and the two spellings of a path. SAL-PL-48d updates any description of these refusals in `docs/salon/manual/`.
>
> This is step SAL-PL-48d of the plan in docs/salon/plans/SAL-PL-48-quieter-friction.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I made the four changes for SAL-PL-48d and ticked it in the plan.  - **`look` descriptions** (`McpToolServer.cs`): `steps` now names `do`, each of its values and the fields each needs, with one example. `width` and `height` give their ranges and defaults, and `view` says it is required where the step's instructions say so. - **`read_file` wording:** the tool description and the line in `PromptBuilder.Tools` now say to read part 1 first, whose first line gives the number of parts. - **Window sizes** (`ToolCommands.cs`): a whole-number width or height outside its range is now taken as the nearest bound, including negative numbers. The answer of `look` says, for example, `The width 5000 is outside 320 to 3840: 3840 was used.` A value that isn't a whole number is still refused. - **Path spellings** (`StepFiles.cs`): `read_file` tries the path as given first, then with forward slashes and without a leading `./`. It still reads only listed files. - **Manual and tests:** `docs/salon/manual/workflows.md` describes both behaviours. I replaced the two old size-refusal test rows and added tests for the sizes, the note in the answer, both path spellings and an unlisted path.  The build passed, and the selected first-tier tests passed (70 in Core, 36 in Engine).  **Not verified:** I didn't read the new tool descriptions as an agent receives them, and I didn't run the process tier. | 95104 | e8c6e0c6 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: All four parts of SAL-PL-48d built as asked   I checked the `look` `steps` description against `LookSteps.Step`. The values of `do`, the target fields (`name` with an optional `role`, or `css`), `text`, `key`, `by` and `ms` 1 to 10000 all match the code. The width and height descriptions give their ranges and keep the defaults, and `view` says when it is required. The `read_file` wording is the same in `McpToolServer.cs` and `PromptBuilder.Tools`. `Size` clamps a whole number, including a negative one, and still refuses text that is not one. `Resized` reaches the answer through `StepTools.Looked`. `StepFiles.Read` tries the path as given before `Listed(path)`, so diffs and pictures behave as before. The respelled path can only match a key that `list_files` lists. The manual's `read_file` and `look` paragraphs in `workflows.md` are updated, and the plan's tick is correct. The selected tests pass: 56 in Core and 36 in Engine. - note: Refusal wording still names the range   `ToolCommands.Looking` still refuses a value that is not a whole number with 'The width is a whole number from 320 to 3840.' Now that an out-of-range number is taken at the nearest bound, the range in that message is advice, not the reason for the refusal. The message is still true and harmless. | 64736 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AFF56FF80E521B3A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,519 tests passed

## Tool calls

- implement attempt 1: `read_file` 10, `search_files` 12, `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 4, `search_files` 3, `test` 1

## Brought up to date

- 20f71b4c on sal/pl-48 merged into its work as c98ad564, and its base from there

## Friction

- waited: 8 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- note: All four parts of SAL-PL-48d built as asked   I checked the `look` `steps` description against `LookSteps.Step`. The values of `do`, the target fields (`name` with an optional `role`, or `css`), `text`, `key`, `by` and `ms` 1 to 10000 all match the code. The width and height descriptions give their ranges and keep the defaults, and `view` says when it is required. The `read_file` wording is the same in `McpToolServer.cs` and `PromptBuilder.Tools`. `Size` clamps a whole number, including a negative one, and still refuses text that is not one. `Resized` reaches the answer through `StepTools.Looked`. `StepFiles.Read` tries the path as given before `Listed(path)`, so diffs and pictures behave as before. The respelled path can only match a key that `list_files` lists. The manual's `read_file` and `look` paragraphs in `workflows.md` are updated, and the plan's tick is correct. The selected tests pass: 56 in Core and 36 in Engine. - note: Refusal wording still names the range   `ToolCommands.Looking` still refuses a value that is not a whole number with 'The width is a whole number from 320 to 3840.' Now that an out-of-range number is taken at the nearest bound, the range in that message is advice, not the reason for the refusal. The message is still true and harmless."

## Files reported changed

- `docs/salon/manual/workflows.md`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/ToolCommands.cs`
- `src/Salon.Engine/StepFiles.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Core.Tests/LookToolTests.cs`
- `tests/Salon.Engine.Tests/LookToolTests.cs`
- `tests/Salon.Engine.Tests/ReviewFilesTests.cs`
