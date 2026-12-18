---
plan: SAL-PL-49
outcome: landed
approved: 2026-12-18T05:13:15Z
ended: 2026-12-18T08:42:07Z
branch: sal/pl-49
into: main
base: f481a6718ec6a2d367184c17e5f35effda587ba5
tokens: 5622330
budget: 11073940
---

# Plan SAL-PL-49

Landed: its last gate, p, landed in main. At that landing these waited on the person to be marked done: SAL-PL-49q.

## Steps

- **a** **Page rules move to styles/layout.md.** The step creates `docs/salon/styles/layout.md` with every rule about where things appear on the page that `docs/salon/design.md` states: the command bar, the right-hand column, the plane, the list and the toolbar. Each rule is stated as it holds now, without dates or history. Where `design.md` and the code disagree, the code decides, and the step's account says so. The step adds a line to `AGENTS.md` that tells a planner and a reviewer to read `docs/salon/styles/layout.md` before drawing on the page. A reviewer compares the rules of section 3 of `design.md` with the new file.
  Size: unmarked. SAL-TK-550 (557,778 weighted tokens): merged.
- **b** **Concepts and page manual are complete.** The step goes through sections 1 to 4 of `docs/salon/design.md`. Behaviour that salon has now and that no concept or manual page says is added to `docs/salon/concepts/` or `docs/salon/manual/`. The step checks each added statement against the code. The step's account lists each `###` heading of those sections with the home of the heading's content: a named file, or dropped with the reason. `design.md` is not changed.
  Size: large. SAL-TK-552 (807,863 weighted tokens): merged.
- **c** **Manual covers engine and providers.** The step goes through sections 5 to 8, 11, 12, 14 and 16 of `docs/salon/design.md`, leaving out the "Observed" incidents and the unbuilt proposals. Behaviour that salon has now and that no manual page says is added under `docs/salon/manual/`, with new pages `architecture.md` and `evals.md` where no page fits. The step checks each added statement against the code. The step's account lists each `###` heading of those sections with its home or the reason for dropping the content. `design.md` is not changed.
  Size: large. SAL-TK-555 (803,379 weighted tokens): merged.
- **r** **Concepts cover sections 9, 10, 13, 15.** The step goes through sections 9, 10, 13 and 15 of `docs/salon/design.md`, leaving out the unbuilt proposals. Behaviour that salon has now and that no concept or manual page says is added to `docs/salon/concepts/` or `docs/salon/manual/`. The step checks in particular the Specialist's grant against section 10 and `docs/salon/concepts/`, the addresses of section 15 against `docs/salon/concepts/SAL-CN-1-address.md`, and the page's render mode of section 13 against `docs/salon/manual/page.md`. The step checks each added statement against the code. The step's account lists each `###` heading of those sections with its home or the reason for dropping the content. `design.md` is not changed.
  Size: unmarked. SAL-TK-557 (464,209 weighted tokens): merged.
- **d** **Draft the friction summaries.** The step writes `reports/frictions/<yyyymmdd-hhmm>-<slug>/summary.md`, one for each day or session in which an incident of `docs/salon/design.md` arose. Every "### Observed:" section, and any section elsewhere in the file that tells an incident with a proposal, is under the `## Friction` heading of one of those summaries. Each entry keeps what happened, the person's quoted words with their dates, the proposal, and any "Built" or "Decided" line. A reviewer counts the incidents of `design.md` against the entries.
  Size: large. SAL-TK-551 (424,099 weighted tokens): merged.
- **e** **Move the friction summaries into tasks.** Move each folder of `reports/frictions/` to `docs/salon/tasks/`, commit the move, and mark the step done.
  Done, and by no task of the plan.
- **f** **Unbuilt proposals and research leave.** The step goes through every section of `docs/salon/design.md`, leaving out the incidents that `SAL-PL-49d` moves. Each proposal that is not built and that the three choices under "Decided" name goes into the research note that the choice names, under `research_notes/salon unbuilt/`. An unbuilt proposal or open point that no choice names goes into a research note of the proposal's subject in the same folder. The step checks against the code that each moved proposal is not built. Research findings that a reader may still want go under `research_notes/`, one file for each subject, and other history is dropped. The step's account lists each proposal and its home, and names each unbuilt proposal that closes a security gap, such as a write outside a step's worktree going unseen. `design.md` is not changed.
  Size: large. SAL-TK-553 (602,141 weighted tokens): merged.
- **g** **Generic texts name no design.md.** In `src/Salon.Core/Texts/desk.md`, `plan.md` and `review-plan.md`, no line names `docs/salon/design.md`. The texts send the agent to the documents that the repository's context files, map or README name, for documents to keep in step and for rules about places on the page. The rule that conversations take place in the command bar is salon's own page rule: the two plan texts drop the rule, and `docs/salon/styles/layout.md` holds the rule. `src/Salon.Engine/Templates/docs.json` no longer lists `docs/salon/design.md`. The step updates `docs/salon/manual/workflows.md` and the expected list in `tests/Salon.Engine.Tests/DeskRoomWritesTests.cs`. The text rules of `TextRulesTests` pass.
  Size: small. SAL-TK-558 (96,425 weighted tokens): merged.
