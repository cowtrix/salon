---
plan: SAL-PL-44
outcome: landed
approved: 2026-12-16T06:36:16Z
ended: 2026-12-17T04:04:23Z
branch: sal/pl-44
into: main
base: d388adc3b45c6c1ce0df673d86569c9a7eebb575
tokens: 9010408
budget: 11476729
---

# Plan SAL-PL-44

Landed: its last gate, w, landed in main. At that landing these waited on the person to be marked done: SAL-PL-44x, SAL-PL-44y.

## Steps

- **a** **Read Specialist definitions.** In Salon.Core define the shared Specialist definition under `docs/salon/specialists/<name>.json` and resolve the parent, goal, named territory, workflows, rights, default listeners and cap against repository configuration. In Salon.Engine read committed definitions from the repository branch. Diagnose an unknown scope, duplicate identity, nested Specialist or grant beyond the Desk without breaking other definitions. Exercise valid siblings with overlapping territory and invalid definitions through loading. Update manual/server.md with the format and a Nova example.
  Size: unmarked. SAL-TK-480 (258,821 weighted tokens): merged.
- **b** **Review definition changes.** In Salon.Engine, Salon.Core and Salon.Tools.Mcp let the Desk draft a definition independently through a dedicated reviewed workflow with a final human approval gate. Confine the change to one definition. Validate the proposed grant against the parent again before landing. Prevent ordinary agent edits or an unrelated task from altering definitions. Use the existing proposal and task records to show who requested the change. Test refusal, revision, approval and a stale parent grant. Landing alone starts no Specialist. Update manual/workflows.md and design.md.
  Size: large. SAL-TK-481 (795,409 weighted tokens): merged.
- **c** **Keep activation on this machine.** In Salon.Core and Salon.Engine store local activation by repository and Specialist, the locally accepted definition and a pending difference. Apply reductions immediately, including revoking invalid listeners. Keep expansions, higher caps and new objectives pending explicit local confirmation. Handle mixed changes, removal and replacement safely. Exercise a restart, two independent machine data folders, a declined expansion and a changed definition during confirmation. Update manual/server.md.
  Size: unmarked. SAL-TK-482 (223,015 weighted tokens): merged.
- **d** **Definitions and local authority.** The definition can travel between checkouts without spending tokens or silently increasing authority.
  Landed 2026-12-16T11:18:18Z.
- **e** **Keep Specialist conversations.** In Salon.Engine and Salon.Core use ConversationHost and DeskNotes with separate logs, notes and stable identity per Specialist. Rebuild a lost session from the effective grant, goal, local notes and links to shared plans. Provide standing instructions in Salon.Core/Texts for documenting pending work, reporting gaps and staying available after completion. Exercise two siblings and the Desk with independent histories and a fresh provider session. Keep paid turns disconnected until both limits are checked. Update manual/server.md.
  Size: unmarked. SAL-TK-490 (390,741 weighted tokens): merged.
- **f** **Enforce both spending limits.** In Salon.Core and Salon.Engine extend SpendingLimit and the task records to attribute turns and delegated tasks to their Specialist across retries. Count actual weighted usage once per applicable total. Apply the repository period, no reservation and the rules under Who pays and who can stop it. Check admission before each turn, dispatch and further agent step. Simulate an idle sibling, concurrent tasks, a lowered cap, exhaustion of either limit and renewal without resetting a task budget. Update SAL-CN-4 and manual/server.md.
  Size: large. SAL-TK-491 (440,591 weighted tokens): merged.
- **g** **Resolve local listener edits.** In Salon.Core and Salon.Engine match intrinsic and custom listeners using the event table under What earns a turn. Allow in-scope local edits by the Specialist, Desk and person. Preserve valid local changes across default updates. Show effective rules, origin and last editor. Reuse the definition workflow to promote selected edits. Verify isolation across machines, rejection of intrinsic removal and out-of-scope watches, and no duplicate match after promotion. Update manual/server.md.
  Size: unmarked. SAL-TK-493 (394,150 weighted tokens): merged.
- **h** **Collect committed changes and events.** In Salon.Engine read Salon outcomes and committed revisions through the source control abstraction. Extend both adapters and their contract tests only where needed. Keep a durable per-Specialist cursor and batch of reasons. Start from the activation inventory. Cover changes made while offline, multiple commits between looks, a rename out of scope, repeated observations, own-task and path matches for the same landing, a branch switch and a missing baseline. Exclude uncommitted edits. Provide a preview and manual rescan without running a model. Update manual/server.md.
  Size: large. SAL-TK-494 (385,599 weighted tokens): merged.
- **j** **Event preview and spending limits.** Inspect how one matching batch is formed and how local activation and spending constrain turns.
  Landed 2026-12-16T13:01:13Z.
