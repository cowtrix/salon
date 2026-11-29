# Choosing a repository's folder on the page

Status: withdrawn, 2026-11-25. No step of it was verified.

This plan was for a folder browser under the box at the foot of the tasks page. It was
written and half built inside the process, and then replaced during a fast period outside
it: the human asked for a pass over the whole page, and the picker became a general
component in a dialog, opened from a new left sidebar.

- What was built in its place, and what was and was not checked, is in
  `tasks/20261125-2200-fast-ux-pass/summary.md`.
- What was built is stated as steps that can be checked in `plans/page_pass_plan.md`.
- Closing that work (tests, and a check by another model) is section A of
  `plans/done/canvas_plan.md`.

What carried over from this plan:

- Why the picker is the page's own: a browser's folder dialog gives a page names and file
  contents, never the path on disk, and the path is what the server needs. The server
  lists folders and the page shows them.
- `IFolders` in `Salon.UI` and `MachineFolders` in `Salon.Cli`, with their rules: hidden
  folders and names beginning with a dot are left out; a folder holding a `.git` folder or
  file counts as a repository; "listed" is worked out where the folders are read; nothing
  throws, and what went wrong is in the listing.
- Its known limits: a folder with thousands of subfolders is shown whole; a repository
  whose root is hidden or begins with a dot cannot be reached in the picker; a folder
  inside a repository, below its root, is not marked and cannot be chosen.

What did not: the inline panel, the box that could be typed into and submitted on its own,
the Add button on each row, and every step as it was worded.
