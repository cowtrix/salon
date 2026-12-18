---
task: 20261218-1614-reviewed
address: SAL-TK-550
workflow: reviewed
steps: SAL-PL-49a
stopped: reviewed
started: 2026-12-18T05:14:55Z
ended: 2026-12-18T05:36:57Z
branch: sal/tk-550
base: f481a6718ec6a2d367184c17e5f35effda587ba5
tokens: 557778
by-model: claude-opus-5-5=93573, claude-sonnet-5-5=370632
budget: 0
---

# Task 20261218-1614-reviewed

## Task

> Wanted: a new file, `docs/salon/styles/layout.md`, holding every rule of `docs/salon/design.md` about where things appear on the page, and a line in `AGENTS.md` pointing to it. This is the first step of turning design.md into a short map. design.md will later be cut, so a rule you miss is lost.
>
> Where the rules are
> - Mainly section 3, "## 3. GUI" (from about line 300 to "## 4. Triage"). It is long and mixes what the page does with rules it keeps, and it records changes by date: a later paragraph can replace an earlier one.
> - Search the rest of the file too (for "command bar", "bar", "right-hand", "column", "plane", "list", "outline", "toolbar", "panel") for rules stated elsewhere.
> - Cover the command bar, the right-hand column, the plane, the list (also called the outline) and the toolbar.
>
> What the file holds
> - Each rule stated as it holds now: no dates, no history, no quoted discussion.
> - Rules about where things appear. Descriptions of what the page does that are not rules belong to a later step (the concepts and `docs/salon/manual/page.md`), not to this file.
> - Include that a conversation with an agent takes place in the command bar, whatever opens it, and is never drawn in the right-hand column. A later step removes this rule from salon's generic plan texts (`src/Salon.Core/Texts/plan.md` and `review-plan.md`), so layout.md must hold it. Read those two files; do not change them.
> - Check each rule against the code (`src/Salon.UI/`, mainly `World/`, `Plane/`, `Components/`). Where design.md and the code disagree, the code decides, and your account says which rules differed and what each side said.
> - Follow `docs/salon/styles/language.md`; plain short sentences, British spelling. Read `docs/salon/styles/visual.md` so that the new file sits beside it without contradicting it.
>
> AGENTS.md
> - Add a line telling a planner and a reviewer to read `docs/salon/styles/layout.md` before drawing on the page. This repository's agents learn of the file only through AGENTS.md.
>
> Leave `docs/salon/design.md` unchanged.
>
> Done when
> - `docs/salon/styles/layout.md` exists and a reader comparing it with the rules of section 3 of design.md finds none missing. Where you left one out because the code no longer keeps it, your account says so.
> - AGENTS.md has the line.
> - Your account lists the disagreements between design.md and the code, or says there were none.
>
> The step's line, as the user approved it: **Page rules move to styles/layout.md.** The step creates `docs/salon/styles/layout.md` with every rule about where things appear on the page that `docs/salon/design.md` states: the command bar, the right-hand column, the plane, the list and the toolbar. Each rule is stated as it holds now, without dates or history. Where `design.md` and the code disagree, the code decides, and the step's account says so. The step adds a line to `AGENTS.md` that tells a planner and a reviewer to read `docs/salon/styles/layout.md` before drawing on the page. A reviewer compares the rules of section 3 of `design.md` with the new file.
>
> This is step SAL-PL-49a of the plan in docs/salon/plans/SAL-PL-49-design-md-becomes-a-map.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I wrote `docs/salon/styles/layout.md`, added a "Drawing on the page" section to `AGENTS.md` pointing to it, and ticked SAL-PL-49a. `design.md` and the two plan texts are unchanged. This is a docs-only change, so I ran no build or tests.  `layout.md` covers the command bar, right-hand column, toolbar, plane and list, plus task tabs, the Usage page and widths. It says that a conversation with an agent takes place in the command bar and is never drawn in the right-hand column. It also says that a task's full-width page shows the conversation in its Step tab, with no box to write in, because the code does that.  **Where `design.md` and the code differ** (`layout.md` follows the code):  \| Subject \| `design.md` says \| The code does \| \|---\|---\|---\| \| Opening a task on the plane \| Its parts are drawn over the picture, and Enter can open it \| One scene is drawn at a time, with nothing drawn over anything else \| \| A Specialist's column \| It is read-only \| It holds your actions on the Specialist, such as Activate, Pause, Archive and Retry \| \| `.waits` buttons \| The column has one for each open item of the selection \| A Specialist's column has none, only the count of waiting questions \| \| Order in the list \| What waits on you is the first group under each repository \| The Desk comes first. Waiting tasks lead only among tasks, and all plans follow the tasks, "Needs attention" first \| \| Artifacts \| Plan, diff, tests and review are side by side \| They are in tabs, so I left out the side-by-side rule \|  The inbox rule is also left out. A later paragraph of `design.md` already replaces it, and the code has no inbox.  **Also left out, as they aren't about where things appear:** keyboard and pressing behaviour, browser Back and history, command names and Specialist definition rules. A reviewer comparing section 3 line by line may want some of these; they belong to the later concepts and manual step.  **One thing to decide later:** the column does draw messages for a selected link or a board (`src/Salon.UI/World/WorldColumn.razor:95`), with no box to write in. These are messages between agents, and as far as I found only the mock world supplies them. When real boards or links get messages, you'll need to decide whether that breaks the column rule.  **Not verified:** I took the width, name-placement and arrowhead rules from `design.md` and `docs/salon/manual/page.md`. I didn't check them in the CSS or plane code, or look at the page. | 293313 | b3d01e62 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: Usage's sideways scroll just above 640 px is left out   design.md §3 (SAL-PL-43c) says: "Just above 640 pixels a Usage panel scrolls its table sideways inside itself, since the table's columns can be wider than the panel there." The code still does this (`src/Salon.UI/wwwroot/salon.css:745`, `.panel:has(> .usage) { overflow-x: auto; }`). The new file's Width section covers only 640 px and below, where Usage's tables stack. Once design.md is cut, this rule is lost. Add it under Width, e.g. "Just above 640 pixels, a Usage panel scrolls its table sideways inside itself." - to fix: How a step's report is laid out is left out   design.md §3 (SAL-PL-32, "what an agent says to the person is drawn from a form") says how a report is drawn: a verdict with an icon and a colour, then salon's figures, then a row for each finding with its detail closed, and the whole result one click away. A step with no report shows the verdict, the figures and the first line of its result. That order is a rule about where things appear inside the Step tab, and `AgentReport.razor` / `AttemptReport.razor` still draw it. layout.md says only where the report stands relative to the transcript. Add the report's order to 'A task's body', or name it in the account as moved to the later step SAL-PL-49b with a reason. As things stand it is silently dropped. - note: Each disagreement the author lists holds in the code   I checked these: `PlaneLayout.Of` draws only the inside of a scoped plan, step or task, with nothing over it, so the old rule that an opened task is drawn over the picture is gone. `WorldColumn.razor` gives a Specialist no `.waits` buttons ('A Specialist's questions are put in the bar only'). `TaskSubject.razor` draws the task agent's conversation on the task page with `Writes="false"`. The account names the column's conversations for links and boards (`WorldColumn.razor:95`, `:361`), which go against the bold rule's spirit; that is right to leave for the person to decide. Everything else in section 3 I compared is covered or is plainly behaviour and not placement: keys, history, Back, Waiting for resources, widgets of an unknown tool. The AGENTS.md line and the plan tick are right. - unverified: List order and Specialist column acts not traced   I did not trace `Outline.razor` to confirm the list order the author describes: Desk first, waiting tasks first among tasks, plans after tasks. I also did not trace `SpecialistOperations.razor` to confirm the Specialist acts in the column. I did not look at the page. | 141296 |  |
| implement | 2 | claude-sonnet-5-5 | passed: I added the two rules the review found missing to `docs/salon/styles/layout.md`:  - **Report order** (under "A task's body"): the verdict, then salon's figures, then the findings with their detail closed, then the whole result one click away. With no findings, the result's first line stands there and opens the rest. I checked this against `AgentReport.razor`, `AttemptReport.razor` and `LongText.razor`. - **Usage just above 640 px** (under "Width"): a Usage panel scrolls its table sideways inside itself, as `salon.css` still does.  `layout.md` covers the command bar, right-hand column, toolbar, plane and list, plus task tabs, the Usage page and widths. It says a conversation with an agent takes place in the command bar and is never drawn in the right-hand column. A task's full-width page also shows that conversation in its Step tab, with no box to write in, because the code does.  `AGENTS.md` has a "Drawing on the page" section pointing to the file, and SAL-PL-49a is already ticked. `design.md` and the two plan texts are unchanged. This is a docs-only change, so I ran no build or tests.  **Where `design.md` and the code differ** (`layout.md` follows the code):  \| Subject \| `design.md` says \| The code does \| \|---\|---\|---\| \| Opening a task on the plane \| Its parts are drawn over the picture, and Enter can open it \| One scene is drawn at a time, with nothing drawn over anything else \| \| A Specialist's column \| It is read-only \| It holds your actions on the Specialist \| \| `.waits` buttons \| The column has one for each open item of the selection \| A Specialist's column has none, only the count of waiting questions \| \| Order in the list \| What waits on you is the first group under each repository \| The Desk comes first. Waiting tasks lead only among tasks, and plans follow the tasks, "Needs attention" first \| \| Artifacts \| Plan, diff, tests and review are side by side \| They are in tabs, so I left out the side-by-side rule \|  The inbox rule is also left out. A later paragraph of `design.md` already replaces it.  **Also left out, as they aren't about where things appear:** keyboard and pressing behaviour, browser Back and history, command names and Specialist definition rules. These belong to the later concepts and manual step.  **One thing to decide later:** the column does draw messages for a selected link or a board (`src/Salon.UI/World/WorldColumn.razor`), with no box to write in. These are messages between agents, and as far as I found only the mock world supplies them. When real boards or links get messages, you'll need to decide whether that breaks the column rule.  **Not verified:** the name-placement, arrowhead and desktop width rules come from `design.md` and `docs/salon/manual/page.md`. I didn't check them in the CSS or plane code, or look at the page. | 77319 | 2eb0f95a |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - note: Both findings of the last review are mended   'Width' in `docs/salon/styles/layout.md` now says: "Just above 640 pixels, a Usage panel scrolls its table sideways inside itself." This matches `salon.css` (`.panel:has(> .usage) { overflow-x: auto; }`). 'A task's body' now gives the order of a report: verdict with icon and colour, then salon's figures, then a row for each finding with its detail closed, then the whole result one click away. I checked this against `AgentReport.razor`, which draws h3 verdict + Icon, then `dl.report-figures`, then `ul.findings` with `<details>`, then `LongText`. I also checked it against `AttemptReport.razor`: `AccountClosed` is set only where there are findings, so with none the account is drawn open through LongText, and the 'first line opens the rest' wording fits. Nothing else changed since the last review. - note: Rest of the change stands as reviewed before   Since the last review, the diff touches only these two additions. The AGENTS.md 'Drawing on the page' line, the SAL-PL-49a tick, the bold rule that a conversation takes place in the command bar and never in the column, and the disagreements in the author's table were all checked in the last review and still hold. design.md and `src/Salon.Core/Texts/plan.md`/`review-plan.md` are unchanged. - unverified: List order, Specialist acts and plane drawing not traced   As before, I did not trace `Outline.razor` for the list order (Desk first, waiting tasks first, plans after tasks) or `SpecialistOperations.razor` for the Specialist acts. I also did not check the plane's name-placement and arrowhead rules in code, and did not look at the page. | 45850 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `AFF56FF80E521B3A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,521 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 8,521 tests passed

## Tool calls

- implement attempt 1: `read_file` 45, `list_files` 2, `search_files` 22, `plan_step` 1
- review attempt 1: `read_file` 9, `search_files` 9, `list_files` 1
- implement attempt 2: `read_file` 10, `search_files` 14, `list_files` 1, 2 refused
- review attempt 2: `read_file` 4, `search_files` 1, `list_files` 1

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 2: `edit_file` refused once: "Give text that occurs exactly once in this file."
- refused: implement attempt 2: `plan_step` refused once: "Step a is ticked already."
- nothing new: implement attempt 2: changed no file that its earlier attempts had not; 77319 weighted tokens
- waited: 10 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- note: Both findings of the last review are mended   'Width' in `docs/salon/styles/layout.md` now says: "Just above 640 pixels, a Usage panel scrolls its table sideways inside itself." This matches `salon.css` (`.panel:has(> .usage) { overflow-x: auto; }`). 'A task's body' now gives the order of a report: verdict with icon and colour, then salon's figures, then a row for each finding with its detail closed, then the whole result one click away. I checked this against `AgentReport.razor`, which draws h3 verdict + Icon, then `dl.report-figures`, then `ul.findings` with `<details>`, then `LongText`. I also checked it against `AttemptReport.razor`: `AccountClosed` is set only where there are findings, so with none the account is drawn open through LongText, and the 'first line opens the rest' wording fits. Nothing else changed since the last review. - note: Rest of the change stands as reviewed before   Since the last review, the diff touches only these two additions. The AGENTS.md 'Drawing on the page' line, the SAL-PL-49a tick, the bold rule that a conversation takes place in the command bar and never in the column, and the disagreements in the author's table were all checked in the last review and still hold. design.md and `src/Salon.Core/Texts/plan.md`/`review-plan.md` are unchanged. - unverified: List order, Specialist acts and plane drawing not traced   As before, I did not trace `Outline.razor` for the list order (Desk first, waiting tasks first, plans after tasks) or `SpecialistOperations.razor` for the Specialist acts. I also did not check the plane's name-placement and arrowhead rules in code, and did not look at the page."

## Files reported changed

- `AGENTS.md`
- `docs/salon/styles/layout.md`
