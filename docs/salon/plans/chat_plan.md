# The chat: bottom-up, with widgets an agent raises through a tool

Status: built 2026-11-26. The model and the made-up world were written by a helper (Sonnet)
to the author's specification, the page by the author (Fable), the tests by the helper
with some sixty mutations. Checked by Opus against commit dcbadfc with 30 mutations of its
own: A1 to A4, B1 to B3, C1 to C5, C7 and D1 verified and ticked. Partial then, fixed and
tested since with twelve more mutations, and not looked at again: A5 (a node waiting only on a widget carried no sign
on the plane and no word in the outline or the column) and C6 (the strip named its two
widgets by type, so a third open one was labelled by its tool's name). B4 is the human's.
The plan was not read cold before it was built.

## Goal

The human, 2026-11-26, on the column built in `canvas_plan.md`: "One area here that could
really be worked on is the chat. A bottom-up format is standard, and it needs to be capable
of rendering mcp-driven widgets like threads and choices."

Two things, then:

1. **The conversation reads bottom-up**, as chat does everywhere: the newest at the bottom,
   the box to write in fixed beneath it, the view staying at the bottom as things arrive
   unless the person has scrolled up to read.
2. **A conversation holds more than messages.** An agent can raise a *widget* through one of
   salon's tools, and the page draws it in the conversation as something to act on, not as
   text. The two the human names are the two `design.md` section 14 already asks for:
   - a **thread**: one open question, with its background, its replies kept together, and
     its own state (open, answered, withdrawn);
   - **choices**: a juncture, a closed list of options with what each leads to, the one the
     agent elevates if any, whether work goes on meanwhile, and the option taken.

## Not in this plan

- The engine's side: the MCP tools an agent calls to raise a thread or offer choices, the
  events that record them, and the answer going back as the tool's result. Nothing real can
  be talked to yet (`canvas_plan.md`); this plan fixes the shape those tools must have and
  builds the page against the made-up world, as the plane was built.
- Registering a question or a juncture with the Desk as `QN` or a juncture code (sections 15
  and 16). A widget carries an address field for it; nothing mints one.
- Widgets beyond these two. The seam for a third is a step here; the third is not.
- Rich text in messages. Text stays text; nothing is rendered as markup.

## Current state

- `Conversation` in `Salon.UI/IWorldFeed.cs` is a list of `WorldMessage(From, Text, At, Mine)`.
- `World/ConversationView.razor` draws it top-down in the flow of the column, with the box
  under the last message wherever that falls; a long detail above pushes it off the screen.
- `ITaskCommands.SendAsync(nodeId, text)` is the only way back.
- The made-up world answers a message with a canned reply two seconds later.

## Design

### What a conversation holds

A conversation is a list of **items**, oldest first. An item has an id unique in its
conversation, who it is from, when, and one of:

- **Message**: text.
- **Widget**: the record of one call an agent made to one of salon's conversation tools.
  It carries the tool's name, the arguments as typed data, a state, and the response once
  there is one. The page chooses how to draw it by the tool's name.

The two tools, and so the two widgets:

| Tool | Arguments | States | Response |
|---|---|---|---|
| `ask` | the question; its background; what it blocks | open, answered, withdrawn | replies in the thread, by the human and the agent; the agent marks it answered |
| `choose` | the fork; options, each with a label, what it leads to and what it costs to undo; the option elevated, if any, and why; any stake the agent has; whether work goes on with the elevated option meanwhile | open, chosen | the option taken and by whom; text in place of any option makes the item a thread |

- A thread's replies are items of their own, inside the thread, and are not in the main
  run of the conversation. The main run shows the thread as one item with its question, its
  state and how many replies it has; opening it shows the replies and a box to reply in.
- Answering choices with text that is none of the options is allowed and turns the widget
  into a thread holding that text, as section 14 says an answer outside the options does.
- A widget whose tool the page does not know is drawn as its tool name and its arguments as
  plain text, with no controls. Nothing is lost and nothing is guessed.

### The way back

`ITaskCommands` gains one command beside `SendAsync`: answering a widget, by node id, item
id and either an option's id or text. It is refused for a node that may not be talked to,
for an item that is not open, and for an option the widget does not have.

### Bottom-up

- When the selected thing has a conversation, the column is in two parts: the detail above,
  which scrolls by itself, and the conversation beneath, which keeps its own height and
  scrolls by itself. For a Desk, where there is little detail, the conversation takes the
  column.
- In the conversation the newest item is at the bottom and the box is fixed under the list.
- The list stays at the bottom when an item arrives, unless the person has scrolled up; then
  it stays where they are and a way back to the newest is shown for as long as they are
  scrolled up. This is done by the layout
  (a list that is anchored at its end), not by a script, as far as that holds; a script is
  added only if it does not.
- Enter sends; Shift+Enter makes a new line. The box keeps what was typed when a send is
  refused.
- Open widgets that wait on the human are also listed in a strip above the box, so one that
  has scrolled away is not lost. Choosing in the strip goes to the widget.
- A conversation with an open widget counts as waiting on the human: its node carries the
  sign for that on every skin.

### The seam for another widget

One table in `Salon.UI` maps a tool's name to the component that draws it. Adding a widget
is a component and a row, and a record of its own when it has arguments or a state to
carry; the record says what it is called and what it asks, for the strip. The components are given the item and a way to answer; they do
not reach the feed or the commands themselves.

## Steps

### A. The model and the made-up world

- [x] A1. `Conversation` holds items: messages and widgets, with ids, as above; `ask` and
  `choose` have typed arguments, states and responses. No markup anywhere.
- [x] A2. `ITaskCommands` has the answer command; the real commands refuse it.
- [x] A3. The made-up world: a scene's agent can raise a thread and offer choices; the
  human's reply in a thread gets an agent's reply and then "answered"; taking an option
  marks it chosen; text in place of an option turns the choices into a thread; each refusal
  above is refused and changes nothing.
- [x] A4. A scene, `questions`, has a Desk and a task's agent with, between them: an open
  thread, an answered thread, open choices with an elevated option, choices already made,
  and a widget of a tool the page does not know. It plays: a new thread arrives while the
  page is open.
- [ ] A5. A node with an open widget waits on the human in the world, and so in the
  sidebar's counts, the plane's signs and the outline's first group.

### B. Bottom-up

- [x] B1. The column is in two parts when there is a conversation; the conversation's box
  is on the page however long the detail is.
- [x] B2. Newest at the bottom; the list is anchored at its end by the stylesheet.
- [x] B3. Enter sends and Shift+Enter does not; a refused send keeps the text.
- [ ] B4. (human) The view stays at the bottom as replies arrive and stays put when
  scrolled up.

### C. Widgets

- [x] C1. A thread is drawn as one item with question, background, what it blocks, state
  and reply count; opened, it shows its replies oldest first and a box; replying sends the
  answer command.
- [x] C2. Choices are drawn as the fork, each option with what it leads to and what it
  costs to undo, the elevated one marked with the agent's reason and any stake, and whether
  work goes on meanwhile; taking one sends the answer command; "something else" takes text.
- [x] C3. A widget that is not open shows its outcome and has no controls. One for a node
  that may not be talked to, or with no commands on the host, has none either.
- [x] C4. An unknown tool's widget is drawn as its name and arguments in plain text.
- [x] C5. The strip above the box lists open widgets and going to one opens it.
- [ ] C6. The table from tool name to component is the only place a widget is chosen; a
  test adds a made-up widget by a row and sees it drawn.
- [x] C7. Every control has a spoken name; a thread and a set of choices can be worked by
  keyboard alone.

### D. Close

- [x] D1. `design.md` section 3 says a conversation holds widgets and names the two tools;
  section 14 points to them as the form its two observations take on the page; section 5
  lists `ask` and `choose` among the tools to come.
- [x] D2. A task summary with Friction.

## Decisions by the author

Open to being overruled:

- The engine's tools are not built here; the page is built against the made-up world first.
- "MCP-driven" is read as: a widget is the record of a tool call an agent made, drawn by
  the tool's name, and the human's response is that call's result. It is not read as the
  page rendering arbitrary interface that an MCP server sends.
- A thread's replies live inside the thread and not in the main run.
- The conversation is pinned beneath the detail in the same column, not a column of its own.
- An open widget makes its node wait on the human.

## Known limits

- Until the engine has the tools, only made-up agents raise widgets.
- No test drives a browser, so how the list holds its place while scrolling is the human's
  to check (B4).
