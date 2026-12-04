---
task: 20261204-1822-reviewed-2
address: SAL-TK-187
workflow: reviewed
steps: SAL-PL-13d
stopped: reviewed
started: 2026-12-04T07:22:14Z
ended: 2026-12-04T07:44:57Z
branch: sal/tk-187
base: 8968b383089ec921cd1e24883d1c76f78c87bff7
tokens: 380615
budget: 0
---

# Task 20261204-1822-reviewed-2

## Task

> Plan: docs/salon/plans/SAL-PL-13-structured-commit-messages.md. Read "Decided", "The author's choices" and "The words". The step's line, given with this, lists what is built, refused and tested; follow it.
>
> The usage, from the plan:
> `salon commit <kind> [--for <address>]... -m <what changed> [-m <more>]`
> Commits what is staged. Kinds: plan, write-up, docs, fix, change, merge.
> The form of a refusal, for an unknown kind:
> `build` is not a kind of commit. Use one of plan, write-up, docs, fix, change, merge, as in `salon commit docs --for SAL-PL-13 -m "Say how commits are written"`.
>
> What the branch holds now
> - Steps a and b are in. In src/Salon.SourceControl.Abstractions: CommitMessage (with Check(CommitBy.Hand); CommitMessageException), CommitKinds.Read(name, CommitBy.Hand), which already refuses an unknown kind in the form above, and the internal CommitRenderer, visible to both adapters. Do not write a second check or renderer, and the command formats no part of the message.
> - ISourceControl.cs: every member that commits takes CommitMessage and commits as salon (checked as CommitBy.Salon, with `salon: `). The new method is the other case: checked as CommitBy.Hand before anything is made, no `salon: `.
>
> The method
> - It commits what is staged in the checkout the folder was opened in (RootFolder, which may not be the main checkout), with the person's own author, not the one given to Open. GitSourceControl.cs sets salon's identity through Identity()/InCopy for working copies; none of that applies here.
> - The person's hooks and signing apply as their configuration says: no --no-verify, no commit.gpgsign override. Keep the message intact (the other commits use --cleanup=verbatim). A commit that git or a hook refuses is reported with what was said.
> - It adds nothing to the index. A merge under way is concluded with both parents, also where nothing is staged beyond what is there. UnderWay() speaks of the main checkout, so look at the opened one.
> - Both adapters, and the simulation's scenarios file where the simulation needs a way to stage or begin a merge for the tests. The contract suite (tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs) holds both to it. The contract may not mention git (tests/Salon.Core.Tests/SourceControlContractTests.cs scans for it).
>
> The command
> - A new file in src/Salon.Cli, dispatched from Program.cs's args switch, with a line in Usage and in the explanation under it. PlanCheck.cs is a nearby example.
> - --for may be repeated: at most one task, and either one plan or steps of one plan. CommitMessage holds one Task, one Plan and a list of Steps, so a second task or plan must be refused by the command, never dropped silently. A plan beside its own step, two plans' steps and a repeated step are refused by Check. A plan beside a step of another plan is not "one plan or steps of one plan": refuse it.
> - The first -m is the line, a second is the body; the body's limits are Check's. The command does not cut the line.
> - A hand commit has no attempt and needs no --for.
> - Catalogue (src/Salon.Engine/Catalogue.cs) gains a public method saying whether an address has been given. It keeps only the next number of each kind, in docs/salon/catalogue.json and the mark in the shared folder (see Mint, Read, ReadMark): given means of this prefix and below the higher of the two. It mints and writes nothing.
> - A step address counts as given where its plan's address is given and the plan's document in the checkout has the letter (a part's letter included). See PlanFiles.PathsOf and Plans.Read(...).Find, as Driver.StepTitle uses them.
> - Every refusal names what is wrong and the right form, and commits nothing.
>
> Not this step: describe_change (SAL-PL-13c), AGENTS.md (the user's step f).
>
> Done when the project builds and the tests pass.
>
> The step's line, as the user approved it: **A person commits the same way.** `salon commit <kind> [--for <address>]... -m <what changed> [-m <more>]` commits what is staged, with the person's own author, no `salon: `, and the prefix and trailers rendered by SAL-PL-13a's renderer. SAL-PL-13d adds to `IRepository`, and to both adapters, a method that commits what is staged and takes `CommitMessage`. `--for` takes at most one task, and either one plan or steps of one plan. SAL-PL-13d adds to `Catalogue` a method that says whether an address has been given. The command refuses, naming the right form: a kind outside the kinds by hand; an address that does not read, is neither a task's, a plan's nor a step's, or has not been given; a step letter the plan's document does not have; what SAL-PL-13a's check refuses; and a checkout with nothing staged that is concluding no merge. Nothing is committed where the command refuses. The usage of `salon` lists the command. Files: `Program.cs`, a new file for the command in `Salon.Cli`, `Catalogue.cs`, `ISourceControl.cs`, `GitSourceControl.cs`, `SimulatedRepository.cs`, `SimulatedSourceControl.Scenarios.cs`. Tests cover the contract suite for the new method on both adapters, including that unstaged changes stay uncommitted and a merge is concluded with both parents; the command's message for no address, for a task, and for a step; and each refusal.
>
> This is step SAL-PL-13d of the plan in docs/salon/plans/SAL-PL-13-structured-commit-messages.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built `salon commit <kind> [--for <address>]... -m <what changed> [-m <more>]` (step SAL-PL-13d) and ticked step d in the plan. The project builds and the tests I selected pass.  **What changed** - **New method:** `IRepository.CommitStaged` is in both adapters. It commits what is staged in the checkout the folder was opened in, by the person's configured author, with no `salon: `. In git, the person's hooks and signing apply, and a refusal is reported with what git or the hook said. A merge under way is concluded with both parents. - **Command:** it is in the new file `src/Salon.Cli/CommitCommand.cs`, dispatched from `Program.cs` and listed in the usage text. Every refusal the step lists names what is wrong and the right form, and commits nothing. - **Catalogue:** the new `Catalogue.HasGiven` says whether an address has been given. So that it writes nothing, I moved the creation of the state folder from `StateFolder()` into `Mint`. - **Simulation:** each checkout now keeps its own staged files and merge state. For the tests I added `Stage`, `BeginMerge`, `ConfigurePerson` and `MessageOf`. - **Tests:** I added contract tests for the new method, a git-only test for a refusing hook, and `CommitCommandTests`. The git test fixture now clears the `GIT_AUTHOR_*` and `GIT_COMMITTER_*` variables, so a person's commit takes the repository's configured author.  **How the command behaves** - An address counts as given when its number is below the catalogue's next number of that kind. A number that was given out but never used therefore counts. - A step letter is looked up in the plan's document in the checkout you commit from. If that checkout has no single document for the plan, the step is refused and the message suggests naming the plan alone.  **What was run** - My first test run hit the 10-minute limit for one tool call. All 285 selected tests in `Salon.Core.Tests` had passed, including the git contract suite and the hook test. In `Salon.Engine.Tests` it showed three failures in my new tests, caused by a wrongly written sample plan. - After fixing that, `CommitCommandTests` (33), `CatalogueTests`, `PlanAddressingTests`, `TestTierTests` and `SimulatedScenarioTests` passed. - I did not run the whole first tier; the `check` step does that. Its filter leaves out the process tier, so it will not repeat the git tests.  **Not verified** - The command is tested only against the simulation. I did not run `salon commit` itself against a real git repository, and nothing exercised commit signing. - The hook test ran only on Windows.  I added no package or project reference. I left `describe_change` (step c) and `AGENTS.md` (step f) alone. | 329569 | 91fb7ff6 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No defects found. CommitStaged on both adapters, the CLI command, Catalogue.HasGiven and the tests meet the step's line; the tests I ran (CommitCommandTests, CommitStaged contract tests on both adapters, CatalogueTests) all pass. - Minor, not failing: src/Salon.Cli/CommitCommand.cs refuses the same task given twice as "`TST-TK-1` and `TST-TK-1` are two tasks", which reads oddly though it names the right form. - Minor, not failing: Catalogue.HasGiven throws CatalogueException when the catalogue file is of another prefix; Program's general handler reports it as a setup failure rather than as the command's own refusal. - Not verified: signing on a real machine, and running the command from a subfolder of a checkout; no test covers either. | 51046 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,772 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 4, `plan_step` 1
- review attempt 1: `test` 1

## Session compressions

- implement attempt 1: 1

## Files reported changed

- `src/Salon.Cli/CommitCommand.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Engine/Catalogue.cs`
- `src/Salon.SourceControl.Abstractions/ISourceControl.cs`
- `src/Salon.SourceControl.Git/GitSourceControl.cs`
- `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`
- `src/Salon.SourceControl.Simulated/SimulatedSourceControl.Scenarios.cs`
- `src/Salon.SourceControl.Simulated/SimulatedSourceControl.cs`
- `src/Salon.SourceControl.Simulated/Store.cs`
- `tests/Salon.Core.Tests/SourceControl/GitSourceControlFixture.cs`
- `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs`
- `tests/Salon.Core.Tests/SourceControl/ISourceControlFixture.cs`
- `tests/Salon.Core.Tests/SourceControl/SimulatedSourceControlTests.cs`
- `tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs`
- `tests/Salon.Engine.Tests/CommitCommandTests.cs`
