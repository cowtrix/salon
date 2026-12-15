---
plan: SAL-PL-36
outcome: finished
approved: 2026-12-15T10:09:10Z
ended: 2026-12-15T11:09:30Z
branch: sal/pl-36
into: main
base: 9dca01baa0b7e412e9ebd659643e0d373d16cd3f
tokens: 750194
budget: 4026398
---

# Plan SAL-PL-36

Finished: its last gate, f, landed in main.

## Steps

- **a** **`PR` kind constant and id comment.** In `src/Salon.Core/Addresses.cs`, define `Addresses.Proposal = "PR"` beside `Task` and `Plan`, with a one-line summary saying it is the kind of a Desk's proposal. In `src/Salon.Core/Desk.cs`, change the summary of `TaskProposed.Id` to say that it is the proposal's `PR` address, and that an older log holds `TK` ids and `P1`-style ids, which are no `PR` address and are read as they are. Define the kind only; `Addresses.Parse` is unchanged. No test is added: `AddressTests.cs` already holds that any kind reads with or without leading zeroes, and step `b` holds the constant through what uses it.
  Size: small. SAL-TK-441 (41,690 weighted tokens): merged.
- **b** **`propose_task` mints a `PR` address.** In `src/Salon.Engine/DeskRoom.cs`, change `MintTaskAddress` to mint `Addresses.Proposal` through `catalogue.Mint`, with `inUse` the highest number among the Desk's proposals whose id parses as a `PR` address of the repository's prefix, and no longer read the archive's `TK` high-water. Rename the method for the proposal. Record that address as `TaskProposed.Id` and name it in the reply. Where `src/Salon.Core/Texts/desk.md` calls the proposal's number a task's, correct it; otherwise leave the text alone, and the language rules of `TextRulesTests` still pass. Three tests in `tests/Salon.Engine.Tests/DeskRoomTests.cs` assert `TK` ids and become `PR` tests: `A_proposal_is_put_in_the_conversation_under_the_next_task_address_and_starts_nothing` (about line 224; its numbers 1, 2 and 3 are rewritten, not added to), `A_proposal_recorded_with_a_P_id_stays_and_the_next_one_is_given_an_address` (about line 251) and `A_proposals_address_is_not_given_again_where_the_catalogue_is_lost` (about line 262; the floor is the highest `PR` in the log). Rename them for the proposal. `tests/Salon.Host.Tests/DeskCommandTests.cs` asserts `proposed TST-TK-1` and the reply text (about lines 156, 157 and 175); this step changes those to the `PR` address. One new test holds the fault: a task started by `Driver` after proposals were made and one was turned down gets the next `TK` after the last task, so no `TK` number is spent by a proposal (task numbers with a gap for each proposal). The tests use the simulated repository and the catalogue's fake file, not real git.
  Size: unmarked. SAL-TK-442 (106,146 weighted tokens): merged.
- **c** **Approval tests for `PR` and old ids.** This step changes no source. `src/Salon.Cli/MachineCommands.cs` (`AnswerAsync`, which interpolates `asked.Id` and records `ProposalDecided { Id = asked.Id, TaskId = started.TaskId }`) and `src/Salon.Cli/Program.cs` (line 1019, which prints `proposal.Asked.Id`) already carry whatever id the proposal has, so once step `b` gives a `PR` id they word it as a `PR` address with no change. The step adds tests in `tests/Salon.Host.Tests/DeskTests.cs`, beside `Approving_an_open_proposal_starts_the_task_...` and `Turning_a_proposal_down_...`, which already approve proposals with `P1` and `P2` ids. They hold what is not held: approving a `SAL-PR-n` proposal records that address and the task started, whose reference is a `TK` address; and a log holding an open proposal with an old `TK` id, approved, starts a task under a new `TK` number, not the proposal's, with the old id kept in `ProposalDecided.Id`. If a test finds that a source file does show a proposal's id as a task's, the step corrects that file and says which.
  Size: small. SAL-TK-443 (192,915 weighted tokens): merged.
