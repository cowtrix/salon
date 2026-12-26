---
task: 20261227-0207-reviewed-2
address: SAL-TK-968
workflow: reviewed
steps: SAL-PL-89h
stopped: reviewed
started: 2026-12-26T15:07:58Z
ended: 2026-12-26T15:31:01Z
branch: sal/tk-968
base: e5b740fe235df41cb41573ad2955794b3ec97718
tokens: 369470
by-model: claude-opus-5-6=93621, claude-sonnet-5-6=182228
budget: 0
---

# Task 20261227-0207-reviewed-2

## Task

> Read `docs/salon/manual/server.md`, "How the feed reads", first: SAL-PL-89e is merged. `ReadingRepositoryFactory.Reader()` in `src/Salon.Engine/Factories.cs` gives a `RepositoryReader`, whose `Open` returns one repository per folder until `Forget()`, and which keeps what a full commit id answers. The rule above the gain comes from the request for this plan: nothing may become stale, a change by another process, by git or by hand is seen as soon as today, and a crash leaves nothing wrong.
>
> Where the cost is. In `SpecialistPictures.Read`, `Look` loads every definition. Then for each Specialist `Reasons` loads all of them again through `Holding`, and `Spend` opens the repository and loads all again through `SpendingLimit.Standing`, then counts the repository's own total again. `SpecialistPictures` is made only by the registrations, so its constructor can take `ReadingRepositoryFactory` with no change in `EngineServices.cs`. A new `SpecialistActivations` is made at each reading, so what was loaded must be held where it outlives one, per repository and head commit.
>
> The trap. The reader keeps `Head` and the tips until it forgets. `SpecialistActivations.Under` may write: it withdraws grants by the committed definitions, and `SpecialistEvents.Changed` writes a revision it takes from `ResolveBranch`. If they answer from before the lock, an older reading replaces a newer one, which the comment on `Under` rules out. So once the lock is held, head and tips must be asked of git again; the simplest way is for the pictures' reader to forget at that moment. One question for head for each lock is fine and expected; what may not grow with the number of Specialists is asking for files and lists. Every other caller of `Under` keeps its behaviour. `SpecialistLoader.Refusal`, with a drafted file, never uses what was kept.
>
> Spending. The private `SpendingLimit.Cap(config, name, standing)` already counts from a standing; the new form can be that one opened up. Ask the repository's `Read` only when the first active or paused Specialist needs it; if it fails, every spend is null, as now. The static `Heard`, which `src/Salon.Cli/Program.cs` calls with its own repository, keeps its answers.
>
> Tests, in `tests/Salon.Host.Tests/SpecialistCountsTests.cs`:
> - Take the set-up of the `SpecialistFeedTests` constructor and its `Look()`, which moves the hand clock past `DeskFeed.SpecialistLook`: without it the next refresh does not read, and a test passes for the wrong reason. Or call `SpecialistPictures.Read` directly.
> - Count through `CountingSource`, with two numbers of active Specialists.
> - Make every outside change through a second repository, activations or file write, never through the object under test.
> - Add one for the trap: a definition committed after the reading has asked head and before a lock is taken is the one judged under that lock.
>
> `server.md`: rewrite only the item "The Specialists". SAL-PL-89f adds an item elsewhere in that list at the same time.
>
> The step's line, as the user approved it: **Read Specialists once per head.** `SpecialistPictures.Read` keeps the repository that SAL-PL-89e shares, forgets its head and tips at the start of each reading, and reads definitions, workflows, held plans and the committed `salon.json` that `SpecialistLoader` checks definitions against through that repository, so that they are loaded once for each head commit. The `salon.json` that gives the weights, limit and period of a Specialist's spending is still read from the main checkout's disk at each reading, with `ConfigLoader.Load` as now, and nothing of it is kept. This follows the request's rule that nothing may become stale: a change made by another process, by git or by hand is seen as soon as now, and a crash leaves nothing wrong. `SpecialistActivations.Holding` uses what was loaded, where the head asked under the lock is the commit that was loaded. `SpecialistPictures.Spend` hands `SpendingLimit` the standing that the reading already holds, through a new form of `SpendingLimit.Cap` that takes a `SpecialistStanding`, so that the spend opens no repository and loads no definition. `SpendingLimit.Read` is asked once in a reading, not once for each Specialist. `specialists.json`, activations, conversations and logs are read from their files each time, and `SpecialistActivations.Under` still asks head under its lock. A new test file counts calls to git through `CountingSource`, as `FeedCountsTests` does, over Specialists that the file commits and activates itself, as `tests/Salon.Host.Tests/SpecialistFeedTests.cs` does. The tests catch: calls to git for files or file lists that grow with the number of Specialists; a quiet reading that asks git for a file at an unmoved head; a definition committed by git, and its cap, not shown by the next reading; a limit edited by hand in `salon.json`, not committed, and not shown by the next reading; an activation written by another process and not shown; and spending written by another process and not shown.
>
> This is step SAL-PL-89h of the plan in docs/salon/plans/SAL-PL-89-incremental-reads-in-server-and-status.md.
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I built SAL-PL-89h and ticked it in the plan. A reading of the Specialists now asks git for no file or file list while head hasn't moved. The build and the tests I selected passed; the full checks run after this step.  **What changed** - **Loading:** `SpecialistPictures` keeps the loaded definitions for each repository and head commit, in memory only. Held plans are read through the shared kept answers. - **The trap:** head and branch tips are asked again under every activations lock. I removed that once to check, and the trap test then failed. - **Spending:** there is a new `SpendingLimit.Cap(config, standing)`, so a spend opens no repository and loads no definition. The repository's total is counted once per reading, and only if a Specialist needs it. If that fails, every spend is empty, as before. - **Other callers:** `SpecialistActivations` behaves as before for everyone else, and `SpecialistLoader.Refusal` never uses anything kept. - **Tests and manual:** I added `tests/Salon.Host.Tests/SpecialistCountsTests.cs` and rewrote only the "The Specialists" item in `server.md`.  **Things that differ from what you might expect** - Each reading makes a new shared reader instead of keeping one and telling it to forget at the start. The effect is the same, and two readings at once can't affect each other. - A quiet reading still opens the repository once and asks for head once per lock, so those calls still grow with the number of active Specialists. The task said this was expected. - The cap shown with a spend comes from how the Specialist stood at the start of the reading. A definition committed partway through shows its new cap at the next reading. - `SpecialistLoader.cs` is listed for this step but needed no change. I changed no unlisted files apart from the plan tick.  **Not verified:** I didn't time anything or run on real git; SAL-PL-89r takes those figures. I didn't run the `process` tests, since nothing I changed starts git, salon or a server. | 182228 | cfb08923 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: Gain on real git is not timed   The counts are proved only over the simulated repository through CountingSource. No tool of this task times a reading over real git. SAL-PL-89r is the step that does: run the timing test that SAL-PL-89a adds, on the person's repository with its active Specialists. Expect a Specialists' reading at an unmoved head to spend no time on loading definitions, and to ask git only to open the repository once and for head once under each activations lock. - follow-up: One line in "The Specialists" is not wrapped   docs/salon/manual/server.md:1223, 'answer is judged there. The committed definitions, with the workflows and the committed `salon.json` they are', runs to about 110 characters where the lines around it wrap near 95. It renders the same. Rewrap it when the section is next edited, for example by SAL-PL-89f. | 187242 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AF815EFC57074346`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,475 tests passed

## Tool calls

- implement attempt 1: `read_file` 14, `search_files` 25, `list_files` 1, `test` 3, `build` 1, `plan_step` 1
- review attempt 1: `read_file` 14, `search_files` 13, `test` 1

## Friction

- waited: 11 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: Gain on real git is not timed   The counts are proved only over the simulated repository through CountingSource. No tool of this task times a reading over real git. SAL-PL-89r is the step that does: run the timing test that SAL-PL-89a adds, on the person's repository with its active Specialists. Expect a Specialists' reading at an unmoved head to spend no time on loading definitions, and to ask git only to open the repository once and for head once under each activations lock. - follow-up: One line in "The Specialists" is not wrapped   docs/salon/manual/server.md:1223, 'answer is judged there. The committed definitions, with the workflows and the committed `salon.json` they are', runs to about 110 characters where the lines around it wrap near 95. It renders the same. Rewrap it when the section is next edited, for example by SAL-PL-89f."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Engine/SpecialistActivations.cs`
- `src/Salon.Engine/SpecialistPictures.cs`
- `src/Salon.Engine/SpendingLimit.cs`
- `tests/Salon.Host.Tests/SpecialistCountsTests.cs`
