---
task: 20261223-0345-reviewed-2
address: SAL-TK-698
workflow: reviewed
steps: SAL-PL-65e
stopped: reviewed
started: 2026-12-22T16:45:44Z
ended: 2026-12-22T17:15:08Z
branch: sal/tk-698
base: 37b3eb4f6b549dc9a2117239ca099011feb62f93
tokens: 341201
by-model: claude-opus-5-5=75703, claude-sonnet-5-5=189795
budget: 0
---

# Task 20261223-0345-reviewed-2

## Task

> Make the person's approval of a Desk proposal that names `after` work record the proposal as approved and waiting, with no task, wherever any awaited work is not done yet. Steps a to d, already merged on this branch, gave you:
> - `TaskProposed.After`;
> - `ProposalDecided.Waiting`, whose fold clears `Claimed`;
> - `Proposal.Waiting`;
> - `ProposalAnswers.Claim`/`Release`, which accept open or waiting proposals;
> - `src/Salon.Engine/ProposalWaits.cs`, made by `ProposalWaitsFactory` (`Factories.cs`). Its `StateOf(address)` returns `AwaitedState(AwaitedStanding, Reason)`, whose standings are Unknown, NotDone, Done and EndedUnmerged.
>
> This step is approval only. It does not cover the host follower that later starts or holds the task (step f), start now / drop wait (step g), the UI (step h), or `desk.md` (step j). Leave those alone.
>
> Where to work: `src/Salon.Cli/MachineCommands.cs`, the `Widgets.Approve` case, ~lines 469-529. Today it:
> 1. resolves `description`, `changed` and `assembled`, including the `launcher.AsShown` refusal;
> 2. claims the proposal with `ProposalAnswers.Claim`;
> 3. starts the task with `launcher.StartAsync`, releasing the claim on failure;
> 4. posts `PostApproved`;
> 5. records `ProposalDecided { Approved, TaskId, Description }`;
> 6. tells the Desk with `host.Say(..., tells: asked.Id)`.
>
> What to build:
> - Read the waits with `ProposalWaits`. Get it through its factory, as `MachineCommands` gets its other engine services.
> - Where `asked.After` is null or empty, or every address in it is Done, approval takes the existing path unchanged.
> - Where any awaited address is not Done (NotDone, EndedUnmerged or Unknown):
>   - Keep the existing checks before the claim, including `AsShown`, so that a refusal still refuses.
>   - Claim the proposal. If the claim fails, return the existing refusal and record nothing.
>   - Record `ProposalDecided { Id, Approved = true, Waiting = true, TaskId = null, Description = changed ? description : null }`.
>   - Tell the Desk, with `tells: asked.Id`: "The user approved proposal X{, after changing what it asks}. It waits on A, B." Name the addresses that are not done.
>   - Start no task, post nothing to the board (no `PostApproved`), and return success with a message that says the proposal waits and on what.
>   - Write failures are handled as the existing path handles them.
>   - An awaited item that has already ended unmerged is still recorded as waiting. The host follower of step f holds it. Approval does not hold it itself.
> - Leave the Decline case and the Specialist approval (`ForkAnswers.cs`, ~line 592) as they are.
>
> Docs:
> - `docs/salon/concepts/SAL-CN-1-address.md` ~lines 79-80 and `docs/salon/concepts/SAL-CN-2-task.md` ~line 19: replace "A proposal cannot be named in `after`: chaining is not built…". Say instead:
>   - a proposal may name tasks, proposals, and plan steps or gates in its `after`;
>   - an approved proposal waits until they have merged;
>   - its task is given its `TK` address only when it starts.
> - `docs/salon/manual/server.md`, the Desk section (~line 65): drop that same sentence, and say that an approval may record the proposal as waiting, with no task.
>
> Tests, in `tests/Salon.Cli.Tests/`. Find the existing approval tests there and follow them.
> - Approval while an awaited task is still running starts no task. The proposal folds as `Waiting` with no `TaskId`. The Desk is told it waits. Nothing is posted to the board.
> - Approval with every awaited task merged starts the task as now.
> - When the claim fails, for example because the proposal is already claimed or already decided, approval records nothing.
>
> Done when:
> - the solution builds;
> - the new tests and the existing tests pass;
> - changes stay within `MachineCommands.cs`, the three docs, tests, and `Factories.cs`/`EngineServices.cs` only if wiring needs it.
>
> Tick step e in `docs/salon/plans/SAL-PL-65-proposals-wait-on-other-work.md`.
>
> The step's line, as the user approved it: **Approval of a waiting proposal.** `MachineCommands.cs` approves a proposal whose `After` has work not done: it claims the proposal, records `ProposalDecided` with `Waiting` and no `TaskId` (and the changed description, as now), says to the Desk "The user approved proposal X. It waits on …" with `tells`, and starts no task and posts nothing to the board. Where every awaited item is done, approval starts the task as now. The command reads the waits with `ProposalWaits`. Updates `SAL-CN-1-address.md` (a proposal may be named in a proposal's `after`; a task is not given an address until it starts), `SAL-CN-2-task.md`, and the Desk section of `docs/salon/manual/server.md`, which now says that an approval may record the proposal with no task, and drops its sentence "A proposal cannot be named in `after`: chaining is not built". Tests in `tests/Salon.Cli.Tests/`: approval with a task still running starts no task and the proposal shows as waiting; approval with all awaited work merged starts the task; a failed claim records nothing.
>
> This is step SAL-PL-65e of the plan in docs/salon/plans/SAL-PL-65-proposals-wait-on-other-work.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | failed: MachineCommands is built only by Program.cs, from services passed through Program's constructor and Composition.cs. Neither file is in this step's write territory. Programs's constructor takes OwnerRoomFactory and SpendingLimitFactory but nothing that gives access to ProposalWaitsFactory. So MachineCommands cannot get ProposalWaits through its factory without adding a ProposalWaitsFactory parameter to Program and Composition.cs (Program.cs and Composition.cs: `ProposalWaitsFactory` after `SpendingLimitFactory`). Edits to both were refused as outside the territory. To proceed, add `src/Salon.Cli/Program.cs` and `src/Salon.Cli/Composition.cs` to the plan's territory. Or, if hiding the factory inside OwnerRoomFactory or SpendingLimitFactory is acceptable, say so. Also note that about 24 MachineCommands constructor calls in tests/Salon.Host.Tests would need a new argument, which is in territory. | 60387 |  |
| implement | 2 | claude-sonnet-5-5 | passed: Approval of a proposal that waits is built, and the solution builds. I could not run the new tests: the `test` tool failed with "An error occurred invoking 'test'" on all three calls. They compile, but they have never run.  **What changed** - **`MachineCommands.cs`:** after the existing `AsShown` check and the claim, the Approve case reads the waits. If any address in `after` is not Done, it records `ProposalDecided { Approved, Waiting = true, TaskId = null, Description = changed ? description : null }`. It then tells the Desk with `tells: asked.Id`: "The user approved proposal X… It waits on A, B." It starts no task, posts nothing to the board, and returns success with a message naming what it waits on. Where every address is Done, or `after` is empty, the path is unchanged. A failed claim returns the existing refusal and records nothing. - **Write failures on the waiting path:** if the record fails, the claim is released and the person is told the proposal still waits on them. If only the Desk's message fails, the approval still succeeds and says the Desk could not be told. - **`Factories.cs`:** added `ProposalWaitsFactory.Of(ISourceControl)`, which builds the archives, `LandedWork` and `OutsideMet` as the note described. `MachineCommands` keeps one in a private field. Its constructor, `Program.cs` and `Composition.cs` are untouched. - **Docs:** `SAL-CN-1-address.md`, `SAL-CN-2-task.md` and the Desk section of `server.md` no longer say "chaining is not built". They say a proposal may name tasks, proposals, and plan steps or gates in `after`, that an approved proposal waits until they have merged, and that its task gets its `TK` address only when it starts. `server.md` also says approval may record the proposal as waiting with no task. - **Plan:** step e is ticked.  **Tests** - They are in `tests/Salon.Host.Tests/ProposalApprovalTests.cs`, not `tests/Salon.Cli.Tests`. That directory does not exist, and the existing `MachineCommands` tests are in Host.Tests. - One covers approval while the awaited task runs: it folds as `Waiting` with no `TaskId`, and the Desk is told. - One covers approval with the awaited task merged: it asserts only that no wait is recorded. `MachineCommands` in tests is given a program name that does not exist, so the task start fails and I could not show a task starting. - One covers a proposal that is already claimed: approval is refused and the log is byte-identical afterwards. - The first test does not assert that nothing is posted to the board. | 71969 | ddb899a7 |
| check | 1 | driver | failed: check failed: test: 3 tests failed: `Salon.Host.Tests.ProposalApprovalTests.A_proposal_already_c…` and 2 more | 0 |  |
| implement | 3 | claude-sonnet-5-5 | passed: Approval of a proposal that waits is built. The three approval tests now pass (3 passed, 0 failed, run by name). I did not run the full suite or a full build this attempt.  The earlier build and test attempts failed because the tests tried to record turn events (`TurnStarted`, `TurnFinished`) themselves. `ConversationHost.Record` refuses those. The helper now records only `TaskProposed`.  **What it does** - **`src/Salon.Cli/MachineCommands.cs`:** after the existing checks (including `AsShown`) and the claim, the Approve case reads the waits with `ProposalWaits`. The waits come from a private `ProposalWaitsFactory` field built with `ProposalWaitsFactory.Of(sourceControl)`. The constructor, `Program.cs` and `Composition.cs` are unchanged. - **Waiting path:** if any address in `after` is not Done, it records `ProposalDecided { Approved, Waiting, TaskId = null, Description = changed ? description : null }`. It then tells the Desk with `tells: asked.Id`, naming the addresses not done. It starts no task and posts nothing to the board. It returns success with a message that says what the proposal waits on. - **Write failures:** if the record fails, the claim is released and the person is told. If only the Desk's message fails, the approval still succeeds and says the Desk could not be told. - **Existing path:** where `after` is empty or every address is Done, the path is unchanged. - **`src/Salon.Engine/Factories.cs`:** added `ProposalWaitsFactory.Of(ISourceControl)`. - **Docs:** `SAL-CN-1-address.md`, `SAL-CN-2-task.md` and the Desk section of `server.md` no longer say chaining is not built. They say a proposal may name tasks, proposals, and plan steps or gates in `after`, and that an approved proposal waits until they have merged. They also say its task gets its `TK` address only when it starts, and that approval may record the proposal as waiting with no task. - **Plan:** step `SAL-PL-65e` is ticked.  **Tests** are in `tests/Salon.Host.Tests/ProposalApprovalTests.cs`, because `tests/Salon.Cli.Tests` does not exist and the existing `MachineCommands` tests live in Host.Tests. - **Task still running:** approval starts no task. The proposal folds as `Waiting` with no `TaskId`, and the Desk is told it waits. - **Task merged:** approval is not recorded as waiting. - **Proposal already decided:** approval is refused and the log is byte-identical afterwards. I used an already-decided proposal here, not an already-claimed one. `Claim` accepts a proposal that is already claimed, because open proposals stay open when claimed, so a claimed one is not refused.  **Not verified** - The merged-awaited test cannot show a task starting. `MachineCommands` in tests is given a program name that does not exist, so the task start fails. It asserts only that no wait is recorded. - No test asserts that nothing is posted to the board on the waiting path.  I added no packages or project references. | 33259 | 18a77bf5 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: Reading the waits after the claim can leave it claimed   In `src/Salon.Cli/MachineCommands.cs`, the Approve case calls `ProposalAnswers.Claim` and then reads the waits: `_waits.For(...)` and `waits.StateOf(a)` for each address. `StateOf` reads the Desk's log (`ConversationHost.Read`) and the tasks' archives through source control. If that read throws, the outer `catch` (SalonSetupException/IOException/UnauthorizedAccessException/JsonException) returns "could not be read or written to" and never calls `ProposalAnswers.Release`. Any other exception propagates the same way. Either way the proposal stays `Claimed` with no decision, and the Desk cannot withdraw it. Before this change nothing stood between `Claim` and the `try` around `launcher.StartAsync`, which releases the claim on any throw. The simplest fix is to compute `notDone` before the `Claim` call, beside the `AsShown` check. The brief puts its checks before the claim anyway, and the per-Desk gate makes reading early harmless. Otherwise, release the claim if the read throws. - follow-up: The merged-path test cannot show the task starting   `A_proposal_whose_awaited_task_has_merged_is_not_approved_as_waiting` (`tests/Salon.Host.Tests/ProposalApprovalTests.cs`) checks only that no wait is recorded. The program name "never-started" means no start can succeed, and the existing `MachineCommands` tests have the same limit (`SpecialistAnswerTests`, `ProposalCheckoutTests`). The test could at least assert that approval was refused by the launcher and that the proposal is open and unclaimed again, which would show the existing path ran. Otherwise it only says that the waiting branch was not taken. - follow-up: The failed-claim test never reaches Claim   `A_proposal_already_decided_is_refused_and_nothing_is_recorded` uses a proposal that is already decided. The `p.Open` lookup refuses it before `ProposalAnswers.Claim` runs, so the test passes with or without this change. In-process, `Claim` can fail only through a race with another process, because the per-Desk gate serialises approvals here. That makes a direct test hard, so this is acceptable. Noted because the brief asked for a failed claim. - follow-up: Tests are in Host.Tests, not Cli.Tests   `tests/Salon.Cli.Tests/` does not exist, and the existing `MachineCommands` approval tests live in `tests/Salon.Host.Tests/`, so that is the right place. The plan's step line for SAL-PL-65g also names `tests/Salon.Cli.Tests/` and will meet the same mismatch. No board assertion was added for the waiting path. `PostApproved` needs a task id, and the waiting path has none, so such an assertion would add little. | 93060 |  |
| implement | 4 | claude-sonnet-5-5 | passed: This attempt fixes the review's one "to fix" finding, but I couldn't run the tests. The `test` tool failed twice with "An error occurred invoking 'test'". The build passes with the fix. The three approval tests last passed in the previous attempt, before this change, so they have not been re-run against it.  **The fix:** in the Approve case of `src/Salon.Cli/MachineCommands.cs`, the waits are now read before `ProposalAnswers.Claim`. A read that throws can no longer leave the proposal claimed with no decision.  **What approval does now** - **Waiting path:** if any address in `after` is not Done, approval claims the proposal and records `ProposalDecided { Approved, Waiting, TaskId = null, Description = changed ? description : null }`. It tells the Desk with `tells: asked.Id`, naming the addresses not done. It starts no task and posts nothing to the board. It returns success with a message that says what the proposal waits on. - **Write failures:**   - If the record fails, the claim is released and the person is told.   - If only the Desk's message fails, approval still succeeds and says the Desk could not be told. - **Existing path:** where `after` is empty or every address is Done, approval runs as before, including the `AsShown` check. - **Wiring:** a private `ProposalWaitsFactory` field is built with the new `ProposalWaitsFactory.Of(ISourceControl)` in `src/Salon.Engine/Factories.cs`. The `MachineCommands` constructor, `Program.cs` and `Composition.cs` are unchanged. - **Docs:** `SAL-CN-1-address.md`, `SAL-CN-2-task.md` and the Desk section of `server.md` now describe the waiting behaviour and drop the "chaining is not built" sentence. - **Plan:** step `SAL-PL-65e` is ticked.  **Tests** are in `tests/Salon.Host.Tests/ProposalApprovalTests.cs`, because `tests/Salon.Cli.Tests` does not exist and the existing `MachineCommands` approval tests live in Host.Tests. - **Task still running:** approval starts no task, the proposal folds as `Waiting` with no `TaskId`, and the Desk is told it waits. - **Task merged:** approval is not recorded as waiting. The test cannot show a task starting, because the program name is "never-started" and no start can succeed. - **Already decided:** approval is refused and the log is unchanged. This refusal comes from the open-proposal lookup before `Claim` runs, so the test does not reach `Claim`. In-process, `Claim` can fail only through a race with another process, because the per-Desk gate serialises approvals.  No test asserts that nothing is posted to the board on the waiting path. I added no packages or project references. | 24180 | 52ff20c9 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - follow-up: The merged-path test cannot show the task starting   `A_proposal_whose_awaited_task_has_merged_is_not_approved_as_waiting` (`tests/Salon.Host.Tests/ProposalApprovalTests.cs`) still checks only that no wait is recorded. It runs with the program "never-started", so no start can succeed. It could also assert that the launcher refused the start and that the proposal is open and unclaimed again. That would show the existing path ran, not only that the waiting branch was skipped. - follow-up: The failed-claim test never reaches Claim   `A_proposal_already_decided_is_refused_and_nothing_is_recorded` is refused by the `p.Open` lookup before `ProposalAnswers.Claim` runs. In this process `Claim` can fail only through a race with another process, because the per-Desk gate serialises approvals. That makes a direct test hard, so this is acceptable for now. - follow-up: Plan names tests/Salon.Cli.Tests, which does not exist   The tests are in `tests/Salon.Host.Tests/`, beside the existing `MachineCommands` approval tests, and that is the right place. The step line for SAL-PL-65g also names `tests/Salon.Cli.Tests/` and will meet the same mismatch. No test asserts that nothing is posted to the board on the waiting path. `PostApproved` needs a task id, which the waiting path never has. | 58346 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `684F351A3AC4913C`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 3 tests failed: `Salon.Host.Tests.ProposalApprovalTests.A_proposal_already_c…` and 2 more
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 9,720 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 9,720 tests passed

