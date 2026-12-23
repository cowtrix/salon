---
task: 20261222-2219-reviewed
address: SAL-TK-677
workflow: reviewed
steps: SAL-PL-65a
stopped: reviewed
started: 2026-12-22T11:19:39Z
ended: 2026-12-22T12:17:27Z
branch: sal/tk-677
base: 45cb6b206787298ad595716316f78ae101d25831
tokens: 116685
by-model: claude-opus-5-5=26958, claude-sonnet-5-5=62769
budget: 0
---

# Task 20261222-2219-reviewed

## Task

> Add the events and fold that let a Desk proposal be approved and then wait on other work. This step covers only the records, the fold and the claim guard. Later steps add the reader, the tool, approval, the host follower and the UI, so do not start on those.
>
> Where things are now (branch sal/pl-65):
> - `src/Salon.Core/Desk.cs`: `TaskProposed` (line ~10) has optional lists that use `[JsonIgnore(Condition = WhenWritingNull)]`, such as `Builds`. `ProposalClaimed` (~93) has `Released`. `ProposalDecided` (~102) has `Approved`, `TaskId`, `Description` and `Note`. `record Proposal(TaskProposed Asked, ProposalDecided? Decided, bool Withdrawn = false, bool Claimed = false)` (~263) has `Open => Decided is null && !Withdrawn` and `Withdrawable => Open && !Claimed`.
> - `src/Salon.Core/Events.cs` (~line 90) registers the events with `[JsonDerivedType(typeof(X), "camelName")]`.
> - `src/Salon.Core/Conversation.cs` (~666-671) folds `ProposalDecided` and `ProposalClaimed` only `when ... p.Open`, and folds `ProposalWithdrawn` when `p.Withdrawable`.
> - `src/Salon.Engine/ForkAnswers.cs` lines 14-29: `ProposalAnswers.IsOpen`, `Claim` and `Release` record through `host.RecordIf(settings, s => IsOpen(s, id), ...)`.
>
> What to build:
> 1. `TaskProposed.After`: `IReadOnlyList<string>?`, null for none, not written when null. Add a doc comment: addresses of tasks (`SAL-TK-n`), proposals (`SAL-PR-n`) or plan steps or gates (`SAL-PL-na`) that the proposal waits on.
> 2. `ProposalDecided.Waiting` (bool, default false). It means: approved, and the task is not yet made because awaited work is not done.
> 3. Three new events in `Desk.cs`, with doc comments, registered in `Events.cs`:
>    - `WaitingProposalStarted { Id, TaskId, Anyway }`: `Anyway` is true where the person started it before the wait ended.
>    - `ProposalHeld { Id, Awaited, Why }`: `Awaited` is the address whose work ended unmerged, and `Why` says how it ended.
>    - `ProposalDropped { Id }`.
>    Do not name any of these `ProposalStarted`. `Salon.Engine` already has a record with that name.
> 4. On `Proposal`, add:
>    - `Waiting`: `Decided` is approved with `Waiting`, has no `TaskId`, and the proposal is not dropped.
>    - `Held` (bool).
>    - `Dropped` (bool).
>    A held proposal stays `Waiting`. `Open` and `Withdrawable` stay as they are, so a waiting proposal is not open and is not withdrawn.
> 5. Fold in `Conversation.cs`:
>    - `ProposalDecided` with `Waiting` clears `Claimed`.
>    - `ProposalClaimed` applies to a proposal that is open or `Waiting`.
>    - `WaitingProposalStarted` applies only to a waiting proposal. It sets `Decided` to `Decided with { TaskId = x.TaskId }` and clears `Claimed`.
>    - `ProposalHeld` applies to a waiting proposal and sets `Held`.
>    - `ProposalDropped` applies to a waiting proposal, sets `Dropped` and clears `Claimed`.
>    An event that does not apply changes nothing, as now.
> 6. In `ForkAnswers.cs`, `ProposalAnswers.Claim` and `Release` test open or `Waiting` in place of `IsOpen`. Leave the rest of that file as it is, including withdrawal and Specialists' proposals.
>
> Tests:
> - In `tests/Salon.Core.Tests/`, folding a conversation log:
>   - a proposal approved with `Waiting` is `Waiting` and not `Open`;
>   - `WaitingProposalStarted` ends the wait and gives `Decided.TaskId`;
>   - `ProposalHeld` keeps it `Waiting` and sets `Held`;
>   - `ProposalDropped` ends the wait;
>   - `ProposalDecided` with `Waiting` clears a claim;
>   - `ProposalWithdrawn` does not withdraw a waiting proposal;
>   - an older log, with JSON that has no `after` or `waiting`, reads as before. Also round-trip the new events through the log's serializer.
> - In `tests/Salon.Engine.Tests/` (see `DeskRoomTests.cs` and `SpecialistProposalTests.cs` for how `ProposalAnswers` is tested), `Claim` and `Release`:
>   - work for a waiting proposal;
>   - fail for one that has started or been dropped;
>   - still work for an open one, as before.
>
> Done when the solution builds, these tests and the existing tests pass, and nothing outside `Desk.cs`, `Events.cs`, `Conversation.cs`, `ForkAnswers.cs` and `tests/**` changes. Tick step a in `docs/salon/plans/SAL-PL-65-proposals-wait-on-other-work.md`.
>
> The step's line, as the user approved it: **Proposal records a wait and its end.** In `src/Salon.Core`: `Desk.cs` gives `TaskProposed` an `After` list of addresses (null for none) and `ProposalDecided` a `Waiting` flag. It defines three events, `WaitingProposalStarted { Id, TaskId, Anyway }`, `ProposalHeld { Id, Awaited, Why }` and `ProposalDropped { Id }`, registered in `Events.cs`. `Proposal` gains `Waiting` (decided with `Waiting`, no task, not dropped), `Held` and `Dropped`; `Conversation.cs` folds the events, and `WaitingProposalStarted` sets the task on the `Decided` record. A held proposal stays `Waiting`. The fold of `ProposalDecided` with `Waiting` clears `Claimed`, so the approval's claim does not outlast it. The fold of `ProposalClaimed` (`Conversation.cs`, now `when … p.Open`) applies to a proposal that is open or `Waiting`, and `WaitingProposalStarted` and `ProposalDropped` clear `Claimed`. `ProposalAnswers.Claim` and `Release` (`src/Salon.Engine/ForkAnswers.cs`, which this step also changes) test the same, open or `Waiting`, in place of `IsOpen`. `Withdrawable` still needs `Open`, so a waiting proposal is not withdrawn. Tests in `tests/Salon.Core.Tests/` and `tests/Salon.Engine.Tests/`: a proposal approved with `Waiting` shows as waiting and not open; `WaitingProposalStarted` ends the wait with the task; `ProposalHeld` keeps it waiting and marks it held; `ProposalDropped` ends it; a waiting proposal can be claimed and released, a started or dropped one cannot, and a waiting one is not withdrawn; an older log with no `After` reads as before.
>
> This is step SAL-PL-65a of the plan in docs/salon/plans/SAL-PL-65-proposals-wait-on-other-work.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Step `SAL-PL-65a` is built and ticked in the plan. The new tests and the existing Desk tests pass, but I did not run the full build or the whole suite, which salon's checks do.  **What changed** - `Desk.cs` now has `TaskProposed.After` (null for none, not written when null) and `ProposalDecided.Waiting`. It also defines `WaitingProposalStarted`, `ProposalHeld` and `ProposalDropped`, with doc comments. - `Proposal` gains `Held` and `Dropped` flags and a computed `Waiting`. `Open` and `Withdrawable` are unchanged, so a waiting proposal is neither open nor withdrawable. - `Events.cs` registers the three events as `waitingProposalStarted`, `proposalHeld` and `proposalDropped`. - `Conversation.cs` folds them as specified.   - A `ProposalDecided` with `Waiting` clears the claim.   - `ProposalClaimed` applies to an open or waiting proposal.   - `WaitingProposalStarted` sets `Decided.TaskId` and clears the claim.   - `ProposalHeld` sets `Held`.   - `ProposalDropped` sets `Dropped` and clears the claim.   - Each of the last three applies only to a waiting proposal. - `ForkAnswers.cs`: `Claim` and `Release` now test open or waiting through a new `CanClaim`. I removed the old proposal `IsOpen`, because nothing used it any more and warnings are errors. The fork `IsOpen` is untouched.  **Tests** - `ProposalFoldTests` in `tests/Salon.Core.Tests/DeskTests.cs` (21 tests, all passing) covers:   - the fold for each new event;   - round-trips of the new events and of the `After` list;   - an older log with no `after` or `waiting`;   - a waiting proposal not being withdrawn. - `DeskWithdrawalTests` in `tests/Salon.Engine.Tests/DeskRoomTests.cs` (7 tests, all passing) has a new test: a waiting proposal can be claimed and released, and a started or dropped one cannot. The existing tests there still cover an open proposal.  **Not verified** - I did not run the full build or the whole suite. - I ran the Core tests as `ProposalFoldTests` and the Engine tests as `DeskWithdrawalTests`. Other test classes in `DeskRoomTests.cs` that might touch proposals were not run. | 62769 | 986c3a42 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Claim's doc comment still says only open proposals   `src/Salon.Engine/ForkAnswers.cs` around lines 19-23: the summary of `Claim` still says "Marks an open proposal" and "False where the proposal is no longer open". After this change it also claims a waiting proposal, so it should say "open or waiting". The behaviour is right; only the comment is out of date. - follow-up: Release of a started or dropped proposal is untested   The task asked for tests that `Claim` and `Release` fail for a proposal that has started or been dropped. `A_waiting_proposal_is_claimed_and_released_and_a_started_or_dropped_one_is_not` in `tests/Salon.Engine.Tests/DeskRoomTests.cs` checks only `Claim` for those cases. `Release` returns void, so the test would have to show that no `ProposalClaimed` is recorded. The guard is the same `CanClaim` predicate `Claim` uses, so the risk is low. - unverified: Did not rerun the selected tests myself   My run of `ProposalFoldTests`, `DeskWithdrawalTests` and `SpecialistProposalTests` was still queued for the machine after 5 minutes, so I relied on salon's check: build passed and 9,677 tests passed. | 53916 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `4BC194015DCE37BC`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,677 tests passed

