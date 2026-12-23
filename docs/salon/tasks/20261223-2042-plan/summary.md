---
task: 20261223-2042-plan
address: SAL-TK-737
workflow: plan
stopped: gate
started: 2026-12-23T09:43:05Z
ended: 2026-12-23T10:33:11Z
branch: sal/tk-737
base: 5b32cd479450026cd531411253594d94eb491b7e
tokens: 485484
by-model: claude-opus-5-5=146065, claude-sonnet-5-5=193354
budget: 0
---

# Task 20261223-2042-plan

## Task

> # Rewrite SAL-PL-69 around the measured cause of slow refreshes, with every wait in its braces
>
> The person asked for this on 2026-12-23, "Yes please". The refresh that SAL-PL-69b to SAL-PL-69d were to measure over a day has been measured.
>
> ## Measured, 2026-12-23, build `122afc55`
>
> A feed of its own over the two listed repositories, in a scratch copy, read only, while tasks ran and the machine was partly busy.
>
> - After the first, refreshes took 7.8 to 14.6 s, one of them with nothing changed. The first of each run took 32 s and 47 s.
> - `LogRead`, `Kept` and `Build` took under 0.02 s together. `Resolves` took 3.1 to 6.4 s, `Unapproved` about 0.4 s. The rest is in no phase.
> - One refresh, by git's own trace, started 205 git processes one after another, 7.6 s inside git: 63 `rev-parse --verify --quiet
>   refs/heads/<plan branch>^{commit}` and 39 without `^{commit}` in salon, 30 `rev-parse` of a commit already known by its hash, and mostly
>   `ls-tree` and `cat-file` of the same plan documents, one of them read 12 times in that refresh.
> - `RepositoryPlans.Ask` keeps an answer for `RepositoryLook`, 5000 ms. A refresh takes longer, so by the next one every answer has expired.
>   The present option c of `SAL-PL-69d` rests on that cache working. This last point is read from the code and the times.
> - What made the first refresh slow was not looked into: `Total` 32.3 s held `Resolves` 3.9, `Build` 2.4, `Unapproved` 1.6 and `LogRead` 1.1.
>
> ## Wanted
>
> 1. Take out `SAL-PL-69b`, `SAL-PL-69c` and `SAL-PL-69d`: the logging, the day of reading and the choice. In their place, one task makes a refresh ask
>    git a few times and not once or more a plan: every branch's tip in one call each refresh, a commit named by its hash not resolved again,
>    and a document read once for a commit. Its proof is a count of calls to source control, over a world with many plans, and not a time.
>    A branch moved between two refreshes must still be seen in the next. If the one call needs a new member of
>    `Salon.SourceControl.Abstractions`, the plan says so. Check also whether the untimed part of `Total` is these same reads.
> 2. That task comes first, as it is the one a user notices. It waits on `SAL-PL-70b`, which changes the same file.
> 3. Drop the steps on running tasks' logs (`SAL-PL-69e`) and abandoned tasks' views (`SAL-PL-69f`) unless each is worth doing for a reason of its own,
>    which the plan then states. They do not speed up a refresh. Memory may be such a reason: SAL-PL-67d lets go of finished tasks' logs.
> 4. Find whether `SAL-PL-69a` must wait on `SAL-PL-67j`. Both add to `Events.cs`; `SAL-PL-67j` is a long way off. Where the two can land in either
>    order with no conflict worth the wait, take the wait out and say why.
> 5. **Every wait is in a step's braces.** None is left in prose, as `SAL-PL-69c` left its wait on `SAL-PL-67f`. The person, 2026-12-23: "Approval should answer
>    'does this plan sound correct', but dependency should be enforced elsewhere, not by requests to wait." Where a wait cannot be written so, say
>    which and why, under "Open".
>
> The answer to choice 46 stands: an unknown event is skipped only where its line marks it safe, and no event that a budget, a limit, a
> gate, a resume or a decision reads is marked.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | passed: I rewrote `SAL-PL-69` in place. It now has three steps. I ran no checks, and `salon plan check` has not yet run on it.  - **`SAL-PL-69a`** `{after SAL-PL-70b; large}` cuts the git calls a refresh makes. It does four things:   - It adds `IRepository.BranchTips()` in `Salon.SourceControl.Abstractions`, so every branch's tip comes from one `for-each-ref` call. It is built in `GitRepository` and `SimulatedRepository` and held by the contract suite.   - It makes `ReadingRepository` answer `ResolveBranch` and `BranchExists` from that list once per refresh. It also keeps document reads by commit id across refreshes, and `GitRepository` stops re-resolving a full commit id it gave out.   - It removes `Ask`, `_asked` and `RepositoryLook` from `RepositoryPlans`. A branch moved between two refreshes is then seen in the next, not up to 5 s later.   - It proves the change with call counts through `CountingSource` over `LargeWorld`, with no timing. The counts cover the first and the second refresh, and a branch moved by `AdvanceBranch` must show in the next. It also names every git call made outside the timed phases, to settle whether the untimed part of `Total` is these reads. It updates "The look interval" and the bullet after it in `docs/salon/manual/server.md`. - **`SAL-PL-69b`** is the passable-events step, unchanged in substance. It waits on nothing: I took out the wait on `SAL-PL-67j`. That plan's `ResourceGranted` edit sits in a different part of `Events.cs` from the base `TaskEvent` and the three records this step marks (`ProviderVersionReported`, `ModelsReported`, `SessionCompressed`). Any new event is unmarked by default. - **`SAL-PL-69c`** is the gate.  I dropped the logging step, the day of reading, the choice, running tasks' logs folded from an offset (`SAL-PL-69e`) and abandoned tasks' views (`SAL-PL-69f`). Neither of the last two speeds up a refresh. Memory is the only argument for them, and `SAL-PL-67f` is measuring that. Both reasons are written in the plan.  Every wait is in a step's braces. "Open" holds only two facts that step a finds out, and nothing waits on them: whether the repeated commit resolves can all be removed, and whether the untimed part of `Total` is the same reads.  Choice 46 is kept under "Decided". I called `plan_note` for the plan's owner.  I could not verify two things: - That the 30 repeated `rev-parse` calls come from `GitRepository.Resolve` and `TryResolve`. I read that part of `GitSourceControl.cs` only partly and traced nothing. Step a is told to confirm it and to report if it cannot remove them. - That the edits of `SAL-PL-67j` and `SAL-PL-69b` merge cleanly. I read the plan lines and `Events.cs` and did not try a merge.  I did not touch `FolderTaskFeed.cs` or any code. | 85443 | 89f40b66 |
| check | 1 | driver | failed: check failed: plans | 0 |  |
| plan | 2 | claude-sonnet-5-5 | passed: `SAL-PL-69` is rewritten in place and now has three steps: `SAL-PL-69a`, `SAL-PL-69b` and the gate `SAL-PL-69c`. This attempt only shortened the titles of steps a and c, which the plan check had refused as over 40 characters. I could not run `salon plan check` after the edit.  - **`SAL-PL-69a`** is `{after SAL-PL-70b; large}`, titled "Feed refresh: fewer git calls."   - It adds `IRepository.BranchTips()` in `Salon.SourceControl.Abstractions`, so every branch's tip comes from one call each refresh.   - It stops commits named by their hash being resolved again, and reads a document once for a commit.   - It removes `Ask`, `_asked` and `RepositoryLook` from `RepositoryPlans`, so a branch moved between two refreshes shows in the next.   - Its proof is a count of calls to source control, over `LargeWorld`.   - It also settles whether the untimed part of `Total` is these same reads.   - It updates "The look interval" and the bullet after it in `docs/salon/manual/server.md`. - **`SAL-PL-69b`** is the passable-events step. It waits on nothing: I took out the wait on `SAL-PL-67j`. That plan's edit to `Events.cs` is in a different part of the file from the base `TaskEvent` and the three records this step marks, so the two can land in either order. - **`SAL-PL-69c`** is the gate, `{after a, b; gate}`.  I took out the logging step, the day of reading and the choice (`SAL-PL-69b` to `SAL-PL-69d`). I also dropped running tasks' logs (`SAL-PL-69e`) and abandoned tasks' views (`SAL-PL-69f`), because neither speeds up a refresh. Choice 46 stands under "Decided". Every wait is in a step's braces. "Open" holds only two facts that step a finds out, and nothing waits on them: whether the repeated commit resolves can all be removed, and whether the untimed part of `Total` is the same reads.  No wait on a plan not yet in the repository is needed.  I could not verify two things: - **The repeated `rev-parse` calls:** I did not trace whether the 30 repeated calls come from `GitRepository.Resolve` and `TryResolve`. Step a is told to confirm it, and to report if it cannot remove them. - **The merge with `SAL-PL-67j`:** I read the plan lines and `Events.cs` but did not try a merge.  I called `plan_note` for the plan's owner and changed no code. | 21568 | a68f2cea |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: server.md "A first read" bullet left out of step a   `docs/salon/manual/server.md` line 802, in the "A first read" bullet of "How the feed reads", says: "The repository is asked once for each branch tip, branch and commit each plan needs." `SAL-PL-69a` changes that behaviour: every branch's tip comes from one `BranchTips()` call each refresh, and documents are kept by commit across refreshes. The step says it updates only "The look interval" and the bullet after it, so the "A first read" sentence would describe the old per-plan asking. Have step `SAL-PL-69a` also update that sentence of the "A first read" bullet. - to fix: Display title is itself a list of two features   `Display title: Refresh git calls cut, log events passable` joins the plan's two features with a comma. The rule asks for the change in a few words, not a list. Proposed: `Display title: Feed and log reads mended`, or another short phrase that is not a list. - follow-up: SAL-PL-70 prose still names the old SAL-PL-69b   `docs/salon/plans/SAL-PL-70-page-review-fixes.md` lines 30 and 40 say that `SAL-PL-69b` waits on `SAL-PL-70b` and that timing the refresh "is the work of `SAL-PL-69b`". After the re-lettering, `SAL-PL-69b` is the passable-events step, the step that waits on `SAL-PL-70b` is `SAL-PL-69a`, and the timing step is gone. Line 29 also says SAL-PL-69 "measures the refresh". The order itself is held by `{after SAL-PL-70b}`, so only those words are out of date. - unverified: Hash-resolve part of step a has no count proof   The repeated `rev-parse` of a known commit happens inside `GitRepository` (`TryResolve` in `ReadFileAt`, `FileExistsAt` and the others, `src/Salon.SourceControl.Git/GitSourceControl.cs` around lines 406 to 443). `CountingSource` over the simulated repository cannot see those calls. So the counts that step `SAL-PL-69a` asks for prove the branch-tip and document parts, but not that part. The plan says this part may be left undone if it is unsafe. I did not check whether a test of the git adapter could count those calls. | 116096 |  |
| plan | 3 | claude-sonnet-5-5 | passed: Nothing is left to do except my last message. This attempt answered the review's four findings, and I'm reporting the result now.  I rewrote `SAL-PL-69` in place. It has three steps: `SAL-PL-69a`, `SAL-PL-69b` and the gate `SAL-PL-69c`. I could not run `salon plan check` after the edits, because I have no shell.  **What the plan says now** - **`SAL-PL-69a`** is `{after SAL-PL-70b; large}`, titled "Feed refresh: fewer git calls."   - It adds `IRepository.BranchTips()` to `Salon.SourceControl.Abstractions`, so one call each refresh gives every branch's tip.   - It stops a commit already named by its hash being resolved again, and reads a document once for a commit.   - It removes `Ask`, `_asked` and `RepositoryLook` from `RepositoryPlans`, so a branch moved between two refreshes shows in the next.   - Its proof is a count of calls to source control over `LargeWorld`, with the first refresh counted as well as the second. It also settles whether the untimed part of `Total` is these same reads.   - It updates three places in "How the feed reads" of `docs/salon/manual/server.md`: "The look interval", the bullet after it, and the "A first read" bullet. - **`SAL-PL-69b`** is the passable-events step and waits on nothing. I took out the wait on `SAL-PL-67j`: its edit to `Events.cs` is in a different part of the file from the base `TaskEvent` and the three records this step marks. - **`SAL-PL-69c`** is the gate, `{after a, b; gate}`. - **Dropped:** the logging, the day of reading and the choice (`SAL-PL-69b` to `SAL-PL-69d`). I also dropped running tasks' logs (`SAL-PL-69e`) and abandoned tasks' views (`SAL-PL-69f`), because neither speeds up a refresh. - **Kept:** choice 46 stands under "Decided". Every wait is in a step's braces. "Open" holds only two facts that step a finds out, and nothing waits on them. - No wait on a plan that is not yet in the repository is needed.  **What changed in this attempt, from the review** - The display title is now `Feed and log reads mended`, not a list of two features. - Step a now also updates the "A first read" bullet of `docs/salon/manual/server.md`, which described the old per-plan asking. - Step a now asks for a test in the git adapter's tests for the hash part. It counts the commands `GitRepository` runs through the command runner, and holds that a full commit id the repository gave out is read without a further `rev-parse`. If the runner cannot be counted there, the step says so and leaves that part unproved. - In `docs/salon/plans/SAL-PL-70-page-review-fixes.md`, the prose about `SAL-PL-69b` and about "measures the refresh" now names `SAL-PL-69a` and says it asks git fewer times. The order itself was already held by `{after SAL-PL-70b}`. - I called `plan_note` for the plan's owner and changed no code.  **What I could not verify** - **Plan check:** I could not run `salon plan check` after the edits. - **Hash-resolve proof:** I did not check whether the git adapter's tests can count commands through the runner. That is why the step has the fallback above. - **Repeated `rev-parse` calls:** I did not trace whether the 30 repeated calls all come from `GitRepository.Resolve` and `TryResolve`. Step a confirms this. - **Merge with `SAL-PL-67j`:** I read the plan lines and `Events.cs` but did not try a merge. | 33837 | 3f80b9f4 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - follow-up: Step a's hash test names a command runner, not GitProcess   Step `SAL-PL-69a` says the git adapter's test "counts the commands `GitRepository` runs through the command runner". `GitRepository` (`src/Salon.SourceControl.Git/GitSourceControl.cs:66`) does not run git through a command runner. It runs git through `GitProcess`, whose constructor (`src/Salon.SourceControl.Git/GitProcess.cs:16`) takes an `intercept` of each argument list. That hook can count the `rev-parse` calls, so the fallback ("where the runner cannot be counted") should not be needed. The builder will find the hook either way, so this is wording only. Naming `GitProcess`'s `intercept` would spare the builder a search. | 67166 |  |
| plan | 4 | claude-sonnet-5-5 | passed: I left `SAL-PL-69` as it was and undid my edits to `SAL-PL-70`. I could not restore `SAL-PL-70` exactly from main, so it needs a diff against main before it merges.  **`SAL-PL-70`:** I changed two sentences in `docs/salon/plans/SAL-PL-70-page-review-fixes.md`. - The bullet "The whole-task read stops waiting; the refresh is not made faster" is back to naming `SAL-PL-69b`, which "measures the refresh". - Step b's sentence on timing is back to saying `SAL-PL-69b` measures the refresh.  I have no git or shell, so I could not check the file out from main. I rebuilt both sentences from your note and the earlier account, so the wording may differ from main by a few words. If it does, the trial merge on step b's line could still conflict. Please diff the file against main; a checkout of main would replace my wording. The line about `SAL-PL-69a` waiting on `SAL-PL-70b` I left alone, since I believe it was already on main.  **`SAL-PL-69`:** unchanged, as you asked. It still has `SAL-PL-69a`, `SAL-PL-69b` and the gate `SAL-PL-69c`, with every wait in a step's braces. I ran no `salon plan check`.  I called `plan_note` for `SAL-PL-69` again, since it is required on every attempt. | 29769 | cb1a7624 |
| check | 4 | driver | passed: checks passed | 0 |  |
| review | 3 | claude-opus-5-5 | failed: - to fix: SAL-PL-70 still differs from the task's base on 3 lines   The note of 2026-12-23 asks that every edit to `docs/salon/plans/SAL-PL-70-page-review-fixes.md` be undone, so that the file is as it is on main. Measured against the task's base `5b32cd479450`, `change.diff` still changes three lines of that file:   - Line 29. Base: "SAL-PL-69, not yet approved, measures the refresh and makes it cheaper." Now: "`SAL-PL-69b`, not yet approved, measures the refresh."   - Line 30. Base: "its step `SAL-PL-69b` is to wait on". Now: "its step `SAL-PL-69a` is to wait on".   - Line 40, step b, the line the note says conflicts on `sal/pl-70`. Base: "which is the work of `SAL-PL-69b`." Now: "which `SAL-PL-69b` measures."   The author says they rebuilt these sentences from memory and left line 30 alone because they thought it was already on main. It was not: the base has `SAL-PL-69b`. Put back the base text of all three lines word for word, as quoted above. Afterwards `change.diff` should not touch `SAL-PL-70-page-review-fixes.md` at all. - follow-up: Step a's hash test names a command runner, not GitProcess   This is the earlier follow-up, and it still applies. The note says to change nothing in SAL-PL-69, so it is not something to fix here. Step `SAL-PL-69a` says the test counts the commands `GitRepository` runs "through the command runner". `GitRepository` in fact runs git through `GitProcess`, and the `intercept` hook of `GitProcess` (`src/Salon.SourceControl.Git/GitProcess.cs:16`) is what can count the `rev-parse` calls. | 52940 |  |
| plan | 5 | claude-sonnet-5-5 | passed: I put the three lines of `docs/salon/plans/SAL-PL-70-page-review-fixes.md` back to the base wording the review quoted. I couldn't confirm the file now matches main. I have no git or shell, so I made the edits from the reviewer's quoted fragments, not from a checkout, and I ran no `salon plan check`.  - **Line 29:** the bullet now says "SAL-PL-69, not yet approved, measures the refresh and makes it cheaper." - **Line 30:** the sentence now says "its step `SAL-PL-69b` is to wait on". - **Line 40, step b:** the sentence now says "which is the work of `SAL-PL-69b`."  I replaced only the quoted fragments, so the rest of each line is as it was. `change.diff` should no longer touch the file, but please check that against the base `5b32cd479450`.  **`SAL-PL-69`:** unchanged, as the note asked. It has `SAL-PL-69a`, `SAL-PL-69b` and the gate `SAL-PL-69c`, with every wait in a step's braces. I called `plan_note` for it again.  **Left undone:** `SAL-PL-69a` says its hash test counts commands that `GitRepository` runs "through the command runner". `GitRepository` actually runs git through `GitProcess`, and its `intercept` hook (`src/Salon.SourceControl.Git/GitProcess.cs:16`) is what can count the `rev-parse` calls. I left the plan alone because the note says to change nothing in it. I also put the correction in the `plan_note` for the plan's future owner. | 22737 | 817d46c4 |
| check | 5 | driver | passed: checks passed | 0 |  |
| review | 4 | claude-opus-5-5 | passed: - follow-up: Step a's hash test names a command runner, not GitProcess   This was raised in earlier reviews and still holds. The note of 2026-12-23 says to change nothing in SAL-PL-69, so it is not to be fixed in this task. Step `SAL-PL-69a` says the git adapter's test counts the commands `GitRepository` runs "through the command runner". `GitRepository` runs git through `GitProcess`, and the `intercept` hook of `GitProcess`'s constructor (`src/Salon.SourceControl.Git/GitProcess.cs:16`) is what can count the `rev-parse` calls. The author has put this correction in the plan's note for whoever builds the step. | 55928 |  |

## Texts that judged

- review attempt 4: role `645E25950B6D92F7`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `plans` exited 1
- check attempt 2: `plans` exited 0
- check attempt 3: `plans` exited 0
- check attempt 4: `plans` exited 0
- check attempt 5: `plans` exited 0

## Tool calls

- plan attempt 1: `read_file` 10, `search_files` 15, `list_files` 1, `delete` 1, `plan_note` 1, 1 refused
- plan attempt 2: `search_files` 1, `plan_note` 1
- review attempt 1: `read_file` 6, `search_files` 10, `list_files` 2, 1 refused
- plan attempt 3: `read_file` 3, `search_files` 1, `plan_note` 1
- review attempt 2: `read_file` 3, `search_files` 5
- plan attempt 4: `search_files` 5, `read_file` 1, `list_files` 1, `plan_note` 1, 1 refused
- review attempt 3: `search_files` 1, `read_file` 2
- plan attempt 5: `search_files` 1, `plan_note` 1
- review attempt 4: `read_file` 3, `search_files` 1, 1 refused

## Loops

- check back to plan, iteration 1
- review back to plan, iteration 1
- review back to plan, iteration 2

## What the human did

- at gate approve, sent the work back to plan: SAL-PL-69 is right as rewritten: change nothing in it. Undo every edit to docs/salon/plans/SAL-PL-70-page-review-fixes.md, so that the file is as it is on main. SAL-PL-70 is approved and its document is ticked on sal/pl-70, and a trial merge of this edit there conflicts on the line of step b. That SAL-PL-70 still names SAL-PL-69b in prose does no harm: the wait is in SAL-PL-69a's braces.

## Friction

- waited: 27 min in all to start or for the machine's resources
- refused: plan attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 2: passed with findings: "- follow-up: Step a's hash test names a command runner, not GitProcess   Step `SAL-PL-69a` says the git adapter's test "counts the commands `GitRepository` runs through the command runner". `GitRepository` (`src/Salon.SourceControl.Git/GitSourceControl.cs:66`) does not run git through a command runner. It runs git through `GitProcess`, whose constructor (`src/Salon.SourceControl.Git/GitProcess.cs:16`) takes an `intercept` of each argument list. That hook can count the `rev-parse` calls, so the fallback ("where the runner cannot be counted") should not be needed. The builder will find the hook either way, so this is wording only. Naming `GitProcess`'s `intercept` would spare the builder a search."
- went round: attempts reached by loops, send-backs and retries: `plan` 5, `check` 5, `review` 4; 108434 weighted tokens
- refused: plan attempt 4: `read_log` refused once: "The task's description does not cite SAL-TK-737, so its log is not given."
- refused: review attempt 4: `read_file` refused once: "Give a path listed by list_files."
- review finding: review attempt 4: passed with findings: "- follow-up: Step a's hash test names a command runner, not GitProcess   This was raised in earlier reviews and still holds. The note of 2026-12-23 says to change nothing in SAL-PL-69, so it is not to be fixed in this task. Step `SAL-PL-69a` says the git adapter's test counts the commands `GitRepository` runs "through the command runner". `GitRepository` runs git through `GitProcess`, and the `intercept` hook of `GitProcess`'s constructor (`src/Salon.SourceControl.Git/GitProcess.cs:16`) is what can count the `rev-parse` calls. The author has put this correction in the plan's note for whoever builds the step."

## Files reported changed

- `docs/salon/plans/SAL-PL-69-passable-events-and-cheaper-refresh.md`
- `docs/salon/plans/SAL-PL-70-page-review-fixes.md`