- **d** **Proposal card shows its `PR` address.** In `src/Salon.UI/IWorldFeed.cs`, add a last optional parameter `string? Address = null` to `ProposalWidget`, summarised as the proposal's `SAL-PR-n` address, so that no existing construction breaks. In `src/Salon.Host/DeskFeed.cs`, `Widget(Proposal)` passes `proposal.Asked.Id` as `Address` only where `Addresses.Parse` reads it as a `PR` address, and null for an old `TK` or `P1`-style id, which the card does not show as an address. In `src/Salon.UI/World/Widgets/ProposalView.razor`, the card shows the address as a short label beside the name, in every state, with no explanatory sentence; the words follow `docs/salon/styles/language.md` and the page rules of `AGENTS.md`. Tests: in `tests/Salon.Host.Tests/DeskTests.cs`, the widget of a `SAL-PR-n` proposal carries that address and the widget of a `P1` proposal carries none; in `tests/Salon.UI.Tests/ProposalViewTests.cs`, the card shows the address where it has one and nothing where it has none. Build, then `look` at a scene with an open and an approved proposal and say in the account what the card shows; if no scene's proposals carry a `PR` address, add the address to the proposals of a scene in `src/Salon.Mock/Scenes.cs`. Updates `docs/salon/manual/page.md` where it describes the proposal card. Territory for this step also covers `src/Salon.UI/**` and `src/Salon.Mock/**`.
  Size: unmarked. SAL-TK-444 (234,496 weighted tokens): merged.
- **e** **Docs: kinds table, concepts and manual.** Update `docs/salon/design.md` section 15: add a row `Proposal | PR | A Desk's preview of a task, put to the person` to the kinds table; in the Catalogue text, replace "in the answer to a Desk's proposal" with the task's start, since the proposal's address is now given when it is proposed and a task's only when it starts; and say that a proposal's `PR` number is given by the same allocator and never twice; delete the sentence "The list of kinds is fixed by salon, and a project may add to it in `salon.json`" in favour of one saying that salon fixes the list of kinds (choice 140 of SAL-TK-438). Update `docs/salon/concepts/SAL-CN-1-address.md`: the rules say a proposal has a `PR` address, given when the Desk proposes it, and a task's `TK` address is given when the task starts and is its only one; its section "Addresses of concepts" says `TK` is given in `Driver.cs` and `PR` in `DeskRoom.cs`. Update `docs/salon/concepts/SAL-CN-2-task.md`: say that a task is not a proposal, that the proposal that it came from has a `PR` address which the Desk's log records beside the task's, and that a task is given no number before it starts. Update `docs/salon/manual/server.md` where it speaks of approving a proposal, to say what the approval records. Say in each place that a proposal cannot be named in `after` and that chaining is not built (choice 28 of SAL-TK-438). Add one line under step `f1a` of `docs/salon/plans/done/SAL-PL-5-ideation-and-suggestions.md` that `SAL-PL-36` supersedes it. Change no code.
  Size: unmarked. SAL-TK-449 (148,428 weighted tokens): merged.
- **f** **`PR` addresses for proposals land.** The Desk's proposals are given `SAL-PR-n` addresses by the allocator, a task is given its `TK` number only when it starts, and the docs say so.
  Landed 2026-12-15T11:09:30Z.

## Landings

- 2026-12-15T11:09:26Z gate f: approved by cowtrix.
- 2026-12-15T11:09:30Z gate f: landed.

## Escalations

Nothing went above the plan's owner.

## Budget

750,194 of 4,026,398 weighted tokens used: 723,675 by its tasks, 26,519 by its owner's turns.
- Approved with 4,026,398 weighted tokens by cowtrix.

## Friction

By task, as each task's log shows it:

- SAL-TK-441: review finding 1.
- SAL-TK-442: review finding 1.
- SAL-TK-443: nothing new 1, review finding 1.
- SAL-TK-444: nothing new 1, review finding 1.
- SAL-TK-449: nothing new 1, review finding 1.
