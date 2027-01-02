# SAL-CN-7 Plan

Kind `CN`: a project term with an agreed meaning.

## Definition

A **plan** with an address is a document of steps that salon carries out by itself once the
user approves it: on a branch of its own (SAL-CN-9), within the territory and budget it names.
A plan written without an address, `<feature>_plan.md`, is followed by hand. A plan drafted by hand gets its address
with `salon plan address` before its first step is written, though its document is not whole. A step of another plan
waits on such a draft by its address, with or without a letter: the plan check passes the wait and says that the plan is a
draft, and the step is held until the drafted plan's step is done. The plan can be approved at any time.
`salon plan check` refuses a new document in `docs/salon/plans/` that has a step line and no address in its file name, and
passes one already on the main branch. A hand commit is not checked until `salon plan check` is run.

Work whose plan would be one building step, a gate and at most one follow-up (below, "Human steps
and landing") is a task, not a plan, unless the person asked for a plan. The task leaves the
follow-up, where one is needed (SAL-CN-21).
A planner that finds its work is such a task writes no plan and calls `cannot_do`, with the task's
brief in the reason. The review of a `plan` task holds the plan to this rule; `salon plan check`
does not.

## The plan's document

A plan with an address is `docs/salon/plans/SAL-PL-1-<name>.md`, and a step of it is
`SAL-PL-1a`. A step is one line, `- [ ] [[a]] {after b, SAL-PL-2c; human} text`, its label in
`[[ ]]` and its marks in `{ }`, which are `after`, `human`, `spends`, `gate`, `plan`, `dropped`,
`small` and `large`, and for a choice (below) `choice`, `at` and `unawaited`. `small` and `large` give the size of a step that a task does; a step with
neither is the size between. The plan's check refuses a size on a gate, a `human`, `plan` or
`dropped` step or a part, and both sizes on one step. A step may be split into parts, written beneath it one level only:
`  - [x] [[c.1]] {by SAL-TK-7} text`, a part being `SAL-PL-1c.1`. Together the parts say what
the step said; the step's own line stays as approved, and it is ticked with its last part. A part is not marked `gate`, `plan` or `dropped`, except that a `human` one may be `dropped`. `by` names the task that ticked a box, and only
salon writes it. The document names what the plan asks for in lines of their own, outside any
step: `Territory: src/**, tests/**`, the paths its tasks may write, and `Budget: 2,000,000`, in
tokens. A plan that names no territory is not approved, and `salon plan check` says so;
`--budget` at the approval is used in place of the document's, and one or the other is needed.
Approving the plan as committed is the grant, and the approval prints the territory.
A line `Display title: Report clearing`, also outside any step, is optional. The page shows it
where the plan is listed or selected, and keeps the heading in the plan's details. Where the
line is absent or blank, the heading is shown. The plan's summary commit keeps the heading.
Addresses do not change with it. A second such line is refused.
A line `Icon: 🧭`, also outside any step, is optional. It is one emoji, which the planner chooses,
and the page shows it before the plan's title wherever that is shown, except on the plane, where it
stands in the plan's square in place of the document sign. A second `Icon:` line, or
one that is not a single emoji, is a plan problem. A plan with no icon is shown by its title alone. An
approved change of territory is written into the `Territory:` line. An approved plan has a branch,
`sal/pl-1`, and a log in `docs/salon/plan-runs/SAL-PL-1/`, which git ignores.

A step's text may run over indented lines, which are joined. A `Why:`, `Does:` or `Read:` item
is read apart, and so are a step's `Files:` and `Same file:` items. A step's title is the bold run its text begins with, ending in a full stop, at
most 40 characters: `**Retry after a merge.**`. A step with none is called by its first words.
The plan's check refuses a longer title.
It also refuses a step or part with nothing in it: no words after its label and marks, or only a
title with no text beneath. A title alone is enough for a gate and for a choice's question. A
dropped step needs no text, and what stood already in an approved plan is not refused.

A plan's document includes in its territory the documents that describe what it changes, and
its steps say they update them. The review of a `plan` task holds it to this; the check does
not.

The plan's check also refuses a redundant wait: a step written `after` a step of its own plan
that it also reaches through another of its written waits. Where C is `after A, B` and B is
`after A`, C's wait on A is refused. A gate, a choice, a dropped step, a wait on another plan or
a task, and any path through one of these, are not counted. No wait is inferred between a split
step and its parts, though a part's own waits are examined. Like any rule about one plan, it
binds a plan not yet approved, and a change to an approved plan only for the waits it adds.

The check, run over the plans together, also refuses a wait written only in words. A step that
is not ticked or dropped, of a plan not yet approved, names a step of another plan in a
sentence of its text that holds a word of order (such as "only after"), and its braces do not
wait on that step, directly or through others. It is not refused where the named step waits on
it, for the order is then written the other way. Only the step's own text is read, not its
`Why:`, `Does:` or `Read:` lines. There is no mark to excuse it: the author adds the wait or
rewords the step. A change to an approved plan is held to it for the steps the change adds or
rewrites; the plan's other steps are not.

A step lists the files it changes in `- Files: path, path`, as written in the repository, with
forward slashes. Two paths are the same where they are equal, or where one is `folder/**` and the
other lies in `folder`; no other pattern is read. The check, run over the plans together, refuses
`SharedFile`: two steps that are not ticked or dropped, of plans not finished or declined, list
the same path, and neither comes after the other by any chain of waits, across plans and gates.
Where one of the two plans is approved and the other is not, it is reported on the step of the plan
not approved, whichever number is higher. Otherwise it is reported on the step of the higher plan
number, or the later letter within a plan. It is never reported on a ticked step, nor on a step of
an approved plan, except one that a change to the plan adds or rewrites; such steps are compared
with all the same. Where such a step clashes with one of a plan not approved, the latter is
reported on: the change is not refused for it, and that plan's approval is. A
`- Same file: <reason>` item on the step reported on clears it; one on the approved plan's step
does not excuse the other plan's. A step with no `Files:` item is not compared. `BadFiles` refuses a `Files:` item on a gate, a `human` step, a choice or a dropped
step, an empty item, and a path that is absolute or holds `..`. A task that changes a file its
step does not list is told so at its gate (SAL-CN-10); the step is not refused.

## Rewriting plans

A task of the `plan` workflow may rewrite one or more plans that are not approved, in place.
It names them in `rewrites`, such as "SAL-PL-60, SAL-PL-61". Each plan keeps its address and
its ticked steps and parts, and the task is given no new plan address. The first plan named
is the one whose document lists the task's questions. A start or proposal is refused whole
where any one of the plans may not be rewritten.

## Choices

A **choice** is something the user decides, written in a plan as a step is, with a letter and
the mark `choice`. It is never run and takes no size, and `after` names it by its letter or
address as it names a step, from its own plan or another. It is written `{after c; choice}`,
or `{at k; choice}` where `k` is a gate: it then waits on what `k` waits on, `k` is passed
only once it is answered, and whatever waits on it also waits on `k`. `unawaited` says that
nothing waits on it.

Beneath it are its 2 to 6 options, `- a) <label> | <what it leads to> | <cost to undo>`. At
most one is written `- a) (recommended) ...`, with a line `- Why: <reason>`. A choice of ticks
has in place of options lines `- Does: <step address>` or
``- Does: <id>, <id> of `<path>` ``, the second for steps of a plan with no address.

The plan's check refuses, naming the line and the choice:

- an `after` naming a choice that does not exist or is dropped, and a circle through a choice
- a choice with no `after` and no `at`, or with both
- a choice that nothing waits on and is not `unawaited`; the gate it is written at does not count
- an `unawaited` choice that something waits on, or that is not written `at` a gate
- a choice, not `unawaited`, that no gate of its plan lands
- a step whose words give a choice's address, or `[[x]]` of one, and that does not wait on it
- options that a question put to the user would be refused for
- a step of the choice's plan that waits, directly or through other steps, on a step one of
  its `Does:` lines names and that is not ticked; the last gate's wait on every step of its own
  plan does not count
- against a plan neither approved nor finished, a choice whose waits are all ticked or are only
  other such choices, and a `Does:` step that does not exist, is ticked or is of an approved plan

A choice written `at` a gate is asked there (SAL-CN-10), and the gate is not approved without
the answer. A choice written `after` steps is asked once everything it waits on is done. The
user answers either in the command bar, in the owner's conversation, or with `salon plan answer`,
which change the same record. The answer of one not at a gate may be changed
until a task has begun on a step that waits on it.

No step that waits on an unanswered choice, directly or through other steps, is started, by
the server or by `salon task`. The rest of the plan goes on. A step's task is told the question
and answer of each choice it waits on, of its plan or another, and of no other. What comes after
a gate waits on the choices asked there, and what comes after another plan's step on those of the
gate that lands it. Answering writes
the plan's log alone: the next landing ticks the choice and writes the answer under "Decided". A
choice changed since it was answered is asked again. Until a landing writes it, an answer to a
choice not at a gate counts only while all the choice waits on is done, and a reverted landing
drops those given since the last.

A choice of ticks is answered with the letters of what is done, or `none` (SAL-CN-10).

## What the page says a plan is doing

A plan, a step or part, a task and an agent read **running** only where work happens: a task works, a
check runs, a merge is being made, or the plan's owner takes a turn. One that a pause holds reads
Paused or Pausing. Otherwise, where only the person can end the wait, it reads **waiting on you**:
a gate, a change, a choice, a `human` step, a refused landing or a checkout to clear. Where it
waits on anything else it reads **waiting**, with the cause, such as "waiting: another plan" or
"waiting: the Desk". A matter that an agent holds (SAL-CN-3) is a wait on that agent, not on the
person. An unapproved plan reads "not approved", and a step not begun "not started" where nothing
holds it. A link reads as the node it leads to, and the link from a reviewer to the step it judges
as the reviewer.

## Pause

Under a [pause](SAL-CN-15-pause.md) of the plan or its repository no task is started for a
ready step, no stalled or limited task is resumed and no checks of the plan's branch or landing
are run. A run of those checks under way finishes its running check and starts no next one;
it records no result, and after Resume what had passed is kept and the rest is run. Checks of a
task's merge that a pause holds are recorded as held, no landing is due while they are, and the
server runs them after Resume as `salon merge` does. All of it happens after Resume. Where a
[fork holds](../manual/server.md#the-desk) the task and so ends a wait of those checks for the
machine, they are recorded as held too, and the server runs them once no fork holds the task.
A recheck is refused under a pause, one waiting gives up its place, and Resume does not run it.
A landing the person approved still merges once it is the head of its merge queue, where it
needs no mend and no checks, as does a task of no plan they approved (SAL-CN-20). A landing that
needs either keeps its approval and waits for Resume.

## Human steps and landing

A trial of the work by the user is a `human` step after the gate that lands the work, never asked
at the gate (SAL-CN-10, Rules).

A `human` step or part that comes after the plan's last gate, and that no step, choice or plan
waits on, is a **follow-up**. Salon works this out from the waits: there is no mark for it. A
split step is none: each of its parts is judged by itself. An indented `- Tell:` item says how to
tell good from bad, and for a measurement a `- Due:` item gives the days until it is due, a whole
number from 0 to 3650; left out, it is due at once. The plan's check refuses a follow-up with no
`Tell:` item (`NoTell`), a `Tell:` or `Due:` item on any other step (`BadTell`), another number
of days (`BadDue`), and a wait on another plan's step that has `Tell:`, against the plan that has
the wait (`WaitOnTell`). A plan approved before follow-ups keeps its `human` steps: the check
does not refuse it, and a change to it is refused for want of `Tell:` only at a step that the
change adds or rewrites.

The landing of the last gate writes one record (SAL-CN-21) for each follow-up that has `Tell:`
and is neither ticked nor dropped, and ticks the step. The tick says that the step was handed
over to its record, not that the user did it. Records and ticks are in the landing's own
commits, so a landing that is held or reverted leaves neither on the repository's branch, and
one tried again writes the same records. Where the catalogue can give a record no address, as
where its file cannot be read, the landing is held and stays approved. Where the step also comes
after something not done, the record's text names it. Until the landing a follow-up is a step as any `human` step is.

`salon plan done <step> [--note <text>]`, or the page's Complete step, marks a `human` step
done. No agent has a tool for it. It is refused for a step that is not `human`, is dropped or
ticked, or comes after something not done. A wait on another plan, a step of one or a task is
met where the plan's branch or the repository's branch holds what it names. The mark does not
take the repository's branch in; the server does, before it starts a step that comes after the
one marked (SAL-CN-8). Until the plan's last gate has landed, the mark is
a commit on the plan's branch, so a landing shown or approved is withdrawn and its checks run
again; after that it is a commit on the repository's branch. A reverted landing takes back the
marks and drops made since the last landing. A plan is **landed** once its last gate has
landed, which ends its owner and its changes and meets others' waits on it. It is finished once
no `human` step is left neither ticked nor dropped. Until then each such step and part is a
follow-up (SAL-CN-21): what waits on the person is the follow-up, and neither the plan nor its
step does, so a landed plan leaves the plane.

`salon plan fail <step> --note <text>`, or the page's Fail step, records that a `human` step
the person tried did not work, and what did not. It is refused wherever the mark is refused, and without a note. No
agent has a tool for it. It ticks nothing, makes no commit and withdraws no landing, so what
comes after the step still waits. The latest failure of a step stands while the step is
neither ticked nor dropped, and earlier ones stay readable. A failed step is marked done as
any other. A reverted landing ends the standing of the failures recorded since the last
landing, which stay readable. `salon plan show` gives each failure. The plan's summary gives
those recorded before it was written. The repository's Desk is told of a standing failure, and
the failure then waits on the person ([SAL-CN-3](SAL-CN-3-escalation.md)). On a landed plan its
follow-up waits from the failure on, also while the Desk has the matter.
The Desk may propose a task that mends it. The failure is mended once that task is merged into
the branch the plan lands into, which the plan's log records as `stepMended`, and it is then no
longer an escalation. The step stays neither ticked nor dropped, and is the person's to try
again: it waits on the person, and `salon plan show` and the page say that it is mended, by
which task and in which commit, and keep every note. Merged is not installed, so salon says
beneath a `human` step or part that waits on the person whether the build now running holds the
work that is to be tried: the landing of each gate of its plan that the step comes after,
directly or through other steps, and the mend of its standing failure. The page says it of the
build the server runs, and `salon plan show` of the build that runs the command. It holds the
work only where it holds every one of these commits, squashes included, and a reverted landing
is none of them. Nothing is said of a build of the source tree, which may hold what is not
committed, or where the build's commit or one of the work is not in the plan's repository, as
for every project but salon itself, where there is no such work, or where git fails. The line
only tells: it stops no mark, failure or drop. A plan's owner, where there is one, is told of
the mend once and asked nothing. The person marks the step done, or records a new failure,
which the mend does not cover: the step is failed again, and the Desk is told of it with the
earlier notes.

`salon plan drop <step> --note <text>`, or the page's Drop step, gives up a `human` step or
part that failed. It is offered only where a failure of it stands, mended or not. It is refused
wherever the mark is refused, and without a note that says why. A step in parts is dropped by
its parts. No agent has a tool for it. It writes `dropped` among the step's marks and leaves
the box unticked, in a commit on the branch that the mark of done would be written on, and
records `stepDropped` in the plan's log with the note. A landed plan is read from the log, as
for a mark. A dropped `human` step or part holds nothing: what waits on it goes on, gates and
other plans included, and the plan check lets such a wait stand. A wait on any other dropped
step is still refused. A split step whose every part is ticked, or is a dropped `human` one,
is met as if it were ticked. A wait on another plan's step that no gate carries is refused as
before, dropped or not.

The page draws a step as failed, not as the person's turn, where its standing failure has no
mend, and still offers to mark it done or failed, or to drop it. A step in parts is drawn as failed where a
part of it is, unless another part is under way or is the person's turn. A landed plan names
its failed steps apart from those left to the person, and a mended step is among the latter.

## Finished

A plan whose every step and part is ticked or `dropped` is finished. A failed step is
neither until it is marked done or dropped. The landing of the last gate ticks a follow-up as
it hands it to a record, so a plan with no other `human` step left is finished by that landing,
whatever becomes of the record. Salon moves the
document of a finished plan with an address to `docs/salon/plans/done/`, with its name kept,
in a commit on the repository's branch, and still reads it there. It does so as soon as the
plan has no step left and its work has landed: after the last gate's landing, after a
`human` step is marked done or dropped, and after an approved change drops the last open step
(SAL-CN-11). Where it cannot, the landing, the mark, the drop or the change stands, and the command or
the page says why. Nobody is told where the server lands an approved landing and cannot move
the plan. `salon plan finish <address>...` makes the move then, and it is the only way for a
plan with an address that was never approved and is followed by hand, as no landing, mark or
change of salon's finishes it. A plan with no address is moved by hand, or is first given an
address with `salon plan address`. The move is refused, and the command moves none of the
plans named, where one has no document in `docs/salon/plans/`, has a step left or changes not
committed, or is approved and has a task under way, a change or a landing waiting, or work on
its branch not yet landed. Of itself salon also moves nothing while the repository's branch
is not checked out.

A plan in `done/` never waits for approval, whether or not it was ever run. The page and
`salon plan check` do not show it as one to approve, `salon plan approve` refuses it, and no
task builds or rewrites it. The same holds of a plan in `declined/`, and neither is shown as
one to approve.

## Declined and ended

`salon plan decline SAL-PL-1` ends an approved plan. Its branch is kept and tagged where it
stood, `salon/declined/sal/pl-1`, and what it had landed stays landed. Nothing of the plan
starts, is taken in or lands after that, a task of it whose review passes later is not
merged, and the plan cannot be approved again. The command then ends each task of the plan
that is running or waits, as `salon decline` does; one it could not end is named, and
declining again ends it, with `--yes` where it still runs. Every other approved plan with a step after something the
declined plan had not landed has those steps recorded in its log as never to be met, which
`salon plan show` says; the steps wait, and the rest of that plan goes on.
`plans/done/plan_execution_plan.md` has what is
decided and, in its steps, what is built.

A plan declined after its approval is declined to the plan check too, though its document stays
in `docs/salon/plans/`. The check refuses an open step of a plan not yet approved that comes
after something the declined plan had not landed, and a step that a change to an approved plan
gives such a wait. The declined plan had landed a step that was ticked when that plan was
approved, or whose gate has landed. A tick made on its branch since then is not enough, even
where a later landing carried the tick into the document. A wait that an approved plan already
holds is only recorded, as above, and not refused, so that plan's landings and changes go on.
The exception is a wait on a step that only the declined plan's branch holds: the check says
that it is not a step of the declined plan, and refuses a change of the waiting plan that keeps
the wait.

A stop from a terminal warns first. Where a task of the plan is running, the command ends
nothing and declines no plan, approved or not: it names each such task, the step under way
and how long it has run, or between steps how long the process that drives it has, and exits
6. Where the plan is declined already, it says that instead. The same command with `--yes` goes on. `salon decline` warns in the same way of a task that
is running. A task that waits, or whose driver has died, is not running, and where nothing is
running neither command asks. The page's decline has already been asked for, and gives
`--yes`.

A plan not approved is declined by the same command. Its document moves, with its name kept,
to `docs/salon/plans/declined/` in one commit on the repository's branch, headed
`[SAL-PL-1 plan] Declined: moved to plans/declined`, with the reason as the commit's body. It
has no branch, log or summary, so the commit is the whole record. The address stays taken.
`salon plan approve` refuses the plan, no task builds or rewrites it, and `salon plan finish`,
`plan_note` and the pause acts refuse it too. Each of its tasks that is running or waits ends
with "Plan SAL-PL-1 was declined.". Nothing of it has landed, so every unticked step of an
approved plan that comes after it is recorded in that plan's log as never to be met. After
that, `salon plan check` refuses a step that comes after the plan: "Step b on line 12 comes
after SAL-PL-1, which was declined." A step that is ticked or dropped is not refused. The
command answers with the document's new path, the commit, the number of tasks ended and any it
could not end. Declining again ends what is left and moves nothing, with `--yes` where a task
of it still runs, or, where nothing is left, is refused. Like `salon plan finish`, the command moves nothing on no branch, with a
merge or rebase under way, with the document not committed, or with the plan's address on more
than one document. Undoing is moving the file back and committing it; there is no command to
restore.

A plan drafted and not yet approved can end without giving what a wait names in three ways: it
is declined, its document lands with no step of the letter the wait names, or the task
drafting it is declined or rejected and its document is not on the repository's branch.
The last is recorded as the task ends, unless another task of the same address is still
under way. In each case
each approved plan with a step waiting on it has the step recorded in its log as never to be
met, as for an approved plan, and salon posts to the board, tagged with that plan's owner,
which step waits on what. The wait is never removed or rewritten, nothing starts the step,
and the step stays held until its braces are changed; `salon plan check` then refuses the wait
as a step that is not there or a plan that was declined. A document that lands with the
letter strands nothing. A plan not approved has no log, so a step of it that waits on a
draft is not recorded; the plan check refuses its wait.

A plan that ends has a summary, `docs/salon/plan-runs/SAL-PL-1/summary.md`, written from
the plan's log: each step and the tasks that did it, the landings and changes and what was
decided, what went above the owner, the budget used, and under Friction what got in the
way. A plan's last landing carries it in a commit of its own, so it reaches the
repository's branch with the landing. A declined plan's is written by `salon plan decline`
when it leaves no task of the plan under way, in a commit on the plan's branch, above the
tag; where that branch is checked out it is written into the plan's folder and not
committed. A plan declined after it finished keeps the summary it has.
