# Install of `bef0e92289cc`, a landing freed, and two test faults mended

Work done by hand from 23:29 on 2026-12-28 to 00:03 on 2026-12-29, with the person.

## What was done

- **Gate n of SAL-PL-85 was freed.** The landing was approved and not merged, as
  `docs/salon/README.md` held an uncommitted change in the main checkout. That file alone was
  stashed, salon merged the landing at `bef0e9228` within two minutes, and the person's line was
  put back by hand under the line the landing added. The stash is still there and is not needed.
- **The process tier was run on `main` at `bef0e92289cc`**, with the repository paused and no
  task running: 1,103 passed and 3 failed, in about 12 minutes.
  - `HardeningGitTests.Rewriting_the_worktrees_git_file_cannot_redirect_the_commit` failed with
    "There is no branch 'tst/tk-1'" and passed when run again alone. Nothing was changed for it.
  - `DeskMachineCommandsTests.An_approved_plan_reaches_both_adapters_with_the_models_the_Desk_chose`
    failed every time. The test names the stub program by a path relative to the test's repository,
    which is in the temp folder on `C:`. The checkout moved to `V:` on 2026-12-28, so the path came
    out absolute. `StandIn.RunAsync` then took the program for a file the launcher had removed,
    and wrote it again as text. `StandIn.RunAsync` now leaves a file that is still there as it is.
  - `TaskLockTests.A_second_driver_is_refused_with_the_holder_named_and_changes_nothing` failed
    every time in its `budget` row. SAL-TK-1069 made `salon budget` keep a raise for a task that a
    process holds, where it was refused before. The row is removed. `RaisingTests` and
    `InterveneLauncherTests` hold the new behaviour (read in the commit's file list, not run apart).
- **After the two changes** the process tier of `Salon.Host.Tests` passed, 279 of 279. All tiers of
  that project gave 1,052 passed and 1 failed: `DeskListCost.The_first_list_of_a_desk_with_a_thousand_merged_tasks`,
  which passed when run again alone. The other projects' process tier was not run again, as no
  file of theirs changed.
- **`salon install` built `bef0e92289cc`**, and the server was started again on it. Its page
  answered 200 on port 5140. The repository was resumed, and its three tasks went on.

The two changes to the tests are not committed. The installed build does not hold them, and needs
none of them: no file of `src` changed.

## Friction

- **An approved landing stopped on an uncommitted file that salon could have mended.** The
  uncommitted change and the landing each added one line at the same place of a table. Salon said
  to commit, stash or discard the file, and waited. The person, 2026-12-28: "it should really have
  been mendable." Popping the stash afterwards would have conflicted, so the line was typed again.
  The same stop comes at every landing that touches a file with an uncommitted change.
- **Two tests of the process tier were broken on `main` and no check said so in a way that held
  anything.** One broke when SAL-TK-1069 changed what the test's row asserted; no check of that
  task runs the tier. The landing of SAL-PL-85 showed `process` as failed, and it does not hold
  the gate.
- **A test passed only while the checkout and the temp folder were on one drive.** Nothing in the
  test said that it relied on a relative path, and the failure read as a task that escalated. The
  provider's error was found only by printing the task's log from the test.
- **Two tests failed once and passed alone**, one in the process tier on a quiet machine and one
  when every tier of a project ran together. Neither is marked `flaky`.
