---
task: 20261225-1436-reviewed
address: SAL-TK-875
workflow: reviewed
steps: SAL-PL-79d
stopped: reviewed
started: 2026-12-25T03:36:19Z
ended: 2026-12-25T04:27:14Z
branch: sal/tk-875
base: 1da8f46b3886b4b6af7083cac516156c43d5404d
tokens: 1117634
by-model: claude-opus-5-6=312293, claude-sonnet-5-6=493048
budget: 0
---

# Task 20261225-1436-reviewed

## Task

> The step's line gives the rule and the two lists. This says where the code stands and settles what the line leaves open. No build or test was run for this brief.
>
> ## Where to start
>
> - `src/Salon.UI/OptionalParts.cs`: scoped, and the only way the page's components get the six interfaces (some pass them on as parameters). One place to hand a paired page refusing wrappers, and to tell components that the page is a paired device's.
> - `src/Salon.Host/HostApp.cs`: `AddServer` registers `ITaskCommands`, `IPlanMoves`, `IPauseCommands`, `ISpecialistCommands` and `ISpendingCommands` as singletons. `IFolders` comes with the program's registrations. `Build(port, …)` marks a connection to the reach port with the private `FromReach` feature and registers the scoped services.
> - `src/Salon.Host/ReachSignIn.cs`: `Invoke` is where a request is known to come from a paired device.
> - `src/Salon.Host/FreshCommands.cs`: a wrapper of `ITaskCommands` to copy the shape of. Its `AnswerAsync` passes a plan's choice on to `IPlanMoves`.
>
> ## Traps
>
> - Both ports share the singletons, and the server's own work uses them too: `SpecialistCommands` resolves `ITaskCommands` from the root provider, `DeskFeed` gives Desk turns through `ServedCommands`. Refuse per page, not in the singletons, and do not make the singletons scoped. The machine's own page and background work must behave as now.
> - A page is served twice: as a request, then in a circuit with a scope of its own. Both must know the page is a paired device's. A scoped value set during the request does not reach the circuit, and `HttpContext` is not to be relied on in one. Carry the fact from the connection by something the server sets and the browser cannot alter. No header, query or script value may decide it.
> - `tests/Salon.Engine.Tests/RegisteredThingsSourceTests.cs` allows `IServiceProvider` only in `HostApp.cs`. `HostSourceTests` in `tests/Salon.Host.Tests/HostTests.cs` forbids file and process words in `src/Salon.Host`.
> - Several interface members have default bodies. A wrapper that forgets one compiles and answers "This server cannot do that.", so a listed move could be lost unseen. Test that each listed move reaches the inner object.
>
> ## Settled
>
> - Refuse by default: a member or an `Intervention` value that is not on the list is refused.
> - `InterveneAsync` is judged by its `Intervention`: all but `RaiseBudget` are listed. Refuse `RaiseBudget` whatever the tokens. Refuse a listed one that carries tokens above zero.
> - `ApprovePlanAsync` passes with a null budget only.
> - `ApproveChangeAsync`: the line allows deciding plan changes and refuses raising a budget by any route, and a change may add to the plan's budget (`PlanChange.Budget`, `src/Salon.Core/PlanRun.cs`). So a change that adds tokens cannot be approved from a phone, and can be declined. Any other change can be approved. `PlanChangeView` in `src/Salon.Core/PlanView.cs` does not carry the amount, only a line of text in `Difference`. Do not parse that text. Take the amount from the recorded change. If a field on the view is the clean way, `src/Salon.Core/**` is in the plan's territory, though not in this step's `Files:`. If you may not write there, get it within `src/Salon.Host`. Where the amount cannot be read, refuse.
> - Approving a Desk's or Specialist's proposal is allowed, with the budget it was proposed with: that starts new work and raises no budget. I found no answer in `MachineCommands.AnswerAsync` (`src/Salon.Cli`, read only) that raises one.
> - Specialists: `LookAsync` and `ListenersAsync` are reading and pass. `PauseAsync`, `ResumeAsync`, `AbortAsync` and `RetryTurnAsync` are on the list. `ActivateAsync`, `ConfirmAsync`, `DeclineAsync`, `SetListenerAsync`, `RemoveListenerAsync`, `PromoteAsync` and `ArchiveAsync` change a Specialist and are refused. "Archiving" on the list means tasks, both ways. `RescanAsync` is on no list and is refused. `PreviewAsync` only reads, but its button is an act in the Listeners tab, where none is offered: refuse it too.
> - On no list, so refused: `GiveDeskTurnAsync`, `WithdrawPostAsync` and `RecheckAllAsync` (it runs every check whether or not one failed; `RecheckAsync` is the listed one).
> - `AskDeskAsync` is messaging, the three draft moves are the Desk's drafts, and withdrawing a question in `AnswerQuestionAsync` is part of answering.
> - `IFolders.ListAsync` answers with the refusal as the listing's `Problem` and names no folder.
> - Refuse before the inner object is called. That is what "records nothing" means, and what tests should check.
>
> ## Controls to leave out on a paired page
>
> - `src/Salon.UI/Acts.cs` settles what a toolbar offers, apart from the drawing: `AddBudget`, `OtherAmount`, `OtherBudget`, `CheckAllAgain` and the Specialist's acts. An act that an escalation or a report suggests goes by the same kinds. `Components/Toolbar.razor` holds the amount forms.
> - `Components/PlanCommands.razor`: Approve beside a change that adds budget. Say there that it is approved at the machine.
> - `Components/AddRepository.razor` (used in `Layout/Sidebar.razor` and `Pages/TasksPage.razor`). The hint in `TasksPage.razor` to add one from a terminal may stay.
> - `Components/StartTask.razor` (used in `Pages/TasksPage.razor` and `World/RepositoryDetail.razor`), and Remove repository in `RepositoryDetail.razor`.
> - `Components/AllowMore.razor`, used in `Pages/UsagePage.razor`.
> - Withdraw in `World/BoardView.razor`.
> - In `World/SpecialistListeners.razor`: Edit, Remove, Add listener, Preview rescan and Promote. The listeners and "Promotion would change" stay. `World/SpecialistColumn.razor` keeps the difference readable without Activate, Confirm or Decline. Where a null `Parts.Specialists` hides these today, do not use null for a paired page: the reading would go too.
> - The bar (`Layout/CommandBar.razor`, `Bar.cs`) has no command today that would be refused. The refusal covers one added later.
>
> Leave out only what would be refused: Message, Approve, Send back, Decline, Pause, Resume, Abort and Retry must still work from a paired page.
>
> ## Tests
>
> - Every member of the six interfaces, found by reflection, and every `Intervention` value, is either on the list or refused. A new one that nobody listed must fail the test or be refused, never pass through. Compare with a list written out in the test, so that widening the list in the code alone fails.
> - For each refusal, a recording inner object that was never called, and the message says the move is made at the machine.
> - `tests/Salon.Host.Tests/ReachHostTests.cs` has the real server with reach on: `StartAsync`, `PairAsync`, `AskAsync` and `OpenAsync`. Ask for the same page on `Phone` and on `Machine` and compare the controls. `OpenAsync` does only the handshake and starts no circuit, so it does not show that a circuit knows it is a paired device's. That needs a check of its own, since every click runs there. If you cannot make one, report it as unverified.
> - For the page: `FakeCommands` in `tests/Salon.UI.Tests/CommandTests.cs`, `FakeFolders` in `FolderTests.cs`, and `Recording` in `SpecialistToolbarTests.cs`. `SpecialistOperationsTests.cs` draws the Listeners tab.
> - The existing tests of the machine's own page still pass unchanged in what they expect.
>
> ## Documents
>
> - `docs/salon/manual/server.md`, "Reach from away": "A paired device gets salon's page" is where the two lists belong. Include the budget-adding plan change.
> - `docs/salon/styles/layout.md`: the rule that a paired device is offered no control that would be refused, near "The toolbar" or "Width". It depends on the device, not on the width: a narrow window at the machine keeps every control.
> - `docs/salon/manual/page.md` only where it would now be untrue for a phone.
>
> Not part of this step: counting a move as use of a device, how a refusal stays shown (SAL-PL-79q), and notices.
>
> The step's line, as the user approved it: **What a paired phone may do.** A move asked for by a paired device is refused unless the move is on one list: deciding, sending back and declining gates, landings, plan changes, plans and proposals; answering questions and choices; messaging agents, posting to a board and using the Desk's drafts; pausing, resuming, aborting and retrying, a retry that first waits for another task (`ITaskCommands.RetryAfterAsync`) included; merging an approved task's branch that an earlier try left unmerged (`Intervention.Merge`); marking a `human` step done, running failed checks again and archiving. Refused are adding or removing a repository, browsing folders, raising a budget or a spending limit by any route (a toolbar, an answer, the command bar or a budget given with a plan's approval), changing a Specialist and starting a task from the form. The refusal is made where the move is taken (`ITaskCommands`, `IPlanMoves`, `IPauseCommands`, `ISpecialistCommands`, `ISpendingCommands`, `IFolders`), says that the move is made at the machine and records nothing, and the page offers a paired device no control that would be refused. For a Specialist, that holds in the toolbar `src/Salon.UI/Components/SpecialistToolbar.razor`, the column `src/Salon.UI/World/SpecialistColumn.razor` and the Listeners tab `src/Salon.UI/World/SpecialistListeners.razor`, where the comparison stays readable on a phone with no act offered. The program registers `IFolders` (`src/Salon.Cli/Program.cs`), so the server in `src/Salon.Host` wraps the registration the program gave, and `src/Salon.Cli` is not changed. The step adds that rule to `docs/salon/styles/layout.md`, and writes what a paired device may do and may not do under "Reach from away" in `docs/salon/manual/server.md`. A test is to catch a budget raised or a folder added from a paired page, and a move added later that a phone can make without being on the list.
>
> This is step SAL-PL-79d of the plan in docs/salon/plans/SAL-PL-79-reaching-salon-from-a-phone.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: SAL-PL-79d is built whole and ticked. The build passes, and the tests I selected pass (296 in all), including the slower real-server ones. I didn't run the full suite, which the check step does.  - **Refusals:** a paired device's page gets wrappers that pass on only the listed moves. Everything else is refused before anything is recorded, with "That move is made at the machine." - **How the page is known:** the server marks requests that arrive on the reach port. A test with the real server shows an open page knows this too, not only the first page load. - **Controls:** the refused ones are left out. A plan change that adds budget shows "Approved at the machine" and can still be declined. The machine's own page is unchanged. - **Documents:** I added the rule to `layout.md` and the two lists to `server.md`. `page.md` needed no change.  I changed `src/Salon.Core/PlanView.cs`, which the step's file list doesn't include. A plan change now carries the tokens it adds, so approval can be refused without reading them out of its text. No package or project references were added.  I haven't seen a paired page in a browser, because `look` can't serve one. The tests check which controls are there, not how they look. | 341334 | ea134336 |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.Core.Tests.TestTierTests.A_test_with_no_tier_starts_n…` | 0 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: SAL-PL-79d is built whole and ticked. The build and the whole first test tier pass (10,749 tests), as do the 32 real-server tests in `ReachHostTests`.  **Why the last check failed:** `TestTierTests` thought `PairedPageTests` starts a process. It didn't: the scan read the word in `page.Commands` as a helper class in `InstallTests.cs`, also named `Commands`. The test now takes each interface from the page by its type. No product code changed in this attempt.  **What the step does:** - **Refusals:** a paired device's page gets wrappers (`src/Salon.Host/PairedPage.cs`) that pass on only the listed moves. Everything else is refused before anything is recorded, with "That move is made at the machine." - **How the page is known:** the server marks requests that arrive on the reach port. A real-server test shows an open page knows this too, not only the first page load. - **Controls:** the page leaves out the controls that would be refused. A plan change that adds budget shows "Approved at the machine" and can still be declined. The machine's own page is unchanged. - **Documents:** the rule is in `docs/salon/styles/layout.md`, and what a paired device may and may not do is in `docs/salon/manual/server.md`. `page.md` needed no change.  **A file outside the step's list:** I changed `src/Salon.Core/PlanView.cs`. A plan change now carries the tokens it adds, so approval can be refused without reading the amount out of its text.  No package or project references were added.  **Not verified:** I haven't seen a paired page in a browser, because `look` can't serve one. The tests check which controls are there, not how they look. | 81843 | e733ad8b |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: Paired Specialist test never reaches Confirm or Pause   tests/Salon.UI.Tests/PairedPageControlTests.cs:36, `A_Specialist_waiting_for_its_confirmation_can_be_paused_and_not_confirmed`, builds its standing with `Active` false (the second argument of `SpecialistStanding`, line 39). For an inactive Specialist `Acts.For` offers only Activate and Message even at the machine, as `SpecialistActsTests.Each_state_offers_its_acts_in_order_with_the_main_one_first` shows ("Activate*\|Message"). So the assertions that Confirm, Decline, Rescan and Archive are absent would pass whatever the change did to them; only the removal of Activate is tested. The test also never asserts Pause, which its name promises.      To put right: use an active standing with a difference that waits, assert that Pause and Abort are offered and that Confirm, Decline, Rescan and Archive are not, and keep the inactive case for Activate. The product code for this reads as correct; the fault is in the test. - unverified: No paired page was seen in a browser   `look` serves the mock, which has no reach port, so how the toolbars, the plan's "Approved at the machine" line and the Specialist column look on a paired phone was not seen. It was judged from the code and the component tests. - follow-up: Three controls left out have no paired UI test   Withdraw on a board post (`CommandBar`/`BoardView`), allowing more spending on `UsagePage`, and Remove repository and New task in `RepositoryDetail` are left out on a paired page by code that reads as correct, but no component test draws them paired. The refusals behind them on the server are tested in `PairedPageTests`. | 374812 |  |
| implement | 3 | claude-sonnet-5-6 (high) | passed: SAL-PL-79d is built whole and ticked in the plan.  **This attempt** changed tests only: - **The Specialist test:** it used an inactive Specialist, so Confirm and Pause were never offered to it. It now uses an active one with a change waiting. A paired page offers Retry, Message, Pause and Abort, or Resume, Message and Abort when paused. It does not offer Confirm, Decline, Rescan or Archive. The inactive case still shows that Activate is left out. - **The other three controls:** new tests check that Withdraw on a board post, allowing more spending, New task and Remove repository show at the machine and not on a paired page.  The paired-page, board and Usage tests I selected pass, along with `TestTierTests`. I did not rerun the whole first tier or the real-server tests. Both passed in the last attempt (10,749 tests, and the 32 in `ReachHostTests`), and no product code has changed since. Salon's checks run the first tier again next.  **What the step does:** - **Refusals:** a paired device's page gets wrappers (`src/Salon.Host/PairedPage.cs`) that pass on only the listed moves. Everything else is refused before anything is recorded, with "That move is made at the machine." - **How the page is known:** the server marks requests that arrive on the reach port. A real-server test shows an open page knows this too, not only the first page load. - **Controls:** the page leaves out the controls that would be refused. A plan change that adds budget shows "Approved at the machine" and can still be declined. The machine's own page is unchanged. - **Documents:** the rule is in `docs/salon/styles/layout.md`, and what a paired device may and may not do is in `docs/salon/manual/server.md`. `page.md` needed no change.  **A file outside the step's list:** I changed `src/Salon.Core/PlanView.cs`. A plan change now carries the tokens it adds, so approval can be refused without reading the amount out of its text.  No package or project references were added.  **Not verified:** nobody has seen a paired page in a browser, because `look` can't serve one. The tests check which controls are there, not how they look. | 69871 | 3a1a7bb1 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: A paired page's look on a phone was not seen   `look` serves the mock, which has no reach port, so no picture could be taken of a paired page: the toolbars with acts left out, "Approved at the machine" beside a budget-adding plan change, and the Specialist's column and Listeners tab. Which controls are there was judged from the code, the component tests and `ReachHostTests` (32 passed with every tier run). - follow-up: server.md: a plan with no written budget can be approved   docs/salon/manual/server.md says a plan is approved from a paired device "only with the budget it has written". A null budget, which `PairedPlanMoves.ApprovePlanAsync` passes on, takes the document's budget or else the one worked out from the plan's steps (`IPlanMoves.ApprovePlanAsync`), and the toolbar offers Approve in both cases (`Budgeted` in Toolbar.razor). The behaviour is what the task settled; only the sentence is too narrow. It could say "with the budget it has written, or the one worked out from its steps". | 249774 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `1734C45C2D936A94`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.Core.Tests.TestTierTests.A_test_with_no_tier_starts_n…`. It was run twice: Salon.Core.Tests.TestTierTests.A_test_with_no_tier_starts_no_process alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 10,749 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 10,755 tests passed

