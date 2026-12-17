---
task: 20261217-1018-reviewed
address: SAL-TK-505
workflow: reviewed
steps: SAL-PL-42b
stopped: reviewed
started: 2026-12-16T23:18:47Z
ended: 2026-12-16T23:39:30Z
branch: sal/tk-505
base: 2997e98dbdf88f5ff8794cbaaf7aba22d66db4d5
tokens: 296318
by-model: claude-opus-5-5=33938, claude-sonnet-5-5=228442
budget: 0
---

# Task 20261217-1018-reviewed

## Task

> Goal: a test that failed and passed on rerun is easy to read and has the same name on the Usage and Friction pages. Read docs/salon/plans/SAL-PL-42-usage-and-friction.md, AGENTS.md and docs/salon/styles/audit.md. UI text must be plain and human, not "agent writing".
>
> Where: src/Salon.UI/Pages/FrictionPage.razor, Pages/UsagePage.razor (the `Passed` fragment), a shared component in Components/, wwwroot/salon.css. Components/FrictionItems.razor also lists failed test names (`code.test-name`) on the Friction page; it should use the same display. Step a, already merged, reordered Usage, added "All time" to the rerun panel and a stacked table layout for narrow screens (`.usage.stacked`); build on that. The rerun table is not stacked yet.
>
> Wanted:
> - One shared test identifier display: the method in readable words first, then the class. Keep parameters as they are (they may contain dots, parentheses, commas or quotes, so do not split naively). Offer the exact identifier for selection and copying, reachable by keyboard and on a phone, not only by hover. There is no clipboard script in the UI today; if you add one, test it through the existing browser suite (tests/Salon.Engine.Tests/Scripts).
> - A format that is not recognised is shown intact.
> - Both pages say "Passed on rerun" (Friction's heading says "Passed unchanged" today). Usage's "Last" column becomes "Last seen". "Times" becomes a label that names what is counted; check what each page's number counts (Usage: recorded passes per test; Friction: friction items per check and per test) and do not change the numbers.
> - Keep the reason (it failed a check, then passed unchanged) in a hint on both pages, and keep Usage's commit hint.
> - Rows stay grouped on the exact identifier as now, never on the readable form.
>
> Tests: identical method names in different classes, and parameterised cases, stay separate rows with unchanged counts; unfamiliar formats stay intact; the exact identifier is offered. See tests/Salon.UI.Tests/UnchangedPassPageTests.cs and FrictionPageTests.cs. Run the relevant first-tier tests.
>
> Mock: add or extend scenes in src/Salon.Mock/Scenes.cs with a long name, the same method in two classes and a parameterised case, shown on both pages. Do not change src/Salon.Cli/Program.cs.
>
> Docs: update docs/salon/manual/page.md for the changed behaviour and record design decisions in section 3 of docs/salon/design.md.
>
> Inspect with `look` (build first), light and dark, at 1280x720 and 390x844, on both pages. Walk a long name with pointer and keyboard, including selecting and copying it. On a phone it must not break mid-word where that can be avoided. In your account give the scene, steps, result and any view not looked at.
>
> The step's line, as the user approved it: **Readable reruns on both pages.** In Pages/FrictionPage.razor, Pages/UsagePage.razor, Components/ and wwwroot/salon.css share a test identifier display. Lead with the method in readable words, then the class. Preserve parameters and offer the exact identifier for selection and copying. Keep unfamiliar formats intact. Use Passed on rerun, Last seen for the timestamp and a count label that names what was counted. Retain the reason in a hint. Test identical methods in different classes and parameterised cases without merging rows or altering counts. Walk a long name on both pages.
>
> This is step SAL-PL-42b of the plan in docs/salon/plans/SAL-PL-42-usage-and-friction.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The docs, plan tick and report are done, and I'm writing up the account now.  **Readable reruns on both pages (SAL-PL-42b) is built.** The build passed, and the UI tests I selected passed (`Salon.UI.Tests`: 3402 passed, 0 failed). I did not run the whole suite.  **What changed** - **One display:** the new `Components/TestName.razor` is used by Usage, the Friction table and Friction's item list. It shows the method in words, its parameters as written, then the class with its namespace. - **Exact name:** "Full name" opens a read-only field holding it. I added no clipboard script, so there was nothing new for the browser suite. - **Unfamiliar formats:** these are shown intact. - **Labels:** both pages say "Passed on rerun" and head the count "Reruns". Usage says "Last seen". The reason stays in the heading's hint, the commit hint stays, and the counts and grouping are unchanged. - **Narrow screens:** the rerun list on Usage now stacks. - **Mock, tests and docs:** the `friction` scene has a long name, one method in two classes and a parameterised case. I updated the UI tests, `manual/page.md` and section 3 of `design.md`, and ticked step b.  **What I looked at, in the `friction` scene**  \| Page \| Size and theme \| Steps \| Result \| \|---\|---\|---\|---\| \| Usage \| 1280x720 light \| scrolled to the list \| four rows, counts 2, 1, 1, 1 \| \| Usage \| 1280x720 dark \| hovered the heading; clicked "Full name", clicked the field, Ctrl+A \| hint shown; exact parameterised name selected \| \| Usage \| 390x844 light \| scrolled to the list \| rows stacked, names break between words \| \| Usage \| 390x844 dark \| Tab to the long name, Enter, Tab, Ctrl+A \| whole long name selected \| \| Friction \| 1280x720 light and dark \| scrolled; in dark, the long name was open and selected, and the item list was in view \| readable \| \| Friction \| 390x844 light \| Tab to the long name, Enter, Tab, Ctrl+A \| whole long name selected \| \| Friction \| 390x844 dark \| top of the page \| long name breaks between words \|  The long name does break mid-word inside the "Full name" field on a phone, since it has no spaces.  **Not looked at:** Friction's item list in light theme or at phone width, and the lower test rows on Friction at phone width in dark.  **Not verified:** the actual copy to the clipboard, and long press on a real phone.  **Follow-up:** the page's friction items, including those in the task view, now say "passed on rerun". The CLI and summaries still say "passed unchanged", because that name is in `Salon.Core`, outside what this step may change. | 228442 | 41c2242a |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Change meets SAL-PL-42b; checked by look and tests   Built and looked at the `friction` scene. Usage and Friction at 390x844 (light), scrolled to the lists: rows stack, the long name breaks between words, and the parameterised case keeps its quoted dots and brackets. Friction at 1280x720 (dark), opened one test's "Full name": the exact name appears in a read-only field, and the two QueueTests/LeaseTests rows stay apart with count 2 each. The selected tests pass (UnchangedPassPageTests, FrictionPageTests: 16 passed). The parser in TestName.razor only reads names that are plainly namespace.class.method with at most one quoted-aware bracket group, and shows anything else intact. Rows are keyed on the exact name. Counts are unchanged. - note: Every disclosure is named just "Full name"   There are 4 on Usage and 12 on Friction with the same spoken name. A screen-reader user tabbing through hears "Full name" with nothing saying which test it belongs to (the textarea's label is also the same, "Full test name"). A follow-up could add the method's words to the accessible name. - follow-up: "passed unchanged" is still the Core name of the kind   FrictionItems.razor overrides Friction.Name for FrictionKind.PassedUnchanged inline with "passed on rerun". The CLI and summaries still say "passed unchanged" because Salon.Core lay outside what this step could write. Renaming it in Friction.Name would remove the override. - unverified: Clipboard copy and long press on a real phone   look cannot show a clipboard or a touch long press. I checked that the field is focusable and holds the exact name; I did not check copying. | 67876 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `86FEC8D291BFA01F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,137 tests passed

## Tool calls

- implement attempt 1: `read_file` 41, `list_files` 2, `search_files` 29, `build` 1, `test` 1, `look` 11, `plan_step` 1
- review attempt 1: `read_file` 5, `search_files` 5, `build` 1, `look` 3, `test` 1

## Session compressions

- implement attempt 1: 1

## Brought up to date

- 2997e98d on sal/pl-42 merged into its work as d6a71614, and its base from there

## Friction

- waited: 7 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- note: Change meets SAL-PL-42b; checked by look and tests   Built and looked at the `friction` scene. Usage and Friction at 390x844 (light), scrolled to the lists: rows stack, the long name breaks between words, and the parameterised case keeps its quoted dots and brackets. Friction at 1280x720 (dark), opened one test's "Full name": the exact name appears in a read-only field, and the two QueueTests/LeaseTests rows stay apart with count 2 each. The selected tests pass (UnchangedPassPageTests, FrictionPageTests: 16 passed). The parser in TestName.razor only reads names that are plainly namespace.class.method with at most one quoted-aware bracket group, and shows anything else intact. Rows are keyed on the exact name. Counts are unchanged. - note: Every disclosure is named just "Full name"   There are 4 on Usage and 12 on Friction with the same spoken name. A screen-reader user tabbing through hears "Full name" with nothing saying which test it belongs to (the textarea's label is also the same, "Full test name"). A follow-up could add the method's words to the accessible name. - follow-up: "passed unchanged" is still the Core name of the kind   FrictionItems.razor overrides Friction.Name for FrictionKind.PassedUnchanged inline with "passed on rerun". The CLI and summaries still say "passed unchanged" because Salon.Core lay outside what this step could write. Renaming it in Friction.Name would remove the override. - unverified: Clipboard copy and long press on a real phone   look cannot show a clipboard or a touch long press. I checked that the field is focusable and holds the exact name; I did not check copying."

## Files reported changed

- `docs/salon/design.md`
- `docs/salon/manual/page.md`
- `src/Salon.Mock/MockOutput.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/FrictionItems.razor`
- `src/Salon.UI/Components/TestName.razor`
- `src/Salon.UI/Pages/FrictionPage.razor`
- `src/Salon.UI/Pages/UsagePage.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/FrictionPageTests.cs`
- `tests/Salon.UI.Tests/UnchangedPassPageTests.cs`
