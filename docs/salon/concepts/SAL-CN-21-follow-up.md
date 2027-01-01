# SAL-CN-21 Follow-up

Kind `CN`: a project term with an agreed meaning.

## Definition

A **follow-up** is work left to the person by something that has ended: what to try, and which work
it follows. It is one of two kinds, and no agent marks either.

- **A plan's step.** Each `human` step or part that a landed plan leaves neither ticked nor dropped
  is one (SAL-CN-7). A part is one of its own, and a split step is not. It keeps the step's address,
  such as `SAL-PL-1c`, and is marked done, failed or dropped as the step is (SAL-CN-7, Human steps
  and landing). It is read from the plan, not recorded apart from it, and is no more once the step
  is ticked or dropped. A step that the plan writes with `Tell:`, after the last gate and waited
  on by nothing, is instead handed to a record by that gate's landing, which ticks it (SAL-CN-7).
  The tick means that it was handed over, not that the user did it.
- **A record.** A file of its own that follows a task or a plan, with an address of the kind `FU`,
  such as `SAL-FU-1`. It is no more once it is marked done or dropped, and its file stays.

A follow-up is one of three things:

- **Failed** where a failure of it stands with no mend, whatever else is true of it. It waits on the
  person from the failure on, also while the repository's Desk has the matter.
- **Ready** where it is the person's to do. It waits on the person. A step or a record whose latest
  failure is mended is ready and says "Mended, try again". A mended record is ready whatever its
  days say, and its days do not start again.
- **Not yet due** where its time has not come. It waits on no one. A step is not yet due where it
  comes after something not done, such as another `human` step. A record is not yet due until its
  days have passed since the commit that brought its work to the repository's branch.

## A record

A record is the file `docs/salon/follow-ups/<address>.md`, a protected path: agents cannot change
it. It holds a title, the task or plan it follows, the commits of the work, the days until it is
due, what to try or measure, how to tell good from bad, its marks with their notes, and what mended
its failures:

```
# SAL-FU-1 Watch the nightly import

Follows: SAL-TK-7
Commits: 3b9c41d0e7a2
Due after days: 3

## What to try or measure

Run the import three nights in a row.

## How to tell good from bad

Good: each run ends before 06:00.

## Marks

- failed 2027-01-05T09:12:00.0000000+00:00 page Ada
  > The second night it had not ended by 09:00.

- mended 2027-01-06T11:00:00.0000000+00:00 20270105-1400-direct 8158ceba3e01f4a2b7c9d0e1f2a3b4c5d6e7f809
```

The days are a whole number from 0, due when the work lands, to 3650. A record with more is one
that cannot be read.

A task of no plan leaves a record with the tool `leave_follow_up`, offered to its authors. A task
of a plan's steps is refused it, since its follow-ups are steps of the plan. A task has one
follow-up: a later call replaces it, and an attempt that does not call keeps it. The task's log
holds it and its [merge gate](SAL-CN-10-gate.md) shows it. Salon writes the record when it merges
the task, with the task's address as what it follows and the approved head as its commit. The
record reaches the repository's branch in the same move of the branch as the work: in the squash
commit, or with `"landAs": "merge"` in a commit on the merge. Work the person merged by hand gets
the record in a commit of its own. A task declined or not merged leaves no record.

The landing of a plan's last gate writes a record for each of the plan's follow-ups (SAL-CN-7).
It follows the plan and holds the commit that was approved. Its title is the step's, what to try
is the step's text, how to judge is the `Tell:` item and the days are the `Due:` item. A record
keeps no wait, so where the step comes after something not done at the landing, its text names
it. The address is claimed by the step, so a landing tried again or cut off makes one record.
The records reach the repository's branch with the landing's work, and a reverted landing
leaves none.

The person marks a record done, failed or dropped, by `salon followup` or on the page. Each mark is
one commit on the repository's branch that adds to the file when it was made, how, by whom and the
note. A failed record can be marked failed again, done or dropped; only one that was marked failed
is dropped.

A mend is no mark and ends nothing. It belongs to the failure marked last before it, and names the
task and the commit that brought its work to the repository's branch. Salon alone writes it, in a
commit of its own; no command, page act or agent tool makes one. Where the checkout takes no commit,
salon tries again at a later look. It writes none for a record that has been ended or marked failed
again meanwhile.

## Where it stands

Each follow-up that waits on the person is counted once, at itself, and one notice is sent for it.
A record comes due with no file changed, and is counted and told from then on. A landed plan leaves
the plane, and its follow-ups make neither the plan nor anything in it wait or stay. A plan with a
mend task that runs or waits stays while the task does.

`salon status` lists a ready or failed follow-up among what waits on the person, a step under its
plan.
