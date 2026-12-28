# Evidence for composing salon with plugins

**Recorded 28 December 2026.** Facts that work on [the design](design.md) starts from: what
enforces salon's boundaries, what its checks and suites read, and what verification costs.
This records evidence and decides nothing. It does not recommend narrower verification.

Each finding carries a mark:

- **Established**: read in the code at the path named.
- **Measured**: taken from a run, with its source, date and sample.
- **Proposed**: suggested and not made. This document proposes nothing.

No build or test was run to write it.

## What enforces each boundary, and what it does not see

| Boundary | Enforced by | Known gap | Mark |
|---|---|---|---|
| `Salon.Core` does no I/O and reads no clock | `tests/Salon.Core.Tests/ArchitectureTests.cs` with `ForbiddenApiScanner.cs`, over assembly metadata | A hand-kept list of types and members | Established |
| Registered things are made only at their registration | `tests/Salon.Engine.Tests/RegisteredThingsSourceTests.cs`, by text patterns over `src` | The provider gap is closed: the pattern takes every shipped adapter's providers. A `new(...)` whose type is written neither after `new` nor at the declaration is not seen | Established |
| The clock is taken from a registration | The same tests | Only the reads they name | Established |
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
  `Directory.Packages.props` gives a version for `Microsoft.CodeAnalysis.CSharp`, which no
  project references.

`AGENTS.md` lists further invariants, some with tests of their own. They were not reviewed
for gaps here.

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
| `Salon.Launcher`, as a build-order reference only | 1 |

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
build again. How much of its cost is building is not known. Do not subtract one figure from
the other.

**Measured.** The medians for 25 and 27 December, with their samples, are in
[What costs us today](design.md#what-costs-us-today). No cause for the rise over these days was
established. It may come from more tests or a busier machine.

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

### Not measured

- Processor time by suite.
- The share of `test` that is building.
- Any failure that a narrower choice of checks or suites would have missed.
