---
task: 20270101-1813-reviewed
address: SAL-TK-1279
workflow: reviewed
stopped: gate
started: 2027-01-01T07:13:33Z
ended: 2027-01-01T08:27:37Z
branch: sal/tk-1279
base: 264c158a9385f4a3cf2af61f73d7cd17b6f723f4
tokens: 524635
by-model: claude-opus-5-6=106549, claude-sonnet-5-6=311537
budget: 0
---

# Task 20270101-1813-reviewed

## Task

> The `process` check of a plan's landing (`dotnet test -m:6 --filter "Tier=process"`) now often reaches its limit of 20 minutes, so a landing gets no full result. In the landing logs, the 202 `process` tests of `Salon.Core.Tests` alone took 10 to 15 minutes. All of them are in one class, `GitSourceControlTests`, and xUnit runs the tests of one class one after another. Split that class so that they run side by side, and mend one phone test that failed in such a run.
>
> **1. Split the contract suite**
> - `tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs` is an abstract class of about 2,100 lines, divided by comments such as `// ---- Branches`, `// ---- CommitStaged`, `// ---- Merge and Conflicts` and `// ---- Working copies`.
> - `GitSourceControlTests.cs` beside it runs the suite on real git and adds tests of its own, with submodules. `SimulatedSourceControlTests.cs` runs the same suite on the simulation, in the first tier, and may add tests of its own.
> - Divide the suite into several abstract classes along those sections, with what they share in one base. Give each a class that runs it on git, with `[Trait("Tier", "process")]`, and one that runs it on the simulation, with no tier. Divide git's own tests as well if they take long together.
> - Divide by time and not by the count of tests: the longest class decides how long the project takes. Measure with the `test` tool and `everyTier`, which leaves out the filter that hides `process` tests. One call has 10 minutes, so select a part of the suite at a time before the split.
> - `GitSourceControlFixture.cs` sets environment variables for the whole process in its static constructor and shares one `GitTemplate`. Make sure both hold when several classes start at once.
> - `tests/Salon.Core.Tests/RealUseTests.cs` lists by name the classes that use real git. Put the new names in its `OnGit` list.
>
> **2. The phone test**
> - `A_phones_chat_is_left_by_one_step_back_and_leaves_none_behind` in `tests/Salon.Engine.Tests/Scripts/MockPageTests.cs` failed once, in a landing's run on a busy machine: "Waited 30 seconds for the task selected, which did not come", at line 188. The press before it, on the task's mark at line 187, had no effect. The same press works at lines 156 and 173 of the same run.
> - Run it alone several times, and find why a press can be lost there. A possible cause, not confirmed: the press comes while the server is still drawing the page after the step back. The test already waits for that in two places.
> - If the test presses too early, make it wait for what shows that the page is ready, and not for a longer fixed time. If the page itself loses a press that a person could make, leave the test as it is and say so in your closing account with the cause. If you find no cause, mark the test `flaky` with a comment that says what was seen.
>
> **To stay as it is**
> - Every test and every `InlineData` row still runs, against git and against the simulation as now. None is removed, skipped or weakened, and none but the phone test may change its tier.
> - The check's command and its limit in `salon.json`.
> - Nothing under `src/`.
>
> **Done when** the build and the first tier pass, every new git class passes with `everyTier`, and your closing account gives: the number of tests on git and on the simulation before and after, which must be equal; the time of each new git class; the time of all of them run in one call; and what you found about the phone test.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | failed: claude was stopped after 30 minutes without finishing. | 166500 | 1fe06b40 |
| implement | 2 | claude-sonnet-5-6 (high) | passed: The split and the phone test mend are both in place. All git classes in one call take **4m 14s** for their 202 tests, down from the 10 to 15 minutes the landing logs showed. I didn't time the whole `dotnet test -m:6 --filter "Tier=process"` command.  **The split** - **Contract suite:** it is now a shared base and five classes: repository, commit, content, merge and working copy. Each runs on git (`process`, in the new `GitContractTests.cs`) and on the simulation (no tier). - **Git's own tests:** these needed splitting too, as one class they ran past the 10-minute limit of a call. They are now eight classes. - **No test changed:** no test body or `InlineData` row was changed or removed. A few helpers moved into base classes. - **`RealUseTests`:** `OnGit` lists the new names. - **Fixture:** it holds when classes start together and needed no change. A static constructor runs only once, and `GitTemplate` is built through a `Lazy`. - **Untouched:** nothing under `src/`, and not `salon.json`.  \| Tests \| Before \| After \| \|---\|---\|---\| \| Contract suite on git \| 117 \| 117 \| \| Git's own \| 85 \| 85 \| \| **Total on git** \| **202** \| **202** \| \| Contract suite on the simulation \| 117 \| 117 \|  **Time of each git class, all running in one call**  \| Class \| Time \| \|---\|---\| \| `GitLibraryMergeTests` \| 4m 14s \| \| `GitLibraryChangeTests` \| 3m 55s \| \| `GitSubmoduleRefusedMoveTests` \| 3m 54s \| \| `GitLibraryMergeConflictTests` \| 3m 52s \| \| `GitLibraryBranchTests` \| 3m 49s \| \| `GitSubmoduleMoveTests` \| 3m 39s \| \| `GitLibraryLeftAloneTests` \| 3m 37s \| \| `GitUnlistedLibraryTests` \| 3m 37s \| \| `GitMergeContractTests` \| 2m 51s \| \| `GitWorkingCopyContractTests` \| 2m 11s \| \| `GitCommitContractTests` \| 1m 53s \| \| `GitContentContractTests` \| 1m 42s \| \| `GitSourceControlTests` \| 1m 26s \| \| `GitRepositoryContractTests` \| not in that run's report; 54s in an earlier run, 26s alone \|  I got these times with temporary code that made each class's last test fail with its elapsed time. That code is removed. Splitting the three longest classes only took the run from 4m 46s to 4m 14s, because each class slows as more run at once. More splitting is unlikely to help much.  **The phone test** - **Likely cause:** stepping back draws another scene, and the plane glides to it. The test pressed the task's mark as soon as the address and side strip had changed, while the mark could still be moving. - **Why the press is lost:** the test finds where the mark is and then presses in separate calls, so on a busy machine the mark can move in between. - **Fix:** after both steps back, the test now waits for the top scene with the view at rest. It uses the same check as the "going into a task" test, now shared between them. - **Not a page fault:** pressing something during a short animation can miss, so I changed the test and not the page. - **Not reproduced:** it passed five times alone before the change, so the cause comes from reading the code. It passed once after the change.  **What I checked at the end** - The changed phone test and the "going into a task" test pass. - `RealUseTests`, `TestTierTests` and the 117 simulation tests pass. - I didn't run the whole first tier, or `build` on its own after the last edits, though the test runs compiled without errors. The check step runs both. | 145037 | 557a2d54 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: The landing's whole process check was not timed   No step can run the whole tier: the test tool needs names. In my run, all 14 git classes of Salon.Core.Tests passed in one call, 202 tests in 5m 21s (the author measured 4m 14s). In a landing they also share the machine with the process tests of the other projects, which may slow both. Run `dotnet test -m:6 --filter "Tier=process"` by hand or read the next landing's log. Expect it to end within its 20 minutes, with Salon.Core.Tests no longer the longest part by 10 to 15 minutes. - unverified: The phone test's lost press was never reproduced   The author's cause, a press on the task's mark while the plane still glides after a step back, comes from reading. It fits `plane.js`: a passage moves the view for 450 ms, and `ClickAsync` finds the mark and presses it in separate calls. I tried the press in the scene `loops` at 390 wide, with waits of 60, 200 and 1500 ms after the step back, and the task was selected each time. The new wait does rule that race out: the new scene's view is moved as the scene is drawn, so the kept view matches it again only at the end of the glide. The changed test passed once in my run. Only later landings on a busy machine can show that the failure is gone. If it comes back at the same place, the cause is another one. - follow-up: A press early in a glide may move the mark from under it   From reading `src/Salon.UI/wwwroot/plane.js`, not seen. `onDown` stops a running glide and then calls `set`, which holds the zoom to its limits. Coming out of a task, the glide may begin zoomed in beyond `maxZoom`, so a press in its first part can make the view jump between pointer down and pointer up. The click then lands on no mark and a person's press is lost. This change could not mend it, as nothing under `src/` was to change. Worth a look with a slowed glide. - follow-up: Stray blank lines at the new class boundaries   In `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs`, `GitSubmoduleMoveTests` opens with a blank line after its brace, and the classes from `GitSubmoduleMoveTests` to `GitLibraryChangeTests` end with a blank line before the closing brace. The rest of the file does neither. It can be tidied when the file is next changed. | 213098 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `ACF917A978FD6256`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,934 tests passed

