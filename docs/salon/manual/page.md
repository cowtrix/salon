# The page

```
/                          leads to the skin last opened in this browser, the plane at first
/plane                     salon as a plane: each repository a circle about its Desk; selecting a plan, a step or a task shows its inside alone
/list                      the same world as nested lists
/r/<key>                   one repository's list
/r/<key>/tasks/<task-id>   one task at full width
/usage                     what was spent: against each limit, by model, by repository and by day
/pair                      on the reach port alone: a device enters its pairing code
?at=<node id>              on /plane, /list and /r/<key>: what is selected
&column=closed             beside at, on a narrow window only: the column is closed over the selection
```

- The page is in three layers. **State** is `WorldView` (`Salon.Core`), mapped from tasks.
  **Interaction** is `WorldSession` and `Salon.UI/World/`: selection, focus, keys, the
  address and the right-hand column, the same under every skin. A **skin** draws the world
  and reports what the person did: `Salon.UI/Plane/` and `World/Outline.razor`. Nothing
  outside `Plane/` may know where anything is drawn; a test scans for it.
- **The page is Blazor Interactive Server.** `Salon.Host`'s `App.razor` sets the render mode
  once, for the whole page, and no page or component sets its own. The server draws a page
  first and then keeps it live over a connection. A component takes a server service
  directly, such as `ITaskFeed`. What only the browser can do is done by the scripts in
  `Salon.UI/wwwroot`.
