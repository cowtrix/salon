# Evidence for composing salon with plugins

**Recorded 28 December 2026, with figures and a decision added on 30 December.** Facts that work
on [the design](design.md) starts from: what enforces salon's boundaries, what its checks and
suites read, and what verification costs. This records evidence and
[the decision on the compiler check](#the-decision). It does not recommend narrower
verification.

Each finding carries a mark:

- **Established**: read in the code at the path named.
- **Measured**: taken from a run, with its source, date and sample.
- **Proposed**: suggested and not made. This document proposes nothing.

No build or test was run for what was read in the code. The findings that come from runs are
those of [The compiler check, tried](#the-compiler-check-tried) and of
[What verification costs](#what-verification-costs), with the raw lines of 30 December under
[Figures taken for SAL-PL-100](#figures-taken-for-sal-pl-100).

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

### Not measured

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