- **h** **Unbuilt observed fixes get a plan.** The step reads the summaries that hold the moved incidents under `docs/salon/tasks/`, and checks each proposal against the code. The step writes `docs/salon/plans/observed_fixes_plan.md`, with one step for each proposal that is not built, and each step cites the summary by path. The step's account names each built proposal with the code that builds the proposal. `salon plan check` accepts the new plan.
  Size: unmarked. SAL-TK-556 (477,953 weighted tokens): merged.
- **j** **A Specialist's findings have homes.** In `src/Salon.Core/Texts/specialist.md`, a finding about what a term means goes to the term's concept, and a finding about behaviour goes to the document that the repository's context files, map or README name for the behaviour. The text no longer offers the project's documentation at large as the home of a finding. The text rules of `TextRulesTests` pass.
  Size: small. SAL-TK-554 (71,297 weighted tokens): merged.
- **s** **Reports lose the `note` kind.** `AgentReports.Read` in `src/Salon.Core/AgentReports.cs` refuses a finding of kind `note`, and the refusal names `to fix`, `unverified` and `follow-up`. A `note` finding that a task's log or a conversation's log already holds is still read, is still named `note` by `AgentReports.Result`, and is still drawn by the page. `src/Salon.Core/Texts/author-report.md`, `src/Salon.Core/Texts/report-message.md`, the reviewer's list in `src/Salon.Core/PromptBuilder.cs` and the `send_report` description in `src/Salon.Tools.Mcp/McpToolServer.cs` offer the three kinds only. An author is told that anything else goes in the last message, and an agent that reports with a message is told that anything else goes in the message. A reviewer is told what "The author's choices" says of a reviewer. The made-up reports of `src/Salon.Mock/Scenes.cs` hold no `note` finding. The step updates each page under `docs/salon/manual/` that lists the kinds, `workflows.md` among them. Tests in `tests/Salon.Core.Tests/` catch a new `note` finding being accepted, and a logged `note` finding breaking a review's result. The text rules of `TextRulesTests` pass.
  Size: unmarked. SAL-TK-560 (195,783 weighted tokens): merged.
- **k** **Draft the new design map.** The step writes `docs/salon/design-map.md`, at most 100 lines, under the headings "What salon is for", "Intentions and goals" and "Where to read on". The last heading points at the concepts, the manual, the styles and the plans. The draft holds no incident, process history or list of decisions.
  Size: small. SAL-TK-559 (168,855 weighted tokens): merged.
- **m** **The new design map.**
  Landed 2026-12-18T07:21:30Z.
- **n** **The map replaces design.md.** The step writes the approved text of `docs/salon/design-map.md` over `docs/salon/design.md` and deletes `design-map.md`. Before cutting, the step moves to its home anything that was added to `design.md` after `SAL-PL-49b`, `SAL-PL-49c`, `SAL-PL-49d`, `SAL-PL-49f` and `SAL-PL-49r` read the file. `CLAUDE.md`, `AGENTS.md` and `docs/salon/README.md` describe `design.md` as a map of intention, and say that frictions go to summaries. Every citation of a removed section or heading of `design.md` is repointed, in concepts, manual pages, active plans and `src/Salon.Eval/Cases/README.md`. A search for "design.md" shows no pointer at removed text.
  Size: unmarked. SAL-TK-561 (793,202 weighted tokens): merged.
- **p** **design.md is cut to a map.**
  Landed 2026-12-18T08:42:07Z.
- **q** **Check Nova against the new texts.** Install the build, and in Nova start a planning task and a documentation task. Check that the planner reads Nova's own documents, and that no Nova document lost a workflow that must write the document.
  Not done.

## Landings

- 2026-12-18T07:21:21Z gate m: approved by cowtrix.
- 2026-12-18T07:21:30Z gate m: landed.
- 2026-12-18T08:41:57Z gate p: approved by cowtrix.
- 2026-12-18T08:42:07Z gate p: landed.

## Escalations

Nothing went above the plan's owner.

## Budget

5,622,330 of 11,073,940 weighted tokens used: 5,462,984 by its tasks, 159,346 by its owner's turns.
- Approved with 11,073,940 weighted tokens by cowtrix.

## Friction

By task, as each task's log shows it:

- SAL-TK-550: refused 2, nothing new 1, waited 1, review finding 1.
- SAL-TK-551: refused 1, waited 1, review finding 1.
- SAL-TK-552: refused 1, nothing new 1, waited 1, review finding 1.
- SAL-TK-553: refused 1, review finding 1.
- SAL-TK-554: review finding 1.
- SAL-TK-555: refused 4, nothing new 1, review finding 1.
- SAL-TK-556: review finding 1.
- SAL-TK-557: refused 1, review finding 1.
- SAL-TK-558: review finding 1.
- SAL-TK-559: review finding 1.
- SAL-TK-560: review finding 1.
- SAL-TK-561: refused 2, nothing new 1, review finding 1, said 1.

Said by agents, in their own words:

- SAL-TK-561 implement attempt 1:
  > The task needed design.md compared with its versions at five merges, but the step had no git history or diff tool. Finding later additions took many log and summary reads and leaves hand commits undetectable. A read-only tool showing a file at a commit, or the diffs in the step's inputs, would have spared it.
