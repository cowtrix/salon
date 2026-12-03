# Three steps of SAL-PL-10 ran side by side on one file, and two could not merge

The human, 2026-12-03: "make sure to document this failure so we can build more resilient
workflows. For instance, would a planning agent have caught this lack of dependency?"

## What happened

SAL-PL-10 and SAL-PL-8 were approved at about 18:20. SAL-PL-10a, SAL-PL-10f and SAL-PL-10g
had no `after`, so the server started all three at once; SAL-PL-10b started once a was in.
b, f and g each changed `src/Salon.Engine/PlanBranches.cs`.

- SAL-TK-118 (f) merged first.
- SAL-TK-120 (b) and SAL-TK-119 (g) then passed their reviews, and each escalated at its end:
  its work conflicted with `sal/pl-10`. b's conflict was 63 lines in five places; g's 26
  lines in two, and g no longer compiled against f's `RunAsync`, though git did not say so.
- The owner could do nothing: `salon update` refuses a merge that conflicts, and a retry
  stays on the old base. It passed both up, and the Desk passed them to the user.

Separately, SAL-TK-121 (SAL-PL-8a) built its step, but the owner's brief asked it to edit
`CLAUDE.md`, outside the plan's territory. The reviewer failed it for that edit alone. The
owner retried with a note withdrawing the edit; the note reached the author but not the
reviewer, who judges by the brief, so the task stopped again on the same finding.

## What it cost

- SAL-TK-120: about 201,000 tokens, its work discarded; b is to be built again.
- SAL-TK-119: about 376,000 tokens, kept by a merge made by hand.
- SAL-TK-121: two extra attempts at implement and review.
- The person's time: three escalations, each read by the owner and the Desk first.

## How it was mended

- SAL-TK-119: `sal/pl-10` was merged into its branch by hand, both sides kept, and
  `RecheckAsync` moved to `RunInWorktreeAsync`. A recheck is asked for on the commit a check
  failed at, and f's `RunAsync` would stop it at once where the branch has left that commit.
  The build and the process tier passed. The merge was committed as salon's "bring SAL-TK-119
  up to date", which `salon update` records where the branch is already there, and the task
  was retried.
- SAL-TK-120 was declined. b is started again with `salon task --steps SAL-PL-10b` after g
  is merged, with a brief that keeps its design and says how it meets f and g.
- SAL-TK-121: the edit to `CLAUDE.md` was committed by hand on `sal/pl-8`, so it lands with
  the plan; the task was brought up to date and retried, and merged.

## Would a planning agent have caught it?

Not as its texts stand. `plan.md` says how to write `after` but not that steps with nothing
between them start at once, each on its own branch. `review-plan.md` asks only that "each
step names what it comes after, where it comes after anything": that is, what it needs,
not what it collides with. b, f and g needed nothing of one another, so a planner and its
reviewer would both have passed them.

It could have been caught. A planner reads the code it plans; f's "checks run on the
plan's branch" and g's "run the checks that failed" are both `PlanBranches`, which b names.
Told that steps run side by side and that two steps changing the same file conflict, a
planner would order them. SAL-PL-10 was not written by the planner in any case: it was
written by hand in a conversation, and f and g were added to it later, one at a time,
without looking at what else touched the same file.

## Friction, and what would make it resilient

In order of what each would have saved here:

1. **A task whose work conflicts with its plan's branch resolves the conflict itself.** The
   server already begins a mend with the marks in the files and has its author resolve them.
   Do the same for a plan task's own merge: bring it up to date with the marks left, run its
   author on them, then its checks and review again. This turns a 200,000-token loss into a
   short extra step, and needs no one above the owner.
2. **`salon update` takes a merge resolved by hand.** What was done here by matching salon's
   commit message should be a command: the person merges and resolves, and salon records
   it.
3. **The planner is told that steps run side by side.** `plan.md`: steps with no `after`
   between them start at once on branches of their own, so steps that change the same files
   come after one another. `review-plan.md`: a finding for two such steps.
4. **`salon plan check` says which steps run side by side**, as it says which plans' steps
   follow one another's, so the person sees it at the approval.
5. **The owner may hold a ready step until another step's task is merged.** It is told when
   a step is ready and briefs it at once; it should be able to brief it to wait.
6. **A brief stays within the territory.** A brief that asks for a path outside the plan's
   territory is refused when the owner records it, with the territory named.
7. **A retry's note reaches the reviewer.** Where the note changes what is asked, the
   reviewer should judge against it, or the task loops on a finding no author may act on.

Found while planning these fixes: the planner of SAL-PL-11 offered its choices with
`proceedsMeanwhile`, but `salon answer` was refused for as long as the planner's process ran
("Task '…' is being driven by process …"), and the number it takes is the question's event
number, which the refusal does not give. An answer to a question that proceeds meanwhile
should be taken while the task runs, and the refusal should say when it will be.

## The same, between two plans: SAL-TK-131

SAL-PL-8 and SAL-PL-10 were approved together, neither after the other. SAL-PL-8c (the
page's Approve says the worked-out budget) and SAL-PL-10c (the landing says which checks
were carried) each changed `src/Salon.UI/Components/PlanCommands.razor`. SAL-PL-8 landed
first. When SAL-PL-10's landing was approved, its branch took in `main` and conflicted in
that file; the conflict withdrew the approval, and the server started a mend, SAL-TK-131.
That is salon working as built, but it costs a mend's tokens, a second run of the landing's
checks and a second approval.

The planner of SAL-PL-11, told to mind both plans, saw it: SAL-PL-11f comes after both
SAL-PL-8c and SAL-PL-10c for that very file. Nothing looked at the two plans against each
other when they were approved. Fix 4 (`salon plan check` lists side-by-side steps) is
within one plan; the same list across plans approved together, or running, would have
shown this pair.

## Where my own process failed

I wrote SAL-PL-10f and SAL-PL-10g by hand and gave them no `after`. I did not ask which
files each would change, though I had read `PlanBranches.cs` while writing b. I then called
SAL-PL-8 and SAL-PL-10 "safe to run" together without comparing the files their steps would
change.
