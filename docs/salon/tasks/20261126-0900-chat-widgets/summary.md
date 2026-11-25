---
task: 20261126-0900-chat-widgets
date: 2026-11-26
stage: 0, the process by hand
description: The conversation reads bottom-up and draws threads and choices as widgets
plan: docs/salon/plans/chat_plan.md
shape: one author (Fable) for the page; one helper (Sonnet) for the model, the made-up world and the tests, with mutations; one verifier (Opus), one round
stopped: built against the made-up world; A5 and C6 wait on one more look; B4 is the human's; the engine's tools are not built
---

# The chat

## Why

The human, 2026-11-26: "One area here that could really be worked on is the chat. A
bottom-up format is standard, and it needs to be capable of rendering mcp-driven widgets
like threads and choices."

## What was built

- **A conversation holds items**: messages, and widgets. A widget is the record of a call an
  agent made to a conversation tool, drawn by the tool's name. `ask` is a thread: a question
  with its background, what it blocks, its own replies and state. `choose` is a fork with a
  closed list of options, the one the agent elevates, any stake it has, and the one taken.
- **One command back**: answer a widget with an option or with words. Words in place of an
  option turn choices into a thread. The real commands refuse it, since nothing real can be
  talked to yet.
- **A made-up scene**, `questions`, with one of each and a thread that arrives while the
  page is open.
- **Bottom-up**: the conversation has a part of the column to itself under the detail, the
  newest at the bottom, the box fixed beneath, Enter to send.
- **The widgets on the page**: a thread that opens to its replies and a box; choices with
  each option's consequence and cost to undo; an unknown tool shown as its name and
  arguments with no controls; a strip above the box of what waits on the human.
- **One table** from tool name to component.
- **Waiting on the human**: a node with an open widget carries the sign on the plane, a
  second badge in the outline and the column, and counts in the sidebar.

## Checks, as observed

- `dotnet build`: no warnings.
- `dotnet test --filter "Speed!=slow"` at the last commit of this work: Core 232, UI 625,
  MCP 14, adapter 56, engine 246, host 180, all passing.
- Nobody drove a browser by hand. The author looked at two headless screenshots of the
  `questions` scene: a task selected with its agent's conversation docked, and the Desk.

## What verification found

- A node that waits only on a widget carried no sign on the plane and no word in the
  outline or the column; only its spoken name said so.
- A link selected from the plane or the address could have no row on the page in the
  outline, when the node it starts from was inside a closed task.
- The strip named its two widgets by type, so a third widget that could be answered was
  labelled with its tool's name twice. A widget now says what it is called and what it asks.
- A state for choices that nothing ever set was removed.
- Six mutations survived the tests, two of them in the script, which no test can run.

## Decisions

- "MCP-driven" was read as salon's own typed widgets raised through salon's tools, not as
  arbitrary interface sent by any MCP server. Put to the human twice and not answered
  either way; built on that reading.
- The names `ask` and `choose`. Section 9 of the design already gives boards an `ask`; one
  of the two is to be renamed when either is built.
- A thread's replies live inside it. The conversation is docked in the same column as the
  detail. An open widget makes its node wait on the human.

## Not done

- The engine's side: the tools, their events, and the answer going back to the agent.
- B4, the human's: that the view stays at the bottom as replies arrive and stays put when
  scrolled up.
- One more look at A5 and C6.

## Friction

- **A plan written and built in one sitting was not read cold first.** The verifier then
  found what a cold read is for: a state in the model nothing used, a tool name the design
  already had, and a seam described more generously than it was built.
- **Specifying the model exactly and handing it over worked.** The helper built it to the
  letter, and said where the letter ran out. The cost is that the author did not write the
  part most worth understanding.
- **The script is again the untested part.** Two of six surviving mutations were in fifty
  lines of script that the suite can only read as text. A second script module makes the
  case for a way to run them.
- **A question to the human that does not block is easy to never get answered.** The
  reading of "MCP-driven" was asked in passing, twice, while work went on. It should have
  been one message of its own.
