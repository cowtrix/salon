---
task: 20270101-1332-reviewed
address: SAL-TK-1264
workflow: reviewed
steps: SAL-PL-119b
stopped: reviewed
started: 2027-01-01T02:32:31Z
ended: 2027-01-01T02:50:44Z
branch: sal/tk-1264
base: fd03e673677b9f69e8fa92f13dfb6d774b3224a3
tokens: 457084
by-model: claude-opus-5-6=109136, claude-sonnet-5-6=238812
budget: 0
---

# Task 20270101-1332-reviewed

## Task

> Where to begin, and why:
> - `src/Salon.Engine/PlanLandings.cs`, `Land`. It has no data folder today, so it has to be given one by both of its callers: `Approve` in the same file, which has `dataFolder` and calls `Land` outside any round (from the page through `PlanMoves`, and from the command through `PlanCheck`), and `PlanScheduler.TryLand`, which has `DataFolder`.
> - `src/Salon.Engine/PlanScheduler.cs`. `Ready` calls `Read(log, state, tip, ...)` for each plan: that call is the reading. The taking in is the two calls of `PlanBranches.TakeIn` inside `Read`, one for a conflict that is over and one in its local function `TakeIn`.
> - `src/Salon.Host/PlanRunner.cs`, `RunOnceAsync`: one round, over every listed repository.
> - `src/Salon.Engine/CheckTimes.cs`, the pattern for the new class: a record beside the work, made from the data folder alone, whose failures reach nobody. `QueueFiles.Read` and `QueueFiles.Replace` are the read and the whole-file write to use.
> - `docs/salon/manual/server.md`, heading "How the feed reads", bullet "A plan round's reads": the text on the file belongs near it.
>
> Settled:
> - Time is the injected `TimeProvider`: `GetUtcNow` for when it began, `GetTimestamp` and `GetElapsedTime` for how long. No `Stopwatch`. Exactly 30 seconds gives no line.
> - No data folder, no line.
> - A landing is timed over the whole of `Land`: the wait for the plan log's lock and what follows the merge (summaries, posts, sweeps) count. It gets its line also where it ends with nothing merged or throws, and the exception goes on as before. The same holds for a taking in, a reading and a round that throw.
> - The time up to the tick ends when the plan's document has been written with the gate ticked and committed, before the merge or the squash. Where a landing made no tick (refused earlier, or a squash cut off before and now finished), the line says there was none and does not guess a split.
> - Each kind is timed whole, and a line says which kind it is. A slow landing inside a reading inside a round therefore rightly gives three lines.
> - A round's parts are what `RunOnceAsync` does for a repository, each under a short fixed name that a reader can find in the code. Starting the ready steps is one part, and so is running the held checks. The line names the single longest part and the repository it ran in, and no plan, since a part covers many. Checks begun by `CheckAsync` outlive the round and are not in its time.
> - All lines name a repository in the same way: the main checkout's folder (`IRepository.MainRootFolder`, `ListedRepository.Path`).
> - The server and a `salon` command can write at the same moment. Adding a line and trimming happen under a lock file of this file's own, not the queue's lock that `QueueFiles.Hold` takes, so that it never holds up a check. Wait for that lock a second or so at most, then give the line up.
> - Write only after the timed work is over and the plan log's lock is free.
> - An existing line that cannot be read as JSON does not stop new ones from being added.
>
> Not wanted: any change to what a landing, a taking in or a round does or in which order, a display on the page or in a command, or timing of anything else. Step SAL-PL-119a changes what `Land` asks about tasks and squashes, and may be worked on at the same time: leave `Unauthorised` and `Squashed` as you find them, and keep its behaviour if it has merged first.
>
> Tests:
> - Clock: `tests/Salon.Engine.Tests/HandTime.cs` (set `From`), which moves its timestamp as well as its date. The `Clock` in `PlanSchedulerTests` overrides only the date, so elapsed time does not move with it.
> - To make work slow, move the clock on during a call to the repository: `RecordingSourceControl.Before` in `DriverSourceControlSeamTests.cs`, or a source over `Stand.Over` like `MovedOnceRead` in `tests/Salon.Host.Tests/RunnerCountsTests.cs`. Choose the call so that the time falls before the tick in one test and after it in another.
> - Landings: copy the fixture of `PlanSquashLandingTests.cs` (`Start`, `Show`, `Approve`), and go through `TestEngine.PlanLandings.Approve` for one made outside a round. `TestEngine.PlanLandings.Land` in `TestEngine.Plans.cs` needs the data folder too.
> - Readings and takings in: the fixture of `PlanSchedulerTests.cs`. Use two plans with only one slow, so that a wrong plan named would fail.
> - Rounds: the fixture of `RunnerCountsTests.cs` (`Runner`, `Approved`, `ApproveLanding`). It passes `TimeProvider.System`, so give the runner and the scheduler's factory the made clock. Make a part other than the first the longest.
> - A file that cannot be written: for example, a folder standing at the file's path. Assert that the landing merged and the round went on, not only that nothing was thrown.
>
> In your closing account, say from where to where each of the four kinds is timed, show one example line of each, and say what happens when the file cannot be written. The gate after this step reads that.
>
> The step's line, as the user approved it: **Record slow landings and rounds.** `Salon.Engine` adds a line to `slow-work.jsonl` in salon's data folder for each landing (`PlanLandings.Land`, wherever it is called from), taking in and reading of a plan by `PlanScheduler`, and round of `PlanRunner`, that takes more than 30 seconds: when it began, how long it took, the repository, and the plan where there is one. A landing's line also gives the time up to the gate's tick and after it, and a round's line the part of the round that took longest. The file keeps the newest 200 lines. A file that cannot be written stops nothing. `docs/salon/manual/server.md` names the file and what it is for. Tests with a made clock catch a slow landing with no line, also one made outside a round, quick work with one, the wrong plan or part named, a file that grows past its limit, and work stopped by a file that cannot be written.
>
> This is step SAL-PL-119b of the plan in docs/salon/plans/SAL-PL-119-quicker-landings.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Salon now records slow landings, takings in, readings and rounds in `slow-work.jsonl`, and step `SAL-PL-119b` is ticked. The build passes, and so do the 269 tests in the classes I selected, the new ones included. All changes are within the plan's `Files:` list.  **Where each kind is timed**  Each is recorded only if it takes more than 30 seconds, also when it ends by throwing.  \| Kind \| From \| To \| \|---\|---\|---\| \| `landing` \| Entry to `PlanLandings.Land`, before it waits for the plan log's lock \| `Land` returning or throwing, after the summary, posts and sweeps \| \| `takingIn` \| Just before each of `PlanScheduler`'s two calls to `PlanBranches.TakeIn` \| Just after that call is done \| \| `reading` \| Start of `PlanScheduler.Read` for one plan \| End of that read \| \| `round` \| Start of `PlanRunner.RunOnceAsync` \| End of that method. Checks that carry on after the round are not counted \|  A landing's time up to the tick ends once the plan's document is committed with the gate ticked. Everything after that, including the summary commit and the squash or merge, is `afterTickMs`. A landing that made no tick says `"ticked":false` and gives no split.  **One line of each**  These are from test runs on a made clock, with the temporary repository path shortened to `C:\work\app`.  ```json {"kind":"landing","began":"2026-11-30T12:00:00+00:00","durationMs":40000,"repository":"C:\\work\\app","plan":"TST-PL-1","ticked":true,"toTickMs":40000,"afterTickMs":0} {"kind":"takingIn","began":"2026-11-30T12:00:00+00:00","durationMs":40000,"repository":"C:\\work\\app","plan":"TST-PL-1"} {"kind":"reading","began":"2026-11-30T12:00:00+00:00","durationMs":40000,"repository":"C:\\work\\app","plan":"TST-PL-1"} {"kind":"round","began":"2026-11-30T12:00:00+00:00","durationMs":55000,"repository":"C:\\work\\app","part":"ready steps"} ```  **When the file cannot be written**  The line is lost, with no message anywhere, and the landing, reading or round carries on as before. If another process holds `slow-work.lock`, salon waits about a second and then gives the line up.  **Not verified** - The taking in that follows a conflict has no test of its own, though it is timed by the same code as the ordinary one. - I did not run the whole test suite; that is left to the check step. - Nothing was tried on a running server, or with the server and a `salon` command writing at once. | 238812 | 8c744e63 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Taking in after a mended conflict has no timing test   `PlanScheduler.Read` has two calls of `PlanBranches.TakeIn`, both now wrapped in `TakingIn`. `SlowWorkTests` reaches only the one in the local function `TakeIn`. If the other, for a conflict that is over (`src/Salon.Engine/PlanScheduler.cs:679`), lost its wrapper, no test would fail. By reading, it is timed in the same way, and the author says it is untested. The step's line does not ask for this row. A test would record a conflict in a plan's log, have the plan's branch hold what conflicted, and make a call inside that `TakeIn` slow. - follow-up: Giving up on a busy slow-work.lock has no test   `SlowWork.Hold` tries for `slow-work.lock` for about a second and then lets the exception out to `Add`, which drops the line. By reading, this is right. The tests of a record that cannot be written put a folder at the path of `slow-work.jsonl`, so they never reach the wait. A first-tier test could hold the lock file open with `FileShare.None` during a slow landing, and assert that the landing merged and no line was added. - unverified: Server and command writing slow-work.jsonl at once   Nothing ran the server and a `salon` command against one data folder. By reading, the read, trim and replace all happen under `slow-work.lock`, so neither should lose the other's line. To check: with the server running, approve a landing that takes over 30 seconds with the `salon` command. Expect a `landing` line with the plan's address in `slow-work.jsonl` in salon's data folder, any `reading` or `round` lines of the server's own beside it, and no `slow-work.jsonl.<letters>` file left over. | 218272 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `ACF917A978FD6256`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,797 tests passed

