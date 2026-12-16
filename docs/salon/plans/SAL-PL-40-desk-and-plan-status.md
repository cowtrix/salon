# Current work on the Desk and plan

## Goal

Show what needs attention before history. A person opening the Desk can find a running plan without recognising a mark or reading incident reports.

Territory: src/Salon.UI/**, src/Salon.Mock/**, src/Salon.Core/**, tests/Salon.Core.Tests/**, src/Salon.Host/FolderTaskFeed.cs, tests/Salon.Host.Tests/**, docs/salon/concepts/SAL-CN-7-plan.md, tests/Salon.UI.Tests/**, tests/Salon.Engine.Tests/Scripts/**, docs/salon/manual/page.md, docs/salon/design.md

## What is there already

On build 9dca01baa0b7, the Desk opened with incidents from 3 December. World/DeskNotesPanel.razor renders each entry in full. World/WorldColumn.razor draws the address beside a heading that already included SAL-PL-39. Core/PlanDoing.cs supplies the check reason and next step. SAL-PL-39g replaces the change log with commit history. SAL-PL-39h opens the owner’s note in a modal.

## Decided

The person, 2026-12-16: “We especially want to avoid "agent writing", a distinctive style of UX that agentic development can produce that sounds unhuman, overcomplicated, and difficult to parse.”

## The author's choices

Keep the history and modal from SAL-PL-39. Fold historical records independently. Preserve the distinction between a note for the owner and a note written by the owner. Use one short title for navigation and leave the complete scope in the document.

The first step waits for SAL-PL-39j because both plans touch the page stylesheet or manual. Each step updates the page manual where behaviour changes. Record design decisions in section 3 of design.md.

## Verification

Follow AGENTS.md and docs/salon/styles/audit.md. Each page step builds before using `look`. Use Salon.Mock scenes and add missing states. Inspect light and dark at 1280 × 720 and 390 × 844. Walk the changed controls with pointer and keyboard. In each account give the scene, steps, result and any view not looked at. Run relevant first-tier tests. Test changed browser scripts through the existing browser suite.

## Open

None.

## Steps

- [ ] [[a]] {after SAL-PL-39j} **Active plans above Desk notes.** In World/WorldColumn.razor and DeskNotesPanel.razor, keep pending requests first. Show each live plan of the selected repository once with title, state and a link to select the plan. Put waiting plans first. Omit an empty group. Fold Notes and commit history separately with counts of loaded entries. Keep read failures visible. Preserve open sections on feed updates. Test two repositories, a plan finishing and selection from the Desk. Check the quiet Desk and a Desk with long notes and pending work.
- [ ] [[b]] {after a; large} **Short titles for plans.** In Salon.Core/PlanView.cs and Salon.Host/FolderTaskFeed.cs support an optional single-line Display title field beside Territory (SAL-CN-7). Use the document heading when absent or blank. Keep the heading intact and available in details. Carry the short title through WorldView and the UI to the Desk, inspector, List and plane. Keep addresses and links stable. Preserve the heading used by PlanSummaries through PlanView.TitleOf. Update SAL-CN-7 and the planning and review templates in Salon.Core/Texts. Ask for the change in a few words when the heading lists several features. Test old and new documents through selection and a plan edit that preserves the field. Run TextRulesTests.
- [ ] [[c]] {after b} **Plan state and next step.** In World/WorldColumn.razor and the plan activity components, show the address once per header and retain copying. Use separate fields for state, check name, elapsed time and next step. Separate the step letter from the title. Use existing duration formatting. Put routine causes such as a branch moving in an accessible hint. Keep failures, blocked work and required decisions visible. Use structured values from Salon.Core/PlanDoing.cs. Never parse the activity sentence. Check one, several and no next steps. Test that a failed check and a waiting decision stay discoverable.
- [ ] [[d]] {after c; small} **Shorter message prompt.** In Layout/CommandBar.razor keep the recipient visible, use Message… and show / as a separate shortcut. Retain a spoken command hint and the open bar’s controls. Walk slash commands, a change of recipient and reopening an unsent draft. Record the rule in design.md that titles name changes, states describe current work and explanations open on request. Include the before and after for SAL-PL-39.
- [ ] [[e]] {after d; gate} **Desk and plan details.** Review the quiet and busy Desk, a long plan title, a failed check and the command bar accounts.
  - Read: account of SAL-PL-40a
  - Read: account of SAL-PL-40b
  - Read: account of SAL-PL-40c
  - Read: account of SAL-PL-40d
