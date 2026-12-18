---
task: 20261218-1736-reviewed-2
address: SAL-TK-559
workflow: reviewed
steps: SAL-PL-49k
stopped: reviewed
started: 2026-12-18T06:36:18Z
ended: 2026-12-18T06:41:54Z
branch: sal/tk-559
base: 6d7796a81386eb724e7371d7994098b5b95abd91
tokens: 168855
by-model: claude-opus-5-5=39912, claude-sonnet-5-5=89031
budget: 0
---

# Task 20261218-1736-reviewed-2

## Task

> Wanted: a new file, `docs/salon/design-map.md`, a draft of the short map that will replace `docs/salon/design.md`. The person will read it at a gate and approve it before the old file is cut.
>
> The person, 2026-12-18: "Consider what the purpose of a design document is. Is it to document every design decision? Is it to document the design process? No. It is to explain the design to someone in succinct terms. Much like our agent instructions, it is a *map* and not an encyclopedia, an entry point to a set of documentation that describes intention and goals, not decisions and processes." And: "design.md becomes a map of salon's intention, frictions move to summaries, and salon stops imposing design.md on other repositories".
>
> The file
> - At most 100 lines, readable in minutes.
> - Exactly these headings, which the gate reads by name: "What salon is for", "Intentions and goals", "Where to read on".
> - "What salon is for" and "Intentions and goals" explain salon's design in plain terms to someone new to it. Draw them from design.md (section 1 above all) and from what the concepts and manual say salon does now. State no goal that you cannot ground there, and do not present an unbuilt idea as something salon does.
> - "Where to read on" points at the concepts (`concepts/`), the manual (`manual/`), the styles (`styles/`) and the plans (`plans/`), saying in a line what a reader finds in each. Check each path exists. `docs/salon/README.md` lists what they hold.
> - No incident, process history, dates or list of decisions.
> - The text will later be written over `design.md`, so it must read right under that name: do not call itself a draft or mention `design-map.md`, and do not point at sections of the old design.md.
>
> Follow `docs/salon/styles/language.md`; plain short sentences, British spelling.
>
> Do not change `docs/salon/design.md` or any other document.
>
> Done when the file exists with those three headings, is at most 100 lines, and every path in it resolves from `docs/salon/`.
>
> The step's line, as the user approved it: **Draft the new design map.** The step writes `docs/salon/design-map.md`, at most 100 lines, under the headings "What salon is for", "Intentions and goals" and "Where to read on". The last heading points at the concepts, the manual, the styles and the plans. The draft holds no incident, process history or list of decisions.
>
> This is step SAL-PL-49k of the plan in docs/salon/plans/SAL-PL-49-design-md-becomes-a-map.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I've written the draft map at `docs/salon/design-map.md`, ticked `SAL-PL-49k` and sent the report. I'm now giving my final account.  I added `docs/salon/design-map.md`, a draft of about 80 lines under "What salon is for", "Intentions and goals" and "Where to read on". I drew it from section 1 of `design.md` and from the concepts and manual. It has no incidents, history or decision list, and no other document changed apart from the plan's tick.  - **No title line:** the task asked for exactly those three headings, so the file has no `# …` title. If it should have one once it replaces `design.md`, ask for it at the gate. - **Paths:** `concepts/`, `manual/`, `styles/`, `plans/` and `plans/done/` all exist under `docs/salon/`. - **Not verified:** I checked the statements about salon against its documents, not against the code. I ran no build or tests, since only documentation changed. | 89031 | e470c039 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Map checked against the task and the documents   `docs/salon/design-map.md` is 66 lines. It has exactly the three headings asked for, as `##` headings, and no other heading. It does not call itself a draft, names no `design-map.md` and cites no section of the old design.md. It holds no dates, incidents, history or list of decisions. `concepts/`, `manual/`, `styles/`, `plans/` and `plans/done/` all exist under `docs/salon/`. I checked these claims against their sources: the model designs and code runs it (design.md section 1); an author and its reviewer use different concrete models (manual/workflows.md:84); the Desk writes no file and proposes work (manual/server.md:44); a Specialist answers for an area of the repository (server.md, 'Specialist definitions'); escalation goes to the owner, then the Specialist, the Desk and the person (SAL-CN-3). The plan's tick of SAL-PL-49k is the only other change, and the step is built whole. - note: Hard to read: 'The design is free when a task is proposed'   In 'The process fits the work', the sentence 'The design is free when a task is proposed' leaves unclear what 'the design' refers to. 'A workflow may take any shape when a task is proposed' would read more plainly. The person can raise this at the gate (SAL-PL-49m) if they want it changed. It is not a fault against the step. - note: No title line once written over design.md   The task asked for exactly three headings, so the file has no `# ` title. When it replaces design.md, the person may want one. The author already raised this for the gate. | 79824 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AFF56FF80E521B3A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,561 tests passed

## Tool calls

- implement attempt 1: `read_file` 14, `list_files` 1, `search_files` 2, `plan_step` 1
- review attempt 1: `read_file` 3, `list_files` 1, `search_files` 6

## Friction

- review finding: review attempt 1: passed with findings: "- note: Map checked against the task and the documents   `docs/salon/design-map.md` is 66 lines. It has exactly the three headings asked for, as `##` headings, and no other heading. It does not call itself a draft, names no `design-map.md` and cites no section of the old design.md. It holds no dates, incidents, history or list of decisions. `concepts/`, `manual/`, `styles/`, `plans/` and `plans/done/` all exist under `docs/salon/`. I checked these claims against their sources: the model designs and code runs it (design.md section 1); an author and its reviewer use different concrete models (manual/workflows.md:84); the Desk writes no file and proposes work (manual/server.md:44); a Specialist answers for an area of the repository (server.md, 'Specialist definitions'); escalation goes to the owner, then the Specialist, the Desk and the person (SAL-CN-3). The plan's tick of SAL-PL-49k is the only other change, and the step is built whole. - note: Hard to read: 'The design is free when a task is proposed'   In 'The process fits the work', the sentence 'The design is free when a task is proposed' leaves unclear what 'the design' refers to. 'A workflow may take any shape when a task is proposed' would read more plainly. The person can raise this at the gate (SAL-PL-49m) if they want it changed. It is not a fault against the step. - note: No title line once written over design.md   The task asked for exactly three headings, so the file has no `# ` title. When it replaces design.md, the person may want one. The author already raised this for the gate."

## Files reported changed

- `docs/salon/design-map.md`
