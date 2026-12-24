# design.md becomes a short map, and salon's texts name no design document

The person, 2026-12-18: "design.md becomes a map of salon's intention, frictions move to
summaries, and salon stops imposing design.md on other repositories". `docs/salon/design.md`
becomes a map that is read in minutes. Everything else in the file moves to a proper home before
the file is cut. Salon's generic texts stop naming the file, and stop offering catch-alls.

Display title: design.md becomes a short map

Territory: src/**, tests/**, CLAUDE.md, AGENTS.md, docs/salon/README.md, docs/salon/design.md, docs/salon/design-map.md, docs/salon/concepts/**, docs/salon/manual/**, docs/salon/styles/**, docs/salon/plans/**, research_notes/**, reports/**

## What is there already

- `docs/salon/design.md`: 3,564 lines in 16 numbered sections. Section 3 holds both what the page
  does and the rules it keeps. Section 14 holds the "### Observed: ..." incidents. Sections 9, 10,
  15 and 16 are largely proposals.
- `docs/salon/concepts/` and `docs/salon/manual/` (`commands.md`, `workflows.md`, `server.md`,
  `page.md`, `installing.md`) say what salon does. `docs/salon/styles/` says how the page looks
  and how salon's words read.
- `docs/salon/salon.json` sets `contextFiles` to `AGENTS.md`. A step's prompt holds only the
  files that `contextFiles` names (`src/Salon.Core/PromptBuilder.cs`).
- `src/Salon.Core/Texts/desk.md`, `plan.md` and `review-plan.md` name `docs/salon/design.md`.
- `src/Salon.Engine/Templates/docs.json` lets the `write` step write `docs/salon/design.md`
  beside the concepts, the manual, the plans and `docs/salon/README.md`.
  `tests/Salon.Engine.Tests/DeskRoomWritesTests.cs` expects that list.
- The `note` report kind, "anything else the reader should know", is offered in
  `Texts/author-report.md`, in `PromptBuilder.cs` for reviewers, in `Texts/report-message.md`
  for a message's report, and in the description of `send_report` in
  `src/Salon.Tools.Mcp/McpToolServer.cs`. `AgentReports` accepts the kind, the page draws
  `FindingKind.Note`, and `docs/salon/manual/workflows.md` lists the kind.
- `AgentReports.Result` names each finding of a logged report by the same list of kinds that
  `AgentReports.Read` accepts. Where a reviewer sent findings, `Driver` makes the step's result
  from the findings, and the reviewer's last message is not part of the result.
- `docs/salon/tasks/**` is a protected path (`Policy.BuiltInProtectedPaths`). No salon task can
  write a task summary there.

## Catch-alls found

- The `note` report kind, in the places above. `SAL-PL-49s` removes the kind.
- `Texts/desk.md`: "the design is in `docs/salon/design.md`", one file for the design.
- `Texts/plan.md` and `Texts/review-plan.md`: `docs/salon/design.md` as the document that
  describes behaviour and holds the page's rules.
- `Texts/specialist.md`: "A finding worth sharing goes into the project's documentation", with no
  home for each kind of finding.
- `CLAUDE.md` and `docs/salon/README.md`: design.md described as "decisions, proposals, open
  points".
- `docs/salon/plans/stretch_goals_plan.md` gathers leftovers of every kind. The file is this
  repository's own and is not a salon text. This plan does not change the file.

Read and found to name a specific content: `Texts/report-friction.md`, the plan note, the "Open"
part of a plan, the Specialist's notes, the Desk's notes and the hand-over note.

## Decided

- The person, 2026-12-18, on a design document: "Consider what the purpose of a design document
  is. Is it to document every design decision? Is it to document the design process? No. It is to
  explain the design to someone in succinct terms. Much like our agent instructions, it is a
  *map* and not an encyclopedia, an entry point to a set of documentation that describes intention
  and goals, not decisions and processes."
- The person, 2026-12-18, on frictions: they are "the responsibility of the summary document".
  The request adds: the Friction section of the summary of the work they arose in, for work done
  by hand at `docs/salon/tasks/<yyyymmdd-hhmm>-<slug>/summary.md`. "The fix is tracked by a plan
  step or a task."
- The person, 2026-12-18: "We should also do away with the imposition salon places on its project
  around things like `design.md`. This is salon's own structure, but it is not necessarily the
  structure that should be done elsewhere."
- The person, 2026-12-18: "when an agent is given a suggested 'catch all fallback' option, it just
  tends to pick that even when a more structured choice would be clearly better."
- The request, 2026-12-18: "The person approves the new design.md at a gate before the old one is
  cut."
- **Choice 150 of SAL-TK-548: boards, swarms and spawn rights.** Option a (cowtrix, 2026-12-18):
  "A research note". `research_notes/salon unbuilt/boards-and-spawn.md` holds the proposals of
  sections 9 and 10 of `design.md`, and no plan owes them.
- **Choice 151 of SAL-TK-548: the Catalogue and addressing extras.** Option a (cowtrix,
  2026-12-18): "A research note". `research_notes/salon unbuilt/catalogue.md` holds the
  Catalogue's clerk and concept register, the address resolve and mint tools, the address index
  and the unused address kinds of sections 15 and 16, and no plan owes them.
- **Choice 152 of SAL-TK-548: triage, model profiles, provider features and skills.** Option a
  (cowtrix, 2026-12-18): "A research note". One note for each subject under
  `research_notes/salon unbuilt/` holds the triage tiers and model profiles of section 4, the
  unbuilt provider features of section 5 and skills as a step feature of section 13, and no plan
  owes them.
- **Choice 259 of SAL-TK-548: the `note` report kind.** Option a (cowtrix, 2026-12-18):
  "Remove it". Leads to: "Reports take only `to fix`, `unverified` and `follow-up`; anything else
  goes in the agent's last message. New `note` findings are refused; old logs still read and
  draw."

## The author's choices

- A reviewer's last message is not part of the step's result where the reviewer sent findings.
  The reviewer's prompt therefore tells the reviewer that what is none of the three kinds goes in
  the last message, and that the author is not given the last message. No new place for a
  reviewer's remarks is added.
- The rules the page keeps move to a new file, `docs/salon/styles/layout.md`. The styles folder
  already holds what judges the page. `AGENTS.md` names the file, so salon's planners and
  reviewers hear of the file and other repositories do not.
- No setting is added to `salon.json`. The generic texts send an agent to the documents that the
  repository's context files, map or README name.
- The built-in `docs` workflow drops `docs/salon/design.md` and keeps its other paths. This
  repository still changes `design.md` through a plan's territory, or an assembled workflow with
  the `docs` scope of `salon.json`.
- Salon's tasks cannot write under `docs/salon/tasks/`. A task therefore drafts the friction
  summaries under `reports/frictions/`, and the person moves the folders.
- The new map is drafted as `docs/salon/design-map.md`, so that the old file stands until the
  person has approved the map.
- Unbuilt observed fixes go into one plan without an address, since no task gives a plan an
  address.

## Open

- Which observed proposals are already built. `SAL-PL-49h` finds out, and writes a step only for
  the unbuilt ones.

## Steps

- [x] [[a]] {by SAL-TK-550} **Page rules move to styles/layout.md.** The step creates `docs/salon/styles/layout.md` with every rule about where things appear on the page that `docs/salon/design.md` states: the command bar, the right-hand column, the plane, the list and the toolbar. Each rule is stated as it holds now, without dates or history. Where `design.md` and the code disagree, the code decides, and the step's account says so. The step adds a line to `AGENTS.md` that tells a planner and a reviewer to read `docs/salon/styles/layout.md` before drawing on the page. A reviewer compares the rules of section 3 of `design.md` with the new file.
- [x] [[b]] {after a; by SAL-TK-552; large} **Concepts and page manual are complete.** The step goes through sections 1 to 4 of `docs/salon/design.md`. Behaviour that salon has now and that no concept or manual page says is added to `docs/salon/concepts/` or `docs/salon/manual/`. The step checks each added statement against the code. The step's account lists each `###` heading of those sections with the home of the heading's content: a named file, or dropped with the reason. `design.md` is not changed.
- [x] [[c]] {after b; by SAL-TK-555; large} **Manual covers engine and providers.** The step goes through sections 5 to 8, 11, 12, 14 and 16 of `docs/salon/design.md`, leaving out the "Observed" incidents and the unbuilt proposals. Behaviour that salon has now and that no manual page says is added under `docs/salon/manual/`, with new pages `architecture.md` and `evals.md` where no page fits. The step checks each added statement against the code. The step's account lists each `###` heading of those sections with its home or the reason for dropping the content. `design.md` is not changed.
- [x] [[r]] {after c; by SAL-TK-557} **Concepts cover sections 9, 10, 13, 15.** The step goes through sections 9, 10, 13 and 15 of `docs/salon/design.md`, leaving out the unbuilt proposals. Behaviour that salon has now and that no concept or manual page says is added to `docs/salon/concepts/` or `docs/salon/manual/`. The step checks in particular the Specialist's grant against section 10 and `docs/salon/concepts/`, the addresses of section 15 against `docs/salon/concepts/SAL-CN-1-address.md`, and the page's render mode of section 13 against `docs/salon/manual/page.md`. The step checks each added statement against the code. The step's account lists each `###` heading of those sections with its home or the reason for dropping the content. `design.md` is not changed.
- [x] [[d]] {by SAL-TK-551; large} **Draft the friction summaries.** The step writes `reports/frictions/<yyyymmdd-hhmm>-<slug>/summary.md`, one for each day or session in which an incident of `docs/salon/design.md` arose. Every "### Observed:" section, and any section elsewhere in the file that tells an incident with a proposal, is under the `## Friction` heading of one of those summaries. Each entry keeps what happened, the person's quoted words with their dates, the proposal, and any "Built" or "Decided" line. A reviewer counts the incidents of `design.md` against the entries.
- [x] [[e]] {after d; human} **Move the friction summaries into tasks.** Move each folder of `reports/frictions/` to `docs/salon/tasks/`, commit the move, and mark the step done.
- [x] [[f]] {by SAL-TK-553; large} **Unbuilt proposals and research leave.** The step goes through every section of `docs/salon/design.md`, leaving out the incidents that `SAL-PL-49d` moves. Each proposal that is not built and that the three choices under "Decided" name goes into the research note that the choice names, under `research_notes/salon unbuilt/`. An unbuilt proposal or open point that no choice names goes into a research note of the proposal's subject in the same folder. The step checks against the code that each moved proposal is not built. Research findings that a reader may still want go under `research_notes/`, one file for each subject, and other history is dropped. The step's account lists each proposal and its home, and names each unbuilt proposal that closes a security gap, such as a write outside a step's worktree going unseen. `design.md` is not changed.
- [x] [[g]] {after r; by SAL-TK-558; small} **Generic texts name no design.md.** In `src/Salon.Core/Texts/desk.md`, `plan.md` and `review-plan.md`, no line names `docs/salon/design.md`. The texts send the agent to the documents that the repository's context files, map or README name, for documents to keep in step and for rules about places on the page. The rule that conversations take place in the command bar is salon's own page rule: the two plan texts drop the rule, and `docs/salon/styles/layout.md` holds the rule. `src/Salon.Engine/Templates/docs.json` no longer lists `docs/salon/design.md`. The step updates `docs/salon/manual/workflows.md` and the expected list in `tests/Salon.Engine.Tests/DeskRoomWritesTests.cs`. The text rules of `TextRulesTests` pass.
- [x] [[h]] {after e; by SAL-TK-556} **Unbuilt observed fixes get a plan.** The step reads the summaries that hold the moved incidents under `docs/salon/tasks/`, and checks each proposal against the code. The step writes `docs/salon/plans/observed_fixes_plan.md`, with one step for each proposal that is not built, and each step cites the summary by path. The step's account names each built proposal with the code that builds the proposal. `salon plan check` accepts the new plan.
- [x] [[j]] {by SAL-TK-554; small} **A Specialist's findings have homes.** In `src/Salon.Core/Texts/specialist.md`, a finding about what a term means goes to the term's concept, and a finding about behaviour goes to the document that the repository's context files, map or README name for the behaviour. The text no longer offers the project's documentation at large as the home of a finding. The text rules of `TextRulesTests` pass.
- [x] [[s]] {after g, SAL-PL-48; by SAL-TK-560} **Reports lose the `note` kind.** `AgentReports.Read` in `src/Salon.Core/AgentReports.cs` refuses a finding of kind `note`, and the refusal names `to fix`, `unverified` and `follow-up`. A `note` finding that a task's log or a conversation's log already holds is still read, is still named `note` by `AgentReports.Result`, and is still drawn by the page. `src/Salon.Core/Texts/author-report.md`, `src/Salon.Core/Texts/report-message.md`, the reviewer's list in `src/Salon.Core/PromptBuilder.cs` and the `send_report` description in `src/Salon.Tools.Mcp/McpToolServer.cs` offer the three kinds only. An author is told that anything else goes in the last message, and an agent that reports with a message is told that anything else goes in the message. A reviewer is told what "The author's choices" says of a reviewer. The made-up reports of `src/Salon.Mock/Scenes.cs` hold no `note` finding. The step updates each page under `docs/salon/manual/` that lists the kinds, `workflows.md` among them. Tests in `tests/Salon.Core.Tests/` catch a new `note` finding being accepted, and a logged `note` finding breaking a review's result. The text rules of `TextRulesTests` pass.
- [x] [[k]] {after f, r; by SAL-TK-559; small} **Draft the new design map.** The step writes `docs/salon/design-map.md`, at most 100 lines, under the headings "What salon is for", "Intentions and goals" and "Where to read on". The last heading points at the concepts, the manual, the styles and the plans. The draft holds no incident, process history or list of decisions.
- [x] [[m]] {after g, h, j, k; gate} **The new design map.**
  - Read: `docs/salon/design-map.md`, "What salon is for"
  - Read: `docs/salon/design-map.md`, "Intentions and goals"
  - Read: `docs/salon/design-map.md`, "Where to read on"
- [x] [[n]] {after m, s; by SAL-TK-561} **The map replaces design.md.** The step writes the approved text of `docs/salon/design-map.md` over `docs/salon/design.md` and deletes `design-map.md`. Before cutting, the step moves to its home anything that was added to `design.md` after `SAL-PL-49b`, `SAL-PL-49c`, `SAL-PL-49d`, `SAL-PL-49f` and `SAL-PL-49r` read the file. `CLAUDE.md`, `AGENTS.md` and `docs/salon/README.md` describe `design.md` as a map of intention, and say that frictions go to summaries. Every citation of a removed section or heading of `design.md` is repointed, in concepts, manual pages, active plans and `src/Salon.Eval/Cases/README.md`. A search for "design.md" shows no pointer at removed text.
- [x] [[p]] {after n; gate} **design.md is cut to a map.**
  - Read: account of SAL-PL-49n
- [x] [[q]] {after p; human} **Check Nova against the new texts.** Install the build, and in Nova start a planning task and a documentation task. Check that the planner reads Nova's own documents, and that no Nova document lost a workflow that must write the document.
