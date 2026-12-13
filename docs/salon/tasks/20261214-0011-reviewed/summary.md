---
task: 20261214-0011-reviewed
address: SAL-TK-359
workflow: reviewed
stopped: gate
started: 2026-12-13T13:12:17Z
ended: 2026-12-13T13:20:43Z
branch: sal/tk-359
base: 1ca9eb1eae0dcbffacadd8edded6768b2d992dd8
tokens: 275322
by-model: claude-opus-5-5=90261, claude-sonnet-5-5=94800
budget: 0
---

# Task 20261214-0011-reviewed

## Task

> A finished plan whose branch is gone is left off the page.
>
> The person asked for this on 2026-12-14 ("Let's do both").
>
> ## What happens
>
> When the server started on 2026-12-14, it logged this warning for each of SAL-PL-1 and SAL-PL-2:
>
> > Plan SAL-PL-1 of C:\…\salon is left off the page: it could not be read: There is no branch 'sal/pl-1'.
>
> Both plans are finished: their documents are in `docs/salon/plans/done/`, moved there by `salon plan finish`. Both landed long ago. Their branches, `sal/pl-1` and `sal/pl-2`, had been deleted by hand, and they have since been restored.
>
> The cause is in `FolderTaskFeed.RepositoryPlans.Refresh` in `src/Salon.Host/FolderTaskFeed.cs`, at about line 561. For each plan with a log, it resolves the plan's branch (`state.Branch`) and reads the plan's document there (`state.Document`, the path the document had when the plan was approved). If the branch is gone, `ResolveBranch` throws. The catch at about line 629 then warns and leaves the plan off the page.
>
> Nothing in salon stops a person from deleting the branch of a plan that has landed and finished. Once the work is merged, the branch holds nothing that is needed.
>
> ## What is wanted
>
> When a plan is finished and its branch is gone, the page still shows it, read from the repository's branch, with its document under `done/` (`PlanFiles.PathsOf`, `PlanFiles.IsFinished`). No warning is logged for it.
>
> A plan that is not finished and whose branch is gone is still a fault, and is warned of as now.
>
> Work out what should be read in place of the branch's tip, for what the plan view needs: the document, the steps met, and `onInto`. Say what you chose in your last message. A finished plan has landed, so the repository's branch holds everything it did.
>
> ## Tests
>
> Test this on the simulated repository, in the first tier. Use a plan with a log that is approved and landed, whose document has been moved to `done/` and whose branch has been deleted. It is on the page, and no warning is logged. Add a second row for a plan that is not finished and has no branch: it is still left off the page, with the warning. Follow "What to test" in `AGENTS.md`.
>
> ## Docs
>
> "Finished" in `docs/salon/concepts/SAL-CN-7-plan.md`, or `docs/salon/manual/server.md` where it says how plans are read, should say that a finished plan's branch may be deleted and the plan is still shown.
>
> ## Not this task
>
> Deleting plan branches in `salon plan finish`. Leave that as it is.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A finished plan whose branch has been deleted now stays on the page, and no warning is logged for it. The build succeeded, and the `FeedTests`, `FeedCountsTests` and `FeedGitCallsTests` classes passed.  **What I chose.** The change is in `FolderTaskFeed.RepositoryPlans.Refresh`. It applies when the plan's document is in `done/` in the checkout and the plan's branch no longer exists. The tip of the branch the plan landed into (`state.Into`) then stands in for the plan branch's tip:  - **Document:** read at that tip, at its approved path or else under `done/` (`PlanFiles.ReadAt`). - **Steps met:** checked against the same tip. - **`onInto`:** unchanged, as it already reads that branch.  Running plans cost no extra git calls. A plan that isn't finished and has no branch is still left off with the same warning. The same happens if the branch it landed into is missing too.  **Tests.** The existing test for a warned, left-off plan is now a two-row theory in `FeedTests.cs`, with one row for a finished plan and one for an unfinished plan. The finished row records the landing and moves the document to `done/` by hand, rather than running `salon plan finish`.  **Docs not written.** This step may only change `src/**` and `tests/**`, so someone else needs to add this under "Finished" in `docs/salon/concepts/SAL-CN-7-plan.md`:  > Once a finished plan has landed, its branch may be deleted: the page still shows the plan, read from the repository's branch.  **One related case, left alone.** A plan can be finished without any landing, for example if every step was ticked by hand and its branch held nothing new. If that branch is then deleted, the page shows it without a warning. However, a plan not yet approved that needs it would still be told it "cannot be read as its branch has it" (from `CurrentPlans.Read`).  **Not verified.** I didn't try this against real git or your repository's SAL-PL-1 and SAL-PL-2, and didn't look at the page in a browser. | 94800 | 0d22df5b |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Verdict: the code is correct for what was asked. In `RepositoryPlans.Refresh` (src/Salon.Host/FolderTaskFeed.cs:561-565), a plan whose document is in `done/` and whose branch is gone is read at the tip of the branch it landed into. The document is found there at its approved path or under `done/`. The steps met and `onInto` are checked against the same branch. A plan that is not finished still reaches `ResolveBranch` on its own branch and is warned of as before. I ran FolderTaskFeedTests, FeedGitCallsTests and FeedCountsTests: 38 passed. The finished row of the new theory would fail without the change, because `ResolveBranch` would throw, and the other row holds the old warning. - Left undone, for the person to settle at `approve`: the task asked for documentation and none is written. The `implement` step of the `reviewed` workflow may write only `src/**` and `tests/**`, so sending the task back would not mend this. "Finished" in docs/salon/concepts/SAL-CN-7-plan.md should gain the author's sentence: "Once a finished plan has landed, its branch may be deleted: the page still shows the plan, read from the repository's branch." The look interval paragraph in docs/salon/manual/server.md (lines 32-35) should also say that, for a finished plan, the feed asks whether the plan's own branch exists. The author did not mention this second place. - Not blocking, and not said by the author: src/Salon.Host/FolderTaskFeed.cs:562-563 asks `BranchExists` for every plan in `done/`, including those whose branch is still there, before asking `ResolveBranch`. Each is a `git rev-parse` process. The author says only that running plans cost no extra git calls. Each finished plan with a branch now costs two branch calls at each 5 second look, where it cost one. This repository has 26 SAL plans in `done/`. SAL-PL-23 was made to lower these calls. Asking `BranchExists` only after `ResolveBranch` has failed would avoid the extra call. The answers are still held for the look interval, so a quiet refresh inside it asks nothing. - Not blocking, and outside this change: src/Salon.Engine/CurrentPlans.cs:66-72 still reads an approved plan that has not ended from its own branch. A plan finished with no last landing recorded, and whose branch is deleted, would show on the page, but an unapproved plan that needs it would be refused as "cannot be read as its branch has it". The author reported this. It does not touch a plan that landed, which is the case the task describes. - Not verified: I did not try the change on real git, on the real logs of SAL-PL-1 and SAL-PL-2 (git ignores them, so they are not in this worktree), or on the page in a browser. | 180522 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `30799FE711FB4A56`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,070 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 1
- review attempt 1: `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- Verdict: the code is correct for what was asked. In `RepositoryPlans.Refresh` (src/Salon.Host/FolderTaskFeed.cs:561-565), a plan whose document is in `done/` and whose branch is gone is read at the tip of the branch it landed into. The document is found there at its approved path or under `done/`. The steps met and `onInto` are checked against the same branch. A plan that is not finished still reaches `ResolveBranch` on its own branch and is warned of as before. I ran FolderTaskFeedTests, FeedGitCallsTests and FeedCountsTests: 38 passed. The finished row of the new theory would fail without the change, because `ResolveBranch` would throw, and the other row holds the old warning. - Left undone, for the person to settle at `approve`: the task asked for documentation and none is written. The `implement` step of the `reviewed` workflow may write only `src/**` and `tests/**`, so sending the task back would not mend this. "Finished" in docs/salon/concepts/SAL-CN-7-plan.md should gain the author's sentence: "Once a finished plan has landed, its branch may be deleted: the page still shows the plan, read from the repository's branch." The look interval paragraph in docs/salon/manual/server.md (lines 32-35) should also say that, for a finished plan, the feed asks whether the plan's own branch exists. The author did not mention this second place. - Not blocking, and not said by the author: src/Salon.Host/FolderTaskFeed.cs:562-563 asks `BranchExists` for every plan in `done/`, including those whose branch is still there, before asking `ResolveBranch`. Each is a `git rev-parse` process. The author says only that running plans cost no extra git calls. Each finished plan with a branch now costs two branch calls at each 5 second look, where it cost one. This repository has 26 SAL plans in `done/`. SAL-PL-23 was made to lower these calls. Asking `BranchExists` only after `ResolveBranch` has failed would avoid the extra call. The answers are still held for the look interval, so a quiet refresh inside it asks nothing. - Not blocking, and outside this change: src/Salon.Engine/CurrentPlans.cs:66-72 still reads an approved plan that has not ended from its own branch. A plan finished with no last landing recorded, and whose branch is deleted, would show on the page, but an unapproved plan that needs it would be refused as "cannot be read as its branch has it". The author reported this. It does not touch a plan that landed, which is the case the task describes. - Not verified: I did not try the change on real git, on the real logs of SAL-PL-1 and SAL-PL-2 (git ignores them, so they are not in this worktree), or on the page in a browser."

## Files reported changed

- `src/Salon.Host/FolderTaskFeed.cs`
- `tests/Salon.Host.Tests/FeedTests.cs`
