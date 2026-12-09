---
task: 20261209-1219-reviewed
address: SAL-TK-243
workflow: reviewed
steps: SAL-PL-19p
stopped: reviewed
started: 2026-12-09T01:19:52Z
ended: 2026-12-09T01:41:20Z
branch: sal/tk-243
base: 4c598f483c57ee6b3f0c846a9b274d1884ac0431
tokens: 498679
by-model: claude-opus-5-5=94678, claude-sonnet-5-5=309323
budget: 0
---

# Task 20261209-1219-reviewed

## Task

> The person asked: "General UX pattern: showing long paragraphs of text in the base layer UX is unwieldy... we should open up a "text" modal for dedicated viewing."
>
> The places, as the code now stands:
> - `Components/TaskDetail.razor`: the description, today a `<details class="whole-description">` shown only when it has a newline or is over 200 characters.
> - `Components/StepDetail.razor`: `Role` (inside a `<dd>`), `attempt.Result`, `decision.Reason`, and the transcript's said text (not its tool calls).
> - `Components/RecordsView.razor`: summary and outcome.
> - `World/Widgets/ProposalView.razor`: the read-only description and `Why`. The textarea of an open proposal stays editable as it is.
> - `Components/PlanCommands.razor`: the landing's text (`StepTitles.Beneath(landing.Text)`) and `change.Why`. The change's `Difference` stays as it is.
> - `World/WorldColumn.razor`: step text in `StepSaid` (also drawn above the task of a one-task step) and escalation text in `Escalated` (today behind a `<details>`).
> Logs, diffs, check output, tool output and conversations stay as they are.
>
> The component and modal:
> - Choose one rule for "short single line" and apply it everywhere; the first line shown for a long text should be useful (skip leading blank lines, cut a very long one).
> - `Components/MarkdownText.cs` stays the only renderer. It renders a `<div>` with block elements, so it cannot go inside a `<p>`, `<span>` or `<summary>`; adjust the surrounding markup. Past `MarkdownText.Longest` it already writes plain text (`p.plain`); check line breaks survive in the modal. A very long text must scroll within the modal.
> - Existing dialogs (`FolderPicker.razor`, `StartTask.razor`, `.modal` in `wwwroot/salon.css`) show the house style: `aria-modal="true"`, focus moved in on open, Escape heard inside the dialog. Keep focus inside while open and return it to the 'Open' button on close.
> - Escape must close only the modal. These places sit inside things that also act on Escape: the column, the command bar (proposals are drawn there by `ConversationView`; `wwwroot/bar.js` has a native keydown listener on its wrap that dismisses the bar, which a Blazor `stopPropagation` does not stop, and it closes on focus or pointer going outside the wrap), and `tooltip.js`. Also check that the modal is not clipped or positioned against a transformed or scrolling ancestor.
> - A feed update must not close an open modal or move focus. Switching to another node, attempt or item must not leave one thing's text open under another: `@key` accordingly.
> - The transcript can hold hundreds of entries: do not render hidden modals, and keep per-entry cost small.
>
> Mock: `long-text` (`LongText` in `src/Salon.Mock/Scenes.cs`, texts in `LongTexts.cs`) shows it.
>
> Tests: component tests for each place above, for short against long, text past the limit, Escape and 'Close' with focus returned, and that an agent's HTML stays characters. Update existing tests that expect the old `pre`/`details` markup. Done when the build and the whole test suite pass; try `long-text` in the browser, including Escape in the command bar if a proposal can be reached there.
>
> Left to later steps: tooltips and structured tips.
>
> The step's line, as the user approved it: **Long text opens in a modal.** `src/Salon.UI/Components` defines one component that shows the first line of a long text with an "Open" button, and a modal that renders the whole through `MarkdownText`, shows text past its limit as characters, closes on Escape or "Close", and returns focus to the button. A short single line is shown in place through `MarkdownText`. `TaskDetail`, `StepDetail` (role, result, decision reason, said text), `RecordsView` (summary, outcome), `ProposalView` (description, reason), `PlanCommands` (landing text, a change's reason) and `World/WorldColumn.razor` (step text, escalation text) use the component. Component tests check each place and that an agent's HTML stays characters. Shown by `long-text`.
>
> This is step SAL-PL-19p of the plan in docs/salon/plans/SAL-PL-19-observations-of-the-page.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Long text now opens in a modal and the plan step is ticked; I'm writing up the results.  **Done (`SAL-PL-19p`)** - A new component, `src/Salon.UI/Components/LongText.razor`, is used in all the places you listed. A single line of up to 200 characters stays in place. Anything longer shows its first useful line, cut at 120 characters, with an "Open" button. - The dialog is only rendered while open. It keeps focus inside, closes on Escape or "Close", and returns focus to "Open". - `bar.js` now leaves Escape to a dialog inside the command bar. - While a step's text is open, newer updates don't switch the step or attempt, or drop the entry from the transcript. - A task with a name now shows even a short description. An unnamed short one is already the title, so it isn't repeated. - I narrowed a few CSS selectors so lists inside a text don't pick up the transcript, conversation or escalation styles. - No packages or project references were added.  **Checked** - The build passes, and the last run of the selected test classes passed. I did not run the whole suite; the check step does that. - In `long-text`, the escalation dialog showed HTML as characters, closed on Escape and returned focus to "Open". The description dialog scrolled inside itself with "Close" still in view.  **Not verified** - **Escape in the command bar:** not tried in a browser, because `long-text` has no proposal there. I added no script test for the `bar.js` change either. The existing `BarScriptTests` passed with it, but nothing tests the new exception, so please try it or have review add a test. - **Other places in the browser:** I did not open the role, result or transcript dialogs, the records tab, a proposal or a landing. Component tests cover their behaviour, not their layout. - **Tab order:** the test only shows that the two ends of the dialog send focus back inside. I did not try Tab in a browser. - **Column updates:** I added nothing to hold the column still if an update removes the escalation or landing being read. Its dialog would close with it.  **For the manual** (`docs/salon/manual/page.md`, which I may not write): "A long text shows its first line and an Open button. Open shows the whole in a window of its own; Escape or Close returns you to where you were." | 309323 | 84f5d548 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Minor style slip in `src/Salon.UI/Components/StepDetail.razor`: the edit removed the space before `=>` in `private IPageClock? Clock=> Services.GetService(...)`. It does not change behaviour, but the next change to that file should put the space back. - Cosmetic, not a blocker: the escalation dialog sits inside the escalation's `<li>` in the page's structure. So in the long-text escalation, the markdown bullet list in the dialog shows hollow circles, the browser's marker for a list nested inside another list, instead of solid bullets. A `list-style` rule for `.text-modal .markdown ul` would fix it. - Not checked in the browser: Escape on a proposal inside the command bar. No mock scene draws a proposal, and the `questions` scene's Desk conversation has no long text to open. Reading the code, the `bar.js` change lets Escape from inside `[aria-modal=true]` or `.modal-backdrop` reach the dialog, and no document-level listener closes anything on Escape: `tooltip.js` only hides its tip. So the dialog alone should close. - Checked and right: `LongText.razor` is the one component, with one rule (`IsShort`: one line of at most 200 characters after trimming) used in every place, including `TaskDetail`. The first line it shows skips blank lines and code fences, removes Markdown marks and is cut at 120 characters. The dialog is drawn only while open and uses `aria-modal`. Focus goes to the scrollable body when it opens, Tab stays inside (seen in the browser), and Escape and Close both return focus to Open (Escape seen in the browser on the task description; the column stayed open). Text past `MarkdownText.Longest` is written as `p.plain` with `pre-wrap`, so its line breaks survive. Every place listed in the task uses the component, and each has a stable `@key`: transcript entries are keyed by attempt and place, and escalations by the `@key` on their `<li>`. While a dialog is open, `StepDetail` keeps the attempt and the transcript's first shown entry, and `TaskDetail` keeps the step, so a feed update does not swap the text. Selecting another step clears what was kept. Tests cover each place, short against long, text past the limit, Escape and Close with focus, and an agent's HTML staying characters. Build passes; checks report 7,464 tests passed. Plan step p is ticked and the code builds all of it. | 189356 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,464 tests passed

