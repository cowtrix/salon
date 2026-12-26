---
task: 20261226-1421-reviewed
address: SAL-TK-928
workflow: reviewed
steps: SAL-PL-86r
stopped: reviewed
started: 2026-12-26T03:21:26Z
ended: 2026-12-26T05:04:41Z
branch: sal/tk-928
base: 5069c5334cc4614e1dfd98dc05981618f0c0d9ff
tokens: 615907
by-model: claude-opus-5-6=184247, claude-sonnet-5-6=247413
budget: 0
---

# Task 20261226-1421-reviewed

## Task

> Start here. The code was read on the plan's branch.
>
> - `src/Salon.Engine/SpecialistActivations.cs`: `Act` puts the activation's reason in the inbox only where `activating` is true, so `Confirm` changes `Accepted` and says nothing. `Under` calls `SpecialistGrants.Reduced` on every reading, which also changes `Accepted`, by narrowing it at once, and says nothing.
> - `src/Salon.Engine/SpecialistEvents.cs`, `Activated`: the pattern to follow. It matches an event against the rules and adds it to the inbox.
> - `src/Salon.Core/Specialists.cs`, `SpecialistListener.Events`: the words of the events. `src/Salon.Core/SpecialistListening.cs`: `Always` holds the intrinsic listeners, and `SpecialistEvent` and `ListenerMatch` carry the evidence, which has no place yet for what changed.
> - `src/Salon.Core/SpecialistComparison.cs`, `Of`: gives a row for each field of two definitions, accepted beside committed. Use it for what changed, and keep only the rows that differ.
> - `src/Salon.Engine/SpecialistTurns.cs`, `Say` and `Line`: the words a turn is given for each match. What changed must reach the turn here.
>
> Settled:
>
> - The event is intrinsic: every Specialist hears it without a listener of its own, and it earns a turn.
> - Both ways that the accepted definition changes are the event: the person's Confirm, and what a committed change withdraws at once. A mixed change therefore tells of the withdrawal first, and of the rest when the person confirms it.
> - Decline changes nothing that is accepted, so it is no event. A reading that changes nothing accepted is no event either, so looking again adds nothing.
> - Where the definition is gone or does not hold, `Accepted` becomes null and nothing may run. That is no event. The Confirm that follows is one.
> - An archived or inactive Specialist hears nothing. `Under` reduces their records too, so do not tell them.
> - A Specialist with no inbox has no baseline and keeps no reasons. Leave that as it is.
> - A paused Specialist keeps the reason until it is resumed, as it keeps any other.
> - The reason is kept in the same write as the change of `Accepted`, so that a crash loses neither.
> - `specialists.json` files written before this step must still be read. A new field on a kept record needs a value for where it is absent; see the checks in `SpecialistActivations.Read`.
> - The words that ask the Specialist to weigh whether its plans and holds still stand go with the event in `SpecialistTurns`. Do not change `specialist.md`: another step of the plan changes it.
>
> Documents: in `src/Salon.Core/Texts/desk.md`, the list of events in the item on how a Specialist is defined. In `docs/salon/manual/server.md`: the list of `assignment` words above "Activation on this machine", that section where it says what applies at once and after confirmation, the table under "Listeners", and "What a Specialist hears".
>
> `src/Salon.Tools.Mcp/McpToolServer.cs` also lists the events, in the description of the `listeners` tool. It is outside the plan's territory: leave it, and say in your account that it does not name the new event.
>
> Tests, in `tests/Salon.Engine.Tests/SpecialistDefinitionNewsTests.cs`: copy the fixture of `SpecialistEventsTests.cs` (`Change`, `Settled`, `Events`), and `Define` and the Confirm of `SpecialistActivationsTests.cs`. Cover:
>
> - a Confirm gives a batch whose words name the change, the old value and the new
> - a withdrawal alone does so too, once, however often salon looks
> - a Decline gives none
> - an archived Specialist is told nothing
>
> For a turn given by the server from start to end, the pattern is `tests/Salon.Host.Tests/SpecialistTurnTests.cs`, `Activation_and_a_later_commit_each_give_a_turn_and_what_arrives_during_one_waits_for_the_next`.
>
> Done when an accepted change of a definition gives the Specialist one turn that names what changed, the documents list the event, and the tests fail without the change.
>
> The step's line, as the user approved it: **A changed definition is news.** A Specialist hears of a change to its accepted definition as an event, as the Specialist hears of its activation, with what changed. The Specialist's next turn weighs whether its plans and holds still stand. The event is listed where events are listed, in `desk.md` and in `server.md`. A test is to catch an accepted change of a definition that gives the Specialist no turn that names the change.
>
> This is step SAL-PL-86r of the plan in docs/salon/plans/SAL-PL-86-recorded-friction-fixes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The change is built, the selected tests pass, and the plan step is ticked; I'm writing up the account now.  `SAL-PL-86r` is done: an accepted change of a definition now gives the Specialist a turn that names what changed. The build passes, and the selected Specialist, text-rule and real-use tests pass in Core, Engine and Host (159 tests). I didn't run the process tier, since nothing that starts git, salon or a server changed.  **What I did** - **New event:** `definition-changed`, heard by a new intrinsic listener, `salon:definition`, so there are now four. - **Both routes:** a confirmation and an immediate withdrawal each keep a reason in the same write that changes what is accepted. Declines, missing or broken definitions, and archived or inactive Specialists get nothing. - **The turn's words:** each changed line is given as "was …; now …", followed by a request to weigh whether plans and holds still stand. - **Reordered lists:** a list that is only in a different order doesn't count as a change. - **Confirming after a definition was gone:** nothing was accepted at that point, so the turn lists everything being accepted as "was None". - **Older files:** a `specialists.json` written before this step is still read. - **Documents:** `desk.md` and `server.md` list the event.  **Tests:** `SpecialistDefinitionNewsTests.cs` covers your four cases, plus the return of a removed definition and reading an older file. I didn't run them against the old code. From reading it, the confirmation, withdrawal and return tests would fail without the change. The decline and archive tests check that nothing is sent, so they would pass either way. I added no server test from start to end, because the existing turn path is unchanged.  **Files outside the step's list** - `src/Salon.Engine/SpecialistTurns.cs`: the task asked for what changed to reach the turn here. - `src/Salon.Core/SpecialistActivation.cs`: I moved the existing "which lines differ" rule into `SpecialistGrants.Changes`, so withdrawals and news use the same one.  **Left undone:** the `listeners` tool's description in `src/Salon.Tools.Mcp/McpToolServer.cs` does not name `definition-changed`. It is outside the plan's territory. The page's preview also shows only the event's name, not the changed lines. | 128169 | 50867de3 |
| check | 1 | driver | failed: check failed: test: 4 tests failed: `Salon.UI.Tests.SpecialistTests.A_listeners_read_that_ends_a…` and 3 more | 0 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: `SAL-PL-86r` is done: an accepted change of a definition now gives the Specialist a turn that names what changed.  **What the change does** - **New event:** `definition-changed`, heard by a new intrinsic listener, `salon:definition`. Every Specialist now has four. - **Both routes:** a Confirm and an immediate withdrawal each keep the reason in the same write that changes what is accepted. Declines, missing or broken definitions, and archived or inactive Specialists get nothing. - **The turn's words:** each changed field is given as "was …; now …", followed by a request to weigh whether plans and holds still stand. - **Reordered lists:** a list that is only in a different order doesn't count as a change. - **Confirming after a definition was gone:** nothing was accepted by then, so the turn lists everything being accepted as "was None". - **Older files:** a `specialists.json` written before this step is still read. - **Documents:** `desk.md` and `server.md` list the event.  **This attempt:** the check failed on four tests in `tests/Salon.UI.Tests/SpecialistTests.cs`, which still expected three intrinsic listeners. I updated their counts for the fourth.  **Tests** - The build passes, and so do the Specialist, text-rule and real-use tests I selected in Core, UI, Engine and Host. I left the full first tier to the check. - With the new event switched off, the confirmation, withdrawal and returned-definition tests in `SpecialistDefinitionNewsTests.cs` failed. I then switched it back on, and all six passed. The decline and archive tests check that nothing is sent, so they can't fail that way. - I didn't run the process tier, since nothing that starts git, salon or a server changed. - No test drives a turn from the server from start to end, because that path is unchanged.  **Files outside the step's list** - `src/Salon.Engine/SpecialistTurns.cs`: the task asked for what changed to reach the turn here. - `src/Salon.Core/SpecialistActivation.cs`: I moved the existing "which lines differ" rule into `SpecialistGrants.Changes`, so withdrawals and the new event share it. - `tests/Salon.UI.Tests/SpecialistTests.cs`: the listener counts above.  **Left undone** - The `listeners` tool's description in `src/Salon.Tools.Mcp/McpToolServer.cs` does not name `definition-changed`. That file is outside the plan's territory. - The page's listener preview shows only the event's name, not the changed fields. | 65006 | 0e0f1ef5 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: Reordering inside a listener gives a false turn   `SpecialistGrants.Changes` (src/Salon.Core/SpecialistActivation.cs) says "A list in another order is no change", and docs/salon/manual/server.md now says the same under "What a Specialist hears". That does not hold for the lists inside a listener or a right.      `SameItems` splits the row's text at ", ", but `SpecialistComparison.Listener` writes a listener as `outcomes (message, activated; any)`. The two orders split into `outcomes (message` + `activated; any)` and `outcomes (activated` + `message; any)`, which are different items. The hosts of `web-read (a, b)` split the same way.      This is reached without the person: `Common` writes what is accepted in the committed definition's order. When a commit only reorders a listener's `assignment` or `paths`, or a right's `hosts`, the next `Under` keeps a `definition-changed` reason. The Specialist is then given a paid turn told `Listeners: was outcomes (message, activated; any); now outcomes (activated, message; any)` and asked to weigh its plans, though nothing was withdrawn. The same happens when an event is added to a listener and the others are reordered: a false withdrawal is told of at once, before the person confirms the addition.      Before this change `SameItems` only shaped the withdrawn lines shown while something waited. It now decides whether a turn is spent.      Mend: decide whether listeners and rights changed from their items, with each one's assignment, paths and hosts compared in any order, and not from the row's joined text. Add a test in SpecialistDefinitionNewsTests that a commit which only reorders a listener's `assignment` gives no turn. No test holds the "another order" rule now.      Found by reading `Common`, `Changes`, `SameItems` and `SpecialistComparison.Listener`; not run, as this step may add no test. - follow-up: The `listeners` tool does not name the new event   src/Salon.Tools.Mcp/McpToolServer.cs:780 lists the assignment events in the description of the `listeners` tool, without `definition-changed`. The file is outside the plan's territory and the task said to leave it. Until it is changed, an agent that uses the tool is not told that it can name this event. - unverified: No server-given turn on a changed definition was run   The new tests go as far as `SpecialistEvents.Take` and `SpecialistTurns.Say`. By reading, `OwnerNews.SpecialistTurnsDue` and `SpecialistRoom` treat the new reason as they treat any other that earns a turn. No test drives a Confirm or a withdrawal through the server's runner, as SpecialistTurnTests does for an activation. | 184322 |  |
| implement | 3 | claude-sonnet-5-6 (high) | passed: `SAL-PL-86r` is done: an accepted change of a definition now gives the Specialist a turn that names what changed. The plan step is ticked.  **What the change does** - **New event:** `definition-changed`, heard by a new intrinsic listener, `salon:definition`. Every Specialist now has four intrinsic listeners. - **Both routes:** a Confirm and an immediate withdrawal each keep the reason in the same write that changes what is accepted. Declines, missing or broken definitions, and archived or inactive Specialists get nothing. - **The turn's words:** each changed field is given as "was …; now …", followed by a request to weigh whether plans and holds still stand. - **Reordered lists:** a different order alone is not a change, including a listener's events or paths and a right's hosts. The review found that these last three gave a needless turn; that is now fixed. - **Confirming after a definition was gone:** nothing was accepted by then, so the turn lists everything being accepted as "was None". - **Older files:** a `specialists.json` written before this step is still read. - **Documents:** `desk.md` and `server.md` list the event.  **Tests** - The build passes, and so do the Specialist, text-rule and real-use tests I selected in Core, UI, Engine and Host. I left the full first tier to the check. - The new test, which reorders a listener's events, failed without the reorder fix and passes with it. No separate test covers reordered paths or hosts. - In an earlier attempt, the confirmation, withdrawal and returned-definition tests failed with the new event switched off. The decline and archive tests check that nothing is sent, so they can't fail that way. - I didn't run the process tier, since nothing that starts git, salon or a server changed. - No test drives a changed definition through the server to a turn.  **Files outside the step's list** - `src/Salon.Engine/SpecialistTurns.cs`: the task asked for what changed to reach the turn here. - `src/Salon.Core/SpecialistActivation.cs`: the rule for which lines differ is now `SpecialistGrants.Changes`, shared by withdrawals and the new event. The reorder fix is there too. - `tests/Salon.UI.Tests/SpecialistTests.cs`: its listener counts now include the fourth intrinsic listener.  **Left undone** - The `listeners` tool's description in `src/Salon.Tools.Mcp/McpToolServer.cs` does not name `definition-changed`. That file is outside the plan's territory. - The page's listener preview shows only the event's name, not the changed fields. | 54238 | 3886ddee |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: A change of letter case alone gives a turn   `SpecialistGrants.Common` (src/Salon.Core/SpecialistActivation.cs) matches `web-read` hosts and listener names without regard to case, and keeps the committed spelling. `Changes` compares the rows' text exactly. So a commit that only changes `Example.com` to `example.com`, or `Outcomes` to `outcomes`, changes the accepted text at once and gives a turn told `was …; now …`, though no permission changed. It is rare, costs one turn and tells nothing untrue, so it does not hold this change. Sorting on a case-folded host and listener name in `Sorted` would end it. Found by reading; not run. - follow-up: The `listeners` tool does not name the new event   src/Salon.Tools.Mcp/McpToolServer.cs:780 lists the assignment events in the description of the `listeners` tool, without `definition-changed`. The file is outside the plan's territory and the task said to leave it. Until it is changed, an agent that reads only the tool is not told that it can name this event. - unverified: No server-given turn on a changed definition was run   SpecialistDefinitionNewsTests goes as far as `SpecialistEvents.Take` and `SpecialistTurns.Say`. By reading, `OwnerNews.SpecialistTurnsDue` rescans and finds the new reason, and `SpecialistRoom.TakeTurnAsync` says it with the same `Take` and `Say`, as for an activation. No test drives a Confirm or a withdrawal through the server's runner, as SpecialistTurnTests does for an activation. | 184172 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `BFAD72F19A2892B0`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 4 tests failed: `Salon.UI.Tests.SpecialistTests.A_listeners_read_that_ends_a…` and 3 more. It was run twice: Salon.UI.Tests.SpecialistTests.A_listeners_read_that_ends_after_a_later_one_does_not_put_back_the_old_count, Salon.UI.Tests.SpecialistTests.The_count_of_listeners_follows_a_move_on_one_and_an_act_in_the_toolbar, Salon.UI.Tests.SpecialistTests.Each_tab_but_status_has_its_count_and_one_with_nothing_in_it_is_not_drawn, Salon.UI.Tests.SpecialistTests.Each_thing_a_specialist_holds_is_in_its_tab_and_the_question_it_passed_up_is_in_none alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,247 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 11,248 tests passed

