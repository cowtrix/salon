---
task: 20261228-1318-dispatch-5879c8de
address: SAL-TK-1080
workflow: docs
stopped: gate
started: 2026-12-28T02:18:49Z
ended: 2026-12-28T02:25:43Z
branch: sal/tk-1080
base: 17b7b5d5a646f4c17a04c9b1792753e5b350213e
tokens: 557544
by-model: claude-opus-5-6=165215, claude-sonnet-5-6=227114
budget: 0
---

# Task 20261228-1318-dispatch-5879c8de

## Task

> Write one new document, `docs/salon/manual/plugins/evidence.md`, and correct what is out of date in `docs/salon/manual/plugins/design.md`. Change no other file.
>
> Why: `design.md` proposes composing salon from plugins, so that a change costs in proportion to the capabilities it affects. The folder has no record of what enforces salon's boundaries today, which inputs its checks and suites really read, or what verification costs. Work on that design needs those facts in one short place.
>
> Follow the documentation style in `AGENTS.md`. Keep the new document to about 150 lines. Give each finding one of three marks: established (read in the code, with its path), measured (with its source, date and sample) or proposed. Everything below was found by reading files and event logs; no build or test was run for it. Verify each claim against the checkout before you write it, name files and types rather than line numbers, and correct or leave out what does not hold. Do not recommend relying on narrower verification: the document records evidence and does not decide.
>
> PART 1. `evidence.md`, with three sections.
>
> A. What enforces each boundary, and what it does not see. A short table: the boundary, what enforces it, the known gap.
> - `Salon.Core` stays pure: `tests/Salon.Core.Tests/ArchitectureTests.cs` with `ForbiddenApiScanner.cs`, a hand-kept list of forbidden types and members read from assembly metadata. The list lacks, for example, `Environment.CurrentDirectory`, `Environment.GetFolderPath`, `Console`, `Thread.Sleep`, `FileSystemWatcher` and `RandomNumberGenerator`. A text search of `src/Salon.Core` found no use of these, so this is a gap in the guard and not a breach.
> - Registered things are made only at their registration: `tests/Salon.Engine.Tests/RegisteredThingsSourceTests.cs`, by text patterns. Its provider pattern names `ClaudeCodeProvider` and `FakeProvider` and omits `CodexProvider`, which is made in `src/Salon.Providers.Codex/CodexRegistration.cs`. No breach was found. Its own comment says it does not see a `new(...)` whose type is written neither after `new` nor at the declaration.
> - The clock: the same tests look for `TimeProvider.System` and `DateTimeOffset.Now` or `UtcNow`, which is what the invariant in `AGENTS.md` names. `DateTime.UtcNow` is read in several files, among them `src/Salon.Engine/Folders.cs`, `BrowserProfile.cs`, `TaskArchive.cs` and `TaskListing.cs`, `src/Salon.SourceControl.Git/GitProcess.cs` and `src/Salon.Cli/TaskLauncher.cs`; `Environment.TickCount64` in `src/Salon.Host/FolderTaskFeed.cs`; `Stopwatch` in many. These are outside the rule as written, so do not call them breaches.
> - Provider names stay in the adapter and its registration: `tests/Salon.Engine.Tests/ConversationArchitectureTests.cs`. Names come from the shipped registrations, except a hand-kept `ProductNames` dictionary.
> - Process starts in the engine: `tests/Salon.Engine.Tests/ProcessSourceTests.cs`, with a hand-kept list of allowed files.
> - Say whether any Roslyn analyser or banned-API list is configured in the project, props and targets files. None was found.
>
> B. Hidden inputs of the checks and the suites.
> - `docs/salon/salon.json` tells `test` to ignore several documentation paths, so a change to those alone may skip `test` or carry an earlier pass. But `Every_path_it_names_is_in_the_repository` in `tests/Salon.Core.Tests/AgentsFileTests.cs` asserts that each path named in `AGENTS.md` exists, and several of those are ignored paths, such as `docs/salon/plans/test_tiers_plan.md`, `docs/salon/design.md` and `docs/salon/catalogue.json`. Moving or deleting one could therefore pass and fail at a later full run. No recorded case of this was found; say so.
> - Project references do not show every input of a suite. Tests in the Core, Engine, Host and UI test projects read source text across the repository, for example the ones in section A. `PromptTests` in `Salon.Core.Tests` reads `src/Salon.Engine/Templates`, and `DocsWorkflowTests` reads the real `docs/salon/salon.json`. Choosing suites by project reference alone would miss failures in these.
> - How many of the 8 test projects reach each `src` project by project reference, worked out by hand from the project files, so check it again: Core 8; Providers.Abstractions 6; SourceControl.Abstractions 5; Engine, UI, Mock, Tools.Mcp, Providers.ClaudeCode, Providers.Codex, SourceControl.Git and SourceControl.Simulated 4 each; Host, Cli, Eval and Providers.Fake 3 each; Launcher 1, as a build-order reference only. `Salon.Cli` is the hub, because the Engine, Eval and Host test projects reference it.
>
> C. What verification costs. The source is the `checkResult` events in `docs/salon/tasks/20261228-*/events.jsonl`, fields `name`, `exitCode`, `processorMs` and `peakMemoryMb`, as the logs stood on 28 December 2026.
> - `build`, 35 passing runs: median 306 processor seconds, range 262 to 399.
> - `test`, 30 passing runs: median 898 processor seconds, range 746 to 1,151. Four further runs of `test` failed and are left out.
> - `test` is run after `build` and its command may build again. How much of its cost is building is not known: say so, and do not subtract one figure from the other.
> - One passing `test` run, in `20261228-1058-assembled`, printed these durations: Engine 85 s, UI 55 s, Host 29 s, Eval 9 s, Core 4 s, and under 1 s each for the two provider suites and Tools.Mcp. These are elapsed times of suites that may overlap on a loaded machine, not processor time, and are one run.
> - `design.md` already holds medians for 25 and 27 December. Point to them rather than copy them. The rise may come from more tests or a busier machine; no cause was established.
> - Not measured: processor time by suite, the building share of `test`, and any failure that a narrower choice would have missed.
> If you recount and later logs change the figures, give your own figures with the sample and the time you read them.
>
> PART 2. `design.md`. Keep its structure and proposals, and edit only these.
> - "When a Specialist needs a turn" proposes separating one observation of the repository from the rules that decide who needs a turn. SAL-TK-1051 has since landed that: read `docs/salon/tasks/20261227-2347-assembled/summary.md`, `src/Salon.Core/SpecialistObservationRules.cs` and the type `SpecialistObservations`. Say briefly what landed and what of the section is still only proposed. If you quote its figures, say that they are counts of git calls and allocated bytes for one quiet look on the simulated repository, reported by the task, and not a saving in processor time.
> - "Measure the server first": say that the server figures there were taken before that change, and that no later measurement of the running server was found, if you find none.
> - Add one link to `evidence.md` where the design first relies on today's enforcement or costs.
>
> Done when: every claim in `evidence.md` carries its mark and source; each named path exists; `design.md` no longer presents landed work as still to do; and only these two files changed.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| write | 1 | claude-sonnet-5-6 (high) | passed: I wrote `docs/salon/manual/plugins/evidence.md` and updated `design.md` in the same folder. No other files changed, and I ran no build or test.  **`evidence.md`** (about 155 lines) covers your three sections: boundary gaps, hidden inputs of the checks and suites, and verification costs. Findings are marked established or measured; it proposes nothing and doesn't recommend narrower verification.  **`design.md`** has three edits: - **Specialist turns:** it now says what SAL-TK-1051 landed and quotes that task's figures as counts, not a processor-time saving. It keeps the single decision function and waking on change as proposed. - **Server figures:** it says they were taken before SAL-TK-1051, and that I found no later measurement of the running server. - **Link:** "What costs us today" now links to `evidence.md`.  Your claims held up against the code, and I recounted the project-reference numbers from the project files. The suite durations match the SAL-TK-1073 log. Two additions to what you gave me: - The forbidden-API scanner also guards `Salon.UI` and `Salon.Mock`. - `Directory.Packages.props` lists a `Microsoft.CodeAnalysis.CSharp` version that no project uses.  **Not verified:** - **Processor figures:** the `build` and `test` medians are yours. git ignores the event logs, so they aren't in this checkout, and `evidence.md` says they weren't recounted. - **SAL-TK-1051 figures:** these are as that task reported them, and its reviewer didn't reproduce them either.  **Possible follow-up:** the construction scan in `RegisteredThingsSourceTests.cs` leaves out `CodexProvider`. Nothing breaks the rule today. | 227114 | faf26993 |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: The 28 December build and test medians were not recounted   The table under "Processor time of a check" in evidence.md (`build`: 35 runs, median 306, 262 to 399; `test`: 30 runs, median 898, 746 to 1,151; four failed runs left out) repeats the task's figures. `docs/salon/.gitignore` keeps `events.jsonl` out of the checkout, and `read_log` gives no `processorMs`, so neither the author nor I could recount them. The document says so. To check, in the main checkout take the `checkResult` events of `docs/salon/tasks/20261228-*/events.jsonl`, keep those with `exitCode` 0, group by `name` and take the median and range of `processorMs` / 1000. Expect the figures above for the logs as they stood when the task was written; tasks that ended later on 28 December will add runs. - follow-up: evidence.md: CodexProvider is also made in a test   In "One provider is outside the construction scan", evidence.md says of `CodexProvider` that "no other construction of it was found". That holds for `src`, which is all the scan reads. `tests/Salon.Providers.Codex.Tests/CodexContractTests.cs` also makes one (`new CodexProvider(stub)`), which breaks no rule. "No other construction of it was found in `src`" would be exact. - follow-up: The manual's index does not list evidence.md   The table "The manual" in `docs/salon/README.md` has a row for `manual/plugins/design.md` and none for `manual/plugins/evidence.md`. This task allowed only the two files under `manual/plugins/`, so the row could not be added here. Until it is, the new document is reached only by the link in design.md. | 330430 |  |

