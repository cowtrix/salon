---
task: 20261228-2146-reviewed
address: SAL-TK-1103
workflow: reviewed
steps: SAL-PL-100c
stopped: reviewed
started: 2026-12-28T10:46:09Z
ended: 2026-12-28T11:02:10Z
branch: sal/tk-1103
base: cdfd3def7254481ad2f5acd4f925d15280b2f969
tokens: 312620
by-model: claude-opus-5-6=77166, claude-sonnet-5-6=158288
budget: 0
---

# Task 20261228-2146-reviewed

## Task

> Build the trial's compiler check beside the text scan, and record what each finds. Whether the check is kept is decided later, from figures a person takes.
>
> Start here
> - `tests/Salon.Engine.Tests/RegisteredThingsSourceTests.cs`: `Excepted` (paths relative to `src`, with `/`), the kinds, `ShippedProviders()` (now returns a joined regex string; the check needs the types themselves), `Made` and `Found`. Share these; keep one copy.
> - `tests/Salon.Engine.Tests/DriverSourceControlSeamTests.cs`: `SalonSources.Folder()` finds `src`.
> - `tests/Salon.Engine.Tests/Salon.Engine.Tests.csproj`: takes the package reference without a version, which `Directory.Packages.props` gives (5.0.0). It already has `ReferenceOutputAssembly="false"` references to copy.
> - `src/Salon.Eval/Salon.Eval.csproj` and `src/Salon.Launcher/Salon.Launcher.csproj`: the two whose compiled files differ from the files of their folder.
> - `tests/Salon.Core.Tests/TestTierTests.cs`, `Starters`: text that makes a test need a `Tier`.
> - `docs/salon/manual/plugins/evidence.md`: the opening, "What enforces each boundary, and what it does not see" and "How far project references reach".
>
> What a project compiles
> - `Salon.Eval` removes `Cases\**`, which is other people's code. `Salon.Launcher` links `SalonHome.cs` and `Utf8Console.cs` from `Salon.Cli`; report a linked file under its real path, once.
> - Find the projects from `src/*/*.csproj`, so that a new project cannot be left out.
> - Global usings are in `obj/<configuration>/<framework>/<project>.GlobalUsings.g.cs`. Take the configuration and framework the test itself runs from, not any file found. A missing file fails with the project's name.
> - `Salon.Engine.Tests` reaches every `src` project through `Salon.Cli` except `Salon.Launcher`, so nothing makes the launcher's `obj` exist before these tests in a fresh tree. A build-order reference like the one in `Salon.Host.Tests.csproj` settles that. If you add it, correct the launcher's row under "How far project references reach".
> - `Salon.Cli` and `Salon.Launcher` have other assembly names (`salon`, `salon-launcher`). Assembly names matter for `InternalsVisibleTo`. Leave a project's own built assembly out of its references.
> - The test process's trusted platform assemblies are a likely source of references: they should hold the framework, ASP.NET Core and the packages. Confirm this rather than assume it.
> - Roslyn runs no source generators here. Errors from `[GeneratedRegex]` partials and from Razor components are expected. Fail on object creations that do not resolve, not on every diagnostic.
>
> What counts
> - Walk both `ObjectCreationExpressionSyntax` and `ImplicitObjectCreationExpressionSyntax`, and compare the constructed type by its full name and assembly, never by its short name.
> - `new T()` on a type parameter, and creating a delegate, may give no ordinary constructor symbol although the type resolves. Do not report these as unresolved, and do not let that allowance hide a real failure to resolve.
> - If a creation in `src` cannot resolve because it needs a Razor component, do not pass over it: name it in your report.
> - `Excepted` also covers things that are not constructions, such as `SalonHome.Root` in the launcher and the clock. So the compiler check cannot demand that every exception excepts a construction. The text scan goes on making that demand.
> - The dependency to name in a failure: `ICommandRunner`, `IAgentProvider`, `ISourceControl`, `IResourceQueue`, the registered `DataFolder`, and `SpendingLimitFactory`.
>
> The examples
> - Run the text scan's `Found` on the same example texts, so that the record of which forms it finds comes from a run. An unrelated type of the same short name is a case where the two may differ the other way: record what the scan does with it.
> - Avoid the plain text `new ClaudeCodeProvider(` in the new file: `TestTierTests` would then ask for a `Tier`.
>
> Settled
> - Name the class `RegisteredConstructionTests` and keep every test of the compiler check in it. Keep the name `RegisteredThingsSourceTests`. The person's measuring commands filter by both names.
> - Compile each project once for the whole class. The check stays in the first tier: no process, no `dotnet` call.
> - A test, not an analyser in the build. `.cs` files only; the text scan goes on covering `.razor`. No breach is known. If one is found, mend it in `src` by taking the dependency, and do not add an exception.
> - If the package does not restore or build with warnings as errors, do not suppress warnings widely or edit `Directory.*`: say what failed in your report.
> - `evidence.md` changes only as the step's line says, plus the launcher's row where it applies. Record no cost figures and no verdict, leave "decides nothing" in the opening, and add no row for this check to the table of boundaries: a later step does those. Give as the commit the one the runs were made on, and say that this task's changes were on top of it.
>
> Done when
> - Both checks pass over `src`, the examples are rejected and allowed as the step's line says, and the temporary assertion is gone.
> - An uncompiled project and an unresolved creation are each shown to fail.
> - "The compiler check, tried" lists the forms, what each check found on `src` before exceptions, and what only one of them found, all from runs. It says plainly where that is nothing.
>
> The step's line, as the user approved it: **Compiler check for construction.** A new first-tier test class `RegisteredConstructionTests` in `tests/Salon.Engine.Tests/`, with no `Tier` trait, compiles the `.cs` files of each project of `src` with Roslyn, with the project's generated global usings, and reads the constructor the compiler resolved for each object creation. `Salon.Engine.Tests.csproj` gains the package reference `Microsoft.CodeAnalysis.CSharp`; no other project does. The check fails for a construction of one of the scan's six constructed kinds outside the files that `Excepted` of `RegisteredThingsSourceTests` allows for the kind, and names the file, line and expression and the dependency to take instead. The two tests share `Excepted` and the provider types. A project of `src` that is not compiled, and an object creation whose constructor does not resolve, fail the check and are not passed over. Small examples compiled in the test show that the check rejects direct construction and target-typed construction (in a `return` of a method's block body, an assignment to a field declared elsewhere and an argument) outside registration, allows construction in an excepted file, and allows an unrelated type of the same short name. The step changes `src/` only to mend a breach that either check finds. The step runs both checks over `src`, with every construction listed before exceptions (a temporary failing assertion run with `test` shows the lists, and is then taken out), and writes under a new heading "The compiler check, tried" in `docs/salon/manual/plugins/evidence.md`: the example forms, which of them the text scan finds, what each check finds on `src` and what only one of them finds, with the date and the commit. In the same file, the step corrects two statements that the step makes false. The bullet "no analyser enforces these" says that `Salon.Engine.Tests` references `Microsoft.CodeAnalysis.CSharp` for the compiler check, which is a test and not an analyser in the build. The sentence "No build or test was run to write it." says that the sentence holds for what was read in the code, and that "The compiler check, tried" reports runs. The text scan is not narrowed.
>
> This is step SAL-PL-100c of the plan in docs/salon/plans/SAL-PL-100-construction-guard-trial-and-test-cost.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I've built `SAL-PL-100c`, the compiler check, beside the text scan, and ticked it in the plan. The build passed, and so did a last run of the two construction test classes, `TestTierTests`, `RealUseTests` and `AgentsFileTests`. I didn't run the full suite; the `check` step does that.  **What changed** - **New check:** `tests/Salon.Engine.Tests/RegisteredConstructionTests.cs` compiles each of the 16 `src` projects and reads the constructor the compiler resolved for each object creation. - **Shared with the scan:** `RegisteredThingsSourceTests` now shares its exception list, its kinds and their types, and `Found` with the new class. The scan's rules are the same as before. - **Package reference:** `Salon.Engine.Tests` gains `Microsoft.CodeAnalysis.CSharp`, which restored and built with warnings as errors. - **Project reference:** it also gains a build-order reference to `Salon.Launcher`, so the launcher is built before these tests run. - **Record:** `evidence.md` has the new section "The compiler check, tried", the two corrected statements and the launcher's row. The runs were on commit `cdfd3def7254` with this task's changes on top. - **`src/`:** unchanged, as neither check found a breach.  **What the runs showed** - **On `src`:** the compiler check found 15 constructions, and the scan found the same 15. The compiler check found nothing the scan missed. - **Scan only:** it also matched 8 things that aren't constructions: `IServiceProvider`, `TimeProvider.System` and `SalonHome.Root`. - **In the examples:** the compiler check rejected three target-typed forms (in a `return`, a field assignment and an argument) that the scan missed. It also rejected construction through a `using` alias, an example I added beyond the step's list. - **Same short name:** the scan reports an unrelated `DataFolder` type as a breach, and the compiler check allows it. - **Razor:** no object creation in `src` failed to resolve, so none needed a Razor component.  **Not verified** I couldn't run this from a fresh clone, so the launcher's build-order reference hasn't been shown to work from nothing. In a fresh clone, `dotnet test tests/Salon.Engine.Tests --filter FullyQualifiedName~RegisteredConstructionTests` should pass. | 158288 | 41dd91d7 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: Launcher built first when Engine.Tests runs alone   tests/Salon.Engine.Tests/Salon.Engine.Tests.csproj gains a build-order reference to Salon.Launcher, so that src/Salon.Launcher/obj/<configuration>/<framework>/Salon.Launcher.GlobalUsings.g.cs exists before RegisteredConstructionTests reads it. It has the same form as the reference in Salon.Host.Tests.csproj. Every run so far built the whole solution, which builds the launcher anyway, so none shows that the reference is enough by itself. To check: in a fresh clone or worktree with no obj folders, run `dotnet test tests/Salon.Engine.Tests --filter FullyQualifiedName~RegisteredConstructionTests`. Expected: every test passes. If the reference did not work, the failure would say `Salon.Launcher is not compiled: … is missing.` | 154332 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,507 tests passed

