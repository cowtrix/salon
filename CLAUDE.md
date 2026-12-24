# Salon

Salon is an agent orchestrator. Given a task, it designs a workflow that fits it (one cheap
agent, or plan / implement / test / review, or anything between), validates that workflow
against fixed invariants, and runs it deterministically. A model designs the workflow; code
validates and runs it.

.NET, with a Blazor UI served by a local `salon` server. The first iteration runs on Claude
Code only, reached through a provider adapter.

This file is a map. `docs/salon/README.md` maps the documents; read the one a piece of work
touches before starting it.

## Where things are

```
docs/salon/README.md     the map of salon's documents
docs/salon/concepts/     salon's terms, SAL-CN-<n>-<term>.md: task, plan, gate, escalation and the rest
docs/salon/manual/       what is not a term: commands, workflows, the server, the page, installing
docs/salon/design.md     a short map of what salon is for and intends. Read before designing anything.
docs/salon/styles/       how the page and salon's words should look and read
docs/salon/plans/        active plans, <feature>_plan.md; plans/done/ the finished
docs/salon/tasks/        one folder per task; only summary.md and outcome.md are committed
docs/salon/plan-runs/    one folder per approved plan: its log, which git ignores, and its summary.md, which git does not
<data>/desks/<repository key>/notes.json    the Desk's own notes, and notes.log.jsonl, their change log; on the machine, never in the repository
<data>/plans/<repository key>/<address>/    a plan's owner: note.md, the note left for it, and its conversation; on the machine, never in the repository
reports/, research_notes/  prior-art research behind the design
```

## Working on the code

@AGENTS.md

`AGENTS.md` is this repository's own: the layout, build and test commands, test tiers,
invariants and conventions of salon's code. Tasks salon runs on this repository are given
it, which `docs/salon/salon.json` names in `contextFiles`; they read no `CLAUDE.md`. What
follows here is for working on salon by hand.

## How salon behaves

Salon's terms are concepts, one a file in `docs/salon/concepts/`, cited by address
(`SAL-CN-10` for a gate). What is not a term is in `docs/salon/manual/`: `commands.md`,
`workflows.md`, `server.md`, `page.md`, `installing.md`. `docs/salon/README.md` lists both.
`design.md` maps what salon intends. A change to what salon does changes its concept or the manual in the
same commit.

## Build and test

```
dotnet test                  all of it; the slow tier publishes a build, about a minute each
dotnet run --project src/Salon.Cli -- validate direct
dotnet run --project src/Salon.Cli -- serve    a server from the source tree; needs SALON_HOME naming a data folder of its own
dotnet run --project src/Salon.Cli -- serve --mock <scene>    a made-up world on the page, port 5141; scenes in manual/page.md
```

A running `salon serve` from the source tree holds the build output open: stop it before building.

- **Install with `salon install`, not `dotnet run`**, and **run the process tier before
  installing**: no check of a task runs it, and where `salon.json` marks its check advisory, a
  plan's landing shows its result but a failure there does not hold the gate. Run it while the
  machine is quiet: `dotnet test -m:1 --filter "Tier=process"`. Uncommitted changes are never
  installed.
- **Salon's own tasks use the installed build.** A task on this repository is started with
  `salon`, not with `dotnet run`, so that it does not execute the code it is changing.
- **One server per machine.** The machine's server is always an installed build.

`nuget.config` pins the package source to nuget.org; machine-level sources are ignored here.

## Process

Salon is built with the process it implements. For the tasks it runs,
salon does that process itself: it plans, runs the checks and reviews its workflows name,
commits and merges, and keeps a plan's progress. A task is merged when the person approves it.
A plan's task is merged into the plan's branch once it passes, and the person decides at the
plan's gates what reaches the repository's branch.

Work done outside salon follows the process by hand:

- **Plan first.** Open a plan in `docs/salon/plans/` before anything multi-file, multi-concept
  or multi-session. Steps are checkboxes that map to verifiable code state. Keep the plan
  current as work lands.
- **Independent verification.** A step is ticked only after a fresh-context, read-only agent on
  a different model from the author has checked it against the code and given evidence. Unsure
  means not done.
- **Run the checks.** Build and test results come from running the commands. Never report a
  result that was not observed.
- **Write a task summary** for each unit of work at `docs/salon/tasks/<yyyymmdd-hhmm>-<slug>/summary.md`,
  including a Friction section on where the process helped or got in the way. Frictions are
  recorded there and nowhere else, not in `design.md`; a fix is tracked by a plan step or a task.
- **The person commits and merges.** An agent does not commit unless asked.
- **Commit messages** follow "Commits" in `AGENTS.md`: `[<address> <kind>] what changed`,
  short and plain, with no agent credit or co-author lines.
- When every required step of a plan is verified, run `salon plan finish <address>`; a plan
  with no address is moved to `plans/done/` by hand.