- **The pairing page is the one page without that render mode.** `/pair` (`PairPage.razor` in
  `Salon.Host`) is drawn once, with a field for the code and none of the page's places or
  scripts: a device that is not paired gets no connection to the server
  ([the reach port](server.md#reach-from-away)). The machine's own port has nothing to pair,
  and there `/pair` is not found.
- **A phone can add salon to its home screen.** The page names a web app manifest
  (`salon.webmanifest`, with `icons/salon.svg` and PNGs of 192 and 512 pixels), and its head a
  PNG of 180 (`apple-touch-icon`), so that salon opens from there at `/` in a window of its own,
  and `install.js` registers a service worker (`worker.js`) for the whole page. The server's
  answer for the worker carries `Service-Worker-Allowed: /`, without which it could claim only
  its own folder. The worker has no handler of `fetch`: it keeps no copy of any page
  and stands in front of no request. A browser without service workers shows the page as before.
  A notice has the PNG of 192 as its icon, as some phones show no SVG there. The manifest, the
  icons and `worker.js` keep their names, with no fingerprint. The PNGs are made by hand from
  `salon.svg`, and are to be made again if it changes.
- **A paired device can have notices** of what waits on you
  ([what is sent](server.md#reach-from-away)). "Turn on notices", at the foot of the sidebar or
  drawer, asks the phone's permission. The control then says "Notices on", "Notices refused" or
  "No notices in this browser", the last two with what to do. The machine's page has no control.
  The worker shows each notice, and a press on it goes to what waits, in a window of salon that
  is already open where there is one.
- **The plane draws one scene at a time.** `WorldSession.Scope` is the nearest plan, plan
  step or task that holds something, at or above the selection. `PlaneLayout.Of(world,
  scope)` lays out that thing's inside within its bound, and the top where there is no
  scope. Nothing is drawn over anything else. A thing outside the scene that a line runs to
  is a proxy beside the bound (`PlaneLayout.Proxies`). A step's and a task's bound is round.
  A plan's background fits its tree, as wide and as high as that needs: its name may be
  wider than it and the opening view holds the whole name, a step's name is cut to stay
  within its sides, and the passage is given the square of its longer side. On a change of
  scene the page writes `data-passage` and `plane.js` moves the view from the mark to its
  scene or back. `plans/done/plane_scenes_plan.md` and
  `plans/done/plane_passage_plan.md` have the rest.
- **An agent that lasts is a circle with a second ring inside it.** The Desk, a plan's owner
  and a Specialist are drawn so (`PersistentMark`), on the plane, in its key and in the header of
  their conversation. Within the rings every Desk has the same lamp (`lamp-desk` of the icon
  sheet), a Specialist the emoji of its node, or the first letter of its name, as a capital,
  while the node has none, and a plan's owner nothing. A Specialist sets its emoji with its tool
  `set_icon`. The machine keeps it, not the repository, so it may differ between machines.
  A Desk's and a Specialist's mark also stands beside its name in the rows of the list and the
  headings of the column, where the emoji is not written again before the name. A screen reader
  does not read what is in the mark: the name says who it is. A task's agents keep one ring and
  a glyph for their role. The signs of state (running, waiting on you) stay as they were.
- **A plan's square holds its icon where it has one, as a task's circle does, and the document sign
  where it has none.** The plan's name on the plane then leaves the icon out, as a task's does.
- **A Specialist is a child of its repository's Desk, on the plane and in the list.** Each one
  committed or activated stands beside the Desk's other marks (`NodeKind.Specialist`,
  `WorldView.SpecialistNode`). The host reads them every few seconds (`SpecialistPictures`
  in `Salon.Engine`, kept by `DeskFeed`); showing them writes nothing and adds no control.
  Pressing one selects it and, where it may be talked to (active or paused), opens its
  conversation in the bar. The column (`SpecialistColumn`) has its
  [toolbar and what needs the person](#specialist-column) above its body. The body is in four
  tabs (`TabStrip`, filled by `SpecialistPanel` and `SpecialistListeners`): Status, with its
  goal, progress, last turn, what runs, the tasks it waits on (each a link,
  `SpecialistPicture.WaitsOn`), why it will take a turn and spending against its cap and the
  repository's limit; Work, with the plans that hold it (`Specialist: <name>`) and the
  tasks it delegated (each a link); Notes, with its local notes; and Listeners. All are drawn,
  each but Status with its count, zero too, and an empty one says so in one line. Where the
  notes or the listeners are not read, the tab has no count and its line says so. Listeners
  is left out only where the host offers no Specialist commands.
  `WorldColumn` keeps the chosen tab for each Specialist. A goal,
  progress or note longer than a few lines shows its first line and opens whole (`LongText`).
  Every reason for a turn is in place
  ([visual.md](../styles/visual.md#lists-in-a-column) rule 20). A Specialist whose definition
  in effect has `samples` also shows "Last sample" under Status while it is active or paused
  (`SpecialistPicture.Sampling`): the day of the last draw, the address and title of the picked
  work, and the weighted tokens of the turns given on it.
  Those are the turns from the first that was told of the sample to the one that answered it, or
  to the latest where none has; a failed or cut-off turn counts, and a turn that answered other
  reasons as well counts whole. It says "None yet" before the first draw, and names the pick with
  no tokens where the cost is not known: before a turn has been told of it, where none has
  reported use, and where the configuration or the log cannot be read. A matter it passed to the
  Desk is an item in the Desk's conversation, named for the Specialist and placed at the time it
  was passed up (`PassedView`). Its line says how it
  stands: "Waiting for the Desk's turn", "Being answered", "Answered", "Not answered: the turn
  failed" or "Ended". "Reply" beside an answered one goes to the Desk's message; there is none
  where the Desk said nothing. One not answered is an open card with the reason. A matter the
  Specialist raised with no task behind it then waits on you until a later turn of the Desk
  ends well: send the Desk a message to try again. A task's or a plan's matter waits on you at
  its task or escalation and is not counted twice; once it no longer waits, it is shown ended.
  What belongs to one Specialist is never shown under another. Inactive, paused, archived and
  one that cannot run are told apart by the banner and the state name. Where a definition keeps
  a Specialist from running, the state name is "cannot run" and the banner names the Specialist,
  says why and what to do ([the three cases](server.md#why-a-specialist-cannot-run)). The
  `specialist-states` scene has one of each, with two that cannot run. The `specialists` scene
  has two, both asking for samples: Exports, with tasks, notes (one of them long), spending, a
  last sample with its tokens, eight reasons for a turn and a question for the Desk, and Reports,
  which has a sample that waits for its turn and waits on a task that is neither's.
  A Specialist's node also names the tasks it waits on in its tip and its spoken name. A wait on
  a task does not wait on the person: it draws no sign, counts for no repository and adds to no
  group of the list.
- **A Specialist's questions and forks are asked and answered in the bar.** What it put with
  `ask` and `choose` is in its conversation (`DeskFeed.Conversation`), drawn by `AskView` and
  `ChooseView` as the Desk's forks are, from the Specialist's name, with the sources it
  cited under "Sources". An answer goes through `ITaskCommands.AnswerAsync`; for a
  Specialist's node `MachineCommands` records it with `ForkAnswers.Record` as the person's, then
  asks for the Specialist's turn. There is no second path. A plain message written in the bar goes
  through `ITaskCommands.SendAsync` and is [said to the Specialist](server.md#a-specialists-turns)
  in the same way. The column holds no question
  text and no answer control: `SpecialistColumn` says only "N questions wait on you in the
  chat" (`SpecialistPicture.Waiting`), and `WorldColumn` draws none of the open items for
  a Specialist. The `specialist-asks` scene has one open question and one open fork.
- <a id="specialist-column"></a>**A Specialist is operated from its column**
  (`SpecialistColumn`), through `ISpecialistCommands`, which the host implements and the mock
  world stands in for; no agent has a tool for any of it. Where the server gives no such
  commands the toolbar offers Message only.
  - *Toolbar.* Under the title (`SpecialistToolbar`, with the acts in `Acts.cs`). An act its
    state has no use for is left out, and the main one stands first. Abort asks again in the
    toolbar. While the repository is paused Resume is withheld, and says so.
  - *Above the body,* in order: what the last act said, the model, why it cannot run (with
    the definition's problems and notes that cannot be read), a failed turn, listeners that
    cannot be read, the difference and the questions that wait. Where it cannot run, the
    banner says why once.
  - *Definition and Activate.* An inactive Specialist shows its committed definition and cap
    (`SpecialistComparison`), a block for each field. With nothing accepted, each shows its
    proposed value alone. Activate acts on the difference shown. If the definition
    changed meanwhile, the refusal is shown and the difference is drawn again.
  - *Local grant.* An active one with something waiting shows, field by field, the current
    value above the proposed one, the fields that wait marked and those that are the same
    folded behind their count. A long value shows its first line and opens whole
    (`LongText`). Confirm and Decline act on that difference; a declined one stays,
    marked "Declined", and may still be confirmed. In a mixed change, "Withdrawn already"
    lists what the definition has cut from what was accepted (field, what was accepted, what
    holds now); that already holds here. The list is kept in the activation
    (`SpecialistActivation.Withdrawn`) while something else waits, and goes when the person
    accepts or declines or nothing waits.
  - *A drawn difference stays.* The column reads the state again as the feed reports a
    change, but replaces the drawn difference only when opened again or after an act, so the
    buttons send what was read.
  - *Archive* is disabled while work runs, with the refusal as its tip. It opens a dialog
    (`role="dialog"`, named for the Specialist) that names it and what runs. Cancel and
    Escape close it and change nothing. A refusal at confirmation, because work began after
    it was opened, stays in the dialog.
  - *Listeners.* In their tab, each rule is listed with its name, what it hears and its origin,
    and under them whether it is intrinsic, shared or local and who last changed a local one.
    No form is drawn until a button asks for it, and one is open at a time. Add listener and
    Edit open the form that sets a listener, which Cancel or a Set that was done closes. Edit
    and Remove are on the rules that salon does not give. Set, Edit and Remove stay in the
    Specialist's scope, and a refusal is shown as the engine words it; a refused Set keeps the
    form as it was typed. Where the listeners cannot be changed, Add listener and Edit are left
    out. Promotion lists what it would change, and Promote beside each change starts a task of
    the `specialist` workflow, which a person approves at its gate. Preview rescan opens a form
    that shows what a rescan would find and consumes nothing.
  - *Retry.* Where the last turn failed, the column shows the reason in one line
    (`SpecialistTurnLine.Reason`, the line `salon specialist show` gives too), and the
    toolbar offers Retry where no pause, spending limit or fault of the definition would
    hold the turn. It calls `ISpecialistCommands.RetryTurnAsync`, the move `salon specialist retry`
    is, and the failure goes once it has been given. It comes back, with Retry, when the
    picture is of a later failure (`SpecialistPicture.ProblemAt` differs), also one for the
    same reason, and not at a redraw. Nothing is offered where the last turn did not fail.
    Where the provider's usage limit ended the turn and still holds it, the reason is
    followed by when the hold ends (`SpecialistPicture.Held`) and no Retry is offered; once
    the limit has passed, Retry is drawn as for any failed turn. A refused Retry shows the
    reason, never "takes its turn again". The `specialist-failed` scene has one of each.
  - Conversation stays in the bar. The `specialist-operations` scene has five Specialists to
    walk it: one to activate whose definition changes meanwhile, one with a mixed grant, one
    busy, one quiet with a local listener to promote, and one that takes work as it is
    archived. It fits at 390 and 1280 pixels. The `specialist-paired` scene is the same world
    as a paired device is given it.
- **Each repository has one board, read and written in the command bar** (SAL-CN-14). `DeskFeed`
  gives every listed repository a board node (`{repository}/@board/project`): a mark on the
  plane and a row of the list. Pressing either selects it, and a press on the mark points the
  bar at it, as a "Message" button in the column does. The bar (`BoardView`) lists the posts
  newest first. Each post opens with a header like an email's: "From" its author (or "You"),
  with the day and time, "To" its tags and "Subject" what it is about, the last two left out
  where there are none. Then come the text, who was given it and the turns since, and the
  expiry, with its day and time, and "Withdraw". After "Given to" stands a row of marks, one for
  each agent: the agents the post tags first, but for its author, then the others given it,
  latest first. All are shown, and the row wraps. A mark is the agent's own, as on the plane,
  with the plan's address beside an owner's. It is in colour where the post was given, grey
  where it is not yet given, and grey with broken rings where there is no record. Its hint and
  spoken name give the agent and "Given" with a time and the turns it has taken since, "Not yet
  given" or "No record"; the time stands alone on the post's own day. A post with nobody to name says "No one yet", or "No record" where it is from before
  receipts; such a post that has receipts says that earlier ones were not recorded. Only the
  Desk, Specialists and plan owners have receipts: steps of tasks have none. Withdrawn, expired
  and archived posts keep theirs. Active posts come first; expired and withdrawn ones follow under a small
  "Expired" heading, muted, and say "Expired" or "Withdrawn by". Archived posts are behind
  "Archived", closed. What the person sends is a post by the person with the default expiry
  and no tags, and "Withdraw" takes any post back (`ITaskCommands.WithdrawPostAsync`). The
  column draws no post. A board never waits on the person: it has no waiting mark, count or
  notice.
- **Pressing an agent that lasts opens its conversation in the command bar.** Pressing a
  plan's owner in the plan's scene, or a Desk's or a Specialist's mark, selects it, so the column shows its
  detail as for any selection. Where it may be talked to, the press also points the command
  bar at that agent and opens the bar's panel with the box focused (`WorldSession.SelectToTalk`).
  Where it may not be talked to, the press only selects. At 640 pixels and below, a press on an
  agent that may be talked to only opens its chat: the selection and the column stay.
- **The column never holds a chat.** Conversations with agents take place in the command bar
  at the top of the screen. The column shows the detail of what is selected.
- **A link shows its direction by small arrowheads.** Each link of the plane carries open
  arrowheads, so that the direction can be read along it. One ends the link. One stands just
  clear of the mark it leaves: beyond its rings and signs and, on a way down, the name under
  it. Any others are evenly spaced between the two, leaving wide gaps, and none of them on a
  sharp bend. A plan step and the step next below it have the two at the ends and nothing
  between (the `plan-pair` scene). A very short link and a spoke have the end head alone.
  They follow bent, curved and routed
  paths alike (`PlaneChevrons`), do not move, take no press and stay on a dimmed link. At the
  top, a link whose state is complete is not drawn; in a scene it is drawn dimmed. An
  external link of a plan's scene, from the proxy of a step of another plan, is a bezier
  that keeps clear of the marks it would pass (`PlaneLayout.Bent`); between neighbours it
  is straight. A link at the top is a bezier bent as little as passes the other marks and
  goes round the doughnut and its names (`PlaneLayout.Around`); a link of a segment ends at
  its edge, and one of the Desk crosses the doughnut to get out. It may still cross a label,
  and in a full repository may not find a way clear of every mark. The mock scenes
  `complete-link`, `external-links` and `waiting-plans` show them.
- **A reached gate shows what it holds.** While a plan's gate is reached (its landing being
  checked, shown, or approved and not yet merged, or held up on the way there), each step or
  part that only the gate keeps from starting is "held by a gate". The plan's tree has a
  dash-dot link from the gate to each held step, which stands in a row below the gate, and
  the step's tip names the gate under "Waits on". A split step is held where no part of it
  runs or is ready. A step with an unmet after, a gate, a human step and a `{plan}` step are
  not shown as held (SAL-CN-10 has the hold itself).
- **A gate shows what to read.** While a landing waits at a gate, or is approved and not
  yet merged, its section, on the plan and on the gate's step, shows each thing the gate's
  `Read:` lines name, under a heading saying what it is quoted from (SAL-CN-10). The words
  are drawn as Markdown. Each is a `LongText` preview: a short line stands where it is, and
  anything longer shows its first line and opens the whole quotation, once, in a dialog. The
  preview is one native button: its text, the gap beside it and a trailing expand icon all
  open the dialog on a click, and Enter or Space does the same from the keyboard. It has one
  tab stop, a tip "Open the full text", and the name "<title>: <first line>. Opens the full
  text". The text gives way with an ellipsis and the icon keeps its size, so a narrow column
  does not widen. Closing, with Close or Escape, returns focus to the button. A button given
  a label (`ClosedLabel`) is unchanged. An
  account (`account of <step>`) is matched to its step or part of the plan. A list of accounts
  alone is headed "Accounts" once, each row leading with the step's letter and title (`f · Task
  facts beside the toolbar`); the full step address is its tip and shows on focus. In a list
  that holds file passages or added lines too, there is no such heading, the gate's order is
  kept, and each is headed by its source. A step of another plan, or one the plan does not
  have, is headed by its full address. The dialog is titled with the step's address and
  title, or the source. One not found says "Not found", and one cut says how many characters
  were left out, beside the preview.
  What the plan's owner found is listed there, each finding marked "Owner". A choice the owner
  added stands with the gate's choices and names the steps it holds (SAL-CN-12). The gate is
  not shown until the owner's turn about it has ended.
  The section also shows the work behind the landing (SAL-CN-10, "What a landing shows"), in
  this order: the gate's text, the quotations, then **Pictures**, those the landing's tasks
  chose, grouped under each step's address; the owner's findings; **Unsettled** with its
  count, what those tasks' reviews and last reports left, each naming the step's address and
  the task's step; the checks carried, skipped and left out; and last **Diff** with the number
  of files and lines, folded, which opens the diff as a task's Change is drawn. A part with
  nothing in it has no heading. A task that cannot be read is named with its step, and a diff
  that cannot be read leaves "Size cannot be read" in the fold's place.
- **An escalation shows its detail in the column and is answered in the bar.** The column
  shows the title its agent gave, or its kind where it gave none, who has it, and the full
  text from a button, and a `.waits` button that points the bar at the selection's speaker, the owner on a plan.
  There, a pending item (`EscalationView`) draws who passed it up, the reason, and the
  suggested act as a button that carries out the toolbar's act and asks before it acts. An act
  that is no longer offered is not drawn, and the item is ended once the escalation is
  answered elsewhere. A plan out of budget offers the amount the agent suggested, or else a
  quarter of its budget, or what brings it past what is used, whichever is more.
- **A Desk's offer of "Approve" or "Complete step" is a pending item in the Desk's conversation**,
  at the turn that made it. It shows the Desk's title, or else "Approve the landing at" or
  "Complete step" with the step's address, then the plan, the Desk's line, "Details", which
  selects the step or gate, and the toolbar's button. A step for you to do also shows its text,
  a failure that stands on it, the build line where the plan has one, and that you press only
  once you have tried it. The button reaches only the landing or the part the item showed.
  "Approve" is not drawn once another landing waits. While a choice is unanswered or a fork
  holds the landing, the item says so in the button's place. Once the matter is settled, the
  item is one greyed line saying what became of it, also after a restart. An offer is not
  counted or marked and sends no phone notice: the plan's gate or step already shows the wait.
- **A change to a plan is read and decided in the bar**, in the conversation with the plan's
  owner, also one the owner proposed because a Specialist
  [asked for it](server.md#a-specialist-asks-for-a-change). The column draws only its `.waits`
  button. The item (`ChangeItemView`) stands beside the owner's message of the turn that asked
  for the change, or in a row of its own. While the change waits it shows its number, the
  owner's reason, the difference, the tokens added where there are any, why it can no longer be
  approved where it cannot, a field for your reason, "Approve" and "Decline". On a paired
  device, "Approved at the machine" stands in place of "Approve" for a change that adds budget.
  A server that takes no commands draws no buttons. Once decided it folds to a line, and every
  past change of a running plan stays.
- **A recommendation shows where you decide.** The Desk or a Specialist can
  [recommend that you approve](../concepts/SAL-CN-10-gate.md#recommendations) something that
  waits. The page shows it under the toolbar that offers "Approve" for a task, a plan's approval
  or a landing, also on a conversation item that suggests "Approve"; on an open proposal, under
  "Approve" and "Decline", or under "Details" where you cannot answer; and on an open change.
  A current one has a tick and says "Recommended by the Desk:", or names the Specialist, or
  says "the plan's Specialist", and then gives the agent's reason in quotation marks. Where the
  work has changed since, it is a muted line with no tick: "Recommended by the Desk before the
  work changed". Several agents each have their own line. It is no button and changes none:
  "Approve" acts as it does without one. It shows under a disabled "Approve" too, and not where
  no "Approve" is offered. The scene `recommendations` shows these.
- **A step whose wait will never be met is an escalation of its plan.** A step that waits on a
  plan that was declined, or on a drafted plan whose document landed with no step of that
  letter, is recorded stranded in its plan's log. It is one of the plan's escalations, to the
  owner, keyed `stranded:<letter>:<plan>`, on the plan's node and in the column as any other,
  and the step is not shown as held. Nothing new is drawn for a draft.
- **A plan shows that something inside it waits.** While a task of a plan is escalated, over
  budget or at its provider's limit, and the person has not ended it, the plan and each step
  and part the task covers show "waiting inside" beside their state. On the plane the plan
  and the step carry the waiting sign. The counts of what waits on the person count the task
  alone.
- **What a plan is doing is drawn as fields** (`PlanDoingLine`): a state, then the check,
  the time elapsed and each next step, its letter apart from its title. Why it is checking,
  such as `main` having moved, is in the hint on the button beside the state. With nothing
  under way, the status is headed "Checks restarted" where a landing went round again and
  "Result dropped" where only a run's result was dropped, with the reason in the same hint. It is
  not headed "Checks restarted" where the line on the withdrawn approval of the same gate already
  gives that cause: a task merged, or the branch changed by hand. A failed check, blocked work and a required decision are written out. A header gives the plan's or step's
  address once, drawn as the address badge (`AddressBadge`). Where the address is the selected
   node's own, a click or keyboard focus selects its text whole, to be copied. Where the page holds a task,
   plan or plan step with that address (a part `X.n` finds step `X`), the badge is a button that selects
   that node. Otherwise it is plain text. The same badge draws a waiting plan's or step's address in the Desk's
   "Waiting on you" list, before a title aligned to the left, and a commit's address in the commit history; an outline row draws it plain, as
   the row itself selects the node. The `quiet-plans`
  and `waiting-check` scenes show the status.
- **The plan's latest run of checks is drawn as a Checks section** (`PlanChecksSection`, from
  `PlanChecksRun`), on the plan and on the gate's step, under `PlanDoingLine`. It says why the
  run is (a landing, a task's merge, a taking in), the gate, the commit and how the run
  stands; where every check was carried or skipped, it says that no check was run, not that the
  run passed. An advisory check left out of an approved landing was not run either: it has no row,
  it is named beneath the rows as "Advisory, not run on this commit", and where no check was run
  the section then says neither "all carried" nor "all skipped". Each check follows in order, drawn from the parts of a task's checks (`CheckLine`,
  `CheckDetails`, `CheckRuns`): one that ended with its exit code and time, a failed one open
  with its report, errors, output and both runs; the one that runs with how long it has run,
  renewed as the plan's line is; one that waits its turn, one left to run, a carried one
  marked as carried with where it passed: the commit, and the id of the task whose check step passed it where a task did; and a skipped one as a task's skipped check is, with "nothing it reads changed". A check that passed before the server was restarted, or before a
  pause stopped the run, and was not run again, says "kept from before the restart" beside its time. An advisory check that ended is drawn where it ran,
  as any check, with "passed", "failed" or "timed out", its time and "does not hold the gate",
  and with no exit code where it timed out. A landing lists the checks carried to its commit and,
  apart from them, those skipped there, and names the advisory checks not run on it. Where none
  ran, the lists say so, and say "All" only where no check was left out. The
  `landing-skipped` scene shows a landing that waits with one check carried and one skipped, so
  that none was run. The `landing-checks` scene shows a landing part
  way through its checks, with a failed advisory check that was kept from before a restart, as one
  passed row was, and `landing-failed` one that failed a check. `landing-refused`
  shows an approved landing the checkout refused: a stop that names the files in the way. Where an
  approval of a landing was withdrawn, the plan's column and the gate's say when the gate was
  approved and why it asks again (SAL-CN-10): `landing-asks-again` shows the gate shown anew, and
  `landing-on-the-way-back` the plan with its checks under way and no landing yet.
- **A report is drawn as a form.** A finished attempt of a review or an author's step shows
  its verdict (a review: Passed, Failed, or No verdict where the attempt judged nothing, as
  one stopped at its time did not; an author: Done, Partly done or Needs you as the author
  said, Passed or Failed where it said nothing). A step that failed shows Failed whatever
  its author said, except that Needs you is shown as said, then what salon knows
  of the attempt: the tests it ran, its time, files changed and tokens. Each finding the
  agent sent with `send_report` is a row with its kind and title; its detail opens.
  "Full account" opens the attempt's whole result. An attempt with no findings shows the
  first line of its result, as a button that opens it. A task shows the report of its last author's step
  above its steps.
- **A step's write scope and files are one tree** (`Components/FileTree.razor`), in the
  step's detail under "Files changed", or "Write scope" where the attempt chosen changed
  nothing. Folders fold. A pattern stands, marked "scope", on the folder its literal start
  names, or as a row of its own. A folder or file in the write scope carries ✎, which its
  contents do not repeat; a folder only partly covered has none. A file the attempt wrote
  says "Out of scope" or "Put back", and one no pattern matches says "Not in scope". "Put
  back" is on a file salon put back and kept the rest of the work: one written outside the
  scope, or one a command left, in the scope or outside it. What
  matches is decided by `Globs`, as when a scope is enforced. A step that may write nothing
  says so. The task's change lists its files in the same tree, with no scope. The
  `write-scope` scene shows both.
- **A suggested act.** Where the agent of a task's step suggested an act, `AttemptReport`
  draws under that step's report "Suggested" with the act and the reason, and a way to the
  bar, not a button that acts. It is drawn only for the step's latest attempt and only while
  the toolbar offers that act: once the task has moved on, it is gone. The act is made with the
  toolbar. Decline and Revert are never suggested. The `reports` scene shows a suggested
  retry and a suggested amount.
- **Words on the page cost the reader.** A label is a short, usual noun phrase or verb:
  "Notes", "Add budget", "Decline". It does not explain what the thing is, whose it is or
  how it works: the reader learns that once. No sentence stands on a view to explain it.
  What needs saying goes in a tip of a few words or behind a disclosure, and a message
  the page answers with is one short sentence. Text written for an agent, such as a
  heading in its standing text, is not shown on the page.
- **Usage** (`/usage`) is read from the top. "This period" shows each repository's current
  limit period, the weighted tokens spent in it and its limit, or "None". The period names
  the offset from UTC in force, and the heading names the time zone where it is not UTC.
  A token count from a million reads short, such as "12.4M" or "1.2B", here and elsewhere on
  the page; its tip gives the exact figure, by pointer, keyboard focus or a long press.
  "Reported by Tavily" follows, on a server with `SALON_SEARCH_KEY` set, also where no tokens
  were reported. Its figures are Tavily's own: the credits used and the limit for this key,
  for the account's plan and, where Tavily reports pay-as-you-go use above 0 or a
  pay-as-you-go limit, for pay-as-you-go. A figure Tavily did not send shows no value, and a
  key with no limit "None". They are of the key and the whole account, over Tavily's own
  period, so they are not the count in "Web searches", which is of the searches this
  machine's salon sent. Opening the page asks Tavily, at most once in 5 minutes, and the page
  is drawn without waiting. The age beside the heading is the time since Tavily last answered
  with figures; it moves on an open page, which asks nothing more. Before the first ask ends
  the panel says "Asking Tavily…". Where no ask has given figures it says "Cannot be read.",
  and where the last one failed after an earlier one succeeded, the earlier figures stay and
  it says "The last ask failed."
  Today, 7 days and All stand below and filter only what follows: by model, by repository,
  by day and "Web searches". "Web searches" counts the searches salon sent in the range, for
  each repository and in total, over every task, archived or not; a Desk sends none. A failed
  or stopped search is counted, and a refused one is not. It is drawn where the range holds a
  search, also where no tokens were reported. The facts of a task that sent a search give
  "Searches" under "Usage", over all its attempts. "Passed on rerun" comes last and is
  marked "All time". It gives each test's check, repository, "Reruns" (the recorded passes on
  rerun) and "Last seen". On a narrow screen the rows of "This period", "By model" and
  "Passed on rerun" stack, each figure beside its name. The limits and the zone need the
  usage feed (`IUsageFeed`).
- **A test that passed on rerun is named the same way on Usage and Friction**
  (`Components/TestName.razor`): the method in words, its parameters as written, and below
  them the class with its namespace. The exact name follows the class on one line,
  to be selected and copied. A name in another form is shown as it is. Friction heads these
  "Passed on rerun"; its "Reruns" counts the friction items of each check and test. The
  `friction` scene shows both pages.
- A new skin is a component given the world and the session, a page of its own, and one
  entry in `Skins.cs`.
- **The bar** in the header takes a message for the listener (`WorldSession.Listener`, the
  nearest thing to the selection that may be talked to) or, beginning with `/`, a command.
  What a line means is `Bar.cs`; a new command is an entry there and a case in
  `Layout/CommandBar.razor`. It is the only place a message is written, except that a Desk's draft is
  edited in its own item (see "Send a Desk's draft"): focus in it drops
  a panel with the listener's conversation and the commands that apply. `bar.js` opens
  and closes the panel and says whether the window is narrow; the server knows only whether the
  panel is pinned. At 640 pixels and below, opening an agent's chat from its mark, or from
  "+N" and its name in the header, points the bar at it and selects nothing
  (`WorldSession.Point`). "Back to" turns the bar back, as do another selection or repository,
  a question sent to a Desk, and a "Message" or waiting button, which opens the chat it names.
  The panel there has "Details", which closes it and opens the listener's column, on the plane
  from a page that has no column. The closed bar there has the same as an icon button at its
  far right, which opens that column and no panel. The empty box reads
  "Message…" beside a `/` key mark, the shortcut that opens the bar on a command from
  anywhere on the page where nothing is being written; a screen reader is told of commands in
  words. With no one to talk to the box reads "/ for commands". The recipient is named before
  the box, and an unsent draft takes the prompt's place in the closed bar.
- **The bar's commands** are `/find <words>` (by name or address, archived tasks too),
  `/archive` (the selected task), `/unarchive <words>`, `/view <name>` (another skin),
  `/close` (selects nothing), `/handover <words>` and `/help`. Any other text is a message. A
  running task cannot be archived. At 640 pixels and below, `/view` leaves a closed column
  closed.
- **`/handover` asks the agent the bar is speaking to to hand over** ([server.md](server.md)):
  a Desk, a plan's owner or a Specialist. The words, which may be left out, say what to keep.
  It takes a turn of the agent's and is not a message. The panel's buttons, the list that `/`
  opens and `/help` hold it only where it can act.
- Typed where it cannot act, `/handover` answers with the reason in one line, and nothing is
  recorded or sent. It is refused while the agent is answering, and where the agent has no
  session, as just after a hand-over. It is refused where a hand-over already waits, and where
  no turn can be given: a pause, the provider's usage limit, an ended plan, or a Specialist
  that may not run here or whose last turn failed. A spending limit, a Specialist's cap and a
  provider or model unfit for the role are found only on asking: the command is offered and
  then refused. Where the turn cannot be started, the request is closed with the reason.
- **Who can be talked to.** A Desk whose repository is there, a plan's owner while the plan
  is live, and a Specialist that is active or paused. A task with a question open can only be
  answered. The agents of a task's steps, reviewers and testers among them, take no message;
  what they do is shown.
- **Selection is let go** with Close on the column, the breadcrumbs above the selection, or
  by zooming the plane out. Where a scene fits the view twice over, the plane leaves it for
  the one above. At the top the selection steps out to what holds it, and from a repository
  to nothing. The view stays where it is. A pinch out on a touch screen does what zooming out
  with the wheel does, once the fingers have lifted.
- **The machine is in the header** (`MachineBlock`). Its button has meters of the memory and
  processors that are claimed, the number waiting, and a mark where there is a problem. Its
  panel begins, below any problem, with a row each for Memory and Processors. A row gives how
  much of the whole machine is in use, as an amount of the total and a percentage, how that
  divides into Salon and Other, and what salon has reserved of its budget. What is reserved is
  what the claims ask for, and is not use. Where the machine's load was not read, the row gives
  only what is reserved, and where the budget is unknown it gives no limit. The Salon part is
  what salon's commands use, and a command whose own use cannot be read counts with its claim
  (`MemoryLoad` and `CpuLoad` in `src/Salon.Host/MachineFeed.cs`). The panel then lists the
  active claims, each with its task, time, step, size and command, and those waiting with their
  place in line. While anything waits, the meter of the resource that holds the line (what the
  first in line lacks, from `ResourceBudget.Admit`) is marked, with a tip that says which. A
  task's entry links to the task's page. A task's link and a plan's are both
  drawn as an address's badge. A check of a plan's branch reads
  "Branch check" where a task's entry gives its step. The check after a task's merge is that
  task's entry, and links to the task's page. Any other shows the plan's address, which opens the
  plan. It is plain text where salon does not know the plan, or more than one repository has a
  plan of that address. Escape, a press outside or a press of an entry's link closes the panel.
  A server whose build is not the one in use ([server.md](server.md)) is a problem here: the panel
  names both builds and says to start the server again. The command bar says the same in one line
  above a conversation that holds something open or a draft that waits, such as a gate's choice or
  a decision. It also says it above the conversation of a plan's owner while the plan's gate waits
  and is not approved, and while the selected task is at its gate.
- **A wait for the machine is not a failure.** A check or a salon call that waits shows
  "Waiting for resources", its place in line and how long. A call that was answered that it
  still waits shows "Still waiting".
- **A conversation widget is chosen by its tool's name** (`WidgetTable`). A tool with no row
  is drawn as its name and arguments, with no controls.
- **The skin has the most room.** Above 640 pixels the left bar and the column follow the
  window's width between a smallest and a largest size. At 1280 the skin has 53% of it, 678
  pixels, with the column not widened. Widen gives the column most of what is beside the left
  bar, and collapsing the left bar gives its width to the skin. Where there is no room on one
  line, a repository's name, a list row and a task's facts wrap and are not cut off.
- **At 640 pixels and below the skin has the whole width, and a press on the plane only
  selects.** A press on a mark, the scene's outline, a link, shared links or a mark of
  another scene, Enter or Space on the plane and zooming out of a scene leave the plane in
  view, so a plan, step or task shows its graph. While something is selected and the column
  is closed, a strip under the skin has Back, the name of what is selected, its state, what
  waits and "Details". The column opens at once, at full width with Back above it, for a row
  of the list, for `?at=` with no `column=closed`, for a button or link of the column or the
  bar that takes you to a thing, and for what waits on you and has no inside to show, such as
  a waiting gate. A press on an agent that may be talked to opens its chat alone and selects
  nothing. The strip's "Details" opens the column with the selection kept. The skin stays beneath, where it was.
  The column's Back returns to the screen before, with the same focus and scroll, and so does
  the browser's Back. The strip's Back returns to the screen before too: while the column is
  closed, a change of selection adds to the history only where it goes into or out of a
  scene, or selects from nothing or back, so one press leaves a graph. A link opened straight
  on a selection has no history of its own, so the column's Back closes the column and keeps
  the selection, and the strip's Back clears the selection. With a chat or a dialog open, the
  browser's Back closes that first, and so do the column's Back and the strip's Back a chat.
  On a page with a column, `detail.js` gives an open chat a history entry of its own, so this
  holds with nothing selected and on a page opened straight at its address. `detail.js` keeps
  the places; the Desk, chats, drafts and pending actions are not touched. The `plans` and `three-repositories` scenes show it.
- **The plane follows its size.** A change of size (the window, Widen, the left bar) fits the
  view again to what it was last fitted to, until you pan or zoom. After that the zoom and the
  point in the middle stay. A reload keeps which of the two it was. A kept view is given back
  only to the scene it was kept in; any other scene opens fitted.
- **Fingers zoom and pan the plane.** On a touch screen two fingers zoom it within the wheel's
  limits, and the point between them stays between them. One finger pans.
- **A repository is circles round its Desk.** Closest is one segmented doughnut, a segment
  of equal angle for each Specialist, the Board and the Archive control (`PlaneLayout`,
  `Segment`). A Specialist is filled; the other two are fixtures, a thinner grey outline with
  a line icon. With a Specialist the fixtures stand side by side at the bottom, Board left;
  with none they are two half rings, Board above. The doughnut grows with the number of
  segments and never with the zoom. A name runs along its segment's outer edge and is cut to
  fit. The arrows reach the Archive control after the Board. Above each circle, under the
  repository's name, is the follow-ups' control, no part of the doughnut: a round mark with the
  number of follow-ups that wait on you, or a list sign where none do. A follow-up is a step or
  part of yours that a landed plan leaves neither ticked nor dropped, or a follow-up record that
  is neither done nor dropped (SAL-CN-21). A press, or Enter after the arrows reach it, opens
  the repository's follow-ups dialog, which lists Ready, Not yet due and Failed, an empty group
  left out. A row selects the follow-up. A step's column says which plan it follows, its text,
  failures, mend and build line, and offers Complete step, Fail step and Drop step as the step
  did. A record's column says which task or plan it follows, the day it is due where that has
  not come, its commits, what to try or measure, how to tell good from bad, the build line and its
  failures, with "Mended, try again", the task and the commit where the latest is mended, the
  Desk's line where it left one, and the mend task under Mends while it is open. It
  offers Complete step and Fail step, and Drop step once it has failed, each as on a step, and
  each makes the mark `salon followup` makes. The list has the same follow-ups in the same
  three groups, and no row where there are none (the `plan-waits-on-you` scene shows them).
  The circles outside hold the plans and the tasks of no plan
  together, the oldest innermost: a task by the date and time its id begins with, a plan by
  the oldest task inside it, and a plan with none yet as the newest. Where no plan waits on
  another each circle is spread evenly. Plans that wait on one another, directly or through
  others, stand close as a group, which takes its place by the oldest of them and may use two
  neighbouring circles: a plan several wait on stands among them, two plans joined by a line
  are at most 560 apart where the group's shape allows, and every other mark is at least 600
  from the group. A group that does not fit in what is left of a circle moves whole or stands
  across two, and a younger mark may take the room it leaves. A new or ended plan or task, or
  a new wait, may move others on the outer circles. Zoom and selection move nothing
  (`PlaneLayout`, `PlaneGroups`).
- **Finished work leaves the plane.** At the top a task stays while it is live, waits on you
  or cannot be read. A plan stays while it is live, waits on you, holds something that does,
  has a problem or holds a task that stays (`WorldView.Stays`). A landed plan is not live, and
  the follow-ups it leaves do not keep it (SAL-CN-21): they are under the follow-ups' control.
  It stays while a mend task of it does. Its steps of yours are no longer shown as waiting in
  the plan; each is a follow-up. The list and the Desk's column go by the same rule: an ended
  plan that stays is not in the list's history, its row is not drawn as ended, and the column
  has it with the plans under way. Every region has an Archive
  control at the bottom of its doughnut, also where nothing is finished, which opens the Archive dialog. The
  arrows still reach what has left; focus then stands on that control, where Enter or Space
  opens the dialog. The dialog is one list of that repository's ended plans, every finished
  task that does not stay and its archived tasks, a task that is both finished and archived
  once. The newest end stands first. A plan ended when its last gate landed or it was
  declined, as its log has it (one declined after its last gate landed keeps the date it
  landed), and a task at its last event, also one archived before it ended. A plan with no
  known end has no date and comes last. A row says its type, address, title, result and date.
  A plan's result is "Landed" or "Declined", a task's the label it has elsewhere. An archived
  task is marked "Archived" and has Unarchive where the server takes commands. Above the list
  are a search by name, address and what was asked, and filters by type, result and "Archived
  only", which work together. It draws 50 rows and a button for more, and starts again at 50
  when the search or a filter changes. A row opens the thing's column, or an archived task's
  page. A finished task or ended plan opened so or by its address keeps its column and its
  scene, and the view passes to that scene and back by the control. A finished task of a plan
  that stays has not left: the view passes by its plan's mark. Inside a scene, finished tasks
  are drawn as before.
- **Names on the plane can be read at any zoom.** A name is never smaller than 12 pixels on
  the screen. Where there is not room for all, the selected thing gets it first, then what
  waits on you, then the names along the doughnut, then the Desk, then what runs or
  is checked, and finished work in a scene last. A plan or a task is named by its address
  without the project tag, such as `PL-96` or `TK-1067`, never cut; one with no address keeps
  its title. The Desk keeps its whole name. A Specialist's, the Board's and the Archive
  control's names run along the doughnut, cut to their segments. A name
  goes under its mark, else over it (over it too, if it is selected or waits on you and under
  it would take a segment's name), else it is left out until the zoom gives it room. Any
  step's name may be cut short first, to 14 letters where the whole has no room, and to fewer
  by a side of a plan's background. A name in a row of two or more above or below a step's or
  a task's circle is cut instead to the letters its own place holds at that zoom, and left
  out where that is fewer than 6. In a plan's scene a step is named by its title, a gate too.
  Its circle shows the icons of its three oldest tasks that have one, or a gate's diamond,
  with the step's letter in a small circle at the bottom left; any other step has its letter
  in the middle. A name never lies on a mark, another name, a control or the scene's title. A
  repository's name stands over its follow-ups' control and follows the same rule of 12
  pixels. Far out, finished work in a scene has no names. A mark's tip, on hover or keyboard
  focus, and the column of the selected thing give the full name (`PlaneLabels`; the
  `plan-among-finished` scene shows it). In a full repository on a phone some names are cut
  or left out: in the fitted `crowded-repository` scene two tasks' and two Specialists' are
  left out, and most other segment names are cut to three or four letters (seen at 390 by
  844).
- **At 640 pixels and below, the sidebar is a drawer** (`drawer.js`), opened by the Menu button
  in the header, which carries the number of tasks waiting on you. It holds the whole labelled
  sidebar, also when the desktop one is collapsed, and the collapse preference is kept. Choosing
  a route, pressing outside, Escape or Close shuts it, and the focus goes back to Menu; a
  window made wider shuts it too. While it is open the focus stays in it. Only one of the
  drawer, the bar's panel, the machine panel (a sheet at the foot of the window), the Add
  repository dialog, the Archive dialog, a picture's dialog, the View switch and the feedback
  dialog is over the page at a time. The browser's Back closes the Archive dialog and stays on
  the page. The closed bar gives the
  recipient a line of its own, and the open panel shows the names above the recipient in full.
- **When a dialog or form closes, the keyboard focus goes back to the control that opened it**, or,
  where that is gone, to the nearest that stands in its place; it is not moved if the person has
  put it elsewhere. While a dialog is open, Tab and Shift+Tab stay inside it.
- **The header is the same with the left bar open or collapsed**: the name, the build beside
  it, and the bar, which below 640px takes a line of its own.
- **One toolbar holds every act** on a task and on its gate, merge, agents and attempts,
  under the title, the same in the column and on the task page. An act the Desk has drafted
  is the exception: its send button is in the draft's item in the bar. The Desk and a repository
  have one that offers Message, Pause, Resume and Abort, the Desk's for the Desk alone. The main act is first and is the one prominent button; the
  act that ends the thing is last and apart. Banners say what is so and hold no buttons.
  Which acts a state offers is `Acts.cs`, kept apart from the drawing,
  `Components/Toolbar.razor`. A note's field appears after its act is pressed. Decline asks
  again, and so does Archive on a task that waits on the person; the question says only how
  many changed files will not be merged, and what is always so is in the button's tip.
  With no commands the toolbar says what to type. A task's toolbar in the column, finished
  and archived ones too, has an icon link, "Open at full width", before the act that ends.
  It is left out while the toolbar asks for a note, a number or a confirmation.
  An open task with a budget, not stopped at it, has "Add budget" among its acts, never the main
  one: under way, waiting to start, at a gate, escalated, asking, paused or stopped at a limit.
  It opens a box for the weighted tokens and "Add", which changes the budget and nothing else,
  so the other acts stay. Where a process holds the task, the budget shown counts the raise at
  once, and until that process has recorded it the toolbar says "Raise kept until the task
  records it" and the Budget tab how much is not yet recorded. With no commands the toolbar
  gives `salon budget` to type. A task with no budget, one that has ended or was declined, and
  a paired device's page have neither.
  At a gate, Approve, Send back and Decline are for the gate the page showed. Where the work has
  changed since, such as a send back that has arrived at the gate again, salon refuses the press,
  records nothing and says that the work has changed. A note or a question left open closes
  once the page draws the new gate; on a task's gate the refusal stays shown over it, until
  another decision is sent on the task or the task no longer waits at a gate.
- **A plan and its steps have the same toolbar.** A plan not approved offers Approve,
  Other budget and, last and apart, Decline, which is offered where approval is refused too.
  A landing at a gate offers Approve, Send back, Decline and, under "More",
  Revert…; a landing approved and not merged, Approve again. A running plan offers Message,
  Add budget and Decline, and one out of budget the amount to add (a quarter of the budget,
  or what clears what is used, whichever is more), Other amount and Decline. "Add budget"
  and "Other amount" open +10%, +25%, +50% and a box for a number. Failed checks add Rerun
  failed checks. An approved plan that is not declined and has no checks running offers Rerun all
  checks, after Rerun failed checks where both show. Rerun failed checks runs what failed or
  was left unrun, on the commit it failed at; Rerun all checks runs every check at the tip,
  passed ones too, as `salon plan recheck <address> --all` does. A step that is yours offers Complete step and Fail step, and one that
  failed Drop step too, last and apart. Revert… asks with the number of
  steps that lose their ticks or the drops you gave them, and Decline with the number of tasks
  that end; the landing's work is kept under a tag. On a plan not approved, Decline asks "Decline? Its document moves
  to plans/declined." with the number of tasks that end and a Reason field. The toolbar decides
  no plan change. The
  toolbar answers no choice: Approve is off while a choice of the gate has no answer.
  A held task, gate or landing says "Held by" with each fork's address, above the task's tabs or
  under the plan's toolbar, and pressing an address opens the fork in the bar. Approve is off
  while a fork holds the gate or the landing, and a task that forks alone paused offers no
  Resume. An answered fork that still holds says why no turn is coming.
  A landing's Approve, Send back and Revert… are for the landing the page showed: where another
  waits by then, salon refuses, records nothing and says that the work has changed.
- **A step of yours can fail.** Fail step opens a field for what did not work, and records
  what `salon plan fail` records. An empty note is refused, and a note that is refused stays
  in the field. A step with a failure that stands and is not mended is drawn as failed, not as
  waiting on you, and still offers Complete step and Fail step. Its column shows the note
  below the toolbar, with the earlier notes folded beneath it. Once no failure stands, all of
  them are folded. A landed plan names the failed steps apart from your steps, in its line
  ("failed steps: c") and in its column under Failed.
- **A Desk's proposal to mend a failed step** names the step under Mends. In a running plan,
  while the proposal is open or its task is under way, the failure is not listed as waiting on
  you: you see the proposal, then its task. The failure comes back only where that comes to
  nothing ([server](server.md)). A failed step of a landed plan waits on you as a follow-up
  from the failure on, also while a mend is proposed or under way. So does a failed follow-up
  record, whose address the proposal names under Mends; its column shows the task while it is
  open, also where the plan it follows has left the plane.
- **A mended record is yours to try again**, whatever its days say. Its column says "Mended, try
  again", with the task, the commit and your notes.
- **A mended step is yours to try again.** Once the task that mends it is merged, the step
  waits on you again (in a landed plan its follow-up does), and a landed plan names it among
  your steps. Its column says "Mended, try again" below the toolbar, with the task, the commit
  and the note you wrote. Merged is
  not installed: the build line says whether you need a new build before you see the mend.
  Complete step passes the step; Fail step records a new failure, which the Desk is told of
  with the earlier notes.
- **The build line says whether what you are to try is in the running build.** On a step, part
  or follow-up that waits on you, one line below the toolbar reads "Build 8158ceba3e01 holds this
  work." or "Build 8158ceba3e01 lacks this work: install first." The build is the one the
  server runs. The work is the landing of each gate of the plan that the step comes after, and
  the mend of its failure; for a record it is the record's commits and the mend. There is no line
  where salon cannot tell: on a server built from the source tree, in a project other than salon
  itself, on a step with no landed gate before it and no mend, on a record with no commits and no
  mend, where a commit is missing, or where git fails. A record that has failed or is not yet due
  has none. The line stops nothing:
  Complete step, Fail step and Drop step stay as they were.
- **A failed step can be given up.** A step with a failure that stands, mended or not, offers
  Drop step, "Drop c.1" for a part. It is last and apart, and asks again with a field for why.
  An empty note is refused, and a note that is refused stays in the field. It does what
  `salon plan drop` does: the step is marked dropped, and nothing waits on it any more. A record
  that was marked failed, mended or not, offers Drop step too, and is marked dropped.
- **Pause, Resume and Abort** do what `salon pause|resume|abort` do, and say the same lines.
  A task, a plan, a Desk and a repository offer Pause and Abort unless finished; a plan's step
  offers none. With a pause of its own, Resume is the main act. While a parent holds it, Resume
  is withheld and its tip names the parent. Abort asks again. A plan with an owner also has
  Resume owner, where the owner is paused or held, and under "More", Pause owner and Abort owner.
- **A plan's move is answered below the toolbar,** on the plan and on the step it was made
  from, and the answer stays with the plan while something else is selected. A verdict
  alone takes the status's colour. Approving gives its verdict, warnings and what to do next,
  and no fields, since the column holds the steps, the budget, the territory and the
  branch. A landing says whether it landed, waits for the server to merge it, or was not
  merged. Warnings and what to do next are never folded. Where a landing, a step marked done
  or a change approved leaves the plan finished and salon cannot move it to
  `docs/salon/plans/done/`, the answer says why as a warning. Any other answer is its whole
  message, with its line breaks. The answer to a change decided in the bar is shown in the bar,
  above the conversation and under the plan's address, and stays there when the approval
  finishes the plan, until it is closed.
- **A proposal's card shows its `PR` address** (`SAL-PR-n`) as a small label beside its
  name, open, approved or declined. A proposal in an older log, whose id is a `TK` id or
  `P1`, shows none.
- **A plan is called by its short title** where its document gives one (SAL-CN-7), and by its
  heading otherwise: on the Desk, in the column, the list and the plane. A selected plan with a
  short title shows its heading as its full title beneath its steps, and the bar finds it by either.
  The page writes a plan's address before its title, so it leaves that address, where a colon
  or a dash follows it, out of the title. Another plan's address stays.
- **The list groups a Desk's plans** under "Needs attention" (the plan or something in it
  waits on the person, or is stalled), "Running" (or "Waiting" where all wait, and "Active" where they differ), and
  "Finished" (or "Declined" where all were). A state that the heading says is not repeated on
  the rows. The finished ones are folded behind a heading with their count; a click, or Enter
  or Space when the arrows reach it, opens it. A plan with focus that finishes stays in view.
  Titles wrap; a step's line is cut after two lines where the list is wide. The Desk opens
  the first time it holds a plan. The `plan-groups` and `finished-plans` scenes show it.
- **The list opens on what is selected.** Coming from the plane or by `?at=`, the rows above the
  selected one are opened, with the folded finished plans where it is in them, and its row is
  scrolled into view once (`outline.js`), when it first appears. What the reader folds after
  that stays folded, and no change of the feed scrolls the list. Selecting something opens the
  way to it again. Where the plane left the keyboard on a plan that is folded here, the list
  shows it on the heading. The `long-history` scene shows it.
- **A Desk's column** draws, from the top: the Desk's own problem, a failed read of its notes,
  a failed read of the merge queues, what the Desk is doing, and the counts that are not zero:
  finished tasks, Specialists and boards. Below are its lists, each in a
  tab: Waiting on you, Tasks, Merge queue, Plans, Notes and Commits. What is above the tabs is
  drawn whichever tab is shown. All six tabs are always drawn. Each says how many entries it
  holds, zero too, and an empty one holds one line that says so, such as "Nothing waits on
  you.". What is not read is not drawn as none: the tab has no count and its line says that it
  is not read or not available, and the reason is above the tabs. So it is for notes or queues
  that cannot be read, for notes or commits the server does not give, and for every tab of a
  missing repository. Where nothing is on show or chosen, the first tab with entries is
  shown, or else the first, so "Waiting on you" opens where something waits. The tab on show
  does not change while it is looked at, also where it empties: a wait that arrives changes the
  count beside it. A chosen tab is kept for each Desk while the page is up.
  - **Waiting on you** is what in the repository waits on the person, each selected by its row.
    While there is any, its count is marked as waiting on the person, so that it is seen from
    the other tabs.
  - **Tasks** has a row for each task of the repository that is under way and does not wait on
    the person (stalled first, then paused, then waiting, then running). A row shows the task's
    address as a badge, its name, which selects the task, its current step and its state, a
    waiting one with what it waits on. Every row is in
    place ([visual.md](../styles/visual.md#lists-in-a-column) rule 20).
  - **Merge queue** is each [merge queue](../concepts/SAL-CN-20-merge-queue.md) of the repository
    in which something waits, by branch, and counts the places in all of them: an ordered list
    of the tasks and plans in it, head first, the head marked with what it is doing (taking the
    branch in, mending, checking or merging) where its own state tells. A queue of one is not
    drawn. A place whose process has gone is left out, and stays in the file. Where the queues
    cannot be read, the column says why above the tabs, and the tab keeps what was read last;
    where that is nothing, it has no count and says that the queues are not read. A
    waiting plan or task reads "waiting: a turn to merge", with no count or warning colour: a
    plan's branch and place are in the hint on that state, a task's in its facts line. A held
    merge that waits its turn is offered no Merge, which would be refused. The `merge-queue`
    scene shows it.
  - **Plans** are the repository's live plans not already listed as waiting, each with its
    address as a badge beside its title, which selects it, and its state, a waiting one with
    what it waits on; those that ask something of the person, or hold something that waits,
    come first.
  - **Notes** is the Desk's notes. Each note shows its id and time and its
    text as Markdown (HTML stays text): a short single line in place, a longer one as a preview
    of its first line that opens whole in a dialog titled "Desk note", its id, section and time,
    and closing it returns to that note's preview. A note file that cannot be read says so above
    the tabs.
  - **Commits** is the history: the last 100 commits of the checked-out head, newest first, on
  a line with a mark for each, scrolling in itself. Each shows its subject, author and time,
  and the task, plan or plan's step the subject names (only a commit of salon's names one) as
  a link to it, or as text where it is not on the page. A part of a step leads to its step.
  It follows the head as the server reads it.
- **The column leads with the person.** From the top: title and state, the toolbar, a task's
  facts in one line, what waits on the person, then figures and findings, then what is folded
  away. The line has the workflow, branch, for a task waiting in a merge queue its place and the
  branch it merges into, and start time, a long branch cut short with an ellipsis (the line of a
  waiting task wraps), and opens in place into the facts grouped as repository and timing, with
  usage only for a task that sent a search. Open, the line is only "Task facts" with the collapse control (named "Collapse task facts"),
  and each value is shown once, the branch whole, wrapping, and selected whole by one click for
  copying. A task, its steps and its attempts show it once,
  and it stays open while one of them is selected. A plan step with only one task has no view
  of its own: its state and a `Brief` button stand in the task's breadcrumbs, and what it
  asks of the person below the toolbar. What waits is a
  task's banners, a plan's landing with its quotations, an escalation's detail, and
  a `.waits` button for each open item of the selection (a question, a choice, a change to a
  plan, an escalation, a fork or a proposal), which points the bar at the agent that put it;
  none is folded behind the figures. A question, a choice or a change is not drawn in the
  column. A server that takes no commands draws the `.waits` button for a change alone. Folded,
  each opened by its summary: a task's facts and a Desk's notes and commits. A Desk's column is
  ordered as above. The note left for a plan's owner opens in a dialog from a `Notes for the
  owner` button; a note that cannot be read shows why in its place. A plan's steps are one
  list below its budget, in every state of the plan. A row is a button that selects its step,
  and holds the letter, the whole title, the state in words with an icon, "waiting inside",
  "yours" on a `human` step and "spends" on a step that spends, and every wait the document
  gives, as "after b, c", a wait on a choice reading "choice m". Rows stand under "Lands at
  gate d", the gate's own row among them, none above a row of its group that it waits on. A
  step that no gate lands is under "After gate d", below the last gate it waits on, or under
  "No gate". A group whose gate has landed is one fold, open where a row of it waits on the
  person or has failed. A choice is not a row, and a split step's parts are in the step's own
  view. What waits in the steps also stands above the figures: "Waiting on you", or "Landed,
  waiting on you" once the plan has landed, and "Failed", each step or part named by its
  letter as a button that selects the step. Of a landed plan, "Landed, waiting on you" names
  the ready follow-ups only; those not yet due (SAL-CN-21) stand after "Failed" under "Not yet
  due", as they wait on no one.
  A fact is shown once and has one home. What may stand twice is a figure that says why work
  stopped, a count on a tab, a letter that points at a step's row, and a tip or spoken label
  that repeats what is drawn. A plan's budget, territory and branch are one block above its
  steps, below what waits, the checks and "Over estimate", on the plan's view and no step's.
  Before approval the budget is the one the document names, or else the one worked out from the
  steps, and its working is folded. The fold is "How it is worked out", and leaves out the
  total, which is the budget. Where the document names the figure, the fold is "What its steps
  come to", and its line gives the steps' total, the owner's share included, closed or open,
  with the exact figure of a shortened one in the line's tip. Where there is neither figure, the
  fold says why and is open. Running, the block gives the tokens used, the limit and what
  is left, with a bar, or with no limit only what is used, and out of budget what is left to do
  and what is kept, as counts. A finished or declined plan shows no budget.
  Territory is a fold under the budget,
  open before approval and closed after, and the branch shows from approval on. A task's tokens
  and budget are in its Budget tab, and a Desk's latest commit in its Commits tab. Directly above
  the budget, or where it would stand in a plan with none, "Over estimate" lists each step over
  its estimate with its letter, as a button that selects the step, and how many weighted
  tokens over; it is never folded. A step's amount is the most that
  any one of its tasks is past its expected cost, a part's tasks counting for the split step.
  A step with a view of its own says "Over estimate" and the amount above its "Tasks" heading.
- **A task's body is in tabs**, the same for a task, a step and an attempt. Above them are
  only the head, the toolbar, the facts, what waits on the person, and a link to Records where
  the task's report asks for you; nothing follows the open panel. A task whose weighted tokens
  are past its step's estimate says in its head "Over estimate" and by how many, in the column
  and on the task page. **Step** (opens first) is the
  selected step and attempt, and for a gate its checks' results too. A gate that waits shows
  a summary for approval above the checks: the description; the size of the change (files,
  lines added and removed, counted from the whole change), which opens **Change**, or that
  it cannot be read; the latest author attempt's verdict and result; each review's latest
  verdict and result; each check step's latest result; what is unsettled (findings to fix,
  unverified and to follow up from those attempts, and open questions); and the pictures the
  latest author attempt and each latest review chose, each with its caption, step, attempt
  and commit, that it is an agent's picture and not a check, and whether the work changed
  since, with a count of the other pictures. An empty part is left out, except review and
  checks, which say that none ran. It repeats previews of what other tabs hold, each leading
  to the whole thing. The summary of a planning task begins with one line of the reviews'
  verdicts, the checks and how much is unsettled, then the plan it wrote, and the parts above
  follow. The plan is the document as the commit to be approved holds it (of several rewritten,
  the lead one), whole and drawn as Markdown under its path and commit, and is read again when a
  reply moves that commit; where it cannot be read, the summary says so. A document too long to
  be read as one message is drawn in parts, cut before headings and steps where it can be.
  Wherever Markdown is drawn, the stars of a path such as `src/**` are shown as written and are
  not read as bold or italic. While one of its texts or pictures is open, the summary stays as it was,
  and a decision made elsewhere shows once that is closed. A decided gate shows its decision
  and no summary. Where the task leaves a
  [follow-up](../concepts/SAL-CN-21-follow-up.md), a gate that waits shows it below the summary:
  its title, when it is due, what to try or measure and how to tell good from bad. **Workflow** is the graph;
  choosing a step opens Step for it. **Brief** is the task's description, its plan step's
  instructions and the role instructions, each named by source; the whole prompt is not
  recorded. A step's role name opens it. **Budget** is the tokens used against the budget, by step and
  by model, with the step's estimate beside the budget where the task has one. A stop at twice
  the estimate is a budget stop: it shows "Over budget" with Add, Other amount and Decline, the
  budget shown is twice the estimate, and `salon budget` is the command to type. **Change** is the selected
  attempt's write scope and files, then the task's diff. **Records** is the task's report,
  friction, summary and outcome. The arrow keys, Home and End move among the tabs. A feed
  update keeps the tab, and coming back to an attempt keeps its search, open calls and place
  in the transcript.
- **A step's transcript** is the main reading of an attempt, shown without opening anything.
  Above it are the attempt tabs, the step's and attempt's facts, a gate's decision and a report
  that asks something of the person (the attempt failed or has no verdict, it needs you, or it
  has a finding to fix or a suggestion). Below it are any other report, checks and
  compressions. It reads as what the agent said, each entry whole with its time, in time order
  among the calls. Each call is one line that opens on its own, except that a `look` call also
  shows its pictures as thumbnails beneath its line, open or not: a call of the agent's own tools
  names the tool and its target (the first text of its input) and opens to its input (no output
  is recorded, and no state). Open, the line keeps the time and the tool and drops the target, so
  the input is shown once, whole and as received; the line is a button named "Collapse <tool>
  call" or "Expand <tool> call" with the time, and says whether it is expanded. The target is
  only hidden while open, so that opening a call changes no more than an attribute and the
  transcript keeps its place. A call of salon's tools opens to the tests it selected, its report
  or output and the paths it left changed. A salon call that failed, was refused, timed out or
  left files changed shows so on its line, which wraps in a narrow column. The
  transcript scrolls in a view of its own, opens at the newest entry and follows it until you
  scroll up; `Bottom` goes back. The search field keeps the entries of the attempt whose
  text or input holds what you type, those older than the latest 500 too.
- **A `look` call's pictures** open large when a thumbnail is pressed, in a dialog with
  Previous, Next and Close. Escape closes the dialog and nothing beneath it, and the focus goes
  back to the thumbnail. The caption gives the path, the view where the project has several,
  the size of the window looked through, light or dark, the attempt and the commit the attempt
  made, where it made one. While the dialog is open the transcript holds still. A picture that
  was too large to keep says why in its place and in the dialog. One that does not load says
  so in both, and the others stay: "Removed once the task was accepted." only for a merged
  task of no plan with no more than 200 kept pictures, since a task also drops its oldest
  past that number; otherwise only that it is no longer kept. The page is served a picture
  only where the task's log records it as kept.
- **A mend of a plan's branch sits beneath its plan**, under none of its steps: a conflict
  mend and an owner's `mend` of a failing check alike (`TaskView.Mends`). While a mend is
  open, not yet merged into the plan's branch and not declined or given up, the plane draws
  it just before the gate it holds up, with a line into the gate, and the gate's tip names
  it among what it waits on. That gate is the one whose landing is shown or under way, else
  the first in document order that is neither done nor dropped. A mend that has ended, or
  of a plan with no such gate, is in a row below the steps with no line. The list groups
  mends under the plan and shows an open one's line as a link beneath it, the column gives
  them a Mends section, and the Desk's list names the plan, as `mends SAL-PL-39`. A mend
  counts toward no step's state. A plan that waits on a mend shows it as for its other tasks,
  and an ended plan with a mend under way is drawn as running. The `plan-mend` scene shows
  two.
- **Only what is worked on reads running** (SAL-CN-7). A plan, step, task or agent that waits
  on something other than you shows "waiting", in the paused colour with a hollow square, the
  pause's square in outline (`NodeState.Quiet`; `WorldNode.Cause` says what it waits on). Where
  only you can end the wait it shows "waiting on you" with the amber person sign, and an
  unapproved plan "not approved". A step not begun says "not started". A link into a node that
  waits is not drawn as running; the link from a reviewer follows the reviewer. The plane's key
  names the sign.
  Wherever a state is said (a list row, a column, a tip, a name read aloud, the narrow
  layout's strip, the plane's label of the plan entered) it is said once, with its cause, as
  "waiting: a free place". The plan's column says the word alone above the line that gives the
  cause, as a step's panel does above its place in the queue for resources; so do the column's
  head and the task page's header above that panel, while it draws the line. The tip's State
  row does where its "Waits on" row gives it. The plane's label of the plan entered shortens the
  title to keep the state and cause whole, and says "(waiting)" where the plan's address does
  not fit beside them. While its
  owner takes a turn a plan runs, and its line and tip no longer give the wait: they keep what it
  stopped on and what starts next.
- **A pause is shown on what is paused and on what it holds.** The repository, the Desk, a
  plan, a task and a Specialist show "Paused", by colour and a square sign (`NodeState.Paused`,
  `WorldNode.PausedBy`). One held whose work still runs to its safe point shows "Pausing"
  (`NodeState.Pausing`). An attempt that a pause stopped, because its agent's job waited or with
  checks left to run, reads "Paused", as does its step, and is neither passed nor failed. The
  attempt that runs again shows the check results it kept among its others. A run of a plan's
  checks that a pause stopped is drawn as a cut run is, and a recheck asked for on a paused plan
  is refused below the toolbar, as every move on a plan is. The tip names what holds it. A held task is not shown as stalled, out
  of budget or waiting to start, in the list or in its column, and one at a gate or escalated
  still shows what waits on you. A held repository or plan also shows "Pausing" while a turn
  of an agent under it is running: under a repository its Desk, plan owners and Specialists,
  under a plan its owner (`WorldView.PausingOverTurns`). A turn counts as running only while a
  process gives it (`ConversationHost.Abandoned`): one whose process has ended leaves the
  held agent, and what it is under, "Paused". A paused plan's column names no other
  wait, such as a free place; checks under way and what the plan stopped on stay
  (`PlanDoing.UnderPause`), and no step of it is shown as next; only a landing's own checks
  still name their gate. A plan's step or part under
  way whose every unfinished task is paused shows "Paused", or "Pausing" while one of them
  still runs; it is not said to have a pause of its own. A paused plan owner shows on the
  owner's mark, whose tip names what holds it, and in the plan's column, and does not pause
  the plan or the repository, nor does a paused Desk. The Desk's pause holds no Specialist. A `pauses.json` or `specialists.json`
  that cannot be understood is reported with its reason, under its repository's name and on the
  Desk's row, never shown as nothing paused. Tasks and plans go on being read, with the pauses
  that can be; while `specialists.json` is damaged the Specialists shown are those last read,
  none where the server started so.
  The page only reads pauses. The `paused` scene shows it.
- **Archived tasks** are left out of `ITaskFeed.Tasks`, and so of every list but the Archive
  dialog, and of every count and skin, and given apart in `ITaskFeed.Archived`. The machine keeps which in `archived.json`
  in its data folder (`ArchivedTasks`); nothing in a repository is written. A Desk's list of
  tasks leaves them out and says how many, and `task_status` opens one by its id and says it
  is archived.
- **A task the person declined** is labelled "Declined" and drawn as failed, with the step
  it had stopped at.
- **A task's merge is a node after its last step.** It waits until the task is approved, has
  passed once merged, waits on you where the merge is held, and has failed where the task
  was declined or rejected.
- **A plan never approved is on the page** where it has an address and is in the checkout. It
  waits on you, with its steps, budget, territory and what approval would be refused for.
  Approve does what `salon plan approve` does. It is off while anything is refused, and
  while there is no budget to go by; Other budget gives one.
- **A plan's choices are answered in the plan owner's conversation in the bar,** at a gate
  and away from one, as items of `ChooseView`; `salon plan answer` is the terminal's way and
  both change the same record. Each is answered by an option or in words, and answered again
  for as long as `salon plan answer` allows. None can be withdrawn. Approve is disabled while
  a choice of the gate has no answer. A plan with an unanswered choice away from a gate waits
  on you: it is counted and listed as whatever else does. A choice of ticks has a box for each
  step it offers, with the step's line, and one button that sends the boxes ticked, with a
  note where one is written. No box ticked is an answer. The boxes show what was sent, and
  may be changed and sent again like any answer.
- **A planning task's questions and choices** are items in a conversation with the task's
  agent in the bar; the task's `.waits` button points the bar at it. A question can be
  answered, followed up or withdrawn there, as `salon answer` does. A Desk's `choose` fork is
  an item in the Desk's conversation, answered there, which gives the Desk a turn. A question or
  fork that the Desk or a Specialist has [withdrawn](server.md#the-desk) is greyed, has no buttons,
  and says who withdrew it and why. One withdrawn in an older log says neither.
- **The person dismisses a fork and releases what it holds**
  ([the server](server.md#the-desk)). Each open question and fork of a Desk or a Specialist has
  "Dismiss". Pressing it shows a field for a reason, which may be left empty, with "Dismiss" and
  "Cancel". A dismissed one is greyed, says "Dismissed by you" and the reason, and has no buttons.
  An answered one that still holds work says under its line that the agent has still to act on
  the answer, and why no turn is coming where salon knows, and has "Release". One whose turn
  failed or was refused, or whose Specialist is not active, is marked as waiting on you and is
  counted on the marks, the repository and the Specialist. Once it holds nothing it is the line
  with the answer. Both buttons go by the command that answers a fork, so a paired device has
  them where it may answer. A plan's choices have neither, and a task's questions keep
  "Withdraw". The scene `forks-set-aside` shows these states.
- **Advice is set apart from what waits.** A fork that holds no work and blocks none is marked
  "Advice" in place of "Waiting on you", with no line that work waits. It is an open item in the
  agent's conversation, with its buttons, and is answered or dismissed there. It is counted on no
  mark, repository, closed bar or Specialist's column.
- **Every pending item has one shape** (`ProposalView`, `AskView`, `ChooseView`,
  `EscalationView`, `PassedView`, `ChangeItemView`): a header with who put it and its kind, the body, the buttons that answer
  it, and a state line. It is *open* with its buttons; *answered*, folded to a line with the
  answer and who gave it, its head showing the item's question, fork, title or name on one
   line, clipped, with the whole text in a tip; or *ended*, greyed, folded to a line and with no buttons, where the
  plan landed or was declined, the choice was dropped or the escalation was answered
  elsewhere. A change to a plan is ended where its owner took it back or put another in its
  place: the line says "Taken back" or "Replaced", with the later number and the owner's reason
  where there is one. A matter a Specialist passed to the Desk has no buttons that answer it. It is a
  folded line while it waits for the Desk or is being answered, *answered* once a turn of the
  Desk that was told of it has ended well, open where the Desk's turn failed, and *ended* where
  the Desk was never told of it or did not answer and it no longer waits. Drawn open, a card is whole: an open question shows its background (a long one by
  its first line, which opens the whole text), what it blocks and its reply box, with only earlier
  replies folded, behind a button that counts them. A proposal still to be decided shows its
  name and, directly under it, a line for the workflow: the workflow's name and its steps in
  order, or "Assembled for this task" and the steps. The workflow's name stands alone where
  nothing else is known. Then come the facts, the rights its steps would hold and their hosts,
  warnings, reason, "Details", "Approve" and "Decline". The workflow is not among the facts.
  "Details" holds the description, in a box to edit where the card can be answered, and above
  it, for an assembled workflow only, each step in full and the loops. Where the description has
  been emptied, a line says why "Approve" is off. At every width, and wherever it stands, a
  conversation is one column of rows, newest first by time: each message with its actions inside
  it, each open one a whole card and each answered or ended one a line that opens. An action no
  message prompted has a row of its own, headed by what it belongs to; drafts are placed the
  same way, and are drawn in the bar only. Each message and reply says how long ago it was said,
  as "5 minutes ago", which moves on while the page is open; its date and time are in the tip
  (language.md, rule 25). Your messages and the agent's answers are always whole. What salon says
  to the agent, and what another agent asks of it, is drawn quieter, under an icon and "salon" or
  that agent's name, and a long one is one line until you open it. A line salon worded for you,
  such as "The user approved proposal …", is salon's; a draft you sent or changed stays yours. A
  conversation recorded before salon noted who worded a line shows such a line as yours, and
  another agent's request as salon's. In the bar, markers above and below the list count the
  open actions out of sight, and a press goes to the nearest. When an open action is answered,
  the focus goes to the next open action of its row, else of a later row, else to the box to
  write in; on a task's own page, which has no box, to the line of the one answered. After
  "Start now", "Drop wait", "Dismiss" or "Release" it goes to that item's own line. The field
  for a dismissal's reason takes the focus when it opens, and "Cancel" gives it back to
  "Dismiss". Where the list is scrolled away from the top, messages that arrive above leave the
  rows being read where they are; at the top it stays at the top. The answered items that keep
  buttons are a proposal that waits or is held (below) and a fork that still holds work.
- **A proposal links to its work.** Once its task starts, the task's address stands beside the
  "Approved" badge, on the folded line and on the opened card. A task that writes a plan has the
  plan's address there too, from the moment the page has the plan; a task that rewrites plans
  has each of theirs, the lead first. Pressing an address opens the task or the plan in the
  right-hand column, on the plane from a page that has no column, and never opens or folds the
  card. In a narrow window the press closes the bar's panel. An archived task's address opens
  its task page; a removed task's stands as plain text. The addresses under "Mends", "Builds"
  and "Rewrites" are links where the page shows what they name, and text otherwise. An open,
  declined, withdrawn or dropped proposal has no task to link to. The scene `proposal-links`
  shows these.
- **An address in a text is a link.** In conversations, board posts, a report's findings, what
  an agent said in a step, a task's description, a plan step's text, the plan in a gate's
  summary and what opens in a long text's dialog, an address of the same repository that salon knows is drawn as a badge you can
  press, `PL-34d` and `TK-7` included. It opens the task, plan or step in the right-hand
  column, on the plane from a page that has no column; an archived task's page; or, for a `PR`
  address, the proposal, fork or draft in its agent's conversation. An unknown address, a code
  block, a web link and your own messages stay as written. The scene `address-links` shows
  these.
- **The plan's address on an escalation, an offer and a plan change** opens the plan in the
  same way, on an open card and on an ended one opened from its line. "Details" on an
  escalation and an offer still opens the task or step it is about, where the page has one. A
  plan the page does not have stands as plain text.
- **A proposal approved to wait** has a "Waiting on" badge followed by what it awaits, as
  `SAL-TK-5, SAL-PR-24`. Each is a link: to its task, or, for a proposal not started, to that
  proposal in its agent's conversation in the bar. One salon has no record of is text. Its
  buttons are "Start now" and "Drop wait", which start the task anyway or end the wait. They
  stand in its header, outside the fold, or beside its line where it is drawn as one line, in one
  row that wraps, and only on a page that may write. A dropped one is ended, with no buttons and
  nothing awaited listed. Where the work it awaits ended unmerged, the badge reads
  `Held: SAL-TK-5 was declined`, with "Waiting on" and the addresses after it, the item is open
  and the Desk's node shows as awaiting you. One that waits and is not held is not counted as
  open. The scene `waiting-proposals` shows one of each.
- **Work that a fork holds says so** ([what a hold stops](server.md#the-desk)). A held plan step
  has a "Held by" field in its view in the right-hand column, and a held part has a "Held by"
  line under it; the plan does not call either next, and a plan with nothing else to do says
  "Held by" the fork. An open proposal that a fork holds says "Held by" on its state line and
  keeps "Approve" and "Decline". An approved one has a "Waiting on" badge with the fork after it,
  among whatever else it awaits, keeps "Drop wait" and has no "Start now". Once the fork is
  answered, each also says that the agent has still to act on the answer, and why no turn is
  coming where salon knows. Pressing a fork's address opens the fork in the agent's conversation
  in the bar; the fork is not drawn in the column. The scene `held-by-fork` shows these states.
- **The closed bar's sign** shows the count of the listener's open items (a passed matter is
  one only where it is a Specialist's own and was not answered), also while a command
  is typed. Where other agents have open items, `+n` and the first one's name stand beside it,
  and pressing it points the bar at that agent. Pointing the bar elsewhere hides and answers
  nothing: each item stays with the agent that put it.
- **A task's change is a unified diff**, as the step that reviews it reads it. A new file with
  the content of a file the change began with is shown as a copy, "copy from" and "copy to",
  and a file moved unchanged as a rename, "rename from" and "rename to", neither with content
  lines. A moved and edited file is a rename where git finds it one. An empty file is never a
  copy. The person's git settings change none of this. The file tree marks a rename `→` and a
  copy `⧉`.
- **"Wrap lines" says whether a diff's lines fit the width.**
  On, which it is until the person turns it off, a continued row starts past the line's `+`, `-`
  or space, and a string with no break is broken. Off, each line keeps one row and the diff
  scrolls sideways. The browser keeps the choice. In a run of removed lines followed by added
  ones, each removed line is paired in order with the added line most like it, and the words
  that differ are marked on both. Lines with little in common are not marked, nor is a very long
  line, nor what follows in a very large diff once its comparing is spent. Neither wrapping nor
  marking changes what is copied from the diff.
- **At 640 pixels and below, the page never scrolls sideways.** With the machine shown, the
  header puts it beside the name and the build, which gives way, and the bar is under both. An
  outline row keeps its twist, kind and title on one line; its id and `Open` wrap under it
  where they must. Usage's tables are lists of figures, each with its column's name. Just above
  640 pixels a Usage panel scrolls its table sideways inside itself. An amount's field in a
  toolbar takes what its row leaves, so its button and Cancel stay beside it. A diff, a transcript line
  or a table in a message scrolls only inside its own box.
- **`serve --mock <scene>`** serves a made-up world from `Salon.Mock` for building the page:
  port 5141, source tree only, `SALON_HOME` needed, nothing real read or started. The scenes are
  listed one to a line, in alphabetical order:
  - `actions` (the Desk's, a plan owner's and a Specialist's conversations with pending and ended actions inside their messages, in one column in the bar's panel at every width, one that no message prompted, one draft, and a plan owner's gate that asks three choices, one of them of ticks)
  - `address-links` (a Desk whose messages hold each kind of address as a link, and those that stay text)
  - `answer-not-in-plan`
  - `approval` (a task waiting at its gate with chosen pictures)
  - `behind-main` (a step that started without `main`)
  - `board-receipts` (a board whose posts show who was given them and the turns since, one from before receipts among them)
  - `budgets` (four tasks with a budget: at its gate, waiting to start, under way, and under way with a raise kept)
  - `busy-desk`
  - `change-decided` (a plan that runs, whose owner's conversation holds a change replaced, one declined and one approved)
  - `change-paired` (a paired device's page of a plan whose waiting change adds tokens to the budget)
  - `change-refused` (a plan whose waiting change can no longer be approved)
  - `change-taken-back` (a waiting change its owner took back)
  - `complete-link`
  - `concept`
  - `connected-work` (three plans that wait on one, a chain of three and a pair, among unconnected plans and tasks, Specialists and a board)
  - `crowded-repository`
  - `desk-drafts`
  - `escalation-chat`
  - `escalations`
  - `exports` (the README's Plane view with three linked plans and a question from Exports)
  - `external-links`
  - `failing-checks`
  - `feedback` (pieces of feedback in each state, one that cannot be read, and one task under way)
  - `fifty-live`
  - `finished-plans`
  - `forks-set-aside` (a Desk's forks and questions: dismissed with and without a reason, answered and still holding work, and one that says what it blocks)
  - `friction`
  - `fully-held`
  - `gate-asks`
  - `half-held`
  - `handovers` (a Desk's conversation after a hand-over, with the reply of its turn and its note, a plan owner's after one that failed, another's with one under way and a Specialist's with one that waits)
  - `held-by-fork` (a held task, gate and landing, a plan with held steps and a held part, and a Desk's and a Specialist's proposals that forks hold)
  - `held-by-gate`
  - `inspector` (long brief and role, a report, a gate waiting and an author at work)
  - `kept-reply`
  - `landing-accounts`
  - `landing-ask`
  - `landing-asks-again`
  - `landing-checks` (two of its rows kept from before a restart)
  - `landing-evidence` (an account that claims the checks passed and the keyboard was tried, with made-up evidence that bears out the checks only; its Desk reply is made up and holds no judgement)
  - `landing-failed`
  - `landing-on-the-way-back`
  - `landing-paused`
  - `landing-refused`
  - `landing-requoted`
  - `landing-shows`
  - `landing-skipped`
  - `large-plans`
  - `long-change` (a task at its gate whose change edits words in long Markdown paragraphs)
  - `long-conversation` (for the speed of a long conversation: a Desk conversation of 900 rows of mixed heights, with open and ended actions in messages near the top, the middle and the end; the Desk's "Message" button opens it)
  - `long-history`
  - `long-names` (two repositories with long names)
  - `long-recipient` (those, a missing repository and an agent with a long name)
  - `long-text`
  - `looks` (a task whose author looked at pages with `look`, with a picture since removed and one too large to keep)
  - `loops`
  - `merge-held`
  - `merge-queue`
  - `message-reports`
  - `offers` (a Desk's offers of "Approve" and "Complete step", open, held off and ended)
  - `over-estimate` (a plan with a task under way past its step's estimate, and one stopped at twice its estimate)
  - `passed-up` (a Desk's conversation with a passed matter in each standing)
  - `paused`
  - `plan-among-finished`
  - `plan-approval` (a planning task waiting at its gate with a long plan)
  - `plan-budget` (plans to approve, running, out of budget, at a gate and landed, by their budget)
  - `plan-groups`
  - `plan-mend`
  - `plan-pair`
  - `plan-results` (approvals and landings that answer)
  - `plan-states` (a running, a waiting and a paused plan, and one that waits on you)
  - `plan-task-asks`
  - `plan-task-at-gate`
  - `plan-toolbar`
  - `plan-tree`
  - `plan-waits-on-you`
  - `planner-asks`
  - `plans`
  - `proposal-links` (a Desk whose proposals link to a task, a task's plan, two rewritten plans, awaited work and an archived task)
  - `provider-limit`
  - `questions`
  - `queue`
  - `quiet-plans`
  - `quiet-task`
  - `recommendations` (a gate, a task, a proposal, a plan and a plan's change that agents recommend approving, one of them by two agents, and a task whose work changed since)
  - `reports`
  - `repository-rows` (seven repositories, the lower row of them wider than the upper, and three tasks side by side that wait on the person)
  - `review-loop`
  - `rights`
  - `senders` (the Desk's and a plan owner's conversations with messages of salon's and of a Specialist's among the person's and the agent's own, short and long, one with an open action)
  - `sixty-finished` (with a few archived tasks)
  - `slow-check`
  - `specialist-asks`
  - `specialist-failed`
  - `specialist-operations`
  - `specialist-paired` (`specialist-operations` as a paired device is given it, with the same moves refused and no device signed in)
  - `specialist-states`
  - `specialists`
  - `stalled-plan`
  - `swarm`
  - `tall-plan` (a plan of one narrow column: steps with one to four tasks, a running gate, a human step and a dropped step)
  - `thirty-live`
  - `three-repositories`
  - `toolbar`
  - `transcript`
  - `usage` (on Usage: limits, weights, a time zone, and repositories within their limit, with none, at it and with nothing spent, and one with a long name and totals in the billions; `DEM-TK-1`, `DEM-TK-2`, `DEM-TK-3` and `ATL-TK-1` searched the web, today, within seven days and before; made-up figures of Tavily's, 3 minutes old, for the key, the account's plan and pay-as-you-go)
  - `waiting-check`
  - `waiting-inside`
  - `waiting-plans` (plans that wait on one another, among loose tasks, Specialists and a board)
  - `waiting-proposals`
  - `wide-plan` (a plan with many steps side by side)
  - `write-scope`

  Scenes with a Desk or a board show proposals, and say so. With the bar's panel opened,
  `questions` shows a task's questions and choices in the task's conversation, `gate-asks` a plan's
  choices in its owner's, and `escalation-chat` a Desk's two passed-up escalations as pending items,
  one with a suggested amount. `escalations` shows the plan's column detail, and `reports` a
  report's way to the bar.

The page reads a held snapshot, which the feed refreshes; a render does not read the repository. What the feed reads is kept by stamps, so a quiet refresh reads little (see "How the feed reads" in `server.md`).

## Ask about a landing

While a landing waits for you, you can ask the repository's Desk about one of its quotations
without leaving it. Press "Ask Desk" beside the quotation, on the plan or on the gate's step. A
quotation that was not found has none, nor has a landing already approved. An account also has
an "Evidence" button, which opens its records without asking anyone (see "Follow a claim to its
evidence").

The bar in the header opens for your question. Beside the box it shows who gets it, the plan and
gate, the commit and what the quotation is from. These stay as they are if you select something
else. A line beginning with `/` is part of the question, not a command. Sending it answers no
choice and approves nothing.

Your ordinary draft is kept apart, and is in the box again after you press Cancel, or once the bar turns back after you send.
Cancel keeps what you wrote; Discard throws it away. A kept question is reached again from
"Question" in the header, also from another repository, and is still there after the page is
reloaded. While the
bar's panel is open over the header, "Unsent question" inside the panel does the same. Pressing
the plan and gate beside the box takes you to the landing. If you press "Ask Desk" on another
passage while one is unsent, you choose which to keep.

When a question is sent, the selection stays and the bar's panel stays open on the Desk. The bar
names the Desk, and the panel shows your question, the reply when it comes and the reply's
evidence buttons, so the reply is read beside the landing; at 640 pixels and below, closing the
panel shows the landing as it was. A line you type now goes to the Desk. Your ordinary draft is
not in the box; "Back to" the selection's own listener, or selecting anything else, turns the bar
back and the draft is there again. So does "Ask Desk" on another passage, or going to another
repository, and on a phone opening another agent's chat. Closing the panel does not turn it back. Words typed to the Desk and not sent are kept,
and are in the box the next time the bar is held on the Desk. A question saved while the Desk is
paused holds the bar too, and the panel shows it waiting.

A question that is refused stays in the box with the reason, and holds nothing. While the Desk is answering you can
write, and send once it has finished. If the landing has changed, "Go to the current landing"
takes you to it; your words move to a new passage only when you press "Ask Desk" there. Words
on their way are not copied into another question. If you press "Ask Desk" on the new quotation
before salon has answered, they move there only if the send is refused. A
question that is saved while the Desk has not taken its turn is sent: it waits for the Desk.

Each question about a quotation has a button beside it that begins "Source:" and names what was
quoted, the plan and the gate. The Desk's reply has the same button for every question it
answered, with the question's own words where it answered several. A reply that answered no such
question has none, and nor does a turn that failed.

The button opens the quotation as it was recorded when you asked, with what it is quoted from,
the plan, the gate and the commit, and how many characters were left off where it was cut. It
says whether the landing still quotes it, whether it is an earlier source, or that this is
unknown. Closing it returns you to the button. Opening it sends nothing and answers nothing.

Where the quotation cannot be read, the dialog says why: the repository is no longer listed,
another checkout now has its key, or the plan's record cannot be read, was replaced or does not
match. Nothing else is shown in its place. Where the plan's record cannot be read, was replaced or
does not match, your question and the answer stay. Where another checkout takes a repository's key, the conversation
shows neither the earlier questions about quotations, nor what the Desk said about them, nor
their sources, nor what the Desk proposed or asked you once it had been told of one.

## When the connection is lost

The page says "Connection lost" over everything else, and takes no press until it is current
again. A connection that closes is noticed at once; a network that just stops answering can
take about 30 seconds, and what you press in that time may never arrive. The page then carries
on where it was, and the notice goes only once salon has what is in the command bar. salon keeps
a lost page's session for 3 minutes. Where it has let the session go, or was started again, the
page reloads. While salon cannot be reached, or no longer accepts the device, the notice
stays.

What is typed in the command bar and not sent is kept in the browser over a reload: the
ordinary line, words held for a Desk, which wait for the next hold on it, and questions about
a landing, which wait behind "Question".

## Give feedback

Press the feedback button at the end of the header, or `Alt+Shift+F`, also while you write.
Choose **Friction** or **Design idea**, write what you mean and press **Send**. salon keeps the
piece on this machine with the time, its build, the open repository and the place you were.
[Feedback list](#feedback-list) shows the pieces.

Where no repository is [named to read feedback](commands.md#the-repository-that-reads-feedback),
the dialog says **Stays on this machine**.

The place is read as you press the key or the button, before the focus moves or a panel closes,
and the dialog lists it under **Recorded**:

- the page's address, the selected node and the text you had selected;
- the focused element and the element under the pointer, each by its tag, id, role, label and
  classes, never by what a box holds;
- any open tip, bar panel or machine panel;
- the plane's scene, pan and zoom, the column's scroll, the window's size and light or dark.

The button cannot record the element under the pointer or a tip, because the pointer is on the
button by then. The list says so. Use the key for those. While a dialog or the drawer is open
the key does nothing, so to record what a drawer or dialog covers, close it first.

To remove an item, press the **x** beside it. What you remove is not sent and not kept. A long
text is cut, and ends with an ellipsis. Your own words stop at 8,000 characters.

To show what you mean, press **Mark area**. The dialog steps aside and keeps what you wrote. Draw
a rectangle by mouse or touch. By keyboard, a rectangle stands in the middle of the window: the
arrows move it, Shift with the arrows sizes it, **Enter** accepts and **Escape** cancels. The
dialog then returns. A new area replaces the one before; Escape leaves it as it was, and so does
the browser's Back on a narrow window.

The area records what shows something of its own with its middle inside the rectangle: text, a
control, an image or a mark of the plane. A control or a mark counts once, with all inside it.
Where no middle lies inside, it takes what is under the rectangle's middle. What is hidden,
scrolled away or covered is not taken. Each element is listed with its address where it shows
one (such as `SAL-TK-7`), its visible text, tag, id, role, label and classes, never what a box
holds. An area holds at most 40 elements, 200 characters a text and 8,000 in all, and says how
many it left out. Remove any element with its **x**.

To add a picture, paste it or press **Add picture** and choose a file; on a phone that offers
your photos. PNG, JPEG and WebP up to 5 MB are taken, and another file is refused there. A piece
has one picture: a second takes the first one's place, and the **x** beside it removes it. A
paste that holds plain text stays a paste of text.

What you write is kept in the browser as a draft while you type, with its kind, the place, the
picture and what you removed from it. Escape, a press outside, Cancel, a reload or a lost connection leaves the
draft. So does a send that is refused, fails or is never answered; where it is refused or fails,
the dialog says why. The draft is dropped once salon answers that the piece is stored. Where the
browser's storage fails, the draft lasts until the page is reloaded.

The browser holds one draft. Open the dialog anywhere and it shows the draft, with the place it
was begun at:

- **Use this place** puts the place read at this opening in its stead, whole, with nothing
  removed. A marked area stays.
- **Discard draft** asks once, then leaves the dialog as at a first opening.

With nothing written, no area marked and no picture there is no draft, and the next opening reads
the place anew. **Discard draft** drops the area and the picture too. Sending still needs words.
Where the browser does not keep a picture through a reload, the dialog says to attach it again.

## Feedback list

**Feedback** in the sidebar opens `/feedback`, which lists every piece, newest first, with its
number, time, the build it was given on, kind, repository, words, picture and state. **Recorded**
opens what was recorded about where you were, with the elements of a marked area and how many were
left out. **Copy** takes them too, but not the picture.

- **Edit** changes the words and the kind. No copy of the earlier words is kept. Where the stored
  words or kind change while you edit, as from another tab or a paired device, the editor says
  **Changed elsewhere** and shows the stored words, and the kind where it changed. What you typed
  stays, and **Save** replaces what is stored with it. A change of state alone is not said.
- **Take up** asks for the task or plan that takes the piece up, **Done** marks it done, **Set
  aside** asks for a reason, and **Reopen** opens it again. salon does not check that the task or
  plan exists, and changes no state by itself.
- **Remove picture** asks once, then takes the picture off this machine. No picture is added to
  a stored piece.
- **Delete** asks once, then takes the piece, with its picture, off this machine.
- **Copy** copies the piece as Markdown. Where the browser refuses, the page shows the text for
  you to select.

A piece that cannot be read is named by its number under **Cannot be read**, and can be deleted
there. The `feedback` scene shows the list.

## Send a Desk's draft

When the Desk drafts a send back, a retry with a note or a message, the draft is an item in the
Desk's conversation in the bar. The header names the act and its target. Below it is the Desk's
text in a box you can edit. Enter in the box makes a new line and sends nothing.

The item has three buttons, each reached by keyboard:

- "Return to Desk" hands your edited text back to the Desk to think over. It is off while the text is
  the Desk's own.
- The send button is "Send back" for a send back, "Retry with a note" for a retry and "Send" for a
  message. It sends the text as it stands in the box.
- "Dismiss" drops the draft without sending it.

A send records the words sent in the Desk's conversation, and the target's log records the draft's id
and whether your text differs from the Desk's. A dismissal records the draft's id. A return reaches the
Desk as your message naming the draft. A draft sent folds to one line. A refusal is shown on the item,
and your text stays as you edited it.

An item ends, with no buttons, when a later draft replaces it, when the Desk or salon withdraws it, or
when what it was for has moved on, by any act, including one from the toolbar. Salon withdraws a draft
that can no longer be sent, such as a retry for a task that has merged. A message the Desk wrote for a
problem passed up to it moves on once that problem is settled, or replaced by a later one; other
messages do not. A withdrawn item's one line says who withdrew it, the Desk or salon, and why. A long
reason is cut short there, and the item opens to the whole of it. An ended item keeps your text, so
you can copy it. A new draft that replaces one shows the Desk's new text, not your earlier edits.

The `desk-drafts` scene holds an open draft of each act, a replaced one, two ended ones (one of them an
out-of-date message), one withdrawn by the Desk with a long reason, one withdrawn by salon, a fork
whose first option carries a draft and a fork that the Desk withdrew, with its reason.

An option of a fork that carries a draft says "Opens a draft". Taking it opens the draft with the cursor
in its box.

Edits not yet sent are kept in the browser for each repository, checkout and draft. A new selection, a
reply from the Desk and a reload keep them. They are removed once the draft is sent, dismissed or
withdrawn. Another
checkout shows neither your drafts nor your edits. At 640 pixels and below the item takes the panel's
width and its buttons wrap.

## Follow a claim to its evidence

Where the Desk read the records of a step while it answered you, its reply has a button for each
start of an attempt it was given. The button begins "Evidence:" and names the task, step and
attempt; where one attempt was started twice, each also names its start. The buttons come from
what salon recorded, not from the reply's words, so a task the reply names without having read it
has none. They show what the Desk was given, not that it used it well. They appear once the turn
has ended, and stay on what a failed or stopped turn said. A turn that said nothing has none.

Where salon warned a Desk reply that it gave you no way to act, the reply also carries a mark in
the bar, beside its evidence buttons: "No action needed", with the Desk's line behind it, where
the Desk confirmed that nothing is left to do (the mark takes focus, so the line shows by keyboard, and
by a long press on touch, as well as under the pointer), and "No action offered" where it did neither. A
warning that ended with a way to act marks nothing.

A button opens the records as they are now, in the page's reading dialog, without asking the
Desk, and also while it is busy or paused. It shows that start only:

- check results, which salon ran;
- reviewers' verdicts, another agent's judgement;
- the author's claims, which salon has not checked;
- recorded tool use.

It shows the commit each check and review began from, marks one that differs from the attempt's,
and says what is unknown or in conflict. Where the records cannot be shown, it says why: the
repository is no longer listed, another checkout now has its key, or the task's log cannot be
read, was replaced or no longer holds the start. No other start or attempt is put in its place.
Closing it returns you to the button. Where another checkout takes a repository's key, the
conversation shows none of the buttons, nor what the Desk said after it read the records.

While a landing waits, each `account of` quotation that was found also has an "Evidence" button,
on the plan and on the gate's step. It asks no agent, so it works where the repository is paused
and on a server that only reads. It changes neither what is selected nor a draft.

The dialog has a part for each attempt the account was taken from, headed by its task, step and
attempt, so a step that two tasks built shows both. Each part shows the start that the quoted
finish ended, as above, even where the attempt was started twice or a later attempt has run. For
an older quotation, for which salon recorded no origin, a part says that it was matched by its
words.

A recorded origin that no longer resolves is named with its reason, beside those that do. Where
no attempt can be told, the dialog says why: no finish holds the words, more than one does, a
task's log that they would be looked for in is missing or cannot be read, or the quotation itself
cannot be read.
