---
task: 20261127-0100-one-chat
date: 2026-11-27
stage: 0, the process by hand
description: One place to write a message: the bar, with a panel under it that holds the conversation and the commands
plans: docs/salon/plans/one_chat_plan.md
shape: one author (Fable); a helper (Sonnet) for the tests, four rounds, 55 mutations; verifiers (Opus), three rounds
stopped: built and checked; one step mended after its check and not read again; the look of it is the human's
---

# One chat, in the bar

## Why

The human: "We've ended up with 2 chats, the sidebar and the top bar. We should
consolidate, perhaps into the top bar", with research into how chat is done well in Blazor,
and the thought that focusing the bar "could drop down a chat widget" showing "available
commands as buttons, and conversation history".

In the same stretch: the first branch the Desk dispatched was merged by hand, cleanly; the
human asked that merging back become part of the workflow, and noted that a step of
SAL-TK-1 "used 3 million tokens" with no limit enforced. Both are written into the Desk
plan's open points with what the task's log and the code show.

## What was built

- The bar is the only place a message is written. Focus in it drops a panel that is not
  modal: the listener's conversation with its widgets, and the commands that apply as
  buttons that fill the box. A line beginning with a stroke shows commands or what was
  found instead. The panel can be pinned.
- Closed, the bar says who listens, that it is answering, and how many of its questions
  wait.
- The column holds detail, a "Message" button, and what waits in the conversation, each
  leading to the bar. A task's full-width page selects its task and writes through the bar
  too.
- `/` or Ctrl+K goes to the bar. Escape dismisses the panel and keeps the focus.

## Checks, as observed

- `dotnet build`: no warnings.
- Quick suite at 2b96f32: Core 685, MCP 18, adapter 96, UI 2598, host 295, engine 666, all
  passing. Since then: UI 2609 passing (the helper's run), host 295 passing at 14d2822.
  Engine and slow tests were not run again; nothing they cover changed.
- One run of the UI tests reported 1190 of 1190 passed in a second; the next, on the same
  binaries, 2589 of 2589. Nobody could explain it.
- Four screenshots of the mock world in headless Edge: the panel empty, with commands,
  and with long conversations. No person has used it.
- `bar.js` is run by no test.

## What verification found

- The helper: the new parameter was named with a word the plane's seam scan forbids.
- First check: text typed while a send was under way was erased when it finished, and a
  test asserted that as right. Picking a command from the typed list lost the focus. The
  task's full-width page still had its own box, and the bar there could address someone
  else. `/` reached past a modal.
- Second check: the same erasure through `/unarchive`; Escape from inside the panel dropped
  the focus to the page; Escape then Tab opened it again; an archived task's page made the
  bar address another repository's Desk; `aria-expanded` on a text box.
- Third check: a task brought back from the archive while its page was open stayed
  unselected.

## Decisions

The author's, open to being overruled: the panel is opened by a script and not by the
server or the stylesheet; Ctrl+K is taken everywhere, `/` only outside a box; command
buttons fill the box and do not run; "Sent to X" is no longer said, since the history
shows it; a widget's own boxes stay in the widget.

## Not done

- The human's: the look and feel in a browser, and keyboard use of the panel.
- B3's last fix read by a checker. Behaviour tests for the script.
- Budgets that bind, and merging back, which are plans of their own.

## Friction

- **The human's own salon task and this work shared one machine.** Twice the compiler died
  mid-build, with about twenty other build processes alive. A script that waits while a
  task is in its check step kept the two apart, and cost twenty minutes of waiting.
- **Each check found the last fix's neighbour.** Erased text was fixed in one handler and
  found in the other; focus lost on Escape was fixed from the box and found from the panel.
  The author fixed what was reported and did not look for the same fault beside it.
- **A deliberate change breaks a test someone else wrote to pin the old behaviour.** Four
  rounds with the helper were mostly that. It is the cost of not letting the author edit
  the checks, and it was paid in minutes each time.
- **Script has no tests.** The part most likely to be wrong on a real browser was checked
  only by two models reading it.
- **The scan that keeps layout words inside the plane caught an innocent `Box`.** It was
  right to be strict, and the name it forced is better.
