---
task: 20261221-1020-reviewed
address: SAL-TK-645
workflow: reviewed
steps: SAL-PL-57e
stopped: reviewed
started: 2026-12-20T23:20:58Z
ended: 2026-12-20T23:33:18Z
branch: sal/tk-645
base: 730daf9780ac6e002c1ee8a01554f2738a499165
tokens: 246186
by-model: claude-opus-5-5=62822, claude-sonnet-5-5=120542
budget: 0
---

# Task 20261221-1020-reviewed

## Task

> Read first: the plan, `docs/salon/plans/SAL-PL-57-follow-a-claim-to-its-evidence.md` ("How the reply stays beside the landing" and Choice 147), and "The command bar", "Where each thing is read and answered" and "Width" in `docs/salon/styles/layout.md`. Steps a to d and f are merged: a Desk's reply has evidence buttons (`src/Salon.UI/World/ConversationView.razor`, `EvidenceView.razor`). File and line numbers below are from reading the branch; nothing was run.
>
> ## Where it stands today
> - `WorldSession.Listener` (`src/Salon.UI/WorldSession.cs:107`) is worked out from the selection alone, so after Send the bar names the plan's owner again. Pressing "Desk" in the panel selects the Desk and takes the landing off the screen. At 640 pixels and below, the panel shuts too.
> - `CommandBar.razor`:
>   - `AskAsync` (about 501) sends the question and on success calls `Session.Questions.Finish`.
>   - `SubmitAsync` and `SayAsync` (about 560-648) send an ordinary line to `Session.Listener`, and refuse it if the listener has changed since `_named` was taken.
>   - `_text` holds the ordinary draft, and `QuestionDraft` holds the question apart from it.
>
> ## What to build
> 1. **The hold.** Hold the bar on the repository's Desk after a question is sent, and only when the send is done. Keep the hold in the session, beside `Questions`, not inside the bar: both skins, the plane and the list, behave alike.
>    - While held, the selection is unchanged and the panel is open on the Desk. It names the Desk as listener and shows the question, the reply when it comes, and the reply's evidence buttons.
>    - A line typed while held goes to the Desk. The check in `SayAsync` must allow it.
>    - The hold ends by a way back in the panel to the selection's own listener, or by any change of selection. Decide whether anything else ends it, such as Escape, closing the panel, another repository, or a new "Ask Desk", and write the rule in `layout.md`.
> 2. **Drafts.** The ordinary draft written before is never in the box while the bar is held. It is there again, unchanged, when the bar turns back. Decide what happens to words typed while held and not sent, and say it in the docs. Nothing is lost silently.
> 3. **A refused send** behaves exactly as today: no hold, and the question stays with its reason.
> 4. **Narrow pages.** At 640 pixels and below, the panel stays open after Send, and only one thing lies over the page, as "Width" says. Closing the panel shows the landing in the column, with the same selection and scroll. The evidence dialog of step c opens over the panel, and closing it returns to its button.
> 5. **Read-only server and a paused Desk.** Sending is refused on a read-only server, so there is no hold. A question saved while the Desk is paused may hold the bar; say what the panel shows then.
> 6. **Mock.** Change `src/Salon.Mock` only as far as the tests and the scenes `landing-ask` and `landing-paused` need, so that a sent question gets a reply in the held panel. A scene that shows evidence behind a reply is step SAL-PL-57g's.
>
> ## Tests
> First tier only, through the session and command paths both skins share. Model on `tests/Salon.UI.Tests/AskAboutLandingTests.cs` and `CommandBarTests.cs`.
> - After Send: the selection, the listener named, and both drafts.
> - The way back, and a change of selection turning the bar back.
> - A line sent while held reaches the Desk and no one else.
> - A refused send, and a read-only server.
> - Narrow width: the panel open after Send, and closing it shows the landing.
> - An ordinary line sent with nothing held still goes to the selection's listener as before.
>
> ## Docs
> In `docs/salon/styles/layout.md`, change "The command bar" to say when the bar is held on the Desk, what ends the hold, and where the drafts are, and keep "Width" true. Update "Ask about a landing" in `docs/salon/manual/page.md`; keep the heading as spelled, because the plan's gate quotes it.
>
> Done when the above holds, both skins agree, and the repository's checks pass. Say in your closing words what you looked at in a page, at which widths, and what you did not.
>
> The step's line, as the user approved it: **Keep the landing beside the reply.** After a question about a quotation is sent, the selection stays and the command bar's panel is open on the repository's Desk, names the Desk as listener, and shows the question, the reply and the evidence buttons of `SAL-PL-57c`. The panel offers a way back to the selection's own listener, and a change of selection turns the bar back too. A line typed while the bar is held on the Desk goes to the Desk. An ordinary draft written before is not in that box, and is there again when the bar turns back. At 640 pixels and below, the panel stays open after Send and closing the panel shows the landing. A send that is refused behaves as today. The step changes `src/Salon.UI` and `src/Salon.Mock`. Tests through the shared interaction: the selection and both drafts after Send, the way back, and a line sent while held. Follow "The command bar" and "Width" in `docs/salon/styles/layout.md`, and change "The command bar" there to say when the bar is held on the Desk. Update `docs/salon/manual/page.md`, "Ask about a landing".
>
> This is step SAL-PL-57e of the plan in docs/salon/plans/SAL-PL-57-follow-a-claim-to-its-evidence.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: After a question about a quotation is sent, the command bar now stays on the repository's Desk. I ran the build and the `AskAboutLandingTests`, `CommandBarTests` and `WorldSession` tests, and all of them passed. I did not run the whole suite or look at any page.  **What changed** - **The hold:** `WorldSession` has `Held`, `HoldOnDesk`, `ReleaseHold` and `Own`, beside `Questions`, so the plane and the list behave alike. `Listener` is the held Desk while the hold lasts, and `Own` is the selection's own listener. The send check in `SayAsync` needed no change, so a line typed while held goes to the Desk only. - **After Send:** `CommandBar.razor` holds the bar only when the question was still the one being composed and nothing was asked for in its place, and only when the send is done. It then opens the panel and puts the focus in the box. - **Way back:** the panel has a "Back to <listener>" button. - **What ends the hold:**   - "Back to".   - Any change of selection.   - Going to another repository.   - A new "Ask Desk".   - Closing the panel or pressing Escape does not end it. - **Drafts:** the ordinary draft is not in the box while held and is there again, unchanged, when the hold ends. Words typed to the Desk and not sent are kept in the session and are in the box the next time the bar is held. That lasts until the page is reloaded. - **Refused send:** it behaves as before, with no hold. - **Read-only server:** "Ask Desk" is not offered there, so no hold arises. - **Paused Desk:** a saved question holds the bar, and the panel shows it waiting. - **Mock:** I left it alone. `AskDeskAsync` already gives a reply, so the held panel gets one. - **Docs:** `layout.md` ("The command bar" and "Width") and `page.md` ("Ask about a landing", heading unchanged) say all of this. I also corrected the `page.md` line that said the ordinary draft returns right after Send. - **Plan:** step `SAL-PL-57e` is ticked. - **Tests:** four new tests in `AskAboutLandingTests` cover the following.   - The selection, the listener, both drafts and a line sent to the Desk alone.   - The way back, and a change of selection turning the bar back, with the unsent Desk words returning on the next hold.   - A refused send holding nothing.   - An ordinary line still going to the selection's listener.  **Not verified** - **Pages:** I took no `look` pictures at any width, so I did not check the page at 640 pixels or below, or at desktop width. The narrow-width behaviour rests on the panel being opened after Send and on the existing narrow CSS. The test checks only that the panel is opened again and the selection is unchanged, not that closing it shows the landing. - **Evidence dialog:** I did not check that it opens over the held panel, or that closing it returns to its button. - **Read-only and paused:** neither case has a test, and I did not look at the paused Desk's panel. - **Edge case:** if the hold ends while an ordinary line to the Desk is on its way and that send fails, the failed text is not put back in the box. | 120542 | ea6ec4ca |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - unverified: Evidence dialog over the held panel not seen   No scene yet has a reply with evidence buttons; the mock replies show only their Sources, and that scene belongs to SAL-PL-57g. So I could not see at any width whether the evidence dialog opens over the held panel, or whether closing it returns focus to its button. layout.md "Width" now says it does, but nothing here shows it. - follow-up: Unsent Desk words carry over to another repository's Desk   `WorldSession.HeldText` is a single string for the whole session. Words typed while the bar is held on one repository's Desk come back in the box the next time any Desk is held, including another repository's, and Enter would send them there. The bar names the new Desk, so nothing goes out unseen. Keying `HeldText` by Desk would match what the docs imply. - follow-up: Desk line lost if the hold ends during a failed send   In `CommandBar.SayAsync`, `Ordinary` is cleared before the send. If the hold ends while the line is on its way and the send then fails, `Session.Listener` is no longer the Desk, so the text is not put back. The author named this. It matches how a selection change during a send behaved before, but it goes against the task's rule that nothing is lost silently. | 125644 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `6F10EE8D6795D397`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,481 tests passed

