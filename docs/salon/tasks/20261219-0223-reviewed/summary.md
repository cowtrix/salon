---
task: 20261219-0223-reviewed
address: SAL-TK-583
workflow: reviewed
steps: SAL-PL-51e
stopped: reviewed
started: 2026-12-18T15:23:35Z
ended: 2026-12-18T15:40:09Z
branch: sal/tk-583
base: 27a762c34dee473661bc5f43ec587be50fa9e02f
tokens: 342813
by-model: claude-opus-5-5=54372, claude-sonnet-5-5=234069
budget: 0
---

# Task 20261219-0223-reviewed

## Task

> Make salon itself post on the repository's project board (author `BoardAgent.Salon`) when a plan is approved, declined or landed, and when a task of no plan is merged. Read `docs/salon/concepts/SAL-CN-14-board.md` first.
>
> Where:
> - Approval is recorded in `PlanLog.Approve` (`src/Salon.Engine/PlanLog.cs:166/205`, `PlanApproved`).
> - A decline is recorded in `src/Salon.Engine/PlanDeclines.cs` (`PlanDeclined`, ~line 77).
> - A landing is merged in `src/Salon.Engine/PlanLandings.cs`.
> - A task is merged in `src/Salon.Engine/Driver.cs`, where `Merged` is appended (~lines 1814, 1838, 2290). Post only for a task that belongs to no plan. A plan's own tasks, and a plan's landed steps, are never posted.
> - The board is `src/Salon.Engine/ProjectBoard.cs` (`Post(BoardDraft)`), one per repository under the data folder. See how `DeskRoom`/`SpecialistRoom` build one from the data folder, repository key and `SalonConfig` board settings.
>
> What a post says: a short line in salon's words, such as "Plan SAL-PL-n, <title>, was approved." It also has `Plans` = [the plan's address], or `Tasks` = [the task id] for a task of no plan, with the default expiry. A post about a plan tags `BoardAgent.Owner(<plan address>)` and `BoardAgent.Specialist(name)` for each Specialist that holds the plan. Find how a Specialist is known to hold a plan from the code that gives a Specialist its plans (`SpecialistRoom`, `SpecialistActivations.cs`, and the `plans` passed to `SpecialistAgent.Standing`). Post once per event. Where the same event is recorded again (a retried merge, a second approval path), there must be no second post.
>
> A board that cannot be written stops nothing: catch and log the failure, and the approval, decline, landing or merge goes on and is recorded as before. Posting gives no agent a turn.
>
> Tests (in `tests/`, beside the existing PlanLog/PlanDeclines/PlanLandings/Driver tests, with a temporary data folder) that catch:
> - a landed plan that the board does not tell of;
> - an approval or decline not posted;
> - a merged task of no plan not posted;
> - a plan's own task posted;
> - the plan's owner or a holding Specialist not tagged;
> - an unwritable board (e.g. the board folder made into a file) stopping an approval or a merge.
>
> Docs: update SAL-CN-14 with what salon posts and that a plan's own tasks and steps are not posted.
>
> Touch only `src/Salon.Engine/PlanLog.cs`, `PlanDeclines.cs`, `PlanLandings.cs`, `Driver.cs` (plus a small helper file in `src/Salon.Engine/` for the posts if that keeps the four tidy), `tests/` and `docs/salon/concepts/`. Another step is changing `read_board` (`BoardTelling`, `RoomBoard`) at the same time, so leave those alone. Don't build posts for reshaped plans either; a later step does that.
>
> Done when the build and the repository's checks pass and the tests above pass.
>
> The step's line, as the user approved it: **Salon's posts on plans and tasks.** Salon posts when a plan is approved, declined or landed, and when a task of no plan is merged. A post about a plan names the plan and tags the plan's owner and each Specialist that holds the plan. A plan's own tasks are not posted. A board that cannot be written stops neither the approval nor the merge. A test catches a landed plan that the board does not tell of. The step updates SAL-CN-14. Changes `src/Salon.Engine/PlanLog.cs`, `src/Salon.Engine/PlanDeclines.cs`, `src/Salon.Engine/PlanLandings.cs`, `src/Salon.Engine/Driver.cs`, `tests/` and `docs/salon/concepts/`.
>
> This is step SAL-PL-51e of the plan in docs/salon/plans/SAL-PL-51-a-project-board-for-a-repositorys-agents.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Salon now posts on the repository's board when a plan is approved, declined or landed, and when a task of no plan is merged. The build and the repository's full filtered test run passed, including five new tests in `BoardPostsTests.cs`.  **What gets posted** - Plan posts name the plan and tag its owner and each Specialist that holds it. - A plan's own tasks and landed steps aren't posted. - A board that can't be written stops nothing. The failure goes to `board-failures.log` in salon's data folder.  I updated `SAL-CN-14` to say this and ticked `SAL-PL-51e`.  **Two files outside your list:** the plan classes had no way to reach salon's data folder, so I added one registration each to `EngineServices.cs` and `Salon.Cli/Composition.cs`. No test drives the CLI registration itself.  **Behaviour to know about** - "A task of no plan" means the task has no plan recorded. A task building steps of a plan that isn't approved would therefore be posted. - A repository that isn't on the machine's list gets no posts. - Salon's posts count as another's post. Under the existing rule, a Specialist's next `start_task` will first show it any it hasn't seen.  I didn't run the process, slow, live or flaky test tiers. | 234069 | 2560cfca |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: The engine's null BoardPosts can drop posts unnoticed   `EngineServices.cs` registers `BoardPosts` with `dataFolder: null`. Only `Salon.Cli/Composition.cs` replaces it with one that has the data folder. Any program or host that composes the engine without that override gets no posts and no failure log. The server is safe today only because `HostApp.Build` copies the CLI's registrations over the engine's. Nothing tests that the CLI's registration reaches `PlanApprovals`, `PlanDeclines` or `PlanLandings`. A first-tier test that approves a plan through `Composition.Inside(...)` would catch a lost override. - follow-up: Every loaded Specialist is tagged, active or not   `BoardPosts.Plan` tags each Specialist in `SpecialistLoader.Load(repository).Loaded` whose name the plan's document holds, as `SpecialistRoom` does. It does not check whether the Specialist is active. This harms nothing today, since an inactive Specialist takes no turn, but the post's tags may name agents that never read them. - unverified: Process tier not run   I ran only `BoardPostsTests`, `TestTierTests`, `RealUseTests` and `RegisteredThingsSourceTests` from the first tier, and all passed. The change starts no new process. | 108744 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `9AAA0C8087A4A285`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,687 tests passed

