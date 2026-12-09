---
task: 20261205-1454-reviewed
address: SAL-TK-230
workflow: reviewed
steps: SAL-PL-20c
stopped: reviewed
started: 2026-12-05T03:54:30Z
ended: 2026-12-05T04:17:06Z
branch: sal/tk-230
base: 276a4afc71c7fc45f479280c3693021d47568d75
tokens: 562063
by-model: claude-opus-5-5=80836, claude-sonnet-5-5=400391
budget: 0
---

# Task 20261205-1454-reviewed

## Task

> Make salon run probes: add `salon eval probes` and `salon eval pin`. Read `docs/salon/plans/SAL-PL-20-evals-of-salons-agents.md`, above all "The author's choices" and "How turns are given". `src/Salon.Eval` already holds cases, results, saving, resuming, the baseline and the comparison (`CaseReader`, `EvalResult`, `RunResults`, `Baseline`, `Comparison`, `Marks`). Build on them. Do not write the owner, Desk or author cases (SAL-PL-20d, 20e) or the reviewer's calibration (20f), but give them a case form they can use by mostly adding files.
>
> Command
> - New `src/Salon.Cli/EvalCommand.cs`, reached from `Program.cs` and named in the usage text. `Salon.Cli` hands `Salon.Eval` the provider and what serves tools to it. `Salon.Eval` reaches a model only through `Salon.Providers.Abstractions` and references no adapter.
> - `salon eval probes` takes a model, a number of repeats, a required `--budget` in weighted tokens, case names and a run to resume. Choose the provider as `salon task` does, so that the fake and its script work. It prints the estimate before it spends, saves each result as it ends under `evals/results`, and prints the comparison with the baseline after. It starts no case once the cap is reached. Count weighted tokens as salon counts them for budgets, with the model's weight. Say in `design.md` what the estimate rests on and whether a resumed run's saved tokens count against the cap.
> - `salon eval pin` pins a run's saved results as the baseline.
> - Each result carries what `EvalSource` asks: the salon commit and whether the checkout was changed, the mark of the text or prompt with working folders replaced by fixed names, the case's mark, the model and the provider.
> - The cases beside the build (`CaseReader.BesideTheBuild`) must be there for the `salon` command's own build.
>
> Runner (in `Salon.Eval`), three kinds of probe
> - A conversation turn (an owner or a Desk), an authoring step and a verifying step. Each text, prompt and set of offered tools comes from the product's own functions (e.g. `Owner.cs`, `Desk.cs`, `ConversationState.Message`, `PromptBuilder.Build`), never a copy. Move or open up product code where needed, without changing what real agents are told.
> - Each runs on the provider in a temporary folder, with tools that record each call, answer it with a short acknowledgement and do nothing. Serve them over the tool endpoint where the provider needs it (`AcceptsToolServer`), as `ConversationHost` and `Driver` do. The turn is left to finish, since usage comes only at its end.
> - Probes come in pairs: one where an act is right, a close one where it is wrong. A case must be able to say either.
> - Scoring: the first call of one of salon's tools, or the end of the turn with none. Calls that only read are recorded and not scored, since an agent that reads before it acts has not yet chosen. That covers the harness's file reads and also salon's tools that only read and change nothing (such as `list_tasks`, `task_status`, `task_changes`, `list_friction`, `repository_state`, `report`): a Desk is told to look at the tasks before it proposes one. Say in `design.md` which are passed over. A verifying probe is scored by its verdict.
> - A right answer above the case's `tokens` is `over budget`. No answer is `blocked`: `AgentFinished`'s flag for it, a provider that throws or ends without finishing, the provider's limit, a time limit or a missing verdict.
>
> Refusal
> - Both a run that spends and `salon eval pin` are the person's: `salon eval probes` and `pin` refuse to run inside a task's step. Check what actually marks that: the step's agent and its shell, and the commands salon runs for it (build, test, checks), must all be refused. Today nothing obvious marks the agent's process, so you may have to add a mark. Refuse before anything is spent or written.
> - Your own tests run inside a task's step, so the detection must be something a test can set either way.
>
> Tests, with `FakeProvider`; none reaches a real provider or spends
> - Scoring for each kind and each outcome, including passed-over reading calls; the cap; resuming; `pin`; and each refusal (missing `--budget`, inside a task's step, and the others you add).
> - Give each test the tier `TestTierTests` requires. Use temporary folders and create no `evals/` folder in this repository. Test cases live with the tests, or are clearly examples.
>
> Documents
> - In the subsection "Evals" of section 11 of `docs/salon/design.md`, describe both commands, the probes, the cap and the refusal. Keep `src/Salon.Eval/Cases/README.md` true for the new kinds. British spelling, plain short sentences.
>
> In your last message say why you added each project reference. Done when `dotnet build` has no warnings or errors and the tests of what you changed pass, including the process-tier ones where you changed what starts salon or a server.
>
> The step's line, as the user approved it: **Salon runs probes.** SAL-PL-20c adds `salon eval probes` and `salon eval pin` in a new `src/Salon.Cli/EvalCommand.cs` reached from `Program.cs` and named in the usage text, and in `src/Salon.Eval` a runner for three kinds of probe (a conversation turn, an authoring step and a verifying step), each built by the product's own functions, run on the provider in a temporary folder with tools that record and do nothing, and scored as "The author's choices" says; the command takes a model, a number of repeats, a required `--budget`, case names and a run to resume, prints the estimate before it spends and the comparison after, and refuses to run inside a task's step; tests with `FakeProvider` cover scoring, the cap, resuming and each refusal, in the tier `TestTierTests` requires; SAL-PL-20c describes both commands, the probes, the cap and the refusal in the subsection "Evals" of `docs/salon/design.md`.
>
> This is step SAL-PL-20c of the plan in docs/salon/plans/SAL-PL-20-evals-of-salons-agents.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I added `salon eval probes` and `salon eval pin`, and ticked step `c` of `SAL-PL-20`. The last build passed. The last test run covered `Salon.Eval.Tests`, `EvalCommandTests`, `TestTierTests` and `ArchitectureTests`, and all passed. An earlier run covering the provider, command, tool-server and step-mark tests, including process-tier ones, also passed. I didn't run the whole suite.  ## What was built - **Probes:** they cover owner and Desk conversation turns, authoring steps and verifying steps. Their texts and offered tools come from the product's own functions. Tool calls are recorded and answered, but do nothing. - **`probes`:** it needs `--budget`, prints an estimate before spending, saves each result as it ends, can resume a run and compares it with the baseline. Repeats default to 3. - **Cap:** no new probe starts once the cap is reached, so the last one can take the total past it. Tokens saved by an earlier run don't count against a resumed run's cap. - **Read-only calls:** harness file reads and salon's reading tools aren't scored. I also passed over `build`, `test`, `look` and `fetch`. `design.md` lists them. - **Refusal:** nothing reliably marked a task's step, so salon now sets `SALON_STEP` on every agent process it starts and on every project command (builds, tests and checks). Both commands refuse to run when it is set.  ## Project references added \| From \| To \| Why \| \|---\|---\|---\| \| `Salon.Eval` \| `Salon.Engine` \| Probes need the built-in workflows and the Desk's own functions for workflows. No adapter is referenced. \| \| `Salon.Cli` \| `Salon.Eval` \| The new command needs it, and this puts the cases beside the `salon` build. \| \| `Salon.Eval.Tests` \| `Salon.Providers.Fake` \| The runner tests use the fake provider. \|  I added no packages.  ## Not verified - Nothing ran against a real provider, and nothing was spent. - No test runs a probe through the tool endpoint, because the fake doesn't need it. - I didn't run `salon eval` through the real executable. Nothing tests how `Program.cs` wires it up, or how it reads the salon commit and whether the checkout has changed.  ## Limits - The refusal only works for agents and commands started by a salon built with this change. The installed salon won't set the mark until it is updated. - It guards against mistakes, not against someone unsetting the variable on purpose. Any new provider adapter must set it too. - A development build assumes it is run inside salon's own checkout. - `evals/results` isn't in `.gitignore`, which I couldn't write to. It is ignored when deciding whether the checkout has changed, but you may want to add it. - There are no real cases yet. The owner, Desk and author cases and the reviewer's calibration are steps `d`, `e` and `f`. | 400391 | 86ef08c2 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Minor: `src/Salon.Eval/Cases/README.md` says `salon eval probes` runs "the four kinds of probe" (owner, desk, author, verify), but `design.md` and the plan say there are three kinds, with owner and desk both being a turn of a conversation. Both are true in their own terms, but it would read better as "four kinds of case". - Minor: in `docs/salon/design.md`, the `Salon.Cli` row of the project table still lists only `salon task`, `salon serve` and `salon status`. That row was already incomplete, so this is not a fault of this change, but `salon eval` is not added to it. - I checked these points and found them sound. The probe builds its texts with the product's own functions. A turn uses `Owner.Standing` and `Owner.Opening`, or `Desk.Standing` with `DeskRoom.Known` (made public, with no change in behaviour), and then `ConversationState.Message`. A step uses `Rights.ToolsOf`, `PromptBuilder.Build` and the `offered` tool list, the same way `Driver.RunOnProviderAsync` does. Tools are served over the endpoint only where the provider has `AcceptsToolServer`. Tokens are counted as `Spending.Uncached` plus output, weighted by `Spending.Weighted`, which is how budgets count them. A missing answer, a time limit, an exception, a provider that ends without finishing and the provider's limit all give `blocked`, and the limit also stops the run. - On the refusal: `SALON_STEP` is set by the Claude Code adapter for every harness it starts, and so for any shell the agent opens. `Processes.ShellStartInfo` sets it for the build, test, check and look commands, after the existing code strips inherited `SALON_*` variables. `EvalCommand` checks for it before reading or writing anything. The check reads the environment through an injected function, so a test can set the mark either way. Tests cover the mark on the harness (`ProviderTests` with `StubClaude`), on the commands salon runs (`StepMarkTests`, tier process) and the refusal itself (`EvalCommandTests`). - Ticking SAL-PL-20c whole is justified: both commands, the three kinds of probe, the estimate, the cap, resuming, `pin`, the refusal, the cases beside the build, the `design.md` text (what the estimate rests on, that a resumed run's saved tokens do not count, which tools are passed over) and the README are all present. - I ran these tests and all passed: `StepMarkTests` (process tier), `ProviderTests` of ClaudeCode (process tier), `EvalCommandTests`, all of `Salon.Eval.Tests`, and `TestTierTests`. I did not check a published install of `salon` (slow tier). That the cases are copied beside the build rests on `None CopyToOutputDirectory` items flowing to the projects that reference `Salon.Eval`, which the test in `Salon.Host.Tests` confirms for an ordinary build. | 161672 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,412 tests passed

## Tool calls

- implement attempt 1: `build` 5, `test` 4, `plan_step` 1
- review attempt 1: `test` 1

## Session compressions

- implement attempt 1: 2

## Friction

- review finding: review attempt 1: passed with findings: "- Minor: `src/Salon.Eval/Cases/README.md` says `salon eval probes` runs "the four kinds of probe" (owner, desk, author, verify), but `design.md` and the plan say there are three kinds, with owner and desk both being a turn of a conversation. Both are true in their own terms, but it would read better as "four kinds of case". - Minor: in `docs/salon/design.md`, the `Salon.Cli` row of the project table still lists only `salon task`, `salon serve` and `salon status`. That row was already incomplete, so this is not a fault of this change, but `salon eval` is not added to it. - I checked these points and found them sound. The probe builds its texts with the product's own functions. A turn uses `Owner.Standing` and `Owner.Opening`, or `Desk.Standing` with `DeskRoom.Known` (made public, with no change in behaviour), and then `ConversationState.Message`. A step uses `Rights.ToolsOf`, `PromptBuilder.Build` and the `offered` tool list, the same way `Driver.RunOnProviderAsync` does. Tools are served over the endpoint only where the provider has `AcceptsToolServer`. Tokens are counted as `Spending.Uncached` plus output, weighted by `Spending.Weighted`, which is how budgets count them. A missing answer, a time limit, an exception, a provider that ends without finishing and the provider's limit all give `blocked`, and the limit also stops the run. - On the refusal: `SALON_STEP` is set by the Claude Code adapter for every harness it starts, and so for any shell the agent opens. `Processes.ShellStartInfo` sets it for the build, test, check and look commands, after the existing code strips inherited `SALON_*` variables. `EvalCommand` checks for it before reading or writing anything. The check reads the environment through an injected function, so a test can set the mark either way. Tests cover the mark on the harness (`ProviderTests` with `StubClaude`), on the commands salon runs (`StepMarkTests`, tier process) and the refusal itself (`EvalCommandTests`). - Ticking SAL-PL-20c whole is justified: both commands, the three kinds of probe, the estimate, the cap, resuming, `pin`, the refusal, the cases beside the build, the `design.md` text (what the estimate rests on, that a resumed run's saved tokens do not count, which tools are passed over) and the README are all present. - I ran these tests and all passed: `StepMarkTests` (process tier), `ProviderTests` of ClaudeCode (process tier), `EvalCommandTests`, all of `Salon.Eval.Tests`, and `TestTierTests`. I did not check a published install of `salon` (slow tier). That the cases are copied beside the build rests on `None CopyToOutputDirectory` items flowing to the projects that reference `Salon.Eval`, which the test in `Salon.Host.Tests` confirms for an ordinary build."

## Files reported changed

- `docs/salon/design.md`
- `src/Salon.Cli/EvalCommand.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Cli/Salon.Cli.csproj`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/Git.cs`
- `src/Salon.Eval/Cases/README.md`
- `src/Salon.Eval/PreparedProbe.cs`
- `src/Salon.Eval/ProbeCases.cs`
- `src/Salon.Eval/ProbeRunner.cs`
- `src/Salon.Eval/ProbeTools.cs`
- `src/Salon.Eval/Results.cs`
- `src/Salon.Eval/Salon.Eval.csproj`
- `src/Salon.Providers.Abstractions/StepMark.cs`
- `src/Salon.Providers.ClaudeCode/ClaudeCodeProvider.cs`
- `tests/Salon.Engine.Tests/StepMarkTests.cs`
- `tests/Salon.Eval.Tests/ProbeTests.cs`
- `tests/Salon.Eval.Tests/Salon.Eval.Tests.csproj`
- `tests/Salon.Host.Tests/EvalCommandTests.cs`
- `tests/Salon.Providers.ClaudeCode.Tests/ProviderTests.cs`
- `tests/StubClaude/Program.cs`
