# Salon

Salon is an agent orchestrator. Given a task, it designs a workflow that fits it (one cheap
agent, or plan / implement / test / review, or anything between), validates that workflow
against fixed invariants, and runs it deterministically. A model designs the workflow; code
validates and runs it.

.NET, with a Blazor UI served by a local `salon` server. The first iteration runs on Claude
Code only, reached through a provider adapter.

## Where things are

```
docs/salon/design.md     the design: decisions, proposals, open points. Read before designing anything.
docs/salon/plans/        active plans, <feature>_plan.md
docs/salon/plans/done/   finished plans
docs/salon/concepts/     concept tickets, <address>.md
docs/salon/tasks/        one folder per task; only summary.md is committed
docs/salon/plan-runs/    one folder per approved plan: its log, which git ignores, and its summary.md, which git does not
<data>/desks/<repository key>/notes.json    the Desk's own notes, and notes.log.jsonl, their change log; on the machine, never in the repository
<data>/plans/<repository key>/<address>/    a plan's owner: note.md, the note left for it, and its conversation; on the machine, never in the repository
reports/, research_notes/  prior-art research behind the design
agent-council-spec.md    the original spec. A source of ideas, superseded by design.md.
```

## Working on the code

@AGENTS.md

`AGENTS.md` is this repository's own: the layout, build and test commands, test tiers,
invariants and conventions of salon's code. Tasks salon runs on this repository are given
it, which `docs/salon/salon.json` names in `contextFiles`. What follows here is for working
on salon by hand.

## Build and test

```
dotnet test                  all of it; the slow tier publishes a build, about a minute each
dotnet run --project src/Salon.Cli -- validate direct
dotnet run --project src/Salon.Cli -- serve    a server from the source tree; needs SALON_HOME, see "The server"
dotnet run --project src/Salon.Cli -- serve --mock <scene>    a made-up world on the page, see "The page"
```

A running `salon serve` from the source tree holds the build output open: stop it before building.

## A task that waits

```
salon decide <task-id> approve|reject [--reason <text>]       at a gate
salon decide <task-id> revise --reason <text> [--to <step>]   at a gate: send the work back with a note
salon decide <task-id> revise --reason <text>                 a task merged into its plan's branch: gives the plan's owner the note
salon retry <task-id> [--note <text>]                         after an escalation: run the failed work again
salon budget <task-id> <tokens>                               after a budget stop: add to the budget and go on
salon update <task-id>                                        after an escalation: brings the task up to date with its plan's branch, or the repository's
salon abandon <task-id> [--reason <text>]                     declines a task that waits or runs: ends it
salon resume <task-id>                                        a task nothing is driving, or one stopped at the limit
salon merge <task-id>                                         an approved task whose branch was not merged
salon answer <task-id> <question> <text>                      a planning task's question, by its number: answers it, or follows it up
salon answer <task-id> <question> --option <letter> [<text>]  takes an option of choices not yet answered
salon answer <task-id> <question> --withdraw                  withdraws an open question
salon allow <tokens>                                          lets this repository spend more than its limit, this period only
salon plan check                                              reads every plan with an address and says what its steps are refused for
salon plan address <file>                                     gives a plan in docs/salon/plans/ written without an address the next one, and renames it
salon plan approve <address> [--budget <tokens>]              approves a plan as committed, with the territory it names, and cuts its branch; the page's Approve on a plan not yet approved does the same
salon plan show <address>                                     where an approved plan stands, and the landing that waits
salon plan budget <address> <tokens>                          adds to an approved plan's budget
salon plan decide <address> approve                           at a plan's gate: lands what the plan's branch holds
salon plan decide <address> revise --reason <text>            at a plan's gate: sends the landing back with a note, the work kept
salon plan decide <address> reject [--reason <text>]          at a plan's gate: discards the stretch and holds the plan
salon plan change <address> approve <number>                  approves the change to a plan that waits, by its number
salon plan change <address> reject <number> [--reason <text>] rejects it, and the plan stays as approved
salon plan decline <address> [--reason <text>]                ends an approved plan, and each of its tasks still under way
salon plan owner <address> [<text>]                           says something to an approved plan's owner, and prints what it answers
```

A task is named by its id or by its address (`SAL-TK-7`, with no leading zeroes), which
the repository's catalogue gives it when it starts. `docs/salon/catalogue.json` holds the
next number of each kind of address; only salon writes it, and it is committed like a
summary.

