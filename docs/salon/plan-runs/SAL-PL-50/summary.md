---
plan: SAL-PL-50
outcome: finished
approved: 2026-12-18T11:33:13Z
ended: 2026-12-19T00:28:05Z
branch: sal/pl-50
into: main
base: 3c66988c6352bed9ebc1068c79881170e1e5a65b
tokens: 2164454
budget: 4645095
---

# Plan SAL-PL-50

Finished: its last gate, f, landed in main.

## Steps

- **a** **Commit and fast-forward at the git seam.** `IRepository` in `src/Salon.SourceControl.Abstractions/ISourceControl.cs` gains a member that makes a commit with the files of a given commit and the parents given, moving no branch, and a member that moves the main checkout's branch forward to a commit and never makes a commit, whatever `merge.ff` says. The second member returns the reason in words where it cannot, and leaves the checkout as it was, as `Merge` does. `Salon.SourceControl.Git` and `Salon.SourceControl.Simulated` implement both members. The contract suite in `tests/Salon.Core.Tests/SourceControl/` holds both implementations to the parents and files of the made commit, to the refusal of a move that is no fast-forward, and to the refusal over an uncommitted change that the move would overwrite.
  Size: small. SAL-TK-567 (199,758 weighted tokens): merged.
- **b** **landAs, and a task of no plan squashed.** `SalonConfig` gains `landAs`, `merge` where left out or `squash`, and any other value makes the settings invalid. With `squash`, `Driver.Work.MergeBack` keeps today's refusals and conflict message, then makes one commit on the repository's branch whose only parent is that branch's tip and whose files are those of today's merge, with the task's title as its line, and fast-forwards to the commit, also where today's merge would only fast-forward. The task's log records the commit before the branch moves, so that a merge cut off is recorded as that commit when tried again, and `Merged` says that the task was squashed. Where the merge would change no file, as after a squash by hand, no commit is made and the task is recorded as merged. First-tier tests with the simulated repository catch: a second commit or a merge commit on the branch, a lost refusal on conflict, an empty commit after a hand squash, and a cut-off merge left held. A test holds that without `landAs` the merge is today's. The step updates SAL-CN-2, `docs/salon/manual/architecture.md` (the setting) and `docs/salon/manual/commands.md` (`salon merge`).
  Size: unmarked. SAL-TK-569 (340,000 weighted tokens): merged.
- **c** **Landed-work lookup for squashed commits.** `Salon.Engine` gains one lookup that says whether a commit's work is in a tip: the commit is behind the tip, or a squash that is behind the tip carried it. A squashed task of no plan carries what is behind its head, as its log records. `LandingMerged` in `src/Salon.Core/PlanRun.cs` gains the stretch (the commit on the plan's branch whose files were squashed) and the join, both null for a merged landing; a squashed landing carries what is behind its stretch, and its join. The step defines the two fields and `SAL-PL-50d` writes them. `OutsideMet.Holds`, the last-commit answer in `DeskRoom.cs`, `PlanLandings.Unauthorised` and `PlanFinishing.Held` use the lookup. Tests with logs that record a squash catch: a step that waits on a landed task and never starts, the Desk saying landed work is not in the last commit, a gate refused over the authority of a task landed at an earlier gate, and a landed plan that cannot be finished.
  Size: unmarked. SAL-TK-572 (415,957 weighted tokens): merged.
