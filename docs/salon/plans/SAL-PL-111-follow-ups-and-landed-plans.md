# Follow-ups get a place of their own and a landed plan leaves the plane

Work that only needs trying or measuring is kept as a follow-up in one place on the page. A plan
whose last gate has landed leaves the plane, and small work is proposed as a task. The person,
2026-12-29: "We should avoid plans that are just a single automated step, a gate, and then a
human follow-up. This could just be a task. A better method for tracking human follow-ups and
long-running measurement criteria is needed - plans that are completed and merged and just
needing verification should not stay on the plane."

Territory: src/**, tests/**, docs/salon/manual/**, docs/salon/styles/layout.md, docs/salon/concepts/**, docs/salon/README.md, AGENTS.md

Display title: Follow-ups and landed plans

Icon: 🪃

Specialist: friction

## What is there already

- `SpecialistRoom.ProposePlan` (`src/Salon.Engine/SpecialistRoom.cs`) refuses every workflow but
  `plan`, and `src/Salon.Core/Texts/specialist.md` says "You propose no workflow but `plan`". A
  Desk's proposal carries a list of the paths the task must write, which
  `DeskRoom.CheckWrites` (`src/Salon.Engine/DeskRoom.cs`) checks. A Specialist's proposal carries
  none.
- `WaitRule.Counted` (`src/Salon.Core/WaitRule.cs`) counts one for each waiting node of the kinds
  Task, Desk, Specialist, Plan and PlanStep. `PhoneNotices`, `Sidebar.razor` and `Plane.razor`
  count by it.
- A task has nothing like a plan's `human` step. `src/Salon.Core/Texts/plan.md` sends every
  proof that needs the person to use the work to a `human` step after the gate.
- `plan.md` says what to do with work too large for one plan, and nothing about work of one step.
  `review-plan.md` has no finding for a plan too small to be one. `plan-first.md` and
  `docs/salon/manual/workflows.md` say when the Desk proposes a plan first.
- `WorldView` (`src/Salon.Core/WorldView.cs`) sets a plan's `Live` until the plan is finished or
  declined, and `WorldView.Stays` keeps a plan that is live, waits on the person, holds
  something that does, has a problem or holds a task that stays. `docs/salon/styles/layout.md`
  states the same rule.
- A plan is landed once its last gate has landed (`HumanSteps.HasLanded`,
  `src/Salon.Core/PlanRun.cs`) and finished once no `human` step is left
  (`src/Salon.Core/PlanView.cs`). `ArchiveDialog.razor` lists the plans and tasks that do not
  stay.
- Eleven `human` steps are open on plans that no longer run: SAL-PL-79p, SAL-PL-79s,
  SAL-PL-79v, SAL-PL-83g, SAL-PL-92e, SAL-PL-92m, SAL-PL-93c, SAL-PL-93f, SAL-PL-96h,
  SAL-PL-98j and SAL-PL-106c. Four of the eleven wait on a gate that is not the last gate of their
  plan: SAL-PL-79s on SAL-PL-79r, SAL-PL-79v on SAL-PL-79u, SAL-PL-92e on SAL-PL-92d and
  SAL-PL-93c on SAL-PL-93b.
- No field holds a due date. SAL-PL-83g is a measurement due a week after a landing, and reads as
  the person's turn from the first day.
- `PhoneNotices` (`src/Salon.Host/PhoneNotices.cs`) sends a notice for a `human` step whose turn
  has come.
- A failed `human` step is told to the repository's Desk (`src/Salon.Engine/DeskRoom.cs`), a
  merged mend is recorded in the plan's log as `stepMended`, and `WorldView` puts a mend task
  inside the node of its plan.

## Decided

The request, 2026-12-29:

- "A follow-up is a thing of its own." It says what to try or measure, which work it follows, how
  to tell good from bad and, for a measurement, when it is due. "It outlives its task or plan."
- "A task can leave a follow-up", as a plan can.
- "A plan whose last gate has landed leaves the plane", with its follow-ups kept, and is found in
  the Archive like other ended plans.
- "Follow-ups are in one place" on the page, where the person sees those ready, not yet due and
  failed. "One not yet due does not count as waiting on the person."
- "What a `human` step can do now is kept": done with a note, failed with a note, dropped, the
  Desk told of a failure and able to propose a mend, "Mended, try again", and the line saying
  whether the running build holds the work.
- "One building step, a gate and a follow-up is a task." The Desk, Specialists and planners are
  told so, and the plan's reviewer finds it where it was missed.
- "A Specialist can put a task to the person" in a workflow other than `plan`, approved as a plan
  proposal is.
- "Only the person marks a follow-up done, failed or dropped. No agent gets a tool for it."
- "A person may still ask for a plan for small work and get one."

- **Choice 108 of SAL-TK-1146: Where follow-ups are shown.** The person, 2026-12-29: "A fixture
  in the plane as option A sounds reasonable, but shouldn't pollute the specialist ring. Consider
  something on the far outside, perhaps gravitating towards the top edge. Consider also viewing in
  List, and a flexible seam for other view modes." Option A was a Follow-ups control with a count
  of ready and failed ones, which opens a dialog with Ready, Not yet due and Failed, and the same
  group in the list view.
- **Choice 109 of SAL-TK-1146: What a follow-up is in the records.** The person, 2026-12-29: "I'd
  prefer consistency between task and plan follow-ups, but we should perhaps be able to do
  something backwards compatible to prevent the need for migration - this can just effect how
  things are done in future."
- **Choice 110 of SAL-TK-1146: How a task gets a follow-up.** The person, 2026-12-29, took "Its
  author records it": a tool, `leave_follow_up`, for the author of a task that belongs to no plan,
  which takes what to try or measure, how to tell good from bad and days until due. A brief can
  ask for one. The person sees the follow-up at the merge gate, and it is kept only if the task
  merges.
- **Choice 111 of SAL-TK-1146: A planner whose work is one step.** The person, 2026-12-29, took
  "Stop early with a task's brief": the Desk and Specialists are told to propose such work as a
  task. A planner that still gets such work writes nothing and calls `cannot_do` with the brief.
  The Desk or the person puts the brief up as a task, and the person declines the planning task.

## The author's choices

- In a landed plan every open `human` step or part is a follow-up, and while a plan runs a
  `human` step that a step or choice waits on stays a step. A rule that looked only for steps
  after the last gate would leave SAL-PL-79s, SAL-PL-79v, SAL-PL-92e and SAL-PL-93c, which wait on
  earlier gates, holding their plans.
- A measurement says when it is due in days counted from the landing of the work it follows.
  A follow-up not yet due is not counted as waiting and sends no phone notice. A follow-up that
  is ready counts and sends a notice, as a `human` step does now.
- The due date and the reminder are built here. Measuring by salon or by an agent is left for
  later work.
- A failed follow-up does not hold its landed plan on the plane. The failure is counted where
  follow-ups are shown, and the Desk is still told. A mend task that runs holds its plan there
  while the task runs, by the rule `WorldView.Stays` already has for a task that stays.
- A Specialist's proposal of a task is not bound by the Specialist's grant, as a plan proposal is
  not, because the person decides the proposal. The person is shown the workflow and any rights,
  as on a Desk's proposal.
- `review-plan.md` gets a finding for a plan of one building step, a gate and at most a
  follow-up, unless the person asked for a plan.
- One kind of record, `SAL-FU-<n>`, holds every follow-up made after this plan lands, from a task
  or from a plan. An open `human` step of a landed plan is not migrated: it keeps its address and
  `salon plan done|fail|drop`, and is shown beside the records as a follow-up. This reads the
  person's answer to choice 109 as consistency for new work and no migration of old.
- A record is one file, `docs/salon/follow-ups/SAL-FU-<n>.md`, and each mark on it is a commit on
  the repository's branch. A plan's log is ignored by git and cannot hold the marks of a task's
  follow-up. Agents may not write the folder.
- A record is moved with `salon followup list|done|fail|drop`, the commands the person was shown
  under choice 109. `drop` is offered only where a failure stands, as for a `human` step.
- A new plan writes a follow-up as a line under "Steps" that has a letter, a title, what to try
  and the mark `follow-up`, written `{after c; follow-up}`. An indented `- Tell:` item says how to
  tell good from bad and, for a measurement, a `- Due:` item gives a number of days. No task does
  the line, and nothing waits on the line. The landing of the plan's last gate writes the record.
  Work that needs a trial's verdict is still a `human` step.
- The follow-ups control stands outside every circle of a repository, at the top, and is no part
  of the doughnut. The control is a node of the world model (`src/Salon.Core/WorldView.cs`), so
  another view draws the control from the same node. Every repository has the control, as every
  repository has the Archive control.
- A row of the follow-ups dialog selects the follow-up, and the column shows the follow-up with
  its acts in the toolbar, as `layout.md` asks of every act.
- The control stands between a repository's circle and the repository's name. `layout.md`, "The
  plane", puts the name over the circle and cuts it or leaves it out rather than let it lie on
  anything, so a control in the name's place would cost the name on a phone.
- A task's follow-up is read at the gate in the Step tab of the gate step. `layout.md`, "A task's
  body", puts each thing in one tab and keeps what stands above the tabs to the head, the toolbar,
  the facts and what needs the person.
- None of the eleven open steps has a due date, so each shows as ready, SAL-PL-83g among them.
- The Specialist's `propose_plan` becomes the Desk's tool `propose_task`, which takes from a
  Specialist any workflow that a Desk may propose by name. The grant does not bound
  `propose_task`. A Specialist gives the list of paths that a Desk gives, because the check of
  the list keeps a task from starting where it cannot write what it must. Assembled steps, a
  plan's steps and the rewrite of a plan stay the Desk's.
- Each follow-up is a node of the world model under its repository's follow-ups node, so that a
  follow-up can be selected and is counted once.
- No test can show what a planner does when given work of one step, because a model decides.
  SAL-PL-111p is where the person tries the planner.
- The order follows the request: landed plans leave the plane first, then follow-ups from tasks
  and plans, then the change to what is proposed as a task.

## Steps

- [x] [[a]] {by SAL-TK-1151; large} **Landed plans leave; follow-ups listed.** A new pure `src/Salon.Core/FollowUps.cs` defines a follow-up: its address, title, text, what it follows, its failures and mend, and whether it is ready, not yet due or failed. This step fills the list from the open `human` steps and parts of landed plans, which `HumanSteps.Unticked` (`src/Salon.Core/PlanRun.cs`) already gives. A standing failure with no mend is failed. A mended one is ready and says "Mended, try again". `WorldView` (`src/Salon.Core/WorldView.cs`) gives each repository a follow-ups node, always, and under it a node of a new kind for each follow-up. The node of a ready or failed follow-up waits on the person. `WaitRule.Counted` (`src/Salon.Core/WaitRule.cs`) counts each such node and never the follow-ups node, so that the sidebar, the plane and the phone notices count each follow-up once. A landed plan is no longer `Live`, and `WaitRule.Step` no longer makes a step of a landed plan wait. The follow-ups of a landed plan make neither the plan nor anything in the plan wait or stay. A plan with a mend task that runs or waits still stays, because `WorldView.Stays` keeps what holds a task that stays. A `human` step of a plan that is not landed is unchanged, and so is every wait by another plan. `PlanView`, the Desk's status and `PhoneNotices` (`src/Salon.Host/PhoneNotices.cs`) follow the same rule, so that one follow-up is counted and notified once. The step writes the concept of a follow-up, whose address comes from `request_address`, lists the concept in `docs/salon/README.md`, and updates `SAL-CN-7-plan.md` ("Human steps and landing"), the rule in `docs/salon/styles/layout.md` on which plans stay, and what "Notices when something waits" in `docs/salon/manual/server.md` says of a landed plan's steps. Tests copy `tests/Salon.Core.Tests/WorldViewTests.cs`. They catch a landed plan that stays only for an untried step, a follow-up lost from the list, a plan that leaves while its mend runs, a follow-up counted twice, and a wait by another plan that changes.
  - Files: `src/Salon.Core/FollowUps.cs`, `src/Salon.Core/WorldView.cs`, `src/Salon.Core/WaitRule.cs`, `src/Salon.Core/PlanView.cs`, `src/Salon.Engine/**`, `src/Salon.Host/**`, `tests/**`, `docs/salon/concepts/**`, `docs/salon/README.md`, `docs/salon/styles/layout.md`, `docs/salon/manual/server.md`
  - Same file: this step changes which plans stay and adds the follow-up list. The open steps of other plans that list these files change offers, merge queues, pictures, sampling, hand-over and submodules, so a merge settles neighbouring edits.
- [x] [[b]] {after a, SAL-PL-103c, SAL-PL-107c; by SAL-TK-1233; large} **Follow-ups control, dialog and column.** The plane draws the node of SAL-PL-111a outside every circle of its repository, at the top, with the count of ready and failed follow-ups, and not in the doughnut. The control stands between the circle and the repository's name. The name moves up to stand over the control, and is never cut shorter or left out to make room for the control. A view put on a repository holds both. A ready or failed follow-up waits on the person, so `docs/salon/styles/layout.md`, "The page", asks for a sign on a mark, a count on the repository and a group in the list, and allows no separate inbox. The sign is on the follow-ups control, since a landed plan has no mark at the top, and the plane draws no mark for the node of each follow-up. The repository's count, a group of the list and what waits in the repository's column (`World/WorldColumn.razor`) include the follow-up. The dialog opens from that one mark and holds follow-ups only, and the step says so beside the rule in "The page". `src/Salon.UI/Plane/PlaneLayout.cs` gives the control its place, at least 24 pixels every way where a repository is fitted to a window 390 wide, and links and labels keep off the control. Pressing the control opens a dialog like `ArchiveDialog.razor` with Ready, Not yet due and Failed. A group with nothing is left out. The list (`World/Outline.razor`) draws the same node with the same three groups. A row of either selects the follow-up, and the column shows what it follows, its text, its failures, its mend with the mend task, and the line saying whether the running build holds the work. The toolbar offers Complete step, Fail step and Drop step for a plan's `human` step, as `src/Salon.UI/Acts.cs` does now. The Desk's offer of Complete step from SAL-PL-103b still works. The Archive dialog lists landed plans. A landed plan that stays on the plane because a mend task runs is also listed with the plans under way in the list (`GroupOf` in `src/Salon.UI/WorldSession.cs`) and in the Desk's column (`World/WorldColumn.razor`), and not in the folded history, until the mend ends. At 640 pixels and below the dialog is one thing that lies over the page, with its own place in the history, as the Archive dialog has. The step writes these rules in `docs/salon/styles/layout.md` under "The page", "The plane", "The list" and "Width", and changes there the line of "The plane" on a repository's name over its circle. In `docs/salon/manual/page.md` the step describes the new place and updates "Finished work leaves the plane" and what the manual says a landed plan shows for its steps. There and in `docs/salon/concepts/SAL-CN-3-escalation.md` the step says that a failed step of a landed plan waits on the person as a follow-up from the failure on, also while a mend is proposed or under way. A scene in `src/Salon.Mock/Scenes.cs` shows ready, failed and mended follow-ups, and the author looks at the scene at desk width and at 390. Tests copy the Archive dialog's tests and `tests/Salon.UI.Tests/PlaneLayoutTests.cs`. They catch a follow-up that cannot be reached on the plane or in the list, a move made on the wrong step, a control that lies on another mark, and a landed plan folded away while its mend runs.
  - Files: `src/Salon.UI/**`, `src/Salon.Mock/**`, `tests/Salon.UI.Tests/**`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`, `docs/salon/concepts/SAL-CN-3-escalation.md`
  - Same file: the open steps of other plans that list these files and that this step does not wait on draw pictures, merge queues, sampling, hand-over and proposal links, none of which is the follow-ups control. In the escalation concept this step changes only what is said of a failed step of a landed plan.
- [x] [[c]] {after q; gate} **Land follow-ups off the plane.** Judge from the two accounts whether a landed plan leaves the plane unless a mend runs, whether every open `human` step of a landed plan is found in the follow-ups dialog with its notes, and whether the control keeps clear of the doughnut at both widths.
  - Read: account of SAL-PL-111a
  - Read: account of SAL-PL-111b
- [ ] [[d]] {after c; human} **Check the eleven steps on salon.** On the installed build, open the plane of the repository `salon` on the computer and on the phone. No plan should stand there only because a trial is left. Each of the eleven steps named under "What is there already" that is still open should be in the follow-ups dialog with its text and notes. On the phone, open the dialog and go back: the dialog should close and the plane stay. Say whether the control is where you want it, and whether the phone sent a second notice for a step it had already told you of.
- [x] [[e]] {after c; by SAL-TK-1260; large} **Follow-up records and commands.** A follow-up record is `docs/salon/follow-ups/SAL-FU-<n>.md`: a title, the task or plan it follows, the commits of the work, what to try or measure, how to tell good from bad, the days until due, and its marks with their notes. Salon's allocator (`src/Salon.Engine/Catalogue.cs`) gives the addresses of the new kind `FU`. `Policy.BuiltInProtectedPaths` (`src/Salon.Core/SalonConfig.cs`) gains the folder. `salon followup list|done|fail|drop <address>` reads and marks a record. Each mark is one commit on the repository's branch and is refused where `salon plan done` would be refused for that reason: no repository's branch checked out, a mark already there, `fail` or `drop` without a note, and `drop` with no standing failure. No agent gets a tool for a mark. The page's Complete step, Fail step and Drop step make the same marks on a record, also from a paired device. A record is not yet due until its days have passed since the commit that brought its work to the repository's branch, by the clock that the caller passes in. A follow-up not yet due is not counted and sends no phone notice. A follow-up that comes due is counted and notified without any file having changed. The records join the list of SAL-PL-111a, and the scene of SAL-PL-111b gains one not yet due. The step updates the follow-up concept, `SAL-CN-1-address.md` ("The shortcode", which lists the kinds of address), `docs/salon/manual/commands.md`, `docs/salon/manual/server.md` ("Notices when something waits" and the marks a paired device may make under "What the reach port does"), `docs/salon/manual/page.md` (the acts on a record) and the line of `AGENTS.md` on what agents never write. Tests copy `tests/Salon.Engine.Tests/PlanMovesTests.cs`. They catch a follow-up counted before its due date or not counted after, a mark lost on a restart, a refused mark that commits, and an agent's change to the folder that lands.
  - Files: `src/Salon.Core/**`, `src/Salon.Engine/**`, `src/Salon.Cli/**`, `src/Salon.Host/**`, `src/Salon.UI/**`, `src/Salon.Mock/**`, `tests/**`, `docs/salon/concepts/**`, `docs/salon/manual/commands.md`, `docs/salon/manual/server.md`, `docs/salon/manual/page.md`, `AGENTS.md`
  - Same file: this step adds a record and its commands. The open steps of other plans that list these files change other records and moves, so a merge settles neighbouring edits.
- [x] [[f]] {after e; by SAL-TK-1266} **Failed records reach the Desk.** A standing failure of a record is told to the repository's Desk and waits on the person, as a failed `human` step does in `DeskRoom` (`src/Salon.Engine/DeskRoom.cs`). The Desk may propose a task that mends the failure, giving the record's address as the `mends` of `propose_task`, and the description of `mends` in `src/Salon.Tools.Mcp/McpToolServer.cs` says that `mends` takes a record's address as well as a step's. The failure is mended once that task is merged into the repository's branch. The record then names the task and commit, is ready again and says "Mended, try again", and keeps every note. A new failure after a mend is told to the Desk with the earlier notes. The follow-up's column shows the mend task while the task runs, also where the plan that the record follows has left the plane. The build line of `src/Salon.Engine/BuildWork.cs` is said of a record, from the record's commits and its mend, on the page and in `salon followup list`. The step updates `SAL-CN-3-escalation.md`, the follow-up concept, `desk.md`, "The Desk" in `docs/salon/manual/server.md`, and in `docs/salon/manual/page.md` what the manual says of a failed step, a Desk's proposal to mend one, a mended step, the build line and dropping a failed step. Tests copy `tests/Salon.Engine.Tests/StepMendTests.cs`. They catch a failure the Desk is never told of, a mend that leaves the follow-up failed, and a build said to hold work that it does not hold.
  - Files: `src/Salon.Core/**`, `src/Salon.Engine/**`, `src/Salon.Tools.Mcp/McpToolServer.cs`, `src/Salon.Cli/**`, `src/Salon.Host/**`, `src/Salon.UI/**`, `tests/**`, `docs/salon/concepts/**`, `docs/salon/manual/commands.md`, `docs/salon/manual/server.md`, `docs/salon/manual/page.md`
  - Same file: this step adds the mend of a record. The open steps of other plans that list these files change other things of the Desk and the engine, so a merge settles neighbouring edits.
- [x] [[g]] {after f; by SAL-TK-1268; large} **A task leaves a follow-up.** A tool `leave_follow_up` in `src/Salon.Tools.Mcp/McpToolServer.cs` takes a title, what to try or measure, how to tell good from bad and optionally days until due. The tool is offered to an author step of a task that belongs to no plan, and is refused to every other agent. A later call replaces an earlier one. The task's log keeps the follow-up, and the merge gate on the page and in `salon` shows the follow-up before the person approves. On the page the follow-up stands in the Step tab of the task's gate step, above the check steps and in no other tab, as `docs/salon/styles/layout.md`, "A task's body", asks: each thing is in one tab, and only the head, the toolbar, the facts and what needs the person stand above the tabs. Where that Step tab draws the approval summary of SAL-PL-102f, the follow-up stands below the summary and is no part of the summary. The step adds the follow-up's place to "A task's body". The record of SAL-PL-111e reaches the repository's branch only with the task's merge. A task declined or not merged leaves no record. The author's prompt says that a brief may ask for a follow-up. The step updates `SAL-CN-10-gate.md`, the follow-up concept, `docs/salon/manual/workflows.md`, `docs/salon/manual/commands.md` and `docs/salon/manual/page.md`. Tests copy `tests/Salon.Core.Tests/DescribeChangeTests.cs` for the tool and `tests/Salon.Engine.Tests/MergeBackTests.cs` for the merge. They catch a record left by a task that did not merge and a follow-up that the gate does not show. One test merges a task with a follow-up and then fails, mends and completes the follow-up.
  - Files: `src/Salon.Core/**`, `src/Salon.Engine/**`, `src/Salon.Tools.Mcp/McpToolServer.cs`, `src/Salon.Cli/**`, `src/Salon.Host/**`, `src/Salon.UI/**`, `tests/**`, `docs/salon/concepts/**`, `docs/salon/manual/workflows.md`, `docs/salon/manual/commands.md`, `docs/salon/manual/page.md`, `docs/salon/styles/layout.md`
  - Same file: this step adds one tool and what a merge carries. The open steps of other plans that list these files add other tools and change other parts of a merge, so a merge settles neighbouring edits.
- [x] [[h]] {after g; by SAL-TK-1272; large} **Landing writes follow-up records.** A `human` step that comes after the plan's last gate, and that no step, choice or plan waits on, is a follow-up. `src/Salon.Core/Plans.cs` works that out from the waits, and there is no `follow-up` mark. This takes the place of the author's choice that begins "A new plan writes a follow-up as a line under "Steps"". An indented `- Tell:` item of the step says how to tell good from bad, and for a measurement a `- Due:` item gives a number of days. The plan check refuses a follow-up with no `Tell:` item, and refuses `Tell:` and `Due:` on any other step. Where another plan's step waits on a step that has `Tell:`, the plan that has the wait is refused. Until the landing a follow-up is a step like any `human` step, and is shown as one. The landing of the last gate writes one record of SAL-PL-111e for each follow-up and ticks the step, in the landing's own commits. A record keeps no wait, so where the step also comes after something not done at the landing, the record's text names it. A reverted landing takes the records back and unticks the steps. The plan then finishes, unless another `human` step of it is open, such as one that another step waits on or one after an earlier gate. Such a step stays a step, and is listed after the landing as SAL-PL-111a lists it. A plan approved before this step keeps its `human` steps as they are: the check does not refuse them for want of `Tell:`, in a landing or in a change to the plan, and the landing writes no record for a step without `Tell:`. `src/Salon.Core/Texts/plan.md` tells a planner which `human` step is a follow-up and to give it `Tell:` and, for a measurement, `Due:`. `owner-tool-propose-change.md` there says the same for a step that a change adds. `review-plan.md` gets the matching finding: a `Tell:` that does not say how to tell good from bad, or a measurement with no `Due:`. The step updates `SAL-CN-7-plan.md`, `SAL-CN-8-plan-step.md`, the follow-up concept and the rule in `SAL-CN-10-gate.md` ("Rules") that sends every proof needing the person to use the work to a `human` step, so that the rule says when such a step is a follow-up. Tests copy the plan check's tests and the landing tests of `tests/Salon.Engine.Tests/`. They catch a follow-up without `Tell:` that passes the check, `Tell:` on a step that something waits on, a landing that loses a follow-up or lists it twice, a revert that leaves a record, a landed plan that does not finish, and a plan approved before this step that is refused or gets a record.
  - Files: `src/Salon.Core/**`, `src/Salon.Engine/**`, `src/Salon.Cli/**`, `src/Salon.UI/**`, `tests/**`, `docs/salon/concepts/**`
  - Same file: this step adds two items to a `human` step of a plan and one write to a landing. The open steps of other plans that list these files change other lines and other parts of a landing, so a merge settles neighbouring edits.
- [x] [[j]] {after h; gate} **Land follow-ups from tasks and plans.** Judge from the four accounts whether a task and a new plan leave the same kind of record, whether a record can be done, failed, mended and dropped by the person alone, and whether one not yet due waits on nobody.
  - Read: account of SAL-PL-111e
  - Read: account of SAL-PL-111f
  - Read: account of SAL-PL-111g
  - Read: account of SAL-PL-111h
- [x] [[k]] {after j; by SAL-TK-1282} **A Specialist proposes any task.** The Desk's tool `propose_task` replaces `propose_plan` for a Specialist (`src/Salon.Core/SpecialistAgent.cs`, `SpecialistRoom.ProposePlan` in `src/Salon.Engine/SpecialistRoom.cs`, `src/Salon.Tools.Mcp/McpToolServer.cs`). The tool takes from a Specialist a name, a brief, a line of why, optionally a budget, the name of any workflow that a Desk may propose, bound by `DeskRoom.BindNamed`, and the list of paths the task must write. Salon checks the list as `DeskRoom.CheckWrites` checks a Desk's, and keeps the list with the proposal. A proposal that names no workflow is a `plan` proposal, as now. Assembled steps, a plan's steps and the rewrite of a plan are refused to a Specialist. The grant does not bound the tool, and `start_task` stays bound by the grant. A task that starts from the proposal is dispatched by the Specialist and is not the Specialist's own task, as a proposed planning task is now. The person sees the proposal as a pending item in the Specialist's conversation in the command bar, with its workflow and any rights as on a Desk's proposal, and approval starts that task. The column draws no proposal. The step changes the line of `docs/salon/styles/layout.md`, "Where each thing is read and answered", that gives a Specialist's conversation only its questions and forks, so that the line names its proposals too. The line that makes a plan the Specialist's is added only to a `plan` proposal. The Specialist is told whether the person approved, changed or declined, and the address of a task that started. A proposal recorded before this step still reads and can still be answered. The step updates `specialist.md` and the refusals that name `propose_plan` (`src/Salon.Core/PlanRequests.cs`, `src/Salon.Engine/PlanRequests.cs`). In `docs/salon/manual/server.md` the step updates "A Specialist proposes a plan" and every other place that names `propose_plan`: the sentence that a Specialist's proposal gives no list of paths, the list of a Specialist's tools, and "A Specialist asks for a change". Tests copy `tests/Salon.Engine.Tests/SpecialistProposalTests.cs`, such as `An_approved_proposal_starts_the_plan_task_with_the_line_and_the_specialist_is_told`. The test there that a proposal of another workflow is refused goes with the refusal. The new tests catch an approved ordinary task that does not start, or starts in another workflow or with rights the person did not see.
  - Files: `src/Salon.Core/**`, `src/Salon.Engine/**`, `src/Salon.Tools.Mcp/McpToolServer.cs`, `src/Salon.UI/**`, `tests/**`, `docs/salon/manual/server.md`, `docs/salon/styles/layout.md`
  - Same file: this step widens one tool of a Specialist. The open steps of other plans that list these files give Specialists samples, recorded waits and hand-overs and add links to proposals, so a merge settles neighbouring edits.
- [x] [[m]] {after k; by SAL-TK-1283; small} **Agents propose small work as a task.** The texts `plan-first.md`, `desk.md`, `specialist.md` and `owner-tool-propose-change.md` in `src/Salon.Core/Texts/` say that one building step, a gate and at most a follow-up is a task, which leaves a follow-up where one is needed, unless the person asked for a plan. `plan.md` says that a planner who finds its work is such a task writes no plan and calls `cannot_do`, with the task's brief in the reason, within the 2000 characters of `CannotDo.LongestReason`, and that the Desk or the person puts the brief up as a task. `review-plan.md` has a finding for a plan of that shape where the person did not ask for a plan. The step adds the same rule to `docs/salon/manual/workflows.md`, in the passage that says when the Desk proposes the `plan` workflow first, and to `docs/salon/concepts/SAL-CN-7-plan.md`. `tests/Salon.Core.Tests/TextRulesTests.cs` passes, and no test restates the words.
  - Files: `src/Salon.Core/Texts/**`, `docs/salon/concepts/SAL-CN-7-plan.md`, `docs/salon/manual/workflows.md`
  - Same file: this step adds the rule on small work to the texts. The open steps of other plans that list these files add other rules, so a merge settles neighbouring edits.
- [x] [[q]] {after b; by SAL-TK-1247} **Un-grey a landed plan while it mends.** In the list, a landed plan whose mend has not ended stands under Active, but its row is still faded and in italics like an ended plan. Draw its row as that of a plan under way, by the same rule that puts it under Active. Every other ended plan keeps its look. A test covers both.
  - Files: `src/Salon.UI/World/Outline.razor`, `tests/Salon.UI.Tests/PlanOutlineTests.cs`
  - Same file: this step changes only when a plan's row in the list is drawn as ended. The open steps of other plans that list these files do not change that rule, so a merge settles neighbouring edits.
- [x] [[r]] {after m; by SAL-TK-1285; small} **Fit evals and cannot_do to small work.** The review cases `src/Salon.Eval/Cases/review/keys.case.json` and `src/Salon.Eval/Cases/review/report.case.json` each hold a plan of one building step and a gate, which `src/Salon.Core/Texts/review-plan.md` now faults unless the person asked for a plan. The `description` of each case says plainly that the person wants a plan although the work is small, so that the planted fault is again the only fault. The plan document of each case, and its copy in the case's `change.diff`, change only where the new words of the request would otherwise make a second fault. The planted faults and the `faulty` lists stay. In `src/Salon.Tools.Mcp/McpToolServer.cs` the description of the `reason` argument of `cannot_do` also says that a planner whose work is a task gives the task's brief there, as `src/Salon.Core/Texts/plan.md` tells the planner.
  - Files: `src/Salon.Eval/Cases/review/keys.case.json`, `src/Salon.Eval/Cases/review/report.case.json`, `src/Salon.Eval/Cases/review/keys/**`, `src/Salon.Eval/Cases/review/report/**`, `src/Salon.Tools.Mcp/McpToolServer.cs`
  - Same file: this step changes one argument's description in `McpToolServer.cs`. The open steps of other plans that list the file change other tools, so a merge settles neighbouring edits.
- [x] [[n]] {after r; gate} **Land small work proposed as a task.** Judge from the accounts and the added lines whether a Specialist can put an ordinary task to you, and whether the Desk, Specialists, planners and reviewers are told that one step is a task and that you may still ask for a plan.
  - Read: account of SAL-PL-111k
  - Read: account of SAL-PL-111m
  - Read: account of SAL-PL-111r
  - Read: added lines holding `cannot_do`
- [ ] [[p]] {after n; human} **Try a follow-up and a one-step plan.** On the installed build, ask a Desk for a small task that leaves a follow-up, merge the task, fail the follow-up, approve the mend the Desk proposes, and complete the follow-up. Then ask for work of one step without asking for a plan, and give a planning task such work. Say whether a task's brief came back and no plan of one step.
