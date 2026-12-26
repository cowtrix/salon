---
task: 20261227-0438-reviewed
address: SAL-TK-981
workflow: reviewed
steps: SAL-PL-89t
stopped: reviewed
started: 2026-12-26T17:38:51Z
ended: 2026-12-26T18:01:27Z
branch: sal/tk-981
base: ec9a1debfe8e237eb4957d70e3f2fd832354f1d5
tokens: 654292
by-model: claude-opus-5-6=124636, claude-sonnet-5-6=405020
budget: 0
---

# Task 20261227-0438-reviewed

## Task

> **Goal.** A quiet plan round must cost the owners' news the same with many ended plans as with few. The rule above the gain, from the request: nothing becomes stale, a change by another process, git or hand is seen as soon as today, and a crash leaves nothing wrong.
>
> ## What is there to build on
>
> - `src/Salon.Engine/PlanScheduler.cs`: `_folded`, `State(PlanLog)` and the `Folds` counter are the pair to move into `PlanStates`. `State` takes `log.Stamp()` before it folds; keep that order, or an event appended in between is missed. No file gives the initial state.
> - `src/Salon.Engine/ReadingRepository.cs`: `RepositoryReader` is an `ISourceControl`. `Open` gives a repository that keeps tips and head until `Forget()`. After a `Forget()`, open again.
> - `src/Salon.Engine/Factories.cs`: `PlanSchedulerFactory` has two forms of `For`: one used alone, which forgets by itself, and one that takes the rounds' reader. `OwnerNews` needs the same two.
> - `src/Salon.Host/PlanRunner.cs`: `_reader` is forgotten at the start of `RunOnceAsync` and after each command in `ActAsync`. That is all the forgetting the news needs in a round. `news.Propose` does not go through `ActAsync`, but it only appends to the plan's log, which the stamp shows.
>
> ## How the parts meet
>
> - One `PlanStates` per repository: it is keyed by plan address, and addresses repeat across repositories. The scheduler and the news of one repository are given the same one, and it lives as long as the runner's scheduler does. Nothing goes to disk.
> - The runner gets its news from a `Func<ListedRepository, OwnerNews?>` that `src/Salon.Host/HostApp.cs` and many tests supply, so the news is made without the runner's reader or states. Hand them over in `PlanRunner` where it sets `news.GivesSpecialistTurns`, before the scheduler is made. That leaves `HostApp.cs` and those tests alone.
> - News made alone (`TestEngine.OwnerNews`, used call by call with changes in between) must see git as it stands at each public call.
> - `PlanScheduler.CheckAsync` runs beside the round. It reads the plan's log itself and must not touch the shared states or the reader, unless you make the class safe for that.
>
> ## In `OwnerNews.cs`
>
> - `_repository` serves reading and writing today. Split it: `Live` and what only judges read through the reader; `ShowGates` (`PlanLandings.WriteDiff`), `Propose` and `GiveUpRequests` keep the repository that asks git. `SpecialistTurnsDue` keeps it too.
> - `ChangedFiles` relies on `Live` having opened `_repository`. After the split that may be null.
> - `Pass` and `TellRequests` ask for the state again after they append (`Passed`, `GiveUpRequests`), and `DeskRaise` calls `Stopped` right after its append. Each must see the new events. Asking the shared states again does that; a state held in a local does not.
> - `Silent` depends on the owner's conversation, a pause, the provider's limit, the time and the process lock. None of these moves a plan's log, so judge it at every look for every open request.
> - `TellRequests` calls `ConversationHost.Read` for each Specialist of each plan with outcomes. Keep one folded state per conversation, stamped before the read by the file `ConversationHost.LogFile` in its folder. `Tell` appends to that file, so the next plan with the same Specialist must read it again in the same pass. Leave `ConversationHost.Read` itself as it is: others use it.
> - Whether an outcome was told is read from the conversation. Keep no list of told outcomes in memory.
> - Skip no plan, landed or declined. SAL-PL-90 adds news about failed steps on landed plans in this same file, and a skip would lose it.
>
> Not this step's: `Spending`, which SAL-PL-89g did; the reads of conversations in `PassSpecialistGaps`, `AtSpecialist` and `PassSpecialistTasks`; the feed's own reads.
>
> ## Tests
>
> - Copy `tests/Salon.Host.Tests/EndedPlanCountsTests.cs`: `CountedOverEndedPlansAsync` compares a quiet round over 3 ended plans with one over 12, and `Runner`, `Append` and `WithAnEndedPlanAsync` do the setup. It asserts on `scheduler.Folds`, which will count the news's folds too once the states are shared; keep its assertions exact.
> - For git calls, see `CountingSource` and `A_branch_moved_by_hand_is_seen_by_the_next_round` in `RunnerCountsTests.cs`. Count the calls made by `OwnerNews` apart from the rest of the round.
> - For outcomes and silence, see `tests/Salon.Engine.Tests/PlanRequestOutcomeTests.cs`, among them `A_declined_request_is_told_once_…`, `A_plan_that_ends_leaves_no_answer_coming` and `An_owner_whose_turn_is_over_with_nothing_done_…`. They build new news for most calls, so they do not catch a stale kept state: your tests must keep one `OwnerNews`, or one runner, across the change.
> - For a restart, make a new runner over the same folders.
> - `LargeWorld.AddEnded` has no Specialist and no outcomes. Add those in your test file and leave the world's existing figures as they are, since `RoundCost` measures with them.
>
> ## Manual
>
> In `docs/salon/manual/server.md`, under "How the feed reads", extend the item "A plan round's reads". The item "The Specialists" is about the feed and stays.
>
> ## Done when
>
> The counts of folds, conversation reads and git calls by `OwnerNews` in a quiet round are equal for few and many ended plans, some with outcomes told; each stale case the step names has a test that fails if the kept value is used too long; and the existing tests of the news, the runner and the scheduler pass with their meaning unchanged.
>
> The step's line, as the user approved it: **Owners' news reads each plan once.** `OwnerNews` in `src/Salon.Engine/OwnerNews.cs` goes over every approved plan, ended ones too, in `ShowGates`, `Asks`, `StoppedThoughRaised`, `Due`, `TellDesk`, `TellRequests` and `Pass`. Each folds the plan's log again, `Live` asks git for the plan's branch and document at each call, and `TellRequests` reads a Specialist's whole conversation again for each plan that ever had an outcome to tell. This step keeps what these read, and not what they decide: no plan is passed over, and each pass judges as now. The folded state that SAL-PL-89g keeps by a log's length and last write time serves `OwnerNews` and the scheduler both, from a class of its own. `Live` reads the branch and the document through the reader of SAL-PL-89e, whose tips and head are forgotten as SAL-PL-89f has a round forget them. `TellRequests` keeps a Specialist's folded conversation by the length and last write time of its log. Every append still decides on the log as read under its lock, and `Propose`, landings and whatever else writes keep a repository that asks git. A count of log folds, conversation reads and git calls is there for the tests. `server.md` says what is kept and when it is read again. Tests over `LargeWorld` with ended plans, some of them with outcomes already told, catch: a quiet round whose log folds, conversation reads or git calls by `OwnerNews` grow with the number of ended plans; an event appended by another process to an ended plan's log and not acted on by the next round; an outcome not told, or told twice, also after a restart; a Specialist's conversation changed by another process and judged as it was before; an open request whose owner fell silent and that is not given up while no plan log moved; and a plan's branch moved by git and judged at its old tip.
>
> This is step SAL-PL-89t of the plan in docs/salon/plans/SAL-PL-89-incremental-reads-in-server-and-status.md.
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-89t` is built and ticked: owners' news now reads each plan once. The build passes, and the engine and host tests passed on the final code (Engine 3510, Host 646, none failed). Only the manual changed after that run.  **What changed** - **Shared plan states:** each repository's scheduler and news now share one set, in the new `PlanStates.cs`. A plan's log is folded again only when its length or write time moves. - **Git reads:** in a runner's round, the news judges through the round's reader. So a branch moved in the middle of a round is seen by the next one, as the scheduler already does. - **Conversations:** each Specialist's conversation is kept until its log moves. Whether an owner fell silent is still judged every round. - **Manual:** "A plan round's reads" in `server.md` now says what is kept and when it is read again.  **Tests** The five new tests in `OwnerNewsCountsTests.cs` show the news's folds, conversation reads and git calls are the same with 3 ended plans as with 12. They also cover: - an event appended by another process, including after a restart; - an outcome told twice; - a silent owner; - a branch moved by git.  I broke the code on purpose in three ways, to check that the tests fail when a kept value is used too long or a conversation is read again for every plan. Each break was caught, then undone.  **Not verified** The process, slow, live and flaky tests were not run. The new tests use the simulated repository, so the news has not been tried over real git through the round's reader.  Every changed file is on the plan's list. `EngineServices.cs` is on it too, but needed no change. | 405020 | 6afec339 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: No test holds that the runner shares its states with news   `PlanRunner` hands its reader and `PlanStates` to the news with `news.ReadsInRounds(_reader, States(repository))`. By reading, no test would fail if that line were removed. `CountedOverEndedPlans` in `OwnerNewsCountsTests` calls `ReadsInRounds` itself and copies the round by hand. `EndedPlanCountsTests` would still count 0 folds, because news used alone keeps its own states. `RunnerCountsTests` gives the news the uncounted `repo.Source`, and the behaviour tests hold for news used alone too. The loss would be small and would not grow with ended plans: a moved log folded twice, and one more read of the branches per call of the news. A test could append one event to a plan's log, run one round of an owned runner, and expect `scheduler.Folds` to rise by exactly one for it, or pass the counting source to the owners in `RunnerCountsTests`. - unverified: News through the round's reader not run over real git   The new tests use the simulated repository, and neither the author nor this review ran the process tier. `OwnerNews.Live`, `ChangedFiles` and `Stopped` now ask the round's `RepositoryReader`, which the scheduler already uses for the same kinds of question. To check it, run `dotnet test -m:1 --filter "Tier=process"` on the plan's branch before an install, and expect no failure that is not a known busy-machine one. | 249272 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AF815EFC57074346`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,574 tests passed

