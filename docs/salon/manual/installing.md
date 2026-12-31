# Installing

```
salon install [<commit>] [--from <path>]    builds a commit (HEAD unless told) and makes it the version in use
salon version                               the commit an installed build was made from; "dev" for the source tree
dotnet run --project src/Salon.Cli -- install    the first install on a machine, when there is no `salon` yet
```

- **Install with `salon install`, not `dotnet run`.** The installed build takes the commit from git
  and builds it in a folder of its own under the data folder, so nothing is built in the working
  tree and none of its build output is held. `dotnet run` builds the working tree first, and is only for the first install.
- It runs in any folder. Salon's repository is the one `--from` names, else the current folder's,
  else the one the last install was made from, which `salon/source` in the data folder records.

- An install goes to `salon/versions/<first 12 of the commit hash>/` under the local application
  data folder, and `salon/current` names the version in use. `SALON_HOME` names another folder;
  tests set it so the real one is never touched.
- `salon` on the path is a launcher in `salon/bin` that starts the version in use. It is put
  there by the first install and not replaced after; delete `bin` and install again to replace it.
- Uncommitted changes are never installed.
- A commit's submodules are built with it, at the commits it records, from those of the main
  checkout. Nothing is fetched. A submodule not initialised there is named in the output, and the
  build is made without its files. Where a submodule lacks its recorded commit, the install stops
  and says which `git fetch` to run. A submodule opted in with `sharedSubmodules` is built from
  the listed library's folder instead, also where the main checkout never initialised it: see
  "Git submodules" in [workflows.md](workflows.md).
- **An install does not change a server that runs.** It keeps the build it started with until it
  is started again, and [its page says so](server.md).
- **Run the slow tests before installing**, while the machine is quiet:
  `dotnet test -m:1 --filter "Tier=process"`. No check of a task runs them. Where this
  repository's `salon.json` marks these slow tests advisory, a plan's landing shows their
  result, but a failure there does not hold the gate. So a merge may have broken a test that
  starts git, salon or a server.
- **Salon's own tasks use the installed build.** A task on this repository is started with
  `salon`, not with `dotnet run`, so that it does not execute the code it is changing.
- A task is continued by the build in use. `resume`, `decide`, `retry`, `update`, `decline`,
  `budget` and `answer` run on it, whichever build started the task. `task.json` keeps the
  build that started the task, and each attempt's `stepStarted` records the build that ran it.
  Where the build in use cannot read a task's files, it refuses, names the file and the build
  that wrote it, and writes nothing.
- A build reads past a task-log line of a type it does not know only where the line says
  `"passable":true`. The event type sets the mark; it is written only where true. Every other
  unknown type ends the read with a problem that names the type and says a newer build wrote it.
  A damaged line is still a fault.
- A new event's author marks it only where a build that never saw it would show the same task
  and act in the same way: no budget, limit, gate, wait, resume, check, landing or decision reads
  it, no fold of `TaskState` or `TaskView` changes because of it, and no `Delivery` turns on it.
  Where the author is unsure, it is not marked.
- Only `sessionCompressed` is marked: it is only shown, and follows a request that reached the
  model. `modelsReported` and `providerVersionReported` are not: `providerVersionReported`
  is written at the session's `init`, `modelsReported` with its closing events, even where it failed.
  A start that failed with only them would show `Delivery` as unknown instead of shown.
  `usageReported` is not, as budgets read it, nor are `turnModelsReported`, `turnUsage` and
  `turnCompressed`, as the Desk's conversation folds them.
- A build from before this change stops at the first unknown event, marked or not. Going back to
  such a build after a newer one wrote a marked event is still not safe.

Salon starts Claude Code without `ANTHROPIC_API_KEY` and `ANTHROPIC_AUTH_TOKEN`, so that an
agent is charged to the sign-in Claude Code has and not to an API account; a headless run
uses a key whenever one is in its environment. `SALON_CLAUDE_USE_API_KEY=1` keeps them.

For Codex, install the Codex CLI and sign in with `codex login`. Check with
`codex login status`. Salon invokes `codex exec` and removes `OPENAI_API_KEY`,
`CODEX_API_KEY` and `OPENAI_BASE_URL` from its environment. It uses the CLI's
existing sign-in. The adapter was tried with `0.178.0-alpha.5` on Windows.
It needs JSON events, structured output, ephemeral runs and HTTP MCP tools.

Each adapter declares how to install its harness or sign in to it, and salon says so, after the
error, where the harness cannot be started. For Claude Code it says "Install Claude Code and sign
in by running 'claude' once, or give --claude-path <executable>."; for Codex, "Install Codex and
sign in by running 'codex login', or give --codex-path <executable>."
The adapter declares its own path option too (`--claude-path`, `--codex-path`); see
[commands](commands.md#tasks).