An approved task's branch is merged into the branch the repository is on, as the task's last
act: a fast-forward or a merge commit. A merge that would conflict, or would overwrite
changes in the working tree, or into a checkout with a merge, rebase, pick or revert of its own under way,
is not begun; the task then shows "Not merged" with the reason
and waits until `salon merge` or the page's Merge is used, or the branch is merged by hand
and `salon merge` is told.

A task's branch is named from its address: `sal/tk-5` for SAL-TK-5. It is kept after the
merge. Work that must not come back is tagged where the task ended: `salon/rejected/<branch>`
when the work was rejected at a gate, `salon/declined/<branch>` when the task was declined
with `salon abandon` or on the page. Declining is not archiving: archiving only hides a task
on this machine, and asks to decline first when the task still waits.

A task that escalates or stops for budget is not finished: it waits until one of these is
done to it. The page offers the same moves beside what waits.

A step fails without an error in two ways. An author step that changes nothing has failed, unless a step of the task has already changed files.
An agent that finds its work cannot be done as asked calls `cannot_do` with the reason, and
the task escalates at once, whatever loop the step is in. `abandon` on a running task ends
the process driving it and everything that process started.

`salon.json` may set a limit: `"limit": { "tokens": N, "hours": 8 }`, in weighted tokens for
each period, the periods being fixed chunks from local midnight. A model given as
`{ "id": ..., "weight": ... }` counts each of its tokens that many times; a model given no weight weighs
1. At the limit no task starts, a running task stops before its next agent step and waits,
and no Desk turn is given, until the period ends or `salon allow` lets more be spent. With
no limit set, cost is not minded. `plans/done/budget_plan.md` has the rest.

`salon.json` may set `"running": N`, how many of the repository's tasks run at once: 3 where
nothing is written. A task counts while a process drives it and it waits on no person. One
over the number waits its turn before its next agent step or check, the longest waiting
first, and shows `waiting to start`.

A build, test or look an agent calls, and each check, claims memory and processors before it
begins. It waits in one queue with every salon process on the machine until it is first and its
claim fits, and shows "waiting for resources". The claim is measured, on Windows: the largest
of the last five runs of that kind of command in the repository, and a quarter more. A kind
never measured claims a third of the budget, as does a look and every command off Windows.
Memory is admitted against what the machine has free, less a tenth, less what the commands
already admitted have yet to take; processors against the budget. The budget is three quarters
of the machine, or what `budget.json` in the data folder says (`{ "memoryMb": N, "cpus": N }`),
and the runs are kept beside it in `command-runs.json`. A check or tool given `"claims"` in
`salon.json` claims that instead, and `{}` claims nothing. An agent's call that waits five
minutes is answered with its place and, where it can be told, about when its turn comes; its
place is kept for its next call of the same kind, and held two minutes once its turn comes. A
step offered such a command is given half an hour more than its own time for the waits.

A plan with an address is `docs/salon/plans/SAL-PL-1-<name>.md`, and a step of it is
`SAL-PL-1a`. A step is one line, `- [ ] [[a]] {after b, SAL-PL-2c; human} text`, its label in
`[[ ]]` and its marks in `{ }`, which are `after`, `human`, `spends`, `gate`, `plan`, `dropped`,
`small` and `large`. `small` and `large` give the size of a step that a task does; a step with
neither is the size between. The plan's check refuses a size on a gate, a `human`, `plan` or
`dropped` step or a part, and both sizes on one step. A step may be split into parts, written beneath it one level only:
`  - [x] [[c.1]] {by SAL-TK-7} text`, a part being `SAL-PL-1c.1`. Together the parts say what
the step said; the step's own line stays as approved, and it is ticked with its last part. `by` names the task that ticked a box, and only
salon writes it. The document names what the plan asks for in lines of their own, outside any
step: `Territory: src/**, tests/**`, the paths its tasks may write, and `Budget: 2,000,000`, in
tokens. A plan that names no territory is not approved, and `salon plan check` says so;
`--budget` at the approval is used in place of the document's, and one or the other is needed.
Approving the plan as committed is the grant, and the approval prints the territory. An
approved change of territory is written into that line. An approved plan has a branch,
`sal/pl-1`, and a log in `docs/salon/plan-runs/SAL-PL-1/`, which git ignores.

