---
task: 20261226-1349-reviewed
address: SAL-TK-923
workflow: reviewed
steps: SAL-PL-86g
stopped: reviewed
started: 2026-12-26T02:49:31Z
ended: 2026-12-26T04:16:48Z
branch: sal/tk-923
base: a1f021563178acd9be570ff3aa2f42d86c659ed5
tokens: 619602
by-model: claude-opus-5-6=125385, claude-sonnet-5-6=368832
budget: 0
---

# Task 20261226-1349-reviewed

## Task

> **A territory change holds its step.** A proposed change of a plan's territory names the step the change is for, and that step does not start while the change waits (`PlanChanges`, and the refusal of `Touches` in `PlanTasks.cs`). A change that names a step already started or merged is refused unless the change also adds or alters a step that will use the new path, and the refusal says so to the owner. A waiting change that can no longer be approved says so where the change is decided: on the page in the change's section (`PlanCommands`) of the plan's right-hand column, beside Approve and Decline, and in what the command line shows of the change. `docs/salon/styles/layout.md` keeps a plan change decided beside the change ("The toolbar") and never folds a warning ("The right-hand column"), and the step keeps both rules. The text of `propose_change` tells the owner to say once that a change waits. The step updates `SAL-CN-11`, which tells of a waiting change, and `SAL-CN-7` where its words no longer hold. A test is to catch a step that starts while its territory change waits.
>
> This is step SAL-PL-86g of the plan in docs/salon/plans/SAL-PL-86-recorded-friction-fixes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A change that adds a path to a plan's territory now holds the steps it's for. The build passes, the selected tests passed (UI, core and engine), and step `SAL-PL-86g` is ticked.  **What it does now** - The owner names the steps in `lines`, on a line such as `For: b, c`. There's a text line rather than a new tool argument because the tool's definition is outside what I may change. Those steps don't start while the change waits. - The name is required only when a path is added. A change that only narrows the territory needs none. - Naming a started or done step is refused unless the change also adds or alters a step that lists a file under the new path. The refusal tells the owner this. - A waiting change that can no longer be approved says so beside Approve and Decline, and in `salon plan show` and `salon status`. The page and `plan show` also say why. - A change already waiting before this can still be approved without a `For:` line. - The `propose_change` text and `SAL-CN-11` are updated. `SAL-CN-7` needed no change, as its words still hold.  **Not checked** - I haven't seen the warning in a browser: no mock scene has a change that can't be approved, and I may not edit the scenes. A UI test checks the text is in the section. - I ran a selection of tests, not the whole suite; the check step runs that. After those runs I added one CSS rule, and the build still passes.  **Left undone** - The description of the `lines` argument in `McpToolServer.cs` doesn't mention `For:`, because that file is outside what I may change.  **Changed files the plan's step doesn't list** \| File \| Why \| \|---\|---\| \| `src/Salon.Core/PlanChanges.cs` \| reads the `For:` lines \| \| `src/Salon.Engine/PlanActivityReading.cs` \| gives the page and `status` the reasons \| \| `src/Salon.Cli/StatusCommand.cs` \| shows them on the command line \| \| `tests/Salon.Engine.Tests/PlanChangeTests.cs` \| two tests widened the territory without a `For:` line \| \| `tests/Salon.UI.Tests/PlanColumnTests.cs` \| page test for the warning \|  The new test for a step starting while its change waits is in `TerritoryChangeTests.cs`. | 285506 | c47208c7 |
| check | 1 | driver | failed: check failed: test: 5 tests failed: `Salon.Engine.Tests.PlanTerritoryTests.An_approved_change_of…` and 4 more | 0 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: A change that adds a path to a plan's territory now holds the steps it is for. The build passes, and the selected UI, core and engine tests pass, including the 5 that failed the check. I didn't rerun the whole suite; the check step does that. `SAL-PL-86g` is ticked.  **What it does now** - The owner names the steps in `lines`, on a line such as `For: b, c`. Those steps don't start while the change waits. - A `For:` line is required only when a path is added. A change that only narrows the territory needs none. - Naming a started or done step is refused unless the change also adds or alters a step that lists a file under the new path. The refusal tells the owner this. - A waiting change that can no longer be approved says so beside Approve and Decline, and in `salon plan show` and `salon status`. The page and `plan show` also say why. - A change already waiting before this can still be approved without a `For:` line. - The `propose_change` text and `SAL-CN-11` are updated. `SAL-CN-7` needed no change, as its words still hold.  **Fixed since the failed check** - The 5 tests added a path to the territory without a `For:` line, which the new rule refuses. They now name a step. - The refusal said the new path would not reach a started step. That was wrong for a task that is continued, which does take the new territory. It now says the change cannot hold the step, and the tool text and `SAL-CN-11` match.  **Worth your decision** A step whose task escalated because it lacked a path counts as started. The owner therefore can't widen the territory for that step alone, even though continuing the task would pick up the new path. The change also has to add a step that lists a file under the path, or name a step that hasn't started. I built the rule as the plan states it and posted this to the plan's owner and the Desk.  **Not checked** I haven't seen the new warning in a browser. No mock scene has a change that can't be approved, and I may not edit the scenes. A UI test checks that the text is in the section.  **Left undone** The description of the `lines` argument in `McpToolServer.cs` doesn't mention `For:`, because that file is outside what I may change.  **Changed files the plan's step doesn't list**  \| File \| Why \| \|---\|---\| \| `src/Salon.Core/PlanChanges.cs` \| reads the `For:` lines \| \| `src/Salon.Engine/PlanActivityReading.cs` \| gives the page and `status` the reasons \| \| `src/Salon.Cli/StatusCommand.cs` \| shows them on the command line \| \| `tests/Salon.Engine.Tests/PlanChangeTests.cs` \| two tests widened the territory without a `For:` line \| \| `tests/Salon.Engine.Tests/TerritoryTakenTests.cs` \| same reason \| \| `tests/Salon.Engine.Tests/PlanTerritoryTests.cs` \| same reason \| \| `tests/Salon.UI.Tests/PlanColumnTests.cs` \| page test for the warning \|  The new test for a step starting while its change waits is in `TerritoryChangeTests.cs`. | 83326 | 62f7a6c6 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: The page's warning was not seen in a browser   No scene in src/Salon.Mock/Scenes.cs has a PlanChangeView with Refusals (lines 461 and 1073 make changes without any), and src/Salon.Mock is outside the plan's territory. I checked by reading PlanCommands.razor that the warning and its reasons stand unfolded in the change's section, directly above Approve and Decline. How the new rule `.column .plan-moves p.problem` in salon.css draws was not seen. - follow-up: The `lines` argument's description omits `For:`   src/Salon.Tools.Mcp/McpToolServer.cs:605 describes `lines` of propose_change as "The step lines to change or add ... Empty to change none." An owner that only widens the territory must now put a `For: <letter>` line there, and an empty `lines` is refused. The text owner-tool-propose-change.md and the refusal both say so, so the owner can recover. The file is outside the plan's territory, so the author could not change it. - follow-up: No test covers the reasons reaching the page or status   PlanActivityReading.Tell fills PlanChangeView.Refusals from PlanChanges.Unapprovable, and both the page and `salon status` depend on that. The new tests cover `salon plan show`, which calls Unapprovable itself, and the section drawn from a view made by hand with Refusals set. If the lines in Tell were lost, no new test would fail. By reading, the wiring is right, and FolderTaskFeed.Same compares the reasons, so a change in them is shown. A first-tier test of Tell with a waiting change whose step is ticked would hold it. - follow-up: A step stopped for lack of a path cannot be named alone   PlanChanges.Unreached counts a step with an escalated, unmerged task as started, so an owner cannot widen the territory for that step alone, although a continued task takes the new territory. The owner must also add or alter a step that lists a file under the path, or name a step not yet started. This is the rule as SAL-PL-86g states it, so the code is right. Whether the rule should except an escalated task is for the plan's owner or the person to decide. | 250770 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `BFAD72F19A2892B0`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 5 tests failed: `Salon.Engine.Tests.PlanTerritoryTests.An_approved_change_of…` and 4 more. It was run twice: Salon.Engine.Tests.PlanTerritoryTests.An_approved_change_of_territory_is_written_into_the_documents_line, Salon.Engine.Tests.TerritoryTakenTests.Salon_explain_of_a_step_of_a_retried_task_reports_the_territory_it_ran_under_and_cites_the_event, Salon.Engine.Tests.TerritoryTakenTests.A_retry_writes_a_path_the_person_approved_after_the_task_started, Salon.Engine.Tests.TerritoryTakenTests.A_log_with_a_territory_taken_is_refused_with_a_problem_by_a_reader_that_does_not_know_the_event, Salon.Engine.Tests.TerritoryTakenTests.A_change_approved_while_an_attempt_runs_does_not_alter_that_attempts_write_checks alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,238 tests passed

