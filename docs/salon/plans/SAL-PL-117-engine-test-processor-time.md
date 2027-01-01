# Engine tests' processor time: a profile by class and method, and a mend of the largest cause

This plan finds what `tests/Salon.Engine.Tests` spends its processor time on, mends the largest
shared cause where the person chooses one, and measures the saving. Every test goes on running.
The request (2026-12-31): "Find out what `tests/Salon.Engine.Tests` spends its processor time on,
mend the largest shared cause if there is one, and measure the saving. Every test goes on
running."

Display title: Cheaper engine tests

Icon: 🔥

Specialist: plugins

Territory: `src/**`, `tests/**`, `Salon.slnx`, `Directory.Packages.props`, `docs/salon/manual/plugins/evidence.md`

## What is there already

- `docs/salon/manual/plugins/evidence.md`, "What verification costs", gives
  `Salon.Engine.Tests` 495.3 processor seconds, 73.5 s elapsed and 744 MiB peak (medians of three
  runs, 30 December 2026, commit `ced17c8af035`). Only totals by test project are known there.
- The `test` check in `docs/salon/salon.json` runs the whole solution with the filter
  `Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky`.
- The script under "How to measure" of
  `docs/salon/plans/done/SAL-PL-100-construction-guard-trial-and-test-cost.md` counts the
  processor time, peak memory and elapsed time of a command and everything it starts, by a
  Windows job object.
- `TestEngine.Of<T>` (`tests/Salon.Engine.Tests/TestEngine.cs`) makes a new `ServiceCollection`,
  adds every registration of `AddSalonEngine` (`src/Salon.Engine/EngineServices.cs`) and builds a
  provider with `ValidateOnBuild` at each call. `TestEngine.Runner`
  (`TestEngine.Runner.cs`) calls `Of` six times. `TestPlanCalls.Of` (`TestEngine.Plans.cs`) calls
  `Of` for each move on a plan, and makes a new `SimulatedSourceControl` where the test gives none.
- The constructor of `SimulatedTestRepo` makes a folder under the machine's temporary folder,
  where `SimulatedSourceControl` writes the repository's three files and makes a shared folder.
  `Dispose` removes the folder with `TempFolder.Remove`, which lists every entry before it deletes.
- Other test projects compile some of these helpers too, by `<Compile Include>` lines of their
  project files: `tests/Salon.Host.Tests` compiles `TempFolder.cs`, `TestEngine.cs`,
  `TestEngine.Runner.cs`, `TestEngine.Plans.cs` and parts of `SimulatedTestRepo`, and
  `tests/Salon.Eval.Tests` compiles `TestEngine.cs` and `TempFolder.cs`.
- In `src/Salon.SourceControl.Simulated/Store.cs`, `Scan` reads every file of a checkout's folder.
  `Read` calls `Scan`, and `Changed` calls `Read`. `AddWorkingCopy`
  (`SimulatedRepository.cs`) writes every file of the commit. `MergeBase` walks the ancestry
  again for each pair of commits that both sides share.
- `EventStore.ReadAll` (`src/Salon.Engine/EventStore.cs`) reads and parses a whole log at each
  call.
- `Salon.slnx` lists what `dotnet build` builds. `Directory.Packages.props` gives every package
  version.

## What the figures show

- **The processor time, peak memory and elapsed time of a whole run** come from the job object,
  as `evidence.md` has them. They count `dotnet test`, the test runner and the test host
  together, and do not say where the time went.
- **The time by test class** is the sum of the elapsed time of each test, from a run with one
  test collection at a time. The sum holds waits for the disk and timers as well as processor
  time, and leaves out work between tests. It ranks classes and does not give processor seconds
  for a class.
- **The sampled processor profile** counts where a processor was at each sample, kernel time of
  file work included. It shows methods and the code that owns them. It does not show what was
  allocated, what the virus scanner did in its own process, or how long a thread waited.
  Sampling costs something itself, so no total is taken from the profiled run.

## The stop rule

The rule is set before anything is measured: **no mend is made where no single shared cause
accounts for at least 10% of the sampled processor time of the run of `Salon.Engine.Tests`.**

- A cause is one piece of work that one mend would stop doing, or do more cheaply, and that tests
  of several classes pay for. Its share is that of the samples whose stack is in the work that the
  mend would remove, not in all that calls the work.
- A kind of work that many causes add up to, such as garbage collection, JIT or file work, is not
  a cause by itself.
- The reason for 10%: three runs of the suite ranged over 6% (473.2 to 503.7 s, 30 December), so
  a smaller saving could not be told from the spread. 10% is about 50 processor seconds at each
  run of `test`.

## Decided

