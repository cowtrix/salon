# The Catalogue's first piece: addresses, minted for any kind, and tasks that have one

Status: written 2026-11-26. Not read cold. Built the same day, code by the author
(Fable), tests by a helper (Sonnet) with 73 mutations. Checked by Opus at 15cf3d7 (A1, A2,
A4, A5, B1, B2 and B3 verified) and at f4adfc0 (A3, B4 and C1 verified; A6's behaviour
verified and its wording, with B5's, corrected here after that check). Every step is
ticked but C2's summary, which is written, and C3, which is the human's. Partial at
15cf3d7 and mended before f4adfc0:
A3 (the lock was kept under the machine's temporary folder, so processes with different
ones did not exclude each other: 77 distinct addresses from 200 mints), A6 (the prefix
comes from the folder's name, not the key), B4 (`/find` did not read a padded address; the
Desk was told a new task's dated id), B5 (the task's own page did not show the address),
C1 (section 16, the invariants and one made-up line). The check also showed that a number
could be given twice once the task folders and the uncommitted counters were both lost,
as after `git clean`; the allocator now keeps a second mark in the git directory. B6 was
done by the human.

## Goal

The human, 2026-11-26, after the first task salon ran on itself:

> Note that we reference tasks as "20261126-1946-reviewed" - when this seems like a good
> candidate for the catalogue?

Asked what prefix to use and where the next number should be kept, with the author
proposing to work the next number out from a repository's existing tasks:

> SAL is a good prefix for this project. The thing with #2 is that we'd prefer a solution
> which is catalogue-type agnostic (i.e. gives a unique index for every ABC-XX-0001
> pattern, not just TK)

And then: "Let's maybe drop the padded zeroes from our naming system". So an address is
`SAL-TK-7`, not `SAL-TK-0007`.

## What is there now

- `design.md` section 15 gives every addressable thing an address, `SAL-TK-0042`, and
  section 16 gives the Catalogue the job of handing them out: its registrar is code and
  allocates the number; its clerk is an agent, needed only for kinds that want judgement.
- Nothing mints an address. A real task's address is its dated id. The made-up world shows
  shortcodes of its own making.

## Design

### An allocator that knows nothing of kinds

- **One allocator hands out every address**, whatever it is for. Asked for the next
  address of a kind, it gives `<PREFIX>-<KIND>-<number>`, as in `SAL-TK-7`, and never gives the same one
  twice. It does not know what a task is, or a concept: a kind is two capital letters and
  a number that only goes up.
- **The prefix is the project's**, set in `salon.json` as `prefix`: three capital letters
  or digits. A repository with none gets the first three letters or digits of its folder's
  name. Salon's is `SAL`.
- **Numbers are per kind**, start at 1, are written as they are with no leading zeroes,
  and are never reused or given out of order. A thing that is withdrawn keeps its number.
- **The state is the next number of each kind, and nothing else.** It is kept in
  `docs/salon/catalogue.json` in the repository's main checkout:
  `{ "prefix": "SAL", "next": { "TK": 13, "ST": 41 } }`. Only salon writes it. It is a
  protected path, so no step may change it. It is in the main checkout and not in any
  worktree, so two tasks running at once draw from the same counter and cannot collide.
  The human commits it as they commit a summary, so that a clone carries on from the same
  numbers.
- **Minting takes a lock**, held for the read, the increment and the write, and the write
  replaces the file whole, as the list of repositories is written.
- **A counter that has gone back is caught, in this clone.** The allocator keeps the next
  numbers twice: in the committed file, and as a mark inside the repository's git
  directory, which a checkout, a stash or a clean does not touch and which every checkout
  of the repository shares. It gives a number above both, and above the highest of that
  kind the caller says is in use, which for tasks is read from the tasks' own files. So a
  file that is lost or put back cannot hand out an address a second time here. The lock is
  in the same place.
- **Two clones that both mint will collide.** A fresh clone has only the committed file.
  Addresses are unique where one clone does the minting and the catalogue is committed
  and pushed before any other clone starts a task; two machines minting side by side give the same
  numbers and meet as a conflict in `catalogue.json`. Making that safe is not in this
  piece.
- A task's address is in its summary's front matter, so what is committed says which
  address a task had.
- **Which kinds there are** is section 15's list, to which a project may add in
  `salon.json`. The allocator refuses a kind that is not two capital letters, and salon
  refuses one the project has not got.

### Tasks, the first kind

- A task is minted its `TK` address when it starts, by the driver, and the address is in
  its `TaskStarted` event. Its dated id stays what it is: the name of its folder and its
  branch.
- A task from before this has no address, and its id serves, as now.
- The page shows the address wherever it showed the id as an address: beside the name on
  the plane, the list and the column, in the way down, and in what a Desk is told and
  proposes.
- A task can be named by either wherever one is named: `salon decide SAL-TK-7 approve`
  and the other moves, `/find`, and a Desk's `task_status` and `after:`.
- A part of a task is addressed beneath it, as section 15 says: `SAL-TK-7/implement`,
  `SAL-TK-7/implement/2`.

### Not in this piece

The index, `resolve` and `mint` as tools for agents, the driver checking addresses in a
step's output, every other kind, the clerk, and `concepts.md`. The allocator is built so
that each of these asks it for an address and none needs it changed.

## Steps

### A. The allocator

- [x] A1. `Addresses` (in `Salon.Core`, no I/O) writes and reads `PREFIX-KK-0`, with no leading zeroes: an address written with them
  is read as the same address and is never written back that way: what is
  and is not an address, its prefix, kind and number, and a part beneath it.
- [x] A2. `Catalogue.Mint(kind, atLeast)` in the engine gives the next address of a kind
  from `docs/salon/catalogue.json` in the main checkout, above both the file's next
  number and `atLeast`, and writes the file before it answers.
- [x] A3. A hundred mints of mixed kinds from several processes at once give a hundred
  different addresses, with no gap or repeat within a kind.
- [x] A4. A file that is missing, older than what is in use, unreadable or of another
  prefix: nothing is given twice, and what cannot be mended is refused with the reason.
- [x] A5. `catalogue.json` is a protected path: a step that changes it is refused as for
  `salon.json`. Nothing but the allocator writes it.
- [x] A6. The prefix comes from `salon.json`, or else from the name of the repository's
  folder, filled out with X where that gives fewer than three letters or digits; a prefix
  that is not three capital letters or digits is refused when the settings are read.

### B. Tasks

- [x] B1. A task that starts is given the next `TK` address, recorded in `TaskStarted`
  and carried by `TaskState` and `TaskView`. An old log has none.
- [x] B2. The world's task node carries the address, and its parts theirs beneath it.
- [x] B3. Every `salon` command that takes a task id takes its address too, and says so
  when the address is no task's.
- [x] B4. `/find`, the Desk's `list_tasks`, `task_status` and `after:`, and what a Desk
  is told of a task, use the address.
- [x] B5. The list and the column show a task's address beside its name, and the task's
  own page shows it among its details.
- [x] B6. (human) `docs/salon/salon.json` of this repository says `"prefix": "SAL"`. No
  agent writes that file. Done by the human 2026-11-26.

### C. Close

- [x] C1. `design.md` sections 15 and 16 and `CLAUDE.md` say what is built, and the design's
  examples lose their leading zeroes. The made-up world's shortcodes do too.
- [x] C2. A task summary with Friction.
- [ ] C3. (human) A real task on this repository has an address and is decided by it.

## Decisions by the author

Open to being overruled:

- The counters are kept in the repository, in its main checkout, not on the machine: an
  address is the project's, and a second machine must not start again from 1.
- The allocator is told the highest number in use by its caller instead of looking for it
  itself, so that it stays ignorant of what any kind is and where its things live.
- A task keeps its dated id as its identity. The address is how it is referred to.

## Known limits

- With a linked worktree and the main checkout both minting, each keeps its own
  `catalogue.json` and they are held apart only by the mark in the git directory. Delete
  `.git/salon` and the two can give the same number, with nothing else lost.
- On the task's own page the address is under "Details", not beside the title.
- `/find` does not read a padded address of a part, such as `SAL-TK-0007/implement`.
- Nothing yet refuses a kind the project has not got: the allocator takes any two capital
  letters.

- The plane's marks do not show a task's address; the list, the column and the task's own
  page do.
- Two repositories on one machine may have the same prefix, and their addresses then look
  alike on the page.
- `/find SAL-TK-1` also finds `SAL-TK-17`: it looks for the text.

- A task started in a linked worktree, and not in the repository's main checkout, draws
  from a `catalogue.json` of that worktree. Salon's server starts every task in the main
  checkout; only `salon task` run by hand inside a worktree does otherwise.
- Once `catalogue.json` is committed, the main checkout shows it as changed each time a
  task starts, until it is committed again.
- An address written without leading zeroes sorts as text with `SAL-TK-10` before
  `SAL-TK-2`. Salon's own lists sort by number.
