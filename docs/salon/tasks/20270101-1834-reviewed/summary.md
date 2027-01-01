---
task: 20270101-1834-reviewed
address: SAL-TK-1282
workflow: reviewed
steps: SAL-PL-111k
stopped: reviewed
started: 2027-01-01T07:34:13Z
ended: 2027-01-01T07:53:18Z
branch: sal/tk-1282
base: 6c955324934285d05db0df81b1e19b77a64f51a6
tokens: 621594
by-model: claude-opus-5-6=131691, claude-sonnet-5-6=358212
budget: 0
---

# Task 20270101-1834-reviewed

## Task

> The files and members below are where to start, not a limit. They were read on the plan's branch; nothing was built or run.
>
> ## How it works now
>
> - `src/Salon.Engine/SpecialistRoom.cs`: `CallAsync` matches `SpecialistAgent.ProposePlan` with five positional strings and calls `ProposePlan(name, description, why, workflow, budget)`. That method refuses every workflow but `plan`, always adds the line with `SpecialistAgent.WithLine`, and records a `TaskProposed` without `Writes`. The list in the "not how this tool is called" answer names the tool too.
> - `src/Salon.Engine/DeskRoom.cs`: `Propose` is the Desk's method. Its positional order differs: name, description, workflow, budget, why, writes, then steps, builds, rewrites, models, reshapes, after, rights, mends. The optional ones are sent only as far as the last one given, so the count varies (6 to 14 from the tool server). `BindNamed`, `ReadNamed(root, name)` and `MintProposalAddress` are already shared with the Specialist's room. `CheckWrites` is private to the Desk's tools.
> - `src/Salon.Tools.Mcp/McpToolServer.cs`: `ProposePlan` and `ProposeTask`. One MCP tool serves both rooms by its caller, as `Choose` does.
>
> ## What to settle the same way
>
> - **One tool, the Desk's argument order.** The Specialist's room takes `Desk.ProposeTask` in the order `ProposeTask` sends. Remove `propose_plan` and its constant from the tools, `SpecialistAgent.Tools` and the `proposeTool` value in `SpecialistAgent.Standing`. The tool's descriptions must say what a Specialist may give.
> - **Arguments a Specialist may not give.** Steps, builds and rewrites are refused, each with a reason. The step gives a Specialist no `stepModels`, `reshapes`, `after`, `rights` or `mends` either: refuse them with a reason, and never drop one silently. A refusal records no proposal and spends no address.
> - **Budget.** It is optional for a Specialist. The shared tool's schema now requires `budget`, with 0 for the repository's own. Let it be left out, meaning 0, and keep it an integer. `ServerTests.The_desks_tools_are_listed_with_their_parameters` (`tests/Salon.Tools.Mcp.Tests/ServerTests.cs`) asserts the required list and changes with it. The Desk's own behaviour does not otherwise change.
> - **Which workflows.** The Desk's list is `TaskLauncher.Workflows` (`src/Salon.Cli/TaskLauncher.cs`): the built-in names and the `*.json` files of the workflow folder. The Specialist's room is not given that list today (`Program.cs` and `MachineCommands.cs` make the room). Use the same list, not the grant's, and have a refusal name the workflows there are, as the Desk's does.
> - **The list of paths.** Share `CheckWrites`; do not copy it. It holds for `plan` proposals too, and for one that names no workflow: check it against the `plan` workflow. Keep `check.Entries` in `TaskProposed.Writes`, return `check.Notes` in the answer, and record a `ProposalRefused` in the Specialist's conversation where the Desk's method records one in its own.
> - **Rights shown.** `DeskRoom.Propose` keeps the named workflow as read where the configuration could not be read and a step has rights, so the person still sees them. `SpecialistRoom.ProposePlan` records `Named` only where there is a configuration. Any workflow can now carry rights, so do as the Desk does.
>
> ## The plan's line is added in three places
>
> Each must now add it only where the proposal's workflow is `plan`:
>
> 1. recording, in `SpecialistRoom.ProposePlan`;
> 2. approval, in `ProposalAnswers.DecideAsync` (`src/Salon.Engine/ForkAnswers.cs`), which adds it back after the person's edit;
> 3. `StartHeldAsync` in `src/Salon.Cli/MachineCommands.cs`, which starts an approved proposal that waited on a fork, and adds it for every Specialist.
>
> An ordinary task must get its brief without the line on all three paths, edited by the person or not.
>
> ## Approval
>
> `AnswerSpecialistAsync` in `src/Salon.Cli/MachineCommands.cs` already starts `asked.Workflow`, after `launcher.AsShown(asked.Workflow, asked.Named, added: null)` has refused rights that the person was not shown. It dispatches as `Specialist <name>`, with no grant. Keep that, and check that it and `StartHeldAsync` hold for a workflow other than `plan`. `DecideAsync` already tells the Specialist of an approval, a change, a decline and the started task's address.
>
> On the page, `DeskFeed.Widget` (`src/Salon.Host/DeskFeed.cs`) passes the workflow and the bound steps to `src/Salon.UI/World/Widgets/ProposalView.razor`, which draws the workflow and its rights for any proposer. By reading, it needs no change for a Specialist. Confirm that with a test before you change it.
>
> ## Texts and documents
>
> - `src/Salon.Core/Texts/specialist.md`, "Shared plans": it says "You propose no workflow but `plan`" and that salon adds the line to the brief. Say what may be proposed, that `writes` is given, that the line goes only on a `plan` proposal, and how this differs from `start_task`. "Waiting" also uses `{{proposeTool}}`. Do not add a rule here on when small work should be a task and not a plan: a later step does that.
> - `docs/salon/manual/server.md`: the bullet on `writes` that ends "a Specialist's `propose_plan` gives no list"; the list of a Specialist's tools; "A Specialist proposes a plan", whose heading is linked by its anchor `#a-specialist-proposes-a-plan`, so change the links if you change the heading; "A Specialist asks for a change".
> - `docs/salon/styles/layout.md`, "Where each thing is read and answered": the line "a Specialist's questions and forks, in the Specialist's".
> - Search `src`, `tests` and these documents for `propose_plan` and `ProposePlan` when done. None should be left, except where a test reads an old record.
>
> ## Tests
>
> - `tests/Salon.Engine.Tests/SpecialistProposalTests.cs`: use its helpers `Room()`, `Propose(...)`, `ProposeWith(config)` and `Started(...)`. The Specialist there is granted only the `docs` workflow, so a proposal of another workflow also shows that the grant does not bound the tool. Remove `A_proposal_of_another_workflow_is_refused_and_recorded_nowhere`.
> - `tests/Salon.Engine.Tests/DeskProposalWritesTests.cs`: copy for the list, as `A_refused_proposal_spends_no_address_and_is_recorded_and_an_accepted_one_keeps_its_list` and `A_proposal_recorded_without_a_list_still_reads`.
> - `tests/Salon.Host.Tests/ProposalApprovalRightsTests.cs`: copy for approval through the page's path, as `Approval_is_refused_where_the_workflow_carries_rights_the_proposal_did_not_show`. `tests/Salon.Host.Tests/SpecialistAnswerTests.cs` has the Specialist's side, with proposals recorded without `Named` or `Writes`.
> - `tests/Salon.Engine.Tests/SpecialistDispatchTests.cs`, `A_delegated_task_waits_for_a_person_and_the_specialist_has_no_tool_that_decides_it`: it lists `propose_task` among tools a Specialist lacks. Take it out of that list and keep the rest.
> - `PlanRequestTests.cs` and `RecommendationToolTests.cs` in `tests/Salon.Engine.Tests`, and the tool list in `ServerTests.cs`, use the old tool.
>
> It is done when tests show that:
>
> - an approved ordinary task starts in the workflow shown, without the plan's line, both at once and after waiting on a fork;
> - approval is refused where the workflow's rights are no longer those shown;
> - a `plan` proposal, named or by default, still carries the line, also after the person's edit;
> - each refused argument and a bad list of paths record no proposal;
> - a proposal recorded without `Writes` can still be approved and declined.
>
> In your account, say what a Specialist can now propose, what is refused to it, and what the person sees and approves. The person judges the step from that account.
>
> The step's line, as the user approved it: **A Specialist proposes any task.** The Desk's tool `propose_task` replaces `propose_plan` for a Specialist (`src/Salon.Core/SpecialistAgent.cs`, `SpecialistRoom.ProposePlan` in `src/Salon.Engine/SpecialistRoom.cs`, `src/Salon.Tools.Mcp/McpToolServer.cs`). The tool takes from a Specialist a name, a brief, a line of why, optionally a budget, the name of any workflow that a Desk may propose, bound by `DeskRoom.BindNamed`, and the list of paths the task must write. Salon checks the list as `DeskRoom.CheckWrites` checks a Desk's, and keeps the list with the proposal. A proposal that names no workflow is a `plan` proposal, as now. Assembled steps, a plan's steps and the rewrite of a plan are refused to a Specialist. The grant does not bound the tool, and `start_task` stays bound by the grant. A task that starts from the proposal is dispatched by the Specialist and is not the Specialist's own task, as a proposed planning task is now. The person sees the proposal as a pending item in the Specialist's conversation in the command bar, with its workflow and any rights as on a Desk's proposal, and approval starts that task. The column draws no proposal. The step changes the line of `docs/salon/styles/layout.md`, "Where each thing is read and answered", that gives a Specialist's conversation only its questions and forks, so that the line names its proposals too. The line that makes a plan the Specialist's is added only to a `plan` proposal. The Specialist is told whether the person approved, changed or declined, and the address of a task that started. A proposal recorded before this step still reads and can still be answered. The step updates `specialist.md` and the refusals that name `propose_plan` (`src/Salon.Core/PlanRequests.cs`, `src/Salon.Engine/PlanRequests.cs`). In `docs/salon/manual/server.md` the step updates "A Specialist proposes a plan" and every other place that names `propose_plan`: the sentence that a Specialist's proposal gives no list of paths, the list of a Specialist's tools, and "A Specialist asks for a change". Tests copy `tests/Salon.Engine.Tests/SpecialistProposalTests.cs`, such as `An_approved_proposal_starts_the_plan_task_with_the_line_and_the_specialist_is_told`. The test there that a proposal of another workflow is refused goes with the refusal. The new tests catch an approved ordinary task that does not start, or starts in another workflow or with rights the person did not see.
>
> This is step SAL-PL-111k of the plan in docs/salon/plans/SAL-PL-111-follow-ups-and-landed-plans.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A Specialist can now propose any task, and I've ticked `SAL-PL-111k` as built. The build passes, as does every test class I ran, including the one in the `process` tier.  **What a Specialist can propose** - `propose_task` replaces `propose_plan`. The Specialist gives a name, brief, reason and the paths the task must write; a workflow and budget are optional. - It can name any workflow of the repository, whether or not its grant includes it. The grant still bounds `start_task`. - With no workflow it is a `plan` proposal, as before. Only `plan` briefs get the `Specialist:` line, including after you edit them.  **What is refused** - **Desk-only arguments:** `steps`, `loops`, `builds`, `rewrites`, `stepModels`, `reshapes`, `after`, `rights` and `mends`. Each is refused by name with a reason. - **Bad input:** a workflow the repository doesn't have, or a path list that fails the same check as the Desk's. - A refusal records no proposal and uses up no address.  **What you see and approve** - The proposal waits in the Specialist's conversation in the command bar, showing its workflow and any rights that workflow grants. The column doesn't draw it. - Approving starts the task in that workflow, dispatched as `Specialist <name>`; it isn't one of the Specialist's own tasks. - Approval is refused if the workflow's rights have changed since you saw them. - A proposal held by a fork waits, then starts the same way. - The Specialist is told whether you approved, changed or declined it, and the task's address if one started. - Proposals recorded before this change still read and can be answered.  **Not verified** - No real agent made the call, and I took no picture of the command bar. A test of the feed covers what the proposal shows. - The test that an approved ordinary task actually starts is in the `process` tier, which the check step skips. It passed when I ran it.  **Outside the plan's file list:** I changed `src/Salon.Cli/Program.cs`, so the Specialist is given the repository's workflows, and `src/Salon.Cli/MachineCommands.cs`, where a held proposal is started. | 358212 | 504ea2da |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: No real Specialist has called propose_task   No model has read the new passage of src/Salon.Core/Texts/specialist.md or the widened description of propose_task in src/Salon.Tools.Mcp/McpToolServer.cs. The tests call the room directly and read the tool's schema. To see it live, ask an active Specialist in the command bar to propose a small fix in the `direct` workflow. Expect one pending proposal in its conversation that shows `direct`, a brief without the `Specialist:` line, and on approval a task dispatched as `Specialist <name>` that `own_tasks` does not list. - follow-up: Rights kept without a configuration have no test here   SpecialistRoom.ProposeTask keeps the named workflow as read where the configuration could not be read and a step has rights, as DeskRoom.Propose does. By reading, the branch is right. No test of a Specialist's proposal reaches it: SpecialistProposalApprovalTests gives a configuration, and the proposals in SpecialistProposalTests made without one name workflows with no rights. If the branch were lost, the person would not be shown the rights, and approval would be refused as changed since shown. One test in SpecialistProposalTests would hold it: propose a repository workflow file that carries a right, with config null, and expect Named to carry that right. | 263382 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `ACF917A978FD6256`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 14,081 tests passed

