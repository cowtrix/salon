---
task: 20261226-0052-assembled
address: SAL-TK-905
workflow: assembled
stopped: gate
started: 2026-12-25T13:52:15Z
ended: 2026-12-25T14:47:20Z
branch: sal/tk-905
base: c9f3591d40cbac3d1edccb80c185ad273fffea1f
tokens: 1061243
by-model: claude-opus-5-6=294396, claude-sonnet-5-6=472451
budget: 0
---

# Task 20261226-0052-assembled

## Task

> When the Desk calls `propose_task`, salon is to check by code, before the proposal reaches the user, that the task can write what it must change and that its description does not rest on uncommitted files. A refusal happens inside the Desk's own turn, so the Desk can correct the call. This is a code check only: no second agent, no new command, no change to the page.
>
> Why: of 160 Desk proposals that became tasks, 7 stopped because the work could not be done as asked. Two named a file their workflow could not write. Four rested on work that was not committed or not merged.
>
> ## What is wanted
>
> 1. `propose_task` takes a new argument `writes`: the paths the task must change, each an exact path or a pattern such as `content/characters/**`. A task like "reorganize this folder and add ten more files" must be easy to state without guessing at files.
> 2. Salon refuses a proposal where the workflow can write nothing of an entry in `writes`. Where it can write only a part, the proposal goes through and the tool's answer says what is out of reach.
> 3. Salon refuses a proposal whose description names a path that source control lists as uncommitted.
> 4. The list is kept with the proposal, so that it can later be compared with what the task changed.
> 5. A refusal by this check is recorded, so that refusals can be counted later.
>
> ## Where to start
>
> - `src/Salon.Engine/DeskRoom.cs`: `DeskTools.Propose` validates a proposal, then mints its address (the comment "Last, once nothing else can refuse the call"). The new check goes before the mint, so that a refusal spends no number. `Carry` holds the `Desk.ProposeTask` cases by number of arguments. `State` shows how source control is opened, how `UncommittedPaths()` is read, and which exception is caught. `Known` gives where each workflow's authors may write, and `ReadNamed` reads one workflow. `Listeners` calls `Propose` itself for `promote`.
> - `src/Salon.Core/WriteDecision.cs`: `OutsideScope` is the driver's own decision when a step writes, and the model for this check: a path must match the scope and not be protected.
> - `src/Salon.Core/DelegatedAuthority.cs`: the internal class `GlobIntersection` at its end answers exactly whether some path is matched by a pattern of every set and by none left out. `CanWriteSomething` shows its use. This is the tool for the patterns.
> - `src/Salon.Core/Globs.cs`: how patterns are read. `Overlaps` and `Within` are both conservative: `Overlaps` compares only the fixed beginnings of two patterns, so it says that `**/*.sln` meets anything, and `Within` sees only the same pattern or a whole folder, against one pattern at a time. Do not decide a refusal by them.
> - `src/Salon.Core/SalonConfig.cs`: `Policy.ProtectedPaths`, `Policy.BuiltInProtectedPaths`, `Policy.IsProtected`.
> - `src/Salon.Core/SpecialistDrafting.cs`: `Guarding` opens the Specialists' definitions to the `specialist` workflow alone. The check must use it, or that workflow could never be proposed.
> - `src/Salon.Core/Assembly.cs`: how an assembled workflow gets its scopes from territories.
> - `src/Salon.Core/Desk.cs`: `TaskProposed`; its nullable `After` is the pattern for the new member. `src/Salon.Core/Events.cs` lists the event types.
> - `src/Salon.SourceControl.Abstractions/ISourceControl.cs`: `UncommittedPaths` lists single files, also inside a new folder; `ListFilesUnder(commit, folder)` lists the committed files below a folder.
> - `src/Salon.Tools.Mcp/McpToolServer.cs`: `ProposeTask` builds the arguments by place. `Post` shows how a list argument is read with `ListArguments.ReadAll` and passed on joined by "\n".
>
> Put the decision itself in a new file of `Salon.Core`, pure and with no I/O, next to `WriteDecision`. `DeskRoom` does the reading and gives it the scopes, the protected paths and the uncommitted paths.
>
> ## Settled: the argument
>
> - `writes` is a list of strings, from the repository's root. In the engine's arguments it stands sixth, straight after `why`, and the optional ones move one place along. In the MCP tool it is required, so its schema says so.
> - **Leaving it out is refused**, also when it is empty, in words that say how to give it. The one exception is a workflow that was read and has no author step that writes: there an empty list is right.
> - An entry is an exact path, or a pattern in the form that salon's territories and write scopes use: `*`, `?` and `**`, as `Globs.Matches` reads them. `[` is an ordinary character there, as in `app/[id]/page.tsx`. Neither a path nor what a pattern matches needs to exist yet.
> - An entry that ends in `/` is read as that folder and everything under it, so `docs/x/` is `docs/x/**`. Backslashes are read as `/`. Absolute paths and `..` are refused, saying the form that is wanted. Check for them before `Globs.Normalize`, which drops a leading `/`.
> - **A pattern that names nothing is refused**: one with no letter or digit in it, such as `**`, `**/*` or `*`. The refusal says to name the top folders or the kind of file, such as `src/**`, `tests/**` or `**/*.cs`. Those pass this rule, so that honest wide work stays easy to propose. There is no other limit on how wide a pattern may be.
> - The argument's description tells the Desk to give a file by its path where the file is known, and the narrowest folder or pattern where it is not, and never to guess at file names.
> - A plan task lists `docs/salon/plans/**` where its document has no name yet, and the document itself where it rewrites a plan. A plan's document that is only ticked because of `builds` is left out, as `plan_step` writes it. Say both in the argument's description.
> - The `promote` call in `Listeners` passes its one definition file itself.
>
> ## Settled: how an entry is judged
>
> One rule serves exact paths and patterns, as an exact path is a pattern that matches one path. Take the write scopes of all the author steps together, so that different entries, or parts of one entry, may be reached by different authors. A path is writable where some author's scope matches it and it is not protected.
>
> - **Nothing of the entry is writable**: refused.
> - **All of it is writable**: passes with nothing said, also where it matches no file yet.
> - **Part of it is writable**: passes, and the tool's answer names the entry, what the workflow's authors can write, and the protected patterns that the entry meets. It also names the committed files that the entry matches and the workflow cannot write: at most 10, and how many more. The Desk can then judge whether the task needs them. Where the committed files cannot be read, leave them out of the answer.
>
> `GlobIntersection.Any` answers the first question as it stands. For the second, ask whether some path of the entry is outside all the scopes, and whether some path of it is protected. Mind the case of letters: the set left out is matched ignoring case today, which is right for protected paths and wrong for write scopes, where case counts. Let the caller say which it is, and leave what `DelegatedAuthority` gets unchanged. Past its limit of states the class answers yes, which here never refuses wrongly. That is accepted.
>
> ## Settled: the refusals
>
> - One refusal names everything this check found, so that one correction is enough.
> - For each entry refused: the entry, whether it is outside or protected, what the workflow's authors can write, and which of the repository's workflows and territories reach it, wholly or in part, or that none does. Where the entry is a bare folder name such as `docs/salon/plans` and the same with `/**` would be writable, say to write it that way.
> - For uncommitted paths: take each path of `UncommittedPaths()` and look for that exact text in the description. Never extract paths from prose, and do not match patterns in the description. Read backslashes in the description as `/`, and keep case. A match needs a boundary on both sides. It is not a match when the character before is a letter, a digit, `_`, `-`, `.` or `/`; nor when the character after is a letter, a digit, `_`, `-` or `/`, or is a `.` with a letter or digit after it. So `docs/a.md:12`, a quoted path and a full stop at the end of a sentence match, while `x/docs/a.md` and `docs/a.md.bak` do not.
> - That refusal says which paths are to be committed first, or to leave them out of the description where the task does not need them.
> - An uncommitted file that an entry of `writes` matches, and that the description does not name, is no cause to refuse. The tool's answer mentions it, as the task will not see it: at most 10 such files, and how many more.
>
> ## Settled: what cannot be read
>
> The check never refuses because it could not read something. The proposal goes through, and the tool's answer says what was not checked:
>
> - No configuration: a named workflow's scopes are still read and checked, with `Policy.BuiltInProtectedPaths`; the answer says that the protected paths of the configuration were not checked.
> - The workflow cannot be read: the list is kept, and the answer says that it was not checked.
> - Source control cannot be read: the answer says that the description and the list were not compared with the uncommitted paths.
>
> What `Propose` refuses already stays as it is, such as assembled steps without a configuration, or an address that cannot be minted.
>
> ## Settled: the records
>
> - `TaskProposed` gets a nullable list, `Writes`, left out of the JSON when null. It holds the entries as read, patterns as patterns, not the files they match. Proposals already on record have none and must still read, show and be approved. Nothing is checked again at approval.
> - A Specialist's own `propose_plan` in `src/Salon.Engine/SpecialistRoom.cs` is out of scope: its list stays null.
> - Add one small event to the Desk's log, such as `ProposalRefused`, with the turn, the proposal's name, and the entries refused as outside, as protected and the paths refused as uncommitted. Record it only when one of those is the cause, not for a list left out or badly formed, or a pattern that names nothing. It changes nothing the user sees and gives no one a turn.
>
> ## Texts
>
> - `src/Salon.Core/Texts/desk.md`: the paragraph that starts "Before you propose a task, work out every file" is to say that the Desk gives what the task must change in `writes`, by path where the file is known and by a pattern where it cannot be, and that salon refuses what the workflow cannot write. Where the text speaks of uncommitted paths, say that salon refuses a description that names one. Leave other sentences alone: later steps of SAL-PL-86 change those on repeating the places to write, on `choose` and on listener events.
> - `docs/salon/manual/server.md`, section "The Desk": a bullet on `writes`, like the one on `rights`, covering paths and patterns, what is refused, what is only mentioned, and what happens when something cannot be read.
> - The argument descriptions in `McpToolServer.cs`.
>
> ## Tests
>
> - `tests/Salon.Engine.Tests/DeskRoomTests.cs`: `DeskFixture.Propose` returns the leading arguments and most calls spread it, so give it a default sixth one, a path that its workflows can write; the later places then stay right. Copy `Refusals()` with `A_proposal_that_is_not_in_order_is_refused_and_nothing_is_appended_but_the_call`; a refusal by this check appends the call and the new event, and leaves the catalogue unchanged. `DeskAssembledProposalTests` in the same file has a configuration with territories.
> - `tests/Salon.Core.Tests/ScopeConfigTests.cs`: `Within_is_seen_only_for_the_same_pattern_or_under_a_whole_folder` is the shape for a table of entries, scopes and verdicts against the pure decision.
> - `tests/Salon.Engine.Tests/DeskRepositoryStateToolTests.cs` has a source control that can be made to fail.
> - `tests/Salon.Tools.Mcp.Tests/ServerTests.cs` pins the tool's parameters, its required ones and the arguments by place.
> - `tests/Salon.Engine.Tests/SpecialistListenersTests.cs` covers `promote`.
> - Other calls that give the arguments by hand and need the new place: `PlanRewritingTests` and `SpecialistDraftingTests` in the engine's tests; `DeskCommandTests`, `DeskTests`, `ProposalApprovalRightsTests` and `ReshapedPlanTests` in `tests/Salon.Host.Tests`. Search for `Desk.ProposeTask` for any others.
>
> ## How to tell it is done
>
> Tests show each of these:
>
> - a path outside every author's scope is refused, naming the path, what the workflow can write and who reaches it; a path that nothing reaches says so
> - a protected path is refused, and so is a pattern that lies wholly in protected paths, also where only the case of letters differs
> - a pattern wholly within the scopes goes through with nothing said, also where it matches no file yet, and also where it takes two scopes together to hold it
> - a pattern that the workflow can write no part of is refused, also one that starts with a wildcard
> - a pattern partly within the scopes goes through, and the answer names the committed files out of reach; the same for one that is within a scope but meets a protected path
> - `src/**` and `**/*.cs` go through where the workflow writes `src/**`; `**`, `**/*` and `*` are refused
> - a list left out is refused, and an old `TaskProposed` without a list still reads
> - a new file and a plan task's `docs/salon/plans/**` go through
> - the `specialist` workflow and `promote` still go through
> - an assembled workflow with two authors, each reaching one of the entries, goes through
> - the boundary cases of the description, matching and not matching, and that a committed path is not refused
> - an uncommitted file under a pattern is mentioned and not refused
> - several faults come in one refusal
> - no configuration, an unreadable workflow and unreadable source control each let the proposal through and say what was not checked
> - a refusal spends no address and records its event; an accepted proposal keeps its list

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `propose_task` now takes a required `writes` list, and salon checks it before a proposal reaches you. The build passes, and the test classes I ran pass, some with every tier.  **What it does** - **Refusals:** salon refuses an entry that the workflow can write no part of. It also refuses a description that names an uncommitted file. One refusal lists everything found, and spends no proposal number. - **Partial access:** an entry that can only partly be written goes through, and the answer names the committed files out of reach. - **What it can't read:** if it can't read the configuration, the workflow or the uncommitted paths, it lets the proposal through and says what it didn't check. - **Records:** the list is kept on the proposal. Refusals for outside, protected or uncommitted paths are logged as `ProposalRefused`.  The check itself is in the new `src/Salon.Core/ProposalWrites.cs`. I updated the argument description, `desk.md`, the manual and the existing tests, and added new tests.  **Choices you might want to change** - In the MCP schema `writes` is marked required, but it has an empty default. That way a call without it gets salon's explanation of how to give it, not a generic error from the MCP library. - One existing withdrawal test compared two reads of the proposals as records. With a list on each proposal that no longer works, so it now compares their JSON.  **Limit** If the repository can't be opened at all, the proposal is still refused when salon mints its address, as it was before. So "unreadable source control lets it through" only holds when the uncommitted list is what fails, and that is the case I tested.  **Not verified** - No real Desk model has used the new argument, so I don't know how well it fills it in. - I didn't run the whole first test tier; the `check` step does that. | 401012 | 8ceb77d1 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: Two process-tier desk tests now fail   Both are in `DeskMachineCommandsTests` (`tests/Salon.Host.Tests/DeskTests.cs`). They fail when run with every tier, and both fail because of this change. The `check` step leaves the process tier out, so it did not show them.      1. `A_specialist_proposal_starts_nothing_until_the_person_approves_it`: `WithOpenProposal(SpecialistDrafting.Workflow)` finds no proposal (DeskTests.cs:523). `SimulatedDesk.Proposes` in `tests/Salon.Host.Tests/DeskCommandTests.cs` (the `Select` near line 168) gives `src/**` for every workflow but `plan`. The `specialist` workflow writes only `docs/salon/specialists/*.json`, so the new check rightly refuses it. Give that workflow a definition file, such as `docs/salon/specialists/writer.json`, as `SpecialistDraftingTests` does. This is the test that takes a `specialist` proposal through to approval, which the task says must still work.      2. `An_approved_plan_reaches_both_adapters_with_the_models_the_Desk_chose`: throws `InvalidOperationException: The configuration was made without the registered providers: give Registered` from `Policy.ProtectedPaths(config)` in `DeskRoom.CheckWrites` (DeskRoom.cs:1235). The test parses its configuration with `SalonJson.ParseConfig` and no registered providers. Give it `Registered`, as this change already did for the similar test in `DeskRoomTests.cs`. Salon's own loading sets `Registered`, so the fault is in the test's set-up.      Run `DeskMachineCommandsTests` with `everyTier` true after the mend. - follow-up: `src//a.cs` is refused as protected   Found by reading, not by a run. In `ProposalWrites.Check`, an entry that can match no path, such as `src//a.cs`, gets `Reach.Nothing`. `GlobIntersection` never builds a path with an empty segment, so `beyond` is false and the entry is reported and recorded in `ProposalRefused` as protected. The refusal is right, but the reason is wrong and could mislead the Desk. Joining repeated slashes in `Read`, or refusing them there as badly formed, would mend it. - unverified: A real Desk's use of `writes`   No live model has called `propose_task` with the new argument. How well the argument's description and `desk.md` lead it to a good list is not known. | 320344 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: Both fixes are in and their tests pass, so I'm writing up the final account.  `propose_task` now takes a required `writes` list, and salon checks it before a proposal reaches you. The build passes, and the desk, proposal and MCP server test classes I ran pass with every tier included.  **What it does** - **Refusals:** salon refuses an entry that the workflow can write no part of. It also refuses a description that names an uncommitted file. One refusal lists everything found, and spends no proposal number. - **Partial access:** an entry that can only partly be written goes through, and the answer names the committed files out of reach. - **What it can't read:** if it can't read the configuration, the workflow or the uncommitted paths, it lets the proposal through and says what it didn't check. - **Records:** the list is kept on the proposal. Refusals for outside, protected or uncommitted paths are logged as `ProposalRefused`.  The check itself is in the new `src/Salon.Core/ProposalWrites.cs`. I updated the argument description, `desk.md`, the manual and the existing tests, and added new tests.  **Fixed since the review** - **Two failing tests:** both were set-up faults. The shared test Desk now gives the `specialist` workflow a definition file it can write. The two-adapter test now gives its configuration the registered providers. Both pass, and taking a `specialist` proposal through to approval still works. - **Repeated slashes:** an entry such as `src//a.cs` was refused as "protected". It is now read as `src/a.cs`, with a test row for it.  **Choices you might want to change** - The MCP schema marks `writes` as required but gives it an empty default. A call without it then gets salon's explanation of how to give it, not a generic error from the MCP library. - One existing withdrawal test compared two reads of the proposals as records. With a list on each proposal that no longer works, so it now compares their JSON.  **Limit** If the repository can't be opened at all, the proposal is still refused when salon mints its address, as before. So "unreadable source control lets it through" only holds when reading the uncommitted list is what fails, and that is the case I tested.  **Not verified** - No real Desk model has used the new argument, so I don't know how well it fills it in. - I ran test classes by name, not the whole first tier; the `check` step does that. | 71439 | 66a84bee |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: A real Desk's use of `writes`   No live model has called `propose_task` with the new argument. How well its description and `desk.md` lead the Desk to a good list, and how often a first call is refused, is not known. The `ProposalRefused` events will show the refusals for outside, protected and uncommitted paths; a list left out or badly formed is not counted, as the task asked. | 268448 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `758FC2A2AAB7693E`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,086 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,087 tests passed

