---
task: 20261227-1606-reviewed
address: SAL-TK-1017
workflow: reviewed
steps: SAL-PL-94a
stopped: reviewed
started: 2026-12-27T05:06:26Z
ended: 2026-12-27T05:29:20Z
branch: sal/tk-1017
base: ab7784e4d299c3ce266f6148dda21eb99d8a2acb
tokens: 208693
by-model: claude-opus-5-6=61811, claude-sonnet-5-6=85071
budget: 0
---

# Task 20261227-1606-reviewed

## Task

> Start in `tests/Salon.Host.Tests/RoundCost.cs`. It is the only file to change.
>
> Members to use:
> - `Measure` and `Print` give elapsed and processor time in the table that is there. Reuse them for both first reads.
> - `Read(FolderTaskFeed)` refreshes a feed until it holds every task and a plan. A first read is making a new `FolderTaskFeed` and running `Read` on it. Today `Read(tasks)` runs unmeasured, just before the "quiet refresh of FolderTaskFeed" figure. That is the place for the second figure, after `Settle`.
> - The feed is constructed inline in the test. Both first reads need the same construction.
>
> What is settled:
> - The first of the two reads comes before anything else has read the made-up repository. `AssertTheWorld` reads plan logs and proposal waits, and `Settle` runs rounds, so this read goes after `Build` and the listing of the repository, and before both of those.
> - Memory is taken after a full, blocking collection with finalizers waited for, while the feed is still reachable (`GC.KeepAlive` after the reading). Print it for each of the two feeds. Let go of the first feed before the second is made, or the second figure holds both. Say in the output which measure of memory is printed.
> - The harness names nothing of how the product reads: no record type, no `record.json`, no count of opened logs. The class summary states this rule, and the same file must compile and run on builds with and without records.
> - The figures are printed and never judged, so add no assertion on a time or a size.
>
> Say in the printed text that the two first reads differ in more than what is on disk: the second runs in a process that has already compiled the code and holds process-wide caches, such as the `task.json` cache in `TaskArchive`.
>
> The figures printed today stay, with their labels, so that they can be compared with older runs.
>
> Done when the test, which has the trait `Tier=slow`, runs through and prints both first reads and both memory figures. Put the printed table in your last message.
>
> The step's line, as the user approved it: **RoundCost prints first read and memory.** `tests/Salon.Host.Tests/RoundCost.cs` also prints what the first read of a new `FolderTaskFeed` costs, in elapsed and processor time, and the memory the process holds with that feed after a collection. The measurement goes on not depending on how the product reads, so that the same code gives figures from builds with and without records. The first read is printed twice: before anything else has read the made-up repository, and after its first rounds.
>
> This is step SAL-PL-94a of the plan in docs/salon/plans/SAL-PL-94-records-of-ended-tasks-and-plans.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `RoundCost` now prints the first read of a new `FolderTaskFeed` twice, with the process's memory for each feed. `SAL-PL-94a` is ticked, and the only code file changed is `tests/Salon.Host.Tests/RoundCost.cs`.  The build passes, and the slow-tier test passes on the final file. A temporary check showed that the first feed had been collected before the second memory figure was taken.  The table below is from an earlier run that I made fail on purpose, because a passing test's output isn't shown. That run differed from the final file only by the temporary check lines and one comment.  ``` World built in 32.6 s: 1000 task folders, 84 plan-runs folders, 1085 branches. The server was quiet after 2 rounds.  Processor time is of the measuring process only: it has none of git's, nor of the salon process that `salon status` is. Git processes: every one that left a trace, those git started itself among them (in brackets). Git time: the running times of the processes that were not started by git, added up; each holds the time of what it started. Processes that overlap can make it more than the elapsed time.  measurement                         elapsed ms  processor ms     git processes  git time ms first read of feed, at the start         11758          5328            11 (0)          846 first read of feed, after rounds          5306          4016            11 (0)         1014 quiet round of PlanRunner                 1355          1031             2 (0)          277 quiet refresh of FolderTaskFeed           1629          1156             2 (0)          238 quiet refresh of DeskFeed                    9            16             0 (0)            0 round after a merge                       7622          1547            47 (0)         4205 salon status (built)                      4180             0            14 (0)          884 Before the round after a merge, task-26 was merged into tst/pl-1, the branch of TST-PL-1, and task-40, a task of no plan, into main. Asked of the server's commands since, and not done: OwnerTurnAsync.  A first read makes a new FolderTaskFeed and refreshes it until it holds every task and a plan. The two differ in more than what is on disk: the second runs in a process that has already compiled the code and holds process-wide caches, such as the task.json cache in TaskArchive.  Memory of the measuring process with that feed, after a full, blocking collection and the finalizers. Managed heap is GC.GetTotalMemory. Private memory is Process.PrivateMemorySize64, and holds the runtime and the test host too. At the second reading the process also holds the PlanRunner and what its rounds kept; the first feed is let go.  memory                              managed heap MiB   private MiB first read of feed, at the start                33.5          83.7 first read of feed, after rounds                44.0         108.1 The whole run took 79 s. ```  When comparing figures: - **Two memory measures:** I print both. Private memory is what the process holds, and the managed heap is less affected by the test host. - **The two memory rows:** they aren't like for like, because the second also includes the `PlanRunner`. - **Quiet refresh:** a full collection now runs just before "quiet refresh of FolderTaskFeed", which older runs didn't have. That could shift this figure a little against them; I didn't measure by how much. - **World build time:** "World built in" leaves out the new first read, so it still covers the same work as before. | 85071 | 5868beae |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: Table not seen printed by the final file   I ran RoundCost with every tier on the final file and it passed (1 test, 1 min 51 s), but the test tool does not show a passing test's output. The table in the implement step's message comes from a run its author made fail on purpose. Its rows and wording match what the final code prints. To see it from the final file, run: dotnet test tests/Salon.Host.Tests --filter "FullyQualifiedName~RoundCost" --logger "console;verbosity=detailed". Expect the rows 'first read of feed, at the start' and 'first read of feed, after rounds' in both the time table and the memory table, with the five older rows under their old labels. | 123622 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `6AC869F870C4D1CC`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,825 tests passed

## Tool calls

- implement attempt 1: `read_file` 4, `list_files` 1, `search_files` 7, `test` 3, `report` 2, `build` 1, `plan_step` 1
- review attempt 1: `read_file` 5, `test` 1, `search_files` 4, `report` 1

## Friction

- review finding: review attempt 1: passed with findings: "- unverified: Table not seen printed by the final file   I ran RoundCost with every tier on the final file and it passed (1 test, 1 min 51 s), but the test tool does not show a passing test's output. The table in the implement step's message comes from a run its author made fail on purpose. Its rows and wording match what the final code prints. To see it from the final file, run: dotnet test tests/Salon.Host.Tests --filter "FullyQualifiedName~RoundCost" --logger "console;verbosity=detailed". Expect the rows 'first read of feed, at the start' and 'first read of feed, after rounds' in both the time table and the memory table, with the five older rows under their old labels."

## Files reported changed

- `tests/Salon.Host.Tests/RoundCost.cs`
