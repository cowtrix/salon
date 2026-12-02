# Adoption: bringing a repository that already exists under salon

Mostly open points. The steps written so far are the ones that can be done by hand, with
no change to the engine, and that settle what is only inferred below.

## Why

Salon has only ever run on its own repository. 2026-11-28, the human: "While salon is
running, let's consider what kind of agentic process we could use to migrate a project
like /autobattler/ to salon." And then: "Let's perhaps consider the migration on a slightly
younger, but similarly structured, project: C:\Users\seand\Documents\Projects\project-nova".
And: "Yes, let's write that plan."

## What was found

Both repositories were read on 2026-11-28. Nothing was built or run in either. Each row
says how it is known.

### project-nova, the first case

A Unity client (`unity/`) over pure C# libraries (`core/`), three submodules, 15,920
tracked files, no LFS, 664 commits.

| Finding | What it means for salon | Known by |
|---|---|---|
| `dotnet build project-nova.slnx` at the root; one MSTest project, about 1,500 tests, no Docker | `build` and `test` checks as in salon's own `salon.json` | its `CLAUDE.md` |
| The build references the source generator in the submodule `Modules/Callistemon.Core` | A step's worktree is made with `git worktree add --detach` (`Git.cs`), which fills no submodule, so the build should fail there | read in code, not run |
| Every core build copies `project-nova.Core.dll`, `Server.dll`, `Agents.dll` and two others into `unity/Assets/Lib/Plugins/`, which is tracked | An author that builds has changed files outside its write scope (`Driver.OutsideScope`); and any two tasks change the same binaries, so the second merge conflicts | targets file and `git ls-files`; the consequence is inferred |
| `CLAUDE.md` requires a change to a gateway tool to update `.claude/skills/nova-agent-play/SKILL.md` in the same change | Salon protects `.claude/**` from every step (`Policy.BuiltInProtectedPaths`) | read in both |
| `unity/` is compiled only by the open editor | No check a machine can run | its `CLAUDE.md` |
| 54 uncommitted files across Core, Server, Agents and plans; the last five commits span a month | A task branches from HEAD, so it starts from code behind the working tree; a merge that would overwrite uncommitted changes is not begun | `git status`, `git log` |
| 46 active plans in `docs/plan/`, named `<feature>.md` | Salon reads `docs/salon/plans/`; `SalonConfig` has no path setting, though design.md section 8 rule 5 promises one | read in code |
| Two Claude Code worktrees and several `worktree-agent-*` branches left from earlier work | Nothing of salon's; to be cleared or left by the human | `git worktree list` |
| Whether the test report reads MSTest output as it does xUnit's | Unknown | not checked |
| `Callistemon.Core` restores from a private feed with a machine-wide token | Should work in a worktree on this machine; not on another | its `CLAUDE.md` |

### autobattler, the harder case

Everything above, and:

- 59,000 tracked files, 17,000 in LFS, 4 GB packed: a worktree for each attempt of each
  step is costly. Counted; the cost was not timed.
- The build mirrors `Resources/` into four tracked folders.
- Which check is wanted depends on what changed (Core tests; integration tests that need
  Docker, take about six and a half minutes alone and are run as an executable, not with
  `dotnet test`; a CLI validation for data). A salon check is named by a step, not chosen
  by path.
- Checks are run from `AutobattlerServer/`, not the root.
- 59 active plans in `docs/plan/`, and a `/verify-plans` command that already checks them
  by fan-out.
- Other people push to it.

### Salon

- There is no `salon init`. Adopting today is writing `docs/salon/salon.json` by hand and
  `salon repos add`.
- Project workflows are read from `docs/salon/workflows/`, so write scopes other than
  `src/**` and `tests/**` need no engine change.

## Proposed shape (the author's, open to the human)

Adoption is a workflow of its own, `adopt`. Agents survey and draft, code proves, the
human applies.

1. **Survey.** Read-only, cheap model, one agent to a question: what builds and tests and
   from where; where source lives; which files are generated or copied by the build; what
   no machine can check; where plans live; what agent setup exists. Each claim comes with
   its file and line.
2. **Draft.** A strong model writes a proposal: `salon.json`, workflows with a write scope
   for each area, protected paths, context files. It is written to a proposal folder,
   since no agent may write `salon.json` or `workflows/`.
3. **Prove.** Code, no model. In a fresh worktree of the untouched HEAD each proposed
   check is run, and four things recorded: whether it starts, whether it passes, how long
   it takes beside `ToolTimeoutMinutes`, and which tracked files it leaves changed.
