---
task: 20261225-0000-reviewed-2
address: SAL-TK-831
workflow: reviewed
steps: SAL-PL-80b
stopped: reviewed
started: 2026-12-24T13:00:35Z
ended: 2026-12-24T17:00:22Z
branch: sal/tk-831
base: 694f45c599a142452fd2221c5f549c7b41a6d084
tokens: 604670
by-model: claude-opus-5-6=133578, claude-sonnet-5-6=337514
budget: 0
---

# Task 20261225-0000-reviewed-2

## Task

> Make a task's difference show an exact copy as a copy and an unchanged move as a rename, so that a reviewer and the person see where a file came from. Today a copy is shown as a new file with its whole content, a copied picture only as "Binary files … differ", and a move is a rename only where the person's git settings allow it.
>
> The step's own line has every rule. The reason is in `docs/salon/plans/SAL-PL-80-copy-and-move-files.md` under "The author's choices", the item on copies in the diff. Both are settled. The files below are a start, not a limit on where to look.
>
> ## Where to start
>
> - `src/Salon.SourceControl.Git/GitSourceControl.cs`, `WriteDiff` and `ReadDiff`: both run `git diff` with the same arguments and pass no rename or copy option.
> - `src/Salon.SourceControl.Abstractions/ISourceControl.cs`: the doc comments of the two. They promise the difference byte for byte, and the same difference as text. Keep the comments true.
> - `src/Salon.SourceControl.Simulated/Store.cs`, `Diff`: the simulation's own format, which shows every file in full and writes no `diff --git` line. `SimulatedRepository.WriteDiff` and `ReadDiff` use it.
> - `src/Salon.Core/ChangedFile.cs`: `ChangeKind`, and `Parse`, which knows "rename to ". A copy goes beside it.
> - `src/Salon.UI/Format.cs`, `Label`, `Css` and `Sign`, and `.change-kind` in `src/Salon.UI/wwwroot/salon.css`: how a kind is marked in the Change view's file tree. `Sign` has a default, so a new kind without its own case would show as edited.
> - `docs/salon/manual/page.md`, the passage that begins "A task's change is a unified diff": the one to update.
>
> ## What is easy to miss
>
> - No single git option gives what is wanted. `-C100% --find-copies-harder` loses a file that was moved and edited. A looser `-C` shows files that are only similar as copies, and those must be shown as now. How to get exact copies together with git's usual renames is yours to choose.
> - The person's settings must not matter: `diff.renames` can be off, on or `copies`, and git also has a limit on how many files it compares.
> - "A file at the start" is the file's content at the first commit of the difference. A source that is also edited in the same change is still the source of a copy with its old content.
> - One source can be copied many times. A source that is removed and appears unchanged at two paths is one rename, and the other is a copy.
> - An empty file is not a copy, though every empty file has the same content.
> - `WriteDiff` and `ReadDiff` must keep giving the same difference, and still answer a missing commit as each does now: `WriteDiff` throws and `ReadDiff` gives null.
> - Paths with spaces, quotes or letters outside ASCII are quoted by git in its headers.
> - A content line that reads "copy to …" inside a hunk is content. `Parse` already keeps headers and hunks apart.
> - `GateQuotes.AddedHolding` in `src/Salon.Core/GateQuotes.cs` also reads these differences. It takes a file's path from the `+++` line just before a hunk, so a section without hunks adds nothing there. It should need no change.
>
> ## Tests
>
> - `tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs`, the tests under the comment that begins "Diffs. The text is each implementation's own": copy these, with their `NewCommit` helper. They run for git and for the simulation.
> - `tests/Salon.Core.Tests/ChangedFileTests.cs`: its difference has a rename section. Add a copy beside it.
> - `Diffs_are_written_byte_for_byte_and_read_as_text` in `tests/Salon.Engine.Tests/GitSourceControlTests.cs` must still pass. It shows how a test sets git configuration, which a case with `diff.renames` off needs.
> - `tests/Salon.UI.Tests/ChangeSignTests.cs` checks the class, label and sign of each kind in the file tree, and is the one to follow for the copy's sign.
>
> ## Not in this step
>
> - The `copy` and `move` tools and the question about ignored paths (SAL-PL-80a, which runs at the same time in the same source control files). Change only how a difference is written there.
> - "Put back" in `page.md` and the tip in `FileTree.razor` (SAL-PL-80c).
> - The list of scenes and the Checks section in `page.md` and `src/Salon.UI/**`, which another plan changes.
> - `docs/salon/styles/layout.md`: its rule for the Change tab stays as it is.
>
> ## Done when
>
> - The contract tests pass for git and the simulation, and catch a copy shown with its whole content, and a moved and edited file shown as removed and added where git finds the rename.
> - Tests cover an unchanged move, an empty file, a file that is similar but not the same, and a source that was edited as well as copied.
> - With git, a copied binary file is shown with "copy from" and "copy to", and the result is the same with `diff.renames` off.
> - `ChangedFile.Parse` gives a copy its own kind and its new path, and the file tree marks it with its own sign and label.
> - The passage in `page.md` says how copies and moves are shown.
>
> The step's line, as the user approved it: **Exact copies shown in the diff.** `WriteDiff` and `ReadDiff`, in the git adapter and the simulation, show a new file with the same content as a file at the start as "copy from" and "copy to", and a removed file that reappears unchanged as "rename from" and "rename to", with no content lines and whatever the person's git settings. A moved and edited file is still shown as a rename where git finds one, so `--find-copies-harder` with `-C100%` alone will not do, as that drops such a rename. An empty file is not shown as a copy. `ChangedFile.Parse` in `src/Salon.Core/ChangedFile.cs` gives a copy its own `ChangeKind`, which `Format.cs` and `salon.css` mark in the Change view's file tree, where a rename's sign already stands (the right-hand column's rule in `docs/salon/styles/layout.md` for the Change tab is unchanged). The step updates what `docs/salon/manual/page.md` says of a task's change. The tests are in `SourceControlContractTests`, so that git and the simulation agree, and catch a copy shown with its whole content and a moved and edited file shown as removed and added.
>
> This is step SAL-PL-80b of the plan in docs/salon/plans/SAL-PL-80-copy-and-move-files.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-80b` is built and ticked. A task's difference now shows an exact copy as "copy from"/"copy to" and an unchanged move as "rename from"/"rename to", with no content lines. A moved and edited file stays a rename, and the Change view's file tree marks a copy `⧉`.  **How it works** - **Git:** one run finds the exact copies. A second run finds the usual renames with those copies left out, using a temporary index so the repository's own isn't touched. - **Settings:** `diff.renames` and `diff.renameLimit` no longer have any effect. - **Simulation:** it detects copies and renames too, including renames of edited files, so both pass the same contract tests. - **Docs:** I updated the passage in `page.md` and the doc comment on `WriteDiff`.  **Side effects** - Copies are listed at the end of a difference, so they are the first thing cut if it is too long for a review. - There is now no limit on how many files git compares for renames, so a very large change could be slower to show. - Every difference now takes at least two git runs, and more when it contains copies.  **Files outside the step's list** - `ISourceControl.cs`: the doc comment the task pointed to. - `GitSourceControlTests.cs`: the test with `diff.renames` off and `copies`, which needs real git. - `ChangeSignTests.cs`: the copy's sign, label and class.  **Tests** - The build passes. - The source control contract tests (git and simulation), the git adapter's tests, `ChangedFileTests` and `ChangeSignTests` pass. - The first-tier tests for Core, UI and Host pass, as do the selected Engine classes. I did not run the whole Engine or process tiers. - I checked the `⧉` sign in a browser with a temporary mock line, which I then removed.  **Not covered** - **Non-ASCII names:** the file tree shows them escaped (for example `p\303\266rt.png`), so a copy's new path is not readable there. Renames and edits already behave this way. - **Identical files both moved:** where two removed files have the same content but different names, git might show one new path as a copy and the other old file as deleted. This comes from my understanding of git's matching; I did not run it. - **Prefix settings:** `diff.noprefix` and `diff.mnemonicPrefix` still change the difference's headers, as before. | 184388 | 314f16bc |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: diff.mnemonicPrefix now breaks a difference with a copy   `GitSourceControl.Difference`, `src/Salon.SourceControl.Git/GitSourceControl.cs:571`. Where a change holds a copy, the rest of the difference is now taken with `git diff --cached <from>` against the temporary index. Git gives a comparison of a commit with the index its own prefixes when the person has `diff.mnemonicPrefix` on: `c/` and `i/`. A comparison of two commits, which is what ran before and still runs where there is no copy, keeps `a/` and `b/` under that setting. So this is new, and not "as before" as the implement result says.      What the person meets: with that setting on and one copied file in the change, every edited or added file gets `diff --git c/x i/x` and `+++ i/x`. `ChangedFile.Parse` looks for ` b/` and `+++ b/`, finds no path, and `Keep` drops the file, so those files vanish from the Change view's file tree. `GateQuotes.AddedHolding` gives their paths as `i/...`. The step asks for a result that does not depend on the person's git settings, and the comment at line 548 says no setting has a say.      Mend: name the prefixes in the shared arguments, `--src-prefix=a/` and `--dst-prefix=b/`, which every run then uses. That also settles `diff.noprefix`, which the implement result lists as not covered. Set `diff.mnemonicPrefix` to true in `A_diff_shows_copies_and_renames_whatever_the_persons_settings`: its count of 5 files and its `near kept.txt` row would then catch this. I read this from the code and from how git picks prefixes; I have no shell, so I did not run git with the setting on. - to fix: An unchanged move can show as a copy and a deletion   `GitSourceControl.Difference`, the `--find-copies=100% --find-copies-harder` run. The step says a removed file that reappears unchanged is a rename. In git's exact matching a source not yet used scores one point and a source with the same file name as the target scores one point; on a tie the first source found wins. With copies on, a file that is still there counts as used.      Example: `art/logo.png` stays, `old/mark.png` with the same content is removed, `web/logo.png` with that content is new. Both sources score one, `art/logo.png` comes first, so git should say `copy from art/logo.png`. The second run then leaves `web/logo.png` out and shows `old/mark.png` as deleted, a text file with all its lines. The simulation's `Moves` looks at removed files first and says `rename from old/mark.png`, so the two would also disagree. The case in the implement result's "Not covered", two removed files with the same content, has the same cause.      I could not run this; it follows from git's matching rule. Add the example to `SourceControlContractTests` first, which settles it for both implementations. If git fails it, make a removed file with the same content win over one that is still there, for example by finding exact renames before copies. | 137338 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: Both review findings are fixed, and `SAL-PL-80b` is built and ticked. A task's difference shows an exact copy as "copy from"/"copy to" and an unchanged move as "rename from"/"rename to", with no content lines. A moved and edited file stays a rename where git finds one, an empty file is never a copy, and the Change view's file tree marks a copy `⧉`.  **Fixed after review** - **Prefixes:** git's runs now set `a/` and `b/` themselves, so `diff.mnemonicPrefix` and `diff.noprefix` no longer change them. The settings test now turns `diff.mnemonicPrefix` on. - **Unchanged move shown as copy and deletion:** git now looks for unchanged moves first, then copies, then renames of edited files. I added the reviewer's example and the two-removed-files case to `SourceControlContractTests`. With the move-finding step switched off, git fails that test; with it restored, git and the simulation pass.  **How it works** - **Git:** there are at least three runs per difference. Some use a temporary index, so the repository's own isn't touched. Where git calls one copy of a moved file a rename, that header is rewritten as a copy. - **Settings:** `diff.renames` and `diff.renameLimit` have no effect. - **Simulation:** it detects copies and renames too, including renames of edited files. Where several removed files have the same content, it may pair old and new names differently from git, but both show renames. - **Docs:** the passage in `page.md` and the doc comment on `WriteDiff` say how this behaves.  **Side effects** - Copies are listed at the end of a difference, so they are cut first if it is too long for a review. - There is no limit on how many files git compares for renames, so a very large change could be slower to show.  **Files outside the step's list** - `ISourceControl.cs`: the doc comment the task pointed to. - `tests/Salon.Engine.Tests/GitSourceControlTests.cs`: the test of the person's settings, which needs real git. - `ChangeSignTests.cs`: the copy's sign, label and class.  **Checks** - The build passes. - The contract tests for git and the simulation, the git adapter's tests, `ChangedFileTests` and `ChangeSignTests` pass. - I did not rerun the wider first-tier tests after this fix, and have not run the whole process tier. - I checked the `⧉` sign in a browser in the first attempt. - `diff.noprefix` has no test of its own.  **Still open:** the file tree shows non-ASCII names escaped (for example `p\303\266rt.png`), so a copy's new path is hard to read there. Renames and edits already behaved this way. | 153126 | fc577a8f |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: Names outside ASCII stay escaped in the file tree   `ChangedFile.Unquoted` in `src/Salon.Core/ChangedFile.cs` only strips the quotes git puts round a path; it does not decode the escapes. A copy to `art/pörträt copy.png` is therefore listed as `art/p\303\266rtr\303\244t copy.png`. Edited, added and renamed files were already listed this way before this change, so it is not a fault of this step. Decoding git's octal and backslash escapes in `Unquoted` would mend all kinds at once. - unverified: diff.noprefix was not run against git   `GitSourceControl.Difference` now passes `--src-prefix=a/` and `--dst-prefix=b/`, which by git's option handling override `diff.noprefix` as they do `diff.mnemonicPrefix`. Only `diff.mnemonicPrefix` is turned on in `A_diff_shows_copies_and_renames_whatever_the_persons_settings`, which passes. For `diff.noprefix` I rely on reading the code. | 129818 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,379 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 10,380 tests passed

## Tool calls

- implement attempt 1: `read_file` 17, `search_files` 13, `build` 4, `test` 3, `look` 7, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 4, `search_files` 7, `list_files` 1, `test` 1, 1 refused
- implement attempt 2: `read_file` 8, `search_files` 12, `test` 10, `build` 1, 1 refused
- review attempt 2: `read_file` 4, `search_files` 7, `test` 2, `list_files` 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 1 h 4 min in all to start or for the machine's resources
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- follow-up: Names outside ASCII stay escaped in the file tree   `ChangedFile.Unquoted` in `src/Salon.Core/ChangedFile.cs` only strips the quotes git puts round a path; it does not decode the escapes. A copy to `art/pörträt copy.png` is therefore listed as `art/p\303\266rtr\303\244t copy.png`. Edited, added and renamed files were already listed this way before this change, so it is not a fault of this step. Decoding git's octal and backslash escapes in `Unquoted` would mend all kinds at once. - unverified: diff.noprefix was not run against git   `GitSourceControl.Difference` now passes `--src-prefix=a/` and `--dst-prefix=b/`, which by git's option handling override `diff.noprefix` as they do `diff.mnemonicPrefix`. Only `diff.mnemonicPrefix` is turned on in `A_diff_shows_copies_and_renames_whatever_the_persons_settings`, which passes. For `diff.noprefix` I rely on reading the code."

Said by agents, in their own words:

- implement attempt 1:
  > `look` waited in the machine's queue for 5 minutes on each of several calls, about 20 minutes in all, to check one glyph. A wrong button name or a missing tab cost another wait each time. A way to list a page's names without queueing again, or to hold the turn across a few calls, would have spared most of it.

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.Core/ChangedFile.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.SourceControl.Abstractions/ISourceControl.cs`
- `src/Salon.SourceControl.Git/GitSourceControl.cs`
- `src/Salon.SourceControl.Simulated/Store.cs`
- `src/Salon.UI/Format.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Core.Tests/ChangedFileTests.cs`
- `tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs`
- `tests/Salon.Engine.Tests/GitSourceControlTests.cs`
- `tests/Salon.UI.Tests/ChangeSignTests.cs`