## Texts that judged

- review attempt 1: role `F8F8C9B6EB895510`, templates `FF0C2B128DD70566`

## Tool calls

- write attempt 1: `list_files` 4, `read_file` 24, `search_files` 28, `read_log` 2, 1 refused
- review attempt 1: `read_file` 17, `search_files` 29, `list_files` 2, `read_log` 4

## Session compressions

- write attempt 1: 1

## Friction

- refused: write attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- review finding: review attempt 1: passed with findings: "- unverified: The 28 December build and test medians were not recounted   The table under "Processor time of a check" in evidence.md (`build`: 35 runs, median 306, 262 to 399; `test`: 30 runs, median 898, 746 to 1,151; four failed runs left out) repeats the task's figures. `docs/salon/.gitignore` keeps `events.jsonl` out of the checkout, and `read_log` gives no `processorMs`, so neither the author nor I could recount them. The document says so. To check, in the main checkout take the `checkResult` events of `docs/salon/tasks/20261228-*/events.jsonl`, keep those with `exitCode` 0, group by `name` and take the median and range of `processorMs` / 1000. Expect the figures above for the logs as they stood when the task was written; tasks that ended later on 28 December will add runs. - follow-up: evidence.md: CodexProvider is also made in a test   In "One provider is outside the construction scan", evidence.md says of `CodexProvider` that "no other construction of it was found". That holds for `src`, which is all the scan reads. `tests/Salon.Providers.Codex.Tests/CodexContractTests.cs` also makes one (`new CodexProvider(stub)`), which breaks no rule. "No other construction of it was found in `src`" would be exact. - follow-up: The manual's index does not list evidence.md   The table "The manual" in `docs/salon/README.md` has a row for `manual/plugins/design.md` and none for `manual/plugins/evidence.md`. This task allowed only the two files under `manual/plugins/`, so the row could not be added here. Until it is, the new document is reached only by the link in design.md."

## Files reported changed

- `docs/salon/manual/plugins/design.md`
- `docs/salon/manual/plugins/evidence.md`
