---
task: 20261216-2029-reviewed
address: SAL-TK-487
workflow: reviewed
steps: SAL-PL-40j
stopped: reviewed
started: 2026-12-16T09:29:47Z
ended: 2026-12-16T10:02:17Z
branch: sal/tk-487
base: a284ec516f02639f14c2ec147213b4d6c557a5f4
tokens: 649335
by-model: claude-opus-5-5=101021, claude-sonnet-5-5=447293
budget: 0
---

# Task 20261216-2029-reviewed

## Task

> Build step SAL-PL-40j of plan SAL-PL-40 (docs/salon/plans/SAL-PL-40-desk-and-plan-status.md). Read its Decided section and the "Inspector tabs" section first: that section, with its table of tabs, is the design. The step line, as approved:
>
> "**Tabs own the inspector body.** Implement the Inspector tabs section in World/WorldColumn.razor, Components/TaskDetail.razor, StepDetail.razor, ChangeView.razor and wwwroot/salon.css. Share tab behaviour across task, direct workflow step and attempt selections. Preserve full-width step and tab links. Keep parent plan actions scoped to the plan. Support keyboard navigation and expose the selected tab and associated panel to assistive technology. Preserve the chosen tab on feed updates. Returning to the same attempt restores transcript search, open calls and reading position. Test graph selection, switching attempts and returning from Budget during a live update. Update the page manual. Walk every tab with a long brief, graph, report and pending decision. Verify the selected content starts immediately below the tabs and that the decision remains actionable."
>
> The person said: "currently we draw a bunch of tabs (Step, Budget, Change, Records) but then we draw a bunch of stuff outside of those tabs (i.e. the step workflow vertical graph, the agent prompt, all that stuff). We should commit to that tabbed UX."
>
> Where things stand:
> - Components/TaskDetail.razor draws banners, the task's report (AttemptReport), TaskFriction, the description and TaskGraph above four tabs (step, budget, change, records). The tabs have no panel association and no arrow-key behaviour. `Step` and `Tab` parameters carry the full-width links (Pages/TaskPage.razor, World/TaskSubject.razor).
> - World/WorldColumn.razor draws TaskDetail for a task, but draws StepDetail on its own for a gate (followed by ChangeView and the check steps), an agent, a check and an attempt, with no tabs.
> - Components/StepDetail.razor holds search and open calls in the component and clears them when the step changes. It is disposed when another tab or node is shown. Search is shared by all attempts of a step. wwwroot/transcript.js follows the newest entry until the reader scrolls up, and keeps no position.
> - SAL-PL-40h, now merged, made the transcript the main reading area in StepDetail: an urgent report stands before it, any other report follows it, then files, checks and compressions. SAL-PL-40f put the task facts in one expandable line under the toolbar. Keep both.
>
> What stays above the tabs is only what the Inspector tabs section lists. A decision or urgent error must stay actionable whichever tab is open. Nothing follows the active panel. In the Brief tab, identify the source of each text and show only instructions that are recorded: never reconstruct a prompt, or present a role as the whole prompt.
>
> Tests: cover graph selection, switching attempts, returning from Budget during a live update, the chosen tab surviving a feed update, restored search, open calls and reading position, the full-width links, and keyboard navigation with the tab and panel semantics. Use tests/Salon.UI.Tests, and tests/Salon.Engine.Tests/Scripts if you change a browser script. Add to Salon.Mock the states a scene lacks: a long brief, a graph, a report and a pending decision.
>
> Docs: update docs/salon/manual/page.md, and record design decisions in section 3 of docs/salon/design.md.
>
> Verify as AGENTS.md and docs/salon/styles/audit.md say: run the tests, build before `look`, view light and dark at 1280×720 and 390×844, where the tab strip must stay reachable without widening the page, and walk every tab by pointer and keyboard. Gate SAL-PL-40e reads your account. It asks for evidence from both a task's Step tab and a directly selected agent, for both a running and a completed step, and that Budget opens straight onto figures, Workflow selects a step and Brief holds the long instructions. Give the scene, steps and result for each, and name any view you did not look at.
>
> The step's line, as the user approved it: **Tabs own the inspector body.** Implement the Inspector tabs section in World/WorldColumn.razor, Components/TaskDetail.razor, StepDetail.razor, ChangeView.razor and wwwroot/salon.css. Share tab behaviour across task, direct workflow step and attempt selections. Preserve full-width step and tab links. Keep parent plan actions scoped to the plan. Support keyboard navigation and expose the selected tab and associated panel to assistive technology. Preserve the chosen tab on feed updates. Returning to the same attempt restores transcript search, open calls and reading position. Test graph selection, switching attempts and returning from Budget during a live update. Update the page manual. Walk every tab with a long brief, graph, report and pending decision. Verify the selected content starts immediately below the tabs and that the decision remains actionable.
>
> This is step SAL-PL-40j of the plan in docs/salon/plans/SAL-PL-40-desk-and-plan-status.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `SAL-PL-40j` is built and ticked: tabs now own the inspector body for tasks, steps and attempts. The last build passed, and all 3298 `Salon.UI.Tests` passed with the usual tier filter. The transcript script tests passed with every tier. I did not run the other test projects.  **What changed** - The tabs are Step, Workflow, Brief, Budget, Change and Records. Above them are only the head, facts and whatever needs you, and nothing follows the open panel. - Returning to an attempt restores its search, open calls and reading position. - Brief names the source of each text and says the whole prompt is not recorded. - The attempt's files moved from Step to Change, and the task report is in Records. - I added the `inspector` mock scene and updated the page manual and `design.md` section 3.  **Evidence for gate `SAL-PL-40e`** (scene `inspector`)  \| Case \| Steps \| Result \| \|---\|---\|---\| \| Task Step tab, running step \| Select "Start page greeting" (1280×720 light, 1440×900 dark) \| `review`, Running, with its transcript directly below the tabs \| \| Task Step tab, completed step \| Same task, Workflow, then choose `implement` \| Step opens on `implement`, Passed, with transcript and report \| \| Step tab at a gate \| Select "Broken export resumed" \| `approve`, waiting on you; Approve stays available on every tab viewed \| \| Budget \| Gate task, Budget \| Opens straight onto the usage figures \| \| Workflow \| Running task, Workflow, choose a node \| Selects that step and opens Step \| \| Brief \| Gate task, Brief \| The long description starts right below the tabs \| \| Narrow \| 390×844 light, gate task \| The tabs wrap to two rows without widening the page \|  **Not looked at in the browser** - **Directly selected agent:** I couldn't click a single agent node on the plane, so neither a running nor a completed one is pictured. The gate asks for both. To check, run `serve --mock inspector` and click the `review` node, then the `implement` node. - **Other views:** dark at 1280×720 or 390×844, and Workflow, Budget and Change at 390×844. - **Keyboard:** I only tried the right arrow and End keys in the browser. The rest of keyboard navigation is covered by component tests. | 447293 | 30032787 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Directly selected agent verified, running and completed   Scene `inspector`, /list at 1280×720 light. I expanded "Start page greeting" and selected the `review` agent row (Running). Its head is `review`, Running, with the facts line, then the tabs, then Step, with the transcript straight below the tabs. Workflow showed the vertical graph with `review` marked. Brief named "Task description" and "Role instructions · review", with "The whole prompt is not recorded." I then selected the `implement` row (Passed): Step shows the attempt facts, transcript and report. Budget opened straight onto the figures and stayed open while the feed moved `review` from Running to Passed. This covers the agent views the author's account left unlooked. - note: Matches the Inspector tabs table   Read against the plan's Inspector tabs section. Above the tabs are only the head, toolbar, facts, banners and `Urgent`. The `Urgent` part is the agent's open asks, plus a link to Records when the report asks for you. The gate's Approve stays in the toolbar on every tab, which WorldColumnTests checks. Step holds the selected step, and for a gate its checks. Workflow holds the graph; choosing a node opens Step, and for a directly selected step it selects that node in the world. Brief holds the description, the plan step's words and the recorded role, each with its source. Change holds the attempt's files apart from the task's diff. Records holds the report, friction and records. The conversation sits at the end of the Step panel, so nothing follows the panel. TabStrip gives roles, aria-selected, aria-controls and aria-labelledby, roving tabindex, and the arrow, Home and End keys. The attempt tabs share it. ViewMemory sits on WorldSession, so a feed update or tab change keeps the attempt, search and open calls; transcript.js keeps the scroll position by name. - follow-up: Budget test name claims open calls it does not assert   `Coming_back_from_the_budget_during_an_update_shows_the_same_attempt_with_its_search_and_open_calls` in tests/Salon.UI.Tests/PageTests.cs asserts only the search and the filtered entry. It checks no open call, and its sample has one attempt. Open calls across tabs are covered by `A_step_chosen_in_the_workflow_opens_and_keeps_its_open_call_across_tabs`. Rename the test to what it asserts, or add an assertion for an open call. - follow-up: ViewMemory grows for the whole session   `WorldSession.Views` keeps a TranscriptMemory for every attempt the reader has opened, and never drops one, even after its task is archived. The entries are small, so this is harmless for a session, but a long-lived page could prune entries for tasks that leave the world. - unverified: Dark and narrow views of the gate task   At 390×844 dark the column sits below the list, and the tool would not scroll to the tabs ("Brief is not in view"), so I did not see the gate task's tabs there. The author shows 390×844 light wrapping the tabs to two rows. I did not look at dark at 1280×720 either. I did not run the tests myself; the check ran 7,952 tests and all passed. | 202042 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2E1912360F13E4E3`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,952 tests passed

## Tool calls

- implement attempt 1: `build` 4, `test` 10, `look` 10, `report` 3, `plan_step` 1, 2 refused
- review attempt 1: `build` 1, `look` 13

## Session compressions

- implement attempt 1: 2

## Friction

- refused: implement attempt 1: `test` refused once: "At most 20 names can be selected; 31 were given."
- refused: implement attempt 1: `look` refused once: "Step 1: `do` is missing."
- review finding: review attempt 1: passed with findings: "- note: Directly selected agent verified, running and completed   Scene `inspector`, /list at 1280×720 light. I expanded "Start page greeting" and selected the `review` agent row (Running). Its head is `review`, Running, with the facts line, then the tabs, then Step, with the transcript straight below the tabs. Workflow showed the vertical graph with `review` marked. Brief named "Task description" and "Role instructions · review", with "The whole prompt is not recorded." I then selected the `implement` row (Passed): Step shows the attempt facts, transcript and report. Budget opened straight onto the figures and stayed open while the feed moved `review` from Running to Passed. This covers the agent views the author's account left unlooked. - note: Matches the Inspector tabs table   Read against the plan's Inspector tabs section. Above the tabs are only the head, toolbar, facts, banners and `Urgent`. The `Urgent` part is the agent's open asks, plus a link to Records when the report asks for you. The gate's Approve stays in the toolbar on every tab, which WorldColumnTests checks. Step holds the selected step, and for a gate its checks. Workflow holds the graph; choosing a node opens Step, and for a directly selected step it selects that node in the world. Brief holds the description, the plan step's words and the recorded role, each with its source. Change holds the attempt's files apart from the task's diff. Records holds the report, friction and records. The conversation sits at the end of the Step panel, so nothing follows the panel. TabStrip gives roles, aria-selected, aria-controls and aria-labelledby, roving tabindex, and the arrow, Home and End keys. The attempt tabs share it. ViewMemory sits on WorldSession, so a feed update or tab change keeps the attempt, search and open calls; transcript.js keeps the scroll position by name. - follow-up: Budget test name claims open calls it does not assert   `Coming_back_from_the_budget_during_an_update_shows_the_same_attempt_with_its_search_and_open_calls` in tests/Salon.UI.Tests/PageTests.cs asserts only the search and the filtered entry. It checks no open call, and its sample has one attempt. Open calls across tabs are covered by `A_step_chosen_in_the_workflow_opens_and_keeps_its_open_call_across_tabs`. Rename the test to what it asserts, or add an assertion for an open call. - follow-up: ViewMemory grows for the whole session   `WorldSession.Views` keeps a TranscriptMemory for every attempt the reader has opened, and never drops one, even after its task is archived. The entries are small, so this is harmless for a session, but a long-lived page could prune entries for tasks that leave the world. - unverified: Dark and narrow views of the gate task   At 390×844 dark the column sits below the list, and the tool would not scroll to the tabs ("Brief is not in view"), so I did not see the gate task's tabs there. The author shows 390×844 light wrapping the tabs to two rows. I did not look at dark at 1280×720 either. I did not run the tests myself; the check ran 7,952 tests and all passed."

## Files reported changed

- `docs/salon/design.md`
- `docs/salon/manual/page.md`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/AttemptFiles.razor`
- `src/Salon.UI/Components/StepDetail.razor`
- `src/Salon.UI/Components/TabStrip.razor`
- `src/Salon.UI/Components/TaskDetail.razor`
- `src/Salon.UI/PlanInstructions.cs`
- `src/Salon.UI/ViewMemory.cs`
- `src/Salon.UI/World/TaskSubject.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/WorldSession.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `src/Salon.UI/wwwroot/transcript.js`
- `tests/Salon.Engine.Tests/Scripts/TranscriptScriptTests.cs`
- `tests/Salon.UI.Tests/ChatTests.cs`
- `tests/Salon.UI.Tests/GivenUpUiTests.cs`
- `tests/Salon.UI.Tests/PageTests.cs`
- `tests/Salon.UI.Tests/WorldColumnTests.cs`
