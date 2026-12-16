---
plan: SAL-PL-40
outcome: finished
approved: 2026-12-16T04:03:26Z
ended: 2026-12-16T11:03:22Z
branch: sal/pl-40
into: main
base: a0160976a6e46bbab920f707d06ec1d70e23dd00
tokens: 3664070
budget: 5318945
---

# Plan SAL-PL-40

Finished: its last gate, e, landed in main.

## Steps

- **a** **Active plans above Desk notes.** In World/WorldColumn.razor and DeskNotesPanel.razor, keep pending requests first. Show each live plan of the selected repository once with title, state and a link to select the plan. Put waiting plans first. Omit an empty group. Fold Notes and commit history separately with counts of loaded entries. Keep read failures visible. Preserve open sections on feed updates. Test two repositories, a plan finishing and selection from the Desk. Check the quiet Desk and a Desk with long notes and pending work.
  Size: unmarked. SAL-TK-476 (354,945 weighted tokens): merged.
- **b** **Short titles for plans.** In Salon.Core/PlanView.cs and Salon.Host/FolderTaskFeed.cs support an optional single-line Display title field beside Territory (SAL-CN-7). Use the document heading when absent or blank. Keep the heading intact and available in details. Carry the short title through WorldView and the UI to the Desk, inspector, List and plane. Keep addresses and links stable. Preserve the heading used by PlanSummaries through PlanView.TitleOf. Update SAL-CN-7 and the planning and review templates in Salon.Core/Texts. Ask for the change in a few words when the heading lists several features. Test old and new documents through selection and a plan edit that preserves the field. Run TextRulesTests.
  Size: large. SAL-TK-477 (244,583 weighted tokens): merged.
- **c** **Plan state and next step.** In World/WorldColumn.razor and the plan activity components, show the address once per header and retain copying. Use separate fields for state, check name, elapsed time and next step. Separate the step letter from the title. Use existing duration formatting. Put routine causes such as a branch moving in an accessible hint. Keep failures, blocked work and required decisions visible. Use structured values from Salon.Core/PlanDoing.cs. Never parse the activity sentence. Check one, several and no next steps. Test that a failed check and a waiting decision stay discoverable.
  Size: unmarked. SAL-TK-478 (560,193 weighted tokens): merged.
- **d** **Shorter message prompt.** In Layout/CommandBar.razor keep the recipient visible, use Message… and show / as a separate shortcut. Retain a spoken command hint and the open bar’s controls. Walk slash commands, a change of recipient and reopening an unsent draft. Record the rule in design.md that titles name changes, states describe current work and explanations open on request. Include the before and after for SAL-PL-39.
  Size: small. SAL-TK-483 (214,512 weighted tokens): merged.
- **f** **Task facts beside the toolbar.** In World/WorldColumn.razor, Components/Toolbar.razor, TaskDetail.razor and StepDetail.razor, lead with the selected title, state and toolbar. Keep parent context in the breadcrumb with access to the full brief. Put a one-line summary of workflow, branch and start time just below the toolbar. Expand the line in place into the existing task facts grouped by repository, timing and usage. Collapse back to actual values. Keep urgent decisions and errors visible. Show the summary once for a task, a directly selected workflow step or an attempt. Move Open at full width into the toolbar as an icon link with a hint and spoken name. Keep Widen distinct. Test the destination and keyboard expansion across a feed update. Check the full-width page for redundant navigation.
  Size: unmarked. SAL-TK-484 (385,550 weighted tokens): merged.
- **g** **Plan results below the toolbar.** In Salon.Host/PlanMoves.cs and Salon.UI/ITaskCommands.cs carry structured plan results to Components/PlanCommands.razor. Place the result below the toolbar on plans and their steps. Show a compact verdict with colour confined to the status. For approval, align step count, weighted budget and branch as fields. Allow the territory and budget calculation to open separately. Keep warnings and recovery actions visible. Distinguish approval pending merge from a completed landing. Preserve announcements and any original detail needed for older results. Never parse the message. Test a long approval, a refusal and a pending merge using simulated moves. Walk away and back to the selected plan and verify which result belongs there.
  Size: large. SAL-TK-485 (438,670 weighted tokens): merged.
- **h** **Show agent text and fold each call.** In Components/TaskDetail.razor, StepDetail.razor and the transcript view, make the selected attempt’s transcript the main reading area. Keep step, role, model and timing together. Keep the graph, long instructions and file tree outside the transcript. Apply the Inspector tabs section when composing the final view. Preserve step navigation, urgent findings and decisions. Show agent text inline in time order without opening anything. Fold each tool call independently to a single line with tool, target and state. Open input and available output in place. Preserve the bounded view, search, older entries, Latest and scroll position while reading. Test interleaved text and calls, a failed call, a live update with one call open and switching attempts. Update the column order and transcript rules in the page manual.
  Size: large. SAL-TK-486 (324,226 weighted tokens): merged.
