# SAL-CN-11 Plan change

Kind `CN`: a project term with an agreed meaning.

## Definition

A **change** to an approved plan alters its steps, territory or budget. Its owner proposes it,
and the user approves or declines it.

## Rules

A plan that is not approved has at most 23 steps and choices, one for each letter from `a` to
`z` but `i`, `l` and `o`, so that it does not take on the work of several plans. A change to an
approved plan may take it to 31, lettered `aa` to `ah` past `z`, each taken in order and only
where every letter before it is used: a dropped step still counts and keeps its letter, which
tasks and other plans cite, so a full plan that runs would otherwise have no room even for a step
in which the user tries the work.

A Specialist may ask the plan's owner for a change, with `ask_change`. The request is kept in the
plan's log and is not the user's instruction. The owner answers it with a change that names the
request, or declines it with `decline_change` and a reason. Salon tells the Specialist what became
of it: declined, put to the user, approved or declined by the user, taken over by a later change
that names it, closed as replaced by one that does not, or left with no answer coming because the
plan ended or the owner's turns on it did. A request closed as replaced or unanswered is answered
by nothing more, and the Specialist may ask again.

The owner takes back its own change with `withdraw_change` and a reason. It takes back the newest
change that is not decided: the one asked for and not yet put, where there is one, and otherwise
the one that waits on the user. One not yet put is never put, and the user never sees it. One that
waits is recorded in the plan's log as taken back, so the steps and gates it held go on as after a
declined change. It can then be neither approved nor declined, and after an approval or a
declining nothing is taken back. A change taken back is not counted as declined by the user.
`salon plan show` says that change N was taken back, and why, until another change is put; the
owner's conversation on the page keeps it with the other past changes while the plan runs. A
request that the change answered is open again: its Specialist is told, the owner is
told of it once more, and the owner's turns on it are counted from that telling. A request that an
earlier change had closed as replaced stays closed. The owner may also propose again before salon
has put its change, and the new one takes the place of the old. A proposal that is refused leaves
the old one as it was.

A change to an approved plan is proposed by its owner, with `propose_change`: step lines as
the plan's document writes them, a line for the user, and where they are to change the
territory and tokens to add to the budget. A line with a step's letter takes that step's
place, one with a new letter adds a step after the one given before it, a line the same as
its step only says where the next goes, and the mark `dropped` drops one. A step that is ticked or dropped is not changed, nor one a task is
doing. Salon runs the plan's check on what the change would leave and refuses one that does
not pass. A letter held by a choice that the owner added at a gate (SAL-CN-10) is refused. The
server records it in the plan's log as waiting, in the place of one that
waited, and `salon plan show` gives its number, the owner's line and its difference from
what was approved. A change that adds a path to the territory names each step the path is
for, in a line of its own such as `For: b`. A named step that is started or done cannot be
held, so salon then refuses the change, unless it also adds or alters a step that lists a
file under the path in its `Files:` item. A step is done where it is ticked or a task of it
is merged. It is started where an unmerged task of it has not escalated (SAL-CN-3): the task
runs, waits its turn, is at a gate, asks, is at a provider's or the repository's limit, or
its log cannot be read. A step whose unmerged tasks have all escalated can be named, since a
continued task takes the plan's territory (SAL-CN-8). The task is retried after the change
is approved, because a retry before that runs with the old territory. While a change waits,
the steps it alters and the steps its `For:` lines name do not start, a gate it alters is not
shown, one shown already being withdrawn, and the rest go on. Those steps do not start from
the owner's asking already, before salon has recorded the change as waiting, and through a
[pause](SAL-CN-15-pause.md) that keeps it from doing so. An ask that is refused, or taken back,
frees them. Where salon cannot read what an ask touches, no step of the plan starts until it
has settled the ask or recorded the change. The user reads a waiting change and decides it in
the command bar, on its item in the conversation with the plan's owner. The item stays once
decided, and says how the change ended. Where a waiting change can no longer be approved as the
plan now stands, the page, `salon plan show` and `salon status` say so, and the first two say
why. No change is made to a plan whose last gate has landed. `salon plan change SAL-PL-1 approve <number>` reads it against
the plan's branch as that then stands, writes it into the plan's document in a commit
there, and records the steps, territory and budget as approved from then. A change may leave
no step open, which finishes the plan (SAL-CN-7); one that leaves only a `human` step open is
refused. Where the change leaves no step open and the plan's document is all that the plan's
branch holds beyond the repository's branch, the approval also writes the document on the
repository's branch in a commit there, takes the plan's branch to it, and moves the plan to
`done/`. Where the plan's branch holds other work that has not landed, the plan stays in
`docs/salon/plans/`, and the command or the page says why. The plan's check still wants the last
step left that is neither dropped nor the person's to be a gate, so a change that would drop
every such step is refused; such a plan is declined instead. `decline` leaves
the plan as it was. The owner is told which. The user changes a plan by telling its owner.
