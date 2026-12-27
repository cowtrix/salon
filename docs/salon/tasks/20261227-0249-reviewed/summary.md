---
task: 20261227-0249-reviewed
address: SAL-TK-974
workflow: reviewed
steps: SAL-PL-91c
stopped: reviewed
started: 2026-12-26T15:49:05Z
ended: 2026-12-26T16:34:29Z
branch: sal/tk-974
base: e298a3555f8e9c4b643cee2bd8a223ddab4b80dd
tokens: 415235
by-model: claude-opus-5-6=81142, claude-sonnet-5-6=252951
budget: 0
---

# Task 20261227-0249-reviewed

## Task

> Extend the feedback modal, which is merged and works, so that a piece records where the person was at the moment they asked for it. Later steps add a draft that survives a reload, the list page, marked areas and pictures. Build none of those here.
>
> **Start from**
> - `src/Salon.UI/wwwroot/feedback.js`, `start`: `held.key` opens the modal on `document`'s capture. Read the place on `window`'s capture instead: `bar.js` (`outside`), `tooltip.js` (`down`) and `drawer.js` (`elsewhere`) listen on `document`'s capture, so a `document` listener can run after them.
> - `src/Salon.UI/Components/FeedbackModal.razor`: `OpenByKey` is called by the script, but the icon opens by a server `@onclick`, long after the `pointerdown`. `SendAsync` works the address out at the send.
> - `src/Salon.Core/Feedback.cs`, `FeedbackPlace` (only `Address` so far) and `FeedbackRules`.
> - `src/Salon.UI/Feedback.cs`, `IFeedback.GiveAsync`, which takes only an address. Its implementations are `src/Salon.Host/Feedback.cs` and `src/Salon.Mock/MockWorld.Feedback.cs`. Both change with it, though the step's `Files:` item does not list them. The plan's territory covers them.
>
> **Where each thing is on the page**
> - Selected node: `data-at` on `.world` (`src/Salon.UI/World/WorldFrame.razor`).
> - Bar's panel: `data-open` on `.bar-wrap`. Machine's panel: `.machine-panel`, which is in the page only while open. Drawer: `data-open` on the sidebar, which then has `aria-modal`.
> - Tip: `#salon-tooltip`, not `hidden`.
> - Plane: session storage `salon.plane.view` (`report` in `plane.js`) holds `x`, `y`, `zoom` and `scene`.
> - Column's scroll: `scrollTop` of `.column-detail`.
>
> **Tests to copy**
> - `tests/Salon.Engine.Tests/Scripts/FeedbackScriptTests.cs`: its page already runs `bar.js` beside `feedback.js` under the real stylesheet. Extend it.
> - `TooltipScriptTests.cs` in the same folder: how a page starts `tooltip.js`, for the test of a tip lost by the key.
> - `tests/Salon.UI.Tests/FeedbackModalTests.cs` for what the component lists, removes and sends, and `tests/Salon.Host.Tests/FeedbackPageTests.cs` for what reaches the store.
> - The script tests run at no task's check, so run them yourself.
>
> **Settled**
> - The key still does nothing while a dialog or the drawer is open. Do not loosen that guard to make an open drawer or dialog recordable. Read them the same way as the other panels, and record what is there.
> - An element is described by its tag, id, role, label and classes. The page holds no Razor component names. Do not record what a box contains, other than text the person had selected.
> - Each opening reads a new place, and removals start again with it. Keeping the first place with a draft is the next step.
> - The repository stays context on the piece, as now, and is not an item of the place.
>
> **Easy to get wrong**
> - No property of `FeedbackPlace`, or of a record inside it, may be `required`. The store passes over a piece that it cannot deserialize, so a required property would drop pieces already stored from the list. Test that a piece holding only an address still reads.
> - A removed address must stay removed. A fallback to `Navigation.Uri` at the send would put it back. Use that fallback only where the script gave no place at all, and the modal must still open and send in that case.
> - The plane's view stays in session storage after the person leaves the plane. Record it only while a plane is on the page.
> - The icon can also be pressed by Enter or Space, with no `pointerdown`. A `pointerdown` can also end without a click. Neither may leave an earlier opening's place to be sent.
> - Bound the texts in the script, because one message of the page's connection has a size limit (no other is set in `HostApp.cs`). Bound them again on the server, because a paired device's page is not trusted to have done so.
> - Prove a removed item at the side that builds what is sent. A script test whose stand-in server does the removing itself proves nothing.
> - `RealUseTests`: the step's line says to add the script tests to its list. That list holds only classes whose source its scan finds starting the real `salon`, and it fails for a listed class that does not. `FeedbackScriptTests` uses `ScriptFixture` and is not found today. Add it only if your tests make the scan find it. Otherwise leave the list alone and say so in your summary.
>
> **Documents**
> - `docs/salon/manual/page.md`, "Give feedback": what is recorded, what the icon cannot record, and how to remove an item.
> - `docs/salon/concepts/SAL-CN-19-feedback.md`, "Definition", says that the place is "so far the page's address". Correct it.
>
> The step's line, as the user approved it: **Place recorded as it was.** `feedback.js` reads the place at the shortcut's `keydown` or the icon's `pointerdown`, on the window's capture, before focus moves, a hover ends or `bar.js` closes its panel: the page's address, the selected node, selected text, the focused element, the element under the pointer, any open tip or panel (the bar's, the machine's, the drawer, a dialog), the plane's scene, pan and zoom (as `plane.js` keeps them), the column's scroll, the window's size and light or dark. By the icon, the record says that the element under the pointer and a tip were not taken. The modal lists what was recorded, and the person removes any item before sending; a removed item is not sent or kept. Each text is bounded in length. Script tests in the `process` tier, added to `RealUseTests`' list, copy `BarScriptTests` and catch: a focus recorded after it had moved; the bar's panel recorded as shut; a tip lost by the key; a removed item sent.
>
> This is step SAL-PL-91c of the plan in docs/salon/plans/SAL-PL-91-feedback-from-the-page.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I'm finished: the code, tests, documents and report are in, and I'm writing the summary now.  The step `SAL-PL-91c` is built and ticked. A piece of feedback now records where you were when you pressed the key or the button. The dialog lists each item, and you can remove any of them before sending.  **Checks** - The build passed. - The last run of the feedback modal, page, store, script and skin-seam tests passed, including the script tests no check runs. - The Core selection passed (43 tests) on an earlier run. The only code change to Core since is renaming one field. - I looked at the dialog at desktop and phone widths; Send stays visible. - I didn't run the whole suite, or try the key in the running app.  **Where it differs from the plan** - **Zoom is called "scale".** A test forbids naming the zoom outside the plane's own files. So `plane.js` now hands out its kept view, and the record and dialog say "scale". - **`RealUseTests` list left alone.** It only holds tests that start the real `salon`, and it fails for a listed class that doesn't. `FeedbackScriptTests` doesn't. - **Drawer and dialog are never recorded in practice.** The key does nothing while either is open, and that guard is unchanged.  **Files changed outside the step's `Files:` list** - `src/Salon.Engine/FeedbackStore.cs`: cuts long texts on the server, where the words are already cleaned. - `src/Salon.Host/Feedback.cs` and `src/Salon.Mock/MockWorld.Feedback.cs`: implement the changed `IFeedback.GiveAsync`. - `src/Salon.UI/wwwroot/plane.js`: the kept view, for the reason above. - `FeedbackModalTests.cs`, `FeedbackPageTests.cs` and `FeedbackStoreTests.cs`: tests, including that an old piece holding only an address still reads. - `SAL-CN-19-feedback.md` and `layout.md`: both described the dialog or the record as it was before.  No package or project reference was added. | 252951 | 7fd5382f |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: pass | 162284 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AF815EFC57074346`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,496 tests passed

