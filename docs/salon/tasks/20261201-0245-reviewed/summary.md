---
task: 20261201-0245-reviewed
address: SAL-TK-93
workflow: reviewed
steps: SAL-PL-2a
stopped: reviewed
started: 2026-11-30T15:45:50Z
ended: 2026-11-30T15:55:12Z
branch: sal/tk-93
base: 4434cfe00e8b0ed9c29280af82a7a24f5cfa9854
tokens: 182861
budget: 0
---

# Task 20261201-0245-reviewed

## Task

> Why: a plan owner's turn can Read, Glob and Grep only the repository's main checkout, which is not the plan's branch. In an earlier plan the owner could not read a type already merged on the plan's branch and briefed two steps to define it.
>
> Where (check against the branch you start from):
> - `src/Salon.Engine/OwnerRoom.cs`: the constructor builds `ConversationSettings` with the repository root as `WorkingDirectory` and passes it to `Owner.Standing(...)` as `folder`. `RunTurnAsync` calls `ConversationHost.RunTurnAsync`.
> - `src/Salon.Engine/ConversationHost.cs`: `RunTurnAsync` holds the turn lock, may refuse or find nothing pending, then runs `TurnAsync` (a second time if the provider lost the session). `TurnRequest.WorkingDirectory` comes from the settings. `src/Salon.Providers.ClaudeCode/ClaudeCommand.cs` `TurnArguments` gives it to the agent with `--add-dir`.
> - `IRepository.Export(commit, folder)` (`src/Salon.SourceControl.Abstractions/ISourceControl.cs`) writes a commit's files into a folder and registers nothing in the repository. Git and the simulated source control both have it.
> - `src/Salon.Core/Owner.cs` `Standing`: it now says "The repository is at `{folder}`... What is there is the repository's own branch, which holds the plan's work only as far as it has landed."
> - Callers: `OwnerAsync` in `src/Salon.Cli/Program.cs` makes the `OwnerRoom`; `src/Salon.Engine/OwnerNews.cs` has its own settings that only record and say, and give no turn.
>
> What is wanted:
> 1. Before an owner's turn, salon makes a checkout of the plan's branch at its tip, as it is at that moment, in a folder of its own outside the repository (under salon's data folder, say). The turn's Read, Glob and Grep are given that folder and not the repository's checkout. The folder is removed after the turn, whether it succeeded, failed or was cancelled.
> 2. "Read-only": the owner writes nothing there. Nothing it holds may reach the repository, and nothing is registered in the repository.
> 3. The owner's standing text says what it now sees: a checkout of the plan's branch at its tip when the turn began. Keep in mind that a change of the standing text makes it be sent again (`StandingMark`), so a folder path that is the same from turn to turn is preferable to a new one each time.
>
> Things to get right:
> - Make and remove the folder only while the turn lock is held, so a second attempt refused as busy cannot delete the folder of a turn under way. No checkout is needed where no turn is given.
> - A folder left by a turn that was cut off must not stop or pollute the next one.
> - If the checkout cannot be made, do not fall back to the repository's checkout silently; the turn should be refused or fail with the reason recorded, so what waits on it does not wait for ever.
> - `Salon.Core` does no I/O; `Salon.Core` and `Salon.Engine` name nothing of Claude Code.
>
> Done when: a test has an owner's turn read a file that only the plan's branch holds (through the turn's working directory), and shows the folder is outside the repository and gone after the turn; the standing text says what the owner sees; existing tests pass. A test that starts git, salon or a server is marked `[Trait("Tier", "process")]`.
>
> The step's line, as the user approved it: An owner's turn sees its plan's branch: before the turn salon makes a read-only checkout of the plan's branch at its tip in a folder of its own outside the repository, the turn's Read, Glob and Grep are given that folder and not the repository's checkout, the folder is removed after the turn, and the owner's standing text says what it sees; a test has a turn read a file that only the plan's branch holds.
>
> This is step SAL-PL-2a of the plan in docs/salon/plans/SAL-PL-2-a-plan-on-the-page-may-be-acted-on.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The change is finished and the tests pass, so I'm writing up the result.  An owner's turn now reads a checkout of its plan's branch instead of the repository's main checkout. The build succeeded with no warnings. The tests I selected (names matching Owner, Conversation, Standing, TestTier, Escalation, Plan, SourceControl or Desk) passed with no failures. I didn't run the whole suite.  **What changed** - **Checkout** (`src/Salon.Engine/OwnerRoom.cs`): before a turn, the plan branch's tip is exported to `<data>/checkouts/<repository key>/<plan address>`, and the folder is removed afterwards.   - The path is the same every turn, so the standing text doesn't change from turn to turn.   - It sits outside the conversation folders, so a file in the checkout can't be mistaken for an owner's log.   - Nothing is registered in the repository. - **Turn lock** (`src/Salon.Engine/ConversationHost.cs`): a new optional `prepare` step runs only once a turn is certain to be given, while the lock is held. What it makes is disposed of before the lock is released, including after a failed or cancelled turn. - **Failures:** a leftover folder is deleted before the next export, without following links. If it can't be removed, or the export fails, the turn is recorded as refused with the reason, so nothing keeps waiting on it. There is no fallback to the main checkout. - **Standing text** (`src/Salon.Core/Owner.cs`): it now describes the checkout and what it does and doesn't hold. Because the text changed, existing owner conversations will be sent it again. - **One related wording fix:** the session opening told the owner to read an unmerged task's summary "in the repository's folder", which it can no longer reach. It now says the owner has only what is shown there.  **Tests** (`tests/Salon.Engine.Tests/OwnerRoomTests.cs`): new tests cover: - reading a file that only the plan's branch holds, from a folder outside the repository that is gone after the turn; - a fresh view each turn, with leftovers cleared; - removal after a failed or cancelled turn; - a second, busy attempt leaving the folder alone; - a refusal when the checkout can't be made; - the new standing text.  These use the simulated source control, so they start no process.  If a turn is cut off and the plan then ends, its leftover folder stays under the data folder, because no later turn comes to remove it. | 132954 | f7778bef |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The change meets the step. OwnerRoom gives each owner turn its own checkout folder, `<data>/checkouts/<repo>/<plan>`, and passes it as `WorkingDirectory` and into the standing text. The path is the same every turn, so `StandingMark` stays stable (OwnerRoom.cs:38-61). - The checkout is made only once a turn is certain. `ConversationHost.RunTurnAsync`'s new `prepare` hook runs inside the turn lock, after the refusal and pending checks. A turn refused as busy never reaches it, so it cannot delete the folder of a turn under way (ConversationHost.cs:119-133). - The folder is removed after the turn however it ends. Disposal uses `using`, which covers success, failure, cancellation and the retry for a lost session. - A folder left by a cut-off turn is cleared with `Git.Discard` before each export. If it cannot be cleared, or the export fails, the turn is recorded as `TurnRefused` with the reason. There is no silent fallback to the repository's checkout (OwnerRoom.cs:114-134). - The files are written with `IRepository.Export` and the branch is resolved from the plan's log at that moment. In git, Export reads the tree through a temporary index, so nothing is registered in the repository and its checkout is not touched. - The standing text now says what the owner reads: a checkout of the plan's branch at its tip when the turn began, made for the turn and removed after it. The note about the task summary is adjusted to match. `Salon.Core` does no I/O, and Engine names nothing of Claude Code. - The Claude Code provider runs a turn with its process folder set to the conversation folder, not the repository. With `--add-dir` now naming the checkout, Read, Glob and Grep no longer reach the repository's checkout. - The new tests cover: a turn reading a file only the plan's branch holds; the folder lying outside the repository and the conversation folder, and gone after the turn; files left by an earlier turn; removal after a failed or cancelled turn; a busy refusal leaving the running turn's checkout; a checkout that cannot be made being refused and recorded; and the standing text. - All the new tests use the simulated repository and start no process, so none needs the process tier. I ran OwnerRoomTests and ConversationHostTests and all 15 matching tests passed; salon's build and test checks also exited 0. | 49907 |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 2
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Core/Owner.cs`
- `src/Salon.Engine/ConversationHost.cs`
- `src/Salon.Engine/OwnerRoom.cs`
- `tests/Salon.Engine.Tests/OwnerRoomTests.cs`