## Tool calls

- implement attempt 1: `read_file` 42, `search_files` 51, `list_files` 2, `build` 3, `test` 3, `report` 1, `plan_step` 1, 3 refused
- implement attempt 2: `search_files` 10, `read_file` 7, `build` 1, `test` 1, `post` 1
- review attempt 1: `read_file` 12, `search_files` 14, `build` 1, `test` 1

## Session compressions

- implement attempt 1: 1

## Loops

- check back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Give a path listed by list_files."
- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `edit_file` refused once: "This path is outside where the step may write, or protected."
- waited: 44 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: The page's warning was not seen in a browser   No scene in src/Salon.Mock/Scenes.cs has a PlanChangeView with Refusals (lines 461 and 1073 make changes without any), and src/Salon.Mock is outside the plan's territory. I checked by reading PlanCommands.razor that the warning and its reasons stand unfolded in the change's section, directly above Approve and Decline. How the new rule `.column .plan-moves p.problem` in salon.css draws was not seen. - follow-up: The `lines` argument's description omits `For:`   src/Salon.Tools.Mcp/McpToolServer.cs:605 describes `lines` of propose_change as "The step lines to change or add ... Empty to change none." An owner that only widens the territory must now put a `For: <letter>` line there, and an empty `lines` is refused. The text owner-tool-propose-change.md and the refusal both say so, so the owner can recover. The file is outside the plan's territory, so the author could not change it. - follow-up: No test covers the reasons reaching the page or status   PlanActivityReading.Tell fills PlanChangeView.Refusals from PlanChanges.Unapprovable, and both the page and `salon status` depend on that. The new tests cover `salon plan show`, which calls Unapprovable itself, and the section drawn from a view made by hand with Refusals set. If the lines in Tell were lost, no new test would fail. By reading, the wiring is right, and FolderTaskFeed.Same compares the reasons, so a change in them is shown. A first-tier test of Tell with a waiting change whose step is ticked would hold it. - follow-up: A step stopped for lack of a path cannot be named alone   PlanChanges.Unreached counts a step with an escalated, unmerged task as started, so an owner cannot widen the territory for that step alone, although a continued task takes the new territory. The owner must also add or alter a step that lists a file under the path, or name a step not yet started. This is the rule as SAL-PL-86g states it, so the code is right. Whether the rule should except an escalated task is for the plan's owner or the person to decide."

Said by agents, in their own words:

- implement attempt 1:
  > A `build` call waited about 10 minutes in the queue for the machine's memory and processors, a third of the step's 30-minute limit, and `test` ran meanwhile. A shorter queue, or time in the queue not counting toward the step's limit, would have spared it.

## Files reported changed

- `docs/salon/concepts/SAL-CN-11-plan-change.md`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Cli/StatusCommand.cs`
- `src/Salon.Core/PlanChanges.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Core/Texts/owner-tool-propose-change.md`
- `src/Salon.Engine/PlanActivityReading.cs`
- `src/Salon.Engine/PlanChanges.cs`
- `src/Salon.Engine/PlanTasks.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/PlanChangeTests.cs`
- `tests/Salon.Engine.Tests/PlanTerritoryTests.cs`
- `tests/Salon.Engine.Tests/TerritoryChangeTests.cs`
- `tests/Salon.Engine.Tests/TerritoryTakenTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
