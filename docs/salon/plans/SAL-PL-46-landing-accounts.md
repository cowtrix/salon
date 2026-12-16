# Landing accounts by step

## Goal

Scan the accounts at a landing by step. Open one and read its first sentence once.

Territory: src/Salon.UI/Components/GateQuoteList.razor, src/Salon.UI/Components/PlanCommands.razor, src/Salon.UI/wwwroot/salon.css, src/Salon.Mock/**, tests/Salon.UI.Tests/PlanColumnTests.cs, docs/salon/manual/page.md

## What is there already

SAL-CN-10 gives each quotation a source and the text kept at the gate. GateQuoteList.razor prints the source, then uses LongText.FirstWords as the summary of a long quotation. The summary remains visible above the complete Markdown when opened. PlanColumnTests covers folding and the cut count.

## Decided

The person, 2026-12-16: “But we make the foldout title the first few lines of the text, and then show that text once again when it is expanded, which is highly redundant.”

The person, 2026-12-16: “I think this is poor design because we are repeating the word "Account" constantly in the header”

## The author's choices

Name the group once. Lead each row with the step letter and title. The plan heading already gives the plan address.

    Accounts
    ▸ f · Task facts beside the toolbar
    ▾ g · Plan results below the toolbar
      The approval now shows the branch and budget separately.

For a mixed list, keep the gate’s reading order and omit the group heading. Identify file passages and added lines by source. Keep the full step address available on focus and hover. Use the full address in the row when the step belongs to another plan or the title is unavailable.

Render the stored Markdown intact so a heading, link or list at the start survives. Keep short quotations inline. SAL-PL-45e lands changes to the same gate view and manual first.

## Open

None.

## Steps

- [ ] [[a]] {after SAL-PL-45e; small} **Identify accounts by step.** Pass the plan address and steps from PlanCommands.razor to GateQuoteList.razor. Match the recorded account source to the exact step or part. Apply the headings and fallbacks under The author's choices to inline and folded quotations. Keep stored sources unchanged. In GateQuoteList.razor and salon.css make each long quotation’s heading the only disclosure control, with keyboard access and an accessible expanded state. Show the quoted text only in the open body. Preserve missing and cut notices outside the fold. Update docs/salon/manual/page.md. Extend PlanColumnTests with two accounts sharing an opening and distinct step addresses. Verify that the reader can open the intended account independently and its opening appears once. Check a mixed list with an unresolved step. Build and use `look` on the plan and its gate step, adding a scene in Salon.Mock if needed. Inspect closed, open and closed again with pointer and keyboard, in light and dark at desktop and narrow widths. Report the scene, actions and observations.
- [ ] [[b]] {after a; gate} **Landing accounts without repetition.** Review the closed headings and the opened account on the plan and gate step.
  - Read: account of SAL-PL-46a