- The request (2026-12-31): "No test is removed, skipped, weakened or moved to another tier, and
  no check, filter or `ignores` in `docs/salon/salon.json` changes. This is not about choosing
  which tests to run."
- The request (2026-12-31): "If the mend shares something between tests, the plan says how one
  test is kept from affecting another."
- The request (2026-12-31): "A mend in product code changes no behaviour, and the existing tests
  show it." "A mend of the chosen cause," may be "in the test helpers or in the product code,
  wherever it is. A cause in the engine is worth more, since salon pays for it when running tasks
  too."
- The request (2026-12-31): "`RegisteredConstructionTests` stays. Its cost is already known and
  was accepted in SAL-PL-100."
- The request (2026-12-31): "The person will probably have to take the profile. If so, make it one
  script with exact commands that runs unattended and writes a short text summary to commit.
  Traces and dumps stay out of the repository."
- The request (2026-12-31): "The figures and what they show go into
  `docs/salon/manual/plugins/evidence.md`, under \"What verification costs\", with source, date,
  sample and commit. Add no new document."
- **SAL-PL-117f: Cause to mend.** Option d (cowtrix, 2027-01-01): "Stop". Leads to: Nothing is
  mended, and the record stays as the result

## The author's choices

- **The person takes the profile, as administrator.** No agent has a shell. A processor profile
  on Windows that counts only running threads and sees kernel time needs ETW, which needs an
  elevated shell. The profiler of `dotnet-trace` samples waiting threads too, so it would not show
  processor time.
- **A small program reads the trace.** `tests/TestCost/` holds a script and a console program that
  uses `Microsoft.Diagnostics.Tracing.TraceEvent`. The `build` check compiles the program, so
  that the person does not run code that was never built. The package is referenced by the
  program alone.
- **The program goes again.** `SAL-PL-117j` removes `tests/TestCost/` after the last
  measurement, so that no later `build` check pays for it. The record names the commit that holds
  it.
- **The summary goes into `evidence.md`.** The script writes each summary under a heading of
  `evidence.md`, so no new document is needed.
- **The first measurement waits on `SAL-PL-115e`.** `SAL-PL-115b` changes how the engine reads
  conversation logs. A profile taken before could name a cause that is about to be replaced.
- **The two sides of the saving are measured in one sitting.** `SAL-PL-117h` measures the commit
  before the mend and the commit with the mend, in turn, by the same script on the same machine.
  The two differ only by the mend, whatever else lands on the branch. The first measurement is
  set beside them, and is not the "before" of the saving.
- **What is shared between tests stays unchangeable.** A mend that shares something between tests
  shares only what no test can write to, or keys a cache by everything that can differ. Each test
  keeps its own folders, source control, clock and singletons that hold state.
- **The older figure is not explained.** `docs/salon/plans/test_tiers_plan.md` gives 12 s
  elapsed for the whole first tier on 29 November 2026. The plan measures no old commit, because
  the request asks where the time goes now.

## Open

- What the time goes to. What follows is found by reading alone, and is suspicion until the
  profile bears it out: the provider built and validated at each `TestEngine.Of`, the files that
  the simulation reads for each status and writes for each working copy, the cost of `MergeBase`
  on a long history, the folders made and removed for each test, and the whole log read at each
  `EventStore.ReadAll`. `SAL-PL-117c` measures, and `SAL-PL-117d` confirms or rules out each.
- Whether the package restores and builds with warnings as errors. `SAL-PL-117a` finds out.
- Whether the test runner takes the setting for one collection at a time, and whether the profile
  names the runtime's garbage collector. `SAL-PL-117c` finds out. The script says where either
  did not work.

## Steps

