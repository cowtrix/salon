---
task: 20261228-2155-plan
address: SAL-TK-1106
workflow: plan
stopped: gate
started: 2026-12-28T10:55:21Z
ended: 2026-12-28T11:33:20Z
branch: sal/tk-1106
base: f1213f1247f1c7edb062b2e32ba86ed4a5a58e10
tokens: 1349077
by-model: claude-opus-5-6=370709, claude-sonnet-5-6=607659
budget: 0
---

# Task 20261228-2155-plan

## Task

> Write a plan that lets a repository's Desk put a button in its conversation for two things that wait on the person and that it can only describe in prose today:
>
> 1. A plan's landing that waits at a gate: Approve.
> 2. A `human` step of a plan that the person is to finish: Complete step.
>
> Why. On 2026-12-28 the Desk advised the person to approve the landing of SAL-PL-100 at gate b, and to press Complete step on SAL-PL-90j after a test failure. It could offer neither act. The person said: "Let's note the friction here. You should be able to present a widget for both scenarios I think."
>
> What the code does today, and where to start
> - `src/Salon.Engine/DeskRoom.cs`, `PassUp`: `pass_up` finds the matter with `PlanEscalations.Named`, so it takes only a plan's escalations, such as `SAL-PL-98/budget` or `SAL-PL-90/failed-j`. `SAL-PL-100/b` was refused with "names nothing salon has told you of that still waits on you".
> - `src/Salon.Core/Escalations.cs`, `DeskNews`: tells the Desk, as news and not as an escalation, that a plan "waits at gate ... for the user to approve its landing".
> - `src/Salon.Core/AgentReports.cs`, `Suggestible`: the acts an agent may suggest. "approve" is there; there is no act for Complete step.
> - `src/Salon.UI/Acts.cs`, `OfSuggestion`: turns the name of a suggested act into the toolbar's act.
> - `src/Salon.UI/World/Widgets/EscalationView.razor`: draws a suggested act as the toolbar's own button, for a task or for a plan. It passes the toolbar no step.
> - `src/Salon.Core/Conversation.cs`, `WaysToAct.Offers`: a pass-up counts as a way to act only where it carries a suggestion. The Desk's pass-up of SAL-PL-90j carried none, because no act fitted.
>
> Settled
> - The person presses and salon acts. The Desk gets no power to approve a landing or to complete a step.
> - The button is the toolbar's own act, with the same checks and refusals. A press approves only the landing that the item showed: where another waits by then, it is refused as the toolbar refuses it (`docs/salon/manual/page.md`, the bullets on the toolbar of a plan and its steps).
> - Decline, Revert and Drop step are never offered this way.
>
> For the plan to settle, with the person where it is theirs to say
> - Whether the Desk offers these through `pass_up`, through another tool it has, or through a new one, and what it names the matter by.
> - Whether Complete step may be offered for any `human` step that waits on the person, or only for one with a failure that stands. The text beside the button should not lead the person to complete a step they have not tried.
> - What the item becomes once the landing is approved, sent back or replaced, or the step is completed, failed or dropped elsewhere.
> - What a paired phone may press, by the rules that hold for the toolbar there.
> - How the item leads to what a gate shows. SAL-PL-102 plans what the person sees in the column when a task or a landing waits for approval. This plan is about the item in the Desk's conversation: link to that place and do not repeat it.
> - Which of the Desk's standing text, the tool descriptions, the manual, the style guide and the mock scenes have to change.
>
> Keep it small: reuse the item and the toolbar that exist, and add no general system of widgets. Plans under way change some of the same files, above all SAL-PL-98 (`Conversation.cs`, `Escalations.cs`, `Desk.cs`). Read its document on its branch, and SAL-PL-102's, and have a step wait on the gate it needs where the same code changes.
>
> Done when the plan has steps that each fit one task, tests named for a button that acts on an outdated landing and for an item that stays open after its matter is settled, and a last step in which the person tries both buttons, on a computer and on a phone.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-6 (high) | asked: I wrote the plan for SAL-PL-103, but one rule in it waits on you: **choice 141**, which `human` steps the Desk may offer a Complete step button for. I suggested "any the toolbar would let you complete", because it covers the SAL-PL-90j case.  The plan is in `docs/salon/plans/SAL-PL-103-desk-offers-approve-and-complete-step.md`, with four steps:  - **a:** the Desk uses `pass_up` with the step's address, such as `SAL-PL-100b`, so no new tool is needed. This step waits for SAL-PL-98's gate h, which changes the same files. - **b:** the Desk's conversation shows an item with the toolbar's own button, with tests for an outdated landing and for an item left open after its matter is settled. - **c:** the gate that lands the work. - **d:** you try both buttons, on a computer and on a paired phone.  Choices of mine you might want to change:  - **No extra count or phone notice:** the plan's gate or step already shows the wait. - **Possible double item:** a failed step may show both its escalation and the new item with the button. - **Approve acts on one press,** as it does on the toolbar.  That last one shows a mismatch in what exists now. `layout.md` says an escalation's suggested act "asks before it acts", but from reading the code, a suggested Approve acts straight away. I haven't tried it, and the plan doesn't fix it.  I couldn't run `salon plan check`. I also read the SAL-PL-98 and SAL-PL-102 plans from this checkout, not from their branches. | 276923 | 3405d74b |
| plan | 2 | claude-sonnet-5-6 (high) | passed: The plan for SAL-PL-103 is written, with your answer to choice 141 recorded: the Desk may offer Complete step for any `human` step the toolbar would let you complete, tried or not, failed or not. Nothing else waits on you before review. It is in `docs/salon/plans/SAL-PL-103-desk-offers-approve-and-complete-step.md`, and no code is changed.  **Steps** - **a:** The Desk uses `pass_up` with a step's address, such as `SAL-PL-100b` or `SAL-PL-90j`, so it needs no new tool. It waits for SAL-PL-98's gate h, which changes the same files. - **b:** The Desk's conversation shows an item with the toolbar's own button. It has tests for a button acting on an outdated landing and for an item left open after its matter is settled. A Complete step item also shows the step's text, any standing failure, and that you should press only once you've tried the step. - **c:** The gate that lands the work. - **d:** You try both buttons, on a computer and on a paired phone.  **Choices I made that you might change** - **No extra count or phone notice:** the plan's gate or step already shows the wait. - **Possible double item:** a failed step may show both its escalation and the new item with the button. - **One press for Approve,** as on the toolbar. Complete step opens a note field first. - **SAL-PL-102:** the item's "Details" leads to what the gate shows in the column, and the plan doesn't wait on SAL-PL-102.  **Existing mismatch, not fixed by this plan:** `docs/salon/styles/layout.md` says an escalation's suggested act "asks before it acts". From reading the code, a suggested Approve of a plan's landing acts on one press. I haven't tried it on the page.  **Not verified** - `salon plan check` hasn't run; the workflow's `check` step runs it next. - I read the SAL-PL-98 and SAL-PL-102 plans from this worktree, not from their branches as the task asked. If SAL-PL-98's branch has relettered its steps, the wait on gate h needs changing. | 103440 | b8a30106 |
| check | 1 | driver | failed: check failed: plans | 0 |  |
| plan | 3 | claude-sonnet-5-6 (high) | passed: The plan for SAL-PL-103 is written and now deals with the file overlaps the `plans` check refused. It is in `docs/salon/plans/SAL-PL-103-desk-offers-approve-and-complete-step.md`, and no code is changed. Your answer to choice 141 is recorded: the Desk may offer Complete step for any `human` step the toolbar would let you complete, tried or not, failed or not. Nothing waits on you before review.  **Steps** - **a:** The Desk uses `pass_up` with a step's address, such as `SAL-PL-100b` or `SAL-PL-90j`, so it needs no new tool. It waits for SAL-PL-98's gate h, which changes the same code. - **b:** The Desk's conversation shows an item with the toolbar's own button. It has tests for a button acting on an outdated landing and for an item left open after its matter is settled. A Complete step item also shows the step's text, any standing failure, and that you should press only once you've tried the step. - **c:** The gate that lands the work. - **d:** You try both buttons, on a computer and on a paired phone.  **What changed since the last attempt** - Steps a and b list some of the same files as open steps in other plans. Each now has a `Same file:` item saying why they can share them. - I added no new waits, because those other steps change different behaviour. The plan's "The author's choices" says so.  **Choices I made that you might change** - **No extra count or phone notice:** the plan's gate or step already shows the wait. - **Possible double item:** a failed step may show both its escalation and the new item with the button. - **One press for Approve,** as on the toolbar. Complete step opens a note field first. - **SAL-PL-102:** the item's "Details" leads to what the gate shows in the column, and the plan doesn't wait on SAL-PL-102.  **Existing mismatch, not fixed by this plan:** `docs/salon/styles/layout.md` says an escalation's suggested act asks before it acts. From reading the code, a suggested Approve of a plan's landing acts on one press. I haven't tried it on the page.  **Not verified** - I couldn't run `salon plan check`; the workflow's `check` step runs it next. The last check output was cut in the middle, so I didn't see all 35 refusals. Those I saw were all file overlaps on steps a and b. - I read the SAL-PL-98 and SAL-PL-102 plans from this worktree, not from their branches as the task asked. If SAL-PL-98's branch has relettered its steps, the wait on gate h needs changing. - A board post says SAL-PL-96 landed at gate g, but this worktree still shows its steps d to f as unticked. | 145778 | e70ce79d |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: SAL-PL-103b breaks the closed bar's count rule   Step SAL-PL-103b makes the Desk's offer an open item of the command bar and says: "An offer adds nothing to a count of what waits and sends no phone notice (`WaitsHere`)." The rule in `docs/salon/styles/layout.md`, lines 154-155, says: "The closed bar always shows the count of the listener's open items, also while a command is typed." `CommandBar.razor` takes that count from `OpenWidgets`, which counts by `WaitsHere`, so with the Desk as listener an open offer would be missing from the count. The step names two changes to `layout.md` (the new item under "what an agent asks", and the line on an escalation's suggested act). It neither changes the count's line nor says that the step departs from it. The one exception that `layout.md` states, at lines 152-153, is for a task's or a plan's matter that a Specialist passed up, and does not cover the Desk's offer.      The mend: in SAL-PL-103b, name this rule and have the step change its line in `layout.md`, to say that a Desk's offer is not counted because the plan's gate or step already shows the wait. SAL-PL-98d does the same for advice: it names the count's line and changes it in the step. SAL-PL-103 waits on SAL-PL-98h, so the change builds on the line as SAL-PL-98d leaves it. - unverified: SAL-PL-98h was not checked on its own branch   The plan waits on SAL-PL-98h. I read the documents of SAL-PL-98 and SAL-PL-102 only as they stand in this worktree, not on their plans' branches. To check, open SAL-PL-98's page in salon and look at step h: it should be the gate that lands SAL-PL-98d's change to the pending items. - unverified: `Same file:` items were not checked in full   The `Same file:` items of SAL-PL-103a and SAL-PL-103b say that no open step of the other plans they list changes `pass_up`, the Desk's items, or what the toolbar's Approve and Complete step do. I did not compare that with every step listed. To check, search the open plans in `docs/salon/plans/` for `pass_up`, `EscalationView` and `Toolbar`: apart from SAL-PL-98's steps, no open step should change them. | 372240 |  |
| plan | 4 | claude-sonnet-5-6 (high) | passed: The plan for SAL-PL-103 is written, and the point the review raised is fixed. It's in `docs/salon/plans/SAL-PL-103-desk-offers-approve-and-complete-step.md`, and no code is changed. Nothing waits on you before the check and review.  **Steps** - **SAL-PL-103a:** The Desk uses `pass_up` with a step's address, such as `SAL-PL-100b` or `SAL-PL-90j`, so it needs no new tool. It waits for SAL-PL-98's gate h, which changes the same code. - **SAL-PL-103b:** The Desk's conversation shows an item with the toolbar's own button. It has tests for a button acting on an outdated landing and for an item left open after its matter is settled. A Complete step item also shows the step's text, any standing failure, and that you should press only once you've tried the step. - **SAL-PL-103c:** The gate that lands the work. - **SAL-PL-103d:** You try both buttons, on a computer and on a paired phone.  Your answer to choice 141 is recorded: the Desk may offer Complete step for any `human` step the toolbar would let you complete, tried or not, failed or not.  **Changed since the last review** - `layout.md` says the closed bar always shows the count of the listener's open items, but the Desk's offer isn't meant to be counted. SAL-PL-103b now changes that line to leave the offer out. - It also changes the matching line on the markers above and below the list, since the same setting drives both.  **Choices I made that you might change** - **No extra count, marker or phone notice:** the plan's gate or step already shows the wait. - **Possible double item:** a failed step may show both its escalation and the new item with the button. - **One press for Approve,** as on the toolbar. Complete step opens a note field first. - **SAL-PL-102:** the item's "Details" leads to what the gate shows in the column, and the plan doesn't wait on SAL-PL-102. - **Shared files:** some files are also listed by open steps of other plans. Each step's `Same file:` item says why they can share them, so I added no waits for them. A search of the plans found no open step outside SAL-PL-98 that names `pass_up`, `EscalationView` or `Toolbar.razor`.  **Existing mismatch the plan doesn't fix:** `layout.md` says an escalation's suggested act asks before it acts. From reading the code, a suggested Approve of a plan's landing acts on one press. I haven't tried it on the page.  **Not verified** - I couldn't run `salon plan check`; the workflow's `check` step runs it next. - I read the SAL-PL-98 and SAL-PL-102 plans from this worktree, not from their branches as the task asked. If SAL-PL-98's steps have been relettered there, the wait on gate h needs changing. | 81518 | 4905bd1e |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: SAL-PL-98h read only in this worktree   SAL-PL-103a waits on SAL-PL-98h. In this worktree's copy of SAL-PL-98, h is the gate that lands SAL-PL-98d to SAL-PL-98g, so the wait is right. I did not read the copy on SAL-PL-98's own branch, where the plan may have changed since. The person can open SAL-PL-98's page and see that h is still that gate. - unverified: Same file items checked by search only   SAL-PL-103a and SAL-PL-103b say that no open step of another plan, apart from SAL-PL-98, changes pass_up, the Desk's items or the toolbar's Approve and Complete step. A search of the plans for pass_up, PassUp, Toolbar.razor, EscalationView and DeskFeed.cs found no open step that contradicts this. I read the steps of SAL-PL-102, but not every listed step of SAL-PL-85, SAL-PL-86, SAL-PL-96, SAL-PL-99, SAL-PL-100 and SAL-PL-101. If one does overlap, the cost is a merge conflict or a mend. | 369178 |  |

