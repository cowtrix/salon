# Web monitor

## Goal

`salon serve`, run in a repository, serves a local page that shows every salon run in that
repository and follows the ones in progress: the run list, what waits on the human, the run
graph with live step state, the detail of each step attempt, the budget, the change, and the
records. It only watches. This is the first half of stage 2 of the dogfooding ladder
(`design.md` section 14): runs are watched through the UI; steering comes next.

## Not in this plan

- **Any channel back.** No gate decisions, no starting or resuming runs, no chat. Nothing yet
  stops two processes from driving the same run, so a decide button in a second process is
  unsafe until a run has a lock. The page shows the `salon decide` command to run. The next
  UI plan adds the lock and the buttons.
- The host as the engine process. `salon run` still drives a run in its own process. The
  HTTP API and hub for the CLI, and the MCP endpoint, are not built.
- Cost in money. Salon holds no prices; the page shows tokens.
- Boards, the Desk, conversation, plan documents.
- Listening beyond this machine, and sign-in.
- A published or packaged form. `salon serve` works from build output (`dotnet run`,
  `dotnet build`); `dotnet publish` does not carry the stylesheet and script.
- The `dotnet-blazor` skills plugin (`design.md` section 13). It is not installed; installing
  it is a `/plugin` command only the human can give.

## Current state

The engine runs real tasks through the Claude Code adapter
(`plans/claude_code_adapter_plan.md`, all but D4 verified). A run is watched by reading the
terminal, `events.jsonl`, or the summary afterwards. There is no web project in the solution.

## Design

### How the page gets its data

The page is a projection of the event log and of nothing else (`design.md` section 3). The
host reads the run folders under `docs/salon/runs/` of the repository it was started in:

- A **run** is a folder holding `workflow.json` and `events.jsonl`. Other folders (the
  hand-written stage 0 summaries) are not runs and are not listed.
- The host **polls** twice a second: it lists the run folders and reads whatever has been
  added to each `events.jsonl` since its last read. Polling was chosen over file-change
  notification because it has one behaviour on every platform. Its cost per run per poll
  is a directory listing, a read of the log's first line, and a read of whatever is new.
- A read takes **complete lines only**, from a byte offset, and opens the file so that the
  driver's append is never refused. A final line still being written is left for the next
  read. The driver is not changed and does not know it is watched.
- Because the page reads the folder, it shows runs driven by any process, past or present,
  and reopening the page replays from the log.
- A log with an unreadable line stops being read at that line. The run is listed with the
  problem stated, and other runs are unaffected. Unreadable means anything that is not an
  event: text that is not JSON, JSON of the wrong shape, and an event with null where its
  type allows none. Whatever goes wrong reading or projecting one run is shown on that run
  and never stops the others, and a problem that has not changed raises no change.
- A run folder deleted and made again under the same id is a new run. The host tells by a
  hash of the log's first line, which holds while a log grows and changes when it is
  replaced. Two logs with the same first line, timestamp included, are taken for one.
- Nothing is read through a directory link or a symbolic link: a run folder, log, workflow
  or record that is one is ignored, and no run is listed when the runs folder or a folder
  above it inside the repository is one. A link could point anywhere on the machine.

The host cannot tell a running driver from a dead one: a run whose driver was killed looks
in progress. The page shows the time of the last event so the human can judge.

### Projects

| Project | Kind | Holds | References |
|---|---|---|---|
| `Salon.Core` | existing | adds `RunView`, the pure projection of a workflow and its events into what the page shows | none |
| `Salon.Engine` | existing | adds `EventStore.ReadFrom` and `RunArchive`, the read-only view of a repository's runs | Core |
| `Salon.UI` | Razor class library | `IRunFeed`, every page and component, the stylesheet | Core |
| `Salon.Host` | ASP.NET Core | the document shell, `FolderRunFeed`, `HostApp` | UI, Engine |
| `Salon.Cli` | existing | adds `serve` | Host |

`Salon.UI` references `Salon.Core` only, so no component can reach a file, a process or git.
Everything it shows comes through `IRunFeed`.

Two test projects are added: `Salon.UI.Tests` renders the components with bUnit against a
feed filled by hand; `Salon.Host.Tests` drives real runs with the fake provider and asks the
real server for pages over HTTP. bUnit is the one new package, used by tests only.

### `RunView`

`RunView.Build(runId, workflow, events)` in `Salon.Core`, pure. It holds the run's identity, task,
branch, base and head commits, outcome, budget, first and last event times, and:

- **Steps**, in workflow order, each with its kind, role level, attempts, and a status. A
  workflow file that names a step twice shows it once.

  | Status | When |
  |---|---|
  | Waiting | no attempt yet, or sent back by a loop and not yet restarted |
  | Running | its latest attempt has started and not finished |
  | AwaitingDecision | a gate that is open |
  | Passed, Failed | how its latest attempt finished; a rejected gate is Failed |
  | Escalated | the step the run escalated at |

