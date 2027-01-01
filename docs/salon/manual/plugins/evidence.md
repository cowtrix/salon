# Evidence for composing salon with plugins

**Recorded 28 December 2026, with figures and a decision added on 30 December, and figures and
proposed mends on 1 January 2027.** Facts that work on [the design](design.md) starts from: what
enforces salon's boundaries, what its checks and suites read, and what verification costs. This
records evidence, [the decision on the compiler check](#the-decision) and
[three candidate mends of what the engine's tests cost](#the-three-largest-candidate-causes). It
does not recommend narrower verification.

Each finding carries a mark:

- **Established**: read in the code at the path named.
- **Measured**: taken from a run, with its source, date and sample.
- **Proposed**: suggested and not made. What this document proposes is
  [three mends](#the-three-largest-candidate-causes), none of which changes what is verified.

No build or test was run for what was read in the code. The findings that come from runs are
those of [The compiler check, tried](#the-compiler-check-tried) and of
[What verification costs](#what-verification-costs), with the raw figures of 30 December under
[Figures taken for SAL-PL-100](#figures-taken-for-sal-pl-100) and of 1 January under
[Figures taken for SAL-PL-117](#figures-taken-for-sal-pl-117).

## What enforces each boundary, and what it does not see

| Boundary | Enforced by | Known gap | Mark |
|---|---|---|---|
| `Salon.Core` does no I/O and reads no clock | `tests/Salon.Core.Tests/ArchitectureTests.cs` with `ForbiddenApiScanner.cs`, over assembly metadata | A hand-kept list of types and members | Established |
| Registered things are made only at their registration | `tests/Salon.Engine.Tests/RegisteredThingsSourceTests.cs`, by text patterns over `src` | The provider gap is closed: the pattern takes every shipped adapter's providers. A `new(...)` whose type is written neither after `new` nor at the declaration is not seen, nor a construction through a `using` alias. The compiler check, two rows down, closes this for constructions in `.cs` files; in `.razor` files it stays | Established |
| The clock is taken from a registration | The same tests | Only the reads they name | Established |
| What a class needs is constructed only at its registration, however the type is written in a `.cs` file | `tests/Salon.Engine.Tests/RegisteredConstructionTests.cs`, the compiler check, by the constructor Roslyn resolves in each project of `src` | Constructions of six kinds only: command runner, provider, source control, queue, data folder and spending limit. The text scan alone holds the clock reads, `SalonHome.Root`, `IServiceProvider` and `.razor` files. It runs no source generator | Established |
| Provider names stay in the adapter and its registration | `tests/Salon.Engine.Tests/ConversationArchitectureTests.cs` | Product names are kept by hand | Established |
| The engine starts processes through the command runner, save in named files | `tests/Salon.Engine.Tests/ProcessSourceTests.cs`, by text patterns | A hand-kept list of allowed files | Established |

- **Established: the list of forbidden APIs is incomplete.**
  `ForbiddenApiScanner.cs` lacks, for example, `Environment.CurrentDirectory`,
  `Environment.GetFolderPath`, `Console`, `Thread.Sleep`, `FileSystemWatcher` and
  `RandomNumberGenerator`. A text search of `src/Salon.Core` found no use of these. It is a gap
  in the guard and not a breach. The same scanner guards `Salon.Mock`
  (`tests/Salon.UI.Tests/MockTests.cs`) and `Salon.UI` (`tests/Salon.UI.Tests/PageTests.cs`).
- **Established: no shipped provider is outside the construction scan.** The gap is closed:
  the pattern is built from every concrete `IAgentProvider` class in the adapter assembly of
  each shipped registration, and a registration that yields none fails the test.
  `CodexProvider` is made in `src/Salon.Providers.Codex/CodexRegistration.cs`, which is
  excepted, and no other construction of it is in `src`.
  `tests/Salon.Providers.Codex.Tests/CodexContractTests.cs` makes one, which the scan does not
  read. The tests' own comment says the scan does not see a `new(...)` whose type is written
  neither after `new` nor at the declaration.
- **Established: other reads of time are outside the rule.** The scan looks for
  `TimeProvider.System` and `DateTimeOffset.Now` or `UtcNow`, which is what `AGENTS.md`
  names. `DateTime.UtcNow` is read in `Folders.cs`, `BrowserProfile.cs`, `TaskArchive.cs` and
  `TaskListing.cs` in `src/Salon.Engine`, in `src/Salon.SourceControl.Git/GitProcess.cs` and in
  `src/Salon.Cli/TaskLauncher.cs`. `src/Salon.Host/FolderTaskFeed.cs` reads
  `Environment.TickCount64`, and many files use `Stopwatch`. None breaks the rule as written.
- **Established: provider names.** They come from the shipped registrations and their
  adapters' assemblies, plus a hand-kept `ProductNames` dictionary.
- **Established: process starts.** `ProcessSourceTests` reads the engine's source and allows
  whole files by name. A start spelled another way than its patterns is not seen.
- **Established: no analyser enforces these.** No banned-API list, analyser reference or
  `.targets` file was found. `Directory.Build.props` makes warnings errors.
  `Salon.Engine.Tests` alone references `Microsoft.CodeAnalysis.CSharp`, whose version
  `Directory.Packages.props` gives, for the compiler check in `RegisteredConstructionTests`:
  a test, and not an analyser in the build.

`AGENTS.md` lists further invariants, some with tests of their own. They were not reviewed
for gaps here.

## The compiler check, tried

**Measured.** Source: runs of `RegisteredConstructionTests` and
`RegisteredThingsSourceTests` in `tests/Salon.Engine.Tests/`, 28 December 2026, on commit
`cdfd3def7254` with the changes of the task that added the compiler check (SAL-TK-1103) on
top of it.

The compiler check compiles the `.cs` files of each project of `src` with Roslyn and reads
the constructor the compiler resolved for each object creation. It covers the text scan's
six constructed kinds and shares the scan's list of excepted files. It runs no source
generator and does not read `.razor` files.

### The example forms

Each example outside an excepted file was compiled by the compiler check, and its text was
given to the scan.

| Form | Compiler check | Text scan |
|---|---|---|
| Direct: `var queue = new ResourceQueue(…)` | Rejects | Finds |
| Target-typed in a `return` of a method's block body | Rejects | Does not find |
| Target-typed assignment to a field declared elsewhere | Rejects | Does not find |
| Target-typed argument | Rejects | Does not find |
| Through a `using` alias: `new Waiting(…)` | Rejects | Does not find |
| Unrelated type of the same short name: `new DataFolder()` and a target-typed one | Allows | Finds both, and would fail for them |

The compiler check allows a construction in a file excepted for its kind, and rejects it in
a file excepted only for another kind.

### On `src`

Before exceptions:

- **The compiler check** found 15 constructions: 6 of a spending limit (5 of them
  target-typed, in `Factories.cs`), 3 of a provider, 2 of a data folder, 2 of a queue, 1 of
  a command runner and 1 of source control.
- **The text scan** found 23 matches: the same 15 constructions, and 8 that are not
  constructions (4 of `IServiceProvider`, 2 of `TimeProvider.System` and 2 of
  `SalonHome.Root`).

**What only one of them found.** The compiler check found nothing that the scan did not.
The scan alone found the 8 matches that are not constructions, which the compiler check
does not look for. After exceptions, neither found a breach.

Every object creation that the compiler check read resolved to a constructor, or made a
type parameter or a delegate. None needed a Razor component.

**Established.** A scan of built assemblies, in the manner of
`tests/Salon.Core.Tests/ForbiddenApiScanner.cs`, was not tried.

### The decision

**Decision.** Keep the compiler check, `RegisteredConstructionTests`, beside the whole text scan, because it reports forms the scan misses at a small cost. It rejects a target-typed `new` in a `return` statement, in an assignment to a field declared elsewhere and as an argument, and a construction through a `using` alias, and it allows an unrelated type of the same short name that the scan would fail. Run alone it took 9.3 processor seconds, 392 MiB peak and 8.6 s elapsed against the scan's 1.8 s, 148 MiB and 1.5 s; the 7.5 processor seconds more are small beside the 789.2 of the `test` command without it. Within `Salon.Engine.Tests` its processor and elapsed time were within the spread between runs, while the suite's peak memory rose from 538 to 744 MiB (medians of three runs, 30 December 2026, commit `ced17c8af035`; peak memory of the whole `test` command with the check was not measured). On `src` it found no construction that the scan missed and no breach, which is no reason to remove it: the guard is for the breach not yet written.

The figures are set out under [What the compiler check costs](#what-the-compiler-check-costs).

## Hidden inputs of the checks and the suites

### A test reads paths that the check ignores

**Established.** `docs/salon/salon.json` gives `build`, `test` and `process` a list of
`ignores` that holds several documentation paths. A change to those alone may skip `test` or
[carry an earlier pass](../workflows.md#a-checks-ignores). But
`Every_path_it_names_is_in_the_repository` in `tests/Salon.Core.Tests/AgentsFileTests.cs`
asserts that each path named in `AGENTS.md` exists. Several are ignored paths, such as
`docs/salon/plans/test_tiers_plan.md`, `docs/salon/design.md` and
`docs/salon/catalogue.json`. Moving or deleting one could therefore pass, and fail at a later
full run. No recorded case of this was found in the documents under `docs/`.

### Project references do not show every input

**Established.**

- Tests in the Core, Engine, Host and UI test projects read source text across the repository,
  as the Engine scans above do.
- `PromptTests` in `Salon.Core.Tests` reads `src/Salon.Engine/Templates`.
- `DocsWorkflowTests` in `Salon.Engine.Tests` reads the real `docs/salon/salon.json`.
- Test projects compile files of one another by link, and both provider suites compile
  `tests/Shared/AdapterContractTests.cs`.

Choosing suites by project reference alone would miss failures that come through these.

### How far project references reach

**Established**, worked out by hand from the project files: how many of the 8 test projects
reach each `src` project by project reference, directly or through another.

| `src` project | Test projects |
|---|---|
| `Salon.Core` | 8 |
| `Salon.Providers.Abstractions` | 6 |
| `Salon.SourceControl.Abstractions` | 5 |
| `Salon.Engine`, `Salon.UI`, `Salon.Mock`, `Salon.Tools.Mcp`, `Salon.Providers.ClaudeCode`, `Salon.Providers.Codex`, `Salon.SourceControl.Git`, `Salon.SourceControl.Simulated` | 4 each |
| `Salon.Host`, `Salon.Cli`, `Salon.Eval`, `Salon.Providers.Fake` | 3 each |
| `Salon.Launcher`, as a build-order reference only | 2 |

`Salon.Cli` is the hub: the Engine, Eval and Host test projects reference it.

## What verification costs

### Processor time of a check

**Measured.** Source: `checkResult` events in `docs/salon/tasks/20261228-*/events.jsonl`,
fields `name`, `exitCode`, `processorMs` and `peakMemoryMb`, as the logs stood on
28 December 2026. They were counted for the task that asked for this document (SAL-TK-1080)
and not recounted while writing it: git ignores the logs (`docs/salon/.gitignore`), so a
checkout does not hold them.

| Check | Passing runs | Median processor seconds | Range |
|---|---|---|---|
| `build` | 35 | 306 | 262 to 399 |
| `test` | 30 | 898 | 746 to 1,151 |

Four further runs of `test` failed and are left out.

**Established.** `test` runs after `build`, and its command in `docs/salon/salon.json` may
build again. How much of its cost is building was
[not established](#the-test-command-with-and-without-its-build). Do not subtract the `build`
figure from the `test` figure.

**Measured.** The medians for 25 and 27 December, with their samples, are in
[What costs us today](design.md#what-costs-us-today). No cause for the rise over these days was
established. It may come from more tests or a busier machine.

These figures, and those for 25 and 27 December, come from salon's task logs on a shared
machine. Those of 30 December below come from a machine with salon stopped, so a difference
between the two is not a saving.

### How the figures of 30 December were taken

**Measured.** Source of the figures of 30 December in the parts that follow: the lines under
[Figures taken for SAL-PL-100](#figures-taken-for-sal-pl-100), taken on 30 December 2026 at
commit `ced17c8af035`. That part also says what the machine was and what else ran. The lines
were taken with the script of the plan's
[How to measure](../../plans/done/SAL-PL-100-construction-guard-trial-and-test-cost.md#how-to-measure),
which counts a command and everything it starts by a Windows job object, as salon counts a
check. Peak is peak committed memory. Each figure is the median of three runs, with the range in
brackets, save where it says otherwise.

### The `test` command with and without its build

**Measured.** The command is that of `test` in `docs/salon/salon.json`, with
`RegisteredConstructionTests` left out.

| Run | Processor seconds | Peak MiB | Elapsed seconds |
|---|---|---|---|
| With its build | 789.2 (788.6 to 796.5) | 1,236 (1,134 to 1,291) | 142.3 (139.3 to 143.6) |
| With `--no-build` | 810.2 (809.6 to 827.2) | 1,795 (1,639 to 1,803) | 90.0 (87.2 to 91.2) |

**This method did not establish the share of `test` that is building.** The share, as the
difference between the two over the run with its build, is (789.2 − 810.2) / 789.2 = −2.7%, or
−21.0 processor seconds. All three pairs of runs, taken in turn, came out negative: −13.7,
−38.6 and −20.4 s.

Elapsed time does differ: a median of 142.3 s with the build and 90.0 s without it. This is
elapsed time, and not a share of processor time.

Each run with a build followed a complete `dotnet build` of the same tree, so these runs show
the cost of a build with nothing changed, not of a clean one. The one figure for a clean tree
is the single `dotnet build -m:6` run: 276.4 processor seconds, 1,702 MiB peak and 27.1 s
elapsed, a sample of one.

Build processes left over from an earlier run do not explain the result: `Directory.Build.rsp`
and `Directory.Build.props` turn off reused build nodes and the shared compiler. A possible
explanation, not established, is that suites running at once cost more processor time: the
medians of the eight suites run alone add up to 719.4 s, against 810.2 s for the command that
runs them together without a build. Nothing measured establishes the cause.

**Measured.** The elapsed time of the first tier has risen.
[The test tiers plan](../../plans/test_tiers_plan.md) records it on 29 November 2026 as 4,219
tests in 12 seconds, in its status paragraph and at A4. That plan says the figure is its own and
was not measured again by a reader. On 30 December 2026 the `test` command with `--no-build` took
a median of 90.0 seconds elapsed, and `Salon.Engine.Tests` run alone, without the compiler check,
took [a median of 71.3 seconds](#what-the-compiler-check-costs), each over three runs. The two
dates were not measured by the same method. The filter differs too: the later one also leaves out
`Tier=flaky`, as well as `RegisteredConstructionTests`. The number of tests on 30 December was not
recorded. The cause of the rise is not established.

### Elapsed time by suite

**Measured.** Source: the log of `20261228-1058-assembled` (SAL-TK-1073), check attempt 2,
28 December 2026. One passing run of `test`.

| Test project | Printed duration |
|---|---|
| `Salon.Engine.Tests` | 85 s |
| `Salon.UI.Tests` | 55 s |
| `Salon.Host.Tests` | 29 s |
| `Salon.Eval.Tests` | 9 s |
| `Salon.Core.Tests` | 4 s |
| `Salon.Providers.ClaudeCode.Tests`, `Salon.Providers.Codex.Tests`, `Salon.Tools.Mcp.Tests` | under 1 s each |

These are elapsed times of suites that may overlap on a loaded machine. They are not
processor time.

### Processor time by suite

**Measured.** Each test project run by itself with `--no-build` and the filter of `test`.

| Test project | Median processor seconds | Range |
|---|---|---|
| `Salon.Engine.Tests`, without the compiler check | 485.4 | 481.1 to 491.0 |
| `Salon.UI.Tests` | 105.7 | 98.8 to 106.3 |
| `Salon.Host.Tests` | 105.5 | 103.5 to 107.5 |
| `Salon.Core.Tests` | 12.6 | 12.5 to 12.8 |
| `Salon.Eval.Tests` | 6.2 | 5.9 to 6.3 |
| `Salon.Providers.ClaudeCode.Tests` | 1.5 | 1.4 to 1.5 |
| `Salon.Providers.Codex.Tests` | 1.3 | 1.2 to 1.3 |
| `Salon.Tools.Mcp.Tests` | 1.2 | 1.2 to 1.3 |

### What the compiler check costs

**Measured.** Alone, each test class of `Salon.Engine.Tests` was run by itself with
`--no-build`, its examples included.

| Alone | Processor seconds | Peak MiB | Elapsed seconds |
|---|---|---|---|
| Text scan, `RegisteredThingsSourceTests` | 1.8 (1.6 to 1.8) | 148 (147 to 148) | 1.5 (all three) |
| Compiler check, `RegisteredConstructionTests` | 9.3 (9.2 to 9.4) | 392 (391 to 392) | 8.6 (8.4 to 8.7) |
| Difference of the medians | 7.5 | 244 | 7.1 |

Both include starting `dotnet test` and the test host, so the difference between them is closer
to what the check adds than either figure.

| `Salon.Engine.Tests` | Processor seconds | Peak MiB | Elapsed seconds |
|---|---|---|---|
| Without the compiler check | 485.4 (481.1 to 491.0) | 538 (502 to 540) | 71.3 (70.9 to 72.8) |
| With it | 495.3 (473.2 to 503.7) | 744 (739 to 759) | 73.5 (67.8 to 76.8) |
| Difference of the medians | 9.9 | 206 | 2.2 |

The ranges of processor time overlap, as do those of elapsed time: those two differences are
within the spread between runs. The ranges of peak memory do not overlap.

### Where the processor time of the engine's tests goes

**Measured.** Source of every figure in this part: [Run first, 2027-01-01](#run-first-2027-01-01),
taken on 1 January 2027 at commit `930bd0ddf569` for the
[plan on this cost](../../plans/SAL-PL-117-engine-test-processor-time.md). The run is of
`Salon.Engine.Tests` with the filter of `test` and `--no-build`, the compiler check included. Of
4,311 tests, all passed.

Three whole runs took a median of 480.0 processor seconds (474.5 to 482.7), 71.6 s elapsed (63.4
to 73.0) and 763 MiB peak (746 to 790). These count `dotnet test`, the test runner and the test
host together, and do not say where the time went. The median of 30 December,
[495.3 s](#what-the-compiler-check-costs), is of another commit and its range overlaps this one,
so the two show neither a saving nor a loss.

#### By test class

The sample is one run with one test collection at a time: the durations of its 4,311 tests add up
to 573.9 s, against 576.2 s elapsed. A duration holds waits for the disk and for timers as well
as processor time, and leaves out work between tests. The figures rank classes and give no
processor seconds for a class.

| Test class | Summed seconds | Share of the sum | Tests |
|---|---|---|---|
| `LandingQueueTests` | 17.6 | 3.1% | 45 |
| `ToolsTests` | 13.0 | 2.3% | 80 |
| `PlanBudgetTests` | 13.0 | 2.3% | 33 |
| `SpecialistToldTests` | 12.2 | 2.1% | 10 |
| `InterveningTests` | 11.9 | 2.1% | 60 |
| `PlanCarryTests` | 11.3 | 2.0% | 51 |
| `EscalationTests` | 10.8 | 1.9% | 30 |
| `OwnerNewsTests` | 10.0 | 1.7% | 28 |
| `ConversationHostRunTests` | 9.9 | 1.7% | 35 |
| `DeskProposalTests` | 9.9 | 1.7% | 57 |
| The 285 classes with under 1% each | 355.5 | 61.9% | 3,506 |

Fourteen more classes, each with 1.0% to 1.5%, are in the
[raw figures](#tests-and-classes). The time is spread: no class has more than 3.1%, and the
classes with under 1% each have 61.9% together.

#### By owner and kind of work

The sample is one further run, with a processor sample every millisecond: 517.4 sampled seconds,
513.2 of them in the test host, and every share here is of all of them. Sampling costs something
itself, so no total is taken from this run. No event was lost, and 5.7% of the samples have no
method name. Garbage collection was told from the rest of the
runtime. The profile was read from the trace a second time with a mended
`tests/TestCost/Samples.cs`, as the script that took the run did not recognise salon's modules.

The owner is the innermost frame of salon or of the test project on the stack. A test class is a
type of that project whose name ends in `Tests`, and a test helper is any other type of it. "File
system" is the kernel's file systems and filter drivers, Defender's filter among them, and also
.NET's own file calls, such as `File`, `FileStream` and `Directory`.

| Owner | Garbage collection | JIT | JSON | File system | Other | All |
|---|---|---|---|---|---|---|
| `Salon.Engine` | 0.5% | 0.3% | 0.4% | 31.2% | 7.0% | 39.4% |
| `Salon.Core` | 0.6% | 0.3% | 2.8% | 0.1% | 3.2% | 6.9% |
| `Salon.SourceControl.Simulated` | 0.5% | 0.0% | 0.0% | 24.9% | 3.3% | 28.7% |
| Another project of `src` | 0.1% | 0.1% | 0.0% | 2.8% | 0.7% | 3.6% |
| Test class | 0.1% | 1.0% | 0.0% | 0.7% | 3.6% | 5.4% |
| Test helper | 0.1% | 0.0% | 0.0% | 6.8% | 0.8% | 7.7% |
| Test runner and runtime | 0.4% | 2.2% | 0.0% | 0.1% | 5.5% | 8.2% |
| All | 2.2% | 3.9% | 3.1% | 66.6% | 24.2% | 100.0% |

The profile shows where the processors were, the kernel's file work included. It does not show
what was allocated, what Defender did in its own process, or how long a thread waited. The 66.6%
for the file system is a kind of work that many causes add up to, and no cause by itself. Nor is
an owner's sum.

The [list of methods](#profile) counts the samples in or below each method, so its shares nest
and overlap. It ends at 3.1%: a method that is not on it has at most about that share, and an
inlined method shows under its caller. The largest entries,
`Driver.Work.DriveAsync` (28.3%), `TakingInAsync` (25.8%) and `WatchAsync` (21.5%), hold the
drive of a task and are not causes. The callers listed for the first two run against the code,
where `DriveAsync` calls `TakingInAsync` and that calls `WatchAsync`. These are stacks of
continuations run on top of one another, so 21.5% is not what the watching costs.

#### What was suspected

The plan's suspicions were found by reading alone.

| Suspicion | What the profile says |
|---|---|
| The provider built and validated at each `TestEngine.Of` | Not borne out as a large cost. `TestEngine.Of` is not on the list, so it has at most about 3.1%. The test helpers' work that is not file work is 0.9% in all (0.8% other and 0.1% garbage collection). The profile does not give its own share |
| The files that the simulation reads for each status | Borne out. `Store.Changed`, which finds what a checkout has changed, has 7.3%, and `Store.Scan`, all reading of folders, 11.4% |
| The files that it writes for each working copy | Borne out, below 10%. `SimulatedRepository.AddWorkingCopy` has 5.6%, and `Store.WriteTree`, for every tree it writes, 7.8% |
| The cost of `MergeBase` on a long history | Not borne out. It is not on the list: at most about 3.1% |
| The folders made and removed for each test | Borne out, below 10%. `TempFolder.Remove` has 5.8%. The constructor of `SimulatedTestRepo` has 3.5%, which is also the first files and commit |
| The whole log read at each `EventStore.ReadAll` | Not borne out. It is not on the list: at most about 3.1% |

#### The three largest candidate causes

The order is by the share that the profile shows a mend would remove, and then by the most it
could remove. For causes 2 and 3 the profile shows only an upper bound.

**Proposed: cause 1, the simulation reads a folder twice to commit it.**

- **Share:** shown, 4.1%.
- **How read:** from the callers of `Store.Scan` and `Store.Read`. `CommitMainCheckout` scans
  through `Store.Changed` and then again itself: the second scan is 30.8% of `Store.Scan`'s
  11.4%, or 3.5%. `CommitAll` likewise reads twice: its own call of `Store.Read` is 6.5% of that
  method's 9.4%, or 0.6%. Together, 4.1%, which is what the mend stops doing.
- **Code:** `SimulatedSourceControl.CommitMainCheckout` and `SimulatedRepository.CommitAll`, and
  what they call in `src/Salon.SourceControl.Simulated/Store.cs`.
- **Mend:** each commit reads the folder once, and both the check that something has changed and
  the commit's tree use what that reading found. What is committed, and what is refused as
  unchanged, stay the same.
- **One test and another:** what is read lasts for one commit and is not shared between tests.
  The code is in `src`, and no helper that another test project compiles changes.

**Proposed: cause 2, a folder is asked for again for each file written into it.**

- **Share:** upper bound, 7.8%.
- **How read:** all samples in or below `Store.WriteTree`. They include writing the files, which
  stays. The share of the folder calls alone is not in the summary. Those the mend would drop are
  made in `Store.Write`, which has 7.3% from all its callers. The summary does not tell whether
  `Write` was inlined into `WriteTree` in part of the run, so the bound given is the 7.8%.
- **Code:** `Store.WriteTree` and `Store.Write` in
  `src/Salon.SourceControl.Simulated/Store.cs`. `Write` calls `Directory.CreateDirectory` for
  the folder of every file, and `WriteTree` calls `Write` for every file of the tree.
- **Mend:** `WriteTree` makes each folder once and then writes its files. The same files and
  folders result.
- **One test and another:** the folders made are remembered for one call, and nothing is shared
  between tests. The code is in `src`, and no helper that another test project compiles changes.

**Proposed: cause 3, a test's folder is listed before it is removed.**

- **Share:** upper bound, 5.8%.
- **How read:** all samples in or below `TempFolder.Remove`. They include the deleting, which
  stays. What the listing alone costs is not known.
- **Code:** `tests/Salon.Engine.Tests/TempFolder.cs`, which lists every entry to clear read-only
  attributes.
- **Mend:** delete first, and list to clear the attributes only where the delete is refused.
- **One test and another:** nothing is shared: each removal is of the test's own folder, and a
  link is still not followed. `tests/Salon.Host.Tests` and `tests/Salon.Eval.Tests` compile the
  file, each by `<Compile Include="..\Salon.Engine.Tests\TempFolder.cs" Link="TempFolder.cs" />`.

These were weighed and not listed:

- **Reading a file's text only when it is asked for.** `Store.Scan` reads every file's text, also
  where only names are used, as in `Store.Ignored`. With reading on demand, a file that cannot be
  read would no longer fail an operation that does not use its text, and a mend in `src` may
  change no behaviour.
- **Keeping the parsed configuration** for the same text and registered providers.
  `ConfigLoader.Load` in `src/Salon.Engine/Setup.cs` has 4.7%, which includes finding and reading
  the file. That upper bound is below those of causes 2 and 3. Such a mend would also have to
  check that no caller can change the kept result.
- **Flushing logs to disk.** `EventStore.Append` has 7.4% and `PlanLog.Append` 4.9%, so the
  flushes in them are at most 12.3% together. The profile has no line for the flush itself. The
  product flushes so that a crash loses nothing, so a mend that drops the flush is not open.
- **Keeping files' texts from one status to the next** by size and write time. A test can set a
  file's write time, as `CopyToolTests` does, so such a key can miss a change.
- **Removing working copies.** `RemoveWorkingCopy` has 4.4%, below the upper bounds of causes 2
  and 3. A step works in a copy of real files, which have to be removed.

`RegisteredConstructionTests` stays, as decided, and is no cause.

#### The stop rule

[The plan's rule](../../plans/SAL-PL-117-engine-test-processor-time.md#the-stop-rule) is that no
mend is made unless a single shared cause accounts for at least 10% of the sampled processor time.

**Stop rule.** Not met: no single mend is shown to remove 10% of the sampled processor time, as the most shown is 4.1% (cause 1); the figures above 10% are not what one mend removes (all reading of folders, 11.4%; the two `Append` methods that flush to disk, 12.3% together).

### Not measured

- How much of their upper bounds causes 2 and 3 of the
  [three mends](#the-three-largest-candidate-causes) would remove, and what flushing to disk
  costs.
- The share of `test` that is building: the runs with and without `--no-build` gave −2.7%, so
  [that method](#the-test-command-with-and-without-its-build) did not establish it.
- The processor time, peak memory and elapsed time of the full `test` command with the compiler
  check. It was measured only without it.
- What the reference to `Microsoft.CodeAnalysis.CSharp`, or the build-order reference of
  `Salon.Engine.Tests` to `Salon.Launcher`, adds to a build.
- Any failure that a narrower choice of checks or suites would have missed.

## Figures taken for SAL-PL-100

Taken 2026-12-30, from 23:00 to 23:24, for `SAL-PL-100d`, at commit
`ced17c8af035cb7db369fe80d0f8a61acec5b655`, with the script of the plan's "How to measure".
`dotnet build -m:6` ran once and each other command three times; every run exited 0, so none was
run again.

The machine: an Intel Core i7-14700K, 20 cores and 28 logical processors, with 31.7 GB of memory,
on Windows 11. The worktree was on a Dev Drive, `V:`, with the package cache on it
(`NUGET_PACKAGES`); the temporary folder was on `C:`. `SALON_WORKTREES` was not set, as a check's
command is not given it.

What else ran: no salon process, as the server was stopped and the repository paused. Firefox,
Task Manager and the Claude Code session that ran the commands were open and used about three
seconds of processor time in five between them, sampled once before the runs began. Windows Defender's real-time protection was on.

```
MEASURED exit 0; processor 276.4 s; peak 1,702 MiB; elapsed 27.1 s; dotnet build -m:6
MEASURED exit 0; processor 796.5 s; peak 1,291 MiB; elapsed 142.3 s; dotnet test -m:6 --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&FullyQualifiedName!~RegisteredConstructionTests"
MEASURED exit 0; processor 810.2 s; peak 1,639 MiB; elapsed 91.2 s; dotnet test -m:6 --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&FullyQualifiedName!~RegisteredConstructionTests"
MEASURED exit 0; processor 788.6 s; peak 1,134 MiB; elapsed 143.6 s; dotnet test -m:6 --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&FullyQualifiedName!~RegisteredConstructionTests"
MEASURED exit 0; processor 827.2 s; peak 1,795 MiB; elapsed 90.0 s; dotnet test -m:6 --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&FullyQualifiedName!~RegisteredConstructionTests"
MEASURED exit 0; processor 789.2 s; peak 1,236 MiB; elapsed 139.3 s; dotnet test -m:6 --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&FullyQualifiedName!~RegisteredConstructionTests"
MEASURED exit 0; processor 809.6 s; peak 1,803 MiB; elapsed 87.2 s; dotnet test -m:6 --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&FullyQualifiedName!~RegisteredConstructionTests"
MEASURED exit 0; processor 12.5 s; peak 489 MiB; elapsed 4.9 s; dotnet test tests/Salon.Core.Tests --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&FullyQualifiedName!~RegisteredConstructionTests"
MEASURED exit 0; processor 12.8 s; peak 515 MiB; elapsed 3.3 s; dotnet test tests/Salon.Core.Tests --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&FullyQualifiedName!~RegisteredConstructionTests"
MEASURED exit 0; processor 12.6 s; peak 540 MiB; elapsed 3.2 s; dotnet test tests/Salon.Core.Tests --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&FullyQualifiedName!~RegisteredConstructionTests"
MEASURED exit 0; processor 481.1 s; peak 540 MiB; elapsed 72.8 s; dotnet test tests/Salon.Engine.Tests --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&FullyQualifiedName!~RegisteredConstructionTests"
MEASURED exit 0; processor 491.0 s; peak 538 MiB; elapsed 70.9 s; dotnet test tests/Salon.Engine.Tests --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&FullyQualifiedName!~RegisteredConstructionTests"
MEASURED exit 0; processor 485.4 s; peak 502 MiB; elapsed 71.3 s; dotnet test tests/Salon.Engine.Tests --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&FullyQualifiedName!~RegisteredConstructionTests"
MEASURED exit 0; processor 6.2 s; peak 149 MiB; elapsed 2.9 s; dotnet test tests/Salon.Eval.Tests --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&FullyQualifiedName!~RegisteredConstructionTests"
MEASURED exit 0; processor 5.9 s; peak 149 MiB; elapsed 2.7 s; dotnet test tests/Salon.Eval.Tests --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&FullyQualifiedName!~RegisteredConstructionTests"
MEASURED exit 0; processor 6.3 s; peak 148 MiB; elapsed 2.7 s; dotnet test tests/Salon.Eval.Tests --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&FullyQualifiedName!~RegisteredConstructionTests"
MEASURED exit 0; processor 107.5 s; peak 481 MiB; elapsed 15.8 s; dotnet test tests/Salon.Host.Tests --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&FullyQualifiedName!~RegisteredConstructionTests"
MEASURED exit 0; processor 105.5 s; peak 525 MiB; elapsed 15.8 s; dotnet test tests/Salon.Host.Tests --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&FullyQualifiedName!~RegisteredConstructionTests"
MEASURED exit 0; processor 103.5 s; peak 533 MiB; elapsed 15.9 s; dotnet test tests/Salon.Host.Tests --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&FullyQualifiedName!~RegisteredConstructionTests"
MEASURED exit 0; processor 1.5 s; peak 110 MiB; elapsed 1.5 s; dotnet test tests/Salon.Providers.ClaudeCode.Tests --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&FullyQualifiedName!~RegisteredConstructionTests"
MEASURED exit 0; processor 1.5 s; peak 110 MiB; elapsed 1.5 s; dotnet test tests/Salon.Providers.ClaudeCode.Tests --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&FullyQualifiedName!~RegisteredConstructionTests"
MEASURED exit 0; processor 1.4 s; peak 110 MiB; elapsed 1.5 s; dotnet test tests/Salon.Providers.ClaudeCode.Tests --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&FullyQualifiedName!~RegisteredConstructionTests"
MEASURED exit 0; processor 1.2 s; peak 88 MiB; elapsed 1.0 s; dotnet test tests/Salon.Providers.Codex.Tests --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&FullyQualifiedName!~RegisteredConstructionTests"
MEASURED exit 0; processor 1.3 s; peak 88 MiB; elapsed 1.0 s; dotnet test tests/Salon.Providers.Codex.Tests --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&FullyQualifiedName!~RegisteredConstructionTests"
MEASURED exit 0; processor 1.3 s; peak 89 MiB; elapsed 1.0 s; dotnet test tests/Salon.Providers.Codex.Tests --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&FullyQualifiedName!~RegisteredConstructionTests"
MEASURED exit 0; processor 1.2 s; peak 91 MiB; elapsed 1.0 s; dotnet test tests/Salon.Tools.Mcp.Tests --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&FullyQualifiedName!~RegisteredConstructionTests"
MEASURED exit 0; processor 1.2 s; peak 92 MiB; elapsed 1.0 s; dotnet test tests/Salon.Tools.Mcp.Tests --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&FullyQualifiedName!~RegisteredConstructionTests"
MEASURED exit 0; processor 1.3 s; peak 92 MiB; elapsed 1.0 s; dotnet test tests/Salon.Tools.Mcp.Tests --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&FullyQualifiedName!~RegisteredConstructionTests"
MEASURED exit 0; processor 106.3 s; peak 493 MiB; elapsed 52.6 s; dotnet test tests/Salon.UI.Tests --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&FullyQualifiedName!~RegisteredConstructionTests"
MEASURED exit 0; processor 98.8 s; peak 500 MiB; elapsed 52.8 s; dotnet test tests/Salon.UI.Tests --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&FullyQualifiedName!~RegisteredConstructionTests"
MEASURED exit 0; processor 105.7 s; peak 492 MiB; elapsed 54.3 s; dotnet test tests/Salon.UI.Tests --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky&FullyQualifiedName!~RegisteredConstructionTests"
MEASURED exit 0; processor 1.8 s; peak 148 MiB; elapsed 1.5 s; dotnet test tests/Salon.Engine.Tests --no-build --filter FullyQualifiedName~RegisteredThingsSourceTests
MEASURED exit 0; processor 1.8 s; peak 147 MiB; elapsed 1.5 s; dotnet test tests/Salon.Engine.Tests --no-build --filter FullyQualifiedName~RegisteredThingsSourceTests
MEASURED exit 0; processor 1.6 s; peak 148 MiB; elapsed 1.5 s; dotnet test tests/Salon.Engine.Tests --no-build --filter FullyQualifiedName~RegisteredThingsSourceTests
MEASURED exit 0; processor 9.2 s; peak 392 MiB; elapsed 8.4 s; dotnet test tests/Salon.Engine.Tests --no-build --filter FullyQualifiedName~RegisteredConstructionTests
MEASURED exit 0; processor 9.4 s; peak 392 MiB; elapsed 8.7 s; dotnet test tests/Salon.Engine.Tests --no-build --filter FullyQualifiedName~RegisteredConstructionTests
MEASURED exit 0; processor 9.3 s; peak 391 MiB; elapsed 8.6 s; dotnet test tests/Salon.Engine.Tests --no-build --filter FullyQualifiedName~RegisteredConstructionTests
MEASURED exit 0; processor 503.7 s; peak 739 MiB; elapsed 73.5 s; dotnet test tests/Salon.Engine.Tests --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky"
MEASURED exit 0; processor 495.3 s; peak 744 MiB; elapsed 76.8 s; dotnet test tests/Salon.Engine.Tests --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky"
MEASURED exit 0; processor 473.2 s; peak 759 MiB; elapsed 67.8 s; dotnet test tests/Salon.Engine.Tests --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky"
```

## Figures taken for SAL-PL-117

### Run first, 2027-01-01

Taken by `tests/TestCost/measure.ps1`. The machine: Intel(R) Core(TM) i7-14700K, 20 cores and 28 logical processors, 31.7 GB of memory. The temporary folder was on C: (NTFS). Microsoft Defender's real-time protection: on. The traces and TRX files are in `salon-test-cost\first-20270101-211917` under the temporary folder.

Checkout 1: commit `930bd0ddf569ed1a75331f9c50f9554b8a339b97`, on drive V: (ReFS), with
no changed files at the start.

```
MEASURED exit 0; processor 482.7 s; peak 790 MiB; elapsed 63.4 s; dotnet test tests/Salon.Engine.Tests --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky"
MEASURED exit 0; processor 474.5 s; peak 763 MiB; elapsed 71.6 s; dotnet test tests/Salon.Engine.Tests --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky"
MEASURED exit 0; processor 480.0 s; peak 746 MiB; elapsed 73.0 s; dotnet test tests/Salon.Engine.Tests --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky"
```

#### Tests and classes

One run with one test collection at a time. Tests: 4311; Passed 4311.
Summed test durations 573.9 s; elapsed 576.2 s.

Classes with at least 1% of the summed time (seconds, share, tests):

```
    17.6   3.1%    45  LandingQueueTests
    13.0   2.3%    80  ToolsTests
    13.0   2.3%    33  PlanBudgetTests
    12.2   2.1%    10  SpecialistToldTests
    11.9   2.1%    60  InterveningTests
    11.3   2.0%    51  PlanCarryTests
    10.8   1.9%    30  EscalationTests
    10.0   1.7%    28  OwnerNewsTests
     9.9   1.7%    35  ConversationHostRunTests
     9.9   1.7%    57  DeskProposalTests
     8.5   1.5%    34  PlanLandingTests
     8.4   1.5%    14  RegisteredConstructionTests
     8.1   1.4%    24  PlanSquashLandingTests
     7.9   1.4%    35  PlanConflictTests
     7.8   1.4%    50  SpecialistEventsTests
     7.6   1.3%    19  RetryWaitTests
     7.3   1.3%    20  PlanGateMovesTests
     6.5   1.1%    27  GateSourceTests
     6.4   1.1%    20  TaskMergeQueueTests
     6.3   1.1%    45  CopyToolTests
     6.3   1.1%    37  PlanTaskTests
     6.0   1.1%    19  TaskAddressStartTests
     5.9   1.0%     4  FailedStepNewsTests
     5.9   1.0%    28  UpToDateTests
   355.5  61.9%  3506  the other 285 classes
```

#### Profile

The trace was read again after the run, with a mended `tests/TestCost/Samples.cs`: as run, the script did not recognise salon's modules, and gave nearly all samples to the test runner.

One run of `dotnet test tests/Salon.Engine.Tests --no-build` under ETW, with a sample of each running processor every 1 ms. No total is to be taken from this run, as sampling costs something itself.

Sampled seconds: test host 513.2 s; the other processes of the run (cmd, conhost, dotnet, findstr) 4.1 s; all 517.4 s. Every share below is of all of these.

Samples with no method name: 5.7%, the most in (unknown module) 3.4%, wdfilter.sys 1.1%, nvlddmkm.sys 0.2%, (no stack) 0.2%, mshield.sys 0.2%.

Events lost by the session: 0.

Owner against kind of work:

| Owner | garbage collection | JIT | JSON | file system | other | all |
|---|---|---|---|---|---|---|
| Salon.Engine | 0.5% | 0.3% | 0.4% | 31.2% | 7.0% | 39.4% |
| Salon.Core | 0.6% | 0.3% | 2.8% | 0.1% | 3.2% | 6.9% |
| Salon.SourceControl.Simulated | 0.5% | 0.0% | 0.0% | 24.9% | 3.3% | 28.7% |
| another project of src | 0.1% | 0.1% | 0.0% | 2.8% | 0.7% | 3.6% |
| test class | 0.1% | 1.0% | 0.0% | 0.7% | 3.6% | 5.4% |
| test helper | 0.1% | 0.0% | 0.0% | 6.8% | 0.8% | 7.7% |
| test runner and runtime | 0.4% | 2.2% | 0.0% | 0.1% | 5.5% | 8.2% |
| all | 2.2% | 3.9% | 3.1% | 66.6% | 24.2% | 100.0% |

The owner is the innermost frame of salon or of the test project on the stack. The kind is that of the innermost frame that tells one.

Methods of salon and of the test helpers with the largest share of samples in or below them:

```
 28.3%  Salon.Engine.Driver.Work.DriveAsync
 25.8%  Salon.Engine.Driver.Work.TakingInAsync
 21.5%  Salon.Engine.Driver.Work.WatchAsync
 16.7%  Salon.SourceControl.Simulated.SimulatedRepository.Locked
 11.4%  Salon.SourceControl.Simulated.Store.Scan
 11.0%  Salon.Engine.Driver.Work.RunStepAsync
 10.6%  Salon.Engine.Driver.Work.DriveAsync (lambda)
 10.5%  Salon.Engine.Driver.StartAsync
 10.4%  Salon.Engine.Driver.Work.RunOnProviderAsync
  9.4%  Salon.SourceControl.Simulated.Store.Read
  7.9%  Salon.SourceControl.Simulated.SimulatedSourceControl.CommitMainCheckout
  7.9%  Salon.Engine.Tests.SimulatedTestRepo.Commit
  7.8%  Salon.SourceControl.Simulated.Store.WriteTree
  7.4%  Salon.Engine.EventStore.Append
  7.3%  Salon.SourceControl.Simulated.Store.Write
  7.3%  Salon.SourceControl.Simulated.Store.Changed
  6.8%  Salon.Engine.Driver.Work.LoopAsync
  6.3%  Salon.Engine.Driver.Work.Append
  6.3%  Salon.Engine.StepTools.DisposeAsync
  5.9%  Salon.Engine.Tests.SimulatedTestRepo.Dispose
  5.8%  Salon.Engine.Tests.TempFolder.Remove
  5.8%  Salon.Engine.Driver.Work.Settle
  5.6%  Salon.SourceControl.Simulated.SimulatedRepository.AddWorkingCopy
  5.6%  Salon.SourceControl.Simulated.SimulatedRepository.AddWorkingCopy (lambda)
  5.1%  Salon.SourceControl.Simulated.SimulatedRepository.Locked (lambda)
  4.9%  Salon.Engine.PlanLog.Append
  4.7%  Salon.Engine.ConfigLoader.Load
  4.6%  Salon.SourceControl.Simulated.SimulatedRepository.DeleteFolder
  4.4%  Salon.SourceControl.Simulated.SimulatedRepository.RemoveWorkingCopy
  4.3%  Salon.SourceControl.Simulated.SimulatedRepository.RemoveWorkingCopy (lambda)
  4.2%  Salon.Engine.Driver.OnAsync
  3.9%  Salon.Engine.CheckReruns.RunAsync
  3.5%  Salon.Engine.Tests.SimulatedTestRepo..ctor
  3.3%  Salon.SourceControl.Simulated.SimulatedSourceControl.AddRepository
  3.3%  Salon.Engine.ConversationHost.RunTurnAsync
  3.3%  Salon.Engine.Driver.Work.RunCheckAsync
  3.2%  Salon.SourceControl.Simulated.SimulatedSourceControl.Create
  3.2%  Salon.Engine.Tests.TestPlanCalls.Approve
  3.1%  Salon.Engine.Catalogue.Mint
  3.1%  Salon.Engine.Driver.Work.WatchWaitAsync
```

The main callers of the first ten, each the nearest other method of salon or of the tests above, with its share of the method's samples. A continuation of an async method shows no caller.

```
Salon.Engine.Driver.Work.DriveAsync
     75.6%  Salon.Engine.Driver.Work.TakingInAsync
     12.9%  (none)
     11.1%  Salon.Engine.Driver.Work.LoopAsync
Salon.Engine.Driver.Work.TakingInAsync
     83.1%  Salon.Engine.Driver.Work.WatchAsync
     16.4%  Salon.Engine.Driver.Work.DriveAsync
      0.4%  (none)
Salon.Engine.Driver.Work.WatchAsync
    100.0%  (none)
      0.0%  Salon.Engine.Driver.Work.TakingInAsync
Salon.SourceControl.Simulated.SimulatedRepository.Locked
     33.7%  Salon.SourceControl.Simulated.SimulatedRepository.AddWorkingCopy
     26.1%  Salon.SourceControl.Simulated.SimulatedRepository.RemoveWorkingCopy
     11.1%  Salon.SourceControl.Simulated.SimulatedRepository.CommitAll
Salon.SourceControl.Simulated.Store.Scan
     62.0%  Salon.SourceControl.Simulated.Store.Read
     30.8%  Salon.SourceControl.Simulated.SimulatedSourceControl.CommitMainCheckout
      6.9%  Salon.SourceControl.Simulated.SimulatedSourceControl.CommitMainCheckoutPaths
Salon.Engine.Driver.Work.RunStepAsync
     74.7%  Salon.Engine.Driver.Work.DriveAsync (lambda)
     18.0%  Salon.Engine.Driver.Work.RunOnProviderAsync
      7.3%  Salon.Engine.Driver.Work.RunChecks
Salon.Engine.Driver.Work.DriveAsync (lambda)
    100.0%  Salon.Engine.Driver.Work.TakingInAsync
Salon.Engine.Driver.StartAsync
     14.9%  Salon.Engine.Driver.Work.LoopAsync
      3.5%  Salon.Engine.Tests.DeskFixture.Start
      2.3%  Salon.Engine.Tests.CopyToolTests.Run
Salon.Engine.Driver.Work.RunOnProviderAsync
     60.6%  Salon.Engine.StepTools.DisposeAsync
     31.2%  Salon.Engine.Driver.Work.RunStepAsync
      8.1%  Salon.Engine.Driver.Work.RunningAsync
Salon.SourceControl.Simulated.Store.Read
     76.8%  Salon.SourceControl.Simulated.Store.Changed
     16.7%  Salon.SourceControl.Simulated.Store.Ignored
      6.5%  Salon.SourceControl.Simulated.SimulatedRepository.CommitAll (lambda)
```

Methods with the largest share of their own:

```
  3.8%  ntoskrnl!ExAllocateHeapPool
  2.6%  ntoskrnl!ExFreePoolWithTag
  1.9%  ntoskrnl!RtlBackoff
  1.9%  ntoskrnl!ExpInterlockedPopEntrySListFault
  1.3%  coreclr!JIT_CountProfile32
  1.1%  ntoskrnl!ExReleaseResourceLite
  1.1%  ntoskrnl!KiAcquireQueuedSpinLockInstrumented
  1.0%  ntoskrnl!KiAbEntryFreeAndEnableInterrupts
  0.8%  ntoskrnl!RtlpHpLfhSubsegmentDelayFreeListProcess
  0.8%  ntoskrnl!ExpAcquireResourceSharedLite
  0.8%  fltmgr.sys!FltpPerformPreCallbacksWorker
  0.7%  ntoskrnl!KeAbPreAcquire
  0.7%  ntoskrnl!ExAcquireFastMutex
  0.6%  ntoskrnl!KxWaitForLockOwnerShipWithIrql
  0.5%  ntoskrnl!ObpLookupObjectName
  0.5%  ntoskrnl!ExpInterlockedPushEntrySList
  0.5%  ntoskrnl!SwapContext
  0.5%  ntoskrnl!ExAcquireFastResourceShared
  0.5%  ntoskrnl!ExpInterlockedPopEntrySListEnd
  0.5%  ntoskrnl!KscpCfgDispatchUserCallTargetEsSmep
  0.4%  ntoskrnl!KiSystemServiceUser
  0.4%  ntoskrnl!ExReleaseFastMutex
  0.4%  ntoskrnl!ExReleaseFastResource
  0.4%  fltmgr.sys!FltpGetFileNameInformation
  0.4%  ntoskrnl!KiDeferredReadySingleThread
```
