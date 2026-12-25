---
task: 20261225-0029-reviewed
address: SAL-TK-834
workflow: reviewed
steps: SAL-PL-81a
stopped: reviewed
started: 2026-12-24T13:29:21Z
ended: 2026-12-24T14:07:38Z
branch: sal/tk-834
base: 86c8bd93a3c915da5447e63b3ad42e2e9c298fa5
tokens: 257912
by-model: claude-opus-5-6=66319, claude-sonnet-5-6=125274
budget: 0
---

# Task 20261225-0029-reviewed

## Task

> Goal: a choice asked at a plan's gate carries the time at which the gate's choices were recorded, open or answered, so that a later step (`SAL-PL-81b`) can order the gate's message by it. Today an open plan choice has the default time, and an answered one the time of its answer. Only the time and, in the made-up world, the `Belongs` words change here. No drawing, grouping or order changes in this step.
>
> Starting files (a start, no limit on where to look):
> - `src/Salon.Core/PlanView.cs`: `LandingOf` already reads the `GateQuoted` record (`state.ShownAt(landing)`), whose `At` is the time wanted. `PlanLandingView` gets a property for it, null where there is no record. `PlanLandingView.Same` compares the record's remaining properties by equality, so the new one is compared with no more work.
> - `src/Salon.UI/QuestionWidgets.cs`: `Of(PlanChoiceView, Address)` sets the widget's time to `answer?.At ?? default`. It is to take the gate's time where the choice is a gate's.
> - `src/Salon.Host/DeskFeed.cs`: `Conversation` builds the owner's choices in three lists (`plan.Choices`, `plan.Landing.Choices`, `plan.EndedChoices`) through `Asking`, with the `Belongs` words of each.
> - `src/Salon.Mock/MockWorld.cs`: `Conversation` joins the same three lists into one and gives no `Belongs`. `AddPlan` makes the `PlanLandingView` of a plan at a gate; `AskingAtGate`, `Found` and `AnswerChoiceAsync` change it with `with`, so a time set on the landing survives an answer.
> - `src/Salon.Core/PlanRun.cs`, read only (outside the territory): `ShownAt` and its comment say which record counts for a landing.
>
> Settled:
> - The time comes from the record `ShownAt` gives. A gate recorded again, such as after new checks, takes the new record's time. That is wanted. An answer never changes it.
> - A choice written away from a gate (`plan.Choices`) keeps today's rule: the time of its answer, and the default value, which means unknown, while open. Never fill an unknown time with the current time.
> - `plan.EndedChoices` keep today's time and today's words ("Choice n of ..."): once a plan has ended there is no `PlanLandingView` to take a time from. If you see that this makes an answered gate choice change its time when the plan lands, say so in your closing account, and do not widen the step for it.
> - In the made-up world the gate's time is a fixed one, as `MockWorld.Start` is, and not `Now`, which moves as the world plays. `SAL-PL-81c` will set it for its own scene, so leave it settable on the landing, as `ShownAs` allows. `Scenes.cs` is not changed here.
> - The `Belongs` words in the made-up world are those of `DeskFeed`: "Gate b of DEM-PL-2" for a gate's choice, "Choice c of DEM-PL-2" for one away from a gate and for an ended one.
>
> Tests, in `tests/Salon.Host.Tests/PlanOwnerHostTests.cs`, class `PlanOwnerFeedTests`:
> - Copy the shape of `An_action_stands_beside_the_last_message_of_its_turn_and_those_of_one_turn_stack`, and use the class's `Feed()` and `Node`. The class's document has no choice, so the test needs one written `{at b; choice, unawaited}`; the constant `AtGate` of `PlanChoiceChatTests.cs` shows such a document.
> - To put the plan at its gate without running a task, copy `GateSourceFeedTests.cs`: it appends a `GateQuoted` and then a `LandingChecked` to a `PlanLog` at the tip of `tst/pl-1`. Give `GateQuoted` its `Choices`. Append with a clock of the test's own, so that the record's time is known and differs from the answer's.
> - Faults to catch: an open gate choice that reaches the conversation with no time or with a time that is not the record's; and a gate choice whose time changes once a `ChoiceAnswered` with a later time is recorded. The answer counts only where its `Choice` fits the one the gate shows (`PlanState.AnswerTo`).
> - These are first-tier tests: no process, no real git, no sleeping.
>
> `tests/Salon.UI.Tests/PlanChoiceBarTests.cs` opens the scene `gate-asks`, whose choices now have a time and `Belongs` words. Run it with the other tests of `tests/Salon.UI.Tests` that show a plan's choices. If one fails only because it asserted the missing time or words, correct it and say so.
>
> Done when: the new tests pass and fail without the change, the repository's build and first-tier tests pass, and the five files the step lists are the only ones changed, apart from a test corrected as above.
>
> The step's line, as the user approved it: **A gate's choices say when and where.** `PlanLandingView` in `src/Salon.Core/PlanView.cs` defines the time at which the gate's choices were recorded, from the `GateQuoted` record that `LandingOf` already reads. `QuestionWidgets.Of(PlanChoiceView)` uses that time for every choice of a gate, open or answered, and `src/Salon.Host/DeskFeed.cs` passes it; a choice written away from a gate has the time of its answer, and none while open, as today. `src/Salon.Mock/MockWorld.cs` passes the gate's time too, and gives a plan's choices the same `Belongs` words as `DeskFeed` gives them ("Choice c of DEM-PL-2", "Gate b of DEM-PL-2"), so that a made-up conversation shows what a real one shows. A test of the first tier, copying the nearest test of an owner's conversation in `tests/Salon.Host.Tests/PlanOwnerHostTests.cs`, catches an open gate choice that reaches the person with no time or with a made-up one, and a gate's choice whose time changes when it is answered, which would move the gate's message.
>
> This is step SAL-PL-81a of the plan in docs/salon/plans/SAL-PL-81-actions-inline-in-their-messages.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A gate's choices now carry the time the gate's choices were recorded, whether open or answered, so answering one no longer changes its time. I've ticked `SAL-PL-81a`.  **What changed** - `PlanLandingView` has a new `QuotedAt`, taken from the `GateQuoted` record that `LandingOf` already reads. It is null where there is no record. - `QuestionWidgets.Of(PlanChoiceView, Address)` takes an optional gate time. A choice away from a gate keeps its old rule: the answer's time, or unknown while open. - `DeskFeed` passes the gate's time. - `MockWorld` passes a fixed gate time (`Start`), which a scene can set differently. It also gives plan choices the same `Belongs` words as `DeskFeed`. - I added one first-tier test to `PlanOwnerFeedTests`. To support it, I added an at-gate choice to that class's plan document.  Only the step's five listed files changed, plus the tick in the plan's document. No other test needed correcting.  **Checks** - The build passes. - The plan-choice and related test classes I selected pass. - With the `DeskFeed` change undone, the new test fails: it gets the default time instead of the recorded one. I then restored the change and re-ran.  **A time that still changes:** once a plan has landed or been declined, an answered gate choice moves from the gate's time to its answer's time. An unanswered one falls back to unknown. Its words also change from "Gate b of …" to "Choice n of …". This is because ended choices have no landing to take a time from. I left it as the task asked, but `SAL-PL-81b`, which orders by this time, will see the gate's message change when the plan ends.  **Not verified:** I didn't run the whole first tier, which the workflow's checks do next. I also didn't look at the made-up page in a browser. | 125274 | cf4aa3bb |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: A gate's choice changes time and words when its plan ends   Once a plan has landed or been declined, PlanView.Of gives no Landing, so the gate's choice comes through plan.EndedChoices. Its time then goes from the gate's recorded time to its answer's time, or to unknown if it was not answered, and its words go from "Gate b of ..." to "Choice n of ...". The task settled that this step leaves it so. SAL-PL-81b groups by those words and orders by that time, so a gate's message will split and move when the plan ends. Whoever takes SAL-PL-81b should decide whether that is wanted. - unverified: The made-up world's Belongs words were not seen drawn   In the scene gate-asks, opened from the plan DEM-PL-1 at width 1280, the open choices of the gate show the fixed gate time (20:00:00 local, which is MockWorld.Start). That scene's conversation is not in rows, so its Belongs words are not drawn. I compared them with DeskFeed's by reading MockWorld.Conversation: the three lists, their order and their words are the same. No test asserts them in the made-up world. | 132638 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,378 tests passed