## Tool calls

- implement attempt 1: `read_file` 15, `list_files` 4, `search_files` 10, `build` 2, `test` 5, `report` 3, `plan_step` 1
- review attempt 1: `read_file` 5, `test` 1, `search_files` 9, `list_files` 1

## Friction

- review finding: review attempt 1: passed with findings: "- unverified: Launcher built first when Engine.Tests runs alone   tests/Salon.Engine.Tests/Salon.Engine.Tests.csproj gains a build-order reference to Salon.Launcher, so that src/Salon.Launcher/obj/<configuration>/<framework>/Salon.Launcher.GlobalUsings.g.cs exists before RegisteredConstructionTests reads it. It has the same form as the reference in Salon.Host.Tests.csproj. Every run so far built the whole solution, which builds the launcher anyway, so none shows that the reference is enough by itself. To check: in a fresh clone or worktree with no obj folders, run `dotnet test tests/Salon.Engine.Tests --filter FullyQualifiedName~RegisteredConstructionTests`. Expected: every test passes. If the reference did not work, the failure would say `Salon.Launcher is not compiled: … is missing.`"

## Files reported changed

- `docs/salon/manual/plugins/evidence.md`
- `tests/Salon.Engine.Tests/RegisteredConstructionTests.cs`
- `tests/Salon.Engine.Tests/RegisteredThingsSourceTests.cs`
- `tests/Salon.Engine.Tests/Salon.Engine.Tests.csproj`
