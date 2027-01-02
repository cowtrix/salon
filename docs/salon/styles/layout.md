# Where things appear on the page

Read this before you plan, review or build anything drawn on the page. It says where each
thing goes. `visual.md` says how it looks, [widgets.md](widgets.md) how its controls
work and `language.md` how it is worded.

The places are the command bar, the right-hand column, the plane, the list (also called the
outline), the toolbar and, on a phone only, the strip. A task also has a page at full width,
spending has the Usage page, feedback has its list, and a phone that is not yet paired has the pairing page, which
has none of the places.

## Default layout and tool windows

The positions below give the default layout. Keep that layout usable without
configuration. [The manual](../manual/page.md) says what can be moved today.

When adopting Callistemon.Blazor's configurable layout on desktop:

- Let people resize, dock, group in tabs, hide and reopen tool windows. Offer a
  keyboard route to each operation. Remember the arrangement across visits and
  provide a way to restore the default.
- Keep a tool's commands, selection, draft and place in the data with the tool.
  Moving the right-hand column to the left must leave it following the same
  selection under either skin. Name commands for the tool, independent of its side.
- Fit the contents to the space the pane has. A narrow inspector can occur on a
  wide screen. Keep the phone rules below and preserve the desktop arrangement
  when switching widths.
- A refresh must leave the person at work. Keep focus and the visible row in place
  where they still exist. New results must not steal focus or reopen a hidden tool.

## The page

- The column follows the selection and is the same under every skin.
- A skin draws the world. Only a skin knows where anything is drawn.
- The header holds the bar and, in a button, the machine. The button says how much of the
  machine's budget is held, how many wait and any problem. It opens a panel of the commands
  that hold the machine, each with what it holds now of its claim, and of those waiting.
  A server whose build is not the one in use is such a problem. The command bar says it too, in
  one line above a conversation, only where the person has something to decide: something open or
  a draft that waits there, a plan's gate that waits on the owner whose conversation it is, or a
  selected task at its gate.
- The header ends with a button for feedback, an icon whose tip names its key, `Alt+Shift+F`.
  The button and the key open one dialog, for the kind, the words, the list of what was recorded
  about where the person was, each item with a button that removes it, and Send. Where it opens on
  a draft, "Use this place" stands beside "Recorded" and "Discard draft" at the start of the
  dialog's foot; asked to discard, the foot holds the question alone. Where no repository is
  named to read feedback, the foot says "Stays on this machine". The key works while the
  person writes, and not while a dialog is open. "Mark area", beside "Recorded", takes the dialog
  out of the way while the person draws a rectangle over the page; the dialog then returns. At
  phone width the open panels, hidden behind the dialog, show again while marking. "Add picture"
  stands before "Mark area". The attached picture, with a button that removes it, stands between
  the words and "Recorded", and why a file was refused is said there.
- The pieces of feedback are listed on a page at full width, `/feedback`, reached from the
  sidebar below Friction. Feedback is no sign that waits on the person: its link has no count.
- Everything that waits on the person shows as a sign on a mark, a count on a repository
  and a group in the list. There is no separate inbox. Advice, a fork that no work waits on,
  does not wait on the person and has none of these.
- A follow-up (SAL-CN-21) has its sign on its repository's one follow-ups' mark. The dialog
  that opens from that mark holds follow-ups only, so it is not a separate inbox.
- A view writes a plan's address once.
- A plan is called by its short title where it has one. Its full heading is in its details.
- A task's name and icon stand wherever it is named. A plan's icon stands in its square on the
  plane, in place of the document sign, and before its title elsewhere.
- An archived task is in no list but the Archive dialog, and in no count or skin.

## Where each thing is read and answered

- **A conversation with an agent takes place in the command bar, whatever opens it. It is
  never drawn in the right-hand column.**
- A Desk reply that was warned it gave the person no way to act is marked on the reply, in
  the bar, beside its evidence buttons.
- What an agent asks the person and waits on is in the bar, in that agent's conversation:
  - a plan's questions and choices, at a gate and away from one, in its owner's;
  - a change to a plan that waits, in its owner's, with every past change while the plan
    runs;
  - a planning task's questions and choices, in that of the task's agent;
  - a Desk's proposals and forks, in the Desk's;
  - a Specialist's proposals, questions and forks, in the Specialist's;
  - an escalation that waits on the person, with its suggested act, in that of whoever
    passed it up. A question a Specialist passes up is in the Desk's, under the
    Specialist's name;
  - a Desk's offer of "Approve" or "Complete step", in the Desk's, at the turn that made it.
    It draws the toolbar's button for that one landing or part, or says why the toolbar holds
    it off.
- A repository's board is read and posted to in the bar. What the person sends there is a
  post, and each post can be withdrawn there. Under its text each post shows a row of icons, one
  for each agent it tags or was given to, with the plan's address beside an owner's. An icon is
  in colour where the post was given, and its tip says when, with the turns taken since, or that
  the post is not yet given or has no record. Expired posts are marked; archived ones are folded.
  The column draws no post, and a board never waits on the person.
