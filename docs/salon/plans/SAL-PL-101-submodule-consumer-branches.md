# Submodule consumer branches: one task changes a library and its consumer

A repository that holds another as a git submodule (the consumer and the library) can opt in for
that submodule. A task that belongs to no plan then changes files of both. One review sees both
diffs, the consumer's checks judge them together, and one approval lands the library commit and the
pointer. A repository that does not opt in behaves as it does today.

The request's words, 2026-12-28: "only salon can apply its write scope, review, checks and landing
to both sides as one change."

This document is in force for the first part of the design. What is left for later is in
[submodule_consumer_branches_plan.md](submodule_consumer_branches_plan.md), which holds no steps.

Specialist: plugins

Territory: src/**, tests/**, docs/salon/manual/**, docs/salon/concepts/**

Icon: 🧷

## What is there already

Read on 2026-12-28 at `af9a3dc12607`. Nothing was run.

- `GitRepository.FillSubmodules` and `Fill` (`src/Salon.SourceControl.Git/GitSourceControl.cs`)
  write each submodule's files into a worktree as plain files, read from the submodule in the main
  checkout. The folder holds no git folder. A recorded commit that the submodule lacks throws.
- `MoveSubmodule` resolves a commit in the main checkout's submodule, refuses one that no
  remote-tracking branch holds where there is a remote, and replaces the folder's files
  (`Refill`), dropping what the folder held.
- `ChangedPaths`, `PutBack`, `WouldIgnore` and `CommitAll` ask git about the worktree. Git sees
  nothing inside a submodule's folder.
- `Conflicts` and `MergeCommits` use `git merge-tree` in the consumer. Git takes the later of two
  pointers only where it can read both commits in the main checkout's submodule, and otherwise
  calls two moves a conflict. A pointer that only one side moved needs no commit to be read.
- `Follow` checks out a moved pointer in the main checkout's submodule after `Merge` or
  `FastForward`, and leaves the submodule where the commit is missing there.
- `StepTools.InSubmodule` (`src/Salon.Engine/StepTools.cs`) refuses every write into a submodule.
  A scope of `Modules/X/**` covers what is under the folder and not the pointer.
- `GitRepository.MergeMarked` runs `git merge-tree` in the consumer and commits the marked tree.
  `Driver`'s `MergeIn` and `PlanTasks`' mend use it where a merge conflicts.
- One `ISourceControl` is registered, in `src/Salon.Cli/Composition.cs`. The driver, the page's
  moves, `salon plan`, `TaskArchive`'s diff and the installer all open a repository through it.
  `GitRepository.Open` learns the main checkout's folder from the one `rev-parse` it already runs.
- `Policy.BuiltInProtectedPaths` and `Policy.ProtectedPaths` (`src/Salon.Core/SalonConfig.cs`)
  are patterns from the repository's root. `WriteDecision.OutsideScope` matches changed paths
  against them, so none matches `Modules/X/docs/salon/salon.json`.
- A task of no plan is merged by `Driver`'s `MergeBack` into the branch that is checked out. It
  runs no check at the merge. `TakeInConflict` escalates a pointer conflict to the person
  (`PlanBranches.PointersAmong`). A squashed landing is `Squash`, through `MergeCommits`.
- A plan's `revert` (`src/Salon.Cli/PlanCheck.cs`) reaches a landing that waits at a gate. I found
  nothing in salon that undoes a task already landed.
- A plan's landing answers `Landed` (`src/Salon.Engine/PlanLandings.cs`). `salon plan decide`
  prints its `NotTicked` and `NotFinished` (`src/Salon.Cli/PlanCheck.cs`), and the page's approve
  shows them as warnings (`src/Salon.Host/PlanMoves.cs`).
- A build that does not know a task's event reads past the event only where the event is marked
  `Passable` (`src/Salon.Core/Events.cs`). A plan's event has no such mark.
- Salon deletes a task's branch only where the task could not be started (`Driver.cs`).
- `RepositoryList` (`src/Salon.Engine/RepositoryList.cs`) gives each listed repository a key and a
  path, in salon's data folder of this machine.
- `IRepository` (`src/Salon.SourceControl.Abstractions/ISourceControl.cs`) has no fetch and no
  push. `SimulatedRepository` fills no submodule.
- SAL-PL-92's trial `SAL-PL-92e` is not done. The time and size of a fill are not measured.

## Decided

- 2026-12-28, the person: "Perhaps a better rule is that submodule salon checkouts must develop on
  their own branches, e.g. one for salon and one for project-nova, and it is the merging back into
  main from contributors that is the thing the submodule must own entirely."
- 2026-12-28, the person: "I think we could enforce this just to say that merging the branch in the
  upper repo back into main first require merging all submodules into the consumer branch? So if
  something is landed, it is by definition in the available version of the submodule?"
- 2026-12-28, the person, of a mend inside the library: "If this is in the consumer branch then a
  mend seems reasonable".
- 2026-12-28, the person: "Yes I think this deeper salon submodule integration should be opt in on
  the parent and only for submodules setup for salon."
- 2026-12-28, the person, of salon pushing: "I'm not attached to the salon never pushes idea - this
  was more of a description than a proscription."
- 2026-12-28, the request, of what waits for a later plan: "tasks and gates of a consumer's plan,
  mends inside the library, the page and Desk showing how far branches are apart, salon starting a
  merge into the library's `main`, pushing, nested opted-in submodules, and carrying a check's pass
  between repositories. Until then, a task of a plan that would write inside the library is refused
  with a clear reason, a conflict inside the library goes to the person, and the library's `main`
  is merged by an ordinary task there or by hand."
- **Choice 87 of SAL-TK-1097: The opt-in setting's shape.** cowtrix, 2026-12-28, took option a,
  "Object per submodule":
  `"sharedSubmodules": { "Modules/X": { "repository": "<listed key>" } }`. "Later per-submodule
  settings, such as which of the library's checks run, fit inside."
- **Choice 88 of SAL-TK-1097: The library branch's name.** cowtrix, 2026-12-28, took option a,
  "One per consumer branch": `consumer/<key>/<consumer's branch>`, such as
  `consumer/project-nova/main`. "No further setting; a landing on a feature branch makes its own
  library branch."

## The author's choices

- **The pointer on the consumer's branch is the only record.** The order of a landing is: make the
  library commit and hold it by a ref in the library; move the consumer's branch; then set the
  consumer's library branch to the pointer that the consumer's branch records. The library branch
  is never read as a source: a merge starts from recorded pointers. Where the two differ, salon
  sets the library branch from the pointer. The hand-written design moved the library branch first,
  so a run cut off between the moves left unlanded work that the next landing built on. The
  library commit is still in the library before the consumer lands, so what is landed is in the
  library.
- **The library's files merge as the consumer's files do.** Where both sides moved the pointer,
  salon merges the two library commits three ways, with the pointer at the merge base of the two
  consumer commits as the base. It does not take "the later commit". Two tasks from one commit
  merge as usual. A pointer that the person reverted stays reverted: a task begun before the revert
  brings only its own change, not the undone work beneath it.
- **Undoing a landed change needs no new command.** The person runs `git revert` on the consumer's
  commit, which puts the old pointer back, and salon sets the library branch to it, keeping the
  commit it stood at under a ref. Or the person runs a task that reverses the files, which moves
  the pointer forward. A library `main` that already took the work is undone in the library.
- **A squash keeps the library's commits.** The consumer's squash commit records the pointer at the
  library's tip, and the task's library commits are behind it. The library's merges into `main`
  are true merges, so no library history is rewritten.
- **A ref for each library commit salon makes**, `refs/salon/<consumer's key>/<commit>`. Salon
  removes none in this part, as it keeps task branches.
- **A listed key is this machine's.** The key in the setting and in the library branch's name is
  the one `RepositoryList` made from a folder's name. A clone that lists either repository under
  another key is refused with a reason until the setting is changed. A second clone or machine is
  left for later.
- **Protected paths inside a library are both repositories'.** A path under the submodule is judged
  by the consumer's protected paths as written and, relative to the library's root, by salon's
  built-in paths and the `protectedPaths` of the `salon.json` in the library commit that the task
  began from.
- **No check is run at the merge of a task of no plan**, as today for the consumer's own files. Only
  the consumer's checks run in the consumer's task. The library's checks run on a task in the
  library.
- **Nothing is pushed.** The person pushes the library's branch from the listed library before the
  consumer. `push.recurseSubmodules=check` still refuses the other order.
- **`move_submodule` reads the listed library** for an opted-in submodule, with no fetch by the
  person. This is how a consumer takes the library's `main` in this part, once `main` holds the
  consumer's work. Today's rule, that a remote-tracking branch holds the commit, would refuse
  work that is landed and not yet pushed. The listed library also holds the branches of its own
  unapproved tasks. So the commit must be held by the branch that the listed library has checked
  out, where salon lands the library's tasks, by a remote-tracking branch of the listed library,
  or by one of this consumer's `consumer/<key>/…` branches there.
- **One source control for every opening.** The registered source control gives each repository
  it opens a way to ask for the libraries, so the page, the command line, the server and the
  installer need no code of their own. The libraries are asked for when a member needs them, so
  a repository that the server holds open sees a changed setting.
- **A mirror that cannot set a library branch stops nothing.** The pointer on the consumer's
  branch is the record, and no merge reads the library branch. Salon says why, and sets the
  branch at a later call.
- **The page gains nothing to show a library branch that was not set.** The reason is in the
  log, and in what a plan's landing already answers. The reason of a task merged with no command
  that a person ran, as after an approval on the page, is in the task's log alone. A lasting sign
  on the page would have to clear when the branch is set, which belongs with the page showing how
  far branches are apart, left for a later plan.
- **The pointer that a library write moves is salon's own.** It is not judged against the write
  scope, since a scope of `Modules/X/**` allows the files under the folder and not the pointer.
- **A task keeps the libraries it started with.** A setting or list changed under a task
  escalates it, so its library files are never left out of a commit without a word.
- **A submodule inside an opted-in library is read-only**, filled from the listed library.
- **A repository that has not opted in starts the same git calls.** With no libraries given,
  every member does what it does today.
- **The explicit merge base is given by made commits**, which git 2.38 can merge.
  `git merge-tree --merge-base` needs git 2.40, and raising salon's requirement would reach
  repositories that have not opted in.
- **Two gates.** `SAL-PL-101f` lands the reading of a listed library: sound on its own, and it
  spares the person the push and fetch between two tasks. `SAL-PL-101n` lands the writing. No
  step allows a write inside a library before `SAL-PL-101g` judges the library's protected paths.
- **Size.** SAL-PL-92 was approved with 2,900,000 weighted tokens and used 5,437,851. This plan is
  larger: expect about 8,500,000, of which about 3,500,000 reach `SAL-PL-101f`.

## Open

- Whether git fetches a commit from the listed library by its id on this git, or needs a ref name.
  `SAL-PL-101c` finds out. `SAL-PL-101c` waits on the answer.

## Steps

- [x] [[a]] {human} **Time a submodule fill on project-nova.** Do the trial of `SAL-PL-92e` and
  mark `SAL-PL-92e` done: note how long a worktree takes to appear, how large the worktree is, and
  that `git status` and `git submodule status` in the main checkout are unchanged. Press Fail step,
  and this plan is reshaped, where a worktree takes over a minute to appear, the filled submodules
  add over 1 GB, or the main checkout changed. A fill is paid at every attempt and check step, so
  such a result means salon must reuse a fill before anything here is built.
- [x] [[b]] {after a; by SAL-TK-1176} **Opt-in setting for shared submodules.** `SalonConfig` and `SalonJson`
  (`src/Salon.Core/`) gain the setting of choice 87 of SAL-TK-1097,
  `"sharedSubmodules": { "Modules/X": { "repository": "<listed key>" } }`, which names, for a
  submodule's path, the listed repository behind the submodule. A new resolver in `Salon.Engine`
  turns the setting into the consumer's listed key and the library folders from `RepositoryList`.
  A task is refused at its start, with a reason that names the path and the key, where: the
  consumer or the named repository is not listed; the named repository is the consumer; the named
  repository has no `salon.json`; or the path is no submodule in the consumer's `.gitmodules`. A repository without
  the setting reads no list it did not read before. `docs/salon/manual/workflows.md` gains the
  setting under "Git submodules". Tests: the parsing in `Salon.Core.Tests`, and each refusal with
  the simulated repository where it can say it.
  - Files: `src/Salon.Core/SalonConfig.cs`, `src/Salon.Core/SalonJson.cs`, `src/Salon.Engine/**`, `tests/Salon.Core.Tests/**`, `tests/Salon.Engine.Tests/**`, `docs/salon/manual/workflows.md`
  - Same file: the open steps of SAL-PL-85, SAL-PL-86, SAL-PL-96, SAL-PL-98, SAL-PL-99 and SAL-PL-100 change other settings and other behaviour in these files, so a merge settles neighbouring lines.
- [x] [[c]] {after b; by SAL-TK-1178; large} **Source control reads a listed library.** `IRepository` gains a
  member that takes a function which gives the consumer's listed key and its libraries, each a
  submodule's path and the folder of its repository. The member answers a repository that asks
  the function whenever a member needs the libraries. `SAL-PL-101d` and `SAL-PL-101h` use the
  key. Where the function gives no library, every member does as today and starts the same git
  calls. Where the function gives a library, for that submodule's path only: `FillSubmodules`
  and `Refill` read the library folder, and nested submodules from the library folder's own; a
  recorded commit that the library lacks throws a message that names the library folder and
  `git fetch`; `MoveSubmodule` resolves the commit in the library folder and refuses a commit
  that neither the library's checked-out branch, a remote-tracking branch of the library, nor a
  branch `consumer/<consumer's key>/…` of the library holds; and `Follow` fetches the new commit
  from the library folder into the main checkout's submodule before the checkout. Tests in
  `GitSourceControlTests`, on `GitSourceControlFixture`, catch: a fill from the main checkout's
  stale submodule; a main checkout left behind its pointer for want of the commit; a move to a
  commit that only a task branch of the library holds; a repository with no library behaving
  otherwise than today.
  - Files: `src/Salon.SourceControl.Abstractions/**`, `src/Salon.SourceControl.Git/GitSourceControl.cs`, `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`, `tests/Salon.Core.Tests/SourceControl/**`
  - Same file: `SAL-PL-99a`, `SAL-PL-99b` and `SAL-PL-99c` change what a pause does, and `SAL-PL-100c` belongs to the trial of a guard on where registered things are constructed. This step changes what source control reads, so a merge settles neighbouring edits.
- [x] [[d]] {after c; by SAL-TK-1181} **Library branch mirrors the pointer.** A member of the repository opened
  with libraries takes a branch of the consumer and sets, in each library, the branch
  `consumer/<consumer's key>/<the consumer's branch>` (choice 88 of SAL-TK-1097) to the pointer
  that the consumer's branch records. The member creates the library branch where it is missing.
  Where the pointer is not ahead of the commit the library branch stood at, the member keeps that
  commit under a ref. The member leaves a library branch as it is, and answers why, where the
  library branch is checked out in the library, or where a library branch left behind by a
  deleted consumer branch blocks the new name, which the answer names. The member answers such
  a reason and does not throw. The member writes no other branch of the library.
  Tests in `GitSourceControlTests` catch: the library's `main` moved; two branches of one consumer
  setting one library branch; a library branch not set back after a `git revert` of the pointer,
  or a commit lost by that; a checked-out branch moved.
  - Files: `src/Salon.SourceControl.Abstractions/**`, `src/Salon.SourceControl.Git/GitSourceControl.cs`, `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`, `tests/Salon.Core.Tests/SourceControl/**`
  - Same file: `SAL-PL-99a`, `SAL-PL-99b` and `SAL-PL-99c` change what a pause does, and `SAL-PL-100c` belongs to the trial of a guard on where registered things are constructed. This step changes which library branches salon writes, so a merge settles neighbouring edits.
- [x] [[e]] {after d; by SAL-TK-1183; large} **Engine works from the listed library.** `Salon.Engine` gains an
  `ISourceControl` that wraps another and gives every repository it opens the function of
  `SAL-PL-101c`, which reads the setting of the main checkout's `salon.json` through the
  resolver of `SAL-PL-101b`. `src/Salon.Cli/Composition.cs` registers the wrapper in place of
  the bare git one, so the driver, the page's approve button, `salon plan decide`, the diffs and
  the installer all get the libraries. Opening never fails for a setting that does not resolve:
  no library is given, and the refusal of `SAL-PL-101b` says why at a task's start. The engine
  calls the member of `SAL-PL-101d` after a task of no plan is merged, after a plan's landing and
  before a task of no plan starts, for the branch that moved or that the task starts from, and
  calls nothing where the consumer is on no branch. A reason that the member answers stops
  nothing at any of the three calls: a merge or landing stays recorded as merged, never as held,
  and the task starts. The engine records the reason in the task's log, as a new event of
  `src/Salon.Core/Events.cs` that is marked `Passable` and that no state folds, or in the plan's
  log, as a new event of `src/Salon.Core/PlanRun.cs`. A command that a person ran to make the
  merge prints the reason. A plan's landing also answers the reason in `Landed`, so that
  `salon plan decide` prints the reason and the page's approve shows the reason among the
  warnings of the move's answer (`PlanMoves.cs`), as `docs/salon/styles/layout.md`, "The
  right-hand column", says: "A plan's move is answered in parts, below the toolbar", and
  "Warnings and what to do next are never folded." The page draws nothing for a task's reason.
  A step's prompt, `move_submodule`'s refusals and `Texts/submodules.md` say that an opted-in
  submodule's commit comes from the listed library.
  `docs/salon/manual/workflows.md`, `server.md` and `installing.md` say so. `SubmoduleTests`
  catches, on real git: a check built against the main checkout's submodule and not the library;
  `move_submodule` to a commit that the library's checked-out branch holds refused; a plan
  landed from the page or the command line that leaves the main checkout behind its pointer; a
  merge recorded as held because the library branch was checked out in the library; a plan's
  landing that could not set a library branch and answers no reason; and a landing cut off
  before the library branch was set that the next run does not repair.
  - Files: `src/Salon.Engine/**`, `src/Salon.Cli/**`, `src/Salon.Host/PlanMoves.cs`, `src/Salon.Core/Events.cs`, `src/Salon.Core/PlanRun.cs`, `src/Salon.Core/PromptBuilder.cs`, `src/Salon.Core/Texts/submodules.md`, `tests/Salon.Engine.Tests/**`, `tests/Salon.Core.Tests/**`, `docs/salon/manual/**`
  - Same file: the open steps of SAL-PL-85, SAL-PL-86, SAL-PL-96, SAL-PL-98 and SAL-PL-99 that change these files do so for sessions, waits, icons, forks that hold work and pauses, and `SAL-PL-100c` belongs to the trial of a guard on where registered things are constructed. This step changes what the registered source control reads, and records a library branch that was not set.
- [x] [[f]] {after e; gate} **Listed libraries are read.** Judge from the accounts whether an
  opted-in submodule is filled, moved, followed and mirrored from the listed library, and whether a
  repository that has not opted in is unchanged.
  - Read: account of SAL-PL-101c
  - Read: account of SAL-PL-101d
  - Read: account of SAL-PL-101e
- [x] [[g]] {after f; by SAL-TK-1220; small} **Protected paths inside a library.** A function in `Salon.Core`
  gives, from a consumer's protected paths, a submodule's path and the library's `salon.json` text
  at the task's starting pointer, the patterns that judge paths under the submodule: the
  consumer's as written, and salon's built-in paths, the harness folders and the library's
  `protectedPaths` under the submodule's path. A library `salon.json` that cannot be read refuses
  the whole folder. `WriteDecision` judges by those patterns. Tests in `Salon.Core.Tests` catch a
  write of `Modules/X/docs/salon/salon.json`, `Modules/X/docs/salon/workflows/a.json`,
  `Modules/X/.claude/a` or a path the library alone protects, under a scope of `Modules/X/**`; and
  the same where the task's own change to the library's `salon.json` unprotects it.
  - Files: `src/Salon.Core/WriteDecision.cs`, `src/Salon.Core/SalonConfig.cs`, `tests/Salon.Core.Tests/**`
  - Same file: the open steps of SAL-PL-85, SAL-PL-96, SAL-PL-98, SAL-PL-99 and SAL-PL-100 that list these files change sessions, icons, forks that hold work, pauses and a guard on construction. This step adds the patterns that judge paths inside a library.
- [x] [[h]] {after f; by SAL-TK-1221; large} **Source control commits inside a library.** For a submodule opened
  with its library, `ChangedPaths` lists the files changed inside the filled folder by their paths
  from the consumer's top, through an index of its own against the library's repository;
  `PutBack` restores them; `WouldIgnore` answers by the library's ignore rules; and `CommitAll`
  commits them into the library with the recorded commit as parent, holds the commit by
  `refs/salon/<consumer's key>/<commit>`, and records it as the pointer in the consumer's commit.
  `WriteDiff` and `ReadDiff` show the library's file diff under the submodule's path.
  `MoveSubmodule` refuses a folder that holds uncommitted changes. Tests in `GitSourceControlTests`
  catch: a change inside the folder that is not listed, not committed, or not in the diff; a new
  file the library ignores reported as kept; a commit that `git gc --prune=now` in the library
  removes; a move that discards an edit.
  - Files: `src/Salon.SourceControl.Abstractions/**`, `src/Salon.SourceControl.Git/**`, `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`, `tests/Salon.Core.Tests/SourceControl/**`
  - Same file: `SAL-PL-101g` adds tests of protected paths to `Salon.Core.Tests`, outside `SourceControl/`. The open steps of SAL-PL-99 and SAL-PL-100 that list these files change pauses and a guard on construction, not what source control commits.
- [x] [[j]] {after g, h; by SAL-TK-1227; large} **A task writes inside a library.** For a task of no plan,
  `StepTools` allows a write inside an opted-in submodule that the write scope covers, and judges
  it with the patterns of `SAL-PL-101g`; the driver judges, puts back and commits the same paths.
  A submodule within the library stays refused. Where committing allowed library files moves
  the pointer, no judgement of the task's changed paths, `DelegatedWork.Refusal` included,
  counts the pointer's path against the write scope or a grant, and nothing puts the pointer
  back; a pointer moved in any other way is judged as today. A task of a plan is refused
  such a write with a reason that says a plan's tasks cannot change a library yet and names a
  task outside the plan. Agents with file tools of their own are held by the driver's judgement
  of changed paths. A task records at its start the libraries it was given, on `TaskStarted`
  (`src/Salon.Core/Events.cs`), folded in `TaskState.cs`. A task that recorded libraries
  escalates where a later attempt or its merge is given others. A task writes inside a library
  only where the task's start recorded the library. A prompt for a step whose scope reaches inside,
  author and reviewer, names the library as writable and carries the library's `contextFiles`,
  read at the starting pointer. A task whose library changes are written is not landed by this
  step: `MergeBack` holds it, with a reason, until `SAL-PL-101m`. `workflows.md`, `server.md`
  and `architecture.md`, under "What a step is given", say what is writable, refused and given.
  `SubmoduleTests` catches: a refused write in a task of no plan inside its scope; a library
  change under a scope of `Modules/X/**` refused as a pointer outside the scope; a write accepted
  in a plan's task, to a library protected path or into a nested submodule; a library change
  left out of the commit after the setting was removed; a reviewer whose diff, or the diff the
  person reads on the page, lacks the library's change.
  - Files: `src/Salon.Engine/**`, `src/Salon.Core/Events.cs`, `src/Salon.Core/TaskState.cs`, `src/Salon.Core/PromptBuilder.cs`, `src/Salon.Core/Texts/submodules.md`, `tests/Salon.Engine.Tests/**`, `tests/Salon.Core.Tests/**`, `docs/salon/manual/**`
  - Same file: the open steps of SAL-PL-85, SAL-PL-86, SAL-PL-96, SAL-PL-98 and SAL-PL-99 that change these files do so for sessions, waits, icons, forks that hold work and pauses, and `SAL-PL-100c` belongs to the trial of a guard on where registered things are constructed. This step changes which writes are refused and what a task records at its start.
- [x] [[k]] {after h; by SAL-TK-1228; large} **Source control merges library changes.** For a submodule opened
  with its library, where both sides of a merge moved its pointer from the merge base's,
  `Conflicts`, `MergeCommits` and `Merge` merge the two library commits three ways with the
  merge base's pointer as the base, commit the result in the library under a `refs/salon` ref,
  and give the consumer's merge that pointer. `MergeMarked` does the same: the marked commit of
  a merge whose consumer files conflict holds the merged library pointer. The base is given by
  made commits, not `--merge-base`. Where the library's lines conflict, the submodule's path is
  named as a conflict, as a pointer conflict is now. `Merge` makes the whole consumer commit
  before it moves the consumer's branch, so a run cut off before the move changes no branch.
  The merge of two pointer moves applies wherever the submodule is opted in, plans' branches
  included; `SAL-PL-101m` updates `workflows.md` and `SAL-CN-9` before the gate. Tests in
  `GitSourceControlTests` catch: the second of two library changes from one commit dropped; one
  of two library changes that merge cleanly dropped from a marked merge whose consumer file
  conflicts; a reverted library change brought back by a task begun before the revert; a
  conflicting library merge landed.
  - Files: `src/Salon.SourceControl.Abstractions/**`, `src/Salon.SourceControl.Git/**`, `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`, `tests/Salon.Core.Tests/SourceControl/**`
  - Same file: `SAL-PL-101j` adds tests of prompts and refusals to `Salon.Core.Tests`, outside `SourceControl/`. The open steps of SAL-PL-99 and SAL-PL-100 that list these files change pauses and a guard on construction, not what source control merges.
- [x] [[m]] {after j, k; by SAL-TK-1240} **One approval lands a library change.** `MergeBack` no longer holds
  a task with library changes. `MergeBack` and `Squash` land through the merge of
  `SAL-PL-101k` and then call the member of `SAL-PL-101d`. A conflict inside the library is
  escalated to the person, saying to merge the two commits in the listed library and then merge
  the branches by hand, with no push asked for. The Desk's text on the repository's state
  (`Desk.RepositoryStateText`) says, for an opted-in submodule, that one task of no plan may
  change both sides and that a plan's task may not; other submodules keep today's sentence.
  `workflows.md`, `SAL-CN-9` and `manual/plugins/design.md`, where it speaks of consumer
  branches, say what is built, including the Desk's sentence, the undo by hand and the squash.
  `SubmoduleTests` runs on real git and catches: one approval that lands the consumer's files
  without the library commit; two tasks from one commit losing either's work; a squashed landing
  whose pointer is pruned; a run cut off after the consumer's move and before the library
  branch's that lands the work twice or leaves the branch behind.
  - Files: `src/Salon.Engine/**`, `src/Salon.Core/Desk.cs`, `src/Salon.Core/PlanRun.cs`, `tests/Salon.Engine.Tests/**`, `tests/Salon.Core.Tests/**`, `docs/salon/manual/**`, `docs/salon/concepts/**`
  - Same file: the open steps of SAL-PL-85, SAL-PL-86, SAL-PL-96, SAL-PL-98, SAL-PL-99 and SAL-PL-100 that change `Driver.cs`, `Desk.cs`, `PlanRun.cs`, `SAL-CN-9` and `manual/**` change other behaviour.
- [x] [[q]] {after k; by SAL-TK-1238; small} **Library fill uses recorded attributes.** A submodule filled or refilled from its listed library has its files converted (line endings, filters) by the `.gitattributes` of the commit that is written, never by those of the branch the library has checked out. A test in `GitSourceControlTests` is written first: the library's checked-out branch and the recorded commit differ in `.gitattributes`, and after a fill and after a move `ChangedPaths` lists nothing inside the folder and the files' bytes are those the recorded commit's attributes give. Where the test shows no fault, it is kept and the code is not changed. A repository with no library starts the same git calls as today. A second test lists a linked worktree of the library as the library's folder, edits a file in the filled folder, calls `CommitAll`, and finds the commit under `refs/salon/<consumer's key>/` in the library.
  - Files: `src/Salon.SourceControl.Git/GitSourceControl.cs`, `tests/Salon.Core.Tests/SourceControl/**`
  - Same file: `SAL-PL-101j` and `SAL-PL-101m` add tests to `Salon.Core.Tests` outside `SourceControl/`. Open steps of other plans that list these files change other behaviour than how a library's files are written.
- [x] [[r]] {after m, q; by SAL-TK-1250; small} **Unresolved library setting stops a merge.** Where `sharedSubmodules` is set and cannot be read or resolved as a merge is made, and both sides of the merge moved a submodule's pointer to different commits, salon does not make the merge and says why, naming the setting. Today it is then given no library, and git may take the later pointer, which can bring back what was reverted between the two. A merge in which at most one side moved the pointer is made as today, and so is every merge of a repository that has not opted in. A merge that was made is never reported as failed because the setting broke after it. Tests on real git catch: two moved pointers merged while the setting is broken; a merge with one moved pointer refused for a broken setting.
  - Files: `src/Salon.Engine/LibrarySourceControl.cs`, `src/Salon.Engine/SharedSubmodules.cs`, `src/Salon.Engine/Driver.cs`, `src/Salon.Engine/PlanBranches.cs`, `src/Salon.SourceControl.Abstractions/**`, `src/Salon.SourceControl.Git/GitSourceControl.cs`, `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`, `tests/Salon.Engine.Tests/**`, `tests/Salon.Core.Tests/SourceControl/**`, `docs/salon/manual/workflows.md`
  - Same file: open steps of other plans that list these files change other behaviour than what a merge does with a shared submodule's setting.
- [x] [[s]] {after r; by SAL-TK-1254} **Library files count in reruns and advice.** A failed test named after a library file that differs between the pointer the work started from and the pointer checked is not run again as unrelated, whether the task wrote the file, moved the pointer or took it in with another task's work as it resolved a conflict; the same holds for the checks of a plan's branch. Where the files cannot be told, no failed test is run again alone. This is for opted-in submodules; others stay as today. Where salon cannot merge an opted-in pointer because the listed library lacks a commit, or because the merge bases record different pointers, what the person is told says so, and for a missing commit says to fetch it into the library's folder first. Tests catch: such a failed test run again after a resolved conflict; advice to merge commits that the library lacks; the words for a conflict with an opted-in and another submodule; a plan's recorded conflict that loses the library. `MergeBackTests` and `GitSourceControlTests` are run whole, with every tier, and the account gives the result.
  - Files: `src/Salon.Engine/Driver.cs`, `src/Salon.Engine/CheckReruns.cs`, `src/Salon.Engine/PlanBranches.cs`, `src/Salon.Engine/PlanTasks.cs`, `src/Salon.Core/PlanRun.cs`, `src/Salon.SourceControl.Abstractions/**`, `src/Salon.SourceControl.Git/GitSourceControl.cs`, `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`, `tests/Salon.Engine.Tests/**`, `tests/Salon.Core.Tests/**`, `docs/salon/manual/workflows.md`
  - Same file: open steps of other plans that list these files change other behaviour than how a shared submodule's files are counted and its conflicts told.
- [x] [[n]] {after m, q, r, s; gate} **Libraries change and land in one task.** Judge from the accounts and checks whether the request's "Done when" holds: one approval lands both sides; two tasks both land; a cut-off run recovers with nothing unapproved; a library's protected paths and `main` cannot be written; a repository that has not opted in is unchanged; and no required check or review is weakened.
  - Read: account of SAL-PL-101h
  - Read: account of SAL-PL-101j
  - Read: account of SAL-PL-101k
  - Read: account of SAL-PL-101m
  - Read: account of SAL-PL-101q
  - Read: account of SAL-PL-101r
  - Read: account of SAL-PL-101s
- [ ] [[p]] {after n; human} **Try a throwaway library and consumer.** Install the build. Make a
  small library and a small consumer that holds it as a submodule, list both, and opt the consumer
  in with `sharedSubmodules` in the consumer's `salon.json`. Run a task that changes both and
  approve it. Run two tasks from one commit that change the library and approve both. Press Fail
  step where a change is missing from either repository, where the library's branch
  `consumer/<consumer's key>/<branch>` is not at the consumer's pointer, or where the library's
  `main` moved. Do not use Callistemon.Blazor.
