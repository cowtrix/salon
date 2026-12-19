---
task: 20261218-2242-reviewed
address: SAL-TK-567
workflow: reviewed
steps: SAL-PL-50a
stopped: reviewed
started: 2026-12-18T11:42:41Z
ended: 2026-12-18T11:58:13Z
branch: sal/tk-567
base: 939f7eeb6f8b8c907d1a77d51336bae281b7fa7c
tokens: 199758
by-model: claude-opus-5-5=43875, claude-sonnet-5-5=112008
budget: 0
---

# Task 20261218-2242-reviewed

## Task

> Add two members to `IRepository` in `src/Salon.SourceControl.Abstractions/ISourceControl.cs`, implement them in `Salon.SourceControl.Git` and `Salon.SourceControl.Simulated`, and hold both implementations to them in the contract suite. Later steps of this plan use them to land work as one commit on the repository's branch; this step adds only the seam, with no caller.
>
> 1. A member that makes a commit whose files (tree) are those of a given commit and whose parents are the ones given, in the order given, with a `CommitMessage`, and returns its id. It moves no branch and touches no checkout. Check the message as salon's and mark its first line, as `MergeCommits` does (see the doc on `Merge`, lines ~158-168). Throw where a given commit is not there. `GitSourceControl` already uses `commit-tree` for `MergeCommits`; follow that.
>
> 2. A member that moves the main checkout's checked-out branch forward to a commit, and never makes a commit, whatever the repository's `merge.ff` setting says (in Git, a fast-forward-only merge, e.g. `--ff-only`, so that `merge.ff=false` cannot produce a merge commit). Like `Merge`, it returns null when done and otherwise the reason in words, leaving the checkout and branch exactly as they were and never throwing for a move that cannot be made. It refuses where the move is no fast-forward, and where an uncommitted change in the checkout would be overwritten by the move. Follow `Merge`'s handling of a merge or other operation already under way (`UnderWay`).
>
> Write doc comments in the style of the neighbouring members.
>
> Tests: the contract suite is `tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs`, run against both implementations through `ISourceControlFixture`, `GitSourceControlTests` and `SimulatedSourceControlTests`. Add contract tests that hold both implementations to: the made commit's parents (order included) and its files equal to the given commit's, with no branch moved; the refusal of a move that is no fast-forward, with the branch and checkout unchanged; the refusal of a move over an uncommitted change it would overwrite, with the change kept; and a successful fast-forward making no commit, including for Git with `merge.ff=false` set.
>
> Done when both members exist with docs, both implementations pass the new contract tests, and the whole test suite builds and passes. Change only files under `src/` and `tests/`.
>
> The step's line, as the user approved it: **Commit and fast-forward at the git seam.** `IRepository` in `src/Salon.SourceControl.Abstractions/ISourceControl.cs` gains a member that makes a commit with the files of a given commit and the parents given, moving no branch, and a member that moves the main checkout's branch forward to a commit and never makes a commit, whatever `merge.ff` says. The second member returns the reason in words where it cannot, and leaves the checkout as it was, as `Merge` does. `Salon.SourceControl.Git` and `Salon.SourceControl.Simulated` implement both members. The contract suite in `tests/Salon.Core.Tests/SourceControl/` holds both implementations to the parents and files of the made commit, to the refusal of a move that is no fast-forward, and to the refusal over an uncommitted change that the move would overwrite.
>
> This is step SAL-PL-50a of the plan in docs/salon/plans/SAL-PL-50-squash-landing.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I added the two members to `IRepository`, implemented them in both Git and the simulation, and ticked `SAL-PL-50a`. Nothing calls them yet.  - **`CommitAs(files, parents, message)`** makes a commit with the files of `files` on `parents`, in that order. It moves no branch and touches no checkout, and throws where a commit is not there. - **`FastForward(commit)`** moves the main checkout's branch forward and never makes a commit. It returns null when done, or the reason in words. Git runs `merge --ff-only`. In the simulation, I moved the overwrite check and file writing out of `Merge` so both members share them.  The contract suite now covers the new members, including the check on a refused commit message. A Git test sets `merge.ff=false` and also `branch.main.mergeoptions=--no-ff`.  The build passes. The contract suite passes for both implementations, including the Git process-tier tests, as do `TestTierTests` and `RealUseTests`. I did not run the whole suite; salon's checks do that next, and they leave out the process tier.  Two limits of `FastForward`, both of which `Merge` already has:  - **Ignored files:** if an ignored file in the checkout is tracked by the target commit, Git overwrites it without saying. The simulation refuses instead. Ignored files don't count as uncommitted changes, so I left Git as it is. - **Failed writes:** I did not test what happens if Git fails partway through writing files, for example on a file locked by another program on Windows. The checkout might not be left exactly as it was. | 112008 | 79d18355 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Git and simulation differ over an ignored file in the way   As the author said, `FastForward` in Git overwrites an ignored, untracked file in the main checkout that the target commit tracks, while `SimulatedRepository.InTheWay` refuses. `Merge` already behaves this way. No contract test holds either behaviour. Before SAL-PL-50b relies on the simulation for landing, decide which behaviour is meant and hold both implementations to it. - unverified: Partial checkout writes by git on a failed move   I did not check whether `merge --ff-only` that fails partway, such as on a file locked on Windows, leaves the checkout exactly as it was, which the doc of `FastForward` promises. `Merge` makes the same promise with the same gap. | 87750 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `0043A8C18ABB9E01`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,623 tests passed

## Tool calls

- implement attempt 1: `read_file` 14, `list_files` 2, `search_files` 8, `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 6, `search_files` 1, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: Git and simulation differ over an ignored file in the way   As the author said, `FastForward` in Git overwrites an ignored, untracked file in the main checkout that the target commit tracks, while `SimulatedRepository.InTheWay` refuses. `Merge` already behaves this way. No contract test holds either behaviour. Before SAL-PL-50b relies on the simulation for landing, decide which behaviour is meant and hold both implementations to it. - unverified: Partial checkout writes by git on a failed move   I did not check whether `merge --ff-only` that fails partway, such as on a file locked on Windows, leaves the checkout exactly as it was, which the doc of `FastForward` promises. `Merge` makes the same promise with the same gap."

## Files reported changed

- `src/Salon.SourceControl.Abstractions/ISourceControl.cs`
- `src/Salon.SourceControl.Git/GitSourceControl.cs`
- `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`
- `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs`
- `tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs`
