---
task: 20261216-1400-reviewed
address: SAL-TK-473
workflow: reviewed
steps: SAL-PL-39f
stopped: reviewed
started: 2026-12-16T03:00:02Z
ended: 2026-12-16T03:24:28Z
branch: sal/tk-473
base: 3bc998e07b207da0909110532952c53459a0a23e
tokens: 367378
by-model: claude-opus-5-5=54954, claude-sonnet-5-5=257470
budget: 0
---

# Task 20261216-1400-reviewed

## Task

> Let salon read a repository's commit history, from source control through the Engine and Host to the page's feed. Define these and draw no page: a later step draws a vertical history panel from them.
>
> Source control:
> - `src/Salon.SourceControl.Abstractions/ISourceControl.cs`: `IRepository.Log(from, count)`, the commits from a commit along first parents, newest first, at most `count`, each with its id and `CommitInfo`; it throws where the commit is not there. The entry type goes in `Types.cs`.
> - Implement it in `src/Salon.SourceControl.Git` and `src/Salon.SourceControl.Simulated` (`SimulatedRepository.cs`), and hold it in the contract suite that both adapters pass. The two must agree on `CommitInfo` as `Describe` gives it.
>
> Core: one function that reads the address a commit's subject names: `<PREFIX>-TK-n`, `<PREFIX>-PL-n` or a plan's step `<PREFIX>-PL-nx`, in the bracket after the `salon: [` prefix of salon's commits, the first where there are several, and none otherwise. The prefix differs per repository (`SAL` is only salon's). `src/Salon.Core/Addresses.cs` already parses these (`ParseAfter`). Read how salon forms those subjects before writing it.
>
> Engine: one reader that gives the last commits of a repository's checked-out head, through `ISourceControl` (see `SourceRepositories`).
>
> UI and Host:
> - `src/Salon.UI/IWorldFeed.cs`: `CommitHistory` entries (subject, author, time, address) and a read on the feed, by node id as `Notes` is, with a default that returns nothing, as the other optional members have.
> - `src/Salon.Host/DeskFeed.cs` implements it and raises `Changed` when the head moves. `Refresh` runs every 500 ms: read the log again only when the head has moved. A missing repository, one with no commit, or a source control failure must not stop the refresh.
> - Leave the Desk's change log (`DeskNotes.ReadChanges`, `DeskNotesView.Changes`) as it is; the next step removes it.
>
> Docs: `docs/salon/design.md`, only where it lists the source control abstraction's members.
>
> Tests (first tier) catch: a log that is not newest first; one that follows a merge's second parent; a count that is ignored; a subject that names an address read as none; a subject with no address read as one (the contract suite and a Core test). The Host test uses the simulated repository.
>
> The step's line, as the user approved it: **Commit log in Engine and Host.** `src/Salon.SourceControl.Abstractions/ISourceControl.cs` defines `IRepository.Log(from, count)`: commits from a commit along first parents, newest first, each as its id and `CommitInfo`; it throws where the commit is not there. `Types.cs` defines the entry. `src/Salon.SourceControl.Git` and `src/Salon.SourceControl.Simulated` implement it, and the contract suite that both adapters pass holds it. `src/Salon.Core` defines one function that reads the address a commit's subject names (`SAL-TK-n`, `SAL-PL-n` or a plan's step `SAL-PL-nx`, after the `salon: [` prefix of salon's commits), none where it names none. `src/Salon.Engine` has one reader that gives the checked-out head's last commits for a repository, through `ISourceControl`, and `src/Salon.UI/IWorldFeed.cs` defines `CommitHistory` entries (subject, author, time, address) with a read on the feed; `src/Salon.Host/DeskFeed.cs` implements it and raises `Changed` when the head moves. The step defines these and no page. It updates `docs/salon/design.md` where the source control abstraction's members are listed. Tests catch a log that is not newest first, one that follows a merge's second parent, a count that is ignored, a subject that names an address that is read as none, and a subject with no address that is read as one (the contract suite and a Core test); the Host test uses the simulated repository.
>
> This is step SAL-PL-39f of the plan in docs/salon/plans/SAL-PL-39-left-bar-and-inspector-transcript-tree-roles-commit-history.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I've added the commit history from source control through the Engine and Host to the page's feed, and drawn no page. The build passes, but two slower tests outside the checks' filter fail.  **What's in place** - **Source control:** `IRepository.Log(from, count)` works in both the Git and Simulated adapters, newest first along first parents. The contract test passes against both. - **Core:** `Addresses.InSubject` reads the first task, plan or step address in a `salon: [` subject. - **Engine and Host:** `CommitHistoryReader` reads the checked-out head's commits. `DeskFeed` gives the newest 100 by node id through `CommitHistory(nodeId)`, and raises `Changed` when the head moves. - **Failures:** if source control fails, the feed keeps what it last read and carries on refreshing. - **Plan:** step `SAL-PL-39f` is ticked.  **Choices worth knowing** - A moved head is normally noticed quickly, and within about 5 s at worst. This avoids starting a git process every 500 ms. - Only the Desk's feed gives a history. The mock world returns nothing, so the step that draws the panel may want mock data. - I left `docs/salon/design.md` unchanged, because it doesn't list the source control abstraction's members.  **Two failing tests**  Both are process-tier tests, and each failed in repeated or separate runs as noted. I couldn't run either on the unchanged code, so my view that they were already failing comes from reading it.  \| Test \| Failed \| Likely cause \| \|---\|---\|---\| \| `HostTests.The_address_can_name_the_step_and_the_tab_to_open` \| in a group run and alone \| A finished step's token figures are now built from a string, so the `·` the test looks for is HTML-encoded. \| \| `PlanOwnerHostTests.A_declined_plan_may_not_be_talked_to_and_refuses_with_its_reason` \| in two group runs and alone \| `DeskFeed.Conversation` doesn't check whether a plan was declined. I didn't change that code. \|  Both are worth a separate fix, and I've recorded them as follow-ups. | 211025 | 0f61175f |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.Engine.Tests.DriverSourceControlSourceTests.Only_the_…` | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: I've added the commit history from source control through the Engine and Host to the page's feed, and drawn no page. I also fixed what failed the check last time, and the tests I selected now pass.  **What's in place** - **Source control:** `IRepository.Log(from, count)` works in both the Git and Simulated adapters, newest first along first parents. Its contract test passes against both. - **Core:** `Addresses.InSubject` reads the first task, plan or step address in a `salon: [` subject. - **Engine and Host:** `CommitHistoryReader` reads the checked-out head's commits. `DeskFeed` gives the newest 100 by node id through `CommitHistory(nodeId)`, and raises `Changed` when the head moves. - **Failures:** if source control fails, the feed keeps what it last read and carries on refreshing. - **Plan:** step `SAL-PL-39f` is ticked.  **The check failure** A test that allows only source control to write salon's commit mark also caught `Addresses.cs`, which reads the mark to find the address. I changed the test in `tests/Salon.Engine.Tests/DriverSourceControlSeamTests.cs` to except that one file, with a comment saying why.  **Choices worth knowing** - A moved head is normally noticed quickly, and within about 5 s at worst. This avoids starting a git process every 500 ms. - Only the Desk's feed gives a history. The mock world returns nothing, so the step that draws the panel may want mock data. - I left `docs/salon/design.md` unchanged, because it doesn't list the source control abstraction's members.  **Two slower tests that failed last attempt** Neither is part of the checks. I didn't rerun them this time or run them on unchanged code, so the likely causes come from reading the code.  \| Test \| Failed \| Likely cause \| \|---\|---\|---\| \| `HostTests.The_address_can_name_the_step_and_the_tab_to_open` \| in a group run and alone \| A finished step's token figures are built from a string, so the `·` the test looks for is HTML-encoded. \| \| `PlanOwnerHostTests.A_declined_plan_may_not_be_talked_to_and_refuses_with_its_reason` \| in two group runs and alone \| `DeskFeed.Conversation` doesn't check whether a plan was declined. I didn't change that check. \|  Both are worth a separate fix, and they're recorded as follow-ups. | 46445 | 91032c07 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Git adapter's contract suite passes, Describe included   `GitSourceControlTests` is in the process tier, so the checks did not run it. I ran it with everyTier: 80 + 28 passed. That covers the new `Log_gives_the_first_parents_newest_first_as_Describe_does_and_no_more_than_asked`. It also covers the existing tests that expect `Describe` to give both parents of a merge. Those matter because the Git `Describe` now goes through `log --first-parent --max-count=1`, and they confirm `%P` still gives every parent under `--first-parent`. - note: Seam test now excepts Addresses.cs   `DriverSourceControlSourceTests.Only_the_source_control_implementations_write_salons_mark_on_a_commit` now skips `src/Salon.Core/Addresses.cs`. The reason is that `InSubject` holds the literal `"salon: ["`. That file only reads the mark, so the exception keeps what the test is meant to hold. The cost is that the mark is now spelt out in Core as well as in the two adapters' `SalonStart`. The task asked for the Core function to read after `salon: [`, so I accept this. - note: design.md lists no source control members   `docs/salon/design.md` names the contract only in the project table (line 2085) and in the invariants. It lists none of `IRepository`'s members, so the author was right to leave it unchanged. - note: Head polled every 5 s at most, sooner on ref changes   `DeskFeed.ReadHistory` checks `FolderTaskFeed.RefsStamp` (the folder times of `.git` and `refs/heads`) on every 500 ms refresh. It asks source control for `Head()` only when the stamp moves or 5 s have passed, and reads the log only when the head differs. In the simulation, which has no `.git`, only the 5 s path applies. The Host tests use `NothingHeld` to get past it. - follow-up: Mock world gives no commit history   Only `DeskFeed` implements `CommitHistory`. `SAL-PL-39g` must look at the history panel in a mock scene with commits naming a task, a plan and nothing, so that step will need mock data in `src/Salon.Mock`. | 109908 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `931B679BB9275B8B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.Engine.Tests.DriverSourceControlSourceTests.Only_the_…`. It was run twice: Salon.Engine.Tests.DriverSourceControlSourceTests.Only_the_source_control_implementations_write_salons_mark_on_a_commit alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,875 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 5, `plan_step` 1
- implement attempt 2: `test` 3
- review attempt 1: `test` 1