- **d** **Squashed plan landing and its recovery.** With `squash`, `PlanLandings.Land` writes the tick and summary commits as today (the stretch), makes one commit on the repository's branch with the stretch's files (with the branch's catalogue changes merged in, where it is ahead by those), and makes the join, whose parents are the stretch then that commit and whose files are that commit's. The plan's log records all three before a branch moves. The repository's branch then moves by fast-forward, refused over uncommitted changes as today, the plan's branch advances to the join, the stretch is tagged `salon/landed/<plan branch>`, and `LandingMerged` records the stretch and the join. The commit's line holds the gate's title and its body lists the addresses of the tasks carried. Where a recorded squash is behind the repository's branch and the landing is not recorded, salon finishes the landing before it withdraws an approval, takes the branch in, or merges a task into the plan's branch; a revert is refused, and `PlanScheduler` does not read the moved plan's branch as moved by hand. A recorded squash that never reached the repository's branch is tried anew. With `squash`, `PlanMarksDone` and `PlanFinishing` move the checked-out branch by fast-forward only. Tests catch: a merge commit on the repository's branch after two gates, a task started before a gate and merged after it conflicting with its plan's own work, a landing cut off after each branch move recorded as withdrawn or revertable, a second commit for one landing, and a later step or another plan's wait not met. The step updates SAL-CN-9, SAL-CN-10, `docs/salon/manual/commands.md` and `docs/salon/manual/page.md` where they say how a landing is merged.
  Size: large. SAL-TK-573 (541,922 weighted tokens): merged.
- **e** **Specialist events after a squash.** `SpecialistEvents.Changes` uses the lookup that `SAL-PL-50c` defines, so that what a Specialist's own tasks landed by a squashed commit is left out of the changes the Specialist hears of, while another's work in the same landing is still heard. Tests with a squashed task of no plan and a squashed plan landing catch a Specialist woken about its own work and one not told of another's. The step updates `docs/salon/manual/server.md`.
  Size: small. SAL-TK-574 (230,251 weighted tokens): merged.
- **g** **Squashed landing: one tag, more tests.** Recovery of a squashed plan landing cut off after its stretch was tagged and before `LandingMerged` was written tags the stretch no second time: where a tag `salon/landed/<plan branch>` or one of its numbered forms already points at the stretch, `PlanSquashes.Finish` reuses it. Declining a plan whose recorded squash is behind the repository's branch and whose landing is not recorded finishes that landing first, as `Land`, `TakeIn` and `Driver.Work.MergeIntoPlan` do. First-tier tests with the simulated repository catch: a second tag after a recovery, a declined plan's landing left unrecorded, `PlanMarksDone` or `PlanFinishing` making a merge commit with `squash`, the catalogue changes of a repository's branch ahead by those lost from the squash, a cut-off landing not finished by `TakeIn` or by a task merged into the plan's branch, a recorded squash not reused or not retried after a refused fast-forward, another plan's wait on a squashed gate not met, and a squash commit whose body does not list the tasks carried.
  Size: unmarked. SAL-TK-586 (233,978 weighted tokens): merged.
- **f** **Squash landing lands.** The gate lands the `landAs` setting and both squashed landings with their records. A repository keeps today's merge until the person sets `"landAs": "squash"` in `docs/salon/salon.json`.
  Landed 2026-12-19T00:28:05Z.

## Landings

- 2026-12-19T00:04:52Z gate f: approved by cowtrix.
- 2026-12-19T00:28:05Z gate f: landed.

## Carried after taking in

- 2026-12-18T14:47:52Z checks at 2e768a82628b. No check was run there. Carried: 'build' passed at fd4a06257310 (3 paths changed since); 'test' passed at fd4a06257310 (3 paths changed since).
- 2026-12-18T15:20:07Z checks at d9da2e1052f9. No check was run there. Carried: 'build' passed at de851be86bff (1 path changed since); 'test' passed at de851be86bff (1 path changed since).
- 2026-12-18T15:21:57Z checks at 965e82449ec5. No check was run there. Carried: 'build' passed at de851be86bff (4 paths changed since); 'test' passed at de851be86bff (4 paths changed since).
- 2026-12-18T15:40:53Z checks at e8c22cba23b3. No check was run there. Carried: 'build' passed at de851be86bff (5 paths changed since); 'test' passed at de851be86bff (5 paths changed since).

## Changes

- 2026-12-18T13:50:28Z change 1 proposed: SAL-PL-50d's review found a double tag on recovery, an unrecorded landing when a plan is declined mid-landing, and squash paths with no test, among them another plan's wait that the step's line asked to have caught.
  - Added: - [ ] [[g]] {after d} **Squashed landing: one tag, more tests.** Recovery of a squashed plan landing cut off after its stretch was tagged and before `LandingMerged` was written tags the stretch no second time: where a tag `salon/landed/<plan branch>` or one of its numbered forms already points at the stretch, `PlanSquashes.Finish` reuses it. Declining a plan whose recorded squash is behind the repository's branch and whose landing is not recorded finishes that landing first, as `Land`, `TakeIn` and `Driver.Work.MergeIntoPlan` do. First-tier tests with the simulated repository catch: a second tag after a recovery, a declined plan's landing left unrecorded, `PlanMarksDone` or `PlanFinishing` making a merge commit with `squash`, the catalogue changes of a repository's branch ahead by those lost from the squash, a cut-off landing not finished by `TakeIn` or by a task merged into the plan's branch, a recorded squash not reused or not retried after a refused fast-forward, another plan's wait on a squashed gate not met, and a squash commit whose body does not list the tasks carried.
  - Changed f, which was: - [ ] [[f]] {after d, e; gate} **Squash landing lands.** The gate lands the `landAs` setting and both squashed landings with their records. A repository keeps today's merge until the person sets `"landAs": "squash"` in `docs/salon/salon.json`. - Read: account of SAL-PL-50b - Read: account of SAL-PL-50d - Read: added lines holding `landAs`
  - and would be: - [ ] [[f]] {after d, e, g; gate} **Squash landing lands.** The gate lands the `landAs` setting and both squashed landings with their records. A repository keeps today's merge until the person sets `"landAs": "squash"` in `docs/salon/salon.json`. - Read: account of SAL-PL-50b - Read: account of SAL-PL-50d - Read: added lines holding `landAs`
- 2026-12-18T14:03:02Z change 1: approved by cowtrix.

## Escalations

Nothing went above the plan's owner.

## Budget

2,164,454 of 4,645,095 weighted tokens used: 1,961,866 by its tasks, 202,588 by its owner's turns.
- Approved with 4,645,095 weighted tokens by cowtrix.

## Friction

- The checks on the plan's branch after it took in main were stopped: the branch moved from 1f2a2072b9f6 to 74cffd0affab.

By task, as each task's log shows it:

- SAL-TK-567: review finding 1.
- SAL-TK-569: waited 1, review finding 1.
- SAL-TK-572: waited 1, review finding 1.
- SAL-TK-573: broke off 1, waited 1, review finding 1.
- SAL-TK-574: broke off 2, waited 1.
- SAL-TK-586: refused 2, waited 1, review finding 1.
