---
task: 20261127-2009-reviewed
address: SAL-TK-6
workflow: reviewed
stopped: gate
started: 2026-11-27T09:09:14Z
ended: 2026-11-27T09:26:06Z
branch: sal/tk-6
base: 2e6bd1ce16da90d66f4553fd25ec0dfcd02c9c94
tokens: 535369
budget: 0
---

# Task 20261127-2009-reviewed

## Task

> Change the wording "the person" / "a person" to "the user" / "a user" wherever the interface shows it or salon writes it into a conversation line the interface displays. Keep sentences grammatical (for example "the user's call", "waits on the user"). Match capitalisation: "The person" becomes "The user".
>
> Change these:
> 1. Text shown by src/Salon.UI: Components/RecordsView.razor ~43 ("when a person approves or rejects the task") and Components/TaskGraph.razor ~111 ("decided by a person"). Also the same words in code comments in src/Salon.UI, and in src/Salon.Mock/Scenes.cs ~286 ("let the person fix the rows"), for consistency.
> 2. Lines Core and the host write that the interface displays:
>    - src/Salon.Core/Conversation.cs ~274: the speaker label "The person". This also changes the `[The person]` marker in messages built for an agent.
>    - src/Salon.Cli/MachineCommands.cs ~120 and ~130: "The person approved proposal ..." and "The person turned down proposal ...".
>    - src/Salon.Core/Desk.cs the standing phrases ~123-129 and ~183-186: "approved, then declined by the person: ...", "approved, but not merged: its branch waits on the person", "declined by the person after escalating", "declined by the person after stopping for budget", "waiting on the person at a gate", "escalated, waiting on the person", "stopped for budget, waiting on the person".
>    - src/Salon.Engine/DeskRoom.cs ~202: "Put to the person as proposal ...".
>    - Comments in the same files that say "the person" may change with them.
>
> Do NOT change: the Desk's standing instructions in src/Salon.Core/Desk.cs ~73-108 (the text that begins "You are the Desk of ..."), the MCP tool descriptions in src/Salon.Tools.Mcp/McpToolServer.cs, or the task-agent prompt wording in src/Salon.Core/PromptBuilder.cs ("A note from the person who looks after this task", "The person deciding at ... sent the work back"). Those are instructions to agents, and the person has chosen to leave them. Leave the matching tests untouched too: tests/Salon.Core.Tests/DeskTests.cs ~104, DeskWritesTests.cs ~52, InterveningTests.cs (both projects).
>
> Find every occurrence with a case-insensitive search for `\bthe person\b|\ba person\b` under src/ and tests/, ignoring bin and obj. Decide each by the rules above.
>
> Tests: update every assertion that quotes a changed string. They are in tests/Salon.Core.Tests (ConversationTests, DeclinedTests, DeskTests, FixesAfterCheckTests, GivenUpViewTests, MergeStandingTests, StandingMarkTests), tests/Salon.Engine.Tests (ConversationHostRunTests, DeskRoomTests, DeskTurnRulesTests, StandingChangeTests) and tests/Salon.Host.Tests/DeskTests.cs. Add one test that fails if "The person" comes back as the speaker label.
>
> Done when build and the whole test suite pass. In your summary, list what you left alone, and note that the Desk's own instructions still say "the person" while conversation lines now say "The user", so the person can decide whether to change those too.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The wording change is made and the build passes. I could not get a result for the whole test suite: it gave no output for 300 seconds and was aborted. A run limited to the changed test classes passed, with no failures:  - Core: 58 passed. - UI: 149 passed. - Engine: 72 passed. - Host: 4 passed.  The Host run covered `DeskTests` only. Everything outside those classes, including the slow tests that publish a build, was not run. The two Host tests that quote `The user approved proposal` are not confirmed to have run.  **Changed** - **Interface text:** `RecordsView.razor` now says "when a user approves…", `TaskGraph.razor` says "decided by a user", and `Scenes.cs` says "let the user fix the rows". - **Conversation lines:**   - The speaker label in `Conversation.cs` is now "The user", so the marker in messages built for an agent is `[The user]`.   - `MachineCommands.cs` says "The user approved proposal…" and "The user turned down proposal…".   - `DeskRoom.cs` says "Put to the user as proposal…".   - The seven standing phrases in `Desk.cs` now say "the user" ("approved, then declined by the user: …", "waiting on the user at a gate", and so on). - **Comments:** I changed them in `src/Salon.UI` (including `plane.js`) and in `MachineCommands.cs`. - **Tests:** I updated every assertion that quotes a changed string, in the test files you listed. I also updated one you didn't list: `tests/Salon.UI.Tests/PageTests.cs` asserts "decided by a user". - **New test:** `The_speaker_label_for_the_human_is_the_user_and_never_the_person` in `ConversationTests.cs` fails if "The person" comes back as the speaker label.  **Left alone** - The Desk's standing instructions in `Desk.cs` (the text beginning "You are the Desk of…"). - The tool description in `McpToolServer.cs`. - `PromptBuilder.cs`: "A note from the person who looks after this task" and "The person deciding at … sent the work back". - The matching tests: `DeskTests.cs` line 104, `DeskWritesTests.cs` line 52, and both `InterveningTests.cs` files. - Comments in `Conversation.cs` (lines 142 and 230) and in `TaskNames.cs`, `TaskView.cs`, `PromptBuilder.cs`, `ConversationHost.cs`, `Driver.cs`, `Git.cs`, `SpendingLimit.cs`, `DeskFeed.cs` and `IAgentProvider.cs`. They are outside `src/Salon.UI`, and your allowance for comments elsewhere named only "the same files" you listed. - Two lines in `tests/Salon.Engine.Tests`: the comment in `DeskTurnRulesTests.cs` (line 254) and the one in `MergeSafetyTests.cs` (line 8). - A test name in `StandingMarkTests.cs` ("…the_lines_are_the_persons").  The Desk's own instructions still say "the person" while conversation lines now say "The user". Decide whether to change those too.  I couldn't write the task summary, because my write access is limited to `src/**` and `tests/**`. | 480878 (404241 cached) | c4bfdde1 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Every change the task asked for is in place. The shown text is changed in RecordsView.razor:43 ('when a user approves or rejects') and TaskGraph.razor:111 ('decided by a user'). The speaker label in Conversation.cs:274 is now 'The user'. The two lines in MachineCommands.cs (~120, ~130) now say 'The user approved / turned down proposal'. All seven standing phrases in Desk.cs (StandingOf and State) now say 'the user'. DeskRoom.cs:202 now says 'Put to the user as proposal'. Scenes.cs:286 now says 'let the user fix the rows'. Comments in src/Salon.UI, including wwwroot/plane.js, are changed the same way. - Nothing the task said to leave alone was changed. The Desk's standing instructions (Desk.cs 73-108), the McpToolServer.cs tool description, the PromptBuilder.cs prompt wording and the matching tests (Core DeskTests:104, DeskWritesTests:52, InterveningTests in both projects) are as they were. A case-insensitive search for 'the person' or 'a person' under src/ and tests/ finds only these left-alone places plus comments outside the scope. The comments at Conversation.cs:142 and :230 are in a changed file, but the task says such comments 'may change', so leaving them is allowed. - The tests are updated in every named file: ConversationTests, DeclinedTests, DeskTests, FixesAfterCheckTests, GivenUpViewTests, MergeStandingTests, StandingMarkTests, ConversationHostRunTests, DeskRoomTests, DeskTurnRulesTests, StandingChangeTests and Host DeskTests. PageTests is also updated for the TaskGraph text. The forged-mark tests now forge '[The user]' and 'The user:', so they still check that the real label cannot be faked. - A new test, ConversationTests.The_speaker_label_for_the_human_is_the_user_and_never_the_person, checks that the message contains '[The user]' and does not contain 'The person'. It fails if the old label comes back. - The reported checks passed: build exited 0 and test exited 0. I did not run them again myself. | 54491 (12536 cached) |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 2

