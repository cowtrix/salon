---
task: 20261230-2341-reviewed
address: SAL-TK-1164
workflow: reviewed
steps: SAL-PL-100e
stopped: reviewed
started: 2026-12-30T12:41:10Z
ended: 2026-12-30T13:30:00Z
branch: sal/tk-1164
base: 46b216eb1e1794a3bd66f475a95849a2efef8578
tokens: 313767
by-model: claude-opus-5-6=92829, claude-sonnet-5-6=128109
budget: 0
---

# Task 20261230-2341-reviewed

## Task

> Turn the committed figures into a record, and decide from them whether the compiler check stays. A person judges the result at the gate that follows.
>
> Start here
> - `docs/salon/manual/plugins/evidence.md`: "Figures taken for SAL-PL-100" holds the raw `MEASURED` lines, the commit, the machine and what else ran. "What verification costs" (with "Not measured") is where the derived figures belong. "The compiler check, tried" says what each check finds. The opening, the table of boundaries and the bullet "no analyser enforces these" also change.
> - `docs/salon/manual/plugins/design.md`, "First trial with Roslyn": the first two paragraphs propose the trial and are replaced. The third, "Use the dependencies found by analysis to predict which suites to run", stays, said to be not tried.
> - `tests/Salon.Engine.Tests/RegisteredConstructionTests.cs`: the check on trial. Its class summary says what it does not read.
> - `tests/Salon.Engine.Tests/RegisteredThingsSourceTests.cs`: the text scan. `Constructed`, `Excepted`, `Found` and the kind constants are shared with the check.
> - `tests/Salon.Engine.Tests/Salon.Engine.Tests.csproj`: the package reference, and the build-order reference to `Salon.Launcher` that was added for the check.
> - `AGENTS.md`, the invariant that begins "What a class needs is required", which names `RegisteredThingsSourceTests`.
> - `docs/salon/README.md`, the table "The manual": copy the form of the row for `manual/plugins/design.md`.
> - `Directory.Build.rsp` and `Directory.Build.props`: read only, for the point on build processes below.
>
> The building share: the subtraction does not work
> - By my reading, the median of the full command is 789.2 processor seconds with its build and 810.2 with `--no-build`. The step's formula gives about -21 s, or -2.7%. All three pairs come out negative. Work the figures out again from the lines.
> - Give that result as it is. Do not turn it into zero, a positive share or "building is free". Say that this method did not establish the share, and keep the share under "Not measured" with that reason.
> - Elapsed time does differ: medians of 142.3 s with the build and 90.0 s without. Give it as elapsed time, not as a share of processor time.
> - The runs with a build followed a complete `dotnet build` of the same tree, so they show the cost of a build with nothing changed, not of a clean one. The one clean-tree figure is the single `dotnet build` line, 276.4 s, a sample of one.
> - Build processes left over from an earlier run do not explain it: the two `Directory.Build` files turn off reused nodes and the shared compiler.
> - A possible explanation is that suites running at once cost more processor time: the medians of the eight suites run alone add up to about 719 s, against 810 s together. Nothing measured establishes the cause, so mark any explanation as unestablished.
>
> The compiler check's cost
> - Alone: compare its three runs with the text scan's three. Both include starting `dotnet test` and the test host, so the difference between them is closer to the added work than either figure.
> - Within `Salon.Engine.Tests`: compare the runs with filter `$f` (the last three lines) with that suite's runs that leave the check out. The processor and elapsed ranges overlap, so say that those differences are within the spread between runs. The peak memory ranges do not overlap.
> - The full `test` command was measured only without the check. Its peak memory with the check was not measured. Nor was what the package or the launcher reference adds to a build. Say so.
> - Give medians with their ranges and the sample of three.
>
> The decision
> - The judgement is yours, by the rule in the step's line. Weigh the forms that only the compiler check sees, listed under "The example forms", against the cost above. Say too that on `src` it found no construction that the scan missed, and no breach. No breach being found is not by itself a reason to remove it: the plan settled that a form shown by an example counts, whether or not salon holds one today.
> - The `**Decision.**` paragraph is one unwrapped line, because the gate quotes only the line that holds those words. It must make sense by itself, with the main figures in it.
>
> If the check is kept
> - In the table of boundaries and in `AGENTS.md`, say what it covers: constructions of the six kinds in `.cs` files, however they are written. The text scan alone still holds the clock reads, `SalonHome.Root`, `IServiceProvider` and `.razor` files. Correct the scan's "Known gap" cell so that it says which part the check now closes.
> - `tests/Salon.Core.Tests/AgentsFileTests.cs` checks names in backticks in `AGENTS.md`. A name of the form `Salon.X.Y` must be a folder of `src`, so `Salon.Engine.Tests` alone in backticks fails. The path `tests/Salon.Engine.Tests/` passes.
>
> If the check is removed
> - Also take out the build-order reference to `Salon.Launcher` with its comment, and correct the launcher's row under "How far project references reach". Return to private whatever only the check needed shared.
> - Keep the scan's providers taken from the shipped registrations, and all its patterns, exceptions and example rows. The version in `Directory.Packages.props` was there before the trial and stays.
> - "The compiler check, tried" stays as the record of the trial, worded so that it does not say the check is still there.
>
> Settled
> - The raw `MEASURED` lines stay as they are. The sentence above them, "Each command was run three times", is wrong for `dotnet build -m:6`, which ran once: correct that sentence.
> - The older figures (28 December, and the medians in `design.md`) came from salon's task logs on a shared machine. The new ones came from a machine with salon stopped. Keep both, each with its source, and do not present the difference as a saving.
> - "Elapsed time by suite" stays. The new processor times by suite go beside it with their own source. They leave out the compiler check, so say that for `Salon.Engine.Tests`.
> - The opening's bullet "This document proposes nothing" and "decides nothing" must agree with what the document now does. It still recommends no narrower verification.
> - The method: the script in the plan `docs/salon/plans/SAL-PL-100-construction-guard-trial-and-test-cost.md`, "How to measure", which counts a command and everything it starts by a Windows job object, as salon counts a check.
> - Name the scan of built assemblies, in the manner of `tests/Salon.Core.Tests/ForbiddenApiScanner.cs`, as untried, without recommending it.
>
> Done when every derived figure can be worked out again from the raw lines, no statement in the two plugin documents contradicts the figures or the decision, and the code matches the decision.
>
> The step's line, as the user approved it: **Record test cost, judge compiler check.** From the figures that `SAL-PL-100d` committed, `docs/salon/manual/plugins/evidence.md` gives, each with source, date, sample and commit: the median processor time of each test project; the share of `test` that is building, as the difference between the runs with and without `--no-build` over the run without the flag; and the compiler check's added processor time, peak memory and elapsed time, alone beside the text scan alone and within `Salon.Engine.Tests`. The "Not measured" list, the bullet that says the building share of `test` is not known and the other statements the figures overtake are brought up to date. The opening of `evidence.md` no longer says that the document "decides nothing": the opening says that the document records evidence and the decision on the compiler check, and says which findings come from runs. The bullet "no analyser enforces these" says what holds after the decision: with the check kept, that `Salon.Engine.Tests` alone references `Microsoft.CodeAnalysis.CSharp`, for the compiler check; with the check removed, that no project references the package. Under "First trial with Roslyn", `docs/salon/manual/plugins/design.md` says that the trial was run, whether the compiler check was kept, and that `evidence.md` holds the result, in place of the proposal to try the rule; the proposal to predict which suites to run from the dependencies found by analysis stays, as not tried. The record says how the measurement was taken, and names the scan of built assemblies as untried. A paragraph that starts `**Decision.**`, on one line, keeps or removes the compiler check and gives the reason: the check is kept only if it reports forms the text scan misses at a cost the figures justify. Removing it deletes `RegisteredConstructionTests.cs` and the package reference and takes back what only the test needed shared. Keeping it adds the test to the table of boundaries and to the invariant's sentence in `AGENTS.md`, without widening the invariant, and says which cases it covers; the text scan stays whole either way. The table "The manual" in `docs/salon/README.md` gains a row for `manual/plugins/evidence.md` directly beneath the row for `manual/plugins/design.md`.
>
> This is step SAL-PL-100e of the plan in docs/salon/plans/SAL-PL-100-construction-guard-trial-and-test-cost.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I've written the record for `SAL-PL-100e`, and the decision is to **keep the compiler check**, beside the whole text scan.  **Why keep it** - It catches four ways of writing a construction that the scan misses. It also allows an unrelated type with the same short name, which the scan would wrongly fail. - Run alone it took 9.3 processor seconds, against 1.8 for the scan. That is small beside the 789.2 of the `test` command without it. - Its main cost is memory: the Engine suite's peak rose from 538 to 744 MiB. - On `src` it found no construction the scan missed, and no breach.  **The building share was not established.** The formula gives −2.7% (−21.0 s), and all three pairs of runs came out negative. I reported it that way and left the share under "Not measured". My figures from the raw lines match yours. Elapsed time does differ: 142.3 s with the build and 90.0 s without.  **What changed** - **`evidence.md`:** it has the new figures, how they were taken, the one-line `**Decision.**` paragraph and the updated opening and boundary table. It names the scan of built assemblies as untried, and now says `dotnet build` ran only once. - **`design.md`:** the trial proposal now says it was run and the check kept. Predicting which suites to run stays, marked as not tried. - **`AGENTS.md` and `docs/salon/README.md`:** the invariant says what the compiler check covers, without widening it. The manual table has a row for `evidence.md`. - **Code and plan:** no code or package changed, since the check stays. I ticked `SAL-PL-100e`.  The tests for `AgentsFileTests`, `RegisteredConstructionTests`, `RegisteredThingsSourceTests`, `TextRulesTests` and `DocsWorkflowTests` passed. I reran `AgentsFileTests` after the last wording change to `AGENTS.md`. I did not run the full `build` and `test`; the workflow's `check` step does that.  **Not verified** - The full `test` command was never measured with the compiler check in it. - Nobody measured what the package or the `Salon.Launcher` reference adds to a build. - `evidence.md` links to the plan's "How to measure" section. That link will need updating if the plan file moves to `plans/done/`. | 128109 | 5082e5b2 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Link to "How to measure" breaks when SAL-PL-100 finishes   `docs/salon/manual/plugins/evidence.md`, "How the figures of 30 December were taken", links to `../../plans/SAL-PL-100-construction-guard-trial-and-test-cost.md#how-to-measure`. When the plan has no step left, salon moves the document to `docs/salon/plans/done/` (`src/Salon.Engine/PlanFinishing.cs`), and nothing in that file rewrites links to it. The path is right today and is the one the task named, so this change need not mend it. After the move, point the link at `../../plans/done/`. The text beside the link still says what the script does. - unverified: Peak memory of full `test` with the check in it   No raw line measures the whole `test` command with `RegisteredConstructionTests` included, and `evidence.md` says so in the decision and under "Not measured". The decision rests on the check run alone and within `Salon.Engine.Tests`, where the median peak rose from 538 to 744 MiB. To settle it, a person can run, with salon stopped and after a build, the plan's script three times on `dotnet test -m:6 --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky"`, and compare with the recorded 1,795 MiB (1,639 to 1,803) without the check. A rise of about 200 MiB or less would agree with the decision. | 185658 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8425C62CCAB4854F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,880 tests passed