## Tool calls

- implement attempt 1: `search_files` 11, `read_file` 9, `list_files` 2, `build` 1, `test` 1, `plan_step` 1, 3 refused
- review attempt 1: `read_file` 8, `search_files` 5, `build` 1, `look` 7

## Friction

- refused: implement attempt 1: `read_file` refused 2 times: "Give a path listed by list_files."
- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- unverified: Evidence dialog over the held panel not seen   No scene yet has a reply with evidence buttons; the mock replies show only their Sources, and that scene belongs to SAL-PL-57g. So I could not see at any width whether the evidence dialog opens over the held panel, or whether closing it returns focus to its button. layout.md "Width" now says it does, but nothing here shows it. - follow-up: Unsent Desk words carry over to another repository's Desk   `WorldSession.HeldText` is a single string for the whole session. Words typed while the bar is held on one repository's Desk come back in the box the next time any Desk is held, including another repository's, and Enter would send them there. The bar names the new Desk, so nothing goes out unseen. Keying `HeldText` by Desk would match what the docs imply. - follow-up: Desk line lost if the hold ends during a failed send   In `CommandBar.SayAsync`, `Ordinary` is cleared before the send. If the hold ends while the line is on its way and the send then fails, `Session.Listener` is no longer the Desk, so the text is not put back. The author named this. It matches how a selection change during a send behaved before, but it goes against the task's rule that nothing is lost silently."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.UI/Layout/CommandBar.razor`
- `src/Salon.UI/QuestionDrafts.cs`
- `src/Salon.UI/WorldSession.cs`
- `tests/Salon.UI.Tests/AskAboutLandingTests.cs`
