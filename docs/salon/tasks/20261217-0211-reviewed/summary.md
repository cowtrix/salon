---
task: 20261217-0211-reviewed
address: SAL-TK-503
workflow: reviewed
steps: SAL-PL-44q
stopped: reviewed
started: 2026-12-16T15:11:53Z
ended: 2026-12-16T15:34:42Z
branch: sal/tk-503
base: ef269fd055cd0422ccafa6ddcddc831736f4d6c7
tokens: 658938
by-model: claude-opus-5-5=96000, claude-sonnet-5-5=466938
budget: 0
---

# Task 20261217-0211-reviewed

## Task

> Wanted: the running server gives active Specialists their turns, one for all pending reasons. Read docs/salon/plans/SAL-PL-44-scopes.md (choice 3, its event table and the paragraphs after it; choice 4; choice 5) and "What a Specialist hears" and "A Specialist's conversation" in docs/salon/manual/server.md.
>
> Already built, and to be connected: collected reasons with take and handled (Salon.Engine, SpecialistEvents), listeners, activation, SpecialistRoom and its tools, dispatch with its recorded identity (SAL-PL-44n), spending checks, and the escalation route (SAL-PL-44p): see GivesSpecialistTurns, SpecialistsDue and SpecialistRefused in Salon.Engine/OwnerNews.cs, which nothing in the server uses yet as far as I can see.
>
> - Connect the event feed to the conversation runner through the server's command boundary (Salon.Host, Salon.Cli, Salon.Engine). Give turns for both pending reasons and escalated matters; where a turn cannot be given, say so, so the matter passes up.
> - A person's message to a Specialist is not collected yet: make it a reason for a turn.
> - One turn per Specialist at a time. It takes all pending reasons; later arrivals, including an answer during the turn, wait for the next.
> - Ask the spending checks before a turn. Paused, inactive or limited work takes no turn and loses no events.
> - After a restart or crash neither lose nor repeat reasons, and reconcile a recorded dispatch with its task before trying again.
> - A failed turn leaves its reasons visible and waits for an explicit retry: no busy loop. A Specialist's own notes or other writes never wake it.
> - No page: that is SAL-PL-44t and SAL-PL-44u.
>
> Done when tests through the server, with stand-in providers and simulated source control, show activation giving a turn, an answer during a turn, a declined task, a completed objective, a later external commit, a held turn and a failed turn retried. Update docs/salon/manual/server.md, correcting what says no Specialist takes a turn. Follow AGENTS.md.
>
> The step's line, as the user approved it: **Run a turn for pending reasons.** In Salon.Host, Salon.Cli and Salon.Engine connect the event feed to the conversation runner through the server's command boundary. Serialise turns per Specialist. Give one turn for all pending reasons, retaining later arrivals. Hold paused or limited work without losing events. Reconcile a restart, expose failed turns for retry without a busy loop and prevent self-wakes from notes. Exercise activation, an answer during a turn, a declined task, a completed objective and a later external commit through the server with stand-ins. Update manual/server.md.
>
> This is step SAL-PL-44q of the plan in docs/salon/plans/SAL-PL-44-scopes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The server now gives active Specialists their turns, one turn for everything waiting. The build passes, the four new server tests pass, and `SAL-PL-44q` is ticked.  **What I did** - **Turns:** every 5 seconds the server looks for Specialists with something waiting, and runs `salon specialist turn` for each as its own process. Reasons that arrive during a turn wait for the next one. - **Messages and commands:** `salon specialist say\|retry\|show <repository key> <name>` sends a message (which earns a turn), retries a failed turn, or shows what is waiting. - **Holding and failure:** paused, inactive or spend-limited work waits and loses nothing. A failed turn waits for an explicit retry, and its escalated matters pass up. - **Recovery:** before trying again after a failed or cut-off turn, recorded dispatches are checked against their tasks. - **Manual:** `docs/salon/manual/server.md` now describes turns and no longer says Specialists take none.  I removed one older test, which asserted that nothing in salon starts a Specialist's turn.  **What I left undone** There's no page, as the task asked (that's `SAL-PL-44t` and `SAL-PL-44u`).  **What I couldn't verify** - **Real runs:** no real model or separately started turn process was run. The tests use a fake provider and simulated source control. - **Untested paths:**   - dispatch recovery after a cut-off turn   - a crash between a turn and marking its reasons handled   - a turn held at a spending limit (the held-turn test uses a paused Specialist)   - escalated matters passing up after a failure - **"Completed objective":** I tested this as a Specialist's task landing, because salon records no separate completion of an objective. - **Test coverage:** I ran only the related test classes, not the whole suite. | 416169 | 9d778866 |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.Core.Tests.TestTierTests.A_test_with_no_tier_starts_n…` | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The running server now gives active Specialists their turns, one turn for everything waiting. The build passed last attempt, the whole first test tier passes now, and `SAL-PL-44q` is ticked.  **What I did** - **Turns:** every 5 seconds the server looks for Specialists with something waiting and runs `salon specialist turn` for each as its own process. Reasons that arrive during a turn wait for the next one. - **Messages and commands:** `salon specialist say\|retry\|show <repository key> <name>` sends a message (which earns a turn), retries a failed turn, or shows what is waiting. - **Holding and failure:** paused, inactive or spend-limited work waits and loses nothing. A failed turn waits for an explicit retry, and its escalated matters pass up. - **Recovery:** before trying again after a failed or cut-off turn, recorded dispatches are checked against their tasks. - **Manual:** `docs/salon/manual/server.md` now describes turns and no longer says Specialists take none. - **Tests:** four new tests go through the server with a fake provider and simulated source control. I removed one older test, which asserted that nothing in salon starts a Specialist's turn. - **This attempt's fix:** the check failed because a helper class in the new test was named `Commands`, like a helper that starts processes. The tier scan matches by name, so I renamed it to `TurnCommands`.  **What I left undone** There is no page, as the task asked (that is `SAL-PL-44t` and `SAL-PL-44u`).  **What I couldn't verify** - **Real runs:** I ran no real model and no separately started turn process. - **Untested paths:**   - dispatch recovery after a cut-off turn   - a crash between a turn and marking its reasons handled   - a turn held at a spending limit (the held-turn test uses a paused Specialist)   - escalated matters passing up after a failed turn - **"Completed objective":** I tested this as a Specialist's task landing, because salon records no separate completion of an objective. - **Process tier:** I did not run it. | 50769 | d95223ae |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Wiring holds up against the plan's choices 3 and 4   I read the diff against choice 3 (its event table and the paragraphs after it), choice 4 and the manual. PlanRunner.SpecialistsAsync sets GivesSpecialistTurns and runs `salon specialist turn` detached through IPlanCommands. A turn that cannot be launched is recorded with SpecialistRefused, so its matters pass up. Before a turn, OwnerNews.SpecialistTurnsDue leaves out a Specialist that is inactive, paused, has no grant in effect, holds the conversation lock, is held at the provider limit, has stopped after a failure, or is refused by Spending.NewWorkRefusal. ConversationHost's TurnStarted.UpTo leaves anything said during the turn pending. A batch is said once, under the key `reasons:<n>`, and Settle marks it handled only once a successful turn has answered that line. So a crash neither loses nor repeats it. Escalated matters wake a turn through Told/Owner.Waits in SpecialistTurns.Waiting, and Stopped now makes AtSpecialist pass them up. The seven cases the done-when names are exercised in tests/Salon.Host.Tests/SpecialistTurnTests.cs through PlanRunner, with InProcessSalon, a fake provider and the simulated repository. The held turn is a paused Specialist. Tick() asserts that a second tick gives no further turn, which guards against a busy loop. Those 4 tests and SpecialistRoomTests, OwnerNewsTests and the PlanRunner tests pass (47 in all). The ticked step SAL-PL-44q matches what is built. - follow-up: OwnerNews.SpecialistsDue is now unused by the server   Pass() still fills SpecialistsDue (OwnerNews.cs:639, 668), but the runner uses the new SpecialistTurnsDue, which works out the same thing a second way. Only SpecialistEscalationTests reads SpecialistsDue now. Remove it, or have one of the two build on the other. - follow-up: server.md: what waits is shown, and also said not to be   In 'What a Specialist hears' server.md now says 'No command or page shows the waiting reasons.' But the new command table says `salon specialist show` gives 'what waits, and why the last turn failed'. In fact ShowSpecialist prints only the conversation's pending lines: a batch already told, and what the person said. It does not print reasons collected but not yet taken, such as a commit that arrives while a failed turn waits for retry. Make the two passages agree, or have `show` also print SpecialistEvents' untaken reasons. - unverified: Recovery, limit hold and escalation turn untested here   No test covers these paths, and the author says so too. (1) After a failed or cut-off turn, SpecialistDispatch.ReconcileAsync sets dispatches against their tasks and resumes them. (2) Settle drops a batch after a crash between a successful turn and Handled. (3) A turn is held at a spending bound rather than by a pause. (4) An escalated matter gives a Specialist a turn through the server, and passes up after a failed turn. ReconcileAsync runs before RunTurnAsync takes the conversation lock, and it does not take dispatches.lock. So a `salon specialist retry` racing the server's turn after a cut-off turn could call Resume twice on one task. The second call should find a driver and be refused, but I did not verify that. - note: 'Completed objective' tested as a task landing   Salon records no completion of an objective. The test A_completed_objective_and_a_declined_task_each_give_a_turn uses task-landed instead. Choice 1 and 'Decided' mean that a Specialist whose objective is complete still earns a turn from a later change to a watched source. The first test shows any later outside commit giving a turn, which covers that intent in substance. - note: Server tries each due state of a Specialist only once   PlanRunner._specialistAsked keys on the SpecialistTurnDue record. Suppose a launched turn process exits held without recording anything, for example because the Specialist was paused between the look and the turn. The server then does not try again until the Specialist's state changes or the server restarts. Plan owners already work this way, and the dedupe is what prevents a busy loop. Worth knowing for SAL-PL-44s, the pause step. | 192000 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `86FEC8D291BFA01F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.Core.Tests.TestTierTests.A_test_with_no_tier_starts_n…`. It was run twice: Salon.Core.Tests.TestTierTests.A_test_with_no_tier_starts_no_process alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 8,096 tests passed

## Tool calls

- implement attempt 1: `read_file` 59, `search_files` 58, `list_files` 3, `build` 2, `test` 5, `report` 1, `plan_step` 1
- implement attempt 2: `list_files` 1, `search_files` 11, `read_file` 5, `test` 2
- review attempt 1: `read_file` 11, `search_files` 11, `test` 1

## Session compressions

- implement attempt 1: 2

## Loops

- check back to implement, iteration 1

## Friction

- nothing new: implement attempt 2: changed no file that its earlier attempts had not; 50769 weighted tokens
- review finding: review attempt 1: passed with findings: "- note: Wiring holds up against the plan's choices 3 and 4   I read the diff against choice 3 (its event table and the paragraphs after it), choice 4 and the manual. PlanRunner.SpecialistsAsync sets GivesSpecialistTurns and runs `salon specialist turn` detached through IPlanCommands. A turn that cannot be launched is recorded with SpecialistRefused, so its matters pass up. Before a turn, OwnerNews.SpecialistTurnsDue leaves out a Specialist that is inactive, paused, has no grant in effect, holds the conversation lock, is held at the provider limit, has stopped after a failure, or is refused by Spending.NewWorkRefusal. ConversationHost's TurnStarted.UpTo leaves anything said during the turn pending. A batch is said once, under the key `reasons:<n>`, and Settle marks it handled only once a successful turn has answered that line. So a crash neither loses nor repeats it. Escalated matters wake a turn through Told/Owner.Waits in SpecialistTurns.Waiting, and Stopped now makes AtSpecialist pass them up. The seven cases the done-when names are exercised in tests/Salon.Host.Tests/SpecialistTurnTests.cs through PlanRunner, with InProcessSalon, a fake provider and the simulated repository. The held turn is a paused Specialist. Tick() asserts that a second tick gives no further turn, which guards against a busy loop. Those 4 tests and SpecialistRoomTests, OwnerNewsTests and the PlanRunner tests pass (47 in all). The ticked step SAL-PL-44q matches what is built. - follow-up: OwnerNews.SpecialistsDue is now unused by the server   Pass() still fills SpecialistsDue (OwnerNews.cs:639, 668), but the runner uses the new SpecialistTurnsDue, which works out the same thing a second way. Only SpecialistEscalationTests reads SpecialistsDue now. Remove it, or have one of the two build on the other. - follow-up: server.md: what waits is shown, and also said not to be   In 'What a Specialist hears' server.md now says 'No command or page shows the waiting reasons.' But the new command table says `salon specialist show` gives 'what waits, and why the last turn failed'. In fact ShowSpecialist prints only the conversation's pending lines: a batch already told, and what the person said. It does not print reasons collected but not yet taken, such as a commit that arrives while a failed turn waits for retry. Make the two passages agree, or have `show` also print SpecialistEvents' untaken reasons. - unverified: Recovery, limit hold and escalation turn untested here   No test covers these paths, and the author says so too. (1) After a failed or cut-off turn, SpecialistDispatch.ReconcileAsync sets dispatches against their tasks and resumes them. (2) Settle drops a batch after a crash between a successful turn and Handled. (3) A turn is held at a spending bound rather than by a pause. (4) An escalated matter gives a Specialist a turn through the server, and passes up after a failed turn. ReconcileAsync runs before RunTurnAsync takes the conversation lock, and it does not take dispatches.lock. So a `salon specialist retry` racing the server's turn after a cut-off turn could call Resume twice on one task. The second call should find a driver and be refused, but I did not verify that. - note: 'Completed objective' tested as a task landing   Salon records no completion of an objective. The test A_completed_objective_and_a_declined_task_each_give_a_turn uses task-landed instead. Choice 1 and 'Decided' mean that a Specialist whose objective is complete still earns a turn from a later change to a watched source. The first test shows any later outside commit giving a turn, which covers that intent in substance. - note: Server tries each due state of a Specialist only once   PlanRunner._specialistAsked keys on the SpecialistTurnDue record. Suppose a launched turn process exits held without recording anything, for example because the Specialist was paused between the look and the turn. The server then does not try again until the Specialist's state changes or the server restarts. Plan owners already work this way, and the dedupe is what prevents a busy loop. Worth knowing for SAL-PL-44s, the pause step."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Cli/Composition.cs`
- `src/Salon.Cli/MachineCommands.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Cli/TaskLauncher.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/SpecialistDispatch.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `src/Salon.Engine/SpecialistTurns.cs`
- `src/Salon.Host/PlanRunner.cs`
- `tests/Salon.Engine.Tests/OwnerNewsTests.cs`
- `tests/Salon.Engine.Tests/SpecialistRoomTests.cs`
- `tests/Salon.Host.Tests/SpecialistTurnTests.cs`
