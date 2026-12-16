---
plan: SAL-PL-39
outcome: finished
approved: 2026-12-15T12:22:04Z
ended: 2026-12-16T04:00:17Z
branch: sal/pl-39
into: main
base: 3dd65baedc5e66ceb2f2b11e5e98b30cb8caaa4c
tokens: 2602608
budget: 6706823
---

# Plan SAL-PL-39

Finished: its last gate, j, landed in main.

## Steps

- **a** **Left bar: build number and separator.** In `src/Salon.UI/Layout/Sidebar.razor`, a separator element between the Friction link and the Repositories heading, drawn open and collapsed. In `src/Salon.UI/wwwroot/salon.css`, the rules `body:has(.side.collapsed) .build` and the narrow-window rule near line 672 that places `.build` differently are removed, and `.build` has one place and size in the header, so that the build number reads the same and the command bar and top toolbar are laid out the same with the bar open or collapsed. `Layout/MainLayout.razor` is changed only where the header needs it. The step updates `docs/salon/manual/page.md` where it describes the bar, and `docs/salon/design.md` where it says where the build number is. Looked at in the `plans` and `quiet-task` scenes with the bar open and collapsed, in light, dark and below 640px. Tests catch a collapsed bar that hides the build number or changes where the header places the command bar (a page test that renders `MainLayout` with and without the bar collapsed and compares the header), and a separator missing from the open or collapsed bar.
  Size: small. SAL-TK-464 (174,438 weighted tokens): merged.
- **b** **Resource monitor as a top toolbar popup.** `src/Salon.UI/Components/MachineBlock.razor` becomes a header control: a button that shows the two meters and the waiting count and opens a floating panel with the active and waiting lists, closing on Escape and on a press outside, and a full-width sheet below 640px. `Sidebar.razor` no longer draws it, and `MachineBlock` loses `Collapsed`; `MainLayout.razor` draws it in `<header class="top">` beside `CommandBar`. The step defines the popup's markup and rules in `wwwroot/salon.css`, with a script in `wwwroot` only where Blazor alone cannot close it on an outside press, tested in the headless browser under `tests/Salon.Engine.Tests/Scripts/`. The step updates `docs/salon/manual/page.md` and `docs/salon/design.md` where either places the monitor in the bar's foot. Looked at with `look` in a scene whose machine has claims and waiters, popup closed and open, in light, dark and below 640px. Tests catch a machine problem that is no longer shown, a popup that stays open after the feed changes the list to idle, and the bar still drawing a monitor.
  Size: small. SAL-TK-465 (281,612 weighted tokens): merged.
- **c** **Role titles as a `Title` field.** `src/Salon.Core/Workflow.cs` defines `Title` on `Step` and `src/Salon.Core/StepLibrary.cs` on `LibraryStep`, with Implementer for `implement` and `implement-contained`, Writer for `write`, Reviewer for `review`, `review-docs` and `review-plan`, Verifier for `confirm`, Planner for `plan`, and none for `check` and `approve`. `src/Salon.Core/SalonJson.cs` reads `title` from a workflow's `step` and fills it from the library where the step names one and sets none, as it fills `role`. `src/Salon.Core/Validator.cs` refuses a title with white space in it, naming the step. `PromptBuilder.cs` is unchanged: the agent still receives `Role`. `src/Salon.UI/Components/StepDetail.razor` shows the title where it showed `Role`, with `LongText` of the role behind it, and the step kind's label where there is no title. The built-in workflows under `src/Salon.Engine/Templates/` are read to see that each library step gets its title; `docs/salon/workflows/**` is not written. The step updates `docs/salon/manual/workflows.md` (the `title` field) and `docs/salon/design.md` where it describes a step's fields, and any concept that lists a step's fields. Looked at with `look` in the `plans` scene. Tests catch a workflow whose `step` names a library step and shows no title on the page, a title with two words accepted, a hand-written step with no title that loses its role on the page, and an agent's prompt that changed (the prompt of a step holds its role text and not its title).
  Size: unmarked. SAL-TK-466 (202,493 weighted tokens): merged.
- **d** **One directory tree of scope and files.** A new `src/Salon.UI/Components/FileTree.razor` defines the tree: folders and files from a list of paths, folders that a scope pattern covers marked, each file with its `ChangeSign`, and paths of `ScopeViolations` and `PutBack` marked. `Components/StepDetail.razor` replaces the `Write scope` fact, the `Files changed` list, `Out of scope` and `Put back` with it; `Components/ChangeView.razor` draws its changed paths with it where it lists them. `src/Salon.UI/wwwroot/salon.css` styles it, with a folder that can be folded. The step updates `docs/salon/manual/page.md` and `docs/salon/design.md` where they describe files changed or write scope. Looked at with `look` in a scene whose step has a scope, changed files, a path put back and a path out of scope, in light, dark and below 640px. Tests catch a path outside every pattern that is drawn as in scope, a changed file missing from the tree, two files of one folder drawn under two folders, and a scope with no change that is drawn as a change.
  Size: unmarked. SAL-TK-467 (388,516 weighted tokens): merged.
