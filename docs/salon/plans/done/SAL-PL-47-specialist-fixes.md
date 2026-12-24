# Specialists ask in the bar, propose plans and know their tools

## Goal

A Specialist puts its questions and choices to the person in the chat bar, where they are
answered in place. Where work spans several tasks it proposes a planning task, so that a plan
carries the work, rather than running a long chain of tasks itself. It reaches the Desk with
gaps it finds itself. It knows what its workflows are and which revision its sources are at,
and it surveys and reads the code before it dispatches or asks. A draft of a definition can
run the check that landing applies. A person can retry a failed turn from the page.

Territory: src/Salon.Core/**, src/Salon.Engine/**, src/Salon.Host/**, src/Salon.Cli/**, src/Salon.Tools.Mcp/**, src/Salon.UI/**, src/Salon.Mock/**, tests/**, docs/salon/concepts/**, docs/salon/manual/**, docs/salon/design.md

## Why

Nova's Migration Specialist, the first to run, 2026-12-17. `tasks/20261217-1200-design-frictions/summary.md` records each of these:

- "Observed: a Specialist's questions came as a numbered list". Four disputes came at the end
  of a long message. A Specialist has neither `ask` nor `choose`. Three of the four were
  settled by the code it had cited.
- "Observed: Migration's first turn". It dispatched eight plans in one task without opening
  them. It asked for a plan it could not write, and for the Desk's word on whether `docs` was
  its workflow, both in prose to the person, as `pass_up` takes only what salon told it of.
  It could not pin its record to a revision.
- "Observed: a Specialist was defined by its first job". The manual's example definition is
  one job, not a jurisdiction.
- "A definition's name matches its file's name whatever the case" (decided; manual/server.md, "Specialist definitions"). The
  writer and reviewer of NOV-TK-9 could not run the check that refused it at landing.
- Its first turn failed on a fault of the server's launch, since mended by SAL-TK-522. The
  page offers no way to give the turn again, and `salon specialist show` printed salon's whole
  usage as the reason.

## What is there already

- **A Specialist's tools** (`SpecialistAgent.Tools`): `note`, `listeners`, `start_task`,
  `own_tasks`, `retry_task` and `pass_up`. `pass_up` reaches the Desk only about a task that
  stopped (`Texts/specialist.md`, "Gaps").
- **`ask` and `choose`** (`Questions`, `McpToolServer`) are for a planning task's author and,
  `choose` only, the Desk. A Desk's fork is recorded in its conversation and answered in the
  chat bar; the answer is told at its next turn (manual/server.md, "The Desk").
- **`propose_task`** is the Desk's alone. Since SAL-TK-516 every proposal waits for the
  person's approval in the bar.
- **Shared plans.** A plan holds a Specialist's work where a line reads `Specialist: <name>`
  (manual/server.md). The standing text tells it to ask the person to have the Desk
  commission such a plan.
- **The session** is told its grant's workflows by name only, and nothing of a source's
  revision, though salon keeps the branch and revision it last looked at.
- **Drafting.** `SpecialistLoader.Landing` checks a draft only when it lands.
- **Turns.** `salon specialist retry` gives a turn after a failed one. The page has no such
  move. `salon specialist show` prints a failed turn's problem as it was recorded.

## Decided

- **This plan is about Specialists alone.** The person, 2026-12-17: "Let's keep it to
  specialists." The frictions of a task on an older build, an unchecked rename and an earlier
  gate note wait for another plan.
- **Plans carry work that spans tasks.** Of the many tasks Migration would need for one concept
  each, the person, 2026-12-17: "this is what plans are for - the specialist should, where it
  fits, propose a planner to produce a plan to do work, instead of trying to manage it entirely
  itself."
- **Every chat with an agent is in the chat bar.** The person, 2026-12-17: "chats with an agent,
  including choices and questions, ALWAYS occur in the universal chat bar." A Specialist's
  question or choice is never shown in the column or a panel of its own; the column may say
  that one waits, and points to the bar.
- **A task's concept addresses are unchanged.** One new CN address a task stays (SAL-CN-1).
- **The page waits for SAL-PL-46.** SAL-PL-47b waits for SAL-PL-46b, the last gate of
  SAL-PL-46, which changes the page's stylesheet and scenes as SAL-PL-47b and SAL-PL-47h do.

## The author's choices

- A Specialist's `ask` and `choose` work as the Desk's `choose` does: recorded in the
  Specialist's conversation, waiting on the person in the bar, answered there, and told to
  the Specialist at its next turn. An answer gives the Specialist a turn, as a message does.
- A Specialist proposes a planning task as the Desk proposes a task: a proposal of the `plan`
  workflow, approved, changed or declined by the person in the bar. Approving it starts the
  task; the plan it writes carries `Specialist: <name>` and is approved as any plan. The
  proposal is not bound by the Specialist's grant, since the person decides it. A Specialist
  cannot propose any other workflow.
- `pass_up` also takes a matter the Specialist raises itself, with no task, and it goes to the
  Desk's conversation as passed by that Specialist, as a passed question does now.
- A source's revision is the commit of the main checkout's branch at the start of the turn,
  given with each source path's last change.
- Guidance on surveying, batch size and reading the code is standing text, not enforcement.
- The definition check offered to a draft is the one landing runs, against the committed
  configuration and workflows, on the draft's working copy.

## Verification

Follow AGENTS.md and docs/salon/styles/audit.md. Engine and tool behaviour is tested in the
first tier with the stand-ins and the simulated repository. Page steps build before using
`look`, with a scene for each state, light and dark, at 1280 × 720 and 390 × 844, and say
the scene, steps, result and any view not looked at. A changed template passes
`TextRulesTests`.

## Open

None.

## Steps

- [x] [[a]] {by SAL-TK-526; large} **A Specialist asks and chooses.** In Salon.Core, Salon.Engine and
  Salon.Tools.Mcp give a Specialist `ask` and `choose`, recorded in its conversation as the
  Desk's forks are, with the sources it cites. An answer is told to it at its next turn and
  gives it a turn. Its standing text says to put a question or a choice this way and never as
  prose, and to read the code first: what is built is settled there, and only what the project
  should do goes to the person. Test a question and a fork asked, answered and told, an answer
  given during a turn, and a fork withdrawn. Update manual/server.md.
- [x] [[b]] {after a, SAL-PL-46b; by SAL-TK-529; large} **The bar carries a Specialist's questions.** In Salon.Host,
  Salon.UI and Salon.Mock show a Specialist's open questions and forks in the chat bar's
  conversation with it, answered in place as the Desk's forks are. The column says one waits
  and points to the bar, and holds no question. Add a scene of a Specialist with a question and
  a fork. Update manual/page.md.
- [x] [[c]] {after b; by SAL-TK-530} **A Specialist proposes a plan.** In Salon.Core, Salon.Engine and
  Salon.Tools.Mcp let a Specialist propose a task of the `plan` workflow, recorded and shown in
  the bar as the Desk's proposals are, which the person approves, changes or declines. The
  plan's brief carries `Specialist: <name>`. Refuse any other workflow. Its standing text says
  that work spanning several tasks goes into a plan it proposes, not a chain of its own tasks,
  and no longer asks the person to have the Desk commission a plan. Test a proposal approved,
  declined and refused for another workflow, and that the plan's line reaches the Specialist.
  Update manual/server.md.
- [x] [[d]] {after c; by SAL-TK-531} **A Specialist raises a gap to the Desk.** In Salon.Core, Salon.Engine and
  Salon.Tools.Mcp let `pass_up` take a matter the Specialist raises itself, with no task, which
  reaches the Desk's conversation as passed by that Specialist and gives the Desk a turn.
  Update the standing text's "Gaps". Test a gap raised, its arrival at the Desk, and a gap
  raised while the Desk's turn runs. Update SAL-CN-3 and manual/server.md.
- [x] [[e]] {after d; by SAL-TK-532} **Workflows and sources are told.** In Salon.Core and
  Salon.Engine tell a Specialist's session what each granted workflow is, built in or a file,
  and where it writes within the grant; and, at each turn, the commit of the checked-out branch
  and each source's last change. Its standing text says to survey a source's claims before
  dispatching work on it, and to size a task so that one gate can judge it. Test a built-in and
  a file workflow, and sources changed between turns. Update manual/server.md.
- [x] [[f]] {after e; gate} **Specialists ask in place.** The person reads a Specialist's
  question and fork in the bar, answers them, approves or declines a proposed plan, and sees a
  raised gap at the Desk.
- [x] [[g]] {after f; by SAL-TK-533; small} **A draft checks its definition.** In Salon.Core, Salon.Engine and
  Salon.Tools.Mcp give the `specialist` workflow's author and reviewer a tool that runs the
  check landing applies to the draft in the working copy, and says what it refuses. Test a
  draft that passes and one refused, as landing would refuse it. Update manual/workflows.md.
- [x] [[h]] {after g; by SAL-TK-534} **A failed turn is retried from the page.** In Salon.Host, Salon.UI,
  Salon.Mock and Salon.Cli offer Retry on a Specialist whose last turn failed, through the
  server's Specialist moves, and show the failure's reason in a line. `salon specialist show`
  gives that line, and says how the Specialist stands when nothing failed. Keep the recorded
  problem whole for whoever reads the log. Add a scene of a failed turn. Update manual/page.md
  and manual/server.md.
- [x] [[i]] {after h; by SAL-TK-535; small} **The example is a jurisdiction.** In manual/server.md, make the
  example definition and the Migration trial's setup a jurisdiction, such as all of
  `docs/plan/**`, with the record's place named in `progress`, and the first job given as the
  message at activation.
- [x] [[j]] {after i; gate} **Specialists can be run from the page.** The person retries a
  failed turn from the page, reads the example, and sees a draft's check catch what landing
  would refuse.
