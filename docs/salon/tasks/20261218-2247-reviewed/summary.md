---
task: 20261218-2247-reviewed
address: SAL-TK-568
workflow: reviewed
steps: SAL-PL-51a
stopped: reviewed
started: 2026-12-18T11:47:50Z
ended: 2026-12-18T12:03:33Z
branch: sal/tk-568
base: 939f7eeb6f8b8c907d1a77d51336bae281b7fa7c
tokens: 201642
by-model: claude-opus-5-5=37785, claude-sonnet-5-5=126072
budget: 0
---

# Task 20261218-2247-reviewed

## Task

> Build the store of a repository's project board (concept SAL-CN-14, `docs/salon/concepts/SAL-CN-14-board.md`, read it first; it says "Not built yet", leave that for a later step). This step builds the store, its rules and the settings. It builds no tool, no turn delivery, no page and nothing that posts. Later steps (agent tools `post`/`read_board`/`withdraw_post`, delivery into Desk/Specialist/owner turns and step prompts, the page) build on what you define here, so make the API plain for them.
>
> What to build
>
> 1. `Salon.Core`: a post record and pure rules, with no file access.
>    - A post holds: an id, its author (an agent: the Desk, a Specialist by name, a plan's owner by plan address, a task step as task id plus step id, salon itself, or the person), the text, the date posted, the expiry, the agents it tags (same kinds of names as authors), and what it is about (plan addresses, task ids, paths). A withdrawal is kept as an event on the post (who, when), never by removing the post.
>    - Rules, taking the time as an argument (use the repository's existing time abstraction; do not read the clock directly): a post is active while now is before its expiry and it is not withdrawn; it is archived from date + archiveDays on, and neither expiry nor withdrawal brings that sooner; which active posts a reader has not been given, from the reader's mark. An expired or withdrawn post is never among a reader's unread posts. A reader's own posts are not unread to it.
>    - Refusals, each with a clear message: text over 500 characters (empty text too); an expiry beyond date + maxActiveDays, or not after the date; a withdrawal by anyone other than the post's author or the person. A post with no expiry takes date + maxActiveDays.
> 2. `SalonConfig` (`src/Salon.Core/SalonConfig.cs`) gains a `board` object with `maxActiveDays` (14 when not given) and `archiveDays` (90 when not given), parsed in `src/Salon.Core/SalonJson.cs` as the other settings are. Refuse at load, as `SalonJson.cs` refuses a bad `stepTimeoutMinutes`, an `archiveDays` smaller than `maxActiveDays`, and values below 1. Where the repository documents salon.json's fields (search `docs/salon/manual/` for `stepTimeoutMinutes`), add the two. Do not change any repository's `salon.json`.
> 3. `Salon.Engine`: one board log per repository under `boards/` in salon's data folder (`DataFolder`; see how `SpecialistRoom.Folder`, `DeskNotes.cs` and `PlanLog.cs` place per-repository files and key them by repository). Append-only lines (post, withdrawal), never rewritten to drop anything. Each lasting reader (Desk, a Specialist, a plan's owner) has a mark of what it has been given, kept with the board; marking must be a separate call so a later step can mark only after a turn succeeds. Two processes may write the same board at once: hold a file lock around every read-modify-write as `DeskNotes.cs` (`notes.lock`, `FileShare.None` with retry) and `PlanLog.cs` do. Reading a log with a torn or unknown last line must not lose the other posts.
>    Offer: post (refusing as above), withdraw, the active posts, the expired-but-not-archived posts on request, the archived posts on request, a reader's unread posts, and marking a reader as given up to a post.
>
> Tests (in `tests/`, beside the existing Core and Engine tests), which must catch:
> - an expired post given to a reader as unread (and a withdrawn one);
> - a post given twice to one lasting reader after its mark is set;
> - a short-lived post (e.g. 1-day expiry) archived before archiveDays from its date, including after withdrawal;
> - a post lost where two processes write at once (two writers on separate store instances over the same folder, in parallel, many posts each; all must be in the log);
> - each refusal: 501 characters, expiry past the maximum, expiry not after the date, withdrawal by another agent, and salon.json with archiveDays < maxActiveDays; and the defaults 14/90 when salon.json has no `board`.
>
> Docs: add SAL-CN-14 to the concepts table of `docs/salon/README.md` in the form of the other rows; in `docs/salon/manual/server.md` say where the board is kept (`boards/` in the data folder, one log per repository, nothing in git, nothing deleted). Touch only `src/Salon.Core/`, `src/Salon.Engine/`, `tests/` and `docs/salon/` (concepts, manual, README).
>
> Done when: the build and the repository's checks pass, the tests above exist and pass, and nothing outside those paths changed.
>
> The step's line, as the user approved it: **Board store, expiry and archiving.** `Salon.Core` defines a post (author, text, date, expiry, tagged agents, and the plans, tasks or paths the post is about) and the rules of which posts are active, which are archived and which a reader has not been given. `Salon.Engine` keeps one log for each repository under `boards/` in salon's data folder, with each lasting reader's mark. `SalonConfig` gains `board.maxActiveDays`, 14 where `salon.json` says nothing, and `board.archiveDays`, 90 where `salon.json` says nothing. An archive time shorter than the maximum expiry is refused. A text over 500 characters is refused, and so is an expiry beyond the maximum or not after the post's date. A post with no expiry given takes the maximum. A withdrawal is refused from anyone but the post's author or the person. An expired or withdrawn post is given to no agent unasked. A post is archived the archive time after the post's date, and no expiry or withdrawal makes that sooner. No post is deleted from the log. Tests catch an expired post given to a reader, a post given twice to one lasting reader, a short-lived post archived early, and a post lost where two processes write at once. The step adds SAL-CN-14 to the table of `docs/salon/README.md` and says in `docs/salon/manual/server.md` where the board is kept. Changes `src/Salon.Core/`, `src/Salon.Engine/`, `tests/` and `docs/salon/`.
>
> This is step SAL-PL-51a of the plan in docs/salon/plans/SAL-PL-51-a-project-board-for-a-repositorys-agents.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built the store for a repository's project board, its rules and the two settings (`SAL-PL-51a`, ticked in the plan). The build passes, and so did the tests I selected: the new board tests and the related Core, Engine and UI ones. I did not run the whole first tier, which salon's check does next, or the process tier, since nothing here starts git, salon or a server.  **What later steps build on** - **Rules** (`src/Salon.Core/Board.cs`): `BoardAgent` names authors, readers and tags. `BoardDraft` is what a caller posts, `BoardPost` is what the board holds, and `BoardRules` decides what is active, expired, archived, unread or refused. - **Store** (`src/Salon.Engine/ProjectBoard.cs`): `Post`, `Withdraw`, `Active`, `Expired`, `Archived`, `Unread` and `MarkGiven`. Refusals throw `BoardException`. - **Settings:** `SalonConfig.Board` holds `MaxActiveDays` (14) and `ArchiveDays` (90). - **On disk:** each repository gets `boards/<key>/` in the data folder, with `board.jsonl` (append-only) and `marks.json`. A line that can't be read is skipped, and a torn one doesn't swallow the next post.  **Choices I made that the task didn't settle** - `Expired()` also returns withdrawn posts that aren't archived yet. - If someone later shortens `archiveDays`, a post that is still active is not archived until it stops being active. - Withdrawing an already withdrawn post is refused. - Both `board` times are capped at 36,500 days, so date arithmetic can't overflow. - Text is trimmed before its 500 characters are counted.  **For `SAL-PL-51c`:** a reader's mark is the id of the last post it was given, so marking it covers every earlier post too. That step shows tagged posts first and at most 10, so a post left out could be marked as given and then only be reachable through `read_board`. If left-out posts should arrive at a later turn, the mark needs to become a list of ids.  **Docs:** I added SAL-CN-14 to the concepts table and a short section on the board to `docs/salon/manual/server.md`. The manual had no list of `salon.json` fields mentioning `stepTimeoutMinutes`, so the two new settings are described in that section. The concept still says "Not built yet", as asked. I added no packages or project references. | 126072 | 09905153 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: A reader's mark is one id; SAL-PL-51c needs to know   `ProjectBoard.MarkGiven` records only the highest post id a lasting reader was given (`BoardRules.Unread` takes `given` as a single id). `SAL-PL-51c` gives tagged posts first, at most 10 of them, and counts the rest. If that step marks up to the highest id it showed, a post it left out with a lower id is never given unasked. Either `SAL-PL-51c` marks only up to the last post given with no gap before it, or the mark becomes a set of ids. The author raised this in their result. The owner should bring it to `SAL-PL-51c` before that step starts. - unverified: Two writers run as threads, not as separate processes   `Two_writers_on_one_board_lose_no_post` runs two `ProjectBoard` instances on parallel threads in one process. The task asked for exactly that. Because the lock is a `FileShare.None` handle on `board.lock`, the result should hold across processes too, but no run with two real processes was made. | 75570 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `0043A8C18ABB9E01`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,647 tests passed

## Tool calls

- implement attempt 1: `read_file` 14, `search_files` 14, `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 4, `search_files` 1, `test` 1

## Friction

- waited: 5 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: A reader's mark is one id; SAL-PL-51c needs to know   `ProjectBoard.MarkGiven` records only the highest post id a lasting reader was given (`BoardRules.Unread` takes `given` as a single id). `SAL-PL-51c` gives tagged posts first, at most 10 of them, and counts the rest. If that step marks up to the highest id it showed, a post it left out with a lower id is never given unasked. Either `SAL-PL-51c` marks only up to the last post given with no gap before it, or the mark becomes a set of ids. The author raised this in their result. The owner should bring it to `SAL-PL-51c` before that step starts. - unverified: Two writers run as threads, not as separate processes   `Two_writers_on_one_board_lose_no_post` runs two `ProjectBoard` instances on parallel threads in one process. The task asked for exactly that. Because the lock is a `FileShare.None` handle on `board.lock`, the result should hold across processes too, but no run with two real processes was made."

## Files reported changed

- `docs/salon/README.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/Board.cs`
- `src/Salon.Core/SalonConfig.cs`
- `src/Salon.Core/SalonJson.cs`
- `src/Salon.Engine/ProjectBoard.cs`
- `tests/Salon.Core.Tests/BoardTests.cs`
- `tests/Salon.Engine.Tests/ProjectBoardTests.cs`