## Tool calls

- implement attempt 1: `read_file` 69, `search_files` 81, `build` 4, `test` 4, 10 refused
- review attempt 1: `read_file` 19, `search_files` 19, `test` 3, `report` 2, 4 refused
- implement attempt 2: `search_files` 11, `read_file` 4, `build` 1, `test` 2
- review attempt 2: `read_file` 13, `test` 2, `search_files` 21, 2 refused

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `name_task` refused once: "The name is 42 characters long, and the most is 40. Use a few plain words, not a sentence."
- refused: implement attempt 1: `read_file` refused 4 times: "Give a path listed by list_files."
- refused: implement attempt 1: `search_files` refused 4 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- refused: review attempt 1: `read_file` refused 3 times: "This file has 5 part(s). Give part from 1."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 9 min in all to start or for the machine's resources
- refused: review attempt 2: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- unverified: A real Desk's use of `writes`   No live model has called `propose_task` with the new argument. How well its description and `desk.md` lead the Desk to a good list, and how often a first call is refused, is not known. The `ProposalRefused` events will show the refusals for outside, protected and uncommitted paths; a list left out or badly formed is not counted, as the task asked."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Core/DelegatedAuthority.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/ProposalWrites.cs`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/SpecialistListeners.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Core.Tests/ProposalWritesTests.cs`
- `tests/Salon.Engine.Tests/BoardPostsTests.cs`
- `tests/Salon.Engine.Tests/DeskProposalWritesTests.cs`
- `tests/Salon.Engine.Tests/DeskRoomTests.cs`
- `tests/Salon.Engine.Tests/PlanRewritingTests.cs`
- `tests/Salon.Engine.Tests/SpecialistDraftingTests.cs`
- `tests/Salon.Engine.Tests/SpecialistListenersTests.cs`
- `tests/Salon.Host.Tests/DeskCommandTests.cs`
- `tests/Salon.Host.Tests/DeskTests.cs`
- `tests/Salon.Host.Tests/ProposalApprovalRightsTests.cs`
- `tests/Salon.Host.Tests/ReshapedPlanTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
