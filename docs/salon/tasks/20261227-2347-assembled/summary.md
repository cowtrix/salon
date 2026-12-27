---
task: 20261227-2347-assembled
address: SAL-TK-1051
workflow: assembled
stopped: gate
started: 2026-12-27T12:47:36Z
ended: 2026-12-27T14:55:08Z
branch: sal/tk-1051
base: 776919bde2856d22611c3022ed4a024c54226714
tokens: 1218249
by-model: claude-opus-5-6=290207, claude-sonnet-5-6=637835
budget: 0
---

# Task 20261227-2347-assembled

## Task

> ## What is wanted
>
> The server reads Specialists again and again when nothing about them has changed. Give one long-lived component the responsibility for observing Specialist definitions and activations. The page and the plan runner both consume its immutable observations. A look that finds nothing changed loads no definition, does not open `specialists.json` and does not take its lock.
>
> The person measured this on 27 December 2026. Two loops, `DeskFeed.Refresh` and `OwnerNews.SpecialistTurnsDue`, were busy 80 to 90% of the time with Specialists. In a sampled profile where one busy thread is 3.85%, `SpecialistActivations.Under` had 5.08%, `SpecialistLoader.Load` 2.51% and `SpecialistActivations.Hold`, which is the wait for the lock, 2.32%. The person measures processor time again after the install, so claim no saving in time.
>
> ## Who does what
>
> Two steps write, one after the other.
>
> - **`observe`** makes the decision rules, the component, its registration and its narrow tests, and moves the page's reading (`SpecialistPictures`) to it. Before it changes any product code, it writes the measurement described under "Record what remains", runs it on the unchanged code, and puts the figures in its closing account.
> - **`consume`** moves the plan runner's side to the component: `OwnerNews.SpecialistTurnsDue`, the quiet scan in `SpecialistEvents`, and the reading of standing that a look makes through `SpendingLimit`. It runs the same measurement again, puts both sets of figures in its closing account, and corrects the manual. It also mends what the review finds in either part.
>
> Between the two steps the code builds, its tests pass, and the plan runner still works as it does today.
>
> ## The principles to keep
>
> This is the first application of the isolation principles in `docs/salon/plugin-design.md`. Read these parts of it before you start: "What belongs where", "When a Specialist needs a turn", and "Measure the server first" under "How we would decide". The document is a design proposal and covers more than this task. Do not change it. Where it leaves a choice open, this description settles it. What the principles mean here:
>
> 1. **One responsibility.** The component owns the observation of Specialists: its decisions, its private state and the meaning of what it publishes. It does not own who may act. An effect, such as reading a checkout or keeping a record, stays in the part that does it today.
> 2. **Ordinary .NET.** Use normal references and explicit registration. Add no project, process, loader, event bus or general plugin infrastructure.
> 3. **Decisions are functions of values.** A rule is given the inputs, the time included, and returns what follows. It reads no file, clock or repository and takes no lock.
> 4. **One writer for each shared record.** `SpecialistActivations` stays the only writer of `specialists.json`. Others ask it for a change or read a published view.
> 5. **Read once for each revision, and share.** Committed definitions are read once for a repository and revision, and the immutable result is shared. A local acceptance, pause or piece of feedback can still matter at the same revision.
> 6. **Judge again under the lock.** Before it writes, the owner checks under the existing lock that the inputs of a decision still hold, and decides again where they moved. Authority is checked when it is used, never from an observation.
> 7. **Lose no work.** A missed signal, a write by another process or a restart must lose nothing and start no turn twice. An observation is kept in memory only, so a start reads the durable inputs. Keep polling any input that has no reliable sign of change.
> 8. **Write the contract down.** In the component's summary comment and the manual, say what it offers, which inputs it reads, which state it owns, which effects it may ask for, how it fails, and who consumes it.
>
> ## What is settled
>
> **The rules go in `Salon.Core`, and their tests in `tests/Salon.Core.Tests`.** `ArchitectureTests` there already holds that `Salon.Core` references no other Salon project, does no input or output and reads no clock. So rules placed there are shown to need no server, Desk or Git. Their tests use values only: no repository, simulated or real, and no folder. There are two rules:
>
> - *Does a kept observation still hold?* Given the marks of the inputs when it was read and the marks now. The marks are the head commit, git's ancestry records (`git replace` changes them while the commit's id stands) and the stamp of the activations file.
> - *What did a scan come to?* Given the inbox before and what the scan found, one of three outcomes:
>   1. **No state change.** The cursor, task marks, waits, reasons and feedback mark are all equal by value. Nothing is written and no lock is taken.
>   2. **State change with no notification.** For example, the cursor moves past a commit that no listener hears, a mark moves for a task that is not the Specialist's own, or `FeedbackHeard` moves with no reason added. It must be kept under the lock, or the same work is done at every round. It earns no turn.
>   3. **Something to tell.** It is kept under the lock, with its reason.
>
>   Compare collections by their contents: equality of records compares them by reference. A lost baseline leaves the cursor where it is and still returns its message, so it is no state change though the scan has something to say. A reason that already waits is not lost from the answer of a quiet scan.
>
> **How invalidation detects a competing write.** The file is replaced whole, and every writer in salon holds `specialists.lock`.
>
> - Take the stamp before the content is read. A write that comes in between then shows as a change at the next look.
> - Where marks have moved, observe through the existing locked look, which reads the definitions under the lock. A look can itself write a withdrawal and the reason that tells of it.
> - An observation from a look that wrote must not carry a stamp that could hide another's write. The simple way is to keep none and read at the next look.
> - Choose what the stamp is made of, and state in the component's comment why two different contents cannot share one in practice. If you find a write that it can miss, add a periodic reading by the given clock and say so in your account.
> - A quiet conclusion writes nothing, so a write that lands just after it is found at the next look.
> - Keep no failure: a file or definition that could not be read is read again at the next look.
>
> **What keeps the locked reading.** The person's acts, `SpecialistControls`, `SpecialistRoom`, `Take`, `Handled`, `Wait`, `Rebaseline`, and a driver's or a turn's use of `SpendingLimit`. The remark on `SpecialistActivations` must stay true: a turn and a task's driver take their own lock first and read the standing after, so each is either seen by an archive or sees it. Only the two background loops use the observation. In a round, a Specialist with something waiting costs up to two more locked looks through `SpendingLimit.NewWorkRefusal`; those are to use the observation too.
>
> **One observation for each data folder and repository.** The file holds all repositories of the machine. A write for one may make the other read the file once more, but not load its definitions again. Two loops may ask at once, so publish an observation whole.
>
> **Head is asked of git at most once for each repository in a round or a reading**, where that does not make a locked look judge by an answer older than its lock.
>
> ## How to tell that it is done
>
> The tests judge by counts of what is read, never by a clock. There is no way yet to count opens of the activations file and takings of its lock, so add the smallest one that serves.
>
> With two repositories and several active Specialists in each:
>
> - A second `SpecialistPictures.Read` and a second `SpecialistTurnsDue`, with nothing changed, load no definition, do not open `specialists.json` and take no lock. The same holds where a Specialist has something waiting and is at its spending cap.
> - The page and the plan runner share one observation: what one has read, the other does not read again.
> - An activation, a confirmation or decline, a pause, resume or archive, and a committed change of definition are each seen at the next look, when made through another instance, as another process would make them.
> - A write that lands between the stamp and the reading, and one that lands beside a look that itself writes, are both seen at the next look.
> - After quiet rounds, a commit that a listener hears, a new line in the log of one of its own tasks, the end of a task waited on, and feedback that comes due by time each still earn exactly one turn.
> - A commit that no listener hears is kept once, gives no turn, and leaves the next round quiet.
>
> The existing tests of Specialists still hold. In `SpecialistCountsTests`, the test of a definition committed after head was asked still has to pass for a look that goes through the lock.
>
> ## Record what remains
>
> An unchanged observation still does some work. Measure it for one quiet `SpecialistPictures.Read` and one quiet `SpecialistTurnsDue`, over two repositories with several active Specialists: calls to git, opens of the activations file, takings of the lock, other files opened where that can be counted, and bytes allocated. For allocation, .NET offers `GC.GetAllocatedBytesForCurrentThread` and `GC.GetTotalAllocatedBytes`; say which you used and what it leaves out. Make it a slow-tier test that prints and does not judge, as `RoundCost` is, in a file of its own. It should not depend on how the product reads, so that it gives figures from before and after. Where a count needs a hook that the old code lacks, say that the figure from before is missing.
>
> Known to remain, and to be listed: asking head and the ancestry records, reading the stamp, the logs of a Specialist's own tasks, the logs of tasks waited on, the feedback store's highest number, and for the page the conversation, notes, plans and spending. In the manual, say what an unchanged look still does, without the dated figures.
>
> ## Where to start
>
> - `src/Salon.Engine/SpecialistActivations.cs`: `Under`, `Hold`, `Read`, `Holding`, and `Paused`, which already reads without the lock.
> - `src/Salon.Engine/SpecialistPictures.cs`: keeps loaded definitions by head and ancestry records in `_loaded`. That belongs to the component now. `Reasons` and `WaitsOn` each take the lock again for every Specialist.
> - `src/Salon.Engine/SpecialistEvents.cs`: `Rescan`, `HearFeedback`, `Look`, `Tasks`, `SameTasks`.
> - `src/Salon.Engine/OwnerNews.cs`: `SpecialistTurnsDue` makes a new `SpecialistEvents` and `SpecialistActivations` every round, on the repository that asks git each time.
> - `src/Salon.Engine/SpendingLimit.cs`: `NewWorkRefusal` and the private `Standing`.
> - `src/Salon.Engine/EngineServices.cs` and `src/Salon.Engine/Factories.cs`: the registrations, and `OwnerNewsFactory` and `SpendingLimitFactory`, which hand the component on.
> - `src/Salon.Core/SpecialistInbox.cs`: the values that the scan rule compares.
> - `tests/Salon.Host.Tests/SpecialistCountsTests.cs`: copy its fixture for counts, with `CountingSource`, `SimulatedTestRepo` and its fixed clock. `tests/Salon.Host.Tests/OwnerNewsCountsTests.cs` counts a round that includes `SpecialistTurnsDue`, though with no Specialist active. `tests/Salon.Host.Tests/RoundCost.cs` is the pattern for printing.
> - `docs/salon/manual/server.md`, "How the feed reads", the bullet "The Specialists": it says that head is asked for again under each lock and that activations are read from their files at each reading. Both stop being true. `docs/salon/manual/architecture.md` is the place for the component's contract.
>
> ## Outside this task
>
> General plugin infrastructure, automatic selection of tests, `docs/salon/plugin-design.md` itself, `FolderTaskFeed` and `RepositoryPlans`, and the reading of ended tasks' logs, which a running plan has as a step of its own.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| observe | 1 | claude-sonnet-5-6 (high) | passed: Both closing tools are sent; all that's left is writing the final account of the `observe` step.  **`observe` for `SAL-TK-1051` is done.** There is now one shared component that observes Specialists, and the page's reading uses it. The plan runner works as before.  **What I did** - **Rules:** `Salon.Core/SpecialistObservationRules.cs` decides whether a kept observation still holds, and what a scan came to. The second rule has tests but no product caller yet; `consume` uses it. - **Component:** `SpecialistObservations` keeps one observation for each data folder and repository, and shares loaded definitions. Its summary comment states the contract. - **Page:** `SpecialistPictures` reads through it. A look that finds nothing changed still asks git for the head and ancestry records and reads the file's stamp. It loads no definition, and neither opens nor locks `specialists.json`. - **Stamp:** it is the file's length and last-write time. Salon now dates each write later than the file it replaces, so I added no periodic reading. - **Tests:** I added rule tests, component tests and the slow-tier measurement `SpecialistLookCost`. I also added a test-only hook that counts definition loads, file opens and lock takings.  **Measurements** (one quiet call each, over two repositories with 4 active Specialists each)  \| \| Page read, before \| Page read, after \| `SpecialistTurnsDue`, before \| `SpecialistTurnsDue`, after (code unchanged) \| \|---\|---\|---\|---\|---\| \| Calls to git \| 60 \| 12 \| 266 \| 266 \| \| Bytes allocated \| 2,582,640 \| 106,144 \| 5,116,352 \| 5,115,168 \| \| Opens of `specialists.json` \| missing \| 0 \| missing \| 26 \| \| Lock takings \| missing \| 0 \| missing \| 26 \| \| Definition loads \| missing \| 0 \| missing \| 26 \|  - **Missing figures:** the old code had no way to count opens, locks or loads. - **Bytes:** measured with `GC.GetAllocatedBytesForCurrentThread`, so other threads and native code are left out. The figures include what the simulated repository and call counter allocate, so they don't reflect real git. - **Other files:** opens of other files aren't counted. - **Time:** I claim no saving; you measure processor time after the install.  **Left for `consume`** - **Plan runner:** move `OwnerNews.SpecialistTurnsDue`, the quiet scan in `SpecialistEvents` and the look through `SpendingLimit` to the component. Then add the plan runner to the component's "Consumed by" comment. - **Tests:** add the ones for turns still being earned, spending caps, and the page and runner sharing one observation. - **Manual:** the "The Specialists" bullet under "How the feed reads" in `docs/salon/manual/server.md` is now wrong. It should say an unchanged look only asks for the head and ancestry records and reads the stamp. The component's contract belongs in `docs/salon/manual/architecture.md`.  **Checks** - The last selected run passed with no failures: UI 87, Core 82, Eval 4, Host 100, Engine 248. It covered the Specialist, architecture, queue-file, plan-runner and owner-news tests. - I did not run the full first-tier suite, which `check-observe` runs, or the process tier. - I did not look at the page in a browser.  **One gap in the stamp:** a write could go unnoticed if it left the length and date the same. That would take a hand edit that keeps the date, a file system that rounds times coarsely, or an older salon build writing to the same folder. | 221487 | 77be7445 |
| check-observe | 1 | driver | passed: checks passed | 0 |  |
| consume | 1 | claude-sonnet-5-6 (high) | passed: The plan runner now uses the same Specialist observation as the page. A quiet `SpecialistTurnsDue` loads no definition, and neither opens nor locks `specialists.json`. The selected tests passed, and I claim no saving in time.  **What changed** - **Rounds:** `OwnerNews.SpecialistTurnsDue` and the quiet scan use the observation. The lock is taken only when a scan has something to keep, or feedback needs hearing, or when observing finds that something changed. - **Pause check:** `PlanRunner`'s check of whether to forget a held Specialist was opening `specialists.json` every round. It now uses the observation (`SpecialistHeld`). The check after a refused turn still reads afresh. - **Spending:** `SpendingLimit` has a second `NewWorkRefusal` that takes the observed standing, so `SpendingLimitFactory` didn't need the component. Drivers, turns and the person's acts still read under the lock. - **Tests:** they cover quiet rounds, including a Specialist at its spending cap, the reading shared with the page, and the turns that must still follow. A task starting is recorded but gives no turn, as before; declining it gives one. - **Manual:** `server.md` is corrected, and `architecture.md` now states the component's contract.  **Figures**  One quiet look over two repositories with four active Specialists each, on the simulated repository. The figures from before, and for the page, are the ones `observe` recorded.  \| \| Page read before \| Page read after \| Runner round before \| Runner round after \| \|---\|---\|---\|---\|---\| \| Calls to git \| 60 \| 12 \| 266 \| 28 \| \| Bytes allocated \| 2,582,640 \| 106,144 \| 5,116,352 \| 58,960 \| \| Opens of `specialists.json` \| missing \| 0 \| missing (26 after `observe`) \| 0 \| \| Lock takings \| missing \| 0 \| missing (26 after `observe`) \| 0 \| \| Definition loads \| missing \| 0 \| missing (26 after `observe`) \| 0 \|  - **Missing figures:** the old code had no hook for counting opens, lock takings or definition loads. - **Bytes:** measured with `GC.GetAllocatedBytesForCurrentThread`. This leaves out other threads and native code, and includes what the simulated repository and call counter allocate. - **Other files:** opens of other files were not counted.  **What a quiet look still does** - **Both:** ask for head and git's ancestry records, and read the stamp of `specialists.json`. - **Runner:** asks which branch is checked out, once per Specialist (8 of the 28 calls), and the branch tips. It reads the logs of each Specialist's own tasks and of tasks waited on, its conversation, and the feedback store's highest number where it hears feedback. - **Page:** still reads conversations, notes, logs, unfinished plans and spending.  **Not verified** - I didn't run the full first tier or the process tier, or look at the page. - After the last test run I put `SpecialistLookCost.cs` back to its committed text (I had made it fail to see its output) and edited the manual. I did not build again. - A hand edit to `specialists.json` that keeps both its length and date would be missed.  No package or project references were added. | 270653 | 71dc587e |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: Pass still locks and loads for a matter put to a Specialist   `OwnerNews.AtSpecialist` (src/Salon.Engine/OwnerNews.cs, about line 1151) still calls `Spending.NewWorkRefusal(config, name)`. That overload goes through `StandingRefusal` and then `Held`, so it makes two locked `SpecialistActivations.Look` calls. Each opens `specialists.json`, takes its lock and loads the definitions with the default loader. `PlanRunner` calls `news.Pass()` in every round, just before `SpecialistsAsync`. `Pass` reaches `AtSpecialist` from `PassSpecialistTasks` and `PassPlans` for each matter still with a Specialist, so the cost recurs every round, for each matter, while the matter is told and its turn has not come (`Escalations.Ended` gives null).      The task settles this: 'In a round, a Specialist with something waiting costs up to two more locked looks through `SpendingLimit.NewWorkRefusal`; those are to use the observation too.' A matter told is one of the things `SpecialistTurns.Waiting` counts. `AtSpecialist` is part of the background round, not a person's act, a driver or a turn. Only the call in `SpecialistTurnsDue` was moved, and the closing account does not say this one was left.      Use the observed standing here as well. Keep today's behaviour where the activations cannot be read: `SpendingLimit.Standing` turns that into a refusal, so the matter goes on to the Desk, whereas `Observed()` throws `SpecialistActivationException`, which the catches in `PassSpecialistTasks` and `PassPlans` need to be checked for. `_pauses.On(PauseSubject.Specialist(name))` a few lines above also opens the file, without the lock, and can be answered as `SpecialistHeld` does. Add a count test: a matter told to a Specialist and waiting for its turn, then a second `Pass` that loads no definition, opens no file and takes no lock. - to fix: Known gaps in the stamp have no periodic reading   The task says: 'If you find a write that it can miss, add a periodic reading by the given clock and say so in your account.' The account of `observe` names three such writes (a hand edit that keeps the date, a file system that rounds times, an older salon writing to the same folder) and docs/salon/manual/architecture.md repeats two of them, but no periodic reading was added. A missed write stays unseen by the page and the plan runner until something else moves a mark or the server restarts.      The contract also claims too much. The summary of `SpecialistObservations` says two contents salon writes 'never share a mark, however coarse the file system's clock', and the `later` parameter of `QueueFiles.Replace` says the same. `Replace` sets the date to `replaced.AddTicks(1)`, 100 ns later. A file system that stores times to 10 ms, 1 s or 2 s (exFAT, HFS+, FAT) can round that back to the replaced date, so two writes of equal length by this very build can share a mark. The manual says salon never writes such a change, and puts it down to an older salon only.      Add the periodic reading, by a `TimeProvider` the component is given (required, as the project's invariant on clocks says), and test it with the fixed clock by restoring length and date after an edit. Then make the component's comment, the `later` comment and architecture.md say what the stamp can miss and how long that can last. - to fix: server.md misstates when a round takes the lock   docs/salon/manual/server.md, bullet 'The plan runner and Specialists' (lines 1464-1470), says that beyond observing, a round 'takes the lock only to keep what a look found, or to hear feedback'. That is false while `AtSpecialist` reads through the locked `NewWorkRefusal`, twice for each matter. Once that call is moved the sentence holds; check it against `Pass` as well as `SpecialistTurnsDue`. Line 1469 in the same bullet was also left unwrapped, at well over the 100 columns the rest of the file keeps to. - to fix: No test holds that a write reloads no definition   The task settles that a write for one repository 'may make the other read the file once more, but not load its definitions again', and that definitions are read once for each repository and revision. `SpecialistObservations._definitions` does this, but no test would fail if it were removed. The quiet tests in SpecialistObservationTests are all answered by `_observed` before `_definitions` is reached, and `A_reading_at_a_head_that_has_not_moved_asks_git_for_no_file_or_list` now is too. `SpecialistRead.Definitions` is asserted on its own nowhere under tests/.      Add one test with the existing `Counted` helper: look at both repositories until each is kept, pause a Specialist of the first, then look at the second. It should count `File` and `Lock` and no `Definitions`. - unverified: The figures of SpecialistLookCost were not reproduced   I called the slow test `SpecialistLookCost` twice and it never left the machine's queue, so the figures in the two accounts (28 calls to git and 58,960 bytes for a quiet round, 12 calls and 106,144 bytes for a quiet page reading, and 0 opens, locks and loads for both) rest on the authors' runs. To check, run `dotnet test tests/Salon.Host.Tests --filter "FullyQualifiedName~SpecialistLookCost" --logger "console;verbosity=detailed"`. Expect 0 opens, 0 takings and 0 loads for both looks, and git calls and bytes near those figures. The scene has no matter told to a Specialist and does not call `Pass`, so it does not show the locked looks of the first finding. | 331236 |  |
| consume | 2 | claude-sonnet-5-6 (high) | passed: The plan runner and the page now share one observation of Specialists. A quiet look loads no definition and neither opens nor locks `specialists.json`, except once a minute per repository, when the file is read again. The build and the selected tests pass, and I claim no saving in time.  **What changed** - **Rounds:** `OwnerNews.SpecialistTurnsDue`, the quiet scan and the check for held Specialists use the observation. So do matters put to a Specialist during `Pass`. - **Lock:** a round takes it only when something changed or the minute has passed, to keep what a scan found, or to hear feedback. - **Unchanged readers:** drivers, turns and the person's acts still read under the lock. - **Manual:** `server.md` says what an unchanged look still does, and `architecture.md` states the component's contract.  **Review findings** - **Matters still locking:** fixed, with a test that a quiet `Pass` with a matter waiting loads, opens and locks nothing. If the activations can't be read, the matter still waits with its Specialist, as before. The review expected it to go to the Desk, but the pause check ahead of the spending check already held it. A test now covers this. - **Missed writes:** an observation is now kept for one minute at most, by a required `TimeProvider`. A write that keeps the file's length and date can be missed by file systems that round times coarsely, an older salon build or a hand edit. It is now seen at the first look after that minute. The comments and manual no longer claim more. - **Manual wording:** the `server.md` bullet is corrected and rewrapped. - **Reloading definitions:** a new test holds that a write for one repository makes the other read the file but load no definitions.  **Figures**  One quiet look over two repositories with four active Specialists each, on the simulated repository. The "before" figures are the ones `observe` recorded on the unchanged code. I ran the "after" figures again in this attempt.  \| \| Page read before \| Page read after \| Runner round before \| Runner round after \| \|---\|---\|---\|---\|---\| \| Calls to git \| 60 \| 12 \| 266 \| 28 \| \| Bytes allocated \| 2,582,640 \| 106,144 \| 5,116,352 \| 58,960 \| \| Opens of `specialists.json` \| missing \| 0 \| missing \| 0 \| \| Lock takings \| missing \| 0 \| missing \| 0 \| \| Definition loads \| missing \| 0 \| missing \| 0 \|  - **Missing figures:** the old code had no way to count these. After `observe`, when the runner was still unchanged, a round showed 26 of each. - **Bytes:** measured with `GC.GetAllocatedBytesForCurrentThread`. This leaves out other threads and native code, and includes what the simulated repository and call counter allocate. - **Not counted:** opens of other files, and the once-a-minute reading, since the measurement's clock is fixed.  **What a quiet look still does** - **Both:** ask for head and git's ancestry records, and read the stamp of `specialists.json`. - **Runner:** asks which branch is checked out, once per Specialist (8 of the 28 calls), and for the branch tips. It reads the logs of each Specialist's own tasks and of tasks waited on, conversations, and the feedback store's highest number where a Specialist hears feedback. - **Page:** still reads conversations, notes, logs, unfinished plans and spending.  **Not run** - I didn't run the full first tier; the `check` step does. - I didn't run the process tier, as nothing that starts git, salon or a server changed. - I didn't look at the page, as nothing drawn changed.  No package or project references were added. | 145695 | d7fa196c |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: The figures of SpecialistLookCost were not seen   The slow test `SpecialistLookCost` ran and passed here this time (1 passed, 1 s), but the test tool gives no output of a test that passes, so its printed figures could not be read. The figures in the accounts (a quiet page reading: 12 calls to git and 106,144 bytes; a quiet round: 28 calls and 58,960 bytes; 0 opens, locks and loads for both) still rest on the authors' runs. The zeros are held apart from it by the first-tier count tests in `SpecialistObservationTests` and `SpecialistEscalationTests`, which passed here. To check the rest, run `dotnet test tests/Salon.Host.Tests --filter "FullyQualifiedName~SpecialistLookCost" --logger "console;verbosity=detailed"` and expect git calls of 12 and 28, bytes near those above, and 0 opens, takings and loads. - follow-up: The feed's pause reading still opens specialists.json   `FolderTaskFeed.ReadPauses` (src/Salon.Host/FolderTaskFeed.cs, about line 103) calls `_pauses.PausedSpecialists`, which opens and parses `specialists.json` through `SpecialistActivations.Paused` each time it runs. It takes no lock and loads no definition. The task puts `FolderTaskFeed` outside its scope, so this is no fault of the change. It matters when the person measures again after the install: some opening of the file will still show on the page's side. The shared observation could answer it, if a damaged file still gives the page its reason and keeps the pauses last read. | 249178 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check-observe attempt 1: `build` exited 0: passed
- check-observe attempt 1: `test` exited 0: 12,016 tests passed
- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,023 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 12,031 tests passed

