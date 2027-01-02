# SAL-CN-10 Gate

Kind `CN`: a project term with an agreed meaning.

## Definition

A **gate** is a step of a plan, marked `gate`, where the plan stops until the user decides on
what its branch holds. A **landing** is what a gate carries to the repository's branch when the
user approves it.

## A task's merge gate

A task of no plan has a gate too: a step of its workflow where the person approves the merge of
that one task. The rest of this page is about a plan's gate unless it says otherwise. Where the
task leaves a [follow-up](SAL-CN-21-follow-up.md), the task's merge gate shows it before the person
approves: its title, what to try or measure, how to tell good from bad and when it is due.

## Choices and Read lines

A choice written `{at k; choice}` (SAL-CN-7) is put at the gate `k`: it waits on what the gate
waits on, the gate is passed only once it is answered, and whatever waits on it waits on the
gate too. A gate may also name what is to be shown there, a line beneath it each:
``- Read: `<path>`, "<heading>"``, or the id of a list item in place of the heading;
`- Read: account of <step address>`; and ``- Read: added lines holding `<words>` ``. The plan's
check refuses a `Read:` line beneath a step that is not a gate.

With the quotations (below), salon records each unticked choice written `at` the gate, one
marked `unawaited` too. `salon plan show` prints each with its address, its whole question, its
options and its answer. `salon plan answer SAL-PL-1c <letter or words>` answers one: an option's
letter, words, or both, as `b but keep it small`. The letter is an argument of its own: the first
argument is read as a letter only where it is one of the choice's, so a quoted sentence, as
`"b but keep it small"`, is all words. An answer that is a single letter of no option is refused.
An answer may be changed until the gate is approved, and a gate shown again keeps it, unless the
choice's question, options or `Does:` lines have changed since.

A choice of ticks, one with `Does:` lines, offers every step those lines name, lettered `a` to `z`
and then `aa` and on, however many there are. Each option quotes the step's line as the commit has
it, or says it is not found, and says where the step is the only one left unticked in a file that
is not a plan with an address; salon leaves such a file where it is. It takes several letters,
apart or with commas, as `a c`, or `none`, and any words after them; `none` is an answer, and words
alone are not. The answer is kept where a named step's line changes or is ticked. The landing ticks
the steps picked in their documents, in a commit of its own on the plan's branch that is merged
with the landing; a step written `- [ ] R9.` or `- [ ] **A1**` is found by that id, and nothing
else in the file changes. A step ticked meanwhile, no longer found, or of a plan that is approved,
which ticks its own steps, is not ticked: `salon plan decide` and `salon plan show` say so, and the
plan lands all the same.

Approving is refused while a choice has no answer, and the refusal names those. Sending back,
reverting and declining are not refused for that. Approving is also refused while a fork holds
the gate's task, the landing's plan or a step the landing holds, and the refusal names the fork.
A landing already approved still merges. Sending back and declining still work. Where an approval waits for the repository's branch to be taken in and the
gate as then shown has a choice with no answer, nothing is merged: the approval is withdrawn and
the gate stays shown. The landing's commit ticks each answered choice and writes its answer under
"Decided" in the plan's document, headed with the choice's address and title, so that what waits
on a choice starts after that. A reverted landing's answers are not kept: those given at its
gate, and those to choices not at a gate given since the last landing. The page does not yet
show or take answers.

When a landing's checks pass, whether run as usual or again on asking, salon quotes each
`Read:` line, as the plan's document at the commit that passed has it, and records the
quotations in the plan's log before it records the gate as shown. A gate shown again after the
branch has moved is quoted again. `salon plan show` prints them under the gate, and the page
shows them in the landing's section. What is quoted, from that commit and never from the
checkout:

- A heading: what stands under it, up to the next heading of its level or above.
- An id: the list item labelled `R9.`, `**A1**`, `**N1. A title.**` or `[[a]]`, or else
  numbered so, with the lines indented beneath it.
- An account: the last message of the author step of each task of the step, or of its parts,
  each under its task's address where there is more than one. The tasks are those the plan's
  log has merged for them and those their ticks name (`{by SAL-TK-7}`), which include a task
  that built the step before the plan was approved. With the words, the `gateQuoted` record keeps
  a [reference](SAL-CN-16-reference.md) to the record that finished each attempt they were taken
  from, one for each task, without repository key or checkout.
- Added lines: those holding the words, with their case, among what the landing adds to the
  repository's branch, a block for each file. Salon's records under `docs/salon/tasks/` are
  written last, and the gate's own line that asks is left out.

