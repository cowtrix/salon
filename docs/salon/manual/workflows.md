# Built-in workflows and look

The built-in workflows `direct`, `light` and `reviewed` write `src/**` and `tests/**`.
`docs` writes `docs/salon/concepts/**`, `docs/salon/plans/**`, `docs/salon/design.md` and
`docs/salon/README.md`, and has no check: an author that writes only under `docs/` needs
none before its review. Such an author, and the reviewer of nothing but such authors, is
offered no `build`, `test` or `report`. That is so of a task of no plan: in a task of an
approved plan the author writes the plan's territory instead, and what it is offered is judged
by that territory. A concept ticket is
`docs/salon/concepts/<address>-<term>.md`, as `SAL-CN-10-gate.md`.

`plan` writes a new plan: `docs/salon/plans/**` and `docs/salon/concepts/**`, not
`design.md`. Its task is given a plan's address, its planner may `ask` and `choose`, its
check is `plans`, salon's own (what `salon plan check` says of the plan the task writes,
refused too without a document or a territory; a repository may not define a check of that
name), and its reviewer holds the plan to the code only where it says what the code does
now. The texts are `src/Salon.Core/Texts/plan.md` and `review-plan.md`.

`salon.json` may say how the project's page is served, in `tools`:
`"look": { "serve": "<command with {port}, and {view} where it serves more than one thing>",
"env": { "NAME": "{home}" }, "settle": 6 }`. Every step offered `build` is then offered
`look`: it gives paths, each beginning with `/`, and salon runs the command in the step's
worktree on a free port, has headless Edge or Chrome take a picture of each path, and stops
both. The pictures are files in the step's scratch directory, which the agent reads to see.
`{home}` is an empty folder made for the call, `settle` the seconds a page is given before
its picture, `browser` the browser's executable where salon is not to look for one, and
`claims` what a call claims of the machine. `plans/done/look_plan.md` has the rest.
