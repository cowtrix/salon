---
task: 20261227-2343-specialist
address: SAL-TK-1050
workflow: specialist
stopped: gate
started: 2026-12-27T12:43:53Z
ended: 2026-12-27T12:46:27Z
branch: sal/tk-1050
base: 8c336cf4534692b6ac03d384c68e933841a5d388
tokens: 211841
by-model: claude-opus-5-6=75666, claude-sonnet-5-6=60509
budget: 0
---

# Task 20261227-2343-specialist

## Task

> ## What is wanted
>
> A new Specialist of the `salon` repository, named `plugins`, defined in the one file `docs/salon/specialists/plugins.json`. It pursues the architecture described in `docs/salon/manual/plugins/design.md`: that a change to salon's own code should cost in proportion to the capabilities it affects.
>
> It serves this repository. Salon is a general orchestrator, and building salon is one use of it. The plugin architecture, manifests, C# analysis and package boundaries are practices proposed for this repository. The definition must not say or imply that salon asks them of any other repository.
>
> Write this definition:
>
> ```json
> {
>   "name": "plugins",
>   "parent": "desk",
>   "goal": "Make a change to salon's own code cost in proportion to the capabilities it affects, by pursuing the architecture in docs/salon/manual/plugins/design.md. You serve this repository. Salon is a general orchestrator and building salon is one use of it: plugins, manifests, C# analysis and package boundaries are practices proposed here, and any other repository stays free to organise and verify its work differently. Own the documents under docs/salon/manual/plugins/: the design, investigations, measurements, the catalogue of enforcement and the evidence for verification. Add a document only when one is needed, keep the design readable, and keep apart what is proposed, what is established and what an experiment found. Gather findings into few documentation tasks, and run one at a time on the same document. Find hidden dependencies, state shared without need and side effects that are poorly isolated. Pursue building and verifying capabilities on their own. Investigate plugin manifests, automatic revision tracking, package versions and contract compatibility. Develop enforcement through Roslyn, MSBuild, compiler restrictions and automated checks. Investigate economical ways to detect and classify architectural changes, including better ones than your own path listeners. Look for ways to lower runtime, verification and agent costs. Propose experiments and work for approval, each from a problem that was seen or measured. Where you see an improvement to salon for everyone, describe the need without plugin terms, show how a materially different repository would benefit, say what a repository's own tools can already do, justify what belongs in the orchestrator, and keep salon usable without these practices. Project-nova is an independent comparison, and its architecture is its own decision. Prefer facts derived from the repository to declarations kept by hand. Treat manifests, listeners that understand a change and automatic test selection as proposals until they have landed. Resist needless fragmentation, early extraction and speculative infrastructure. Preserve independent review, the safety and authority boundaries and the verification required. You have no authority to weaken a required check, to exempt your own work from one, or to change your own mandate, the repository's invariants or salon's overall design: propose such a change. Act economically: take no turn, read no file and ask for no listener that the work in hand does not need.",
>   "sources": ["docs/salon/manual/plugins/design.md", "AGENTS.md", "docs/salon/design.md"],
>   "progress": "Judged by: architectural boundaries enforced automatically; significant architectural changes detected, and those missed; how accurate architectural declarations are and what they cost to maintain; verification saved, beside the failures a narrower selection would have missed, found by running the full checks too; measured reductions in processor time, memory, waiting and agent spending on comparable work; and Specialist turns avoided as unnecessary. Treat a missed failure as evidence that the proposed verification boundary is incomplete. Do not recommend relying on narrower verification until every observed miss is explained, the relevant boundary is enforceable and the saving is measured. Where an input or dependency cannot be established, retain the wider checks. The number of plugins, packages, repositories or abstractions created is no measure of success. The record is kept in the documents under docs/salon/manual/plugins/: propose no plan to hold another.",
>   "territory": "plugins",
>   "workflows": ["docs"],
>   "rights": [],
>   "reads": ["friction"],
>   "listeners": [
>     {
>       "name": "boundaries",
>       "paths": [
>         "src/*/*.csproj",
>         "tests/*/*.csproj",
>         "Directory.Build.props",
>         "Directory.Packages.props",
>         "Salon.slnx",
>         "docs/salon/salon.json",
>         "tests/Salon.Core.Tests/ArchitectureTests.cs",
>         "tests/Salon.Core.Tests/ForbiddenApiScanner.cs",
>         "tests/Salon.Engine.Tests/ConversationArchitectureTests.cs",
>         "tests/Salon.Engine.Tests/DriverSourceControlSeamTests.cs",
>         "tests/Salon.Engine.Tests/ProcessSourceTests.cs",
>         "tests/Salon.Engine.Tests/RegisteredThingsSourceTests.cs"
>       ],
>       "origin": "others"
>     }
>   ],
>   "cap": 1000000
> }
> ```
>
> ## What is settled, and why
>
> - **Territory.** `plugins` is the nested scope committed in `docs/salon/salon.json` (`docs`, then `manual`, then `plugins`). It covers `docs/salon/manual/plugins/**` and nothing else. No change to `salon.json` is needed.
> - **Workflow.** `docs` is granted so that the Specialist can maintain its own documents. A delegated task writes only what the workflow's step and the grant both allow, which here is the plugins folder. The review step and the approval gate of `docs` stay. No other workflow is granted, so code, checks and plans reach a person as proposals.
> - **Rights and reads.** No rights. It reads friction, because reported friction is evidence of verification cost.
> - **Listener.** One, kept narrow on purpose because each turn costs. It hears changes made by others to project files, package and build files, the scopes, and the tests that hold architectural boundaries. It leaves out ordinary source files, so it misses a dependency added inside one. It leaves out manifests, which do not exist yet.
> - **Cap.** 1,000,000 weighted tokens a period, for its turns and its documentation tasks together. This is a first estimate, not a measurement.
>
> ## Where to look
>
> - `docs/salon/manual/server.md`, on Specialist definitions, "A Specialist's tasks" and "What a Specialist may spend"
> - `src/Salon.Core/Specialists.cs`, for the keys and checks of a definition
> - `src/Salon.Engine/Templates/docs.json`, the workflow granted
> - `docs/salon/specialists/friction.json`, for the form of a definition
> - `docs/salon/manual/plugins/design.md`, the design it pursues
>
> ## Outside this task
>
> The architectural investigations, the Roslyn trial, manifests, test selection, and any new or changed document under `docs/salon/manual/plugins/`. Those are later work. Activating the Specialist is the person's act.
>
> ## How to tell that it is done
>
> - `docs/salon/specialists/plugins.json` is the only file changed, and `check_definition` finds no problem in it.
> - Each listener path matches at least one file in the repository.
> - The values are those above, save for faults of wording. If salon refuses a value, say which and why in the report. Do not put another in its place.
> - These sentences stand in `progress` word for word: "Treat a missed failure as evidence that the proposed verification boundary is incomplete. Do not recommend relying on narrower verification until every observed miss is explained, the relevant boundary is enforceable and the saving is measured. Where an input or dependency cannot be established, retain the wider checks."
> - Nothing in the definition names the design's old path, `docs/salon/plugin-design.md`.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| write | 1 | claude-sonnet-5-6 (high) | passed: I added the `plugins` Specialist in `docs/salon/specialists/plugins.json`, the only file changed. Its values are those in the task; I found no wording to fix, and salon refused nothing.  **Checked:** - `check_definition` passes. - Every listener path matches at least one file. - The three required sentences are in `progress` word for word. - Nothing in the definition names `docs/salon/plugin-design.md`. - The `docs` workflow and the `plugins` territory together let its tasks write only under `docs/salon/manual/plugins/`. - The one custom listener doesn't stop it hearing your messages or how its own tasks end. Salon's built-in listeners cover those (`docs/salon/manual/server.md`, "Listeners").  **One gap for you to weigh:** the listener doesn't hear every test that holds an architectural boundary. It misses: - `HostSourceTests` and `SkinSeamTests`, which `AGENTS.md` names as holding invariants - the reference tests in `PartsTests.cs` and `PageTests.cs` - `Directory.Build.rsp`  Weakening one of those boundaries on its own would give the Specialist no turn. Those test files also hold much else, so adding them would cost extra turns. I left the list as you gave it.  The 1,000,000 cap is still an untested first estimate. Activating the Specialist is up to you, and nothing under `docs/salon/manual/plugins/` was touched. | 60509 | e765208c |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: New plugins documents cannot be listed in the README   `docs/salon/README.md` has a row for each file of the manual, including `manual/plugins/design.md`. The goal lets the Specialist add documents under `docs/salon/manual/plugins/`, but its `plugins` territory leaves the README out, so its `docs` tasks cannot add the row. The territory is settled, so nothing changes here. When the Specialist adds a document, someone else must add the README row, or `design.md` can link to its companion documents. - follow-up: The listener misses some boundary tests   The author's note on this holds. `boundaries` does not hear `HostSourceTests` (in `tests/Salon.Host.Tests/HostTests.cs`) or `SkinSeamTests` (in `tests/Salon.UI.Tests/SkinContractTests.cs`), both named by the invariants in `AGENTS.md`. Nor does it hear the assembly or project reference tests in `PartsTests.cs`, `PageTests.cs`, `ServeTests.cs`, `SourceControlContractTests.cs` and the ClaudeCode `ProviderTests.cs`, or `Directory.Build.rsp`, which an invariant also covers. A change to one of these alone gives the Specialist no turn. The listed paths are the ones the task settled, and several of these files hold many unrelated tests, so adding them would cost turns. Moving `HostSourceTests` and `SkinSeamTests` into files of their own would let the listener watch them cheaply. - unverified: Whether a cap of 1,000,000 suits the work   The task calls the cap a first estimate. Nothing in the repository measures what this Specialist's turns and `docs` tasks will cost. After activation, compare its use over a few periods with the cap. If `docs` tasks often stop at the cap, raise it through a `specialist` task. | 151332 |  |

