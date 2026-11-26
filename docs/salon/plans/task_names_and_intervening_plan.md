# Tasks with a name and an icon, and a way to act on one that waits

Status: written 2026-11-26. Not read cold. Nothing built. One juncture is open, and
section B waits on it.

## Goal

The human, 2026-11-26:

> - Agents should be instructed to name tasks succinctly, and to choose a representative icon
> - Currently "waiting on you" provides no actual way to retry, iterate or intervene that I
>   can see

## What is there now

- A task has no name. The page shows the first line of its description, cut.
- An agent can tell salon nothing about the task but its result. The only tools it is given
  are `build` and `test`, served over MCP by `Salon.Tools.Mcp` and carried out by
  `StepTools`.
- A task "waits on the human" in three ways, and only the first can be acted on:
  - **A gate.** The page offers Approve and Reject. Reject ends the task; there is no way
    to send the work back with a note.
  - **Escalated**, when a step failed with no loop or its loop is used up. `Planner` then
    finishes the task: `TaskFinished` with the outcome `Escalated` is written, and nothing
    in the engine can move it on. The page still shows it as waiting.
  - **Stopped for budget.** The same: finished, and shown as waiting.
- A stalled task, under way with nothing driving it, can be resumed only from a terminal
  with `salon resume`.

## A. A name and an icon

- A new tool, `name_task`, taking a name of at most 40 characters and one emoji. It is
  offered to the first step of a task that runs on a provider, on its first attempt, and
  that step's prompt tells the agent to call it before anything else: a few plain words for
  what the task is, not a sentence, and one emoji that stands for it.
- The call appends `TaskNamed { Name, Icon }` to the log. A later call replaces it. A name
  that is empty or too long, or an icon that is not one emoji, is refused with the reason,
  so the agent can try again.
- `TaskView` carries the name and the icon. `WorldNode.Label` is the name where there is
  one and the first line of the description otherwise, and a new `WorldNode.Icon` carries
  the emoji. The plane draws the icon in the task's mark in place of the state's glyph,
  whose sign stays at the corner; the list and the column show it before the name.
- A provider that takes no tools is given no instruction, and its tasks keep the first
  line of their description.

Steps:

- [ ] A1. `TaskNamed` is an event; `TaskState` and `TaskView` hold the last name and icon.
- [ ] A2. `name_task` is offered on the first attempt of the first provider step only, and
  refuses a bad name or icon with the reason.
- [ ] A3. That step's prompt says to name the task and how; no other prompt mentions it.
- [ ] A4. The world's task node carries the name as its label and the icon; without a name
  it is as before.
- [ ] A5. The plane, the list and the column show the icon and the name.
- [ ] A6. The made-up world's tasks have names and icons.
- [ ] A7. (human) A real task on Claude Code names itself sensibly. Spends tokens.

## B. Acting on a task that waits

Waits on the juncture below. The proposal:

- **Escalated and stopped-for-budget stop being the end of a task.** `Planner` waits on
  them as it waits on a gate, and the task finishes only when the human says so.
- The human's moves, each one event in the log, a `salon` command and a control on the
  page beside what is waiting:
  - at a gate: **approve**, **reject**, or **send back** to a step before it with a note,
    which that step's agent is given as the reason;
  - escalated: **try again**, with a note the failed step's agent is given, which allows
    the loop its limit once more; or **give up**, which finishes the task as escalated;
  - stopped for budget: **raise the budget** by a number of tokens and go on; or
    **give up**;
  - stalled: **resume**, from the page as well as the terminal.
- Tasks that already finished as escalated or over budget under the old rule stay
  finished, and the page stops showing them as waiting.

## Decisions by the author

Open to being overruled:

- The agent names the task through a tool call, not by a line in its result: a result is
  the agent's own text and salon should not parse it.
- The icon is one emoji, not one of a set of salon's own drawings: it costs nothing to
  draw and an agent can stand for anything with it. It will not match the plane's line
  drawings.
- Only the first agent names the task. A human cannot rename one yet.

## Open juncture

**Whether escalation and a budget stop become places a task waits, as section B proposes.**
It changes what the log of a task means and when a task is finished, which later work will
build on, so it is the human's to decide. Asked 2026-11-26; no answer yet.

## Known limits
