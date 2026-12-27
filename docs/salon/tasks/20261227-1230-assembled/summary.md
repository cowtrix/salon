---
task: 20261227-1230-assembled
address: SAL-TK-1000
workflow: assembled
stopped: gate
started: 2026-12-27T01:30:31Z
ended: 2026-12-27T01:55:29Z
branch: sal/tk-1000
base: 8158ceba3e01f375e70e90cbd4277bd5d2882710
tokens: 676168
by-model: claude-opus-5-6=144678, claude-sonnet-5-6=386812
budget: 0
---

# Task 20261227-1230-assembled

## Task

> Where a `human` step waits on the person, salon says whether the build now running holds the work that the step is to try.
>
> **Why**
>
> Under a new rule for plans, a trial of the work goes in a `human` step after the gate that lands it, and the person tries it on the installed build. Merged is not installed. `docs/salon/concepts/SAL-CN-7-plan.md`, under "Human steps and landing", says so of a mended step: "Merged is not installed: nothing says that the build the person runs holds the mend." A person who tries the old build may record a failure of work that they never ran.
>
> **What is wanted**
>
> 1. On a `human` step or part that waits on the person (`PlanStepView.YourTurn`), the page says in one short line either that the running build holds the work, or that it does not and an install is needed. It names the build. On the page, the running build is the one the server runs. That another build is installed and the server must be started again is told already (`OlderServer` in `src/Salon.UI/IMachineFeed.cs`), so do not tell it a second time.
> 2. `salon plan show` says the same beneath such a step, for the build that runs the command.
> 3. The work is:
>    - the landing commit of each gate of its own plan that the step comes after, directly or through other steps, as the plan's log records them, leaving out landings that were reverted;
>    - and, where the step's standing failure is mended, the mend's commit (`StepMended.Commit`).
>    The build holds the work only where it holds all of these.
> 4. Salon says nothing where it cannot tell or where the question has no meaning:
>    - the build's commit is not a commit of the plan's repository, which is so for every project but salon itself;
>    - the build is of the source tree (`SalonHome.Dev`), which may hold changes that are not committed;
>    - the step comes after no landed gate and has no mend;
>    - git fails, or a commit is missing.
>    Not known is never told as "does not hold".
>
> **What is there**
>
> - `Program.Version` in `src/Salon.Cli/Program.cs` is the first twelve characters of the commit an installed build was made from. The whole hash is in the file `complete` of the version's folder (`SalonHome.CompleteMarker`, written in `src/Salon.Cli/Installer.cs`). An install is built from an exported archive without git, so do not rely on `Program.Revision` for an installed build.
> - `Program.Served` makes the `ServedBuild` that `src/Salon.Host/MachineFeed.cs` uses.
> - `LandedWork` in `src/Salon.Engine/LandedWork.cs` judges whether a commit's work is in a tip, squashes included. `Judge` does it for many commits in a few questions and gives null for not known.
> - `src/Salon.Host/FolderTaskFeed.cs` makes the page's `PlanView` (`src/Salon.Core/PlanView.cs`), and `src/Salon.UI/Components/PlanCommands.razor` draws what is a step's own. `src/Salon.Cli/PlanCheck.cs` writes `salon plan show`.
>
> **Limits**
>
> - It only tells. It blocks neither Complete step, Fail step nor Drop step, and adds no install button.
> - It adds no git question that a quiet refresh of the feed repeats, and none that grows with the number of ended plans or tasks. A running build's commit never changes, so an answer may be kept for a step until its landings or its mend change.
> - `Salon.Core` and `Salon.UI` start no process and read no file for this.
>
> **Tests** catch:
>
> - a step whose landing is behind the build's commit and is told as missing, and one landed after it and told as held;
> - a landing made as a squash;
> - a step whose plan landing the build holds and whose mend it does not;
> - a reverted landing still counted;
> - a repository that does not have the build's commit, and a source-tree build, each saying nothing;
> - a git failure told as "does not hold";
> - a quiet refresh that asks git again.
>
> **Documents**
>
> Replace the sentence quoted above in SAL-CN-7 with what now holds. `docs/salon/manual/page.md` and `docs/salon/manual/server.md` say what the line means and when there is none, each only where it already describes `human` steps or `salon plan show`.
>
> It is done when the tests above pass, the build and checks pass, and the account quotes the lines that the page and `salon plan show` print. How the line looks on a real page after a real install is for the person to see: report that as `unverified`.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The page and `salon plan show` now say, under a `human` step that's waiting on you, whether the running build holds the work you're meant to try. The build passes, and the new tests and selected plan tests pass. I didn't run the full test suite; the `check` step does that.  **The page** (seen on a made-up mock scene, light and dark), one line below Complete step and Fail step: - `Build 867d7771a2b3 holds this work.` - `Build 867d7771a2b3 lacks this work: install first.`  For a part of a step, the line starts with the part's letter.  **`salon plan show`** (output from the tests): ``` These wait on you.   TST-PL-1c Try it     Build 9c2b7e5af8ed holds this work.   salon plan done TST-PL-1c ``` The other form of the line is `Build <id> lacks this work: install first.`  **What counts as the work:** the landing commit of each gate the step comes after, plus the mend's commit if the step was mended. Nothing is said for a source-tree build, when a commit isn't in the repository, when there's no such work, or when git fails. The line blocks nothing.  **Choices you might want to change:** - **Listing before the plan lands:** `salon plan show` used to list these steps only once the plan had landed, or after a mend. It now also lists a step whose turn has come after an earlier gate's landing, so the line has somewhere to go. This applies in every project. - **Wording:** I used "lacks this work: install first" because "does not hold this work: an install is needed" wrapped onto two lines in the side column. - **Failed git questions:** a definite answer is kept until the step's landings or mend change. A failed question isn't kept, so it's asked again the next time the plan is re-read.  **Not verified:** - **A real install:** I haven't seen the line on a real page after a real install; that's for you to check. - **Start-up wiring:** no test goes through `salon serve` or the `salon plan show` command itself to check that they pick up the installed build's commit. The tests cover the pieces separately. - **Quiet refresh:** the "doesn't ask git again" test calls the shared check twice rather than refreshing the page feed.  I updated SAL-CN-7, `page.md` and `server.md`. `docs/salon/manual/commands.md` also describes `plan show` but the task didn't name it, so I left it and noted it as a follow-up. | 386812 | 9ba0cb8e |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: The build line on an installed server   No test goes through `salon serve` or the `salon plan show` command line, so the path from the installed version's `complete` file to the line is checked only by reading: `Program.Running` reads the whole hash, `ServeAsync` registers `RunningBuild`, and `HostApp` makes `BuildWork` from it. That reads right. To see it, install salon and start the server again, then open a `human` step of a salon plan that waits on you after a landed gate. Expect one line below the toolbar, `Build <12 characters> holds this work.` Then run `salon plan show <plan>` with the same installed build and expect the same line beneath the step. With a build installed from before the landing, expect `Build <12 characters> lacks this work: install first.` in both. - follow-up: commands.md lacks the new lines of plan show   `docs/salon/manual/commands.md`, in the paragraph that begins "`salon plan show` lists each human step with a standing failure", describes what the command lists. It should also say that a step whose turn has come after a landed gate is listed under "These wait on you." before the whole plan has landed, and that the build line stands beneath a step that waits. The task named only SAL-CN-7, page.md and server.md, so the author left it and said so. - follow-up: The quiet-refresh test stops short of the page's feed   `An_answer_is_kept_until_the_work_changes` in `tests/Salon.Engine.Tests/BuildWorkTests.cs` calls `BuildWork.Of` twice and counts the questions. It fails if the kept answer is lost, which is what stops a repeated question today, since `HostApp` makes one `BuildWork` for the life of the server. It would not notice a feed that made a new `BuildWork` for each reading. `FolderTaskFeed` reads a landed plan with a step left to the person again every five seconds, so a count over two such readings, beside `FeedCountsTests`, would hold that too. | 289356 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `024CB82E181AB89B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,769 tests passed

