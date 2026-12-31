# SAL-CN-12 Plan owner

Kind `CN`: a project term with an agreed meaning.

## Definition

A plan's **owner** is the agent that keeps an approved plan: it is told what happens to the
plan, briefs the tasks of its steps, settles or passes up what waits (SAL-CN-3), and proposes
changes (SAL-CN-11). It takes back a change of its own that is not decided, with
`withdraw_change`. What it passes up of a task that a Specialist commissioned goes to that
Specialist before the Desk (SAL-CN-3).

## Its note

A step that may write under `docs/salon/plans/` is offered `plan_note`, which leaves the
note for the agent that will own a plan once it is approved: what was considered and
dropped, where trouble is expected, which code matters most. It names a plan whose document
is in the step's worktree. The note is at most 4,000 characters, a longer one refused, and
each call replaces it whole. It is kept for a repository on the machine's list only, and is
not written again once the plan is approved. The note of a plan whose document
is in `plans/done/` or `plans/declined/` is refused.

## Its turns

An approved plan has an owner: an agent with a conversation of its own, kept on the machine
beside the note. A session of it begins with its standing text, the plan as it stands on
the plan's branch, the note, and the summaries of the plan's tasks; a session that is lost
begins again the same way. Salon also gives a session up before a turn, and begins a new one
the same way, where the session holds 40,000 tokens or more and was last used longer ago
than the provider keeps what it last wrote. Where the provider gave no time, the session
goes on. A turn that takes a request for a hand-over is the exception: it resumes the session
whatever its size and age. The user may ask the owner to hand over, and only then may it call
`hand_over`: its session ends with that turn, and the next one begins with its note, and is
told the change it proposed that the user has not decided and each Specialist's request it has
not answered. What the owner only read and worked out is not carried over, so it says every
promise and every refusal in an answer. It ends when the plan's last gate has landed or the plan is
declined, and is given no turn after. A request for a hand-over that still waits then is closed
by salon with that reason.

A session that begins is also told, under "What the person said and decided", what the
last 12,000 characters of the talk do not hold whole: each proposal and fork with its number,
whether it still waits, what the person decided and why; salon's lines that tell of a
decision of the person, a gate's answers among them; and what the person said. Each line
comes with the first answer to it. The part holds at most 16,000 characters, cuts a line of
salon's at 2,000 and the answer to it at 1,000 of its own, and any other entry at 1,000, and
says how many entries it left out. Waiting proposals and forks are kept first, then
decisions, then words, each newest first. What another checkout quoted stays withheld. A
resumed or compressed session is not given the part, and a Specialist's session is given it only
where the session begins on a turn that is for a sample alone
([A Specialist's turns](../manual/server.md#a-specialists-turns)).

The server tells the owner, once each, of what happens to its plan: a step ready to start,
a task merged or ended, a task that waits escalated or stopped, an escalation or a conflict
of the plan's branch (no conflict while the server is only still to start its mend of it,
[SAL-CN-9](SAL-CN-9-plan-branch.md)), a merged task sent back, a landing merged, sent back or reverted, a
step that can no longer be met. A `human` step the user failed is told too, as what asks
nothing of the owner: it is the Desk's, and the owner has no tool for it
([SAL-CN-3](SAL-CN-3-escalation.md)). A landing merged or sent back is told with the user's answers
to its gate's choices. Each answer to a
choice not at a gate is told too. The owner's questions, choices and escalations that wait on
the user, and a [change to the plan](SAL-CN-11-plan-change.md) that does, are pending items in
its conversation in the command bar, where the user answers. The terminal's way is
`salon plan answer`, and for a change `salon plan change <address> approve|decline <number>`.
The server then gives the
owner a turn, in a process of its own; `salon plan owner` gives one for what the user says.
A request of the user's for a hand-over gives it one too. Nothing else does, and no timer. What had happened before the owner was first told
anything is not said to it. A Specialist's [request for a change](SAL-CN-11-plan-change.md) is the
exception: the owner is told of each open request once, whenever it was made. It answers each one:
it proposes a change that names the request, or declines it with a reason.

A task whose weighted tokens pass its expected cost is told once, with its steps, what it has
used, the expected cost and how much it is over: at the server's next look while it runs or
waits, or with its end where it ended first. The message asks for nothing, as the work goes
on, and is no escalation, so it never goes to the Desk. A task with no expected cost is not
told. A task that stops at twice its expected cost is told as stopped, with that the stop
waits on the user and that the owner has no tool to extend it, `add_budget` included. That
stop is no escalation either.

A ready step is put to the owner before it is started. The owner's one tool, `brief`,
records what the step's task is to be told, and starts nothing: the server starts the
step's `reviewed` task, by its own rules, with the brief and the step's line after it.
Salon says which files of the step's `Files:` items differ between the commit the plan's branch
was cut at and the branch now. The owner may name a file that the line or a `Files:` item names
without reading it. It reads a listed file that has changed, and a named file that salon says
nothing of where merged work may have changed it. It also reads where the line leaves a point open
or looks wrong.
A brief is refused for a step the owner was not told is ready, one that is ticked, and
one a task has begun on, ended or not. A step is held for that turn only: where the turn
ends with no brief for it, fails, is refused or cannot be given, the server starts the
step with its line, as it does where the server has no data folder. A step that a
[fork holds](../manual/server.md#the-desk) is not started then; it starts once no fork holds it. The exception is a step
that a [change](SAL-CN-11-plan-change.md) the owner asked for touches: it is held from the
asking, briefed or not. The owner is told of such a step only once it is free and still ready.

## What it reads

For each turn the owner is given a checkout of the plan's branch, as its tip is when the turn
begins. It also reads the branch of another plan, or of a task, at its tip, with `branch_files`,
`branch_read` and `branch_search`. So it can read a task's work before the task is merged into
the plan's branch. The [server's manual](../manual/server.md#reading-another-branch) says what
the three tools give and what they cost.

A checkout's copy of another plan's document may lag, so each turn is also told how the other
running plans stand on their branches. The [server's manual](../manual/server.md#the-desk) says
what that notice holds. The owner is not told of its own plan, whose branch is its checkout.

## Paused

Under a [pause](SAL-CN-15-pause.md) of its plan or repository the owner gets no turn, and a
ready step and a gate keep waiting for it. An owner paused on its own gets no turn either, but
nothing waits for it: a ready step starts with its approved line and a gate is put to the
person. The exception is a step that a change it asked for touches: the ask is still put, and
holds the step until then as a waiting change does. It is told what happened meanwhile after
Resume.

## At a gate

When a gate's checks pass, the owner is told and the gate is held for that turn. With
`show_at_gate` the owner adds quotations, findings and choices. A choice asks only about what
the work found, or what the user can judge from what the gate shows, never for a trial of the
work (SAL-CN-10, Rules). With each choice the owner
names the steps that wait on it, or says it is `unawaited`. The call is refused where a named
step is ticked or has a task, or where the plan's graph would then break a rule held against
an approved plan. Where the turn ends without a call, fails or cannot be given, the gate is
shown with what the plan's lines name.