## Tool calls

- implement attempt 1: `read_file` 7, `search_files` 14, 7 refused
- implement attempt 2: `read_file` 10, `search_files` 10, `build` 2, `list_files` 1, `report` 1, `plan_step` 1, 1 refused
- implement attempt 3: `read_file` 4, `test` 2, `search_files` 2, 3 refused
- review attempt 1: `read_file` 4, `search_files` 5
- implement attempt 4: `search_files` 1, `build` 1, 1 refused
- review attempt 2: `read_file` 3, `test` 1

## Loops

- check back to implement, iteration 1
- review back to implement, iteration 1

## Escalations

- implement: Cannot be done as asked: MachineCommands is built only by Program.cs, from services passed through Program's constructor and Composition.cs. Neither file is in this step's write territory. Programs's constructor takes OwnerRoomFactory and SpendingLimitFactory but nothing that gives access to ProposalWaitsFactory. So MachineCommands cannot get ProposalWaits through its factory without adding a ProposalWaitsFactory parameter to Program and Composition.cs (Program.cs and Composition.cs: `ProposalWaitsFactory` after `SpendingLimitFactory`). Edits to both were refused as outside the territory. To proceed, add `src/Salon.Cli/Program.cs` and `src/Salon.Cli/Composition.cs` to the plan's territory. Or, if hiding the factory inside OwnerRoomFactory or SpendingLimitFactory is acceptable, say so. Also note that about 24 MachineCommands constructor calls in tests/Salon.Host.Tests would need a new argument, which is in territory.