## Tool calls

- implement attempt 1: `read_file` 36, `search_files` 41, `build` 5, `test` 4, `plan_step` 1, 1 refused
- implement attempt 2: `search_files` 11, `read_file` 6, `test` 3, `build` 1, 1 refused
- review attempt 1: `read_file` 29, `search_files` 16, `test` 1, 3 refused
- implement attempt 3: `read_file` 12, `search_files` 18, `test` 1, 2 refused
- review attempt 2: `read_file` 22, `build` 1, `search_files` 12, `test` 2

## Session compressions

- implement attempt 1: 1
- review attempt 1: 1

## Loops

- check back to implement, iteration 1
- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 11 min in all to start or for the machine's resources
- refused: implement attempt 2: `read_file` refused once: "Give a path listed by list_files."
- refused: review attempt 1: `read_file` refused 2 times: "This file has 4 part(s). Give part from 1."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 3: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- unverified: A paired page's look on a phone was not seen   `look` serves the mock, which has no reach port, so no picture could be taken of a paired page: the toolbars with acts left out, "Approved at the machine" beside a budget-adding plan change, and the Specialist's column and Listeners tab. Which controls are there was judged from the code, the component tests and `ReachHostTests` (32 passed with every tier run). - follow-up: server.md: a plan with no written budget can be approved   docs/salon/manual/server.md says a plan is approved from a paired device "only with the budget it has written". A null budget, which `PairedPlanMoves.ApprovePlanAsync` passes on, takes the document's budget or else the one worked out from the plan's steps (`IPlanMoves.ApprovePlanAsync`), and the toolbar offers Approve in both cases (`Budgeted` in Toolbar.razor). The behaviour is what the task settled; only the sentence is too narrow. It could say "with the budget it has written, or the one worked out from its steps"."

