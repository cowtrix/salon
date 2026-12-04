---
plan: SAL-PL-15
outcome: finished
approved: 2026-12-03T23:04:12Z
ended: 2026-12-04T14:59:26Z
branch: sal/pl-15
into: main
base: 0947940de6070cbbbe89f24ce3d3fd475baf23cc
tokens: 3642741
budget: 4418758
---

# Plan SAL-PL-15

Finished: its last gate, g, landed in main.

## Steps

- **a** **Salon counts friction.** SAL-PL-15a defines, in a new `src/Salon.Core/Friction.cs`, the friction item and a pure function from a task's log and workflow to its items, for every kind under "What salon counts" (`refused` from `ToolCallRefused`); `SummaryWriter` writes `## Friction` in every task summary, one line an item over the part `Process` covers, or "None the log has.", naming failed tests of `passed unchanged` through the check's report reader; sections 8 and 14 of `docs/salon/design.md` say so; tests in `Salon.Core.Tests` cover each kind and the log just short of each threshold, and in `Salon.Engine.Tests` the section.
  Size: large. SAL-TK-178 (738,734 weighted tokens): merged. SAL-TK-181 (74,717 weighted tokens): ended unmerged. It was declined. SAL-TK-182 (131,988 weighted tokens): merged.
- **a.1** **Salon counts friction.** SAL-PL-15a defines, in a new `src/Salon.Core/Friction.cs`, the friction item and a pure function from a task's log and workflow to its items, for every kind under "What salon counts" (`refused` from `ToolCallRefused`); `SummaryWriter` writes `## Friction` in every task summary, one line an item over the part `Process` covers, or "None the log has.", naming failed tests of `passed unchanged` through the check's report reader; tests in `Salon.Core.Tests` cover each kind and the log just short of each threshold, and in `Salon.Engine.Tests` the section.
  Done, and by no task of the plan.
- **a.2** sections 8 and 14 of `docs/salon/design.md` say that salon writes `## Friction` in every task summary and what it counts.
  SAL-TK-181: ended unmerged. It was declined. SAL-TK-182: merged.
- **b** **The harness's refusals are logged.** Dropped by choice 120 of SAL-TK-145.
  Dropped.
- **c** **Agents can report friction.** A tool `report_friction`, taking one text, is a right held by every authoring and reviewing step; `PromptBuilder` gives such a step the paragraph under "The words" from a new file in `src/Salon.Core/Texts`; `StepTools` records a new event with step, attempt and text, and refuses an empty text, one over 600 characters and a third call in an attempt; no step fails, is sent back or is asked again for not calling it; `Friction` lists each as kind `said`, and the task summary quotes them under `## Friction` apart from what salon counted; tests cover who is offered the tool, each refusal, the prompt and the summary.
  Size: unmarked. SAL-TK-196 (443,305 weighted tokens): merged.
- **d** **Friction is listed across tasks.** `Salon.Engine` defines one reader of the items of every task `TaskArchive` has on this machine, newest first, which skips a log it cannot read and says which; `salon friction` prints them with task, step, kind and text, and says that only this machine's tasks are listed; `PlanSummary` adds under its `## Friction` the counts by kind for each of the plan's tasks and quotes what their agents said, and says "None the plan's log has." only where neither has anything; R3 and R6 in `docs/salon/plans/desk_and_dogfooding_plan.md` are marked as taken up by SAL-PL-15 and R5 is left; tests cover the reader, the command and the plan summary.
  Size: unmarked. SAL-TK-190 (342,457 weighted tokens): merged. SAL-TK-197 (111,273 weighted tokens): merged.
- **d.1** **Friction is listed across tasks.** `Salon.Engine` defines one reader of the items of every task `TaskArchive` has on this machine, newest first, which skips a log it cannot read and says which; `salon friction` prints them with task, step, kind and text, and says that only this machine's tasks are listed; `PlanSummary` adds under its `## Friction` the counts by kind for each of the plan's tasks, and says "None the plan's log has." only where neither has anything; R3 and R6 in `docs/salon/plans/desk_and_dogfooding_plan.md` are marked as taken up by SAL-PL-15 and R5 is left; tests cover the reader, the command and the plan summary.
  Done, and by no task of the plan.
