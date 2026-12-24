---
plan: SAL-PL-69
outcome: finished
approved: 2026-12-23T10:38:58Z
ended: 2026-12-23T14:03:38Z
branch: sal/pl-69
into: main
base: 05c8cb6fb64c5beab5abec2452a3092674025fb4
tokens: 1171276
budget: 1196842
---

# Plan SAL-PL-69

Finished: its last gate, c, landed in main.

## Steps

- **a** **Feed refresh: fewer git calls.** Defines `IRepository.BranchTips()` in `src/Salon.SourceControl.Abstractions/ISourceControl.cs`, implemented in `src/Salon.SourceControl.Git/GitSourceControl.cs` (`GitRepository`) and `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`. In `src/Salon.Host/ReadingRepository.cs`, `ResolveBranch` and `BranchExists` are answered from one `BranchTips()` for each refresh, and `ReadFileAt`, `FileExistsAt`, `ListFilesAt` and `ListFilesUnder` for a full commit id are kept across refreshes up to a fixed number of entries. In `src/Salon.Host/FolderTaskFeed.cs`, `RepositoryPlans` loses `Ask`, `_asked` and `RepositoryLook`, and calls the repository directly. In `GitRepository`, a full commit id that the repository gave out is not resolved again. The step uses the contract tests of `SourceControlContractTests.cs` to hold: `BranchTips` lists every branch and its commit, lists a branch with a slash in its name, and is empty with no branch; a commit that is not there still throws. Tests extend `FeedCountsTests` over `LargeWorld` with `CountingSource`, on the simulated repository, and count calls to the repository: a refresh with many approved plans calls `BranchTips` once, `ResolveBranch` and `BranchExists` not at all, and `ReadFileAt` once for each plan document at its tip; a second refresh with nothing moved reads no document again; a branch moved between two refreshes (by `AdvanceBranch`) shows its new tip in the plan after the next refresh, with no wait of 5 s. The test runs the first refresh of a fresh feed as well as the second. The step also counts, in a refresh over `LargeWorld`, every call by name, names in its account each call made outside `Resolves`, `Escalations`, `Unapproved`, `Open` and `Head`, and says whether the untimed part of `Total` is these reads. It updates "The look interval", the bullet after it and the "A first read" bullet in "How the feed reads" of `docs/salon/manual/server.md`, which say that git is asked again after 5 seconds, that a moved branch is seen up to that interval later, and that the repository is asked once for each branch tip, branch and commit each plan needs. The hash part has a test in the git adapter's tests that counts the commands `GitRepository` runs through the command runner, and holds that a full commit id that the repository gave out is read without a further `rev-parse`; where the runner cannot be counted there, the step says so in its account and leaves that part unproved. The fault a test is to catch is a plan page that shows a branch's old tip after the branch moved, or a refresh that asks git once for each plan.
  Size: large. SAL-TK-769 (440,225 weighted tokens): merged.
- **b** **Passable events in the log readers.** In `src/Salon.Core/Events.cs`, `TaskEvent` gains the `passable` member with the rule of the author's choices as its doc comment, and the events chosen under "The author's choices" set it. In `src/Salon.Core/SalonJson.cs` a function tells, from a line, an unknown type that says `passable:true`. `EventStore.Parsed`, `ReadAll` and `RepairTail` in `src/Salon.Engine/EventStore.cs` skip such a line and refuse every other unknown type with a `Problem` that names the type and says a newer build wrote it. A damaged line is still a fault. The step weighs `StartRecord.Of`'s `Delivery` test for `providerVersionReported`, `modelsReported` and `sessionCompressed` each, and marks only those for which a build that skipped the event shows the same `Delivery`; where it changes how `Delivery` is decided, it updates `docs/salon/manual/architecture.md`. The step updates `docs/salon/manual/installing.md` with the rule, with what a build before this one does, and with how a new event's author decides. Tests copy those of `EventStoreTests` in `tests/Salon.Engine.Tests/PartsTests.cs`: a passable line of an unknown type is skipped and the lines after it are read, and a later offset resumes past it; an unknown type without the mark ends the read with a `Problem` that names the type; a line of a known type with a damaged member, and a line marked passable that is not JSON, are still faults; an event that is marked is written with `"passable":true`, and one that is not is written without it. The fault a test is to catch is a task whose log holds a newer build's informational event being read to its end by this build, and one that holds a newer build's gate or stop event not being read.
  Size: unmarked. SAL-TK-750 (175,260 weighted tokens): merged.
