---
plan: SAL-PL-100
outcome: finished
approved: 2026-12-28T09:55:55Z
ended: 2026-12-31T01:09:51Z
branch: sal/pl-100
into: main
base: 23c4c6d34eda2adcf9113f3ed68c8d46a4fcb227
tokens: 1314746
budget: 3133576
---

# Plan SAL-PL-100

Finished: its last gate, f, landed in main.

## Steps

- **a** **Scan takes providers from adapters.** In `tests/Salon.Engine.Tests/RegisteredThingsSourceTests.cs`, the provider pattern is built from every concrete `IAgentProvider` class in the adapter assembly of each of `ProviderRegistrations.Shipped.All`, found as `ConversationArchitectureTests` finds an assembly, so no provider's name is kept by hand in the pattern. `Salon.Providers.Codex/CodexRegistration.cs` joins `Excepted` for the provider kind. The test fails where a shipped registration yields no provider class, so that a new provider cannot drop out silently. A row of `The_scan_finds_each_thing_it_fails_on` shows that `new Salon.Providers.Codex.CodexProvider(path)` is found. The step updates `docs/salon/manual/plugins/evidence.md`: the table row and the bullet "one provider is outside the construction scan" say that the gap is closed, and the bullet says that no other construction of `CodexProvider` is in `src`, while `tests/Salon.Providers.Codex.Tests/CodexContractTests.cs` makes one.
  Size: small. SAL-TK-1100 (145,183 weighted tokens): merged.
- **b** **Scan covers every provider.** The person merges the text scan's fix, which stands whatever the trial finds.
  Landed 2026-12-28T10:44:31Z.
