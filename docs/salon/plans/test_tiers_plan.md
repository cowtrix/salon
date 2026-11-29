# Tests in tiers, and source control behind an adapter

Status: opened 2026-11-29. Section A is built; the plan's own measurement was that the first
tier is 4,219 tests in 12 seconds. Opus read it against the code and found four defects, which
were mended. A reader who did not write it has since read the code and the tests, without
running anything, and ticked A1, A2, A3, E1 and E2. A4 is not ticked: it is a measurement,
and the figures in it (12 seconds, 4,219 tests, 8 minutes 25 seconds for the process tier) are
the plan's own, from the session, not re-measured by a reader. A5 is not ticked: `CLAUDE.md`
is right, but `Speed!=slow` remains in the active plans `installed_build_plan.md` and
`canvas_plan.md`. B to D are not begun.

## Why

Measured 2026-11-29 at 8ebab54, on a quiet machine of 28 cores, with
`dotnet test --no-build --filter "Speed!=slow"`: **19 minutes 44 seconds**.

| Project | Tests | Wall | Sum of the tests' own times |
|---|---|---|---|
| `Salon.Core.Tests` | 1,084 | 0.2 s | 3 s |
| `Salon.UI.Tests` | 2,821 | 8 s | 77 s |
| `Salon.Tools.Mcp.Tests` | 21 | 4 s | 5 s |
| `Salon.Providers.ClaudeCode.Tests` | 96 | 10 s | 18 s |
| `Salon.Host.Tests` | 343 | 17 min 22 s | 6,189 s |
| `Salon.Engine.Tests` | 932 | 19 min 41 s | 23,346 s |

- 3,900 of the 5,300 tests take 8 seconds between them. The other 1,275 take all the rest.
- 471 engine tests and 167 host tests take over ten seconds each; the worst take four minutes.
- The time is process starts. A driver test makes a git repository and runs a task in it,
  about fifty `git` processes. `DriverTests` alone takes 43 seconds for 27 tests, 1.6 seconds
  each. In the whole run the same tests take 30 seconds each.
- A `git` start costs 32 ms on the quiet machine and 200 to 340 ms during the run. The suite
  starts tens of thousands of processes from 28 threads in each of two assemblies at once,
  and they wait on one another. Fewer threads would not mend it: 932 engine tests at 1.6
  seconds are 25 minutes in a row.
- `docs/salon/salon.json` gives a task's `test` check as `dotnet test`, the slow tests
  included. Every check of every task on this repository runs all of it, and a second run
  on the machine at the same time slows both.

## Decided

- The user, 2026-11-29: "We shouldn't be testing git - we can simulate a mock environment
  instead."
- The user, 2026-11-29: "that seam might be a good opportunity to create a more general
  source-control adapter that has a git implementation."
- The user, 2026-11-29: tests are to be in "reasonable classes of depth (i.e. we already
  have long-running tests, so a core fast suite, web suite, etc.)".
- The user, 2026-11-29, of three leans put to them: "Your recommendations sound reasonable."
  - A task's `test` check is the first tier. The process tier is run by hand before
    `salon install`, until a workflow can name a second check for its last step. A task can
    so reach its gate with an end-to-end test broken.
  - B to D are built as salon tasks on the installed build, one step each.
  - The simulation merges by whole file: a path changed on both sides to different content
    conflicts, though git would merge changes to different lines. The contract suite pins
    the cases the driver's tests need; a line merge only if a test of salon's own behaviour
    needs one.

## What the code shows

Read 2026-11-29 at 8ebab54.

- **Git is reached in one class and five strays.** `Salon.Engine/Git.cs` holds `Git`, about
  35 operations, each one or more `git` processes through `Processes.Run`. `Driver` calls it
  about 60 times, `StepTools` three, `TaskArchive` once. The strays call `Processes.Run("git", …)`
  themselves: `Catalogue.cs:141`, `RepositoryList.cs:110` and `:149`, `TaskArchive.cs:140`.