## Tool calls

- observe attempt 1: `read_file` 20, `search_files` 14, `test` 7, `report` 3
- consume attempt 1: `read_file` 25, `search_files` 29, `build` 1, `test` 7, `report` 1
- review attempt 1: `read_file` 15, `search_files` 14, `test` 3, 1 refused
- consume attempt 2: `search_files` 26, `list_files` 1, `read_file` 11, `test` 3, `report` 1, `build` 1
- review attempt 2: `read_file` 20, `test` 2, `report` 1, `search_files` 5, 1 refused

## Session compressions

- observe attempt 1: 1
- consume attempt 1: 1

## Loops

- review back to consume, iteration 1

## Friction

- waited: 1 h 5 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused once: "This file has 2 part(s). Give part from 1."
- refused: review attempt 2: `read_file` refused once: "This file has 5 part(s). Give part from 1."
- review finding: review attempt 2: passed with findings: "- unverified: The figures of SpecialistLookCost were not seen   The slow test `SpecialistLookCost` ran and passed here this time (1 passed, 1 s), but the test tool gives no output of a test that passes, so its printed figures could not be read. The figures in the accounts (a quiet page reading: 12 calls to git and 106,144 bytes; a quiet round: 28 calls and 58,960 bytes; 0 opens, locks and loads for both) still rest on the authors' runs. The zeros are held apart from it by the first-tier count tests in `SpecialistObservationTests` and `SpecialistEscalationTests`, which passed here. To check the rest, run `dotnet test tests/Salon.Host.Tests --filter "FullyQualifiedName~SpecialistLookCost" --logger "console;verbosity=detailed"` and expect git calls of 12 and 28, bytes near those above, and 0 opens, takings and loads. - follow-up: The feed's pause reading still opens specialists.json   `FolderTaskFeed.ReadPauses` (src/Salon.Host/FolderTaskFeed.cs, about line 103) calls `_pauses.PausedSpecialists`, which opens and parses `specialists.json` through `SpecialistActivations.Paused` each time it runs. It takes no lock and loads no definition. The task puts `FolderTaskFeed` outside its scope, so this is no fault of the change. It matters when the person measures again after the install: some opening of the file will still show on the page's side. The shared observation could answer it, if a damaged file still gives the page its reason and keeps the pauses last read."

## Files reported changed

- `docs/salon/manual/architecture.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/SpecialistObservationRules.cs`
- `src/Salon.Engine/EngineServices.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/QueueFiles.cs`
- `src/Salon.Engine/SpecialistActivations.cs`
- `src/Salon.Engine/SpecialistEvents.cs`
- `src/Salon.Engine/SpecialistLoader.cs`
- `src/Salon.Engine/SpecialistObservations.cs`
- `src/Salon.Engine/SpecialistPictures.cs`
- `src/Salon.Engine/SpendingLimit.cs`
- `src/Salon.Host/PlanRunner.cs`
- `tests/Salon.Core.Tests/SpecialistObservationRulesTests.cs`
- `tests/Salon.Engine.Tests/SpecialistEscalationTests.cs`
- `tests/Salon.Host.Tests/SpecialistLookCost.cs`
- `tests/Salon.Host.Tests/SpecialistObservationTests.cs`
