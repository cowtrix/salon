---
task: 20261224-1117-reviewed
address: SAL-TK-794
workflow: reviewed
steps: SAL-PL-75c
stopped: reviewed
started: 2026-12-24T00:17:02Z
ended: 2026-12-24T00:27:56Z
branch: sal/tk-794
base: 3b8eb126c0f9023cc5fa63c31779b9e912a9919d
tokens: 179527
by-model: claude-opus-5-5=40226, claude-sonnet-5-5=99075
budget: 0
---

# Task 20261224-1117-reviewed

## Task

> Wanted: where salon warned a Desk reply that it gave the person no way to act, the page marks that reply in the command bar with how the warning ended. The model is already merged (step SAL-PL-75a). In `src/Salon.Core/Conversation.cs`, `ConversationState.ActOutcomes` holds one `ActOutcome(Turn, FollowUp, Outcome, Line)` for each warned turn, with `ActOutcomeKind` `Offered`, `Confirmed` (with the Desk's `Line`) or `Unanswered`, and null until the follow-up turn ends (about lines 344 to 386 and 775 to 803). A parallel step, SAL-PL-75b, writes these events from the engine. This step only reads them.
>
> Which reply is marked: the warned turn's last agent message (the last `Said` from the agent between that turn's `TurnStarted` and its `TurnFinished`). `Line` holds no turn number today. Where you need the reply's `Seq`, add it to `ActOutcome` in the fold (e.g. at `ActNudged`, take the last agent line), with a fold test in `tests/Salon.Core.Tests/ConversationTests.cs`, class `ConversationFoldTests`. Change nothing else of the fold.
>
> Starting files and members:
> - `src/Salon.UI/IWorldFeed.cs` line 6: give `WorldMessage` an optional init property `ActOutcome` (the outcome, and the Desk's line for `Confirmed`), beside `Evidence` (line 15). Use a small UI record, or the Core types if `Report` already does so (`MessageReport` is Core).
> - `src/Salon.Host/DeskFeed.cs` line 474: fill it the way `Evidence = EvidenceOf(line)` is filled (line 560), from `state.ActOutcomes`, on the warned reply only. Leave it null for `Offered` and for an unsettled outcome, or let the view draw nothing for those.
> - `src/Salon.UI/World/ConversationView.razor` lines 110 to 117: next to the `EvidenceView` buttons of a reply, draw a short tip. For `Confirmed`, the label is "No action needed", with the Desk's line behind it (a title or a disclosure, as the evidence buttons and `docs/salon/styles/layout.md` allow). For `Unanswered`, the label is "No action offered". For `Offered`, draw nothing. These labels are the person's words; use no others, and no "button" or "press". Add no sentence on the view, and draw nothing in the right-hand column. Add styles under `src/Salon.UI/wwwroot/` if needed.
> - `docs/salon/styles/layout.md`: under the rule "A conversation with an agent takes place in the command bar", add one line saying the mark sits on the reply, beside the evidence buttons. Add the same in `docs/salon/manual/page.md`, where the command bar's conversation is described.
> - `src/Salon.Mock/Scenes.cs`: the scene `escalation-chat` (line 193, built by `EscalationInChat`). Add a reply that was warned and confirmed, and one that was left unanswered. Then `look` at `/plane?at=demo%2F%40desk` of that scene at 1280 and at 640 pixels wide, and say in your last message what you saw.
>
> Tests:
> - Host: copy `tests/Salon.Host.Tests/DeskEvidencePageTests.cs`, `A_reply_has_a_button_for_what_was_read_and_still_opens_it_after_a_restart_and_a_further_attempt` (line 106). Its feed reads `feed.Conversation(Id)!.Items[..].Message`. Check that the warned reply carries `ActOutcome`, that `Confirmed` carries the line, and that other messages carry none.
> - UI (bUnit, in `tests/Salon.UI.Tests/`): copy the read-only theory `Only_a_found_account_has_evidence_on_the_plan_and_its_gate_also_where_the_page_only_reads` in `AskAboutLandingTests.cs` (line 174). Check these, for a page that acts and for one that only reads:
>   - a `Confirmed` reply shows "No action needed" and the Desk's line;
>   - an `Unanswered` reply shows "No action offered";
>   - an `Offered` reply, and a reply with no warning, show no tip.
>
> Settled: the two labels, the place (on the reply, beside the evidence buttons, in the command bar), and nothing drawn for `Offered`. Do not touch the engine, the Desk tools or the texts; step SAL-PL-75b does those.
>
> Done when `dotnet build` and the first tier pass with the new tests, and your last message says what the `look` showed at both widths. Start no git and no live provider.
>
> The step's line, as the user approved it: **Desk reply shows how its warning ended.** In `src/Salon.UI/IWorldFeed.cs`, `WorldMessage` gains an optional `ActOutcome` (the outcome, and the Desk's line for `Confirmed`); `src/Salon.Host/DeskFeed.cs` fills it from `ConversationState.ActOutcomes` on the Desk's reply that was warned. `src/Salon.UI/World/ConversationView.razor` draws it on that reply in the command bar, beside the evidence buttons of a reply, as a tip with the labels recorded under "Decided" (Question 234), "No action needed" with the Desk's line behind it and "No action offered", and nothing for `Offered`, because the way to act is in the conversation. The rule kept is "A conversation with an agent takes place in the command bar" of `docs/salon/styles/layout.md`; no sentence stands on the view and nothing is drawn in the right-hand column. The step adds a line to `layout.md` and to `docs/salon/manual/page.md` that says where the mark is. It adds a case to the scene `escalation-chat` of `src/Salon.Mock/Scenes.cs` and `look`s at the path `/plane?at=demo%2F%40desk` of that scene at the width of 1280 and of 640 pixels, and says in the last message what was seen. The step adds tests in `tests/Salon.UI.Tests/` and `tests/Salon.Host.Tests/`, copying a test of the evidence buttons: a reply whose warning ended `Confirmed` shows the Desk's line, one that ended `Unanswered` shows the other tip, one with no warning shows none, and a page that only reads shows the same.
>
> This is step SAL-PL-75c of the plan in docs/salon/plans/SAL-PL-75-desk-turns-end-with-an-act.md.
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
| implement | 1 | claude-sonnet-5-5 | passed: A Desk reply that was warned it left you no way to act now carries a mark in the command bar, beside its evidence buttons. `dotnet build` passes. I ran only the new tests plus the other tests in their classes (`ConversationFoldTests`, `DeskNotesFeedTests`, `DoneMessageInConversationTests`), and they pass. I did not run the whole first tier; the check step will.  - **Fold:** `ActOutcome` in `src/Salon.Core/Conversation.cs` gains `Reply`, the `Seq` of the warned turn's last agent message. It is set at `ActNudged` and is 0 if the turn said nothing. The `!well` branch built a fresh `ActOutcome` that would have dropped `Reply`, so it now uses `with`. Nothing else of the fold changed. - **Feed:** `WorldMessage` has an optional `ActOutcome`, a small UI record `MessageActOutcome(Outcome, Line)`. `DeskFeed` fills it only on the warned reply, and only for `Confirmed` or `Unanswered`. `Offered` and unsettled outcomes give null. - **View:** `ConversationView.razor` draws a `.tag.act-outcome` after the evidence buttons. "No action needed" carries the Desk's line as its tip, and "No action offered" has none. Nothing is drawn for `Offered`. There is a small style in `salon.css`. - **Docs and scene:** I added one line each to `layout.md` and `page.md`. The `escalation-chat` scene gains a Confirmed reply and an Unanswered reply; `MockWorld.Say` takes an `outcome` argument for this. - **Tests:**   - A fold test for `Reply`.   - A host test in `DeskNotesFeedTests.cs` instead of a copy of `DeskEvidencePageTests`. That one needs a real Desk turn that is warned, which comes from SAL-PL-75b's engine work. So I wrote the log events directly, as `DeskNotesFeedTests` already does.   - A bUnit theory in `ChatStateTests.cs` instead of `AskAboutLandingTests.cs`. It runs for a page that acts and one that only reads, and checks the Confirmed reply (label and line), the Unanswered reply, and that an Offered reply and a plain reply show no tip.  **`look`** at `/plane?at=demo%2F%40desk` of `escalation-chat`, with the bar's panel opened. The mark only shows in the panel, so the plain page was no use. - **1280 px:** The two new replies sit under the two escalation items, as grey bubbles. "No action offered" and "No action needed" are small outlined pills under each reply's text. Nothing appears in the right-hand column. - **640 px:** The same layout, full width, and the pills do not wrap or overflow. - **Not checked:** the Desk's line behind "No action needed" is a hover title, which a screenshot does not show. The bUnit test checks that it is there.  The host test leaves out `Offered` because it needs a proposal or fork event in the log; only the UI test covers it. The `Reply` field matches what the engine events will produce only if SAL-PL-75b writes `ActNudged` right after the warned turn's `TurnFinished` and before the follow-up's `TurnStarted`, which is what the fold's own tests assume.  I ticked `SAL-PL-75c`. I added no packages or project references. | 99075 | df3f0af3 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Desk's line behind the tag cannot be reached by keyboard   In `src/Salon.UI/World/ConversationView.razor:122`, the "No action needed" tag is a `span` with `data-tip` and no `tabindex`. The Desk's line shows on hover only (I saw it on hover at 1280 px), so someone using the keyboard cannot reach it. This matches the nearby tags (line 144 and `ProposalView`). `ChooseView.razor:62` adds `tabindex="0"` for the same reason. A later change could do that here. - unverified: Reply seq relies on ActNudged coming before the next turn   `ActOutcome.Reply` comes from the last agent line after `OpenFrom` at `ActNudged`. It is right only if SAL-PL-75b writes `ActNudged` before the follow-up's `TurnStarted`. Plan step b says it does, but the engine part is not built yet, so I could not check it against real events. | 80452 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `637FD942B5E592EA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,214 tests passed

## Tool calls

- implement attempt 1: `search_files` 20, `read_file` 19, `build` 1, `test` 2, `look` 4, `plan_step` 1, 3 refused
- review attempt 1: `read_file` 5, `search_files` 4, `build` 1, `test` 1, `look` 2

## Brought up to date

- 3b8eb126 on sal/pl-75 merged into its work as 82458faf, and its base from there

## Friction

- refused: implement attempt 1: `read_file` refused 2 times: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: Desk's line behind the tag cannot be reached by keyboard   In `src/Salon.UI/World/ConversationView.razor:122`, the "No action needed" tag is a `span` with `data-tip` and no `tabindex`. The Desk's line shows on hover only (I saw it on hover at 1280 px), so someone using the keyboard cannot reach it. This matches the nearby tags (line 144 and `ProposalView`). `ChooseView.razor:62` adds `tabindex="0"` for the same reason. A later change could do that here. - unverified: Reply seq relies on ActNudged coming before the next turn   `ActOutcome.Reply` comes from the last agent line after `OpenFrom` at `ActNudged`. It is right only if SAL-PL-75b writes `ActNudged` before the follow-up's `TurnStarted`. Plan step b says it does, but the engine part is not built yet, so I could not check it against real events."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Core/Conversation.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/IWorldFeed.cs`
- `src/Salon.UI/World/ConversationView.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Core.Tests/ConversationTests.cs`
- `tests/Salon.Host.Tests/DeskNotesFeedTests.cs`
- `tests/Salon.UI.Tests/ChatStateTests.cs`
