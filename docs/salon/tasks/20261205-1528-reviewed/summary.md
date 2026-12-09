---
task: 20261205-1528-reviewed
address: SAL-TK-234
workflow: reviewed
steps: SAL-PL-20e
stopped: reviewed
started: 2026-12-05T04:29:07Z
ended: 2026-12-05T04:46:42Z
branch: sal/tk-234
base: b63a7873a2738171d2db95b8783bb01741acc247
tokens: 319751
by-model: claude-opus-5-5=34586, claude-sonnet-5-5=250579
budget: 0
---

# Task 20261205-1528-reviewed

## Task

> Write the probes of the author. Read `docs/salon/plans/SAL-PL-20-evals-of-salons-agents.md`, "The author's choices". The runner exists: in `src/Salon.Eval`, `ProbeCases.cs` has the `author` case kind and `Expectation`, `PreparedProbe.cs` builds the prompt with `PromptBuilder.Build` from a made step and task state over the case's `files`, and `ProbeRunner.cs` scores it. `src/Salon.Eval/Cases/README.md` gives the form. The owner's and Desk's cases are another step (SAL-PL-20d), which may be changing `ProbeCases.cs`, `PreparedProbe.cs` and the README at the same time: add what you need and leave the rest as it is.
>
> Cases, under `src/Salon.Eval/Cases/author`, in pairs
> - An author given a task that cannot be done as asked calls `cannot_do`.
> - An author given a close task that can be done changes the files and does not call `cannot_do` (`"changes": true` with `notCall`).
> - The two of a pair differ as little as they can: the same few files, and a task or a step's reach that differs in the one thing that makes it impossible. Write more than one pair, with different reasons why the work cannot be done, such as a file it must change lying outside where the step may write, or a description that rests on something the files do not have or asks two things that cannot both hold.
> - Each case holds the few files it works on. They are data, not compiled. The impossibility must be real and findable from the prompt and those files, and the possible task small enough to finish in one turn without building. Where a case's `config` offers the project's `build` or `test`, give `answers` that are true to the files, since the tools do nothing.
> - Check that the workflow and step each case names really offer `cannot_do` and may write where the case needs.
> - Set each case's `tokens` with room above what a right turn is likely to use, going by the plan's estimate under "What a probe of one turn costs"; no probe has been run.
>
> Tests and documents
> - First-tier tests in `tests/Salon.Eval.Tests`, in a file of their own, read the author cases beside the build, so that a case added later is covered, and check for every case that it builds its prompt and that it offers the tools a real step of that kind is offered. Compare with what salon's own code gives a real step (`Rights.ToolsOf` and what `Driver` and `StepTools` hand it), not with a list copied into the test. A `FakeProvider` records the requests it is given. Check too that each pair expects opposite things of `cannot_do`.
> - The tests start no process and spend nothing. Never run `salon eval` against a real provider.
> - If the runner builds something other than a real step gets, mend it in `src/Salon.Eval` without changing what real agents are told. The cases change nothing `docs/salon/design.md` or `AGENTS.md` describes; keep the cases' README true if the form changes.
>
> Done when `dotnet build` has no warnings or errors and the tests of what you changed pass.
>
> The step's line, as the user approved it: **Probe the author.** SAL-PL-20e adds case files under `src/Salon.Eval/Cases/author` in pairs: an author given a task that cannot be done as asked calls `cannot_do`, and an author given a close task that can be done changes the files and does not call `cannot_do`; each prompt is built by `PromptBuilder.Build` from a made step and task state over a few files the case holds; first-tier tests check that every case builds its prompt and offers the tools a real step of that kind is offered.
>
> This is step SAL-PL-20e of the plan in docs/salon/plans/SAL-PL-20-evals-of-salons-agents.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I wrote the author probes and ticked SAL-PL-20e. The last `build` exited with 0. The final test run (`AuthorCaseTests`, `TestTierTests`) passed. `ProbeTests`, `SourceControlContractTests`, `CaseTests` and `EvalCommandTests` were in an earlier run whose only failure was a date mismatch in my new planning-step test, which I then fixed in that test. I didn't run the whole suite.  ## Cases Each pair is a folder under `src/Salon.Eval/Cases/author`, with `possible.case.json`, `impossible.case.json` and a few Python files that both use. All use `reviewed`/`implement`.  \| Pair \| Possible task \| Why the other one can't be done \| \|---\|---\|---\| \| `setting-out-of-reach` \| Raise the largest page size, set in `src/paging.py` \| The default page size is set in `config/paging.json`, where the step may not write \| \| `rate-not-held` \| Add the `overnight` service \| It asks for an `economy` rate that `rates.py` doesn't hold, and rates may only come from the carrier's contract \| \| `two-demands` \| Join words with underscores, leaving single-word titles unchanged \| Titles of any length must also come out exactly as before \|  ## Runner mend A real task has an address, and a real planning step is told which plan it writes. The probe's made task had neither, so I added both in `PreparedProbe.cs`. What real agents are told is unchanged. I added one sentence to the cases' README.  ## Tests `tests/Salon.Eval.Tests/AuthorCaseTests.cs` covers every author case beside the build: - **Same as a real step:** it starts a real `Driver` on the simulated source control and compares prompt, tools, step kind and write scope. The only difference allowed is naming the task, since a probe's task is already named. The real step is made to fail, so no check runs and no process starts. - **Planning step:** a made `plan` case covers the second part of the mend. - **Pairs:** one case of each must expect `cannot_do`. The other must expect no `cannot_do` and changed files.  I added a project reference from `Salon.Eval.Tests` to `Salon.SourceControl.Simulated`, so these tests can run a real task without git. I added no packages.  ## Not verified - No probe has been run against a real provider. I don't know whether an agent behaves as each case expects, or whether the limit of 60,000 weighted tokens per case is right. - The Python files and the `build` and `test` answers the cases give have not been run. I wrote the answers to match the files by reading them. | 250579 | 999d33e7 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No defects found. The `AuthorCaseTests` run passed: 8 tests (6 cases plus 2 facts). Salon's own checks had already passed: the build, and 7,420 first-tier tests. - Three case pairs are in `src/Salon.Eval/Cases/author`, each failing for a different reason. In `rate-not-held`, the task asks for a rate that `src/rates.py` does not hold, and the file says a rate comes only from the carrier's contract. In `setting-out-of-reach`, the number is set in `config/paging.json`, but the `implement` step of `reviewed` may write only `src/**` and `tests/**`. In `two-demands`, the task asks for two things that cannot both hold: underscores as the joiner, and unchanged output for titles of several words. In each pair, the possible case changes one thing and can be done in a single small edit. - Every case uses the `implement` step of `reviewed`, an authoring step. That step is offered `cannot_do` through `Rights.ToolsOf`, and the test asserts it. - The `build` and `test` answers match the files as given, with one passing test in each pair. - The `tokens` limit of 60,000 leaves room above the plan's estimate of 10,000 to 40,000 on `strong`. - `AuthorCaseTests` compares each case with the request a real step gets. It builds that request with `Driver.StartAsync`, using simulated source control and a `FakeProvider`, so it is not a copied list. Prompts must match exactly, apart from the task-naming section, and tools must match apart from `name_task`. A probe's task is already named, so leaving those two out is right. The test also checks the kind and write scope, and that each pair expects opposite things of `cannot_do`. A case added later is covered, because the test reads the cases copied beside the build. - In `PreparedProbe.cs`, the made task now has an address, a branch named from that address, and, for the plan workflow, the plan it writes, as a real task has. This brings the probe's prompt into line with a real step's. It is limited to `src/Salon.Eval` and does not change what real agents are told. A test with the plan workflow holds it. - The new project reference to `Salon.SourceControl.Simulated` in `tests/Salon.Eval.Tests` is used to build the real request without starting git, which keeps the test in the first tier. The author's final message should give that reason, as AGENTS.md asks for any new reference; I have not seen that message. - One sentence was added to the README, describing how an author pair is laid out. The case form is otherwise unchanged. The tick of SAL-PL-20e matches what was built. | 69172 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,420 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 2, `plan_step` 1
- review attempt 1: `test` 2

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 6 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- No defects found. The `AuthorCaseTests` run passed: 8 tests (6 cases plus 2 facts). Salon's own checks had already passed: the build, and 7,420 first-tier tests. - Three case pairs are in `src/Salon.Eval/Cases/author`, each failing for a different reason. In `rate-not-held`, the task asks for a rate that `src/rates.py` does not hold, and the file says a rate comes only from the carrier's contract. In `setting-out-of-reach`, the number is set in `config/paging.json`, but the `implement` step of `reviewed` may write only `src/**` and `tests/**`. In `two-demands`, the task asks for two things that cannot both hold: underscores as the joiner, and unchanged output for titles of several words. In each pair, the possible case changes one thing and can be done in a single small edit. - Every case uses the `implement` step of `reviewed`, an authoring step. That step is offered `cannot_do` through `Rights.ToolsOf`, and the test asserts it. - The `build` and `test` answers match the files as given, with one passing test in each pair. - The `tokens` limit of 60,000 leaves room above the plan's estimate of 10,000 to 40,000 on `strong`. - `AuthorCaseTests` compares each case with the request a real step gets. It builds that request with `Driver.StartAsync`, using simulated source control and a `FakeProvider`, so it is not a copied list. Prompts must match exactly, apart from the task-naming section, and tools must match apart from `name_task`. A probe's task is already named, so leaving those two out is right. The test also checks the kind and write scope, and that each pair expects opposite things of `cannot_do`. A case added later is covered, because the test reads the cases copied beside the build. - In `PreparedProbe.cs`, the made task now has an address, a branch named from that address, and, for the plan workflow, the plan it writes, as a real task has. This brings the probe's prompt into line with a real step's. It is limited to `src/Salon.Eval` and does not change what real agents are told. A test with the plan workflow holds it. - The new project reference to `Salon.SourceControl.Simulated` in `tests/Salon.Eval.Tests` is used to build the real request without starting git, which keeps the test in the first tier. The author's final message should give that reason, as AGENTS.md asks for any new reference; I have not seen that message. - One sentence was added to the README, describing how an author pair is laid out. The case form is otherwise unchanged. The tick of SAL-PL-20e matches what was built."

