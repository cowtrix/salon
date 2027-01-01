---
task: 20270101-2234-assembled
address: SAL-TK-1295
workflow: assembled
stopped: reviewed
started: 2027-01-01T11:34:13Z
ended: 2027-01-01T12:39:58Z
branch: sal/tk-1295
base: 6bd36dd00ab6acf4cb394e21110b14e7e2dab791
tokens: 549098
by-model: claude-opus-5-6=185187, claude-sonnet-5-6=178724
budget: 0
---

# Task 20270101-2234-assembled

## Task

> Draw the comparison of a Specialist's definition so that it can be read in the narrow column, and shorten the message of an inactive Specialist.
>
> ## What the person said (feedback 40, of the column of the Specialist `page`)
>
> > Specialist definition diff view is poor, shoving 3 columns into a narrow space where the value can be long text. Consider an alternative layout for diffing specialist state. "Accepted here" and "Committed now" are bad columns names, prefer "Current" and "Proposed". Long string should be behind our long-text viewer pattern anyway.
> >
> > Additionally, consider specialist message "Not activated on this machine. It takes no turn, dispatches nothing and spends nothing." <- bad error message. Just say "Not Activated - will do nothing until you accept the pending definition."
>
> What follows was found by reading the code. Nothing was run.
>
> ## Where
>
> - `src/Salon.UI/World/SpecialistColumn.razor`: the section `specialist-difference`, and `Compared`, which draws the table `grant-comparison` of three columns.
> - `src/Salon.Core/SpecialistComparison.cs`: makes the rows (`GrantRow`). Lists are joined with commas into one string, and a goal or progress may be many lines.
> - `src/Salon.UI/Components/LongText.razor`: the long-text viewer. It shows a short single line where it stands, and the first line of anything longer, which opens whole in a dialog. `SpecialistPanel.razor` uses it for Goal and Progress.
> - `src/Salon.UI/wwwroot/salon.css`: `.grant-comparison` and `.grant-same`. At 640 pixels or narrower the cells are already blocks.
> - The message stands in three places: `src/Salon.Engine/SpecialistPictures.cs`, `src/Salon.Mock/MockWorld.Specialists.cs` and `src/Salon.Mock/Scenes.cs`.
>
> ## What is wanted
>
> 1. **A block for each field, at every width**, in place of the table. The field's name heads the block. Under it stand the two values, one below the other, each under its label: "Current", then "Proposed".
> 2. **Nothing accepted yet.** An inactive Specialist with nothing accepted has "None" as the current value of every field. Show its proposed values alone there, with no "Current: None" on each field. Tell this case by the difference having nothing accepted (`SpecialistDifference.From` is null), and not by a value that reads "None": a field of an accepted definition may truly be "None", and is then shown.
> 3. **Long values through `LongText`**, for both values, with a title that says the field and which of the two it is. Keep its own rule for what is long.
> 4. **Fields that are the same** stay folded behind their count, and show their one value once.
> 5. **The names.** "Accepted here" and "Committed now" are gone from the page. 
> 6. **The message** of an inactive Specialist is, word for word: "Not Activated - will do nothing until you accept the pending definition."
>
> Leave as they are: which rows wait, the mark "waits for you" on a waiting row of an active Specialist, "Declined", the list "Withdrawn already", the buttons and what they send, and that a drawn difference stays until the column is opened again or an act is done. `SpecialistComparison` needs no change unless the layout truly requires one.
>
> ## Take care
>
> - The markup must tell a screen reader which value belongs to which field and label. The roles and `data-label` of the old table go with the table; a list of terms or headed groups fits blocks.
> - A dialog of `LongText` that is open must not close because the feed reports a change.
> - Read `docs/salon/styles/visual.md`, `layout.md` and `language.md` before you choose the look.
> - `tests/Salon.UI.Tests/older-styles.txt` lists older style declarations, among them those of `.grant-comparison`. Delete the lines of the declarations you remove. Add none.
> - `SAL-PL-114` is changing other parts of `layout.md`, `page.md` and `Scenes.cs` on its own branch. Change only the passages named here, so that the two merge.
>
> ## Documents
>
> - `docs/salon/styles/layout.md`, the item that begins "A Specialist's difference stands open": its last three sentences describe the table and the width of 640 pixels.
> - `docs/salon/manual/page.md`, the items "Definition and Activate" and "Local grant".
>
> ## How to tell it is done
>
> - Tests in `tests/Salon.UI.Tests` show: a field that differs has its two values under "Current" and "Proposed"; an inactive Specialist with nothing accepted shows proposed values alone; a long goal shows its first line and opens whole; fields that are the same are behind their count.
> - `SpecialistToolbarTests` still shows that the buttons send the difference that is drawn. Its first difference test looks for table rows, and may be changed to the new markup.
> - The scenes `specialist-operations` and `specialist-paired` were looked at, where the step can look, at 390 and 1280 pixels, in light and dark: nothing scrolls sideways and every value is read whole or opens whole.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The Specialist's definition comparison is now one block per field at every width, and the inactive message is your sentence, word for word. The build passed and the selected first-tier tests passed. The full checks and the process tier were not run.  **What changed** - **Layout:** each field's name heads its block, with "Current" above "Proposed". Fields that are the same stay behind their count and show one value, with no label. "Accepted here" and "Committed now" are gone from the page. - **Long values:** both go through `LongText`, with titles such as "Current goal" and "Proposed goal". A test shows an open dialog stays open when the feed reports a change. - **Message:** changed in the engine and both mock files. - **Docs and styles:** updated `layout.md` and `page.md`, and removed the old table's lines from `older-styles.txt`. - **Mock:** I gave the "Mixed" Specialist a long, two-paragraph proposed goal, so `specialist-operations` shows the long-text case. Its Goal is now one of the waiting fields.  **Choices you might change** - With nothing accepted, each field still has the "Proposed" label over its value; only "Current" is left out. If "alone" meant no label either, that is a one-line change. - "(waits for you)" now sits beside the field's name instead of after the proposed value, which would have put it on a line of its own.  **Looked at** - I looked at `specialist-operations` and `specialist-paired` at 390 and 1280 pixels, with light and dark split between them rather than every combination. I saw no sideways scrolling, and the long goal opened whole. - I checked the new message on `specialist-states`.  **Not verified** - Nobody has heard it in a screen reader. - From reading the code only: because `LongText` reads short values as Markdown, a value that is just `*` would draw as an empty bullet. The old table showed the character. I listed this as a follow-up. | 149950 | 2cc437b9 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: Field blocks not heard in a screen reader   By the markup of `Compared` in src/Salon.UI/World/SpecialistColumn.razor, each field is an h4 over a dl of Current and Proposed. To confirm, open `mixed` in the scene specialist-operations with a screen reader and go through Local grant. Expect the field's name as a heading, then "Current" with its value and "Proposed" with its value. The long goal should be a button named "Proposed goal: …". - follow-up: No test of an accepted field that is truly "None"   The code is right: it decides by `difference.From is not null`. But the tests in SpecialistToolbarTests would also pass if Current were hidden wherever its value reads "None", which the task warned against. `With_nothing_accepted_only_the_proposed_values_are_shown` covers only a proposed "None". A Specialist accepted with no workflows or rights, whose definition now proposes one, should show "Current: None". - follow-up: A value that is only `*` would draw as an empty bullet   Read in the code, not seen. `LongText` draws short values as Markdown, so a source or territory that is the single glob `*` becomes an empty list item; the old table showed the character. Globs with a slash are safe, also several in one list such as `src/**, tests/**`: `PathStars` in MarkdownText.cs keeps their stars and MarkdownTests holds that. A mend belongs in MarkdownText or in a plain-text form of LongText. - follow-up: "Proposed" stands ten times on an inactive Specialist   With nothing accepted, each of the ten fields of `dormant` repeats the label "Proposed" over its only value. The task's "proposed values alone" allows this. Leaving the label out there, as the fields that are the same already do, would shorten the column by ten lines. This is the person's choice. | 196416 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: The Specialist's definition comparison is now one block per field at every width, and the inactive message is your sentence, word for word. I've also resolved the conflict with `main`. After the merge the build passed and all 5,300 first-tier UI tests passed. The process tier and the rest of the full test check were not run.  **The conflict** `main` had moved the old table's font weights in `salon.css` to variables, and my change replaces that table. I kept the new blocks and dropped the table's rules from `salon.css` and `older-styles.txt`, so nothing from `main`'s change is needed there.  **What changed** - **Layout:** each field's name heads its block, with "Current" above "Proposed". Fields that are the same stay behind their count and show one value, with no label. "Accepted here" and "Committed now" are gone from the page. - **Long values:** both go through `LongText`, with titles such as "Current goal" and "Proposed goal". A test shows an open dialog stays open when the feed reports a change. - **Message:** changed in the engine and both mock files. - **Docs:** updated `layout.md` and `page.md`. - **Mock:** I gave the "Mixed" Specialist a long, two-paragraph proposed goal, so `specialist-operations` shows the long-text case. Its Goal is now one of the waiting fields.  **Choices you might change** - With nothing accepted, each field still has the "Proposed" label over its value; only "Current" is left out. If "alone" meant no label either, that is a one-line change. - "(waits for you)" now sits beside the field's name instead of after the proposed value, where it would have taken a line of its own.  **Looked at** - Before the merge, I looked at `specialist-operations` and `specialist-paired` at 390 and 1280 pixels, with light and dark split between them rather than every combination. - After the merge, I rechecked `specialist-operations` at 390 pixels, `specialist-paired` at 1280 pixels in dark, and the new message on `specialist-states`. - I saw no sideways scrolling, and the long goal opened whole.  **Not verified** - Nobody has heard it in a screen reader. - From reading the code only: because `LongText` reads short values as Markdown, a value that is just `*` would draw as an empty bullet. The old table showed the character. I listed this as a follow-up. | 28774 | e3087f57 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: Field blocks not heard in a screen reader   Still open from attempt 1; no tool of the task can give it. By the markup of `Compared` in src/Salon.UI/World/SpecialistColumn.razor, each field that differs is an h4 over a dl of Current and Proposed. To confirm, open `mixed` in the scene specialist-operations with a screen reader and go through Local grant. Expect the field's name as a heading, then "Current" with its value and "Proposed" with its value. The long goal should be a button whose name begins "Proposed goal:". - follow-up: No test of an accepted field that is truly "None"   Still open from attempt 1. The code is right: it decides by `difference.From is not null`. But SpecialistToolbarTests would also pass if Current were hidden wherever its value reads "None", which the task warned against. `With_nothing_accepted_only_the_proposed_values_are_shown` covers only a proposed "None". The missing row: a Specialist accepted with no rights, whose definition now proposes one, shows "Current: None". - follow-up: A value that is only `*` would draw as an empty bullet   Still open from attempt 1, read in the code and not seen. `LongText` draws a short value as Markdown, so a source or territory that is the single glob `*` would become an empty list item, where the old table showed the character. `docs/**` was seen drawn whole. A mend belongs in MarkdownText or in a plain-text form of LongText, not in this column. - follow-up: "Proposed" stands ten times on an inactive Specialist   Still so, as seen on `dormant` in specialist-paired and specialist-states: with nothing accepted, each of the ten fields repeats the label "Proposed" over its only value. The task's "proposed values alone" allows it. Leaving the label out there, as the fields that are the same already do, would shorten the column by ten lines. This is the person's choice. | 173958 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `DF5324D104E7C1F4`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 14,096 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 14,099 tests passed