## Tool calls

- implement attempt 1: `list_files` 1, `search_files` 13, `read_file` 20, `test` 7, `build` 3, `post` 1, 3 refused
- implement attempt 2: `search_files` 15, `test` 10, `report` 2, `read_file` 9, 2 refused
- review attempt 1: `search_files` 11, `read_file` 12, `list_files` 1, `test` 3, `look` 4

## Session compressions

- implement attempt 2: 1

## Friction

- refused: implement attempt 1: `name_task` refused 2 times: "The name is 41 characters long, and the most is 40. Use a few plain words, not a sentence."
- broke off: implement attempt 1: `test` was stopped at a call's time
- refused: implement attempt 1: `search_files` refused once: "Give 1 to 16 queries."
- stopped: implement attempt 1: stopped at the step's time
- refused: implement attempt 2: `report` refused 2 times: "No build or test call has been made in this attempt."
- waited: 9 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: The landing's whole process check was not timed   No step can run the whole tier: the test tool needs names. In my run, all 14 git classes of Salon.Core.Tests passed in one call, 202 tests in 5m 21s (the author measured 4m 14s). In a landing they also share the machine with the process tests of the other projects, which may slow both. Run `dotnet test -m:6 --filter "Tier=process"` by hand or read the next landing's log. Expect it to end within its 20 minutes, with Salon.Core.Tests no longer the longest part by 10 to 15 minutes. - unverified: The phone test's lost press was never reproduced   The author's cause, a press on the task's mark while the plane still glides after a step back, comes from reading. It fits `plane.js`: a passage moves the view for 450 ms, and `ClickAsync` finds the mark and presses it in separate calls. I tried the press in the scene `loops` at 390 wide, with waits of 60, 200 and 1500 ms after the step back, and the task was selected each time. The new wait does rule that race out: the new scene's view is moved as the scene is drawn, so the kept view matches it again only at the end of the glide. The changed test passed once in my run. Only later landings on a busy machine can show that the failure is gone. If it comes back at the same place, the cause is another one. - follow-up: A press early in a glide may move the mark from under it   From reading `src/Salon.UI/wwwroot/plane.js`, not seen. `onDown` stops a running glide and then calls `set`, which holds the zoom to its limits. Coming out of a task, the glide may begin zoomed in beyond `maxZoom`, so a press in its first part can make the view jump between pointer down and pointer up. The click then lands on no mark and a person's press is lost. This change could not mend it, as nothing under `src/` was to change. Worth a look with a slowed glide. - follow-up: Stray blank lines at the new class boundaries   In `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs`, `GitSubmoduleMoveTests` opens with a blank line after its brace, and the classes from `GitSubmoduleMoveTests` to `GitLibraryChangeTests` end with a blank line before the closing brace. The rest of the file does neither. It can be tidied when the file is next changed."

Said by agents, in their own words:

- implement attempt 2:
  > The test tool gives only a whole run's time, no time per class or test. The task asked for each class's time from one run, so I added temporary throwing code to the tests, ran it twice and removed it: about 10 minutes. Per-class durations in the test report would have spared that.

## Files reported changed

- `tests/Salon.Core.Tests/RealUseTests.cs`
- `tests/Salon.Core.Tests/SourceControl/GitContractTests.cs`
- `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs`
- `tests/Salon.Core.Tests/SourceControl/SimulatedSourceControlTests.cs`
- `tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs`
- `tests/Salon.Engine.Tests/Scripts/MockPageTests.cs`
