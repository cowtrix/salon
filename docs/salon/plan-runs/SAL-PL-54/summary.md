---
plan: SAL-PL-54
outcome: finished
approved: 2026-12-18T15:22:20Z
ended: 2026-12-19T04:14:36Z
branch: sal/pl-54
into: main
base: bc136e36996e6ef6fb5b40cd7b02df8500db9bc5
tokens: 3103992
budget: 6940521
---

# Plan SAL-PL-54

Finished: its last gate, g, landed in main.

## Steps

- **a** **Read one step and its attempt.** Use the existing task readers in Engine. Give Core the saved workflow and records as values. Select the requested step and attempt as above. Keep a step that has yet to run distinct from an interrupted attempt and from an older log missing optional fields. Test a loop with two attempts and an intervening step so records cannot leak between them. Also test two starts under one number, the first cut off before the provider request, and a gate. Exercise missing and unreadable files separately. Use existing read diagnostics where applicable. Do not resume, repair, lock for driving or append to the task.
  Size: unmarked. SAL-TK-589 (239,966 weighted tokens): merged.
- **b** **Trace the workflow and role.** Explain the saved step's place, inputs, kind, role and model as above. Follow a built-in workflow, a repository workflow and a Desk assembly through the real selection paths. Test the origins each retains. Pass a built-in name and then an explicit path to a different workflow with that same id. The name selects the built-in and the path selects the file. Neither saved id alone proves its source. Change the source after start and check that the explanation still identifies the instructions used. Where the record loses the origin, report the gap. Distinguish a model reported by a provider from one requested at step start.
  Size: unmarked. SAL-TK-590 (235,510 weighted tokens): merged.
- **c** **Account for writes and grants.** Show how the saved scope, named territories, plan territory, protected paths and Specialist delegation bear on writing. Reuse the driver's decisions where the inputs survive. Show baseline rights separately from extra grants and their restrictions. Relate the selected attempt's grants to the saved step. Exercise a writing step under a plan, a read-only reviewer and a delegated author whose authority is narrower than the task. Compare with changes the driver accepts or refuses. Leave missing historical policy explicit. Change and then remove the Specialist and its settings. The saved facts must survive both changes without implying that a missing current delegation was missing at the time.
  Size: unmarked. SAL-TK-592 (268,430 weighted tokens): merged.
- **d** **Explain the tools of an attempt.** Link calls and refusals to the selected start by step, number and sequence. Report the historical offer as unknown. Explain eligibility today using the rules behind `Rights.ToolsOf`, `StepTools` and the provider hand-off. Account for naming, checks, questions, plan steps, drafting, cited logs, file tools, configuration and transport. Where an input is missing, name the condition and leave its outcome unknown. Keep side effects in Engine. Only in tests, supply the known inputs and compare the resulting offer with what reaches the provider. Include a provider with no tool transport and a tool available only on a first attempt. A call that was refused must never appear as proof of a grant.
  Size: unmarked. SAL-TK-597 (368,220 weighted tokens): merged.
- **e** **Offer explain on the command line.** Wire the read-only command through the CLI, including `--role`, help, errors and examples in `docs/salon/manual/commands.md`. Read the saved evidence even if current configuration cannot be loaded. Test through the in-process command that a person can follow a review back to its author and distinguish two attempts after a settings change. Cover address lookup, a missing role and a broken configuration. Check the task files are unchanged and no provider, check, server or worktree is started by inspection.
  Size: unmarked. SAL-TK-599 (388,836 weighted tokens): merged.
- **f** **Record what a profile must explain.** Document the sources and limits of the report in `docs/salon/manual/architecture.md`. In `docs/salon/plugin-design.md` record what the three workflow paths actually retained and lost. For each gap say when the choice was made, which inputs a future profile comparison needs and which can only be known at an attempt. Include one worked comparison from the provider boundary test. Keep proposals for new records separate from the manual's account of what exists.
  Size: unmarked. SAL-TK-602 (742,443 weighted tokens): merged.
