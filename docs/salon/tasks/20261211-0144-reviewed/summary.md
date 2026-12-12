---
task: 20261211-0144-reviewed
address: SAL-TK-286
workflow: reviewed
steps: SAL-PL-21f.2
stopped: reviewed
started: 2026-12-10T14:44:37Z
ended: 2026-12-10T15:35:08Z
branch: sal/tk-286
base: 5367186e0df3dc615fc24f61b443a3074e323048
tokens: 334530
by-model: claude-opus-5-5=61099, claude-sonnet-5-5=212332
budget: 0
---

# Task 20261211-0144-reviewed

## Task

> Plan SAL-PL-21 (docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md) cuts salon's tests to those that earn their place; the rule is in AGENTS.md "What to test". This is the second part of the cut of fixed wording outside the page. Before cutting anything, read the plan's parts "The ten questions", "What stays, though it looks like a pin" and "How a deletion is checked".
>
> Already done (SAL-PL-21f.1, merged): AssemblyTests, DeskTests, DeskWritesTests, DeskFrictionTests, PlanStepTextsTests, PlanWorkflowTests, PromptTests, StepStandingTests and TextsTests of tests/Salon.Core.Tests. Do not redo them; follow the same treatment (see that commit's changes).
>
> Scope: the rest of tests/Salon.Core.Tests, StepRulesTests included, and every other test project except tests/Salon.UI.Tests and tests/Salon.Eval.Tests (leave those and src/Salon.Eval alone).
>
> Remove: a test whose subject is a text salon wrote and nothing reads (a template, a role, a standing text with fixed arguments, a usage line), including assertions that an older wording is absent. Where a test also has computed behaviour (a branch, limit, escape, quotation, fence, presence of a section), rewrite it to the headings' presence and the values the test supplied, and drop salon's sentences.
>
> Keep: everything "What stays" lists, among them strings code reads back, formats read across builds, tool names and parameters, the command line given to Claude Code, and every test AGENTS.md names for an invariant. Each kept string says in the test what reads it; check by searching src/, not by guessing. Read each test and the code under it: the main risk is deleting a real test.
>
> Later steps handle constants, shape and removed things (SAL-PL-21g), fakes (h), duplicates (r) and theory rows (s): do not do their work here.
>
> Done when `build` and `test` pass, every changed `process` or `slow` class has been run through the `test` tool's selection, and your last message gives the report "How a deletion is checked" asks for: every test removed (file, name, question number, and the test that now catches the fault where it can still happen), every test merged, and counts before and after by tier, with the first tier's total from the `test` tool. If you can finish only part of the scope, split the part and say which files remain.
>
> The part's line: **Cut the remaining fixed wording.** In the rest of `Salon.Core.Tests`, `StepRulesTests` included, and in the other test projects but `Salon.UI.Tests` and `Salon.Eval.Tests`, a test whose subject is a text salon wrote and nothing reads (a template, a role, a standing text with fixed arguments, a usage line), including assertions that an older wording is absent, is removed, and a test with computed behaviour as well is rewritten to the headings' presence and the supplied values. The part "What stays, though it looks like a pin" decides what is kept, and each kept string says in the test what reads it. The step reports as "How a deletion is checked" says.
>
> This is part SAL-PL-21f.2 of step SAL-PL-21f of the plan in docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md. The step's line, as the user approved it: **Cut fixed wording outside the page.** In the test projects other than `Salon.UI.Tests` and `Salon.Eval.Tests`, a test whose subject is a text salon wrote and nothing reads (a template, a role, a standing text with fixed arguments, a usage line), including assertions that an older wording is absent, is removed, and a test with computed behaviour as well is rewritten to the headings' presence and the supplied values. The part "What stays, though it looks like a pin" decides what is kept, and each kept string says in the test what reads it. The step reports as "How a deletion is checked" says.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: **Only part of `SAL-PL-21f.2` is built, so I split it.** `f.2`, now ticked, covers what's done, and `f.3` holds the rest. I ran short of time.  **Done** - **`Salon.Core.Tests`:** copied salon sentences are cut, `StepRulesTests` included. Tests with computed behaviour now check headings, tool names and supplied values. - **`Salon.Tools.Mcp.Tests`:** assertions on tool descriptions are gone from `ServerTests`. - **`Salon.Engine.Tests`:** only `DeskNotesStandingTests`, `OwnerNewsTests` and `DriverTests`. - **Kept strings:** the `[Salon]` conversation mark and the `Desk.StandingOf` wording now have a comment saying what reads them.  **Left for `f.3`** - **The rest of `Salon.Engine.Tests`:** I saw candidates in `ConversationHostChecksTests`, `ConversationHostRunTests`, `DeskRoomTests`, `DocsWorkflowTests`, `FrictionListTests`, `EscalationTests` and `LookToolTests`. - **`Salon.Host.Tests` and `Salon.Providers.ClaudeCode.Tests`:** untouched. Candidates are in Host's `DeskTests` and in `ProviderTests`, `StreamAndCommandTests` and `TurnTests`. The provider strings may well need to stay, because they tell failure branches apart. - **`StepLibraryTests`:** `A_refusal_lists_the_steps_there_are` still copies the whole list sentence.  **Tests removed**  \| Test \| File \| Question \| What now catches the fault \| \|---\|---\|---\|---\| \| `The_owner_is_told_that_a_brief_asks_for_no_change_outside_the_territory_and_that_such_a_change_is_passed_up` \| `PlanScheduleTests.cs` \| 3 (copy of what the code holds) \| Nothing, as no code reads that text \| \| `The_naming_tool_does_not_tell_every_agent_to_call_it` \| `ServerTests.cs` \| 3 \| Nothing for the description; other tests there still check tool names and parameters \|  No tests were merged and no theory rows changed.  **Counts** - **First tier:** 7,780 tests after, from the full `test` run. That implies 7,781 before; I did not run it before the change. - **`process` tier:** one test fewer. - **Not counted:** I did not take the full `[Fact]`, `[Theory]` and `[InlineData]` counts by tier from the source.  **Checks** - `build` passed. I edited tests again afterwards, and the later `test` runs compiled and ran them. - The full first-tier run had one failure, in a test I had rewritten (`InterveningPromptTests`). I fixed it and reran that class, which passed. I did not repeat the full run after that one-test fix. - `ServerTests`, the changed `process` class, passed through the test selection. I found no tier trait on the other changed classes I checked.  **A judgement for the reviewer:** I left short fragments of error and refusal messages where they show which branch fired. | 212332 | 3d1fe3e7 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The change is correct for the scope it claims. Removed and rewritten assertions are fixed wording: template sentences, tool descriptions (the plan keeps MCP tool names and parameters, not descriptions) and checks that older wording is absent. Where a test also had computed behaviour, it was rewritten to the presence of headings and the values the test supplied. Examples: the `Section` helper in StepRulesTests, the fences in InterveningTests, and the branch between a changed and a shortened conversation in ConversationRetoldTests. - Strings that code reads back are kept, and each now says what reads it. `Desk.StandingOf` is matched against recorded standings in Desk.cs:536, DeskRoom.cs:170 and DeskFeed.cs:285. The `[Salon]` mark appears in DeskRoom.cs:265. Tool names and parameters are kept: `cannot_do`/`reason`, `name_task`/`name`/`icon`, `report_friction`, `describe_change`, `plan_step` and `look`/`view`. - Removed whole tests: `ServerTests.The_naming_tool_does_not_tell_every_agent_to_call_it`, which asserted only description wording (questions 2 and 3), and `PlanScheduleTests.The_owner_is_told_that_a_brief_asks_for_no_change_outside_the_territory_and_that_such_a_change_is_passed_up`, which asserted only fixed words of the owner's standing text. No user-facing fault is left untested by either removal. - The plan split is sound. f.2 is ticked for what was built: the rest of Salon.Core.Tests, Salon.Tools.Mcp.Tests, and DeskNotesStandingTests, OwnerNewsTests and DriverTests of Salon.Engine.Tests. f.3 leaves the rest of Salon.Engine.Tests, Salon.Host.Tests and Salon.Providers.ClaudeCode.Tests. Together the two parts cover every test project in scope; QueueProbe, StubClaude and StubSalon are stand-in programs, not test classes. Minor: the new part lines have no bold title, unlike f.1. - ServerTests carries `Tier=process`, so the task's check does not run it. I ran it through the `test` tool's selection: 26 passed. The other changed classes are first tier and passed in the check (7,780 passed). - Not verified: I could not see the author's last message, so I could not check that it gives the deletion report and the counts by tier that "How a deletion is checked" asks for. - A few Core and Engine tests in f.2's scope still assert whole sentences, for example the refusal texts in ToolCommandTests and NameRefusalTests and the tool answers in OwnerNewsTests. Each tells one refusal or branch from another and contains values the test supplied, so leaving them is a reasonable reading of "computed text". They are not a finding. | 122198 |  |

## Texts that judged

- review attempt 1: role `51A4754A0A212FB3`, templates `2DC055BD90B8377E`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,780 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 3, `plan_step` 1
- review attempt 1: `test` 3

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 28 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- The change is correct for the scope it claims. Removed and rewritten assertions are fixed wording: template sentences, tool descriptions (the plan keeps MCP tool names and parameters, not descriptions) and checks that older wording is absent. Where a test also had computed behaviour, it was rewritten to the presence of headings and the values the test supplied. Examples: the `Section` helper in StepRulesTests, the fences in InterveningTests, and the branch between a changed and a shortened conversation in ConversationRetoldTests. - Strings that code reads back are kept, and each now says what reads it. `Desk.StandingOf` is matched against recorded standings in Desk.cs:536, DeskRoom.cs:170 and DeskFeed.cs:285. The `[Salon]` mark appears in DeskRoom.cs:265. Tool names and parameters are kept: `cannot_do`/`reason`, `name_task`/`name`/`icon`, `report_friction`, `describe_change`, `plan_step` and `look`/`view`. - Removed whole tests: `ServerTests.The_naming_tool_does_not_tell_every_agent_to_call_it`, which asserted only description wording (questions 2 and 3), and `PlanScheduleTests.The_owner_is_told_that_a_brief_asks_for_no_change_outside_the_territory_and_that_such_a_change_is_passed_up`, which asserted only fixed words of the owner's standing text. No user-facing fault is left untested by either removal. - The plan split is sound. f.2 is ticked for what was built: the rest of Salon.Core.Tests, Salon.Tools.Mcp.Tests, and DeskNotesStandingTests, OwnerNewsTests and DriverTests of Salon.Engine.Tests. f.3 leaves the rest of Salon.Engine.Tests, Salon.Host.Tests and Salon.Providers.ClaudeCode.Tests. Together the two parts cover every test project in scope; QueueProbe, StubClaude and StubSalon are stand-in programs, not test classes. Minor: the new part lines have no bold title, unlike f.1. - ServerTests carries `Tier=process`, so the task's check does not run it. I ran it through the `test` tool's selection: 26 passed. The other changed classes are first tier and passed in the check (7,780 passed). - Not verified: I could not see the author's last message, so I could not check that it gives the deletion report and the counts by tier that "How a deletion is checked" asks for. - A few Core and Engine tests in f.2's scope still assert whole sentences, for example the refusal texts in ToolCommandTests and NameRefusalTests and the tool answers in OwnerNewsTests. Each tells one refusal or branch from another and contains values the test supplied, so leaving them is a reasonable reading of "computed text". They are not a finding."

## Files reported changed

- `tests/Salon.Core.Tests/CannotDoTests.cs`
- `tests/Salon.Core.Tests/ConversationTests.cs`
- `tests/Salon.Core.Tests/DeclinedTests.cs`
- `tests/Salon.Core.Tests/DescribeChangeTests.cs`
- `tests/Salon.Core.Tests/FailureDetailTests.cs`
- `tests/Salon.Core.Tests/GivenUpViewTests.cs`
- `tests/Salon.Core.Tests/InterveningTests.cs`
- `tests/Salon.Core.Tests/LookToolTests.cs`
- `tests/Salon.Core.Tests/MergeStandingTests.cs`
- `tests/Salon.Core.Tests/PlanScheduleTests.cs`
- `tests/Salon.Core.Tests/QuestionRoundTests.cs`
- `tests/Salon.Core.Tests/ReportFrictionTests.cs`
- `tests/Salon.Core.Tests/StandingMarkTests.cs`
- `tests/Salon.Core.Tests/StepRulesTests.cs`
- `tests/Salon.Core.Tests/TaskNamesTests.cs`
- `tests/Salon.Engine.Tests/DeskNotesStandingTests.cs`
- `tests/Salon.Engine.Tests/DriverTests.cs`
- `tests/Salon.Engine.Tests/OwnerNewsTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
