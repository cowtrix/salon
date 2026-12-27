---
task: 20261227-1805-specialist
address: SAL-TK-1027
workflow: specialist
stopped: gate
started: 2026-12-27T07:05:49Z
ended: 2026-12-27T07:07:16Z
branch: sal/tk-1027
base: dec86805b5be08553b23b91354981a152cb6fbbc
tokens: 89333
by-model: claude-opus-5-6=29598, claude-sonnet-5-6=30137
budget: 0
---

# Task 20261227-1805-specialist

## Task

> Create one file, `docs/salon/specialists/friction.json`: the definition of a new Specialist named `friction`. No definition exists in the repository yet, so there is no neighbour to copy.
>
> The person has settled the content. It is the definition in `docs/salon/plans/SAL-PL-91-feedback-from-the-page.md`, section "The friction Specialist". The file must hold this, and nothing more:
>
> ```json
> {
>   "name": "friction",
>   "parent": "desk",
>   "goal": "Make using salon smoother for the person and its agents: take up the person's feedback and agents' friction, find their causes, and see each to a fix or a reason not to",
>   "sources": ["docs/salon/design.md", "docs/salon/README.md"],
>   "progress": "Each piece of feedback is taken up or set aside with a reason; friction that recurs is fixed or has a reason not to be.",
>   "territory": "docs",
>   "workflows": [],
>   "rights": [],
>   "reads": ["feedback", "friction"],
>   "listeners": [
>     { "name": "feedback", "assignment": ["feedback-given"] }
>   ],
>   "cap": 2000000
> }
> ```
>
> Settled, so do not raise these as faults or change them:
>
> - `workflows` and `rights` are empty on purpose. The person chose that this Specialist starts no task that changes code: it proposes plans for the person to approve, and passes small fixes to the Desk.
> - The one listener hears only `feedback-given`. It has no `paths`, and `origin` is left out, which means `any`. Nothing wakes the Specialist for friction; it reads friction in the turns it has.
> - `cap` is a guess. The person looks at what the Specialist used after its first week and sets the cap again (step SAL-PL-91t).
> - It keeps no record file. Its record is the states of the feedback, its plans and its notes.
> - The section says that the definition is proposed after SAL-PL-91s. Step SAL-PL-91t has it after SAL-PL-91j, which has landed, and that is what the person wants. Do not wait for SAL-PL-91s and do not edit the plan.
>
> Where to look: `docs/salon/manual/server.md`, "Specialist definitions", says what each key holds and when a definition is refused. `src/Salon.Core/Specialists.cs` holds the checks. The scope `docs` is in `docs/salon/salon.json`.
>
> Done when `check_definition` finds no problem and the file's values are those above. If the check refuses a value, do not replace it with one of your own: say which value was refused and why.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| write | 1 | claude-sonnet-5-6 (high) | passed: I created `docs/salon/specialists/friction.json` with exactly the values you gave. `check_definition` found no problem, and I changed no other file.  Nothing is left undone, and as instructed I didn't edit the plan.  I haven't seen the Specialist run, so these are from `docs/salon/manual/server.md`, not from a test:  - **Feedback access:** `friction` gets the three feedback tools only if this repository is the one named to read feedback (`salon feedback take <repository>`). I didn't check which repository is named on your machine. If it isn't this one, the Specialist can read friction but not feedback. - **Activation:** whether a Specialist is active is set on each machine, not in the file. | 30137 | 5be0462e |
| review | 1 | claude-opus-5-6 (high) | passed: pass | 59196 |  |

## Texts that judged

- review attempt 1: role `F8F8C9B6EB895510`, templates `4479FB3B385C022F`

## Tool calls

- write attempt 1: `search_files` 4, `check_definition` 1, `list_files` 1
- review attempt 1: `check_definition` 1, `read_file` 1, `search_files` 6, `list_files` 1

## Friction

None the log has.

## Files reported changed

- `docs/salon/specialists/friction.json`