- An address in a text is a link. One of a task, a plan or a step selects its node in the
  column, and goes to the plane from a page that has no column. One of an archived task goes
  to the task's page. A `PR` address shows its item in the agent's conversation in the bar.
  A link pressed in the dialog of a long text closes the dialog. Where it selects a node, the
  focus moves to what it opens, so a panel of the bar that is not pinned closes too.
- What the person reads or starts stays on the page: a diff, a log, a transcript, a report,
  a check's output, a gate's `Read:` quotations, the toolbar's acts and the column's detail
  of an escalation. A Desk's draft of an act is the exception: it is an item in the bar,
  and its send button there is the toolbar's act, as an escalation's suggested act is.
- A Desk's draft is in the Desk's conversation, in the bar. It is a pending item with the
  Desk's text in a box the person edits, and the buttons "Return to Desk", the send button
  and "Dismiss". The send button is "Send back", "Retry with a note" or "Send", by the act.
  A sent draft folds to one line. A draft that is replaced, or whose subject has moved on,
  has no buttons and keeps its text to copy. Edits not yet sent are kept in the browser,
  for each repository, checkout and draft, and are dropped once the draft is sent or
  dismissed. Another checkout's drafts and edits are not shown. A fork option that carries
  a draft says so, and taking it opens the draft with focus in its box. The column draws no
  draft.
- A question about a quoted passage and its answer are in the bar, in the Desk's conversation.
  The plan and gate named over the question lead back to the landing, and the open panel holds the
  way back to a question set aside, since it lies over the header's.
  The way back to the passage stands beside each such question and on the reply that answered
  it, and opens the recorded quotation in the page's reading dialog, over the panel. Closing it
  returns to the control that opened it. The column draws neither the exchange nor a copy.
- The evidence a Desk read for a reply is reached from buttons on that reply, in the bar, and
  opens in the page's reading dialog, over the panel. Closing it returns to its button. The
  column draws no copy.
- The evidence behind a quoted account is reached from an "Evidence" button beside the quotation,
  on the plan and on the gate's step, and opens in the same dialog, a part for each attempt the
  account was taken from. It asks no agent, so it needs no Desk and stands on a server that only
  reads. Closing it returns to its button.
- A task's page at full width also draws the conversation with the task's agent, in its Step
  tab, with no box to write in.

## The command bar

- The header's bar is the one place a message is written. The exception is the text of a
  Desk's draft, which is edited in its item and sent from there.
- A line that begins with `/` is a command. Any other line goes to the listener. Plain text
  is never a search. The one exception: while a question with an attached quotation is being
  composed, a leading `/` is plain text, and no command list, "Command" label or `/` key is
  shown for it.
- Such a question is for that repository's Desk, whatever is selected or listened to. Apart
  from the box, the panel shows the Desk, the plan and gate, the short commit and the
  quotation's source. The subject is fixed when "Ask Desk" is pressed. The question is held
  apart from the ordinary line, and one left unsent is returned to from the header.
- When such a question has been sent, the bar is held on that Desk, so that the reply stays
  beside the landing. The selection does not change, and the panel is open on the Desk: it
  names the Desk as listener and shows the question, the reply and the reply's evidence
  buttons. A line typed while held goes to the Desk. The panel has "Back to" the selection's
  own listener. Only a send that is done holds the bar: a refused one does not, and neither
  does a question put aside or replaced while it was on its way. A question saved while the
  Desk is paused holds it too, and the panel shows the question waiting for the Desk.
- The hold ends by "Back to", by any change of selection, by going to another repository, or
  by "Ask Desk" on a new quotation, which opens a question in its place. Closing the panel or
  pressing Escape does not end it; the bar names the Desk until it ends. A page that only
  reads sends nothing, so holds nothing. A chat opened on a phone ends the hold too.
- Held, the ordinary draft written before is not in the box. It is there again, unchanged,
  when the hold ends. Words typed while held and not sent are kept in the session apart from
  it, and are in the box the next time the bar is held.
- Unsent words in the bar (the ordinary line, held words and questions) are kept in the
  browser over a reload. A reload holds the bar on nothing and opens no question.
- The bar names the listener before anything is sent, and only one that may be talked to.
- Focus in the bar drops a panel below it, with the conversation and the commands that apply
  as buttons. The panel is not modal and can be pinned.
- In the panel the box is at the top.
- At every width, and wherever a conversation stands, it is drawn in one column of rows, newest
  first by time. A row is a message with its actions inside it. Each open action is a whole card;
  each answered or ended one is a line that opens. An action no message prompted has a row of
  its own, headed by what it belongs to where that is said. Those of one gate or task that have no
  message between them share a row. A row whose time is not known stands first. Drafts are placed
  the same way, and are drawn in the command bar only.
- Each hand-over has such a row of its own, also where a message prompted the turn, placed by
  when it was asked for, or made where nobody asked. It is one line: it waits or is under way, the
  session ended, or it did not and why. It is no pending item, and nothing counts or marks it as
  waiting. The line of one that ended the session opens the agent's note in a dialog, where this
  checkout may be told it.
- The talk between the person and the chat's own agent stands out: the person's messages are
  filled, the agent's are tinted, and both are always whole. What salon or another agent says is
  quieter: an outline, quieter words and, before the sender, an icon of its own, with the sender's
  word "salon" or that agent's name. A long one is drawn as one line that opens the whole in a
  dialog. A row's actions look and fold the same whoever wrote its message: they are never inside
  that line.
