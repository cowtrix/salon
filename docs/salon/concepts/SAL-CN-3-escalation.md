# SAL-CN-3 Escalation

Kind `CN`: a project term with an agreed meaning.

## Definition

An **escalation** is work stopping to wait on someone above it. A task that escalates waits for
a person, or for an agent above it; what waits goes up one agent at a time: the plan's
owner (SAL-CN-12) where there is a plan, the Specialist that commissioned the work where one
did, the repository's Desk, the user.

## A task

A task that escalates or stops for budget is not finished: it waits until one of these is
done to it. The page offers the same moves beside what waits.

A step fails without an error in two ways. An author step that changes nothing has failed, unless a step of the task has already changed files.
An author who finds the work cannot be done as asked calls `cannot_do` with the reason
and stops. The author skips `describe_change` and `send_report`. Salon discards the
attempt's changes. The task escalates at once, whatever loop the step is in.
`decline` on a running task ends
the process driving it and everything that process started.

A retry runs the failed work again, from one step on. The first of these that applies says which:

1. A check that faulted, or failed only as the base does, runs again.
2. After an escalation because marks of a merge were left in files, where the marks are still there,
   or the files still cannot be read, when the task is retried: the retry counts as of the last step
   of the work, with a note or without. Where the workflow has a loop from that step, the step the
   loop goes back to runs, and with no loop the last author that the step verifies. Once no mark is
   left, the items below decide, and the failed step they speak of is the one the task stood at: the
   review, or the gate after an approval. Where the task has then also been brought up to date since
   the escalation, it is retried as a finish is (below) and not by those items.
3. Where the workflow has a loop from the failed step, the step the loop goes back to runs.
4. With no such loop, a review that failed the work goes back to the last author before it that it
   verifies, and a failed check to the last author before it.
5. Otherwise the failed step runs again: an author that failed, a reviewer that gave no review (no
   answer, stopped at its time, `cannot_do`, a scope violation), or a step with no author before it.

A loop decides what salon does by itself after a failure; a workflow with no loop from a step
still escalates at its first failure there. An author run again that changes nothing passes where
a step of the task has already changed files, and the steps after it run again: the note or the
author's new account may give the proof a review wanted.

Every note a task is retried with is kept, and may amend what the task asks. A later note replaces
what it contradicts in an earlier one, and the latest is marked where a step is shown more than one.
A retry after an escalation gives every loop its limit once more. Where the finish itself could not
be made, a retry with no note tries only the finish again. Where the task has been brought up to date
since, the first check after the last author runs instead, or with no check the step next after that
author, and every step after it, so that they see what was taken in; a gate opens again after them.
Retried with a note, it counts as of the last step of the work, and with no loop from there the work
goes back to that step's author, though it passed. Work that passed and was refused at its finish for
marks of a merge, or because a Specialist's grant did not allow it, is retried this same way only
where the task has been brought up to date since and no mark is left; otherwise the list above
decides. A retry of work that had passed is refused where the task's branch was moved with nothing
recording it: `salon update` records a merge made by hand. It records marks taken out by hand
too, where the task waits because marks of a merge were left in its files, the branch is at one
commit whose only parent is the head the task expects, that commit changes only files that had
marks left, and no mark is left in them. The task's base stays, and the branch's news is then
taken in as for any task, where that would not conflict. The author
is told that the work passed but the task could not be finished, and is given the escalation's
reason, as salon's words to the person and not as instructions. So is an author that runs again
because marks of a merge were left in files.
A step stopped before it ran, as one holding `search` is where no key is set, runs on a retry as it
was about to: it is still told why it was sent back, and keeps its earlier note unless the retry
brings a new one.

A pause (SAL-CN-15) leaves what waits where it is. While the task is held, a gate's approval
still merges, a retry, a send back, an answer or an added budget is recorded with the next step
left until the task is resumed, and the task can be declined. An agent's turn that an abort cuts
has not ended with nothing done and has not failed, so it passes nothing up. A task's merge
waits its turn in a merge queue (SAL-CN-20), and a pause does not end that wait.

## Work a Specialist commissioned

A Specialist's task in a plan goes to the plan's owner, then the Specialist, the Desk and the
user. One of no plan goes to the Specialist, then the Desk; it waits on the person all the
while, and the Desk's line reaches them in its conversation. Each passing carries what the
agent below said: what is known, what remains uncertain, who must decide and a recommendation
where there is one. Passing a question up is a successful outcome. Approval gates stay with a
person.

