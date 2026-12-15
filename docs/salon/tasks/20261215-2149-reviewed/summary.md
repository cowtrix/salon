---
task: 20261215-2149-reviewed
address: SAL-TK-449
workflow: reviewed
steps: SAL-PL-36e
stopped: reviewed
started: 2026-12-15T10:49:26Z
ended: 2026-12-15T10:57:24Z
branch: sal/tk-449
base: 4ade677a31da6217bcc6029a624787fdc92b243b
tokens: 148428
by-model: claude-opus-5-5=53028, claude-sonnet-5-5=42372
budget: 0
---

# Task 20261215-2149-reviewed

## Task

> Plan SAL-PL-36: a Desk's proposal now has its own address kind `PR` (SAL-PR-n), given by `propose_task` in `src/Salon.Engine/DeskRoom.cs` through the Catalogue's allocator. A task's `TK` number is given only when the task starts, in `src/Salon.Engine/Driver.cs`, and is its only number. The Desk's log records the proposal's `PR` address (`ProposalDecided.Id`) beside the task started (`TaskId`). The code is built and merged. This step changes docs only; change no code.
>
> Edit:
> 1. `docs/salon/design.md`, section 15. Add a row `Proposal | PR | A Desk's preview of a task, put to the person` to the kinds table, in the table's own style. In the Catalogue text (near line 2701), replace "in the answer to a Desk's proposal" with the task's start. Say that a proposal's `PR` number is given by the same allocator and never twice. Replace the sentence "The list of kinds is fixed by salon, and a project may add to it in `salon.json`" (near line 2727) with one saying that salon fixes the list of kinds. No project setting adds kinds.
> 2. `docs/salon/concepts/SAL-CN-1-address.md`. The rules say a proposal has a `PR` address, given when the Desk proposes it, and a task's `TK` address is given when the task starts and is its only one. The section "Addresses of concepts" says `TK` is given in `Driver.cs` and `PR` in `DeskRoom.cs`.
> 3. `docs/salon/concepts/SAL-CN-2-task.md`. A task is not a proposal. The proposal it came from has a `PR` address, which the Desk's log records beside the task's. A task is given no number before it starts.
> 4. `docs/salon/manual/server.md`, where it speaks of approving a proposal: say what the approval records, the proposal's `PR` address and the task started.
> 5. In each of these places say that a proposal cannot be named in `after` and that chaining is not built. The Desk proposes a dependent task once the first is approved.
> 6. `docs/salon/plans/done/SAL-PL-5-ideation-and-suggestions.md`: add one line under step `f1a` saying that `SAL-PL-36` supersedes what it built, since a proposal is given a `PR` address and not a `TK` one. Change nothing else of that plan.
>
> Follow `docs/salon/styles/language.md`. The gate reads `docs/salon/design.md`, "Committed as the address is given." and `docs/salon/concepts/SAL-CN-1-address.md`, "Rules". Keep those headings, and make sure they say what the plan needs. Done when the docs say the above and any build or doc check the project has passes.
>
> The step's line, as the user approved it: **Docs: kinds table, concepts and manual.** Update `docs/salon/design.md` section 15: add a row `Proposal | PR | A Desk's preview of a task, put to the person` to the kinds table; in the Catalogue text, replace "in the answer to a Desk's proposal" with the task's start, since the proposal's address is now given when it is proposed and a task's only when it starts; and say that a proposal's `PR` number is given by the same allocator and never twice; delete the sentence "The list of kinds is fixed by salon, and a project may add to it in `salon.json`" in favour of one saying that salon fixes the list of kinds (choice 140 of SAL-TK-438). Update `docs/salon/concepts/SAL-CN-1-address.md`: the rules say a proposal has a `PR` address, given when the Desk proposes it, and a task's `TK` address is given when the task starts and is its only one; its section "Addresses of concepts" says `TK` is given in `Driver.cs` and `PR` in `DeskRoom.cs`. Update `docs/salon/concepts/SAL-CN-2-task.md`: say that a task is not a proposal, that the proposal that it came from has a `PR` address which the Desk's log records beside the task's, and that a task is given no number before it starts. Update `docs/salon/manual/server.md` where it speaks of approving a proposal, to say what the approval records. Say in each place that a proposal cannot be named in `after` and that chaining is not built (choice 28 of SAL-TK-438). Add one line under step `f1a` of `docs/salon/plans/done/SAL-PL-5-ideation-and-suggestions.md` that `SAL-PL-36` supersedes it. Change no code.
>
> This is step SAL-PL-36e of the plan in docs/salon/plans/SAL-PL-36-proposal-address-kind-pr.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Docs for the `PR` address kind are written, and I changed no code. I did not run the build or tests. I ran no doc check either, and I don't know of one in the project.  - **`docs/salon/design.md` section 15:**   - I added the `Proposal \| PR \| A Desk's preview of a task, put to the person` row.   - In the Catalogue text, "in the answer to a Desk's proposal" now reads as the task's start.   - The Catalogue text now says the same allocator gives a proposal's `PR` number when it is proposed, and never twice.   - The "fixed by salon, project may add" sentence is replaced with "Salon fixes the list of kinds. No project setting adds kinds."   - I kept the heading "Committed as the address is given." - **`SAL-CN-1-address.md`:**   - The "Rules" section now says a proposal has a `PR` address given when the Desk proposes it. It also says a task's `TK` address is given when it starts and is its only one.   - "Addresses of concepts" now puts `TK` in `Driver.cs` and `PR` in `DeskRoom.cs`.   - The kinds line there also said a project may add kinds in `salon.json`. I changed it to match design.md, which you didn't list. - **`SAL-CN-2-task.md`:** it now says a task is not a proposal, and the Desk's log records the proposal's `PR` address beside the task's. It also says a task has no number before it starts. - **`manual/server.md`:** a new "Approving a proposal" bullet says the Desk's log records the `PR` address (`ProposalDecided.Id`) beside the task started (`TaskId`). - **`SAL-PL-5` step `f1a`:** I added one line saying `SAL-PL-36` supersedes it, since a proposal gets a `PR` address, not a `TK` one. Nothing else in that plan changed.  Each of the four places except the SAL-PL-5 note also says a proposal cannot be named in `after`, that chaining is not built, and that the Desk proposes a dependent task once the first is approved.  I ticked `SAL-PL-36e` and called `describe_change` and `send_report` with verdict `done`. | 26530 | e24fcfaa |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: design.md drops a place an uncommitted address is reported   docs/salon/design.md lines 2704-2705 now say an uncommitted catalogue is reported only "with the task's start, and by `plan address`". This is no longer true. `propose_task` still mints an address, now a `PR` one, and its answer still reports the catalogue left uncommitted: `src/Salon.Engine/DeskRoom.cs:727` appends `uncommitted` to "Put to the user as proposal {id}…", and `MintProposalAddress` returns `catalogue.LeftUncommitted` at line 744. The brief said to replace the phrase with the task's start because it assumed the proposal no longer mints. It still does, so the answer to a Desk's proposal is still one of the places. Keep it in the list, worded for the proposal's `PR` address. For example: "with the task's start, in the answer to a Desk's proposal, and by `plan address`". The new sentences after it already say the proposal's `PR` number comes from the same allocator. While there, reflow the short line 2705 ("start, and by `plan address`. The next address that can") to the paragraph's width. - note: Other required edits are present and match the code   design.md now has the kinds row `Proposal \| PR \| …` and "Salon fixes the list of kinds. No project setting adds kinds.". The PR allocator sentence and the after/chaining sentence are in place, and the heading "Committed as the address is given." is kept. SAL-CN-1's Rules and "Addresses of concepts" (TK in Driver.cs, PR in DeskRoom.cs) are updated, and its kinds line was also corrected, which was right to do. The SAL-CN-2 paragraph, the server.md "Approving a proposal" bullet (ProposalDecided.Id beside TaskId) and the one SAL-PL-5 f1a line are all present. SAL-CN-1 line 75 now runs past the file's line width, a cosmetic point. Build and tests passed. A docs-only change needs no new test. | 59934 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The docs for the `PR` address kind are written. This attempt fixed the one point the review sent back. I changed no code and did not run the build or tests, and I know of no doc check in the project. The review said the build and tests passed on the earlier attempt.  **This attempt** - **`design.md` (the review's fix):** the line on where an uncommitted catalogue is reported now reads "with the task's start, in the answer to a Desk's proposal, and by `plan address`". `propose_task` still mints an address, now a `PR` one, and its answer still reports an uncommitted catalogue (`src/Salon.Engine/DeskRoom.cs:727`). I also reflowed the short line that followed.  **Everything else, unchanged from attempt 1** - **`design.md` section 15:**   - The kinds table has the `Proposal \| PR \| A Desk's preview of a task, put to the person` row.   - The Catalogue text says the same allocator gives a proposal's `PR` number when it is proposed, and never twice.   - The task's `TK` number is given only when it starts.   - "Salon fixes the list of kinds. No project setting adds kinds." replaces the old sentence.   - The heading "Committed as the address is given." is kept. - **`SAL-CN-1-address.md`:**   - "Rules" says a proposal has a `PR` address, given when the Desk proposes it. It also says a task's `TK` address is given when it starts and is its only one.   - "Addresses of concepts" puts `TK` in `Driver.cs` and `PR` in `DeskRoom.cs`.   - I also corrected its kinds line to match `design.md` on project-added kinds, which you didn't list. One line there runs past the file's usual width, a cosmetic point. - **`SAL-CN-2-task.md`:** it says a task is not a proposal. It also says the Desk's log records the proposal's `PR` address beside the task's, and that a task has no number before it starts. - **`manual/server.md`:** a new "Approving a proposal" bullet says the approval records the `PR` address (`ProposalDecided.Id`) beside the task started (`TaskId`). - **`after` and chaining:** each of those four places says a proposal cannot be named in `after`, that chaining is not built, and that the Desk proposes a dependent task once the first is approved. - **`SAL-PL-5` step `f1a`:** one line says `SAL-PL-36` supersedes it, since a proposal gets a `PR` address, not a `TK` one. Nothing else in that plan changed. - **Plan step:** I ticked `SAL-PL-36e` with `plan_step` on the first attempt. | 15842 | 1be6c4e1 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - note: Last review's design.md finding is mended   docs/salon/design.md line 2705 again reads "with the task's start, in the answer to a Desk's proposal, and by `plan address`", and the short line is reflowed. That matches `propose_task`, which still reports a catalogue left uncommitted. Over the whole task, that sentence ends up the same as before, which is correct now that the proposal still mints. - note: All six edits of SAL-PL-36e are present   I read the whole change.   - design.md §15 has the `Proposal \| PR \| …` row, the sentence that the same allocator gives the `PR` number and never twice, the sentence that the `TK` number comes only at start, the `after`/chaining sentence, and "Salon fixes the list of kinds. No project setting adds kinds." The heading "Committed as the address is given." is kept.   - SAL-CN-1 has both rules, gives `TK` in Driver.cs and `PR` in DeskRoom.cs, and its kinds line is made consistent.   - SAL-CN-2 has the new paragraph.   - server.md has an "Approving a proposal" bullet naming `ProposalDecided.Id` beside `TaskId`.   - SAL-PL-5 f1a has one added line.   - The plan tick for SAL-PL-36e covers the whole step.   No code changed. Build and tests passed. A docs-only change needs no test. - note: Two lines run past the usual width   docs/salon/concepts/SAL-CN-1-address.md line 75 and docs/salon/manual/server.md line 29 are a little longer than the lines around them. This is cosmetic and not worth another attempt. | 46122 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `56D428D1E571B8BA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,736 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,736 tests passed

## Tool calls

- implement attempt 1: `plan_step` 1

## Loops

- review back to implement, iteration 1

## Friction

- nothing new: implement attempt 2: changed no file that its earlier attempts had not; 15842 weighted tokens
- review finding: review attempt 2: passed with findings: "- note: Last review's design.md finding is mended   docs/salon/design.md line 2705 again reads "with the task's start, in the answer to a Desk's proposal, and by `plan address`", and the short line is reflowed. That matches `propose_task`, which still reports a catalogue left uncommitted. Over the whole task, that sentence ends up the same as before, which is correct now that the proposal still mints. - note: All six edits of SAL-PL-36e are present   I read the whole change.   - design.md §15 has the `Proposal | PR | …` row, the sentence that the same allocator gives the `PR` number and never twice, the sentence that the `TK` number comes only at start, the `after`/chaining sentence, and "Salon fixes the list of kinds. No project setting adds kinds." The heading "Committed as the address is given." is kept.   - SAL-CN-1 has both rules, gives `TK` in Driver.cs and `PR` in DeskRoom.cs, and its kinds line is made consistent.   - SAL-CN-2 has the new paragraph.   - server.md has an "Approving a proposal" bullet naming `ProposalDecided.Id` beside `TaskId`.   - SAL-PL-5 f1a has one added line.   - The plan tick for SAL-PL-36e covers the whole step.   No code changed. Build and tests passed. A docs-only change needs no test. - note: Two lines run past the usual width   docs/salon/concepts/SAL-CN-1-address.md line 75 and docs/salon/manual/server.md line 29 are a little longer than the lines around them. This is cosmetic and not worth another attempt."

## Files reported changed

- `docs/salon/concepts/SAL-CN-1-address.md`
- `docs/salon/concepts/SAL-CN-2-task.md`
- `docs/salon/design.md`
- `docs/salon/manual/server.md`
- `docs/salon/plans/done/SAL-PL-5-ideation-and-suggestions.md`