- **d.2** `PlanSummary` quotes under its `## Friction` what the agents of the plan's tasks said.
  SAL-TK-197: merged.
- **e** **The Desk reads friction.** `Desk.cs` defines a tool `list_friction`, over the reader of SAL-PL-15d, giving at most the newest 50 items and saying how many are left out; `task_status` gives the task's items, review findings among them; salon's report on a task the Desk dispatched says how many items it has; the standing text holds the paragraph under "The words"; friction alone gives the Desk no turn; tests cover each.
  Size: small. SAL-TK-199 (336,604 weighted tokens): merged.
- **f** **The page shows friction.** A task's details have a disclosure "Friction" with its items, absent where there are none, and a page "Friction" at `/friction`, linked in the sidebar as Usage is, lists the items of the shown repository's tasks newest first, each leading to its task, with how often each check and test is under `passed unchanged`; neither carries a sentence of explanation; `Salon.Mock` has scenes with items and with none; tests are in `Salon.UI.Tests`, and the step looks at both pages, light and dark.
  Size: unmarked. SAL-TK-200 (882,240 weighted tokens): merged.
- **g** The person checks `## Friction` in a new task summary, the output of `salon friction` on this machine's logs, including whether the trouble of SAL-TK-136 and SAL-TK-127 shows in it, and the page, and decides whether the thresholds make a list worth reading.
  Landed 2026-12-04T14:59:26Z.

## Mends

- SAL-TK-188: merged.
- SAL-TK-201: merged.

## Landings

- 2026-12-04T14:59:24Z gate g: approved by cowtrix.
- 2026-12-04T14:59:26Z gate g: landed.

## Escalations

- Task `SAL-TK-181` (Design doc: summaries record friction): escalated. It stopped at step `implement`, which gave as its reason: "No loop to retry" Its last attempt said: "scope violation: docs/salon/design.md" It changed no files. It used 74717 tokens.
  It went as far as the user.
  The plan's owner passed it up, saying: "a.2 only edits docs/salon/design.md. Plan tasks run `reviewed`, whose implement step may write only src/** and tests/**, so it was discarded as a scope violation; SAL-TK-178 stopped on this too. Tried: a split into a.2, a brief, one retry (after a usage limit). More retries won't help. Needs a docs-capable workflow for a.2, or the text written outside the plan and a.2 dropped. c, d wait on a; d's edit to desk_and_dogfooding_plan.md will likely hit the same."
  The Desk passed it up, saying: "Don't retry: a salon fault. Plan tasks run `reviewed`, which writes only src/** and tests/**, whatever the plan's territory says. To unblock, write design.md §8 and §14 and tick a.2 by hand on sal/pl-15, then end SAL-TK-181. Fix salon before PL-15d (it edits a plan doc) or any PL-18 step that edits design.md."
- The plan has used 3567031 weighted tokens of its budget of 3518758: 3173369 by its tasks and 393662 by your turns. Each of its tasks stops before its next agent step, and no step starts, until the budget is raised. Raising it is the user's to do, with `salon plan budget`, and you have no tool for it.
  It went as far as the Desk.
  The plan's owner passed it up, saying: "SAL-PL-15 has used 3,565,434 of 3,518,758 weighted tokens, so its tasks and steps are stopped, and I have no tool to raise it. Left: step f (the friction page, a large step with a UI look, not yet merged), then gate g and the landing. Steps a to e are merged. I suggest adding about 800,000; that is my rough estimate for f with its review plus owner turns and a possible mend, not a measured figure."

## Budget

3,642,741 of 4,418,758 weighted tokens used: 3,217,791 by its tasks, 424,950 by its owner's turns.
- Approved with 3,078,758 weighted tokens by cowtrix.
- 440,000 weighted tokens added by cowtrix.
- 400,000 weighted tokens added by the Desk.
- 500,000 weighted tokens added by cowtrix.

## Friction

- Task SAL-TK-181 ended unmerged.
- The budget was added to.
- main conflicted with the plan's branch in src/Salon.Engine/Driver.cs, src/Salon.Engine/PlanBranches.cs.
- The budget was added to by the Desk.
- The check 'process' failed for the landing at gate g. It failed twice: the second run ran Salon.Host.Tests.ServeCommandTests.A_scene_that_is_not_one_is_named_with_the_scenes_there_are alone.
- The budget was added to.
