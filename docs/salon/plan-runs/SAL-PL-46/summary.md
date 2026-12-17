---
plan: SAL-PL-46
outcome: finished
approved: 2026-12-16T12:58:56Z
ended: 2026-12-17T07:30:23Z
branch: sal/pl-46
into: main
base: 0faea371564bb6e569c72cd0bb274a8ec616e618
tokens: 1575216
budget: 1758342
---

# Plan SAL-PL-46

Finished: its last gate, b, landed in main.

## Steps

- **a** **Open landing accounts in LongText.** Pass the plan address and steps from PlanCommands.razor to GateQuoteList.razor. Match each account to its exact step or part. Apply the headings and fallbacks under The author's choices. Replace inline folds with the standard LongText preview and dialog, using the original quotation as Text. Keep missing and cut notices on the landing. Update salon.css and docs/salon/manual/page.md. Replace the fold test in PlanColumnTests with a walk through two accounts sharing an opening. Open the second and verify its identity, formatted heading, emphasis, list, code and final paragraph in the dialog. Inspect a wide Markdown table and a web link at narrow width. Check that the dialog can still be closed and the page keeps its width. Close and open the first to check the content follows the selection. Cover a mixed list with an unresolved step. Build and use `look` on the plan and gate step, adding a scene in Salon.Mock if needed. Check preview activation, Escape, focus return and scroll position in light and dark at desktop and narrow widths. Report the scene, actions and observations.
  Size: small. SAL-TK-523 (339,426 weighted tokens): merged.
- **c** **Make the whole text preview clickable.** In Components/LongText.razor and wwwroot/salon.css, make every default long preview a single native button with a trailing expand icon. Give the button a hint, an accessible name identifying the text and its preview, and one tab stop. Keep dialog semantics and return focus to the preview on close. Preserve short inline text and explicit ClosedLabel controls. Update docs/salon/manual/page.md. In LongTextTests exercise opening the right dialog from the preview and closing it. Build and use `look` on a landing and a non-landing example such as Records. Check that the text, gap and icon open the same dialog once, Enter and Space work, and Escape restores focus. Check light and dark at desktop and narrow widths. Report the walks and results.
  Size: small. SAL-TK-524 (190,046 weighted tokens): merged.
- **d** **Preview long Desk notes.** In World/DeskNotesPanel.razor keep the section, id and time with each note. Use LongText for the entry, with enough context in the dialog title to identify the note. Preserve short entries in place and read errors outside the fold. In DeskNotesPanelTests open the second of two similar notes, check its formatted content and close it. Inspect the busy Desk with Notes open. Check that closing the dialog returns to the same note without collapsing the list.
  Size: small. SAL-TK-525 (316,997 weighted tokens): merged.
- **e** **Show task facts once when expanded.** In Components/TaskFacts.razor and salon.css keep the closed summary useful. When open, put each value in one place and expose the complete branch for copying. Keep an obvious collapse control. In TaskFactsTests exercise a long branch, no branch and a feed update while open. Check a task and a directly selected step in the inspector scene.
  Size: small. SAL-TK-527 (207,280 weighted tokens): merged.
- **f** **Avoid repeating tool input.** In Components/StepDetail.razor keep the target preview on a closed provider call. When open, omit the input excerpt above the full input. Retain the tool, time and an accessible collapse control. Keep literal input intact, including whitespace. Preserve salon call states and reports, filtering and scroll position. Exercise plain and JSON input with TranscriptUiTests. Walk open, close and reopen in the transcript scene among neighbouring calls.
  Size: small. SAL-TK-528 (476,404 weighted tokens): merged.
- **b** **Text previews and inline details.** Review Markdown in the landing dialog, return to a Desk note, expanded facts and a tool call beside agent text.
  Landed 2026-12-17T07:30:23Z.

## Landings

- 2026-12-17T07:30:18Z gate b: approved by cowtrix.
- 2026-12-17T07:30:23Z gate b: landed.

## Carried after taking in

- 2026-12-17T06:39:53Z checks at 2f8e1eed4d8c. No check was run there. Carried: 'build' passed at 73f92ed5a6ea (1 path changed since); 'test' passed at 73f92ed5a6ea (1 path changed since).

## Escalations

- The plan has used 1421470 weighted tokens of its budget of 1406674: 1377025 by its tasks and 44445 by your turns. Each of its tasks stops before its next agent step, and no step starts, until the budget is raised. Raising it is the user's to do, from the plan's page, and you have no tool for it.
  It went as far as the Desk.
  The plan's owner passed it up, saying: "Budget used up (1,420,093 of 1,406,674) with step f (SAL-PL-46f) briefed but not started, and gate b after it. Only the user can raise it; I have no tool for it."

## Budget

1,575,216 of 1,758,342 weighted tokens used: 1,530,153 by its tasks, 45,063 by its owner's turns.
- Approved with 1,406,674 weighted tokens by cowtrix.
- 351,668 weighted tokens added by the Desk.

## Friction

- The budget was added to by the Desk.

By task, as each task's log shows it:

- SAL-TK-523: refused 2, nothing new 1, review finding 1.
- SAL-TK-524: refused 2, nothing new 1, review finding 1.
- SAL-TK-525: refused 1, nothing new 2, review finding 1.
- SAL-TK-527: refused 2, waited 1, review finding 1.
- SAL-TK-528: refused 2, review finding 1.
