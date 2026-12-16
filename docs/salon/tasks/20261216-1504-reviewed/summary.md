---
task: 20261216-1504-reviewed
address: SAL-TK-476
workflow: reviewed
steps: SAL-PL-40a
stopped: reviewed
started: 2026-12-16T04:05:00Z
ended: 2026-12-16T04:31:07Z
branch: sal/tk-476
base: a0160976a6e46bbab920f707d06ec1d70e23dd00
tokens: 354945
by-model: claude-opus-5-5=42010, claude-sonnet-5-5=270925
budget: 0
---

# Task 20261216-1504-reviewed

## Task

> Plan document: docs/salon/plans/SAL-PL-40-desk-and-plan-status.md. Read its Goal, Decided and Verification sections. Goal: a person opening the Desk sees what needs attention before history, and can find a running plan without recognising a mark or reading incident reports.
>
> Your step, as approved: "Active plans above Desk notes. In World/WorldColumn.razor and DeskNotesPanel.razor, keep pending requests first. Show each live plan of the selected repository once with title, state and a link to select the plan. Put waiting plans first. Omit an empty group. Fold Notes and commit history separately with counts of loaded entries. Keep read failures visible. Preserve open sections on feed updates. Test two repositories, a plan finishing and selection from the Desk. Check the quiet Desk and a Desk with long notes and pending work."
>
> Where things are (all under src/Salon.UI):
> - World/WorldColumn.razor, `case NodeKind.Desk`: problem banner, doing line, `dl.desk-facts` (which has a Plans count), the "Waiting on you" list, DeskNotesPanel, CommitHistory, StartTask. Above the switch, the `.talk` block draws a `.waits` button for each open item of the Desk's conversation. These and the waiting list are the pending requests: they stay first.
> - The waiting list is built from `held`, which includes plan and plan step nodes with WaitsOnHuman, so a waiting plan could show both there and in the new group. Read "once" as not listing a plan twice where that can be done without hiding a request, and say in your account what you did.
> - Plans are nodes of Kind Plan in Session.World.Nodes, with Repository and Live. The state words come from WorldSession.StateName; StatusBadge with Format.Css draws them. Select with Session.Select(id). Use the plan's existing heading as the title: short titles are a later step (SAL-PL-40b), and structured state and next step are SAL-PL-40c. Do not build either.
> - World/DeskNotesPanel.razor renders every entry in full. It returns "Notes" with a Problem banner or "No notes yet". World/CommitHistory.razor draws the commits; WorldColumn draws it only when there is at least one (the last 100 at most). The count of each fold is the number of entries loaded. A notes read failure must be visible without opening anything.
> - Open folds must stay open across feed updates, and one repository's Desk must not take another's open state by accident (CommitHistory is keyed by node id today).
> - Styles are in wwwroot/salon.css (.column .waiting-list, .column .commit-history). tests/Salon.UI.Tests/DirectionTests.cs checks the bidi isolation of text rows.
>
> Mock and tests:
> - src/Salon.Mock has no desk notes: MockWorld does not provide IWorldFeed.Notes. Add what is needed, and a scene (Scenes.cs, `Known`) with long notes, commits, pending requests and live plans, waiting and running. A quiet Desk can be an existing quiet scene. The "plans", "plan-waits-on-you" and "three-repositories" scenes are worth looking at.
> - Existing tests that will be affected: tests/Salon.UI.Tests/DeskNotesPanelTests.cs, CommitHistoryTests.cs, WorldColumnTests.cs, PlanOwnerTests.cs, WaitsInsideTests.cs, DirectionTests.cs. Add tests for two repositories, a plan finishing, selection from the Desk, the order of waiting plans, the omitted empty group, the fold counts, a visible read failure and folds that stay open over a feed update.
>
> Also update docs/salon/manual/page.md (the "A Desk's column" item, and its list of what is folded away under "The column leads with the person") and record the design decision in section 3 of docs/salon/design.md.
>
> Verification: follow AGENTS.md and docs/salon/styles/audit.md. Build before using `look`. Inspect light and dark at 1280 × 720 and 390 × 844, on the quiet Desk and on the Desk with long notes and pending work. Walk the folds and plan links with pointer and keyboard. In your account give the scene, steps, result and any view not looked at; the gate SAL-PL-40e reads that account.
>
> The step's line, as the user approved it: **Active plans above Desk notes.** In World/WorldColumn.razor and DeskNotesPanel.razor, keep pending requests first. Show each live plan of the selected repository once with title, state and a link to select the plan. Put waiting plans first. Omit an empty group. Fold Notes and commit history separately with counts of loaded entries. Keep read failures visible. Preserve open sections on feed updates. Test two repositories, a plan finishing and selection from the Desk. Check the quiet Desk and a Desk with long notes and pending work.
>
> This is step SAL-PL-40a of the plan in docs/salon/plans/SAL-PL-40-desk-and-plan-status.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `SAL-PL-40a` is built and ticked in the plan. The build passes, and all 3251 `Salon.UI.Tests` pass under the check's filter (slow, process, live and flaky tiers were left out). Earlier selected `Salon.Core.Tests` also passed (29). I did not run the whole suite.  **What changed** - The Desk's column now shows, in order: what waits on you, **Active plans**, then folded **Notes** and **Commits**. - Each fold shows a count of loaded entries and stays open over feed updates, separately for each Desk. A reload closes them. - A notes read failure shows without opening anything. - The plan headings are used as titles. There are no short titles or next-step text, which belong to SAL-PL-40b and SAL-PL-40c. - I added a `busy-desk` mock scene and tests, and updated `docs/salon/manual/page.md` and `docs/salon/design.md` section 3.  **How I read "each live plan once"** A plan already under "Waiting on you" is not repeated under "Active plans", so no request is hidden. Within "Active plans", those that ask something of you or hold something waiting come first. The "Plans" figure still counts every live plan.  **What I looked at in the browser**  \| Scene (Desk in `/list`) \| Views \| Steps and result \| \|---\|---\|---\| \| `swarm` (quiet Desk) \| light and dark, 1280 × 720 and 390 × 844 \| No empty plan, notes or commit groups. \| \| `busy-desk` \| light 1280 × 720 \| Notes opened by click and by Enter and Space. Commits opened by Tab then Space. Groups in the right order. \| \| `busy-desk` \| dark 1280 × 720 \| Shift+Tab to a plan link and Enter selected the plan. \| \| `busy-desk` \| dark 390 × 844 \| Notes and Commits opened; long notes and commits wrap. \| \| `busy-desk` \| light 390 × 844 \| Clicking a plan link selected the plan. \|  At 390 wide the column sits beside the list, so you scroll sideways to reach it, as before.  **Not looked at** - **In the browser:** a notes read failure, two repositories, and a plan finishing. All three are covered by component tests only. - **Folds:** open folds in light at 390 wide or in dark at 1280 wide, keyboard opening at 390 wide, and opening Commits by click at 1280 wide.  **One gap for later:** a failed commit history read still isn't reported, because the feed gives no error for it. This step did not change that. | 235956 | aa1d50ba |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.Engine.Tests.DriverSourceControlSourceTests.Only_the_…` | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: `SAL-PL-40a` is built and ticked in the plan. The build passes, and the check that failed last time is fixed.  **The fix since the last attempt:** a mock commit subject in `src/Salon.Mock/Scenes.cs` began with `salon: `, which only the source control implementations may write. I removed that prefix.  **Tests:** after the fix I ran the source-rule and Desk column tests, and all selected tests passed, including the one that had failed. I did not rerun the whole suite. In the last check run, before the fix, it was the only failure. The slow, process, live and flaky tiers were not run.  **What changed** - The Desk's column now shows, in order: what waits on you, **Active plans**, then folded **Notes** and **Commits**. - Each fold shows a count of loaded entries and stays open over feed updates, separately for each Desk. A reload closes them. - A notes read failure shows without opening anything. - The plan headings are used as titles. There are no short titles or next-step text, which belong to `SAL-PL-40b` and `SAL-PL-40c`. - I added a `busy-desk` mock scene and tests, and updated `docs/salon/manual/page.md` and section 3 of `docs/salon/design.md`.  **How I read "each live plan once":** a plan already under "Waiting on you" is not repeated under "Active plans", so no request is hidden. Within "Active plans", those that ask something of you or hold something waiting come first. The "Plans" figure still counts every live plan.  **What I looked at in the browser** (select the Desk in `/list`)  \| Scene \| Views \| Steps and result \| \|---\|---\|---\| \| `swarm` (quiet Desk) \| light and dark, 1280 × 720 and 390 × 844 \| No empty plan, notes or commit groups. \| \| `busy-desk` \| light 1280 × 720 \| Notes opened by click, Enter and Space. Commits opened by click, and by Tab then Space. Groups are in the right order. \| \| `busy-desk` \| dark 1280 × 720 \| Shift+Tab to a plan link, then Enter, selected the plan. \| \| `busy-desk` \| dark 390 × 844 \| Notes and Commits opened; long notes and commits wrap. \| \| `busy-desk` \| light 390 × 844 \| Clicking a plan link selected the plan. \|  Only the click on Commits and the closed Desk in light at 1280 × 720 were looked at after the fix. The other views date from the previous attempt, and the only change since is the shorter mock commit subject. At 390 wide the column sits beside the list, so you scroll sideways to reach it, as before.  **Not looked at** - **In the browser:** a notes read failure, two repositories and a plan finishing. All three are covered by component tests only. - **Folds:** open folds in light at 390 wide or in dark at 1280 wide, and opening them by keyboard at 390 wide.  **One gap for later:** a failed commit history read still isn't reported, because the feed gives no error for it. This step did not change that. | 34969 | b56dca31 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Change matches SAL-PL-40a and is ticked whole   The Desk column now shows, in order: the .talk waits, then the waiting list, then "Active plans", then the Notes fold, then the Commits fold. Active plans lists live plans that are not already in the waiting list. Each shows its heading as a button that selects it, plus its state badge. Plans with AsksYou, WaitsInside or WaitingFor come first. The group is left out when it is empty. Each fold counts the entries loaded. Open state is kept in WorldColumn._unfolded, keyed by fold and Desk node id, so feed updates keep it and each Desk has its own. A notes read failure renders its alert outside any fold. Tests cover two repositories, a plan finishing, selection from the Desk, the order, the omitted group, the counts, the read failure and folds that stay open over an update. Each test would fail if the change were undone. The page.md and design.md §3 edits match the code. - note: Looked at busy-desk, 1280×720, light and dark   I built, then looked at the busy-desk scene. Light, closed: the choice, the waiting list (DEM-PL-2 with a Not approved badge), Active plans (DEM-PL-3 Running and Waiting on you before DEM-PL-1 Running), then ▸ Notes 12 and ▸ Commits 30. Dark: I opened both folds by click and scrolled. Long notes wrap inside the column. I did not repeat the 390-wide or keyboard walks, which the author reports. - follow-up: Fold arrow is part of the button's spoken name   `.column .fold-head::before { content: "▸" }` in salon.css adds the arrow to the accessible name: look lists the buttons as "▸ Notes 12" and "▸ Commits 30". aria-expanded already gives the state. This copies the existing `.transcript summary::before`, so I have not failed it. For both rules, `content: "▸" / ""` would keep the arrow out of what is spoken. - follow-up: An empty notes file still shows a Notes heading   When DeskNotesView has no entries, DeskNotesPanel still draws "Notes" and "No notes yet.", unfolded. The step's "omit an empty group" reads most naturally as the plans group, which is omitted. Commits are already omitted at zero. A quiet Desk in a real repository will still show the notes heading, so whether it should go is a choice for the person. | 84020 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `931B679BB9275B8B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.Engine.Tests.DriverSourceControlSourceTests.Only_the_…`. It was run twice: Salon.Engine.Tests.DriverSourceControlSourceTests.Only_the_source_control_implementations_write_salons_mark_on_a_commit alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,895 tests passed

