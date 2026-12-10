# Look: a step can see a page

A tool by which a step's agent sees a page of the project it works on, as an image.

## Why

The human, 2026-12-01: "agents do not currently have the ability to, say, drive a browser
to the page to capture a screenshot. This is a per-project sort of tool (i.e. only relevant
to projects building web interfaces) and is an example of a gap between claude code and
salon."

Salon's reviewers passed two plans of page work without seeing a page. In the work on the
plane's scenes and passages, by hand, a picture twice showed what no test did. The human
chose this as the next work on 2026-12-01.

## What the code shows

- A step's tools are `StepTools.Names`, from `Rights.ToolsOf`. `build`, `test` and `report`
  are offered where the repository has a command for them (`ToolCommands.Available`) and
  the step's work is not documentation alone (`ToolCommands.OfferedTo`).
- `tools` in `salon.json` says how `build` and `test` are carried out, and what each claims
  of the machine. Agents cannot write `salon.json`.
- `StepTools.CallAsync` refuses a call while files outside the step's scope have changed,
  claims from the resource queue, records `ToolCallStarted` and `ToolCallFinished`, and
  notes what the command left changed in the worktree.
- A step is started with its scratch directory as a folder it may read (`--add-dir`), and
  with `Read`, which shows an image. The scratch directory is discarded when the step ends.
- `serve --mock <scene> --port <n>` serves a made-up world from the source tree and needs
  `SALON_HOME`.

## Shape (the author's, open to the human)

- **The repository says how its page is served**, in `tools.look` of `salon.json`:

  ```
  "look": {
    "serve": "dotnet run --no-build --project src/Salon.Cli -- serve --mock {view} --port {port}",
    "env": { "SALON_HOME": "{home}" },
    "settle": 6
  }
  ```

  `serve` is a command run in the step's worktree that serves the page on `{port}` of this
  machine until it is stopped. `{view}` is a name the agent gives, where the command has
  it. `{home}` is an empty folder made for the call. `settle` is how many seconds a page is
  given after it loads before the picture is taken. `browser` names the browser's
  executable where salon should not look for one. `claims` is what a call claims of the
  machine, as for `build`.
- **The tool is `look`.** It takes up to six paths, each beginning with `/`, a view where
  the command has one, a width and a height, and whether the page is to be dark. Salon
  picks a free port, starts the command, waits until the port answers, has a headless
  browser load each path and take a picture, and stops the command and the browser with
  everything they started. The pictures are PNG files in the step's scratch directory; the
  result names each and gives the page's title and what it wrote to the console as errors.
  The agent reads a file to see it.
- **It is offered as `build` is**: to every step offered `build` and `test`, authors and
  verifiers, where the repository has `tools.look`. It is not a right a step is granted:
  like `build` it runs the repository's own command on the step's own worktree, and the
  browser is told to reach nothing but this machine.
- **A call is held to what `build` is held to**: refused while files outside the step's
  scope have changed, recorded as a tool call, queued for its claims, and what the served
  page wrote in the worktree is noted as left behind.
- **The browser** is Edge or Chrome as installed on the machine, driven over its debugging
  socket. Salon carries no browser and adds no package.

## Steps

- [x] **1** `tools.look` is read, checked and written back as given; `ToolCommands` offers `look` where it is set and turns a call into a plan or a refusal; the prompt says what it does. Tests.
- [x] **2** `StepTools` carries a look out through a looker it is given: refused, queued, recorded and noted as `build` is; pictures go to the scratch directory. Tests with a looker that starts nothing.
- [x] **3** The looker: starts the command with its port and environment, waits for the port, drives the browser, and leaves no process. Process-tier tests with a real browser, one of which looks at salon's own mock page.
- [x] **4** The tool server has `look`. Test.
- [x] **5** `CLAUDE.md` and `design.md` say so.
- [x] **6** (human) `docs/salon/salon.json` has `tools.look` as above. No agent of salon's writes it. Written by the author by hand, the human on 2026-12-01: "YOu have permission to modify the salon.json as needed here."
- [ ] **7** (human, spends) A task of page work looks at its page; the human reads what its author and reviewer saw.

## Known and left

- A picture only. The agent cannot press, type or scroll, and reaches a state of the page
  only by its address.
- The pictures are not kept: the scratch directory is discarded when the step ends, and
  the task's page does not show them.
- Whether Claude Code, started as a step is, reads an image from the scratch directory was
  not tried: step 7.
- The worktree must be built before salon's own page can be served, the command having
  `--no-build`. An agent that has not called `build` is told what the command printed.
- The page's own code may still ask this machine for anything this machine serves. That
  the browser reaches nothing else was seen once and has no test: with this machine's
  address left out of the exception, the page itself did not load.
- A command whose shell ends while something it started goes on serving leaves that
  running: salon stops what the shell started only while the shell lives. So does `build`.
- The port is picked and let go before the command takes it. Something else that took it
  in between would be looked at instead. A server that listens only on `::1` is never
  reached, and the call waits two minutes to say so.
- A look that runs out of time part way gives none of the pictures it had taken.
- Only the command is attached to what the call claims of the machine, not the browser.
- A view may be `..` or begin with `-`. It is the repository's command that decides what
  that means.
