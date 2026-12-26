# Human steps of a plan: failing one, routing the report to an agent, and retrying it

The person can say on a plan's `human` step that what they tried did not work. The report reaches an
agent that can have it mended, and the step comes back to be tried again.

The person's words (2026-12-26), of `SAL-PL-87f`: "It's also kind of pointless to have these "human
test" gates after plan finishes because there is no way to decline or fail them - really I should post
this on that task, fail it, and that should escalate up to you." "You" is the repository's Desk.

Territory: src/**, tests/**, docs/salon/concepts/**, docs/salon/manual/**, docs/salon/styles/layout.md

Display title: Failing a human step

Icon: 👎

## What is there already

Read from the code at `72b4ae2d`. Nothing was run.

- A `human` step has one act. `PlanMarksDone.Mark` (`src/Salon.Engine/PlanMarksDone.cs`) ticks the step in
  a commit, on the plan's branch until the last gate has landed and on the repository's branch after,
  and records `StepMarkedDone` with a note. `salon plan done` (`src/Salon.Cli/PlanCheck.cs`) and
  `PlanMoves.MarkStepDoneAsync` (`src/Salon.Host/PlanMoves.cs`) call it. The page's button is
  `ActKind.CompleteStep` (`src/Salon.UI/Acts.cs`), and `src/Salon.UI/Components/Toolbar.razor` draws the
  note's field.
- `HumanSteps` (`src/Salon.Core/PlanRun.cs`) gives the ticked document, the unticked human steps and why a
  step may not be marked yet. `PlanView.Of` sets `PlanStepView.YourTurn` from that refusal, and
  `WaitRule.Step` (`src/Salon.Core/WaitRule.cs`) counts such a step as waiting on the person.
- `WorldView` (`src/Salon.Core/WorldView.cs`) gives a step's node its state. Neither the node's own rule
  nor `StateOf(PlanStepState)` gives a step `NodeState.Failed`. For a landed plan `WorldView` writes
  "your steps: …" from `PlanView.LeftToYou`, and `PlanCommands.razor` lists the same steps under "Landed,
  waiting on you".
- A paired device may mark a `human` step done: `src/Salon.Host/PairedPage.cs` passes
  `MarkStepDoneAsync` on and refuses every move it does not list. `docs/salon/manual/server.md`, "Reach
  from away", lists what is passed on.
- Plan events are read by `SalonJson.ParsePlanEvent` (`src/Salon.Core/SalonJson.cs`), which refuses an
  event type it does not know. A build older than a new event cannot read a log that holds the event.
- `PlanState` drops the marks made since the last landing on `LandingRejected`
  (`Marked.Take(LandedMarks)`).
- A plan's escalations are made by `Owner.Escalations` (`src/Salon.Core/Owner.cs`) and passed up by
  `OwnerNews.Pass` (`src/Salon.Engine/OwnerNews.cs`), by the rules of `src/Salon.Core/Escalations.cs`.
  `OwnerNews.Pass` handles only a plan that still has an owner. A plan whose last gate has landed has
  none (`Owner.Ended`). A Desk's turn is given for a key that `Escalations.Wakes` accepts, which
  `Escalations.DeskKey` keys do.
- A Desk has no tool that acts on an approved plan or its tasks, except adding to a budget. It proposes
  tasks. `builds` on a proposal names steps of a plan that is not approved, so it cannot name a failed
  step (`src/Salon.Engine/DeskRoom.cs`).
- The owner's `mend` is refused unless the branch is in conflict, a check fails on it, or a landing or
  task was sent back (`src/Salon.Engine/PlanTasks.cs`).
- A plan's last gate waits on every other step salon runs (`PlanDocument.WaitsOn`,
  `src/Salon.Core/Plans.cs`).
- The plan check refuses a step that comes after a dropped step (`DroppedStep` in
  `src/Salon.Core/Plans.cs`), and `PlanSchedule.Done` (`src/Salon.Core/PlanRun.cs`) counts no dropped
  step as done.
- `FolderTaskFeed` (`src/Salon.Host/FolderTaskFeed.cs`) reads a plan's escalations with
  `Owner.Escalations` itself, and `PlanView.EscalationsOf` marks none open once the last gate has landed.
- `salon install <commit>` builds any commit and makes it the version in use
  (`docs/salon/manual/installing.md`), so a plan's branch can be installed at the machine.

## Decided

- 2026-12-26, the task: "A `human` step can be failed, with a note that says what was wrong, from the
  step itself."
- 2026-12-26, the task: "That reaches the Desk and gives it a turn, so that it can propose the mend. The
  person does not have to repeat the matter in the Desk's conversation."

- **Choice 96 of SAL-TK-942: Who hears first of a failed step.** Option a (cowtrix, 2026-12-26):
  "The Desk at once". Leads to: The Desk proposes the mend as a task of no plan, merged into the
  repository's branch, which is what you install from. The owner is only told. One way back for every
  failed step.
- **Choice 97 of SAL-TK-942: Closing a failed step.** Option a (cowtrix, 2026-12-26): "A Drop step
  act". Leads to: A third act, offered only on a failed step. It writes `dropped` on the step, keeps
  your note, and lets the plan finish. The document does not claim the trial worked.
- **Choice 98 of SAL-TK-942: The names of the acts.** Option a (cowtrix, 2026-12-26): "Fail step,
  Drop step". Leads to: `salon plan fail <step> --note <text>` and
  `salon plan drop <step> --note <text>`. They sit beside Complete step and `salon plan done`.
- **Choice 99 of SAL-TK-942: The rule for planners.** Option a (cowtrix, 2026-12-26): "Leave the rule
  as it is". Leads to: Trials may stay after the last gate, since you can now fail them and have the
  mend proposed. No planner text changes.

## The author's choices

- **A failure ticks nothing.** A failure is an event in the plan's log, with no commit. An unticked step
  already holds what comes after it and keeps the plan from finishing, so no new rule is needed for
  either.
- **A note is required** to fail or to drop a step, as choice 98 of SAL-TK-942 writes both commands.
- **A failed step's turn.** Until its mend is merged, a failed step is drawn as failed and is not the
  person's turn to try. Where the failure's escalation has come to the person, the escalation waits on the
  person as any other does. Complete step and Fail step stay offered on a failed step, so a mend made any
  other way, or none, never traps the step.
- **A landed plan's failed step.** A landed plan says `failed steps: c` apart from `your steps: b`, and
  keeps the failed step among those left, so the plan does not finish. `LeftToYou` says both what keeps a
  plan from finishing and what the "your steps" line names.
- **One way up.** A failure is an escalation like the others, which begins with the Desk. The escalation
  goes to the person when the Desk's turn ends without a proposal that mends the step.
- **How the mend is tied to the step.** `propose_task` takes `mends`, the failed step's address. `builds`
  cannot serve, as it names steps of a plan that is not approved. The server records the mend once the
  task is merged.
- **Merged is not installed.** A mended step says the commit that holds the mend. Salon does not tell
  whether the build the person tries has the commit.
- **A reverted landing** takes back the work the person tried. A failure recorded since the last landing
  stops standing and stays readable. A drop made since the last landing is undone, as a mark is.
- **A dropped `human` step holds nothing.** What comes after a dropped `human` step goes on, and the plan
  check allows the wait. Otherwise dropping a step that another step comes after would leave a document
  salon refuses, and a plan that cannot finish. A dropped step of any other kind is as now.
- **From a paired device**, Fail step and Drop step are both passed on, as Complete step is now. Neither
  act spends money or widens a right.
- **Older builds.** A log without the new events reads as before. A build older than the events cannot
  read a log that holds one, as with every new plan event.
- **A command inside a task's step** needs no work here: since SAL-TK-936 `salon` refuses there every
  command not listed as only reading.

## Open

Nothing is open.

## Steps

- [x] [[a]] {by SAL-TK-947} **Record a failed step.** A new `stepFailed` event in `src/Salon.Core/PlanRun.cs` records
  the step, the note, who and whether by command or page. `PlanState` keeps every failure in the order
  made. The latest failure of a step stands while the step is neither ticked nor dropped. A failure made
  since the last landing stops standing on `LandingRejected`. `PlanMarksDone` defines the act that fails a
  step. The act is refused wherever `HumanSteps.Refusal` refuses the mark, and for an empty note. The act
  makes no commit and withdraws no landing. The command is `salon plan fail <step> --note <text>`. No
  agent gets a tool that fails a step. `salon plan show` and `PlanSummary` give each failure with its
  note. For a landed plan `salon plan show` lists the failed steps apart from the steps that wait on the
  person. Marking a failed step done works as now. The step updates SAL-CN-7 ("Human steps and landing", "Finished"), SAL-CN-8 and
  `docs/salon/manual/commands.md`. A new `PlanStepFailTests`, after `PlanMarkDoneTests`, catches: a later
  step or gate that starts after a failure; a plan finished with a failed step; a step failed that could
  not be marked done; an earlier note lost when the step is failed again; and a failure still standing
  after its landing is reverted.
  - Files: `src/Salon.Core/PlanRun.cs`, `src/Salon.Core/PlanSummary.cs`, `src/Salon.Engine/PlanMarksDone.cs`, `src/Salon.Cli/Program.cs`, `src/Salon.Cli/PlanCheck.cs`, `tests/Salon.Engine.Tests/PlanStepFailTests.cs`, `docs/salon/concepts/SAL-CN-7-plan.md`, `docs/salon/concepts/SAL-CN-8-plan-step.md`, `docs/salon/manual/commands.md`
  - Same file: `SAL-PL-88e` and `SAL-PL-88f` add events for a Specialist's request to `PlanRun.cs`. The step adds a failure's event.
  - Same file: `SAL-PL-85m` and `SAL-PL-86w` change what `commands.md` says of `salon measure` and `abort`, not of a plan's steps.
  - Same file: `SAL-PL-86p` changes what the concepts say of forks, not of a plan's steps.
- [x] [[b]] {after a; by SAL-TK-954; large} **The Desk is told of a failed step.** A standing failure of
  `SAL-PL-90a` is a `PlanEscalation` with the key `failed:<letter>:<seq>`, defined in
  `src/Salon.Core/Escalations.cs`. The escalation's text gives the step's address and words, the note as a
  quotation, and the earlier notes. `Escalations.With` gives such a key to the Desk at once.
  `OwnerNews.Pass` tells the Desk of the failure under `Escalations.DeskKey`, which gives the Desk a turn,
  for every approved plan that is not declined, whether or not the plan has an owner. The Desk's text for
  a failure asks for a task that mends the fault. When the Desk's turn ends, the escalation goes to the
  person, as other escalations do. `pass_up` in `DeskRoom` takes the failure's `about` for a landed plan
  too. A plan's owner, where there is one, is told once that the step failed and that nothing is asked of
  the owner, and gets no `pass_up` for the failure. `PlanEscalations`, `FolderTaskFeed`,
  `PlanView.EscalationsOf` and `EscalationWidgets` show the escalation, open on a landed plan too. The
  escalation that has come to the person is a pending item in the command bar, in the Desk's conversation,
  as `docs/salon/styles/layout.md` says under "Where each thing is read and answered". The column of the
  plan and of the step shows the escalation's title and who has it, as "The right-hand column" of
  `layout.md` says. `desk.md` and `owner.md` each gain what a failed step is. The step updates SAL-CN-3
  ("In a plan") with the failed step as a kind of escalation that begins with the Desk and stands on a
  landed plan with no owner. The step also updates SAL-CN-7, SAL-CN-12 and `docs/salon/manual/server.md`. Tests with the simulated repository
  and the fake provider, after `OwnerNewsTests`, catch: a Desk given no turn for a failure on a landed
  plan; an owner asked to settle a failure; a second failure of a step that gives no new turn; and an
  escalation still shown after the step is marked done.
  - Files: `src/Salon.Core/Escalations.cs`, `src/Salon.Core/Owner.cs`, `src/Salon.Core/PlanView.cs`, `src/Salon.Core/Texts/desk.md`, `src/Salon.Core/Texts/owner.md`, `src/Salon.Engine/PlanEscalations.cs`, `src/Salon.Engine/OwnerNews.cs`, `src/Salon.Engine/DeskRoom.cs`, `src/Salon.Host/FolderTaskFeed.cs`, `src/Salon.UI/EscalationWidgets.cs`, `tests/Salon.Engine.Tests/FailedStepNewsTests.cs`, `docs/salon/concepts/SAL-CN-3-escalation.md`, `docs/salon/concepts/SAL-CN-7-plan.md`, `docs/salon/concepts/SAL-CN-12-plan-owner.md`, `docs/salon/manual/server.md`
  - Same file: `SAL-PL-88e` and `SAL-PL-88f` change `Owner.cs`, `OwnerNews.cs`, `owner.md`, SAL-CN-12 and `server.md` for a Specialist's request, not for a failure.
  - Same file: `SAL-PL-86p` adds `withdraw` and its sentences to `DeskRoom.cs`, `desk.md`, `server.md` and the concepts. The step adds a failure's news.
  - Same file: `SAL-PL-89m` and `SAL-PL-89q` change how `FolderTaskFeed.cs` reads, not which escalations a plan has.
  - Same file: `SAL-PL-86s` and `SAL-PL-79m` change the server, the page and `server.md` for a Specialist's wait and for notices, not for a plan's escalations.
- [x] [[c]] {after b; by SAL-TK-960; large} **Fail step on the page.** `src/Salon.UI/Acts.cs` offers Fail step beside
  Complete step, with a note's field that appears once the act is pressed, as the rules of "The toolbar"
  in `docs/salon/styles/layout.md` say. `IPlanMoves` gains the move, `PlanMoves` makes it with the act of
  `SAL-PL-90a`, and `PairedPage` passes it on. `PlanStepView` carries a step's failures and notes. A step
  with a standing failure is not `YourTurn`, and keeps Complete step and Fail step.
  `src/Salon.Core/WorldView.cs` gives the node of such a step `NodeState.Failed`, so that the page draws
  the step with the mark it draws what failed with. In the column, on the step's view, the standing
  failure's note stands below the toolbar and is never folded, and the earlier notes are folded beneath
  the standing note. "The right-hand column" of `docs/salon/styles/layout.md` orders what waits on the
  person, then findings, then what is folded away, and never puts a failure only in a hint. On a landed
  plan a failed step stays in `PlanView.LeftToYou`, so the plan does not finish. The plan's "your steps"
  line in `WorldView.cs` and the "Landed, waiting on you" list in `PlanCommands.razor` leave a failed step
  out, and each names the failed steps apart, as "failed steps: c" and under a "Failed" heading. A scene
  of `src/Salon.Mock/Scenes.cs` gains a failed step. The act, the note's field and the notes are usable at
  640 pixels wide and below. The author and the reviewer look at the scene at 390 pixels and at full
  width. The step updates SAL-CN-7, `docs/salon/manual/page.md` and "Reach from away" in
  `docs/salon/manual/server.md`. Tests after `PairedPageTests` and `PlanColumnTests` catch: a paired
  device refused the act; a failed step counted as the person's turn; a failed step of a landed plan drawn
  as waiting or named among "your steps"; and a failed step that can no longer be marked done.
  - Files: `src/Salon.Core/PlanView.cs`, `src/Salon.Core/WorldView.cs`, `src/Salon.UI/Acts.cs`, `src/Salon.UI/IPlanMoves.cs`, `src/Salon.UI/Components/Toolbar.razor`, `src/Salon.UI/Components/PlanCommands.razor`, `src/Salon.UI/Plane/**`, `src/Salon.UI/wwwroot/**`, `src/Salon.Host/PlanMoves.cs`, `src/Salon.Host/PairedPage.cs`, `src/Salon.Host/FolderTaskFeed.cs`, `src/Salon.Mock/Scenes.cs`, `tests/Salon.Host.Tests/PairedPageTests.cs`, `tests/Salon.UI.Tests/PlanColumnTests.cs`, `docs/salon/concepts/SAL-CN-7-plan.md`, `docs/salon/manual/page.md`, `docs/salon/manual/server.md`
  - Same file: `SAL-PL-88e` and `SAL-PL-88f` change what `page.md` and `server.md` say of a Specialist's request.
  - Same file: `SAL-PL-89m` and `SAL-PL-89q` change how files under `src/Salon.Host/` read, not a plan's moves or what a step shows.
  - Same file: `SAL-PL-86p`, `SAL-PL-86s`, `SAL-PL-79j` and `SAL-PL-79m` change the server, the page, `page.md` and `server.md` for forks, a Specialist's wait, the phone web app and notices, not for a plan's step.
- [x] [[d]] {after c; gate} **Fail a step, and the Desk hears.** The person merges Fail step, on the
  page and as a command, and the Desk's turn on a failure. From then the person can fail a step, and the
  Desk can propose a task that mends the fault. The person marks the step done after trying again.
  - Read: account of SAL-PL-90a
  - Read: account of SAL-PL-90b
  - Read: account of SAL-PL-90c
- [x] [[e]] {after d; by SAL-TK-976; large} **A mend is tied to its failed step.** The Desk's `propose_task` takes
  `mends`, the address of a step with a standing failure. `TaskProposed` in `src/Salon.Core/Desk.cs`
  defines the field. `mends` is refused for a step with no standing failure, together with `builds`,
  `rewrites` or `reshapes`, for a workflow that writes nothing, and while another proposal or task that
  mends the step is open. The proposal shows the person the step that the task mends, at a terminal and on
  the page. On the page the proposal is a pending item in the command bar, in the Desk's conversation, and
  the item's body names the step (`src/Salon.UI/World/Widgets/ProposalView.razor`), as
  `docs/salon/styles/layout.md` says under "Where each thing is read and answered" and "The command bar".
  While such a proposal is open, or the proposal's task is neither merged nor ended, the failure of
  `SAL-PL-90b` is not passed to the person as an escalation. A declined proposal or an ended task puts the escalation with
  the person. The server records a new `stepMended` event, with the step, the failure, the task and the
  commit, once the task is merged into the branch the plan lands into. A failure with a `stepMended` event
  is no longer an escalation. The Desk's text for a failure says to give `mends`. The step updates
  SAL-CN-3 ("In a plan") with when a failure's escalation is held back and when it ends. The step also
  updates SAL-CN-7, `server.md` and `page.md`. Tests after `DeskRoomTests`
  catch: a mend accepted for a step that has not failed; a person shown both the proposal and the
  escalation; a failure lost when the proposal is declined; a task merged and no mend recorded, on a plan
  with no owner; and a mend recorded twice.
  - Files: `src/Salon.Core/Desk.cs`, `src/Salon.Core/PlanRun.cs`, `src/Salon.Core/Escalations.cs`, `src/Salon.Core/Texts/desk.md`, `src/Salon.Engine/DeskRoom.cs`, `src/Salon.Engine/OwnerNews.cs`, `src/Salon.Engine/PlanEscalations.cs`, `src/Salon.Tools.Mcp/McpToolServer.cs`, `src/Salon.Cli/ProposalText.cs`, `src/Salon.Host/DeskFeed.cs`, `src/Salon.Host/FolderTaskFeed.cs`, `src/Salon.UI/IWorldFeed.cs`, `src/Salon.UI/World/Widgets/ProposalView.razor`, `tests/Salon.Engine.Tests/StepMendTests.cs`, `docs/salon/concepts/SAL-CN-3-escalation.md`, `docs/salon/concepts/SAL-CN-7-plan.md`, `docs/salon/manual/server.md`, `docs/salon/manual/page.md`
  - Same file: `SAL-PL-86p` changes how `Desk.cs`, `DeskRoom.cs`, `desk.md`, `server.md`, `page.md` and the concepts treat forks and withdrawing. The step adds one argument of `propose_task`.
  - Same file: `SAL-PL-88e` and `SAL-PL-88f` change `PlanRun.cs`, `OwnerNews.cs`, `McpToolServer.cs`, `server.md` and `page.md` for a Specialist's request.
  - Same file: `SAL-PL-89m` and `SAL-PL-89q` change how files under `src/Salon.Host/` read, not what a proposal holds.
  - Same file: `SAL-PL-86s` and `SAL-PL-79m` change the server, the page, `page.md` and `server.md` for a Specialist's wait and for notices, not for a proposal's mend.
- [x] [[f]] {after e; by SAL-TK-982} **A mended step is yours again.** A step whose standing failure has the
  `stepMended` event of `SAL-PL-90e` is `YourTurn` again, so `WaitRule` counts it as waiting on the
  person. `salon plan show` and the page say that the step is mended, with the task and the commit, and
  keep every earlier note readable. In the column the step's view says so below the toolbar, where the
  standing note of `SAL-PL-90c` stands, never folded ("The right-hand column" of
  `docs/salon/styles/layout.md`). The mended step shows the sign, count and group of what waits on the
  person ("The page" of `layout.md`). Complete step passes the step. Fail step records a new failure,
  which gives the Desk a new turn. A plan's owner, where there is one, is told of the mend once. A mended
  step is no longer drawn as failed, and a landed plan names the mended step among "your steps" again. The
  step updates SAL-CN-7, SAL-CN-8 and `page.md`. Tests catch: a mended step not counted as waiting on the
  person; a step failed again that still reads as mended; and the Desk not told of the earlier notes.
  - Files: `src/Salon.Core/PlanView.cs`, `src/Salon.Core/WorldView.cs`, `src/Salon.Core/Owner.cs`, `src/Salon.Engine/OwnerNews.cs`, `src/Salon.Cli/PlanCheck.cs`, `src/Salon.UI/Components/PlanCommands.razor`, `src/Salon.UI/Plane/**`, `src/Salon.Mock/Scenes.cs`, `tests/Salon.Engine.Tests/StepRetryTests.cs`, `docs/salon/concepts/SAL-CN-7-plan.md`, `docs/salon/concepts/SAL-CN-8-plan-step.md`, `docs/salon/manual/page.md`
  - Same file: `SAL-PL-88e` and `SAL-PL-88f` change `Owner.cs`, `OwnerNews.cs` and `page.md` for a Specialist's request.
  - Same file: `SAL-PL-86p`, `SAL-PL-86s`, `SAL-PL-79j` and `SAL-PL-79m` change the page and `page.md` for forks, a Specialist's wait, the phone web app and notices, not for a mended step.
- [x] [[g]] {after f; by SAL-TK-986; large} **Drop a failed step.** Drop step is offered only on a step with a
  standing failure, on the page and as `salon plan drop <step> --note <text>`, and a paired device may use
  Drop step. Drop step writes the `dropped` mark on the step in a commit, on the branch that a mark of done
  would be written on, and records a new event with the note. `src/Salon.Core/Plans.cs` defines how the mark is
  written. A drop on a landed plan is read from the log, as a mark is, and finishes the plan where nothing
  else is left. A dropped `human` step holds nothing: `PlanSchedule.Done`, the plan check (both refusals
  of `DroppedStep`, for `human` steps only), `OutsideMet` and `ProposalWaits` count a wait on it as met.
  A drop made since the last landing is undone by `LandingRejected`. The page sets the Drop step button
  last and apart in the toolbar and asks again. The step adds Drop step to both lines of "The toolbar" in
  `docs/salon/styles/layout.md` that name such acts: the act that ends the thing, last and apart, and the
  acts that ask again. No agent gets a tool for Drop step. The step also updates SAL-CN-7, SAL-CN-8,
  `commands.md`, `page.md` and `server.md`. Tests after `PlanMarkDoneTests`
  catch: a step dropped that had not failed; a landed plan not finished after its last step is dropped; a
  step after the dropped one that never starts; a document that the plan check refuses after a drop; and a
  drop refused to a paired device.
  - Files: `src/Salon.Core/Plans.cs`, `src/Salon.Core/PlanRun.cs`, `src/Salon.Core/PlanView.cs`, `src/Salon.Engine/PlanMarksDone.cs`, `src/Salon.Engine/OutsideMet.cs`, `src/Salon.Engine/ProposalWaits.cs`, `src/Salon.Cli/Program.cs`, `src/Salon.Cli/PlanCheck.cs`, `src/Salon.UI/Acts.cs`, `src/Salon.UI/IPlanMoves.cs`, `src/Salon.UI/Components/Toolbar.razor`, `src/Salon.Host/PlanMoves.cs`, `src/Salon.Host/PairedPage.cs`, `tests/Salon.Host.Tests/PairedPageTests.cs`, `tests/Salon.Engine.Tests/PlanStepDropTests.cs`, `docs/salon/concepts/SAL-CN-7-plan.md`, `docs/salon/concepts/SAL-CN-8-plan-step.md`, `docs/salon/manual/commands.md`, `docs/salon/manual/page.md`, `docs/salon/manual/server.md`, `docs/salon/styles/layout.md`
  - Same file: `SAL-PL-88e` and `SAL-PL-88f` change `PlanRun.cs`, `page.md` and `server.md` for a Specialist's request.
  - Same file: `SAL-PL-89q` may change files under `src/Salon.Host/` to make `salon status` faster, not a plan's moves.
  - Same file: `SAL-PL-85m` and `SAL-PL-86w` change what `commands.md` says of `salon measure` and `abort`, not of a plan's steps.
  - Same file: `SAL-PL-86p`, `SAL-PL-86s`, `SAL-PL-79j` and `SAL-PL-79m` change the server, the page and its documents for forks, a Specialist's wait, the phone web app and notices. In `layout.md` they change other parts than the toolbar's acts.
- [x] [[h]] {after g; gate} **Mend, retry and drop.** The person merges the tie from a mend to its
  step, the step's return to be tried again, and Drop step.
  - Read: account of SAL-PL-90e
  - Read: account of SAL-PL-90f
  - Read: account of SAL-PL-90g
- [ ] [[j]] {after h; human} **Try failing a step on your phone.** Install the build and start the server
  again. On the next `human` step you try from your phone, press Fail step when something is wrong, and
  see that the Desk answers, that the Desk's proposal names the step and that the step comes back after
  the merge. Where no step is waiting, fail this step with a note that says it is a test, then mark this
  step done. A
  fault found in this trial is reported with Fail step on this step. Where Fail step itself is what does
  not work, say so to the Desk in conversation.
