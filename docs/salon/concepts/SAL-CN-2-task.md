# SAL-CN-2 Task

Kind `CN`: a project term with an agreed meaning.

## Definition

A **task** is one request made to salon: a workflow run on a branch of its own, in one
repository. Its address is of the kind `TK`.

## Rules

A task is named by its id or by its address (`SAL-TK-7`, with no leading zeroes), which
the repository's catalogue gives it when it starts. `docs/salon/catalogue.json` holds the
next number of each kind of address; only salon writes it, and it is committed like a
summary.

A task is not a proposal. The proposal it came from has a `PR` address (SAL-CN-1), which the
Desk's log records beside the task's. A task is given no number before it starts. A proposal
may name tasks, proposals, and plan steps or gates in its `after`. Once approved it waits until
they have merged, and its task is given its `TK` address only when it starts.

An approved task of no plan lands on the branch the repository is on, as the task's last act,
as one commit. Its only parent is the tip of the repository's branch, its files are those a
merge would leave, and its line is the task's title. It is made also where a merge would
fast-forward. Where a merge would change no file, no commit is made. The task's branch and the
commits of its attempts are still kept, though the repository's branch does not contain them.

With `"landAs": "merge"` in `salon.json`, the task's branch is merged instead: a fast-forward
or a merge commit. With either setting, a landing that would conflict, or would overwrite
changes in the working tree, or into a checkout with a merge, rebase, pick or revert of its own
under way, is not begun; the task then shows "Not merged" with the reason and waits until
`salon merge` or the page's Merge is used, or the branch is merged by hand and `salon merge` is
told. A task of a plan merges into the plan's branch with either setting.

A task merges only as the head of the merge queue of the branch it merges into, the repository's
or its plan's (SAL-CN-20), under a pause or not. Behind the head it waits to merge, and only then
is its conflict looked for.

A task's agent gives it a name of at most 40 characters and one emoji with `name_task`. The
page shows both. The task is still found by what was asked.

A tag is never moved. Where its name is taken by another commit, a number follows it.

A **driver** is the process that carries a task on. One that took up a task, to drive it or to
make a move on it, and did not finish, because it was killed or ended by an error, is recorded by
the next driver of the task, before it goes on, as a `driverDied` event in the task's log. A move
that salon refuses is no such error. A task that waits, at a gate, on an escalation, a budget,
the provider's limit or an answer, was let go by a driver that finished, and records nothing of
the kind.

A task that a pause holds (SAL-CN-15) stops before its next agent step or check step, or while
it waits to start, and is **Paused**: nothing drives it, it does not count as running
(SAL-CN-5), and its branch and worktree are kept. It goes on once it is resumed.
A pause also ends an agent's attempt whose job waits. That attempt is not finished: it counts
against no loop, its author's work is committed, and it runs again under the same number.
So does a check step that a pause stops with a run left to do, keeping the results it had.

A fork that holds the task, its plan or a step it builds makes it Paused in the same way, at the
same points. A task that forks alone paused goes on by itself once no fork holds it. Resume does
not pass a fork, and the gate of a held task is not approved.

A task that a Specialist delegated can write and do only what every bound on it allows
together. A step writes a path only where the step's own scope, the territory of the
Specialist's effective grant and, for a task of a plan, the plan's territory all take it, and
no protected path does. The repository's Desk, the Specialist's parent, holds the repository
less its protected paths and the rights it offers. The grant must permit the workflow, and a
step's rights and web hosts must lie within the grant's. A task whose workflow the grant does
not permit, or one of whose writing steps could write no path at all, is refused before it is
given an address. The grant is read as it stands: before each step, when the task ends, when
its gate is approved and when it is merged, what the task has changed is held to it again. A
grant narrowed or withdrawn after the start refuses these and says why; the gate stays open,
so the work can still be rejected. A plan reads it once more when it lands: where a task
merged into the plan's branch changed what its Specialist may no longer write, the approval is
withdrawn with the reason and nothing reaches the repository's branch.

A task's branch is named from its address: `sal/tk-5` for SAL-TK-5. It is kept after the
merge. Work that must not come back is tagged where the task ended: `salon/rejected/<branch>`
when the work was declined at a gate, `salon/declined/<branch>` when the task was declined
with `salon decline` or on the page. Declining is not archiving: archiving only hides a task
on this machine, and asks to decline first when the task still waits.

A declined task's branch is never merged, so salon commits its `summary.md`, that one file, in
the main checkout. It commits nothing where the main checkout has no branch checked out, is on
a task's or a plan's branch, or has a merge or a like operation under way; the file is left
written. The records of a task declined at a gate are left for a person to commit.