A task of a plan is started with `salon task <workflow> --steps SAL-PL-1b`, and only for an
approved plan. It starts from the plan's branch and may write only within the plan's territory. A step of it
that may write anything may write the whole territory, whatever its workflow's own scope; a
step that may write nothing still may not, and protected paths are refused as before.
Its workflow runs without the gate at its end, so it must have a review of its own (SAL011,
SAL012). When the review passes, the task's own process merges its branch into the plan's
branch, ticks there the task's steps it neither ticked nor split, with `by`, and runs the
workflow's checks on that branch; a failure is recorded in the plan's log as an escalation
about the branch. Nothing is checked out, and the repository's branch does not move. Work that
conflicts with the plan's branch escalates the task before it ends.

A task may build steps of a plan with an address that is not approved: `salon task
<workflow> --builds SAL-PL-3c`, or the `builds` of a Desk proposal. It is a task of no plan,
merged as any other, and ticks its steps itself. A step that another unfinished task or an
open proposal builds is refused, and so is a step of an approved plan.

The server starts a plan's steps by itself. A step is ready when it was approved, is
unticked, no task has begun on it, and every step it comes after is ticked on the plan's
branch; a step after a task waits until that task's merge is in the plan's branch, one
after a gate until that landing is merged, and one after another plan's step, or after a
whole plan, until the landing that carries the step, or the plan's last, is merged and its
own plan's branch has taken that in. A step of another plan that was ticked when that plan
was approved is met once that plan is approved, its own plan's branch taking in the commit
that plan was approved at. The
server looks every five seconds and starts a `reviewed` task for each ready step, its
description the step's line and a sentence naming the step and the plan, as far as
`running` leaves room, once the plan's owner has had its turn on the step (below). It starts a step once: a step whose task was declined or ended
unmerged is started again only with `salon task --steps`. Nothing is started while the
plan's branch has an escalation from a task's merge or a taking in, and a start that fails is
tried again after five minutes.
`human`, `gate` and `plan` steps are not started.

Before the server starts a step, the plan's branch takes in the repository's branch if that
has moved: a merge with nothing checked out, recorded in the plan's log. Every check a task
runs is then run on the commit that left, and no step of the plan starts until they
are recorded; a failure is an escalation about the branch, which only the plan's log shows,
and which ends only when the repository's branch has moved again, is taken in for a step that
would otherwise start or for a landing, and the checks pass, or when a mend of it is merged and
they pass: no other task's checks end it. A
commit on the repository's branch brings nothing about while no step would start and the plan
is at no gate. A plan's branch that is checked out is not moved, and the plan's steps wait.

A merge that would conflict is not made. The conflict is recorded in the plan's log, the
server starts no step of the plan, and it starts one mend: a `reviewed` task of the plan, for no
step, whose branch begins at a merge of the two with the marks left in the files. Its author
resolves them as changes to files and runs no git, and a mend that leaves a mark escalates.
Once its merge is in the plan's branch the conflict is over and the checks are run, as after
any taking in. The server starts a mend once for a conflict; after that
`salon task <workflow> --mend SAL-PL-1` starts one. It starts none where a file in conflict
is outside the plan's territory or is the plan's document: that merge is made by hand into
the plan's branch, and the server finds it there.

A plan at a gate starts no step. A gate is reached when every step it waits on is ticked on
the plan's branch, and whatever it comes after outside the plan is met. Once every task of
the plan has ended, the plan's branch takes in the repository's branch if that has moved,
and the landing's checks are run on it: those `salon.json` names in
`"landing": ["build", "process"]`, or the checks a task runs where it names none. When they
pass the landing is recorded in the plan's log as shown, and when one fails none is and it
is an escalation about the branch, which holds the plan only at that gate; checks that
failed are run again only when the branch has moved. A gate shown stands though the
repository's branch moves. It is withdrawn when a task is merged into the plan's branch,
and the checks are then run again, or when a task's checks of its merge fail, which is an
escalation of its own. A check given as `{ "run": "...", "landing": true }` is for
landings only: `landing` must name it, and a workflow whose check step names it is refused.

`salon plan show SAL-PL-1` says what waits, each task of the plan under way, and where the
difference the landing holds is written. `salon plan decide SAL-PL-1 approve` lands it: the gate is ticked in the plan's
document, the repository's branch is moved up to the plan's branch, and the plan's steps
after the gate start. Where the repository's branch has moved since the gate was shown,
the approval stands while the server takes that in and runs the checks again, and the plan
lands without a second asking if they pass; a failure or a conflict withdraws the gate and
the approval, and so does a commit made by hand on the plan's branch. A merge that the checkout would not take is not made, and approving again
tries it.