- **k** **Allocate workflow addresses.** In Salon.Core, Salon.Engine and Salon.Tools.Mcp bind requests to validated workflow capabilities. Use Catalogue.Mint in the main checkout for new concepts, retain existing task and plan allocation, record each issued address on the task and supply the address to the writer. Test concurrent requests from linked branches, recovery and retries, an existing concept edit and a refused PL request through docs before allocation. Update SAL-CN-1 and manual/workflows.md.
  Size: unmarked. SAL-TK-496 (495,126 weighted tokens): merged.
- **m** **Constrain delegated task writes.** In Salon.Core and Salon.Engine define a Specialist task's effective permissions. Preserve SAL-CN-8 for ordinary plan tasks. For delegated work enforce the parent, Specialist, workflow, applicable plan and protected path constraints together. Reject empty authority before minting. Check actual changed paths through tools, review, retry and merge. Test a narrow workflow under a broad grant, the reverse, and revoked authority before landing. Update SAL-CN-2, SAL-CN-8 and manual/workflows.md.
  Size: large. SAL-TK-498 (808,351 weighted tokens): merged.
- **n** **Dispatch authorised tasks once.** In Salon.Engine, Salon.Cli and Salon.Tools.Mcp expose independent dispatch to Specialists. Use existing task starts and record the dispatch identity before launching. Reconcile interrupted starts against the task log. Enforce local state, both spending limits and effective grants. Require human approval of landing and deny Specialist approval tools. With stand-ins show one task after a repeated call or interrupted start, overlapping siblings following normal conflict handling, and no task for a forbidden workflow. Update manual/commands.md and manual/server.md.
  Size: large. SAL-TK-500 (468,052 weighted tokens): merged.
- **p** **Route escalations through Specialists.** In Salon.Core, Salon.Engine and Salon.Tools.Mcp extend the SAL-CN-3 route for commissioned work. Preserve the plan owner first where present. Carry evidence through the Specialist to the Desk and person. Pass on unanswered matters when a turn fails or cannot run. Prevent stale intervention after a matter passes up or the person acts. Update standing texts, SAL-CN-3 and SAL-CN-12. Exercise both routes and the two Nova judgement cases under How far may it act on its own using simulated tools and evaluation cases in Salon.Eval. Verify case loading without live spend.
  Size: large. SAL-TK-502 (706,649 weighted tokens): merged.
- **q** **Run a turn for pending reasons.** In Salon.Host, Salon.Cli and Salon.Engine connect the event feed to the conversation runner through the server's command boundary. Serialise turns per Specialist. Give one turn for all pending reasons, retaining later arrivals. Hold paused or limited work without losing events. Reconcile a restart, expose failed turns for retry without a busy loop and prevent self-wakes from notes. Exercise activation, an answer during a turn, a declined task, a completed objective and a later external commit through the server with stand-ins. Update manual/server.md.
  Size: large. SAL-TK-503 (658,938 weighted tokens): merged.
- **r** **Bounded autonomous dispatch.** A Specialist can pursue work through review and escalate uncertainty. The person controls landing.
  Landed 2026-12-16T23:20:53Z.
- **s** **Guard pause and archive.** In Salon.Core, Salon.Engine and Salon.Host expose pause, resume, rescan, archive and the reasons a move is unavailable. Serialise archive confirmation with new work. Refuse while a turn or SAL-CN-5 task runs. Check that pause leaves running tasks alone, cancellation changes nothing, a pending human gate remains usable and archived agents cannot wake or dispatch. Update manual/server.md.
  Size: unmarked. SAL-TK-506 (499,553 weighted tokens): merged.
- **t** **Show Specialists and their work.** In Salon.Host, Salon.UI, Salon.Mock and their tests expose direct children of the Desk on the plane and list. Use the persistent agent mark and keep conversations in the command bar under design.md. Show goal, plans, progress, local notes, task links, reasons, spend and questions. Keep drawing in Plane. Verify selection, return navigation, sibling isolation and a question passed to the Desk on narrow and wide views. Update manual/page.md and design.md.
  Size: large. SAL-TK-511 (989,131 weighted tokens): merged.
- **u** **Operate Specialists from the page.** In Salon.Host, Salon.UI and Salon.Mock expose definition review, separate Activate, local grant comparison, listener inspection, edit, promotion and preview, Pause, Resume, Rescan and Archive. Use a named confirmation modal for Archive and surface a racing refusal. Keep conversations in the command bar under design.md. Through page tests and mock walks exercise keyboard cancellation, local confirmation of a mixed grant, a blocked archive and a successful archive. Update manual/page.md.
  Size: large. SAL-TK-512 (642,187 weighted tokens): merged.
