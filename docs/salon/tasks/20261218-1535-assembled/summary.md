---
task: 20261218-1535-assembled
address: SAL-TK-547
workflow: assembled
stopped: gate
started: 2026-12-18T04:35:35Z
ended: 2026-12-18T05:46:56Z
branch: sal/tk-547
base: 92e67dfbd4187b59dfa2fcdb3828937a2e3dbd8d
tokens: 435208
by-model: claude-opus-5-5=52384, claude-sonnet-5-5=330440
budget: 0
---

# Task 20261218-1535-assembled

## Task

> A task's change can be read without scrolling sideways, and a small edit inside a long line can be found.
>
> Background: the person, reviewing a planner's task, had to scroll sideways to read long paragraphs in a Markdown diff. Plans and docs often hold a whole paragraph or step on one line, so a changed line is removed and added whole, and the changed words are hard to find.
>
> Now: src/Salon.UI/Components/ChangeView.razor draws the unified diff as one `<pre class="diff">` with a span per line; the styles are `.diff` in src/Salon.UI/wwwroot/salon.css (`white-space: pre; overflow-x: auto`).
>
> Wanted:
> 1. A "Wrap lines" toggle on the change panel. On, lines fit the width; off, each source line stays on one row and the diff scrolls sideways as now. On by default, and the person's choice is remembered in the browser for later views.
> 2. With wrapping on, a continued row is indented past the +, - or space marker, so it is not mistaken for a new line. Long unbroken strings (paths, URLs) wrap too and never widen the page.
> 3. Within a removed line and the added line that replaces it, mark the words that changed, more strongly than the line's own background. Pair lines within a run of removals followed by additions; where two lines have little in common, mark nothing rather than nearly all. Keep the splitting and comparing in a plain function with its own tests, and bound its cost for very long lines and very large diffs.
> 4. The text a person copies from the diff is unchanged by wrapping and marking.
>
> Not in scope: a side-by-side view, rendered Markdown, syntax colouring.
>
> Add a Salon.Mock scene (or extend one) whose change holds long Markdown paragraphs with a few words edited, and a long unbroken string. The mock's current diff (src/Salon.Mock/MockWorld.cs, `ChangeAsync`) is too short to show any of this. Update docs/salon/manual/page.md.
>
> Done when: first-tier tests cover the toggle, its remembered state and the word marking (including unrelated lines, unequal runs and file headers such as +++ and ---); the scene has been looked at light and dark at 1280 x 720 and 390 x 844, with wrapping on and off.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I added the "Wrap lines" toggle and the marking of changed words to a task's change view. The build passes, and so do the tests I ran by name: the new ones and the existing UI tests my change could affect.  **What changed** - **Toggle:** "Wrap lines" is on by default and the browser remembers your choice. With it on, a continued row is indented past the marker, and long paths and URLs break instead of widening the page. With it off, the diff scrolls sideways as before. - **Changed words:** each removed line is paired with the similar added line that replaces it, and the words that differ are marked on both. Lines with little in common are left unmarked. The splitting and comparing is in `src/Salon.Core/DiffLine.cs`, with its own tests. - **Limits:** very long lines and very large diffs are left unmarked past a fixed cost. - **A change you didn't ask for:** a removed or added line starting `--` or `++` inside a hunk is now coloured as a change. Before, it was coloured as a file header. - **Mock and manual:** there is a new `long-change` scene, and `docs/salon/manual/page.md` describes the behaviour.  **Looked at:** I viewed the new scene at 1280×720 and 390×844, in light and dark, with wrapping on and off. I didn't capture every combination of size, theme and wrapping.  **Not verified:** I didn't try selecting and copying text in a real browser. A test checks that each drawn line's text matches the diff line exactly.  I left nothing from the task undone, and I added no package or project references. | 330440 | 78c64463 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Looked at long-change: wrap on/off, light and dark   Built and looked at the `long-change` scene's Change tab at 1280×720 in light, with wrapping on and off, and at 390×844 in dark with wrapping on. With wrapping on, continued rows start past the marker, and the URL and the long CamelCase string break inside the panel. With it off, each line keeps one row and the diff scrolls sideways. The changed words are marked on both lines of each pair: 'a thousand'/'five hundred', 'when'/'a week after', ', its checksum', '2025'/'2026'. Unchanged context lines carry no marks. The toggle sits at the right of the panel head at both widths. - note: Header and pairing rules hold, read against the tests   `DiffLine.Read` treats `---`/`+++` as file headers only before the first `@@` after a `diff ` line. Inside a hunk such lines are Removed/Added, which fixes how the old `Css` coloured them. `DiffLineTests` cover the words marked, lines with little in common, unequal runs both ways, the `\ No newline` note, headers against look-alike lines, the per-line and per-pair bounds and the diff-wide allowance. `ChangeWrapTests` cover the default, the remembered choice across views, storage that throws, and that the drawn text equals the diff's lines. - follow-up: Headers depend on git's `diff ` line between files   `inHunk` resets only on a line starting `diff `. A plain `diff -u` with several files and no `diff` lines would read the second file's `---`/`+++` as a removed and an added line. Salon's diffs come from git, so this does not arise now. Reading a hunk's line counts from `@@` would remove the dependence. - note: Pairing is greedy within a reach of eight   Each removed line takes its best match among the next eight added lines after the last pair. A strong later match can therefore skip added lines that a following removed line would have matched better. This is acceptable for the task, which asks only for pairs within a run, kept in order. - unverified: Copying from a real browser   I did not select and copy text in a browser. The copied text rests on the bUnit test that the `pre`'s text equals the diff's lines, and on marks being inline `<mark>` with no added text. | 104768 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AFF56FF80E521B3A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,533 tests passed