## Tool calls

- implement attempt 1: `read_file` 45, `search_files` 68, `build` 2, `test` 4, `plan_step` 1
- review attempt 1: `read_file` 11, `search_files` 20, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- review finding: review attempt 1: passed with findings: "- unverified: No real Specialist has called propose_task   No model has read the new passage of src/Salon.Core/Texts/specialist.md or the widened description of propose_task in src/Salon.Tools.Mcp/McpToolServer.cs. The tests call the room directly and read the tool's schema. To see it live, ask an active Specialist in the command bar to propose a small fix in the `direct` workflow. Expect one pending proposal in its conversation that shows `direct`, a brief without the `Specialist:` line, and on approval a task dispatched as `Specialist <name>` that `own_tasks` does not list. - follow-up: Rights kept without a configuration have no test here   SpecialistRoom.ProposeTask keeps the named workflow as read where the configuration could not be read and a step has rights, as DeskRoom.Propose does. By reading, the branch is right. No test of a Specialist's proposal reaches it: SpecialistProposalApprovalTests gives a configuration, and the proposals in SpecialistProposalTests made without one name workflows with no rights. If the branch were lost, the person would not be shown the rights, and approval would be refused as changed since shown. One test in SpecialistProposalTests would hold it: propose a repository workflow file that carries a right, with config null, and expect Named to carry that right."

## Files reported changed

- `docs/salon/manual/server.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Cli/MachineCommands.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/PlanRequests.cs`
- `src/Salon.Core/SpecialistAgent.cs`
- `src/Salon.Core/Texts/specialist.md`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/ForkAnswers.cs`
- `src/Salon.Engine/PlanRequests.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Engine.Tests/PlanRequestTests.cs`
- `tests/Salon.Engine.Tests/RecommendationToolTests.cs`
- `tests/Salon.Engine.Tests/SpecialistDispatchTests.cs`
- `tests/Salon.Engine.Tests/SpecialistProposalTests.cs`
- `tests/Salon.Engine.Tests/TestEngine.cs`
- `tests/Salon.Host.Tests/SpecialistFeedTests.cs`
- `tests/Salon.Host.Tests/SpecialistProposalApprovalTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