A quotation keeps at most 4,000 characters, ends at a line and says how many were left out.
A file, heading or item that is not there, a binary file, a step with no such task (as one
ticked by hand, or the person's) and a record that cannot be read are shown as not found.

Each quotation shown has an exact identity: the repository's key and checkout, the plan, the
identity of the plan's log, the gate, the commit quoted, the number of the `gateQuoted` record in
that log and the place among its quotations. The caption is no identity, since two quotations may
share one. The commit is the record's, which for an approval carried to a newer commit is not the
landing's. Where another log stands where the named one stood, the quotation is neither sent from
nor read. An identity from before the log's was kept is read without it.

An account's **origins** are the step and attempt of each recorded reference. A quotation from
before references were recorded has one only where exactly one successful author's finish of the
step's tasks holds its words, or, where it was cut, begins with them; salon then says it matched
them by their words. Where none or several do, or a reference does not resolve, salon says which
and names no other attempt. A quotation of another kind has none.

A quotation is a **current source** while the landing that waits at the tip of the plan's branch,
or is approved and not merged, quotes it from that record. It is an **earlier source** once the
landing is quoted again, even at the same commit and in the same words, or is withdrawn and no
longer shown, sent back, rejected, merged, or, not being approved, left behind by the branch. The
earlier record stays in the plan's log and is read from there, by its number; salon never puts another quotation, the
checkout or the branch in its place. Salon resolves a source to be sent only where it is current
and its landing is shown and not approved, and to be read in either case. A reference made for one
checkout resolves in no other that is later listed under the same key, a clone included; another
checkout put in the same folder is not told apart.

## What the owner adds

Where the server gives a plan an owner, a gate whose checks passed is held for one turn of the
owner before it is shown, and the repository's branch is not taken in meanwhile. The owner adds
with `show_at_gate` (SAL-CN-12): references as `Read:` lines write them, findings, marked as
the owner's, and choices. An added choice takes the next free letter and holds the steps it
names, and the limit on a plan's steps and choices (SAL-CN-11) holds for it. It is kept in the plan's log until the landing's commit writes it into the plan's
document. A reverted landing drops it. `salon plan recheck` run from the command line holds
no gate.

The findings of a gate also include, for each step it waits on that lists its files in a `Files:`
item (SAL-CN-7), each file the step's task changed that the step did not list, whatever the
gate's `Read:` lines are. The plan's own document is not counted. No step is refused for it.

## Recommendations

The Desk and a Specialist can record that they recommend approval of something that waits on the
user. It is advice. It approves, starts, merges and sends nothing, gives no one a turn and makes
nothing count as waiting. The user decides as before. Where there is no recommendation, that says
nothing for or against. A plan's owner and the agent of a task's step cannot give one.

The agent first reads the thing with `read_waiting`, which gives a mark. It then calls
`recommend` with that mark and a reason of one line, at most 120 characters. The call is refused
where the mark is no longer the mark of what waits. The record is kept in the log of the agent's
conversation, with the checkout it was made in. A later recommendation of the same thing by the
same agent replaces its earlier one. `withdraw_recommendation` takes back only the caller's own.

Five things can be recommended. Each recommendation holds for what stood when it was made.

- A task at a gate, named by the task's address. It holds for the gate as it was opened, and the
  commit of the task's branch.
- A landing, named by the gate's address. It holds for the landing's gate and commit.
- A plan not yet approved, named by the plan's address. It holds for the text of the plan's
  document. A byte order mark and the kind of line end do not count.
- A change to a running plan, named by the plan's address. It holds for the change's number.
- A proposal, named by its `PR` address. It holds for that proposal.

These do not wait on the user, so they cannot be recommended:

- A task whose gate goes to the Desk, and a task at its final gate whose summary is not yet
  recorded.
- A landing that is approved and being merged.
- A plan that is finished or declined. Where only a landing of a running plan waits, the gate's
  address names it.
- A proposal that is being approved. A fork or a draft is not a proposal here.

Who is refused:

- Neither the Desk nor a Specialist recommends its own proposal.
- The Desk does not recommend a task that it started.
- A Specialist does not recommend a task that it proposed or that runs as its own.
- A Specialist does not recommend approval of a plan that carries its `Specialist:` line, nor a
  change that it asked for. It may recommend that plan's landings and its other changes.

A recommendation of another checkout does not count here. One that counts is in one of three
states. salon works the state out from what stands now and records no end.

- **Current**: the thing waits and is what was recommended.
- **Stale**: the thing still waits, but it has changed. The task's gate was opened again or its
  branch has a new commit, the landing has a new commit, the plan's document changed, or another
  change waits.
- **Over**: the thing no longer waits.

So where a failed recheck takes a landing away, and a pass shows the same gate and commit again,
the recommendation is current again.

A task's branch can move while its gate waits, without the gate being opened again. salon commits
the task's summary after it opens the final gate. A reply to a question can be committed to the
task's branch. A commit can also be made by hand. So a recommendation of a task holds for the
commit too. A task at its final gate does not count as waiting until its summary is recorded. salon
does not record a commit made by hand: `read_waiting` and `recommend` treat such a task as not
waiting, and a decision on it is refused.

The page shows a recommendation where it offers Approve: under the acts on a task, a plan's
approval and a landing, on an open proposal and on an open change. A current one has a tick, its
giver and its reason. A stale one is a muted line with no tick. One that is over is not shown.
For a task that waits at a gate and has a recommendation, the server looks at the task's branch
as well, so that a commit made by hand takes the recommendation off the page. What the page
draws is in [the page's manual](../manual/page.md).

## What a landing shows

The landing's section, on the plan and on the gate's step, shows in this order: the gate's
text, the quotations, the pictures the landing's tasks chose, the owner's findings, what the
reviews left unsettled, the carried checks and the checks left out, and last the landing's
size, which opens its diff. A part with nothing in it has no heading.

The **landing's tasks** are those the landing brings, whether or not its gate waits on their
steps. They are the tasks in the plan's log that build a step or a part, are merged by the
landing's commit, and are not dropped, discarded or landed. To them are added the tasks the log
does not hold that a tick names in the plan's document at the landing's commit, where the
document did not have the tick at the commit the landing's diff starts from. A task in the
plan's log has landed once a landing that holds its merge is merged. A task that mends the
branch belongs to no step and is not shown.

Each task is read whole, as for its approval summary. The pictures it chose are grouped under
the step's address. What is unsettled is what that summary says is: the findings to fix,
unverified and to follow up of its last work and reviews, each under its step's address. A task
that cannot be read is named as such with its step, and the others are shown. Where the plan or
its log cannot be read, the landing says that the tasks cannot be read.

The size is counted from the whole of the difference git gives between the commit of the
repository's branch that the plan's branch last held and the landing's commit, both while the
gate waits and while an approved landing waits to be merged. The diff shown is cut after
200,000 characters and says how many more were removed. Where the difference cannot be read,
the landing says that its size cannot be read and shows everything else.

## Rules

A landing's checks wait, as they do for checks owed after a taking in, while the checks of a
task's merge that a [pause](SAL-CN-15-pause.md) held have no result, so no gate is shown before
those have run.

A gate asks only what the user can judge from what the gate shows: checks, reviews, quoted text
and choices. It never asks the user to try, run or use the work, which has not landed. A proof
that needs the user to use the work goes in a `human` step (SAL-CN-8) after the gate that lands
the work. The user tries the landed work where the user uses it, such as the installed build, and
records a bad result with Fail step (SAL-CN-7). A step, gate or choice that builds on the work
does not wait on that `human` step, unless it relies on the verdict. The plan's texts say this to
planners, reviewers and owners. The plan's check does not test it. Where such a step comes after
the plan's last gate and no step, choice or plan waits on it, it is a follow-up: the check asks
it for a `Tell:` item, and the landing of that gate hands it to a record (SAL-CN-7, Human steps
and landing).

A plan at a gate starts no step. A gate is reached when every step it waits on is ticked on
the plan's branch, and whatever it comes after outside the plan is met. Once every task of
the plan has ended, the plan's branch takes in the repository's branch if that has moved,
and the landing's checks are run on it: those `salon.json` names in
`"landing": ["build", "process"]`, or the checks a task runs where it names none. When those
not advisory pass the landing is recorded in the plan's log as shown, and when one of them
fails none is and it is an escalation about the branch, which holds the plan only at that gate; checks that
failed are run again only when the branch has moved. A run of the branch's checks that ended with no
result, cut off or its server gone, is gone on with on the same commit by the next run there, after a
merge, after a taking in or at a landing: what had passed with the same command and settings is kept
and named as kept, save salon's check of the plans. A result recorded at the commit ends that. Runs of
one plan's branch at one commit take turns. A gate is under way while its landing's checks run or wait their turn, and
until the landing is shown or its checks fail; checks run for a task's merge or for taking in leave
the gate as it was. On the page its step reads running while those checks run, and "waiting: a
check's turn" while they wait their turn. Shown, it waits on the person. Approved, it reads running
while it merges, "waiting: a turn to merge" behind another merge, and "waiting on you" where the
merge was refused. A gate shown stands though the
repository's branch moves. It is withdrawn when a task is merged into the plan's branch;
the merge's checks are carried or skipped by the rules of a check's `ignores` and may run none,
and a landing carries from the branch's runs for the checks that are not `landing: true`. A merge's
run and a taking in's read a landing's results at the very commit they check, and at no other,
so that runs at one commit share passes and run a failed check again. A check
those runs carried counts as passed at the commit it was run at; a pass got only on a rerun is
carried to no other commit. A check of the plan's branch that is not carried is skipped, after
a merge, after a taking in or at a landing, where its newest run behind the commit did not
fail, or there is none, and the commit differs from the repository's branch as the plan's
branch holds it only in paths the check ignores. A skip is no pass, and nothing is carried
from it. So a plan of documents only lands with no such check run. A skipped check is shown as
skipped, with why, apart from those carried, and never as passed: on the plan's page, in `salon
plan show`, in the plan's summary and in the plan's log as a task reads it. Where every check of a
run was carried or skipped, each of these says that no check was run, also where the run left an
advisory check out. On the page and in `salon
plan show`, a check that `salon plan recheck SAL-PL-1 --all` has since run at the commit is no
longer named as carried or skipped there. A gate shown is
also withdrawn when a task's checks of its merge fail, which is an escalation of its own.
A check given as `{ "run": "...", "landing": true }` is for landings only: `landing`
must name it, and a workflow whose check step names it is refused.

Such a check may be advisory, as `{ "run": "...", "landing": true, "advisory": 20 }`: a whole
number of minutes from 1, refused without `"landing": true`. It runs among the landing's
checks, in the order `landing` names them, and its result is shown with theirs, in the Checks
section and in `salon plan show`. Its failure or timeout does not hold the gate and is not
carried to a later run: where this concept speaks of a landing's checks failing, it is not
counted. A check that is not advisory ends the run when it fails, so an advisory check after it
does not run. The minutes are the advisory check's own limit, on its run alone and not its wait
for a turn. The gate is shown only after it ends, so it can delay a gate though it cannot fail
one. Like any check it is run once more after some failures, as a fault or a few named tests
that failed, but not after it was stopped at its limit: that run says all it will say. So the
delay can still reach about twice its minutes, and its waits come on top. The plan holds no place
for the repository's branch meanwhile, unless approved (SAL-CN-20), so its run is then no head's
command, and the delay has no bound while heads ask for the machine (SAL-CN-6).

Where the landing is approved already, and its checks run again only because the repository's
branch was taken in, an advisory check is not run: it could not change what lands. One that can
be carried is carried as usual, and one that can be skipped is skipped; neither is named as left
out. An approval given while the checks run leaves none out. A check left out is neither carried,
skipped nor passed. The Checks section, the gate and `salon plan show` name it as not run on that
commit, also where the approval is then withdrawn and the gate stays shown, until `salon plan
recheck SAL-PL-1 --all` runs it. The plan's log, as a task reads it, names it with the landing's
checks.

`salon plan show SAL-PL-1` says what waits, each task of the plan under way or stopped, and
where the difference the landing holds is written. `salon plan decide SAL-PL-1 approve` lands it: the gate is ticked in the plan's
document, the stretch is put on the repository's branch as one commit, and the plan's steps
after the gate start. Where the repository's branch has moved since the gate was shown,
the approval stands while the server takes that in and runs the checks again, leaving out the
advisory ones, and the plan lands without a second asking if they pass. It takes the branch in
once its place is the head of the branch's merge queue (SAL-CN-20). A conflict found then keeps
the approval: salon mends it, runs the checks and lands. A failure of the checks, or a mend that
escalates or is declined, withdraws the gate and the approval, and so does a commit made by hand
on the plan's branch. A landing that the checkout would not take is not made.

The commit a gate lands as has one parent, the repository's branch's tip. Its line holds the
gate's title and its body names the tasks it carries. The repository's branch gets no merge commit: it is only moved
up to that commit. The plan's branch moves to the join (SAL-CN-9), and the stretch is tagged
`salon/landed/sal/pl-1`. The plan's log records the stretch, the squash and the join before any
branch moves. A landing cut off after the repository's branch moved is finished from that record
before salon does anything else with the plan, declining it included, and it can no longer be
withdrawn or reverted. A stretch already tagged is not tagged again.
`salon plan done`, `salon plan drop` and `salon plan finish` likewise only move a checked-out
branch up.

With `"landAs": "merge"` in `salon.json`, the repository's branch is instead moved up to the
plan's branch, by a merge commit where a fast-forward will not do, and the plan's branch stands
there too. `salon plan done`, `salon plan drop` and `salon plan finish` then merge into a
checked-out branch. The setting is read when the landing is made.

Where the repository's branch is checked out and its folder holds uncommitted changes to files the
landing also changes, git refuses the landing. Salon records that in the plan's log as
`landingRefused`: the gate, git's reason in one line, and the files in the way (the folder's
uncommitted paths that the landing changes). The plan gives up its place in the merge queue. It is recorded once, and again only where those files
change. The approved landing is then a stop for the person, not a wait: the page and
`salon plan show` say "Commit, stash or discard" those files in the folder, "and salon merges by
itself". The scheduler looks again at its usual tick, and not while any of the named files still
has changes. Once they are gone it makes the landing, and the stop clears with it, as it does where
the approval ends some other way. A log with no such record reads as before.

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
whose work a reverted landing discarded is not sent back, nor one of a plan that has
ended.

`salon plan decide SAL-PL-1 revert` reverts the landing, and the stretch is discarded. The plan's branch is tagged where
it stood, `salon/rejected/sal/pl-1`, and set back to the repository's branch, where the steps
of the stretch are unticked; a plan's branch that is checked out is not moved, and the
revert is refused, as it is while a task of the plan is under way. The owner is told the
reason and may propose a change, or the same steps again. Nothing of the plan starts, is
taken in or lands while the revert stands. It ends when the user approves that change,
and the steps of the stretch are then started again; `salon plan decline` ends the plan.

On the page a gate's acts are in the plan's toolbar: Approve, Send back and Decline, with
Revert… in a menu, which asks with the number of steps that lose their ticks. While a choice
of the gate has no answer Approve is off and says how many wait. A choice is answered in the
command bar, in the plan owner's conversation, by its own options or in words, never from the
toolbar or the column; `salon plan answer` remains in the terminal and changes the same record.
The page's Approve, Send back and Revert of a landing name the landing that was shown, and are
refused where another landing waits than that one: nothing is recorded and salon says that the
work has changed. A choice with no answer still refuses approving alone.

## Why a gate asks again

A gate is where a plan stops until you approve what it holds, and an approved landing is then
merged. Where your approval of a gate is withdrawn before that, by anything but your own act, the
plan's page and the gate's, and `salon plan show`, say so in plain words:

"Gate <letter> was approved <date and time>, and that approval was withdrawn." One sentence on why
follows it:

- A choice the gate asks had no answer when the landing was to be merged: "A choice at the gate
  had no answer."
- Someone committed to the plan's branch by hand, or moved it: "The plan's branch was changed by
  hand after the approval."
- The gate was found ticked in the plan's document, though salon had not landed it: "The gate was
  ticked on the plan's branch, and not by its landing."
- A Specialist that did some of the work may no longer land it: "The plan holds work that its
  Specialist may no longer land."
- A conflict with the repository's branch could not be mended: "The mend of the conflict with
  <branch>, <task>, was given up.", or "… did not end in a merge."
- A check of the landing failed: "The landing's checks failed."
- A check failed once a task was merged into the plan's branch: "A check failed after a task was
  merged into the plan's branch."
- A check failed once the repository's branch was taken in: "A check failed after the
  repository's branch was taken in."
- All the checks were run again on asking, and one failed: "All the checks were run again, and one
  failed."
- A task, other than the mend of a conflict, was merged into the plan's branch: "A task was merged
  into the plan's branch."
- A step was marked done: "A step was marked done on the plan's branch."
- A step was dropped: "A step was dropped on the plan's branch."
- A change to the plan that touches the gate was proposed: "A change to the plan that touches the
  gate was proposed."
- The repository's branch conflicted with the plan's, and the approval did not stand through it:
  "The repository's branch conflicted with the plan's branch."
- Anything else: "Salon withdrew the approval."

It is said from then on, whether the gate is shown or the plan is still on its way back to it.
The first cause is the one said: a later failure, a later taking in or a later run of the checks
leaves it. It ends when you approve the gate again, send its landing back, revert it or decline
the plan, or when the landing is merged. So what you send back, revert or decline yourself says
nothing of the kind: you know why. Where the gate was ticked by hand, it may not ask again, and
the words stay all the same.

A repository's branch moving under an approval is no withdrawal: salon takes it in, checks again
and lands without asking. Neither is the mend of a conflict that succeeds.

An approval withdrawn before salon wrote these sentences is said too, worked out from the plan's
log.