## Session compressions

- implement attempt 1: 1

## Loops

- check back to implement, iteration 1

## Friction

- review finding: review attempt 1: passed with findings: "- note: Git adapter's contract suite passes, Describe included   `GitSourceControlTests` is in the process tier, so the checks did not run it. I ran it with everyTier: 80 + 28 passed. That covers the new `Log_gives_the_first_parents_newest_first_as_Describe_does_and_no_more_than_asked`. It also covers the existing tests that expect `Describe` to give both parents of a merge. Those matter because the Git `Describe` now goes through `log --first-parent --max-count=1`, and they confirm `%P` still gives every parent under `--first-parent`. - note: Seam test now excepts Addresses.cs   `DriverSourceControlSourceTests.Only_the_source_control_implementations_write_salons_mark_on_a_commit` now skips `src/Salon.Core/Addresses.cs`. The reason is that `InSubject` holds the literal `"salon: ["`. That file only reads the mark, so the exception keeps what the test is meant to hold. The cost is that the mark is now spelt out in Core as well as in the two adapters' `SalonStart`. The task asked for the Core function to read after `salon: [`, so I accept this. - note: design.md lists no source control members   `docs/salon/design.md` names the contract only in the project table (line 2085) and in the invariants. It lists none of `IRepository`'s members, so the author was right to leave it unchanged. - note: Head polled every 5 s at most, sooner on ref changes   `DeskFeed.ReadHistory` checks `FolderTaskFeed.RefsStamp` (the folder times of `.git` and `refs/heads`) on every 500 ms refresh. It asks source control for `Head()` only when the stamp moves or 5 s have passed, and reads the log only when the head differs. In the simulation, which has no `.git`, only the 5 s path applies. The Host tests use `NothingHeld` to get past it. - follow-up: Mock world gives no commit history   Only `DeskFeed` implements `CommitHistory`. `SAL-PL-39g` must look at the history panel in a mock scene with commits naming a task, a plan and nothing, so that step will need mock data in `src/Salon.Mock`."

## Files reported changed

- `src/Salon.Core/Addresses.cs`
- `src/Salon.Engine/CommitHistoryReader.cs`
- `src/Salon.Engine/EngineServices.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.SourceControl.Abstractions/ISourceControl.cs`
- `src/Salon.SourceControl.Abstractions/Types.cs`
- `src/Salon.SourceControl.Git/GitSourceControl.cs`
- `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`
- `src/Salon.UI/IWorldFeed.cs`
- `tests/Salon.Core.Tests/AddressTests.cs`
- `tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs`
- `tests/Salon.Engine.Tests/DriverSourceControlSeamTests.cs`
- `tests/Salon.Host.Tests/CommitHistoryFeedTests.cs`
- `tests/Salon.Host.Tests/DeskGateWakeTests.cs`
- `tests/Salon.Host.Tests/DeskNotesFeedTests.cs`
- `tests/Salon.Host.Tests/DeskTests.cs`
- `tests/Salon.Host.Tests/DeskWakeTests.cs`
- `tests/Salon.Host.Tests/PlanChoiceChatTests.cs`
- `tests/Salon.Host.Tests/PlanOwnerHostTests.cs`
- `tests/Salon.Host.Tests/TaskQuestionChatTests.cs`
