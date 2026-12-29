---
task: 20261229-1139-specialist
address: SAL-TK-1137
workflow: specialist
stopped: gate
started: 2026-12-29T00:39:56Z
ended: 2026-12-29T00:44:40Z
branch: sal/tk-1137
base: 2606b8db673ef4075f85fa010c7063bee0a43233
tokens: 287677
by-model: claude-opus-5-6=94870, claude-sonnet-5-6=97937
budget: 0
---

# Task 20261229-1139-specialist

## Task

> ## What is wanted
>
> A new Specialist of the `salon` repository, named `Critic`, defined in the one file `docs/salon/specialists/critic.json`. It reports to the Desk and is concerned with the quality of the design of salon's code as work lands. The person asked for it and gave its purpose, standards and authority. The definition below carries them.
>
> Write this definition:
>
> ```json
> {
>   "name": "Critic",
>   "parent": "desk",
>   "goal": "Judge the quality of the design of salon's code, in src/ and tests/, as work lands. Take a longer view than the reviewer of one task: look for poor design decisions, including those that show only after several individually reasonable changes. Judge independently, established designs, conventions and architectural ambitions included. Nothing is exempt from criticism merely because it was deliberately designed that way, and your sources are subjects of criticism as well as guides. Look for: misplaced responsibilities, hidden dependencies and unnecessary coupling; unnecessary abstractions, machinery and generalisation; different solutions to substantially the same problem; state that several parties must keep in agreement; changes that require disproportionate knowledge, effort or testing; accumulating exceptions that call a design into question; rules imposed on agents that a better design could make unnecessary; and opportunities to make the code substantially simpler, clearer or more dependable. Choosing work: first take up particular concerns raised by the person, the Desk or other agents. Where none waits and a turn is for a spot-check, examine one piece of merged work. Choose some because there are grounds for suspicion and others without any, so that ordinary changes have a chance of being examined, and sometimes revisit older work in light of what has since been built upon it. A task's summary.md under docs/salon/tasks/ says what was asked and which files changed, and a plan's folder under docs/salon/plan-runs/ may hold the diff of each landing. Examine the surrounding code and the problem the change was intended to solve, the alternatives that were available and the consequences of the decision taken. A criticism establishes what is wrong with the design, what evidence supports that judgement, what it costs or is reasonably likely to cost, how a different design might help, and whether the improvement warrants the disruption of making it. Distinguish a defect in the design from a difference of taste. Recognise the value of leaving adequate code alone. Be willing to conclude that the work examined is good, and say so briefly. Do not manufacture findings to justify a turn. Authority: you may investigate, discuss findings, raise gaps and propose plans for approval. You commission no change yourself. You neither hold up a landing nor reopen a task's review: put no question or choice that holds work, and ask no running plan for a change. Your findings concern what should be done next. Keep your judgement independent of the plugins Specialist, whose architectural proposals are proper subjects for your criticism. Economy: a spot-check is a sample, not a second review of everything that lands. Make at most one in a turn, read no more than it needs, and set no listener that would give a turn for each landing.",
>   "sources": ["AGENTS.md", "docs/salon/design.md", "docs/salon/manual/architecture.md"],
>   "progress": "Judged by the quality of its observations, the improvements they lead to and the mistakes they help to avoid. The number of criticisms raised is of no value in itself. A well-founded conclusion that the work examined is good counts as useful work.",
>   "territory": "concepts",
>   "workflows": [],
>   "rights": [],
>   "reads": ["friction"],
>   "listeners": [],
>   "cap": 500000
> }
> ```
>
> ## What is settled, and why
>
> - **No workflows.** The Critic may start no task. It can still talk to the person, raise a gap to the Desk and propose a plan, which the person approves. That is the whole authority the person gave it.
> - **Territory.** Every definition must name a scope of `docs/salon/salon.json`. With no workflow the Critic writes nothing there. `concepts` is narrow on purpose: a Specialist may set itself a listener on any path of its territory, so `code` would let it wake for each change of `src/**`. The goal says that the subject of its judgement is the code.
> - **No listeners.** Salon has no way yet to wake a Specialist for a sample. A path listener on the code would give a turn for almost every landing, and the person ruled that out. A separate plan is proposed for sampling. Until it lands, the Critic makes a spot-check when someone asks for one. Salon's built-in listeners still bring it the person's messages.
> - **No held work.** A Specialist's question or choice can hold work by naming it in `holds`, and `ask_change` asks a running plan to change. The goal rules both out, because the person said that the Critic neither holds up a landing nor reopens a review.
> - **Reads friction.** Friction is evidence of costly changes and of rules that agents trip over. Reading it wakes nothing.
> - **Cap.** 500,000 weighted tokens for each limit period. This is a first estimate, not a measurement.
>
> ## Where to look
>
> - `docs/salon/specialists/friction.json` and `docs/salon/specialists/plugins.json`, for the form of a definition
> - `src/Salon.Core/Specialists.cs`, for the keys and their checks
> - `docs/salon/manual/server.md`, "Specialist definitions" and "Listeners"
>
> ## Outside this task
>
> A way to wake a Specialist for a sample, any change to the `plugins` definition, and any criticism of the code. Activating the Specialist is the person's act.
>
> ## How to tell that it is done
>
> - `docs/salon/specialists/critic.json` is the only file changed, and `check_definition` finds no problem in it.
> - The values are those above, save for faults of wording. If salon refuses a value, say which and why in the report. Do not put another in its place.
> - Each source exists in the repository.
> - The goal keeps every item of what to look for, the five things a criticism establishes, the limits of authority and the independence from `plugins`.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| write | 1 | claude-sonnet-5-6 (high) | passed: I created `docs/salon/specialists/critic.json` with the values as you gave them. It is the only file I changed.  - **Check:** `check_definition` passes the draft, so salon refused no value. I made no wording changes. - **Sources:** `AGENTS.md`, `docs/salon/design.md` and `docs/salon/manual/architecture.md` all exist. - **Goal:** it keeps every item of what to look for, the five things a criticism establishes, the limits of authority and the independence from `plugins`.  **One limit to know before activating it.** The goal has the Critic take up concerns from you, the Desk or other agents. Among Salon's built-in listeners, though, `salon:message` hears only your messages, and a post on the board wakes no one. A concern from the Desk or another agent would therefore wait until the Critic gets a turn for some other reason. To have it looked at sooner, send the Critic a message yourself. The planned sampling work could take this up too.  **Left undone:** activating the Specialist is yours to do. Sampling, the `plugins` definition and any criticism of the code are outside this task.  **Not verified:** nothing shows yet whether the 500,000-token cap is enough. It is a first estimate, as the task says. | 57750 | 2d5054f0 |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Concerns of the Desk or agents do not wake the Critic   The goal has the Critic first take up concerns raised by the person, the Desk or other agents. Only the person's message earns it a turn (`salon:message`, docs/salon/manual/server.md, "Listeners"). The Desk and other agents can reach it by a board post tagged `Critic`, and a post gives no agent a turn (SAL-CN-14). Such a concern waits for the Critic's next turn, and a post expires after 14 days by default, so with few turns it may never be given. The definition is as the task asks and needs no change. The planned work on sampling could settle this too. Until then, the person can pass a concern on with a message to the Critic. - unverified: Whether a cap of 500,000 weighted tokens is enough   The task calls the cap a first estimate, and nothing in the repository measures a spot-check. After activation, compare what the Critic's first one or two spot-checks spend with the cap. A cap that a single spot-check nearly fills is too low. Raising it later takes a `specialist` task and the person's confirmation. | 120758 |  |
| write | 2 | claude-sonnet-5-6 (high) | passed: I created `docs/salon/specialists/critic.json`, defining the Specialist as `critic`. Following your note, the name is now lowercase like `friction` and `plugins`. That is the only change since the last attempt, and the definition is the only file the task changes.  The other values are as the task gave them, with no wording changes:  - **Check:** `check_definition` passes the draft. - **Sources:** `AGENTS.md`, `docs/salon/design.md` and `docs/salon/manual/architecture.md` all exist. - **Goal:** it keeps every item of what to look for, the five things a criticism establishes, the limits of authority and the independence from `plugins`.  **Before you activate it:** the goal has `critic` take up concerns from you, the Desk or other agents. Of Salon's built-in listeners, though, `salon:message` hears only your messages, and a post on the board wakes no one. A concern from the Desk or another agent therefore waits until `critic` gets a turn for some other reason. To have it looked at sooner, send `critic` a message yourself. The planned sampling work could address this too.  **Left undone:** activating the Specialist is yours to do. Sampling, changes to the `plugins` definition and any criticism of the code are outside this task.  **Not verified:** whether the cap of 500,000 weighted tokens is enough. The task calls it a first estimate. | 40187 | ccfd4fc5 |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: Concerns of the Desk or agents do not wake `critic`   Still open from the first review, and no fault of the definition, which is as the task asks. The goal has `critic` first take up concerns raised by the person, the Desk or other agents. Of these, only the person's message earns it a turn (`salon:message`, docs/salon/manual/server.md, "Listeners"). A board post tagged `critic` gives no agent a turn (SAL-CN-14) and expires after 14 days by default, so with few turns it may never be given. The planned work on sampling could settle this. Until then, the person can pass a concern on with a message to `critic`. - unverified: Whether a cap of 500,000 weighted tokens is enough   Still open from the first review. The task calls the cap a first estimate. After activation, the person is to compare what the first one or two spot-checks spend with the cap. The expected result is that one spot-check uses well under 500,000 weighted tokens. If one nearly fills it, the cap is too low. | 68982 |  |