## Tool calls

- implement attempt 1: `search_files` 69, `read_file` 40, `build` 3, `look` 2, `test` 5, `report` 1, 3 refused
- review attempt 1: `read_file` 16, `search_files` 16, `build` 1, `look` 1, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Give a path listed by list_files."
- refused: implement attempt 1: `edit_file` refused 2 times: "Give text that occurs exactly once in this file."
- review finding: review attempt 1: passed with findings: "- unverified: The build line on an installed server   No test goes through `salon serve` or the `salon plan show` command line, so the path from the installed version's `complete` file to the line is checked only by reading: `Program.Running` reads the whole hash, `ServeAsync` registers `RunningBuild`, and `HostApp` makes `BuildWork` from it. That reads right. To see it, install salon and start the server again, then open a `human` step of a salon plan that waits on you after a landed gate. Expect one line below the toolbar, `Build <12 characters> holds this work.` Then run `salon plan show <plan>` with the same installed build and expect the same line beneath the step. With a build installed from before the landing, expect `Build <12 characters> lacks this work: install first.` in both. - follow-up: commands.md lacks the new lines of plan show   `docs/salon/manual/commands.md`, in the paragraph that begins "`salon plan show` lists each human step with a standing failure", describes what the command lists. It should also say that a step whose turn has come after a landed gate is listed under "These wait on you." before the whole plan has landed, and that the build line stands beneath a step that waits. The task named only SAL-CN-7, page.md and server.md, so the author left it and said so. - follow-up: The quiet-refresh test stops short of the page's feed   `An_answer_is_kept_until_the_work_changes` in `tests/Salon.Engine.Tests/BuildWorkTests.cs` calls `BuildWork.Of` twice and counts the questions. It fails if the kept answer is lost, which is what stops a repeated question today, since `HostApp` makes one `BuildWork` for the life of the server. It would not notice a feed that made a new `BuildWork` for each reading. `FolderTaskFeed` reads a landed plan with a step left to the person again every five seconds, so a count over two such readings, beside `FeedCountsTests`, would hold that too."

## Files reported changed

- `docs/salon/concepts/SAL-CN-7-plan.md`
- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Cli/SalonHome.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Core/Plans.cs`
- `src/Salon.Engine/BuildWork.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/BuildWorkTests.cs`