`salon plan decide SAL-PL-1 revise --reason <text>` sends the landing back. The plan's branch
is kept as it is, the gate is no longer shown, and the plan's owner is given the note as an
escalation of the branch, for which it may dispatch one mend; `salon task <workflow> --mend`
starts one too. Nothing is taken in meanwhile. Once a task is merged into the plan's branch
the landing's checks are run and the gate is shown again. A note the owner dispatches no mend
for goes up as any escalation does.

`salon decide <task-id> revise --reason <text>`, for a task already merged into the branch of
a plan that still runs, sends that task back. Nothing is unmerged and nothing of the plan
waits: steps start, and a gate is shown and may land, as before. The note is recorded in
the plan's log and given to the plan's owner as an escalation of the branch, for which it
may dispatch one mend; `salon task <workflow> --mend` starts one too. The note stands
until a mend of the branch started after it is merged, whatever that mend was told, and
`salon plan show` says it meanwhile. A note the owner dispatches no mend for goes up as any escalation does. A task
whose work a rejected landing discarded is not sent back, nor one of a plan that has
ended.

`salon plan decide SAL-PL-1 reject` discards the stretch. The plan's branch is tagged where
it stood, `salon/rejected/sal/pl-1`, and set back to the repository's branch, where the steps
of the stretch are unticked; a plan's branch that is checked out is not moved, and the
rejection is refused, as it is while a task of the plan is under way. The owner is told the
reason and may propose a change, or the same steps again. Nothing of the plan starts, is
taken in or lands while the rejection stands. It ends when the user approves that change,
and the steps of the stretch are then started again; `salon plan decline` ends the plan.

A change to an approved plan is proposed by its owner, with `propose_change`: step lines as
the plan's document writes them, a line for the user, and where they are to change the
territory and tokens to add to the budget. A line with a step's letter takes that step's
place, one with a new letter adds a step after the one given before it, a line the same as
its step only says where the next goes, and the mark `dropped` drops one. A step that is ticked or dropped is not changed, nor one a task is
doing. Salon runs the plan's check on what the change would leave and refuses one that does
not pass. The server records it in the plan's log as waiting, in the place of one that
waited, and `salon plan show` gives its number, the owner's line and its difference from
what was approved. While it waits the steps it alters do not start, a gate it alters is not
shown, one shown already being withdrawn, and the rest go on. No change is made to a plan
whose last gate has landed. `salon plan change SAL-PL-1 approve <number>` reads it against
the plan's branch as that then stands, writes it into the plan's document in a commit
there, and records the steps, territory and budget as approved from then; `reject` leaves
the plan as it was. The owner is told which. The user changes a plan by telling its owner.

`salon plan decline SAL-PL-1` ends an approved plan. Its branch is kept and tagged where it
stood, `salon/declined/sal/pl-1`, and what it had landed stays landed. Nothing of the plan
starts, is taken in or lands after that, a task of it whose review passes later is not
merged, and the plan cannot be approved again. The command then ends each task of the plan
that is running or waits, as `salon abandon` does; one it could not end is named, and
declining again ends it. Every other approved plan with a step after something the
declined plan had not landed has those steps recorded in its log as never to be met, which
`salon plan show` says; the steps wait, and the rest of that plan goes on.
`plans/plan_execution_plan.md` has what is
decided and, in its steps, what is built.

A plan that ends has a summary, `docs/salon/plan-runs/SAL-PL-1/summary.md`, written from
the plan's log: each step and the tasks that did it, the landings and changes and what was
decided, what went above the owner, the budget used, and under Friction what got in the
way. A plan's last landing carries it in a commit of its own, so it reaches the
repository's branch with the landing. A declined plan's is written by `salon plan decline`
when it leaves no task of the plan under way, in a commit on the plan's branch, above the
tag; where that branch is checked out it is written into the plan's folder and not
committed. A plan declined after it finished keeps the summary it has.

A step that may write under `docs/salon/plans/` is offered `plan_note`, which leaves the
note for the agent that will own a plan once it is approved: what was considered and
dropped, where trouble is expected, which code matters most. It names a plan whose document
is in the step's worktree. The note is at most 4,000 characters, a longer one refused, and
each call replaces it whole. It is kept for a repository on the machine's list only, and is
not written again once the plan is approved.

