---
task: 20261215-1427-reviewed
address: SAL-TK-415
workflow: reviewed
steps: SAL-PL-32e
stopped: reviewed
started: 2026-12-15T03:27:07Z
ended: 2026-12-15T03:53:10Z
branch: sal/tk-415
base: 248129b80b46388a76f4bef75ec59cadc47e60ad
tokens: 783083
by-model: claude-opus-5-5=150052, claude-sonnet-5-5=482979
budget: 0
---

# Task 20261215-1427-reviewed

## Task

> **What is wanted.** "Decline" is the one word for ending a task or turning down a plan change, in the commands and in what salon says.
>
> **Commands**
> - `salon decline <task>` replaces `salon abandon <task>`; `salon decide <task> decline` replaces `salon decide <task> reject`; `salon plan change <plan> decline <n>` replaces `salon plan change <plan> reject <n>`. Each keeps its `--reason`. The three old commands are removed and refused as any unknown command is.
> - `salon plan decide <plan> reject` is a landing's command and stays: a later step replaces it. So does what salon says of a rejected landing.
>
> **Where the old words are today** (grep for others, texts for agents and eval cases among them)
> - `src/Salon.Cli/Program.cs`: the help; the lists of command words for the detached run, for resolving an address and for `Elsewhere`; the parsing of `decide`, `abandon` and `plan change`; `IsHandable`, which must list the new commands; and the ending of a plan's task near the end of the file.
> - `src/Salon.Cli/TaskLauncher.cs`: ending a task, deciding a gate and `Intervention.GiveUp`.
> - `src/Salon.Cli/PlanCheck.cs`: the plan change it prints to type, and what it says of a turned-down change.
> - `src/Salon.Engine/PlanFinishing.cs`: both messages that name a command.
> - `src/Salon.UI/Components/Toolbar.razor`: the typed commands shown where the page takes no commands.
>
> **Words salon says.** A declined task or plan change reads "declined", at a gate too (`src/Salon.UI/Format.cs`, `StepDetail.razor`, and the CLI's output). Events in the logs and the tags `salon/rejected/…` and `salon/declined/…` keep their names, and old logs must still read.
>
> **Tasks of earlier builds.** An installed build passes a task's commands to the build that started the task, with the arguments unchanged (`src/Salon.Cli/HandOver.cs`, `Program.Elsewhere`). An earlier build knows only `abandon` and `reject`, and its version is a commit hash, which gives no order. So `task.json` records that the starting build knows `decline` (`TaskInfo`, written in `src/Salon.Engine/Driver.cs`). For a task without the record, `HandOver` passes `abandon` for `decline` and `decide … reject` for `decide … decline`, `--reason` kept. Such a task must be declinable both from a terminal and from the page.
>
> **Docs.** The Terms table of `docs/salon/styles/language.md`, `docs/salon/README.md`, `docs/salon/manual/commands.md`, `docs/salon/design.md`, and the concepts SAL-CN-2, SAL-CN-3, SAL-CN-7 and SAL-CN-11 in `docs/salon/concepts`.
>
> **Done when** the build and tests pass, and tests catch a new command that is refused, an old command that still acts, and a task of an earlier build that cannot be declined.
>
> The step's line, as the user approved it: **Decline in the commands.** `salon decline <task>` replaces `salon abandon <task>`, `salon decide <task> decline` replaces `salon decide <task> reject`, and `salon plan change <plan> decline <n>` replaces `salon plan change <plan> reject <n>`. The three old commands are removed and are refused as any unknown command is (`src/Salon.Cli/Program.cs`, `TaskLauncher.cs`). The help, the typed commands the page shows, both messages of `src/Salon.Engine/PlanFinishing.cs` and the plan change that `src/Salon.Cli/PlanCheck.cs` prints name the new commands. What salon says of a declined task or plan change reads "declined", at a gate too (`Format.cs`). A task started by an earlier installed build can still be declined from a terminal and from the page: `task.json` records that the starting build knows `decline` (`TaskInfo`), and for a task without the record `HandOver` passes `abandon` for `decline` and `decide … reject` for `decide … decline`. `Program.IsHandable` lists the new commands. The step updates the Terms table of `language.md`, `docs/salon/README.md`, `docs/salon/manual/commands.md`, `design.md`, and the concepts SAL-CN-2, SAL-CN-3, SAL-CN-7 and SAL-CN-11. Tests catch a new command that is refused, an old command that still acts, and a task of an earlier build that cannot be declined.
>
> This is step SAL-PL-32e of the plan in docs/salon/plans/SAL-PL-32-drawn-reports-and-one-toolbar.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: **"Decline" is now the one word** for ending a task or turning down a plan change, in the commands and in what salon says. `SAL-PL-32e` is built and ticked.  **Verified:** the build passes. These test runs passed: - The first-tier tests of Core, Engine, Host and UI. - The Host classes that hand commands to earlier builds or end tasks, including their process-tier tests.  **What changed** - `salon decline <task>`, `salon decide <task> decline` and `salon plan change <plan> decline <n>` replace the three old commands, which are now refused as unknown commands. - The page, CLI output, summaries, outcomes and the Desk say "declined". Event names and tags are unchanged. - `task.json` now records `knowsDecline`. A task without it is handed `abandon` or `decide … reject`, with `--reason` kept. - The Desk reads an old stored standing of "rejected" as "declined", so old tasks are not reported to it a second time. - The terms table and the other listed docs are updated.  **Left as they were** - `salon plan decide <plan> reject` and what salon says of a rejected landing stay, for the later step to replace. - A proposal still reads "turned down" where it did before. The step did not name it.  **Not verified** - **Earlier builds:** the tests use a stand-in for the older build and remove `knowsDecline` from `task.json`. I did not try a really installed older build, from a terminal or from the page. - **Page:** I checked it through its tests only and took no pictures. | 434537 | 5074088e |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: No test that an old "rejected" standing still reads   `src/Salon.Core/Conversation.cs:421` now reads a `TaskReported` with Standing "rejected" as "declined". This keeps the Desk from being told again about every task an earlier build rejected (`Desk.cs:444` compares `StandingOf` with `Reported`). That is the "old logs must still read" part of the task, and a person would notice if it broke. No test holds it: no test anywhere folds a `TaskReported` with Standing "rejected". If the mapping were removed, every test would still pass. Add one test, at the Desk level (`DeskReportingTests`): a conversation log recorded `TaskReported { Standing = "rejected" }` for a task declined at its gate, and `ReportTasks` adds no new line for it. - to fix: Missing spaces left by the renaming   The renaming dropped a space after `=>`, `:` or `,` in several places, unlike the code around them:   - `src/Salon.Cli/Program.cs:249`, `:262` and `:299` (`=>Report(`, `=>PlanHere(`)   - `src/Salon.Cli/EvalCommand.cs:125` (`:$"sent back`)   - `tests/Salon.Engine.Tests/PlanMovesTests.cs:266` (`",await`)   - `tests/Salon.Host.Tests/PlanMovesHostTests.cs:79` (`decline,launch`)   - `tests/Salon.Host.Tests/StopTaskHostTests.cs:28` and `:88` (`"decline",HeldTask`)   - `tests/Salon.UI.Tests/SendBackAndFindTests.cs:91` (`"<why>\"","salon`)      Restore the spaces. - note: Hand-over to earlier builds checked and sound   `Program.Elsewhere` checks `IsHandable` on the new words before `HandOver.InEarlierWords` translates them, so a translated `abandon` or `reject` is not refused. The page's `--detached decline` and `--detached decide … decline`, and `TaskLauncher.EndAsync`, all go through `Elsewhere`. That makes a task of an earlier build declinable from the page as well as from a terminal. `InstallTests.A_task_from_before_decline_is_declined_in_the_words_its_build_knows` covers this with an installed stub. It is in the process tier and says why. The checks did not run it; the author says they did. - note: Remaining "reject" wording is all about landings   Every "reject" or "rejected" left in `src` is about a plan's landing (`plan decide … reject`, `LandingRejected`, `PlanTasks`/`PlanLandings` refusals), the tag `salon/rejected/`, the `TaskOutcome.Rejected` enum, or the method names `RejectChangeAsync`/`PlanChanges.Reject`. The task leaves all of these as they are. `outcome.md` now says `decision: declined`. Nothing in `src` parses that line. - unverified: Page not looked at   I took no pictures. The page's new labels ("Declined" badges, the plan change's Decline button, the typed `salon decline` hints) are checked by the bUnit tests only. | 213312 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The plan already shows `SAL-PL-32e` as ticked, so I'm done and writing up the result.  **"Decline" is now the one word** for ending a task or turning down a plan change, in the commands and in what salon says. `SAL-PL-32e` is built and ticked.  **What changed** - `salon decline <task>`, `salon decide <task> decline` and `salon plan change <plan> decline <n>` replace the three old commands, which are now refused as unknown commands. - The page, CLI output, summaries, outcomes and the Desk say "declined". Event names and tags are unchanged. - `task.json` now records `knowsDecline`. A task without it is handed `abandon` or `decide … reject`, with `--reason` kept. - The Desk reads an old stored standing of "rejected" as "declined", so it is not told of old tasks a second time. - The terms table and the other listed docs are updated.  **Since the review** - I added a test, `A_task_an_earlier_build_told_as_rejected_is_not_told_again`, in `DeskReportingTests`. - I restored the spaces the renaming had dropped, in the places the review listed.  **Verified:** the build passes, and so do: - the whole UI test project, in the first tier - `DeskReportingTests`, `PlanMovesTests`, `PlanMovesHostTests` and `StopTaskHostTests`, including their process tests  The rest of the Core, Engine and Host first-tier tests, and the Host classes that hand commands to earlier builds, passed on the previous attempt. I did not rerun them after these small fixes.  **Left as they were** - `salon plan decide <plan> reject` and what salon says of a rejected landing stay for the later step to replace. - A proposal still reads "turned down" where it did before, because the step did not name it.  **Not verified** - **Earlier builds:** the tests use a stand-in for the older build and remove `knowsDecline` from `task.json`. I did not try a really installed older build, from a terminal or from the page. - **Page:** I checked it through its tests only and took no pictures. | 48442 | 05ee7ec8 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - note: Both findings of the last review are mended   1. `DeskReportingTests.A_task_an_earlier_build_told_as_rejected_is_not_told_again` (tests/Salon.Engine.Tests/DeskRoomTests.cs:645) declines a task at its gate, records `TaskReported { Standing = "rejected" }` and checks that `ReportTasks` adds no line. The task now stands as "declined" (`Desk.StandingOf`, Desk.cs:423), so the test would fail if the mapping at `Conversation.cs:421` were removed. It passed when I ran `DeskReportingTests` (9 passed). 2. Every missing space the last review listed is restored, in Program.cs, EvalCommand.cs, PlanMovesTests, PlanMovesHostTests, StopTaskHostTests and SendBackAndFindTests. - note: Remaining spacing quirk was there before the change   `tests/Salon.UI.Tests/StopTaskTests.cs:~1705` in the diff has `[$"salon resume …",$"salon decline …"]` with no space after the comma. The original line had the same spacing, and only the word changed, so I make no finding of it. - note: Rest of the change re-read and still sound   I re-read the src side of the diff. The commands are parsed in Program.cs. `IsHandable` lists `decline` and `decide … decline`. `HandOver.InEarlierWords` is applied only when `!info.KnowsDecline`, and it keeps `--detached` and `--reason`. The driver writes `KnowsDecline = true`. `TaskLauncher`'s EndAsync, DecideAsync and GiveUp send the new words. A plan's task that ends Rejected is now dropped as "It was declined.". The CLI reports `Rejected` as "Declined". The texts for proposed changes and the Desk say "declined". The landing's `plan decide … reject` and `LandingRejected` stay as the task asks. - unverified: Process-tier hand-over test and page not run here   `InstallTests.A_task_from_before_decline_is_declined_in_the_words_its_build_knows` is in the process tier, which neither I nor the checks ran. I took no pictures of the page. | 86792 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `FE8F27E3F646A1DC`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,539 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,540 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 5, `plan_step` 1, 1 refused
- implement attempt 2: `build` 2, `test` 2
- review attempt 2: `test` 1