## Texts that judged

- review attempt 2: role `3E357EACC4702827`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `plans` exited 1
- check attempt 2: `plans` exited 0
- check attempt 3: `plans` exited 0

## Tool calls

- plan attempt 1: `search_files` 42, `list_files` 2, `read_board` 1, `read_file` 37, `plan_note` 1, 1 refused
- plan attempt 2: `list_files` 1, `read_file` 11, `search_files` 18, `plan_note` 1
- plan attempt 3: `search_files` 27, `list_files` 1, `read_file` 10, `plan_note` 1
- review attempt 1: `read_file` 20, `list_files` 2, `search_files` 25
- plan attempt 4: `list_files` 2, `search_files` 15, `read_file` 6, `plan_note` 1
- review attempt 2: `read_file` 16, `search_files` 21

## Session compressions

- plan attempt 1: 1
- review attempt 1: 1
- review attempt 2: 1

## Loops

- check back to plan, iteration 1
- review back to plan, iteration 1

## Friction

- refused: plan attempt 1: `read_file` refused once: "Give a path listed by list_files."
- review finding: review attempt 2: passed with findings: "- unverified: SAL-PL-98h read only in this worktree   SAL-PL-103a waits on SAL-PL-98h. In this worktree's copy of SAL-PL-98, h is the gate that lands SAL-PL-98d to SAL-PL-98g, so the wait is right. I did not read the copy on SAL-PL-98's own branch, where the plan may have changed since. The person can open SAL-PL-98's page and see that h is still that gate. - unverified: Same file items checked by search only   SAL-PL-103a and SAL-PL-103b say that no open step of another plan, apart from SAL-PL-98, changes pass_up, the Desk's items or the toolbar's Approve and Complete step. A search of the plans for pass_up, PassUp, Toolbar.razor, EscalationView and DeskFeed.cs found no open step that contradicts this. I read the steps of SAL-PL-102, but not every listed step of SAL-PL-85, SAL-PL-86, SAL-PL-96, SAL-PL-99, SAL-PL-100 and SAL-PL-101. If one does overlap, the cost is a merge conflict or a mend."

Said by agents, in their own words:

- plan attempt 3:
  > The `plans` check result sent back to the author is cut in the middle ("35 refused", about half shown), so I could not read which steps clash and had to rebuild the list from a dozen plan files. Showing every refusal of the plan under review, or one line per step with all its clashes, would have spared it.

## Files reported changed

- `docs/salon/plans/SAL-PL-103-desk-offers-approve-and-complete-step.md`
