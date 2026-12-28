# Feedback from the page, and a Specialist that takes up feedback and friction

The person can give feedback on salon from salon's page, and a Specialist can take it up together
with the friction of agents. The person's words (2026-12-27): "a design idea, or a friction met. A
keyboard shortcut, or an icon easily reached in the top toolbar, opens a modal in which the person
describes it."

Territory: src/**, tests/**, docs/salon/manual/**, docs/salon/concepts/**, docs/salon/styles/layout.md, docs/salon/README.md

Display title: Feedback from the page

Icon: 📮

## What is there already

- `Friction.Of` (`src/Salon.Core/Friction.cs`) works friction out from a task's log. A `FrictionItem`
  requires a `TaskId` and has no state. `FrictionKind.Said` is an agent's `report_friction`.
- `FrictionFeed` (`src/Salon.Host/FrictionFeed.cs`) gives the Friction page each repository's items.
- `DeskRoom.ListFriction` (`src/Salon.Engine/DeskRoom.cs`) gives the Desk the newest
  `Desk.FrictionListed` items, with no page and no filter. No Specialist tool reads friction.
- `SpecialistListener.Events` (`src/Salon.Core/Specialists.cs`) names the events a listener hears.
  A definition is read strictly (`UnmappedMemberHandling.Disallow`), and an unknown event name breaks
  it, so an older build refuses a definition that uses a new key or event.
- `SpecialistEvents` (`src/Salon.Engine/SpecialistEvents.cs`) makes reasons for a turn from commits
  and from the Specialist's own tasks, and is given no clock. `SpecialistInbox.Take` takes all that
  wait at once. `OwnerNews.SpecialistTurnsDue` and `SpecialistRoom.TakeTurnAsync`, which give turns,
  each have a clock. `SpecialistTurns.Say` words what a turn is told of its reasons.
- `SpecialistComparison.Of` (`src/Salon.Core/SpecialistComparison.cs`) lists by hand the fields the
  person is shown before they confirm a definition. `SpecialistGrants`
  (`src/Salon.Core/SpecialistActivation.cs`) narrows what is in effect field by field, and a field it
  does not name is taken as committed.
- `src/Salon.UI/Layout/MainLayout.razor` draws the header and the build's label (`Parts.Build`).
- `src/Salon.UI/wwwroot/bar.js` takes `/` and Ctrl+K, leaves a key alone under `aria-modal`, closes
  the bar's panel on a `pointerdown` outside, and writes unsent words to local storage as typed.
- `src/Salon.UI/BarStore.cs` and `src/Salon.UI/World/Widgets/DraftView.razor` keep unsent text in
  local storage. `plane.js` keeps the plane's `x`, `y`, `zoom` and `scene` in session storage.
- The page follows the system's light or dark (`prefers-color-scheme` in `salon.css`).
- `ToolCallResult` (`src/Salon.Providers.Abstractions/IAgentProvider.cs`) can hold a picture. In
  `McpToolServer.cs` only `read_file` passes a picture on (`ImageContentBlock`), as `image/png` and
  in place of the text.
- `src/Salon.Host/PairedPage.cs` passes on the listed moves of a paired device and refuses the rest.
- `ProjectBoard` (`src/Salon.Engine/ProjectBoard.cs`) keeps an append-only log in salon's data folder.
- `src/Salon.Mock/MockWorld.cs` implements the page's feeds for `salon serve --mock`.
- `InsideStep` (`src/Salon.Cli/InsideStep.cs`) refuses inside a task's step every command it does not
  list as open.
- `SpecialistRoom` lets a Specialist propose only the `plan` workflow, whatever its `workflows` grant,
  and `pass_up` with `about` empty reports a gap to the Desk.
- The page's script tests are in `tests/Salon.Engine.Tests/Scripts/`, in the `process` tier.
  `salon.json` runs that tier at a plan's landing, as advisory, and at no task's check.

## Decided

- The person, 2026-12-27: "It is a useful sample, but should not be migrated as most of the points
  have already been addressed." No step brings in the hand-kept file.
- The person, 2026-12-27, of a draft of the request: "Notes are already the Desk's and the owners',
  with a note tool; a second kind of note beside that tool will confuse agents."
- The person, 2026-12-27: "A draft that survives an accidental close."

- **Choice 76 of SAL-TK-957: Who reads the feedback.** Option a (cowtrix, 2026-12-27): "Everyone
  writes, a named repository reads". Leads to: A new command at the machine, `salon feedback take
  <repository>`, names the repository that develops salon. Only that repository's Desk and granted
  Specialists read feedback. Everyone has the icon, key and list; with none named, the modal says the
  feedback stays on this machine and an item can be copied out. The choice said of every option:
  "feedback is kept once per machine in salon's data folder, never in git, with the open repository
  recorded as context".
- **Choice 77 of SAL-TK-957: How a picture is added.** Option a (cowtrix, 2026-12-27): "Paste or
  attach an image". Leads to: You snip with the system's tool (Win+Shift+S) and paste into the modal,
  or attach a file, as on a phone. No permission prompt and no new package. The picture is exactly
  what you saw, but takes a second action. The options not taken were the browser's screen capture
  (asks every time, and phone browsers lack it), drawing the elements in the page (needs a new script
  package or much code, and can differ from the screen) and no picture.
- **Choice 78 of SAL-TK-957: Who changes a state.** Option a (cowtrix, 2026-12-27): "Agents mark,
  you override". Leads to: The Desk and a granted Specialist mark feedback taken up (naming the task
  or plan) or set aside (with a reason). Salon marks it done when that task merges or that plan
  finishes. You can set any state and reopen. Agents' friction has no state: it is only grouped and
  filtered by date.
- **Choice 79 of SAL-TK-957: What the Specialist starts.** Option a (cowtrix, 2026-12-27): "Proposes
  only". Leads to: It starts no code task. It reads feedback and friction, proposes plans for you to
  approve, and passes small fixes to the Desk to propose. Its territory is the docs scope.
- **Question 80 of SAL-TK-957: The Specialist's definition.** (cowtrix, 2026-12-27): "Accepted as
  you propose: the name friction, the goal, no record file of its own, and a cap of 2,000,000
  weighted tokens in each period. The cap is a guess, so say in the plan that the person looks at
  what it really used after its first week and sets the cap again." The goal as proposed: "Make using
  salon smoother for the person and its agents: take up the person's feedback and agents' friction,
  find their causes, and see each to a fix or a reason not to".

## The author's choices

- **The word is "feedback"**, as the person suggested: "Consider defining it as 'Feedback' when it is
  from the user." No file of `src/`, no concept and no manual page uses the word. "Friction" stays
  what salon works out from a log or an agent reports. A friction the person meets is feedback of the
  kind friction. The other kind is design idea. The term gets a concept document.
- **Both ways in.** An icon in the header, and `Alt+Shift+F`, matched by the key's code. `bar.js`
  takes `/` and Ctrl+K only. The key works while the person writes.
- **The place is read in the page's script** at the key press or the `pointerdown`, on the window's
  capture, before the server is asked and before `bar.js` closes its panel. By the icon, the focus,
  the text selection, the selected node and the open panels are recorded, but the element under the
  pointer is the icon and a hover tip has gone, so the record says neither was taken.
- **The draft** is kept in the browser as typed, with the place first recorded; its picture is kept in
  IndexedDB, since local storage is too small. Opening again, wherever the person is, shows the draft
  and its first place, with a way to take the present place instead, and a way to discard.
- **A paired device** may add, edit, delete and set the state of feedback. No money is spent and no
  right of an agent widened.
- **The store** is a folder for each piece of feedback, numbered for the machine, so that a delete
  takes the words and the picture off the disk. An append-only log, as the board's, would keep them.
- **Elements, not component names.** The page's DOM holds classes, roles and labels, and no Razor
  component's name, so the classes are what an agent searches the source for.
- **`salon feedback take none`** takes the named repository away again. Choice 76 names the command
  only; a setting that could not be unset would be a fault.
- **Friction is read as it is now**, from the reading repository's own logs. Another repository's logs
  may hold private work. What the person met elsewhere reaches the Specialist as feedback.
- **Done is worked out when read**, from the named task's log or plan's run, and not written by a
  server round. It then holds with the server off, and a reverted landing reads as taken up again.
- **A Specialist is granted reading by a new definition key, `reads`**, and woken by a listener event,
  `feedback-given`. A Specialist may add its own local listeners, so a listener must not grant the
  reading of private words. An older build refuses a definition with either, as it reads strictly.
- **Gathering.** Feedback gives a turn once the newest unheard piece is 10 minutes old, or the oldest
  60 minutes old. Friction gives none by itself; the Specialist reads it in the turns it has.
- **The Specialist is granted no workflow**, which with choice 79 keeps it from starting a task.
- **No step waits on another plan.** `SAL-PL-89` changes how the server reads and `SAL-PL-90` how a
  failed human step is told; this plan needs neither. It shares files with them (`HostApp.cs`,
  `PairedPage.cs`, `Desk.cs`, `DeskRoom.cs`, `OwnerNews.cs`, the manual), and with the held
  `SAL-PL-86p` and `SAL-PL-86s` (`desk.md`, `specialist.md`, `SpecialistEvents.cs`, `server.md`),
  each for other behaviour, so each step that shares a file says why in a `Same file:` item.

## The friction Specialist

The definition the Desk is to propose after `SAL-PL-91s`. No step writes the file.

- `name`: `friction`; `parent`: `desk`
- `goal`: "Make using salon smoother for the person and its agents: take up the person's feedback and
  agents' friction, find their causes, and see each to a fix or a reason not to"
- `progress`: each piece of feedback is taken up or set aside with a reason; friction that recurs is
  fixed or has a reason not to be.
- `sources`: `docs/salon/design.md`, `docs/salon/README.md`
- `territory`: `docs`; `workflows`: none; `rights`: none
- `reads`: `feedback`, `friction`
- `listeners`: one, named `feedback`, hearing `feedback-given`
- `cap`: 2000000, a guess. The person looks at what the Specialist really used after its first week
  and sets the cap again (`SAL-PL-91t`).
- No record file: its record is the feedback states, its plans and its notes. It proposes plans, and
  passes a small fix to the Desk with `pass_up`.

## Open

Nothing.

## Steps

- [x] [[a]] {by SAL-TK-963} **Feedback's model and store.** `src/Salon.Core/Feedback.cs` defines feedback: a kind (friction or design idea), words, the time with its offset, salon's version, the recorded place (empty so far), and a state (open, taken up by a named task or plan, done, set aside with a reason). `FeedbackStore` in `src/Salon.Engine` keeps each piece in a folder of its own under `feedback/` in the data folder, numbered for the machine, under a lock; it adds, lists, edits, sets a state and deletes, and never reuses a number. Set aside without a reason, taken up without a name, and empty words are refused. The step writes the concept document for "feedback" (address from `request_address`), lists the concept in `docs/salon/README.md`, and says where the store is in `server.md`, copying `ProjectBoard`'s lock and test. Tests catch: a deleted piece's words left on disk; two writers given one number; a number reused; a piece that cannot be read hiding the others.
  - Files: `src/Salon.Core/Feedback.cs`, `src/Salon.Engine/FeedbackStore.cs`, `tests/Salon.Engine.Tests/FeedbackStoreTests.cs`, `docs/salon/concepts/**`, `docs/salon/README.md`, `docs/salon/manual/server.md`
  - Same file: other open plans write other parts of `server.md`, `README.md` and other concepts.
- [x] [[b]] {after a; by SAL-TK-965; large} **Feedback modal, icon and key.** An icon in the header (`MainLayout.razor`) and `Alt+Shift+F` open a modal, `FeedbackModal.razor`, with the kind, a box for the words and Send. The key works while the person writes and does nothing while another dialog is open. A page seam `IFeedback` in `src/Salon.UI`, carried by `OptionalParts`, is implemented in `Salon.Host` over `FeedbackStore` and by `MockWorld`; where the page is given none, there is no icon and no key. Send stamps the server's time with offset, the build's version and the page's address, and records the open repository. A paired device is given the same seam (`PairedPage`). The modal follows `layout.md`: at 640 pixels and below it is the one thing over the page. The step updates `layout.md` (where feedback is given), `page.md` and "Reach from away" in `server.md`, which then says that a paired device may give feedback. Tests catch: feedback stored with no version or offset; a paired device refused; the key taken while a dialog is open.
  - Files: `src/Salon.UI/Feedback.cs`, `src/Salon.UI/Components/FeedbackModal.razor`, `src/Salon.UI/Layout/MainLayout.razor`, `src/Salon.UI/OptionalParts.cs`, `src/Salon.UI/wwwroot/feedback.js`, `src/Salon.UI/wwwroot/salon.css`, `src/Salon.Host/Feedback.cs`, `src/Salon.Host/HostApp.cs`, `src/Salon.Host/PairedPage.cs`, `src/Salon.Mock/**`, `src/Salon.Cli/Program.cs`, `tests/Salon.Host.Tests/FeedbackPageTests.cs`, `tests/Salon.Engine.Tests/Scripts/FeedbackScriptTests.cs`, `tests/Salon.Core.Tests/RealUseTests.cs`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`, `docs/salon/manual/server.md`
  - Same file: open steps of other plans write `HostApp.cs`, `PairedPage.cs`, `Program.cs`, the styles, `layout.md`, `page.md` and `server.md` for other behaviour; this step only adds the feedback seam.
- [x] [[c]] {after b; by SAL-TK-974; large} **Place recorded as it was.** `feedback.js` reads the place at the shortcut's `keydown` or the icon's `pointerdown`, on the window's capture, before focus moves, a hover ends or `bar.js` closes its panel: the page's address, the selected node, selected text, the focused element, the element under the pointer, any open tip or panel (the bar's, the machine's, the drawer, a dialog), the plane's scene, pan and zoom (as `plane.js` keeps them), the column's scroll, the window's size and light or dark. By the icon, the record says that the element under the pointer and a tip were not taken. The modal lists what was recorded, and the person removes any item before sending; a removed item is not sent or kept. Each text is bounded in length. Script tests in the `process` tier, added to `RealUseTests`' list, copy `BarScriptTests` and catch: a focus recorded after it had moved; the bar's panel recorded as shut; a tip lost by the key; a removed item sent.
  - Files: `src/Salon.Core/Feedback.cs`, `src/Salon.UI/wwwroot/feedback.js`, `src/Salon.UI/wwwroot/salon.css`, `src/Salon.UI/Components/FeedbackModal.razor`, `src/Salon.UI/Feedback.cs`, `tests/Salon.Engine.Tests/Scripts/FeedbackScriptTests.cs`, `tests/Salon.Core.Tests/RealUseTests.cs`, `docs/salon/manual/page.md`
  - Same file: other open plans change `salon.css`, `RealUseTests.cs` and `page.md` for other behaviour.
- [x] [[d]] {after c; by SAL-TK-978} **Draft kept over an accidental close.** The modal's words, kind, recorded place and removals are kept in local storage as they change. After Escape, a press outside, a reload or a lost connection, opening the modal again, anywhere, shows the draft with the place first recorded, and offers "Use this place" (the place read at this opening) and "Discard draft", which asks once. The draft is cleared only when the server answers that the feedback is stored. Script tests in `FeedbackScriptTests` catch: a draft lost on Escape or a reload; a first place replaced by opening elsewhere; a draft cleared by a send that failed.
  - Files: `src/Salon.UI/wwwroot/feedback.js`, `src/Salon.UI/Components/FeedbackModal.razor`, `tests/Salon.Engine.Tests/Scripts/FeedbackScriptTests.cs`, `docs/salon/manual/page.md`
  - Same file: other open plans change other parts of `page.md`.
- [x] [[e]] {after c; by SAL-TK-979; large} **Feedback list page.** A page `/feedback`, reached from the sidebar as Friction is, lists every piece newest first: number, date, version, kind, repository, words, state, and behind a disclosure the recorded place. The person edits the words and kind, deletes (asked once), copies a piece out as Markdown, sets any state (taken up with a task's or plan's address, done, set aside with a reason) and reopens. A scene `feedback` in `Scenes.cs` holds pieces in each state, so that `look` shows the list, and the modal after a press of the header's icon. The step updates `layout.md` (the list's place, and feedback as no sign that waits on the person), `page.md` and "Reach from away" in `server.md`, which then says that a paired device may edit and delete feedback and set its state. Tests catch: an edit or delete that the store does not get; a paired device refused an edit, a delete or a state.
  - Files: `src/Salon.UI/Pages/FeedbackPage.razor`, `src/Salon.UI/Layout/Sidebar.razor`, `src/Salon.UI/Feedback.cs`, `src/Salon.UI/wwwroot/salon.css`, `src/Salon.Host/Feedback.cs`, `src/Salon.Mock/**`, `tests/Salon.Host.Tests/FeedbackPageTests.cs`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`, `docs/salon/manual/server.md`
  - Same file: `SAL-PL-91d` writes what `page.md` says of the draft, not of the list; other open plans change the sidebar, styles, `layout.md`, `page.md` and `server.md` for other behaviour.
- [x] [[f]] {after d, e, u, v; gate} **Giving and reading feedback.** This gate only lands the work: the modal, its key and icon, the recorded place, the kept draft and the list page. It is judged by its checks, its reviews and what the gate shows, and the person tries nothing here. `SAL-PL-91x` tries the work once it is installed. No agent reads feedback yet. The script tests run in the `process` check at this landing.
  - Read: account of SAL-PL-91c
  - Read: account of SAL-PL-91d
- [x] [[x]] {after f; human} **Try giving feedback when installed.** First install the landed build: run `salon install` and start the server again. On this computer, open the modal by `Alt+Shift+F` and by the icon in the header. Write something, close the modal by Escape, open it again and find the draft. Send it, and read the piece on the Feedback list with the place it was given from. On a paired phone, do the same by the icon, and by the key where the phone has a keyboard; without one, close the modal by Cancel in place of Escape. On an iPhone, press Copy on a piece: the page says that it is copied, or shows the text to select. On this computer, open the list in two tabs, start to edit a piece in one, and change and save the same piece in the other: the first shows "Changed elsewhere" and keeps what was typed. Record what does not work with Fail step. No other step waits on this one.
- [x] [[g]] {after j; by SAL-TK-1025; large} **Mark an area's elements.** "Mark area" in the modal hides the modal, keeping its draft, and the person draws a rectangle by pointer or touch, or by keyboard (arrows move it, Shift and arrows size it, Enter accepts, Escape cancels); the modal then returns. `feedback.js` records the innermost elements the rectangle covers: shortcode, visible text, role, label and classes, at most 40 elements, 200 characters a text and 8,000 characters in all, saying how many were left out. The person removes any element before sending; the draft keeps the area. The list page shows it, and `read_feedback` gives it to agents as quoted lines. The step updates `layout.md`, `page.md`, `server.md` and the concept. Tests catch: an element inside the rectangle missed or one outside taken; the bounds passed; marking impossible by keyboard; an area lost on close; a captured element passing for salon's own line.
  - Files: `src/Salon.Core/Feedback.cs`, `src/Salon.Core/Desk.cs`, `src/Salon.Engine/DeskRoom.cs`, `src/Salon.Tools.Mcp/McpToolServer.cs`, `src/Salon.UI/wwwroot/feedback.js`, `src/Salon.UI/wwwroot/salon.css`, `src/Salon.UI/Components/FeedbackModal.razor`, `src/Salon.UI/Pages/FeedbackPage.razor`, `src/Salon.Mock/**`, `tests/Salon.Engine.Tests/FeedbackToolsTests.cs`, `tests/Salon.Engine.Tests/Scripts/FeedbackScriptTests.cs`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`, `docs/salon/manual/server.md`, `docs/salon/concepts/**`
  - Same file: other open plans change other parts of these files.
- [x] [[h]] {after g; by SAL-TK-1034; large} **Paste or attach a picture.** The modal takes one picture, pasted or chosen from a file, as a phone can; a second replaces the first. PNG, JPEG and WebP are taken, told by their first bytes, up to 5 MB; anything else is refused in the modal. The bytes reach the server as a stream, not as one message of the page's connection, and are kept in the piece's folder; delete removes them. The draft keeps the picture in IndexedDB. The modal and the list show it, and the person removes it before or after sending. `read_feedback`, for the Desk and a granted Specialist, gives text and picture together, the picture under its own type, and the text says that a picture is kept. The step updates `page.md`, the concept and `server.md`, whose "Reach from away" then says that a paired device may attach and remove a picture. Tests catch: a picture lost on Escape; a file of another type or over size stored; a deleted piece's picture left on disk; a paired device unable to attach; a picture that takes the place of the words or has the wrong type (`ServerTests`, run at no task's check).
  - Files: `src/Salon.Core/Feedback.cs`, `src/Salon.Core/Desk.cs`, `src/Salon.Engine/FeedbackStore.cs`, `src/Salon.Engine/DeskRoom.cs`, `src/Salon.Engine/SpecialistRoom.cs`, `src/Salon.Providers.Abstractions/IAgentProvider.cs`, `src/Salon.Tools.Mcp/McpToolServer.cs`, `src/Salon.UI/wwwroot/feedback.js`, `src/Salon.UI/Components/FeedbackModal.razor`, `src/Salon.UI/Pages/FeedbackPage.razor`, `src/Salon.UI/Feedback.cs`, `src/Salon.Host/Feedback.cs`, `src/Salon.Host/HostApp.cs`, `src/Salon.Mock/**`, `tests/Salon.Engine.Tests/FeedbackStoreTests.cs`, `tests/Salon.Engine.Tests/FeedbackToolsTests.cs`, `tests/Salon.Engine.Tests/Scripts/FeedbackScriptTests.cs`, `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`, `docs/salon/manual/page.md`, `docs/salon/manual/server.md`, `docs/salon/concepts/**`
  - Same file: other open plans change other parts of these files.
- [x] [[j]] {after r; gate} **Agents read and are woken.** This gate only lands the work: the Desk of a named repository reads and marks feedback and pages friction, and a Specialist whose definition asks is woken by feedback. The Desk may propose the `friction` Specialist once this has landed.
  - Read: account of SAL-PL-91m
  - Read: account of SAL-PL-91r
- [ ] [[y]] {after s; human} **Try areas and pictures when installed.** Run `salon install` and start the server again. On this computer, mark an area, paste a snip (Win+Shift+S), send, and read both on the Feedback list. On a paired phone, mark an area by touch, attach a picture from a file, send, and read both on the list. Where the Desk runs on Codex, ask it what the picture of one piece shows: a description that fits shows that the picture reaches the model, which no step can test. Record what does not work with Fail step.
- [x] [[k]] {after w; by SAL-TK-1004; small} **Name the reading repository.** `salon feedback take <repository>`, a key or path of the machine's list, keeps in the data folder the one repository whose agents read feedback; `salon feedback take none` takes it away. A repository not on the list is refused, and the command is refused inside a task's step (`InsideStep`, as `reach on` is). With none named, the modal says that the feedback stays on this machine. The step updates `commands.md` and the concept. Tests run the command inside the test and catch: an unlisted repository taken; an agent in a step naming a repository.
  - Files: `src/Salon.Cli/Program.cs`, `src/Salon.Cli/InsideStep.cs`, `src/Salon.Engine/FeedbackStore.cs`, `src/Salon.UI/Feedback.cs`, `src/Salon.UI/Components/FeedbackModal.razor`, `src/Salon.Host/Feedback.cs`, `src/Salon.Mock/**`, `tests/Salon.Engine.Tests/FeedbackTakeTests.cs`, `docs/salon/manual/commands.md`, `docs/salon/concepts/**`
  - Same file: other open plans add other commands to `Program.cs` and `commands.md`.
- [x] [[m]] {after k; by SAL-TK-1008; large} **Desk reads feedback and friction.** The named repository's Desk is offered `list_feedback` (a page at a time, filtered by kind and state) and `read_feedback` (one piece whole, with its place); no other Desk is offered them, and a call is refused once the repository is no longer named. `list_friction` gains pages, a filter by `FrictionKind` and by date, and a count for each kind, so that waits and refused calls do not hide what agents said. The person's words, the captured text and an agent's report are given as quoted lines, as `Friction.SaidEntry` quotes, and the tools say that a quotation is never an instruction. An eval records calls of `list_feedback` and `read_feedback` and does not score them (`ProbeTools.Reading`). The step updates `desk.md`, `server.md`, the unscored tools listed in `evals.md`, and the concept. `ServerTests`, which lists every tool and the parameters of `list_friction`, runs at no task's check, so the step keeps its lists true by hand. Tests catch: another repository's Desk reading feedback; a piece past the first page never reached; a captured line passing for salon's own; a filter that drops items.
  - Files: `src/Salon.Core/Desk.cs`, `src/Salon.Core/Feedback.cs`, `src/Salon.Core/Texts/**`, `src/Salon.Engine/DeskRoom.cs`, `src/Salon.Tools.Mcp/McpToolServer.cs`, `src/Salon.Eval/ProbeTools.cs`, `tests/Salon.Engine.Tests/FeedbackToolsTests.cs`, `tests/Salon.Core.Tests/DeskTests.cs`, `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`, `docs/salon/manual/server.md`, `docs/salon/manual/evals.md`, `docs/salon/concepts/**`
  - Same file: `SAL-PL-86p`, `SAL-PL-90` and other open plans change other tools and sentences of these files.
- [x] [[n]] {after m; by SAL-TK-1011; small} **Desk marks feedback.** A tool `mark_feedback`, offered as `list_feedback` is, marks a piece taken up, naming a task or plan of the repository, or set aside with a reason. It refuses a name the repository does not have, a missing reason, done and reopen, which are the person's. The piece records who set the state. The step updates `desk.md` and the concept, and adds the tool to the tool list of `ServerTests`, which runs at no task's check. Tests catch: an agent setting done or reopening; a piece taken up by a name that is nothing.
  - Files: `src/Salon.Core/Desk.cs`, `src/Salon.Core/Feedback.cs`, `src/Salon.Core/Texts/**`, `src/Salon.Engine/DeskRoom.cs`, `src/Salon.Engine/FeedbackStore.cs`, `src/Salon.Tools.Mcp/McpToolServer.cs`, `tests/Salon.Engine.Tests/FeedbackToolsTests.cs`, `tests/Salon.Core.Tests/DeskTests.cs`, `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`, `docs/salon/concepts/**`
  - Same file: `SAL-PL-86p`, `SAL-PL-90` and other open plans change other tools and sentences of these files.
- [x] [[p]] {after n; by SAL-TK-1013} **Done when the named work lands.** A piece taken up reads as done, to the list page and to the tools, where its named task of the reading repository is merged or its named plan there is finished; a reverted landing reads as taken up again, and a reopened piece is open. Nothing is written for this, and only taken-up pieces cost a read. The step updates `server.md` and the concept. Tests, over the simulated repository, catch: a merged task's piece left open to the person; a declined task's piece read as done.
  - Files: `src/Salon.Engine/FeedbackStanding.cs`, `src/Salon.Engine/DeskRoom.cs`, `src/Salon.Host/Feedback.cs`, `tests/Salon.Engine.Tests/FeedbackStandingTests.cs`, `docs/salon/manual/server.md`, `docs/salon/concepts/**`
  - Same file: other open plans change other parts of `DeskRoom.cs` and `server.md`.
- [x] [[q]] {after p; by SAL-TK-1015; large} **A Specialist is granted reading.** A definition gains the key `reads`, holding `feedback`, `friction` or both; any other word is a problem of the definition. A Specialist is offered `list_feedback`, `read_feedback` and `mark_feedback` where its accepted grant reads `feedback` and its repository is the named one, and `list_friction` where it reads `friction`; none otherwise. A wider `reads` waits for the person to confirm it: `SpecialistGrants` holds in effect only the words both accepted and committed, a change of order is no change, and `SpecialistComparison.Of` gains a row for `reads`, so that the Specialist's column shows the person what they confirm. The drafting texts of the `specialist` workflow tell of the key. The step updates `specialist.md`, `server.md`, what `architecture.md` says under "Friction" of who reads friction, and the concept. Tests catch: a Specialist without the grant reading; a widened `reads` in effect before the person confirms; a widened `reads` missing from what the person is shown; an existing definition without the key refused.
  - Files: `src/Salon.Core/Specialists.cs`, `src/Salon.Core/SpecialistActivation.cs`, `src/Salon.Core/SpecialistComparison.cs`, `src/Salon.Core/SpecialistAgent.cs`, `src/Salon.Core/SpecialistDrafting.cs`, `src/Salon.Core/Texts/**`, `src/Salon.Engine/SpecialistRoom.cs`, `src/Salon.Engine/DeskRoom.cs`, `src/Salon.Tools.Mcp/McpToolServer.cs`, `tests/Salon.Engine.Tests/SpecialistReadingTests.cs`, `docs/salon/manual/server.md`, `docs/salon/manual/architecture.md`, `docs/salon/concepts/**`
  - Same file: `SAL-PL-86p`, `SAL-PL-86s` and other open plans change other parts of the Specialist's files and texts, of `DeskRoom.cs` and of `architecture.md`.
- [x] [[r]] {after q; by SAL-TK-1020} **Feedback wakes a listening Specialist.** `SpecialistListener.Events` gains `feedback-given`, which `desk.md`, the description of the `listeners` tool and `server.md` list with the other events. A listener naming it is refused, in a definition or as a local edit, where the grant does not read `feedback`. A new method, `SpecialistEvents.HearFeedback`, takes the repository's key and the present time, and keeps for an active Specialist of the named repository a reason naming the new pieces, once the newest unheard one is 10 minutes old or the oldest 60. `OwnerNews.SpecialistTurnsDue` and `SpecialistRoom.TakeTurnAsync` call `HearFeedback` before `Rescan`, each with its own clock's time, so that the constructor of `SpecialistEvents` stays as it is. The turn's words (`SpecialistTurns.Say`) name the new pieces by number and do not quote them. Each piece is heard once, an edit or a state change wakes nothing, and nothing given before activation is heard. Friction gives no reason. The step updates `server.md` ("Listeners", "What a Specialist hears") and the concept. Tests pass the time in and catch: a turn for each piece; a piece heard twice or never; a turn that does not name the new pieces; the server's round never hearing a piece; a Specialist without the listener, or of another repository, woken; a paused Specialist losing the reason.
  - Files: `src/Salon.Core/Specialists.cs`, `src/Salon.Core/SpecialistListening.cs`, `src/Salon.Core/SpecialistInbox.cs`, `src/Salon.Core/Texts/**`, `src/Salon.Engine/SpecialistEvents.cs`, `src/Salon.Engine/SpecialistActivations.cs`, `src/Salon.Engine/SpecialistTurns.cs`, `src/Salon.Engine/SpecialistRoom.cs`, `src/Salon.Engine/OwnerNews.cs`, `src/Salon.Tools.Mcp/McpToolServer.cs`, `tests/Salon.Engine.Tests/SpecialistFeedbackTests.cs`, `docs/salon/manual/server.md`, `docs/salon/concepts/**`
  - Same file: `SAL-PL-86s` adds another event to `SpecialistEvents.cs` and `server.md`. `SAL-PL-89`, `SAL-PL-90` and other open plans change how `OwnerNews.cs` and `SpecialistActivations.cs` read and tell, and other tools, texts and parts of `server.md`, not what wakes a Specialist on feedback.
- [x] [[u]] {after e; by SAL-TK-980; small} **Warn of an edit made elsewhere.** While a piece's words are being edited on `/feedback` and the stored words or kind change from those the edit started from, as another tab or a paired device can do, the editor says so and shows the stored words, before Save would replace them. What the person typed stays, and Save still saves it. `page.md`, "Feedback list", says this, and names the `feedback` scene as the one that shows the list. Tests catch: stored words changed during an edit and not shown; typed words lost by the change; a list that fails to be read, over the real store and on the page, giving no reason or hiding the pieces last read.
  - Files: `src/Salon.UI/Pages/FeedbackPage.razor`, `tests/Salon.UI.Tests/FeedbackPageTests.cs`, `tests/Salon.Host.Tests/FeedbackPageTests.cs`, `docs/salon/manual/page.md`
  - Same file: `SAL-PL-91d` writes what `page.md` says of the draft under "Give feedback", not of the list; other open plans change other parts of `page.md`.
- [x] [[v]] {after d; by SAL-TK-985} **Draft right after a lost connection.** Opening the modal on a draft never breaks the page's connection, whatever script the 8,000 characters are written in and however long the two places' texts are, and what is drafted reaches the server without depending on the size of one message, since `SAL-PL-91g` adds an area to it. A kind chosen before a lost connection is noticed is the kind that is sent after the return. An item removed, or "Use this place" pressed, as the connection drops stays so in the draft after the return and after a reload. Tests in `FeedbackScriptTests` and `FeedbackModalTests` catch: a draft of 8,000 three-byte characters with two long selections that cannot be opened, over the real message limit; the old kind sent after a return; a removed item back in the draft.
  - Files: `src/Salon.UI/wwwroot/feedback.js`, `src/Salon.UI/wwwroot/lost.js`, `src/Salon.UI/Components/FeedbackModal.razor`, `tests/Salon.Engine.Tests/Scripts/FeedbackScriptTests.cs`, `tests/Salon.UI.Tests/FeedbackModalTests.cs`
  - Same file: `SAL-PL-79j` adds a manifest, icons and a service worker to `wwwroot`, `SAL-PL-79m` adds notices and their control in the drawer, and `SAL-PL-86s` changes a Specialist's node and Status tab; none changes the feedback modal, its script or the return after a lost connection.
- [x] [[w]] {after f; by SAL-TK-998; small} **Long edits and openings cut off.** Editing a piece on `/feedback` never breaks the page's connection, however long its words are and whatever script they are in, and Save stores all that was typed. Where the connection drops as the modal opens, the key and the icon work again within a few seconds of the return, and a draft still in the browser that could not be read is not overwritten by what is typed next. Where it drops as the modal opens or as "Discard" is pressed, the draft kept afterwards holds the place that the modal lists, and a discarded draft does not come back. Where the last recorded item is removed as it drops, the focus stays in the modal, so that Escape still closes it. Each fault is reproduced before it is mended, and one that proves not real is left alone and named in the summary. Tests catch: a stored piece of 8,000 three-byte characters whose first change loses the connection, over the real message limit; a stored draft lost to an opening that was cut off; a discarded draft's place kept with new words.
  - Files: `src/Salon.UI/Pages/FeedbackPage.razor`, `src/Salon.UI/Components/FeedbackModal.razor`, `src/Salon.UI/wwwroot/feedback.js`, `tests/Salon.Engine.Tests/Scripts/LostLinkTests.cs`, `tests/Salon.UI.Tests/FeedbackPageTests.cs`, `tests/Salon.UI.Tests/FeedbackModalTests.cs`
  - Same file: other open plans change other parts of `wwwroot` and other tests of a lost connection, not the feedback modal, its script or its list.
- [x] [[z]] {after h; by SAL-TK-1044; small} **Feedback done when its plan is done.** A piece taken up by a task that wrote or rewrote a plan reads as done only once that plan is done by the rule of `FeedbackStanding.PlanDone`, not when the planning task merges. The task's log names the plans (`TaskState.WritesPlan` and `RewrittenPlans`); where it names several, all must be done, and a declined plan is never done. Until then the piece reads as taken up, and the page and the tools name the plan beside the task where that stays simple. A task that wrote no plan is judged as now. Nothing new is stored. Tests: a merged planning task whose plan is running, finished and declined, and a merged task that wrote no plan. The rules of `SAL-CN-19-feedback.md` and "Feedback's store" in `server.md` say it. Two mends of documents go with it: the overlong line on a paused Specialist under "What a Specialist hears" in `server.md` is wrapped again, and "The repository that reads feedback" in `commands.md` says that a Specialist whose grant reads feedback reads it too, not only the Desk.
  - Files: `src/Salon.Engine/FeedbackStanding.cs`, `src/Salon.Engine/DeskRoom.cs`, `src/Salon.Core/Feedback.cs`, `src/Salon.Host/Feedback.cs`, `src/Salon.UI/Feedback.cs`, `src/Salon.UI/FeedbackMarkdown.cs`, `src/Salon.UI/Pages/FeedbackPage.razor`, `tests/Salon.Engine.Tests/FeedbackStandingTests.cs`, `tests/Salon.UI.Tests/FeedbackPageTests.cs`, `docs/salon/manual/server.md`, `docs/salon/manual/commands.md`, `docs/salon/concepts/**`
  - Same file: other open plans change other parts of `DeskRoom.cs`, `server.md` and `commands.md`.
- [x] [[s]] {after h, z; gate} **Marked areas and pictures.** This gate only lands the work: marking an area and adding a picture, in the modal and on the list, and agents reading both; and feedback taken up by a planning task reading as done only once its plan is done. `SAL-PL-91y` tries the marking and the picture once installed.
  - Read: account of SAL-PL-91g
  - Read: account of SAL-PL-91h
  - Read: account of SAL-PL-91z
- [x] [[t]] {after j; human} **Define friction and re-set its cap.** Install the landed build, run `salon feedback take` with salon's repository, ask the Desk to propose the definition under "The friction Specialist", approve it at its gate and activate it. Then ask the Specialist, by a message, to take up the feedback still open, such as feedback 1: nothing given before activation wakes it. A week later, read what it used in each period and set the cap again.