- **Attempts**, each with start and finish times, model, result text, commit, input and
  output tokens, transcript items (text and tool calls), files reported changed, check
  results with output, scope violations, and session compressions. A gate's attempts are its
  openings, each with the decision, who made it and the reason.
- **Loops**, each with its count so far and its limit.
- **Tokens by step and by model.** Their totals equal `RunState.TokensUsed` for any log
  the driver writes. Sums do not check for overflow, so an absurd count cannot fail a page.
- **The work head**: the run branch head before salon added its summary and outcome commits.
  The change shown is base to work head, so it holds the work and not salon's records.
- The escalation reason, the budget stop, and where the summary and outcome were recorded.
- `Problem`, set by the reader and not by `Build`, when the log could not be read to its end.

### `RunArchive`

Public, in `Salon.Engine`, and read-only: it creates no file, branch, worktree or commit.

- lists the run ids of a repository: folders with a valid run id as their name
- gives a run's workflow
- reads events from an offset; an offset past the end of the log answers "start again"
- gives a log's identity (above)
- gives a record's text (`summary.md`, `outcome.md`): from the run folder when it is there,
  otherwise from the run-branch commit that the log says recorded it
- gives the change between two commits as `git diff` text, cut to 200,000 characters with
  the removed amount stated; null when git cannot produce it (the commits are gone)
- passes git nothing but commit hashes, so text read from a log cannot be taken as an option

### `IRunFeed` and `FolderRunFeed`

```csharp
public interface IRunFeed
{
    string Repository { get; }
    IReadOnlyList<RunView> Runs { get; }      // newest first
    RunView? Find(string runId);
    Task<string?> ChangeAsync(string runId);
    Task<string?> RecordAsync(string runId, string fileName);
    event Action? Changed;
}
```

`IRunFeed` also names the two records, `Summary` and `Outcome`.

`FolderRunFeed` is a singleton hosted service. `Refresh()` does one poll and is what tests
call; the hosted loop calls it on a timer. `Runs` is an immutable snapshot replaced whole, so
a component rendering on one thread never sees a half-updated list. `Changed` is raised once
per poll, and only when the poll found something new. A listener that throws is logged and
the others still hear the change. A change or record that cannot be read is null to the
page, never an exception.

### Screens

- **Runs (`/`).** "Waiting on you": runs at a gate, each with the two `salon decide`
  commands; and runs that escalated or ran out of budget. Then every run: id, workflow, the
  first line of the task, state, current step, tokens used of budget, started, last event.
- **Run (`/runs/<run-id>`).** Header with task, workflow, branch, state and budget. The
  **graph**: one node per step in order, each showing id, kind, model, status and attempt
  count (as `×N`, absent before the step starts), with loops drawn as arcs back and labelled
  count of limit. Selecting a node shows its **step detail**: the attempts, each tab saying
  how the attempt ended in words, and for the chosen attempt the transcript, files, tokens,
  check output, result, violations and compressions. The step in progress is selected until
  the human selects another. Four tabs: **Step** (the step detail, and where selecting a
  node returns to), **Budget** (by step and by model), **Change** (the diff) and **Records**
  (summary and outcome).
- A gate opened again before anyone decided shows its earlier opening as "Replaced", with
  no commands.
- A task that is blank is headed by the run id. Cut text never splits a surrogate pair.
- An unknown run id is answered with the not-found message and status 200; an unknown
  address with status 404.
- A long transcript shows its latest 500 items with a control to show all.
- The address can name where to open: `?step=<id>` and `?tab=budget|change|records`.
  Selecting on the page does not change the address.
- A gate that was decided reads "Approved" or "Rejected" in place of Passed or Failed.

Render mode is Interactive Server for the whole app (`design.md` section 13), with
prerendering left on, so a plain HTTP GET returns the page's content.

### Safety

- The host listens on `127.0.0.1` only and refuses requests whose `Host` header is not
  `localhost` or `127.0.0.1`, or that names no host, which closes DNS rebinding. A request
  carrying an `Origin` header is refused unless the origin is `http://` and the request's
  own `Host` value (name and port, compared without regard to case), so only the server's
  own pages can send it requests. Default port 5140; `--port 0` takes a free one. The
  address is printed.
- No settings file and no environment variable can add or move the listener: the host
  discards configuration sources, names its one listener in code, which overrides any
  address the environment asked for (Kestrel says so in a warning), and after starting
  refuses to serve if it finds itself listening anywhere but the loopback address. The
  environment name (`ASPNETCORE_ENVIRONMENT`) is still read.
- Transcripts, check output, diffs, task text and records are text salon did not write.
  They are rendered as text. No component uses `MarkupString`.
