---
task: 20261226-1708-reviewed
address: SAL-TK-933
workflow: reviewed
steps: SAL-PL-88b
stopped: reviewed
started: 2026-12-26T06:08:37Z
ended: 2026-12-26T06:35:14Z
branch: sal/tk-933
base: f7cbcf61c0015031360248f6bc1489b5b7b1594a
tokens: 298222
by-model: claude-opus-5-6=71264, claude-sonnet-5-6=155694
budget: 0
---

# Task 20261226-1708-reviewed

## Task

> Why: an agent that reads a plan's document in the main checkout sees old ticks, because the ticks are made on the plan's branch. It then tells the person that a running plan has not started.
>
> ## Where to start
>
> - `src/Salon.Engine/CurrentPlans.cs`: `Read(checkout, repository)` gives `CurrentPlansRead`. `OnBranches` holds the approved plans that have not ended, each a `PlanOnBranch(Document, State)` of Core. `Unread` holds `UnreadPlan(Plan, Why)`, an Engine type, so pass its address and reason to Core, not the type.
> - `src/Salon.Core/PlanRun.cs`: `HumanSteps.Ticked(document, state)` gives the document with its ticks. `PlanTask` has `Steps`, `Merged` (null until merged), `Dropped` and `Discarded`. `PlanState` has `Branch` and `Tasks`. A mend's task has no steps, so it names none.
> - `src/Salon.Engine/DeskRoom.cs`, the constructor: the local function `Aside` joins what a turn is told; `Opening` is `_board.Told` alone today.
> - `src/Salon.Engine/SpecialistRoom.cs`, the constructor: the local function `Told` serves as both `Aside` and `Opening`. The checkout there is `opened.MainRootFolder`.
> - `src/Salon.Engine/OwnerRoom.cs`, the constructor: `Aside` is `_board.Told`, and `Opening` puts the posts under a heading after the private `Opening()`. The owner's working directory is a copy of its own plan's branch, with no logs of the plans. Read the plans from `_repository.MainRootFolder`.
> - `src/Salon.Engine/RoomBoard.cs`, `Told`: the pattern for a notice that cannot be read. It catches the failure and tells it in a line, so that the turn goes on. `CurrentPlans.Read` catches what fails for one plan, but reading the checkout's plan documents can still throw.
>
> ## Settled
>
> - `ConversationState.Message` drops the aside on a session's first turn and gives the opening only then. So a notice in both reaches each turn once. `ConversationHost` still calls both functions on a first turn.
> - `_board.Told` records what it showed. Call it once in each of the two functions, as now.
> - Read the plans when the function is called, not in the constructor, so that each turn is told of the plans as they then are.
> - Where no plan is running and none is unread, the notice is nothing at all. Existing tests that compare a whole message then stay true.
> - An owner's notice leaves out its own plan among the unread plans too.
> - The bound is a named constant in `PlanProgress`. The plans left out are named by address, and an unread plan that does not fit is named there as well, never dropped in silence.
>
> ## Tests
>
> Put them in `tests/Salon.Engine.Tests/PlanProgressToldTests.cs`. Copy from:
>
> - `tests/Salon.Engine.Tests/BranchReadingTests.cs`: `Turn` gives a Desk, a Specialist and an owner a turn as salon does; `ASpecialist` defines and activates a Specialist; `Put` commits a file to a branch without touching the checkout, which makes ticks that the checkout lacks. The fake provider's request carries the message that the agent is given.
> - `tests/Salon.Engine.Tests/ProposalWaitTests.cs`: `WithPlan` writes an approved plan's log, and `TaskDispatched` and `TaskMerged` are appended to it there.
>
> Hold all three rooms, and both a session's first turn and a later turn. A plan whose branch is gone is an easy unread plan for the Desk and a Specialist. For an owner, make a second plan unread, since an owner whose own branch is gone gets no turn. Test the bound and the plans it names, and that an owner is not told of its own plan.
>
> ## Texts and documents
>
> - `desk.md`, `specialist.md` and `owner.md` in `src/Salon.Core/Texts` each have one sentence on `branch_files`, `branch_read` and `branch_search`. Put the new sentence after it, as a sentence of its own.
> - `docs/salon/concepts/SAL-CN-12-plan-owner.md`, "What it reads".
> - `docs/salon/manual/server.md`, "The Desk", and "A Specialist's conversation" at its item "At each turn". Say what the notice holds in one place and point to it from the others.
>
> SAL-PL-88h runs beside this step. It changes how the branch tools read a commit (`BranchReading.cs`, `StepFiles.Read.cs` and the source control), and this step needs none of that.
>
> The step's line, as the user approved it: **Turns tell running plans' real progress.** Each turn of the Desk, of a Specialist and of a plan's owner is told of the repository's running plans as their branches have them. A new `src/Salon.Core/PlanProgress.cs` defines the notice. The rooms in `Salon.Engine` pass it what `CurrentPlans.Read` gives, as Core's own types: each running plan's document and `PlanState`, and each unread plan's address and reason. `PlanProgress` takes the ticks from `HumanSteps.Ticked`. For each approved plan that has not ended it gives: the address, the branch, the letters of the ticked steps, the letters of steps with a task that is neither merged, dropped nor discarded, that the checkout's copy of the document may lag, and that `branch_read` with the plan's address reads the current one (the tool that SAL-PL-88a defines). A plan in `Unread` is named with the reason, and with words that its progress is unknown and the checkout's copy must not be taken for it. The notice is bounded: past a stated number of characters it names the plans left out. `DeskRoom`, `SpecialistRoom` and `OwnerRoom` add it to what they pass as `Aside` and `Opening`. An owner's notice leaves out its own plan, whose branch is its checkout. `desk.md`, `specialist.md` and `owner.md` each gain one separate sentence: a plan's document in a checkout can lag, so judge a running plan's progress by salon's notice or by the plan's branch, never by that copy alone. SAL-CN-12 and `server.md` say what each turn is told. Tests with the simulated repository and fake provider read the message that reaches the agent's turn. They catch: a plan with five of eight steps ticked on its branch, and unticked in the checkout, told as not started; a step with a task under way not named; and an unreadable plan left out, so that the agent reads it as not running.
>
> This is step SAL-PL-88b of the plan in docs/salon/plans/SAL-PL-88-branch-reading-and-plan-changes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Each turn of the Desk, a Specialist and a plan's owner is now told how the running plans stand on their branches. The build passed and the selected first-tier tests passed. I ticked SAL-PL-88b.  **What the notice holds** - For each approved plan that has not ended: its address and branch, the ticked steps, and the steps with a task that is neither merged, dropped nor discarded. It also says the checkout's copy may lag and that `branch_read` reads the current one. - A plan that cannot be read is named with the reason, as of unknown progress. - Past `PlanProgress.Limit` (4,000 characters), the remaining plans are named on one line. - An owner is not told of its own plan. - If the plans cannot be read at all, the turn is told so and carries on.  **Where** - The notice is defined in `src/Salon.Core/PlanProgress.cs`. - `CurrentPlans.Progress` reads the plans when the function is called, and all three rooms add it to both `Aside` and `Opening`. - `desk.md`, `specialist.md` and `owner.md` have the new sentence. I reworded it from the plan's wording to stay within the 25-word limit on agent texts. - SAL-CN-12 and `server.md` say what each turn is told. `server.md` states it once, under "The Desk".  All files changed are on the plan's `Files:` list, apart from the plan's tick. I added no packages or project references.  **Tests** are in `tests/Salon.Engine.Tests/PlanProgressToldTests.cs`: - A first and a later turn for all three rooms, with a plan whose branch is gone and ticks that exist only on the branch. - A Desk turn that goes on when a plan document is locked. - The length bound, and naming every plan it leaves out.  No test covers a discarded task on its own. I did not run the process-tier tests, because nothing here changes what starts git, salon or a server. | 155694 | 2a9d488b |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: No test holds the reason an unread plan is named with   In tests/Salon.Engine.Tests/PlanProgressToldTests.cs the theory asserts only "<plan>: its progress is unknown". If `Why: {u.Why}` fell out of the line in src/Salon.Core/PlanProgress.cs, or CurrentPlans.Progress passed an empty reason, every test would still pass. The code does give the reason today. An assertion on what follows `Why:` for the plan whose branch is gone would hold it. - follow-up: An owner's notice does not say its own plan is left out   PlanProgress.Told opens with "Each approved plan that has not ended, as its branch has it now" for every agent. With `own` given, that is untrue: the owner's plan has not ended and is not listed. The owner's opening and standing text tell it of its own plan, so the risk of misreading is small. Wording such as "Each other approved plan" where `own` is given would make the line exact. SAL-CN-12 and server.md already say the own plan is left out. | 142528 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `87EA5DAA4A0328F6`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,334 tests passed

