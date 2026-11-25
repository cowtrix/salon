---
run: 20261125-1600-installed-build
date: 2026-11-25
stage: 0 (process by hand)
task: An installed build of salon, one driver per run, and runs started and decided from the page
plan: docs/salon/plans/installed_build_plan.md
shape: one author, a cold read of the plan, six rounds of fresh-context verifiers on two other models in private copies of the tree, fixes after each
stopped: every step but C7 verified; C7, a real run from the page on an installed build, is the human's
---

# Installed build, run lock, runs from the page

## What was built

- **`salon install [<commit>]`.** Exports the commit, publishes it into a staging folder,
  checks that the new build names itself, validates a workflow and serves the page with its
  files, and only then puts it in `versions/<first 12 of the hash>/` and makes it current.
  `salon version` says which build is running; a build of the source tree is `dev`.
- **A launcher**, `salon` on the path, that starts the version in use.
- **A run stays on the build that started it.** `run.json` records the version; `decide` and
  `resume` from another installed build hand over to it, or refuse and name it.
- **One driver per run.** `run`, `resume` and `decide` hold `run.lock` in the run folder and
  write who they are to `run.owner`. A second process is refused with the holder named.
- **A killed driver takes its children with it** on Windows.
- **The page says whether a run in progress has a driver**, and warns when it has none.
- **Runs from the page.** A form starts a run; a gate has Approve and Reject, and Reject asks
  first. The page's host starts salon again as a process of its own, which goes on when the
  host ends and writes to `driver.out` in the run folder. `salon start` does the same from a
  terminal.
- **`provider` and `providerOptions` in `salon.json`**, for a run started without naming one.
- Along the way: `salon run --run-id`; a published build can serve the page at all.

## Checks, as observed

| Command | Result |
|---|---|
| `dotnet build` | 0 warnings, 0 errors |
| `dotnet test` | Core 206, UI 57, MCP 14, adapter 56, engine 205, host 120: 658 of 658 |
| `dotnet test --filter "Speed!=slow"` | run by verifiers; leaves out the tests that publish |

No real install was made: every test and every verifier used a data folder of its own, and
the real one does not exist. No real provider was used.

## Verification rounds

| Round | Model | Scope | Verdict | Defects |
|---|---|---|---|---|
| Cold read | Opus | the plan, before building | buildable with changes | 10 |
| 1 | Sonnet | A1 | verified | 1 older fault, 4 small |
| 2 | Opus | A2, A3 | A3 verified, A2 partial | 10 |
| 3 | Sonnet | A2 fixes, A4, A5, B0 to B3 | A5 and B verified; A2, A4 partial | 7 |
| 4 | Opus | A2, A4 | both verified | 5 small |
| 5 | Opus | C1 to C6 | C1, C2, C3, C6 verified; C4, C5 partial | 6 |
| 6 | Sonnet | C4, C5 and the round 5 fixes | both verified | 3 small |

Defects worth remembering:

- **The plan's safety section was written for a page that works by HTTP requests.** The page
  works over one connection, so antiforgery tokens played no part and three steps could not
  have been tested as written. Found by the cold read.
- **A run inherited its starter's output pipe.** On Windows a process given pipes of its own
  still inherits the starter's standard handles, so a reader of the starter's output waited
  for the whole run. The cold read predicted it; a test then caught it.
- **A stopped server held its own executable for a moment**, so a staging folder outlived a
  failed install, and a move after it was sometimes refused. First reported as a guess about
  a scanner; a new test showed the real cause.
- **A killed install left a server running** and folders nothing cleared.
- **Options in `salon.json` could replace salon's own arguments**, the task among them.
- **Three claims about install had no test that failed when the code was wrong.** The
  verifier showed it by breaking the code. The same happened for the lock's ordering and
  for a second press of a button.
- **Two projects named their output `salon`**, and one overwrote the other's runtime settings
  in the test folder. Four older tests failed until they were renamed.

## Decisions taken while building

- The launcher is a small .NET executable (human, 2026-11-25).
- Salon assumes a machine with one user; nothing is built against another program on the
  machine (human, 2026-11-25). Written into `design.md` section 11.
- The provider of a run from the page comes from `salon.json` (human, 2026-11-25).
- Only Reject asks first (human, 2026-11-25).
- By the author, and recorded in the plan: the server starts its own build, not the current
  one; the run chooses its id; the code that starts processes lives in `Salon.Cli`, since a
  test forbids it in `Salon.Host`; `providerOptions` was added so that tests, and a provider
  at another path, can be configured.

## Not done

- **C7**: a real run on salon's own repository, started and approved from the page, on an
  installed build. It is the human's and spends real tokens.
- The revised plan was not read cold a second time.
- No test presses a button in a real server. A verifier did it by hand with a headless
  browser: Start, the server killed, the run finishing, Approve.
- A settings file beside the executable still reaches the web server's list of addresses.
  The server listens on this machine only. Older than this work; cause not found.
- Nothing here has been run on Linux or macOS.
- The known limits in the plan.

## Friction

- **The cold read paid again.** Ten findings, and section C would have been built on a
  mechanism the app does not have.
- **"Partial" mostly meant a missing test, and the verifiers who broke the code found it.**
  Reading a test and judging it sound missed what a mutation showed in a minute. Later
  briefs asked for mutations by name, and that was the most useful change to them.
- **The author's tests passed first time and were still wrong in kind.** Sixteen install and
  launcher tests green on the first run; three of the claims behind them untested.
- **A guess was reported as a cause.** The "access denied" failure was put down to a virus
  scanner. The author said it was a guess; the real cause came from a test written for
  another reason.
- **Races surfaced only under a full run.** Four failures appeared in the whole suite and
  not in the project alone: two in the product, two in tests reading files a live process
  was writing. Running the affected project several times in a row became the habit.
- **Briefs that put the highest-value checks first and set a time limit** got a report every
  time. No verifier died in this unit of work.
- **Inline scripts failed three more times**, twice on quoting and once on character
  encoding, each time leaving a patch half applied with the build skipped and stale tests
  run. Scripts written to a file first did not fail. The author still reached for the
  inline form for small edits.
- **A source test shaped the design.** "The host starts no process" was a test, not a
  comment, so the launcher went into the CLI project without a discussion.
- **Junctures worked as one question per message.** Four rulings, each a line from the
  human, and work went on between them.
- **The plan was changed as work landed**, and three departures from it were made by the
  author and written down afterwards rather than asked first. They were small; the line
  between a departure to report and one to ask about was the author's own judgment.