- **v** **Rehearse Nova migration offline.** In tests/Salon.Engine.Tests and tests/Salon.Host.Tests drive the real orchestration with simulated source control and providers using the two Nova sources as the scenario. Start inactive. Activate, batch two source edits, dispatch a permitted docs change once, wait at human approval and handle the outcome. Verify a new concept receives one CN address and an existing one keeps its address. Decline a second change and check no automatic resubmission. In manual/server.md add a section headed "Migration trial" with setup, expected evidence, recovery and stop instructions. Run the first tier and relevant process tests under AGENTS.md. Report results and untested cases.
  Size: unmarked. SAL-TK-513 (403,154 weighted tokens): merged.
- **w** **Specialist controls and Nova rehearsal.** The person can inspect, activate, limit and archive the Specialist before any live trial.
  Landed 2026-12-17T04:04:23Z.
- **x** **Prepare Nova for migration.** Use an installed build containing the final landing. In project-nova confirm the working branch, configure the narrow documentation scope described under What does the person delegate and verify the docs workflow. Have the Desk draft Migration, inspect the paths, listeners and cap, then approve the definition through Nova's own gate. Verify no turn runs on landing. Record the definition revision and preview in Nova. Leave activation for the live trial.
  Not done.
- **y** **Run Nova's first migration.** Explicitly activate Migration on one machine. Check both historical sources against NOV-CN-1 and the current tests. Require a shared migration record with evidence, open questions and next steps. Verify the Specialist asks about unresolved intent rather than commissioning gameplay changes. Inspect the actual docs diff and spend at Nova's gate. Decide the landing separately. Record the task addresses, outcome, remaining gaps and any friction in Nova. Confirm the original plans, code and Unity assets are untouched. Leave archival to the person.
  Not done.

## Mends

- SAL-TK-488: merged.

## Landings

- 2026-12-16T10:14:22Z gate d: approved by cowtrix.
- 2026-12-16T11:10:04Z gate d: approved by cowtrix.
- 2026-12-16T11:18:18Z gate d: landed.
- 2026-12-16T12:59:12Z gate j: approved by cowtrix.
- 2026-12-16T13:00:38Z gate j: checks at 0c5144e0a606. No check was run there. Carried: 'build' passed at 6f0abc63f58b (2 paths changed since); 'test' passed at 6f0abc63f58b (2 paths changed since).
- 2026-12-16T13:01:13Z gate j: landed.
- 2026-12-16T23:09:34Z gate r: approved by cowtrix.
- 2026-12-16T23:20:53Z gate r: landed.
- 2026-12-17T04:04:15Z gate w: approved by cowtrix.
- 2026-12-17T04:04:23Z gate w: landed.

## Carried after taking in

- 2026-12-16T12:59:58Z checks at 0c5144e0a606. No check was run there. Carried: 'build' passed at 6f0abc63f58b (2 paths changed since); 'test' passed at 6f0abc63f58b (2 paths changed since).

## Escalations

Nothing went above the plan's owner.

## Budget

9,010,408 of 11,476,729 weighted tokens used: 8,596,695 by its tasks, 413,713 by its owner's turns.
- Approved with 11,476,729 weighted tokens by cowtrix.

## Friction

- main conflicted with the plan's branch in docs/salon/manual/workflows.md.

By task, as each task's log shows it:

- SAL-TK-480: review finding 1, said 1.
- SAL-TK-481: review finding 1, said 1.
- SAL-TK-482: review finding 1, said 1.
- SAL-TK-488: review finding 1.
- SAL-TK-490: refused 1, review finding 1.
- SAL-TK-491: refused 1, review finding 1.
- SAL-TK-493: refused 1, review finding 1.
- SAL-TK-494: waited 1, review finding 1.
- SAL-TK-496: refused 1, waited 1, review finding 1.
- SAL-TK-498: refused 1, waited 1, review finding 1.
- SAL-TK-500: refused 1, review finding 1.
- SAL-TK-502: waited 1, review finding 1.
- SAL-TK-503: nothing new 1, review finding 1.
- SAL-TK-506: review finding 1.
- SAL-TK-511: refused 2, review finding 1.
- SAL-TK-512: refused 2, review finding 1.
- SAL-TK-513: nothing new 1, review finding 1.

Said by agents, in their own words:

- SAL-TK-480 implement attempt 1:
  > salon's read_file tool was refused: "requires approval, and this session has no approval surface", and said anything else needing approval would be refused too. It was my first read, of the plan file. I used the built-in Read tool instead, which worked. Cost: one call. Offering only read tools that are granted would spare it.
- SAL-TK-481 implement attempt 1:
  > mcp__salon__edit_file was denied ("requires approval, and this session has no approval surface"), so I edited with the built-in Write and Edit tools within the step's paths. It cost a few calls. Granting edit_file to the implement step would have spared it.
- SAL-TK-482 implement attempt 1:
  > salon's read_file and search_files were refused with "requires approval, and this session has no approval surface", though name_task, build and test ran. The built-in Read and Grep worked. Cost: four wasted calls and a doubt whether the step could be done. Allowing salon's read tools, or not offering them, would spare it.