An author whose task builds steps of a plan is offered `plan_step`, by which it keeps the
plan in step with the code. `tick` ticks one of the task's steps or parts, with `by`. `split`
writes one as parts, each with its text, whether it is built and what it comes after, and
ticks those built. It acts on no other step and rewords nothing. Salon writes the change
into the plan's document in the step's worktree, so the reviewer holds it to the code and
the user sees it at the gate. A task's change to its plan's document is kept only where it
is such ticks and splits; any other is refused. A split needs no approval, and the plan's
owner is told of it. The server starts a part left as it starts a step, and never starts a
split step whole.

An approved plan has an owner: an agent with a conversation of its own, kept on the machine
beside the note. A session of it begins with its standing text, the plan as it stands on
the plan's branch, the note, and the summaries of the plan's tasks; a session that is lost
begins again the same way. It ends when the plan's last gate has landed or the plan is
declined, and is given no turn after.

The server tells the owner, once each, of what happens to its plan: a step ready to start,
a task merged or ended, a task that waits escalated or stopped, an escalation or a conflict
of the plan's branch, a merged task sent back, a landing merged, sent back or rejected, a
step that can no longer be met. It then gives the
owner a turn, in a process of its own; `salon plan owner` gives one for what the user says.
Nothing else does, and no timer. What had happened before the owner was first told
anything is not said to it.

A ready step is put to the owner before it is started. The owner's one tool, `brief`,
records what the step's task is to be told, and starts nothing: the server starts the
step's `reviewed` task, by its own rules, with the brief and the step's line after it.
A brief is refused for a step the owner was not told is ready, one that is ticked, and
one a task has begun on, ended or not. A step is held for that turn only: where the turn
ends with no brief for it, fails, is refused or cannot be given, the server starts the
step with its line, as it does where the server has no data folder.

A plan's budget is what its tasks and its owner's turns may use together, in tokens,
counted from their logs for as long as the plan runs. A task of the plan still has the
budget `salon.json` gives a task, where it gives one. Once the plan's is used up, each of
its tasks stops before its next agent step and shows that it stopped at its plan's budget,
the server starts no step of the plan, and the owner is told. `salon plan show` says what
is used, and `salon plan budget` adds to it; a task that stopped for it is then resumed
with `salon resume`, which is refused until the plan has more. The owner's turns are
counted against the repository's limit too, and are refused at that limit, not at the
plan's budget. A task started by a build from before plans had budgets does not stop at
its plan's.

The owner has two tools for a task of its plan that waits escalated. `retry_task` has it
run its failed work again, with a note, and, given another task of the plan to come
after, once that task is merged and this one is brought up to date with the plan's
branch. `update_task` brings it up to date and leaves it waiting. Each only records what
is asked: the server does it at its next look, once, as `salon retry` and `salon update`
do, and tells the owner where a retry could not be made and how a bringing up to date
went. `salon update` merges the plan's branch, or for a task of no plan the branch the
repository is on, into the task's work; one that would conflict is not made, and the
task says why. Like `retry` and `resume` it is handed to the build that started the
task, and a task started by a build from before the command cannot be brought up to date.

`add_budget` is the owner's tool for a task of its plan that stopped at a budget of its
own: it adds tokens to that budget, no more than the plan has left, and the server then
does it as `salon budget` does and tells the owner only where it could not.

What of a plan waits on someone above its tasks goes up one agent at a time: the plan's
owner, the repository's Desk, the user. It is a task that waits escalated or stopped at a
budget of its own, a check failed on the plan's branch, a conflict no task mends, a step
that can no longer be met, or the plan's budget used up. The owner is told of it and
given a turn. It settles it with a tool of its own, or passes it up with `pass_up` and a
line; a turn told of it that ends with neither, fails or cannot be given passes it up
without one, and what has gone up is no longer the owner's to act on. A check that
fails on the branch does not go up while a mend the owner asked for is to start or is
under way. For an hour after a mend is merged it goes up only by the owner's `pass_up`,
not by a turn that ends or fails: the checks run again on that merge end it or fail
anew. The owner is told the end of what a failing check printed.
The server then tells the Desk, with what the owner said, and gives it a turn; the Desk
has no tool that acts on a plan, and its `pass_up`, or its turn ending, passes it to the
user. Each passing is recorded in the plan's log, and `salon plan show` says what is
with the Desk or waits on the user, with what each agent said. Nothing a task or a plan
does waits on an agent's turn that was not waiting before.