## Tool calls

- implement attempt 1: `read_file` 16, `search_files` 16, `build` 1, `test` 1, `plan_step` 1
- implement attempt 2: `read_file` 5, `search_files` 9, `test` 3, `build` 1
- review attempt 1: `read_file` 11, `search_files` 8, `test` 1
- implement attempt 3: `search_files` 5, `read_file` 4, `build` 1, `test` 2
- review attempt 2: `read_file` 10, `search_files` 8, `test` 1, 1 refused

## Loops

- check back to implement, iteration 1
- review back to implement, iteration 1

## Friction

- waited: 1 h 2 min in all to start or for the machine's resources
- refused: review attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- follow-up: A change of letter case alone gives a turn   `SpecialistGrants.Common` (src/Salon.Core/SpecialistActivation.cs) matches `web-read` hosts and listener names without regard to case, and keeps the committed spelling. `Changes` compares the rows' text exactly. So a commit that only changes `Example.com` to `example.com`, or `Outcomes` to `outcomes`, changes the accepted text at once and gives a turn told `was …; now …`, though no permission changed. It is rare, costs one turn and tells nothing untrue, so it does not hold this change. Sorting on a case-folded host and listener name in `Sorted` would end it. Found by reading; not run. - follow-up: The `listeners` tool does not name the new event   src/Salon.Tools.Mcp/McpToolServer.cs:780 lists the assignment events in the description of the `listeners` tool, without `definition-changed`. The file is outside the plan's territory and the task said to leave it. Until it is changed, an agent that reads only the tool is not told that it can name this event. - unverified: No server-given turn on a changed definition was run   SpecialistDefinitionNewsTests goes as far as `SpecialistEvents.Take` and `SpecialistTurns.Say`. By reading, `OwnerNews.SpecialistTurnsDue` rescans and finds the new reason, and `SpecialistRoom.TakeTurnAsync` says it with the same `Take` and `Say`, as for an activation. No test drives a Confirm or a withdrawal through the server's runner, as SpecialistTurnTests does for an activation."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Core/SpecialistActivation.cs`
- `src/Salon.Core/SpecialistListening.cs`
- `src/Salon.Core/Specialists.cs`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Engine/SpecialistActivations.cs`
- `src/Salon.Engine/SpecialistEvents.cs`
- `src/Salon.Engine/SpecialistTurns.cs`
- `tests/Salon.Engine.Tests/SpecialistDefinitionNewsTests.cs`
- `tests/Salon.UI.Tests/SpecialistTests.cs`
