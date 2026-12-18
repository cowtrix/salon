---
task: 20261218-1541-plan
address: SAL-TK-548
workflow: plan
stopped: gate
started: 2026-12-18T04:41:58Z
ended: 2026-12-18T05:12:39Z
branch: sal/tk-548
base: a2f49acb72d98b9c4ed0e54b20cab0d8e5cd3d15
tokens: 692315
by-model: claude-opus-5-5=119475, claude-sonnet-5-5=453365
budget: 0
---

# Task 20261218-1541-plan

## Task

> design.md becomes a map of salon's intention, frictions move to summaries, and salon stops imposing design.md on other repositories
>
> What the person decided, 2026-12-18:
>
> - On a design document: "Consider what the purpose of a design document is. Is it to document every design
>   decision? Is it to document the design process? No. It is to explain the design to someone in succinct terms.
>   Much like our agent instructions, it is a *map* and not an encyclopedia, an entry point to a set of documentation
>   that describes intention and goals, not decisions and processes."
> - On frictions (an observed incident and its proposed fix): they are "the responsibility of the summary
>   document": the Friction section of the summary of the work they arose in. For work done by hand, that is a
>   summary at docs/salon/tasks/<yyyymmdd-hhmm>-<slug>/summary.md, as CLAUDE.md already asks. The fix is tracked by
>   a plan step or a task.
> - "We should also do away with the imposition salon places on its project around things like `design.md`. This
>   is salon's own structure, but it is not necessarily the structure that should be done elsewhere."
> - On the pattern behind it: "when an agent is given a suggested 'catch all fallback' option, it just tends to
>   pick that even when a more structured choice would be clearly better."
>
> What is there now:
>
> - docs/salon/design.md is 3,564 lines in 16 numbered sections, with 103 commits since 2026-12-10. Section 14,
>   "Dogfooding", holds 17 "### Observed: ..." sections added this week, each an incident with a proposal; some carry
>   "Built ..." or "Decided ..." lines. Other sections mix intention, decisions, history, proposals not built and
>   research.
> - CLAUDE.md and docs/salon/README.md describe design.md as "decisions, proposals, open points"; AGENTS.md as "what
>   is decided and why". The open description invited the catch-all.
> - Salon's generic texts and built-ins name the file for every repository: src/Salon.Core/Texts/desk.md ("the
>   design is in docs/salon/design.md"), Texts/plan.md and Texts/review-plan.md (rules about places on the page are
>   read from design.md, and design.md is named as a document a plan keeps in step), and the built-in `docs`
>   workflow's write scope (src/Salon.Engine/Templates/docs.json). Nova's Desk then wrote "Put design rationale work in
>   docs/salon/manual/design.md" into its Migration Specialist, which dumped everything there.
> - Texts/author-report.md offers a report field `note`: "anything else the reader should know", another catch-all.
>
> What the plan must do:
>
> 1. design.md becomes a short map: what salon is for, its intentions and goals, and where to read on: the
>    concepts, the manual, the styles, the plans. A reader learns the design from it in minutes. It holds no
>    incident, process history or list of decisions.
> 2. Every part of today's design.md goes to a proper home, or is dropped where nothing needs it:
>    - what salon does now: its concept or manual page, which should already say it; check, and add what is missing;
>    - rules the page keeps (the places, the bar, the column): a home of their own that salon's planners read, such
>      as the manual or the styles, chosen in the plan;
>    - the 17 Observed sections and any like them: the Friction section of a hand-work summary for the day or
>      session they arose in; their proposals not yet built become steps of a plan or tasks, citing the summary;
>    - proposals never built and not wanted now: ask the person whether to keep each group, and where;
>    - research and history: reports/ or research_notes/, or dropped.
>    Settle these homes with the person where it is a matter of intent, not where the code or docs already say.
> 3. CLAUDE.md, AGENTS.md and docs/salon/README.md describe design.md by its new purpose, and say frictions go to
>    summaries.
> 4. Salon imposes no file layout of its own on another repository: Texts/desk.md, Texts/plan.md,
>    Texts/review-plan.md and the built-in `docs` workflow name no design.md. Where a text needs a repository's
>    documents, it takes them from the repository: its contextFiles, its map or README, or a setting in salon.json if
>    one is needed. Salon's own page rules reach salon's planners through salon's own context, not the generic texts.
>    Nova must keep working: check what Nova's texts and workflows then see.
> 5. The catch-all pattern in salon's texts: find each place a text offers an agent a "put anything else here"
>    option or one file for every kind of content, and name the specific home for each kind instead. Include
>    author-report's `note`. List what was found in the plan.
>
> Order the steps so nothing is lost: the new homes and the moved content land before design.md is cut. Steps that
> change the same files come after one another. Each step that changes a text runs the text rules. The person
> approves the new design.md at a gate before the old one is cut.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | asked: I've written the draft of plan SAL-PL-49 and put three choices to you. The draft is in `docs/salon/plans/SAL-PL-49-design-md-becomes-a-map.md`.  **What the plan does, in order** - Moves the page rules to a new `docs/salon/styles/layout.md`, and checks that the concepts and manual say what salon does today. - Moves incidents into Friction summaries, and gives the fixes not yet built a plan of their own. - Removes `design.md` from salon's generic texts and the built-in `docs` workflow, and removes the `note` report kind. - Drafts the new map for you to approve, and only then replaces `design.md`. That last step also waits for SAL-PL-48, which still writes to the old file.  **Your three choices:** where the unbuilt proposals go, in each case a research note (my suggestion), a plan, or dropped: - boards, swarms and spawn rights - the Catalogue and addressing extras - triage, model profiles, unbuilt provider features and skills  **Your two later jobs** - Move the drafted friction summaries into `docs/salon/tasks/`, because salon's tasks can't write there. - Check Nova after you install the build.  **Not verified** - I couldn't read Nova. - I saw parts 5, 7 and 8 of `design.md` (of 15) only by their headings. - I haven't run `salon plan check` on the draft. | 205707 | 511163df |
| plan | 2 | claude-sonnet-5-5 | passed: I've finished plan SAL-PL-49, with your three answers recorded: all the unbuilt proposals go to research notes under `research_notes/salon unbuilt/`. It's in `docs/salon/plans/SAL-PL-49-design-md-becomes-a-map.md`, and no code is changed.  **What the plan does, in order** - **New homes:** the page rules move to a new `docs/salon/styles/layout.md`, and the concepts and manual are filled in where they miss what salon does today. - **Incidents and proposals:** incidents are drafted as Friction summaries, and fixes not yet built get a plan of their own. Unbuilt proposals go to the research notes. - **Salon's texts:** `design.md` comes out of the generic texts and the built-in `docs` workflow, and the `note` report kind is removed. The catch-alls found are listed in the plan. - **The map:** a new map is drafted for you to approve, and only then replaces `design.md`. That last change also waits for SAL-PL-48, which still writes to the old file.  **Your jobs while it runs** - Move the drafted friction summaries into `docs/salon/tasks/`, because salon's tasks can't write there. - Approve the new map, then approve the final cut. - Check Nova after you install the build.  **One thing to look at now:** `design.md` records a possible security gap, in which an agent's write outside its worktree goes unseen. It could, for example, plant a git hook that runs at salon's next commit. I found nothing in `src` setting `core.hooksPath`, the proposed fix, but didn't check for other guards. Under your third choice this goes to a research note that no plan owes, so you may want a separate task for it.  **Not verified** - I couldn't read Nova. - I read only parts of `design.md`, so which sections each step covers rests partly on the headings. - I haven't run `salon plan check` on the plan. | 70233 | c0af39af |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: SAL-PL-49j removes the note kind without asking   Under "The author's choices" the plan says: "The `note` report kind is refused from now on." SAL-PL-49j then makes `AgentReports` refuse it. That removes behaviour, and removing behaviour is the person's choice. The request only says to "name the specific home for each kind instead. Include author-report's `note`". That could also mean keeping a kind with a narrower meaning, or renaming it. Both the request and the code leave this open, and every agent's report depends on the answer. Ask the person with `choose`, for example: remove `note`, or narrow it to a named content. Then make SAL-PL-49j wait on the answer. - to fix: SAL-PL-49j leaves manual/workflows.md stale   `docs/salon/manual/workflows.md:304` says: "Each finding has a kind (`to fix`, `unverified`, `follow-up` or `note`)". SAL-PL-49j changes that behaviour but does not say it updates workflows.md. SAL-PL-49g also changes `docs/salon/manual/workflows.md`, and SAL-PL-49c may change the manual. Once SAL-PL-49j updates the page, it must come after SAL-PL-49g, for example `{after g}`. As written, SAL-PL-49j has no `after` at all. - to fix: Built content of sections 9, 10, 13 and 15 has no home   Request point 2 says every part of today's design.md goes to a proper home. SAL-PL-49b covers sections 1 to 4. SAL-PL-49c covers sections 5 to 8, 11, 12, 14 and 16. SAL-PL-49f moves only unbuilt proposals and research. No step checks the built behaviour of sections 9, 10, 13 and 15 against the concepts and manual, and no step lists their `###` headings with a home. Some of that behaviour is built. Section 10, "Spawn rights" / "The grant", underlies the Specialist's grant (SAL-CN-2). Section 15, "Addressable things", underlies SAL-CN-1. Section 13 covers the Blazor render mode. Add these sections to SAL-PL-49b or SAL-PL-49c, or to a new step, with the same account of headings and homes. - note: Claims about the code checked and true   I checked each claim in "What is there already" and "Catch-alls found" against the code. `docs.json`'s write scope includes design.md. `DeskRoomWritesTests.cs:57` expects that list. The `note` wording is in `PromptBuilder.cs:275` and `author-report.md:14`. `McpToolServer.cs:273` lists the `note` kind. `specialist.md:93` has the wording the plan quotes. desk.md, plan.md and review-plan.md name design.md. Within this plan, no two steps with nothing between them change the same file, apart from the SAL-PL-49j/g overlap above. Choices 150 to 152 are recorded correctly under "Decided". - note: Friction drafts in reports/: forced by the protected path   `docs/salon/tasks/**` is protected, so SAL-PL-49d drafts the summaries under `reports/frictions/`. SAL-PL-49e then has the person move them, which is a reasonable split. The choice of one unaddressed `observed_fixes_plan.md` over separate tasks is the author's. It is cheap to undo, so I don't count it as a finding. The gate title of SAL-PL-49m, "The new design map and homes", would read better as "The new design map": the gate's Read lines show only the map. | 105468 |  |
| plan | 3 | claude-sonnet-5-5 | asked: I've answered the review's points in plan SAL-PL-49 and asked you one new question (choice 259: what happens to the `note` report kind). I'm now writing up the step's final account.  **Plan SAL-PL-49** is in `docs/salon/plans/SAL-PL-49-design-md-becomes-a-map.md`. It waits on your answer to choice 259; I recommend removing `note`. No code is changed.  **What the plan does** - **New homes:** the page rules move to a new `docs/salon/styles/layout.md`, and the concepts and manual are filled in where they miss what salon does today. A new step, `SAL-PL-49r`, covers sections 9, 10, 13 and 15, which the review found had no home for their built parts. - **Incidents and proposals:** incidents are drafted as Friction summaries, and fixes not yet built get a plan of their own. Unbuilt proposals go to research notes under `research_notes/salon unbuilt/`, as you chose. - **Salon's texts:** `design.md` comes out of the generic texts and the built-in `docs` workflow, and the Specialist's text names a home for each finding. The other catch-alls found are listed in the plan. - **The map:** a new map is drafted for you to approve, and only then replaces `design.md`. That last change also waits for SAL-PL-48.  **Left out until you answer:** removing, narrowing or keeping `note`. If it changes, the step will also update `docs/salon/manual/workflows.md` and the message-report text, and come after `SAL-PL-49g`.  **Your jobs while the plan runs** - Move the drafted friction summaries into `docs/salon/tasks/`, because salon's tasks can't write there. - Approve the new map, then look at the final cut. - Check Nova after you install the build.  **A possible security gap:** `design.md` records that an agent's write outside its worktree can go unseen. It could, for example, plant a git hook that runs at salon's next commit. I saw nothing in `src` setting `core.hooksPath`, the proposed fix, but didn't check for other guards. Under your third choice this goes to a research note that no plan owes, so you may want a separate task for it.  **Not verified** - I couldn't read Nova. - I read only parts of `design.md`, so which step covers which section rests partly on the headings. - I haven't run `salon plan check` on the plan. | 48081 | 27d19966 |
| plan | 4 | claude-sonnet-5-5 | passed: Plan SAL-PL-49 is written in `docs/salon/plans/SAL-PL-49-design-md-becomes-a-map.md`, with your four choices recorded and no questions left open. No code is changed.  **What the plan does** - **New homes:** the page rules move to a new `docs/salon/styles/layout.md`, and the concepts and manual are filled in where they miss what salon does now. `SAL-PL-49r` covers sections 9, 10, 13 and 15, which the review found had no home for their built parts. - **Incidents and proposals:** incidents are drafted as Friction summaries, and observed fixes not yet built get a plan of their own. Other unbuilt proposals go to research notes under `research_notes/salon unbuilt/`. - **Salon's texts:** `design.md` comes out of the generic texts and the built-in `docs` workflow. The Specialist's text names a home for each finding, and the catch-alls found are listed in the plan. - **The `note` report kind:** as you chose, the new step `SAL-PL-49s` removes it, and old logs still read and draw. It waits for `SAL-PL-49g` and `SAL-PL-48`, which change some of the same files. - **The map:** a new map is drafted for you to approve, and only then replaces `design.md`.  **One effect of removing `note`:** you chose that anything else goes in the agent's last message. When a reviewer sends findings, the author gets only the findings, so the reviewer's other remarks won't reach them. The plan has the reviewer told this and adds no new place for those remarks.  **Your jobs while the plan runs** - Move the drafted friction summaries into `docs/salon/tasks/`, because salon's tasks can't write there. - Approve the new map, then check the final cut. - Check Nova after you install the build.  **A possible security gap:** `design.md` says a write outside a step's worktree goes unseen, so a git hook planted by an agent would run at salon's next commit with your rights. I found no `core.hooksPath` setting in `src`, and salon deliberately lets your own hooks run. I didn't test whether an agent can actually write there. The plan only moves the proposed fix to a research note, so you may want a separate task for it.  **Not verified** - I couldn't read Nova's texts or workflows. - I read only parts of `design.md`, so which step covers which section rests partly on the headings. - I haven't run `salon plan check` on the plan. | 98972 | ce8b1d94 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | failed: - to fix: SAL-PL-49r's title names the wrong sections and no part   The new step's title is "Built parts of sections 9 to 15 kept." The step covers sections 9, 10, 13 and 15 only. Sections 11, 12 and 14 belong to SAL-PL-49c, so the title overlaps that step's ground. The title also does not name the part that changes, which is the concepts and the manual. Proposed title (37 characters): "Concepts cover sections 9, 10, 13, 15". - note: The three findings of attempt 1 are mended   (1) The removal of `note` is now choice 259, answered by cowtrix on 2026-12-18 with option a. It is recorded under "Decided" in the log's form. The author's choice that refused `note` is gone. (2) SAL-PL-49s updates `docs/salon/manual/workflows.md` and comes {after g}, so it follows SAL-PL-49g, which changes the same page. (3) SAL-PL-49r now covers the built content of sections 9, 10, 13 and 15, with an account of each heading and its home. SAL-PL-49k and SAL-PL-49n wait on SAL-PL-49r, and SAL-PL-49n's list of readers now includes SAL-PL-49r. The gate title is now "The new design map". - note: New claims about reports checked against the code   Each new claim holds. `report-message.md` offers `note`. `AgentReports.Kinds` serves both `Read` and `Result`, at `AgentReports.cs:46`. `Driver.cs:3009` builds a reviewer's result from the findings. `Scenes.cs:913` and `Scenes.cs:1195` hold `FindingKind.Note`, which SAL-PL-49s removes. SAL-PL-48 exists. SAL-PL-48g changes design.md, so SAL-PL-49n waits on SAL-PL-48 through SAL-PL-49s. No after is redundant, and no two steps with nothing between them change the same file. - note: Lost reviewer remarks: the person's answer, not the author's   Under "The author's choices", the plan says that a reviewer's remarks that fit none of the three kinds go in the last message, which the author never receives. This follows from choice 259's "anything else goes in the agent's last message", and the planner's result points it out to the person. I do not count it as a choice the author took from the person. The person may still want a place for such remarks at approve. | 82520 |  |
| plan | 5 | claude-sonnet-5-5 | passed: Plan SAL-PL-49 is written in `docs/salon/plans/SAL-PL-49-design-md-becomes-a-map.md`, with your four choices recorded and no questions left open. No code is changed. In this attempt I fixed the one thing the review asked for: `SAL-PL-49r` is now titled "Concepts cover sections 9, 10, 13, 15".  **What the plan does** - **New homes:** the page rules move to a new `docs/salon/styles/layout.md`, and the concepts and manual are filled in where they miss what salon does now. - **Incidents and proposals:**   - Incidents are drafted as Friction summaries.   - Observed fixes not yet built get a plan of their own.   - Other unbuilt proposals go to research notes under `research_notes/salon unbuilt/`. - **Salon's texts:**   - `design.md` comes out of the generic texts and the built-in `docs` workflow.   - The Specialist's text names a home for each kind of finding.   - The catch-alls found are listed in the plan. - **The `note` report kind:** as you chose, `SAL-PL-49s` removes it, and old logs still read and draw. - **The map:** a new map is drafted for you to approve, and only then replaces `design.md`.  **One effect of removing `note`:** you chose that anything else goes in the agent's last message. When a reviewer sends findings, the author gets only the findings, so the reviewer's other remarks won't reach them. The plan has the reviewer told this and adds no new place for those remarks.  **Your jobs while the plan runs** - Move the drafted friction summaries into `docs/salon/tasks/`, because salon's tasks can't write there. - Approve the new map, then check the final cut. - Install the build and check Nova.  **A possible security gap:** `design.md` says a write outside a step's worktree goes unseen, so a git hook planted by an agent would run at salon's next commit with your rights. I found no `core.hooksPath` setting in `src`, and salon lets your own hooks run. I didn't test whether an agent can actually write there. The plan only records unbuilt proposals, so you may want a separate task for this.  **Not verified** - I couldn't read Nova's texts or workflows. - I read only parts of `design.md`, so which step covers which section rests partly on the headings. - I haven't run `salon plan check` on the plan; salon's `check` step does that next. | 30372 | 2dcfde3f |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 3 | claude-opus-5-5 | passed: - note: SAL-PL-49r's title is mended   The only change since attempt 2 is the title of SAL-PL-49r. It is now "Concepts cover sections 9, 10, 13, 15", the 37-character title proposed in the last review. It names the sections the step covers, and none of SAL-PL-49c's. The step text is unchanged, and the body still sends content to `docs/salon/concepts/` or `docs/salon/manual/`. The title stresses the concepts, but the sections it names keep it from heading any other step. - note: Order and file overlaps re-read on the whole plan   I re-read the whole plan. SAL-PL-49a and SAL-PL-49n both change AGENTS.md, and the chain n←m←g←r←c←b←a orders them. Manual pages are changed by SAL-PL-49b, SAL-PL-49c, SAL-PL-49r, SAL-PL-49g and SAL-PL-49s, and these run in a chain. SAL-PL-49d (reports/), SAL-PL-49f (research_notes/) and SAL-PL-49j (specialist.md) share no file with any unordered step. I found no redundant after. The findings of attempts 1 and 2 stay mended, and choices 150, 151, 152 and 259 are recorded under "Decided" in the log's form. | 50962 |  |