- **j** **Tabs own the inspector body.** Implement the Inspector tabs section in World/WorldColumn.razor, Components/TaskDetail.razor, StepDetail.razor, ChangeView.razor and wwwroot/salon.css. Share tab behaviour across task, direct workflow step and attempt selections. Preserve full-width step and tab links. Keep parent plan actions scoped to the plan. Support keyboard navigation and expose the selected tab and associated panel to assistive technology. Preserve the chosen tab on feed updates. Returning to the same attempt restores transcript search, open calls and reading position. Test graph selection, switching attempts and returning from Budget during a live update. Update the page manual. Walk every tab with a long brief, graph, report and pending decision. Verify the selected content starts immediately below the tabs and that the decision remains actionable.
  Size: large. SAL-TK-487 (649,335 weighted tokens): merged.
- **e** **Desk and inspector changes.** Review the Desk, plan results and first view of a running and completed step. Require evidence from both the task’s Step tab and a directly selected agent. In a scene with two short text entries separated by calls, both texts must be readable before expanding anything. Opening one call must leave the others closed. Check the summary collapsed and expanded, and the toolbar link. Check that Budget opens directly onto figures, Workflow selects a step and Brief contains the long instructions. Record any missing view as unverified.
  Landed 2026-12-16T11:03:22Z.

## Landings

- 2026-12-16T10:13:55Z gate e: approved by cowtrix.
- 2026-12-16T11:03:22Z gate e: landed.

## Carried after taking in

- 2026-12-16T10:07:40Z checks at 954f14f7712b. No check was run there. Carried: 'build' passed at 4adf56e6e69c (16 paths changed since); 'test' passed at 4adf56e6e69c (16 paths changed since).

## Escalations

- Task `SAL-TK-478` (Plan state and next step): escalated. It stopped at step `implement`, which gave as its reason: "Cannot be done as asked: No write access in this attempt (implement·2): all nine mcp__salon__edit_file calls, on files inside the territory, were denied ('requires approval, and this session has no approval surface'). I did not try another editing tool to get round the denial. Nothing changed; the …" It changed 13 files, among them docs/salon/design.md, docs/salon/manual/page.md, docs/salon/plans/SAL-PL-40-desk-and-plan-status.md, src/Salon.Core/PlanDoing.cs, src/Salon.Host/FolderTaskFeed.cs, src/Salon.Mock/MockWorld.cs. It used 396597 weighted tokens. Its agent said the work cannot be done as asked. You may write its brief again: give `retry_task` the new brief as `note`, at most 8000 characters, and the task runs again with it.
  It went as far as the user.
  The plan's owner passed it up, saying: "implement·2 had all nine mcp__salon__edit_file calls on in-territory files denied as needing approval, with no approval surface. A new brief cannot fix permissions. My own read_log call, on SAL-TK-476, was refused the same way. The task lists 13 changed files."
  The Desk passed it up, saying: "The agent used salon's edit_file, which Claude steps see but aren't granted. Retry with this note: 'Edit with the built-in Edit and Write tools; read with Read and Grep. Do not call salon's edit_file, read_file, list_files or search_files. Then make the review's four fixes.'"

## Budget

3,664,070 of 5,318,945 weighted tokens used: 3,172,014 by its tasks, 492,056 by its owner's turns.
- Approved with 5,318,945 weighted tokens by cowtrix.

## Friction

- The checks for the landing at gate e were stopped: the branch moved from 4adf56e6e69c to 954f14f7712b.

By task, as each task's log shows it:

- SAL-TK-476: refused 1, nothing new 1, review finding 1.
- SAL-TK-477: review finding 1, said 1.
- SAL-TK-478: refused 1, nothing new 1, waited 1, stopped 1, review finding 1.
- SAL-TK-483: review finding 1, said 1.
- SAL-TK-484: refused 1, review finding 1.
- SAL-TK-485: refused 1, review finding 1, said 1.
- SAL-TK-486: review finding 1, said 1.
- SAL-TK-487: refused 2, review finding 1.

Said by agents, in their own words:

- SAL-TK-477 implement attempt 1:
  > salon's read_file and search_files were denied for want of a permission approval, which this session cannot give. Cost four wasted calls; the built-in Read and Grep worked. Allowing those two tools for this step, or not listing them, would have spared it.
- SAL-TK-483 implement attempt 1:
  > salon's read_file and search_files were refused ("requires approval", no approval surface) at the start of the step, though the step is offered them. The built-in Read, Grep and Edit worked instead. Cost: a round of failed calls and doubt whether salon's other tools would run. Allowing salon's own file tools for every step would spare it.
- SAL-TK-485 implement attempt 1:
  > TestTierTests finds process-starting helpers by bare name: `scheduler.Commands` in a new Host test matched the `Commands` class in InstallTests.cs, and linking TestEngine.Scheduler.cs flagged ~30 untouched classes. The message names only the flagged class, not the matched word. Cost a full run and two more runs. Naming the word would have spared it.
- SAL-TK-486 implement attempt 1:
  > salon's search_files and edit_file were refused as needing approval, with no surface to give it, though the step is meant to use them. Cost two failed calls; I used the built-in Grep and Edit instead. Allowing those two salon tools for this step, or not offering them, would have spared it.