## Tool calls

- implement attempt 1: `read_file` 24, `search_files` 18, `build` 5, `test` 2, `look` 5, 1 refused
- review attempt 1: `read_file` 25, `build` 1, `search_files` 11, `look` 7, `test` 1
- implement attempt 2: `search_files` 6, `read_file` 6, `build` 1, `test` 1, `look` 3
- review attempt 2: `read_file` 15, `search_files` 7, `build` 1, `look` 5, `test` 1

## Gate decisions

- approve: approved

## Friction

- refused: implement attempt 1: `read_file` refused once: "This file has 1 part(s). Give part from 1."
- waited: 28 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: Field blocks not heard in a screen reader   By the markup of `Compared` in src/Salon.UI/World/SpecialistColumn.razor, each field is an h4 over a dl of Current and Proposed. To confirm, open `mixed` in the scene specialist-operations with a screen reader and go through Local grant. Expect the field's name as a heading, then "Current" with its value and "Proposed" with its value. The long goal should be a button named "Proposed goal: …". - follow-up: No test of an accepted field that is truly "None"   The code is right: it decides by `difference.From is not null`. But the tests in SpecialistToolbarTests would also pass if Current were hidden wherever its value reads "None", which the task warned against. `With_nothing_accepted_only_the_proposed_values_are_shown` covers only a proposed "None". A Specialist accepted with no workflows or rights, whose definition now proposes one, should show "Current: None". - follow-up: A value that is only `*` would draw as an empty bullet   Read in the code, not seen. `LongText` draws short values as Markdown, so a source or territory that is the single glob `*` becomes an empty list item; the old table showed the character. Globs with a slash are safe, also several in one list such as `src/**, tests/**`: `PathStars` in MarkdownText.cs keeps their stars and MarkdownTests holds that. A mend belongs in MarkdownText or in a plain-text form of LongText. - follow-up: "Proposed" stands ten times on an inactive Specialist   With nothing accepted, each of the ten fields of `dormant` repeats the label "Proposed" over its only value. The task's "proposed values alone" allows this. Leaving the label out there, as the fields that are the same already do, would shorten the column by ten lines. This is the person's choice."
- review finding: review attempt 2: passed with findings: "- unverified: Field blocks not heard in a screen reader   Still open from attempt 1; no tool of the task can give it. By the markup of `Compared` in src/Salon.UI/World/SpecialistColumn.razor, each field that differs is an h4 over a dl of Current and Proposed. To confirm, open `mixed` in the scene specialist-operations with a screen reader and go through Local grant. Expect the field's name as a heading, then "Current" with its value and "Proposed" with its value. The long goal should be a button whose name begins "Proposed goal:". - follow-up: No test of an accepted field that is truly "None"   Still open from attempt 1. The code is right: it decides by `difference.From is not null`. But SpecialistToolbarTests would also pass if Current were hidden wherever its value reads "None", which the task warned against. `With_nothing_accepted_only_the_proposed_values_are_shown` covers only a proposed "None". The missing row: a Specialist accepted with no rights, whose definition now proposes one, shows "Current: None". - follow-up: A value that is only `*` would draw as an empty bullet   Still open from attempt 1, read in the code and not seen. `LongText` draws a short value as Markdown, so a source or territory that is the single glob `*` would become an empty list item, where the old table showed the character. `docs/**` was seen drawn whole. A mend belongs in MarkdownText or in a plain-text form of LongText, not in this column. - follow-up: "Proposed" stands ten times on an inactive Specialist   Still so, as seen on `dormant` in specialist-paired and specialist-states: with nothing accepted, each of the ten fields repeats the label "Proposed" over its only value. The task's "proposed values alone" allows it. Leaving the label out there, as the fields that are the same already do, would shorten the column by ten lines. This is the person's choice."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Engine/SpecialistPictures.cs`
- `src/Salon.Mock/MockWorld.Specialists.cs`
- `src/Salon.Mock/OperatedSpecialists.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/World/SpecialistColumn.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/SpecialistToolbarTests.cs`
- `tests/Salon.UI.Tests/older-styles.txt`