- In the command bar, markers above and below the list count the open actions out of sight, a
  Desk's offer not among them, and a press goes to the nearest. They and "Newest ↑" stand
  outside the part that scrolls, in room that is kept when they are not shown. Where the list
  does not scroll by itself, there are none.
- Once an open action is answered, the focus goes to the next open action of the same row, else
  of a later row, else to the box to write in; where there is no box, as on a task's own page,
  to the line of the one answered. After "Start now" or "Drop wait" it goes to that proposal's
  own line.
- Where the list is scrolled away from the top, messages that arrive above do not move the rows
  being read. At the top, the list stays at the top. "Newest ↑" still takes it there.
- What salon says of a taken answer stands above the list; where the whole page scrolls, it
  stays at the top of the window.
- Every pending item has one shape: a header with who put it and its kind, the body, the
  buttons that answer it and a state line. A recommendation of what it approves stands directly
  under those buttons: on a proposal under the row of "Approve" and "Decline", or under
  "Details" where the viewer cannot answer, and on a change under its buttons or commands. Open,
  it has its buttons. A fork and a question of a
  Desk or a Specialist have "Dismiss" among them, and the field for a reason appears once
  "Dismiss" is pressed. Answered, it is one line with the answer and who gave it. While an
  answered fork or question still holds work, it says under that line that the agent has still
  to act on the answer, and why no turn is coming, and has the button "Release". Ended, it is
  one greyed line with no buttons, which
  says who ended it and why where that is recorded. An
  answer in words is a reply in the item's thread. A Desk's draft is an exception: its
  text is edited in the item, Enter there makes a new line, and nothing is a reply. So is
  a proposal that waits or is held: on a page that may write, it keeps "Drop wait" in its
  header, and "Start now" too where no fork holds it, outside the fold, or beside its line where
  it is drawn as one line, in one row that wraps. So is a matter a Specialist passed to the Desk, which has no button
  that answers it. While it waits for the Desk it is one line saying "Waiting for the Desk's
  turn" or "Being answered". Answered, its line says "Answered", with "Reply" beside it to go
  to the Desk's message, where the Desk said one. Not answered, it is an open card with the
  reason: a gap says to send the Desk a message and waits on the person, and a task's or a
  plan's matter says where it waits and is neither counted nor marked again. A proposal's
  links to work (its task, the plan that task writes, and what it waits on) stand beside its
  badge, outside the fold and outside the button of its folded line, so they are read with the
  card shut and pressing one never opens or folds it. A folded line with such links has its
  badge outside the button too. Where the row has no room, as on a phone, the badge and the
  links go under the title together, and a link that does not fit beside the badge wraps.
- The closed bar always shows the count of the listener's open items, advice and a Desk's offers
  not among them, also while a command is typed. Where other agents have open items, it shows
  their total and the first agent's name. Pressing that points the bar there. An offer is not
  counted or marked, and sends no phone notice, because the plan's gate or step already shows
  the wait.
- Pointing the bar elsewhere hides nothing and answers nothing. Each item stays in the
  conversation of the agent that put it.
- The empty box reads "Message…", with `/` shown apart as a key.
- Pressing the mark of a plan's owner, a Desk or a Specialist selects it, so the column
  shows its detail. Where it may be talked to, the press also points the bar at it and opens
  the panel. A "Message" button does the same, and a board's mark does too.
- At 640 pixels and below, a press on the mark of an agent that may be talked to, or on the
  bar's name of one that has something waiting, selects nothing. It points the bar at the agent
  and opens the panel, and the selection and the column stay as they were. The panel has "Back
  to" the selection's own listener. The pointing ends by "Back to", by any change of selection
  or repository, by a new hold, and by a "Message" or waiting button, which opens the chat it
  names. Closing the panel does not end it. A reload points the bar at nothing.
- At 640 pixels and below the panel has "Details" for the listener. It closes the panel and
  opens the listener's column, on the plane where the page has no column. The closed bar has
  the same as an icon button at its far right, which opens no panel.

## The right-hand column

- It shows the detail of what is selected, and a way to the bar.
- Each found quotation of a landing that waits has "Ask Desk" beside it, which opens the
  question in the bar and keeps the selection.
- A recommendation of the thing the toolbar approves stands directly under the toolbar, one
  line for each agent, before anything else.
- It leads with the person. From the top: title and state, the toolbar, a task's facts in
  one line, what waits on the person, then figures and findings, then what is folded away. A
  Desk's column, below, orders its own.
