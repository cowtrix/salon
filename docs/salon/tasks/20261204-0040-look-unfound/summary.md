# SAL-TK-136's reviewer had to find out how to use `look`

The human, 2026-12-04: "the reviewer for TK-136 had to flail a little bit to find the right
way to use the `look` command, which perhaps indicates we have not trickled down enough
information to it."

## What happened

SAL-TK-136 built SAL-PL-9e, a budget bar on a plan's node. Its author found the right call
by reading `salon.json`, and looked once: view `plans`, path
`/r/demo?at=demo%2F%40plan%2FDEM-PL-2`. The reviewer, which is not told what the author
called, then spent about 100 seconds and some 20 calls on the same picture (events 153 to 182):

- `look` with no view, refused: "Give a view: the name of what the project is to serve."
- view `mock`: the serving command failed, as `salon.exe` was not built in the review's
  worktree (`serve` runs with `--no-build`). The message named the missing file, not the
  build.
- `build`, then view `mock` again: "There is no scene 'mock'", with the list of scenes.
- view `plans` at `/`: worked, but showed the whole plane.
- 12 searches of `Salon.UI`, `Salon.Core` and the UI tests for how a node is named in `?at=`.
- `/plane?at=demo%2FDEM-PL-2`: the wrong id; then `demo%2F%40plan%2FDEM-PL-2`, which was right.

It got there, and passed the step; the cost was its time and those calls' context.

## Why

Nothing tells an agent what is particular to this project's page:

- The `look` tool says what a view is in general, never which views `salon.json`'s `serve`
  accepts. Here a view is a scene of `serve --mock`, which only the command line shows.
- `serve` runs with `--no-build`, so a step that has not built cannot look, and the
  failure says a file is missing rather than "build first".
- How a node is named in `?at=` (`<key>/@plan/<address>` for a plan) is in the code
  alone.
- The reviewer is not told what the author looked at, though the author had the answer.

## What would help

1. **`AGENTS.md` says how to look at salon's page**: a view is a scene of `serve --mock`,
   naming the scenes; build before looking; and how `?at=` names a repository, a plan, a
   step and a task in a scene. It is a context file, so every task's agents are given it.
   Done by hand, 2026-12-04, under "Looking at the page".
2. **`look` says when the page's command could not start what it serves**, and that a
   build may be needed, where the command line has `--no-build`.
3. **The reviewer is told the author's `look` calls**: the views and paths it used, so it
   can look at the same pictures first.