## Tool calls

- implement attempt 1: `read_file` 47, `search_files` 53, `build` 3, `test` 2, `look` 24, 1 refused
- review attempt 1: `read_file` 10, `search_files` 2, `build` 1, `look` 7

## Friction

- waited: 41 min in all to start or for the machine's resources
- refused: implement attempt 1: `read_file` refused once: "This file has 3 part(s)."
- review finding: review attempt 1: passed with findings: "- note: Looked at long-change: wrap on/off, light and dark   Built and looked at the `long-change` scene's Change tab at 1280×720 in light, with wrapping on and off, and at 390×844 in dark with wrapping on. With wrapping on, continued rows start past the marker, and the URL and the long CamelCase string break inside the panel. With it off, each line keeps one row and the diff scrolls sideways. The changed words are marked on both lines of each pair: 'a thousand'/'five hundred', 'when'/'a week after', ', its checksum', '2025'/'2026'. Unchanged context lines carry no marks. The toggle sits at the right of the panel head at both widths. - note: Header and pairing rules hold, read against the tests   `DiffLine.Read` treats `---`/`+++` as file headers only before the first `@@` after a `diff ` line. Inside a hunk such lines are Removed/Added, which fixes how the old `Css` coloured them. `DiffLineTests` cover the words marked, lines with little in common, unequal runs both ways, the `\ No newline` note, headers against look-alike lines, the per-line and per-pair bounds and the diff-wide allowance. `ChangeWrapTests` cover the default, the remembered choice across views, storage that throws, and that the drawn text equals the diff's lines. - follow-up: Headers depend on git's `diff ` line between files   `inHunk` resets only on a line starting `diff `. A plain `diff -u` with several files and no `diff` lines would read the second file's `---`/`+++` as a removed and an added line. Salon's diffs come from git, so this does not arise now. Reading a hunk's line counts from `@@` would remove the dependence. - note: Pairing is greedy within a reach of eight   Each removed line takes its best match among the next eight added lines after the last pair. A strong later match can therefore skip added lines that a following removed line would have matched better. This is acceptable for the task, which asks only for pairs within a run, kept in order. - unverified: Copying from a real browser   I did not select and copy text in a browser. The copied text rests on the bUnit test that the `pre`'s text equals the diff's lines, and on marks being inline `<mark>` with no added text."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.Core/DiffLine.cs`
- `src/Salon.Core/DiffLines.cs`
- `src/Salon.Mock/LongTexts.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/ChangeView.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Core.Tests/DiffLineTests.cs`
- `tests/Salon.Core.Tests/DiffLinesTests.cs`
- `tests/Salon.UI.Tests/ChangeSignTests.cs`
- `tests/Salon.UI.Tests/ChangeWrapTests.cs`