## Tool calls

- implement attempt 1: `read_file` 11, `search_files` 16, `build` 2, `test` 3, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 7, `search_files` 10, `test` 1, `build` 1, `look` 5

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 28 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: A gate's choice changes time and words when its plan ends   Once a plan has landed or been declined, PlanView.Of gives no Landing, so the gate's choice comes through plan.EndedChoices. Its time then goes from the gate's recorded time to its answer's time, or to unknown if it was not answered, and its words go from "Gate b of ..." to "Choice n of ...". The task settled that this step leaves it so. SAL-PL-81b groups by those words and orders by that time, so a gate's message will split and move when the plan ends. Whoever takes SAL-PL-81b should decide whether that is wanted. - unverified: The made-up world's Belongs words were not seen drawn   In the scene gate-asks, opened from the plan DEM-PL-1 at width 1280, the open choices of the gate show the fixed gate time (20:00:00 local, which is MockWorld.Start). That scene's conversation is not in rows, so its Belongs words are not drawn. I compared them with DeskFeed's by reading MockWorld.Conversation: the three lists, their order and their words are the same. No test asserts them in the made-up world."

## Files reported changed

- `src/Salon.Core/PlanView.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.UI/QuestionWidgets.cs`
- `tests/Salon.Host.Tests/PlanOwnerHostTests.cs`