- **Nothing can be given in its place.** `Driver`, `TaskArchive`, `SpendingLimit` and
  `RepositoryList` take a path and call `Git.FindRoot` and `new Git(…)` themselves. Half of
  `Git` is static methods over a `Worktree` record that carries `GIT_DIR` and `GIT_WORK_TREE`.
- **Checks and tools are processes too.** `Driver.cs:738` runs a check with
  `Processes.RunShell`, and `ToolProcess` runs a tool's command. The tests' checks are
  `git --version` and `findstr`.
- **The tests speak git.** `TestRepo` makes a repository with five `git` processes and gives
  the tests `Git(…)`; engine tests call it about 300 times with raw arguments
  (`rev-parse`, `show`, `cat-file`) to say what they expect.
- **Two kinds of host test.** Some drive `Driver` in the test's own process over a `TestRepo`.
  Others start `dotnet salon.dll` (`HeldTask`, `TestHome.Serve`), a second and third process
  that could share nothing held in memory.
- **Only two traits exist.** `Speed=slow` on the three classes that publish a build, and
  `Cost=ten seconds` on one test. Nothing sets how many threads a test assembly uses.
- **The design** says "Git through the `git` executable, not a library, so worktree
  behaviour matches what the agents themselves see" (section 9), and "An adapter interface
  with one implementation is a guess" (section 5). The first still holds for the git
  implementation. The second is answered: this contract has two implementations from its
  first day, and one suite of tests that both must pass.

## The shape

### Source control behind a contract

As providers are, so source control:

| Project | Holds |
|---|---|
| `Salon.SourceControl.Abstractions` | The contract: a repository, its branches, commits and tags, a working copy apart from the main checkout, a merge |
| `Salon.SourceControl.Git` | Today's `Git.cs`, through the `git` executable |
| `Salon.SourceControl.Simulated` | The same contract held in memory, for tests |

- **The contract is in salon's words, not git's.** It names what the driver needs: where the
  checked-out branch is; make a branch, and move one only if it is where it was expected to
  be; a working copy of a commit in a folder of its own; what changed in it and what it
  ignores; commit all of it, or one file; whether two commits would conflict; merge into
  what is checked out, or say why not; what is under way in the main checkout; tag a commit
  without ever moving a tag; read a file as committed; the difference between two commits.
  No argument or result is a git argument, an environment variable or a line of git's output.
- **A repository is opened, not found.** One thing opens the repository a folder is in
  (`ISourceControl.Open(path)`, the name a proposal) and gives its root. `Driver`,
  `TaskArchive`, `SpendingLimit`, `RepositoryList` and `Catalogue` are given it or the
  repository, and none calls `git`. The CLI and the host give the git one.
- **The simulation keeps commits in memory and files on disk.** Commits, trees, branches,
  tags and the main checkout's state are objects. The main checkout and each working copy
  are real folders, since the fake provider writes files in them and the driver writes
  `tasks/` there; writing a file costs nothing beside starting a process. What changed is
  the folder set against its commit's tree. A merge is a three-way merge by whole file: a
  path changed on both sides to different content conflicts.
- **One suite holds both to the contract.** Every operation of the contract has tests written
  once and run against the git implementation and the simulation. That is what keeps the
  simulation honest, and it is the only place a test starts `git` to learn what git does.
  Behaviour that is git's alone (a configured autostash, a signing key, a hook) is tested
  beside the git implementation and nowhere else.
- **Commands behind a seam of their own.** A check and a tool's command are run through one
  runner the driver is given. Tests give one that answers from a table, so a passing or a
  failing check is a line of the test and no process. This is not source control and is not
  in its contract.

New invariant, with a test that scans for it as `ArchitectureTests` does: `Salon.Core` and
`Salon.Engine` reference nothing specific to any source control, and start no process but
through the command runner.

### Tiers

One trait, `Tier`, on a class or a test. A test with none is in the first tier.

