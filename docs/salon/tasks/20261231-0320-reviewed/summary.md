---
task: 20261231-0320-reviewed
address: SAL-TK-1178
workflow: reviewed
steps: SAL-PL-101c
stopped: reviewed
started: 2026-12-30T16:20:06Z
ended: 2026-12-30T17:11:54Z
branch: sal/tk-1178
base: 27f4216baf46d9c42b6905077eaf9407c3cba6eb
tokens: 403142
by-model: claude-opus-5-6=97229, claude-sonnet-5-6=208684
budget: 0
---

# Task 20261231-0320-reviewed

## Task

> This step teaches source control to read a listed library. Nothing calls the new member yet: SAL-PL-101e gives it to every opened repository, SAL-PL-101d writes the library's branches, SAL-PL-101h makes commits there. Leave all three alone.
>
> Read in `docs/salon/plans/SAL-PL-101-submodule-consumer-branches.md`, under "The author's choices": "`move_submodule` reads the listed library", "One source control for every opening", "A submodule inside an opted-in library is read-only" and "A repository that has not opted in starts the same git calls".
>
> **Where to start**
> - `src/Salon.SourceControl.Git/GitSourceControl.cs`, class `GitRepository`:
>   - `FillSubmodules` and `Fill`: `Fill` takes each submodule's repository from `Path.Combine(checkout, path)`. That is where a library folder takes its place, at the top level only. Its recursion then reads nested submodules from the folder it was given, which is what is wanted.
>   - `Refill`: has its own `Initialised(source)` test and its own source under `_main`. `MoveSubmodule` and `PutBack` both use it, so both get the library through it.
>   - `MoveSubmodule`: the lookup of the commit, the remote-tracking rule, the `rev-list` and the `log` all run in `source`.
>   - `FollowPointers` and `Follow`: run after `Merge` and `FastForward`. `Follow` calls itself for nested submodules, so a library's path must be matched in the consumer only, not again further down.
>   - `NoFetch`: only stops a partial clone's lazy fetch.
> - `src/Salon.SourceControl.Abstractions/ISourceControl.cs`: the comments on `Merge`, `FillSubmodules`, `MoveSubmodule` and `PutBack` are the contract. Several say "Nothing is fetched" or "from the repository at the same path in the main checkout". Make them true for a library.
> - `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`, `FillSubmodules`, `SubmodulesAt`, `MoveSubmodule`: the simulation holds no submodule, so its new member has no library to read.
> - `src/Salon.Engine/SharedSubmodules.cs`, for reading only: `Resolved(Consumer, Libraries)` and `SharedLibrary(Path, Folder)` are what SAL-PL-101e will turn into your function's answer. The abstractions cannot refer to the engine, so define the type of the answer in `Salon.SourceControl.Abstractions`, with the same content.
>
> **Settled**
> - The function is asked when a member needs the libraries, never when the repository is opened or the new member is called, and its answer is not kept from one call of a member to the next. A setting changed while the server holds a repository open must be seen.
> - A library is read from its listed folder even where the main checkout never initialised the submodule: the submodule is then filled, not answered as unfilled. In `Follow`, a submodule that is not initialised is still left as it is.
> - In `MoveSubmodule` with a library, the three holders in the step's line are the whole rule. Today's exemption for a repository with no remote does not apply. A library with a detached HEAD has no checked-out branch. The refusal says which holders were looked for. Match the consumer's branches with the slash after the key, so that key `nova` does not take the branches of `nova-two`.
> - `MoveSubmodule` also needs the old pointer, for its count and subjects. Where the library lacks it, refuse with the same message as for any recorded commit the library lacks, not with git's raw failure.
> - In `Follow`, keep every test that is there before the checkout (at the old pointer, nothing uncommitted), and fetch only after they pass and only where the submodule lacks the commit. A fetch that fails leaves the submodule as it was and the merge stands: nothing about a submodule refuses a merge or throws from it.
> - The fetch brings the commit and changes nothing else that a person would see in the submodule: no branch, tag or remote-tracking ref, and no fetch of nested submodules. Nested submodules follow as today; one that lacks its commit is left. Say so in the comment.
> - The library folder is only read by this step: no ref, file or index in it changes.
>
> **To find out**
> The plan leaves this open: "Whether git fetches a commit from the listed library by its id on this git, or needs a ref name." Try it with a commit that is the tip of no branch, and also with `protocol.version=0` set, since a person's settings may choose the protocol. If an id is refused in either case, use a way that works in both without writing in the library. State what you found, with the git version, in your account: later steps read it there. Salon supports git from 2.38.
>
> **Tests**
> In `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs`, on `GitSourceControlFixture`. `WithSubmodules` gives a consumer with a library at `Modules/X`, which has its own `Inner`; the `Library` folder it returns can stand as the listed library. `Pushed` fetches into the main checkout, so it hides what these tests must catch: commit in the library without that fetch. Copy:
> - `Submodules_are_filled_at_the_recorded_commits_and_git_sees_nothing_of_them` for the fill, with its `FilesUnder` comparison for a folder that is only read.
> - `A_recorded_commit_the_submodule_lacks_is_refused_with_how_to_fetch_it` for the message.
> - `A_submodule_follows_a_pointer_the_main_checkout_moved_at_any_depth` and `A_submodule_that_cannot_follow_is_left_as_it_was_and_the_move_is_made` for `Follow`.
> - `A_refused_move_says_why_and_changes_nothing` for the move.
> - `Filling_a_folder_without_gitmodules_starts_no_git` for watching git's calls: record the arguments, and compare a repository whose function gives no library with one opened as today, over a fill, a move and a merge that moves a pointer.
>
> It is done when each case the step's line lists has a test that fails without the change, the existing submodule tests pass unedited, and the `IRepository` comments say what the members now do.
>
> The step's line, as the user approved it: **Source control reads a listed library.** `IRepository` gains a member that takes a function which gives the consumer's listed key and its libraries, each a submodule's path and the folder of its repository. The member answers a repository that asks the function whenever a member needs the libraries. `SAL-PL-101d` and `SAL-PL-101h` use the key. Where the function gives no library, every member does as today and starts the same git calls. Where the function gives a library, for that submodule's path only: `FillSubmodules` and `Refill` read the library folder, and nested submodules from the library folder's own; a recorded commit that the library lacks throws a message that names the library folder and `git fetch`; `MoveSubmodule` resolves the commit in the library folder and refuses a commit that neither the library's checked-out branch, a remote-tracking branch of the library, nor a branch `consumer/<consumer's key>/…` of the library holds; and `Follow` fetches the new commit from the library folder into the main checkout's submodule before the checkout. Tests in `GitSourceControlTests`, on `GitSourceControlFixture`, catch: a fill from the main checkout's stale submodule; a main checkout left behind its pointer for want of the commit; a move to a commit that only a task branch of the library holds; a repository with no library behaving otherwise than today.
>
> This is step SAL-PL-101c of the plan in docs/salon/plans/SAL-PL-101-submodule-consumer-branches.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-101c` is built: source control can now read a listed library. Nothing calls it yet. The build passes and `GitSourceControlTests` pass, the existing submodule tests unedited. I ticked the step in the plan.  **What changed** - `IRepository.WithLibraries(Func<SubmoduleLibraries?>)` returns a repository that asks the function only when a member needs a library, once per call. The two new types, `SubmoduleLibrary` and `SubmoduleLibraries`, are in the abstractions. - For a listed submodule, at the top level only:   - Fill and put back read the library folder, even where the main checkout never initialised the submodule.   - A move resolves the commit there and applies your three-holder rule.   - A merge or fast-forward first fetches a commit the main checkout's submodule lacks. - A commit the library lacks is refused with a message naming the folder and `git fetch`. - The simulated repository returns itself, since it has no submodules. - The interface comments describe the new behaviour. All changed files are within the step's listed files.  **The plan's open question** On git 2.45.2.windows.1, the default protocol fetches a commit by its id even when it is no branch's tip. `protocol.version=0` and `1` refuse it ("Server does not allow request for unadvertised object"). Passing `-c protocol.version=2` on the fetch overrides the person's setting and writes nothing in the library, so no ref name is needed. I did not try git 2.38.  The fetch also passes `--no-prune`. Without it, a person's `fetch.pruneTags` setting could make a fetch from a folder path fetch and prune tags.  **For later steps** - **`SAL-PL-101e`:** the function you pass must not throw. It is asked during `Merge` and `FastForward` after the branch has moved, so an error such as an unreadable `salon.json` would come out of a merge that already stands. It should answer null instead. - **Manual:** I did not change it, because nothing a person can reach behaves differently yet. `SAL-PL-101e` covers those pages. - **Protocol settings:** a person's `protocol.file.allow=never` would block the fetch. The merge still stands and the submodule is left behind its pointer. | 192738 | 0b4c6485 |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.Core.Tests.SourceControlContractTests.No_file_of_the_…` | 0 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: `SAL-PL-101c` is built and ticked in the plan: source control can now read a listed library. Nothing calls it yet.  **This attempt:** the check failed because a comment on `FillSubmodules` wrote `git fetch`, and the source control contract may not name git. It now says "says to fetch there". I re-ran that test, the other word-scan tests, the simulated source control tests and the architecture tests, and they pass. I did not re-run `GitSourceControlTests`: they passed in the first attempt, and only this comment has changed since.  **What the step does** - `IRepository.WithLibraries(Func<SubmoduleLibraries?>)` returns a repository that asks the function only when a member needs a library, once per call. The two new types, `SubmoduleLibrary` and `SubmoduleLibraries`, are in the abstractions. - For a listed submodule, at the top level only:   - Fill and put back read the library folder, even where the main checkout never initialised the submodule.   - A move resolves the commit there and applies your three-holder rule.   - A merge or fast-forward first fetches a commit the main checkout's submodule lacks. - A commit the library lacks is refused with a message naming the folder and `git fetch`. - The simulated repository returns itself, since it has no submodules. - All changed files are within the step's listed files.  **The plan's open question** On git 2.45.2.windows.1, the default protocol fetches a commit by its id even when it is no branch's tip. `protocol.version=0` and `1` refuse it ("Server does not allow request for unadvertised object"). Passing `-c protocol.version=2` on the fetch overrides the person's setting and writes nothing in the library, so no ref name is needed. I did not try git 2.38.  The fetch also passes `--no-prune`. Without it, a person's `fetch.pruneTags` setting could make a fetch from a folder path fetch and prune tags.  **For later steps** - **`SAL-PL-101e`:** the function you pass must not throw. `Merge` and `FastForward` ask it after the branch has moved, so an error such as an unreadable `salon.json` would come out of a merge that already stands. It should answer null instead. - **Manual:** I did not change it, because nothing a person can reach behaves differently yet. `SAL-PL-101e` covers those pages. - **Protocol settings:** a person's `protocol.file.allow=never` would block the fetch. The merge still stands and the submodule is left behind its pointer. | 15946 | 0099ca12 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: Fetch by id was not tried on git 2.38   Follow's fetch of a commit that is no branch's tip relies on `-c protocol.version=2`. The test for it passes on this machine's git, by default and with protocol.version=0 set in the submodule. Salon supports git from 2.38, and nobody has run it there. To settle it, run `dotnet test --filter "FullyQualifiedName~A_submodule_is_given_the_commit_it_lacks_from_the_library_and_nothing_else"` with git 2.38 first on the path. Both rows should pass. - follow-up: Comment on --no-prune in Fetch may be wrong   src/Salon.SourceControl.Git/GitSourceControl.cs, `Fetch`: the comment says `--no-prune` keeps `fetch.pruneTags` from fetching and pruning tags. As I remember git's source, pruneTags is ignored once a refspec is given, and this call always gives the commit as one. I could not run git to check. The flag does no harm. If the test A_submodule_is_given_the_commit_it_lacks_from_the_library_and_nothing_else still passes with `--no-prune` removed, drop the flag and that sentence of the comment. - follow-up: No test that a library is matched only at the top   `Fill` and `Follow` pass `NoLibrary` when they recurse, so a library listed at `Inner` does not stand for `Modules/X/Inner`. The code is right by reading, and WithLibraries' comment promises it. If the recursion passed `libraryOf` on instead, no test would fail, since every test lists `Modules/X` alone. A second library at `Inner`, whose folder is another repository, in the fill test would catch it. SAL-PL-101d edits the same files and could add it. - follow-up: SAL-PL-101e must pass a function that never throws   `Follow` asks for the libraries after the branch has moved, and `Follow` and `FollowPointers` catch only SourceControlException. Any other exception from the function, such as one from an unreadable salon.json, would come out of `Merge` or `FastForward` although the merge stands. The contract on WithLibraries says that the function does not throw, so this step is sound. SAL-PL-101e must answer null for every failure to read the setting or the list, and should test that. | 194458 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8425C62CCAB4854F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.Core.Tests.SourceControlContractTests.No_file_of_the_…`. It was run twice: Salon.Core.Tests.SourceControlContractTests.No_file_of_the_contract_mentions_git alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 12,903 tests passed

## Tool calls

- implement attempt 1: `read_file` 14, `search_files` 11, `test` 2, `report` 1, `delete` 1, `build` 1, `plan_step` 1, 1 refused
- implement attempt 2: `search_files` 2, `test` 1
- review attempt 1: `read_file` 8, `search_files` 7, `test` 1

## Loops

- check back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "No match for after in this file."
- waited: 11 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: Fetch by id was not tried on git 2.38   Follow's fetch of a commit that is no branch's tip relies on `-c protocol.version=2`. The test for it passes on this machine's git, by default and with protocol.version=0 set in the submodule. Salon supports git from 2.38, and nobody has run it there. To settle it, run `dotnet test --filter "FullyQualifiedName~A_submodule_is_given_the_commit_it_lacks_from_the_library_and_nothing_else"` with git 2.38 first on the path. Both rows should pass. - follow-up: Comment on --no-prune in Fetch may be wrong   src/Salon.SourceControl.Git/GitSourceControl.cs, `Fetch`: the comment says `--no-prune` keeps `fetch.pruneTags` from fetching and pruning tags. As I remember git's source, pruneTags is ignored once a refspec is given, and this call always gives the commit as one. I could not run git to check. The flag does no harm. If the test A_submodule_is_given_the_commit_it_lacks_from_the_library_and_nothing_else still passes with `--no-prune` removed, drop the flag and that sentence of the comment. - follow-up: No test that a library is matched only at the top   `Fill` and `Follow` pass `NoLibrary` when they recurse, so a library listed at `Inner` does not stand for `Modules/X/Inner`. The code is right by reading, and WithLibraries' comment promises it. If the recursion passed `libraryOf` on instead, no test would fail, since every test lists `Modules/X` alone. A second library at `Inner`, whose folder is another repository, in the fill test would catch it. SAL-PL-101d edits the same files and could add it. - follow-up: SAL-PL-101e must pass a function that never throws   `Follow` asks for the libraries after the branch has moved, and `Follow` and `FollowPointers` catch only SourceControlException. Any other exception from the function, such as one from an unreadable salon.json, would come out of `Merge` or `FastForward` although the merge stands. The contract on WithLibraries says that the function does not throw, so this step is sound. SAL-PL-101e must answer null for every failure to read the setting or the list, and should test that."

## Files reported changed

- `src/Salon.SourceControl.Abstractions/ISourceControl.cs`
- `src/Salon.SourceControl.Abstractions/Types.cs`
- `src/Salon.SourceControl.Git/GitSourceControl.cs`
- `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`
- `tests/Salon.Core.Tests/SourceControl/GitSourceControlFixture.cs`
- `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs`
- `tests/Salon.Core.Tests/SourceControl/ProbeFetchTests.cs`
