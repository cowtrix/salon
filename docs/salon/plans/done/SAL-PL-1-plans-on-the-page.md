# Plans on the page: a plan in the world

The first plan salon runs for itself. It is the first half of G1 of
`done/plan_execution_plan.md`: an approved plan becomes a node of the world, and the list
draws it. It is small on purpose, so that a fault in running plans costs little.

"Are we ready to try salon under this new model?" (the human, 2026-11-30), and to a
small plan written by hand: "Let's do both".

Territory: src/**, tests/**
Budget: 4,000,000

## What is to be built

An approved plan is shown on the page, read-only:

- Under its repository's Desk there is a node for the plan, named by its address and
  the title of its document.
- Beneath it is one node for each step of the plan, with its letter, its text and its
  state: done, running, ready, waiting, at a gate, dropped.
- A task of the plan is beneath the first step it covers, not beside the plan.
- A plan that has landed its last gate or was declined is shown as ended.

## What is there already

- `PlanState.Fold` (`src/Salon.Core/PlanRun.cs`) folds a plan's log into its state.
  `PlanDocument` and `Plans` (`src/Salon.Core/Plans.cs`) read a plan's document.
  `PlanLog` (`src/Salon.Engine`) reads the log from `docs/salon/plan-runs/<address>/`.
- `salon plan show` (`src/Salon.Cli/PlanCheck.cs`, `Show`) already works out what each
  step of a plan is waiting for. The page is to say the same and no more.
- `WorldView.Of` (`src/Salon.Core/WorldView.cs`) maps repositories and tasks to nodes
  and links. `ITaskFeed` (`src/Salon.UI`) gives the page its tasks; the machine's feed
  is in `src/Salon.Host`. `World/Outline.razor` draws the list.

## Bounds

- `Salon.Core` does no I/O. What reads a plan's log or document is in `Salon.Host` or
  `Salon.Engine`.
- Nothing outside `Salon.UI/Plane/` may know where anything is drawn. The plane is not
  asked to draw a plan well here, only not to fail when the world holds one.
- No move is offered on a plan's node, and no conversation with its owner: those are
  later steps of `done/plan_execution_plan.md`.
- A world with no plan is mapped and drawn as it is now.

## Steps

- [x] [[a]] `Salon.Core` has a `PlanView`: a plan's address, title and whether it runs, has finished or was declined, and its steps, each with its letter, text, marks, the task ids that cover it and a state (done, running, ready, waiting, at a gate, dropped), made by a pure function from a `PlanDocument` and a `PlanState`, with tests for each state.
- [x] [[b]] {after a} `ITaskFeed` has `Plans`, the `PlanView` of each approved plan of each repository, naming its repository; the machine's feed in `Salon.Host` reads them from each repository's plan logs and the plan's document on the plan's branch, the mock and test feeds give none, and a test reads one from a real repository.
- [x] [[c]] {after a} `WorldView.Of` takes plans too: `NodeKind` has `Plan` and `PlanStep`, a plan is a node under its repository's Desk with a node for each step in its state, and a task of the plan is beneath the first step it covers; a world given no plan is mapped as before, the plane does not fail on one with a plan, and tests cover each.
- [x] [[d]] {after b, c} The pages give the feed's plans to `WorldView.Of`, and the list (`World/Outline.razor`) draws a plan and its steps with their states and the tasks beneath them, with a test of the rendered list.
- [x] [[e]] {after d; gate} The plan in the world lands.