| Tier | What it may do | Holds | Aim |
|---|---|---|---|
| (none) | Memory and files under the temp folder. Starts no process, opens no socket | Core, UI, engine and host logic over the simulation, the provider's stream reading | under 30 s for all of it |
| `process` | Starts processes: `git`, a stub `claude`, `dotnet salon.dll`, a server. Or waits seconds on a real clock | The contract suite against git, the CLI end to end, `serve`, locks, the launcher, the stub provider | a few minutes |
| `slow` | Publishes a build | Today's `Speed=slow` | as now, about a minute each |
| `live` | Spends money on a real provider | `LiveTests` | by hand |

```
dotnet test --filter "Tier!=process&Tier!=slow&Tier!=live"    the first tier
dotnet test --filter "Tier!=slow&Tier!=live"                  with the process tier
dotnet test                                                   all that is not gated by its own switch
```

- A test in the first tier that starts a process fails a scanning test, `TestTierTests` in
  `Salon.Core.Tests`. It reads the tests' source: what starts a process is `Process.Start`,
  `new ProcessStartInfo` and the doors into salon that start one or open a socket, named in
  the test (`new Driver`, `new ClaudeCodeProvider`, `HostApp.Build` and others), and any helper
  type or member of the class that reaches one of those. It reads text, so a process reached only through
  the engine by some other door is not seen; B5's invariant closes that.
- The process tier is given a ceiling of threads in each assembly's `xunit.runner.json`, set
  by measuring, so its process starts do not wait on one another.
- "Web" is not a tier of its own: the UI tests are bUnit in memory, 2,821 in 8 seconds, and
  belong in the first. The tests that start a real server are in `process`.

## Steps

Each step ends with the build clean and every tier green. Times are measured and written here.

### A. Tiers over what exists

- [x] A1. `Tier` replaces `Speed`: `slow` on the three publishing classes, `live` on
  `LiveTests`. `Cost=ten seconds` goes.
  Verified by reading, not running. Searching `tests/` finds no `Trait("Speed"` and no
  `Trait("Cost"`. `slow` is on `InstallTests` (`tests/Salon.Host.Tests/InstallTests.cs:120`)
  and `InstallSourceInstalledTests` (`InstallSourceTests.cs:318`) as classes, and `live` on
  `LiveTests` (`tests/Salon.Providers.ClaudeCode.Tests/LiveTests.cs:13`). It differs in one
  place: `PublishedBuildTests` carries `slow` on its one test
  (`PublishedBuildTests.cs:110`), not on the class. The class has no other test, so the
  effect is the same.
- [x] A2. Every test class that starts a process or makes a `TestRepo` is marked
  `Tier=process`. For now that is most of the engine and host tests: 73 classes, and 9
  tests alone in classes that are otherwise in the first tier. Found by the times of the
  clean run, a class with a test of 0.15 seconds or more, then by the scan of A3.
  Verified by reading, not running. I searched `tests/` for `TestRepo`, `Process.Start`,
  `new ProcessStartInfo`, `new Driver`, `HostApp.Build`, `TestHome.Serve` and `HeldTask`,
  and read the class boundaries in every file that has one and a partial mark. No class
  that uses one has no tier; none is to report. The 9 tests marked on the test are
  `ConversationHostChecksTests.cs:137`, `DocsWorkflowTests.cs:74, 88, 116`,
  `HumanMovesSummaryTests.cs:89, 107` and `SummaryAndCliTests.cs:94, 112` (in `SummaryTests`),
  plus `ResourceQueueTests.cs:453` (in `ProcessIdentityTests`): nine, as the plan says.
  `ConversationHostChecksTests.cs:137` matched none of my search terms, so I did not read
  why it is marked. I did not count the 73 classes; the rest of the marks are on classes
  (`[Trait("Tier", "process")]` at the left margin, in about 60 files), which agrees with
  "most of the engine and host tests".