## Session compressions

- implement attempt 1: 2

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `test` refused once: "At most 20 names can be selected; 22 were given."
- nothing new: implement attempt 2: changed no file that its earlier attempts had not; 48442 weighted tokens
- review finding: review attempt 2: passed with findings: "- note: Both findings of the last review are mended   1. `DeskReportingTests.A_task_an_earlier_build_told_as_rejected_is_not_told_again` (tests/Salon.Engine.Tests/DeskRoomTests.cs:645) declines a task at its gate, records `TaskReported { Standing = "rejected" }` and checks that `ReportTasks` adds no line. The task now stands as "declined" (`Desk.StandingOf`, Desk.cs:423), so the test would fail if the mapping at `Conversation.cs:421` were removed. It passed when I ran `DeskReportingTests` (9 passed). 2. Every missing space the last review listed is restored, in Program.cs, EvalCommand.cs, PlanMovesTests, PlanMovesHostTests, StopTaskHostTests and SendBackAndFindTests. - note: Remaining spacing quirk was there before the change   `tests/Salon.UI.Tests/StopTaskTests.cs:~1705` in the diff has `[$"salon resume …",$"salon decline …"]` with no space after the comma. The original line had the same spacing, and only the word changed, so I make no finding of it. - note: Rest of the change re-read and still sound   I re-read the src side of the diff. The commands are parsed in Program.cs. `IsHandable` lists `decline` and `decide … decline`. `HandOver.InEarlierWords` is applied only when `!info.KnowsDecline`, and it keeps `--detached` and `--reason`. The driver writes `KnowsDecline = true`. `TaskLauncher`'s EndAsync, DecideAsync and GiveUp send the new words. A plan's task that ends Rejected is now dropped as "It was declined.". The CLI reports `Rejected` as "Declined". The texts for proposed changes and the Desk say "declined". The landing's `plan decide … reject` and `LandingRejected` stay as the task asks. - unverified: Process-tier hand-over test and page not run here   `InstallTests.A_task_from_before_decline_is_declined_in_the_words_its_build_knows` is in the process tier, which neither I nor the checks ran. I took no pictures of the page."

