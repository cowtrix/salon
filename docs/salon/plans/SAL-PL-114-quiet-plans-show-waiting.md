# Plans, steps and tasks show waiting when nothing is happening

The page and `salon status` are to say "running" only where something is happening now. The person,
in feedback 23 (as the request of SAL-TK-1174 quotes it, read 2026-12-31): "When a plan is stopped
waiting for a dependency or a gate, it should not show as "running" but in a variation of pause
state. Running state should be "something is actively happening in here", not just "this is
executing, even if its just waiting"."

Territory: src/**, tests/**, docs/salon/concepts/**, docs/salon/styles/layout.md, docs/salon/styles/language.md, docs/salon/styles/visual.md, docs/salon/manual/page.md, docs/salon/manual/commands.md

Icon: 💤

## What is there already

- `src/Salon.Core/WorldView.cs` gives a plan's node `NodeState.Running` whenever the plan runs,
  which means approved, not declined and not landed. `Wait` is a badge beside that state.
- `PlanActivity.Of` in `src/Salon.Core/PlanDoing.cs` already says why a plan is quiet.
  `PlanDoing.Wait` is null where the kind is `Stopped`, so a plan at a gate shows "running" with
  no `Wait` badge and no cause. Such a plan does show "waiting inside", because `WaitRule.Inside`
  marks the plan that holds a step at a gate. With a task under way, `PlanActivity.Of` mostly says
  nothing, even where no task of the plan is being driven.
- `WaitRule.Task` counts an escalated task, or one stopped for budget, as waiting on the person,
  whoever holds the matter. `SAL-CN-3-escalation.md` sends what of a plan waits above its tasks,
  a used-up budget of the plan too, to the plan's owner, then the Desk, then the person, and a
  Specialist's task to the Specialist on the way. `PlanEscalationView.With` in
  `src/Salon.Core/PlanView.cs` says who holds the matter.
- A stalled task reads "stalled", and so does a plan's step with a stalled task and none driven. A
  step whose tasks are all paused reads Paused (`OfStep` in `WorldView`).
- `StateOf` in `src/Salon.Core/PlanView.cs` makes a gate's step Running while its landing's checks
  run or wait their turn, and while its landing is approved, a refused one included
  (`docs/salon/concepts/SAL-CN-10-gate.md`, "Rules"). A gate with its landing shown and not
  approved is `AtGate`.
- `WaitOf` in `src/Salon.Core/WorldView.cs` makes a link into a plan's step `Live` where the step
  is Running or at its gate, and `WorldSession.StateName(LinkState)` says `Live` as "running".
- A plan's step is Running while its only task sits at a gate or waits. A task queued to start has
  `TaskOutcome.Running`, shows Running with a "waiting to start" badge, and stands under "Running"
  in `src/Salon.UI/World/Outline.razor`.
- `NodeState.Waiting` is shown as "not started". `Paused` and `Pausing` mean a person's pause
  (`docs/salon/concepts/SAL-CN-15-pause.md`).
- `PlanStepState.Waiting`, a step not yet begun, is said as "waiting"
  (`WorldSession.StepStateName`). `PlanStepState.Held` is said as "held by a gate".
- `WaitRule.Counted` in `src/Salon.Core/WaitRule.cs` counts a node by `WorldNode.WaitsOnHuman`
  alone, not by its state.
- `SAL-PL-105d` gives plans and tasks in a merge queue the state "Waiting to merge". The board
  says that `SAL-PL-105` landed at its gate `e` (post 373, 2026-12-30). This task's branch holds no
  merge queue code.
- Only the Host and the CLI know whether a plan's owner is taking a turn:
  `src/Salon.Host/OpenTurns.cs`. `src/Salon.Cli/StatusCommand.cs` reads turns only when something
  is paused.
- `src/Salon.UI/Plane/PlaneLayout.cs` gives a plan's owner its room only where the plan is Running.
  `src/Salon.Host/DeskFeed.cs` takes a live plan whose state is not `AwaitingHuman` to have an
  owner. `AwaitingHuman` on a plan is named "not approved" by `WorldSession`.
- The cause is said twice today: a state badge and a `Wait` badge in the list and in a Desk's Plans
  tab, "running, Waits on a plan" in the state row of `src/Salon.UI/NodeTips.cs`, and the plan
  column's state badge above `src/Salon.UI/Components/PlanDoingLine.razor`.

## Decided

- The person, in feedback 23 (as the request quotes it, read 2026-12-31): "When a plan is stopped
  waiting for a dependency or a gate, it should not show as "running" but in a variation of pause
  state. Running state should be "something is actively happening in here"."
- **Choice 118 of SAL-TK-1174: The word and the cause.** The person, 2026-12-31, took option a:
  ""waiting", then the cause: "waiting: another plan", "waiting: a free place", "waiting: checks
  due"." The option says too: "A step not begun still says "not started"."
- **Choice 119 of SAL-TK-1174: The sign and colour.** The person, 2026-12-31, took option a: "A
  hollow square: paused's square in outline, in the paused colour."
- **Choice 120 of SAL-TK-1174: Waits that only you can end.** The person, 2026-12-31, took option
  a: ""waiting on you", with salon's amber person sign. The new paused-like state is only for waits
  on something else."

## The author's choices

**Which state comes first.** A pause of the node itself, then work that is happening, then a wait
on the person, then a wait on something else.

**What counts as happening.** A plan is running only where at least one of these holds:

- a check of the plan's branch is running;
- a task of the plan is being driven: not queued to start, not stalled, not asking, and not stopped
  at a gate, an escalation or a limit;
- a merge is being made, which includes an approved landing that salon is about to merge (`Merge
  pending`), because no one else is waited for;
- the plan's owner is taking a turn.

Everything else is quiet. Each cause of `PlanActivity.Of` therefore reads as follows. "Checking"
and "running" are both work.

| Cause | The plan reads |
|---|---|
| Checks running | checking |
| Checks waiting their turn | waiting: a check's turn |
| Checks due, for a landing too | waiting: checks due |
| Tasks under way, a mend among them | running if one is driven, else by "Tasks that are all stopped" below |
| Branch conflict, failed check, budget used up, landing sent back: a matter that goes up | waiting: the owner, then waiting: the Desk, by who holds it; waiting on you once with the person |
| Landing reverted, until a change waits on the person | waiting: the owner |
| Held gate | waiting: the owner |
| Landing approved, not merged | running |
| Owner's brief | waiting: the owner's brief |
| No free place | waiting: a free place |
| Usage limit holding the owner's turn, whatever the owner has to do | waiting: usage limit |
| A fork | waiting: a fork |
| A wait on another plan, or on a task | waiting: another plan, or waiting: a task |
| In a merge queue behind the head (`SAL-PL-105`) | waiting: a turn to merge |
| Gate, change, choice, the person's step, refused landing, checkout to clear | waiting on you |
| A step that can no longer be met, whose unmet wait `PlanActivity.Of` gives as a wait on another plan or a task | by who holds the step's escalation, as for a matter that goes up |
| No cause, and an escalation of the plan is open, as for a failed step | by who holds the escalation, as for a matter that goes up |
| No cause and no open escalation, the next step not yet started | waiting |

While the owner takes a turn, the plan reads running whatever the row says. A plan whose next step
is about to start reads as waiting for the few seconds until a task is driven. Reading it as
running would claim work that salon has no sign of.

**Waiting on you.** A quiet plan reads "waiting on you" where the table says so, and where anything
of the plan or inside it waits on the person, as a task at a gate does. The one exception is a
matter that the owner, a Specialist or the Desk still holds, though salon marks the stopped task
of such a matter as waiting on the person. The badge gives no cause after "waiting on you": the
row of the gate or step, and the plan column's doing line, name the matter. Where nothing of such
a plan is marked as waiting, as may be so for a checkout to clear, the plan's node is marked, so
that the matter is counted and listed, as `layout.md` asks of "Everything that waits on the
person".

**A used-up budget.** Choice 120 of SAL-TK-1174 listed the used-up budget among what only the
person can move. `SAL-CN-3-escalation.md` lets the owner and then the Desk act first, so a used-up
budget is not yet such a matter while the owner or the Desk holds the budget. The plan reads
"waiting: the owner" or "waiting: the Desk" until the matter reaches the person, and "waiting on
you" from then on. A matter that no escalation has yet put to anyone reads "waiting: the owner".
The route, and what salon counts and lists for the matter, stay as they are.

**Tasks that are all stopped.** Where a plan has tasks under way and none is driven, and nothing
waits on the person by the rule under "Waiting on you", the plan reads the first of these that
holds for any of the tasks:

1. an escalated task, or one stopped at its budget, that an agent still holds: "waiting: the
   owner", "waiting: a Specialist" or "waiting: the Desk", by who holds it;
2. a stalled task that the server takes up again: "waiting: a stalled task". A stalled task that
   the server leaves waits on the person;
3. a task paused on its own: "waiting: a paused task";
4. a task that a fork holds: "waiting: a fork";
5. a task queued: "waiting: a turn to merge", then "waiting: a check's turn", then "waiting:
   resources", then "waiting: a place to start".

The order puts first what needs someone to act. A task stopped at twice its step's estimate, or at
the provider's limit, waits on the person, as salon marks such a task now.

**Steps, tasks and agents.** A plan's step follows its own tasks by the same order, so a step
above an escalated task that the owner holds reads "waiting: the owner". A step keeps "failed",
"stalled" and Paused where the step reads so now. A task queued to start shows "waiting: a place
to start". A task whose agent asks shows "waiting on you". An agent queued for resources shows
"waiting: resources", because nothing of the agent's runs. A task that is escalated, stalled,
paused, stopped for budget or stopped at the provider's limit reads as now, with its marks and
counts as now. An idle owner of a plan shows no state, as now.

**A gate's step.** A gate has no tasks, so the gate's step follows its landing, in the words of the
plan's rows in the table:

| The gate's landing | The gate's step reads |
|---|---|
| Its checks run | checking |
| Its checks wait their turn | waiting: a check's turn |
| Approved, and salon is about to merge the landing | running |
| Approved, in a merge queue behind the head (`SAL-PL-105`) | waiting: a turn to merge |
| Approved, and the merge was refused, or a checkout is to be cleared first | waiting on you |
| Shown, and waits for approval | waiting on you |

**Links.** A link follows the same rule as the node that the link leads to. No link into a plan's
step, a task's step or a merge is called "running", or drawn in the running colour, while that node
is quiet. Such a link says "waiting" or "waiting on you", as the node does, without the cause.

**Steps not begun.** A step not begun says "not started" in place of today's "waiting", so that
"waiting" has one meaning. "next" and "held by a gate" stay. A ready step that something holds back
says "waiting: a free place", "waiting: the owner's brief", "waiting: the owner", "waiting: the
Desk" or "waiting on you", by the table.

**The mark "next".** A step's "Ready to start" and its like are drawn in the running colour
(`.mark.next` in `salon.css`). They take the paused colour of the waiting state, since nothing
runs.

**The owner keeps its room.** Whether a plan has an owner is said by the plan's node, not read from
its state. `PlaneLayout` and `DeskFeed` read that, so no plan moves or loses its owner when its
state changes.

**The cause is said once.** The state and its cause are one badge. The separate `Wait` badge goes,
and a place that says "waiting on you" shows no second "waiting inside" mark. A plan that reads
"waiting: the owner" or "waiting: the Desk" keeps the "waiting inside" mark of a stopped task,
since the person may still move that task. Where a line or row
already gives the cause beside the state (the plan column's doing line, a tip's "Waits on" row),
the badge says the state's word alone.

**Headings, key and names.** The list gives waiting tasks their own heading, after "Running". A
Desk's plans are headed "Running" only where all are running, the waiting word where all are
waiting, and "Active" otherwise. A Desk's Status tab orders rows stalled, paused, waiting, running,
and counts waiting apart from running. The plane's key gains one entry. A name read aloud says the
state and the cause once. `salon status` keeps its "Under way" heading and says the waiting word and
the cause on the plan's line. The narrow layout's strip says the same word and names the cause once.

**Order against other plans.** `SAL-PL-112c` and `SAL-PL-112d` change `WorldColumn.razor`,
`layout.md` and `page.md`, and `SAL-PL-112d` lists steps with the state of each step's node. The
first step here waits for `SAL-PL-112e`, which lands both. The first step also waits for
`SAL-PL-105e`, which lands the state "Waiting to merge" that this plan folds into "waiting".

## Open

- What shows that a merge of a task is being made, apart from one that waits on the person.
  `SAL-PL-114a` finds out, and the reading of a merge in `SAL-PL-114a` waits for the answer.

## Steps

- [x] [[a]] {after SAL-PL-105e, SAL-PL-112e; by SAL-TK-1281; large} **Running only where work happens.** `NodeState` in `src/Salon.Core/WorldView.cs` gains a value for "nothing happening, waiting on something else", which `SAL-PL-114a` defines and `SAL-PL-114b` uses. `WorldView` gives each plan, plan step, task and agent the new value, `Running` or `AwaitingHuman`, by the table and rules under "The author's choices" of this plan, following choice 120 of SAL-TK-1174, with the cause that `PlanActivity.Of` gives, or one from the plan's tasks where `PlanActivity.Of` gives none. A gate's step follows its landing, as "A gate's step" says. Links follow "Links", with one exception that this step sets over the words of "Links": a review link (`LinkKind.Reviews`), which runs from the reviewer to the step that the reviewer judges, follows the reviewer. The review link is "running" while the reviewer works, though the judged step is finished, and is not "running" while the reviewer is quiet. Every other link follows the node that the link leads to. `WaitOf` and the other links that `WorldView` makes, with `WorldSession.StateName(LinkState)` and `Format.Css(LinkState)`, stop calling a link "running" where the node that the link follows is quiet. An open turn of a plan's owner makes the plan running, told to the view as `WorldView.PausingOverTurns` is told open turns. A paused plan still shows Paused or Pausing where the plan waits on the person too: today `Marked` in `WorldView` keeps `AwaitingHuman` for a paused node that waits on the person. The plan's node says whether an owner stands for the plan, and `PlaneLayout` and `DeskFeed.Shown` read that in place of the state. A running plan in `AwaitingHuman` is named "waiting on you", and only an unapproved plan "not approved". The new value's sign is the hollow square of choice 119 of SAL-TK-1174, and its word is the word of choice 118 of SAL-TK-1174, in `PlaneIcons`, `PlaneKey.razor`, `Format.Css`, `WorldSession.StateName` and `salon.css`; `StepStateName` says "not started" for a step not begun. The mark "next" (`.next` and `.mark.next` in `salon.css`) moves from the running colour to the paused colour. On the plane, `SAL-PL-114a` keeps two rules that `docs/salon/styles/layout.md` gives under "The plane". Under the rule "State is told by colour, icon and a progress ring", the new value has the paused colour and an icon of its own shape. Under the rule "The plane has a key to its marks and signs", the key gains the new sign. The name of a quiet plan, step or task takes the place of "other unfinished work", not of "what runs or is checked", in the order of names under the same heading. The step updates `SAL-CN-7-plan.md`, `SAL-CN-15-pause.md` (the new state is not a pause), `SAL-CN-5-running.md` ("waiting to start" becomes "waiting: a place to start"), `SAL-CN-6-claim.md` ("waiting for resources" becomes "waiting: resources"), `docs/salon/concepts/SAL-CN-10-gate.md` (under "Rules", a gate reads as "A gate's step" says, no longer "running on the page" while its landing's checks wait their turn), `docs/salon/styles/visual.md` and the signs in `docs/salon/manual/page.md`. Tests beside `tests/Salon.Core.Tests/WorldViewTests.cs` catch a plan at a gate, a plan waiting on another plan or a queued task shown as running; a plan shown as waiting while a task, a check or its owner's turn runs; a paused plan with a change that waits shown as not paused; a used-up budget or an escalated task that the owner or the Desk holds shown as "waiting on you" on the plan; a landing that the person sent back shown as "waiting: the owner" while the Desk holds the matter; a plan whose tasks are all stopped shown without its cause; a gate whose checks wait their turn, or whose approved landing was refused, shown as running; a review link not shown as running while its reviewer works on a finished step, or shown as running while its reviewer is quiet; a link of any other kind called "running" while the node that the link leads to is quiet, a link into a quiet plan's step among them; and a gate counted twice among what waits on the person. A test beside `PlaneLayoutTests` catches a plan that moves when it starts to wait. The step's account names each row of the table and what that row now shows.
  - Files: `src/Salon.Core/**`, `src/Salon.Host/**`, `src/Salon.UI/**`, `tests/**`, `docs/salon/concepts/**`, `docs/salon/styles/visual.md`, `docs/salon/manual/page.md`
  - Same file: open steps of other plans change other parts of these files; a conflict is merged by hand.
- [x] [[b]] {after a; by SAL-TK-1287; large} **State badges name their cause once.** Every place that says a plan's, step's or task's
  state says the state and cause that `SAL-PL-114a` defines, and says the cause once. The places
  are the list's rows and headings (`Outline.razor`), the right-hand column (`WorldColumn.razor`: a
  Desk's Status and Plans tabs, the head badges; the plan column's doing line), the node's tip
  (`NodeTips.cs`), the plane's scope label (`PlaneLayout`), the names read aloud
  (`WorldSession.SpokenName`), the narrow layout's strip and `salon status` (`StatusCommand.cs`,
  which reads owners' open turns whether or not something is paused). In
  `docs/salon/styles/layout.md`, the step changes the lines of "The right-hand column" and "The
  list" for the new heading, row order and single badge. The step also changes the line of "Width"
  on the strip, which holds the state and, apart from the state, what waits ("waiting on you",
  "waiting inside" or what is waited for): the strip says the state with its cause, and says
  "waiting on you" or "waiting inside" apart only where the state does not already say that the
  person is waited for. The step adds the word to the table of `docs/salon/styles/language.md`, and
  updates `docs/salon/manual/page.md` and `docs/salon/manual/commands.md`. The causes are worded
  as in the table under "The author's choices", and a wait in a merge queue keeps no count and no
  warning colour. A scene in
  `src/Salon.Mock` shows a running, a waiting, a paused and a waiting-on-you plan together, and the
  step looks at the scene at desk and narrow widths. Tests beside `OutlineTests`,
  `PlanOutlineTests` and `StatusCommandTests` catch a waiting task or plan listed under "Running"
  and `salon status` calling a quiet plan running.
   - Files: `src/Salon.UI/**`, `src/Salon.Cli/**`, `src/Salon.Mock/**`, `tests/**`, `docs/salon/styles/layout.md`, `docs/salon/styles/language.md`, `docs/salon/manual/page.md`, `docs/salon/manual/commands.md`
   - Same file: open steps of other plans change other parts of these files; a conflict is merged by hand.
- [x] [[e]] {after b; by SAL-TK-1299} **Last quiet waits still shown wrongly.** Four places that the review of SAL-PL-114b found are put right, by the rules under "The author's choices". First, in `StepDetail.razor` and `TaskGraph.razor`, a task's step that only waits in the queue for resources, a check's or an agent's, no longer reads "Running" or takes the running colour: it has the waiting colour and reads "Waiting: resources", or "Waiting" alone where a line beside it gives the cause. A step with anything of it at work still reads "Running". Secondly, while a plan's owner takes a turn and the plan reads "running" for that turn, the plan column's doing line and the "Waits on" row of the plan's tip no longer give the wait that the turn ends. What the plan stopped on and what starts next are still said, as `salon status` does now. Thirdly, the plane's label of an entered plan that waits keeps its state and cause whole where the room allows, and shortens the plan's title instead. Where the room does not hold both, the label says "waiting" alone, never a cut cause. Fourthly, the mock scene `merge-queue` shows its head plan as salon does while the plan mends a conflict: running, with a mend task under way. Tests catch a queued check and a queued agent's step shown as running in both views, a step at work shown as waiting, a wait told beside "running" in an owner's turn, and a cause cut off in the plane's label. The step looks at the scenes `plan-states` and `merge-queue` at desk and narrow widths.
  - Files: `src/Salon.Core/**`, `src/Salon.Host/**`, `src/Salon.UI/**`, `src/Salon.Mock/**`, `tests/**`
  - Same file: open steps of other plans change other parts of these files; a conflict is merged by hand.
- [x] [[f]] {after e; by SAL-TK-1319} **Queued step says its cause once.** Two places that the review of SAL-PL-114e found are put right. First, where a step's panel is open and its own line says that the step waits in the queue for resources, as "Waiting for resources, 2nd in line of 4", the badge above the panel says "waiting" alone. This holds for the head of a queued step in the right-hand column (`WorldColumn.razor`) and for the header of the task page (`TaskDetail.razor`). Where that line is not shown, as with another step or another attempt chosen, the badge keeps "waiting: resources". Secondly, in the plan column's doing line (`PlanDoingLine.razor`), while the plan's owner takes a turn and nothing but what is next is known, a restarted check or a dropped result is said in words, "Checks restarted" or "Result dropped", and the "Why" button never stands without words beside it. Tests catch the cause said twice in both places, the cause missing where the line is not shown, and a "Why" button with no words beside it.
  - Files: `src/Salon.UI/World/WorldColumn.razor`, `src/Salon.UI/Components/TaskDetail.razor`, `src/Salon.UI/Components/StepDetail.razor`, `src/Salon.UI/Components/PlanDoingLine.razor`, `src/Salon.UI/Format.cs`, `src/Salon.UI/WorldSession.cs`, `tests/Salon.UI.Tests/**`
  - Same file: open steps of other plans change other parts of these files; a conflict is merged by hand.
- [x] [[c]] {after f; gate} **Land the quiet waiting state.** Judge from the four accounts whether "running" still shows anywhere with nothing happening, and whether any place says a cause twice.
  - Read: account of SAL-PL-114a
  - Read: account of SAL-PL-114b
  - Read: account of SAL-PL-114e
  - Read: account of SAL-PL-114f
- [ ] [[d]] {after c; human} **Watch a plan go quiet.** On the installed build, watch a running
  plan reach a gate or a wait on another plan. At a gate the plan should read "waiting on you", and
  at a wait on another plan "waiting: another plan", on the plane, in the list and in
  `salon status`. The cause should show once, and the plan should stay where the plan was on the
  plane.
