---
task: 20270101-1429-reviewed
address: SAL-TK-1268
workflow: reviewed
steps: SAL-PL-111g
stopped: reviewed
started: 2027-01-01T03:29:04Z
ended: 2027-01-01T04:05:49Z
branch: sal/tk-1268
base: 634f11278dc390202073e10e4da37d649c08ccb8
tokens: 903405
by-model: claude-opus-5-6=201473, claude-sonnet-5-6=500459
budget: 0
---

# Task 20270101-1429-reviewed

## Task

> Your step's line says what to build. This says where in the code, and what is settled.
>
> ## The tool
>
> Follow `describe_change` through every place it stands; search for `DescribeChange`, `ChangeDescribed` and `describe_change`:
> - `src/Salon.Core/DescribeChange.cs` (name, text, `Refusal`), the event in `src/Salon.Core/Events.cs`, `ChangesDescribed` in `src/Salon.Core/TaskState.cs`.
> - `src/Salon.Core/Rights.cs`, `Held` and `ToolsOf`: who is offered it. Note `planSteps`, which says the task builds steps of a plan.
> - `src/Salon.Engine/StepTools.cs`, the dispatch and `Described`: refusal by `Names.Contains`, then the append.
> - `src/Salon.Tools.Mcp/McpToolServer.cs`, and the section "Saying what you changed" in `src/Salon.Core/PromptBuilder.cs`.
> - `StepExplanation.cs`, `StepSelection.cs` and `AttemptEvidence.cs` in `src/Salon.Core` name it too.
> - Several tests list tool names or events whole (`ServerTests`, `ToolsTests`, `RightsTests`, `OlderTaskTests`, `ContinuedPromptTests` and others). `docs/salon/manual/architecture.md` and `docs/salon/manual/plugins/design.md` list them as well.
>
> Settled:
> - The refusal says why: not an author, or a task of a plan, whose follow-ups are steps of the plan.
> - The title is one line with a length limit; both texts are required and limited. The days are a whole number, zero or more, with an upper bound; left out means due when the work lands.
> - One follow-up for a task. A later call replaces the earlier one, also from a later attempt. Unlike `ChangesDescribed`, it is not lost when a later attempt does not call again: work sent back for a small fix keeps its follow-up.
>
> ## The record at the merge
>
> `docs/salon/follow-ups` is a protected path, so no agent writes the file: salon does, at the merge. Start at `MergeBack` in `src/Salon.Engine/Driver.cs`, with `Squash`, `RecordMergedOfNoPlan`, `HoldNotMerged` and the conflict paths. `src/Salon.Engine/FollowUpRecords.cs` has `Mint` and `Write`; `src/Salon.Core/FollowUpRecord.cs` is the file's form. `PlanLandings.Written` makes a commit with one file on top of another and moves no branch.
>
> Settled:
> - Nothing is put on the task's branch before approval. `MergeBack` holds a merge whose tip is not `State.Head`, and what was reviewed must be what is approved.
> - The record reaches the repository's branch in the same move of that branch as the work, never in a later one. In a squash it is in the one commit. With `"landAs": "merge"`, fast-forward included, the branch must never stand at the work without the record.
> - Mint with the task's id as the claim. The same claim gives the same address, so a held merge tried again makes one record.
> - `Follows` is the task's address. `Commits` is the task's approved head as a full 40-character id. A squash commit cannot name itself; `src/Salon.Engine/LandedWork.cs` finds a task's own commit within its squash through the log. Check that it does so for these records, since the build's reading of whether the work is installed depends on it (`src/Salon.Engine/BuildWork.cs`).
> - Think through each way `MergeBack` ends: cut off after the squash is made and before the merge is recorded; a squash that never reached the branch and is made anew; work with no change of its own; work already merged by hand. The record may be neither lost nor doubled. For the last two there may be no commit to put it in: choose what fits the code and say in your report what you chose.
>
> ## Where it is shown
>
> - Page: `src/Salon.UI/Components/StepDetail.razor`, the human gate's branch, right after `<ApprovalSummaryView>` and before the checks. `src/Salon.Core/TaskView.cs` must carry it. Leave it out of `src/Salon.Core/ApprovalSummary.cs`, which plan gates use too. Show the title, both texts and the days.
> - Command line: I did not find one place that prints a waiting merge gate. `src/Salon.Cli/StatusCommand.cs` has the `gate {step}` text; look also for what `salon` prints when a run stops at the gate. Show it wherever the person is told to decide.
> - `docs/salon/styles/layout.md`, "A task's body", has the bullet on a waiting gate's Step tab to add to.
>
> ## A fault to close here
>
> `FollowUps.cs` in `src/Salon.Core` does `at.AddDays(record.Days)`, and `FollowUpRecord.Read` takes any whole number. A record with a huge number of days throws, and as far as I could read, that can stop the page's whole feed (`FolderTaskFeed`, `RepositoryRecords.Refresh`). Besides the tool's bound, a file written by hand with such a number must not throw: treat it as the code treats a record it cannot read.
>
> ## Tests
>
> - Tool: copy `tests/Salon.Core.Tests/DescribeChangeTests.cs`, and `tests/Salon.Engine.Tests/DescribeChangeRunTests.cs` for a run. Cover refusal to a reviewer and to an author of a plan's task, replacement within and across attempts, and the limits.
> - Merge: copy `tests/Salon.Engine.Tests/MergeBackTests.cs`. Cover squash, `landAs` merge with and without fast-forward, a held merge tried again, a merge cut off before it was recorded, and a declined task, which leaves no record and no file.
> - Merge, fail, mend, complete: `tests/Salon.Engine.Tests/RecordMendTests.cs` has the helpers and nearly the whole path in `A_failed_record_reaches_the_desk_and_a_merged_mend_is_written_into_it_once`. Begin it from a task that used the tool, not from a record written by the test.
> - Page: see `tests/Salon.UI.Tests/ApprovalSummaryUiTests.cs`. The follow-up is on the gate's Step tab, in no other tab and not inside the summary.
> - `salon status` lists a due record and a failed one; add this if no test has it.
> - The huge number of days.
>
> ## Documents
>
> `docs/salon/concepts/SAL-CN-10-gate.md` speaks mostly of a plan's gate, so say plainly that this is a task's merge gate. In `SAL-CN-21-follow-up.md` the section "A record" needs how a task leaves one. `docs/salon/manual/page.md` has "A task's body is in tabs"; in `workflows.md`, look where `describe_change` is explained.
>
> The step's line, as the user approved it: **A task leaves a follow-up.** A tool `leave_follow_up` in `src/Salon.Tools.Mcp/McpToolServer.cs` takes a title, what to try or measure, how to tell good from bad and optionally days until due. The tool is offered to an author step of a task that belongs to no plan, and is refused to every other agent. A later call replaces an earlier one. The task's log keeps the follow-up, and the merge gate on the page and in `salon` shows the follow-up before the person approves. On the page the follow-up stands in the Step tab of the task's gate step, above the check steps and in no other tab, as `docs/salon/styles/layout.md`, "A task's body", asks: each thing is in one tab, and only the head, the toolbar, the facts and what needs the person stand above the tabs. Where that Step tab draws the approval summary of SAL-PL-102f, the follow-up stands below the summary and is no part of the summary. The step adds the follow-up's place to "A task's body". The record of SAL-PL-111e reaches the repository's branch only with the task's merge. A task declined or not merged leaves no record. The author's prompt says that a brief may ask for a follow-up. The step updates `SAL-CN-10-gate.md`, the follow-up concept, `docs/salon/manual/workflows.md`, `docs/salon/manual/commands.md` and `docs/salon/manual/page.md`. Tests copy `tests/Salon.Core.Tests/DescribeChangeTests.cs` for the tool and `tests/Salon.Engine.Tests/MergeBackTests.cs` for the merge. They catch a record left by a task that did not merge and a follow-up that the gate does not show. One test merges a task with a follow-up and then fails, mends and completes the follow-up.
>
> This is step SAL-PL-111g of the plan in docs/salon/plans/SAL-PL-111-follow-ups-and-landed-plans.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-111g` is built and ticked. An author of a task that belongs to no plan can now call `leave_follow_up`. The person sees the follow-up at the merge gate before approving, and salon writes the record with the merge.  - **The tool:** anyone who isn't an author, and authors of a plan's task, are refused with the reason. A later call replaces the earlier one, and an attempt that doesn't call it keeps it. The title is limited to 100 characters, each text to 2,000 and the days to 3,650. - **The merge:** the record reaches the repository's branch in the same move as the work, both for squash and for `landAs: "merge"`. A declined task leaves no record. - **Where it shows:** on the gate's Step tab below the approval summary and above the checks, in `salon status`, and when a run stops at the gate. - **The huge-days fault:** a hand-written record with more than 3,650 days is now treated as unreadable instead of throwing.  **Choices to check** - If the person merged the work by hand, the record goes in a commit of its own on top of the repository's branch. - If the work has no change of its own, the commit holds the record alone. - Getting the record's address may first commit `catalogue.json` on the branch. That commit holds no work. - Plan-writing and docs tasks with no plan are offered the tool too.  **Tests:** the build passes, and the whole test run with the project's filter passes. That filter leaves out the process, slow, live and flaky tiers. I ran a few selected classes without it, and they passed. I looked at the gate on the mock scene at desktop width, and at phone width in dark.  **Not verified:** merging a task with a follow-up on real git. The merge tests use the simulated repository. To try it, approve a task whose brief asks for a follow-up, and check that the commit holds both the work and the record.  **Changed files outside the plan's `Files:` list** - `src/Salon.Eval/PreparedProbe.cs`: it builds the list of tools offered, so it had to pass the new condition. - `src/Salon.Mock/Scenes.cs`: the `approval` scene now leaves a follow-up, so the gate can be looked at. - `docs/salon/manual/architecture.md`: it lists the events that record a tool's use. | 500459 | b763d99a |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: A follow-up merged on real git was not tried   The merge tests I ran use the simulated repository, and I have no tool that runs a real merge. To check: run a task outside a plan whose brief asks for a follow-up, and approve it, once with the default squash and once with `landAs: "merge"`. Expected: with squash, one commit holds both the work and `docs/salon/follow-ups/<address>.md`. With merge, the branch moves once, and already holds the record when it does. `salon followup list` then shows the record. - follow-up: Merge is silent when the catalogue is left uncommitted   `FollowUpToRecord` in `src/Salon.Engine/Driver.cs` mints the record's address but does not read the catalogue's `LeftUncommitted`. Other callers that mint an address tell the person when `catalogue.json` could not be committed. Here the file would stay modified in the checkout with no word said. The record and the work still land correctly. - follow-up: Two readings of the follow-up have no test   1. `src/Salon.Cli/Program.cs` (`Report`) prints the follow-up when a run stops at the gate; I found no test of that text. `salon status` and the page are tested.   2. I found no test that asks for the build line of a record left by a squashed task. By reading, `LandedWork` finds the approved head inside its squash, so the line should be right. | 402946 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `ACF917A978FD6256`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,839 tests passed

## Tool calls

- implement attempt 1: `search_files` 85, `read_file` 82, `build` 11, `look` 10, `test` 7, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 28, `search_files` 21, `build` 1, `look` 10, `test` 1, 2 refused

## Session compressions

- implement attempt 1: 2
- review attempt 1: 1

## Friction

- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- compressed: implement attempt 1: session compressed 2 times; tokens before each: 163142, 167413
- refused: review attempt 1: `read_file` refused 2 times: "This file has 6 part(s). Give part from 1."
- review finding: review attempt 1: passed with findings: "- unverified: A follow-up merged on real git was not tried   The merge tests I ran use the simulated repository, and I have no tool that runs a real merge. To check: run a task outside a plan whose brief asks for a follow-up, and approve it, once with the default squash and once with `landAs: "merge"`. Expected: with squash, one commit holds both the work and `docs/salon/follow-ups/<address>.md`. With merge, the branch moves once, and already holds the record when it does. `salon followup list` then shows the record. - follow-up: Merge is silent when the catalogue is left uncommitted   `FollowUpToRecord` in `src/Salon.Engine/Driver.cs` mints the record's address but does not read the catalogue's `LeftUncommitted`. Other callers that mint an address tell the person when `catalogue.json` could not be committed. Here the file would stay modified in the checkout with no word said. The record and the work still land correctly. - follow-up: Two readings of the follow-up have no test   1. `src/Salon.Cli/Program.cs` (`Report`) prints the follow-up when a run stops at the gate; I found no test of that text. `salon status` and the page are tested.   2. I found no test that asks for the build line of a record left by a squashed task. By reading, `LandedWork` finds the approved head inside its squash, so the line should be right."

## Files reported changed

- `docs/salon/concepts/SAL-CN-10-gate.md`
- `docs/salon/concepts/SAL-CN-21-follow-up.md`
- `docs/salon/manual/architecture.md`
- `docs/salon/manual/commands.md`
- `docs/salon/manual/page.md`
- `docs/salon/manual/workflows.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Cli/FollowUpCommand.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Cli/StatusCommand.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/FollowUpRecord.cs`
- `src/Salon.Core/LeaveFollowUp.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/Rights.cs`
- `src/Salon.Core/StepExplanation.cs`
- `src/Salon.Core/StepSelection.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Core/ToolAccount.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.Eval/PreparedProbe.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `src/Salon.UI/Components/StepDetail.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Core.Tests/LeaveFollowUpTests.cs`
- `tests/Salon.Engine.Tests/DocsWorkflowTests.cs`
- `tests/Salon.Engine.Tests/FollowUpMergeTests.cs`
- `tests/Salon.Engine.Tests/LeaveFollowUpRunTests.cs`
- `tests/Salon.Engine.Tests/PlanWorkflowTests.cs`
- `tests/Salon.Engine.Tests/RecordMendTests.cs`
- `tests/Salon.Engine.Tests/StatusCommandTests.cs`
- `tests/Salon.Engine.Tests/StepToolAccountTests.cs`
- `tests/Salon.Engine.Tests/ToolsTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
- `tests/Salon.UI.Tests/ApprovalSummaryUiTests.cs`