## Tool calls

- implement attempt 1: `build` 4, `test` 3, `report` 1, `look` 16, `plan_step` 1, 2 refused
- implement attempt 2: `build` 1, `test` 1, `look` 4
- review attempt 1: `build` 1, `look` 2

## Session compressions

- implement attempt 1: 1

## Loops

- check back to implement, iteration 1

## Friction

- refused: implement attempt 1: `look` refused 2 times: "Step 1: `do` is missing."
- nothing new: implement attempt 2: changed no file that its earlier attempts had not; 34969 weighted tokens
- review finding: review attempt 1: passed with findings: "- note: Change matches SAL-PL-40a and is ticked whole   The Desk column now shows, in order: the .talk waits, then the waiting list, then "Active plans", then the Notes fold, then the Commits fold. Active plans lists live plans that are not already in the waiting list. Each shows its heading as a button that selects it, plus its state badge. Plans with AsksYou, WaitsInside or WaitingFor come first. The group is left out when it is empty. Each fold counts the entries loaded. Open state is kept in WorldColumn._unfolded, keyed by fold and Desk node id, so feed updates keep it and each Desk has its own. A notes read failure renders its alert outside any fold. Tests cover two repositories, a plan finishing, selection from the Desk, the order, the omitted group, the counts, the read failure and folds that stay open over an update. Each test would fail if the change were undone. The page.md and design.md §3 edits match the code. - note: Looked at busy-desk, 1280×720, light and dark   I built, then looked at the busy-desk scene. Light, closed: the choice, the waiting list (DEM-PL-2 with a Not approved badge), Active plans (DEM-PL-3 Running and Waiting on you before DEM-PL-1 Running), then ▸ Notes 12 and ▸ Commits 30. Dark: I opened both folds by click and scrolled. Long notes wrap inside the column. I did not repeat the 390-wide or keyboard walks, which the author reports. - follow-up: Fold arrow is part of the button's spoken name   `.column .fold-head::before { content: "▸" }` in salon.css adds the arrow to the accessible name: look lists the buttons as "▸ Notes 12" and "▸ Commits 30". aria-expanded already gives the state. This copies the existing `.transcript summary::before`, so I have not failed it. For both rules, `content: "▸" / ""` would keep the arrow out of what is spoken. - follow-up: An empty notes file still shows a Notes heading   When DeskNotesView has no entries, DeskNotesPanel still draws "Notes" and "No notes yet.", unfolded. The step's "omit an empty group" reads most naturally as the plans group, which is omitted. Commits are already omitted at zero. A quiet Desk in a real repository will still show the notes heading, so whether it should go is a choice for the person."

## Files reported changed

- `docs/salon/design.md`
- `docs/salon/manual/page.md`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/World/CommitHistory.razor`
- `src/Salon.UI/World/DeskNotesPanel.razor`
- `src/Salon.UI/World/Fold.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/CommitHistoryTests.cs`
- `tests/Salon.UI.Tests/DeskNotesPanelTests.cs`
- `tests/Salon.UI.Tests/DirectionTests.cs`
- `tests/Salon.UI.Tests/WorldColumnTests.cs`
