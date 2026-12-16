# Landing accounts open under their source

## Goal

Scan the accounts at a landing by step. Open one and read its first sentence once.

Territory: src/Salon.UI/Components/GateQuoteList.razor, src/Salon.UI/wwwroot/salon.css, src/Salon.Mock/**, tests/Salon.UI.Tests/PlanColumnTests.cs, docs/salon/manual/page.md

## What is there already

SAL-CN-10 gives each quotation a source and the text kept at the gate. GateQuoteList.razor prints the source, then uses LongText.FirstWords as the summary of a long quotation. The summary remains visible above the complete Markdown when opened. PlanColumnTests covers folding and the cut count.

## Decided

The person, 2026-12-16: “But we make the foldout title the first few lines of the text, and then show that text once again when it is expanded, which is highly redundant.”

## The author's choices

Make the existing source heading the only disclosure control. For example, two accounts with identical openings can still be distinguished by their step addresses.

    ▸ Account of SAL-PL-40f
    ▾ Account of SAL-PL-40g
      The approval now shows the branch and budget separately.

Use the same rule for long file passages and added lines. Render the stored Markdown intact so a heading, link or list at the start survives. Keep short quotations inline. SAL-PL-45e lands changes to the same gate view and manual first.

## Open

None.

## Steps

- [ ] [[a]] {after SAL-PL-45e; small} **Use the source as the foldout title.** In GateQuoteList.razor and salon.css, make each long quotation’s source a single, keyboard-operable heading with a disclosure arrow and an accessible expanded state. Keep the source visible once in both states. Show the quoted text only in the open body. Preserve missing and cut notices outside the fold. Update docs/salon/manual/page.md. Extend PlanColumnTests with two accounts sharing an opening and distinct step addresses. Verify that the reader can open the intended account independently and its opening appears once. Build and use `look` on the plan and its gate step, adding a scene in Salon.Mock if needed. Inspect closed, open and closed again with pointer and keyboard, in light and dark at desktop and narrow widths. Report the scene, actions and observations.
- [ ] [[b]] {after a; gate} **Landing accounts without repetition.** Review the closed headings and the opened account on the plan and gate step.
  - Read: account of SAL-PL-46a
