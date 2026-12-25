---
task: 20261225-1534-reviewed
address: SAL-TK-877
workflow: reviewed
steps: SAL-PL-79q
stopped: reviewed
started: 2026-12-25T04:34:26Z
ended: 2026-12-25T05:01:13Z
branch: sal/tk-877
base: ee128bbe24b8ddc7f82f484bd7995b106346a1b9
tokens: 347720
by-model: claude-opus-5-6=96544, claude-sonnet-5-6=154632
budget: 0
---

# Task 20261225-1534-reviewed

## Task

> Where to start
> - `src/Salon.UI/Components/Toolbar.razor`, `SendDecisionAsync`: the one place Approve, Decline and Send back at a gate are sent, all under `DecideKey(Task)`. It hands `SentMoves.SendAsync` a standing taken from `SentMoves.Standing(feed.Find(...))`. The `Decision` record it sends holds `Gate`, the `GateRecord` drawn when the button was pressed.
> - `src/Salon.UI/SentMoves.cs`: `SendAsync` sets `Stood` (a done move from when it was sent, a refused one from when its answer came), and `On` drops an answered move once `Standing()` differs from `Stood`. The class's doc comment describes this lifetime; keep it true.
> - The toolbar draws the refusal from `_message ?? decide?.Refusal ?? ...`. `OnParametersSet` clears `_message` and the other typed state when the task, `Stands` or `GateRecord` changes, so `_message` alone cannot carry the refusal over a new opening.
>
> How the refusal reaches the page
> - The words are `SalonSetupException.WorkChanged` in `src/Salon.Engine/Setup.cs`, thrown in `src/Salon.Engine/Driver.cs`. The page's decision runs a separate `salon` command, and `src/Salon.Cli/TaskLauncher.cs` (the end of its launch method, about line 597) returns that command's trimmed error output as `CommandOutcome(false, said)`. So only words come back, and I have not checked whether they come back bare or with something round them.
> - `CommandOutcome` (`src/Salon.UI/ITaskCommands.cs`) has no kind of refusal, and `Salon.UI` references `Salon.Core` only, not `Salon.Engine`.
> - How the page knows this refusal from another is yours to choose. Do not write a second copy of the sentence in `Salon.UI` to compare with: a later rewording would break it silently. A mark on the outcome, or one shared definition both sides use, would do. `src/Salon.Core`, `src/Salon.Engine`, `src/Salon.Cli`, `src/Salon.Host`, `src/Salon.UI`, `src/Salon.Mock` and `tests` are inside the plan's territory; change no more of them than this needs.
> - Comparing `decision.Gate` with the task's present `GateRecord` is not enough by itself: another refusal, followed by a new opening, would then be held too.
>
> Settled
> - Only a changed-work refusal of a decision on a task's gate gets the longer life. It ends when another decision is sent on that task (the same key, so the new move already replaces it) or when the task no longer waits at a gate (`Acts.StandsOf(task)` is no longer `Stands.Gate`). It must not come back if the task reaches a gate again later.
> - It holds in both orders: the feed reads the new opening before the answer, or after it.
> - It also holds when the person leaves the task and comes back, as a refusal does today.
> - While it is shown, the buttons for the new opening work as usual.
> - `Restore()` keeps its test `decision.Gate == task.GateRecord`, so typed words are not put back over a new opening.
> - Done moves, other refusals of a decision, and refused moves that are not gate decisions keep today's lifetime.
> - The words of the refusal and the look of the banner do not change.
>
> Tests, in `tests/Salon.UI.Tests/SentMoveUiTests.cs`
> - Copy `SentMoveComponentTests.A_decision_stays_sent_through_leaving_and_coming_back_and_shows_the_refusal`, with its `FakeFeed _feed`, `FakeCommands _commands` (`Pending` holds the answer back) and helpers `Decide`, `Press`, `Refuse`. Use `Samples.AtGate() with { GateRecord = 7 }`, then a new `GateRecord` for the next opening, as `A_refused_send_back_puts_its_note_back_only_over_the_gate_opening_it_was_written_for` in `tests/Salon.UI.Tests/CommandTests.cs` does. That test must go on passing.
> - `SentMoves.Standing` does not hold `GateRecord`. A test that changes only `GateRecord` therefore passes without the fix. The feed's new reading must also change something `Standing` does hold, such as the number of attempts, as a real new opening does. See the test fail before the fix.
> - Cover: the refusal still shown when the feed reads the new opening after the answer; gone once the task leaves the gate; gone once another decision is sent; another refusal still let go of when the feed changes.
> - If you mark the outcome where the command's words are read, cover that with the real words from the launched command. `tests/Salon.Host.Tests/InterveneLauncherTests.cs`, `A_decision_naming_an_earlier_gate_opening_is_refused_by_the_launched_command_and_one_naming_the_opening_that_waits_goes_through`, already produces them.
>
> Done when those tests and the existing tests of `Salon.UI.Tests` pass, and those of any other project you change.
>
> The step's line, as the user approved it: **Changed-work refusal stays shown.** Where salon refuses a decision on a task's gate because the work has changed, the toolbar goes on showing that refusal after the page reads the gate's new opening. Today `SentMoves.SendAsync` in `src/Salon.UI/SentMoves.cs` measures a refused move from what the feed shows when the answer comes. Where the feed still shows the old opening, its next reading counts as a change and `SentMoves.On` drops the refusal, so the person can miss that nothing was decided. The refusal stays until the person makes another decision on the task or the task no longer waits at a gate. The words typed for the old opening are still not put back over the new one, and other refused moves are let go of as now. A test is to catch a refusal that is gone once the feed reads the new opening after the answer.
>
> This is step SAL-PL-79q of the plan in docs/salon/plans/SAL-PL-79-reaching-salon-from-a-phone.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A changed-work refusal of a decision on a task's gate now stays in the toolbar after the page reads the gate's new opening. I ticked SAL-PL-79q.  **How it works** - It stays until another decision is sent on the task, or the task no longer waits at a gate. - `SentMoves` now checks it on every feed change, even when the toolbar isn't drawn. Without this, a task that left the gate and came back while you were elsewhere would show the old refusal again. - The page recognises the refusal by its words, which now have one definition in `src/Salon.Core/Refusals.cs`. The wording and banner look are unchanged. - Done moves, other refusals and typed words behave as before.  **Two choices to check** - **A second banner:** a refused archive or other later move now appears below the held refusal. Otherwise the longer-lived refusal would have hidden it. - **Task already off the gate:** if the task isn't at a gate when the answer arrives, the refusal gets today's lifetime. It shows until the next change, rather than never appearing.  **Files the plan didn't list** - `src/Salon.Core/Refusals.cs` and `src/Salon.Engine/Setup.cs`: the shared definition of the words. - `docs/salon/manual/page.md`: says how long the refusal stays.  **Tests** - Before the fix, the new test failed where the next opening is read after the answer. The test that a later refusal isn't hidden failed too. - After it, the build passes, and so do all the `Salon.UI.Tests` in the first tier and the engine and architecture tests I selected. - I added nothing to the launcher test: it already shows the real command prints these words. I didn't run the process tier, as nothing that starts a process changed.  **Not verified:** I didn't look at the banners in a browser, because the made-up page never produces this refusal. | 154632 | 0a901a04 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Second banner also follows ordinary decision refusals   src/Salon.UI/Components/Toolbar.razor:42 sets `later` whenever `decide?.Refusal` is not null, not only for a held changed-work refusal. An archive refusal is held until the task's archived state changes (SendArchiveAsync's standing is only IsArchived). So after a refused "Decline and archive", an Approve refused for any other reason now shows both banners, with the older archive refusal below, where before only the decision's was shown. The name `later` and its comment say the second refusal is always the later one, which is not so here. No refusal is lost, so this need not hold the change. Either limit it to the held refusal or reword the comment and name. - follow-up: Watch misses a feed change just before it subscribes   src/Salon.UI/SentMoves.cs: SendAsync asks `lasting.While()` and only then does Watch subscribe to `feed.Changed`. If the feed reads the task leaving the gate between the two, and no toolbar draws the task before it is at a gate again, the refusal would come back over the later gate. The window is a few instructions wide and the toolbar must be gone too. Calling `look()` once after subscribing would close it. - unverified: Two stacked refusal banners not seen in a browser   The held refusal with a second one beneath it was checked only through the component tests. No scene of the made-up page gives the changed-work refusal, so I took no picture of it. Both use the existing `banner failed` markup. | 193088 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `730A1CF2235505E6`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,833 tests passed

## Tool calls

- implement attempt 1: `read_file` 13, `search_files` 23, `list_files` 1, `test` 3, `build` 1, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 5, `search_files` 12, `test` 2

## Budget

- stopped at the budget of plan SAL-PL-79: 5134613 of 5061217 weighted tokens

## What the human did

- had the task go on after it stopped at the repository's limit, a Specialist's cap or its plan's budget

## Friction

- refused: implement attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- stopped: stopped at the budget of plan SAL-PL-79
- waited: the budget stop stood 13 min until it was acted on
- review finding: review attempt 1: passed with findings: "- follow-up: Second banner also follows ordinary decision refusals   src/Salon.UI/Components/Toolbar.razor:42 sets `later` whenever `decide?.Refusal` is not null, not only for a held changed-work refusal. An archive refusal is held until the task's archived state changes (SendArchiveAsync's standing is only IsArchived). So after a refused "Decline and archive", an Approve refused for any other reason now shows both banners, with the older archive refusal below, where before only the decision's was shown. The name `later` and its comment say the second refusal is always the later one, which is not so here. No refusal is lost, so this need not hold the change. Either limit it to the held refusal or reword the comment and name. - follow-up: Watch misses a feed change just before it subscribes   src/Salon.UI/SentMoves.cs: SendAsync asks `lasting.While()` and only then does Watch subscribe to `feed.Changed`. If the feed reads the task leaving the gate between the two, and no toolbar draws the task before it is at a gate again, the refusal would come back over the later gate. The window is a few instructions wide and the toolbar must be gone too. Calling `look()` once after subscribing would close it. - unverified: Two stacked refusal banners not seen in a browser   The held refusal with a second one beneath it was checked only through the component tests. No scene of the made-up page gives the changed-work refusal, so I took no picture of it. Both use the existing `banner failed` markup."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.Core/Refusals.cs`
- `src/Salon.Engine/Setup.cs`
- `src/Salon.UI/Components/Toolbar.razor`
- `src/Salon.UI/SentMoves.cs`
- `tests/Salon.UI.Tests/SentMoveUiTests.cs`
