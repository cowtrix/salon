# Clickable text previews and landing accounts

## Goal

Open long text anywhere in salon by pressing the preview. Scan a short preview for each step. Open the selected account in the existing long-text dialog without shifting the landing.

Territory: src/Salon.UI/Components/LongText.razor, tests/Salon.UI.Tests/LongTextTests.cs, src/Salon.UI/Components/GateQuoteList.razor, src/Salon.UI/Components/PlanCommands.razor, src/Salon.UI/wwwroot/salon.css, src/Salon.Mock/**, tests/Salon.UI.Tests/PlanColumnTests.cs, docs/salon/manual/page.md

## What is there already

SAL-CN-10 gives each quotation a source and the text kept at the gate. GateQuoteList.razor prints the source, then uses LongText.FirstWords as the summary of a long quotation. The summary remains visible above the complete Markdown when opened. PlanColumnTests covers folding and the cut count.

## Decided

The person, 2026-12-16: “But we make the foldout title the first few lines of the text, and then show that text once again when it is expanded, which is highly redundant.”

The person, 2026-12-16: “I think this is poor design because we are repeating the word "Account" constantly in the header”

The person, 2026-12-16: “We already have the long-form modal pattern, which seems like a natural fit for this. We show a short clip of the start, with the long-modal popup for the full version.”

The person, 2026-12-16: “Can we also replace the repeated "Open" buttons with an icon and make the whole preview clickable? This should probably apply to our LongText component generally.”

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

## Open

None.

## Steps

- [ ] [[a]] {after SAL-PL-45e; small} **Open landing accounts in LongText.** Pass the plan address and steps from PlanCommands.razor to GateQuoteList.razor. Match each account to its exact step or part. Apply the headings and fallbacks under The author's choices. Replace inline folds with the standard LongText preview and dialog, using the original quotation as Text. Keep missing and cut notices on the landing. Update salon.css and docs/salon/manual/page.md. Replace the fold test in PlanColumnTests with a walk through two accounts sharing an opening. Open the second and verify its identity, Markdown and final paragraph. Close and open the first to check the content follows the selection. Cover a mixed list with an unresolved step. Build and use `look` on the plan and gate step, adding a scene in Salon.Mock if needed. Check preview activation, Escape, focus return and scroll position in light and dark at desktop and narrow widths. Report the scene, actions and observations.
- [ ] [[c]] {after a; small} **Make the whole text preview clickable.** In Components/LongText.razor and wwwroot/salon.css, make every default long preview a single native button with a trailing expand icon. Give the button a hint, an accessible name identifying the text and its preview, and one tab stop. Keep dialog semantics and return focus to the preview on close. Preserve short inline text and explicit ClosedLabel controls. Update docs/salon/manual/page.md. In LongTextTests exercise opening the right dialog from the preview and closing it. Build and use `look` on a landing and a non-landing example such as Records. Check that the text, gap and icon open the same dialog once, Enter and Space work, and Escape restores focus. Check light and dark at desktop and narrow widths. Report the walks and results.
- [ ] [[b]] {after c; gate} **Clickable previews and landing accounts.** Review the shared preview on both surfaces, the selected account in its dialog and the return to the same row.
  - Read: account of SAL-PL-46a
  - Read: account of SAL-PL-46c