- **h** **Test and correct explain's output.** Add the in-process tests the review of e found missing. Cover `StepExplanation.UsedBy`, showing naming, describe_change, reports, friction, questions and cannot_do as recorded uses. Cover the rule in `StepSelection.Select` that gives `TaskNamed` to the first agent step's first attempt. Run `salon explain` on a Desk-assembled workflow and check the assembled-source line. Run it on drafting and plan-document tasks and check the notes that the refused-files list is partial. In `ExplainCommand.Today`, the heading for a step with no start says the tools are for a start made now, but they are judged with the attempt number missing. Make the heading say that, and test it. In the provider boundary test, assert the captured tool names that the worked comparison in `docs/salon/plugin-design.md` lists, and correct the document if they differ. Change other code only where a test shows it wrong.
  Size: unmarked. SAL-TK-606 (248,075 weighted tokens): merged.
- **g** **Review the explanation.** The person compares a review and a check or gate with their task records, then decides whether to land the command and its documentation.
  Landed 2026-12-19T04:14:36Z.

## Mends

- SAL-TK-612: merged.

## Landings

- 2026-12-19T03:24:22Z gate g: approved by cowtrix.
- 2026-12-19T04:14:28Z gate g: approved by cowtrix.
- 2026-12-19T04:14:36Z gate g: landed.

## Changes

- 2026-12-18T18:11:58Z change 1 proposed: The review of e found output rules and the naming window untested; the gate should rest on tests, not on a reviewer reading the code.
  - Added: - [ ] [[h]] {after e} **Test recorded uses and assembly output.** Add the in-process tests the review of e found missing. Cover `StepExplanation.UsedBy`, showing naming, describe_change, reports, friction, questions and cannot_do as recorded uses. Cover the rule in `StepSelection.Select` that gives `TaskNamed` to the first agent step's first attempt. Run `salon explain` on a Desk-assembled workflow and check the assembled-source line. Run it on drafting and plan-document tasks and check the notes that the refused-files list is partial. Change code only where a test shows it wrong.
  - Changed g, which was: - [ ] [[g]] {after f; gate} **Review the explanation.** The person compares a review and a check or gate with their task records, then decides whether to land the command and its documentation.
  - and would be: - [ ] [[g]] {after f, h; gate} **Review the explanation.** The person compares a review and a check or gate with their task records, then decides whether to land the command and its documentation.
- 2026-12-18T23:41:00Z change 2 proposed: Replaces change 1: adds a wrong heading in explain and tool names in the docs that no test checks, both found by the review of f.
  - Added: - [ ] [[h]] {after f} **Test and correct explain's output.** Add the in-process tests the review of e found missing. Cover `StepExplanation.UsedBy`, showing naming, describe_change, reports, friction, questions and cannot_do as recorded uses. Cover the rule in `StepSelection.Select` that gives `TaskNamed` to the first agent step's first attempt. Run `salon explain` on a Desk-assembled workflow and check the assembled-source line. Run it on drafting and plan-document tasks and check the notes that the refused-files list is partial. In `ExplainCommand.Today`, the heading for a step with no start says the tools are for a start made now, but they are judged with the attempt number missing. Make the heading say that, and test it. In the provider boundary test, assert the captured tool names that the worked comparison in `docs/salon/plugin-design.md` lists, and correct the document if they differ. Change other code only where a test shows it wrong.
  - Changed g, which was: - [ ] [[g]] {after f; gate} **Review the explanation.** The person compares a review and a check or gate with their task records, then decides whether to land the command and its documentation.
  - and would be: - [ ] [[g]] {after h; gate} **Review the explanation.** The person compares a review and a check or gate with their task records, then decides whether to land the command and its documentation.
- 2026-12-19T00:04:37Z change 2: approved by cowtrix.

## Escalations

Nothing went above the plan's owner.

## Budget

3,103,992 of 6,940,521 weighted tokens used: 2,680,800 by its tasks, 423,192 by its owner's turns.
- Approved with 6,940,521 weighted tokens by cowtrix.

## Friction

- The checks on the plan's branch after it took in main were stopped: the branch moved from 1871fa5b9934 to ea239aa77ac5.
- main conflicted with the plan's branch in src/Salon.Cli/Program.cs.

By task, as each task's log shows it:

- SAL-TK-589: refused 2, review finding 1.
- SAL-TK-590: refused 1, waited 1, review finding 1.
- SAL-TK-592: refused 2, waited 1, review finding 1.
- SAL-TK-597: refused 2, waited 1, review finding 1.
- SAL-TK-599: refused 2, waited 1, review finding 1.
- SAL-TK-602: refused 4, waited 1, review finding 1.
- SAL-TK-606: refused 1, waited 1, review finding 1.
- SAL-TK-612: refused 1, review finding 1.