## Tool calls

- implement attempt 1: `read_file` 31, `search_files` 35, `build` 3, `test` 6, `plan_step` 1
- review attempt 1: `read_file` 11, `search_files` 6, `test` 1

## Session compressions

- implement attempt 1: 2

## Friction

- compressed: implement attempt 1: session compressed 2 times; tokens before each: 172563, 166270
- review finding: review attempt 1: passed with findings: "- follow-up: No test holds that the runner shares its states with news   `PlanRunner` hands its reader and `PlanStates` to the news with `news.ReadsInRounds(_reader, States(repository))`. By reading, no test would fail if that line were removed. `CountedOverEndedPlans` in `OwnerNewsCountsTests` calls `ReadsInRounds` itself and copies the round by hand. `EndedPlanCountsTests` would still count 0 folds, because news used alone keeps its own states. `RunnerCountsTests` gives the news the uncounted `repo.Source`, and the behaviour tests hold for news used alone too. The loss would be small and would not grow with ended plans: a moved log folded twice, and one more read of the branches per call of the news. A test could append one event to a plan's log, run one round of an owned runner, and expect `scheduler.Folds` to rise by exactly one for it, or pass the counting source to the owners in `RunnerCountsTests`. - unverified: News through the round's reader not run over real git   The new tests use the simulated repository, and neither the author nor this review ran the process tier. `OwnerNews.Live`, `ChangedFiles` and `Stopped` now ask the round's `RepositoryReader`, which the scheduler already uses for the same kinds of question. To check it, run `dotnet test -m:1 --filter "Tier=process"` on the plan's branch before an install, and expect no failure that is not a known busy-machine one."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/PlanScheduler.cs`
- `src/Salon.Engine/PlanStates.cs`
- `src/Salon.Host/PlanRunner.cs`
- `tests/Salon.Host.Tests/OwnerNewsCountsTests.cs`