## What the human did

- after implement escalated, had implement run again: You do not need Program.cs or Composition.cs. Build `ProposalWaits` inside `MachineCommands` from what it already holds. Every piece can be made by hand: - `TaskArchiveFactory(ISourceControl)` (`src/Salon.Engine/Factories.cs` ~line 10). - `LandedWork` has a parameterless constructor (`src/Salon.Engine/LandedWork.cs`). - `OutsideMet(TaskArchiveFactory, LandedWork)` (`src/Salon.Engine/OutsideMet.cs`). - `ProposalWaitsFactory(TaskArchiveFactory, ISourceControl, OutsideMet)` (`Factories.cs` ~line 108).  `MachineCommands` already holds `sourceControl`, `dataFolder` and `time`. It already makes `new DeskQuestions(source, sourceControl, time, dataFolder)` the same way.  Do this: 1. In `src/Salon.Engine/Factories.cs`, which is in your territory, add a small static method on `ProposalWaitsFactory`, such as `public static ProposalWaitsFactory Of(ISourceControl sourceControl)`. It builds those pieces. Callers outside dependency injection then share one wiring and do not copy it. Leave the injected constructor as it is. 2. In `src/Salon.Cli/MachineCommands.cs`, keep one `ProposalWaitsFactory` in a private field, made with `ProposalWaitsFactory.Of(sourceControl)`. In the Approve case, get the `ProposalWaits` for the Desk's repository. Pass `dataFolder`, the repository's key as the Desk's folder uses it (the same key `DeskOf`/`Key(nodeId)` gives), and `launcher.Root`. Check `DeskRoom.Folder(dataFolder, repository)` against the folder `desk.Directory` points at, so that both read the same Desk log. 3. Do not change `MachineCommands`' constructor, `Program.cs` or `Composition.cs`. 4. Tests in `tests/Salon.Cli.Tests/` build `MachineCommands` as they do now. Their simulated source control reaches `ProposalWaits` through the field.  Everything else in the brief stands unchanged: waiting approval, the existing path when all awaited work is done, the Desk's message, no board post, the docs, and the three tests.