- [x] A3. The scanning test: an unmarked class that reaches `Process`, `TestRepo` (until C),
  `TestHome.Serve` or `HeldTask` fails it.
  Verified by reading `tests/Salon.Core.Tests/TestTierTests.cs`, not by running it.
  `A_test_with_no_tier_starts_no_process` reads every `.cs` of every test project (and files
  a project links in) and fails for any test or class that reaches a starter. The starters
  are `Process.Start(`, `new ProcessStartInfo(`, `new Driver(`, `new TaskArchive(`,
  `new ClaudeCodeProvider(`, `McpToolServer.StartAsync(`, `HostApp.Build(`, `Git.FindRoot(`,
  `SpendingLimit.Of(` and `new TaskLauncher(`. `TestRepo`, `TestHome` and `HeldTask` are
  not in that list by name: each is a type that is not a test and holds a `Process.Start`
  (`TestRepo.cs:112`, `TestHome.cs:69`, `TaskLockTests.cs:58`), so `ProcessHelpers` finds
  them, and any type that names one of them, and any class or test that names a helper
  fails. A member of the class that reaches one makes a starter of each test that names it,
  and anything in the class outside its tests (fields, constructor) fails the whole class.
  A test or class with a `Tier` trait is passed. A second test,
  `The_scan_finds_a_process_started_directly_…`, runs the logic over made-up source and
  expects exactly the direct, member-reached and shared-field offenders, so the logic is
  pinned. It would fail for an offender. Two limits, both as the plan's Tiers section says
  of text: only types declared at the left margin as `public` or `internal` are helpers, and
  `TestHome` as a whole is a helper, so a class that only makes one (without `Serve`) also fails.
- [ ] A4. The first tier runs in under 30 seconds, measured. 2026-11-29: 12 seconds, 4,219
  tests, all passing. The process tier, 1,093 tests, passed in 8 minutes 25 seconds. The same
  tests took over 19 minutes in the run this plan opens with; why is not known. A task of
  salon's own was at work on the machine then, though its tests had ended.
  Not ticked: it is a measurement and a reader cannot take one by reading. The figures above
  (12 seconds, 4,219 tests, 8 minutes 25 seconds for the process tier) are the plan's own, from
  the session, not re-measured by a reader. To confirm, run
  `dotnet test --filter "Tier!=process&Tier!=slow&Tier!=live"` and time it, and run the process
  tier by hand (`dotnet test --filter "Tier!=slow&Tier!=live"` includes it).
- [ ] A5. `CLAUDE.md` gives the three commands in place of `--filter "Speed!=slow"`.
  Not ticked: partly done. `CLAUDE.md` is right, but `Speed!=slow` remains in two active plans.
  `docs/salon/plans/installed_build_plan.md:163` is standing guidance, not a record: it says the
  publishing tests "carry the trait `Speed=slow`, so `dotnet test --filter "Speed!=slow"` leaves
  them out", which is now false because the trait is gone. `docs/salon/plans/canvas_plan.md:428-429`
  (`Speed!=slow` and `Speed=slow`) is in a plan with open steps. Both want correcting, in a
  step of their own. What the reader did verify: `CLAUDE.md` lines 26 to 30 give
  `dotnet test --filter "Tier!=process&Tier!=slow&Tier!=live"`,
  `dotnet test --filter "Tier!=slow&Tier!=live"` and `dotnet test`, the same as the Tiers
  section above, and explains the `Tier` trait at line 37. No `Speed!=slow` is in `CLAUDE.md`,
  and none is in a project file, props, rsp, json or script outside `bin` and `obj`. Elsewhere
  it remains only in the two active plans named above, in this plan's own history, and in
  task summaries (left as they were). Two wording differences, not
  defects: `CLAUDE.md` says the first tier takes "about 15 seconds" where this plan measured 12,
  and calls the third command "all of it" where this plan says "all that is not gated by its own switch".

### B. The contract and the git implementation

**A new project and `Salon.slnx`.** The built-in workflows write `src/**` and `tests/**`,
so a task cannot list its new project in `Salon.slnx`; SAL-TK-27 stopped on that. Offered
`Salon.slnx` in the built-in workflows or a workflow file of the repository's, the human,
2026-11-29: "For now, explicitly add the project to the solution file." The author reads
that as: the entry is added by hand around the task, and the workflows stay as they are.

