---
task: 20261231-1910-docs
address: SAL-TK-1224
workflow: docs
stopped: reviewed
started: 2026-12-31T08:10:14Z
ended: 2026-12-31T11:08:10Z
branch: sal/tk-1224
base: 31c7eb9d6e2e5435af41fe6959c0ba234d811584
tokens: 352244
by-model: claude-opus-5-6=107655, claude-sonnet-5-6=136934
budget: 0
---

# Task 20261231-1910-docs

## Task

> The manual lists the made-up scenes of `serve --mock <scene>` in one running sentence, most of it on a single very long line. Every plan that adds a scene changes that same line, so branches that have nothing to do with each other conflict there again and again. Write the list with one scene to a line, so that git can merge two additions by itself.
>
> ## Starting files
>
> - `docs/salon/manual/page.md`, the bullet that begins "**`serve --mock <scene>`**": the only text to change.
> - `src/Salon.Mock/Scenes.cs`, the table `Known` in the class `Scenes`: the scenes that exist, each with a name and a short description. Read it to check the list; do not change it.
>
> ## Wanted
>
> - The bullet keeps its opening (what the command does, the port, `SALON_HOME`, that nothing real is read or started). The scenes follow as a nested list, one scene to an item.
> - The items are in alphabetical order by scene name. Additions by different branches then mostly fall in different places, where an "add it at the end" list would have them clash again. Say in one short sentence before the list that it is one scene to a line, in alphabetical order.
> - Each scene keeps the description it has now, in the same words. A scene that has none stays a bare name.
> - Every scene in `Known` is in the list once, and the list names no scene that `Known` lacks. When this was written, `feedback`, `held-by-fork` and `forks-set-aside` were missing from the list. Add them, and any other you find missing, each with a short description taken from its entry in `Known`.
> - The sentences after the list, from "Scenes with a Desk or a board show proposals, and say so." on, keep their words. They stand as a paragraph of the same bullet, after the nested list.
>
> ## Done when
>
> - The names in the list and the names in `Known` are the same set. Say in your account how many there are on each side, and which you added.
> - No description was lost or reworded, and nothing else in `page.md` changed.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| write | 1 | claude-sonnet-5-6 (high) | passed: I rewrote the `serve --mock <scene>` bullet in `docs/salon/manual/page.md` as a nested list, one scene to a line, in alphabetical order. It is the only file I changed.  **Counts** - `Known` in `Scenes.cs` has 101 scenes. - The old list had 98, none of them unknown to `Known`. - The new list has 101. I compared the names by hand and they are the same set.  **Added**, with descriptions shortened from their `Known` entries: - `feedback`: pieces of feedback in each state, one that cannot be read, and one task under way - `forks-set-aside`: a Desk's forks and questions: dismissed with and without a reason, answered and still holding work, and one that says what it blocks - `held-by-fork`: a held task, gate and landing, a plan with held steps and a held part, and a Desk's and a Specialist's proposals that forks hold  **The rest of the bullet** - Existing descriptions keep their words, and scenes without one stay bare names. - The new sentence before the list reads "The scenes are listed one to a line, in alphabetical order". - The paragraph after the list keeps its words. I wrapped it over several lines, like the text around it.  **Limits** - I had no shell, so I did not view a git diff or try a merge. - Two branches that add scenes between the same two neighbours will still conflict. - A branch already in flight that changed the old long line will conflict once more. To mend it, take `main`'s list and put the branch's scene in its alphabetical place. | 67928 | 788bea6b |
| review | 1 | claude-opus-5-6 (high) | passed: pass | 101302 |  |
| write | 2 | claude-sonnet-5-6 (high) | passed: I rewrote the `serve --mock <scene>` bullet in `docs/salon/manual/page.md` as a nested list, one scene to a line, in alphabetical order, and resolved the conflict with `main`. It is the only file I edited.  **Conflict with `main`** `main` still had the running sentence and had gained three scenes. I kept the list and added `approval`, `offers` and `plan-approval` in their alphabetical places, with `main`'s descriptions unchanged. No conflict markers are left.  **Counts** - `Known` in `Scenes.cs` has 104 scenes. - `main`'s list had 101. - The new list has 104. I compared the names by hand and they are the same set.  **Added because they were missing**, with descriptions shortened from their `Known` entries: - `feedback`: pieces of feedback in each state, one that cannot be read, and one task under way - `forks-set-aside`: a Desk's forks and questions: dismissed with and without a reason, answered and still holding work, and one that says what it blocks - `held-by-fork`: a held task, gate and landing, a plan with held steps and a held part, and a Desk's and a Specialist's proposals that forks hold  **The rest of the bullet** - Existing descriptions keep their words, and scenes without one stay bare names. - The new sentence before the list reads "The scenes are listed one to a line, in alphabetical order". - The paragraph after the list keeps its words, wrapped over several lines like the text around it.  **Limits** - **No diff or merge run:** I had no shell. `git diff main -- docs/salon/manual/page.md` on the task's branch should show changes to this bullet only. - **Same-place additions:** two branches that add scenes between the same two neighbours will still conflict. - **Branches already in flight:** one that changed the old long line will conflict once more. To mend it, take the new list and put the branch's scene in its alphabetical place. | 69006 | 54552c99 |
| review | 2 | claude-opus-5-6 (high) | passed: pass | 114008 |  |

## Texts that judged

- review attempt 2: role `F8F8C9B6EB895510`, templates `2335C7A7A982841B`

## Tool calls

- write attempt 1: `search_files` 4, `read_file` 6
- review attempt 1: `read_file` 3, `search_files` 5
- write attempt 2: `search_files` 4, `read_file` 4
- review attempt 2: `read_file` 7, `search_files` 6, 1 refused

## Gate decisions

- approve: approved

## Friction

- refused: review attempt 2: `read_file` refused once: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."

## Files reported changed

- `docs/salon/manual/page.md`