## Tool calls

- implement attempt 1: `read_file` 11, `search_files` 4, `test` 2, `plan_step` 1
- review attempt 1: `read_file` 9, `search_files` 9, `test` 1, `list_files` 1

## Friction

- waited: 35 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: Link to "How to measure" breaks when SAL-PL-100 finishes   `docs/salon/manual/plugins/evidence.md`, "How the figures of 30 December were taken", links to `../../plans/SAL-PL-100-construction-guard-trial-and-test-cost.md#how-to-measure`. When the plan has no step left, salon moves the document to `docs/salon/plans/done/` (`src/Salon.Engine/PlanFinishing.cs`), and nothing in that file rewrites links to it. The path is right today and is the one the task named, so this change need not mend it. After the move, point the link at `../../plans/done/`. The text beside the link still says what the script does. - unverified: Peak memory of full `test` with the check in it   No raw line measures the whole `test` command with `RegisteredConstructionTests` included, and `evidence.md` says so in the decision and under "Not measured". The decision rests on the check run alone and within `Salon.Engine.Tests`, where the median peak rose from 538 to 744 MiB. To settle it, a person can run, with salon stopped and after a build, the plan's script three times on `dotnet test -m:6 --no-build --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky"`, and compare with the recorded 1,795 MiB (1,639 to 1,803) without the check. A rise of about 200 MiB or less would agree with the decision."

## Files reported changed

- `AGENTS.md`
- `docs/salon/README.md`
- `docs/salon/manual/plugins/design.md`
- `docs/salon/manual/plugins/evidence.md`
