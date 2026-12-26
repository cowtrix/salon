---
task: 20261226-1350-assembled
address: SAL-TK-924
workflow: assembled
stopped: gate
started: 2026-12-26T02:50:35Z
ended: 2026-12-26T04:45:59Z
branch: sal/tk-924
base: eadd4e01fad006457265ff5c6631fedd555b55a4
tokens: 1159991
by-model: claude-opus-5-6=344014, claude-sonnet-5-6=471963
budget: 0
---

# Task 20261226-1350-assembled

## Task

> A person working in a terminal can learn that a Desk's proposal waits, read it whole, and approve it, turn it down, start it now or drop its wait, as they already can decide a task's gate, a plan's gate and a plan change. Today this is on the page only.
>
> **Commands wanted**
>
> - `salon status` lists each proposal that waits on the person under "Waiting on you", with address and name: those that are open, and those that are held, with what holds them. That is the rule of `WaitRule.OpenItems` in `src/Salon.Core/WaitRule.cs`. An approved proposal that waits on other work and is not held does not wait on the person: list it under "Under way" with what it waits on.
> - `salon status SAL-PR-67` shows the whole proposal as the page previews it: name, address and state; description; workflow, or the assembled steps with their models, what each may write, and loops; rights, with the page's warning of unrestricted web access; budget; what it builds, rewrites and reshapes; what it waits on (`After`), also while it is still open; and the Desk's reason. `src/Salon.UI/World/Widgets/ProposalView.razor` is the page's preview. It does not show `Reshapes`; the terminal does.
> - `salon decide SAL-PR-67 approve`, with an optional `--description-file <file>` for a changed text. An empty file is refused, because `AnswerAsync` takes an empty text for "unchanged".
> - `salon decide SAL-PR-67 decline`, with an optional `--reason`.
> - `salon decide SAL-PR-67 start-now` and `salon decide SAL-PR-67 drop-wait`, for a proposal that waits.
> - An approval or a start prints a short account: the proposal's name, the task started, workflow, budget, and what it builds, rewrites or reshapes. An approval that must wait says what it waits on, and, where no server runs (`ServerLock.Running`), that it starts only once a server runs.
>
> **Where**
>
> - `src/Salon.Cli/MachineCommands.cs`, `AnswerAsync`: it already does all of this for the page, with the checks that matter. The command goes through it and copies none of it. `ServeAsync` in `src/Salon.Cli/Program.cs` shows how a `MachineCommands` is made; the command can make one with no server running. The node id is `WorldView.DeskNodeId(key)`.
> - `src/Salon.Cli/Program.cs`, `CommandAsync`: `Drives(args)` hands every `decide` to a detached process before the addresses are looked up. A proposal's address has to be caught before that, so that the terminal's own process holds the claim and prints the outcome. `--wait` is accepted and changes nothing. Below it, the address lookup finds tasks only. `UsageTemplate` lists the commands. `DeskAsync` ends with "approve or turn it down on the page", which is no longer the only place; it is to name the command. `tests/Salon.Host.Tests/DeskCommandTests.cs` compares that line.
> - `src/Salon.Cli/StatusCommand.cs`: `Overview` fills the sections, `One` shows one address.
>
> **Rules**
>
> - A refusal goes to the error output with the page's reason and `SetupFailed`, as `decide` gives for an address it cannot use; words that fit no form give the usage and `Invalid`.
> - `AnswerAsync` says only "That is not a proposal that waits on you." for a proposal that is decided, withdrawn or dropped. It is to say which, for the page and the command alike, with the task where there is one. There is no "replaced" state: a Desk withdraws a proposal and puts another. For an address that is unknown, or put by another checkout's Desk, the words stay exactly as they are, so that nothing of the other checkout's is given away; `ConversationState.ToldTo` withholds those, and both status forms must use it as `AnswerAsync` does.
> - A `PR` address may also be a fork the Desk put with `choose`, which `AnswerAsync` would route to `AnswerForkAsync`, or belong to a Specialist's conversation. Neither is part of this. For a fork, `status` and `decide` say that it is a question answered on the page, and record nothing. For an address not found, the message says that a Specialist's proposal is answered on the page.
> - The Desk's conversation is found for a listed repository only. In one that is not listed, `decide` says so and names `salon repos add`; `status` works as it does today.
> - It is the person's command. No agent gets a tool for it, and `decide` of a proposal is refused inside a task's step, by `StepMark`, as `src/Salon.Cli/EvalCommand.cs` does it.
> - Approval works with no server running, as it starts a process of its own.
>
> **Manual**
>
> `docs/salon/manual/commands.md`: the command list and the part on `salon status`. `docs/salon/manual/server.md`, "The Desk": that a proposal is answered on the page or by the command, and what is said of one already decided or withdrawn, which it quotes today. Say too that a task started from a terminal takes `SALON_SEARCH_KEY` from that terminal, where one started from the page takes the server's. Keep to these passages; other work changes other parts of `server.md`.
>
> **Tests**
>
> Copy `tests/Salon.Host.Tests/ProposalApprovalTests.cs` and `WaitingProposalAnswerTests.cs` for a proposal in a Desk's log, with `SimulatedDesk` (in `DeskCommandTests.cs`), which also runs command lines in the test; and `tests/Salon.Engine.Tests/StatusCommandTests.cs` for the status output. They are to catch:
>
> - an open or held proposal missing from "Waiting on you", or a merely waiting one listed there;
> - a preview that leaves out added rights, assembled steps with their models, `Reshapes` or `After`;
> - each answer from the command line not reaching the log as the page's does, or an approval that is handed to a detached process;
> - a refusal of a decided, withdrawn, dropped or claimed proposal that records anything, exits 0, or does not say which it is;
> - a fork's address that is answered, and another checkout's proposal that is shown or named;
> - `decide` of a proposal that runs with `SALON_STEP` set.
>
> It is done when these pass and the manual says what the commands do.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A Desk's proposal can now be seen and answered from a terminal. The build passes, and the test classes I ran pass (163 tests). I didn't run the whole fast tier, which the `check` step does.  **What works now** - `salon status` lists open and held proposals under "Waiting on you". One that only waits on other work is under "Under way". - `salon status SAL-PR-67` shows the whole proposal, including `Reshapes` and `After`. - `salon decide SAL-PR-67 approve\|decline\|start-now\|drop-wait` answers it through the same path as the page, with no server needed. It is refused inside a task's step. - The manual (`commands.md` and `server.md`) and the CLI help describe the commands.  **Changes you might not expect** - **New refusal messages on the page too:** an answer to a withdrawn, decided or dropped proposal now says which. I updated the older tests that expected the old sentence. - **A race fix:** if the page and a terminal answered at once, an approval could claim a proposal the other had just approved to wait. An approval now only claims a proposal that is still open. - **Shared formatting:** the page and terminal now use the same two helpers for step names and rights, moved into `Format.cs`.  **Not verified or left** - **A successful start from the terminal:** no test starts a real task process. `approve` and `start-now` are only tested up to a failed start, so nobody has seen the account printed after a success. - **A rare race on `start-now`:** if the proposal is dropped or withdrawn at that exact moment, the refusal still doesn't say which. Nothing is started or recorded. - **The page's preview:** it still doesn't show `Reshapes`. | 312447 | 780ab543 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: No test sees a terminal answer that starts a task   The task's tests are to catch "each answer from the command line not reaching the log as the page's does", and an approval or a start is to print the name, task, workflow, budget and what it builds, rewrites or reshapes. In tests/Salon.Host.Tests/ProposalCommandTests.cs, `approve` of a proposal that need not wait and `start-now` are run only to a failed start (A_start_that_fails_is_refused_and_leaves_the_proposal_to_be_answered). So nothing runs `ProposalText.Account`, the `outcome.TaskId is { } task` branch of `DecideProposalAsync` in src/Salon.Cli/Program.cs, or the record of a started task from this command. Deleting the account, or printing the wrong task, would fail no test.      The means exist. HandOffTests.Salon runs a command line inside the test with `services.AddSingleton(new OtherSalon(standIn.FileName, standIn.Leading))`, and DeskWorld has `StandIn.Says("driving asked\n")`. WaitingProposalFollowTests.A_held_proposal_started_now_makes_its_task_and_records_that_it_started_anyway does the same for the page's path. Add one test marked `[Trait("Tier", "process")]`, with a line saying why (the start hands over to the stand-in program), with a row for `approve` and one for `start-now`. Each should assert: exit Ok; one launch, whose arguments are the `task` start and not a detached `decide`; ProposalDecided with the task id, or WaitingProposalStarted with Anyway; and the account in the output, for a proposal that has a budget, Builds and Reshapes. Run it with everyTier, since no check of the task runs that tier. - to fix: start-now's lost race does not say what became of it   src/Salon.Cli/MachineCommands.cs, StartHeldAsync, line 98: where `ProposalAnswers.Claim` fails it returns "That is not a proposal that waits and is free to start." The approve, decline and drop-wait paths now go through `Refused`, which reads the log afresh and names the state, but the start-now path does not. The task asks that AnswerAsync say which for a proposal that is decided or dropped. The command makes this race more likely than before: the server's follower may start the waiting proposal while a terminal says start-now, or the page may drop it, and the in-process gate does not cover two processes. The person is then not told that the task has started, or which it is. Have the StartNow case give the same reason as the others. StartWaitingProposalAsync, the follower's caller, may keep its words. - to fix: server.md says the page needs no server to approve   docs/salon/manual/server.md, "The Desk": "Both answer by the same path, with the same checks, and neither needs a server to approve." The page is served by the server, so this is false of it. Only `salon decide` works with no server running. Say that of the command alone, and that an approval which must wait starts only once a server runs. - follow-up: An approval that waits prints no name or budget   For an approval that must wait, DecideProposalAsync prints only "Proposal X waits on Y." and, with no server, "No server runs: it starts only once a server runs." The task can be read as wanting the account (name, workflow, budget, what it builds) there too, less the task. `ProposalText.Account` could take a null task and be printed in both cases. - follow-up: Two small slips of layout   UsageTemplate in src/Salon.Cli/Program.cs, about line 115: the line that begins "person's: it runs in this shell" is indented one space more than its neighbours, and the raw string prints that space. ProposalCommandTests.cs has two blank lines after the loop in Another_checkouts_proposal_is_neither_shown_nor_answered. | 247916 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: A Desk's proposal can now be seen and answered from a terminal. The build passes, and the test classes I ran pass, including the new process-tier test. I didn't run the whole fast tier, which the `check` step does.  **What works** - `salon status` lists open and held proposals under "Waiting on you". One that only waits on other work is under "Under way". - `salon status SAL-PR-67` shows the whole proposal, including `Reshapes` and `After`. - `salon decide SAL-PR-67 approve\|decline\|start-now\|drop-wait` answers it through the same path as the page, with no server running. It is refused inside a task's step. - An approval or a start prints the name, task, workflow, budget and what it builds, rewrites or reshapes. An approval that must wait prints the same without a task, then what it waits on. - The manual (`commands.md` and `server.md`) and the command-line help describe the commands.  **Fixed since the review** - A new test runs `approve` and `start-now` through to a started task, using the stand-in program. It is marked `process`, so no check of this task runs it; I ran it and both cases pass. - If `start-now` loses a race to another process, the refusal now says what became of the proposal. - `server.md` now says only `salon decide` works without a server. - The two layout slips are fixed.  **Changes you might not expect** - **Refusals on the page too:** an answer to a withdrawn, decided or dropped proposal now says which. - **Approval race:** an approval can no longer claim a proposal that another process had just approved to wait. - **Shared formatting:** the page and terminal use the same two helpers in `Format.cs` for step names and rights.  **Not verified or left** - No test reaches the moment where `start-now` loses the race, so that fix is checked only by reading the code. - The page's preview still doesn't show `Reshapes`; the task didn't ask for that. | 102495 | c23974db |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | failed: - to fix: decide in a linked worktree says a listed repo is unlisted   src/Salon.Cli/Program.cs, line 685, DecideProposalAsync: `var root = ArchiveHere().Root;` is the top folder of the checkout the shell is in (TaskArchive.Root gives IRepository.RootFolder). It is then compared with the machine's list, which holds main checkouts only (RepositoryList.MainCheckout). `salon status` compares `MainRootFolder` (src/Salon.Cli/StatusCommand.cs, line 103).      So in a linked worktree of a listed repository, `salon status` lists SAL-PR-67 under "Waiting on you". In the same shell, `salon decide SAL-PR-67 approve` is refused with "This repository is not on the machine's list ... salon repos add lists it." That is false, as the repository is listed. The remedy it names fails too: `salon repos add` there throws "'...' is a worktree of the repository at .... Add that one." The task wants those words only for a repository that is not listed, and the person cannot answer what status has just told them waits.      Take the root as status does: `PlanLandings.Open(_working, _sourceControl).MainRootFolder`. That root is also the right one for `machine.Reference(root, task)`. AnswerAsync finds the repository by its key, so nothing else has to change.      Add one first-tier test in tests/Salon.Host.Tests/ProposalCommandTests.cs: from `_world.Repo.AddCopy()`'s folder, `decide TST-PR-1 decline` exits Ok and reaches the Desk's log. StatusCommandTests.A_task_asked_for_from_a_linked_working_copy_gives_the_events_of_the_main_checkout shows how the copy is made. The earlier review did not raise this. I found it by reading the code and did not run it. - unverified: No test reaches start-now losing its claim   StartHeldAsync now gives its refusal through `Refused`, which reads the log afresh, so a start-now that loses the claim to another process names what became of the proposal. I checked this by reading only. The race lies between the read in AnswerAsync and the claim, and no test reaches it. - follow-up: Rewrap the two manual passages edited in this attempt   docs/salon/manual/commands.md, the paragraph on `salon decide <proposal>`, has the short line "once one does. A Desk's question" in the middle. docs/salon/manual/server.md, "The Desk", has "a server runs. An answer to a proposal that is withdrawn,". Both read correctly when rendered; only the source lines are uneven. | 243008 |  |
| implement | 3 | claude-sonnet-5-6 (high) | passed: A Desk's proposal can now be seen and answered from a terminal. The build passes, and so does the selection of proposal, desk, status and text-rule tests I ran, including the `process` ones in `ProposalCommandTests`. I didn't run the whole fast tier; the `check` step does that.  **What works** - `salon status` lists open and held proposals under "Waiting on you". One that only waits on other work is under "Under way". - `salon status SAL-PR-67` shows the whole proposal, including `Reshapes` and `After`. - `salon decide SAL-PR-67 approve\|decline\|start-now\|drop-wait` answers it through the same path as the page, with no server running. It is refused inside a task's step. - An approval or a start prints the name, task, workflow, budget, and what it builds, rewrites or reshapes. An approval that must wait prints the same without a task, then what it waits on. - The manual (`commands.md` and `server.md`) and the command-line help describe the commands.  **Fixed since the last review** - `salon decide` no longer says a listed repository is unlisted when run from a linked worktree. A new test covers it, and it fails with the old line. - The two uneven paragraphs in the manual are rewrapped.  **Changes you might not expect** - **Refusals on the page too:** an answer to a withdrawn, decided or dropped proposal now says which. - **Approval race:** an approval can no longer claim a proposal that another process had just approved to wait. - **Shared formatting:** the page and terminal use the same two helpers in `Format.cs` for step names and rights.  **Not verified or left** - No test reaches the case where `start-now` loses the claim to another process, so its refusal there is checked only by reading the code. - The page's preview still doesn't show `Reshapes`; the task didn't ask for that. - `salon plan owner` has the same linked-worktree fault. This task didn't add that command, so I left it; I found it by reading the code. | 57021 | ece2e9bc |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 3 | claude-opus-5-6 (high) | passed: - unverified: No test reaches start-now losing its claim   In src/Salon.Cli/MachineCommands.cs, StartHeldAsync gives its refusal through `Refused`, which reads the log afresh, so a `start-now` that loses the claim to another process names what became of the proposal. I checked this by reading only. The race lies between the read in AnswerAsync and the claim, and no test reaches it. - follow-up: plan owner calls a listed repo unlisted in a linked worktree   src/Salon.Cli/Program.cs, OwnerAsync, line 1392: `var root = ArchiveHere().Root;` is compared with the machine's list, which holds main checkouts only. In a linked worktree of a listed repository, `salon plan owner <plan>` is therefore refused as not listed. It is the fault this task mended in DecideProposalAsync, and the same line mends it: `PlanLandings.Open(_working, _sourceControl).MainRootFolder`. The fault was there before this task. I found it by reading and did not run it. | 197104 |  |

