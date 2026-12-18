---
task: 20261219-0410-reviewed-2
address: SAL-TK-597
workflow: reviewed
steps: SAL-PL-54d
stopped: reviewed
started: 2026-12-18T17:10:49Z
ended: 2026-12-18T17:39:47Z
branch: sal/tk-597
base: 14008d948cb5cd53dc0f30396245ab72e3e775a6
tokens: 368220
by-model: claude-opus-5-5=64456, claude-sonnet-5-5=239308
budget: 0
---

# Task 20261219-0410-reviewed-2

## Task

> Build on steps a to c, all merged. They gave `SavedTask`, `StepSelection` and `StartRecord` in `src/Salon.Core/StepSelection.cs`, `StepExplanation` with Recorded, Today and Unknown facts, and the account of writing (`TodaysWriting`/`WritingToday`). This step adds the account of tools for the selected attempt. The CLI and the docs belong to later steps. Do not add them here.
>
> Read the plan document `docs/salon/plans/SAL-PL-54-explain-the-present-system.md`: "The command", the table row "What tools did it have?", and "Verification". Extend the same three-way result.
>
> **Recorded.** These come per start, from step a's `StartRecord.Calls`.
> - Calls by tool name: `ToolCallStarted`, linked to `ToolCallFinished` through `Call`, which is the start's sequence number.
> - Outcomes: completed, failed, timedOut, stopped or waiting.
> - Refusals by name. Find how the driver records a refused call or tool request and use that.
> - Every call or refusal is linked to its start by step id, attempt number and log sequence, never only by number. Two starts under one number keep their own calls.
> - Show only tool names and structured outcome fields. Never show `Select`, call arguments, `Output` text, raw refusal text or results.
> - A refused call is never evidence of a grant or of an offer. A completed call proves only that the tool was used, not what the full offer was.
>
> **Unknown.** The historical offer is always unknown, along with the endpoint and the provider's capabilities at the time. Having no calls does not mean no tools were offered.
>
> **Under today's rules.** Explain which tools the step would be eligible for today. Use the decisions behind `Rights.ToolsOf` and `Rights.Held` in `src/Salon.Core/Rights.cs`, and the inputs the driver passes through `StepTools` (`src/Salon.Engine/StepTools.cs`, around line 154) and the provider hand-off in `Driver.cs`. For each condition, say which input decides it and whether that input survives in the records, comes from today's repository or build, or is missing:
> - **naming** (`Rights.NamingOffered`): first provider step, attempt 1, task not named
> - **checks** (`Rights.ChecksOffered`/`ToolCommands`)
> - **questions** (`Questions.OfferedTo`)
> - **plan steps** (`PlanDocumentChange.Offered`)
> - **drafting** (`SpecialistDrafting.Is`)
> - **cited logs** (`ReadLogTool` from the task description). Use only whether it is cited, and never echo the description.
> - **file tools**: whether salon serves the working copy
> - **configuration**: web read grants, `ToolCommands.Available`
> - **transport**: whether the provider can carry salon's tools at all
>
> Where an input is missing, name the condition and leave its outcome Unknown. Do not guess. Reuse these decisions and do not copy them. Make them reachable without side effects where needed, and keep behaviour unchanged. Engine-only things, such as provider transport and the config load, stay in Engine and reach Core as values.
>
> **Tests**, first tier, in the simulated repository with the real driver and a provider that captures the actual request. There is no live agent, real git or new process.
> 1. Supply the known inputs, and compare the eligibility the report computes with the tool list that actually reaches the capturing provider. Take the expected list from the captured request, not from the same helper as the report.
> 2. A provider with no tool transport. Today's account must not claim tools that the request did not carry.
> 3. A tool available only on a first attempt, such as naming. Attempt 1 and attempt 2 give different eligibility.
> 4. Two starts under one number, and a loop with an intervening step. No calls leak between starts.
> 5. A refused call. It appears as a refusal and does not add to grants or the offer.
> 6. An old log with no calls or grants. The offer is Unknown, not empty.
>
> Write only within the plan's territory. Done when the build and the tests pass and no existing test breaks.
>
> The step's line, as the user approved it: **Explain the tools of an attempt.** Link calls and refusals to the selected start by step, number and sequence. Report the historical offer as unknown. Explain eligibility today using the rules behind `Rights.ToolsOf`, `StepTools` and the provider hand-off. Account for naming, checks, questions, plan steps, drafting, cited logs, file tools, configuration and transport. Where an input is missing, name the condition and leave its outcome unknown. Keep side effects in Engine. Only in tests, supply the known inputs and compare the resulting offer with what reaches the provider. Include a provider with no tool transport and a tool available only on a first attempt. A call that was refused must never appear as proof of a grant.
>
> This is step SAL-PL-54d of the plan in docs/salon/plans/SAL-PL-54-explain-the-present-system.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I added the account of tools for the selected attempt (plan step `SAL-PL-54d`) and ticked it in the plan. The build passed, and so did the tests I selected; I didn't run the whole suite.  **What the explanation now gives** - **Recorded:** each start's own calls, with their outcomes, and its refusals, all by tool name. A refusal adds to no grant or offer. - **Under today's rules:** which tools the step would be eligible for, with the input that decides each condition. Where an input is missing, the outcome stays Unknown. - **Unknown:** the tools actually offered at the time, the endpoint and the provider's capabilities.  The driver behaves as before. I moved the plan-step and tool-transport decisions so that both the driver and the explanation can use them.  **What to know** - **Missing from recorded calls:** successful naming, change descriptions, reports, friction reports and questions are logged as their own events, not as tool calls. The task defined calls as `ToolCallStarted`, so these don't appear. Steps `e` and `f` should say so, or a later change can add them. - **Not compared with a real request:** questions, drafting, address requests and project commands use the existing rules, but no test checks them against what a provider receives. - **Unreadable `salon.json`:** tools that only the configuration names may be missing from the undecided list. - **For step `e`:** the CLI needs to pass in the step's assigned provider and whether a tool server exists. Without a provider, every tool is listed as undecided.  I left the CLI and manual alone, as they belong to later steps. | 239308 | be697c1a |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Unreadable salon.json drops config-only tools   In `ToolsToday.Of` (src/Salon.Core/ToolAccount.cs), when `today.Config` is null both bounds are worked out with `new SalonConfig()`. That default has no checks or `tools.look`, so `build`, `test`, `report` and `look` show up as neither Eligible nor Undecided. The ProjectCommands condition is still correctly left Unknown, and the `Undecided` doc comment admits the gap. Even so, a reader of the list could take those tools as ruled out. The CLI step (`SAL-PL-54e`) should either say that the list is partial when the config is missing, or put `ToolCommands.Build`/`Test`/`Report`/`Look` in Undecided whenever Checks holds. - follow-up: Uses recorded as their own events are not calls   Naming, describe_change, reports, friction and questions are logged as their own events (for example `TaskNamed`), not as `ToolCallStarted`. So `RecordedTools.Calls` leaves them out. The test confirms this for naming. This matches the task's definition of calls, but `SAL-PL-54e`/`f` should say so where the account is shown, or count these events as uses. | 128912 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `9AAA0C8087A4A285`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,666 tests passed

