---
task: 20261228-1439-assembled
address: SAL-TK-1083
workflow: assembled
stopped: gate
started: 2026-12-28T03:39:54Z
ended: 2026-12-28T07:52:39Z
branch: sal/tk-1083
base: 2ffbd381d6c0114c2350a80196e71d943a420a27
tokens: 661804
by-model: claude-opus-5-6=155283, claude-sonnet-5-6=351238
budget: 0
---

# Task 20261228-1439-assembled

## Task

> Since SAL-TK-1073, the check step of a task of an approved plan runs every ordinary check of `docs/salon/salon.json`, not only `build` and `test`. The author still has only the tools `build` and `test`. In a repository with a third check, such as one that runs browser tours, the author first learns that its work fails that check when the check step sends the work back, and that happens at most twice before the task escalates.
>
> The code below was read, not run. Line numbers may have moved.
>
> ## What is wanted
>
> One new tool, `run_check`, with one argument `check`, the name of a check. It runs that check's own command from `salon.json` in the author's working directory and answers as `build` and `test` do.
>
> ## Settled
>
> - **Offered to** an author that is offered `build` and `test` today (`Rights.ChecksOffered`), and only where a check step of its workflow names a check that this tool may run. Not to reviewers: they are told the check step's results. Not to authors of documentation. Where there is no such check, the author's tools and prompt stay exactly as now.
> - **It may run** the checks that the check steps of the task's own workflow name, except `build` and `test`, a check marked `landing: true`, a check that is not in the configuration, and salon's own check of the plans (`Plans.CheckName`). Any other name is refused, and the refusal lists the names it takes.
> - **The agent gives a name and never a command.** No selection and no other argument.
> - **Claims and measuring:** the check's own `claims`, else the estimate from its runs, under `CommandKinds.Check(name)`, so that the check step's runs and the author's inform each other. A place kept in the queue is kept for each check by itself.
> - **A check marked `alone`** never runs beside another run of itself, here too, through `CheckTurn`. Take the turn before asking for the claim, as `PlanBranches.cs` (66) does. Wait for the turn no longer than a call waits in the machine's queue; past that, leave the line and answer that another run of the check is under way, that nothing ran, and that the author may call again. The turn is let go however the call ends.
> - **Time:** the tool's time limit is the one `build` and `test` have. A check that takes longer is stopped and answered as they are. The tool's description says that a slow check may not finish in a call and that the check step still runs it.
> - **The answer** has the check's report where `reads` names a reader, else its output, and gives the number of the call. `report` then works on that call as on a `build` or `test` call. What the command wrote is recorded and put back as for the others.
> - **The check step still decides.** The tool changes nothing about it.
>
> ## Where
>
> - `src/Salon.Core/ToolCommands.cs`: `Available` (150), `Plan`, `DeclaredClaims` (432: today anything but `build`, `test` and `look` claims nothing), `Settings` (566: anything but `build` is taken as `test`, so the new tool must not reach it).
> - `src/Salon.Core/Rights.cs`: `ToolsOf` (281, 305) decides what is offered. It does not know the workflow's checks and needs them. Its callers are `StepTools.cs` (232), `ToolAccount.cs` (144) and `src/Salon.Eval/PreparedProbe.cs` (373). `RightsTests` compares whole lists.
> - `src/Salon.Engine/StepTools.cs`: the dispatch (678-915) with the refusal for documentation at 678, `CommandKinds.Tool` at 707, the claim at 709, the kept place at 795 and `RecordedCall` at 886; `ReportOf` (1418), which knows only `build` and `test`; `Report` (1434).
> - `src/Salon.Engine/Driver.cs` (3516): makes the step's tools, and has the workflow and the data folder.
> - `src/Salon.Tools.Mcp/McpToolServer.cs`: `StepToolCalls` declares each tool; copy `Test` (252). The description of `Report` names only build and test.
> - `src/Salon.Core/PromptBuilder.cs`: 147, 332 and `Tools` (718), where each tool is described to the agent. List the checks it takes, each with its command.
> - `src/Salon.Core/ToolAccount.cs` (143-160): which tools a step had, worked out from its records.
> - `src/Salon.Core/TaskView.cs` (886): the report of a tool call on the page. The call's `Select` holds the check's name.
> - `src/Salon.Eval/ProbeTools.cs` (23): the list of tool names.
> - Search `src` for other places that compare a tool's name with `ToolCommands.Build` or `ToolCommands.Test`.
>
> ## Tests
>
> Copy from `ReportToolTests` (its `Repo`, `Printing` and `Run`), `ToolQueueTests`, `RightsTests` and `PlanTaskChecksTests` (its fixture has a third check, `web`), all in `tests/Salon.Engine.Tests`. They are to catch:
>
> - the tool missing for the author of a plan's step where the repository has a third check;
> - the tool offered where the workflow names only `build` and `test`, to a reviewer, or to an author of documentation;
> - a check marked `landing: true`, `build`, `test` or an unknown name that runs;
> - a call that runs another command than the check's, or claims nothing where the check declares claims;
> - a failed check with a reader whose failed test `report` cannot give;
> - a check marked `alone` that runs beside another run of itself, or whose turn is not let go after a stop or a time limit.
>
> ## Documents
>
> - `docs/salon/manual/workflows.md`: "Files and tools" (about 144-150, what an author is offered), "Naming a reader" (about 479) and "Where there is no report" (about 584-623), wherever `build` and `test` are named as all there is.
> - `docs/salon/manual/evals.md` (about 46): the list of tool names.
>
> It is done when the tests above pass and both documents agree with the code. This repository has no third ordinary check, so say in the account that the tool was tried only on the tests' fixtures.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I added the `run_check` tool: an author can now run a third check, such as browser tours, before the check step does. The build passed and the selected tests passed. This repository has no third ordinary check, so **the tool was tried only on the tests' fixtures**.  **What it does** - It is offered to an author that gets `build` and `test`, only where a check step of the workflow names a check it may run. Reviewers and authors of documentation don't get it. - It runs the check's own command, and refuses `build`, `test`, landing checks, salon's plans check and unknown names. - It uses the check's declared claims, or the estimate from its runs, and `report` works on the call. - A check marked `alone` waits for its turn for as long as a call waits in the machine's queue. After that it answers that nothing ran. - The prompt, the MCP server, the task page, the record of which tools a step had, and the evals are updated to match, as are `workflows.md` and `evals.md`.  **Changes beyond the obvious** - **Longer time limit:** where a check takes turns, `Driver.cs` gives the agent's tool calls one more queue wait, so waiting for a turn doesn't eat the command's time. - **One existing test changed:** `report` is now offered in a repository with no `build` or `test` command but with a check `run_check` can run. I updated the test in `ReportToolTests` that expected otherwise, and renamed it. - **Call numbers:** a `run_check` answer gives its call number even without a report, as the task asked. `build` and `test` answers behave as before.  **Not verified** - No real agent has called the tool through the MCP server. - No test covers the longer time limit. - I ran only selected tests, under the project's filter. The whole suite and the process, slow, live and flaky tiers did not run.  I added no package or project references. | 286436 | 03cef6ce |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.Engine.Tests.ToolsTests.A_project_with_no_commands_of…` | 0 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: I added the `run_check` tool, so an author can now run a third check, such as browser tours, before the check step does. The build passes, and all 3805 `Salon.Engine.Tests` in the first tier pass. This repository has no third ordinary check, so **the tool was tried only on the tests' fixtures**.  **What it does** - It is offered to an author that gets `build` and `test`, only where a check step of the workflow names a check it may run. Reviewers and authors of documentation don't get it. - It runs the check's own command. It refuses `build`, `test`, landing checks, salon's plans check, checks not in the configuration and unknown names. - It uses the check's declared claims, or the estimate from its runs, and `report` works on the call. - A check marked `alone` waits for its turn for as long as a call waits in the machine's queue. After that it answers that nothing ran. - The prompt, the MCP server, the task page, the record of which tools a step had and the evals are updated to match, as are `workflows.md` and `evals.md`.  **Why the last check failed, and the fix** `ToolsTests.A_project_with_no_commands_offers_no_tools…` set up a project whose only check was `lint`. `run_check` can run that check, so the project was rightly offered `run_check` and `report`. The test's workflow now names only salon's plans check, so it still tests a project with nothing to run. I also added a sentence to `workflows.md` saying that a repository with no `build` or `test` command is still offered the tool for another check.  **Other changes to know about** - **Longer time limit:** where a check takes turns, `Driver.cs` gives the agent's tool calls one more queue wait, so waiting for a turn doesn't eat into the command's time. - **A second existing test changed:** a test in `ReportToolTests` expected no `report` in a repository whose only check was `lint`. I updated and renamed it for the same reason as above. - **Call numbers:** a `run_check` answer gives its call number even without a report, as the task asked. `build` and `test` answers behave as before.  **Not verified** - No real agent has called the tool through the MCP server. - No test covers the longer time limit. - In this attempt I ran only the engine tests. The other test projects passed in the last check, and I have changed no source code since. The process, slow, live and flaky tiers did not run.  I added no package or project references. | 64802 | 1345a17f |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: architecture.md and SAL-CN-6 leave out run_check   The task named only workflows.md and evals.md, and both now agree with the code. Other passages still list the tools that run a command as if run_check were not one. docs/salon/manual/architecture.md line 116 ("Before a `build`, `test` or `look` call runs its command"), lines 126-127 (which files are put back when an attempt ends) and line 264 (the timeline's row on files a call left) should each add `run_check`. Lines 155-160 there, on checks marked `alone`, should say that an author's run_check call takes the same turn, but gives up after five minutes. docs/salon/concepts/SAL-CN-6-claim.md, in the first sentence of its Rules ("A build, test or look an agent calls, and each check"), should say that a run_check call claims as the check it names and shares that check's measured runs. - follow-up: No test holds the longer time limit or the shared runs   Two behaviours were read and found right, but no new test would fail if they were lost. (1) src/Salon.Engine/Driver.cs, about line 3687, adds a second ResourceQueue.CallWait to the request's ToolTimeout where run_check is offered and a check it may run is marked `alone`. Without it the provider could end a call that waited for both its turn and the queue before the command had its full time. With_a_queue_the_harness_waits_on_a_call_for_the_tools_time_and_the_calls_wait in PromptAndScratchTests is the test to extend. (2) StepTools records and estimates a run_check run under CommandKinds.Check(name), so that the check step's runs and the author's inform each other. The new claim test covers only a check that declares its claims. - follow-up: ToolAccount says a reviewer has project commands   src/Salon.Core/ToolAccount.cs line 113 works out ToolCondition.ProjectCommands with runnable.Count > 0 for every kind of step, while Rights.ToolsOf counts the runnable checks for an author only. In a repository with no build, test or look command and one other check, a reviewer's account therefore says that the condition holds, though the reviewer is offered no such tool. The list of eligible tools is right. Adding step.Kind == StepKind.Author there would mend it. The condition also now depends on the workflow, but its inputs still name only the configuration. - unverified: run_check not tried by a real agent or on a real check   The declaration in McpToolServer.cs was read, not called: no test calls run_check through the MCP server, and this repository has no third ordinary check. To try it, take a repository whose salon.json has a third check with `reads` and `alone: true`, and start a task of an approved plan there under the workflow `reviewed`. Expect the author's prompt to list the check with its command, a run_check call to answer `run_check <name> exited with code …` with the number of the call, and `report` to work on that call. Expect the reviewer's tools to lack run_check. | 310566 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.Engine.Tests.ToolsTests.A_project_with_no_commands_of…`. It was run twice: Salon.Engine.Tests.ToolsTests.A_project_with_no_commands_offers_no_tools_and_the_prompt_says_so alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 12,477 tests passed

## Tool calls

- implement attempt 1: `read_file` 40, `search_files` 24, `build` 4, `test` 5
- implement attempt 2: `read_file` 6, `search_files` 4, `build` 1, `test` 2
- review attempt 1: `read_file` 24, `search_files` 20, `test` 1, 1 refused

## Session compressions

- implement attempt 1: 1

## Loops

- check back to implement, iteration 1

## Friction

- waited: 1 h 47 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused once: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- follow-up: architecture.md and SAL-CN-6 leave out run_check   The task named only workflows.md and evals.md, and both now agree with the code. Other passages still list the tools that run a command as if run_check were not one. docs/salon/manual/architecture.md line 116 ("Before a `build`, `test` or `look` call runs its command"), lines 126-127 (which files are put back when an attempt ends) and line 264 (the timeline's row on files a call left) should each add `run_check`. Lines 155-160 there, on checks marked `alone`, should say that an author's run_check call takes the same turn, but gives up after five minutes. docs/salon/concepts/SAL-CN-6-claim.md, in the first sentence of its Rules ("A build, test or look an agent calls, and each check"), should say that a run_check call claims as the check it names and shares that check's measured runs. - follow-up: No test holds the longer time limit or the shared runs   Two behaviours were read and found right, but no new test would fail if they were lost. (1) src/Salon.Engine/Driver.cs, about line 3687, adds a second ResourceQueue.CallWait to the request's ToolTimeout where run_check is offered and a check it may run is marked `alone`. Without it the provider could end a call that waited for both its turn and the queue before the command had its full time. With_a_queue_the_harness_waits_on_a_call_for_the_tools_time_and_the_calls_wait in PromptAndScratchTests is the test to extend. (2) StepTools records and estimates a run_check run under CommandKinds.Check(name), so that the check step's runs and the author's inform each other. The new claim test covers only a check that declares its claims. - follow-up: ToolAccount says a reviewer has project commands   src/Salon.Core/ToolAccount.cs line 113 works out ToolCondition.ProjectCommands with runnable.Count > 0 for every kind of step, while Rights.ToolsOf counts the runnable checks for an author only. In a repository with no build, test or look command and one other check, a reviewer's account therefore says that the condition holds, though the reviewer is offered no such tool. The list of eligible tools is right. Adding step.Kind == StepKind.Author there would mend it. The condition also now depends on the workflow, but its inputs still name only the configuration. - unverified: run_check not tried by a real agent or on a real check   The declaration in McpToolServer.cs was read, not called: no test calls run_check through the MCP server, and this repository has no third ordinary check. To try it, take a repository whose salon.json has a third check with `reads` and `alone: true`, and start a task of an approved plan there under the workflow `reviewed`. Expect the author's prompt to list the check with its command, a run_check call to answer `run_check <name> exited with code …` with the number of the call, and `report` to work on that call. Expect the reviewer's tools to lack run_check."

Said by agents, in their own words:

- implement attempt 1:
  > The machine's queue was slow to grant build and test: about 11 minutes before the first build ran, and over 15 minutes before a one-minute test selection ran, each wait taking several calls of 5 minutes. A call that waits until its turn comes, or a smaller claim for a narrow test selection, would have spared it.

## Files reported changed

- `docs/salon/manual/evals.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/Rights.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Core/ToolAccount.cs`
- `src/Salon.Core/ToolCommands.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.Eval/PreparedProbe.cs`
- `src/Salon.Eval/ProbeTools.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Engine.Tests/ReportToolTests.cs`
- `tests/Salon.Engine.Tests/RunCheckToolTests.cs`
- `tests/Salon.Engine.Tests/ToolsTests.cs`