## Tool calls

- implement attempt 1: `read_file` 23, `search_files` 29, `build` 2, `test` 4, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 9, `search_files` 11, `test` 1, 1 refused

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- refused: review attempt 1: `read_file` refused once: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- follow-up: Taking in after a mended conflict has no timing test   `PlanScheduler.Read` has two calls of `PlanBranches.TakeIn`, both now wrapped in `TakingIn`. `SlowWorkTests` reaches only the one in the local function `TakeIn`. If the other, for a conflict that is over (`src/Salon.Engine/PlanScheduler.cs:679`), lost its wrapper, no test would fail. By reading, it is timed in the same way, and the author says it is untested. The step's line does not ask for this row. A test would record a conflict in a plan's log, have the plan's branch hold what conflicted, and make a call inside that `TakeIn` slow. - follow-up: Giving up on a busy slow-work.lock has no test   `SlowWork.Hold` tries for `slow-work.lock` for about a second and then lets the exception out to `Add`, which drops the line. By reading, this is right. The tests of a record that cannot be written put a folder at the path of `slow-work.jsonl`, so they never reach the wait. A first-tier test could hold the lock file open with `FileShare.None` during a slow landing, and assert that the landing merged and no line was added. - unverified: Server and command writing slow-work.jsonl at once   Nothing ran the server and a `salon` command against one data folder. By reading, the read, trim and replace all happen under `slow-work.lock`, so neither should lose the other's line. To check: with the server running, approve a landing that takes over 30 seconds with the `salon` command. Expect a `landing` line with the plan's address in `slow-work.jsonl` in salon's data folder, any `reading` or `round` lines of the server's own beside it, and no `slow-work.jsonl.<letters>` file left over."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Engine/PlanLandings.cs`
- `src/Salon.Engine/PlanScheduler.cs`
- `src/Salon.Engine/SlowWork.cs`
- `src/Salon.Host/PlanRunner.cs`
- `tests/Salon.Engine.Tests/SlowWorkTests.cs`
- `tests/Salon.Engine.Tests/TestEngine.Plans.cs`
- `tests/Salon.Host.Tests/SlowRoundTests.cs`
