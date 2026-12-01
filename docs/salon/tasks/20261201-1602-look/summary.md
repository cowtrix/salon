# Look: a step can see a page

A tool by which a step's agent takes pictures of the project's page. By hand. The plan is
`plans/look_plan.md`.

## What was asked

The human, 2026-12-01, in `plans/plane_plans_plan.md`: "agents do not currently have the
ability to, say, drive a browser to the page to capture a screenshot. This is a
per-project sort of tool". Offered a list of what was open after the plane's passages,
the human chose it: "Let's proceed with 1".

## What was done

- **`tools.look` in `salon.json`**: the command that serves the page, with `{port}` and
  `{view}`; its environment, with `{home}`; `settle`, `browser`, `claims`. Read, checked
  on load and written back.
- **The tool `look`**: paths, a view, dark, a width and a height. `ToolCommands.Looking`
  makes the call a request or refuses it. A path begins with one `/`; a view is letters,
  digits, `.`, `_` and `-`, so nothing the agent gives means anything to a shell.
- **`StepTools`** carries it out on the path `build` takes: refused while files out of
  scope have changed, queued for its claims, recorded as a tool call, what it left
  changed noted. It is offered wherever `build` would be and `tools.look` is set.
- **`PageLooker`** picks a free port, starts the command, waits for the port to answer,
  starts headless Edge or Chrome with a profile of its own, and over the browser's
  debugging socket loads each path in a tab of its own and takes its picture. The browser
  is told to resolve no host but this machine. Both are stopped with what they started.
  No package was added.
- The pictures are PNG files in the step's scratch directory. The result names each, with
  the page's title and what it wrote to its console as errors.

## Checks

- `dotnet build`: clean.
- First tier: 5,763 passed, none failed (Core 1,555, UI 3,151, Engine 927, Host 55,
  provider 75).
- Of the process tier, only what this touches was run: the tool server's tests, 22
  passed, and `PageLookerTests`, 5 passed, with the machine's Edge. The whole process tier
  was not run. Nothing is installed.
- The looker was run by hand once on salon's own page, served by
  `dotnet run --no-build --project src/Salon.Cli -- serve --mock plans --port {port}`:
  15 seconds, pictures of `/plane` and `/list`, and the plane was drawn in its picture.
  No process was left.

## Not done

- Salon's own `salon.json` does not have `tools.look`: step 6, the human's.
- No agent of salon's has called `look`. Whether Claude Code, started as a step is, reads
  a picture from its scratch directory is not known: step 7.

## Friction

- Being able to try the looker on the real page in one throwaway test settled in a
  quarter of a minute what no first-tier test could: that the plane is drawn in the
  picture, which an earlier script with the browser's own screenshot flag did not manage.
- The call's arguments reach `StepTools` as a list of strings, so `look` packs a view,
  dark and a size in front of its paths. A third tool with named arguments will want
  that changed.
- The test of the looker serves its own page and gives the looker a command that only
  stays up, since the engine's tests cannot reach salon's own server. Salon's own page is
  therefore looked at by no test.
