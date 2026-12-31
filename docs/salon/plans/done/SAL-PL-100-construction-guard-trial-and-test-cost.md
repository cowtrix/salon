# Registered construction guard: a Roslyn trial, and what the test check costs

This plan finds out what salon's `test` check spends its processor time on, and whether a check that uses the C# compiler's analysis guards registered construction better than today's text scan, at a cost worth paying. The request (2026-12-28): "finds out what salon's `test` check spends its processor time on, and whether a check using the C# compiler's own analysis guards one existing boundary better than today's text scan, at a cost worth paying."

Territory: tests/Salon.Engine.Tests/**, src/**, docs/salon/manual/plugins/evidence.md, docs/salon/manual/plugins/design.md, docs/salon/README.md, AGENTS.md

Display title: Roslyn trial and test cost

Icon: 🔬

Specialist: plugins

## What is there already

- `RegisteredThingsSourceTests` (`tests/Salon.Engine.Tests/RegisteredThingsSourceTests.cs`) reads the text of every `.cs` and `.razor` file of `src`. Its patterns cover the system clock, `IServiceProvider`, `SalonHome.Root`, and the construction of `ShellCommandRunner`, `ClaudeCodeProvider`, `FakeProvider`, `GitSourceControl`, `SimulatedSourceControl`, `ResourceQueue`, `DataFolder` and `SpendingLimit`. Its `Excepted` table names each file that may, with the kinds and the reason, and the test fails for an exception that no longer excepts anything.
- The provider pattern omits `CodexProvider`, which `src/Salon.Providers.Codex/CodexRegistration.cs` makes. `tests/Salon.Providers.Codex.Tests/CodexContractTests.cs` makes one too, outside `src`.
- The scan sees a `new(...)` only where the type is written after `new` or at the declaration.
- `ProviderRegistrations.Shipped.All` (`src/Salon.Cli/ProviderRegistrations.cs`) lists the shipped registrations. `ConversationArchitectureTests` already finds each adapter's assembly by `registration.Make.Method.DeclaringType!.Assembly`. `Salon.Engine.Tests` sees the internals of `Salon.Cli`.
- `ForbiddenApiScanner` (`tests/Salon.Core.Tests/`) reads assembly metadata. No project has a Roslyn analyser, and no project references `Microsoft.CodeAnalysis.CSharp`, for which `Directory.Packages.props` gives version 5.0.0.
- `docs/salon/salon.json` gives `test` the command `dotnet test -m:6 --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky"`, without `--no-build`. There are 8 test projects under `tests/`.
- `CommandMeasure` (`src/Salon.Engine/CommandMeasure.cs`) counts a check's processor time and peak committed memory by a Windows job object. Salon has no command that measures a command the person gives it.
- A plan's territory replaces the write scope of a step that may write anything (`Step.WithinTerritory`, `src/Salon.Core/Workflow.cs`). No code read for this plan stops a territory naming a root file, although `SAL-PL-60` says a territory cannot hold one. The trial's form needs no new project and no change to `Salon.slnx` or `Directory.*`.

## Decided

- The request (2026-12-28): "Close the known gap in the text scan. Cover every shipped provider, taking the provider types from the shipped registrations if that is simple, so that a new provider cannot be forgotten. Show that the scan fails on a provider made outside its registration. This step stands on its own and is worth landing whatever the trial finds."
- The request (2026-12-28): "Measure the processor time of each test project and the share of `test` that is building. Say how it was measured, the sample, the commit and what else was running on the machine. If a task's agent cannot take these figures, make it a step for a person and give exact instructions. Do not add a permanent measuring feature to salon for this."
- The request (2026-12-28): "Choose the cheapest form that can see the constructor the compiler resolved: a test that compiles the sources, or an analyser in the build. Say why."
- The request (2026-12-28): "Keep it only if it finds cases the text scan misses at a cost the figures justify. Otherwise remove it and record why."
- The request (2026-12-28): "Every check that is required today stays required. No step narrows, skips or replaces a run of the full suites. The text scan stays while the trial runs. Retire a part of it only for cases the replacement is shown to cover, in a change of its own that a person approves."
- The request (2026-12-28): "Do not widen the invariant about the clock, or any other invariant in `AGENTS.md`." and "Add no plugin manifest, no automatic selection of tests and no general framework of analysers."

## The author's choices

- **A test that compiles the sources, not an analyser in the build.** An analyser needs a new `netstandard2.0` project, a line in `Salon.slnx` and a reference from every project of `src` through `Directory.Build.props`, and it runs in every build. A test needs one package reference in `Salon.Engine.Tests.csproj`, and its cost is paid only where the tests run. A test does not report a breach in an editor or at `dotnet build`.
- **Only construction is tried.** The compiler check covers the six constructed kinds: command runner, provider, source control, queue, data folder and spending limit. The clock reads, `SalonHome.Root` and `IServiceProvider` are not constructions, so the text scan alone holds them.
- **`.cs` files only.** A test that compiles sources does not run the Razor generator. The text scan goes on covering `.razor` files. A name of a component stays unresolved, as `App` in `MapRazorComponents<App>()` (`src/Salon.Host/HostApp.cs`) would, so the check fails for an unresolved construction and not for every unresolved name.
- **What "cases the text scan misses" means.** A form of construction that the compiler check reports and the scan does not counts, shown by an example, whether or not salon holds one today. What salon holds today is recorded separately. A guard is for the breach not yet written, and no breach is known.
- **One measurement by the person, on the plan's branch.** No agent has a shell. The person measures the suites, the building share and the compiler check in one sitting, before anything of the trial lands, so that a check that is then removed never runs on the repository's branch. `SAL-PL-83b` was a step of the same kind.
- **The correction about `CodexProvider` goes with the scan's fix.** The request puts the correction with the recording step. `SAL-PL-100a` rewrites the same sentence of `evidence.md`, so `SAL-PL-100a` corrects the sentence and the correction lands at the first gate.
- **A scan of built assemblies is not tried.** `ForbiddenApiScanner` shows that assembly metadata names the constructor called, `.razor` code included. The request asks about the compiler's analysis, so the record only names this as untried.

## Open

- Whether `Microsoft.CodeAnalysis.CSharp` 5.0.0 restores and builds in `Salon.Engine.Tests` with warnings as errors. `SAL-PL-100c` finds out; `SAL-PL-100d` and `SAL-PL-100e` wait on the answer.

## How to measure

`SAL-PL-100d` uses this script. Save it outside the repository, as `salon-measure.ps1` in the temp folder. It counts a command and everything the command starts by a Windows job object, as salon counts a check.

```powershell
param([Parameter(Mandatory)][string]$Command)

Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;

public static class Job
{
    [StructLayout(LayoutKind.Sequential)]
    public struct Accounting { public long User, Kernel, PeriodUser, PeriodKernel; public uint Faults, Total, Active, Ended; }

    [StructLayout(LayoutKind.Sequential)]
    public struct Limits
    {
        public long ProcessTime, JobTime;
        public uint Flags;
        public UIntPtr MinimumSet, MaximumSet;
        public uint ActiveLimit;
        public UIntPtr Affinity;
        public uint Priority, Scheduling;
        public ulong Reads, Writes, Others, ReadBytes, WriteBytes, OtherBytes;
        public UIntPtr ProcessMemory, JobMemory, PeakProcessMemory, PeakJobMemory;
    }

    [DllImport("kernel32.dll")] public static extern IntPtr CreateJobObjectW(IntPtr attributes, IntPtr name);
    [DllImport("kernel32.dll")] public static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);
    [DllImport("kernel32.dll")] static extern bool QueryInformationJobObject(IntPtr job, int kind, out Accounting info, int length, IntPtr written);
    [DllImport("kernel32.dll")] static extern bool QueryInformationJobObject(IntPtr job, int kind, out Limits info, int length, IntPtr written);

    public static double[] Read(IntPtr job)
    {
        Accounting a; Limits l;
        if (!QueryInformationJobObject(job, 1, out a, Marshal.SizeOf(typeof(Accounting)), IntPtr.Zero)
            || !QueryInformationJobObject(job, 9, out l, Marshal.SizeOf(typeof(Limits)), IntPtr.Zero))
        {
            throw new Exception("The job could not be read.");
        }

        return new double[] { (a.User + a.Kernel) / 1e7, l.PeakJobMemory.ToUInt64() / 1048576.0 };
    }
}
'@

$job = [Job]::CreateJobObjectW([IntPtr]::Zero, [IntPtr]::Zero)
$clock = [Diagnostics.Stopwatch]::StartNew()
$process = Start-Process cmd.exe -ArgumentList "/d /c $Command" -NoNewWindow -PassThru
if (-not [Job]::AssignProcessToJobObject($job, $process.Handle)) { throw 'The command was not put in the job.' }
$process.WaitForExit()
$taken = [Job]::Read($job)
'MEASURED exit {0}; processor {1:N1} s; peak {2:N0} MiB; elapsed {3:N1} s; {4}' -f $process.ExitCode, $taken[0], $taken[1], $clock.Elapsed.TotalSeconds, $Command
```

## Steps

- [x] [[a]] {by SAL-TK-1100; small} **Scan takes providers from adapters.** In `tests/Salon.Engine.Tests/RegisteredThingsSourceTests.cs`, the provider pattern is built from every concrete `IAgentProvider` class in the adapter assembly of each of `ProviderRegistrations.Shipped.All`, found as `ConversationArchitectureTests` finds an assembly, so no provider's name is kept by hand in the pattern. `Salon.Providers.Codex/CodexRegistration.cs` joins `Excepted` for the provider kind. The test fails where a shipped registration yields no provider class, so that a new provider cannot drop out silently. A row of `The_scan_finds_each_thing_it_fails_on` shows that `new Salon.Providers.Codex.CodexProvider(path)` is found. The step updates `docs/salon/manual/plugins/evidence.md`: the table row and the bullet "one provider is outside the construction scan" say that the gap is closed, and the bullet says that no other construction of `CodexProvider` is in `src`, while `tests/Salon.Providers.Codex.Tests/CodexContractTests.cs` makes one.
  - Files: `tests/Salon.Engine.Tests/RegisteredThingsSourceTests.cs`, `docs/salon/manual/plugins/evidence.md`
  - Same file: `SAL-PL-99a`, `SAL-PL-99b` and `SAL-PL-99c` list `tests/**` and `docs/salon/manual/**` for what a pause does, and none of those steps changes the construction scan or what `evidence.md` says of boundaries.
- [x] [[b]] {after a; gate} **Scan covers every provider.** The person merges the text scan's fix, which stands whatever the trial finds.
  - Read: account of SAL-PL-100a
  - Read: `docs/salon/manual/plugins/evidence.md`, "What enforces each boundary, and what it does not see"
- [x] [[c]] {after b; by SAL-TK-1103} **Compiler check for construction.** A new first-tier test class `RegisteredConstructionTests` in `tests/Salon.Engine.Tests/`, with no `Tier` trait, compiles the `.cs` files of each project of `src` with Roslyn, with the project's generated global usings, and reads the constructor the compiler resolved for each object creation. `Salon.Engine.Tests.csproj` gains the package reference `Microsoft.CodeAnalysis.CSharp`; no other project does. The check fails for a construction of one of the scan's six constructed kinds outside the files that `Excepted` of `RegisteredThingsSourceTests` allows for the kind, and names the file, line and expression and the dependency to take instead. The two tests share `Excepted` and the provider types. A project of `src` that is not compiled, and an object creation whose constructor does not resolve, fail the check and are not passed over. Small examples compiled in the test show that the check rejects direct construction and target-typed construction (in a `return` of a method's block body, an assignment to a field declared elsewhere and an argument) outside registration, allows construction in an excepted file, and allows an unrelated type of the same short name. The step changes `src/` only to mend a breach that either check finds. The step runs both checks over `src`, with every construction listed before exceptions (a temporary failing assertion run with `test` shows the lists, and is then taken out), and writes under a new heading "The compiler check, tried" in `docs/salon/manual/plugins/evidence.md`: the example forms, which of them the text scan finds, what each check finds on `src` and what only one of them finds, with the date and the commit. In the same file, the step corrects two statements that the step makes false. The bullet "no analyser enforces these" says that `Salon.Engine.Tests` references `Microsoft.CodeAnalysis.CSharp` for the compiler check, which is a test and not an analyser in the build. The sentence "No build or test was run to write it." says that the sentence holds for what was read in the code, and that "The compiler check, tried" reports runs. The text scan is not narrowed.
  - Files: `tests/Salon.Engine.Tests/RegisteredConstructionTests.cs`, `tests/Salon.Engine.Tests/RegisteredThingsSourceTests.cs`, `tests/Salon.Engine.Tests/Salon.Engine.Tests.csproj`, `docs/salon/manual/plugins/evidence.md`, `src/**`
  - Same file: `SAL-PL-99a`, `SAL-PL-99b` and `SAL-PL-99c` list `tests/**` and `docs/salon/manual/**` for what a pause does, and none of those steps changes the construction checks, the Engine tests' package references or `evidence.md`'s account of boundaries. Steps of open plans also list files under `src/`. `SAL-PL-100c` changes `src/` only to mend a construction that a check reports, none is known, and such a mend is a few lines at one construction, which a merge can join with other work.
- [x] [[d]] {after c; human} **Measure the test check's processor time.** (1) Stop or pause other work on the machine, and note anything still running. (2) From the repository's folder run `git worktree add ..\salon-measure sal/pl-100`, then `cd ..\salon-measure`. (3) Save the script under "How to measure", run `Set-ExecutionPolicy -Scope Process Bypass`, and set `$m = "$env:TEMP\salon-measure.ps1"`, `$f = 'Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky'` and `$x = "$f&FullyQualifiedName!~RegisteredConstructionTests"`. (4) Run `& $m "dotnet build -m:6"`. The `MEASURED` line is to show exit 0 and processor time in the hundreds of seconds; a figure near zero means that the script did not count the command, so stop there and record the line. (5) Three times in turn, run `& $m "dotnet test -m:6 --filter ""$x"""` and then `& $m "dotnet test -m:6 --no-build --filter ""$x"""`. (6) For each folder of `tests/` named `*.Tests`, three times, run `& $m "dotnet test tests/<folder> --no-build --filter ""$x"""`. (7) Three times each, run `& $m "dotnet test tests/Salon.Engine.Tests --no-build --filter FullyQualifiedName~RegisteredThingsSourceTests"`, the same with `RegisteredConstructionTests`, and `& $m "dotnet test tests/Salon.Engine.Tests --no-build --filter ""$f"""`. (8) Add to `docs/salon/manual/plugins/evidence.md`, under a heading "Figures taken for SAL-PL-100", every line that begins `MEASURED`, the date, the output of `git rev-parse HEAD`, the machine's processors and memory, and what else was running. (9) Run `git commit -am "[SAL-PL-100d measurements] Processor time of the test check and the compiler check"`, return to the repository's folder, run `git worktree remove ..\salon-measure`, and mark the step done. A line with an exit other than 0 is run again, and a run that goes on failing is recorded with the failure.
- [x] [[e]] {after d; by SAL-TK-1164; small} **Record test cost, judge compiler check.** From the figures that `SAL-PL-100d` committed, `docs/salon/manual/plugins/evidence.md` gives, each with source, date, sample and commit: the median processor time of each test project; the share of `test` that is building, as the difference between the runs with and without `--no-build` over the run without the flag; and the compiler check's added processor time, peak memory and elapsed time, alone beside the text scan alone and within `Salon.Engine.Tests`. The "Not measured" list, the bullet that says the building share of `test` is not known and the other statements the figures overtake are brought up to date. The opening of `evidence.md` no longer says that the document "decides nothing": the opening says that the document records evidence and the decision on the compiler check, and says which findings come from runs. The bullet "no analyser enforces these" says what holds after the decision: with the check kept, that `Salon.Engine.Tests` alone references `Microsoft.CodeAnalysis.CSharp`, for the compiler check; with the check removed, that no project references the package. Under "First trial with Roslyn", `docs/salon/manual/plugins/design.md` says that the trial was run, whether the compiler check was kept, and that `evidence.md` holds the result, in place of the proposal to try the rule; the proposal to predict which suites to run from the dependencies found by analysis stays, as not tried. The record says how the measurement was taken, and names the scan of built assemblies as untried. A paragraph that starts `**Decision.**`, on one line, keeps or removes the compiler check and gives the reason: the check is kept only if it reports forms the text scan misses at a cost the figures justify. Removing it deletes `RegisteredConstructionTests.cs` and the package reference and takes back what only the test needed shared. Keeping it adds the test to the table of boundaries and to the invariant's sentence in `AGENTS.md`, without widening the invariant, and says which cases it covers; the text scan stays whole either way. The table "The manual" in `docs/salon/README.md` gains a row for `manual/plugins/evidence.md` directly beneath the row for `manual/plugins/design.md`.
  - Files: `docs/salon/manual/plugins/evidence.md`, `docs/salon/manual/plugins/design.md`, `docs/salon/README.md`, `AGENTS.md`, `tests/Salon.Engine.Tests/RegisteredConstructionTests.cs`, `tests/Salon.Engine.Tests/RegisteredThingsSourceTests.cs`, `tests/Salon.Engine.Tests/Salon.Engine.Tests.csproj`
  - Same file: `SAL-PL-85m` also adds a row to the README's table "The manual", for another document and away from the row for `manual/plugins/design.md`. `SAL-PL-99a`, `SAL-PL-99b` and `SAL-PL-99c` list `tests/**` and `docs/salon/manual/**` for what a pause does, not for the construction checks, `evidence.md` or the Roslyn trial in `design.md`.
- [x] [[f]] {after e; gate} **Test cost and compiler check verdict.** The person merges the figures and the decision, with the compiler check where it is kept.
  - Read: added lines holding `**Decision.**`
  - Read: `docs/salon/manual/plugins/evidence.md`, "What verification costs"
  - Read: `docs/salon/manual/plugins/evidence.md`, "The compiler check, tried"
  - Read: `docs/salon/manual/plugins/design.md`, "First trial with Roslyn"
  - Read: account of SAL-PL-100e
