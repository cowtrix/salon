# Current work on the Desk and plan

## Goal

Show what needs attention before history. A person opening the Desk can find a running plan without recognising a mark or reading incident reports.

Territory: src/Salon.UI/**, src/Salon.Mock/**, src/Salon.Core/**, tests/Salon.Core.Tests/**, src/Salon.Host/FolderTaskFeed.cs, src/Salon.Host/PlanMoves.cs, tests/Salon.Host.Tests/**, docs/salon/concepts/SAL-CN-7-plan.md, tests/Salon.UI.Tests/**, tests/Salon.Engine.Tests/Scripts/**, docs/salon/manual/page.md, docs/salon/design.md

## What is there already

On build 9dca01baa0b7, the Desk opened with incidents from 3 December. World/DeskNotesPanel.razor renders each entry in full. World/WorldColumn.razor draws the address beside a heading that already included SAL-PL-39. Core/PlanDoing.cs supplies the check reason and next step. SAL-PL-39g replaces the change log with commit history. SAL-PL-39h opens the owner’s note in a modal.

On 2026-12-16 in Firefox, SAL-TK-466 opened with the parent step above the task, then a toolbar, a separate full-width link, a report and a workflow graph. The selected review appeared below the graph. Its 14 transcript entries and the task facts were behind separate closed controls at the bottom. SAL-TK-467 showed the same arrangement during implementation.

SAL-TK-466 built role titles (SAL-PL-39c). SAL-PL-39e still specifies an outer transcript disclosure. The inspector work below supersedes that instruction after SAL-PL-39 lands. Keep the search, scrolling, file tree and short roles from that plan.

A fresh visit to SAL-PL-39 showed no command response. In Components/PlanCommands.razor the last response, when present, appears above the toolbar. Salon.Host/PlanMoves.cs joins approval facts and the budget calculation into one message. The task and step reports are separate.

## Decided

The person, 2026-12-16: “We especially want to avoid "agent writing", a distinctive style of UX that agentic development can produce that sounds unhuman, overcomplicated, and difficult to parse.”

The person, 2026-12-16, on the inspector for SAL-TK-466:

- “This should be prominent, towards the top, and should expand/collapse between a 1-line summary and an expanded details”
- “We dedicate entire rows of layout to things like "Open at full width", which should be an icon button in our toolbar.”
- “We show a large, green, unstructured message when we select a plan that talks about a bunch of stuff. This should be structured, and below the toolbar.”
- “The advice was to collapse tool calls, and show the transcript of text with the ability to dive deeper into the calls via progressive disclosure.”

The person, 2026-12-16: “We should also increase the tab capture for our right sidebar - currently we draw a bunch of tabs (Step, Budget, Change, Records) but then we draw a bunch of stuff outside of those tabs (i.e. the step workflow vertical graph, the agent prompt, all that stuff). We should commit to that tabbed UX.”

## The author's choices

### Inspector tabs

The tabs own the whole task body. Keep only the breadcrumb, title, state, toolbar, expandable facts line and urgent errors or decisions above them. An urgent item can link to its evidence in a tab. Keep the action available across tabs. Nothing follows the active panel.

| Tab | Contents |
|---|---|
| Step | Selected step and attempt, short role, model, timing, transcript and result. A check shows its checks and output. |
| Workflow | Vertical graph with the current selection marked. Choosing a node opens Step for that node. |
| Brief | Task description, parent plan step instructions and the selected agent’s available prompt or role instructions. Identify each source. Never reconstruct a missing prompt or present a role as the complete prompt. |
| Budget | Usage against the task budget and the existing breakdowns. |
| Change | Write scope, changed files and diff. Keep the selected attempt’s files distinct from the task’s total changes. |
| Records | Task account, friction and existing records. Avoid repeating the task account on unrelated tabs. |

Step opens first unless a link requests another tab. The short role can open Brief. Keep the tab strip reachable at narrow widths without widening the page. A long brief or graph must never push another tab’s content down.

Keep the history and modal from SAL-PL-39. Fold historical records independently. Preserve the distinction between a note for the owner and a note written by the owner. Use one short title for navigation and leave the complete scope in the document.

The first step waits for SAL-PL-39j because both plans touch the page stylesheet or manual. Each step updates the page manual where behaviour changes. Record design decisions in section 3 of design.md.

## Verification

Follow AGENTS.md and docs/salon/styles/audit.md. Each page step builds before using `look`. Use Salon.Mock scenes and add missing states. Inspect light and dark at 1280 × 720 and 390 × 844. Walk the changed controls with pointer and keyboard. In each account give the scene, steps, result and any view not looked at. Run relevant first-tier tests. Test changed browser scripts through the existing browser suite.

## Open

None.

## Steps

- [x] [[a]] {after SAL-PL-39j; by SAL-TK-476} **Active plans above Desk notes.** In World/WorldColumn.razor and DeskNotesPanel.razor, keep pending requests first. Show each live plan of the selected repository once with title, state and a link to select the plan. Put waiting plans first. Omit an empty group. Fold Notes and commit history separately with counts of loaded entries. Keep read failures visible. Preserve open sections on feed updates. Test two repositories, a plan finishing and selection from the Desk. Check the quiet Desk and a Desk with long notes and pending work.
- [x] [[b]] {after a; by SAL-TK-477; large} **Short titles for plans.** In Salon.Core/PlanView.cs and Salon.Host/FolderTaskFeed.cs support an optional single-line Display title field beside Territory (SAL-CN-7). Use the document heading when absent or blank. Keep the heading intact and available in details. Carry the short title through WorldView and the UI to the Desk, inspector, List and plane. Keep addresses and links stable. Preserve the heading used by PlanSummaries through PlanView.TitleOf. Update SAL-CN-7 and the planning and review templates in Salon.Core/Texts. Ask for the change in a few words when the heading lists several features. Test old and new documents through selection and a plan edit that preserves the field. Run TextRulesTests.
- [x] [[c]] {after b; by SAL-TK-478} **Plan state and next step.** In World/WorldColumn.razor and the plan activity components, show the address once per header and retain copying. Use separate fields for state, check name, elapsed time and next step. Separate the step letter from the title. Use existing duration formatting. Put routine causes such as a branch moving in an accessible hint. Keep failures, blocked work and required decisions visible. Use structured values from Salon.Core/PlanDoing.cs. Never parse the activity sentence. Check one, several and no next steps. Test that a failed check and a waiting decision stay discoverable.
- [x] [[d]] {after c; by SAL-TK-483; small} **Shorter message prompt.** In Layout/CommandBar.razor keep the recipient visible, use Message… and show / as a separate shortcut. Retain a spoken command hint and the open bar’s controls. Walk slash commands, a change of recipient and reopening an unsent draft. Record the rule in design.md that titles name changes, states describe current work and explanations open on request. Include the before and after for SAL-PL-39.
- [x] [[f]] {after d; by SAL-TK-484} **Task facts beside the toolbar.** In World/WorldColumn.razor, Components/Toolbar.razor, TaskDetail.razor and StepDetail.razor, lead with the selected title, state and toolbar. Keep parent context in the breadcrumb with access to the full brief. Put a one-line summary of workflow, branch and start time just below the toolbar. Expand the line in place into the existing task facts grouped by repository, timing and usage. Collapse back to actual values. Keep urgent decisions and errors visible. Show the summary once for a task, a directly selected workflow step or an attempt. Move Open at full width into the toolbar as an icon link with a hint and spoken name. Keep Widen distinct. Test the destination and keyboard expansion across a feed update. Check the full-width page for redundant navigation.
- [x] [[g]] {after f; by SAL-TK-485; large} **Plan results below the toolbar.** In Salon.Host/PlanMoves.cs and Salon.UI/ITaskCommands.cs carry structured plan results to Components/PlanCommands.razor. Place the result below the toolbar on plans and their steps. Show a compact verdict with colour confined to the status. For approval, align step count, weighted budget and branch as fields. Allow the territory and budget calculation to open separately. Keep warnings and recovery actions visible. Distinguish approval pending merge from a completed landing. Preserve announcements and any original detail needed for older results. Never parse the message. Test a long approval, a refusal and a pending merge using simulated moves. Walk away and back to the selected plan and verify which result belongs there.
- [x] [[h]] {after g; by SAL-TK-486; large} **Show agent text and fold each call.** In Components/TaskDetail.razor, StepDetail.razor and the transcript view, make the selected attempt’s transcript the main reading area. Keep step, role, model and timing together. Keep the graph, long instructions and file tree outside the transcript. Apply the Inspector tabs section when composing the final view. Preserve step navigation, urgent findings and decisions. Show agent text inline in time order without opening anything. Fold each tool call independently to a single line with tool, target and state. Open input and available output in place. Preserve the bounded view, search, older entries, Latest and scroll position while reading. Test interleaved text and calls, a failed call, a live update with one call open and switching attempts. Update the column order and transcript rules in the page manual.
- [x] [[j]] {after h; by SAL-TK-487; large} **Tabs own the inspector body.** Implement the Inspector tabs section in World/WorldColumn.razor, Components/TaskDetail.razor, StepDetail.razor, ChangeView.razor and wwwroot/salon.css. Share tab behaviour across task, direct workflow step and attempt selections. Preserve full-width step and tab links. Keep parent plan actions scoped to the plan. Support keyboard navigation and expose the selected tab and associated panel to assistive technology. Preserve the chosen tab on feed updates. Returning to the same attempt restores transcript search, open calls and reading position. Test graph selection, switching attempts and returning from Budget during a live update. Update the page manual. Walk every tab with a long brief, graph, report and pending decision. Verify the selected content starts immediately below the tabs and that the decision remains actionable.
- [ ] [[e]] {after h; gate} **Desk and inspector changes.** Review the Desk, plan results and first view of a running and completed step. Require evidence from both the task’s Step tab and a directly selected agent. In a scene with two short text entries separated by calls, both texts must be readable before expanding anything. Opening one call must leave the others closed. Check the summary collapsed and expanded, and the toolbar link. Check that Budget opens directly onto figures, Workflow selects a step and Brief contains the long instructions. Record any missing view as unverified.
  - Read: account of SAL-PL-40a
  - Read: account of SAL-PL-40b
  - Read: account of SAL-PL-40c
  - Read: account of SAL-PL-40d
  - Read: account of SAL-PL-40f
  - Read: account of SAL-PL-40g
  - Read: account of SAL-PL-40h
  - Read: account of SAL-PL-40j