## Friction

- refused: implement attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `edit_file` refused 5 times: "This path is outside where the step may write, or protected."
- repeated: implement attempt 1: `edit_file` refused or broken off 4 times for the same selection: "src/Salon.Cli/Program.cs"
- stopped: implement attempt 1: escalated: "Cannot be done as asked: MachineCommands is built only by Program.cs, from services passed through Program's constructor and Composition.cs. Neither file is in this step's write territory. Programs's constructor takes OwnerRoomFactory and SpendingLimitFactory but nothing that gives access to ProposalWaitsFactory. So MachineCommands cannot get ProposalWaits through its factory without adding a ProposalWaitsFactory parameter to Program and Composition.cs (Program.cs and Composition.cs: `ProposalWaitsFactory` after `SpendingLimitFactory`). Edits to both were refused as outside the territory. To proceed, add `src/Salon.Cli/Program.cs` and `src/Salon.Cli/Composition.cs` to the plan's territory. Or, if hiding the factory inside OwnerRoomFactory or SpendingLimitFactory is acceptable, say so. Also note that about 24 MachineCommands constructor calls in tests/Salon.Host.Tests would need a new argument, which is in territory."
- waited: implement attempt 1: the escalation stood 1 min until it was acted on
- refused: implement attempt 2: `read_file` refused once: "Give count from 1 to 16000."
- refused: implement attempt 3: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- went round: attempts reached by loops, send-backs and retries: `implement` 4; 24180 weighted tokens
- refused: implement attempt 4: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- follow-up: The merged-path test cannot show the task starting   `A_proposal_whose_awaited_task_has_merged_is_not_approved_as_waiting` (`tests/Salon.Host.Tests/ProposalApprovalTests.cs`) still checks only that no wait is recorded. It runs with the program "never-started", so no start can succeed. It could also assert that the launcher refused the start and that the proposal is open and unclaimed again. That would show the existing path ran, not only that the waiting branch was skipped. - follow-up: The failed-claim test never reaches Claim   `A_proposal_already_decided_is_refused_and_nothing_is_recorded` is refused by the `p.Open` lookup before `ProposalAnswers.Claim` runs. In this process `Claim` can fail only through a race with another process, because the per-Desk gate serialises approvals. That makes a direct test hard, so this is acceptable for now. - follow-up: Plan names tests/Salon.Cli.Tests, which does not exist   The tests are in `tests/Salon.Host.Tests/`, beside the existing `MachineCommands` approval tests, and that is the right place. The step line for SAL-PL-65g also names `tests/Salon.Cli.Tests/` and will meet the same mismatch. No test asserts that nothing is posted to the board on the waiting path. `PostApproved` needs a task id, which the waiting path never has."

## Files reported changed

- `docs/salon/concepts/SAL-CN-1-address.md`
- `docs/salon/concepts/SAL-CN-2-task.md`
- `docs/salon/manual/server.md`
- `src/Salon.Cli/MachineCommands.cs`
- `src/Salon.Engine/Factories.cs`
- `tests/Salon.Host.Tests/ProposalApprovalTests.cs`
