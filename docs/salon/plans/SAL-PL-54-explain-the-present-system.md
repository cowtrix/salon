# Explain how salon chose a step

Display title: Explain a step

Territory: src/Salon.Core/**, src/Salon.Engine/**, src/Salon.Cli/**, tests/Salon.Core.Tests/**, tests/Salon.Engine.Tests/**, docs/salon/manual/commands.md, docs/salon/manual/architecture.md, docs/salon/plugin-design.md

## Goal

First plan of [Composing salon with plugins](../plugin-design.md). A person looking at
a task can ask why a step was there, what the agent was asked to do, where it could
write and how it came by a tool. The answer should still be useful after another build
has taken over or the repository has changed its workflows.

Give the next plan a way to compare a proposed profile with what salon actually does.
Start from ordinary tasks in an unchanged repository. Leave selection, validation,
execution and the files a task writes alone. No manifests, profile settings, new events,
page or Desk tools in this plan.

## What we can know today

| When | Where to look | What the explanation must distinguish |
|---|---|---|
| Choosing a workflow | `Templates.Resolve` in `Salon.Engine/Setup.cs`, the CLI's `LoadWorkflow`, the Desk's proposals and `Assembly.Build` | A built-in name, a repository file and a workflow assembled for one task can lead to similar steps. A matching name today proves little about the past. |
| Starting a task | `Driver.StartAsync`, `Workflow.cs`, the saved `workflow.json`, `task.json` and start event | The chosen step and its role, library entry where retained, model choice, declared scope, extra rights and the task's plan or Specialist. |
| Starting an attempt | `StepStarted`, `RightsGranted` and the provider request in `Driver.cs` | The log can identify the requested model, build, text marks and extra grants. Only a test observing the request sees the final offer. A start alone cannot prove a request went out. |
| Acting | `Rights.cs`, `StepTools.cs`, the driver's write checks and the task log | Being allowed a tool, being offered it, calling it and having a call refused are different facts. |

Use the [architecture manual](../manual/architecture.md), [workflows](../manual/workflows.md)
and [rights](../manual/server.md#rights). Follow a task under SAL-CN-2, a plan step
under SAL-CN-8 and a gate under SAL-CN-10. The build in use continues the task.
An attempt's build is evidence, never an instruction to launch that build.

## The command

`salon explain <task-id> <step-id> [--attempt <n>] [--role]`

Accept a task id or its task address through the usual lookup. Name the task,
workflow and step. Fail with a diagnostic naming an unknown selector. Once the
folder is known, require a readable `workflow.json` and a readable `events.jsonl`
with a task start. A missing `task.json` leaves its metadata unknown when looking up by id.
Reject an unreadable record that is present. Name the task and offending file,
return failure and leave the folder alone. Missing optional fields in older
records are gaps in evidence. A broken current configuration must not prevent
reading the saved facts.

With no number, select the last `StepStarted` for this step in log order and use
its attempt number. With no start, show the saved step as unstarted. An explicit
number must be positive and have a matching start. Gates have no numbered attempts.
Show their recorded openings and decisions in order and reject `--attempt` for them.

An interrupted step can start again under the same number (`Planner.cs`). Show
every start of the selected step and number in order, separated by log sequence.
For each, take matching events up to the next start of that step or the end of
the log. Link call outcomes by call id. Keep grants, builds and calls with their
own start. Mark a start with no finish as unfinished, even if a later start
succeeded. Without evidence of a provider request, leave delivery unknown.

Lead with the step's purpose. For a review, name the steps it judges. For a check,
name the checks. For a gate, say who decides and whether the Desk gets a turn.
For an agent, identify the role by the saved library reference or mark where possible
and give only the saved step's role text on request with `--role`. If absent,
say it is unavailable. Never reconstruct it from a current file or prompt.
Omit task text, prompts, call arguments, raw refusals, results, environment values
and credentials. Describe restrictions by their safe, structured fields.

Keep three kinds of answer visibly apart.

- **Recorded.** Give the source of each fact, down to the attempt where it matters.
  A recorded grant can explain a call even when the repository no longer grants it.
- **Under today's rules.** Explain what follows from the saved step and available
  inputs using the same decisions as the driver. Say which inputs come from today's
  repository or build. Never present this as a historical list of tools.
- **Unknown.** Name the missing evidence. For example, a saved role with no source
  path can establish the instructions without establishing which file supplied them.
  No calls in a log does not mean no tools were offered.

| Question | Recorded where present | Under today's rules | Unknown without further evidence |
|---|---|---|---|
| Where did the step come from? | Saved workflow id, assembly flag, library reference, role and marks | How a name or path resolves today | Original file or built-in source from an id alone |
| Where could it write? | Declared scope, named territories, plan territory, Specialist identity and extra grants | Apply current protection and delegation to those facts | Former protected paths, Specialist authority and missing grants |
| What tools did it have? | Calls and refusals by name, separately from grants | Explain conditional eligibility from the available inputs | Historical offer, endpoint and provider capabilities |

For example, a reviewer is read-only because of its empty write scope. A file
tool call establishes use. A refusal establishes a refused request. Neither
establishes the full offer. Changing today's settings cannot change either event.

## Steps

- [x] [[a]] {by SAL-TK-589} **Read one step and its attempt.** Use the existing task readers in
  Engine. Give Core the saved workflow and records as values. Select the requested
  step and attempt as above. Keep a step that has yet to run distinct from an
  interrupted attempt and from an older log missing optional fields. Test a loop
  with two attempts and an intervening step so records cannot leak between them.
  Also test two starts under one number, the first cut off before the provider
  request, and a gate. Exercise missing and unreadable files separately.
  Use existing read diagnostics where applicable. Do not
  resume, repair, lock for driving or append to the task.
- [x] [[b]] {after a; by SAL-TK-590} **Trace the workflow and role.** Explain the saved step's
  place, inputs, kind, role and model as above. Follow a built-in workflow, a
  repository workflow and a Desk assembly through the real selection paths. Test
  the origins each retains. Pass a built-in name and then an explicit path to
  a different workflow with that same id. The name selects the built-in and the
  path selects the file. Neither saved id alone proves its source.
  Change the source after start and check that the explanation still identifies
  the instructions used. Where the record loses the origin, report the gap.
  Distinguish a model reported by a provider from one requested at step start.
- [x] [[c]] {after b; by SAL-TK-592} **Account for writes and grants.** Show how the saved scope,
  named territories, plan territory, protected paths and Specialist delegation
  bear on writing. Reuse the driver's decisions where the inputs survive. Show
  baseline rights separately from extra grants and their restrictions. Relate
  the selected attempt's grants to the saved step. Exercise a writing step under
  a plan, a read-only reviewer and a delegated author whose authority is narrower
  than the task. Compare with changes the driver accepts or refuses. Leave missing
  historical policy explicit. Change and then remove the Specialist and its
  settings. The saved facts must survive both changes without implying that a
  missing current delegation was missing at the time.
- [x] [[d]] {after c; by SAL-TK-597} **Explain the tools of an attempt.** Link calls and refusals
  to the selected start by step, number and sequence. Report the historical
  offer as unknown. Explain eligibility today using the rules behind `Rights.ToolsOf`,
  `StepTools` and the provider hand-off. Account for naming, checks, questions,
  plan steps, drafting, cited logs, file tools, configuration and transport.
  Where an input is missing, name the condition and leave its outcome unknown.
  Keep side effects in Engine. Only in tests, supply the known inputs and compare
  the resulting offer with what reaches the provider. Include a provider with no
  tool transport and a tool available only on a first attempt.
  A call that was refused must never appear as proof of a grant.
- [x] [[e]] {after d; by SAL-TK-599} **Offer explain on the command line.** Wire the read-only
  command through the CLI, including `--role`, help, errors and examples in
  `docs/salon/manual/commands.md`. Read the saved evidence even if current
  configuration cannot be loaded. Test through the in-process command that a
  person can follow a review back to its author and distinguish two attempts
  after a settings change. Cover address lookup, a missing role and a broken
  configuration. Check the task files are unchanged and no provider,
  check, server or worktree is started by inspection.
- [x] [[f]] {after e; by SAL-TK-602} **Record what a profile must explain.** Document the sources
  and limits of the report in `docs/salon/manual/architecture.md`. In
  `docs/salon/plugin-design.md` record what the three workflow paths actually
  retained and lost. For each gap say when the choice was made, which inputs a
  future profile comparison needs and which can only be known at an attempt.
  Include one worked comparison from the provider boundary test. Keep proposals for
  new records separate from the manual's account of what exists.
- [x] [[h]] {after f; by SAL-TK-606} **Test and correct explain's output.** Add the in-process tests the review of e found missing. Cover `StepExplanation.UsedBy`, showing naming, describe_change, reports, friction, questions and cannot_do as recorded uses. Cover the rule in `StepSelection.Select` that gives `TaskNamed` to the first agent step's first attempt. Run `salon explain` on a Desk-assembled workflow and check the assembled-source line. Run it on drafting and plan-document tasks and check the notes that the refused-files list is partial. In `ExplainCommand.Today`, the heading for a step with no start says the tools are for a start made now, but they are judged with the attempt number missing. Make the heading say that, and test it. In the provider boundary test, assert the captured tool names that the worked comparison in `docs/salon/plugin-design.md` lists, and correct the document if they differ. Change other code only where a test shows it wrong.
- [ ] [[g]] {after h; gate} **Review the explanation.** The person compares a review and a check or gate with their task records, then decides whether to land the command and its documentation.

## Verification

Use the first tier, the simulated repository and a provider that captures the
request from the real driver. Put the comparison at the boundary where the
behaviour is visible. Deriving the expected tools from the same helper as the
report would miss a tool dropped on the way to the provider. Exercise old records
without marks or grants and a task continued by a different build. No live agent,
real git or new process test is needed.

Before calling the plan done, run the command on an existing local task with
records, then on a check or gate. Verify the claims against the saved evidence.
Keep private task contents out of the worked example. A person should be able to
answer which claims would survive a change of configuration and which would not.

## Stretch

If a later consumer needs a machine-readable report, agree its versioned format
with that consumer. The profile preview can first compare the Core values directly.