- **e** **Transcript with collapsed calls.** In `src/Salon.UI/Components/StepDetail.razor`, the transcript is drawn as a scroll view of bounded height whose text entries are the main reading and whose tool calls are one collapsed line each, with the tool's name and the first words of its input, opening to input and output, and salon's tools as one collapsed line with their state. The component adds a search field that filters entries by text and a button that scrolls to the bottom; the view opens at the bottom and stays at the bottom while entries arrive, unless the reader scrolled up. The scroll behaviour is a function in `src/Salon.UI/wwwroot` tested in the headless browser under `tests/Salon.Engine.Tests/Scripts/`. `TranscriptWindow`, `Show all` and the keying by place stay, so an open text is not lost to a newer feed. `salon.css` styles it. The step updates `docs/salon/manual/page.md` and `docs/salon/design.md` where either describes the transcript. Looked at with `look` in a scene with a long transcript of text and tool calls, in light, dark and below 640px. Tests catch a filter that hides an entry whose text matches, a filter that leaves out a tool call whose input matches, a view that scrolls to the bottom when the reader has scrolled up, an open text that closes when a new entry arrives, and the script throwing in the browser.
  Size: large. SAL-TK-471 (417,401 weighted tokens): merged.
- **f** **Commit log in Engine and Host.** `src/Salon.SourceControl.Abstractions/ISourceControl.cs` defines `IRepository.Log(from, count)`: commits from a commit along first parents, newest first, each as its id and `CommitInfo`; it throws where the commit is not there. `Types.cs` defines the entry. `src/Salon.SourceControl.Git` and `src/Salon.SourceControl.Simulated` implement it, and the contract suite that both adapters pass holds it. `src/Salon.Core` defines one function that reads the address a commit's subject names (`SAL-TK-n`, `SAL-PL-n` or a plan's step `SAL-PL-nx`, after the `salon: [` prefix of salon's commits), none where it names none. `src/Salon.Engine` has one reader that gives the checked-out head's last commits for a repository, through `ISourceControl`, and `src/Salon.UI/IWorldFeed.cs` defines `CommitHistory` entries (subject, author, time, address) with a read on the feed; `src/Salon.Host/DeskFeed.cs` implements it and raises `Changed` when the head moves. The step defines these and no page. It updates `docs/salon/design.md` where the source control abstraction's members are listed. Tests catch a log that is not newest first, one that follows a merge's second parent, a count that is ignored, a subject that names an address that is read as none, and a subject with no address that is read as one (the contract suite and a Core test); the Host test uses the simulated repository.
  Size: large. SAL-TK-473 (367,378 weighted tokens): merged.
- **g** **Repository commit history panel.** `src/Salon.UI/World/DeskNotesPanel.razor` no longer draws `Notes.Changes`; a new `World/CommitHistory.razor` draws the repository's commits as a vertical history (a line with a mark for each commit): subject, author, time, and the task or plan address as a link to that node where it names one. `World/WorldColumn.razor` draws it under the Desk node beside the notes. `DeskNotes.ReadChanges`, `DeskNoteChange`, `DeskNotesView.Changes` and `ChangesShown` are removed where a search shows nothing else reads them, with their tests. `salon.css` styles it. The step updates `docs/salon/manual/page.md` and `docs/salon/design.md` where they describe the Desk's panel or "Latest changes". Looked at with `look` in a scene whose repository has commits that name a task, a plan and nothing, in light, dark and below 640px. Tests catch a commit that names a task drawn without a link to it, a commit with no address drawn with a link, the Desk's change log still shown, and a history that does not follow the feed after a new commit.
  Size: unmarked. SAL-TK-474 (305,877 weighted tokens): merged.
- **h** **Owner's note in the long-text modal.** `src/Salon.UI/World/WorldColumn.razor` draws the plan owner's note with `Components/LongText.razor` (`Title="Notes for the owner"`) in place of the `<details class="owner-note-fold">`, and `World/OwnerNotePanel.razor` draws only the problem banner where the note could not be read. The step updates `docs/salon/manual/page.md` where the note is described. Looked at with `look` in the `plans` scene, with the note closed and open, in light, dark and below 640px. Tests catch a note that cannot be opened, and a note with a problem that shows no banner.
  Size: small. SAL-TK-475 (144,204 weighted tokens): merged.
- **j** **Left bar and inspector landed.** The person looks at the left bar and the resource popup, the role titles, the files tree, the transcript, the commit history and the owner's note on live work, to say whether each reads well and whether the one word of each role says enough before the role's long text is opened.
  Landed 2026-12-16T04:00:17Z.

## Mends

- SAL-TK-468: merged.
- SAL-TK-472: merged.

## Landings

- 2026-12-16T04:00:13Z gate j: approved by cowtrix.
- 2026-12-16T04:00:17Z gate j: landed.

## Escalations

Nothing went above the plan's owner.

## Budget

2,602,608 of 6,706,823 weighted tokens used: 2,408,346 by its tasks, 194,262 by its owner's turns.
- Approved with 6,706,823 weighted tokens by cowtrix.

## Friction

- main conflicted with the plan's branch in src/Salon.Core/Workflow.cs, src/Salon.UI/Components/StepDetail.razor.
- main conflicted with the plan's branch in docs/salon/manual/page.md.

By task, as each task's log shows it:

- SAL-TK-464: review finding 1.
- SAL-TK-465: review finding 1.
- SAL-TK-466: refused 1, review finding 1.
- SAL-TK-467: refused 2, review finding 1.
- SAL-TK-468: review finding 1.
- SAL-TK-471: refused 2, waited 1, review finding 1.
- SAL-TK-472: review finding 1.
- SAL-TK-473: review finding 1.
- SAL-TK-474: refused 1, nothing new 1, review finding 1.
- SAL-TK-475: review finding 1.
