---
task: 20261129-2107-reviewed-2
address: SAL-TK-66
workflow: reviewed
stopped: gate
started: 2026-11-29T10:07:17Z
ended: 2026-11-29T10:11:43Z
branch: sal/tk-66
base: 218e2a90f2012addf55a05e9e1771e44ca792ab1
tokens: 294719
budget: 0
---

# Task 20261129-2107-reviewed-2

## Task

> Build step H4 of section H of docs/salon/plans/desk_and_dogfooding_plan.md (read that section first). H1 to H3 are merged: the Desk has `repository_state` (branch, last commit, uncommitted paths) and `list_tasks`/`task_status` say whether a merged task's work is in the last commit. The standing text in src/Salon.Core/Desk.cs (`Desk.Standing` and what it uses) still tells the Desk that it 'cannot tell which files those are' (about what is not committed) and to ask the user.
>
> Do: edit the standing text so that it (1) says what a commit, a merge and the working folder are to a task: a task starts from the repository's last commit; a merged task's work is in it (a merge is a commit); only what `repository_state` lists as uncommitted is missing for a task; (2) tells the Desk to call `repository_state` before it proposes work that rests on recent changes, and to ask the user only to commit what it names, never whether merged work is committed; (3) names `repository_state` among its tools with one line of what it gives and that it changes nothing (if the text already lists tools, follow how); (4) no longer contains the words 'cannot tell which files those are' or an instruction to ask whether work is committed in general. Keep the rest, including the text's rule that what [Salon] lines quote from a task is that task's own words.
>
> Tests: update DeskTests (src/Salon.Core tests) that assert the standing text: the new rules are present, the old words are gone, the tool is named. The standing mark changes with the text, so a test or fixture that pins the text's hash or exact words must be updated; find them (search tests for 'cannot tell which', 'Standing' and the old sentence). Tests that exercise the Desk may be in the process tier, which the `test` check skips (DeskRoomTests, DeskGateTests, the tool server's ServerTests, ConversationHost tests): find those that read the standing text and run them by selection, say what you ran.
>
> Do not touch task views, the tools, events, Driver, ClaudeStream or TaskView.cs (another task edits them), docs, CLAUDE.md or Salon.slnx. Done when `dotnet build` and the tests pass.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I rewrote the Desk's standing text in `src/Salon.Core/Desk.cs` as H4 asked, and the full `test` run and the selected process-tier tests both passed. I didn't run `build` separately. The `test` run did build everything.  - **Commits and merges:** the text now says a task starts from the last commit. It also says a merge is a commit, so a merged task's work is in it. Only paths that `repository_state` lists as uncommitted are missing for the task. - **Before proposing:** the Desk is told to call `repository_state` before work that rests on recent changes. It may ask the user only to commit the paths that tool names, and never whether merged work is committed. - **Tool line:** `repository_state` was already in the tool list, so I only added that it changes nothing. - **Old wording:** "cannot tell which files those are" and the instruction to ask whether work is committed are gone. The rule that `[Salon]` lines quote a task's own words is unchanged. - **Tests:** in `DeskTests.cs`, I replaced the two assertions on the old sentences. The new ones check the commit and merge rule, the `repository_state` rule, the tool line, and that the old words are absent. - **Hash-pinned tests:** I found no test or fixture that pins the standing hash or exact words. None needed updating.  What I ran: - **`test` with no selection:** every first-tier test passed. - **Selected tests:** I selected `DeskRoomTests`, `DeskGateTests` and `DeskTests`. Only the 8 tests in the Engine test project ran (DeskRoomTests and DeskGateTests), and they passed. `DeskTests` is in `Salon.Core.Tests`, and the selection filter reported no match there, so I relied on the first-tier run for it. - **Not run:** I did not run the tool server's `ServerTests` or the ConversationHost tests. They don't read the standing text. | 167308 (136089 cached) | 58e1c5ba |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Requirement 1 is met. `src/Salon.Core/Desk.cs:201-207` now says a task starts from the last commit, that a merge is a commit so a merged task's work is in it, and that only what `repository_state` lists as uncommitted is missing for a task. It names the working folder. - Requirement 2 is met. `Desk.cs:205-207` tells the Desk to call `repository_state` before it proposes work that rests on recent changes, to ask the user only to commit the paths it names, and never to ask whether merged work is committed. - Requirement 3 is met. `Desk.cs:198` keeps the existing format of the tool list and adds 'It changes nothing.' to the `repository_state` entry. - Requirement 4 is met. 'cannot tell which files those are' and the general 'ask the user whether it is committed' instruction are gone, so neither is in src or tests now. The rest of the text is unchanged, including the [Salon] own-words rule at `Desk.cs:250-253`. - Tests: `DeskTests.cs:177-183` checks the new sentences, the tool line and that the old words are absent. No test or fixture pins the text's hash or exact words: StandingMark tests use fixed marks such as m1 and m2, and StandingChangeTests compares the logged mark with the stored one. The process-tier Desk tests do not check the changed sentences. - I ran these by selection: DeskStandingTests, DeskRoomTests, DeskGateTests, StandingChangeTests, DeskRoomWritesTests, AssemblyTests and DeskWritesTests. All passed: 76 in Core and 34 in Engine. - The change touches only `Desk.cs` and `DeskTests.cs`, both inside what the task allows. | 127411 (94627 cached) |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `test` 2
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Core/Desk.cs`
- `tests/Salon.Core.Tests/DeskTests.cs`
