---
task: 20261227-1307-reviewed
address: SAL-TK-1004
workflow: reviewed
steps: SAL-PL-91k
stopped: reviewed
started: 2026-12-27T02:07:28Z
ended: 2026-12-27T02:29:26Z
branch: sal/tk-1004
base: 16284bff04267df23ca809205d618adacafdd23c
tokens: 292739
by-model: claude-opus-5-6=75432, claude-sonnet-5-6=141875
budget: 0
---

# Task 20261227-1307-reviewed

## Task

> Later steps offer agents tools that read feedback, only in the repository named here. This step builds the naming alone; no agent's tool is touched.
>
> Settled:
> - `FeedbackStore` (`src/Salon.Engine/FeedbackStore.cs`) keeps the repository's key in a file of its own under `feedback/`, beside `last-number`, written and read as that file is: `Locked`, `WriteText`, `ReadText`. A missing file means none is named. One that cannot be read throws `FeedbackException`, and is not read as none. Give the store one member that names, one that takes the name away and one that reads the name: `SAL-PL-91m` will call the last at each tool call. The number folders and `last-number` stay as they are.
> - The store does not know the machine's list. The command checks it. `take <repository>` replaces an earlier name, and `take none` succeeds where none was named. `none` always means the word, never a folder called so.
> - What `salon repos remove` does stays as it is.
>
> Start here:
> - `src/Salon.Cli/Program.cs`: the command table (`["repos", "remove", var keyOrPath]`, `["reach", "on", var outside]`) and the usage text that lists `salon reach on`. `RemoveRepository` shows how a key or a path is told apart, and how one that is not listed is answered (`Fail(SetupFailed, ...)`, naming `salon repos`). Print which repository was named, or that none is. See that a `FeedbackException` ends in a plain message, as `ReachException` does.
> - `src/Salon.Cli/InsideStep.cs`: all that `Open` does not list is refused already, so list nothing there. Add `feedback` to the commands that `Named` gives with their second word, so that the refusal says `salon feedback take`.
> - `src/Salon.UI/Feedback.cs` (`IFeedback`), `src/Salon.Host/Feedback.cs` (`PageFeedback`) and `src/Salon.Mock/MockWorld.Feedback.cs`: the page's seam gains a way to ask whether a repository is named, or which. In `PageFeedback` ask off the circuit, as `ListAsync` does. `IFeedback` has two more implementers in tests, which need the member too: `RecordingFeedback` in `tests/Salon.UI.Tests/FeedbackModalTests.cs` and `StandIn` in `tests/Salon.UI.Tests/FeedbackPageTests.cs`.
> - `src/Salon.UI/Components/FeedbackModal.razor`: a short hint in the form where none is named, and nothing where one is. Ask at each opening, since the command runs while the server is up. The opening was just mended against a lost connection (`_opening`, `OpenWithDraftAsync`, `GiveUp`): neither hold it up nor add a wait to it. Open first, and draw the hint when the answer comes. Where the answer fails, say nothing about it and leave the modal usable.
>
> Documents: `commands.md` gets the two command lines and what naming does, placed as "Reach from away" is. In `docs/salon/concepts/SAL-CN-19-feedback.md` add the named repository: at most one on the machine, named by the person at the machine, whose agents alone may read feedback, and none until then. It says "No agent reads it yet", which stays true after this step.
>
> Tests: `tests/Salon.Engine.Tests/FeedbackTakeTests.cs` copies the `Salon(...)` helper of `tests/Salon.Engine.Tests/ReachTests.cs` (`InProcessSalon.RunAsync`), and for the refusal inside a step the service that `tests/Salon.Host.Tests/StepRefusalTests.cs` passes (`Variables` answering `StepMark.Variable`). Beyond the two tests the line names, show that a key and a path both name the repository, that `none` takes it away, that a refused command leaves the earlier name, and, in `FeedbackModalTests`, that the hint shows only where none is named.
>
> The step's line, as the user approved it: **Name the reading repository.** `salon feedback take <repository>`, a key or path of the machine's list, keeps in the data folder the one repository whose agents read feedback; `salon feedback take none` takes it away. A repository not on the list is refused, and the command is refused inside a task's step (`InsideStep`, as `reach on` is). With none named, the modal says that the feedback stays on this machine. The step updates `commands.md` and the concept. Tests run the command inside the test and catch: an unlisted repository taken; an agent in a step naming a repository.
>
> This is step SAL-PL-91k of the plan in docs/salon/plans/SAL-PL-91-feedback-from-the-page.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I built `salon feedback take <key or path>` and `salon feedback take none` (`SAL-PL-91k`, now ticked). The build passes, and the tests I ran by name pass. No process-tier tests ran, since the change starts no process.  **What changed** - **Store:** `FeedbackStore` keeps the key in `feedback/reading-repository`. It has `NameReadingRepository`, `ForgetReadingRepository` and `ReadingRepository`, which `SAL-PL-91m` will call. A file that can't be read, or holds no key, throws `FeedbackException` rather than reading as none. - **Command:** an unlisted repository is refused and the earlier name stays. Inside a task's step it is refused as `salon feedback take`. A `FeedbackException` already ends in a plain message. - **Modal:** where none is named it says "Stays on this machine" beside Cancel and Send. It opens first and draws the line when the answer arrives; a failed answer draws nothing. I checked it with `look` at 1280 and 390 pixels. The mock world always shows it, since it names no repository. - **Documents:** `commands.md` and the `SAL-CN-19` concept are updated.  **Files the plan doesn't list** - `src/Salon.Engine/RepositoryList.cs`: gained `Find`, so `take` and `repos remove` match a key or path the same way. What `remove` does is unchanged. - `docs/salon/manual/page.md` and `server.md`: they describe the dialog and the files under `feedback/`, so each needed a sentence. - `tests/Salon.UI.Tests/FeedbackModalTests.cs`, `tests/Salon.UI.Tests/FeedbackPageTests.cs` and `tests/Salon.Host.Tests/FeedbackPageTests.cs`: the new interface member, the hint, and the link from the store to the page.  **One thing to know before `SAL-PL-91m`:** the name is stored as a key, and `salon repos remove` leaves it, as settled. If you remove a repository and add a different folder with the same name, it gets the same key and so becomes the reading repository. I've put this in the report as a follow-up. | 141875 | 45e206e3 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: layout.md does not name the dialog's new line   docs/salon/styles/layout.md:22-27 lists what the feedback dialog holds and what stands in its foot ("Discard draft" at the start). "Stays on this machine" now stands in the foot too, between "Discard draft" and Cancel, and only where no repository is named. page.md and commands.md say it; layout.md does not. A clause there would keep the list whole. SAL-PL-91's later steps change the same dialog and could add it. - follow-up: A reused key passes the reading name to another folder   FeedbackStore keeps only the key, and `salon repos remove` leaves the name, both as the task settled. RepositoryList.KeyFor gives a freed key again: remove the named repository, add another folder of the same name, and that one is the reading repository without the person naming it. Nothing reads feedback yet, so nothing is exposed now. SAL-PL-91m should settle it before it offers the tools, for example by keeping the path beside the key or by having the removal say that the name stays. | 150864 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `024CB82E181AB89B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,773 tests passed

## Tool calls

- implement attempt 1: `read_file` 23, `search_files` 17, `list_files` 1, `build` 3, `test` 2, `look` 2, `plan_step` 1
- review attempt 1: `read_file` 10, `search_files` 8, `build` 1, `test` 1, `look` 2

## Friction

- waited: 9 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: layout.md does not name the dialog's new line   docs/salon/styles/layout.md:22-27 lists what the feedback dialog holds and what stands in its foot ("Discard draft" at the start). "Stays on this machine" now stands in the foot too, between "Discard draft" and Cancel, and only where no repository is named. page.md and commands.md say it; layout.md does not. A clause there would keep the list whole. SAL-PL-91's later steps change the same dialog and could add it. - follow-up: A reused key passes the reading name to another folder   FeedbackStore keeps only the key, and `salon repos remove` leaves the name, both as the task settled. RepositoryList.KeyFor gives a freed key again: remove the named repository, add another folder of the same name, and that one is the reading repository without the person naming it. Nothing reads feedback yet, so nothing is exposed now. SAL-PL-91m should settle it before it offers the tools, for example by keeping the path beside the key or by having the removal say that the name stays."

## Files reported changed

- `docs/salon/concepts/SAL-CN-19-feedback.md`
- `docs/salon/manual/commands.md`
- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `src/Salon.Cli/InsideStep.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Engine/FeedbackStore.cs`
- `src/Salon.Engine/RepositoryList.cs`
- `src/Salon.Host/Feedback.cs`
- `src/Salon.Mock/MockWorld.Feedback.cs`
- `src/Salon.UI/Components/FeedbackModal.razor`
- `src/Salon.UI/Feedback.cs`
- `tests/Salon.Engine.Tests/FeedbackTakeTests.cs`
- `tests/Salon.Host.Tests/FeedbackPageTests.cs`
- `tests/Salon.UI.Tests/FeedbackModalTests.cs`
- `tests/Salon.UI.Tests/FeedbackPageTests.cs`