- **c** **Compiler check for construction.** A new first-tier test class `RegisteredConstructionTests` in `tests/Salon.Engine.Tests/`, with no `Tier` trait, compiles the `.cs` files of each project of `src` with Roslyn, with the project's generated global usings, and reads the constructor the compiler resolved for each object creation. `Salon.Engine.Tests.csproj` gains the package reference `Microsoft.CodeAnalysis.CSharp`; no other project does. The check fails for a construction of one of the scan's six constructed kinds outside the files that `Excepted` of `RegisteredThingsSourceTests` allows for the kind, and names the file, line and expression and the dependency to take instead. The two tests share `Excepted` and the provider types. A project of `src` that is not compiled, and an object creation whose constructor does not resolve, fail the check and are not passed over. Small examples compiled in the test show that the check rejects direct construction and target-typed construction (in a `return` of a method's block body, an assignment to a field declared elsewhere and an argument) outside registration, allows construction in an excepted file, and allows an unrelated type of the same short name. The step changes `src/` only to mend a breach that either check finds. The step runs both checks over `src`, with every construction listed before exceptions (a temporary failing assertion run with `test` shows the lists, and is then taken out), and writes under a new heading "The compiler check, tried" in `docs/salon/manual/plugins/evidence.md`: the example forms, which of them the text scan finds, what each check finds on `src` and what only one of them finds, with the date and the commit. In the same file, the step corrects two statements that the step makes false. The bullet "no analyser enforces these" says that `Salon.Engine.Tests` references `Microsoft.CodeAnalysis.CSharp` for the compiler check, which is a test and not an analyser in the build. The sentence "No build or test was run to write it." says that the sentence holds for what was read in the code, and that "The compiler check, tried" reports runs. The text scan is not narrowed.
  Size: unmarked. SAL-TK-1103 (312,620 weighted tokens): merged.
- **d** **Measure the test check's processor time.** (1) Stop or pause other work on the machine, and note anything still running. (2) From the repository's folder run `git worktree add ..\salon-measure sal/pl-100`, then `cd ..\salon-measure`. (3) Save the script under "How to measure", run `Set-ExecutionPolicy -Scope Process Bypass`, and set `$m = "$env:TEMP\salon-measure.ps1"`, `$f = 'Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky'` and `$x = "$f&FullyQualifiedName!~RegisteredConstructionTests"`. (4) Run `& $m "dotnet build -m:6"`. The `MEASURED` line is to show exit 0 and processor time in the hundreds of seconds; a figure near zero means that the script did not count the command, so stop there and record the line. (5) Three times in turn, run `& $m "dotnet test -m:6 --filter ""$x"""` and then `& $m "dotnet test -m:6 --no-build --filter ""$x"""`. (6) For each folder of `tests/` named `*.Tests`, three times, run `& $m "dotnet test tests/<folder> --no-build --filter ""$x"""`. (7) Three times each, run `& $m "dotnet test tests/Salon.Engine.Tests --no-build --filter FullyQualifiedName~RegisteredThingsSourceTests"`, the same with `RegisteredConstructionTests`, and `& $m "dotnet test tests/Salon.Engine.Tests --no-build --filter ""$f"""`. (8) Add to `docs/salon/manual/plugins/evidence.md`, under a heading "Figures taken for SAL-PL-100", every line that begins `MEASURED`, the date, the output of `git rev-parse HEAD`, the machine's processors and memory, and what else was running. (9) Run `git commit -am "[SAL-PL-100d measurements] Processor time of the test check and the compiler check"`, return to the repository's folder, run `git worktree remove ..\salon-measure`, and mark the step done. A line with an exit other than 0 is run again, and a run that goes on failing is recorded with the failure.
  Done, and by no task of the plan.
- **e** **Record test cost, judge compiler check.** From the figures that `SAL-PL-100d` committed, `docs/salon/manual/plugins/evidence.md` gives, each with source, date, sample and commit: the median processor time of each test project; the share of `test` that is building, as the difference between the runs with and without `--no-build` over the run without the flag; and the compiler check's added processor time, peak memory and elapsed time, alone beside the text scan alone and within `Salon.Engine.Tests`. The "Not measured" list, the bullet that says the building share of `test` is not known and the other statements the figures overtake are brought up to date. The opening of `evidence.md` no longer says that the document "decides nothing": the opening says that the document records evidence and the decision on the compiler check, and says which findings come from runs. The bullet "no analyser enforces these" says what holds after the decision: with the check kept, that `Salon.Engine.Tests` alone references `Microsoft.CodeAnalysis.CSharp`, for the compiler check; with the check removed, that no project references the package. Under "First trial with Roslyn", `docs/salon/manual/plugins/design.md` says that the trial was run, whether the compiler check was kept, and that `evidence.md` holds the result, in place of the proposal to try the rule; the proposal to predict which suites to run from the dependencies found by analysis stays, as not tried. The record says how the measurement was taken, and names the scan of built assemblies as untried. A paragraph that starts `**Decision.**`, on one line, keeps or removes the compiler check and gives the reason: the check is kept only if it reports forms the text scan misses at a cost the figures justify. Removing it deletes `RegisteredConstructionTests.cs` and the package reference and takes back what only the test needed shared. Keeping it adds the test to the table of boundaries and to the invariant's sentence in `AGENTS.md`, without widening the invariant, and says which cases it covers; the text scan stays whole either way. The table "The manual" in `docs/salon/README.md` gains a row for `manual/plugins/evidence.md` directly beneath the row for `manual/plugins/design.md`.
  Size: small. SAL-TK-1164 (313,767 weighted tokens): merged.
- **f** **Test cost and compiler check verdict.** The person merges the figures and the decision, with the compiler check where it is kept.
  Landed 2026-12-31T01:09:51Z.

## Landings

- 2026-12-28T10:28:47Z gate b: checks at e06bddf67e8a. The advisory check 'process' failed, which did not hold the gate. It failed twice: the second run ran Salon.Host.Tests.TaskLockTests.A_second_driver_is_refused_with_the_holder_named_and_changes_nothing alone. Carried, not run there: 'build' passed at e06bddf67e8a (0 paths changed since); 'test' passed at e06bddf67e8a (0 paths changed since).
- 2026-12-28T10:44:01Z gate b: approved by cowtrix.
- 2026-12-28T10:44:07Z gate b: checks at 49e395836a93. Carried, not run there: 'build' passed at e06bddf67e8a (7 paths changed since); 'test' passed at e06bddf67e8a (7 paths changed since).
- 2026-12-28T10:44:31Z gate b: landed.
- 2026-12-30T15:40:05Z gate f: checks at f7d988c4aac9. Carried, not run there: 'build' passed at f7d988c4aac9 (0 paths changed since); 'test' passed at f7d988c4aac9 (0 paths changed since).
- 2026-12-31T00:36:56Z gate f: approved by cowtrix.
- 2026-12-31T01:08:31Z gate f: checks at 4fe399d1f6be. Carried, not run there: 'build' passed at 4fe399d1f6be (0 paths changed since); 'test' passed at 4fe399d1f6be (0 paths changed since).
- 2026-12-31T01:09:51Z gate f: landed.

## Carried after taking in

- 2026-12-28T10:44:03Z checks at 49e395836a93. No check was run there. Carried: 'build' passed at e06bddf67e8a (7 paths changed since); 'test' passed at e06bddf67e8a (7 paths changed since).

## Carried after a task's merge

- 2026-12-28T10:09:40Z checks of task 20261228-2056-reviewed's merge at f782366ed051. No check was run there. Carried: 'build' passed at a9b9063350dc in task 20261228-2056-reviewed's check step (2 paths changed since); 'test' passed at a9b9063350dc in task 20261228-2056-reviewed's check step (2 paths changed since).
- 2026-12-28T11:02:31Z checks of task 20261228-2146-reviewed's merge at ced17c8af035. No check was run there. Carried: 'build' passed at 41dd91d7d64c in task 20261228-2146-reviewed's check step (2 paths changed since); 'test' passed at 41dd91d7d64c in task 20261228-2146-reviewed's check step (2 paths changed since).
- 2026-12-30T13:30:35Z checks of task 20261230-2341-reviewed's merge at 0956970539ed. No check was run there. Carried: 'build' passed at 5082e5b2b719 in task 20261230-2341-reviewed's check step (2 paths changed since); 'test' passed at 5082e5b2b719 in task 20261230-2341-reviewed's check step (2 paths changed since).

## Escalations

Nothing went above the plan's owner.

## Budget

1,314,746 of 3,133,576 weighted tokens used: 771,570 by its tasks, 543,176 by its owner's turns.
- Approved with 3,133,576 weighted tokens by cowtrix.

## Friction

- The advisory check 'process' failed for the landing at gate b, which did not hold the gate. It failed twice: the second run ran Salon.Host.Tests.TaskLockTests.A_second_driver_is_refused_with_the_holder_named_and_changes_nothing alone.

By task, as each task's log shows it:

- SAL-TK-1100: none.
- SAL-TK-1103: review finding 1.
- SAL-TK-1164: waited 1, review finding 1.