The owner acts on a task only so often before someone else has: `salon.json`'s
`"escalation": { "acts": 1 }`, counted for each task over `retry_task` and `add_budget`.
At that number its tools for the task are refused, it is told so when the task waits
again, and it passes it up. A task the user moves on from an escalation is counted from
nothing again.

A task whose agent called `cannot_do` is told to the owner as that, and the note of its
`retry_task` may be as long as a brief: that is the brief written again. `mend` is the
owner's tool for the plan's branch: the server starts one `reviewed` task of the plan,
told what failed or conflicts and then the owner's text. It is for a conflict that no
mend is under way for, the server's own having ended or not started, for a check
that fails on the branch, and for a landing or a merged task the user sent back; `salon task <workflow> --mend`
starts the same for a failing check or a landing or task sent back, a task for no step cut at the
plan's branch. Its
merge ends an escalation from a task's merge by its own checks, has every check run again
after one from a taking in, and has the landing's run again. The owner's mends are
counted as its acts are, for the branch, until the branch stands clean, and from nothing
again when the user sends a landing or a merged task back.

The Desk's one power over a plan is `add_plan_budget`: once for a plan, when the plan's
budget being used up has reached it, by at most the part `"escalation": { "topUp": 0.25 }`
gives of the plan's budget, by more than the plan is over, and by no more than the
repository has left of its limit. The server adds it at its next look and resumes the
plan's tasks that had stopped for the budget. The Desk is also told in one line, with no
turn of its own, when a plan lands, waits at a gate or is declined.

The built-in workflows `direct`, `light` and `reviewed` write `src/**` and `tests/**`.
`docs` writes `docs/salon/concepts/**`, `docs/salon/plans/**`, `docs/salon/design.md` and
`docs/salon/README.md`, and has no check: an author that writes only under `docs/` needs
none before its review. Such an author, and the reviewer of nothing but such authors, is
offered no `build`, `test` or `report`. That is so of a task of no plan: in a task of an
approved plan the author writes the plan's territory instead, and what it is offered is judged
by that territory. A concept ticket is
`docs/salon/concepts/<address>.md`.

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
`claims` what a call claims of the machine. `plans/look_plan.md` has the rest.

## The server

```
salon serve [--port <number>]       this machine's one salon server, at http://127.0.0.1:5140 unless told
salon repos                         the repositories the server shows
salon repos add [<path>]            lists a repository, the current folder's unless given a path
salon repos remove <key or path>    takes one off the list; nothing in the repository is touched
```

- Salon is an orchestrator for the machine, not for a project. `salon serve` starts in any
  folder and shows the tasks of every listed repository. Tasks are started and gates decided
  on its page; each task is still its own process in its own repository.
- **One server per machine.** It holds `salon/serve.lock` in the data folder, and a second
  `salon serve` is refused and told the address of the first.
- A repository is on the list only because someone added it. A task started with `salon task`
  in an unlisted repository works, and is not on the page until the repository is added.
- A task's page is `/r/<key>/tasks/<task-id>`. The key is given when the repository is added.
- **A server run from the source tree needs `SALON_HOME`** naming a data folder of its own,
  and refuses to start without it. The machine's server is always an installed build.
- The Desk keeps notes with its `note` tool (add, replace, remove), bounded, carried at the end 
  of its standing text and shown read-only on its node; `notes.json` may be edited by hand; the 
  Desk is told of a change at its next run.
- **Rights.** `docs/salon/salon.json` may have a rights section naming what a repository offers; a 
  step is granted a right only in its workflow or proposal and approving the proposal is the 
  grant. `web-read` gives a step the `fetch` tool: hosts a list or any (offered only if `any: true`
  is set; off by default), no query strings, no local, private or metadata addresses, caps on 
  size, time and count. A grant is an event and is named in the task summary. A verifier holds 
  none. `search` is planned, not built.

## The page

```
/                          leads to the skin last opened in this browser, the plane at first
/plane                     salon as a plane: each repository a tree about its Desk; selecting a plan, a step or a task shows its inside alone
/list                      the same world as nested lists
/r/<key>                   one repository's list
/r/<key>/tasks/<task-id>   one task at full width
/usage                     what was spent: against each limit, by model, by repository and by day
?at=<node id>              on /plane, /list and /r/<key>: what is selected
```

