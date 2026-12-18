---
task: 20261218-1535-reviewed
address: SAL-TK-546
workflow: reviewed
stopped: gate
started: 2026-12-18T04:35:17Z
ended: 2026-12-18T05:12:06Z
branch: sal/tk-546
base: ad809ee5db630e3d181a0d16175208c033e998b7
tokens: 404148
by-model: claude-opus-5-5=94103, claude-sonnet-5-5=215942
budget: 0
---

# Task 20261218-1535-reviewed

## Task

> A Specialist is told the revision of each file its sources match, and a step is told the commit its task began at
>
> Seen 2026-12-18 in Nova. NOV-TK-16, the planner of Migration's plan NOV-PR-9, had to record "the commit each
> source was read at". It has file tools and no git, was not told its task's base commit, and asked the person
> to run a PowerShell script that lists every source's last commit. Salon already has what is needed.
>
> Two faults:
>
> 1. `SpecialistSources.LastChanges` (src/Salon.Engine/SpecialistSources.cs) keeps only the sources for which
>    `FileExistsAt(head, source)` holds. A definition's `sources` are patterns, and Migration's is `docs/plan/**`,
>    as manual/server.md's example recommends. A pattern is no file, so nothing is found, `sources.json` stays
>    empty, and every turn tells Migration "`docs/plan/**`: not in this commit." The Specialist text promises
>    "the commit that last changed each source" (`Texts/specialist.md`). Expand each pattern to the files it
>    matches at the head (`ListFilesAt` and `Globs`), and tell the commit that last changed each file. Keep the
>    told text short where a pattern matches many files: for instance the files changed since the last turn by
>    name, and the rest as a count with the newest commit among them, or whatever reads best. Keep what the
>    record carries across turns working for files that come and go under a pattern.
>
> 2. A step's prompt (`PromptBuilder`) does not say the commit its task began at, though the task records it
>    (`baseCommit` in `taskStarted`). Tell each step that commit, in a short line, so a record can name the
>    revision a source was read at without git. Where a step's attempt began at a later commit (a rerun after
>    the branch moved), tell the commit its attempt began at.
>
> Whether a source has moved since it was read stays salon's to judge with `PathsChanged`; neither the person
> nor a step keeps a file of revisions.
>
> Tests, first tier, on the simulated repository: a pattern source matching several files, one changed since the
> last turn; a file added and one deleted under a pattern; a path source as today; the step told its base
> commit, and the later commit on a rerun.
>
> Give the wording for `Texts/specialist.md`, manual/server.md (Specialist sources) and any concept in your last
> message where your workflow cannot write it.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I've made both changes: a Specialist is now told revisions for the files its pattern sources match, and each step is told the commit its task began at. The last selected tests (Eval, Specialist, Prompt and text rules, first tier) all passed.  - **Pattern sources:** each matched file is told with the commit that last changed it, including files changed, added or gone since the last turn. Above 20 files, only those are named and the rest are counted, with the newest commit among them. - **Step prompts:** a new "Commits" section names the task's start commit, and the attempt's commit where that is later. - **Interface:** I added `ListFilesUnder` to the repository interface, because `ListFilesAt` doesn't look into subfolders. - **Eval:** the made-up review cases now have a later attempt commit, as real reviews do. The tests that compare them with real prompts now ignore the commit hashes. - **Specialist text:** I added the pattern wording to `Texts/specialist.md`.  I couldn't check this on a live Specialist in Nova. I didn't run the whole first tier, which salon's check will do.  `manual/server.md` needs this wording, which this step can't write:  - **The `sources` row in the definition table:** "Its source documents, as repository paths: a file, a folder, or a pattern such as `docs/plan/**`." - **Under "At each turn" in "A Specialist's conversation":** "A source with `*` or `?` is a pattern. Salon tells the commit that last changed each file it matches at the head, and says which were changed, added or are gone since the last turn that answered. Above 20 files it names only those, and counts the rest with the newest commit among them." - **About steps:** "A step's prompt names the commit its task began at, and the commit its attempt began at where that is later."  I found no concept that needs changing. | 215942 | 2a69b4d5 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Both faults are mended as asked   1. In SpecialistSources.Told, a source with `*` or `?` is now expanded at the head with Globs.LiteralPrefix, the new IRepository.ListFilesUnder and Globs.Matches. Each file it matches goes into the walk as its own source. A file is matched against PathsChanged by name, using a hash set. The pattern key is kept in `now`, so the next turn can tell an added file (the pattern was told before, but the file was not) and a gone file (a key in `before` that the pattern matches but that matches nothing at the head now). An old record that has no pattern key marks nothing as added, so nothing is wrongly marked after an upgrade. Up to 20 files (MostNamed), every file is named. Beyond that, only the files changed, added or gone since the last turn are named, and the rest are given as a count with the newest commit among them, found by the file's place in the log.      2. PromptBuilder adds a `## Commits` section: `This task began at commit X.`, using StartCommit, which bringing the task up to date does not move. Where CurrentBaseCommit differs, it adds `This attempt began at commit Y.` Driver.cs:2626 records StepStarted.BaseCommit = head before the prompt is built at :3165, so the attempt's commit is known when the prompt is made. - note: The tests cover what the task asked   SpecialistToldTests now has a pattern test: it changes one file, deletes one and adds one, and checks the retry before an answer and the turn after it. It also has a test of 30 files where the count's newest commit must leave out the named file: `29 other files` with the 01 commit and not the 02 commit, so it fails on a wrong choice. The path-source tests that were already there still pass. PromptTests covers the task's commit and the later commit on a rerun. The contract suite covers ListFilesUnder. I ran SpecialistToldTests, PromptTests, ReviewCaseTests and AuthorCaseTests (first tier), and the ListFiles contract test on every tier (git and simulated): all passed. - note: Every review step will now name an attempt commit   A review or check step begins after implement's commit, so its prompt always gives both commits, not only on a rerun after the branch moved. That is the commit its worktree holds, so it is the right revision for a record. PreparedProbe now gives review probes a made-up attempt commit (`111…`) to match, and the two Eval tests that compare probe prompts with real ones blank out commit hashes. - follow-up: Contract test name and LastChanges comment are stale   `ListFilesAt_gives_what_is_committed_directly_in_a_folder_…` in SourceControlContractTests now asserts ListFilesUnder too, which lists files at any depth, so its name no longer says what holds. The reflowed summary of `LastChanges` in SpecialistSources.cs has one line much longer than the lines around it. Both are small, and neither is wrong in what it does. - unverified: Manual wording was not applied, and no live run   manual/server.md is outside this workflow's write scope. The author's last message gives wording for it, and it reads correctly against the code: the 20-file limit, and changed, added or gone files named. Nobody has run this on a real Specialist with a `docs/plan/**` source like Nova's. | 188206 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AFF56FF80E521B3A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,515 tests passed