2026-11-29, a note after B1: the merge of SAL-TK-36 and SAL-TK-37 conflicted on
`tests/Salon.Core.Tests/SourceControlContractTests.cs`, because its test
`No_other_project_references_the_contract_yet` had to be loosened by each new project. Its
allowed list now names `Salon.SourceControl.Simulated`, `Salon.Core.Tests` and
`Salon.SourceControl.Git`. The next steps that add a project referencing the contract (the
bound suite for git, B3, B4) must expect to edit that list, and must not be run together
unless one of them does. (Read by the author of this note in the test; the account of the
merge is the Desk's. See `desk_notes_plan.md`.)

- [ ] B1. `Salon.SourceControl.Abstractions` with the contract. No git word in it.
- [ ] B2. `Salon.SourceControl.Git` holds what `Git.cs` holds, behind the contract. The five
  strays go through it.
- [ ] B3. `Driver`, `TaskArchive`, `SpendingLimit`, `RepositoryList` and `Catalogue` are
  given source control; the CLI and the host give git. No behaviour changes: the whole
  suite passes as it stood.
- [ ] B4. The command runner: checks and tools' commands run through it.
- [ ] B5. The scanning test for the new invariant. `CLAUDE.md` and `design.md` sections 5
  and 9 say what is now so.

### C. The simulation

- [ ] C1. The contract suite, written against the git implementation alone and passing,
  `Tier=process`.
- [ ] C2. `Salon.SourceControl.Simulated` passes the same suite, in the first tier.
- [ ] C3. A `TestRepo` over the simulation, with what the tests ask in salon's words
  (`Show`, `BranchHas`, `Tags`, `Head`, `Status`) and no `Git(…)`.

### D. The tests move

- [ ] D1. Engine tests that drive `Driver` move to the simulated `TestRepo` and lose their
  `Tier`, a file at a time, the largest first. A test that was asserting git's own
  behaviour is moved to the contract suite or beside the git implementation, or removed
  where the contract suite already says it.
- [ ] D2. Host tests that drive in the test's own process move the same way.
- [ ] D3. What stays in `process` is listed here with the reason for each class.
- [ ] D4. The process tier's ceiling of threads is set by measuring.
- [ ] D5. The scanning test of A3 no longer lets `TestRepo` through by name: the real-git
  one is used only by the contract suite and the end-to-end tests.

### E. What a task checks

- [x] E1. `salon.json`'s `test` check is the first tier, and the tool's `selected` form as
  now. Written 2026-11-29 in the session, with the human's leave for it. Run through `cmd` as
  the driver runs a check: exit 0 in 12 seconds.
  Verified by reading `docs/salon/salon.json`: `checks.test` is
  `dotnet test --filter "Tier!=process&Tier!=slow&Tier!=live"`. `tools.test.selected` is
  `dotnet test --filter {selection}`, with no tier in it, so a selected test of any tier can
  still be run by an agent: it selects within the whole suite, not only the first tier. The
  "exit 0 in 12 seconds" is the plan's own measurement, not checked by this reader.
- [x] E2. `CLAUDE.md` says to run the process tier before `salon install`. Written 2026-11-29.
  Verified by reading `CLAUDE.md` line 168: "Run the process tier before installing. A task's
  `test` check is the first tier alone, so a merged task may have broken a test that starts
  git, salon or a server." The command for it is given at line 28
  (`dotnet test --filter "Tier!=slow&Tier!=live"`, which includes the process tier).

## Open points

- **(b) Where the simulation lives.** `src/`, as `Salon.Providers.Fake` does, or `tests/`.
  Lean: `src/`, so that `serve --mock` or a dry run of a workflow can use it later; nothing
  ships it into a real task because only tests and the mock construct it.
- **(c) How far the contract reaches past git.** The contract is written from what the driver
  asks of git today. A working copy apart from the main checkout, and a branch moved only
  from an expected commit, are not things every source control has. Lean: write the
  contract for what salon needs and let a second real implementation, when there is one,
  show what must bend; the invariant keeps git's words out of the engine meanwhile.