- The page is in three layers. **State** is `WorldView` (`Salon.Core`), mapped from tasks.
  **Interaction** is `WorldSession` and `Salon.UI/World/`: selection, focus, keys, the
  address and the right-hand column, the same under every skin. A **skin** draws the world
  and reports what the person did: `Salon.UI/Plane/` and `World/Outline.razor`. Nothing
  outside `Plane/` may know where anything is drawn; a test scans for it.
- **The plane draws one scene at a time.** `WorldSession.Scope` is the nearest plan, plan
  step or task that holds something, at or above the selection. `PlaneLayout.Of(world,
  scope)` lays out that thing's inside within its bound, and the top where there is no
  scope. Nothing is drawn over anything else. A thing outside the scene that a line runs to
  is a proxy beside the bound (`PlaneLayout.Proxies`). On a change of scene the page writes
  `data-passage` and `plane.js` moves the view from the mark to its scene or back.
  `plans/done/plane_scenes_plan.md` and `plans/done/plane_passage_plan.md` have the rest.
- **Words on the page cost the reader.** A label is a short, usual noun phrase or verb:
  "Notes", "Add budget", "Decline". It does not explain what the thing is, whose it is or
  how it works: the reader learns that once. No sentence stands on a view to explain it.
  What needs saying goes in a tip of a few words or behind a disclosure, and a message
  the page answers with is one short sentence. Text written for an agent, such as a
  heading in its standing text, is not shown on the page.
- A new skin is a component given the world and the session, a page of its own, and one
  entry in `Skins.cs`.
- **The bar** in the header takes a message for the listener (`WorldSession.Listener`, the
  nearest thing to the selection that may be talked to) or, beginning with `/`, a command.
  What a line means is `Bar.cs`; a new command is an entry there and a case in
  `Layout/CommandBar.razor`. It is the only place a message is written: focus in it drops
  a panel with the listener's conversation and the commands that apply. `bar.js` opens
  and closes the panel; the server knows only whether it is pinned.
- **Archived tasks** are left out of `ITaskFeed.Tasks`, and so of every list, count and
  skin, and given apart in `ITaskFeed.Archived`. The machine keeps which in `archived.json`
  in its data folder (`ArchivedTasks`); nothing in a repository is written.
- **`serve --mock <scene>`** serves a made-up world from `Salon.Mock` for building the page:
  port 5141, source tree only, `SALON_HOME` needed, nothing real read or started. Scenes:
  `quiet-task`, `queue`, `review-loop`, `swarm`, `three-repositories`, `concept`, `questions`,
  `sixty-finished`, `thirty-live`, `fifty-live`, `failing-checks`, `plans`, `merge-held`, `loops`. Scenes with a Desk or a board show proposals, and say so.

## Installing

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
- **Run the process tier before installing.** A task's `test` check is the first tier alone, so a
  merged task may have broken a test that starts git, salon or a server.
- **Salon's own tasks use the installed build.** A task on this repository is started with
  `salon`, not with `dotnet run`, so that it does not execute the code it is changing.
- A task stays on the build that started it. `decide` and `resume` hand over to that build.

Salon starts Claude Code without `ANTHROPIC_API_KEY` and `ANTHROPIC_AUTH_TOKEN`, so that an
agent is charged to the sign-in Claude Code has and not to an API account; a headless run
uses a key whenever one is in its environment. `SALON_CLAUDE_USE_API_KEY=1` keeps them.

`nuget.config` pins the package source to nuget.org; machine-level sources are ignored here.

## Process

Salon is built with the process it implements (design.md section 14). Until the engine can run
its own work, that process is followed by hand:

- **Plan first.** Open a plan in `docs/salon/plans/` before anything multi-file, multi-concept
  or multi-session. Steps are checkboxes that map to verifiable code state. Keep the plan
  current as work lands.
- **Independent verification.** A step is ticked only after a fresh-context, read-only agent on
  a different model from the author has checked it against the code and given evidence. Unsure
  means not done.
- **Run the checks.** Build and test results come from running the commands. Never report a
  result that was not observed.
- **Write a task summary** for each unit of work at `docs/salon/tasks/<yyyymmdd-hhmm>-<slug>/summary.md`,
  including a Friction section on where the process helped or got in the way.
- **The human commits and merges.** Do not commit unless asked.
- **Commit messages** follow "Commits" in `AGENTS.md`: `[<address> <kind>] what changed`,
  short and plain, with no agent credit or co-author lines.
- When every required step of a plan is verified, move it to `plans/done/`.
