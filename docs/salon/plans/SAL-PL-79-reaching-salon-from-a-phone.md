# Remote control: a paired phone reaches the salon server, reads what waits and decides it

Display title: Salon from your phone

A person away from the machine reads what waits on them and decides it from a phone. Off by
default: a salon that has not been told to be reachable stays as it is now.

Request (2026-12-24): "I'd like to propose to salon to investigate a few different features. I'm not
entirely sure what state any are in. ... The second is a remote control app, and the issue of how to
connect to a local salon server from a remote location."

Territory: src/Salon.Core/**, src/Salon.Engine/**, src/Salon.Host/**, src/Salon.Cli/**, src/Salon.UI/**, src/Salon.Mock/**, tests/**, docs/salon/manual/**

Icon: 📱

This is a draft. Choices 144 to 149 of SAL-TK-825 are not yet answered. The steps that turn reach on,
sign a device in, limit what it may do, notify it and start the server are written once they are.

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
- Nothing notifies anyone. No code in `src` sends a notice, a mail or a sound. What waits shows only
  on the page: the counts of `src/Salon.UI/Layout/Sidebar.razor` and the open items of the bar.
- At 640 pixels and below the sidebar is a drawer (`docs/salon/manual/page.md`, SAL-PL-43). The goal
  `page/any-size` of `docs/salon/roadmap.md` is still unverified.
- A task's gate is decided by `ITaskCommands.DecideAsync(repository, taskId, approve, reason)`, and a
  plan's landing by `IPlanMoves.ApproveLandingAsync(repository, plan)`. Neither names what the person
  was shown. `Driver.DecideAsync` refuses a task with no open gate, so one gate is not decided twice,
  but a task sent back and at its gate again takes an approval given to the earlier landing.
  `PlanLandings.Approve` approves whatever landing waits. `TaskView.GateRecord` and
  `PlanLandingView.Commit` already name what is shown.
- `SentMoves` (`src/Salon.UI/SentMoves.cs`) takes no second move on a key while one waits. It,
  `WorldSession` and `QuestionDrafts` live as long as the page's session. A line typed in the bar and
  not sent is held only there (`src/Salon.UI/Layout/CommandBar.razor`); a draft of the Desk's is also
  kept in the browser's `localStorage` (`DraftView.razor`).
- No code in `src` starts the server at logon or keeps the machine awake.

## Decided

- 2026-12-24, the request, as quoted above. The person agreed to an investigation, not to a design.
- 2026-12-24, the request: "Off by default: a salon that has not been told to be reachable stays as
  it is now."

## The author's choices

- A decision names what the page showed, and salon refuses it where that has moved. A decision
  merges code, a phone can show an old page, and the views already carry the name of what is shown.
  `salon decide` and `salon plan approve` in a terminal are unchanged.
- No HTTP API and no second interface is assumed by the steps below: they change the page salon has.

## Open

- What a phone's browser does to a Blazor session when it sleeps or changes network: how long until
  the page says it has lost the server, whether a press made before then is lost, and whether the
  page reloads on waking. The framework keeps a lost session for 3 minutes by its documented default;
  this was not tried. `SAL-PL-79b` finds this out.
- Whether Tailscale Serve passes its own host name in `Host` to the server, and what
  `Tailscale-User-Login` holds. The request says the first was read in others' reports only. The
  steps that accept the outside address wait on the finding.

## Steps

- [ ] [[a]] **Decisions name what was shown.** `ITaskCommands.DecideAsync` and the send back of a task's gate take the `TaskView.GateRecord` the page showed, and `IPlanMoves.ApproveLandingAsync`, `SendBackLandingAsync` and `RejectLandingAsync` take the `PlanLandingView.Commit` the page showed. Salon refuses the decision, records nothing and says that the work has changed, where the gate or the landing that waits is another one. A test is to catch the approval of a landing the person never saw, after a send back and a second arrival at the gate, for a task and for a plan.
  - Files: `src/Salon.UI/**`, `src/Salon.Cli/**`, `src/Salon.Host/**`, `src/Salon.Engine/**`, `src/Salon.Mock/**`, `tests/**`, `docs/salon/manual/page.md`
- [ ] [[b]] {after a} **The page after a lost connection.** A page whose connection to the server is lost says so and takes no press until the page is current again. A line typed in the command bar and not sent survives a reload of the page, as a draft of the Desk's does in `src/Salon.UI/World/Widgets/DraftView.razor`. A decision pressed and not answered is shown, after the page returns, either as made or as still to make. The script test copies `tests/Salon.Engine.Tests/Scripts/BarScriptTests.cs`, and the step says in its account which of these the framework already did.
  - Files: `src/Salon.Host/Components/App.razor`, `src/Salon.UI/**`, `tests/Salon.Engine.Tests/Scripts/**`, `docs/salon/manual/page.md`
- [ ] [[c]] {after a, b; gate} **Decisions safe on a weak connection.** The person approves a gate on the page after its connection dropped and returned.
  - Read: account of SAL-PL-79b