The Specialist has `retry_task` and `pass_up` for this, within its own effective grant. A
matter goes on by itself, without its line, where its turn ends with nothing done or fails, or
it can be given none: it is not active, is paused or at a limit, has no grant in effect, or
nothing gives Specialists turns. Once a matter has passed up, or the person has acted on the
task, its act is refused. Nothing in salon gives a Specialist an automatic turn yet, so today
every such matter goes on by itself.

A Specialist may also raise a **gap** it found itself, with no task behind it: a question of
whether a workflow is its own, or a need outside its grant. It calls `pass_up` with `about` empty
and a `line`, and a `title` where wanted. That matter goes to the Desk alone, kept in the
Specialist's conversation as passed by it and told to the Desk once, in the Desk's conversation, as
raised by that Specialist, which gives the Desk a turn. A gap raised while the Desk's turn runs is
told at once and answered at the Desk's next turn; it starts no second one. No tool of the Desk's
settles it and it passes nothing up with `pass_up`. It may propose work, or a wider definition, that
would meet it, and says what it makes of it for the user, who reads its reply there.

A turn on a gap that failed, was refused or was cut off does not answer it: the Desk is asked once
more, at once. A gap is tried twice at most, then waits, and a message to the Desk has it answered.
A turn that was aborted, or ended at the provider's limit, is no try.

## In a plan

The owner has two tools for a task of its plan that waits escalated. `retry_task` has it
run its failed work again as a retry does (above), with a note, and, given another task of the plan to come
after, once that task is merged and this one is brought up to date with the plan's
branch. `update_task` brings it up to date and leaves it waiting. Each only records what
is asked: the server does it at its next look, once, as `salon retry` and `salon update`
do, and tells the owner where a retry could not be made and how a bringing up to date
went. `salon update` merges the plan's branch, or for a task of no plan the branch the
repository is on, into the task's work; one that would conflict is not made, and the
task says why. Like `retry` and `resume` it runs on the build in use.

`add_budget` is the owner's tool for a task of its plan that stopped at a budget of its
own: it adds tokens to that budget, no more than the plan has left, and the server then
does it as `salon budget` does and tells the owner only where it could not.

A stop at twice the step's estimate ([SAL-CN-13](SAL-CN-13-plan-budget.md)) is not one
for the owner. It has no `add_budget` for it, and the stop is no escalation of the plan:
it is not passed up, and waits on the person from the start. The owner is told of the task,
as it is of one stopped at the plan's budget. An addition the owner asked for before the
task reached this stop is not made.

What of a plan waits on someone above its tasks goes up one agent at a time: the plan's
owner, the repository's Desk, the user. It is a task that waits escalated or stopped at a
budget of its own, a check failed on the plan's branch, a conflict no task mends, a step
that can no longer be met, or the plan's budget used up. A conflict that the server is still to
start its own mend of is none of these, however long that mend waits, unless starting it
failed or a task's check fails on the branch ([SAL-CN-9](SAL-CN-9-plan-branch.md)). The owner is told of the matter and
given a turn. It settles it with a tool of its own, or passes it up with `pass_up` and a
line; a turn told of it that ends with neither, fails or cannot be given passes it up
without one, and what has gone up is no longer the owner's to act on. A check that
fails on the branch does not go up while a mend the owner asked for is to start or is
under way. For an hour after a mend is merged it goes up only by the owner's `pass_up`,
not by a turn that ends or fails: the checks run again on that merge end it or fail
anew. The owner is told the end of what a failing check printed.
The server then tells the Desk, with what the owner said, and gives it a turn; the Desk
has no tool that acts on a plan, and its `pass_up`, or its turn ending, passes it to the
user. A turn that ends in words, with no way for the user to act, is warned of by salon
and given one more turn in the same call before the matter goes to the user; the Desk may
call `no_action_needed` with a line of why, in place of offering a way to act. Each passing is recorded in the plan's log, and `salon plan show` says what is
with the Desk or waits on the user, with what each agent said. Nothing a task or a plan
does waits on an agent's turn that was not waiting before.

A `human` step the person failed ([SAL-CN-7](SAL-CN-7-plan.md)) is the one matter of a plan
that does not begin with its owner. While the failure stands it is with the Desk from the
start. The server tells the Desk of it, with the person's note and the earlier ones, and
gives it a turn, for an approved plan that is not declined, one that has landed and so has no
owner too. The Desk may propose a task of no plan that mends the fault, naming the step as
`mends`. It cannot pass or fail the step. The failure goes to the person by its `pass_up` or by
its turn ending, as other matters do. It is held back while that proposal is open or its task is
neither merged nor ended, so the person is asked about one thing at a time: the proposal, then
its task. It reaches the person only where that comes to nothing (declined, withdrawn, dropped,
ended unmerged, merged elsewhere, or unreadable). A landed plan is different: its failed step
waits on the person as a follow-up (SAL-CN-21) from the failure on, also while a mend is
proposed or under way. The owner, where the plan has one, is told once
and asked for nothing. A step failed again is a new matter, which an earlier mend neither holds
nor ends. The matter ends once the failure no longer stands, or once a task that mends it is
merged into the branch the plan lands into, which salon records as `stepMended`.