Said by agents, in their own words:

- implement attempt 2:
  > TestTierTests matches helper class names as bare words, so `page.Commands` matched InstallTests' `Commands` helper. It said only that PairedPageTests "starts a process", not which name matched. Cost: a failed check, a second attempt and a search through every helper class. Naming the matched word in the failure message would have spared it.

## Files reported changed

- `docs/salon/manual/server.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Host/PairedPage.cs`
- `src/Salon.Host/ReachSignIn.cs`
- `src/Salon.UI/Acts.cs`
- `src/Salon.UI/Components/AddRepository.razor`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/Components/Toolbar.razor`
- `src/Salon.UI/Layout/CommandBar.razor`
- `src/Salon.UI/OptionalParts.cs`
- `src/Salon.UI/Pages/TasksPage.razor`
- `src/Salon.UI/Pages/UsagePage.razor`
- `src/Salon.UI/World/RepositoryDetail.razor`
- `src/Salon.UI/World/SpecialistColumn.razor`
- `src/Salon.UI/World/SpecialistListeners.razor`
- `tests/Salon.Host.Tests/PairedPageTests.cs`
- `tests/Salon.Host.Tests/ReachHostTests.cs`
- `tests/Salon.Host.Tests/Recorder.cs`
- `tests/Salon.UI.Tests/BoardBarTests.cs`
- `tests/Salon.UI.Tests/PairedPageControlTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
- `tests/Salon.UI.Tests/UsagePageTests.cs`
