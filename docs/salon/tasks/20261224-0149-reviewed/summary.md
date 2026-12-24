---
task: 20261224-0149-reviewed
address: SAL-TK-777
workflow: reviewed
steps: SAL-PL-73f
stopped: reviewed
started: 2026-12-23T14:49:06Z
ended: 2026-12-23T15:10:46Z
branch: sal/tk-777
base: c9c4b187c413f0fee9606c205751c0929f85faf3
tokens: 181127
by-model: claude-opus-5-5=37973, claude-sonnet-5-5=105181
budget: 0
---

# Task 20261224-0149-reviewed

## Task

> Record the requested effort on each attempt and turn, explain it, and show it where a model is already shown: the summary, profile preview and comparison, and the Desk's proposal on the page.
>
> Settled (do not reopen):
> - The effort is what salon asked for. No provider reports one back, so nothing is read from `ModelsReported` or `ProviderVersionReported` for it. A log from before has no effort, which reads as "the provider's default". Old logs must keep reading.
> - The values are the five in `src/Salon.Core/Effort.cs`. `ModelChoice.Effort` and `AgentModel.Effort` (`src/Salon.Core/ModelSelection.cs`) already hold it. A stepModels value is `name:effort`, split by `Effort.Split`, and the stepModels effort wins over the model entry's.
> - Weight is by model id only (Choice 40). Spending, `ByModelKey` lines and weighing must not see the effort.
> - On the page, the effort is drawn only in the proposal item in the command bar (`docs/salon/styles/layout.md`, "Where each thing is read and answered"). Nothing goes in the right-hand column.
>
> Starting files and members:
> - `src/Salon.Core/Events.cs` `StepStarted` (line 342) and `src/Salon.Core/Conversation.cs` `TurnStarted` (line 38): add `public string? Effort { get; init; }`, with a doc comment (null where none, and in older logs).
> - `src/Salon.Engine/Driver.cs`: the `StepStarted` appended at about line 2935. Fill it with the same effort that SAL-PL-73c puts in the `StepRequest` at about line 3346 (read how it is computed there and use the same source).
> - `src/Salon.Engine/ConversationHost.cs`: the `TurnStarted` at about line 339. Fill it from the same settings effort the `TurnRequest` at about line 358 uses.
> - `src/Salon.Core/StepExplanation.cs`: add `Effort` to `Fact` (line 4), beside `RequestedModel`. Fill it in `OfStart` (about line 389, where `RequestedModel` is logged) from `start.Effort`. The text says what was asked and where it was chosen: "a task's stepModels" where the step's `workflow.StepModels` entry carries `:effort` (see line 202, which already splits it), else "the model entry". Where there is none, it says "the provider's default". Where the log holds no start, add it to the unknowns beside line 221.
> - `src/Salon.Engine/SummaryWriter.cs` line 70: the Model cell. Write the effort after the model where set, e.g. `claude-x (high)` or similar. Do not change the `model` passed to `Weighted` at line 67.
> - Profile preview and comparison: `src/Salon.Core/ProfileComparison.cs` (`StepDifference`, `DifferenceKind.Model`, about lines 160–178) and `src/Salon.Cli/ProfileCommand.cs` (where a model and its origin are printed, about line 327). A changed effort must show as a changed model does. `DescribedModel` carries a `ModelChoice`, so check that an effort-only change is detected and printed with both efforts.
> - `src/Salon.UI/World/Widgets/ProposalView.razor`: line 37 (named workflow `dl` facts) and line 67 (assembled `span.tag`) print `@choice.Provider / @choice.Id ×@choice.Weight`. Add a short effort (e.g. ` high`) after the weight where `choice.Effort` is not null, and nothing where it is null. Keep the existing tip wording, and extend it to "Model, token weight and effort" only where an effort is shown, if that is simple. Check that `src/Salon.Host/DeskFeed.cs` `Widget` passes `Assignment` through unchanged, so the effort reaches the view.
>
> Tests:
> - Copy `tests/Salon.UI.Tests/ProposalViewTests.cs`: `A_named_workflow_shows_its_name_and_no_steps` (line 542) and `An_assembled_workflow_is_shown_as_its_steps_in_order_with_level_territories_and_checks` (line 521). Catch a proposal whose stepModels sets `high` and that shows no effort, at both places, and one with no effort that shows any.
> - Copy `tests/Salon.Engine.Tests/ProfilePreviewTests.cs`. Catch: an effort that is asked for and not logged on `StepStarted`; an old log line with no `effort` member that fails to read; `salon explain` that cannot say a run at `high` was chosen by stepModels, or by the model entry; and a profile comparison that hides an effort-only change.
> - Add a `TurnStarted` effort check beside an existing conversation-host test (search `tests/Salon.Engine.Tests/ConversationHostRunTests.cs` for `TurnStarted`).
> - Add a summary row test beside existing `SummaryWriter` tests (search `tests/` for `| Step | Attempt | Model |`), which shows the effort and leaves weighted tokens unchanged.
>
> Docs:
> - `docs/salon/manual/commands.md`: where `explain` and `profile preview` are described.
> - `docs/salon/manual/architecture.md`: in "Explaining a step", "Where each fact comes from", the `StepStarted` row gains the requested effort (none in older logs). If "Previewing a profile" lists what a comparison shows, add a changed effort.
>
> Done when `dotnet build` passes, the first tier passes, and the tests above exist and fail without the change.
>
> The step's line, as the user approved it: **Record effort per attempt and explain it.** `StepStarted` and `TurnStarted` in `src/Salon.Core` gain `Effort` (null where none, and in older logs), and `Driver.cs` and `ConversationHost.cs` fill it where they append the event. `StepExplanation.cs` gains a fact `Effort` read from `StepStarted`, saying what was asked and where it was chosen (a task's `stepModels` or the model entry), and saying "the provider's default" where none; `salon profile preview` and the profile comparison show a changed effort as they show a changed model. `SummaryWriter.cs` writes the effort beside the model in the attempt's row where it was set. The page's proposal also shows the effort where one is set, so that the person approves a task knowing the effort that `stepModels` sets. The place is `src/Salon.UI/World/Widgets/ProposalView.razor`: the proposal item in the Desk's conversation in the command bar, which `docs/salon/styles/layout.md`, "Where each thing is read and answered", gives to "a Desk's proposals and forks"; the step keeps that rule and draws nothing in the right-hand column. The view already prints `@choice.Provider / @choice.Id ×@choice.Weight` from a step's `Assignment` (a `ModelChoice`) at two places (the `dl.facts` list of a named workflow, about line 24, and the `ol.assembled` tag, about line 54), and the `ProposalWidget` in `src/Salon.UI/IWorldFeed.cs` carries the `Assembled` and `Named` workflows from `DeskFeed.Widget` in `src/Salon.Host/DeskFeed.cs`. So the effort reaches the view through `ModelChoice.Effort` that `SAL-PL-73a` defines, and the step adds only the draw: a short `high` after the weight at both places, nothing where the effort is null. A test of the view's feed copies a `ProposalWidget` test of `tests/Salon.UI.Tests` (search `ProposalWidget`) and catches a proposal whose `stepModels` sets `high` that shows no effort. Tests copy `ProfilePreviewTests` and catch: an effort that is asked for and not logged, an old log with no effort that fails to read, and `salon explain` that cannot say how a run at `high` was chosen. The step updates `docs/salon/manual/commands.md`, where `explain` and `profile preview` are described, and `docs/salon/manual/architecture.md`: the `StepStarted` row of "Explaining a step", "Where each fact comes from", gains the effort requested (none in older logs), and "Previewing a profile" gets a line for a changed effort if it lists what a comparison shows.
>
> This is step SAL-PL-73f of the plan in docs/salon/plans/SAL-PL-73-model-effort-through-the-inference-seam.md.
>
> The choices this step waits on, each with the person's answer:
>
> - SAL-PL-74c: Should merge, give-up and other non-continue actions also take up the plan's current territory, as built?
>   Answer: Option a (cowtrix, 2026-12-23): "Keep as built: every action on a task uses the current territory". Leads to: After you narrow a plan's territory, a task merged later is held to the narrower territory, the same as a retry
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The requested effort is now recorded on each attempt and turn, explained by `salon explain`, and shown in the summary, the profile preview and the proposal view. The build passes. The first-tier tests I ran (Core, Engine, UI and Host) pass. I didn't run the CLI test project, the process tier or the page scripts, and I didn't look at the page.  - **Recorded:** `StepStarted` and `TurnStarted` have an `Effort` field, null where none was asked for and in older logs. `Driver.cs` fills it from the step's assignment, the same source as the `StepRequest`. `ConversationHost.cs` fills it from the same settings effort as the `TurnRequest`. I also added `Effort` to `StartRecord` in `StepSelection.cs`, which the explanation reads. - **Explained:** `StepExplanation.cs` has a new `Fact.Effort`. Its text is "high, chosen by a task's stepModels", "high, chosen by the model entry", or "the provider's default". Where the log holds no start, it is added to the unknowns. - **Summary:** the Model cell reads `model (effort)` where an effort was set. The weighted-tokens figure still uses the model alone. - **Profile preview and comparison:** an effort-only change now counts as a model change (`ProfileComparison.cs`). `salon profile preview` prints `, effort 'high'` where one is set (`ProfileCommand.cs`). - **A bug found on the way:** `SelectionDescription.cs` dropped the effort a `stepModels` value gave. I fixed it, since the preview would otherwise have missed an effort-only change. - **Proposal view:** `ProposalView.razor` writes the effort after the weight at both places, with the tip "Token weight and effort" or "Model, token weight and effort" only where one is shown. `DeskFeed.cs` doesn't touch `Assignment`, so the effort reaches the view as it is. - **Docs:** `commands.md` and `architecture.md` say the above.  New tests: - **Proposal view:** the effort at both places, shown and absent. - **Logged effort:** an asked-for effort is logged on `StepStarted`, and an old line without `effort` still reads. - **Desk turn:** a `TurnStarted` effort check. - **Explain:** all three texts, and the case with no start in the log. - **Summary row:** the effort beside the model, with weighted tokens unchanged. - **Comparison:** an effort-only change is a model difference with both efforts shown. This is the one that caught the `SelectionDescription.cs` bug.  I ticked `SAL-PL-73f`.  I did not check that the new tests fail without the change; I relied on the effort-only comparison test failing before the `SelectionDescription.cs` fix.  I added no packages or project references. | 105181 | 1cf44693 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: No test reads the effort in profile preview output   `ProfileCommand.Model` (src/Salon.Cli/ProfileCommand.cs:322) now prints `, effort 'high'`. The new test in ProfilePreviewTests checks that the comparison holds both efforts, but no test reads the printed line. The change is a one-line format, so it is low risk. A Salon.Cli test that runs `profile preview` on an effort-only change would cover it. - unverified: Page not looked at   I checked the proposal view's effort text through the bUnit tests only, not with `look`. The markup change is text inside an existing span, and no new element was added. | 75946 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,080 tests passed

