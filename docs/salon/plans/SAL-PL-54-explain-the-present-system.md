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
| Starting an attempt | `StepStarted`, `RightsGranted` and the provider request in `Driver.cs` | The model requested, the model reported, the build and text marks, the grants and the tools the provider could receive. An attempt can stop before a request goes out. |
| Acting | `Rights.cs`, `StepTools.cs`, the driver's write checks and the task log | Being allowed a tool, being offered it, calling it and having a call refused are different facts. |

Use the [architecture manual](../manual/architecture.md), [workflows](../manual/workflows.md)
and [rights](../manual/server.md#rights). Follow a task under SAL-CN-2, a plan step
under SAL-CN-8 and a gate under SAL-CN-10. The build in use continues the task.
An attempt's build is evidence, never an instruction to launch that build.

## The command

`salon explain <task-id> <step-id> [--attempt <n>]`

With no number, show the latest started attempt of that step. If it has yet to run,
show the saved step and say so. An explicit number selects only that attempt. Name
the task, workflow, step and attempt in the answer. Reject an unknown task, step or
requested attempt with a useful diagnostic and a failing exit status.

Lead with the step's purpose. For a review, name the steps it judges. For a check,
name the checks. For a gate, say who decides and whether the Desk gets a turn.
For an agent, identify the role by the saved library reference or mark where possible
and give its saved instructions on request with `--role`. Keep prompts, task text,
tool arguments and results, environment values and credentials out of the report.

Keep three kinds of answer visibly apart.

- **Recorded.** Give the source of each fact, down to the attempt where it matters.
  A recorded grant can explain a call even when the repository no longer grants it.
- **Under today's rules.** Explain what follows from the saved step and available
  inputs using the same decisions as the driver. Say which inputs come from today's
  repository or build. Never present this as a historical list of tools.
- **Unknown.** Name the missing evidence. For example, a saved role with no source
  path can establish the instructions without establishing which file supplied them.
  No calls in a log does not mean no tools were offered.

For example, a reviewer that called a file tool but made no writes should be
recognisably read-only from its scope. The call is evidence of use. Whether the
reviewer could also have searched the web needs its own evidence. A later change
to the model or tool settings must leave the account of the call intact.

## Steps

- [ ] [[a]] **Read one step and its attempt.** Use the existing task readers in
  Engine. Give Core the saved workflow and records as values. Select the requested
  step and attempt as above. Keep a step that has yet to run distinct from an
  interrupted attempt and from an older log missing optional fields. Test a loop
  with two attempts and an intervening step so records cannot leak between them.
  Use existing read failures for missing or unreadable required records. Do not
  resume, repair, lock for driving or append to the task.
- [ ] [[b]] {after a} **Trace the workflow and role.** Explain the saved step's
  place, inputs, kind, role and model as above. Follow a built-in workflow, a
  repository workflow and a Desk assembly through the real selection paths. Test
  the origins each retains, including a file with the same id as a built-in.
  Change the source after start and check that the explanation still identifies
  the instructions used. Where the record loses the origin, report the gap.
  Distinguish a model reported by a provider from one requested at step start.
- [ ] [[c]] {after b} **Account for writes and grants.** Show how the saved scope,
  named territories, plan territory, protected paths and Specialist delegation
  bear on writing. Reuse the driver's decisions where the inputs survive. Show
  baseline rights separately from extra grants and their restrictions. Relate
  the selected attempt's grants to the saved step. Exercise a writing step under
  a plan, a read-only reviewer and a delegated author whose authority is narrower
  than the task. Compare with changes the driver accepts or refuses. Leave missing
  historical policy explicit.
- [ ] [[d]] {after c} **Explain the tools of an attempt.** Link calls and refusals
  by name to the selected attempt. Show which baseline rule, grant or condition
  accounts for each available tool. Share the decisions behind `Rights.ToolsOf`,
  `StepTools` and the provider hand-off. Keep side effects in Engine. If an input
  such as endpoint availability is lost, give the condition without guessing its
  value. Compare with the tools received at the provider boundary, including a
  provider with no tool transport and a tool available only on a first attempt.
  A call that was refused must never appear as proof of a grant.
- [ ] [[e]] {after d} **Offer explain on the command line.** Wire the read-only
  command through the CLI, including `--role`, help, errors and examples in
  `docs/salon/manual/commands.md`. Read the saved evidence even if current
  configuration cannot be loaded. Test through the in-process command that a
  person can follow a review back to its author and distinguish two attempts
  after a settings change. Check the task files are unchanged and no provider,
  check, server or worktree is started by inspection.
- [ ] [[f]] {after e} **Record what a profile must explain.** Document the sources
  and limits of the report in `docs/salon/manual/architecture.md`. In
  `docs/salon/plugin-design.md` record what the three workflow paths actually
  retained and lost. For each gap say when the choice was made, which inputs a
  future profile comparison needs and which can only be known at an attempt.
  Include one worked comparison with the provider request. Keep proposals for
  new records separate from the manual's account of what exists.
- [ ] [[g]] {after f; gate} **Review the explanation.** The person compares a
  review and a check or gate with their task records, then decides whether to
  land the command and its documentation.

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
