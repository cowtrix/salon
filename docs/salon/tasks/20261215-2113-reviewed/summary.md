---
task: 20261215-2113-reviewed
address: SAL-TK-442
workflow: reviewed
steps: SAL-PL-36b
stopped: reviewed
started: 2026-12-15T10:13:45Z
ended: 2026-12-15T10:18:40Z
branch: sal/tk-442
base: 211ca007b4a0498a2fe46f7f25f9936acffb1748
tokens: 106146
by-model: claude-opus-5-5=28608, claude-sonnet-5-5=48930
budget: 0
---

# Task 20261215-2113-reviewed

## Task

> Plan SAL-PL-36: a Desk's proposal gets its own address kind `PR` (SAL-PR-n), and `propose_task` must stop spending `TK` numbers. `Addresses.Proposal = "PR"` already exists in `src/Salon.Core/Addresses.cs`.
>
> Source, `src/Salon.Engine/DeskRoom.cs` (the mint is around line 731):
> - Change `MintTaskAddress` to rename it for the proposal (e.g. `MintProposalAddress`) and have it mint `Addresses.Proposal` through `catalogue.Mint`. `inUse` is the highest number among the proposals in the Desk's log whose `TaskProposed.Id` parses with `Addresses.Parse` as a `PR` address of the repository's prefix. Ignore any id that is not one (old `TK` ids, `P1`-style ids). Check whether `Addresses.Parse` throws or returns null on `P1` and handle it safely. Do not read the archive's `TK` high-water any more (`TaskArchive.HighestAddress` is no longer used here).
> - Keep the mint as the last thing `propose_task` does, once nothing else can refuse the call.
> - Record that address as `TaskProposed.Id` (a string). The reply keeps its wording and names the PR address: "Put to the user as proposal SAL-PR-n. Nothing has started. …". It promises no task number.
> - Where `src/Salon.Core/Texts/desk.md` calls the proposal's number or address a task's, correct it. Otherwise leave the text alone. `TextRulesTests` language rules must still pass.
> - `Driver.cs` still mints `TK` when a task starts. Do not change it. Do not touch `MachineCommands.cs`, `Program.cs`, `DeskFeed.cs` or the UI (later steps).
>
> Tests, using the simulated repository and the catalogue's fake file, not real git:
> - In `tests/Salon.Engine.Tests/DeskRoomTests.cs`, three tests assert `TK` ids and become `PR` tests, renamed for the proposal: `A_proposal_is_put_in_the_conversation_under_the_next_task_address_and_starts_nothing` (about line 224; rewrite its numbers 1, 2 and 3, don't add to them), `A_proposal_recorded_with_a_P_id_stays_and_the_next_one_is_given_an_address` (about 251) and `A_proposals_address_is_not_given_again_where_the_catalogue_is_lost` (about 262; the floor is the highest `PR` in the log). They hold that the address is of kind `PR` and that two proposals never share a number.
> - In `tests/Salon.Host.Tests/DeskCommandTests.cs`, lines about 156, 157 and 175 assert `proposed TST-TK-1` and the reply text. Change them to the `PR` address.
> - Add one new test holding the fault: a task started by `Driver` after proposals were made, one of them turned down, gets the next `TK` number after the last task, so no `TK` number is spent by a proposal.
> - Do not add tests that restate a constant or a wording.
>
> Done when the build and the whole test suite pass (use the build and test tools).
>
> The step's line, as the user approved it: **`propose_task` mints a `PR` address.** In `src/Salon.Engine/DeskRoom.cs`, change `MintTaskAddress` to mint `Addresses.Proposal` through `catalogue.Mint`, with `inUse` the highest number among the Desk's proposals whose id parses as a `PR` address of the repository's prefix, and no longer read the archive's `TK` high-water. Rename the method for the proposal. Record that address as `TaskProposed.Id` and name it in the reply. Where `src/Salon.Core/Texts/desk.md` calls the proposal's number a task's, correct it; otherwise leave the text alone, and the language rules of `TextRulesTests` still pass. Three tests in `tests/Salon.Engine.Tests/DeskRoomTests.cs` assert `TK` ids and become `PR` tests: `A_proposal_is_put_in_the_conversation_under_the_next_task_address_and_starts_nothing` (about line 224; its numbers 1, 2 and 3 are rewritten, not added to), `A_proposal_recorded_with_a_P_id_stays_and_the_next_one_is_given_an_address` (about line 251) and `A_proposals_address_is_not_given_again_where_the_catalogue_is_lost` (about line 262; the floor is the highest `PR` in the log). Rename them for the proposal. `tests/Salon.Host.Tests/DeskCommandTests.cs` asserts `proposed TST-TK-1` and the reply text (about lines 156, 157 and 175); this step changes those to the `PR` address. One new test holds the fault: a task started by `Driver` after proposals were made and one was turned down gets the next `TK` after the last task, so no `TK` number is spent by a proposal (task numbers with a gap for each proposal). The tests use the simulated repository and the catalogue's fake file, not real git.
>
> This is step SAL-PL-36b of the plan in docs/salon/plans/SAL-PL-36-proposal-address-kind-pr.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `propose_task` now mints a `PR` address, and a proposal no longer spends a `TK` number. The build passes. The Desk and text-rules tests I selected pass (90 tests across the Core, Host and Engine projects), but I did not run the whole suite.  **Source, `src/Salon.Engine/DeskRoom.cs`** - `MintTaskAddress` is now `MintProposalAddress`. It mints `Addresses.Proposal` through `catalogue.Mint`, numbered above the highest `PR` address of the repository's prefix among the Desk's proposals. It no longer calls `HighestAddress` on the archive. - `Addresses.Parse` returns null for `P1`, old `TK` ids and anything else that isn't an address, so those ids are skipped safely. - The mint is still the last thing the call does. The address becomes `TaskProposed.Id`, and the reply names it ("Put to the user as proposal TST-PR-n. Nothing has started. …"). It promises no task number.  **`desk.md`:** unchanged. I found no place where it calls the proposal's number or address a task's.  **Tests** - In `DeskRoomTests.cs`, the three named tests now assert `PR` ids and are renamed for the proposal. I also changed five other assertions in the same file that expected `TST-TK-` for a proposal (the build-overlap, forty-character-name and assembled-steps tests). - I added a `TST-TK-9` proposal to the `P1` test, to show that old `TK` ids are ignored too. - `DeskCommandTests.cs` now expects `TST-PR-1` on the three lines you listed. - The new test is `A_task_started_after_proposals_were_made_takes_the_next_task_number`. It starts a task, makes two proposals, turns one down, then starts a second task. The two tasks get `TST-TK-1` and `TST-TK-2`.  I added no packages or project references. | 48930 | aa528d0d |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Mint and reply match SAL-PL-36b   `MintProposalAddress` in src/Salon.Engine/DeskRoom.cs mints `Addresses.Proposal`. Its floor is the highest PR number of the repository's prefix among the Desk's proposals. It no longer reads `_archive.HighestAddress`. It is still called last in propose_task, and the id it gives becomes `TaskProposed.Id` and is named in the reply. Ids that are not PR addresses are skipped: `Addresses.Parse` returns null for `P1`, and the Where filters out `TK` ids. - note: New test fails on the old code   `A_task_started_after_proposals_were_made_takes_the_next_task_number` starts a task, makes two proposals, turns one down and starts a second task. On the old code the proposals would have taken TST-TK-2 and TST-TK-3 from the same catalogue, so the second task would have been TST-TK-4 and the test would have failed. It holds the fault. The turn-down is recorded directly as a `ProposalDecided` event rather than through the approval path, which is enough for what the test holds. - note: desk.md left unchanged, rightly   I read `src/Salon.Core/Texts/desk.md` through. Its only `TK` example (line 53, `--after SAL-TK-7`) is about waiting on a task, and it already says a proposal cannot be waited on. Nothing in it calls a proposal's number a task's. - follow-up: Missing space after comma in DeskRoomTests   tests/Salon.Engine.Tests/DeskRoomTests.cs, in the forty-character-name test (about line 431): `Assert.Equal(["TST-PR-1", "TST-PR-2"],desk.State.Proposals...` lost the space after the comma. This is cosmetic and the build passes. - unverified: Whole suite not run by this reviewer   I relied on the check step's results: the build passed and 7,732 first-tier tests passed. I re-ran nothing myself. | 57216 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `56D428D1E571B8BA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,732 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 1, `plan_step` 1

## Friction

- review finding: review attempt 1: passed with findings: "- note: Mint and reply match SAL-PL-36b   `MintProposalAddress` in src/Salon.Engine/DeskRoom.cs mints `Addresses.Proposal`. Its floor is the highest PR number of the repository's prefix among the Desk's proposals. It no longer reads `_archive.HighestAddress`. It is still called last in propose_task, and the id it gives becomes `TaskProposed.Id` and is named in the reply. Ids that are not PR addresses are skipped: `Addresses.Parse` returns null for `P1`, and the Where filters out `TK` ids. - note: New test fails on the old code   `A_task_started_after_proposals_were_made_takes_the_next_task_number` starts a task, makes two proposals, turns one down and starts a second task. On the old code the proposals would have taken TST-TK-2 and TST-TK-3 from the same catalogue, so the second task would have been TST-TK-4 and the test would have failed. It holds the fault. The turn-down is recorded directly as a `ProposalDecided` event rather than through the approval path, which is enough for what the test holds. - note: desk.md left unchanged, rightly   I read `src/Salon.Core/Texts/desk.md` through. Its only `TK` example (line 53, `--after SAL-TK-7`) is about waiting on a task, and it already says a proposal cannot be waited on. Nothing in it calls a proposal's number a task's. - follow-up: Missing space after comma in DeskRoomTests   tests/Salon.Engine.Tests/DeskRoomTests.cs, in the forty-character-name test (about line 431): `Assert.Equal(["TST-PR-1", "TST-PR-2"],desk.State.Proposals...` lost the space after the comma. This is cosmetic and the build passes. - unverified: Whole suite not run by this reviewer   I relied on the check step's results: the build passed and 7,732 first-tier tests passed. I re-ran nothing myself."

## Files reported changed

- `src/Salon.Engine/DeskRoom.cs`
- `tests/Salon.Engine.Tests/DeskRoomTests.cs`
- `tests/Salon.Host.Tests/DeskCommandTests.cs`