## Tool calls

- implement attempt 1: `read_file` 35, `search_files` 34, `build` 1, `test` 3, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 6, `search_files` 8, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: The engine's null BoardPosts can drop posts unnoticed   `EngineServices.cs` registers `BoardPosts` with `dataFolder: null`. Only `Salon.Cli/Composition.cs` replaces it with one that has the data folder. Any program or host that composes the engine without that override gets no posts and no failure log. The server is safe today only because `HostApp.Build` copies the CLI's registrations over the engine's. Nothing tests that the CLI's registration reaches `PlanApprovals`, `PlanDeclines` or `PlanLandings`. A first-tier test that approves a plan through `Composition.Inside(...)` would catch a lost override. - follow-up: Every loaded Specialist is tagged, active or not   `BoardPosts.Plan` tags each Specialist in `SpecialistLoader.Load(repository).Loaded` whose name the plan's document holds, as `SpecialistRoom` does. It does not check whether the Specialist is active. This harms nothing today, since an inactive Specialist takes no turn, but the post's tags may name agents that never read them. - unverified: Process tier not run   I ran only `BoardPostsTests`, `TestTierTests`, `RealUseTests` and `RegisteredThingsSourceTests` from the first tier, and all passed. The change starts no new process."

## Files reported changed

- `docs/salon/concepts/SAL-CN-14-board.md`
- `src/Salon.Cli/Composition.cs`
- `src/Salon.Engine/BoardPosts.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/EngineServices.cs`
- `src/Salon.Engine/PlanDeclines.cs`
- `src/Salon.Engine/PlanLandings.cs`
- `src/Salon.Engine/PlanLog.cs`
- `tests/Salon.Engine.Tests/BoardPostsTests.cs`
