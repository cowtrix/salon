---
run: 20261125-1900-machine-service
date: 2026-11-25
stage: 0 (process by hand)
task: One salon server for the machine, showing every listed repository
plan: docs/salon/plans/machine_service_plan.md
shape: one author, a cold read of the plan, fresh-context verifiers on two other models in private copies of the tree, fixes after each
stopped: every step but E1 verified; E1, a real run from the page of the new server on an installed build, is the human's
---

# One server for the machine

## Why

The human installed salon, ran `salon serve` in their home folder, and was told to run it
inside a git repository. Their ruling: salon is an orchestrator for a computer, not for a
project, and only one instance runs on a machine. `design.md` section 11 already said the
service keeps a list of repositories; the installed build plan had put that off.

## What was built

- **A list of repositories** in the data folder, `repositories.json`, changed with
  `salon repos add [<path>]` and `salon repos remove <key or path>`, or on the page. A
  repository is listed only when the human adds it.
- **`salon serve` starts in any folder** and shows the runs of every listed repository,
  grouped by repository. A run's page is `/r/<key>/runs/<id>`.
- **One server per machine.** It holds `serve.lock` in the data folder; a second is refused
  and told the address of the first.
- **The start form chooses the repository**; Approve and Reject go to the run's own
  repository. A run is still its own process in its own repository.
- **A repository whose folder has gone** stays listed and is shown as missing, and is
  looked for again every ten seconds without holding up the others.
- **A list that cannot be read** stops a starting server; a running one keeps the last
  list and says so on every page.
- **A build of the source tree refuses the machine's data folder**, so the machine's
  server is always an installed build.
- **`salon install`'s own check** runs its server under a data folder of its own, so an
  install goes through while the machine's server is running.
- **A build leaves no process behind.** Node reuse and the shared compiler are off for the
  repository.
- The path hint printed by `salon install` now also gives the line for the terminal it
  was run in.

## Checks, as observed

| Command | Result |
|---|---|
| `dotnet build` | 0 warnings, 0 errors |
| `dotnet test --filter "Speed!=slow"` | Core 206, UI 81, MCP 14, adapter 56, engine 237, host 146: 740 of 740 |
| `dotnet test tests/Salon.Host.Tests --filter "Speed=slow"` | 25 of 25 |
| processes left after the slow tests | none |

No real provider was used. The human's installed server was not started, stopped or
written to by the author or by any test.

## Verification rounds

| Round | Model | Scope | Verdict | Defects |
|---|---|---|---|---|
| Cold read | Opus | the plan, before building | buildable with changes | 29 |
| 1 | Sonnet | A1 to A5 | A2 partial, the rest verified | 9 |
| 2 | Opus | A2 again, B, C, D | 20 steps verified; B6, B7, C2, C8, D3 partial | 9 |
| 3 | Sonnet | the five partial steps and the round 2 fixes | B6, B7, C2, D3 verified; C8 partial | 6 small |
| 4 | Haiku | C8, by reading the page sources | verified | 0 |

B7 was reworded before it was ticked. It had also said the whole suite passes while a real
server runs; that was seen once for the tests that are not slow and never for the slow
ones, and is now a known limit in the plan rather than part of the step.

Defects worth remembering:

- **`salon install` would have failed whenever the machine's server was running**, since its
  check starts a server. Found by the cold read, before any code.
- **Tests that start a server would have used the real data folder**, and each other's
  lock. Found by the cold read.
- **A repository whose `.git` is a file was accepted and then shown as missing for ever.**
  The author's cheap presence check looked for a folder. Found by the verifier trying one.
- **The case rule for paths on Windows had a test that passed without it**, because git
  had already put the path in one case before the rule was reached.
- **Failing server tests left servers running**, which held up the verifier's test runs.
- **Deleting a dead server's address file had no test.**

## Decisions

- A repository is listed only when the human adds it (human, 2026-11-25: "Yes, we should
  explicitly add." The author read that as explicit only and said so).
- A source-tree server refuses the machine's data folder (human, 2026-11-25).
- By the author, recorded in the plan: a run view names its repository; a folder counts as
  present while it holds a `.git`; the page takes whole paths only; removing a repository
  does not ask first; `HostApp.Main` stays as a stub because the project must have one.

## Not done

- **E1**: a real run started and approved from the page of the new server on an installed
  build. It needs the work committed, `salon install`, and the server started again.
- The revised plan was not read cold a second time.
- No test stops a server cleanly, and none presses the new buttons in a real server.
- Nothing here has been run on Linux or macOS.
- The known limits in the plan.

## Friction

- **The gap was a deferral nobody chose out loud.** The design said "a list of
  repositories"; the previous plan listed it under "Not in this plan" and the human met
  the consequence as a bug on first use. A plan's "not in this plan" list deserves the
  human's eye when it leaves out something the design calls the product's shape.
- **Idle build processes took the machine down to 2 GB free**, and the harness killed a
  background test run. Seventeen MSBuild nodes from a long session of builds. The human
  called it a faux pas. Fixed in the repository rather than by remembering to clean up,
  and then a second source turned up only because the process count was checked after
  the slow tests too.
- **A background test run is not safe on this machine.** The suite was run in the
  foreground after that, in two parts to stay under the command time limit.
- **The human's server was found stopped during the second verification round, and the
  author reported it as unexplained.** The human had stopped it themselves. Saying so
  plainly, with what had and had not been touched, cost one line and was right to do.
- **The cold read paid most again**: 29 findings, two of which would have been failures on
  the human's machine.
- **Mutations by name stayed the most useful line in a brief.** Two of the author's tests
  passed with the code they were meant to guard broken.
- **The author's own cheap check caused the worst defect.** Looking for a `.git` folder
  instead of asking git was chosen to save a process every half second, and nobody tried
  a repository of another shape until the verifier did.
- **An ambiguous answer was acted on with the reading stated.** "Yes, we should explicitly
  add" could have meant the recommendation or the narrower option. The narrower one was
  built, since the other can be added on top, and the human was told which.
- **Inline scripts were used once more for two small files** and worked, and one of them
  lost comments that had to be restored. Scripts in files did not go wrong, except one
  that halved a run of backslashes inside a C# string.
- **The author was prompted many times to say what was happening.** Long stretches of
  building went by without a word to the human.