- The host changes nothing: no writes in the repository, and git is used only to read.

Known limits:

- The two scans behind B5 are lists of forbidden names. They prove the absence of the usual
  file, process and network APIs, not of every route to one.
- Pressing Space on a graph node selects it and also scrolls the page; Enter only selects.
  The tabs are buttons with tab roles, without arrow-key movement.
- Runs that escalated or ran out of budget stay under "Waiting on you" for good; nothing
  marks one as dealt with until there is a channel back.
- A log that starts with a byte-order mark is reported unreadable. The driver writes none.
- A hard link cannot be told from the file it names, so a hard-linked record or log is read.
  Making one needs write access to the repository.
- Cut text can still end inside a sequence of combined characters (an accent, a joined emoji).

## Steps

### A. Reading runs

- [x] A1. `RunView.Build` is in `Salon.Core` and passes the no-I/O scan. Tests fix the view
      for logs of: a run stopped mid-step; a failed check sent back by a loop; a run at its
      gate; an approved run; a rejected run; an escalated run; a run stopped for budget.
      Each status in the table above appears in at least one test.
- [x] A2. For every log used in A1, the tokens by step and the tokens by model each sum to
      `RunState.Fold(log).TokensUsed`.
- [x] A3. `EventStore.ReadFrom(offset)` returns the complete lines after the offset and the
      offset to pass next. A final line without its newline is not returned, and is returned
      by a later call once complete. A test appends from one thread while another reads in
      a loop: every append succeeds and the reader ends with every event once, in order.
- [x] A4. `RunArchive` lists runs (ignoring folders that are not runs), and gives the
      workflow, the summary and outcome text for a run at its gate, approved, rejected and
      escalated, and the change text equal to `git diff <base> <work head>`. A test records
      `git status`, the branch list, the worktree list and every ref before and after using
      all of it, and they are equal.

### B. Host and feed

- [x] B1. `Salon.UI` and `Salon.Host` are in the solution and `dotnet build` gives 0
      warnings. `Salon.UI` references only `Salon.Core`. `Salon.Host` holds no page.
- [x] B2. After `Refresh`, `FolderRunFeed.Runs` lists the repository's runs newest first. An
      event appended later is in the view after the next `Refresh`. `Changed` is raised by
      a poll that found something and not by one that found nothing. A run whose log has an
      unreadable line is listed with that stated and the others are intact.
- [x] B3. A fake-provider run driven while the feed refreshes continually on another thread
      reaches its gate with no error, and the feed's final view equals `RunView.Build` of
      the finished log.
- [x] B4. `salon serve --port 0` prints the address it listens on, and a GET of `/` returns
      200 with the runs of the repository in the HTML. The stylesheet and the Blazor script
      the page names return 200 with content. The listener is bound to the loopback
      address. A request with another `Host` header is refused. Outside a git repository
      `serve` exits with the setup error code.
- [x] B5. A scan of the `Salon.UI` assembly finds no file, process or network type, as the
      Core scan does. `Salon.Host` source calls no writing file API and starts no process.

### C. Screens

- [x] C1. The runs page lists runs at a gate under "Waiting on you" with both `salon decide`
      commands for each, lists escalated and over-budget runs there too, and lists every run
      with the columns in the Design. With no runs it says how to start one.
- [x] C2. The run page shows the header and the graph: a node per step with id, kind, model,
      status and attempt count; each loop with its count and limit. Selecting a node shows
      that step's detail. `?step=` and `?tab=` in the address open the page there.
- [x] C3. Step detail shows, for a chosen attempt: transcript with text and tool calls told
      apart, files, tokens, check results with output, result, scope violations,
      compressions; and for a gate the decision, who and why.
- [x] C4. The budget tab shows used of limit and the split by step and by model.
- [x] C5. The change tab shows the diff. The records tab shows the summary and outcome text
      when they exist and says so when they do not.
- [x] C6. With a page rendered, a feed change re-renders it with the new state and no
      reload. A disposed component no longer listens to the feed.
- [x] C7. Text containing HTML (`<script>`, `<b>`) in a transcript, check output, task, diff
      and record is shown as text. No file under `src/Salon.UI` or `src/Salon.Host` uses
      `MarkupString`.
- [x] C8. An unknown run id shows a not-found message with a link back. A long transcript
      shows its latest 500 items and all of them on request.
- [x] C9. Seen in a real browser against a repository with runs in several states: the list
      page and a run page, in light and dark, with the stylesheet applied. Screenshots are
      kept in the scratch directory and named in the run summary.

### D. Records

- [x] D1. `design.md` records, dated, that the first UI reads the run folder and is
      read-only, and what that defers. `CLAUDE.md` names `salon serve`. This plan's Design
      matches the code.
