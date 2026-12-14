---
task: 20261215-1006-reviewed
address: SAL-TK-404
workflow: reviewed
steps: SAL-PL-31a
stopped: reviewed
started: 2026-12-14T23:06:17Z
ended: 2026-12-14T23:16:15Z
branch: sal/tk-404
base: a676d458f6fb2e0459e88137f2fef6ee219670e0
tokens: 343657
by-model: claude-opus-5-5=95031, claude-sonnet-5-5=153595
budget: 0
---

# Task 20261215-1006-reviewed

## Task

> **Why.** `docs/salon/salon.json` gives `tools.test.selected` as `dotnet test -m:6 --filter {selection}`, so a `test` call with `select` carries no tier filter. A selected name can pull in process, slow, live or flaky tests, run into the step's limit and give nothing. A selection is to stay in the first tier unless the agent asks otherwise, in a way the tool's text explains. The project's configuration, not salon's code, says what the filter is, so do not write tier names into salon's code.
>
> **What to do.**
>
> 1. `src/Salon.Core/ToolCommands.cs`: `ToolCommand` gains `within` (`tools.test.within` in `salon.json`). It is a filter that holds `{selection}` once and otherwise only the characters `join` may hold (`IsTemplateCharacter`). `ToolCommands.Problem` refuses anything else, and refuses `within` on a tool other than `test`. Where `within` is set, `ToolCommands.Plan` puts the joined selection inside `within` and then quotes the whole. A project without `within` behaves as today. See also how `SalonJson.cs` reads and writes the `tools` settings.
> 2. The `test` tool gains `everyTier`; `everyTier: true` leaves `within` out. Carry it through `src/Salon.Tools.Mcp/McpToolServer.cs` (the `test` tool and its parameter descriptions), `src/Salon.Engine/StepTools.cs` (`CallAsync` hands on only a `select` list today, so look at how the call is recorded in `ToolCallStarted` too) and the tool's text in `src/Salon.Core/PromptBuilder.cs` (near `RunsSelected` and the `ToolCommands.Test` lines). Where the project sets `within`, the text says that a selection is filtered and how `everyTier` leaves the filter out. Also check `src/Salon.Eval` (`ProbeTools.cs`, `PreparedProbe.cs`) for anything that must follow.
> 3. The answer to a selected run without `everyTier`, where `within` is set, says that the filter applied, so that a process test which did not run is not taken as passed. This has to hold where the filter left nothing to run.
> 4. `src/Salon.Engine/CheckReruns.cs`: the rerun of a check's few failed tests uses `ToolCommands.Plan`. It must always run them with every tier, or a failed process test is filtered to nothing.
> 5. Section 5 of `docs/salon/design.md`, "Tools salon gives agents", says all of the above. It can also say that where `join` is an "or", the project writes parentheses around `{selection}` in `within`, or a later name escapes the filter.
>
> **Do not** edit `docs/salon/salon.json`. The person adds `within` there later, in a step of their own (SAL-PL-31k).
>
> **Check the current code first.** The plan this step comes from was written before SAL-PL-30 landed, so read `PromptBuilder.cs`, `McpToolServer.cs` and `design.md` as they are now.
>
> **Done when** tests show that: a selected name cannot pull in another tier when `within` is set; `everyTier` leaves the filter out; a rerun of a failed process test is not filtered to nothing; a `within` that is wrong is refused; a project without `within` gets the same command as today; and the answer says the filter applied. `ToolsTests.cs`, `CheckRerunTests.cs` and `CheckStepRerunTests.cs` in `tests/Salon.Engine.Tests` are the places to start. Change nothing outside `src/**`, `tests/**`, `docs/salon/design.md`, `docs/salon/concepts/**` and `docs/salon/manual/**`.
>
> The step's line, as the user approved it: **Selections stay in the first tier.** `ToolCommand` in `src/Salon.Core/ToolCommands.cs` defines `within`, a filter for `test` that holds `{selection}` once and otherwise only the characters `join` may hold. Where `within` is set, a selection is put inside `within` before salon quotes the whole. The `test` tool gains `everyTier`, which leaves `within` out, in `StepTools.cs`, `McpToolServer.cs` and the tool's text in `PromptBuilder.cs`. The answer to a selected run without `everyTier` says that the filter applied, so that a process test which did not run is not taken as passed. `CheckReruns` always runs failed tests with every tier. A project without `within` behaves as today. Section 5 of `docs/salon/design.md` says all this. Tests catch a selected name that pulls in another tier, and a rerun of a process test that is filtered to nothing.
>
> This is step SAL-PL-31a of the plan in docs/salon/plans/SAL-PL-31-time-goes-on-the-work.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built SAL-PL-31a and ticked it. The build passes, and the tests I ran by name all passed: all of the Core, Eval and Tools.Mcp tests, plus the Engine tool, rerun, queue and unchanged-pass tests.  **What changed** - `tools.test.within` is now a setting. It must hold `{selection}` once and otherwise only the characters `join` may hold. It is refused on any tool but `test`. A selection is put inside it before salon quotes the whole command. - The `test` tool takes `everyTier`, which leaves `within` out. The call records it as `everyTier:true` among the selected names, so it shows in the task's transcript. - The answer to a filtered selection says that a test the filter left out has not passed. It says this even where nothing was left to run. - The rerun of a check's failed tests never applies the filter. - The prompt's tool text explains the filter only where a project sets `within`, and the command it shows includes it. - I updated section 5 of `docs/salon/design.md` and added a pointer to it in `docs/salon/manual/workflows.md`. - `src/Salon.Eval` needed no change, because its probe tools ignore the selection.  **A choice to check:** `everyTier` without `select` is refused where `within` is set. The whole test command has its own filter, so accepting it would suggest every tier had run. Without `within` it is ignored.  **Not done:** `docs/salon/salon.json` has no `within` yet, so selections in this repository are still unfiltered until the person adds it (SAL-PL-31k). Because `join` is `\|`, it needs parentheses around `{selection}`, for example `Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&({selection})`.  **Not verified:** I did not run that filter through a real `dotnet test`. The tests check only the command line salon builds. | 153595 | 30ea8b84 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The change does what SAL-PL-31a asks, and the ticked step is built whole. I read the diff and the code around it. I also ran `ToolCommandTests`, the new tests in `CheckRerunTests` and `ToolsTests`, and the tests matching `SalonJson`: 62 passed. These cover the `within` cases, `everyTier`, the rerun and the answer's note. I did not run the changed `ServerTests` by name; the workflow's `test` check passed. - Minor, does not block: `src/Salon.Providers.Abstractions/IAgentProvider.cs`, in the `select` parameter's comment, lost a space: "empty runs them all.For the tool that names the task". - Addition beyond the task, acceptable: where `within` is set, `everyTier` without `select` is refused. The whole test command keeps its own filter, so accepting the call would wrongly suggest that every tier ran. `design.md` and the tool's parameter text both say so. - Left out because the author could not write it: `docs/salon/salon.json` has no `within` yet, so selections in this repository stay unfiltered until the person does SAL-PL-31k. The line planned there puts parentheses around `{selection}`, which the `\|` join needs. - Not verified: no real `dotnet test` was run with a selection inside `within`. The tests check the command line salon builds, not how the runner reads the filter. | 190062 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3F42FF3CBB9DCE2A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,424 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 1, `plan_step` 1
- review attempt 1: `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- The change does what SAL-PL-31a asks, and the ticked step is built whole. I read the diff and the code around it. I also ran `ToolCommandTests`, the new tests in `CheckRerunTests` and `ToolsTests`, and the tests matching `SalonJson`: 62 passed. These cover the `within` cases, `everyTier`, the rerun and the answer's note. I did not run the changed `ServerTests` by name; the workflow's `test` check passed. - Minor, does not block: `src/Salon.Providers.Abstractions/IAgentProvider.cs`, in the `select` parameter's comment, lost a space: "empty runs them all.For the tool that names the task". - Addition beyond the task, acceptable: where `within` is set, `everyTier` without `select` is refused. The whole test command keeps its own filter, so accepting the call would wrongly suggest that every tier ran. `design.md` and the tool's parameter text both say so. - Left out because the author could not write it: `docs/salon/salon.json` has no `within` yet, so selections in this repository stay unfiltered until the person does SAL-PL-31k. The line planned there puts parentheses around `{selection}`, which the `|` join needs. - Not verified: no real `dotnet test` was run with a selection inside `within`. The tests check the command line salon builds, not how the runner reads the filter."

## Files reported changed

- `docs/salon/design.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/ToolCommands.cs`
- `src/Salon.Engine/CheckReruns.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.Providers.Abstractions/IAgentProvider.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Core.Tests/ToolCommandTests.cs`
- `tests/Salon.Engine.Tests/CheckRerunTests.cs`
- `tests/Salon.Engine.Tests/ToolsTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
