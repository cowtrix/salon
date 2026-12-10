# The page pass and the rename, written after the fact

Status: built 2026-11-25 outside the process; this plan was written afterwards so that the
work can be checked. Checked once by Opus against commit e4c3e98: 30 steps verified and
ticked; B3, C6, C7, F2, F4, G2, G4 and G7 partial and G1 not verified. Looked at again by
Sonnet against commit b5b8572 after fixes: B3, F2, F4, G1, G2 and G7 verified, C6 verified by
reading the stylesheet, since no test drives a browser. C7 and G4 were partial again, had
a fix and a test, and were verified by Opus against commit 267a997. Every step but H1 is
verified.

What the check found, beyond missing tests: the task page's header had lost its styling
(the stylesheet still named it for a run); the rename had turned the verb "run" into "task"
in three messages and several comments; Esc stopped closing a dialog once the focus had
left it; an unknown `/r/<key>` asked for directly gets the general not-found page.

## What this is

On 2026-11-25 the human asked for a fast period without the process, to work on the page
turn by turn. `tasks/20261125-2200-fast-ux-pass/summary.md` says what happened and why.
This plan states what was built as steps that can be held against the code, so that a
fresh agent on another model can check it like any other work. Closing it is section A of
`plans/done/canvas_plan.md`.

It replaces `plans/done/repository_picker_plan.md`, which described a picker that was built and
then replaced within the same day.

## Not in this plan

- The task page beyond its wording: it is about to be taken apart by `done/canvas_plan.md`.
- Keeping the sidebar's collapsed state across a reload.
- Reading anything saved under the old names.

## Steps

### A. The sidebar

- [x] A1. Every page has a left sidebar: a link to all tasks, then each listed repository
  as a link to `/r/<key>`, in the list's order.
- [x] A2. A count is shown beside "All tasks" and beside a repository only when tasks there
  wait on the human (at a gate, escalated, or over budget), and it is that number.
- [x] A3. A missing repository says so in the sidebar.
- [x] A4. The sidebar collapses to a strip and opens again; collapsed, each repository is
  still a link and its name is its tooltip.
- [x] A5. The link for the page being shown is marked as the current one, and a task's page
  marks its repository.

### B. Repository icons

- [x] B1. A repository with no icon of its own shows the first letter or digit of its key,
  upper case, on a colour that is the same for the same key every time.
- [x] B2. A repository with `docs/salon/icon.svg`, `.png`, `.jpg` or `.webp` shows it,
  taking the first of those in that order.
- [x] B3. An icon larger than 256 KB or empty is passed over for the next kind, and with
  none left the letter is shown.
- [x] B4. An icon that is changed or added is picked up without a restart.
- [x] B5. The page reaches no file for an icon: it is given a data address by the feed, and
  `Salon.UI` and `Salon.Host` still pass their scans.

### C. The folder picker

- [x] C1. `IFolders` lists a folder's subfolders by name, leaving out hidden folders and
  names beginning with a dot, and marks those that hold a `.git` and those that are the
  root of a listed repository. No path gives the home folder; the top is the drives on
  Windows and `/` elsewhere. What goes wrong comes back as a reason and nothing throws.
- [x] C2. `FolderPicker` is a dialog over the page that knows nothing of repositories: its
  title, its confirm label, whether the folder shown may be chosen, the line of advice and
  the tag beside a folder all come from whoever uses it.
- [x] C3. It opens at the folder it last confirmed from, kept in the browser under a name
  its user gives, and at the home folder when there is none or that one cannot be listed.
- [x] C4. Choosing a folder goes into it; Up goes to the parent and is disabled at the top;
  Back returns through the folders visited and is disabled when there are none; a path
  typed in the bar and entered is gone to.
- [x] C5. A folder that cannot be listed shows why as text, and the last listing stays.
- [x] C6. The list of folders scrolls inside a box of fixed height.
- [x] C7. Cancel, Esc and a click outside close it and choose nothing.
- [x] C8. While a listing or a choice is under way, nothing more is asked or sent.
- [x] C9. Folder names and reasons are shown as text, never as markup.

### D. Adding and removing a repository

