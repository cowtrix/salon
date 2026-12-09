# What the times show is mended

The page's slow work is timed over the code as main stands, and what is still felt is made cheaper. This plan
takes the work of `SAL-PL-19b`, a `plan` step that salon starts no task for.

The person, 2026-12-09: "Write a plan that does SAL-PL-19b, "What the times show is mended", as a plan of its own."

Territory: src/Salon.Host/**, src/Salon.Core/**, src/Salon.UI/**, src/Salon.Engine/**, tests/**, docs/salon/manual/**, docs/salon/concepts/**

## What is there already

What `SAL-PL-19a` (SAL-TK-198, 2026-12-05) measured, by `tests/Salon.Host.Tests/PageTimingTests.cs`, over fifty live
tasks, three hundred agents and a plan of forty steps, Debug build, one Windows machine:

- A quiet `FolderTaskFeed.Refresh` took about 175 ms (168 to 206), a third of the 500 ms interval. After a new line in
  a task outside the plan it took about 185 ms, in a plan task about 228 ms. The first read by a new feed took over a
  second.
- `WorldView.Of` and `PlaneLayout.Of` each took under 1 ms. They need no mend.
- Driver lock checks were not the cause.

Those figures were measured on the code before `SAL-PL-19c` and `SAL-PL-19d`. `SAL-PL-19c` made refreshes requested
rather than awaited, and `SAL-PL-19d` moved usage reads to the background. They are not held to hold now.

The code, as read in main for this plan (read, not timed):

- `PageTimingTests.cs` is not in main: `SAL-PL-19a` has not landed. This plan's first step writes it, or extends it
  if it has landed by then.
- `src/Salon.Host/FolderTaskFeed.cs`: `Refresh(bool wait)` runs every `Interval` (500 ms) from `ExecuteAsync`. Under
  `_gate` it calls, for each found repository, `RepositoryIcon.DataAddress`, `RepositoryTasks.Refresh` and
  `RepositoryPlans.Refresh`.
- `RepositoryTasks.Refresh` lists task ids, then `Read` for each task: `archive.DrivenBy` (a lock-file check),
  `archive.Identity` (opens the log and reads up to 64 KiB, hashes the first line), `archive.Events(id).ReadFrom`
  (the new tail), `archive.Kept` and, when the task is not driven, `archive.LastWords` on a view rebuild only.
- `RepositoryPlans.Refresh` stamps each plan log, then calls `_repository.ResolveBranch(branch)` for each approved plan
  on every refresh, even a quiet one. `RefreshUnapproved` calls `_repository.Head()` when `PlanFiles.Stamp` shows a
  `.md` plan document. Both come from `PlanLandings.Open(path)`, which opens `SourceRepositories.Default()`: the
  feed has no parameter that gives it another source control.
- `ReadEscalations` runs when a plan's log stamp or any of `SpendingLimit.PlanLogs` stamps move. It calls
  `_spending.Plan` and `PlanEscalations.Current`, which read the plan's tasks' logs in whole.
- `src/Salon.Engine/TaskArchive.cs` holds `Identity`, `DrivenBy`, `Kept` and `LastWords`.
- `tests/Salon.Engine.Tests/SimulatedTestRepo.cs` is internal to the Engine tests. `Salon.Host.Tests` links
  `TestRepo.cs` and `TestDataFolder.cs` from there but not `SimulatedTestRepo`.

## Decided

- The plan takes `SAL-PL-19b`'s work as a plan of its own. The person, 2026-12-09: "this new plan takes the step's
  work, and SAL-PL-19b is to be dropped from SAL-PL-19 by a change to that plan".
- The first step times again, and later steps mend what is still slow. The person, 2026-12-09: "The plan's first step
  times the page's work again over main as it then stands".
- A test of a mend runs in the first tier on the simulated source control wherever the mend is salon's own logic; real
  git only where git itself is what is tested. The person, 2026-12-09: "A test of a mend runs in the first tier on the
  simulated source control (`SimulatedTestRepo`) wherever the mend is salon's own logic".
- Say what is measured and what is only read. The person, 2026-12-09: "say what is measured and what is only read."

## The author's choices

- Slow is a read of more than 50 ms in a quiet feed, or more than 100 ms after one new line, over the large world.
  This rests on the 500 ms interval, of which 175 ms is a third; a tenth is not felt.
- Step `SAL-PL-23a` splits a refresh into timed phases kept in an internal record, because "likely causes ... not timed
  apart" is the gap the earlier measurement left. A mend is then chosen by what the phases show.
- The mends are written as three steps by suspected cause (git calls on a quiet read, the per-task file reads, the
  re-read of a plan's task logs). A mend whose phase `SAL-PL-23a` shows under the bound is not made: the step then
  adds the test that holds the bound and says so in its result. This rests on the person's "moved off the page's
  drawing or made cheaper": a mend of what is not slow is not asked for.
- The feed gains an optional source control parameter, because the plan's reads reach git through
  `PlanLandings.Open` and the first tier cannot show a git-free quiet read without one. `HostApp.cs` passes none, so
  production is unchanged.
- The Host tests link `SimulatedTestRepo` from the Engine tests with `Compile Include`, as they already link
  `TestRepo.cs`, rather than moving the file.
- The first read by a new feed is not mended unless step `SAL-PL-23a` shows the page waiting on it. Since
  `SAL-PL-19c` the page reads a held snapshot, so a slow first read delays what is first shown, not each draw.
- Engine files are in the territory only for `TaskArchive`, `SpendingLimit` and `PlanEscalations`, which the mends
  may change.

## Open

- Whether `SAL-PL-19c` and `SAL-PL-19d` are in main when the steps run is read from the request, not checked by this
  plan's author. `SAL-PL-23a` states in its result which code it timed. The plan waits on neither plan otherwise.

## Steps

- [ ] [[a]] {small} **Time the page's work again.** `tests/Salon.Host.Tests/PageTimingTests.cs` builds a world of fifty live tasks, three hundred agents and a plan of forty steps (extending the file where `SAL-PL-19a` has landed it), in the `process` tier, and times `FolderTaskFeed.Refresh` quiet, after a new line in a task outside the plan, after one in a plan task, and as a first read, plus `WorldView.Of` and `PlaneLayout.Of`. `src/Salon.Host/FolderTaskFeed.cs` keeps, in an internal record read by the test, how long the last refresh spent on each phase: icon, `RepositoryTasks.Refresh` split into `DrivenBy`, `Identity`, log read and `Kept`, `RepositoryPlans.Refresh` split into the branch resolves, `ReadEscalations` and `RefreshUnapproved`. The step's result lists each time and says which was measured and which is only read.
- [ ] [[b]] {after a; small} **Give the feed a source control.** `FolderTaskFeed` in `src/Salon.Host/FolderTaskFeed.cs` takes an optional `ISourceControl`, passes it to `PlanLandings.Open` in `RepositoryPlans`, and uses `SourceRepositories.Default()` where none is given. `tests/Salon.Host.Tests/Salon.Host.Tests.csproj` links `SimulatedTestRepo` and what it needs from `tests/Salon.Engine.Tests`. A first-tier test in `tests/Salon.Host.Tests` reads an approved plan through a feed on `SimulatedTestRepo` and finds the plan with the steps its document has, and counts the calls the simulated repository received in a quiet refresh.
- [ ] [[c]] {after b} **A quiet read asks git nothing.** In `src/Salon.Host/FolderTaskFeed.cs`, a refresh in which no plan log, no plan document stamp and no branch ref has moved makes no `ResolveBranch`, `Head` or `BranchExists` call, by keeping each call's answer with a stamp of the ref it reads (a stamp the source control abstraction gives, added in `src/Salon.SourceControl.Abstractions` with its Git and Simulated adapters if none exists). A moved ref is seen on the next refresh. First-tier tests on `SimulatedTestRepo` check that the simulated repository receives no such call in a quiet refresh, that a branch advanced by a commit is seen by the next refresh, and that a changed checkout head is seen. A test on real git, in the `process` tier, checks the same stamp moves when git moves the ref. Made only where `SAL-PL-23a` shows the phases above the bound; otherwise the step adds the test that holds the bound.
- [ ] [[d]] {after c} **Task reads cost less when nothing moved.** In `src/Salon.Host/FolderTaskFeed.cs` and `src/Salon.Engine/TaskArchive.cs`, `Identity` is read again only when the log's creation time or its length shows it was replaced (a length below the last offset), and `Kept` and `DrivenBy` are read again only where the files they read have a new stamp or, for the lock file, after a short interval; a task whose files are unchanged is read with stamps alone. First-tier tests check that a replaced log is still seen, that a log that only grew keeps its identity without a read of its start, that a reply kept for a task is seen, and that a lock taken is seen. Made only for the phases `SAL-PL-23a` shows above the bound.
- [ ] [[e]] {after d} **A new line in a plan task is read alone.** In `src/Salon.Host/FolderTaskFeed.cs`, `src/Salon.Engine/SpendingLimit.cs` and `src/Salon.Engine/PlanEscalations.cs`, `ReadEscalations` reads only the log that moved and holds the count of each other log of the plan, so a new line in one plan task does not re-read the plan's other task logs. First-tier tests check that the spent figure and the escalations after a new line equal those of a full read, that a log replaced by another is counted again, and that the other tasks' logs are not opened (counted through a file-reading seam the test gives, defined in `SpendingLimit` if it has none). Made only where `SAL-PL-23a` shows this phase above the bound.
- [ ] [[f]] {after e} **The mends are timed and the manual says so.** `tests/Salon.Host.Tests/PageTimingTests.cs` runs again over the mended code and states each time beside the one `SAL-PL-23a` found; a test fails where a quiet refresh over the large world, on the simulated source control, takes more than the bound. Any document under `docs/salon/manual/` or `docs/salon/concepts/` that says how the feed reads is updated with the behaviour a mend changed. The step's result lists each time, and each mend not made with the reason.
- [ ] [[g]] {after f; gate} **The mended feed is looked at.** Every test passes, and the person reads the timing result of `SAL-PL-23f` and the plan's changes; `SAL-PL-19b` is dropped from `SAL-PL-19` by the plan's owner so that `SAL-PL-19` can reach its gate.