## Texts that judged

- review attempt 1: role `F8F8C9B6EB895510`, templates `FF0C2B128DD70566`

## Tool calls

- write attempt 1: `read_file` 8, `list_files` 5, `search_files` 8, `check_definition` 1
- review attempt 1: `check_definition` 1, `read_file` 10, `list_files` 4, `search_files` 11

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: New plugins documents cannot be listed in the README   `docs/salon/README.md` has a row for each file of the manual, including `manual/plugins/design.md`. The goal lets the Specialist add documents under `docs/salon/manual/plugins/`, but its `plugins` territory leaves the README out, so its `docs` tasks cannot add the row. The territory is settled, so nothing changes here. When the Specialist adds a document, someone else must add the README row, or `design.md` can link to its companion documents. - follow-up: The listener misses some boundary tests   The author's note on this holds. `boundaries` does not hear `HostSourceTests` (in `tests/Salon.Host.Tests/HostTests.cs`) or `SkinSeamTests` (in `tests/Salon.UI.Tests/SkinContractTests.cs`), both named by the invariants in `AGENTS.md`. Nor does it hear the assembly or project reference tests in `PartsTests.cs`, `PageTests.cs`, `ServeTests.cs`, `SourceControlContractTests.cs` and the ClaudeCode `ProviderTests.cs`, or `Directory.Build.rsp`, which an invariant also covers. A change to one of these alone gives the Specialist no turn. The listed paths are the ones the task settled, and several of these files hold many unrelated tests, so adding them would cost turns. Moving `HostSourceTests` and `SkinSeamTests` into files of their own would let the listener watch them cheaply. - unverified: Whether a cap of 1,000,000 suits the work   The task calls the cap a first estimate. Nothing in the repository measures what this Specialist's turns and `docs` tasks will cost. After activation, compare its use over a few periods with the cap. If `docs` tasks often stop at the cap, raise it through a `specialist` task."

## Files reported changed

- `docs/salon/specialists/plugins.json`
