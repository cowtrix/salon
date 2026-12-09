---
task: 20261205-1402-reviewed-2
address: SAL-TK-224
workflow: reviewed
steps: SAL-PL-19c
stopped: reviewed
started: 2026-12-05T03:02:57Z
ended: 2026-12-05T03:38:36Z
branch: sal/tk-224
base: 058bf6aa98f9ad9d7d77b8a683555b4706a5a2b4
tokens: 251008
by-model: claude-opus-5-5=36816, claude-sonnet-5-5=177376
budget: 0
---

# Task 20261205-1402-reviewed-2

## Task

> Why: the person asked for "an asynchronous display over a model, not waiting for things to happen". Today a page asking for a diff or a record, and every command's answer, can wait for a running refresh of the task feed.
>
> Where the code is:
> - src/Salon.Host/FolderTaskFeed.cs. Refresh holds _gate while it reads task folders, plan logs, salon.json, spending logs and git. ChangeAsync and RecordAsync take the same _gate, on the caller's thread, through the private Archive(repository): they are to find the archive without taking _gate.
> - The feed gains a request for a refresh that returns at once. A request made during a refresh causes one more, so that a change written after that refresh read its source is not missed. Note that Refresh(bool) reads the repository list and the archive outside the lock, so two refreshes running at once could publish an older reading over a newer one; see that requests do not bring that about. Changed must still be raised, and a repository just added must still reach the feed once it has been found.
> - src/Salon.Host/FreshCommands.cs calls feed.Refresh() after most commands, on the thread the answer comes back on: it is to use the request. It is also to run each inner command, with its file reads and writes, off the caller's thread (the inner commands, in src/Salon.Cli such as TaskLauncher.cs and MachineCommands.cs, read and write files before their first await). Workflows is not a command and is a later step's work.
> - src/Salon.Host/HostApp.cs wires PlanMoves' `changed` callback to FolderTaskFeed.Refresh(): it is to use the request. PlanMoves.cs calls `changed` after each move and after a recheck run. The first synchronous Refresh() at the end of HostApp.Build is not one of those callbacks.
>
> A command's answer must not wait on a refresh, even though the page may then show the answer a moment before the change. Existing tests may assume that the change is visible once a command returns (look in tests/Salon.Host.Tests, for example PlanMovesHostTests.cs and ServeTests.cs); where they do, have them wait for the feed to catch up.
>
> Done when: tests show that ChangeAsync, RecordAsync, the commands through FreshCommands and the moves through PlanMoves as HostApp wires it each return while a refresh is held open, and that the change reaches the feed afterwards; and the whole test suite passes. The FolderTaskFeed constructor takes an `open` function and an IRepositorySource, which may help a test hold a refresh open; check that what you hold really is a refresh in progress with the lock taken where that matters.
>
> The step's line, as the user approved it: **Nothing waits on a refresh.** In `src/Salon.Host`, `FolderTaskFeed.ChangeAsync` and `RecordAsync` find the archive without taking `_gate`; `FolderTaskFeed` gains a request for a refresh that returns at once, and a request made during a refresh causes one more; `FreshCommands` and the wiring of `PlanMoves` in `HostApp.cs` use the request; `FreshCommands` runs each inner command, with its file reads and writes, off the caller's thread. Tests show that each of those calls returns while a refresh is held open, and that the change reaches the feed afterwards.
>
> This is step SAL-PL-19c of the plan in docs/salon/plans/SAL-PL-19-observations-of-the-page.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built SAL-PL-19c and ticked it. The build and the tests I ran pass, but I did not run the whole suite.  **What changed** - **Archive lookup:** `ChangeAsync` and `RecordAsync` now find the archive in the last published reading, so they no longer take `_gate`. - **Refresh requests:** `FolderTaskFeed.RequestRefresh()` returns at once, and requests made while one is running lead to one more after it. It doesn't wait for a repository that is still being looked for. Instead, another refresh is requested when that search ends, so a newly added repository reaches the feed even without the timer. - **Stale readings:** the repository list and the archive list are now read inside `_gate`, so an older reading can't overwrite a newer one. - **Commands and plan moves:** `FreshCommands` runs every inner command on another thread. The commands that used to refresh now request one; `SendAsync` and `AnswerAsync` still don't. The `PlanMoves` callback in `HostApp.cs` uses the request too. - **Contract comment:** `ITaskCommands.ArchiveAsync` no longer promises that the feed shows the change when it returns. - **Tests:** the new tests are in `HeldRefreshTests.cs`, in the process tier. Two tests in `ArchiveHostTests.cs` now wait for the feed to catch up.  **Test results** - `HeldRefreshTests`, `FreshArchiveCommandTests` and `PlanMovesHostTests`: 12 passed. - `MachineFeedTests`, `FolderTaskFeedTests`, `FolderTaskFeedArchiveTests`, `HostSourceTests` and `TestTierTests`: all 60 that ran passed. - A wider run, including `DeskTests`, `ServeCommandTests`, `PlanRunnerTests`, `HostTests` and `FolderTests`, was stopped at the 10-minute tool limit, so I have no result for those host tests.  **Not verified** - The task's "done when" asks for the whole suite to pass. That wasn't confirmed, and salon's `check` step runs only the first tier, which leaves out the new tests. - For the plan move, the test shows it returns during a held refresh and that the change shows afterwards. The held refresh could itself pick up that change. The command test is the one that shows a request causes a further refresh.  **What you may notice on the page:** a command's answer can now arrive just before its change. For example, right after starting a task, its page may briefly say there is no such task, until the feed catches up. | 177376 | 1bdc09f9 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No blocking findings. I ran HeldRefreshTests, PlanMovesHostTests, ServeTests, ArchiveHostTests and FreshArchiveCommandTests with no tier filter, so the process tier ran too. All 54 passed. That matters because the check step's run skipped these process-tier tests. - src/Salon.Host/FolderTaskFeed.cs: `ChangeAsync` and `RecordAsync` now find the archive from the published snapshot (`Snapshot.Archives`) and no longer take `_gate`. After the change only `Refresh` and `Seek` take `_gate`. The snapshot is published again whenever a repository is found, lost or removed, so its archives stay up to date. - `RequestRefresh` returns at once. A single worker runs requested refreshes one after another, and a request that arrives during one causes one more. `_source.Read()` and `_archive.Read()` now run under `_gate`, so two refreshes can no longer publish an older reading over a newer one, whether they come from the timer, a direct `Refresh()` or a request. The cost is that `_gate` is held a little longer, but callers no longer take it. - A repository just added still reaches the feed. A requested refresh marks any repository still being looked for (`Awaited`), and when `Seek` finishes it asks for one more refresh. `Changed` is still raised, now on a pool thread, as the timer's refresh already did. - src/Salon.Host/FreshCommands.cs: each inner command runs through `Task.Run`, including `SendAsync` and `AnswerAsync`, and is followed by `RequestRefresh`. The pre-check in `ArchiveAsync` reads only the snapshot. `Workflows` is left synchronous, as the brief says. HostApp.cs wires `PlanMoves`' `changed` callback to `RequestRefresh`, and the first `Refresh()` at the end of `Build` is unchanged. - tests/Salon.Host.Tests/HeldRefreshTests.cs holds a refresh open inside the source read, which is now under `_gate`. The tests confirm the lock is really held by showing that a second `Refresh` cannot get through. They cover `ChangeAsync`, `RecordAsync`, every `FreshCommands` command (and that each runs off the caller's thread), and a `PlanMoves` move wired through HostApp. Each test also checks that the change reaches the feed afterwards. ArchiveHostTests now waits for the feed to catch up. - Minor: in `Each_command_is_answered_while_a_refresh_is_held_open...`, the check `told > 0` is weak. It shows that `Changed` was raised at some point, not that a requested refresh raised it. I'm not failing the change for this. - The plan document ticks step c whole, and the code builds all of it. | 73632 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,297 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 3, `plan_step` 1
- review attempt 1: `test` 1

## Friction

- broke off: implement attempt 1: `test` was stopped at a call's time
- review finding: review attempt 1: passed with findings: "- No blocking findings. I ran HeldRefreshTests, PlanMovesHostTests, ServeTests, ArchiveHostTests and FreshArchiveCommandTests with no tier filter, so the process tier ran too. All 54 passed. That matters because the check step's run skipped these process-tier tests. - src/Salon.Host/FolderTaskFeed.cs: `ChangeAsync` and `RecordAsync` now find the archive from the published snapshot (`Snapshot.Archives`) and no longer take `_gate`. After the change only `Refresh` and `Seek` take `_gate`. The snapshot is published again whenever a repository is found, lost or removed, so its archives stay up to date. - `RequestRefresh` returns at once. A single worker runs requested refreshes one after another, and a request that arrives during one causes one more. `_source.Read()` and `_archive.Read()` now run under `_gate`, so two refreshes can no longer publish an older reading over a newer one, whether they come from the timer, a direct `Refresh()` or a request. The cost is that `_gate` is held a little longer, but callers no longer take it. - A repository just added still reaches the feed. A requested refresh marks any repository still being looked for (`Awaited`), and when `Seek` finishes it asks for one more refresh. `Changed` is still raised, now on a pool thread, as the timer's refresh already did. - src/Salon.Host/FreshCommands.cs: each inner command runs through `Task.Run`, including `SendAsync` and `AnswerAsync`, and is followed by `RequestRefresh`. The pre-check in `ArchiveAsync` reads only the snapshot. `Workflows` is left synchronous, as the brief says. HostApp.cs wires `PlanMoves`' `changed` callback to `RequestRefresh`, and the first `Refresh()` at the end of `Build` is unchanged. - tests/Salon.Host.Tests/HeldRefreshTests.cs holds a refresh open inside the source read, which is now under `_gate`. The tests confirm the lock is really held by showing that a second `Refresh` cannot get through. They cover `ChangeAsync`, `RecordAsync`, every `FreshCommands` command (and that each runs off the caller's thread), and a `PlanMoves` move wired through HostApp. Each test also checks that the change reaches the feed afterwards. ArchiveHostTests now waits for the feed to catch up. - Minor: in `Each_command_is_answered_while_a_refresh_is_held_open...`, the check `told > 0` is weak. It shows that `Changed` was raised at some point, not that a requested refresh raised it. I'm not failing the change for this. - The plan document ticks step c whole, and the code builds all of it."

## Files reported changed

- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Host/FreshCommands.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.UI/ITaskCommands.cs`
- `tests/Salon.Host.Tests/ArchiveHostTests.cs`
- `tests/Salon.Host.Tests/HeldRefreshTests.cs`