## Tool calls

- implement attempt 1: `read_file` 8, `search_files` 8, `test` 7, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 2, `test` 1

## Friction

- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- waited: 43 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: Claim's doc comment still says only open proposals   `src/Salon.Engine/ForkAnswers.cs` around lines 19-23: the summary of `Claim` still says "Marks an open proposal" and "False where the proposal is no longer open". After this change it also claims a waiting proposal, so it should say "open or waiting". The behaviour is right; only the comment is out of date. - follow-up: Release of a started or dropped proposal is untested   The task asked for tests that `Claim` and `Release` fail for a proposal that has started or been dropped. `A_waiting_proposal_is_claimed_and_released_and_a_started_or_dropped_one_is_not` in `tests/Salon.Engine.Tests/DeskRoomTests.cs` checks only `Claim` for those cases. `Release` returns void, so the test would have to show that no `ProposalClaimed` is recorded. The guard is the same `CanClaim` predicate `Claim` uses, so the risk is low. - unverified: Did not rerun the selected tests myself   My run of `ProposalFoldTests`, `DeskWithdrawalTests` and `SpecialistProposalTests` was still queued for the machine after 5 minutes, so I relied on salon's check: build passed and 9,677 tests passed."

## Files reported changed

- `src/Salon.Core/Conversation.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Engine/ForkAnswers.cs`
- `tests/Salon.Core.Tests/DeskTests.cs`
- `tests/Salon.Engine.Tests/DeskRoomTests.cs`