- [x] [[a]] {by SAL-TK-1234; large} **Engine test cost script.** A script `tests/TestCost/measure.ps1` and a console program `tests/TestCost/TestCost.csproj` are added, and `Salon.slnx` lists the program. The script takes a label, one or two checkouts of the repository and the path of `evidence.md`. The script runs unattended, refuses at its start a shell that is not elevated, and stops with the failing command where a command fails. For each checkout the script runs `dotnet build -m:6`, then measures `dotnet test tests/Salon.Engine.Tests --no-build` with the filter of the `test` check, read from `docs/salon/salon.json`, three times, taking two checkouts in turn. The measuring code is that of "How to measure" in `docs/salon/plans/done/SAL-PL-100-construction-guard-trial-and-test-cost.md`, unchanged. The script then makes one run with one test collection at a time and a TRX logger, and says that the class figures are not to be used where the tests' summed durations exceed the elapsed time. The script then makes one run under an ETW session with CPU samples, image loads, processes and the runtime's method events, and the program summarises the samples of the processes that the run started. The script appends one summary under the heading "Figures taken for SAL-PL-117" of `evidence.md`, and keeps traces and TRX files in a folder under the machine's temporary folder. The summary holds: the `MEASURED` lines; the date, the commit and changed files of each checkout, processors, memory, the drives of the checkout and of the temporary folder, and whether the virus scanner's real-time protection was on; the number of tests by outcome; each class with at least 1% of the summed time with its number of tests, and one line for the rest; the sampled seconds of the test host and of the other processes; a table of owner against kind of work; the 40 methods of salon and of the test helpers with the largest share of samples in or below them, each once for a sample, with the main callers of the first ten; the 25 methods with the largest share of their own; and the share of samples with no method name. The owner is the innermost frame of `Salon.Engine`, `Salon.Core`, `Salon.SourceControl.Simulated`, another project of `src`, a test class (a type of the test project whose name ends in `Tests`) or a test helper (any other type of the test project), and otherwise the test runner and runtime. The kind is garbage collection, JIT, JSON, file system (kernel file and filter drivers included) or other. With two checkouts the script also names each test whose outcome differs between them, and each test that only one of them has. No summary holds a path of the machine beyond the drive letters. The step adds no test: the `build` check compiles the program, the review reads the script, and `SAL-PL-117c` runs both.
  - Files: `tests/TestCost/**`, `Salon.slnx`, `Directory.Packages.props`
  - Same file: `tests/TestCost/` is a new folder of this plan's own, which steps of other open plans cover only by the pattern `tests/**` and have no work in. In `Salon.slnx` and `Directory.Packages.props` this step adds one line each, and a merge settles neighbouring edits.
- [x] [[b]] {after a; gate} **Test cost script lands.** The person merges the script and the program, which run as administrator on the person's machine.
  - Read: account of SAL-PL-117a
- [x] [[c]] {after b, SAL-PL-115e; human} **Profile the engine tests.** Stop salon's server or pause the repository, and close what else uses the processor. In the repository's folder run `git worktree add ..\salon-measure sal/pl-117`. In `..\salon-measure` check that `src\Salon.Engine\ConversationLogs.cs`, which `SAL-PL-115b` adds, is there; where the file is missing, run `git merge main` first. Open PowerShell as administrator in `..\salon-measure`, run `Set-ExecutionPolicy -Scope Process Bypass`, then `.\tests\TestCost\measure.ps1 -Label first -Tree . -Record docs\salon\manual\plugins\evidence.md`. Read the summary that the script appended. Run `git commit -am "[SAL-PL-117c measurements] Processor time of the engine tests by class and method"`, return to the repository's folder, run `git worktree remove ..\salon-measure`, and mark the step done. Where the script fails or the summary says that a part did not work, use Fail step and give the message.
- [x] [[d]] {after c; by SAL-TK-1290} **Record where the time goes.** From the summary that `SAL-PL-117c` committed, `docs/salon/manual/plugins/evidence.md` gains, under "What verification costs", where the processor time of `Salon.Engine.Tests` goes: by test class with the number of tests, and by the code that owns it and kind of work, each with source, date, sample and commit, and with what each figure can and cannot show as "What the figures show" of this plan has it. The record says of each suspicion under "Open" of this plan whether the profile bears the suspicion out. The record lists the three largest candidate causes as cause 1, 2 and 3, each with the share of the samples that a mend would remove and how the share was read from the profile, the code concerned, the mend proposed, and what would keep one test from affecting another. The record applies "The stop rule" of this plan and says on one line that starts `**Stop rule.**` whether the rule is met and why. The record marks each of the three mends **Proposed**. The step corrects the statements of the section that the figures overtake. The step also brings the opening of the page into step: the line that dates the record, the sentence under the mark **Proposed** that says the document proposes nothing, and the sentence that says where the raw figures of runs are, which "Figures taken for SAL-PL-117" now holds too. The step changes no code.
  - Files: `docs/salon/manual/plugins/evidence.md`
  - Same file: steps of other open plans cover this page only by the pattern `docs/salon/manual/**` and write what their own features do. This step writes only the opening of the page, above its first section, and under "What verification costs".
- [x] [[e]] {after d; gate} **Causes of test time land.** The person merges the figures and reads the candidate causes.
  - Read: added lines holding `**Stop rule.**`
  - Read: `docs/salon/manual/plugins/evidence.md`, "What verification costs"
  - Read: account of SAL-PL-117d
- [x] [[f]] {at e; choice} **Cause to mend.** Which of the recorded causes is mended?
  - a) Cause 1 | The mend step takes the first cause of the record | Reverting one change
  - b) Cause 2 | The mend step takes the second cause of the record | Reverting one change
  - c) Cause 3 | The mend step takes the third cause of the record | Reverting one change
  - d) Stop | Nothing is mended, and the record stays as the result | Nothing: a mend can be asked for later