A follow-up record the person marked failed (SAL-CN-21) is told to the repository's Desk in the
same way, once for each failure, with the earlier notes. It waits on the person from the failure on,
and a mend does not hold it back; the Desk's `pass_up`, with the record's address as `about`, adds
its line to the record. The matter ends once the record is ended or marked failed again, or once a
task that mends it is merged into the repository's branch, which salon writes into the record.

The owner acts on a task only so often before someone else has: `salon.json`'s
`"escalation": { "acts": 1 }`, counted for each task over `retry_task` and `add_budget`.
At that number its tools for the task are refused, it is told so when the task waits
again, and it passes it up. A task the user moves on from an escalation is counted from
nothing again.

A task whose agent called `cannot_do` is told to the owner as that, and the note of its
`retry_task` may be as long as a brief: that is the brief written again. `mend` is the
owner's tool for the plan's branch: the server starts one `reviewed` task of the plan,
told what failed or conflicts and then the owner's text. It is for a conflict that no
mend is under way for and that the server is not about to mend by itself
([SAL-CN-9](SAL-CN-9-plan-branch.md)), for a check that fails on the branch, and for a landing
or a merged task the user sent back. Where nothing but such a conflict waits to be mended, the
tool is refused and says so. `salon task <workflow> --mend`
starts the same for a failing check or a landing or task sent back, a task for no step cut at the
plan's branch. Its
merge ends an escalation from a task's merge by its own checks, and ends one from a taking
in. The checks of such a merge, and the landing's, are carried or skipped by the same rules as
any other. The owner's mends are counted as its acts are, for the branch, until the branch
stands clean, and from nothing
again when the user sends a landing or a merged task back.

`pass_up` takes `about`, a `line` that says only what differs this time, and, where wanted,
a `title` of at most 60 characters and a suggested act as JSON, `{ "act", "amount", "reason" }`.
The act is under the rules of a report's suggested act: never decline or revert, an
amount more than zero and no more than the budget, a reason of at most 120 characters. The
words of an escalation do not tell the person to run a command. A suggested act carries no
agent's words. A Desk's draft (`draft_act`, in the manual's server page under "A draft from the
Desk") is the one exception: a text the Desk wrote for a retry with a note, a send back or a
message, which the person reads, may edit and sends; nothing is sent without their press. Calls with only `about` and
`line`, and escalations and logs from before the title, still work and are drawn as they were.

A Desk may also give a step's full address as `about`, such as `SAL-PL-100b`, without having
been told of it, to offer the person a press of their own. A gate is taken only while its
landing waits for the person's approval. A `human` step or part is taken while the person can
complete it, tried or not, with a failure standing or not. The call gives no suggested act:
salon suggests `approve` for a gate and `complete step` for a step. It is refused where nothing
waits, where the step is neither a gate nor the person's, and where the same offer was made.
The offer is bound to the landing's commit, or to the step's last failure, so a newer landing
or failure is another matter. One rule reads from the plan whether that matter still stands,
and if not what became of it: the landing was sent back or landed, another landing waits, the
step is done, dropped or failed again, the plan was declined, or else it no longer waits. A
reverted landing counts as sent back.
The owner and a Specialist offer nothing this way.

The person answers in the command bar: an escalation that waits on the person is a pending
item in the conversation of the one who passed it up. It stands inside the Desk's message of the
turn that passed it up, at that time; with none it stands in a row of its own saying what it
belongs to. It has its title, the reason and the
suggested act as its button, asked about before it acts. The column keeps the detail (title,
who has it, its text folded behind a button that opens it) and a way to the bar, and draws no
suggested act. An act the toolbar no longer offers is not drawn, and the item ends once the
escalation is answered elsewhere. A plan out of budget
offers the amount suggested, where one was given, and otherwise a quarter of its budget or
what brings the budget past what is used, whichever is more.

The Desk's one power over a plan is `add_plan_budget`: once for a plan, when the plan's
budget being used up has reached it, by at most the part `"escalation": { "topUp": 0.25 }`
gives of the plan's budget, by more than the plan is over, and by no more than the
repository has left of its limit. The server adds it at its next look and resumes the
plan's tasks that had stopped for the budget. Offering a press at a step adds no power: the
person presses, and the Desk still approves no gate and completes no step. The Desk is also told in one line, with no
turn of its own, when a plan lands, waits at a gate or is declined.
