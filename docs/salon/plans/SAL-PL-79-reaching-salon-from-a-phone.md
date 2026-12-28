# Remote control: a paired phone reaches the salon server, reads what waits and decides it

Display title: Salon from your phone

A person away from the machine reads what waits on them and decides it from a phone. Off by
default: a salon that has not been told to be reachable stays as it is now.

Request (2026-12-24): "I'd like to propose to salon to investigate a few different features. I'm not
entirely sure what state any are in. ... The second is a remote control app, and the issue of how to
connect to a local salon server from a remote location."

Territory: src/Salon.Core/**, src/Salon.Engine/**, src/Salon.Host/**, src/Salon.Cli/**, src/Salon.UI/**, src/Salon.Mock/**, tests/**, docs/salon/manual/**, docs/salon/styles/layout.md, docs/salon/concepts/SAL-CN-10-gate.md

Icon: 📱

The first stretch ends with the person deciding a real gate from a phone. The second stretch makes
the page hold up on a weak connection, starts the server at logon and notifies the phone.

## What works today and what does not

The page has a layout for a narrow screen, and the server on the machine serves it to a browser on
that machine. Nothing else can reach it, nothing signs anyone in, no other program can ask it
anything, and nothing tells the person that something waits unless the page is open.

## What is there already

Read from the code at `6b43d982`. Nothing was run.

- `src/Salon.Host/HostApp.cs`: Kestrel listens on `IPAddress.Loopback` alone (`Build`), and
  `ServeAsync` stops and refuses where any address of the app is not on it. Configuration sources
  are cleared, so no file or environment variable adds a listener.
- The same file refuses a proxy's requests twice over. `AllowedHosts` is `localhost;127.0.0.1`, so a
  request under another host name is answered 400 (`HostTests`, `A_request_under_another_host_name_is_refused`).
  `RefuseOtherOrigins` answers 403 where `Origin` is not `http://` and the request's host, so an
  `https://` origin is refused too. It lets through a request with no `Origin`.
- There is no sign-in and no secret. `docs/salon/manual/server.md` says the server takes one user
  for granted. `research_notes/salon unbuilt/security-gaps.md` and `server-and-desktop.md` say that
  listening beyond localhost needs sign-in first.
- The page is Blazor with interactive server rendering (`src/Salon.Host/Components/App.razor`), on
  .NET 10. There is no HTTP API. The code sets no circuit options and has no reconnect markup, no
  service worker and no web app manifest, so the framework's defaults apply.
- Every move the page makes goes through `ITaskCommands`, `IPlanMoves`, `IPauseCommands`,
  `ISpecialistCommands`, `ISpendingCommands` or `IFolders` (`src/Salon.UI`). One of each serves the
  whole server, so no move knows who asked for it. `HostApp.AddServer` registers the first five.
  `IFolders` is registered by the program: `ServeAsync` in `src/Salon.Cli/Program.cs` adds a
  `MachineFolders` (`src/Salon.Cli/MachineFolders.cs`).
- Nothing notifies anyone. No code in `src` sends a notice, a mail or a sound. What waits shows only
  on the page: `WaitRule` (`src/Salon.Core/WaitRule.cs`) says which nodes are counted, and
  `Conversation.OpenWidgets` (`src/Salon.UI/IWorldFeed.cs`) gives the items that wait in a chat.
- At 640 pixels and below the sidebar is a drawer (`docs/salon/manual/page.md`, SAL-PL-43). The goal
  `page/any-size` of `docs/salon/roadmap.md` is still unverified.
- A task's gate is decided by `ITaskCommands.DecideAsync(repository, taskId, approve, reason)`, and a
  plan's landing by `IPlanMoves.ApproveLandingAsync(repository, plan)`. Neither names what the person
  was shown. `Driver.DecideAsync` refuses a task with no open gate, so one gate is not decided twice,
  but a task sent back and at its gate again takes an approval given to the earlier landing.
  `PlanLandings.Approve` approves whatever landing waits. `TaskView.GateRecord` and
  `PlanLandingView.Commit` already name what is shown. The server decides a task's gate through a
  `salon` process of its own (`MachineCommands`, `TaskLauncher`), and a landing in its own process
  (`src/Salon.Host/PlanMoves.cs`).
- A check of what was seen exists for a send of the Desk's draft alone. The server passes the internal
  option `--subject` with `--draft` (`SubjectOption` in `src/Salon.Cli/Program.cs`), and
  `src/Salon.Engine/Driver.cs` refuses a send back or a retry where the gate or escalation that waits
  is not the one the subject names (`DraftActs.GateSubject` in `src/Salon.Core/Desk.cs`).
  `PlanLandings.Revise` does the same for a landing's send back. An approval has no such check.
- `SentMoves` (`src/Salon.UI/SentMoves.cs`) takes no second move on a key while one waits. It,
  `WorldSession` and `QuestionDrafts` live as long as the page's session.
- Three kinds of text typed in the bar and not sent are held in that session alone: the ordinary line
  (`_own` in `src/Salon.UI/Layout/CommandBar.razor`), the words typed while the bar is held on a Desk
  (`WorldSession.HeldText`, one for each Desk, in `src/Salon.UI/WorldSession.cs`) and a question about
  a quotation (`src/Salon.UI/QuestionDrafts.cs`). `docs/salon/styles/layout.md` says of held words, and
  `docs/salon/manual/page.md` of a kept question, that they last until the page is reloaded. A draft
  of the Desk's is also kept in the browser's `localStorage` (`DraftView.razor`).
- `salon serve` (`ServeAsync` in `src/Salon.Cli/Program.cs`) holds one server for the data folder
  (`ServerLock`). No code in `src` starts the server at logon or keeps the machine awake.

## Decided

- 2026-12-24, the request, as quoted above. The person agreed to an investigation, not to a design.
- 2026-12-24, the request: "Off by default: a salon that has not been told to be reachable stays as
  it is now."
- 2026-12-24, the request: "Prefer a small first stretch that lets the person read and decide one real
  gate from a phone. Anything only the person can do, such as making an account or trying it on a
  phone, is a step of theirs."
- **Choice 144 of SAL-TK-825: how the phone reaches the machine.** 2026-12-24, cowtrix took "Private
  network: Tailscale Serve": only devices in the person's own Tailscale network reach salon, and salon
  builds a second local port for the proxy, the one outside address it accepts, and sign-in. cowtrix
  added: "Read in the documentation of Tailscale on 24 December: turning on HTTPS publishes the name
  of the machine in a public ledger, traffic between devices is encrypted from end to end, and the
  free plan is for non-commercial use only. Say all three in the manual."
- **Choice 145 of SAL-TK-825: what proves a request is the person's.** 2026-12-24, cowtrix took "Salon
  pairs each device": "At the machine, `salon reach pair` shows a one-time code; the phone enters it
  once and stays signed in until unused for 30 days. `salon reach devices` lists devices and `salon
  reach forget <device>` shuts one out at once. `salon reach on <address>` and `salon reach off` turn
  reach on and off."
- **Choice 146 of SAL-TK-825: what a signed-in phone may do.** 2026-12-24, cowtrix took "Read, decide,
  answer, talk and stop": "The phone reads everything on the page, decides gates, landings, plan
  changes and proposals, answers questions and choices, messages the Desk and other agents, and pauses
  or aborts. Refused from the phone: adding a repository or browsing folders, raising a budget,
  changing Specialists, and starting a task from the form."
- **Choice 147 of SAL-TK-825: what is used on the phone.** 2026-12-24, cowtrix took "The page as a web
  app, with notices": the person adds salon's page to the home screen and allows notices, and salon
  sends them itself by web push, encrypted through Apple's or Google's service.
- **Choice 148 of SAL-TK-825: what a notice says.** 2026-12-24, cowtrix took "Kind, repository and
  name", such as "Gate waits · salon · Remote control plan". No code, question or gate text leaves the
  page.
- **Choice 149 of SAL-TK-825: the server off and the machine asleep.** 2026-12-24, cowtrix took "Start
  at logon; sleep stays yours": "`salon serve --at-logon on` (and `off`) starts the server when you log
  on. The manual says how to stop the machine sleeping in the system's settings. A machine that is off
  or asleep cannot be reached."

## The author's choices

- A decision names what the page showed, and salon refuses it where that has moved. A decision
  merges code, a phone can show an old page, and the views already carry the name of what is shown.
  `salon decide` and `salon plan decide` typed in a terminal are unchanged.
- No HTTP API. A web app is the page salon has.
- The reach port is 5142, fixed, beside 5140 for the server and 5141 for the made-up page. Which port
  a request came to is what tells a phone from the machine's own browser. No header is trusted for that.
- The port at 5140 asks for no sign-in, as now, and also refuses a request that carries a proxy's
  forwarding headers, so that a proxy pointed at the wrong port shows nothing.
- The reach port takes the outside host name or a loopback name in `Host`, so the plan does not depend
  on which one Tailscale Serve sends.
- `salon reach on` takes effect when the server next starts, so that a salon with reach off has no
  second listener. `salon reach off` and `salon reach forget` take effect at once.
- A pairing code lasts ten minutes and dies after five wrong tries. The data folder holds no code and
  no device's secret, only their hashes.
- The two lists of choice 146 do not name every move. A phone may also send work back, retry, resume,
  mark a `human` step done, run failed checks again, archive, use the Desk's drafts, post to a board
  and approve a plan without giving a budget: each acts on work that waits or was already approved.
  A phone may also merge an approved task's branch that an earlier try left unmerged, and have a
  retry wait for another task: the first finishes a gate the phone may approve, and the second is a
  retry. A phone may not remove a repository or change a spending limit. A move on no list is refused.
- Everything typed in the bar and not sent survives a reload: the ordinary line, the words held for
  each Desk and a kept question about a quotation. A phone that sleeps may come back to a page that
  reloads, and each of the three is a half-written message. `docs/salon/styles/layout.md` and
  `docs/salon/manual/page.md` now end two of the three at a reload, so `SAL-PL-79g` changes both.
- Web push is written with .NET's own cryptography and no new package, and is checked against the
  worked example of RFC 8291.
- One notice is sent for each thing that comes to wait. Nothing is sent for what already waited when a
  phone allowed notices.
- Start at logon is built for Windows, by an entry of the logged-on user that needs no administrator.
  Another system is refused with a message. The machine read for this plan runs Windows.
- The manual describes reach. No concept is added.
- The plan starts after `SAL-PL-77h`. `SAL-PL-77` is approved, and its steps change the page, the
  `salon` command, the server, the made-up scenes, `docs/salon/manual/page.md`,
  `docs/salon/manual/commands.md` and `docs/salon/concepts/SAL-CN-10-gate.md`, which the first
  stretch changes too. One wait on the first step keeps the two plans from merging over each other,
  at the cost that no step here starts until `SAL-PL-77` has landed.
- Only the last gate waits on the trial on a phone, so the second stretch is not held while the person
  sets up Tailscale.

## Open

- Which headers Tailscale Serve adds, and whether it sends its own host name in `Host`. Nothing here
  was checked against Tailscale. No step waits to be built on the finding. The trial `SAL-PL-79f`
  finds out whether a proxy pointed at port 5140 is refused.
- What the framework does with a Blazor session when the connection drops and returns: how long until
  the page says so, whether a press made before then is lost, and whether the page reloads. The
  framework keeps a lost session for 3 minutes by its documented default; this was not tried.
  The work of `SAL-PL-79g` waits for the finding, and `SAL-PL-79g` finds it out.
- Whether Apple's and Google's push services accept what `SAL-PL-79k` sends. No test reaches a real
  service, and no step waits to be built on the finding. The trial `SAL-PL-79p` finds it out for the
  person's phone.

## Steps

- [x] [[a]] {after SAL-PL-77h; by SAL-TK-836} **Decisions name what was shown.** A decision made on the page names what the page showed: `ITaskCommands.DecideAsync` and the send back of a task's gate take the `TaskView.GateRecord`, and `IPlanMoves.ApproveLandingAsync`, `SendBackLandingAsync` and `RejectLandingAsync` take the `PlanLandingView.Commit`. For a task's gate, the server passes the name on to the `salon` process that decides, in an internal option as `--subject` is passed for a draft, and `src/Salon.Engine/Driver.cs` compares the name. `src/Salon.Engine/PlanLandings.cs` compares a landing's name where the decision is appended to the plan's log. Salon refuses the decision, records nothing and says that the work has changed, where the gate or the landing that waits is another one. `salon decide` and `salon plan decide` typed in a terminal name nothing and act as now, and declining a whole plan is not changed. The step updates three documents. `docs/salon/concepts/SAL-CN-10-gate.md` says that the page's Approve, Send back and Revert of a landing are refused where another landing waits than the one shown; a choice with no answer still refuses approving alone. `docs/salon/manual/commands.md` says, where `--subject` is described, that the server also passes what was shown for an approval, a decline or a send back of a task's gate, that the command is refused where another gate waits, and that a command typed by the person names no gate. `docs/salon/manual/page.md` says what a gate's toolbar does where the work has changed. A test is to catch the approval of a landing the person never saw, after a send back and a second arrival at the gate, for a task and for a plan.
  - Files: `src/Salon.UI/**`, `src/Salon.Cli/Program.cs`, `src/Salon.Cli/MachineCommands.cs`, `src/Salon.Cli/TaskLauncher.cs`, `src/Salon.Host/FreshCommands.cs`, `src/Salon.Host/PlanMoves.cs`, `src/Salon.Engine/Driver.cs`, `src/Salon.Engine/PlanLandings.cs`, `src/Salon.Mock/**`, `tests/Salon.UI.Tests/**`, `tests/Salon.Host.Tests/**`, `tests/Salon.Engine.Tests/**`, `docs/salon/concepts/SAL-CN-10-gate.md`, `docs/salon/manual/commands.md`, `docs/salon/manual/page.md`
  - Same file: `SAL-PL-79a` changes what a decision names, in the toolbars, the interfaces they call and the commands behind them. `SAL-PL-78c` and `SAL-PL-78d` change the tooltip of a `search` tag, and `SAL-PL-78c` how `Program.cs` passes the search key. `SAL-PL-78e` changes how a proposed task is started. `SAL-PL-78j` changes which tools a verifier is offered. `SAL-PL-78b` and `SAL-PL-78h` add test files of their own.
- [x] [[b]] {after a; by SAL-TK-852} **Reach commands and paired devices.** `salon reach on <address>`, `off`, `pair`, `devices` and `forget <device>` are added to `src/Salon.Cli/Program.cs`, over a store this step defines in `src/Salon.Engine/Reach.cs` in the data folder, safe to write from a command while the server runs. Reach is off until `salon reach on`. `on` takes an `https://` host name and refuses `http`, a path, `localhost` and an IP address, prints the `tailscale serve` command that points the address at port 5142, and says that the server must be started again. `pair` prints a one-time code and is refused while reach is off. A device unused for 30 days is signed out. The step writes a heading "Reach from away" in `docs/salon/manual/server.md`, with the setup and with three facts the person asked for: the machine's name is published in a public ledger, traffic is encrypted from end to end, and the free plan is for non-commercial use only. A test is to catch a stranger let in by a used code, an expired code, a sixth guess, a device unused for 30 days or a forgotten device.
  - Files: `src/Salon.Engine/Reach.cs`, `src/Salon.Cli/Program.cs`, `tests/Salon.Engine.Tests/ReachTests.cs`, `docs/salon/manual/server.md`, `docs/salon/manual/commands.md`
  - Same file: `SAL-PL-79b` adds the `reach` commands to `Program.cs`, where `SAL-PL-78c` passes the search key. In `server.md`, `SAL-PL-79b` writes "Reach from away", and the steps of SAL-PL-78 write "Rights" and "The Desk".
- [x] [[c]] {after b; by SAL-TK-856; large} **Reach port and sign-in.** Where reach is on as the server starts, `HostApp` also listens on port 5142 of the loopback address. Where reach is off, the server has no second listener. The reach port takes the configured host name or a loopback name in `Host`, takes no `Origin` but `https://` and the configured name, and refuses a `POST` or a WebSocket with no `Origin`. A device that is not paired gets the pairing page at `/pair`, a page of its own with the field for the code and none of the page's places, and the files the pairing page needs, and nothing else: no other page of salon's and no `/_blazor` connection. The pairing page is therefore drawn without the interactive render mode. The right code gives a cookie that is `Secure`, `HttpOnly` and `SameSite=Strict`, set as `Secure` although the request arrives as `http`, using the devices of `src/Salon.Engine/Reach.cs`. After `salon reach forget`, `salon reach off` or 30 days unused, an open page of the device gets no more updates and makes no move within 5 seconds: a check of the cookie at the first request alone is not enough. Port 5140 keeps what it does now, and also answers 403 to a request that carries `X-Forwarded-For`, `X-Forwarded-Host`, `X-Forwarded-Proto`, `Forwarded` or `Tailscale-User-Login`. The step updates three documents. `docs/salon/manual/page.md` gains `/pair` in its list of paths, and says that the pairing page is the one page without the render mode that `App.razor` sets for the whole page. `docs/salon/styles/layout.md` names the pairing page beside the Usage page. In `docs/salon/manual/server.md`, the lines "The server listens on this machine alone and refuses a request from another host or origin. It takes one user for granted" are changed: both ports listen on the loopback address alone, the lines' rules hold for port 5140, and the reach port takes a paired device's request from outside, by way of the proxy. The test to copy is `tests/Salon.Host.Tests/HostTests.cs`; the server as started is what is tested. A test is to catch an unpaired device reading a page, a forgotten device's open page still deciding, and a proxy pointed at port 5140 seeing the page.
  - Files: `src/Salon.Host/**`, `src/Salon.Cli/Program.cs`, `tests/Salon.Host.Tests/**`, `docs/salon/manual/server.md`, `docs/salon/manual/page.md`, `docs/salon/styles/layout.md`
  - Same file: `SAL-PL-79c` changes what the server listens on and signs in. In `Program.cs`, `SAL-PL-78c` passes the search key. In `server.md`, the steps of SAL-PL-78 write "Rights" and "The Desk". The tests of `SAL-PL-78e` cover a proposal's rights, in a file of their own.
- [x] [[d]] {after c, SAL-PL-81k, SAL-PL-82d; by SAL-TK-875} **What a paired phone may do.** A move asked for by a paired device is refused unless the move is on one list: deciding, sending back and declining gates, landings, plan changes, plans and proposals; answering questions and choices; messaging agents, posting to a board and using the Desk's drafts; pausing, resuming, aborting and retrying, a retry that first waits for another task (`ITaskCommands.RetryAfterAsync`) included; merging an approved task's branch that an earlier try left unmerged (`Intervention.Merge`); marking a `human` step done, running failed checks again and archiving. Refused are adding or removing a repository, browsing folders, raising a budget or a spending limit by any route (a toolbar, an answer, the command bar or a budget given with a plan's approval), changing a Specialist and starting a task from the form. The refusal is made where the move is taken (`ITaskCommands`, `IPlanMoves`, `IPauseCommands`, `ISpecialistCommands`, `ISpendingCommands`, `IFolders`), says that the move is made at the machine and records nothing, and the page offers a paired device no control that would be refused. For a Specialist, that holds in the toolbar `src/Salon.UI/Components/SpecialistToolbar.razor`, the column `src/Salon.UI/World/SpecialistColumn.razor` and the Listeners tab `src/Salon.UI/World/SpecialistListeners.razor`, where the comparison stays readable on a phone with no act offered. The program registers `IFolders` (`src/Salon.Cli/Program.cs`), so the server in `src/Salon.Host` wraps the registration the program gave, and `src/Salon.Cli` is not changed. The step adds that rule to `docs/salon/styles/layout.md`, and writes what a paired device may do and may not do under "Reach from away" in `docs/salon/manual/server.md`. A test is to catch a budget raised or a folder added from a paired page, and a move added later that a phone can make without being on the list.
  - Files: `src/Salon.UI/**`, `src/Salon.UI/Components/SpecialistToolbar.razor`, `src/Salon.UI/World/SpecialistColumn.razor`, `src/Salon.UI/World/SpecialistListeners.razor`, `src/Salon.Host/**`, `tests/Salon.UI.Tests/**`, `tests/Salon.Host.Tests/**`, `docs/salon/manual/page.md`, `docs/salon/manual/server.md`, `docs/salon/styles/layout.md`
  - Same file: `SAL-PL-79d` refuses and hides a paired device's moves. `SAL-PL-78c` and `SAL-PL-78d` change only the tooltip of a `search` tag in `ProposalView.razor`. In `server.md`, `SAL-PL-79d` writes "Reach from away", and the steps of SAL-PL-78 write "Rights" and "The Desk". The tests of `SAL-PL-78e` cover a proposal's rights, in a file of their own.
- [x] [[e]] {after d, q; gate} **A paired phone can decide a gate.** The reach commands, the reach port, sign-in and the limits of a paired device land, all off until the person turns reach on.
  - Read: `docs/salon/manual/server.md`, "Reach from away"
  - Read: account of SAL-PL-79c
  - Read: account of SAL-PL-79d
- [x] [[q]] {after d; by SAL-TK-877; small} **Changed-work refusal stays shown.** Where salon refuses a decision on a task's gate because the work has changed, the toolbar goes on showing that refusal after the page reads the gate's new opening. Today `SentMoves.SendAsync` in `src/Salon.UI/SentMoves.cs` measures a refused move from what the feed shows when the answer comes. Where the feed still shows the old opening, its next reading counts as a change and `SentMoves.On` drops the refusal, so the person can miss that nothing was decided. The refusal stays until the person makes another decision on the task or the task no longer waits at a gate. The words typed for the old opening are still not put back over the new one, and other refused moves are let go of as now. A test is to catch a refusal that is gone once the feed reads the new opening after the answer.
  - Files: `src/Salon.UI/SentMoves.cs`, `src/Salon.UI/Components/Toolbar.razor`, `tests/Salon.UI.Tests/SentMoveUiTests.cs`
- [ ] [[f]] {after e; human} **Decide a gate from your phone.** Make a Tailscale account, install Tailscale on the machine and the phone, and turn on HTTPS for the network. Run `salon install`, then `salon reach on https://<machine's name>`, start the server again and run the `tailscale serve` command that salon printed. Pair the phone with `salon reach pair`. With the phone off your home network, open a real gate that waits, read it, decide it and return: this is also the check of the goal `page/any-size`. Point `tailscale serve` at port 5140 once, see that the phone is refused, and point it back. Forget the phone, see that its open page stops, and pair it again. Note with the step the phone used and anything that failed.
- [x] [[g]] {after e; by SAL-TK-881; large} **The page after a lost connection.** A page whose connection to the server is lost says so in a notice over the whole page and takes no press until the page is current again. `docs/salon/styles/layout.md` says under "Width" that one thing lies over the page at a time, and the step changes that line so that the notice of a lost connection lies over whatever else does. What is typed in the command bar and not sent survives a reload of the page, as a draft of the Desk's does in `src/Salon.UI/World/Widgets/DraftView.razor`. Three texts survive: the ordinary line, the words held for each Desk (`WorldSession.HeldText`) and a kept question about a quotation with the quotation that is its subject (`src/Salon.UI/QuestionDrafts.cs`). A text that was sent or discarded does not come back. A held line comes back the next time the bar is held on its Desk, and a kept question is reached from "Question" in the header. The step changes the two lines that end such text at a reload: under "The command bar" in `docs/salon/styles/layout.md`, the line on words typed while held, and under "Ask about a landing" in `docs/salon/manual/page.md`, the line on how long a kept question is reached. A decision pressed and not answered is shown, after the page returns, either as made or as still to make. A test is to catch a half-written line of each of the three kinds that is gone after a reload, and a sent line that comes back. The script test copies `tests/Salon.Engine.Tests/Scripts/BarScriptTests.cs`, and the step says in its account which of these behaviours the framework already gave.
  - Files: `src/Salon.Host/Components/App.razor`, `src/Salon.UI/**`, `tests/Salon.Engine.Tests/Scripts/**`, `docs/salon/manual/page.md`, `docs/salon/styles/layout.md`
  - Same file: `SAL-PL-79g` changes the page after a lost connection and the text typed in the command bar. `SAL-PL-78c` and `SAL-PL-78d` change only the tooltip of a `search` tag in `ProposalView.razor`.
- [x] [[h]] {after e; by SAL-TK-882; small} **Server starts at logon.** `salon serve --at-logon on` makes an entry of the logged-on Windows user that starts the installed `salon serve` at logon, with no administrator and no console window left open, and `off` removes the entry. The entry starts the `salon` on the path, so a later install is what runs. A build of the source tree and a system other than Windows are refused with a message. The entry is made behind an interface this step defines in `src/Salon.Cli`, and no test writes the real registry. The manual says how to stop the machine sleeping in Windows settings, and that a machine off or asleep is not reached. A test is to catch a source build registered at logon, and `off` that leaves the server starting.
  - Files: `src/Salon.Cli/**`, `tests/Salon.Host.Tests/AtLogonTests.cs`, `docs/salon/manual/commands.md`, `docs/salon/manual/server.md`
  - Same file: `SAL-PL-79h` adds an option to `salon serve` and writes of start at logon and sleep in `server.md`. `SAL-PL-78c` passes the search key in `Program.cs`, `SAL-PL-78e` changes how a proposed task is started, and in `server.md` the steps of SAL-PL-78 write "Rights" and "The Desk".
- [x] [[j]] {after g; by SAL-TK-1042; small} **Salon installs as a phone web app.** The page names a web app manifest with icons and registers a service worker whose scope is `/`, so that a phone adds salon to the home screen and the worker can later take a push. The reach port serves the manifest, the icons and the worker to a device that is not paired, and nothing else more than `SAL-PL-79c` set. The service worker keeps no copy of any page. The step updates `docs/salon/manual/page.md`, and in `docs/salon/manual/server.md` adds the three files to what an unpaired device gets. A script test is to catch a worker that does not register for the whole page, which a person would meet as notices that never arrive.
  - Files: `src/Salon.Host/Components/App.razor`, `src/Salon.Host/HostApp.cs`, `src/Salon.UI/wwwroot/**`, `tests/Salon.Engine.Tests/Scripts/**`, `tests/Salon.Host.Tests/HostTests.cs`, `docs/salon/manual/page.md`, `docs/salon/manual/server.md`
  - Same file: `SAL-PL-79h` writes of start at logon and sleep in `docs/salon/manual/server.md`, and this step writes under "Reach from away".
- [x] [[k]] {after e; by SAL-TK-883} **Web push sender.** `src/Salon.Engine/WebPush.cs` sends a text to a browser's push subscription, encrypted as RFC 8291 says and signed as RFC 8292 says, with keys made once and kept in the data folder, and with no new package. A subscription must be an `https` address. A subscription belongs to a paired device in `src/Salon.Engine/Reach.cs`: a device forgotten or signed out has none, and one the push service reports gone is dropped. A test is to catch a message a phone would silently throw away, against the worked example of RFC 8291, and a forgotten phone that is still sent to. No test reaches a real push service.
  - Files: `src/Salon.Engine/WebPush.cs`, `src/Salon.Engine/Reach.cs`, `tests/Salon.Engine.Tests/WebPushTests.cs`
- [x] [[m]] {after j, k; by SAL-TK-1046} **Notices when something waits.** While reach is on, the server sends each paired device that allowed notices one notice for each thing that comes to wait on the person, by `WaitRule` and the open items of the chats, through `src/Salon.Engine/WebPush.cs`. A notice says the kind of thing, the repository and the task's or plan's name, and no other text of the work. Nothing is sent for what already waited when the device allowed notices, and nothing is sent again after the server starts again. A paired device has a control in the drawer that asks the phone's permission on a press and subscribes, and the step adds the control's place to `docs/salon/styles/layout.md`. Pressing a notice opens the thing that waits where `docs/salon/styles/layout.md` puts it: a question or a choice in the command bar, and a gate or a landing with its node selected and the column shown. A send that fails is logged and stops nothing. A test is to catch a question's or gate's text in a notice, the same thing notified twice, and a thing that waits with no notice.
  - Files: `src/Salon.Host/**`, `src/Salon.UI/**`, `src/Salon.Engine/Reach.cs`, `tests/Salon.Host.Tests/**`, `tests/Salon.UI.Tests/**`, `docs/salon/manual/page.md`, `docs/salon/manual/server.md`, `docs/salon/styles/layout.md`
  - Same file: `SAL-PL-79h` adds a test file of its own and writes other parts of `docs/salon/manual/server.md`.
- [x] [[r]] {after g, h, k; gate} **Start at logon and lost connections.** The server can start when the person logs on, off until `salon serve --at-logon on`, and the page says when its connection is lost and keeps text typed and not sent. The web push sender lands with them unused: nothing calls it until `SAL-PL-79m`.
  - Read: `docs/salon/manual/server.md`, "Starting at logon"
  - Read: account of SAL-PL-79g
  - Read: account of SAL-PL-79h
  - Read: account of SAL-PL-79k
- [ ] [[s]] {after r; human} **Try the start at logon.** Run `salon install`, then `salon serve --at-logon on`. Sign out of Windows and log on again. See that http://127.0.0.1:5140 opens without starting the server by hand, that no window stays open, and that no security tool warns. Run `salon serve --at-logon off` and see that the value `salon` is gone from `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`. Then run `salon serve --at-logon on` again to keep the start at logon. Note with the step anything that failed.
- [x] [[t]] {after r; by SAL-TK-1043} **Activate a Specialist from the phone.** A paired device may activate a Specialist, and confirm or decline the waiting difference of its grant. The person decided this in SAL-PR-121 (2026-12-27), "Decide on the phone: Activate, Confirm and Decline". That answer replaces choice 146 of SAL-TK-825, "Refused from the phone: … changing Specialists", for these three moves only. By the same answer the three moves may accept the rights and the spending cap of the committed definition. Every other way of raising a budget or a limit stays refused. `PairedSpecialists` in `src/Salon.Host/PairedPage.cs` passes on `ActivateAsync`, `ConfirmAsync` and `DeclineAsync` with the difference that was shown, so that a difference changed since then is refused as at the machine. `Acts.For(SpecialistActState)` in `src/Salon.UI/Acts.cs` offers a paired device the three acts in the states where the machine's page offers them. Rescan, Archive, and setting, removing, promoting and previewing listeners stay refused. Where one of those would otherwise be offered, and only there, the column says in few words that it is done at the machine. The comparison of the definition (`Compared` in `src/Salon.UI/World/SpecialistColumn.razor`), a table of three fixed columns today, can be read whole at 390 x 844 with no sideways scrolling, and each value still shows whether it is accepted here or committed now. A mock scene shows a Specialist's column as a paired device gets it. The author and the reviewer look at an inactive Specialist and at one whose difference waits, in light and dark, at 390 x 844 and 1280 x 720, and the account says what was seen and quotes the words that name what is done at the machine. In `docs/salon/manual/server.md`, "Reach from away" says what a paired device may do to a Specialist and what it may not, and that whoever holds the unlocked phone can accept a definition's rights and spending cap. `docs/salon/styles/layout.md` says what a paired device is offered on a Specialist and how the comparison is drawn on a narrow screen, and `docs/salon/manual/page.md` names the new scene. Tests are to catch one of the three moves that does not reach the server from a paired page, any other change of a Specialist that does, a difference changed since it was shown that a paired page can still accept, and a paired column that lacks Activate, or Confirm and Decline, or does not name what is done at the machine.
  - Files: `src/Salon.Host/PairedPage.cs`, `src/Salon.UI/Acts.cs`, `src/Salon.UI/World/SpecialistColumn.razor`, `src/Salon.UI/World/SpecialistListeners.razor`, `src/Salon.UI/wwwroot/salon.css`, `src/Salon.Mock/**`, `tests/Salon.Host.Tests/**`, `tests/Salon.UI.Tests/**`, `docs/salon/manual/server.md`, `docs/salon/manual/page.md`, `docs/salon/styles/layout.md`
  - Same file: `SAL-PL-79j` adds the web app's manifest, icons and service worker, and `SAL-PL-79m` adds notices and their control in the drawer. This step changes a Specialist's acts and comparison, so the changes merge by lines.
  - Same file: `SAL-PL-97b` moves a plan's change into its owner's conversation and adds a scene of a paired device with a plan change. This step changes neither a plan's change nor its refusals, and its scene is of a Specialist. The later of the two uses the means of showing a paired device that the earlier one added.
  - Same file: `SAL-PL-96a`, `SAL-PL-96b` and `SAL-PL-96d` change the plane and the Archive dialog, `SAL-PL-96e` how an agent's mark is drawn, and `SAL-PL-96f` a Specialist's icon. None changes a Specialist's acts or comparison.
  - Same file: `SAL-PL-91h` changes the feedback dialog and its scenes, and `SAL-PL-95b` the item for a matter passed to the Desk. Neither changes a Specialist's acts or comparison.
  - Same file: `SAL-PL-94g`, `SAL-PL-94h`, `SAL-PL-94k` and `SAL-PL-94m` change how records of ended tasks and done plans are read and written, not what a paired device may do.
- [x] [[u]] {after t; gate} **Specialist moves from a phone land.** A paired phone can activate a Specialist, and confirm or decline its waiting difference, with the comparison readable on the phone. Every other change of a Specialist stays at the machine. If the web app of `SAL-PL-79j` is merged into the plan's branch by then, it lands here too.
  - Read: `docs/salon/manual/server.md`, "Reach from away"
  - Read: account of SAL-PL-79t
- [ ] [[v]] {after u, f; human} **Try a Specialist's moves by phone.** Run `salon install` and start the server again. When a Specialist waits to be activated, or a difference of its grant waits, open its column on the paired phone, read the whole comparison and press Activate, Confirm or Decline. See that the column says what was done, and that it names what is done at the machine. The step fails where the comparison cannot be read whole or the move is refused although nothing changed.
- [x] [[w]] {after m; by SAL-TK-1077} **One notice for each wait that begins.** Salon records when each thing began to wait on the person, and sends one notice for each such beginning. This one rule replaces the identities that `PhoneNotices.Waiting()` works out case by case. `src/Salon.Engine/NoticeRecord.cs` keeps the things that wait now, each with the time its wait began. At each look, a thing that waits and did not wait at the last look has begun to wait: salon records that first and then sends one notice. A thing that no longer waits has its wait ended, so a later wait of the same thing is a new beginning. What waits is still what `WaitRule` and the open items of the chats say. A wait ends only where everything it rests on was read: a log, a chat, a plan or another plan that could not be read ends no wait and begins none. A number that a log or a chat already gives, as of a gate's record, an escalation, a change or a question, stays part of the thing's name, so that two waits with no look between them are still told apart. The identities made from when a turn came, when an answer was taken back, whether a proposal is held and the highest question number are removed, with any field of `PlanView` or `TaskView` that only they used. As before, nothing is sent for what waited at the first look, nothing is sent again after the server starts again, and an escalation that was passed up is told once. The rest of what `SAL-PL-79m` built stays as it is: the control in the drawer, the service worker, the sending, and the text and the link of a notice. `docs/salon/manual/server.md` states the rule under "Reach from away", with its limit: a thing with no number of its own, such as the turn of a step for the person, that stops waiting and waits again between two looks or while the server is off gives no second notice. Tests are to catch no second notice, or more than one, for each of these: a choice changed after its answer, a step for the person whose turn lapses and comes back, an answer taken back, a held proposal that is released, and a mended step that is the person's to try again. Tests are also to catch a second notice after a source could not be read and is read again, and after a restart.
  - Files: `src/Salon.Engine/NoticeRecord.cs`, `src/Salon.Host/PhoneNotices.cs`, `src/Salon.Host/DeskFeed.cs`, `src/Salon.Core/PlanView.cs`, `src/Salon.Core/TaskView.cs`, `tests/Salon.Host.Tests/PhoneNoticeTests.cs`, `docs/salon/manual/server.md`
  - Same file: `SAL-PL-96f` adds a Specialist's icon in the core, the engine, the host and `server.md`. This step changes only when a notice is sent, and in `server.md` only "Reach from away".
  - Same file: `SAL-PL-86p` and `SAL-PL-86s` are held until the person releases them. They change a Desk's fork and what a Specialist waits for, and write other parts of `server.md`. If `SAL-PL-86s` changes `WaitRule`, this step's rule follows it, since it asks `WaitRule` what waits.
- [x] [[x]] {after m, SAL-TK-1074; by SAL-TK-1079; small} **PNG icons for the home screen.** Salon names and serves three PNG icons that are already committed on the repository's branch at 3c591106e: `salon-180.png`, `salon-192.png` and `salon-512.png` in `src/Salon.UI/wwwroot/icons/`. The files are used as they are: the task does not change or make them, and adds no code that draws an icon. If one of them is not in the task's worktree, the task stops and says so. - The manifest names the 192 and the 512, names the 512 again as maskable, and keeps the SVG. - The page's head names the 180 as `apple-touch-icon`, by its lasting name. - An unpaired device is given the three as it is given the SVG, and nothing else is opened to it. - A notice in `worker.js` has the 192 as its icon, because some phones show no SVG there. - `page.md` says plainly which files keep their names with no fingerprint, and says that the PNGs are made by hand from `salon.svg` and are to be made again if it changes. `server.md` names the PNGs among what an unpaired device gets. - Tests: an icon that the manifest, the head or a notice names and the server does not give; an unpaired device refused one of them. No test of how the picture looks. - The wait on SAL-TK-1074 is for the branch alone: its merge is on the repository's branch and not on the plan's, so the plan's branch takes the repository's branch in, with the PNGs, before this step starts.
  - Files: `src/Salon.UI/wwwroot/salon.webmanifest`, `src/Salon.UI/wwwroot/worker.js`, `src/Salon.Host/Components/App.razor`, `src/Salon.Host/ReachSignIn.cs`, `tests/Salon.Host.Tests/ReachHostTests.cs`, `tests/Salon.Host.Tests/PublishedBuildTests.cs`, `docs/salon/manual/page.md`, `docs/salon/manual/server.md`
  - Same file: `SAL-PL-79w` states the notices rule in `server.md`, in other lines than the list of what an unpaired device gets.
  - Same file: `SAL-PL-86p` and `SAL-PL-86s` are held until the person releases them, and change a Desk's fork and what a Specialist waits for.
- [x] [[n]] {after w, x, r; gate} **Phone web app and notices.** Salon can be added to the phone's home screen, and a paired phone is notified once each time something begins to wait. The gate can be decided at the machine or from a paired phone.
  - Read: account of SAL-PL-79j
  - Read: account of SAL-PL-79m
  - Read: account of SAL-PL-79w
  - Read: account of SAL-PL-79x
- [ ] [[p]] {after n, f; human} **Try the notices on your phone.** Run `salon install` and start the server again. On the phone, add salon to the home screen and allow notices. With the phone locked, see a notice arrive when something waits, and press the notice to open the thing. Turn the phone's network off and on while the page is open, and see that the page says so and recovers.
