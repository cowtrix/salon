# Working on salon's code

Salon is an agent orchestrator in .NET, with a Blazor page served by a local `salon`
server. It reaches a model only through a provider adapter.

## Where things are

```
src/Salon.Core/          the model of tasks, workflows, plans and the page's state; no I/O
src/Salon.Core/Texts/    what salon tells its agents, as Markdown templates
src/Salon.Engine/        the driver, git, checks, plans' scheduling; built-in workflows in Templates/
src/Salon.Eval/          evals of salon's agents: cases (in Cases/), results and the baseline
src/Salon.Host/          the server: reads repositories' folders, makes the page's moves
src/Salon.UI/            the page: World/ (interaction), Plane/ (the plane skin), Components/
src/Salon.Cli/           the `salon` command
src/Salon.Launcher/      the `salon` on the path, which starts the installed version in use
src/Salon.Providers.*    the provider abstraction and adapters: ClaudeCode, Codex, and Fake for tests
src/Salon.SourceControl.*    the source control abstraction: Git, and Simulated for tests
src/Salon.Tools.Mcp/     the tools salon offers its agents
src/Salon.Mock/          made-up worlds for the page
tests/Salon.*.Tests/     the tests; StubClaude and StubSalon stand in for those programs
tests/Salon.Eval.Tests/  the tests of the evals' cases, results and baseline; they spend nothing
docs/salon/README.md     the map of salon's documents: read the ones your work touches
docs/salon/concepts/     salon's terms, SAL-CN-<n>-<term>.md: what each means and how salon treats it
docs/salon/manual/       the rest of how salon behaves: commands, workflows, the server, the page
docs/salon/design.md     a short map of what salon is for and intends
docs/salon/plans/        plans; a step's task may be one of these
```

A friction goes in the Friction section of the summary of the work it arose in, and for work
done by hand in `docs/salon/tasks/<yyyymmdd-hhmm>-<slug>/summary.md`. Its fix is tracked by a
plan step or a task, not in `design.md`.

Before changing what salon does, read the concept or the part of the manual that says it.
Cite a concept by its address. Where your step may write it, change it with the code; where
it may not, say in your last message what it should now say.

## Texts and prompts

Salon's texts are the Markdown templates of `src/Salon.Core/Texts/`. Some shorter passages
are still written in code. `src/Salon.Core/PromptBuilder.cs` builds a step's prompt: its
place in the workflow and its role, the context files, the task and notes on it, where it may
write or what it reviews, its time and tools, and the results it takes as input.

A repository's files reach a step's prompt only by `contextFiles` in `salon.json`. It is empty
unless a repository sets it. This repository sets it to `AGENTS.md`.

## Build and test

```
dotnet build                 warnings are errors
dotnet test --filter "Tier!=process&Tier!=slow&Tier!=live&Tier!=flaky"    the first tier: starts no process, about 15 seconds
dotnet test -m:1 --filter "Tier=process"    the tests that start git, salon or a server: 8 to 20 minutes
```

A test is in the first tier unless it carries `[Trait("Tier", …)]`: `process` when it starts
a process or waits seconds on a real clock, `slow` when it publishes a build, `live` when it
spends money, `flaky` when it failed only because the machine was busy and waits to be fixed.
`TestTierTests` fails for an unmarked test that reaches a process;
`docs/salon/plans/test_tiers_plan.md` has the rest. Run the tests of what you changed; the
process tier only where you changed what starts git, salon or a server. No check of a task runs
the process tier. Where `salon.json` marks its check advisory, a plan's landing shows its result,
and a failure there does not hold the gate; the tier is still run by hand before an install. A
process test that fails only because the machine is busy is marked `flaky`, not fixed on the way
to a gate.

The `process` tier needs Edge or Chrome on the machine. The page's scripts
(`src/Salon.UI/wwwroot/*.js`) are tested by running them in that browser, headless:
`tests/Salon.Engine.Tests/Scripts/`. A test there fails where the page throws or writes an
error to its console, and where no browser is found.

The build treats analyzer warnings as errors. Fix the warning; do not suppress it.

## What to test

Test what a user could meet broken: the person at the page or the command line, an agent given
salon's texts and tools, another build reading the same files. A test's expected value comes from
what was asked for, never from reading the code.