## Tool calls

- implement attempt 1: `read_file` 35, `search_files` 27, `list_files` 1, `build` 2, `test` 4, `plan_step` 1, `look` 2
- review attempt 1: `read_file` 14, `build` 1, `search_files` 8, `test` 1, `look` 3

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 26 min in all to start or for the machine's resources

Said by agents, in their own words:

- implement attempt 1:
  > Build and test calls waited long in the machine's queue: one build answered after 5 minutes, one test call gave up after 5 minutes in line and the next took 10, against a 30-minute step. Runs themselves took under a minute. A step clock that pauses while a call waits for its turn would spare the risk of being stopped.

## Files reported changed

- `docs/salon/concepts/SAL-CN-19-feedback.md`
- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Core/Feedback.cs`
- `src/Salon.Engine/FeedbackStore.cs`
- `src/Salon.Host/Feedback.cs`
- `src/Salon.Mock/MockWorld.Feedback.cs`
- `src/Salon.UI/Components/FeedbackModal.razor`
- `src/Salon.UI/Feedback.cs`
- `src/Salon.UI/wwwroot/feedback.js`
- `src/Salon.UI/wwwroot/plane.js`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/FeedbackStoreTests.cs`
- `tests/Salon.Engine.Tests/Scripts/FeedbackScriptTests.cs`
- `tests/Salon.Host.Tests/FeedbackPageTests.cs`
- `tests/Salon.UI.Tests/FeedbackModalTests.cs`