## Files reported changed

- `docs/salon/README.md`
- `docs/salon/concepts/SAL-CN-11-plan-change.md`
- `docs/salon/concepts/SAL-CN-2-task.md`
- `docs/salon/concepts/SAL-CN-3-escalation.md`
- `docs/salon/concepts/SAL-CN-7-plan.md`
- `docs/salon/design.md`
- `docs/salon/manual/commands.md`
- `docs/salon/styles/language.md`
- `src/Salon.Cli/EvalCommand.cs`
- `src/Salon.Cli/HandOver.cs`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Cli/TaskLauncher.cs`
- `src/Salon.Core/Conversation.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Owner.cs`
- `src/Salon.Core/PlanSummary.cs`
- `src/Salon.Core/Texts/owner-tool-propose-change.md`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/PlanChanges.cs`
- `src/Salon.Engine/PlanFinishing.cs`
- `src/Salon.Engine/PlanTasks.cs`
- `src/Salon.Engine/SummaryWriter.cs`
- `src/Salon.Eval/PersonReviews.cs`
- `src/Salon.Eval/TaskEvals.cs`
- `src/Salon.Host/IPlanTaskEnding.cs`
- `src/Salon.Host/PlanMoves.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/Components/StepDetail.razor`
- `src/Salon.UI/Components/Toolbar.razor`
- `src/Salon.UI/Format.cs`
- `src/Salon.UI/IPlanMoves.cs`
- `tests/Salon.Core.Tests/DeskTests.cs`
- `tests/Salon.Engine.Tests/AddressEngineTests.cs`
- `tests/Salon.Engine.Tests/DeclineCommandTests.cs`
- `tests/Salon.Engine.Tests/DeskRoomTests.cs`
- `tests/Salon.Engine.Tests/PlanChangeTests.cs`
- `tests/Salon.Engine.Tests/PlanMovesTests.cs`
- `tests/Salon.Engine.Tests/PlanSummaryTests.cs`
- `tests/Salon.Engine.Tests/RecordsTests.cs`
- `tests/Salon.Engine.Tests/ReviewFixTests.cs`
- `tests/Salon.Engine.Tests/SummaryAndCliTests.cs`
- `tests/Salon.Host.Tests/EvalCommandTests.cs`
- `tests/Salon.Host.Tests/HandOffTests.cs`
- `tests/Salon.Host.Tests/InstallTests.cs`
- `tests/Salon.Host.Tests/InterveneLauncherTests.cs`
- `tests/Salon.Host.Tests/PlanMovesHostTests.cs`
- `tests/Salon.Host.Tests/StopTaskHostTests.cs`
- `tests/Salon.Host.Tests/TaskLauncherTests.cs`
- `tests/Salon.Host.Tests/TaskLockTests.cs`
- `tests/Salon.UI.Tests/CommandTests.cs`
- `tests/Salon.UI.Tests/DeclinedUiTests.cs`
- `tests/Salon.UI.Tests/GivenUpUiTests.cs`
- `tests/Salon.UI.Tests/InterveningUiTests.cs`
- `tests/Salon.UI.Tests/MergeUiTests.cs`
- `tests/Salon.UI.Tests/PageTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
- `tests/Salon.UI.Tests/RepositoryTests.cs`
- `tests/Salon.UI.Tests/SendBackAndFindTests.cs`
- `tests/Salon.UI.Tests/StopTaskTests.cs`
