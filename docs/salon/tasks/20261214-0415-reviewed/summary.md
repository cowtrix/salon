---
task: 20261214-0415-reviewed
address: SAL-TK-372
workflow: reviewed
steps: SAL-PL-30c
stopped: reviewed
started: 2026-12-13T17:16:01Z
ended: 2026-12-13T17:30:01Z
branch: sal/tk-372
base: 242c2e93006ca44ed5d95135d86f8fe37d03f0eb
tokens: 246439
by-model: claude-opus-5-5=61779, claude-sonnet-5-5=122881
budget: 0
---

# Task 20261214-0415-reviewed

## Task

> Build SAL-PL-30c of docs/salon/plans/SAL-PL-30-gates-show-and-ask.md. Its line is the specification and salon gives it to you; also read that document's "Decided", above all "What is read is shown at the gate" and "Words on the page". Why: the person wants "a gate which has a 'please read' note" to present that information to them "in that one spot".
>
> SAL-PL-30b is merged. The data is there: PlanLandingView.Quotes (src/Salon.Core/PlanView.cs), each a GateQuote (src/Salon.Core/GateQuotes.cs) with Source (the heading, already written), Text (markdown), Found, and Left (characters cut from the end). Show all of it: a reference not found says so under its heading rather than being left out, and a cut quotation says that it is cut.
>
> Where the code is:
> - src/Salon.UI/Components/PlanCommands.razor, the section labelled "Landing". It is drawn both for the whole plan and for the gate's step, and both for a waiting landing and an approved one.
> - src/Salon.UI/Components/LongText.razor and MarkdownText.cs draw long text. LongText puts anything over one line behind an "Open" dialog, which would leave an ordinary passage unread at the gate. A quotation should be readable where it stands, with only a long one folded.
> - src/Salon.Mock/Scenes.cs (the list of scenes) and MockWorld.cs, which builds a PlanLandingView near its Landing property and needs to carry the quotations.
>
> The quoted words come from files and from agents' accounts, so draw them only through what already draws untrusted markdown. SAL-PL-30d is building at the same time and may edit PlanView.cs and the landing's data, and SAL-PL-30e, 30g and 30h later add to this scene and section: keep your edits to the shared files small. Choices are not yours to draw.
>
> Done when: the line's behaviour holds; a test in tests/Salon.UI.Tests checks that the page shows the quoted text at the gate; docs/salon/manual/page.md says what a gate shows and lists `gate-asks`; you have looked at the scene with `look`, light, dark and narrow; build and tests pass.
>
> The step's line, as the user approved it: **The page shows what to read.** The landing section of `src/Salon.UI/Components/PlanCommands.razor` shows each quotation of `PlanLandingView` under a heading that names the quotation's source and says nothing more, with markdown drawn as long text is, and a long quotation folded. `src/Salon.Mock/Scenes.cs` gains a scene `gate-asks` with a gate that has two quotations, one not found. `docs/salon/manual/page.md` says what a gate shows and lists the scene. A test checks that the page shows the quoted text at the gate. The step looks at the scene with `look`, light and dark, and at a narrow width.
>
> This is step SAL-PL-30c of the plan in docs/salon/plans/SAL-PL-30-gates-show-and-ask.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The page now shows each quotation at the gate, both on the whole plan and on the gate's step, and for waiting and approved landings. I ticked SAL-PL-30c.  **What a gate shows** - Each quotation sits under its source and is drawn as markdown where it stands. - A reference that wasn't found says "Not found" under its heading. - A quotation over 1,200 characters or 20 lines folds under its first line. Those two limits are my own choice. - A cut quotation says "Cut: N more characters", outside the fold so you see it without opening it.  **What changed** - The drawing is in a new component, `GateQuoteList.razor`, with one line added to `PlanCommands.razor` and a few CSS rules. - There is a new `gate-asks` scene, two tests in `PlanColumnTests.cs`, and updates to `page.md` and SAL-CN-10, which still said the page did not show quotations. - I added no package or project references.  **Checks** - The build passes, and the UI tests I ran pass. - I looked at `gate-asks` on the list and plane views, in light and dark, and at 760 px wide. To see folding and cutting I lengthened the scene temporarily, then removed that, so the committed scene has just the two quotations.  **Not verified** - At 420 px wide the right-hand column is off screen, so I couldn't view the quotations at phone width. That layout was there before this change. - I did not run the process-tier tests, since nothing here starts git, salon or a server. | 122881 | d6e53f34 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No blocking finding. SAL-PL-30c is built whole and its tick is right. Each quotation stands under its source at the gate, on the whole plan and on the gate's step, for waiting and approved landings. A reference not found says "Not found", and a cut quotation says so outside the fold. The quoted words and their sources are drawn through MarkdownText, and a folded quotation's first line is plain encoded text. I built the project, ran PlanColumnTests and SkinSeamTests (72 passed), and looked at `gate-asks` on /list and /plane, light at 1440 px and dark at 760 px. - Minor, not blocking: src/Salon.UI/Components/GateQuoteList.razor draws an empty bordered block for a quotation that was found but has no text, such as a heading with nothing beneath it (`Plans.SectionOf` returns "" there). The person sees a heading with nothing under it and no word why. `salon plan show` has the same gap, so a later step could settle both. - Minor, not blocking: on the whole plan, the first quotation's heading sits tight against the landing's own text above it ("The record lands."), because `.gate-quote` in src/Salon.UI/wwwroot/salon.css has only a bottom margin. SAL-PL-30e works in this section next and could add the space. - Not verified: I did not see a folded or cut quotation in a browser, because the scene has only the two short quotations its line asks for. I checked folding and cutting by reading the code and through the test `A_long_quotation_is_folded_and_a_cut_one_says_so_outside_the_fold`. I did not check the author's report that the column is off screen at 420 px; the change does not touch the column's width rules. I did not run the process tier, and nothing changed here starts git, salon or a server. | 123558 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `30799FE711FB4A56`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,148 tests passed

