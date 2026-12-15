---
task: 20261215-1848-reviewed
address: SAL-TK-430
workflow: reviewed
steps: SAL-PL-32n
stopped: reviewed
started: 2026-12-15T07:48:33Z
ended: 2026-12-15T08:17:11Z
branch: sal/tk-430
base: 3f91c9145614fd0587f3f450cc0db71ee94909e0
tokens: 473924
by-model: claude-opus-5-5=89270, claude-sonnet-5-5=295384
budget: 0
---

# Task 20261215-1848-reviewed

## Task

> **Escalations without commands.** Read the plan document (`docs/salon/plans/SAL-PL-32-drawn-reports-and-one-toolbar.md`) and `docs/salon/styles/language.md` first. Build on 32m's suggested act (a report names one act with an amount and a reason; refused: Decline, Revert, zero or below, above the budget, a reason over 120 characters; drawn as the toolbar's own button only where the toolbar still offers it) and reuse its parts: no second kind of suggestion and no second button.
>
> **Where:** `src/Salon.Core/Escalations.cs` (what an escalation is, how it is built from the logs), `Salon.Tools.Mcp/McpToolServer.cs` (the `pass_up` tool), `Salon.Engine/OwnerRoom.cs` and `DeskRoom.cs` (what serves it), `Salon.Core/Events.cs` (`PassedUp`), `Conversation.cs`, `Desk.cs`, `Salon.Core/Texts/owner.md`, `owner-tool-pass-up.md`, `desk.md`, and the column's `Escalated` fragment in `Salon.UI/World/WorldColumn.razor`.
>
> **What is wanted**
> - `pass_up` takes a title (short; refuse one too long, as a finding's title is refused beyond 60 characters) and may take a suggested act, with an amount where it is a budget act, under the rules 32m set (same refusals, and a reason of at most 120 characters). Its present arguments keep working, and old escalations and old logs still read: an escalation with no title is drawn from what it has, as before, and is still drawn.
> - The texts for the owner and the Desk say to suggest an act and not to tell the person to run a command (no `salon …` line in an escalation's words), and to say only what differs this time.
> - An escalation is drawn with title, holder and the suggested button (the toolbar's own act, with its question before acting), with the full text folded away behind the title (`LongText`, which must open). A suggestion the toolbar no longer offers is not drawn.
> - A plan out of budget offers the agent's suggested amount where one was given, and salon's own amount (a quarter of its budget, or what brings the budget past what is used, whichever is more) otherwise.
> - `docs/salon/design.md`, `docs/salon/manual/page.md` and `docs/salon/concepts/SAL-CN-3-escalation.md` say what `pass_up` takes and what is shown.
>
> **Done when**
> - A mock scene (`src/Salon.Mock/Scenes.cs`) shows an escalation from before and one with a suggestion; you have looked at it in light, dark and below 640px.
> - Tests catch an old escalation that is no longer drawn; also a refused title, a refused act, and a suggestion that does more than the toolbar's act.
> - The build and the whole test run pass.
> - The `owner` and `desk` cases of `salon eval probes` show whether escalations say less than before; keep them working (`Cases/owner/mend/feed-refused.case.json` uses `pass_up`). If you cannot run them, say so plainly in your account; do not claim a result.
>
> Write nothing outside `src/**`, `tests/**`, `docs/salon/README.md`, `docs/salon/design.md`, `docs/salon/manual/**`, `docs/salon/concepts/**` and `docs/salon/styles/**`.
>
> The step's line, as the user approved it: **Escalations without commands.** `pass_up` takes a title and may take a suggested act (`Escalations.cs`), and the texts for the owner and the Desk say to suggest an act and not to tell the person to run a command. An escalation is drawn with title, holder and suggested button, and the full text folded. A plan out of budget offers the agent's suggested amount where one was given, and salon's own amount otherwise. `docs/salon/design.md`, `manual/page.md` and `docs/salon/concepts/SAL-CN-3-escalation.md`, which says what `pass_up` takes and what is shown, say so. A mock scene shows an escalation from before and one with a suggestion, looked at in light, dark and below 640px. Tests catch an old escalation that is no longer drawn. The `owner` and `desk` eval cases show whether escalations say less than before.
>
> This is step SAL-PL-32n of the plan in docs/salon/plans/SAL-PL-32-drawn-reports-and-one-toolbar.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built 32n and ticked it. The build and the whole test run pass, but I could not run the `owner` and `desk` eval cases of `salon eval probes`, so I claim no result for them.  **What I did** - **`pass_up`:**   - **Arguments:** It takes an optional `title` and a suggested act `{act, amount, reason}` as its third argument. Old `[about, line]` calls still work.   - **Refusals:** A title over 60 characters is refused. So are decline, revert, an amount of zero or below, an amount above the budget, and a reason over 120 characters.   - **Carried:** The title and act travel from owner to Desk to person and are written to the plan log. Old escalations and logs read with an empty title and no suggestion, and are drawn as before. - **Texts:** The owner and Desk texts say to suggest an act, write no `salon …` command and say only what differs this time. - **Page:**   - **Title and text:** An escalation that waits on the person shows its title, or its kind if it has none. The full text opens from a "Details" button.   - **Suggested button:** The suggested act is drawn as the toolbar's own button, only where the toolbar still offers it.   - **Budget amount:** A plan out of budget offers the suggested amount, or else salon's own. - **Mock:** A new scene `escalations` shows an old escalation and one with a title and suggestion. I looked at it in light, dark and at 500px wide. - **Tests:** I added tests for:   - a refused title and each refused act;   - an old two-argument call;   - an old escalation drawn as before;   - a suggestion the toolbar does not offer, or an escalation held by the Desk, not drawn;   - the suggested and the own budget amounts. - **Docs:** I updated `design.md`, `manual/page.md` and `SAL-CN-3-escalation.md`.  **Left undone** - The owner's `salon plan budget` and `salon plan recheck` wording in `Owner.cs` still tells the owner to run a command. Existing tests assert that wording (`PlanBudgetTests`, `PlanRecheckTests`), and I did not rewrite them. The new `pass_up` text does say not to write commands.  **Could not verify** - I have no shell, so I could not run `salon eval probes`. `Cases/owner/mend/feed-refused.case.json` still passes `pass_up` two arguments, which the old call form accepts.  I added no packages or project references. | 264795 | 3f415b8d |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: The budget escalation's own text still names a command   `src/Salon.Core/Owner.cs:203` writes the plan-out-of-budget escalation's text as "Raising it is the user's to do, with `salon plan budget`", and `Owner.cs:190` (Recheck) writes "with `salon plan recheck …`". That text is the escalation's `Text`. Since this change it sits behind the new Details button in the column, right beside the Add button that does the same act. It is also what the owner is given, so the owner is led to repeat the command, which the new texts forbid. The task is "Escalations without commands". The author left this undone because `PlanBudgetTests` and `PlanRecheckTests` assert the wording, but those tests are under `tests/**`, inside the territory. Say that the person raises the budget, or runs the check again, from the plan's page with no command, and change the tests' expectations to match. - to fix: No test presses a plan's suggested button   The task's Done-when asks for tests that catch "a suggestion that does more than the toolbar's act". 32m's `SuggestedActTests` press only a task's Toolbar. This change adds a new path for a plan's suggested act: the `Only` filter in `PlanActs` and `Raised` in `Toolbar.razor:240-268`, drawn from `WorldColumn.Suggested`. None of the new `PlanColumnTests` press it. They read labels only. Add a test that presses the escalation's suggested "Add 25,000" in `.escalations` and asserts that the plan's moves got exactly one raise of 25,000 and nothing else. - unverified: owner and desk eval probes not run   The author had no shell and could not run `salon eval probes`, so nothing shows whether escalations now say less than before. I could not run them either. `Cases/owner/mend/feed-refused.case.json` passes `pass_up` two arguments, and the two-argument form still works (`An_escalation_passed_up_with_two_arguments_has_no_title_and_no_suggestion`). - note: Scene looked at in dark at 600px; Details opens   I built and looked at `escalations` /plane?at=demo%2F%40plan%2FDEM-PL-1, dark, 600px wide. The old escalation is drawn with its kind name and its text inline. The new one shows its title, the "Waits on you" holder, the toolbar's "Add 25,000" with the reason, and Details, which opens a dialog with the full text. The main toolbar offers "Add 25,000" too. I did not look at it in light mode; the author did. The new `PlanColumnTests` use `.plan-moves .toolbar` for the main bar, which is separate from `.escalations`, so the suggested-amount test does test the main toolbar. | 134286 |  |
| implement | 2 | claude-sonnet-5-5 | passed: I fixed the two review findings. The selected tests pass: `PlanColumnTests`, `PlanBudgetTests`, `PlanRecheckTests` and the owner tests. I did not run the whole suite or a separate build. The `owner` and `desk` cases of `salon eval probes` were not run, because I have no shell, so I claim no result for them.  **What the work does** - **`pass_up`:**   - **Arguments:** It takes an optional `title` (refused over 60 characters) and a suggested act `{act, amount, reason}` as the third argument. Old `[about, line]` calls still work, and old escalations and logs read with no title and no suggestion.   - **Refusals:** The act is refused if it is decline or revert, if the amount is zero or below or above the budget, or if the reason is over 120 characters.   - **Carried:** The title and act pass from owner to Desk to person and are written to the plan log. - **Texts:** The owner and Desk texts say to suggest an act, write no `salon …` command and say only what differs this time. - **Page:**   - **Drawn:** An escalation waiting on the person is drawn with its title (or its kind if it has none), the holder, and the suggested act as the toolbar's own button with its reason. The button appears only where the toolbar still offers the act. The full text is behind a "Details" button.   - **Budget:** A plan out of budget offers the suggested amount, or salon's own (a quarter of the budget, or what brings it past what is used, whichever is more). - **Mock:** The `escalations` scene shows an old escalation and one with a suggestion. I looked at it in light, dark and narrow. The reviewer also looked in dark at 600px, and Details opens. - **Docs:** `design.md`, `manual/page.md` and `SAL-CN-3-escalation.md` say what `pass_up` takes and what is shown.  **Fixed this round** - **Command wording:** The plan-out-of-budget and recheck escalation texts in `src/Salon.Core/Owner.cs` no longer name a `salon plan …` command. They say it is the user's to do "from the plan's page". `PlanBudgetTests` and `PlanRecheckTests` now assert that wording and that no `salon plan` appears. - **Pressing the button:** A new `PlanColumnTests` test presses "Add 25,000" in `.escalations .suggested`. It asserts the plan's moves got exactly one `budget TST-PL-1 25000` and nothing else.  **Tests that cover the rest** - A refused title and each refused act. - An old two-argument call. - An old escalation still drawn. - A suggestion the toolbar does not offer, or one held by the Desk, not drawn. - The suggested and the own budget amounts.  **Not verified** - The eval probes. `Cases/owner/mend/feed-refused.case.json` passes `pass_up` two arguments, which still works (`An_escalation_passed_up_with_two_arguments_has_no_title_and_no_suggestion`).  I added no packages or project references. I ticked `SAL-PL-32n` in the last attempt. | 30589 | f06c985b |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - note: Budget and recheck texts no longer name a command   The earlier finding is fixed. `src/Salon.Core/Owner.cs:190` and `:203` now say the act is the user's to do "from the plan's page". The plan's toolbar does offer both acts there: Add, and Check again (`Toolbar.razor:406`). `PlanBudgetTests` and `PlanRecheckTests` assert the new wording and that no `salon plan` appears. Outside `plan.md`'s `salon plan check`, which is about a plan the agent writes and not about escalations, no `salon plan\|task\|desk` command is left in Core. - note: Pressing a plan's suggested button is now tested   The earlier finding is fixed. `PlanColumnTests.Pressing_the_suggested_button_of_an_escalation_does_what_the_toolbars_own_button_does_and_nothing_more` presses "Add 25,000" in `.escalations .suggested`. It asserts that the moves got exactly `budget TST-PL-1 25000`. I ran `PlanColumnTests`, `PlanBudgetTests`, `PlanRecheckTests` and `SuggestedActTests`: all 149 passed. - unverified: Owner and desk eval probes not run   Neither the author nor I could run `salon eval probes`, because neither of us has a shell. Nothing shows yet whether escalations now say less than before. The two-argument `pass_up` call that `Cases/owner/mend/feed-refused.case.json` uses still works: a test covers it. | 44254 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `FE8F27E3F646A1DC`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,646 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,647 tests passed

## Tool calls

- implement attempt 1: `build` 1, `look` 4, `test` 4, `plan_step` 1
- review attempt 1: `build` 1, `look` 1
- implement attempt 2: `test` 1
- review attempt 2: `test` 1

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- review finding: review attempt 2: passed with findings: "- note: Budget and recheck texts no longer name a command   The earlier finding is fixed. `src/Salon.Core/Owner.cs:190` and `:203` now say the act is the user's to do "from the plan's page". The plan's toolbar does offer both acts there: Add, and Check again (`Toolbar.razor:406`). `PlanBudgetTests` and `PlanRecheckTests` assert the new wording and that no `salon plan` appears. Outside `plan.md`'s `salon plan check`, which is about a plan the agent writes and not about escalations, no `salon plan|task|desk` command is left in Core. - note: Pressing a plan's suggested button is now tested   The earlier finding is fixed. `PlanColumnTests.Pressing_the_suggested_button_of_an_escalation_does_what_the_toolbars_own_button_does_and_nothing_more` presses "Add 25,000" in `.escalations .suggested`. It asserts that the moves got exactly `budget TST-PL-1 25000`. I ran `PlanColumnTests`, `PlanBudgetTests`, `PlanRecheckTests` and `SuggestedActTests`: all 149 passed. - unverified: Owner and desk eval probes not run   Neither the author nor I could run `salon eval probes`, because neither of us has a shell. Nothing shows yet whether escalations now say less than before. The two-argument `pass_up` call that `Cases/owner/mend/feed-refused.case.json` uses still works: a test covers it."

## Files reported changed

- `docs/salon/concepts/SAL-CN-3-escalation.md`
- `docs/salon/design.md`
- `docs/salon/manual/page.md`
- `src/Salon.Core/Conversation.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Escalations.cs`
- `src/Salon.Core/Owner.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Core/Texts/owner-tool-pass-up.md`
- `src/Salon.Core/Texts/pass-up-suggest.md`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/OwnerRoom.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `src/Salon.UI/Components/Toolbar.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `tests/Salon.Engine.Tests/EscalationTests.cs`
- `tests/Salon.Engine.Tests/PlanBudgetTests.cs`
- `tests/Salon.Engine.Tests/PlanRecheckTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
