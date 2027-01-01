# SAL-CN-6 Claim

Kind `CN`: a project term with an agreed meaning.

## Definition

A **claim** is the memory and processors a command asks of the machine before it begins. Claims
wait in one queue for the whole machine.

## Rules

A build, test, `run_check` or look an agent calls, and each check, claims memory and processors
before it begins. A `run_check` call claims as the check it names and shares that check's measured
runs. Each such command waits in one queue with every salon process on the machine until it is
first and its claim fits, and shows "waiting for resources". A pause that holds a task gives up
the places of its agent's calls and of its check step, and one that holds a plan those of the
checks of its branch and landing (SAL-CN-15). The queue takes head commands before the others
("Heads go first", below). Among each it puts short commands first: a waiter's
turn is when it asked plus four times the time its command is expected to take, at most ten
minutes, and ten minutes where that was never measured. Lowest goes first, ties in the order
asked. The first in that order that does not fit still holds the rest, however small they are.
The place an agent is told, the time it is told and the page's list follow this order. The claim is measured, on Windows: the largest
of the last five runs of that kind of command in the repository, and a quarter more. A kind
never measured claims a third of the budget, as does every command off Windows.
An agent's `test` call with a selection is estimated from that selection's own runs: the same
names in any order, and a run with `everyTier` apart from one without. A selection with no run of
its own claims the memory of the largest of the last five selected runs, and a quarter more, but
the processors of the middle one, and a quarter more. It is expected to take as long as the middle
one. Of two middle runs the larger is taken. A run that failed may have stopped early, so it is a
selection's first measure only where it took as much memory as any of the last five selected runs.
The runs of the 100 selections run last are kept for each repository. A look is a kind like
any other, measured as the server it starts, the browser and all that both start, together. A look that
showed no page, was stopped or ran out of time is not recorded; one of which a step could not be done
is. A check's run of
selected tests is a kind apart from the whole check, measured on its own; before it is measured
it claims, and is expected to take, what the whole check does.
Memory is admitted against what the machine has free, less a tenth, less what the commands
already admitted have yet to take; processors against the budget. The budget is three quarters
of the machine, or what `budget.json` in the data folder says (`{ "memoryMb": N, "cpus": N }`),
and the runs are kept beside it in `command-runs.json`. A check or tool given `"claims"` in
`salon.json` claims that instead, and `{}` claims nothing. An agent's call that waits five
minutes is answered with its place and, where it can be told, about when its turn comes; its
place is kept for its next call of the same kind that runs the same command or claims no more than
the place does, and held two minutes once its turn comes. A call of that kind that asks for more
leaves the place and joins the line anew. No
time is given where a command held or ahead of the call was never measured, where a command held
has run longer than expected, or where the budget would admit the call, or one ahead of it, now
and the machine's free memory does not. The time an agent's call waits in the queue does not
count against its step's time, however long it is. Time over which calls wait together counts
once, and the time between an answer that a call still waits and the agent's next call counts as
the agent's own.

Each wait records what held the line at its head, as the first waiter that does not fit lacked it:
memory within the budget, memory the machine has free, or processors. Where it lacks several, the
budget's memory comes before processors, and both before the machine's free memory. A granted check
records how much of its wait went by with each. A check of a plan's branch, for a landing, a taking
in or a task's merge, asks under the step name `branch check`, and the plan's log records beside the
time it took how long it waited and for what; the time it took leaves the wait out.

## Heads go first

A **head** is the holder of the first place in a merge queue (SAL-CN-20) of a repository, of the
places whose process still runs. A **head command** is a command that works for a head. The
machine's queue takes the claims of head commands before every other waiter. These commands count:

- the checks of a plan's branch, `salon plan recheck` included, while the plan is a head;
- the agent's calls and the check steps of a plan's mend, a task of the plan that builds none of
  its steps, while the plan is a head;
- the agent's calls and the check steps of a task of no plan, while the task is a head.

No other command counts. A task of a plan that is no mend is never a head command, though it may
head the queue for its plan's branch.

Heads of different repositories rank alike. Head commands are ordered among themselves, and the
other waiters among themselves, short commands first as under "Rules", so with no head command
waiting the order is the same as without this rule. The first in the whole order that does not fit
holds everyone behind it. Nothing running is stopped: a head command waits until what is held
leaves it room. The places and times told and the page's list follow the same order.

Whether a command works for a head is asked while it waits, not fixed when it asks. Each waiter
asks again at each look and marks its own entry in the queue's file with `head`, so every process
sees one order. A holder that becomes the head moves ahead at its next look, and one that stops
being the head goes back to where it was. Until that look the order is as it was, so for a moment a
new head can be passed and a former head can still be ahead. Where the merge queues cannot be read,
no one is a head.

What is still promised: no head command is passed for ever by another head command, and no other
waiter is passed for ever by another that is no head command. What is not: a waiter that is no head
command is passed for as long as head commands keep being asked, however long it has waited.

A salon of an older build shares the queue's file. It orders by its own rule, so it may pass a head
command, and its own commands are never head commands. Where it rewrites the file it drops `head`,
and the waiter writes it back at its next look.

Some checks never run beside another run of themselves. A run of such a check waits for its turn
before it asks for the machine. Head commands go first here too: a head command's run has the turn
before the other runs that wait, however long they have waited. Head commands have it in the order
they asked, and so do the other runs.

The run that has the turn keeps it until it ends. It is not stopped, and its claim does not go
first in the machine's queue for the head command behind it. So a head command may wait for that
run, for the head commands that asked before it, and, where the turn has just come free, for the
run that was next. A waiting run asks at each look whether it works for a head. It moves ahead
when it becomes a head command. When it stops being one, it goes back behind the runs that asked
before it at its next look, and it looks before it takes the turn.

A salon of an older build shares the file of turns too. It gives the turn to whoever is written
first, and no run is ever written before the one that has the turn. So this rule never lets two
runs have the turn at once. The older salon's runs are never head commands. Where it rewrites the
file it drops `head`, and each waiting run writes it back at its next look. Until then a head
command that asked later can pass one that asked earlier.
