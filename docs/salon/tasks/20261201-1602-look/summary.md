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
- First tier: 5,766 passed, none failed (Core 1,555, UI 3,151, Engine 930, Host 55,
  provider 75).
- Of the process tier, only what this touches was run: the tool server's tests, 22
  passed, and `PageLookerTests`, 7 passed, with the machine's Edge. The whole process tier
  was not run. Nothing is installed.
- The looker was run by hand once on salon's own page, served by
  `dotnet run --no-build --project src/Salon.Cli -- serve --mock plans --port {port}`:
  15 seconds, pictures of `/plane` and `/list`, and the plane was drawn in its picture.
  No process was left.

## What the verifier found

A different model, read-only, read `591c8cc` against the plan. Steps 1, 4 and 5:
verified. Steps 2 and 3: refused, for want of tests.

- No test of the claim, nor of what a look leaves in the worktree. Added.
- No test of the environment, of the browser ending, or of salon's own page. Added: one
  test serves the made-up scene `plans` from the built `salon.dll` and checks the titles
  and that the plane's picture is not an empty page's.
- What the command printed could be lost when it ended before its port answered. Mended:
  the output is read to its end first.
- An exception late in a look threw away the pictures already taken. Mended: each page
  fails alone.
- A browser that started and then could not be set up was not stopped. Mended.
- Left, and in the plan: a shell that ends leaving its server running; the port taken by
  another between the pick and the start; a server on `::1` only; the browser not counted
  in the claim.

At the second reading, of `6dafea3`: steps 2 and 3 verified. It found the plan's
document spoiled by the author's `sed`, mended since, and that a look which times out
part way still gives none of its pictures: left.

That the browser reaches no address but this machine's was seen once, when the page did
not load with the exception for `127.0.0.1` taken out. No test holds it.

## Not done

- Salon's own `salon.json` has `tools.look` since, written by hand with the human's leave
  (step 6). The installed build, `818329e`, reads the file and ignores the setting; the
  first tier passed with it in.
- The whole process tier was run after that, a project at a time: 1,083 passed, none
  failed, in 44 minutes. `044eb23` was then installed, which offers `look`.
- No agent of salon's has called `look`. Whether Claude Code, started as a step is, reads
  a picture from its scratch directory is not known: step 7.

## Friction

- Being able to try the looker on the real page in one throwaway test settled in a
  quarter of a minute what no first-tier test could: that the plane is drawn in the
  picture, which an earlier script with the browser's own screenshot flag did not manage.
- The call's arguments reach `StepTools` as a list of strings, so `look` packs a view,
  dark and a size in front of its paths. A third tool with named arguments will want
  that changed.
- The backticks of a shell cost two mistakes: an edit script the shell would not parse,
  and a `sed` that put a backtick at the head of every line of the plan.