- A fact is shown once and has one home. What may stand twice: a figure that says why work
  stopped, a count on a tab, a letter that points at a step's row, and a tip or spoken label
  that repeats what is drawn.
  - A plan's budget, territory and branch are one block above its steps, below what waits,
    the checks and "Over estimate", on the plan's own view and no step's. The budget comes
    first: before approval the figure to be approved, with its working folded, and beside a
    budget the document names, the steps' total in the fold's summary; after it,
    while the plan runs, what is used, the limit and what is left, with a bar, and with no
    limit only what is used. A finished or declined plan shows no budget. Territory and branch
    stand under it. Territory is a fold, open before approval and closed after, and the branch
    shows from approval on.
  - A task's tokens and budget are in its Budget tab. A merge's column has neither; the
    merge's task has them.
  - The latest commit is in a Desk's Commits tab.
  - A plan's steps are one list below that block, in every state of the plan, and it is their
    home. A row is a button that selects its step. In text it holds the letter, the whole
    title, the state in words with an icon, "waiting inside", "yours" and "spends" where they
    hold, and every wait the document gives. Rows stand under the gate that lands them, none
    above a row of its group that it waits on. A group whose gate has landed is one fold, open
    where a row of it waits on the person or has failed. Above the list a step is named by its
    letter alone: each that waits on the person or has failed is a button that selects it, and
    what is left to do and what is kept are counts.
- A plan's "Over estimate" list is the home of its overruns: one line for each step over its
  estimate, with its letter, as a button that selects the step, and the amount over. It is a
  figure. It stands after what waits on the person, directly above the budget, or in that
  place where no budget is drawn, and is never folded. A step's own view says "Over
  estimate" with the amount above its "Tasks" heading.
- Why a gate asks again (SAL-CN-10) is plain text where the gate's landing stands, in the
  plan's column and the gate's, above the landing where one is shown. It is no banner or
  warning, is never folded and is never only in a hint. The checks' "Started again" line is
  left out where it would only say the same.
- The breadcrumbs above the title hold only what is above the selection. A Close control
  clears the selection. A Widen control gives the column more room.
- A task's facts are one line below the toolbar: workflow, branch, for a task waiting to merge
  its place in the queue and the queue's branch, and start time. The line opens in place into
  the rest. Decisions and errors are never folded into it.
- A plan step with one task has no view of its own. Its state and its brief are in the
  task's breadcrumbs, and what it asks of the person is below the toolbar.
- What waits on the person is never folded behind the figures. For each open item of the
  selection a `.waits` button points the bar at its speaker. A Specialist's column has none:
  it says only how many questions wait in the chat. A Desk's column keeps what waits on the
  person in its first tab, below.
- A question or a choice is not drawn or answered in the column.
- A report's suggested act is drawn under the report, with its reason and a way to the bar,
  not a button that acts. It shows only while the toolbar offers that act. An escalation's
  suggested act is a button of its item in the bar, and asks before it acts. A Desk's offer
  has its button there too, which acts as the toolbar's does. The column draws no suggested
  toolbar.
