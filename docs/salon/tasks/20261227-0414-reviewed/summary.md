---
task: 20261227-0414-reviewed
address: SAL-TK-980
workflow: reviewed
steps: SAL-PL-91u
stopped: reviewed
started: 2026-12-26T17:14:44Z
ended: 2026-12-26T17:36:13Z
branch: sal/tk-980
base: 36bdb7361a09be2e1283ce1c754412c171640a6d
tokens: 208817
by-model: claude-opus-5-6=56001, claude-sonnet-5-6=96815
budget: 0
---

# Task 20261227-0414-reviewed

## Task

> The feedback list page is merged and works. A review found that its editor does not tell the person when the piece changed elsewhere, and that nothing tests a list that fails to be read. Mend only that.
>
> **Start from**
> - `src/Salon.UI/Pages/FeedbackPage.razor`. `ReadAsync` already puts the newly read piece in `open.Piece` while an editor is open, and leaves `open.Text` and `open.Kind` alone. But the row hides the stored words during `Act.Edit`, and `Editor` says nothing. `Opened` does not keep the words and kind that the edit started from: `Open` is where to take them.
> - `src/Salon.Host/Feedback.cs`, `PageFeedback`: `Changed` tells every open page of a move, and `ListAsync` turns a `FeedbackException` into `FeedbackListing.Problem`, which the page shows under "Cannot be read." By reading, that path is right. Change it only if a test shows otherwise.
>
> **Settled**
> - Compare the stored words and kind with those the edit started from, not with what the person has typed. A change of the piece's state alone is no reason to warn.
> - Save still saves what was typed. The store does not refuse it and gains no check.
> - The stored words are shown as text, as the row shows them. Show the stored kind too where the kind changed.
> - A screen reader is told when the note appears, and the focus stays where the person is typing.
>
> **Easy to get wrong**
> - The page's own Save also raises `Changed`, before the move's answer closes the editor. The person's own save must not flash the note.
> - Where the piece was deleted elsewhere, `open.Piece` stays as last read, and the present behaviour stays: the words remain and Save shows the refusal.
>
> **Tests**
> - `tests/Salon.UI.Tests/FeedbackPageTests.cs`: copy `Words_being_written_are_not_lost_when_the_piece_is_deleted_elsewhere`, with `Kept.EditAsync` in place of the delete. Assert the stored words shown, the typed words still in the box, and that Save then stores the typed ones. Cover also a change of state alone.
> - In the same file, a list that fails after a good first read: the reason is shown and the pieces last read stay. `MockWorld` never fails a list, so use a small stand-in for `IFeedback` in the test.
> - `tests/Salon.Host.Tests/FeedbackPageTests.cs`: `ListAsync` over the real store where the list cannot be read. A folder that stands where `FeedbackStore.LockFileName` belongs should make it fail at once. I have not run this. Do not hold the lock file open instead, because the store waits 30 seconds for it.
>
> **Document**
> `docs/salon/manual/page.md`, "Feedback list": the item for **Edit**, and one sentence naming the `feedback` scene, as the passage on Friction names its own. The draft's step is changing "Give feedback" in the same file at the same time, so leave that part alone.
>
> The step's line, as the user approved it: **Warn of an edit made elsewhere.** While a piece's words are being edited on `/feedback` and the stored words or kind change from those the edit started from, as another tab or a paired device can do, the editor says so and shows the stored words, before Save would replace them. What the person typed stays, and Save still saves it. `page.md`, "Feedback list", says this, and names the `feedback` scene as the one that shows the list. Tests catch: stored words changed during an edit and not shown; typed words lost by the change; a list that fails to be read, over the real store and on the page, giving no reason or hiding the pieces last read.
>
> This is step SAL-PL-91u of the plan in docs/salon/plans/SAL-PL-91-feedback-from-the-page.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: On `/feedback`, the editor now says **Changed elsewhere** when the stored words or kind change during an edit. I've ticked `SAL-PL-91u`.  **What changed** - **The note:** it shows the stored words, plus the stored kind if that changed, between the text box and Save. What you typed stays, Save still stores it, and a change of state alone shows nothing. - **Your own Save:** it doesn't set off the note (`FeedbackPage.razor`). Checking whether a move is still waiting wasn't enough, because the page renders once after the answer and before the editor closes. With only that check, the new test failed. - **A list that can't be read:** `Feedback.cs` behaved as the task expected, so I didn't change it. It now has a test over the real store, and the page has one showing the reason while keeping the pieces last read. - **Manual:** `page.md`, "Feedback list", describes the note and names the `feedback` scene. I left "Give feedback" alone. - **Unlisted file:** I added two rules to `src/Salon.UI/wwwroot/salon.css`, which isn't in the step's file list. They size the note and stop its empty screen-reader region adding a gap under the text box.  **Checks** - The build passed. - The last run of `FeedbackPageTests` (page and server), `SkinSeamTests`, `TestTierTests` and `RealUseTests` passed. The full first tier is left to the `check` step. - I looked at the `feedback` scene in the browser with the editor open. There is no extra gap, and the note looked right when I forced it on for one build (then removed).  **Not verified:** I haven't tried the note with a screen reader, or with a real edit from a second tab. To check, open `/feedback` in two tabs, press **Edit** on a piece in one with a screen reader running, then edit and save that piece in the other. The first tab should announce "Changed elsewhere" with the new words, and the focus should stay in the text box. | 96815 | cb363442 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: Note not seen or heard with a real second tab   `look` drives one page at a time, so the "Changed elsewhere" note was checked by reading and by the page's tests, not in a browser with a real edit from elsewhere. To check: open `/feedback` in two tabs, press Edit on a piece in the first with a screen reader running and type something, then edit and save the same piece in the second. Expect the first tab to show and announce "Changed elsewhere" with the new words, the typed words to stay, and the focus to stay in the text box. Pressing Save in the first tab should then close the editor and store the typed words. | 112002 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AF815EFC57074346`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,526 tests passed

## Tool calls

- implement attempt 1: `read_file` 12, `search_files` 15, `test` 3, `build` 2, `look` 2, `plan_step` 1
- review attempt 1: `read_file` 6, `search_files` 6, `build` 1, `look` 2, `test` 1

## Friction

- waited: 10 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: Note not seen or heard with a real second tab   `look` drives one page at a time, so the "Changed elsewhere" note was checked by reading and by the page's tests, not in a browser with a real edit from elsewhere. To check: open `/feedback` in two tabs, press Edit on a piece in the first with a screen reader running and type something, then edit and save the same piece in the second. Expect the first tab to show and announce "Changed elsewhere" with the new words, the typed words to stay, and the focus to stay in the text box. Pressing Save in the first tab should then close the editor and store the typed words."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.UI/Pages/FeedbackPage.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Host.Tests/FeedbackPageTests.cs`
- `tests/Salon.UI.Tests/FeedbackPageTests.cs`
