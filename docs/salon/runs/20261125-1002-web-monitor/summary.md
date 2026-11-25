---
run: 20261125-1002-web-monitor
date: 2026-11-25
stage: 0 (process by hand)
task: Build the Blazor monitoring side, before D4 of the adapter plan
plan: docs/salon/plans/done/web_monitor_plan.md
shape: one author, fresh-context verifiers on two other models working in private copies of the tree, fixes, re-verification
stopped: 19 of 19 steps verified; the fixes of the last round were not themselves re-verified
---

# Web monitor

## What was built

- **`salon serve [--port <n>]`.** Serves a local, read-only page of every run in the
  repository it is started in, at `http://127.0.0.1:5140` by default, and follows runs in
  progress.
- **`RunView`** in `Salon.Core`: the pure projection of a workflow and its events into what
  the page shows.
- **`EventStore.ReadFrom` and `RunArchive`** in `Salon.Engine`: reading a log while it grows,
  and a read-only view of a repository's runs, records and changes.
- **`Salon.UI`**, a Razor class library referencing `Salon.Core` only: the runs page with
  "Waiting on you", the run page with graph, step detail, budget, change and records.
- **`Salon.Host`**: `FolderRunFeed`, which polls the run folders twice a second, and
  `HostApp`, the server the CLI starts in its own process.
- **Tests**: two new projects, `Salon.UI.Tests` (bUnit) and `Salon.Host.Tests` (the real
  server over HTTP, real runs with the fake provider).

Nothing drives a run from the page. A gate shows the `salon decide` command.

## Checks, as observed

| Command | Result |
|---|---|
| `dotnet build` | 0 warnings, 0 errors |
| `dotnet test` | Core 139, UI 39, adapter 52, engine 165, host 44: 439 of 439 |
| In a browser | Headless Edge against a demo repository with eight runs in six states, light and dark |

Screenshots, in the session scratch directory and so not kept with the repository:
`C:\Users\seand\AppData\Local\Temp\claude\873d34c928ab4565\fd0184fa-343f-4474-812d-76e87ea824d7\scratchpad\shots\`
(`list-light`, `list-dark`, `run-gate-light`, `run-running-light`, `run-escalated-light`,
`run-budget-light`, `run-records-light`, `run-check-dark`, `run-implement-dark`,
`run-change-dark`).

## Verification rounds

Each verifier started with no context, worked in its own copy of the tree, and could build,
test and probe there but not touch the repository.

| Round | Model | Scope | Verdict | Defects found |
|---|---|---|---|---|
| 1a | Opus | A1 to B5: reading, feed, server | B2 partial, rest verified | 10 |
| 1b | Sonnet | C1 to C9, D1: screens, records | C2 and C9 partial, rest verified | 8 |
| 2 | Opus | the 16 fixes; B2, C2, C9 | 13 fixed, 3 partly or not; B2 partial; C2, C9 verified | 6 |
| 3 | Sonnet | the round 2 fixes; B2 | all fixed; B2 verified | 4 small |

Defects worth remembering:

- **Configuration could make the server listen on every interface.** First through a
  `Kestrel` endpoint in the environment, and after that was closed, through
  `ASPNETCORE_PREFERHOSTINGURLS` or an `appsettings.json` beside the executable. The
  first fix was reported as not fixed by round 2. The listener is now named in code, and
  the host refuses to serve if it finds itself bound elsewhere.
- **One bad log line stopped every run from updating, and stopped `serve` from starting.**
  JSON that was not an event raised an exception the reader did not expect. A later
  variant, null in a member the type calls non-null, blanked the run and re-notified every
  page twice a second.
- **A damaged log changed its own error message on every poll**, so it was reported as a
  change for ever. Found by the author's own test before verification.
- **The origin check compared the host name only**, so a page from any other local port
  passed.
- **A run folder that was a junction was read**, and its `summary.md` shown, from wherever
  it pointed.
- **A gate opened twice showed its dead opening as open**, with the commands to decide it.
- **Status shown by colour alone** on the attempt tabs.

## Decisions taken while building

- The first UI reads the run folder and does not drive runs (`design.md` section 11).
- **Read-only.** No decide button: two processes could drive one run, and nothing locks a
  run yet. This is the one decision here that the human may want otherwise.
- The change shown is base to the end of the work, without salon's own record commits.
- bUnit was added, for tests only.

## Not done

- The four small fixes after round 3 (unchecked token sums, a guard around a vanished run
  folder, links detected by link target so that cloud-synced folders are not mistaken for
  them, two darker status colours) are covered by the suite but were not sent to a
  verifier.
- Live update through a real browser connection was observed by the round 2 verifier
  (a page changed with no reload four seconds after a run appeared) and is not an
  automated test.
- The known limits listed in the plan: the two architecture scans are lists of forbidden
  names; Space on a graph node also scrolls; escalated runs stay under "Waiting on you";
  hard links are read; `dotnet publish` does not carry the page's assets.
- D4 of the adapter plan still waits for the human.

## Friction

- **Private copies fixed the slow part of the last run.** That summary said the author
  cannot edit while a verifier builds the same tree. Copying the working tree to a scratch
  folder per verifier let two run at once, on different scopes, while fixes went into the
  repository. Salon's per-step worktrees will give the same thing.
- **A second verifier model was worth it.** Sonnet took the screens and found what Opus's
  brief did not ask for: colour-only status, the dead gate opening, the empty heading.
  Opus found the failure-isolation and listener defects. Neither list contains the other.
- **"Fixed" was wrong once, and only a verifier said so.** The listener fix passed its new
  test and was still open by another route. The round 2 brief asked the verifier to revert
  each fix and see whether a test noticed; three fixes had no test that did.
- **Briefs that list what to attack get better attacks.** Naming concrete probes (host
  header forms, hostile log shapes, graph shapes) produced reproductions, not opinions.
  The cost is that the verifier leans on the list; round 1b's best findings were outside it.
- **The plan's Design text drifted five times** and was corrected after each round. Asking
  every verifier for "statements the code does not bear out" is what caught it, down to a
  cost claim that was no longer true.
- **Verification was most of the elapsed time**: about ten to fifteen minutes a round, four
  rounds, against roughly fifteen minutes to write the first working version.
- **The screens were judged from screenshots.** Headless Edge cannot click, so the page was
  given `?step=` and `?tab=` to open on a view. That turned out to be a feature worth
  having, and it made the HTTP tests able to reach every view.
- **Shell quoting again.** One inline patch script failed to parse and one helper killed
  its own shell because its command line matched its own filter. Scripts written to a file
  first never failed.
- **A running `salon serve` locks the build output.** Every rebuild needed the demo server
  stopped first. `CLAUDE.md` now says so; a real fix is for the server not to run from the
  build output.