- [x] D1. "Add repository" is in the sidebar, and on the front page when nothing is listed.
  It is offered only when the host gives both commands and folders.
- [x] D2. It opens the picker. Folders that are git repositories are tagged, and those
  already listed say so. Only a git repository that is not listed can be confirmed.
- [x] D3. Confirming sends that folder's path once. Done, the dialog closes and the
  repository is in the sidebar; refused, the reason is shown and the dialog stays.
- [x] D4. `salon serve` gives the host the machine's folders.
- [x] D5. A repository's page has "Remove from salon" behind a menu; it sends the key, and
  done, goes to the front page.

### E. Starting a task

- [x] E1. "New task" is a button on the front page and on a repository's page, shown when
  the host has commands and a repository that is not missing.
- [x] E2. It opens a dialog with the description. The choice of repository is shown only
  when there is more than one; on a repository's page it is that repository.
- [x] E3. Workflow and budget are under Options, closed to begin with. Unchosen, the first
  workflow and the configured budget are used.
- [x] E4. Start sends the description, workflow and budget once, and done, goes to the
  task. A refusal is shown as text and the dialog stays.

### F. The lists and the repository page

- [x] F1. The front page lists all tasks in one list: state, the first line of the
  description (the id when there is none), the repository when there is more than one, and
  the day of the last event. What waits on the human is above it.
- [x] F2. `/r/<key>` shows that repository's tasks the same way, with its path behind the
  menu. A missing repository says so. An unknown key is answered 404 with the page's
  not-found page; reached from inside the page, it says the repository is not found.
- [x] F3. With no repository listed the front page says so and offers to add one; with
  repositories and no tasks it says there are none.
- [x] F4. The task page's facts are under Details, and it links back to its repository.

### G. Run became task

- [x] G1. No identifier, message, address, command or file name in `src/` uses "run" for
  the thing now called a task. "Run" as a verb is unchanged.
- [x] G2. The command is `salon task <workflow>`, with `--description`,
  `--description-file` and `--task-id`. `salon run` is not a command.
- [x] G3. A task's page is `/r/<key>/tasks/<task id>`.
- [x] G4. Tasks are kept under `docs/salon/tasks/<id>/`, with `task.json`, `task.lock` and
  `task.owner`. A log has `taskStarted` and `taskFinished`, `taskId` and `taskBranch`, and
  the task's text as `description`. A summary's front matter begins `task:`.
- [x] G5. `docs/salon/.gitignore` keeps a task folder's files out of git except
  `summary.md` and `outcome.md`, under the new folder name.
- [x] G6. This repository's task folders are under `docs/salon/tasks/`, and the three with
  logs are read by this build: each is shown with its description and state.
- [x] G7. `CLAUDE.md`, `design.md` and the open plans use the new words and names.
  Finished plans and earlier summaries are left as they were.

### H. Close

- [ ] H1. The tests of `done/canvas_plan.md` steps A3 to A7 pass.

## Decisions

- "Task" for what was a run (human, 2026-11-25: "Task is fine").
- The rename goes all the way with no reading of old names (human, 2026-11-25, choosing
  "Everything, no compatibility").
- By the author: the task's text is its description; `salon task` replaces `salon run`;
  an icon over 256 KB is ignored; the picker remembers the folder that holds the one
  confirmed, not the one confirmed.

## Known limits

- Esc is heard only while the focus is inside a dialog. While a listing or a start is under
  way the pressed button is disabled and a browser may drop the focus, so Esc does nothing
  until it ends; Cancel always works. Nobody has tried this in a browser.

- The sidebar's collapsed state is lost on a reload.
- A folder with thousands of subfolders is listed whole.
- A repository whose root is hidden or begins with a dot cannot be reached in the picker,
  and a folder inside a repository below its root cannot be chosen. `salon repos add`
  takes both.
- The page can list the folders of the machine to whatever can reach the page
  (`done/canvas_plan.md` step A9 records this in `design.md`).
- Task folders under `docs/salon/runs/` in any other repository, and tasks begun by a build
  from before the rename, are not shown or continued.
- A summary written by the driver before the rename still begins `run:`.