## Tool calls

- implement attempt 1: `read_file` 19, `search_files` 23, `list_files` 1, `build` 1, `test` 3, `plan_step` 1, 4 refused
- review attempt 1: `read_file` 4, `search_files` 10, `test` 2, 1 refused

## Friction

- refused: implement attempt 1: `search_files` refused 4 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 13 min in all to start or for the machine's resources
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: No test holds the reason an unread plan is named with   In tests/Salon.Engine.Tests/PlanProgressToldTests.cs the theory asserts only "<plan>: its progress is unknown". If `Why: {u.Why}` fell out of the line in src/Salon.Core/PlanProgress.cs, or CurrentPlans.Progress passed an empty reason, every test would still pass. The code does give the reason today. An assertion on what follows `Why:` for the plan whose branch is gone would hold it. - follow-up: An owner's notice does not say its own plan is left out   PlanProgress.Told opens with "Each approved plan that has not ended, as its branch has it now" for every agent. With `own` given, that is untrue: the owner's plan has not ended and is not listed. The owner's opening and standing text tell it of its own plan, so the risk of misreading is small. Wording such as "Each other approved plan" where `own` is given would make the line exact. SAL-CN-12 and server.md already say the own plan is left out."

## Files reported changed

- `docs/salon/concepts/SAL-CN-12-plan-owner.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/PlanProgress.cs`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Core/Texts/owner.md`
- `src/Salon.Core/Texts/specialist.md`
- `src/Salon.Engine/CurrentPlans.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/OwnerRoom.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `tests/Salon.Engine.Tests/PlanProgressToldTests.cs`
