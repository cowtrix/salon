---
task: 20270102-0135-docs
address: SAL-TK-1312
workflow: docs
stopped: gate
started: 2027-01-01T14:35:18Z
ended: 2027-01-01T14:37:57Z
branch: sal/tk-1312
base: 1886fe323b0950c467008dd9f991704280c83f01
tokens: 246863
by-model: claude-opus-5-6=76592, claude-sonnet-5-6=93679
budget: 0
---

# Task 20270102-0135-docs

## Task

> Bring the documents up to date with SAL-TK-1302, which merged as 301f72e4: a Specialist may now propose a task with a workflow assembled for it, by giving `steps` and `loops` to `propose_task`, as the Desk can. That task could not write documents. Check each statement against the code: `ProposeTask` and `DesksAlone` in `src/Salon.Engine/SpecialistRoom.cs`, `DeskRoom.Assemble`, `src/Salon.Core/Texts/specialist.md`, `src/Salon.Core/Texts/specialist-proposing.md` and `src/Salon.Cli/ExplainCommand.cs`.
>
> 1. `docs/salon/manual/server.md`, "A Specialist proposes a task":
>    - The opening list of what a proposal carries ("optionally a workflow and a budget") leaves out assembled steps.
>    - "Any workflow a Desk may propose may be named ... A proposal that names none is a `plan` proposal." It is a `plan` proposal only where it gives no `steps` either. Say that a Specialist may give `steps` and `loops` in place of a name, under the Desk's rules and the same check of `writes`; that steps together with a name are refused; that a step may carry a right the repository offers, which the person sees on the proposal; and that approval starts the workflow that was shown.
>    - "The rest of the Desk's arguments are refused" no longer holds for `steps` and `loops`. The others stay refused: `builds`, `rewrites`, `stepModels`, `reshapes`, `after`, `rights` and `mends`.
>    - Say that a Specialist does not pass work up to the Desk only because no single workflow can write it.
> 2. `docs/salon/manual/workflows.md`, "A Desk may **assemble** a workflow for one task": a Specialist may too, in a proposal. `start_task` takes no steps. The passage on `stepModels` stays as it is, since a Specialist is refused that argument.
> 3. `docs/salon/manual/architecture.md`, "A workflow the Desk assembled had no source file, so the command does not report its source as missing": it may be a Specialist's too, and `salon explain` names no one. Say "An assembled workflow".
>
> Link to `workflows.md` from `server.md` in place of giving the rules of assembling twice. Keep the plain style of the manual, change no other passage, and do not describe work that has not merged. SAL-PL-124 will later let a Specialist give `after`; do not write of it.
>
> Done when no passage of the manual says that only the Desk assembles a workflow. No follow-up is needed.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| write | 1 | claude-sonnet-5-6 (high) | passed: I've updated the three manual pages to say a Specialist can propose a task with assembled steps.  - **`server.md`, "A Specialist proposes a task":**   - The list of what a proposal carries now includes assembled steps.   - It is a `plan` proposal only where it gives neither a workflow name nor `steps`.   - A new bullet covers `steps` and `loops` under the Desk's rules, linking to `workflows.md`. It says steps together with a name are refused, what rights a step may carry, and that approval starts the workflow that was shown.   - The refused arguments no longer include `steps` and `loops`.   - A new bullet says a Specialist doesn't pass work up only because no single workflow can write it. - **`workflows.md`:** says a Specialist may assemble a workflow in a proposal, and that `start_task` takes no steps. The `stepModels` passage is unchanged. - **`architecture.md`:** now says "An assembled workflow".  Three places are worded a bit more precisely than the brief, based on the code:  - **Rights:** only an *author* step may carry one. - **Passing work up:** nothing in code enforces this. It is an instruction in the Specialist's text, so the manual says a Specialist "is told not to". - **Gaps:** where assembling is available, the Specialist is also told that a file no workflow writes and no territory contains is still a gap. I added that sentence so the new bullet isn't read too widely.  Outside the manual, `docs/salon/design.md:40` still mentions only the Desk assembling a workflow. It doesn't say *only* the Desk, and I can't edit that file in this step. | 93679 | 0e337bb4 |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: design.md names only the Desk as assembling   docs/salon/design.md:40 says "and the Desk may assemble one for a single task". Since SAL-TK-1302 a Specialist may too, in a proposal. The sentence does not say that only the Desk may, and design.md is neither part of the manual nor within what the `docs` workflow may write, so this change was right to leave it. Suggested wording: "and one may be assembled for a single task". | 153184 |  |

## Texts that judged

- review attempt 1: role `F8F8C9B6EB895510`, templates `DF5324D104E7C1F4`

## Tool calls

- write attempt 1: `search_files` 22, `read_file` 20, `list_files` 1
- review attempt 1: `read_file` 9, `search_files` 14

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: design.md names only the Desk as assembling   docs/salon/design.md:40 says "and the Desk may assemble one for a single task". Since SAL-TK-1302 a Specialist may too, in a proposal. The sentence does not say that only the Desk may, and design.md is neither part of the manual nor within what the `docs` workflow may write, so this change was right to leave it. Suggested wording: "and one may be assembled for a single task"."

## Files reported changed

- `docs/salon/manual/architecture.md`
- `docs/salon/manual/server.md`
- `docs/salon/manual/workflows.md`
