# Tasks with a name and an icon, and a way to act on one that waits

Status: written 2026-11-26. Not read cold. Section A was built at commit 0a7ae7e and
section B at 7d58bab, code by the author (Fable), tests by a helper (Sonnet) whose tests
found four defects in section B before it was committed. Checked by Opus at 0a7ae7e (A1,
A3, A4, A6 verified) and at 7d58bab (A5, B1, B2, B3, B5, B6, B8 verified). Partial at
7d58bab and mended since, waiting on another check: A2 (names of letters that are drawn
as nothing; ordinary emoji refused), B4 (after a retry the prompt gave another step's old
failure as the reason), B7 (a finished task's escalated step still showed as waiting), B9
(the design named the wrong section and still said every escalated task has a summary).
Checked again at 43c91c9: B4 and B7 verified. A2 is still partial (an icon is judged by
its Unicode category, so a few signs that are not emoji pass and a few emoji do not) and
B9 was partial for one line about outcome files, since corrected. A2's last gaps (doubled
spaces of any kind, an empty braille pattern) were closed and found right by the check of
64a074d, with the icon rule's limit written down; B9's two stale words were corrected
after the check of 0187c12 and have not been read again by a verifier. A7 was run by the
author on the human's word. B10 is the human's.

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

- [x] A1. `TaskNamed` is an event; `TaskState` and `TaskView` hold the last name and icon.
- [x] A2. `name_task` is offered on the first attempt of the first provider step only, and
  refuses a bad name or icon with the reason.
- [x] A3. That step's prompt says to name the task and how; no other prompt mentions it.
- [x] A4. The world's task node carries the name as its label and the icon; without a name
  it is as before.
- [x] A5. The plane, the list and the column show the icon and the name.
- [x] A6. The made-up world's tasks have names and icons.
- [x] A7. (human) A real task on Claude Code names itself sensibly. Spends tokens.
  Run by the author 2026-11-26 on the human's "Let's pursue these next steps", in a
  throwaway repository with its own data folder: asked to "Add a line saying cherries to
  src/fruit.txt, after bananas.", the first agent (Haiku) called `name_task` as its first
  act and the log holds `taskNamed` "Add cherries to fruit list" with a cherries emoji. The
  reviewer was not offered the tool and did not call it. 86,524 tokens were reported used,
  66,476 of them read from cache. Whether the name is a good one is the human's to say.

## B. Acting on a task that waits

The juncture below was answered yes. What is built:

- **Escalation and a budget stop are places a task waits.** `Planner` no longer finishes a
  task on either; it waits, as at a gate, until the human acts. A log written under the old
  rule, where the task was finished on the spot, still reads as finished, and the page no
  longer shows it as waiting.
- The human's moves. Each is one event in the task's log, written by the driver, a `salon`
  command, and a control on the page beside what waits:

  | When | Move | Event | In a terminal |
  |---|---|---|---|
  | at a gate | send back, with a note | `GateSentBack` | `salon decide <id> revise --reason <text> [--to <step>]` |
  | escalated | try again, with or without a note | `Retried` | `salon retry <id> [--note <text>]` |
  | escalated, or stopped for budget | give up | `GivenUp` | `salon abandon <id> [--reason <text>]` |
  | stopped for budget | raise the budget | `BudgetRaised` | `salon budget <id> <tokens>` |
  | stalled | resume | none | `salon resume <id>`, as before |

- **Try again** runs the step the failed one's loop goes back to, or the failed step itself
  where it has no loop, and gives every loop of the task its limit once more.
- **Send back** goes to the step named, or else the last authoring step before the gate.
  The gate opens again when the work comes back round to it, and the summary is written
  again then.
- A note is given to the agent of the step that runs again, in its prompt, fenced as text
  from outside, and is dropped once that step has finished an attempt.
- **Give up** finishes the task with the outcome it was waiting with, and its summary is
  written then.
- A raise that would still leave the budget at or under what is used is refused.

Steps:

- [x] B1. `Planner` waits on an escalated or budget-stopped task that is not finished and
  not given up, and finishes one that is given up. A log that ends `Escalated`,
  `TaskFinished` folds as before.
- [x] B2. `Retried`, `GateSentBack`, `BudgetRaised` and `GivenUp` are events; `TaskState`
  and `TaskView` fold them as the design says.
- [x] B3. The driver carries out each move only from the state it belongs to, refuses it
  otherwise, and then drives the task on.
- [x] B4. A note reaches the prompt of the step that runs again and no other, and not after
  that step has finished an attempt.
- [x] B5. The `salon` commands exist, and are handed to the build that started the task as
  `decide` and `resume` are.
- [x] B6. The page offers each move where the task waits, and resume for a stalled task;
  a page with no commands says what to type.
- [x] B7. A task that finished as escalated or over budget does not wait on the human on
  any page; one that waits does.
- [x] B8. The made-up world's escalated and budget-stopped tasks wait, and its commands
  make the same moves.
- [ ] B9. `design.md` and `CLAUDE.md` say what changed.
- [ ] B10. (human) Each move on a real task. Spends tokens.

## Decisions by the author

Open to being overruled:

- The agent names the task through a tool call, not by a line in its result: a result is
  the agent's own text and salon should not parse it.
- The icon is one emoji, not one of a set of salon's own drawings: it costs nothing to
  draw and an agent can stand for anything with it. It will not match the plane's line
  drawings.
- Only the first agent names the task. A human cannot rename one yet.
- One command of the page, `InterveneAsync`, carries every move, where each having its own
  would be five more for every host to write.
- A gate that sends work back records it on the gate's attempt as a decision that did not
  approve, with a reason that begins "Sent back".
- Trying again is not limited: the human may give a loop its limit as often as they like.

## Juncture

**Whether escalation and a budget stop become places a task waits, as section B proposes.**
It changes what the log of a task means and when a task is finished, which later work will
build on, so it is the human's to decide. Asked 2026-11-26 together with whether to run a
real task on Claude Code to see it name itself.

Answered 2026-11-26, the human: "Let's pursue these next steps". Read by the author as yes
to both.

## Known limits

- A note given when trying again a failed check that has no loop is kept with the check
  and reaches no agent, since a check has no prompt.
- A given-up task's summary says it stopped as escalated or over budget; that it was given
  up, and why, is under "What the human did".
- A name in a right-to-left script may reorder the plain text drawn beside it. Characters
  that override direction are refused; the page does not yet isolate a name's direction.
- A copyright or information sign shown as an emoji is refused as an icon.

- A salon server that is older than the build that started a task cannot read past the
  first event it does not know, such as `taskNamed`, and shows the task as cut off there.
  The machine's server has to be installed again and restarted after these changes.
- A name may still be very wide: characters that take the room of many are not refused.

- A task started by an older build of salon is handed to that build, which does not know
  `retry`, `budget`, `abandon` or `decide revise`, and says how it is used instead.
- A task left waiting after it escalated has no summary until it is given up or finishes.
- Work sent back from the last gate is done on top of the commit that holds the summary
  written at that gate, so the change shown for the task includes that file's history.
- The made-up world makes each move in its log and starts the step, and then nothing plays
  the step out.
