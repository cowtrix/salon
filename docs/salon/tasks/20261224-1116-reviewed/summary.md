---
task: 20261224-1116-reviewed
address: SAL-TK-793
workflow: reviewed
steps: SAL-PL-75b
stopped: reviewed
started: 2026-12-24T00:16:33Z
ended: 2026-12-24T00:27:32Z
branch: sal/tk-793
base: c389114cab7a57f10271077caf2383128985d3f2
tokens: 240827
by-model: claude-opus-5-5=51627, claude-sonnet-5-5=137573
budget: 0
---

# Task 20261224-1116-reviewed

## Task

> Wanted: after a Desk turn that salon gave on its own word (an escalation, a gate, a Specialist) ends well with no way for the person to act, salon itself says a warning and gives the Desk one more turn in the same call. The Desk gets a tool, `no_action_needed`, to confirm that no act is needed. The fold side is already merged (step SAL-PL-75a): `ActCauses`, `ActNudged`, `NoActionNeeded`, `WaysToAct`, `ConversationState.ActGap` and `ActOutcomes` in `src/Salon.Core/Conversation.cs` (about lines 76 to 100, 344 to 386, 770 to 803). Read those first. Do not change what counts as a way to act; that lives only in `WaysToAct.Offers`.
>
> Starting files and members:
> - `src/Salon.Engine/ConversationHost.cs`
>   - `RunTurnAsync` (about line 192): add an optional `Func<string?>? needsAct`. Ask it at the point where `wakes` is asked (about line 227), before `first` is invoked (line 250). `first` tells the Desk of the escalation and so changes what `EscalationDue` sees, which is why the order matters. Pass the answer to `TurnAsync` (line 313), which writes it on `TurnStarted.Cause`. Also pass it to the lost-session retry at about line 275.
>   - Then, after a `TurnAsync` that succeeded (including the retry), fold the log. Where `ActGap` is set **and `ActGap.Turn` is the turn just given**, append `ActNudged` (`Turn` = that turn, `FollowUp` = the next turn number), say the warning as salon (a `Said` from `ConversationState.Salon`), and call `TurnAsync` once more with the cause `ActCauses.Nudge`. A gap left by an older turn is never warned in a later turn. No further follow-up, whatever the second turn does. Write `ActNudged` before the warning, so that a crash and a rerun do not warn twice.
>   - `Record` (line 95) and `RecordIf` (line 111): add `ActNudged` to the events they refuse (the list `Said or TurnStarted or TurnFinished ...`).
> - `src/Salon.Core/Texts/`: add the warning as a template, loaded the way the other texts there are. Its words are exactly: "Your last reply gives the person no way to act on this matter. If it needs something from them, offer it now, with whichever of your tools fits. If it needs nothing from them, call no_action_needed with one line of why." Use no other words: no "button", no "press", and no list of the kinds of item. In `desk.md`, add one short line on `no_action_needed`: call it, with one line of why, when a matter salon told you of needs nothing from the person. It follows `docs/salon/styles/language.md`.
> - `src/Salon.Core/Desk.cs`: add the constant `Desk.NoActionNeeded = "no_action_needed"` and add it to `Desk.Tools`.
> - `src/Salon.Tools.Mcp/McpToolServer.cs`: declare the tool for the Desk, beside the Desk's other tools, with one string parameter `why` (one line of why no act is needed).
> - `src/Salon.Engine/DeskRoom.cs`
>   - `ActCause()`: a public method beside `EscalationDue` (about line 275), using the same inputs. It returns `ActCauses.Escalation` where `Desk.EscalationsDue` has any or a `Told` key that begins `plan:` passes `Owner.Waits`; `ActCauses.Gate` where `Desk.GatesDue` has any; `ActCauses.Specialist` where a key that begins `Escalations.SpecialistKeys` passes `Owner.Waits`; and null otherwise. It is null for a key under `Escalations.HeldKeys` (the person's word held by a pause), for a report of a task alone, and for the person's word. Where several apply, the order above decides.
>   - `DeskTools.CallAsync` / `Carry` (about lines 394 and 633): serve `no_action_needed`. Copy how `PassUp` (about line 439) checks its line with `Escalations.OneLine` and `Escalations.LineLimit`. Refuse where no turn is open (`ConversationHost.Read(...).OpenTurn` is null) or where `why` is empty or longer than the limit. Otherwise record `NoActionNeeded { Turn, Line }` through `host.Record` and reply shortly. Add it to the "That is not how this tool is called." list (line 636) for a wrong arity.
> - `src/Salon.Cli/Program.cs` line 1238: pass `needsAct: room.ActCause` beside `wakes: room.EscalationDue`.
> - Docs: in `docs/salon/manual/server.md`, where the Desk's turns and tools are described, cover the three causes, what counts as a way to act (point at `WaysToAct.Offers` without listing kinds as a rule), the one follow-up and `no_action_needed`. In `docs/salon/concepts/SAL-CN-3-escalation.md`, update the paragraph at about lines 93 to 95 on the Desk's turn on an escalation: a turn that ends in words now gets the warning and one more turn before the matter goes to the person.
>
> Tests (first tier): copy `tests/Salon.Engine.Tests/ConversationHostChecksTests.cs`, which runs `ConversationHost.RunTurnAsync` against a scripted `FakeProvider` (its `Fake()` helper, line 42). Put the new tests in a new file beside it. Cover each of these:
> - An escalation turn (`needsAct` returns `Escalation`) that ends in words gets a second turn in the same call, whose message carries the warning.
> - Where that second turn proposes a task, the outcome is `Offered` and no third turn runs.
> - Where it calls `no_action_needed`, the outcome is `Confirmed` with the line and no third turn runs.
> - Where it says words only, the outcome is `Unanswered` and no third turn runs.
> - An escalation turn that already put a fork, or already called `no_action_needed`, gets no second turn.
> - A turn on the person's words (null cause) gets none.
> - A failed turn gets none.
> - A refused `no_action_needed` (an empty line, or no turn open) leaves the gap, and the follow-up runs.
> - A rerun after `ActNudged` was written does not warn again.
> - An older gap is not warned at a later turn.
>
> Make the tool calls through `DeskRoom.Tools(host)` where you need real Desk tools. Add a test of `DeskRoom.ActCause` over a simulated repository that covers each cause, a held word and the person's word. Find an existing test that builds a `DeskRoom` over the simulated repository (search `tests/Salon.Engine.Tests` for `EscalationDue`) and copy its setup.
>
> Settled: the names `needsAct`, `ActCause`, `Desk.NoActionNeeded`, `no_action_needed`, `why`; the warning's words; one follow-up at most, with cause `Nudge`.
>
> Done when `dotnet build` and the first tier pass with the new tests. Start no server, no git and no live provider.
>
> The step's line, as the user approved it: **Desk follow-up turn, `no_action_needed`.** `src/Salon.Core/Desk.cs` defines the tool name `Desk.NoActionNeeded` (`no_action_needed`) and lists it in `Desk.Tools`; `src/Salon.Tools.Mcp/McpToolServer.cs` declares it for the Desk with one parameter, `why`. In `src/Salon.Engine/DeskRoom.cs`, `DeskRoom.ActCause()` gives the cause of the turn about to be given (the words of `ActCauses`, or null), by the rules under "The author's choices", and `DeskTools` serves `no_action_needed`: refused where no turn is open or `why` is empty or longer than `Escalations.LineLimit`, otherwise it records `NoActionNeeded` through `host.Record`. In `src/Salon.Engine/ConversationHost.cs`, `RunTurnAsync` takes an optional `needsAct` (a `Func<string?>`), asked beside `wakes` and before `first`, and `TurnAsync` writes its answer on `TurnStarted.Cause`. After a `TurnAsync` that succeeded, where the fold gives `ActGap`, the host appends `ActNudged`, says the warning as salon (a template of `src/Salon.Core/Texts/` with exactly the words recorded under "Decided", Question 234, and no list of the kinds of item) and gives one more turn with the cause `Nudge`. `ConversationHost.Record` and `RecordIf` refuse `ActNudged`, as they refuse the other events of a turn. `src/Salon.Cli/Program.cs` passes `needsAct: room.ActCause` in the Desk loop. `desk.md` gains a line on `no_action_needed`. The step updates `docs/salon/manual/server.md`, where the Desk's turns and tools are described, with the causes, what counts, the one follow-up and `no_action_needed`. It also updates the paragraph of `docs/salon/concepts/SAL-CN-3-escalation.md` that says what the Desk's turn on an escalation does (about lines 93 to 95): a turn that ends in words now gets the warning and one more turn before the matter is passed to the user. The step adds tests in the first tier, copying `tests/Salon.Engine.Tests/ConversationHostChecksTests.cs`, with the fake provider scripted and the simulated repository: an escalation turn that ends in words gets a second turn in the same call, whose message carries the warning; where that turn proposes a task the outcome is `Offered` and no third turn runs; where it calls `no_action_needed` the outcome is `Confirmed` with the line and no third turn runs; where it says words only the outcome is `Unanswered` and no third turn runs; an escalation turn that already put a fork, or called `no_action_needed`, gets no second turn; a turn on the person's words gets none; a failed turn gets none; a refused `no_action_needed` (empty line, no turn open) leaves the gap and the follow-up runs; a rerun after `ActNudged` was written does not warn again. A test of `DeskRoom.ActCause` over a simulated repository covers each cause and the person's word.
>
> This is step SAL-PL-75b of the plan in docs/salon/plans/SAL-PL-75-desk-turns-end-with-an-act.md.
>
> The choices this step waits on, each with the person's answer:
>
> - SAL-PL-74c: Should merge, give-up and other non-continue actions also take up the plan's current territory, as built?
>   Answer: Option a (cowtrix, 2026-12-23): "Keep as built: every action on a task uses the current territory". Leads to: After you narrow a plan's territory, a task merged later is held to the narrower territory, the same as a retry
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: SAL-PL-75b is built and ticked. After my last edit, only the Core test project had a run of the changed test. The full first-tier run finished with one failure, which I fixed and re-ran. I made two small doc edits after that run and did not re-run.  What the run showed: - `DeskStandingTests` lists the Desk's tools in full, so I added `no_action_needed` to its list. It passes now. - All other first-tier projects passed. - The new tests are in `tests/Salon.Engine.Tests/DeskActFollowUpTests.cs` and pass. They cover each case you listed, plus `ActCause` for each cause, a held word, the person's word and a task report alone.  What changed: - **Tool and constants:** `Desk.NoActionNeeded` is in `Desk.Tools`, with the `Desk.ActWarning()` helper. `McpToolServer` declares the tool with one `why` parameter. - **`ActCause()`:** it is on `DeskRoom` and returns escalation, then gate, then Specialist, otherwise null. It returns null for held keys, a task report alone and the person's word. - **Tool handler:** `DeskTools` serves `no_action_needed`. It refuses an empty line, a line over `Escalations.LineLimit`, or no open turn. The wrong-arity refusal lists it. - **Host:** `RunTurnAsync` takes `needsAct`. The answer goes on `TurnStarted.Cause`, including on the lost-session retry. - **Follow-up:** after a successful turn, if `ActGap` is set and its turn is the one just given, the host appends `ActNudged`, then says the warning as salon, then gives one `Nudge` turn. `Record` and `RecordIf` refuse `ActNudged`. - **Text and wiring:** the warning is the new template `act-warning.md`, with your exact words. `desk.md` has the one line on `no_action_needed`. `Program.cs` passes `needsAct: room.ActCause`. - **Docs:** `server.md` and `SAL-CN-3-escalation.md` are updated as asked.  Three things you might not expect: - **When `needsAct` is asked:** it is asked only when the person has said nothing pending, like `wakes`. A turn on the person's own words never gets a cause. - **Tool name in the template:** the warning template takes the tool name as `{{noActionNeeded}}`, filled from `Desk.NoActionNeeded`, like the other Desk texts. The rendered words are exactly yours. - **Failed-turn test:** a failed first turn is retried by the existing lost-session path, so that test checks that no `ActNudged` or `Nudge` turn appears. It does not check that exactly one turn ran.  I added no packages or project references. | 137573 | 4a1c1630 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: ActCause's plan: key branch has no test   `The_cause_of_a_turn_is_by_what_salon_has_to_tell` in tests/Salon.Engine.Tests/DeskActFollowUpTests.cs reaches `Escalation` only through `Desk.EscalationsDue`, from a task that broke. Nothing tests the other way in, an `OwnerTold` key that begins `plan:` and passes `Owner.Waits`. The order between gate and Specialist is not tested either; only escalation before Specialist is. The code in DeskRoom.ActCause is right on both, but no test would catch a break there. - follow-up: Rerun test would pass without the host's new code   `A_rerun_after_the_warning_was_written_does_not_warn_again` writes `ActNudged` and the warning, then runs with `needsAct: () => null`. The fold (SAL-PL-75a) clears `ActGap` on `ActNudged`, so the test passes even with no follow-up code in ConversationHost at all. It does not check that `ActNudged` is written before the warning. That order is held only by the comment in RunTurnAsync. Checking it would need a way to inject a crash between the two appends. - follow-up: Two doc lines run past the wrap width   In docs/salon/manual/server.md, the line "turn is never warned of later. What counts as a way to act is only `WaysToAct.Offers`. The Desk may instead call `no_action_needed`" is longer than the lines around it. In docs/salon/concepts/SAL-CN-3-escalation.md, the line that ends "...in place of offering a way to act. Each passing is recorded in the plan's log, and `salon plan show` says what is" is too. Both should be rewrapped to match. | 103254 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `637FD942B5E592EA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,224 tests passed

## Tool calls

- implement attempt 1: `read_file` 19, `search_files` 17, `list_files` 1, `build` 1, `test` 3, `plan_step` 1, 4 refused
- review attempt 1: `read_file` 4, `search_files` 2, `test` 1, 1 refused

## Friction

- refused: implement attempt 1: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: ActCause's plan: key branch has no test   `The_cause_of_a_turn_is_by_what_salon_has_to_tell` in tests/Salon.Engine.Tests/DeskActFollowUpTests.cs reaches `Escalation` only through `Desk.EscalationsDue`, from a task that broke. Nothing tests the other way in, an `OwnerTold` key that begins `plan:` and passes `Owner.Waits`. The order between gate and Specialist is not tested either; only escalation before Specialist is. The code in DeskRoom.ActCause is right on both, but no test would catch a break there. - follow-up: Rerun test would pass without the host's new code   `A_rerun_after_the_warning_was_written_does_not_warn_again` writes `ActNudged` and the warning, then runs with `needsAct: () => null`. The fold (SAL-PL-75a) clears `ActGap` on `ActNudged`, so the test passes even with no follow-up code in ConversationHost at all. It does not check that `ActNudged` is written before the warning. That order is held only by the comment in RunTurnAsync. Checking it would need a way to inject a crash between the two appends. - follow-up: Two doc lines run past the wrap width   In docs/salon/manual/server.md, the line "turn is never warned of later. What counts as a way to act is only `WaysToAct.Offers`. The Desk may instead call `no_action_needed`" is longer than the lines around it. In docs/salon/concepts/SAL-CN-3-escalation.md, the line that ends "...in place of offering a way to act. Each passing is recorded in the plan's log, and `salon plan show` says what is" is too. Both should be rewrapped to match."

## Files reported changed

- `docs/salon/concepts/SAL-CN-3-escalation.md`
- `docs/salon/manual/server.md`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Texts/act-warning.md`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Engine/ConversationHost.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Core.Tests/DeskTests.cs`
- `tests/Salon.Engine.Tests/DeskActFollowUpTests.cs`