## Tool calls

- implement attempt 1: `read_file` 22, `search_files` 14, `build` 1, `test` 3
- review attempt 1: `read_file` 10, `search_files` 11, `test` 2

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 12 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- note: Both faults are mended as asked   1. In SpecialistSources.Told, a source with `*` or `?` is now expanded at the head with Globs.LiteralPrefix, the new IRepository.ListFilesUnder and Globs.Matches. Each file it matches goes into the walk as its own source. A file is matched against PathsChanged by name, using a hash set. The pattern key is kept in `now`, so the next turn can tell an added file (the pattern was told before, but the file was not) and a gone file (a key in `before` that the pattern matches but that matches nothing at the head now). An old record that has no pattern key marks nothing as added, so nothing is wrongly marked after an upgrade. Up to 20 files (MostNamed), every file is named. Beyond that, only the files changed, added or gone since the last turn are named, and the rest are given as a count with the newest commit among them, found by the file's place in the log.      2. PromptBuilder adds a `## Commits` section: `This task began at commit X.`, using StartCommit, which bringing the task up to date does not move. Where CurrentBaseCommit differs, it adds `This attempt began at commit Y.` Driver.cs:2626 records StepStarted.BaseCommit = head before the prompt is built at :3165, so the attempt's commit is known when the prompt is made. - note: The tests cover what the task asked   SpecialistToldTests now has a pattern test: it changes one file, deletes one and adds one, and checks the retry before an answer and the turn after it. It also has a test of 30 files where the count's newest commit must leave out the named file: `29 other files` with the 01 commit and not the 02 commit, so it fails on a wrong choice. The path-source tests that were already there still pass. PromptTests covers the task's commit and the later commit on a rerun. The contract suite covers ListFilesUnder. I ran SpecialistToldTests, PromptTests, ReviewCaseTests and AuthorCaseTests (first tier), and the ListFiles contract test on every tier (git and simulated): all passed. - note: Every review step will now name an attempt commit   A review or check step begins after implement's commit, so its prompt always gives both commits, not only on a rerun after the branch moved. That is the commit its worktree holds, so it is the right revision for a record. PreparedProbe now gives review probes a made-up attempt commit (`111…`) to match, and the two Eval tests that compare probe prompts with real ones blank out commit hashes. - follow-up: Contract test name and LastChanges comment are stale   `ListFilesAt_gives_what_is_committed_directly_in_a_folder_…` in SourceControlContractTests now asserts ListFilesUnder too, which lists files at any depth, so its name no longer says what holds. The reflowed summary of `LastChanges` in SpecialistSources.cs has one line much longer than the lines around it. Both are small, and neither is wrong in what it does. - unverified: Manual wording was not applied, and no live run   manual/server.md is outside this workflow's write scope. The author's last message gives wording for it, and it reads correctly against the code: the 20-file limit, and changed, added or gone files named. Nobody has run this on a real Specialist with a `docs/plan/**` source like Nova's."

## Files reported changed

- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/SpecialistAgent.cs`
- `src/Salon.Core/Texts/specialist.md`
- `src/Salon.Engine/SpecialistSources.cs`
- `src/Salon.Eval/PreparedProbe.cs`
- `src/Salon.SourceControl.Abstractions/ISourceControl.cs`
- `src/Salon.SourceControl.Git/GitSourceControl.cs`
- `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`
- `tests/Salon.Core.Tests/PromptTests.cs`
- `tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs`
- `tests/Salon.Engine.Tests/SpecialistToldTests.cs`
- `tests/Salon.Eval.Tests/AuthorCaseTests.cs`
- `tests/Salon.Eval.Tests/ReviewCaseTests.cs`
