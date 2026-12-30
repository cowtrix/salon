# Git submodules: filled in worktrees, and pointer moves by a task

A submodule is another repository inside a folder of this one; the outer repository records only
which commit of it to use (the pointer). Salon leaves that folder empty in a worktree, so a task
can neither build against a library kept so nor change it. The request is project-nova's, given by
the person on 2026-12-27 and not urgent: "A library kept as a submodule can therefore be neither
built against nor changed by a task."

The plan fills submodules, and lands that first. A library is then changed by a task in the
library's own repository, and a task here moves the pointer. A task never commits inside a
submodule.

Display title: Tasks build with git submodules

Territory: src/**, tests/**, docs/salon/manual/**, docs/salon/concepts/SAL-CN-9-plan-branch.md

Icon: 🪆

## What is there already

- `GitRepository.AddWorkingCopy` (`src/Salon.SourceControl.Git/GitSourceControl.cs`) runs
  `git worktree add --detach` and nothing for submodules.
- `GitRepository.Export` writes a commit's files with `read-tree` and `checkout-index` through an
  index of its own, which leaves the repository's own index as it is.
- `GitRepository.RemoveWorkingCopy` and `RemoveWorkingCopiesUnder` delete the folders with
  `Folders.Discard` and prune worktrees.
- `ChangedPaths`, `PutBack`, `WouldIgnore` and `CommitAll` ask git of the outer repository only.
  `FileExistsAt` says that a pointer is nothing that is there, and `CaseRenamed` takes it for a folder.
- `src/Salon.Engine/Driver.cs` makes a worktree for a step's attempt, for a plan's checks, for a
  check run at the base, and to write a plan's document. `PlanBranches.RunChecksAsync` makes one
  for checks on a plan's branch. `PlanLandings.cs`, `OtherPlansTicks.cs` and
  `PlanDocumentMoves.cs` make one to write a plan's document.
- `BranchReading.cs` and `OwnerRoom.cs` use `Export` to give an agent files to read.
- `StepTools` (`src/Salon.Engine/StepTools.cs`) holds an agent's writes to the write scope. Nothing
  there knows a submodule, so a file an agent writes into a submodule's empty folder is in no
  commit (read, not run).
- `Installer.Export` (`src/Salon.Cli/Installer.cs`) builds from `git archive`, which leaves
  submodules out. Salon's own repository has no `.gitmodules`.
- `SimulatedRepository` (`src/Salon.SourceControl.Simulated`) holds no submodule.
  `SourceControlContractTests` holds it and git to the same answers.
- No call I found in the source control projects or `Salon.Engine` fetches or pushes.
- A task changes files only through salon's tools and its commands, so no tool moves a pointer.
  `Rights.ToolsOf` (`src/Salon.Core/Rights.cs`) gives `delete`, `copy` and `move` with the `write`
  right.
- `GitRepository.ChangedPaths` and `CommitAll` ask git for changes without
  `--ignore-submodules=none`, so a repository's `ignore` setting for a submodule can hide a moved
  pointer from both (read, not run). `PathsChanged` passes that option. The diff that `WriteDiff`
  and `ReadDiff` make spells out neither that option nor `--submodule`.
- `GitRepository.Merge` and `FastForward` run `git merge` in the main checkout and nothing for
  submodules, so a submodule's checkout stays at the old commit (read, not run).
- A task's own conflict is merged with the marks left by `MergeMarked` (`Driver.MergeIn`, reached
  from `TakeInConflict`), and so is the mend of a plan's branch (`PlanTasks.cs`). A conflicted
  pointer holds no marks for an author to read (git's behaviour, not tried here).
- `PlanScheduler.Mend` has the server start a mend for a conflict whose files are all in the plan's
  territory and none of them the plan's document, and `PlanScheduler.Mendable` lets the owner ask for
  one by the same test. Both read the plan's log only, where `BranchConflicted` lists the files by
  path. `Owner.cs` words the conflict that the owner is told and that the plan's escalation says.

## Decided

- 2026-12-27, the request: "The plan covers all three. Filling comes first and lands at a gate of
  its own, since it is useful without the rest: a task can then build against a library that it
  does not change."
- 2026-12-27, the request: "A trial on a real repository with submodules is a `human` step after
  the gate that lands the work, on the installed build. No gate asks the person to try the work."
- 2026-12-27, the request, of what is wanted: "Submodules are filled in task worktrees, on plan
  branches and in `salon install`, at the commit the superproject records."
- **Choice 85 of SAL-TK-997: How a library kept as a submodule is changed.** 2026-12-27, cowtrix
  "took option a, In the library's repo, then move the pointer." The option read: a task in the
  library's own repository, then a task here that moves the pointer; one change takes two tasks and
  two landings; the person pushes the library and fetches it into the submodule between them.
- **Choice 86 of SAL-TK-997: Who pushes a submodule's commits.** 2026-12-27, cowtrix "took option
  a, You push; salon never does." The choice was asked for tasks that write inside a submodule,
  which Choice 85 leaves out. Salon pushes no submodule.

## The author's choices

- **Files come from the main checkout's own copy of the submodule.** Salon neither fetches nor
  initialises a submodule. Salon fetches nothing today, and a fetch can be added later without
  undoing this.
- **A submodule the main checkout never initialised is left empty**, as today, and the agent is
  told. Leaving a submodule uninitialised is how a repository leaves it unfilled; salon adds no
  setting.
- **A recorded commit that the submodule's repository lacks refuses the worktree**, with a message
  that names the submodule, the commit and `git -C <path> fetch`. An empty or older folder would
  let a check judge the wrong code.
- **A submodule inside a submodule follows the same rules**, at every depth.
- **The files are written out, as `Export` writes them**, not as a clone or a linked worktree of
  the submodule. Nothing is registered in the submodule's repository, removing the worktree is
  deleting its folder, and the main checkout is only read. Each worktree takes a full copy of the
  submodule's files.
- **Only worktrees where code is read or built are filled**: a step's and a check's. A worktree
  made to write a plan's document, and the copies `BranchReading` and `OwnerRoom` read from, are
  not.
- **A step's tools refuse a write into a submodule.** Git does not see the file, so it would be
  lost without a word.
- **A repository with no `.gitmodules` file costs no git call.** The file's absence says that
  there is nothing to fill.
- **`salon install` is changed now.** The request names it, the step is small, and the rule is
  the one a worktree uses.
- **A pointer is moved by a tool, `move_submodule`, that takes the submodule's path and a commit.**
  An agent has no other way to move one. The commit is an id, a tag or a branch such as
  `origin/main`, and the task says which. A move backwards is allowed.
- **A commit that no remote-tracking branch holds is refused**, where the submodule's repository
  has a remote. A pushed pointer to an unpushed commit breaks every other clone, and the person
  pushes the library before the pointer moves.
- **A pointer is judged as one path.** A write scope that covers `Modules/X` allows the move;
  `Modules/X/**` names files inside and does not. The superproject's protected paths apply to the
  path. The submodule's own protected paths and `salon.json` apply to tasks in the library's
  repository only.
- **After salon moves the main checkout, a submodule's checkout there follows the pointer**, where
  it was at the old commit and holds no uncommitted change. Otherwise it is left, and `git status`
  shows it, also where a run is cut off between the two. Without this the landing leaves the
  checkout looking changed, and `git commit -a` would move the pointer back.
- **Two moves of one pointer that git cannot merge go to the person.** An author cannot merge the
  library's commits, and a conflicted pointer shows no marks.
- **The diff shows a moved pointer as its old and new commit.** The library's change was reviewed
  in the library's repository. A squash carries the pointer, a decline drops it with the branch,
  and `git revert` restores the old one.
- **Each step runs its own tests on real git.** They are in the `process` tier, which no check of
  a task runs, so a step's author runs the classes it changed with the `test` tool and
  `everyTier` true.
- **Cases that Choice 85 leaves out.** Salon keeps no branch in a submodule, never moves two
  repositories in one landing, and shows or undoes no change inside a submodule.
- **Only the repository's own pointers are moved.** A nested pointer follows the library's commit.
  Adding or removing a submodule is left to the person.

## Open

- Whether git's status stays silent about files written into a submodule's folder that has no
  `.git` of its own. `SAL-PL-92a` finds out by a test, and the rest of the filling waits on it.
- What filling costs in time and disk for each worktree of project-nova. Nothing was timed.
  `SAL-PL-92e` measures it.
- What git does in `merge-tree` with two moves of one pointer, where one commit contains the other
  and where neither does, and what the merged tree holds where git calls them a conflict.
  `SAL-PL-92f` finds out by a test, and `SAL-PL-92j` waits on it.

## Steps

- [x] [[a]] {by SAL-TK-1005} **Source control fills submodules.** `IRepository` gains a member that writes the files of each submodule of a given commit into a folder that already holds that commit's own files, and answers each submodule's path and whether the path was filled. A submodule is a pointer in the commit's tree that the folder's `.gitmodules` names. `GitSourceControl` reads the files from the repository at the same path in the main checkout, through an index of its own as `Export` does, and goes into submodules of submodules. A submodule the main checkout never initialised is left empty and answered as not filled. A recorded commit that is not in the submodule's repository throws `SourceControlException` naming the path, the commit and `git -C <path> fetch`. With no `.gitmodules` file in the folder the member answers nothing and starts no git. `SimulatedRepository` answers nothing. The tests in `GitSourceControlTests` use a real superproject with a submodule, built by `GitSourceControlFixture`, and catch: a submodule left empty, or filled with what the main copy has checked out rather than the recorded commit; a nested submodule left empty; `ChangedPaths` listing, or `CommitAll` committing, anything after a fill or after a file is written into the filled folder; a removed worktree that changed the main checkout's submodule or its repository; git started for a repository with no submodules.
  - Files: `src/Salon.SourceControl.Abstractions/ISourceControl.cs`, `src/Salon.SourceControl.Abstractions/Types.cs`, `src/Salon.SourceControl.Git/GitSourceControl.cs`, `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`, `tests/Salon.Core.Tests/SourceControl/**`
- [x] [[b]] {after a; by SAL-TK-1009; large} **Steps and checks get filled worktrees.** `Driver.cs` calls the member of `SAL-PL-92a` for the worktree of a step's attempt, of a plan's checks and of a check run at the base, and `PlanBranches.RunChecksAsync` for its check worktree. A fill that throws starts no agent and no check, removes the worktree, and shows the message where a failure to make the worktree shows. `StepTools` refuses `edit_file`, `delete`, `copy` and `move` where a target, or a source that would be removed, is inside a submodule, filled or not, with a reason that says a task cannot change a submodule. The refusal comes before `WouldIgnore` is asked, since git fails for a path inside a submodule. Reading there is allowed. A step's prompt (`PromptBuilder.cs`) names each submodule as read-only, and each one not filled as empty, in words that the step defines in a new template `src/Salon.Core/Texts/submodules.md`; a repository without submodules gets the prompt it gets today. `workflows.md` gains a part on submodules under "Files and tools". `server.md`, "Rights", says that `delete`, `copy` and `move` refuse a path inside a submodule. The tests in a new `SubmoduleTests` run the driver on real git, copying `CaseRenameTests`, because the simulated repository holds no submodule. The tests catch: a check that cannot build against a submodule's file; an agent's write into a submodule accepted and then lost; a missing commit that lets a step run on an empty folder.
  - Files: `src/Salon.Engine/Driver.cs`, `src/Salon.Engine/PlanBranches.cs`, `src/Salon.Engine/StepTools.cs`, `src/Salon.Core/PromptBuilder.cs`, `src/Salon.Core/Texts/submodules.md`, `tests/Salon.Engine.Tests/SubmoduleTests.cs`, `tests/Salon.Core.Tests/RealUseTests.cs`, `docs/salon/manual/workflows.md`, `docs/salon/manual/server.md`
  - Same file: `SAL-PL-85j`, `SAL-PL-85k`, `SAL-PL-85m` and `SAL-PL-86w` change `Driver.cs`, `PromptBuilder.cs` and `workflows.md` for an author's session and a stopped attempt. This step fills a worktree that is made and names submodules in a prompt.
  - Same file: `SAL-PL-79j`, `SAL-PL-79m`, `SAL-PL-86p`, `SAL-PL-86s` and steps of SAL-PL-91 write of reach, forks and feedback in `server.md`. This step writes of submodules under "Rights".
  - Same file: steps of SAL-PL-91 that list `src/Salon.Core/Texts/**` write texts for feedback, not `submodules.md`, which this step makes.
  - Same file: the other open steps that list `RealUseTests.cs` or `tests/Salon.Engine.Tests/**` add tests of their own, and none concerns a submodule.
- [x] [[c]] {after a; by SAL-TK-1010; small} **Install fills salon's submodules.** `Installer.Export` (`src/Salon.Cli/Installer.cs`) calls the member of `SAL-PL-92a` on the folder that holds the unpacked archive, before anything is published. A submodule not initialised in salon's main checkout is named in the install's output, and a missing commit ends the install with the message of `SAL-PL-92a`. `installing.md` says so. A test beside `InstallSourceTests` calls `Export` on a real repository with a submodule and catches a submodule's file missing from the sources.
  - Files: `src/Salon.Cli/Installer.cs`, `tests/Salon.Host.Tests/InstallSourceTests.cs`, `tests/Salon.Core.Tests/RealUseTests.cs`, `docs/salon/manual/installing.md`
  - Same file: `SAL-PL-92b` and `SAL-PL-92c` each add only their own test class to `RealUseTests.cs`, where the list asks for one.
  - Same file: the other open steps that list `RealUseTests.cs` or `tests/Salon.Host.Tests/**` add tests of their own, and none tests `Installer.Export`.
- [x] [[d]] {after b, c; gate} **Filled submodules land.** Task worktrees, plan checks and `salon install` hold each initialised submodule at its recorded commit. A task builds against a library and cannot change it.
  - Read: account of SAL-PL-92a
  - Read: account of SAL-PL-92b
  - Read: account of SAL-PL-92c
- [x] [[e]] {after d; human} **Try filled submodules on project-nova.** Install the build that holds `SAL-PL-92d`. In project-nova's main checkout, run `git submodule update --init --recursive`. Run a small task whose check builds against `Modules/`. Note how long the worktree took to appear and how large it is, and that `git submodule status` and `git status` in the main checkout are as they were before.
- [x] [[f]] {after d; by SAL-TK-1014; large} **Source control moves a pointer.** `IRepository` gains a member that moves the pointer of a submodule in a working copy to a named commit, and a member that answers, of some paths, each that is a submodule in a given commit, with the id of the pointer there. The move resolves the name in the repository at the submodule's path in the main checkout. The move refuses a path that is no submodule, a submodule not initialised, a name that is no commit there (naming `git -C <path> fetch`), and, where that repository has a remote, a commit that no remote-tracking branch holds. A move stages the pointer in the working copy, replaces the folder's files with those of the new commit, nested submodules included, and answers the old id, the new id and the subjects of at most 20 commits between the two. `ChangedPaths` lists a moved pointer and `CommitAll` commits one whatever `ignore` or `diff` settings say, and `WriteDiff` and `ReadDiff` show its old and new id. `PutBack` of a submodule's path restores the pointer and the folder's files. A repository without `.gitmodules` starts the git calls it starts today. `SimulatedRepository` holds no submodule: the move throws and the other member answers none. The tests in `GitSourceControlTests` give the fixture's submodule a remote and catch: a move missing from the commit, also with `ignore = all`; an unpushed commit accepted; a removed library file still in the folder; new files left after `PutBack`. The tests also fix what `Conflicts` and `MergeCommits` answer for two moves of one pointer, along one line of the library's history and along two: along two lines, `Conflicts` names the pointer and `MergeCommits` answers null.
  - Files: `src/Salon.SourceControl.Abstractions/ISourceControl.cs`, `src/Salon.SourceControl.Abstractions/Types.cs`, `src/Salon.SourceControl.Git/GitSourceControl.cs`, `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`, `tests/Salon.Core.Tests/SourceControl/**`
- [x] [[g]] {after f; by SAL-TK-1016; small} **The main checkout follows a pointer.** Where `GitRepository.Merge` or `FastForward` moves the main checkout and a pointer changed, salon checks out the new commit, detached, in the submodule's checkout there, where that checkout was at the old commit and holds no uncommitted change. Otherwise the submodule's checkout is left as it is, and the merge still succeeds. A repository without `.gitmodules` starts no further git. The comments on the two members in `ISourceControl.cs` say so. `workflows.md` says so under the part on submodules that `SAL-PL-92b` adds. The tests in `GitSourceControlTests` catch: `git status` showing the submodule as changed after a clean fast-forward or merge; a submodule's uncommitted change lost; a submodule that the person had at another commit moved.
  - Files: `src/Salon.SourceControl.Git/GitSourceControl.cs`, `src/Salon.SourceControl.Abstractions/ISourceControl.cs`, `tests/Salon.Core.Tests/SourceControl/**`, `docs/salon/manual/workflows.md`
  - Same file: `SAL-PL-85j` and `SAL-PL-85k` change what `workflows.md` says of sessions, not of submodules.
- [x] [[h]] {after g; by SAL-TK-1022; large} **Tool that moves a submodule pointer.** A tool `move_submodule` with `path` and `commit` is defined in `Salon.Core` beside `DeleteFiles.cs`, served by `McpToolServer.cs` and carried out by `StepTools.cs` with the move of `SAL-PL-92f`. The tool is offered to a step that holds the `write` right, in a repository with a submodule. The tool refuses a path that the step may not write, by the rule that judges a changed file (`WriteDecision.Outside`), and passes on each refusal of the move; a refused call changes nothing. The answer and the log give the old id, the new id and the commits' subjects. After a move, the copy of the files that `read_file`, `search_files` and `list_files` answer from (`StepFiles`, taken as the attempt began) drops what it held under the path and takes the submodule's new files. The step's prompt, in the template that `SAL-PL-92b` defines, and the refusal of a write into a submodule that `SAL-PL-92b` defines, say that the library is changed in the library's own repository and the pointer is moved with `move_submodule`. The Desk's answer on the repository's state (`Desk.RepositoryStateText`) names each submodule and says that a change to a library is a task in the library's repository, then a task here that moves the pointer. A repository without submodules gets the tools and texts it gets today. `workflows.md` describes the whole route: the library's task, the person's push and fetch, the pointer task and its write scope. `server.md`, "Rights", says that the `write` right also gives `move_submodule` in a repository with a submodule, and what the tool refuses. The tests in `SubmoduleTests` run the driver on real git and catch: a check that builds against the old library after a move; a file read after a move that shows the old library; a landed task that left the pointer where it was; a move outside the write scope accepted. `ServerTests` in `tests/Salon.Tools.Mcp.Tests/`, whose `EveryTool` lists the server's tools by hand, gains `move_submodule` and a call that catches `path` or `commit` not reaching the tool.
  - Files: `src/Salon.Core/MoveSubmodule.cs`, `src/Salon.Core/Rights.cs`, `src/Salon.Core/ToolAccount.cs`, `src/Salon.Core/PromptBuilder.cs`, `src/Salon.Core/Desk.cs`, `src/Salon.Core/Texts/submodules.md`, `src/Salon.Engine/StepTools.cs`, `src/Salon.Engine/StepFiles.Edit.cs`, `src/Salon.Engine/Driver.cs`, `src/Salon.Engine/DeskRoom.cs`, `src/Salon.Tools.Mcp/McpToolServer.cs`, `tests/Salon.Engine.Tests/SubmoduleTests.cs`, `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`, `docs/salon/manual/workflows.md`, `docs/salon/manual/server.md`
  - Same file: `SAL-PL-86p`, `SAL-PL-91m`, `SAL-PL-91n`, `SAL-PL-91p`, `SAL-PL-91q` and `SAL-PL-91r` change other tools and sentences of `Desk.cs`, `DeskRoom.cs`, `McpToolServer.cs` and `ServerTests.cs`, for forks and feedback. This step adds a tool of its own and names submodules in the Desk's answer on the repository's state.
  - Same file: `SAL-PL-79j`, `SAL-PL-79m`, `SAL-PL-86p`, `SAL-PL-86s` and steps of SAL-PL-91 write of reach, forks and feedback in `server.md`. This step writes of `move_submodule` under "Rights".
  - Same file: `SAL-PL-85j`, `SAL-PL-85k`, `SAL-PL-85m` and `SAL-PL-86w` change `Driver.cs`, `PromptBuilder.cs` and `workflows.md` for sessions and stopped attempts, not for a submodule.
  - Same file: the other open steps that list `tests/Salon.Engine.Tests/**` add tests of their own, and none concerns a submodule.
- [x] [[j]] {after h; by SAL-TK-1024} **Pointer conflicts go to the person.** The person merges a conflict that has a submodule's pointer among its files, and salon starts neither a resolving author nor a mend for it. `PlanBranches.TakeIn` asks the member that `SAL-PL-92f` defines which conflicting files are pointers. `BranchConflicted` and `BranchConflict` (`src/Salon.Core/PlanRun.cs`) gain those files, each with the pointer's id on the plan's branch and on the repository's branch, and a log written without them reads as now. `PlanScheduler.Mend` and `PlanScheduler.Mendable` give no mend for a recorded conflict that holds a pointer, so neither the server nor the owner's `mend` starts one, and `PlanTasks.ForMend` refuses `salon task <workflow> --mend` for it. `Driver.TakeInConflict` asks the same member, for a task of a plan and of no plan, and escalates before it merges anything or opens an author. One message, defined in `PlanRun.cs`, names each submodule and its two commits, and says to merge the two in the library's repository, push, fetch into the submodule, and merge the branches here by hand with the pointer at the library's merge. The driver's escalation and the refusal of `ForMend` give the message. For a task's own conflict, the escalation of `Driver.TakeInConflict` keeps, after the shared message, the words the escalation has today about a merge by hand. Those words say to merge the plan's branch, or the repository's branch for a task of no plan, into the task's branch in one merge commit, to record that commit with `salon update <task>` and then to retry the task, and say what a retry runs (`AfterHandMerge`). `Owner.cs` words the plan's conflict with the message, in place of the words that a mend is awaited or may be asked for, so the owner is told the message and the plan's conflict escalation holds the message. On the page the person reads the escalation's full text, behind its button in the plan's column. Once the escalation waits on the person, the escalation is in the command bar, in the conversation of whoever passed the escalation up. Both places follow `docs/salon/styles/layout.md`: the rule that begins "An escalation shows in the column its title", and the rule on escalations under "Where each thing is read and answered", so no drawing code changes. `salon plan show <address>` prints the escalation's text once the escalation has been passed up, and until then prints which files conflict (`PlanCheck.Show`), so `PlanCheck.cs` does not change. The refusal of an owner's mend in `OwnerRoom.cs` names a pointer among its reasons. A conflict that git resolves by itself lands as today. `SAL-CN-9-plan-branch.md`, "Conflicts and mends", and `workflows.md` say so. The tests in `OwnerMendTests` record a pointer conflict in a plan's log over the simulated repository and catch: a mend of a pointer in the plan's territory started by the server, or accepted from the owner; a message that lacks the submodule or a commit. The tests in `SubmoduleTests` use real git, which alone holds a submodule, and catch: a taking in that records no pointer; a task's work merged with one of two diverged pointers dropped without a word; a task's pointer escalation that does not say to record the hand merge with `salon update <task>` and retry the task, so the person merges and cannot go on; a mend started by hand.
  - Files: `src/Salon.Core/PlanRun.cs`, `src/Salon.Core/Owner.cs`, `src/Salon.Engine/PlanBranches.cs`, `src/Salon.Engine/PlanScheduler.cs`, `src/Salon.Engine/PlanTasks.cs`, `src/Salon.Engine/OwnerRoom.cs`, `src/Salon.Engine/Driver.cs`, `tests/Salon.Engine.Tests/OwnerMendTests.cs`, `tests/Salon.Engine.Tests/SubmoduleTests.cs`, `docs/salon/concepts/SAL-CN-9-plan-branch.md`, `docs/salon/manual/workflows.md`
  - Same file: `SAL-PL-85j`, `SAL-PL-85k`, `SAL-PL-85m` and `SAL-PL-86w` change `Driver.cs` and `workflows.md` for sessions and stopped attempts, not for how a conflict is taken in.
  - Same file: the open steps that list `docs/salon/concepts/**`, such as `SAL-PL-86p` and steps of SAL-PL-91, change concepts for forks and feedback, not "Conflicts and mends" of SAL-CN-9.
  - Same file: the other open steps that list `tests/Salon.Engine.Tests/**` add tests of their own, and none concerns a submodule.
- [x] [[n]] {after j; by SAL-TK-1026; small} **Tests for the other three fills.** The tests in `SubmoduleTests` run on real git and catch the removal of each fill that no test holds today: the fill of the worktree in which `Driver.cs` runs a plan's checks, the fill of the worktree in which `Driver.RunOnBaseAsync` runs a failed check at the base, and the fill in `PlanBranches.RunChecksAsync`. In each, a check reads a file of a submodule. The step changes no code outside the tests.
  - Files: `tests/Salon.Engine.Tests/SubmoduleTests.cs`
  - Same file: the other open steps that list `tests/Salon.Engine.Tests/**` add tests of their own, and none concerns a submodule.
- [x] [[p]] {after g; by SAL-TK-1021; small} **A failed pointer move changes nothing.** Where `GitRepository.MoveSubmodule` has replaced the files in the submodule's folder and git then fails to stage the pointer, the folder gets back the files it held before the call, and the move throws with what git said. A commit name that git cannot read as a name, such as one that begins with `^`, is refused with the same words as a name that is no commit there. The tests in `GitSourceControlTests` catch: new files left under the old pointer where the working copy's index is locked; a name that begins with `^` answered with git's raw error.
  - Files: `src/Salon.SourceControl.Git/GitSourceControl.cs`, `tests/Salon.Core.Tests/SourceControl/**`
- [x] [[q]] {after n; by SAL-TK-1029; small} **A move to the same commit says so.** Where `move_submodule` is given the commit that the pointer already names, the answer and the log say that the pointer of that submodule is already at that commit and that nothing was moved, and that `git -C <path> fetch` in the main checkout is what brings a newer commit of the library. Today the answer is "Moved the pointer of 'Modules/X' forward, from A to A.", which an author that was given a stale `origin/main` may read as success. The call is not a refusal. A test in `SubmoduleTests` catches such a call answered as a move.
  - Files: `src/Salon.Engine/StepTools.cs`, `tests/Salon.Engine.Tests/SubmoduleTests.cs`
  - Same file: the other open steps that list `tests/Salon.Engine.Tests/**` add tests of their own, and none concerns a submodule.
- [x] [[r]] {after q; by SAL-TK-1033; small} **Pointer conflict names the direction.** Where the repository's branch conflicts with the plan's branch in a submodule's pointer, what the owner is told, the plan's escalation and the refusal of `salon task <workflow> --mend` say to merge the repository's branch into the plan's branch, both by name, in one merge commit, and not the plan's branch into the repository's, which would land the plan's work without its gate. Today they say "merge the branches here by hand". The escalation of a task's own conflict already names the direction and keeps its words. The tests in `OwnerMendTests` and `SubmoduleTests` catch a message of a plan's conflict that lacks the direction.
  - Files: `src/Salon.Core/PlanRun.cs`, `src/Salon.Core/Owner.cs`, `src/Salon.Engine/PlanTasks.cs`, `tests/Salon.Engine.Tests/OwnerMendTests.cs`, `tests/Salon.Engine.Tests/SubmoduleTests.cs`
  - Same file: the other open steps that list `tests/Salon.Engine.Tests/**` add tests of their own, and none concerns a submodule.
- [x] [[k]] {after p, r; gate} **Pointer moves land.** A task moves a submodule's pointer to a pushed commit of the library. Checks build against that commit, the pointer lands with the task's other changes as one change, and the main checkout's submodule follows.
  - Read: account of SAL-PL-92f
  - Read: account of SAL-PL-92h
  - Read: account of SAL-PL-92j
- [ ] [[m]] {after k; human} **Try a pointer move on project-nova.** Install the build that holds `SAL-PL-92k`. Land a small change in the library's own repository, push the library, and run `git fetch` in project-nova's submodule. Run a task in project-nova, with the submodule's path in its write scope, that moves the pointer to the library's new commit. After the landing, `git status` in the main checkout shows nothing of the submodule, and `git submodule status` shows the new commit.