4. **Verify.** A different model, read-only: every write scope has a check that covers it,
   and every "do not edit" rule in the project's own instructions is a protected path.
5. **Gate.** The human reads the proposal with the proof beside it. Applying it is the
   human's act.
6. **Canary.** One trivial real task through each workflow before anything that matters.

Plans already in the repository are converted on demand: a plan is written in salon's form
when a task is first to build a step of it, and then given its address with `salon plan
address`. The human, 2026-12-02, on writing salon's own ideation plan in that form: "this
is a bit of a general conversion task from a given plan format into the salon format, so
touches on project import planning we've done (e.g. project-nova)". Then: "Yes, let's fold
it into the adoption plan."

A project's plans are not in one form, so a converter in code cannot be written for them.
project-nova's 46 have no checkbox: a step is a numbered item, `1. **Title.** *Built
2026-10-12:*`, with what was built in bullets beneath. Converting one is then work of the
same shape as adoption:

- **Draft.** An agent writes the plan's steps in salon's form: a label for each, its
  marks, parts where a step was built in part, and a last gate. A step's words are kept,
  and so is what it says was built, as prose; nothing is rewritten as `by`.
- **Prove.** `salon plan check` reads the document and refuses what it cannot read.
- **Verify.** A different model, read-only, compares the document before and after: each
  step's words and whether it is done are kept, and nothing else of the document changed.
- **Gate.** The human reads the wording: a label, a mark taken from a title, a gate added.

Salon's own ideation plan was converted so by hand on 2026-12-02 and became SAL-PL-5
(`done/plan_step_tool_plan.md`, step 3).

For project-nova: the `core/` half only, one workflow that writes `core/**` and
`Resources/**`, with `build` and `test`.

## Open

1. **Submodules in a step's worktree.** Does salon fill them (`git submodule update
   --init` after the worktree is made, from the main checkout's own objects), or is a
   repository with submodules refused with a reason? To be seen failing first (step P1).
2. **Files a check writes.** For the DLLs of project-nova the author leans to the project
   no longer tracking them, as it already does not track `StreamingAssets`; that is a
   change to project-nova and the human's to decide. The other way is in salon: a list in
   `salon.json` of paths the build writes, left out of every step's changed files and
   never committed by a task.
3. **Work that is not committed.** A task starts from HEAD. A repository whose owner works
   for weeks in the working tree gives tasks stale code and merges that cannot begin. Is
   the answer a habit (commit before a task), a warning when a task starts over
   uncommitted changes in its write scope, or something salon does?
4. **`.claude/**` is protected, and a project may require agents to write there.** May a
   project open part of it, such as its skills, in `salon.json`?
5. **A check that is a person.** The Unity half is compiled by the editor the human has
   open. Is that a gate with its own wording ("compile and confirm"), or left out of
   salon until a machine can do it?
6. **Checks chosen by what changed**, needed by autobattler and not by the first case.
7. **Where plans are read from.** A path setting, as design.md already says, or the plans
   are moved. `salon plan address` takes a document in `docs/salon/plans/` only, so
   project-nova's `docs/plan/` waits on this.
8. **Is `adopt` a workflow salon runs, or a command (`salon init`) that runs the proof and
   leaves the drafting to a person or the Desk?** The proof is code either way.
9. **The size of a worktree** for a repository like autobattler: timed before anything is
   designed for it.
10. **Whether converting a plan is a task salon runs**: a `docs` or `plan` task given the
    plan to rewrite, with the `plans` check and a reviewer who compares the two, or left
    to a person. A planning task given an unapproved plan's address to rewrite is already
    wanted (`SAL-PL-5-ideation-and-suggestions.md`, p9).

## Steps

By hand, stage 0, on project-nova. P1 runs `dotnet` and waits until no salon task is
running.

- [ ] **P1. Prove the checks on an untouched worktree.** In a throwaway worktree of
  project-nova's HEAD, outside its checkout: `dotnet build project-nova.slnx` and the test
  command, once without the submodules filled and once with. Recorded in this plan: what
  each printed and how long it took, `git status` after each, and whether salon's test
  reader makes a report of the MSTest output. The worktree is removed after.
- [ ] **P2. Survey by agents.** The six questions of the shape's first stage, asked of
  project-nova by read-only agents, their answers kept with file and line. Compared with
  the table above: what they found that the author missed, and what they got wrong.
- [ ] **P3. A proposal for the `core/` half**: `salon.json` and one workflow, written
  outside project-nova, read against P1 and P2 by a different model.

Steps past these wait on open points 1 to 4.