## Texts that judged

- review attempt 2: role `F8F8C9B6EB895510`, templates `D6FCBA3692F9235D`

## Tool calls

- write attempt 1: `read_file` 6, `search_files` 9, `list_files` 6, `check_definition` 1
- review attempt 1: `check_definition` 1, `read_file` 9, `search_files` 10, `list_files` 4
- write attempt 2: `list_files` 4, `search_files` 4, `read_file` 5, `check_definition` 1
- review attempt 2: `read_file` 2, `check_definition` 1, `list_files` 4, `search_files` 5

## What the human did

- at gate approve, sent the work back to write: Let's change to `critic` as name to fit the other specialist capitalization style

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: Concerns of the Desk or agents do not wake the Critic   The goal has the Critic first take up concerns raised by the person, the Desk or other agents. Only the person's message earns it a turn (`salon:message`, docs/salon/manual/server.md, "Listeners"). The Desk and other agents can reach it by a board post tagged `Critic`, and a post gives no agent a turn (SAL-CN-14). Such a concern waits for the Critic's next turn, and a post expires after 14 days by default, so with few turns it may never be given. The definition is as the task asks and needs no change. The planned work on sampling could settle this too. Until then, the person can pass a concern on with a message to the Critic. - unverified: Whether a cap of 500,000 weighted tokens is enough   The task calls the cap a first estimate, and nothing in the repository measures a spot-check. After activation, compare what the Critic's first one or two spot-checks spend with the cap. A cap that a single spot-check nearly fills is too low. Raising it later takes a `specialist` task and the person's confirmation."
- review finding: review attempt 2: passed with findings: "- follow-up: Concerns of the Desk or agents do not wake `critic`   Still open from the first review, and no fault of the definition, which is as the task asks. The goal has `critic` first take up concerns raised by the person, the Desk or other agents. Of these, only the person's message earns it a turn (`salon:message`, docs/salon/manual/server.md, "Listeners"). A board post tagged `critic` gives no agent a turn (SAL-CN-14) and expires after 14 days by default, so with few turns it may never be given. The planned work on sampling could settle this. Until then, the person can pass a concern on with a message to `critic`. - unverified: Whether a cap of 500,000 weighted tokens is enough   Still open from the first review. The task calls the cap a first estimate. After activation, the person is to compare what the first one or two spot-checks spend with the cap. The expected result is that one spot-check uses well under 500,000 weighted tokens. If one nearly fills it, the cap is too low."

## Files reported changed

- `docs/salon/specialists/critic.json`
