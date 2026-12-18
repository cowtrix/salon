# Pause, resume and abort for a repository, Specialist, plan or task

Display title: Pause and abort

A person can pause or abort any branch of salon's work, from the page and the command line, and
resume it later. The person, 2026-12-19: "Really, we want a way to gracefully pause and forcefully
abort any tree branch of work (repo, plan, task, etc)." To stop Nova's docs work that day, each
task's driver had to be killed by hand.

Territory: src/**, tests/**, docs/salon/concepts/**, docs/salon/manual/**, docs/salon/styles/layout.md

## What is there already

- `Driver` (`src/Salon.Engine/Driver.cs`): `DriveAsync` asks `Planner.Next` what comes next, and
  before an agent step appends `BudgetExceeded` where a limit or a budget is used up. The driver
  then lets the task go. `GiveUpAsync` (decline) first calls `StopDriver`, which kills the process
  driving a running task and every process that process started. `ResumeAsync` drives a stalled
  task, or one stopped at a budget of the repository's or plan's, or at the provider's limit.
- `PlanRunner` (`src/Salon.Host/PlanRunner.cs`) resumes tasks after the provider's limit resets,
  resumes stalled tasks at its first look at a repository, starts ready steps, runs the checks a
  plan's branch is owed (`PlanScheduler.CheckAsync`, in the server's own process), does what plan
  owners and the Desk asked, and gives owners and Specialists their turns.
- Desk, owner and Specialist turns run in processes of their own (`salon desk turn` and its
  peers, `src/Salon.Cli/Program.cs`). The Desk's and the owner's turns are already held back by
  a `refusal` from the spending limit.
- A Specialist's Pause (`SpecialistControls` in `src/Salon.Engine/SpecialistActivations.cs`)
  records `Paused` in the machine's activations. `SpendingLimit.StandingRefusal` then gives no
  turn and no dispatch. Running tasks go on (`docs/salon/manual/server.md`, "Pause, resume,
  rescan and archive").
- `PlanDeclines` (`src/Salon.Engine/PlanDeclines.cs`) ends an approved plan and its tasks for good.
- `salon resume <task-id>` exists. No pause or abort exists for a task, a plan or a repository.
- The page's acts for each state are in `src/Salon.UI/Acts.cs`, drawn by
  `Components/Toolbar.razor`. A Desk and a repository have a toolbar that offers Message.

## Decided

- The person, 2026-12-19: "a way to gracefully pause and forcefully abort any tree branch of work
  (repo, plan, task, etc)", on any node, from the page and the command line.
- The request, 2026-12-19: a pause starts nothing new under the node and stops at the next safe
  point, "before its next agent step or check, as a budget stop does today", keeping all work.
  Resume brings everything back as it was. A paused plan starts no ready step. A paused
  repository gives no Desk turn and no Specialist turn, and starts no task.
- The request, 2026-12-19: an abort stops what is under the node now, agents and checks killed,
  without waiting for a safe point.
- **Choice 92 of SAL-TK-580: What abort leaves behind.** cowtrix, 2026-12-19, took "Forced stop,
  then Resume or Decline": agents and checks are killed now and the node stands paused. Resume
  goes on from the last finished step; a step cut off runs again and loses what it had not yet
  committed. Decline stays a separate move that ends the work.
- **Choice 93 of SAL-TK-580: Waits under a paused node.** cowtrix, 2026-12-19, took "Answer it,
  runs later": the wait stays open and can be answered as today. Approving a gate still merges or
  lands. A retry, send back or answer is recorded, but the agent or check it would start waits
  until Resume.
- **Choice 94 of SAL-TK-580: Resuming one child.** cowtrix, 2026-12-19, took "No, resume the
  parent": Resume on the child is refused and names the paused parent. A child paused by itself
  stays paused when its parent is resumed.
- **Choice 95 of SAL-TK-580: The Specialist's Pause.** cowtrix, 2026-12-19, took "One case of the
  new pause": pausing a Specialist also stops the tasks it delegated, at their next safe point.
  Specialists already paused are treated the same way. "Running tasks go on" is removed.
- **Choice 96 of SAL-TK-580: Command names.** cowtrix, 2026-12-19, took "salon pause, resume,
  abort": `salon pause|resume|abort <target>`, where the target is a task id or address, a plan
  address, a Specialist's name, or the word `repository` for the one you are in.
  `salon resume <task-id>` keeps working and also lifts a task's pause.

## The author's choices

- A repository, a Specialist, a plan and a task are each paused and aborted on their own. A
  task's step, its agents and its checks are stopped with the task, because the driver stops a
  task between steps.
- A task is under its repository, under its plan where it has one, and under the Specialist that
  delegated it where one did. A pause of any of the three holds the task.
- The pauses of a repository, plan and task are kept in one file in salon's data folder, beside
  the Specialists' activations. A Specialist's pause stays the `Paused` of its activation, so a
  Specialist paused today needs no migration. A file on disk survives a restart of the server
  and of the machine.
- The safe point is before each step of a workflow, an agent step or a check step, and before the
  checks of a plan's branch or landing. A step under way, with the checks within the step, runs
  to its end.
- A pause holds the turns of the agents under the node as a used-up limit does: a message to a
  held agent is kept and answered after Resume, no turn is recorded as refused, and nothing is
  passed up because a turn was not given. A paused Specialist's matters still pass up, as today.
- Starting new work under a paused node is refused and names the node: `salon task`, a proposal's
  approval and a Specialist's dispatch. A proposal stays open. Approving a plan is allowed,
  because approval starts no task.
- Decline stays allowed on a paused task or plan.
- No agent gets a tool that pauses, resumes or aborts.
- A node held by a pause shows "Paused". A node whose work still runs towards its safe point
  shows "Pausing". A node held only by a parent says in a tip which parent holds it.
- One gate at the end: a pause without its commands and its page is nothing a person can use.

## Open

Nothing.

## Steps

- [ ] [[a]] **Pause record and concept.** `Salon.Core` defines which pauses hold a task, a plan, a Specialist or a repository: the node's own pause and each parent's, as "The author's choices" sets out. A Specialist's pause is read from the `Paused` of its activation. `Salon.Engine` keeps the pauses of repositories, plans and tasks in one file in salon's data folder, written under a lock as the activations are, and gives that file to drivers, commands and the server as a required thing. A file that cannot be understood stops new work with a reason, and is never read as "nothing is paused". A new concept, `docs/salon/concepts/SAL-CN-<n>-pause.md` with an address from salon, says what pause, resume and abort mean, which nodes take them and that a child is not resumed alone. Tests show that a pause survives a new process reading the file, and that resuming a parent leaves a child's own pause.
- [ ] [[b]] {after a; large} **Task driver stops at a pause.** `Driver` asks step SAL-PL-52a's rule before each agent step and check step, while a task waits to start or for the machine or the provider, and before the checks a driver runs on a plan's branch. A held task records that it is paused, shows the state Paused, keeps its branch and worktree, and its driver lets go. A paused task does not count as running (SAL-CN-5). `ResumeAsync` drives a paused task on once nothing holds it, and `salon resume <task-id>` lifts the task's own pause first; where a parent holds the task, the resume is refused and names the parent. Approving a gate still merges; a retry, send back, answer or added budget is recorded and the next step waits. A paused task can be declined, and archiving one asks to decline first. `salon task` and a Specialist's dispatch are refused under a paused node. A Specialist's pause now holds its delegated tasks, so no text of salon says any longer that running tasks go on: the step changes `docs/salon/manual/server.md`, `src/Salon.Engine/SpecialistPictures.cs`, `src/Salon.Host/SpecialistCommands.cs`, `src/Salon.Mock/MockWorld.Specialists.cs` and `src/Salon.Mock/Scenes.cs`. Changes `src/Salon.Core`, `src/Salon.Engine`, the `resume` path of `src/Salon.Cli`, and their tests; updates `docs/salon/manual/commands.md` for what `salon resume` now does and `salon task` now refuses, `SAL-CN-2` and `SAL-CN-3`.
- [ ] [[c]] {after b; large} **Server and agent turns hold at a pause.** Under a paused node `PlanRunner` starts no ready step, resumes no stalled task and no task whose provider limit has reset, does nothing an owner or the Desk asked for, runs no checks of a plan's branch or landing, and gives no owner or Specialist turn. A paused repository also gives no Desk turn, from the server or from `salon desk turn` and `say`; `salon plan owner` and `salon specialist turn` and `say` are held the same way. What waited is done after Resume, each thing once: a held turn is told what it would have been told, a ready step starts, and nothing is recorded as refused or failed. A step's owner brief is not given up because of a pause. A landing the user approved still merges. Tests on the simulated repository show each of these held and then done, and that a new server over the same files still holds them. Updates `docs/salon/manual/server.md`, `SAL-CN-7` and `SAL-CN-12`.
- [ ] [[d]] {after c} **Pause and resume commands.** `salon pause <target>` and `salon resume <target>` take the targets of Choice 96. A target that names no node, a finished task, a plan not approved, finished or declined, and a name that fits two nodes are refused. `pause` records the pause, records as paused each task under the node that no process drives though it should be running, and says what will still run to its safe point. `resume` is refused under a paused parent, lifts the node's own pause, and starts a process of its own for each task under the node that is paused or stalled and that no other pause holds; a task the server leaves stalled for the person stays so. The existing budget, limit and running stops apply to each resumed task. The pause and resume of a Specialist from `salon` and from the page's `SpecialistCommands` go through the same code, so a resumed Specialist's tasks go on. Changes `src/Salon.Cli`, `src/Salon.Engine`, `src/Salon.Host/SpecialistCommands.cs` and tests; updates `docs/salon/manual/commands.md`.
- [ ] [[e]] {after d; large} **Abort kills what runs under a node.** `salon abort <target>` first records the pause, so nothing new starts, then ends the process driving each task under the node and each process giving a turn to an agent under the node, with everything those processes started. Checks of a plan's branch or landing that the server or a command is running in its own process are cancelled when the plan or repository is aborted. Each cut task records that it was stopped by an abort, so it shows Paused and not stalled, records no `driverDied` and counts nothing against a loop's limit. After Resume the cut step runs again from where the step began, and a cut turn is given again with what it was told. A node with nothing running is simply paused. A process that could not be ended is named, and aborting again tries again. Ending a process is a required thing with a fake, so the tests run on the first tier; decline's `StopDriver` uses the same thing. A test on the simulated repository holds the whole together: a repository with a plan, a Specialist and tasks is paused, a new server over the same files starts nothing, Resume finishes the work, and an abort of the plan alone leaves the other work running. Updates `SAL-CN-3`, the pause concept of step SAL-PL-52a and `docs/salon/manual/commands.md`.
- [ ] [[f]] {after b} **Paused state on the page.** The plane, the list and the column show "Paused" on a paused repository, Specialist, plan or task and on everything a pause holds, and "Pausing" while work under the pause still runs to its safe point. A node held only by a parent names that parent in a tip, and a node with its own pause says so. A paused task is shown neither as stalled, as out of budget nor as waiting to start. A task at a gate or escalated under a pause still shows what waits on the person. The Desk's text about tasks and plans calls a held one paused. The state is told by colour and icon, as `docs/salon/styles/layout.md` says for state, and no sentence is added to a view. A scene of `src/Salon.Mock` shows a paused plan and its held tasks. Changes `src/Salon.Core`'s views, `src/Salon.UI`, the feeds of `src/Salon.Host`, `src/Salon.Engine/SpecialistPictures.cs`, `src/Salon.Mock` and tests; updates `docs/salon/manual/page.md`. The step leaves `src/Salon.Host/PlanRunner.cs`, `src/Salon.Host/SpecialistCommands.cs` and `src/Salon.Cli` as they are, because steps SAL-PL-52c, SAL-PL-52d and SAL-PL-52e change those files at the same time.
- [ ] [[g]] {after e, f} **Pause and Abort on the toolbar.** The toolbar of a task, a plan and a repository offers Pause, Resume and Abort, each acting on the task, plan or repository whose toolbar it is, and a Specialist's moves offer Abort beside their Pause and Resume. Each act does what step SAL-PL-52d's and step SAL-PL-52e's commands do. Resume is the main act of a node with its own pause; on a node held by a parent, Resume is withheld with a tip naming the parent. Abort asks again before it acts, as Decline does. Decline stays last and apart. The layout rule "A Desk and a repository have one that offers Message" in `docs/salon/styles/layout.md` is changed to say that a repository's toolbar offers Pause, Resume and Abort too. Changes `src/Salon.UI/Acts.cs`, `Components/Toolbar.razor`, the Specialist's column, `src/Salon.Host` and tests; updates `docs/salon/manual/page.md`.
- [ ] [[h]] {after g; gate} **Pause, resume and abort land.** The gate lands `salon pause`, `resume` and `abort`, the same moves on the page, the paused state, and the Specialist's Pause as one case of the new pause.
  - Read: account of SAL-PL-52b
  - Read: account of SAL-PL-52e
  - Read: account of SAL-PL-52g