Write no test that restates the code: a constant, a default, the names in a list, the words of a
text or label, a record's shape, the markup's nesting or classes, that something removed is gone.
Where something outside the code depends on the exact value (a parser, a file another build reads,
a tool an agent calls, a script's selector), test it through what depends on it, or say in the test
what does.

One test for each behaviour and one row for each branch. A fact is asserted in one place. A test of
a fake or a made-up scene is no test, unless the same test runs against the real thing. Assume git
works. A test starts git, salon or a server only where that is what it tests, and one above the git
adapter that starts git says why; the rest use the simulated repository. A test fails only where
the code is wrong, on a busy machine too.

A process test is added only where what the step changed starts git, salon or a server, and
it says why the simulated repository will not do. A reviewer asks for that reason. A test of
behaviour behind such a door tests it from the first tier.

Real git is for the contract suite, the git adapter's tests, the comparison of the simulation with
git, a few runs from end to end, a started `salon`, installing, and what only git does: its
settings, links, pruned commits, merging by lines, branch names that clash by prefix, and the
catalogue under git's reset and clean. The real `salon` is started only for the page's scripts and
the looker's made-up page, what one process holds or does while another runs, the server as it is
started, one whole run from server to landed task, and installing. Every other test runs the
command inside the test or starts the stand-in. `tests/Salon.Core.Tests/RealUseTests.cs` lists the
classes that may use each and fails when a list is out of date. Add a class only where the above
allows it, and take one off when it stops.

A change that removes behaviour removes its tests. Fewer tests is no fault in a review.

## Drawing on the page

A planner, an author and a reviewer read the guides of `docs/salon/styles/` before work on
the page: `layout.md` says where each thing appears, `visual.md` how it looks, `widgets.md`
how tables, forms and inspectors work, and part 1 of `language.md` how it is worded.
A reviewer also reads `audit.md`. Their rules are in force: a
change that breaks one is a finding that names the rule, also where older code breaks it too.

## Looking at the page

`look` serves the page with `serve --mock`, from the build in your worktree: call `build`
first. Its view is a scene of `src/Salon.Mock/Scenes.cs`, such as `plans`, `quiet-task`,
`questions` or `failing-checks`. Most scenes have one repository, `demo`. A path selects a
node with `?at=`, escaped: `/plane?at=demo%2F%40plan%2FDEM-PL-2` selects a plan, and `/list`
takes the same. A node is named `demo/<task id>` for a task, `demo/<task id>/<step>` for its
step, `demo/@plan/<address>` for a plan, `demo/@plan/<address>/<letter>` for a plan's step and
`demo/@desk` for the Desk. `/list` shows what a scene holds; `docs/salon/manual/page.md`
lists the scenes and how the page is built.

`look` takes `steps`, done on each path in order, at most 20: `click`, `hover`, `type` with
`text`, `press` with `key`, `wheel` and `drag` with `by` as `[x, y]`, `wait` with `ms`, and
`picture`. A step names its target by its spoken `name`, with `role` if wanted, or by a `css`
selector, never by position: `{"do": "click", "name": "Notes", "role": "button"}`.

A change to the conversation view, its scripts or its rows is looked at on the scene
`long-conversation` as well as on `actions`, by the author before the work is done and by the
reviewer. A load alone does not show whether a long conversation is slow, as the conversation
is not open yet. Open it in
the chat panel: view `long-conversation`, path
`/plane?at=demo%2F%40desk`, width 1280, steps `{"do": "click", "name": "Message", "role": "button"}`,
`{"do": "wait", "ms": 3000}`, `{"do": "picture"}`. The page must answer in seconds there: a `look`
that says a load or a step took long, or that the page did not answer, is a fault to report.
`look` names a time only over 10 seconds, and may miss a freeze that ends during the `wait`: an
answer with no such note does not show that the page was quick.

## Commits

A commit message opens with a prefix in brackets, the address the commit serves and its
kind, then a line of what changed, in plain words: `[SAL-PL-11 plan] Steps that change the
same files come after one another`, `[SAL-TK-136 write-up] The reviewer had to find out how
to use look`. A commit that serves no address gives its kind alone: `[docs] …`. Beneath it,
where that line is not enough, say what changed and why in under 100 words. No agent credit
or co-author lines. Salon commits its agents' work itself, and its source control adapter
writes `salon: ` before the prefix of each commit salon makes, as
`salon: [SAL-TK-136 SAL-PL-9e implement·1] Add budget beside what is used`.

## Invariants

Each says the test that holds it. One held by no test is held by these words alone.

- `Salon.Core` does no I/O: no files, processes, network or clock reads. Reading a resource
  built into the assembly is not I/O. `ArchitectureTests` in `tests/Salon.Core.Tests/`,
  with `ForbiddenApiScanner`.
- No project of `src` but a provider's own adapter names that provider, apart from the
  registrations and project references of `Salon.Cli`. The fake provider, which tests and the
  made-up page use, may be named outside its adapter, but never in `Salon.Core` or
  `Salon.Engine`. Those two reach a provider only through `Salon.Providers.Abstractions`.
  `ConversationArchitectureTests`.
- `Salon.Core` and `Salon.Engine` reference nothing specific to any source control. The engine
  reaches it only through `Salon.SourceControl.Abstractions`; the programs, not the engine,
  reference `Salon.SourceControl.Git`. `DriverSourceControlSourceTests` in
  `tests/Salon.Engine.Tests/`; for Core, `ConversationArchitectureTests`.
- `Salon.Core` and `Salon.Engine` start no process but through the command runner, except the
  page's server (`PageLooker.cs`) and the browser (`BrowserProcess.cs`). `ProcessSourceTests`;
  for Core, `ArchitectureTests`.
- What a class needs is required. No constructor or method in `src` falls back where the
  caller leaves out a clock, a command runner, a provider, source control, a queue, a data
  folder or a spending limit; a caller that wants no queue or no data folder writes null.
  Only the registrations make one of these or read `TimeProvider`'s `System` or
  `DateTimeOffset`'s `Now` or `UtcNow`. `RegisteredThingsSourceTests` in
  `tests/Salon.Engine.Tests/` finds the making and those three reads, and names each file it
  excepts and why. `RegisteredConstructionTests` there holds, in `.cs` files, the making of a
  command runner, a provider, source control, a queue, a data folder and a spending limit,
  however the type is written; the reads, `SalonHome.Root` and `.razor` files are the first
  test's alone. That no parameter has a fallback is held by these words alone.
- No class or component takes `IServiceProvider`: it takes what it needs by name. Only
  `HostApp`'s registrations do. `RegisteredThingsSourceTests`.
- `Salon.Host` writes no file, starts no process and appends to no task's log: it reads
  and acts through `Salon.Engine`. `HostSourceTests` scans its source for `File.`,
  `FileInfo`, `Process`, `Driver` and the like.
- Nothing outside `src/Salon.UI/Plane/` knows where anything is drawn. `SkinSeamTests`.
- A changed template of `src/Salon.Core/Texts/` passes the rules of
  `docs/salon/styles/language.md`. `tests/Salon.Core.Tests/TextRulesTests.cs` holds the rules
  a program can check, for every template.
- Agents never write `docs/salon/salon.json`, `docs/salon/catalogue.json`,
  `docs/salon/workflows/**`, `docs/salon/roles/**`, `docs/salon/tasks/**`,
  `docs/salon/plan-runs/**` or `docs/salon/follow-ups/**`; salon refuses such a change
  (`Policy.BuiltInProtectedPaths` in `src/Salon.Core/SalonConfig.cs`). Only the driver writes
  under `tasks/`, only salon's commands and server under `plan-runs/`, and only salon's
  allocator writes `catalogue.json`. Under `follow-ups/`, a mark is the person's. The exceptions are a task's `record.json`, which any reader of salon may
  write under the task's lock, and its `looks/`, which salon's sweep removes under that lock
  once the pictures are no longer needed (`LookSweepTests`).
- `Directory.Build.rsp` and `Directory.Build.props` turn off reused build nodes and the
  shared compiler, so a build or test run leaves no idle process holding memory. Keep them
  off. Held by no test.
- Add no package or project reference without saying why in your last message.
  Held by no test.

## Conventions

- Write as the code around you writes: its names, its layout, its density.
- Comments state what the code cannot: a non-obvious invariant, constraint or consequence.
  No narration of how a decision was reached, no explanation of the language, no bare
  reference to a plan's section. Where a neighbour carries no comment, a peer usually
  should not.
- Text salon shows or tells, and documentation: plain short sentences, British spelling. A
  person's words are quoted with the date.
- On the page, words cost the reader. A label is a short, usual noun phrase or verb:
  "Notes", "Add budget". No sentence stands on a view to explain it; what needs saying goes
  in a tip of a few words or behind a disclosure.
- A test's name says what holds, as a sentence: `A_step_is_told_it_works_in_a_worktree_only_where_it_does`.
