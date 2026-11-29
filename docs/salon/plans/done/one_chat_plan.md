# One chat, in the bar

## Why

The human, 2026-11-27: "We've ended up with 2 chats, the sidebar and the top bar. We should
consolidate, perhaps into the top bar. Do some research on how other chat solutions in
Blazor have made good UX. Consider that focusing the universal search bar could drop down a
chat widget, where we could do things like show available commands as buttons, and
conversation history."

Today a message can be written in two places: the bar, which shows nothing of the
conversation, and a box docked under the right-hand column, which shows it. They go to the
same listener by the same rule.

## Research

Read 2026-11-27: the chat components of Telerik, Syncfusion, DevExpress and Radzen for
Blazor; Slack's slash menu, Linear's command menu, VS Code's Quick Chat. Not reached:
MudBlazor, Fluent UI Blazor, Raycast, Notion.

Adopted:

- Suggestions as buttons that fill the box and do not send (DevExpress `PromptSuggestions`),
  in one row (Telerik `SuggestionsLayoutMode`).
- A stroke narrows a list of commands in place, each with its arguments (Slack).
- What is offered depends on the selection (Linear).
- A light chat surface that drops from a bar and closes again (VS Code Quick Chat), with
  who it goes to visible beside the box (`@participant`).
- "Is answering" as a line of the history; a button back to the newest, never a forced
  scroll (Telerik, Syncfusion). Both already here.
- The list of messages is a `role="log"` (Telerik).
- A real Send button beside Enter (Chrome's forms guidance).

Avoided, each a known fault of this kind of widget on Blazor Server:

- Closing on blur decided on the server: the click that follows the blur is lost. The panel
  is opened and closed in the browser, by a script, and only a press or the focus going
  elsewhere on the page closes it.
- Disabling the box while a message is sent: a disabled box loses focus and the panel
  would close. The handler refuses a second send instead.
- Deciding Enter on the server. The script does, and leaves a composing Enter alone.

## What it is

- **One box.** The bar is the only place a message is written. The column's docked
  conversation and its box go.
- **The panel.** Focus in the bar drops a panel under it. It is not modal: the page behind
  stays in view and usable, and using it closes the panel. Escape closes it. A pin keeps it
  open.
- **What the panel holds.** The conversation with the listener, with its widgets (a
  proposal is approved here). Under it, the commands that apply now, as buttons. While the
  line begins with a stroke, the conversation gives way to the commands or to what was
  found.
- **The bar when closed** says who the listener is, that it is answering, and how many of
  its questions wait on the person.
- **The column** keeps detail only. Where its subject can be talked to, a "Message" button
  opens the panel, and anything of the conversation that waits on the person is listed
  with a button that does the same.
- **Keys.** `/` or Ctrl+K anywhere outside a box goes to the bar. Enter sends, Shift+Enter
  makes a new line.

Left as they are: a board's messages and a link's, which are read in the column and never
written. A widget's own boxes (a reply in a thread, a proposal's description) stay in the
widget.

## Status

Built 2026-11-27 by the author (Fable); tests by a helper (Sonnet) in four rounds with 55
mutations, none surviving; checked by Opus three times, at 97b3b4d, 2b96f32 and 14d2822.
Every step is ticked but C3. B3 was verified at 14d2822 except that a task brought back
from the archive while its page was open did not take the selection; that was mended and
tested, and on 2026-11-28 B3 was read again against the code and the tests (below) and
ticked. C3 is the user's.

## Steps

### A. The panel

- [x] A1. `CommandBar` draws a panel beside its form, never inside it, holding the listener's conversation
  (`ConversationView` with no box of its own) or, for a line that begins with a stroke, the
  commands or what was found.
- [x] A2. The panel opens when focus comes into the bar or its panel and closes on Escape,
  on its Close, or when a press or the focus goes elsewhere on the page. Focus lost to
  nothing leaves it open. Pinned, it is always shown. Nothing on the server decides it but
  the pin.
- [x] A3. The commands that apply are drawn as buttons when the box is empty; pressing one
  fills the box and sends nothing. `/archive` is offered only with a task selected and
  `/close` only with a selection.
- [x] A4. The box is a textarea: Enter sends, Shift+Enter makes a new line, and it is never
  disabled. A second send while one is under way is refused.
- [x] A5. With the panel closed the bar still says who listens, that it is answering, and
  how many widgets wait.
- [x] A6. Escape in the bar or its panel closes the panel and leaves the focus in the box,
  and the panel stays shut while focus moves about the bar until something is typed or
  pressed there; `/` outside a
  box, and Ctrl+K anywhere, focus the box. Neither reaches past a modal.
- [x] A7. What is typed while a send is under way is kept when the send is done.

### B. The column

- [x] B1. The column docks no conversation and has no box.
- [x] B2. A subject with a listener of its own has a "Message" button that puts focus in
  the bar; open widgets of that conversation are listed with it.
- [x] B3. A task's full-width page selects the task, so the bar writes to its agent, and
  follows the world as it changes; a task the world does not hold leaves its repository
  selected. The conversation drawn there has no box, and a "Message" button leads to the bar.
  `Salon.UI/Pages/TaskPage.razor`: `OnParametersSet` selects the task, or its repository
  where the world does not hold it; `OnWorldChanged` takes the new world and, where the
  repository stands selected and the world now holds the task (one brought back from the
  archive), selects the task. `World/TaskSubject.razor` draws the agent's
  `ConversationView` with `Writes="false"` (no box) and a "Message" button that calls
  `Session.Talk`, shown while the agent is the listener. Tests in
  `tests/Salon.UI.Tests/OneChatTests.cs`: `OneChatTaskPageTests` (task selected and its
  agent the listener; no `form.say`; the button asks the session to talk; the bar and the
  page show one conversation and a message from the bar goes to the agent),
  `OneChatTaskPageEdgeTests` (a task the world does not hold selects its repository and
  the Desk listens), `OneChatTaskPageFollowTests` (the listener and button follow a changed
  world; a world that comes to hold the task takes the selection from the repository, and
  leaves a selection the user made; handlers are removed on disposal). The return from the
  archive is tested by a world that comes to hold the task, not by the archive command.

### C. Record

- [x] C1. `CLAUDE.md` and `design.md` say there is one chat and where.
- [x] C2. Build with no warnings; the quick suite passes.
- [ ] C3. (human) The look and feel of it in a browser.

## Known limits

- `bar.js` is checked by reading and by hand: no test runs it.
- Until `bar.js` has started, or if it cannot be loaded, the panel opens only when pinned.
- Nothing tells a screen reader that the panel has opened: `aria-expanded` is not allowed on
  a text box, and the panel is not a live region.
- Opening a task's full-width page makes its repository the current one, which a bare
  `/plane` opened afterwards then shows.
- Escape does not close a pinned panel; the pin's own button does.
- The panel is drawn, hidden, on every page, with the listener's whole conversation in it.
- The bar's form is a `search` landmark though it also sends messages.
