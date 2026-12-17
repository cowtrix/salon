# Clickable text previews and shorter foldouts

## Goal

Open a landing account or Desk note from its preview without losing your place. Keep task facts and tool calls in context. Show each value once when expanded.

Territory: src/Salon.UI/World/DeskNotesPanel.razor, src/Salon.UI/Components/TaskFacts.razor, src/Salon.UI/Components/StepDetail.razor, tests/Salon.UI.Tests/DeskNotesPanelTests.cs, tests/Salon.UI.Tests/TaskFactsTests.cs, tests/Salon.UI.Tests/TranscriptUiTests.cs, src/Salon.UI/Components/LongText.razor, tests/Salon.UI.Tests/LongTextTests.cs, src/Salon.UI/Components/GateQuoteList.razor, src/Salon.UI/Components/PlanCommands.razor, src/Salon.UI/wwwroot/salon.css, src/Salon.Mock/**, tests/Salon.UI.Tests/PlanColumnTests.cs, docs/salon/manual/page.md

## What is there already

SAL-CN-10 gives each quotation a source and the text kept at the gate. GateQuoteList.razor prints the source, then uses LongText.FirstWords as the summary of a long quotation. The summary remains visible above the complete Markdown when opened. PlanColumnTests covers folding and the cut count.

### Review against visual rule 17

Source and component tests, 2026-12-16. The visual walks below remain to be done.

| View | Keep | Change |
|---|---|---|
| Landing | Source, reading order and cut count | GateQuoteList repeats the opening. Use a preview and dialog. |
| Desk | Notes and Commits are lists that open in place | DeskNotesPanel prints every entry in full. Give each long note its own preview. |
| Task facts | Expand in place above the tabs | TaskFacts repeats workflow, branch and start time in the open body. Show each once, including the full branch. |
| Transcript | Keep text in sequence and calls beside it | StepDetail.Target can copy the start of arbitrary input above the same input. Keep the tool and time when open. Show the complete literal input once. |

Keep these uses as they are apart from the shared preview change.

- Records, step results, reasons, plan instructions, proposals and escalation text already use LongText for separate passages. Keep explicit buttons for the parent brief, owner’s note, titled escalations, role and full account where the surrounding view already identifies the text.
- Keep the Brief tab and conversation readable in place. The reader went there to read the text. Keep proposal editing and open questions visible.
- Findings open beside their verdict. Checks, diagnostics, raw logs and friction belong with their results. Keep failure summaries and recovery actions visible. Preserve literal output.
- Keep task options, choice inputs, answered threads, file trees, budget calculations and territory beside their controls. The plane key, menus and navigation change the view.

### Markdown in the dialog

LongText already gives the original Text to MarkdownText for both preview and labelled openers. Only the clipped line uses FirstWords. Keep the existing renderer and its plain-text fallback for oversized or deeply nested input. HTML stays literal. MarkdownInConversationTests already opens a proposal and checks the rendered list and literal HTML.

## Decided

The person, 2026-12-16: “But we make the foldout title the first few lines of the text, and then show that text once again when it is expanded, which is highly redundant.”

The person, 2026-12-16: “I think this is poor design because we are repeating the word "Account" constantly in the header”

The person, 2026-12-16: “We already have the long-form modal pattern, which seems like a natural fit for this. We show a short clip of the start, with the long-modal popup for the full version.”

The person, 2026-12-16: “Can we also replace the repeated "Open" buttons with an icon and make the whole preview clickable? This should probably apply to our LongText component generally.”

The person, 2026-12-16: “Can we also do a pass over our existing foldouts and LongText usages to see where we're inconsistent with this guideline, and fold any necessary changes into SAL-PL-46? Let's also make sure our modal popup supports markdown formatting.”

## The author's choices

Use one button for the preview text, the space beside it and the trailing Lucide `expand` icon. A subtle hover and a visible focus ring mark the whole target. Keep the icon visible when the text clips. Short inline Markdown keeps its links. Explicit labels such as Brief and Full account stay because those controls have no preview.

Name the group once. Lead each row with the step letter and title. The plan heading already gives the plan address.

    Accounts
    f · Task facts beside the toolbar
    The summary shows workflow, branch and start time…     ⤢

    g · Plan results below the toolbar
    The approval now shows the branch and budget…          ⤢

For a mixed list, keep the gate’s reading order and omit the group heading. Identify file passages and added lines by source. Keep the full step address available on focus and hover. Use the full address in the row when the step belongs to another plan or the title is unavailable.

Use LongText.razor with Text and Title. Its default view shows a short single line in place or clips the first meaningful line beside the expand icon. Give the dialog the step address and title or the file source. The body renders the entire recorded quotation as Markdown once. Keep any cut count visible beside the preview because SAL-CN-10 limits the text stored at the gate. SAL-PL-45e lands changes to the same gate view and manual first.

### Checking the changes

For each step, build and inspect the changed views with `look` in light and dark at desktop and narrow widths. Report the scene, actions and result. Add missing examples in Salon.Mock. Run the affected first-tier tests. Update docs/salon/manual/page.md with each behaviour change. Steps run in order because they share the manual and stylesheet.

## Open

None.

## Steps

- [x] [[a]] {after SAL-PL-45e; by SAL-TK-523; small} **Open landing accounts in LongText.** Pass the plan address and steps from PlanCommands.razor to GateQuoteList.razor. Match each account to its exact step or part. Apply the headings and fallbacks under The author's choices. Replace inline folds with the standard LongText preview and dialog, using the original quotation as Text. Keep missing and cut notices on the landing. Update salon.css and docs/salon/manual/page.md. Replace the fold test in PlanColumnTests with a walk through two accounts sharing an opening. Open the second and verify its identity, formatted heading, emphasis, list, code and final paragraph in the dialog. Inspect a wide Markdown table and a web link at narrow width. Check that the dialog can still be closed and the page keeps its width. Close and open the first to check the content follows the selection. Cover a mixed list with an unresolved step. Build and use `look` on the plan and gate step, adding a scene in Salon.Mock if needed. Check preview activation, Escape, focus return and scroll position in light and dark at desktop and narrow widths. Report the scene, actions and observations.
- [x] [[c]] {after a; by SAL-TK-524; small} **Make the whole text preview clickable.** In Components/LongText.razor and wwwroot/salon.css, make every default long preview a single native button with a trailing expand icon. Give the button a hint, an accessible name identifying the text and its preview, and one tab stop. Keep dialog semantics and return focus to the preview on close. Preserve short inline text and explicit ClosedLabel controls. Update docs/salon/manual/page.md. In LongTextTests exercise opening the right dialog from the preview and closing it. Build and use `look` on a landing and a non-landing example such as Records. Check that the text, gap and icon open the same dialog once, Enter and Space work, and Escape restores focus. Check light and dark at desktop and narrow widths. Report the walks and results.
- [x] [[d]] {after c; by SAL-TK-525; small} **Preview long Desk notes.** In World/DeskNotesPanel.razor keep the section, id and time with each note. Use LongText for the entry, with enough context in the dialog title to identify the note. Preserve short entries in place and read errors outside the fold. In DeskNotesPanelTests open the second of two similar notes, check its formatted content and close it. Inspect the busy Desk with Notes open. Check that closing the dialog returns to the same note without collapsing the list.
- [x] [[e]] {after d; by SAL-TK-527; small} **Show task facts once when expanded.** In Components/TaskFacts.razor and salon.css keep the closed summary useful. When open, put each value in one place and expose the complete branch for copying. Keep an obvious collapse control. In TaskFactsTests exercise a long branch, no branch and a feed update while open. Check a task and a directly selected step in the inspector scene.
- [x] [[f]] {after e; by SAL-TK-528; small} **Avoid repeating tool input.** In Components/StepDetail.razor keep the target preview on a closed provider call. When open, omit the input excerpt above the full input. Retain the tool, time and an accessible collapse control. Keep literal input intact, including whitespace. Preserve salon call states and reports, filtering and scroll position. Exercise plain and JSON input with TranscriptUiTests. Walk open, close and reopen in the transcript scene among neighbouring calls.
- [ ] [[b]] {after f; gate} **Text previews and inline details.** Review Markdown in the landing dialog, return to a Desk note, expanded facts and a tool call beside agent text.
  - Read: account of SAL-PL-46a
  - Read: account of SAL-PL-46c
  - Read: account of SAL-PL-46d
  - Read: account of SAL-PL-46e
  - Read: account of SAL-PL-46f