## Files reported changed

- `src/Salon.Cli/MachineCommands.cs`
- `src/Salon.Core/Conversation.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/ArchiveControl.razor`
- `src/Salon.UI/Components/RecordsView.razor`
- `src/Salon.UI/Components/StepDetail.razor`
- `src/Salon.UI/Components/TaskDetail.razor`
- `src/Salon.UI/Components/TaskGraph.razor`
- `src/Salon.UI/IFolders.cs`
- `src/Salon.UI/ITaskCommands.cs`
- `src/Salon.UI/IWorldFeed.cs`
- `src/Salon.UI/Plane/Plane.razor`
- `src/Salon.UI/Usage.cs`
- `src/Salon.UI/World/Widgets/ProposalView.razor`
- `src/Salon.UI/WorldSession.cs`
- `src/Salon.UI/wwwroot/plane.js`
- `tests/Salon.Core.Tests/ConversationTests.cs`
- `tests/Salon.Core.Tests/DeclinedTests.cs`
- `tests/Salon.Core.Tests/DeskTests.cs`
- `tests/Salon.Core.Tests/FixesAfterCheckTests.cs`
- `tests/Salon.Core.Tests/GivenUpViewTests.cs`
- `tests/Salon.Core.Tests/MergeStandingTests.cs`
- `tests/Salon.Core.Tests/StandingMarkTests.cs`
- `tests/Salon.Engine.Tests/ConversationHostRunTests.cs`
- `tests/Salon.Engine.Tests/DeskRoomTests.cs`
- `tests/Salon.Engine.Tests/DeskTurnRulesTests.cs`
- `tests/Salon.Engine.Tests/StandingChangeTests.cs`
- `tests/Salon.Host.Tests/DeskTests.cs`
- `tests/Salon.UI.Tests/PageTests.cs`