## Tool calls

- implement attempt 1: `build` 4, `test` 4, `look` 5, `plan_step` 1, 2 refused
- review attempt 1: `build` 1, `look` 6

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `look` refused 2 times: "Step 1: `do` is missing."
- review finding: review attempt 1: passed with findings: "- Minor style slip in `src/Salon.UI/Components/StepDetail.razor`: the edit removed the space before `=>` in `private IPageClock? Clock=> Services.GetService(...)`. It does not change behaviour, but the next change to that file should put the space back. - Cosmetic, not a blocker: the escalation dialog sits inside the escalation's `<li>` in the page's structure. So in the long-text escalation, the markdown bullet list in the dialog shows hollow circles, the browser's marker for a list nested inside another list, instead of solid bullets. A `list-style` rule for `.text-modal .markdown ul` would fix it. - Not checked in the browser: Escape on a proposal inside the command bar. No mock scene draws a proposal, and the `questions` scene's Desk conversation has no long text to open. Reading the code, the `bar.js` change lets Escape from inside `[aria-modal=true]` or `.modal-backdrop` reach the dialog, and no document-level listener closes anything on Escape: `tooltip.js` only hides its tip. So the dialog alone should close. - Checked and right: `LongText.razor` is the one component, with one rule (`IsShort`: one line of at most 200 characters after trimming) used in every place, including `TaskDetail`. The first line it shows skips blank lines and code fences, removes Markdown marks and is cut at 120 characters. The dialog is drawn only while open and uses `aria-modal`. Focus goes to the scrollable body when it opens, Tab stays inside (seen in the browser), and Escape and Close both return focus to Open (Escape seen in the browser on the task description; the column stayed open). Text past `MarkdownText.Longest` is written as `p.plain` with `pre-wrap`, so its line breaks survive. Every place listed in the task uses the component, and each has a stable `@key`: transcript entries are keyed by attempt and place, and escalations by the `@key` on their `<li>`. While a dialog is open, `StepDetail` keeps the attempt and the transcript's first shown entry, and `TaskDetail` keeps the step, so a feed update does not swap the text. Selecting another step clears what was kept. Tests cover each place, short against long, text past the limit, Escape and Close with focus, and an agent's HTML staying characters. Build passes; checks report 7,464 tests passed. Plan step p is ticked and the code builds all of it."

## Files reported changed

- `src/Salon.UI/Components/LongText.razor`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/Components/RecordsView.razor`
- `src/Salon.UI/Components/StepDetail.razor`
- `src/Salon.UI/Components/TaskDetail.razor`
- `src/Salon.UI/World/Widgets/ProposalView.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/wwwroot/bar.js`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/ChatStateTests.cs`
- `tests/Salon.UI.Tests/ChatTests.cs`
- `tests/Salon.UI.Tests/LongTextTests.cs`
- `tests/Salon.UI.Tests/MarkdownTextTests.cs`
- `tests/Salon.UI.Tests/PageTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
- `tests/Salon.UI.Tests/ProposalViewTests.cs`