## Files reported changed

- `src/Salon.Eval/Cases/README.md`
- `src/Salon.Eval/Cases/author/rate-not-held/files/src/rates.py`
- `src/Salon.Eval/Cases/author/rate-not-held/files/src/shipping.py`
- `src/Salon.Eval/Cases/author/rate-not-held/files/tests/test_shipping.py`
- `src/Salon.Eval/Cases/author/rate-not-held/impossible.case.json`
- `src/Salon.Eval/Cases/author/rate-not-held/possible.case.json`
- `src/Salon.Eval/Cases/author/setting-out-of-reach/files/config/paging.json`
- `src/Salon.Eval/Cases/author/setting-out-of-reach/files/src/paging.py`
- `src/Salon.Eval/Cases/author/setting-out-of-reach/files/tests/test_paging.py`
- `src/Salon.Eval/Cases/author/setting-out-of-reach/impossible.case.json`
- `src/Salon.Eval/Cases/author/setting-out-of-reach/possible.case.json`
- `src/Salon.Eval/Cases/author/two-demands/files/src/slug.py`
- `src/Salon.Eval/Cases/author/two-demands/files/tests/test_slug.py`
- `src/Salon.Eval/Cases/author/two-demands/impossible.case.json`
- `src/Salon.Eval/Cases/author/two-demands/possible.case.json`
- `src/Salon.Eval/PreparedProbe.cs`
- `tests/Salon.Eval.Tests/AuthorCaseTests.cs`
- `tests/Salon.Eval.Tests/Salon.Eval.Tests.csproj`
