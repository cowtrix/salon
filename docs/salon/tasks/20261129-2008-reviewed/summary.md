---
task: 20261129-2008-reviewed
address: SAL-TK-60
workflow: reviewed
stopped: gate
started: 2026-11-29T09:08:55Z
ended: 2026-11-29T09:18:06Z
branch: sal/tk-60
base: 1557836ac0b6354151708921a15ca3b96d7c647a
tokens: 532411
budget: 0
---

# Task 20261129-2008-reviewed

## Task

> Build step H1 of section H of docs/salon/plans/desk_and_dogfooding_plan.md (read that section first): the source control contract lists which paths of the main checkout are not committed. Today `IRepository.HasUncommittedChanges()` (src/Salon.SourceControl.Abstractions/ISourceControl.cs) answers only yes or no.
>
> Do:
> 1. In ISourceControl.cs add a member to IRepository, `IReadOnlyList<string> UncommittedPaths()`, with a doc comment in the style of its neighbours: every path of the main checkout that is changed, deleted or new relative to the last commit, relative to the checkout root, forward slashes, sorted ordinally so the answer is the same each time, ignored files not listed, a rename as its two paths, and a path inside a new folder listed as the file, not the folder. It must agree with HasUncommittedChanges: that is true exactly when the list is not empty. Keep HasUncommittedChanges.
> 2. Implement it in src/Salon.SourceControl.Git/GitSourceControl.cs (GitRepository; use `git status --porcelain=v1 -z --untracked-files=all` or equivalent, handle renames and paths with spaces or non-ASCII) and in src/Salon.SourceControl.Simulated/SimulatedRepository.cs (its main checkout's working files against the last commit).
> 3. Add contract tests to the contract's suite (tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs, which both implementations pass): clean checkout is empty; a changed file, a deleted file, a new file in a new folder, a rename, an ignored file left out; sorted; agreement with HasUncommittedChanges; empty again after a commit. Follow how that suite already runs both implementations, including any git-only tier marks it uses.
> 4. Change nothing in the Desk, DeskRoom, McpToolServer, docs, CLAUDE.md or Salon.slnx. Do not edit the test `No_other_project_references_the_contract_yet`.
>
> Run the git-backed tests by selection too, even if they are in the process tier, and say in your account what you ran. Done when `dotnet build` and the tests pass.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `IRepository` now has `UncommittedPaths()`, built in both the git and simulated implementations. `dotnet build` succeeded with 0 warnings and 0 errors.  **Tests run:** - I ran `GitSourceControlTests` (the git-backed contract suite, process tier) and `SimulatedSourceControlTests` by selection. Both pass; that is 222 tests in `Salon.Core.Tests`, which includes the 9 new ones for each implementation. - The same selection also matched `GitSourceControlTests` in `Salon.Engine.Tests`, and those 27 pass too. - I did not run the full first tier or the whole suite.  **Changes:** - **Interface:** `ISourceControl.cs` has the new member with a doc comment in the style of its neighbours. `HasUncommittedChanges` is kept. - **Git:** it runs `git status --porcelain=v1 -z --untracked-files=all --no-renames`, with `core.quotepath=false` to be safe. `-z` leaves paths unquoted, so spaces and non-ASCII come through unchanged. With `--no-renames` a rename shows as a deleted path and a new path, which is the two paths the contract asks for. The result is distinct and sorted ordinally. - **Simulated:** it returns the existing `Store.Changed` for the main checkout against the head commit, which is already sorted ordinally and leaves ignored files out. The existing `HasUncommittedChanges` call uses the same function, so the two agree. - **Tests:** the nine new tests in `SourceControlContractTests.cs` cover the cases you listed. The git and simulated subclasses inherit them. The git one already carries the process tier mark, so I added no marks.  I did not touch the Desk, DeskRoom, McpToolServer, docs, CLAUDE.md, `Salon.slnx` or `No_other_project_references_the_contract_yet`.  One thing I did not check: git's own `HasUncommittedChanges` still uses `--untracked-files=normal`. The two answers agree because a new folder with files in it is non-empty either way. I did not test an exotic case such as a new folder holding only ignored files. | 335263 (290033 cached) | dbdd8367 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Not a fault: the contract tests have no case for a path with spaces or non-ASCII characters. The task only asked the implementation to handle such paths, and it does: `-z` turns off git's quoting, `core.quotepath=false` is set, and GitProcess reads git's output as UTF-8. - Contract (ISourceControl.cs): `UncommittedPaths()` is added beside `HasUncommittedChanges`, which is kept. Its doc comment covers everything asked: changed, deleted and new paths, relative to the checkout root, forward slashes, sorted ordinally, ignored files left out, a rename as two paths, a file in a new folder listed as the file, and agreement with `HasUncommittedChanges`. - Git (GitSourceControl.cs:192): it runs `status --porcelain=v1 -z --untracked-files=all --no-renames`, so a rename, staged or not, comes out as its two paths. Each path is read after the two-letter code and the space (`entry[3..]`). Must does not trim git's output, so a first entry that starts with a space, such as ` M a.txt`, is read correctly. Results are de-duplicated and sorted ordinally. `--untracked-files=normal` (the other method) and `=all` show something in the same cases, so the list is empty exactly when `HasUncommittedChanges` is false. - Simulated (SimulatedRepository.cs:141): it reuses `Store.Changed`, the same call `HasUncommittedChanges` makes, so the two always agree. That call already uses forward slashes, sorts ordinally and leaves out paths the .gitignore covers. - Tests: the nine new cases are in the abstract contract suite, so both implementations run them. The git one inherits the existing `Tier=process` mark. They cover a clean checkout, a changed file, a deleted file, files in a new folder, a rename, ignored files, sorting, agreement with `HasUncommittedChanges`, and an empty list after a commit. - I ran `GitSourceControlTests` and `SimulatedSourceControlTests` by selection, which includes the process-tier git tests: 222 passed, none failed. The build and the full test run reported by Salon both exited with 0. - Nothing was touched outside the four permitted files: no change to the Desk, DeskRoom, McpToolServer, docs, CLAUDE.md, Salon.slnx or `No_other_project_references_the_contract_yet`. | 197148 (158510 cached) |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 1
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.SourceControl.Abstractions/ISourceControl.cs`
- `src/Salon.SourceControl.Git/GitSourceControl.cs`
- `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`
- `tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs`
