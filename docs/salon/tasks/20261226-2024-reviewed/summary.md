---
task: 20261226-2024-reviewed
address: SAL-TK-939
workflow: reviewed
steps: SAL-PL-89a
stopped: reviewed
started: 2026-12-26T09:24:05Z
ended: 2026-12-26T11:52:29Z
branch: sal/tk-939
base: fcd79cc5fdb949fc494093a9cc9a0ff5e72981f2
tokens: 965786
by-model: claude-opus-5-6=253334, claude-sonnet-5-6=459118
budget: 0
---

# Task 20261226-2024-reviewed

## Task

> What this step is for: the later steps of the plan make the server's rounds and `salon status` cheaper. Your figures are the "before", and the same unchanged harness gives the "after". So the harness must not depend on how the product reads today, and it changes no product code.
>
> Where to start, from reading the plan's branch (nothing was run):
>
> 1. The made-up repository
> - `tests/Salon.Host.Tests/LargeWorld.cs`: `LargeWorld.Build` takes delegates for writing, committing, head and approving, so it serves real git as well as the simulated repository. `FeedCountsTests` and `PageTimingTests` use its constants (`Tasks`, `AgentsPerTask`, `PlanSteps`, `PlanTasks`, `FirstAtGate`) and count over what it builds. Keep what the present callers get as it is, and add ended tasks and ended plans as a separate addition that a caller asks for by number.
> - That addition is used by later counting tests on the simulated repository and by `RoundCost` on real git. Keep it cheap to build and independent of which one it is on.
> - `Build` writes `workflow.json` and `events.jsonl` for a task, and I saw no `task.json`. A later step counts reads of `task.json`, so look at what the product writes for a real task and let the added ended tasks have it. `Build` names task branches in the logs but creates none: the real branches are for you to make. At this number, make them with one git command that takes many refs, not one process each.
> - `ApproveMorePlans` in `tests/Salon.Host.Tests/FeedCountsTests.cs` shows how further plans are approved with `PlanApprovals.Approve`.
> - `tests/Salon.Engine.Tests/TestRepo.cs` is the fixture on real git (`Root`, `Source`, `Write`, `Commit`, `Git`), in a temporary folder of its own.
>
> 2. The plan round
> - `tests/Salon.Host.Tests/NovaMigrationRehearsalTests.cs`, lines 26-55, constructs a `PlanRunner` with all its parts, and runs one round with `RunOnceAsync()`. Copy that.
> - `IPlanCommands` in `src/Salon.Host/PlanRunner.cs` has default members that refuse; only `StartStepAsync` must be written. A stand-in that starts nothing keeps every agent out.
> - `PlanRunner.Scheduling` is the internal hook by which a test answers a scheduler's checks. Use it so that no check of the made-up repository runs.
> - Give the runner a data folder: without one it does not follow proposals, and the waiting proposals would cost nothing in the figures.
> - Schedulers and waits are kept between rounds, so the first round is not a quiet one. Run rounds until nothing more happens, wait for `Checks`, and only then measure. Do the same for the feeds: open and refresh once before the measured refresh.
> - For the round after a merge, make the merge between two rounds from outside the runner, and keep the cost of making it out of the figure.
>
> 3. The feeds
> - `tests/Salon.Host.Tests/SimulatedFeeds.cs`, as `FeedCountsTests` uses it, shows how a `FolderTaskFeed` is made; yours needs the real source control. `tests/Salon.Host.Tests/SpecialistFeedTests.cs`, near line 56, shows how a `DeskFeed` is made.
>
> 4. The built `salon status`
> - `Commands.Run` and `InstalledSalon.Install` in `tests/Salon.Host.Tests/InstallTests.cs` show how a test starts the built `salon.dll` with a `SALON_HOME` of its own. `TestHome` in `tests/Salon.Host.Tests/TestHome.cs` gives such a data folder and lists a `TestRepo` in it. No server may run under that folder, so that the command reads the repository itself. Check its exit code: the figure of a failed run is worthless.
> - `Commands.Run` does not give the child's processor time. The step's line asks for the processor time of the measuring process, which does not include the `salon` process. Label it so in the output, so that nobody reads it as the cost of `salon status`.
>
> 5. Counting git
> - `GitProgram.StartInfo` in `src/Salon.SourceControl.Git/GitProgram.cs` inherits the environment and removes `GitSourceControl.Variables` (`GIT_DIR`, `GIT_WORK_TREE`, `GIT_INDEX_FILE`) and every `SALON_*`. By reading, `GIT_TRACE2_EVENT` therefore passes. Prove it in the harness: a measurement that is known to call git must find a trace, or the test fails. A silent zero would look like a gain.
> - Set the variable only around what is measured, use a fresh trace location for each measurement, and restore the old value afterwards, so that building the repository is not counted. Git accepts an absolute path of an existing folder, and then writes one file for each process, which avoids mixed lines.
> - Git can start git processes of its own. Count them in one stated way, and say in the output and the account whether they are in the number and in the summed time. Summed running time can exceed the elapsed time where processes overlap; say that too.
>
> 6. The lists
> - `tests/Salon.Core.Tests/RealUseTests.cs` has two lists, `OnGit` and `StartingSalon`, with entries of the form `"Salon.Host.Tests/ClassName"`. `RoundCost` uses real git and starts the built `salon`, so by reading it needs an entry in both. `RealUseTests` and `TestTierTests` in the same project judge this, so run both.
>
> Settled:
> - The figures are printed and never judged: no assertion on a time. Do assert that the world is what it says it is (the numbers of task folders, plans and branches, the waiting proposals, the running plans), that no agent started, and that no check ran.
> - The figures are taken on the made-up repository, never on the person's own checkout, and nothing touches the person's own data folder.
> - The rule for every step of this plan: nothing may become stale. A change made by another process, by git or by hand is seen as soon as now, and a crash leaves nothing wrong. This rule comes from the request. The plan's document shows it under "Decided" in quotation marks as words of the person; they are not the person's words, so do not quote them as such.
>
> How to tell it is done:
> - `RoundCost` runs to its end once on this machine and prints all five measurements, each with its elapsed time, processor time, number of git processes and their summed running time.
> - `FeedCountsTests` passes with its counts unchanged. `PageTimingTests` still builds, and its world is unchanged.
> - The account gives the exact command to type from the root of the repository, including whatever is needed for the printed figures to show on the console when the test passes, and about how long the run took. The person runs it in the next step, so try that very command. Give the figures of your own run as a trial, not as the "before": other work may have been running on the machine.
>
> The step's line, as the user approved it: **Measure the cost of a round.** A test class `RoundCost` in `tests/Salon.Host.Tests`, marked `[Trait("Tier","slow")]` so that no check runs it, builds a made-up repository on real git of about 1,000 task folders, 84 `plan-runs` folders and 1,000 `sal/` branches, most of them ended, with some proposals waiting and some plans running. Start from `LargeWorld.Build` in `tests/Salon.Host.Tests/LargeWorld.cs`, and give `LargeWorld` a way to add ended tasks and ended plans in number, which SAL-PL-89c, SAL-PL-89e, SAL-PL-89f and SAL-PL-89m use in their counting tests. The test prints, for one quiet round of `PlanRunner`, one quiet refresh of `FolderTaskFeed` and of `DeskFeed`, one round after a merge, and one run of the built `salon status`: the time, the processor time of the measuring process, the number of git processes and their summed running time. Git processes are counted from git's own trace, with the environment variable `GIT_TRACE2_EVENT`, so that no product code changes and the same harness works before and after. Check that `GitSourceControl` passes `GIT_TRACE2_EVENT` on to git. No agent is called and no check of the made-up repository runs. The class is listed where `tests/Salon.Core.Tests/RealUseTests.cs` lists classes that may use real git and `salon`. The account says the command the person types to run the test. `RoundCost` guards against a gain claimed without a figure.
>
> This is step SAL-PL-89a of the plan in docs/salon/plans/SAL-PL-89-incremental-reads-in-server-and-status.md.
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `RoundCost` is built, and it ran to its end on this machine with all five measurements. I've ticked SAL-PL-89a. No product code changed.  **Command**, from the root of the repository (the last option makes a passing test print its figures):  ``` dotnet test tests/Salon.Host.Tests --filter "FullyQualifiedName~RoundCost" --logger "console;verbosity=detailed" ```  I couldn't type this myself, having no shell, so I haven't seen it print the table. The test takes about **6 minutes**, plus any build.  **Trial figures**, not the "before". A few other quick tests ran alongside, and other work may have been running on the machine.  \| Measurement \| Elapsed ms \| Processor ms \| Git processes (started by git) \| Git time ms \| \|---\|---\|---\|---\|---\| \| Quiet round of `PlanRunner` \| 85,738 \| 4,516 \| 845 (0) \| 51,365 \| \| Quiet refresh of `FolderTaskFeed` \| 3,088 \| 2,547 \| 2 (0) \| 392 \| \| Quiet refresh of `DeskFeed` \| 5 \| 0 \| 0 (0) \| 0 \| \| Round after a merge \| 81,452 \| 5,719 \| 865 (0) \| 51,153 \| \| Built `salon status` \| 13,348 \| 78 \| 100 (0) \| 5,694 \|  **How to read them** - **Processor time:** this is the measuring process only. It includes neither git's time nor the separate `salon status` process. - **Git processes:** every process that left a trace is counted, including any that git started itself. - **Git time:** this adds up only the processes git didn't start, so nothing is counted twice. Processes that overlap can make it more than the elapsed time.  **The made-up repository** - It has 1,000 task folders, 84 `plan-runs` folders, 1,085 branches, 4 running plans and 5 waiting proposals. - Its branches are `tst/…` and `salon/…` rather than `sal/…`, because its prefix is `TST`. - The round after a merge starts no step. The 40 tasks held as running already fill the limit on tasks running at once.  **Checks** - The build passes. - `FeedCountsTests` passes with its counts unchanged, and `RealUseTests` and `TestTierTests` pass. - `PageTimingTests` builds, and the world it uses is unchanged; I didn't run it.  **For the later steps:** `LargeWorld.AddEnded` adds ended tasks and plans in whatever number you ask for. It only writes files, so the caller makes the branches and commits. It has only run on real git so far, not on the simulated repository. | 305571 | 0c1af02b |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: Ended plans' branches do not hold the plan's document   `LargeWorld.AddEnded` records `Document = docs/salon/plans/<plan>-ended.md` for each ended plan, but writes the document only under `plans/done/` or `plans/declined/`. `RoundCost.Build` then makes every plan's branch at `head`, a commit from before any of these files was committed. So no ended plan's branch holds its document at any path.      The product leaves it otherwise. `PlanApprovals.Approve` records a document that is on the branch, and `PlanFinishing` moves it to `done/` on the repository's branch only, so a landed plan's branch still has it at `state.Document`.      Effect: `PlanScheduler.Read` (src/Salon.Engine/PlanScheduler.cs:256) asks `ReadFileAt(tip, state.Document!)`, gets null, and returns at once. The path of a plan that has landed whole (`Plans.Read`, `HumanSteps.HasLanded`, `PlanSchedule.Ready` with its waits) is never taken for any of the 70 landed plans. That path is what SAL-PL-89g changes, and SAL-PL-89f and SAL-PL-89g are to count over this same world. Their tests would count plans whose document is missing, not plans that landed. The summary of `AddEnded`, "as it would be left", is not true as it stands.      Mend: have the open document at `docs/salon/plans/<name>` in the commit that the ended plans' branches are made at, then move it to `done/` or `declined/` on main in a later commit. `AddEnded` must let a caller do this on real git and on the simulated repository, for example by writing in two parts or by taking the caller's commit and head as `Build` does. Assert in `RoundCost` that a landed plan's branch holds its document, since nothing shows it when it does not. - to fix: The round after a merge leaves main where it was   `RoundCost.Merge` commits only to the branch of TST-PL-1. `main` does not move between the quiet round and the round after the merge. The plan's document says under "What is there already" that `_read` is keyed by the commit landed on, "so each move of `main` reads every plan again", and SAL-PL-89g is to stop just that ("whatever `main` has moved to"). With `main` still, `_read` answers for every plan but one, and the figure is close to a second quiet round: the author's trial has 865 git processes against 845, and 81 s against 86 s.      So the cost that follows a merge into `main` has no "before" figure, and the gain of SAL-PL-89g there could not be shown. `RoundCost` is meant to guard against a gain claimed without a figure, and SAL-PL-89b takes the "before" on the commit of this step, so it is to be put right now.      Mend: between the two rounds also merge something into `main`, such as the work of a task of no plan, outside what is measured. Keep it one measurement, and say in the printed output what was merged and where. This matters only once the ended plans' branches hold their documents (the first finding): until then a moved `main` costs each of them one file read. - to fix: Ended plan tasks have an address salon never writes   In `AddEnded`, a plan's ended task gets `Address = "TST-PL-101-1"` in `task.json`, `TaskStarted` and `TaskDispatched`, beside `TaskBranch = tst/tk-101`. `Driver.StartAsync` mints a `TK` address for every task, of a plan or not, and writes `Address = address.ToString()` with `TaskBranch = address.Branch`, so the two always agree. `Addresses.Parse` answers null for `TST-PL-101-1`. The task asked that the added tasks have the `task.json` the product writes, because SAL-PL-89c counts reads of that file's address.      Mend: use `new Address("TST", "TK", 101 + i)` for the address of every added task, and the same in `TaskDispatched`. The older form in `Build` stays, as the present callers must get what they get now. - unverified: The typed command has not been seen to print the table   Neither the author nor I have a shell. I ran `RoundCost` through the test tool with every tier: it passed in 5 min 17 s (370 s with the build). That tool does not show a passing test's output, so I did not see the figures.      The person is to run, from the root of the repository: `dotnet test tests/Salon.Host.Tests --filter "FullyQualifiedName~RoundCost" --logger "console;verbosity=detailed"`. Expect one passed test and, under its standard output, a table of five rows, each with elapsed time, processor time, git processes and git time. - follow-up: What the runner asks for besides steps is not counted   The task asks for an assertion that no agent started. `Starts` in `RoundCost` counts only `StartStepAsync`. Turns of owners, the Desk and Specialists, resumes, retries and starts of proposals go to the default members of `IPlanCommands`, which refuse, so no agent can start. But no assertion says so, and a quiet round that asks for one of these would not be noticed. Counting every member in `Starts`, and asserting that the count does not move in the quiet round, would show it. | 314502 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: `RoundCost` is built and the reviewer's three faults are fixed. It passed on this machine and printed all five measurements. SAL-PL-89a is ticked, and no product code changed.  **Command**, from the root of the repository (the last option makes a passing test print its figures):  ``` dotnet test tests/Salon.Host.Tests --filter "FullyQualifiedName~RoundCost" --logger "console;verbosity=detailed" ```  The run takes about **8 minutes**, plus any build. I couldn't type this myself, having no shell, so I haven't seen this exact command print the table.  **Trial figures**, not the "before". The machine was busy, so other work may have run alongside.  \| Measurement \| Elapsed ms \| Processor ms \| Git processes (started by git) \| Git time ms \| \|---\|---\|---\|---\|---\| \| Quiet round of `PlanRunner` \| 95,685 \| 5,172 \| 1,085 (0) \| 62,436 \| \| Quiet refresh of `FolderTaskFeed` \| 2,830 \| 2,375 \| 2 (0) \| 351 \| \| Quiet refresh of `DeskFeed` \| 6 \| 0 \| 0 (0) \| 0 \| \| Round after a merge \| 116,610 \| 7,297 \| 1,257 (0) \| 72,019 \| \| Built `salon status` \| 41,149 \| 31 \| 418 (0) \| 23,535 \|  **How to read them** - **Processor time:** this is the measuring process only. It includes neither git's time nor the separate `salon status` process. - **Git processes:** every process that left a trace is counted, including any that git started itself. - **Git time:** this adds up only the processes git didn't start. Processes that overlap can make it more than the elapsed time.  **The made-up repository** - It has 1,000 task folders, 84 `plan-runs` folders, 1,085 branches, 4 running plans and 5 waiting proposals. - Its branches are `tst/…` and `salon/…` rather than `sal/…`, because its prefix is `TST`.  **What changed since the review** - **Ended plans:** each one's branch now holds its document, which then moves to `done/` or `declined/` on `main`. The test asserts this for every plan. Landed plans are now actually read, so the figures are higher than last time (`salon status` went from 100 git processes to 418). - **Round after a merge:** before it, one task is merged into the first plan's branch and a task of no plan into `main`. The output says so. The round starts no step; its one request is an owner's turn, which is refused. - **Addresses:** every added ended task now has a `TK` address that matches its branch. - **Server requests:** all the server's commands are now counted, not just step starts. The test asserts that the quiet round and feed refreshes ask for none.  **Checks** - `FeedCountsTests` passes with its counts unchanged, and `RealUseTests` and `TestTierTests` pass. - `PageTimingTests` compiles and its world is unchanged; I didn't run it. - To read the table, I added a temporary failing line at the end of the test and then removed it. I didn't rebuild after removing it.  **For the later steps:** `LargeWorld.AddEnded` adds as many ended tasks and plans as you ask for, on real git or the simulated repository. It takes your commit and head functions and calls commit once, while the plan documents are still open. You commit the rest, and make the branches at the commit it returns. | 153547 | cb278e10 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: The typed command has not been seen to print the table   No agent of the task has a shell. I ran `RoundCost` through the test tool with every tier: it passed in 8 min 42 s, 534 s with the build. The tool does not show the output of a passing test, so I saw no figures. The author read the table only through a temporary failing line, since removed.      The person is to run, from the root of the repository: `dotnet test tests/Salon.Host.Tests --filter "FullyQualifiedName~RoundCost" --logger "console;verbosity=detailed"`. Expect one passed test after about 9 minutes and, under its standard output, a table of five rows, each with elapsed time, processor time, git processes and git time. - follow-up: Ended plan tasks say they were merged into main   `LargeWorld.AddEnded` writes `Merged { Into = "main" }` for every ended task that was not rejected, the first 80 among them, which are tasks of plans. The product merges a plan's task into the plan's branch (`Driver.MergeBack` calls `MergeIntoPlan`), and `RoundCost.Merge` records it so. In `src` I found `Into` of a merge read only for display (`WorldView.cs`, `TaskFacts.razor`, `WorldColumn.razor`), so no count or figure changes. `Into = plan?.Branch ?? "main"` would make the summary "as it would be left" true. A later step that edits `LargeWorld` can take it along. | 192166 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `DC4856A0FFCAAB4B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,379 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,379 tests passed

## Tool calls

- implement attempt 1: `read_file` 23, `search_files` 46, `list_files` 2, `build` 8, `test` 2, `report` 2, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 7, `search_files` 21, `test` 1, `report` 1, `list_files` 2
- implement attempt 2: `read_file` 5, `search_files` 15, `test` 6, `report` 3, `delete` 1, `plan_step` 1
- review attempt 2: `read_file` 7, `test` 3, `search_files` 11, `report` 1

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Give a path listed by list_files."
- waited: 1 h 17 min in all to start or for the machine's resources
- refused: implement attempt 1: `report` refused once: "'Salon.Host.Tests.RoundCost.What_one_look_costs_on_a_large_world_on_real_git_is_printed' is not a failed test of call 5 (test). That call's report lists no failed tests."
- review finding: review attempt 2: passed with findings: "- unverified: The typed command has not been seen to print the table   No agent of the task has a shell. I ran `RoundCost` through the test tool with every tier: it passed in 8 min 42 s, 534 s with the build. The tool does not show the output of a passing test, so I saw no figures. The author read the table only through a temporary failing line, since removed.      The person is to run, from the root of the repository: `dotnet test tests/Salon.Host.Tests --filter "FullyQualifiedName~RoundCost" --logger "console;verbosity=detailed"`. Expect one passed test after about 9 minutes and, under its standard output, a table of five rows, each with elapsed time, processor time, git processes and git time. - follow-up: Ended plan tasks say they were merged into main   `LargeWorld.AddEnded` writes `Merged { Into = "main" }` for every ended task that was not rejected, the first 80 among them, which are tasks of plans. The product merges a plan's task into the plan's branch (`Driver.MergeBack` calls `MergeIntoPlan`), and `RoundCost.Merge` records it so. In `src` I found `Into` of a merge read only for display (`WorldView.cs`, `TaskFacts.razor`, `WorldColumn.razor`), so no count or figure changes. `Into = plan?.Branch ?? "main"` would make the summary "as it would be left" true. A later step that edits `LargeWorld` can take it along."

Said by agents, in their own words:

- implement attempt 1:
  > The test tool shows nothing a passing test prints, and this task's result is printed figures. I needed a second 6.5-minute run with a deliberate failure to read them. An option on test or report to see a passing test's output would have spared it. Separately, three build calls each waited 5 minutes in the queue and had to be called again.
- implement attempt 2:
  > `test` said "exited with code 1" and then "The run passed" when Salon.Host.Tests had not compiled; only the log showed the errors. A passing test's output can't be read either, so I spent a second 8-minute RoundCost run, with a temporary failing line, just to see its figures. Reporting the compile errors, and offering passing output through `report`, would have spared both.

## Files reported changed

- `tests/Salon.Core.Tests/RealUseTests.cs`
- `tests/Salon.Host.Tests/LargeWorld.cs`
- `tests/Salon.Host.Tests/LargeWorldEndedScratchTests.cs`
- `tests/Salon.Host.Tests/RoundCost.cs`