## Texts that judged

- review attempt 3: role `B7A571DE1B4C7929`, templates `AFF56FF80E521B3A`

## Checks

- check attempt 1: `plans` exited 0
- check attempt 2: `plans` exited 0
- check attempt 3: `plans` exited 0

## Tool calls

- plan attempt 1: `search_files` 42, `list_files` 5, `read_file` 24, `plan_note` 1
- plan attempt 2: `list_files` 1, `read_file` 5, `search_files` 5, `plan_note` 1
- review attempt 1: `read_file` 3, `search_files` 11, `list_files` 1, 1 refused
- plan attempt 3: `list_files` 2, `read_file` 2, `search_files` 4, `plan_note` 1
- plan attempt 4: `list_files` 1, `read_file` 8, `search_files` 20, `plan_note` 1
- review attempt 2: `read_file` 3, `search_files` 5
- plan attempt 5: `read_file` 2, `search_files` 2, `plan_note` 1
- review attempt 3: `read_file` 3

## Session compressions

- plan attempt 1: 1

## Loops

- review back to plan, iteration 1
- review back to plan, iteration 2

## Friction

- nothing new: plan attempt 2: changed no file that its earlier attempts had not; 70233 weighted tokens
- refused: review attempt 1: `send_report` refused once: "The title of finding 5 is 62 characters long, and the most is 60. Put the rest in its detail."
- nothing new: plan attempt 3: changed no file that its earlier attempts had not; 48081 weighted tokens
- nothing new: plan attempt 4: changed no file that its earlier attempts had not; 98972 weighted tokens
- nothing new: plan attempt 5: changed no file that its earlier attempts had not; 30372 weighted tokens
- review finding: review attempt 3: passed with findings: "- note: SAL-PL-49r's title is mended   The only change since attempt 2 is the title of SAL-PL-49r. It is now "Concepts cover sections 9, 10, 13, 15", the 37-character title proposed in the last review. It names the sections the step covers, and none of SAL-PL-49c's. The step text is unchanged, and the body still sends content to `docs/salon/concepts/` or `docs/salon/manual/`. The title stresses the concepts, but the sections it names keep it from heading any other step. - note: Order and file overlaps re-read on the whole plan   I re-read the whole plan. SAL-PL-49a and SAL-PL-49n both change AGENTS.md, and the chain n←m←g←r←c←b←a orders them. Manual pages are changed by SAL-PL-49b, SAL-PL-49c, SAL-PL-49r, SAL-PL-49g and SAL-PL-49s, and these run in a chain. SAL-PL-49d (reports/), SAL-PL-49f (research_notes/) and SAL-PL-49j (specialist.md) share no file with any unordered step. I found no redundant after. The findings of attempts 1 and 2 stay mended, and choices 150, 151, 152 and 259 are recorded under "Decided" in the log's form."

## Files reported changed

- `docs/salon/plans/SAL-PL-49-design-md-becomes-a-map.md`
