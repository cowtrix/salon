---
task: 20261226-2029-reviewed
address: SAL-TK-940
workflow: reviewed
steps: SAL-PL-88f
stopped: reviewed
started: 2026-12-26T09:29:51Z
ended: 2026-12-26T10:05:38Z
branch: sal/tk-940
base: 6c96be0b50f8fc4df81296f5c7521ee62a40ca04
tokens: 527126
by-model: claude-opus-5-6=144367, claude-sonnet-5-6=238392
budget: 0
---

# Task 20261226-2029-reviewed

## Task

> Why: a Specialist can now ask a running plan's owner for a change with `ask_change`, and the plan's log records the request and its answer. The Specialist is told nothing after that. It must hear each outcome, and must never be left waiting on an answer that will not come.
>
> ## Where to start
>
> - `src/Salon.Core/PlanRequests.cs`: `PlanRequest` (`Change`, `Declined`, `Open`), `Key` and `Said`. The new texts and keys go here.
> - `src/Salon.Core/PlanRun.cs`: the events `ChangeAsked`, `RequestsAnswered` and `RequestDeclined`, and the fold. `ChangeProposed` sets `PlanChange.Replaces`. `ChangeApproved` and `ChangeRejected` clear `Change` and add to `Decided`, with the reason. `PlanDeclined` clears `Change` and adds nothing to `Decided`. A landing leaves `Change` as it is.
> - `src/Salon.Engine/PlanRequests.cs`: `Ask`, `Decline`, `MayAnswer`, `Answered`. `Ask` also shows how a plan is known to have ended when its branch is gone (`PlanFiles.IsFinished`, `PlanFiles.IsDeclined`).
> - `src/Salon.Engine/OwnerNews.cs`:
>   - `Propose` puts the change, then calls `PlanRequests.Answered`.
>   - `Pass` is where Specialists are told their matters. The server calls `SpecialistTurnsDue` after it, and anything said with `Tell` under a new key earns a turn there. `Approved()` lists every plan with a log, ended ones too. `Live` gives null for an ended plan, so `Pass` skips those today.
>   - `AtSpecialist` shows `SpecialistSettings` and `Tell`. Do not route outcomes through it: it passes a matter on to the Desk, and an outcome goes no further.
> - `src/Salon.Core/Escalations.cs`, `Ended(conversation, line, held)`: the rule for "the turns on this have ended or failed". It gives null while a turn runs or while something said since has had no turn, which covers the turn owed after salon refused a proposal.
> - `src/Salon.Host/PlanRunner.cs`, `DoAsync`, `WakeAsync`, `PassAsync`, `SpecialistsAsync`: the order in one round. Read only.
>
> ## A fault to put right here
>
> `OwnerNews.Propose` records the change and the requests it answers in two appends. If the second fails, the owner is told that the change was not put to the user although it waits there, and the request stays open. The Specialist would then never hear "put to the user as change N". A look between the two appends would also take a replacing change for one that does not name the request.
>
> Make it one append: a change and the numbers it answers are recorded together or not at all. The simplest way is for `ChangeProposed` to carry the numbers. That needs an optional argument on `PlanChanges.Propose` in `src/Salon.Engine/PlanChanges.cs`, which the step's `Files:` item does not list. It is inside the territory. Existing callers stay as they are. Judge the numbers against the state inside the append, as `Answered` does now: a request that was closed since the owner's call is left out, and the change is still put. An old log without the new field must still read.
>
> ## Settled
>
> - Derive the outcomes from the plan's log, so that a server that was stopped tells them later. Record in the log what the log cannot otherwise show: a request that gets no answer.
> - Each key under which a Specialist is told names the plan, the request, the outcome and, where there is one, the change. One Specialist may have requests on several plans.
> - Outcomes are said in the order they happened. If change N was put and decided between two looks, both are said.
> - A request closed as replaced or unanswered is not `Open`, and `MayAnswer` and `Decline` refuse it. `Ask` accepts a new one from that Specialist.
> - An owner's later change does not bring back a closed request.
> - Silence is judged only for a request that the owner was told of. It is not silence while: an ask that names the request is still unsettled; the owner, its plan or the repository is paused; the owner is held at the provider's limit; or a turn is owed. `Pass` treats an owner paused alone as failed for escalations. Do not copy that here.
> - `Owner.Ended` takes a plan whose document cannot be read as going on. For a finished plan whose branch is gone, use the check that `Ask` uses.
> - An outcome is said also to a Specialist that is paused or not active. It then waits in its conversation.
> - `Pass` runs every few seconds. Do no repository work for a plan that has no request left to follow.
> - Words of the owner or the user inside an outcome are set in as a quotation, as `Said` does with a request's.
>
> ## Texts and documents
>
> - `owner.md`: the paragraph that begins "A Specialist may ask you for a change to the plan". `owner-tool-propose-change.md` already says to give the numbers again, so leave it.
> - `specialist.md`: the paragraph that begins "To change a plan that is approved and running".
> - `server.md`, "A Specialist asks for a change": its last sentence, "The Specialist is not yet told the outcome", is no longer true. Replace it.
> - `SAL-CN-11-plan-change.md`: the first rule, on `ask_change`.
>
> ## Tests
>
> In the new `tests/Salon.Engine.Tests/PlanRequestOutcomeTests.cs`. Copy the fixture of `PlanRequestTests.cs`: a simulated repository, an activated Specialist, and the helpers `Ask`, `OwnerTurn`, `Proposes` and `Declines`. For a turn that fails or is refused, copy `A_turn_that_fails_or_cannot_be_given_holds_the_step_no_longer` in `OwnerNewsTests.cs`. `PauseMovesTests.cs` shows how a pause is set up, and `ConversationHostRunTests.cs` a provider's limit.
>
> Beside what the step's line names, cover:
>
> - An owner's second `propose_change`, made through the owner's tool and not through `OwnerNews.Propose` alone, that names a request which the waiting change answers.
> - A request closed between the owner's call and the put: the change is put, and the request is not recorded as answered.
> - A plan that ends by its last landing, and one that is declined, each with an open request and with a change that waits. Include a finished plan whose branch is gone.
> - A proposal that salon refuses at the put: the request stays open until the owner's next turn has ended.
> - After a replaced and after an unanswered request, the same Specialist can ask again.
> - Each outcome said once over repeated calls of `Pass`, also with a new `OwnerNews`.
>
> `PlanRequestTests` must still pass. Where a test there holds the two-append form, change it only as far as that needs.
>
> The step's line, as the user approved it: **The Specialist learns the outcome.** A Specialist that asked for a change with SAL-PL-88e's `ask_change` is told, once each, what became of it: the owner declined it, with the owner's reason; it was put to the user as change N; the user approved change N, or declined it, with the reason; change M took the place of change N before the user decided it; or no answer is coming. Where change M names the request, the request passes to change M, and the Specialist is told that change M was put to the user in place of change N. Where change M does not name the request, the request is closed as replaced, the Specialist is told so, and the Specialist may ask again. `owner.md` gains one sentence: a change that takes the place of one that answers a request names that request too, where the new change still answers it. `OwnerNews` says each outcome in the Specialist's conversation, as it tells a Specialist of a matter, which gives the Specialist a turn. It reads the plan's log for ended plans too, not only for plans that still have an owner. A request gets no answer when the plan ends while the request is open or while the change that answers the request still waits, or when the owner's turns on it have ended, failed or been refused with neither a proposal that names it nor `decline_change`. A turn still owed, after salon refused a proposal, or a pause or limit that holds the owner, is not an end. The request is then recorded as unanswered in the plan's log, so the Specialist may ask again. The texts are in `src/Salon.Core/PlanRequests.cs`, which SAL-PL-88e makes. `specialist.md` gains one sentence: salon says what became of a request, so do not ask twice. SAL-CN-11 and `server.md` say what the Specialist hears. Tests copy `OwnerNewsTests` and `SpecialistToldTests`. They catch: an approved or declined change the Specialist never hears of; a replaced change that leaves the Specialist with "put to the user as change N" and nothing after; a replacing change refused for naming the request it takes over; an owner's turn that ends in silence and leaves the Specialist waiting; a paused owner taken for silence; and an outcome told twice.
>
> This is step SAL-PL-88f of the plan in docs/salon/plans/SAL-PL-88-branch-reading-and-plan-changes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A Specialist that asks a plan's owner for a change is now told what became of it, once per outcome. I ticked step `SAL-PL-88f`.  **What it hears** - The owner declined it, with the reason. - It was put to you as change N. - You approved or declined change N, with your reason if you gave one. - A later change took it over, or replaced it without naming it. - No answer is coming. The plan's log records this, so the Specialist can ask again.  Outcomes are worked out from the plan's log, so a server that was stopped tells them later, including for plans that have ended. A paused, rate-limited or still-owed owner turn is not treated as silence.  **The fault you asked me to fix:** a change and the requests it answers are now recorded in one append. Old logs still read. That needed `src/Salon.Engine/PlanChanges.cs`, which the step's file list didn't include: `Propose` now takes the request numbers.  I also updated `owner.md`, `specialist.md`, `server.md` and SAL-CN-11, and added `PlanRequestOutcomeTests.cs`.  **Checks:** the last selected test run passed (151 tests). I didn't run the whole suite or the process and slow tests, and I didn't try it on a running server.  **Possible follow-up:** on every pass, salon rechecks outcomes it has already told, including on ended plans. The cost grows with the number of plans, so it may be worth skipping finished ones later. | 238392 | aa415442 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Told outcomes are looked up again on every pass   `OwnerNews.TellRequests` reads the Specialist's whole conversation log once for each plan that ever had an outcome, every five seconds, also for plans that ended long ago and whose outcomes were all told. No repository work is done for them, so the task's rule holds. The cost grows with the number of plans that had requests. Reading each Specialist's conversation once in a pass, or remembering in the `OwnerNews` which plans are ended and wholly told, would bound it. | 288734 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `DC4856A0FFCAAB4B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,410 tests passed

## Tool calls

- implement attempt 1: `read_file` 18, `search_files` 26, `test` 4, `report` 1, `plan_step` 1
- review attempt 1: `read_file` 8, `search_files` 10, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 20 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: Told outcomes are looked up again on every pass   `OwnerNews.TellRequests` reads the Specialist's whole conversation log once for each plan that ever had an outcome, every five seconds, also for plans that ended long ago and whose outcomes were all told. No repository work is done for them, so the task's rule holds. The cost grows with the number of plans that had requests. Reading each Specialist's conversation once in a pass, or remembering in the `OwnerNews` which plans are ended and wholly told, would bound it."

## Files reported changed

- `docs/salon/concepts/SAL-CN-11-plan-change.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/PlanRequests.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/Texts/owner.md`
- `src/Salon.Core/Texts/specialist.md`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/PlanChanges.cs`
- `src/Salon.Engine/PlanRequests.cs`
- `tests/Salon.Engine.Tests/PlanRequestOutcomeTests.cs`
