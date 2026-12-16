# Landing accounts by step

## Goal

Scan a short preview for each step. Open the selected account in the existing long-text dialog without shifting the landing.

Territory: src/Salon.UI/Components/GateQuoteList.razor, src/Salon.UI/Components/PlanCommands.razor, src/Salon.UI/wwwroot/salon.css, src/Salon.Mock/**, tests/Salon.UI.Tests/PlanColumnTests.cs, docs/salon/manual/page.md

## What is there already

SAL-CN-10 gives each quotation a source and the text kept at the gate. GateQuoteList.razor prints the source, then uses LongText.FirstWords as the summary of a long quotation. The summary remains visible above the complete Markdown when opened. PlanColumnTests covers folding and the cut count.

## Decided

The person, 2026-12-16: “But we make the foldout title the first few lines of the text, and then show that text once again when it is expanded, which is highly redundant.”

The person, 2026-12-16: “I think this is poor design because we are repeating the word "Account" constantly in the header”

The person, 2026-12-16: “We already have the long-form modal pattern, which seems like a natural fit for this. We show a short clip of the start, with the long-modal popup for the full version.”

## The author's choices

Name the group once. Lead each row with the step letter and title. The plan heading already gives the plan address.

    Accounts
    f · Task facts beside the toolbar
    The summary shows workflow, branch and start time…     Open

    g · Plan results below the toolbar
    The approval now shows the branch and budget…          Open

For a mixed list, keep the gate’s reading order and omit the group heading. Identify file passages and added lines by source. Keep the full step address available on focus and hover. Use the full address in the row when the step belongs to another plan or the title is unavailable.

Use LongText.razor with Text and Title. Its default view shows a short single line in place or clips the first meaningful line beside Open. Give the dialog the step address and title or the file source. The body renders the entire recorded quotation as Markdown once. Keep any cut count visible beside the preview because SAL-CN-10 limits the text stored at the gate. SAL-PL-45e lands changes to the same gate view and manual first.

## Open

None.

## Steps

- [ ] [[a]] {after SAL-PL-45e; small} **Open landing accounts in LongText.** Pass the plan address and steps from PlanCommands.razor to GateQuoteList.razor. Match each account to its exact step or part. Apply the headings and fallbacks under The author's choices. Replace inline folds with the standard LongText preview and dialog, using the original quotation as Text. Keep missing and cut notices on the landing. Update salon.css and docs/salon/manual/page.md. Replace the fold test in PlanColumnTests with a walk through two accounts sharing an opening. Open the second and verify its identity, Markdown and final paragraph. Close and open the first to check the content follows the selection. Cover a mixed list with an unresolved step. Build and use `look` on the plan and gate step, adding a scene in Salon.Mock if needed. Check preview, Open, Escape, focus return and scroll position in light and dark at desktop and narrow widths. Report the scene, actions and observations.
- [ ] [[b]] {after a; gate} **Landing previews and full accounts.** Review the preview list, the selected account in its dialog and the return to the same row on both views.
  - Read: account of SAL-PL-46a