- [ ] [[g]] {after f; large} **Mend the chosen test cost.** The step mends the cause that `SAL-PL-117f` chose, as the record of `SAL-PL-117d` in `docs/salon/manual/plugins/evidence.md` describes the cause, in the product code or the test helpers, wherever the cause is. Where `SAL-PL-117f` chose to stop, the step changes no code, still ticks `SAL-PL-117g` with `plan_step`, since salon fails a step that changes nothing, and says in its account that nothing was mended. `tests/Salon.Host.Tests` and `tests/Salon.Eval.Tests` compile some of the helpers of `tests/Salon.Engine.Tests`, so a mend of the helpers holds in both projects too: each project links any new file that a linked file needs, and what is shared between tests keeps one test from affecting another there as well. No test is removed, skipped, weakened or moved to another tier. A mend in `src/` changes no behaviour, and the existing tests pass unchanged in what they assert. A mend that shares something between tests keeps to "What is shared between tests stays unchangeable" of this plan, and the step's account says what is shared and why no test can change it for another. A mend that keeps a result for later adds a test, in the first tier, that fails where the kept result is used after what the result came from has changed. The step's account names every file that the step changed.
  - Files: `src/**`, `tests/**`
  - Same file: `SAL-PL-115a`, `SAL-PL-115b` and `SAL-PL-115c` change files under `src/` and `tests/`, and have landed, since `SAL-PL-117c` waits on `SAL-PL-115e`. Other open plans list these folders for other work. The folders are listed whole because the files that follow from a mend depend on the cause, and this step keeps to the code of one cause.
- [ ] [[h]] {after g; human} **Measure before and after the mend.** Where `SAL-PL-117f` chose to stop, mark the step done. Otherwise stop salon's server or pause the repository, and close what else uses the processor. In the repository's folder run `git log sal/pl-117 --grep "SAL-PL-117g" --format="%h %p %s"`. `<after>` is the first hash of the newest line, and `<before>` is the parent hash of the oldest line. Run `git worktree add --detach ..\salon-before <before>`, `git worktree add --detach ..\salon-after <after>` and `git worktree add ..\salon-measure sal/pl-117`. Run `git diff --stat <before> <after> -- src tests Salon.slnx Directory.Packages.props`, which is to list only files that the account of `SAL-PL-117g` names. Where the command lists other files, run `git -C ..\salon-before checkout --detach <after>`, then put each file of the mend back with `git -C ..\salon-before checkout <before> -- <file>`, deleting a file that the mend added. Open PowerShell as administrator, run `Set-ExecutionPolicy -Scope Process Bypass`, and from `..\salon-measure` run `.\tests\TestCost\measure.ps1 -Label saving -Tree ..\salon-before,..\salon-after -Record docs\salon\manual\plugins\evidence.md`. In `..\salon-measure` run `git commit -am "[SAL-PL-117h measurements] Engine tests before and after the mend"`. Return to the repository's folder, remove the three worktrees with `git worktree remove --force`, and mark the step done.
- [ ] [[j]] {after h; small} **Record the saving, drop the script.** Under "What verification costs", `docs/salon/manual/plugins/evidence.md` gives the processor time, peak memory and elapsed time before and after the mend (medians of three, with ranges), set beside the first measurement, with source, date, sample and both commits, the number of tests on each side and each test that differs, and the profile's share of the mended work on each side. A saving within the spread between runs is recorded as not shown. Where nothing was mended, the record says that nothing was, and why. The mend that was made loses the mark **Proposed**, the other mends keep the mark, and the opening of the page is brought into step with both, as `SAL-PL-117d` did. The step removes `tests/TestCost/`, the program's line of `Salon.slnx` and the package's version in `Directory.Packages.props`, and the record names a commit that holds the script.
  - Files: `docs/salon/manual/plugins/evidence.md`, `tests/TestCost/**`, `Salon.slnx`, `Directory.Packages.props`
  - Same file: steps of other open plans cover `evidence.md` and `tests/TestCost/` only by the patterns `docs/salon/manual/**` and `tests/**`. This step writes only the opening of the page, above its first section, and under "What verification costs", and otherwise removes only what `SAL-PL-117a` added.
- [ ] [[k]] {after j; gate} **Test cost mend and saving land.** The person merges the mend, where there is one, with the figures before and after.
  - Read: `docs/salon/manual/plugins/evidence.md`, "What verification costs"
  - Read: account of SAL-PL-117g
  - Read: account of SAL-PL-117j
