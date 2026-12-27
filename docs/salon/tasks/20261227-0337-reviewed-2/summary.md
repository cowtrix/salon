---
task: 20261227-0337-reviewed-2
address: SAL-TK-979
workflow: reviewed
steps: SAL-PL-91e
stopped: reviewed
started: 2026-12-26T16:37:53Z
ended: 2026-12-26T17:08:19Z
branch: sal/tk-979
base: bacee9da300e571cf63dce15df2f0a635f84eebd
tokens: 480544
by-model: claude-opus-5-6=110731, claude-sonnet-5-6=259082
budget: 0
---

# Task 20261227-0337-reviewed-2

## Task

> Feedback given in the page is kept on the machine by `FeedbackStore`, and nothing shows it yet. This step builds the page that lists it. Another step changes `FeedbackModal.razor` and `feedback.js` at the same time, to keep a draft: stay out of the script, and touch the modal as little as you can.
>
> **Start from**
> - `src/Salon.UI/Pages/FrictionPage.razor`: the page to copy, for its head, panels, empty state and its "Cannot be read" panel. `src/Salon.UI/FrictionFeed.cs`, `FrictionPlace`, holds its address.
> - `src/Salon.UI/Layout/Sidebar.razor`: Friction's `side-link`. `tests/Salon.UI.Tests/SidebarTests.cs` asserts the exact list of these links and which one is current, so it changes too.
> - `src/Salon.Engine/FeedbackStore.cs`: `List`, `Edit`, `SetState` and `Delete` exist. Each throws `FeedbackException` with a sentence for the person.
> - `src/Salon.UI/Feedback.cs`, `IFeedback`: it can only give. It needs to list, edit, set a state and delete. `src/Salon.Host/Feedback.cs`, `PageFeedback`, implements it over the store. It runs the store off the circuit, because the store may wait for its lock, and turns the exception into a refusal: do the same for each new member, and let a list that fails say why on the page.
> - `src/Salon.Mock/MockWorld.Feedback.cs` keeps nothing today. It must hold pieces for the scene, and take the moves.
> - `src/Salon.Mock/Scenes.cs`, the `friction` entry and `WithFriction`: how a scene is added.
> - `src/Salon.UI/Components/Toolbar.razor`, `_asking` and `_keep`: the pattern for an act that is asked once. `src/Salon.UI/SendingComponent.cs`: how a move is sent and its refusal shown.
>
> **Settled**
> - The page names, by number, each piece that cannot be read, and the person can delete it there, asked once. `FeedbackStore.List` passes over such pieces silently, so the store must also give the numbers it passed over. This changes `FeedbackStore.cs`, which the step's `Files:` item does not list but the plan's territory covers. `Delete` already works on such a piece.
> - Where the page is given no `IFeedback` (`OptionalParts.Feedback` is null), the sidebar has no link, as the header then has no button, and the address itself must not fail.
> - The disclosure shows the recorded place in the same words as the modal. `Recorded` and `Said` in `FeedbackModal.razor` are private. If you share them, move only those two and leave the rest of that file alone.
> - A piece's state is what is stored. Do not work out "done" from a merged task, and do not check that a named task or plan exists: later steps do that.
> - Feedback is no sign that waits on the person: no count on the link.
>
> **Easy to get wrong**
> - Give the new members of `IFeedback` no default bodies. An implementation that leaves one out would then answer silently for it. `RecordingFeedback` in `tests/Salon.UI.Tests/FeedbackModalTests.cs` and any other stand-in must implement them.
> - What a person wrote and what was captured from a page is text. Show it as text. In the Markdown copy, words that hold headings, links, backticks or fences must not break out of their place.
> - I found no copying to the clipboard in `src/Salon.UI` to follow. The clipboard can be refused or missing in a browser, so say when the copy failed, and leave the person a way to select the text.
> - A piece edited or deleted elsewhere while the page is open: the store's refusal is shown, and the list is read again.
> - Text the person is editing must not be lost when the page renders again or a move is refused.
>
> **Tests**
> - `tests/Salon.Host.Tests/FeedbackPageTests.cs` runs `PageFeedback` over a real store. `A_paired_device_gives_feedback_into_the_machine_s_store` is the test to copy for an edit, a delete and a state from a paired device. It is given the seam whole through `PairedPage.Limit`; prove each move by what the store then holds.
> - `tests/Salon.UI.Tests/FrictionPageTests.cs` for a page test over a scene: the order, each state, the edit, the delete asked once, the reopening, and a piece that cannot be read.
> - `tests/Salon.Engine.Tests/FeedbackStoreTests.cs` for the numbers of pieces that cannot be read.
> - Several test classes run over every scene of `Scenes.All`, among them `MockTests` and `PlaneSceneTests`, so run them with the new scene.
> - Use `look` on the scene at desktop and phone widths, for the list and for the modal after a press of the header's button.
>
> **Documents**
> - `docs/salon/manual/page.md`: a part for the list. "Give feedback" says that nothing in the page lists the pieces yet: correct that sentence only, as the draft's step rewrites others there.
> - `docs/salon/manual/server.md`, "Reach from away": the list of what a paired device may do ends with "give feedback". See also whether "Feedback's store" still holds.
> - `docs/salon/styles/layout.md`, where the feedback button and dialog are described.
> - `docs/salon/concepts/SAL-CN-19-feedback.md`: if it still says that nothing reads feedback, correct it. No agent reads it yet.
>
> The step's line, as the user approved it: **Feedback list page.** A page `/feedback`, reached from the sidebar as Friction is, lists every piece newest first: number, date, version, kind, repository, words, state, and behind a disclosure the recorded place. The person edits the words and kind, deletes (asked once), copies a piece out as Markdown, sets any state (taken up with a task's or plan's address, done, set aside with a reason) and reopens. A scene `feedback` in `Scenes.cs` holds pieces in each state, so that `look` shows the list, and the modal after a press of the header's icon. The step updates `layout.md` (the list's place, and feedback as no sign that waits on the person), `page.md` and "Reach from away" in `server.md`, which then says that a paired device may edit and delete feedback and set its state. Tests catch: an edit or delete that the store does not get; a paired device refused an edit, a delete or a state.
>
> This is step SAL-PL-91e of the plan in docs/salon/plans/SAL-PL-91-feedback-from-the-page.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I've built the feedback list page at `/feedback` for `SAL-PL-91e`, linked from the sidebar, and ticked the step. The build passed and the tests I selected passed; the full filtered suite is left to the check step.  **What it does** - It lists pieces newest first. You can edit, delete (asked once), copy as Markdown, set any state and reopen. - Pieces that cannot be read are named by number and can be deleted there. - A paired device can edit, delete and set states too. - A `feedback` mock scene shows pieces in each state. I looked at the list and the header's feedback modal at desktop or phone width. - After those pictures I made one small change: the old words are now hidden while you edit them. I didn't look at the page again after that.  **Not verified or still open** - **Copy in a real browser:** I haven't seen it succeed. Safari, for example on a paired iPhone, will likely refuse it and show the text to select instead. - **Edits made elsewhere:** if a piece is edited in another tab while you're editing it, your save overwrites that edit without warning.  **Changed outside the step's file list**  \| File \| Why \| \|---\|---\| \| `src/Salon.Core/Feedback.cs` \| The listing type that both the store and the page need. \| \| `src/Salon.Engine/FeedbackStore.cs` \| It now also gives the numbers of pieces it could not read, as the task asked. \| \| `FeedbackModal.razor`, new `FeedbackRecorded.cs` \| Moved the recorded-place wording so the page and modal share it. \| \| New `FeedbackMarkdown.cs` \| Builds the Markdown copy. \| \| Tests: `FeedbackModalTests.cs`, `SidebarTests.cs`, `FeedbackStoreTests.cs`, new UI `FeedbackPageTests.cs` \| The new interface members, the new sidebar link and the new behaviour. \| \| `SAL-CN-19-feedback.md` \| It said nothing reads feedback. \|  The draft step changes `FeedbackModal.razor` and the "Give feedback" part of `page.md` at the same time, so merging the two may conflict. In the modal I only removed the moved methods and added one `using`. In `page.md` I changed one sentence and added a "Feedback list" section after that part. | 259082 | 3147ddda |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Save silently overwrites an edit made elsewhere   In src/Salon.UI/Pages/FeedbackPage.razor, ReadAsync refreshes open.Piece while an editor is open, but the piece's stored words are hidden during Act.Edit. The person therefore does not see that another tab or a paired device changed them, and Save replaces those words. The store keeps no copy of earlier words and does not refuse such an edit. Showing the stored words again, or a short note, when open.Piece's words differ from those the edit started from would be enough. The task asked only that the store's own refusals be shown, and they are. - follow-up: page.md does not name the feedback scene   The new "Feedback list" part of docs/salon/manual/page.md does not say that the `feedback` scene shows the list. AGENTS.md says page.md lists the scenes, and the Friction passage (line 299) names its own. One sentence would do. - follow-up: No test for a list that fails to be read   PageFeedback.ListAsync turns a FeedbackException into FeedbackListing.Problem, and FeedbackPage shows it under "Cannot be read." while keeping the pieces it last read. By reading, both are right, but no test in either FeedbackPageTests reaches this path, so a list that failed silently would not be caught. - unverified: Copy on a paired iPhone not seen   I pressed Copy in look's desktop browser and the page said "Copied". Safari was not tried, and it may refuse because the write comes after a round trip to the server. To check: open /feedback on a paired iPhone and press Copy on a piece. Expect either "Copied" with the Markdown on the clipboard, or "Could not copy. Select the text below." with the text in a box. | 221462 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AF815EFC57074346`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,520 tests passed

## Tool calls

- implement attempt 1: `read_file` 42, `search_files` 25, `list_files` 1, `build` 2, `look` 2, `test` 2, `plan_step` 1
- review attempt 1: `read_file` 23, `build` 1, `search_files` 9, `look` 5, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 13 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: Save silently overwrites an edit made elsewhere   In src/Salon.UI/Pages/FeedbackPage.razor, ReadAsync refreshes open.Piece while an editor is open, but the piece's stored words are hidden during Act.Edit. The person therefore does not see that another tab or a paired device changed them, and Save replaces those words. The store keeps no copy of earlier words and does not refuse such an edit. Showing the stored words again, or a short note, when open.Piece's words differ from those the edit started from would be enough. The task asked only that the store's own refusals be shown, and they are. - follow-up: page.md does not name the feedback scene   The new "Feedback list" part of docs/salon/manual/page.md does not say that the `feedback` scene shows the list. AGENTS.md says page.md lists the scenes, and the Friction passage (line 299) names its own. One sentence would do. - follow-up: No test for a list that fails to be read   PageFeedback.ListAsync turns a FeedbackException into FeedbackListing.Problem, and FeedbackPage shows it under "Cannot be read." while keeping the pieces it last read. By reading, both are right, but no test in either FeedbackPageTests reaches this path, so a list that failed silently would not be caught. - unverified: Copy on a paired iPhone not seen   I pressed Copy in look's desktop browser and the page said "Copied". Safari was not tried, and it may refuse because the write comes after a round trip to the server. To check: open /feedback on a paired iPhone and press Copy on a piece. Expect either "Copied" with the Markdown on the clipboard, or "Could not copy. Select the text below." with the text in a box."

## Files reported changed

- `docs/salon/concepts/SAL-CN-19-feedback.md`
- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Core/Feedback.cs`
- `src/Salon.Engine/FeedbackStore.cs`
- `src/Salon.Host/Feedback.cs`
- `src/Salon.Mock/MockWorld.Feedback.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/FeedbackModal.razor`
- `src/Salon.UI/Feedback.cs`
- `src/Salon.UI/FeedbackMarkdown.cs`
- `src/Salon.UI/FeedbackRecorded.cs`
- `src/Salon.UI/Layout/Sidebar.razor`
- `src/Salon.UI/Pages/FeedbackPage.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/FeedbackStoreTests.cs`
- `tests/Salon.Host.Tests/FeedbackPageTests.cs`
- `tests/Salon.UI.Tests/FeedbackModalTests.cs`
- `tests/Salon.UI.Tests/FeedbackPageTests.cs`
- `tests/Salon.UI.Tests/SidebarTests.cs`