- **d** **Skipped passable line keeps its Seq.** The next event this build appends after a skipped passable line takes a `Seq` above that line's own. Today `TaskState.LastSeq` (`src/Salon.Core/TaskState.cs`) counts only the events that were read, so when a passable line of an unknown type is last in the log, the next append in `Driver.cs` takes the same `Seq`, and a newer build that knows the event sees two events with one `Seq`. The reader in `src/Salon.Engine/EventStore.cs` gives the highest `Seq` it skipped, and every place that numbers the next event from the log starts above it. In `docs/salon/manual/installing.md`, the bullet on passable events says `modelsReported` is reported when a session starts. It is in fact written with the closing events (`ClaudeStream.Finish`), even when the process failed. The bullet is corrected to say so. A test in `EventStoreTests` writes a log whose last line is a passable line of an unknown type with `seq` 5, appends through the task's own path, and holds that the new event's `Seq` is 6. The fault the test is to catch is two events in one log with the same `Seq`.
  Size: unmarked. SAL-TK-754 (192,549 weighted tokens): merged.
- **c** **Cheaper refresh and passable events.** A refresh asks git for every branch's tip in one call and reads a plan document once for a commit, and a build reads past an unknown event that says it may be passed over and refuses any other.
  Landed 2026-12-23T14:03:38Z.

## Landings

- 2026-12-23T14:03:33Z gate c: approved by cowtrix.
- 2026-12-23T14:03:38Z gate c: landed.

## Carried after taking in

- 2026-12-23T11:26:17Z checks at b318d04aeca6. No check was run there. Carried: 'build' passed at fdad0969bfe9 (6 paths changed since); 'test' passed at fdad0969bfe9 (6 paths changed since).

## Changes

- 2026-12-23T11:16:18Z change 1 proposed: Review of SAL-PL-69b found that a skipped passable last line lets the next event take the same Seq, and installing.md misstates when modelsReported is written. A small step fixes both before the gate.
  - Added: - [ ] [[d]] {after b} **Skipped passable line keeps its Seq.** The next event this build appends after a skipped passable line takes a `Seq` above that line's own. Today `TaskState.LastSeq` (`src/Salon.Core/TaskState.cs`) counts only the events that were read, so when a passable line of an unknown type is last in the log, the next append in `Driver.cs` takes the same `Seq`, and a newer build that knows the event sees two events with one `Seq`. The reader in `src/Salon.Engine/EventStore.cs` gives the highest `Seq` it skipped, and every place that numbers the next event from the log starts above it. In `docs/salon/manual/installing.md`, the bullet on passable events says `modelsReported` is reported when a session starts. It is in fact written with the closing events (`ClaudeStream.Finish`), even when the process failed. The bullet is corrected to say so. A test in `EventStoreTests` writes a log whose last line is a passable line of an unknown type with `seq` 5, appends through the task's own path, and holds that the new event's `Seq` is 6. The fault the test is to catch is two events in one log with the same `Seq`.
  - Changed c, which was: - [ ] [[c]] {after a, b; gate} **Cheaper refresh and passable events.** A refresh asks git for every branch's tip in one call and reads a plan document once for a commit, and a build reads past an unknown event that says it may be passed over and refuses any other. - Read: account of SAL-PL-69a - Read: account of SAL-PL-69b
  - and would be: - [ ] [[c]] {after a, b, d; gate} **Cheaper refresh and passable events.** A refresh asks git for every branch's tip in one call and reads a plan document once for a commit, and a build reads past an unknown event that says it may be passed over and refuses any other. - Read: account of SAL-PL-69a - Read: account of SAL-PL-69b - Read: account of SAL-PL-69d
- 2026-12-23T11:21:44Z change 1: approved by cowtrix.

## Escalations

- The plan has used 967528 weighted tokens of its budget of 957474: 654286 by its tasks and 313242 by your turns. Each of its tasks stops before its next agent step, and no step starts, until the budget is raised. Raising it is the user's to do, from the plan's page, and you have no tool for it.
  It went as far as the Desk.
  The plan's owner passed it up, saying: "SAL-PL-69 is 3,590 tokens over its budget of 957,474. SAL-PL-69b and 69d are merged. SAL-TK-769 (step 69a, the last task before the gate) stopped partway at 286,477 tokens, after changing 11 files (ISourceControl, GitRepository, ReadingRepository, FolderTaskFeed, server.md). It still has to finish its tests and counts and pass review. I can't raise the plan's budget myself."

## Budget

1,171,276 of 1,196,842 weighted tokens used: 808,034 by its tasks, 363,242 by its owner's turns.
- Approved with 957,474 weighted tokens by cowtrix.
- 239,368 weighted tokens added by the Desk.

## Friction

- The budget was added to by the Desk.

By task, as each task's log shows it:

- SAL-TK-750: refused 1, review finding 1.
- SAL-TK-754: refused 1, review finding 1.
- SAL-TK-769: refused 3, waited 1, stopped 1, review finding 1.