## Tool calls

- implement attempt 1: `read_file` 22, `search_files` 32, `build` 2, `test` 5, `report` 1, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 4, `search_files` 10, 2 refused

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 17 min in all to start or for the machine's resources
- refused: review attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: Unreadable salon.json drops config-only tools   In `ToolsToday.Of` (src/Salon.Core/ToolAccount.cs), when `today.Config` is null both bounds are worked out with `new SalonConfig()`. That default has no checks or `tools.look`, so `build`, `test`, `report` and `look` show up as neither Eligible nor Undecided. The ProjectCommands condition is still correctly left Unknown, and the `Undecided` doc comment admits the gap. Even so, a reader of the list could take those tools as ruled out. The CLI step (`SAL-PL-54e`) should either say that the list is partial when the config is missing, or put `ToolCommands.Build`/`Test`/`Report`/`Look` in Undecided whenever Checks holds. - follow-up: Uses recorded as their own events are not calls   Naming, describe_change, reports, friction and questions are logged as their own events (for example `TaskNamed`), not as `ToolCallStarted`. So `RecordedTools.Calls` leaves them out. The test confirms this for naming. This matches the task's definition of calls, but `SAL-PL-54e`/`f` should say so where the account is shown, or count these events as uses."

## Files reported changed

- `src/Salon.Core/PlanStepTool.cs`
- `src/Salon.Core/StepExplanation.cs`
- `src/Salon.Core/ToolAccount.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/PlanDocumentChange.cs`
- `src/Salon.Engine/StepFiles.cs`
- `src/Salon.Engine/TodaysTools.cs`
- `tests/Salon.Engine.Tests/StepExplanationTests.cs`
- `tests/Salon.Engine.Tests/StepToolAccountTests.cs`
- `tests/Salon.Engine.Tests/StepWritingTests.cs`