## Tool calls

- implement attempt 1: `build` 3, `test` 2, `look` 4, `plan_step` 1
- review attempt 1: `build` 1, `look` 2, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- No blocking finding. SAL-PL-30c is built whole and its tick is right. Each quotation stands under its source at the gate, on the whole plan and on the gate's step, for waiting and approved landings. A reference not found says "Not found", and a cut quotation says so outside the fold. The quoted words and their sources are drawn through MarkdownText, and a folded quotation's first line is plain encoded text. I built the project, ran PlanColumnTests and SkinSeamTests (72 passed), and looked at `gate-asks` on /list and /plane, light at 1440 px and dark at 760 px. - Minor, not blocking: src/Salon.UI/Components/GateQuoteList.razor draws an empty bordered block for a quotation that was found but has no text, such as a heading with nothing beneath it (`Plans.SectionOf` returns "" there). The person sees a heading with nothing under it and no word why. `salon plan show` has the same gap, so a later step could settle both. - Minor, not blocking: on the whole plan, the first quotation's heading sits tight against the landing's own text above it ("The record lands."), because `.gate-quote` in src/Salon.UI/wwwroot/salon.css has only a bottom margin. SAL-PL-30e works in this section next and could add the space. - Not verified: I did not see a folded or cut quotation in a browser, because the scene has only the two short quotations its line asks for. I checked folding and cutting by reading the code and through the test `A_long_quotation_is_folded_and_a_cut_one_says_so_outside_the_fold`. I did not check the author's report that the column is off screen at 420 px; the change does not touch the column's width rules. I did not run the process tier, and nothing changed here starts git, salon or a server."

## Files reported changed

- `docs/salon/concepts/SAL-CN-10-gate.md`
- `docs/salon/manual/page.md`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/GateQuoteList.razor`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