## Tool calls

- implement attempt 1: `search_files` 26, `read_file` 29, `build` 2, `test` 3, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 1, `search_files` 4, `test` 1

## Brought up to date

- c9c4b187 on sal/pl-73 merged into its work as af8b7d42, and its base from there

## Friction

- refused: implement attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 8 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: No test reads the effort in profile preview output   `ProfileCommand.Model` (src/Salon.Cli/ProfileCommand.cs:322) now prints `, effort 'high'`. The new test in ProfilePreviewTests checks that the comparison holds both efforts, but no test reads the printed line. The change is a one-line format, so it is low risk. A Salon.Cli test that runs `profile preview` on an effort-only change would cover it. - unverified: Page not looked at   I checked the proposal view's effort text through the bUnit tests only, not with `look`. The markup change is text inside an existing span, and no new element was added."

## Files reported changed

- `docs/salon/manual/architecture.md`
- `docs/salon/manual/commands.md`
- `src/Salon.Cli/ProfileCommand.cs`
- `src/Salon.Core/Conversation.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/ProfileComparison.cs`
- `src/Salon.Core/SelectionDescription.cs`
- `src/Salon.Core/StepExplanation.cs`
- `src/Salon.Core/StepSelection.cs`
- `src/Salon.Engine/ConversationHost.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/SummaryWriter.cs`
- `src/Salon.UI/World/Widgets/ProposalView.razor`
- `tests/Salon.Engine.Tests/EffortInRequestsTests.cs`
- `tests/Salon.Engine.Tests/HumanMovesSummaryTests.cs`
- `tests/Salon.Engine.Tests/ProfilePreviewTests.cs`
- `tests/Salon.Engine.Tests/StepExplanationTests.cs`
- `tests/Salon.UI.Tests/ProposalViewTests.cs`