- A Desk's column puts its facts above its lists, and each list in a tab of its own. Above
  the tabs, kept compact: its own problem, a failed read of its notes or of the merge queues,
  what the Desk is doing, and the counts that are not zero. Then the
  tabs: Waiting on you, Tasks, Merge queue, Plans, Notes and Commits.
  - The problems are never folded or put in a tab.
  - What waits on the person is in a tab, but stays in sight: that tab is first, is shown
    where nothing has been chosen and something waits, and its count, marked as waiting on the
    person while it is above zero, is in the strip whichever tab is open.
  - A tab never comes or goes by what it holds, here and in a Specialist's column: a person
    finds each where it was. A tab holds one kind of list and carries its count, zero too.
    An empty one holds one plain, true line, and nothing of an empty list. What could not be
    read is not drawn as none: the tab bears no count, and its line says that it is not read
    or not available.
  - The tab on show does not change while it is looked at, also where it empties. Where
    nothing is on show or chosen, it is the first with entries, or else the first.
  - Tasks holds a row for each task under way that does not wait on the person (stalled
    first, then paused, then waiting, then running; every one in place,
    [visual.md](visual.md#lists-in-a-column) rule 20).
  - A plan listed as waiting is not listed again in Plans.
  - The repository's last commits, in Commits, are newest first, as a vertical history.
- A Specialist's column shows, under the title, its toolbar and then what needs the person:
  what the last act said, the model, why it cannot run, a failed turn, listeners that cannot
  be read, its difference and how many questions wait. Then four tabs: Status, Work, Notes and
  Listeners.
  - Every tab but Status carries its count, by the rule of a Desk's tabs above. Status is the
    default. Listeners is left out only where the host offers no Specialist commands, which
    does not change while the page is up. Its acts stay under an empty list.
  - The chosen tab is kept for each Specialist, also where it empties.
  - Status holds its goal, progress, last turn, its last sample where it asks for samples,
    whether it takes a turn, what runs, why it will take a turn (every reason in place,
    [visual.md](visual.md#lists-in-a-column) rule 20), and what it spent of its cap with the
    repository's line under it.
    Under "Waits on" it lists the tasks the Specialist waits on, each selecting its task. A
    task that has ended is not listed.
  - Work holds the plans that hold it and the tasks it delegated, under one count.
  - Notes holds its local notes, and Listeners its listeners.
  - A goal, progress or note longer than a few lines shows its first line and opens whole.
- A Specialist's difference stands open wherever it has one and is not archived: the rows
  that differ, the rows that are the same behind a count, and what was withdrawn already. A
  declined one stays, marked "Declined". It is replaced only when the column is opened again
  or after an act, so that what is read is what the buttons send. At every width each field
  is a block headed by its name, with "Current" and then "Proposed", one below the other; a
  field that is the same shows its one value. With nothing accepted yet, only the proposed
  values are shown. A long value shows its first line and opens whole.
- A plan's move is answered in parts, below the toolbar, on the plan and on the step it was
  made from: a verdict, facts and warnings. Warnings and what to do next are
  never folded. An approval's answer has no facts, since the column holds the
  steps, budget, territory and branch. The answer to a change decided in the bar is shown in
  the bar as well.
- A plan's state and next step are separate fields: state, check, elapsed time and next
  steps. A routine cause is in a hint. A failure, blocked work or a required decision is
  never only in a hint.
- Work that a fork holds says "Held by" with the fork's address, as a field or on a pending
  item's state line, never only in a hint. An approved proposal's badge says "Waiting on", and
  the fork's address follows it, among whatever else is awaited. Once the fork is answered, each
  also says that the agent has still to act on the answer, and why no turn is coming. Pressing
  the address opens the fork in the agent's conversation in the bar; the fork is not drawn in the
  column.
- A plan's checks and a gate's checks are drawn as a task's checks are.
- A landing is what waits on the person, and holds, in this order: the gate's text, the
  quotations, the chosen pictures, the owner's findings, what the reviews left unsettled, the
  carried checks and the checks left out, and last its size, which opens the diff. Only the
  diff is folded.
- An escalation shows in the column its title, who has it and what was said in passing it
  up, with its full text behind a button.

## A task's body

A task, one of its steps and one of its attempts are one view, in the column and on the task
page.

- Above the tabs stand only the head, the toolbar, the facts and what needs the person.
  A task's overrun of its estimate is part of the head, and is never folded. Nothing follows
  the open panel.
- The tabs are Step, Workflow, Brief, Budget, Change and Records. Each thing is in one tab,
  with one exception: the summary of a step that waits for approval repeats short previews of
  the brief, the report and the pictures, each leading to the whole thing. The summary of a
  planning task also shows the plan it wrote, whole and not as a preview, as that is what is
  approved.
- Step opens for a new selection. An update of the feed keeps the tab.
- **Step** is the chosen attempt. The transcript is its main reading and is shown without
  opening anything. A report stands before the transcript only where it asks something of
  the person, and after it otherwise.
- The Step tab of a gate that waits holds the summary for approval, above the checks: the
  task's description, the size of the change, the latest verdicts, what is unsettled and the
  pictures agents chose. An empty part is left out, except review and checks, which say
  that none ran. A decided gate shows the decision instead.
- The follow-up a task leaves is in the Step tab of its waiting gate, below the summary and
  above the checks. It is no part of the summary and is in no other tab.
- A planning task's summary opens with one line of verdicts, checks and the number unsettled,
  then the plan document, open and whole in the page's own scroll: no preview, fold or scroll
  box. The other parts follow it.
- In the transcript the agent's text is the main reading, and each call is one collapsed
  line. A `look` call also shows its thumbnails beneath that line. The transcript scrolls in
  a view of its own, follows the newest entry and can be searched.
- **Workflow** is the graph of the task, with each step's state and model.
- **Brief** shows only recorded texts, each with its source, and says that the whole prompt
  is not recorded.
- **Budget** is the spend against the task's limit, by step and by model, and shows the
  step's estimate beside it.
- **Change** holds the attempt's write scope and files, as one tree, apart from the task's
  diff.
- **Records** holds the task's report, friction, summary and outcome.

A report of a step's attempt is drawn in this order:

1. The verdict, with an icon and a colour.
2. Salon's figures for the work.
3. A row for each finding, with its detail closed.
4. The whole result, one click away. With no findings, its first line stands here and opens the
   rest.

## The toolbar

- Every act on a task and on its gate, merge, agents and attempts is in one toolbar, under
  the title. It is the same in the column and on the task page. A plan and its step have the
  same toolbar, except that a step's offers no pause acts. The exception is an act a Desk
  has drafted: its send button is in the draft's item in the bar, and the toolbar's own
  button for the act stays.
- A toolbar that offers Approve for a task, a plan's approval or a landing has the
  recommendations of that thing under its buttons, also where it draws the one act that a
  conversation item suggests. One that offers only another act has none. They are lines of text,
  never buttons, and they wrap.
- A follow-up offers Complete step, Fail step and Drop step as the step it was made from
  does; one made from a part offers that part's alone.
- A Desk and a repository have one that offers Message, Pause, Resume and Abort.
- A Specialist has one too: Activate, or Confirm and Decline while its difference waits;
  Retry; Resume; Message; Confirm, once the difference is declined; Pause; Abort; Rescan;
  Archive. An act its state has no use for is left out. Resume that the repository's pause
  withholds is said, after Message, and Archive is disabled while work runs.
- A device paired from away is offered those acts on a Specialist but Rescan and Archive, and
  no control that sets, removes, promotes or previews a listener. Where the machine's page
  would offer one of these, and only there, the column says so in a few muted words: "At the
  machine: Rescan, Archive" under the toolbar, and in the Listeners tab "At the machine:" with
  those of Add listener, Edit, Remove, Preview rescan and Promote that apply.
- A Specialist's difference is decided in the toolbar and not beside its rows: it has at
  most one, so a button there cannot mean another.
- The main act is first. The act that ends the thing is last and apart: Decline for a task or
  a plan, Drop step for a failed step, after the plan's Decline where both show, and Archive
  for a Specialist, whose Decline refuses one difference and acts at once. Revert is behind a
  menu, and so are a plan's Pause owner and Abort owner.
- Opening a task at full width is an icon in the column's toolbar.
- A note's field appears after its act is pressed. Approve carries none. The Decline of a
  task or a plan asks again, as do Abort, Drop step and a Specialist's Archive.
- What each state offers is in `src/Salon.UI/Acts.cs`, apart from the drawing.
- A plan change is decided on its item in the conversation with the plan's owner, Approve
  and then Decline, and never in the toolbar. The answer to a change decided in the bar is
  shown in the bar, above the conversation, until closed.
- A plan's choice is not answered from the toolbar. Approve is off while a choice of the
  gate has no answer, and while a fork holds the gate or the landing, which "Held by" says
  without hovering.

## The plane

- Repositories are regions, drawn as circles, with the Desk at each centre and the work
  round it.
- State is told by colour, icon and a progress ring.
- The Desk's mark is labelled. An agent that lasts (a Desk, a plan's owner, a Specialist) is
  a circle with a second ring, also in the header of its conversation. At the top a Specialist
  is a segment of the doughnut instead, and the key shows it so.
- Within those rings a Desk has a lamp, the same for every Desk and fixed by salon, a
  Specialist its emoji, or its name's initial while it has none, and a plan's owner nothing.
  A Desk's and a Specialist's mark is drawn so wherever its mark or name heads something: on
  the plane, in the key, in the header of its conversation, in the rows of the list and in the
  headings of the column. The icon is never all that names the agent, and a screen reader does
  not read it. The one exception is the row of icons under a post of the board, with no name
  beside an icon. There the name and how the delivery stands are in the icon's tip, and a screen
  reader is given the same words as its label.
- A Specialist is a child of its repository's Desk, on the plane and in the list.
- At the top no line runs from a repository's centre to what belongs to it. A line there
  links one thing to another.
- One scene is drawn at a time: the top, or the inside of the selected plan, step or task.
  Nothing is drawn over anything else.
- A plan's background fits its tree: it is as wide and as high as the tree needs.
- A scene draws the links between its parts. A step's scene, and that of a step's task,
  draws its links to the steps before and after it.
- The skin adds lines from what holds a scene to what is in it: in a task's scene into the
  first part of its flow and back from the last, in a plan's into each step that comes after
  none and out from each gate.
- Every task ends in a Merge node after its gate.
- A repository is concentric circles round its Desk, the same at every width.
- One segmented doughnut stands close round the Desk, a clear gap between them: a segment for
  each Specialist, the Board and the Archive control, all of one angle, with small even gaps.
  A Specialist's segment is filled, with its emoji or initial and a bold name. The Board and
  the Archive control are fixtures: thinner, a grey outline, no fill, a line icon and a muted
  name in normal weight. No colour tells the two kinds apart.
- With a Specialist, the Board and then the Archive control stand side by side at the bottom,
  parted from the Specialists by wider gaps. The Specialists fill the rest from the left over
  the top. With none the two are half rings, the Board above the Desk and the control below. A
  repository whose folder is missing has no Board.
- A segment carries its state on its outline, fill and signs. Selection, hover and focus show
  on the whole segment. The doughnut's size follows from the number of segments alone.
- A name runs along a segment's outer edge, turned to read left to right on the lower half;
  exactly left or right counts as upper. It is cut to fit, the whole name in the tip.
- The outer circles hold the plans and the tasks of no plan together. Where no two of them are
  connected they are spread evenly round each circle, the oldest innermost. No more circles are
  used than hold them.
- A task's age is the date and time its id begins with. A plan's is that of the oldest task
  inside it, and a plan with none yet counts as the newest. Equal ages go by the number of the
  address.
- Plans that wait on one another, directly or through others, form a group. It may stand on
  two neighbouring circles, so that a plan several wait on stands among them. Two plans joined
  by a line stand at most 560 apart, centre to centre, where the group's shape allows. Where it
  does not, as when many wait on one, each plan of the group is still reached from each other by
  steps of at most 560 between its plans. A mark outside a group stands at least 600 from every
  mark of the group. The second distance stays greater than the first.
- Of the ways to seat a group, the one with the fewest joined pairs whose straight line runs
  through a third mark wins, then the least total length of the joined pairs, then the least
  longest one, then each plan clockwise after those it waits on, then age. A large group is not
  tried in every order.
- Groups and unconnected marks fill the circles from the inside by age, a group by its oldest
  member, the first at the top, and the room left is shared as evenly as the distances let it.
  A group that fits whole in what is left is not cut. One that does not moves whole further
  out or stands across two circles, and takes more neighbouring circles where two do not hold
  it. Where the room left behind would cost one circle more, a younger mark that fits takes it.
- The room round a group counts in what a circle holds, so a repository with groups may take
  one circle more. A second circle is never added only to shape a group.
- A finished task and an ended plan have no mark at the top. A task stays while it is live,
  waits on the person or cannot be read. A plan stays while it is live, waits on the person,
  holds something that does, has a problem or holds a task that stays. A landed plan is not live
  and neither it nor its steps wait for a follow-up (SAL-CN-21), so its follow-ups do not keep
  it. It stays while a mend task of it does.
- Every repository has a follow-ups' control: a round mark outside its circle, at the top,
  between the circle and the name, and no part of the doughnut. It shows how many follow-ups
  wait on the person, ready or failed, and a list sign where none do. It opens the
  repository's follow-ups dialog, with Ready, Not yet due and Failed, an empty group left out;
  a row selects its follow-up. It is at least 24 pixels every way where its repository is
  fitted to a window 390 wide, and links and names keep off it.
- Every repository's doughnut has an Archive control, which opens that repository's Archive
  dialog: one list of its ended plans, the finished tasks that do not stay and its archived
  tasks, the newest end first, with filters above it. Focus that would fall on finished work
  stands on the control, and has it again when the dialog closes.
- A segment takes a press over its whole angle and the doughnut's full thickness, also where a
  fixture is drawn thinner: at least 24 pixels every way where a repository up to 5,800 units
  across is fitted to a window 390 wide.
- The arrows reach the Archive control after the Board, or at the end of the row where there is
  no Board. They reach the follow-ups' control after the plans and before the tasks of no plan:
  after the Board and the Archive control where there is a Board, and before the Archive control
  where there is none. Enter on it opens its dialog.
- A link ends at a segment's edge and goes round the doughnut and its names. A link of the Desk
  runs straight out to a segment; one from the Desk to anything outside crosses the doughnut. At
  the top a link also keeps off the names of plans and tasks where a clear way is cheap to find.
  Links go as far round as a segment's name reaches in a window 1280 x 720; where the names are
  drawn larger, on a phone or in a very large repository, a link may cross one.
- There are no kept places and no limit on live tasks. A new or ended plan or task, or a new
  wait, may move others in the outer circles. A region is as large as what is in it.
- The layout is worked out, never simulated, and keeps no history.
- Zoom and selection move no mark; zoom changes only the names. Which marks, links and detail are drawn follows the state and
  the selection.
- A name is never smaller than 12 pixels on the screen. Where there is not room for all,
  names go in this order: the selected thing, what waits on the person, the names along the
  doughnut, the Desk, what runs or is checked, other unfinished work, finished work in a
  scene. Among what is selected or waits, a segment's name, which has one place, goes first,
  and a mark's label stands over it where under it would take a segment's name.
- A plan or a task is labelled with its address without the project tag, such as `PL-96` or
  `TK-1067`, never cut; one with no address keeps its title. The full name is in the mark's
  tip, and in the column when it is selected. The Desk keeps its whole name. A segment's name
  may be cut on a small window, or left out until the zoom gives it room.
- A label goes under its mark, else over it, else is left out until the zoom gives it room.
  Only a step's name is cut short first: to 14 letters where the whole has no room, and to
  fewer by a side of a plan's background. One in a row of two or more above or below a step's
  or a task's circle is cut to what its own place holds instead. A label never lies on a
  mark, another label, a control or the scene's title. Far out, finished work in a scene has
  no names. A Specialist's tip also names the tasks it waits on.
- In a plan's scene a step is named by its title, a gate too, and its circle shows which step
  it is. A step whose tasks have icons shows those of the three oldest, by when each was made,
  and a gate shows its diamond; the letter then stands in a small circle at the bottom left.
  Any other step has its letter in the middle. The small circle takes the panel's and the
  line's colours, never a state's, and no link or name runs through it. A proxy has no small
  circle.
- In a plan's scene an open mend of the plan's branch stands in the row just above the gate it
  holds up, with a line into it as from a step, and no line from the Desk into the mend. A
  mend that holds up no gate stands in a row beneath the steps, with no line.
- The room between two rows of repositories follows the widest row, as the room over the
  top row does.
- A repository's name stands over its follow-ups' control, which stands over its circle. The
  name is never smaller than 12 pixels either. It is cut shorter, and then left out, rather
  than lie on anything, but never for the control: it moves up over it. A view put on a
  repository holds the name and the control.
- The plane has a key to its marks and signs.
- Links between the same two marks each take their own path.
- A link shows its direction by small still arrowheads along its path: one past what the
  first mark draws, one at the end, others spaced widely between.
- At the top a complete link is not drawn. In a scene it is dimmed and keeps its arrowheads.
- At the top a link is a curve that bends round the marks it would pass, and round the
  doughnut.
- In a plan's scene a link from another plan's step is a curve that bends away from the
  marks it would pass, and is straight where none is near.
- A change of size fits the view again while the page chose the view. After the person has
  panned or zoomed, the zoom and the middle point are kept.

## The list

- The list is the same world as the plane, as nested lists.
- The Desk comes first under its repository. Among tasks, those that wait on the person come
  first, then stalled, running, waiting, paused and finished ones. Running, Waiting and Paused
  tasks each have their own heading. The plans under way are headed "Running" where all of them
  run, "Waiting" where all of them wait, and "Active" otherwise.
- A row says its state once, in one badge, which gives what a waiting one waits on. "Waiting on
  you" and "waiting inside" stand beside it only where the state does not say the person is
  waited for.
- A Desk's plans follow its tasks, grouped: those that need attention, then active work,
  then history. History is folded, with its count. A plan that has ended and stays on the
  plane ("The plane") is never history, and its row is not drawn as ended. One that does not
  stay is history, unless it needs attention.
- A repository's follow-ups are one row, with those of them under Ready, Not yet due and
  Failed. Where there are none it has no row.
- A label that a whole group shares is said in its heading only.
- Entering the list opens the way to the selection and scrolls its row into view, once. What
  the reader folds after that stays folded. No change of the feed scrolls the list.

## Usage

- The current limit period comes first, then "Reported by Tavily", then the range selector,
  then the figures it filters (by model, by repository, by day, web searches), then "Passed
  on rerun", marked "All time".
- "Reported by Tavily" does not follow the range. It names no period, and the age of its
  figures stands beside its heading.
- A test that passed on rerun is drawn the same on Usage and Friction: the method in words,
  then the class with its namespace, with the exact name shown after the class. The count is
  headed "Reruns".

## Width

On a desktop:

- At 1280 pixels, with the column not widened, the skin has at least half the window.
- The left bar and the column follow the window's width, between a smallest and a largest
  size. Names that do not fit wrap and are not cut off.
- Widening the column and folding the left bar away trade room.
- Just above 640 pixels, a Usage panel scrolls its table sideways inside itself.

A device paired from away is offered no control for a move it would be refused: see "Reach
from away" in [server.md](../manual/server.md). This depends on the device and not on the
width, so a narrow window at the machine keeps every control. What such a control would act
on stays readable. On a Specialist the page also names the acts that are left to the machine,
as words and not as controls: see "The toolbar".

A paired device also has a control for notices, at the foot of the sidebar under Add repository,
and so in the drawer on a narrow window. It asks the phone's permission on a press, and says
apart: notices on, refused by the phone, and not possible in this browser. A folded sidebar
hides it. A pressed notice opens what waits where "Where each thing is read and answered" puts
it: a question, a choice, a proposed task or an escalation in the command bar, pointed at whose
conversation holds it, and a gate, a landing or another waiting task, plan or step with its node
selected and the column shown.

At 640 pixels and below:

- The page never scrolls sideways.
- The sidebar is a drawer, opened by a Menu button in the header. The button carries the
  number waiting on the person. The drawer is always labelled.
- One thing lies over the page at a time: the drawer, the bar's panel, the machine panel,
  the Add repository dialog, the Archive dialog, the follow-ups dialog, a picture's dialog, the View switch or the
  feedback dialog, which hides an open panel or switch until it closes. The notice of a lost connection is the exception: it lies over
  whatever else does, and nothing beneath it takes pointer or key.
- With the machine shown, the header's first line holds the name and build, the machine and
  the feedback button. The bar takes a line of its own.
- A sent question leaves the bar's panel open on the Desk, and only that lies over the page.
  Closing the panel shows what lay beneath, with the same selection and scroll: the column
  where it was open, else the skin. The evidence dialog opens over the panel, and closing it
  returns to its button.
- A Desk's draft item takes the panel's width, and its buttons wrap.
- The closed bar gives the recipient a line of its own. No name in the open panel is cut.
- The skin has the whole width until the column is opened. The Desk's detail is not drawn
  over it unasked.
- A press on the plane only selects, and the plane stays in view, so a plan, step or task
  shows its graph. That holds for a mark, the scene's outline, a link, shared links, a mark
  of another scene, Enter, Space and zooming out of a scene.
- The column opens at once for a row of the list, for an address with `?at=` and no
  `column=closed`, for a button or link of the column or the bar that takes the person to a
  thing, and for a press on what waits on the person and has no inside to show, such as a
  waiting gate. A press on an agent that may be talked to opens its chat alone.
- On a page with a column, a chat has a place of its own in the history: the browser's Back
  closes it and keeps the screen beneath, and so does the strip's Back and the column's. A
  chat closed any other way leaves no press of Back that does nothing.
- The Archive dialog and the follow-ups dialog have a place in the history too, also with
  nothing selected: Back closes the dialog and keeps the screen beneath, and Forward does not open it again. A dialog closed any
  other way leaves no press of Back that does nothing, and the screen a row opens is one Back
  from the screen before.
- While something is selected and the column is closed, a strip under the skin holds Back,
  the name of what is selected, its state with what it waits on, "waiting on you" or "waiting
  inside" where the state does not say the person is waited for, and "Details". A link is named
  by its kind, with its state. The strip
  stays in view while the list scrolls, and covers neither the plane's key nor its controls.
- The open column is the whole page, with Back above it. The skin is hidden beneath, not
  removed, so it keeps its size, scroll and view. "Details" opens the column with the
  selection kept, and the column's Back then closes it and keeps the selection.
- The strip's Back returns to the screen before. From inside a graph that is the screen the
  graph was entered from, in one press: presses within one graph add nothing to the history.
  On a page opened straight on a selection it clears the selection.
- An outline row keeps its twist, kind and title on one line. Only its id and `Open` may
  wrap below.
- Usage's tables stack their rows. Friction's table does not.
- An amount's field in a toolbar takes what its row leaves, so its button and Cancel stay
  beside it.