## Texts that judged

- review attempt 3: role `32AC211DC710CBE4`, templates `BFAD72F19A2892B0`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,259 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,259 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 11,260 tests passed

## Tool calls

- implement attempt 1: `read_file` 46, `search_files` 35, `build` 4, `test` 3, `report` 1, 4 refused
- review attempt 1: `read_file` 19, `search_files` 13, `test` 2, 4 refused
- implement attempt 2: `search_files` 14, `read_file` 11, `build` 1, `test` 3, 2 refused
- review attempt 2: `read_file` 15, `build` 1, `test` 2, `search_files` 18, 2 refused
- implement attempt 3: `search_files` 9, `list_files` 1, `read_file` 6, `build` 2, `test` 4, 2 refused
- review attempt 3: `read_file` 14, `test` 1, `search_files` 11, 1 refused

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1
- review back to implement, iteration 2

## Friction

- refused: implement attempt 1: `read_file` refused once: "Give a path listed by list_files."
- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `edit_file` refused 2 times: "Give text that occurs exactly once in this file."
- waited: 1 h 12 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused once: "This file has 1 part(s). Give part from 1."
- refused: review attempt 1: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 2: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 2: `send_report` refused once: "The title of finding 2 is 61 characters long, and the most is 60. Put the rest in its detail."
- refused: implement attempt 3: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 3: `edit_file` refused once: "Give text that occurs exactly once in this file."
- refused: review attempt 3: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 3: passed with findings: "- unverified: No test reaches start-now losing its claim   In src/Salon.Cli/MachineCommands.cs, StartHeldAsync gives its refusal through `Refused`, which reads the log afresh, so a `start-now` that loses the claim to another process names what became of the proposal. I checked this by reading only. The race lies between the read in AnswerAsync and the claim, and no test reaches it. - follow-up: plan owner calls a listed repo unlisted in a linked worktree   src/Salon.Cli/Program.cs, OwnerAsync, line 1392: `var root = ArchiveHere().Root;` is compared with the machine's list, which holds main checkouts only. In a linked worktree of a listed repository, `salon plan owner <plan>` is therefore refused as not listed. It is the fault this task mended in DecideProposalAsync, and the same line mends it: `PlanLandings.Open(_working, _sourceControl).MainRootFolder`. The fault was there before this task. I found it by reading and did not run it."

Said by agents, in their own words:

- implement attempt 1:
  > The first build waited over 10 minutes in the machine's queue (two 5-minute calls that never started, then a third). That was about a third of the step's 30 minutes and pushed build and tests past the limit. A queue wait that did not count against the step's time would have spared it.

## Files reported changed

- `docs/salon/manual/commands.md`
- `docs/salon/manual/server.md`
- `src/Salon.Cli/MachineCommands.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Cli/ProposalText.cs`
- `src/Salon.Cli/StatusCommand.cs`
- `src/Salon.Engine/ForkAnswers.cs`
- `src/Salon.UI/Format.cs`
- `src/Salon.UI/World/Widgets/ProposalView.razor`
- `tests/Salon.Host.Tests/DeskCommandTests.cs`
- `tests/Salon.Host.Tests/DeskTests.cs`
- `tests/Salon.Host.Tests/DeskTurnTests.cs`
- `tests/Salon.Host.Tests/ProposalAnswerRaceTests.cs`
- `tests/Salon.Host.Tests/ProposalCommandTests.cs`
