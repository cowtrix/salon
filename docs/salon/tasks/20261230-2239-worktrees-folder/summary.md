# `SALON_WORKTREES` names the folder worktrees are made under

Work done by hand on 2026-12-30, with the person.

## Why

The repository was moved to `V:`, a Dev Drive, on 2026-12-28 so that the antivirus would slow
builds less. Salon still made every worktree under the temporary folder on `C:`, so each task's
build, test run and edits stayed there: all 29 salon, dotnet and agent processes running on
2026-12-30 named `C:` paths. The person, 2026-12-30: "We just want salon development processes
to happen in V:".

## What was done

- **`Driver.WorktreeRootOf` reads `SALON_WORKTREES`.** Where the variable names a folder, worktrees
  are made under it; unset or empty, they are made under `<temp>/salon/worktrees` as before. Every
  worktree of a task and of a plan takes its folder from this one function.
- **`WorktreesFolderTests`** holds both branches. It tests the function that chooses the folder,
  not the read of the variable: a test that set the variable would change it for every test
  running beside it.
- **`docs/salon/manual/server.md`** says where worktrees are made and how to name another folder.
- **The first tier passed** before the last two edits, 12,866 tests in eight projects. After them
  the three classes that touch the folder were run again and passed, 19 tests. The process tier
  was not run.
- **A second model read the change** and what happens to work under the old folder, without
  building or running anything. It found every worktree of `src` goes through the function, and
  no uncommitted work lost by a change of folder that is not lost today. A kept author session
  is likely not found from the new folder, as the provider files a session by the folder it ran
  in; salon then records the session lost and runs the attempt with its whole prompt. That was
  read, not tried.

Nothing is committed or installed, and the variable is not set.

Also on the machine: `NUGET_PACKAGES` is set for the user to `V:\nuget`, a copy of the package
cache.

## Not done

- **A check's own temporary files stay on `C:`.** `Shell.StartInfo` removes every `SALON_*`
  variable from a project's commands, so salon's tests, run as a check, make their test
  repositories' worktrees under the temporary folder still. The worktree the check runs in is
  under the named folder.
- **A folder that cannot be made is not refused when it is set.** A task then fails at its first
  worktree. A plan's checks do not run and nothing says why: `ChecksLock.TryTake` reads the error
  as the lock being held. That was so before; a folder on a drive that can be absent makes it
  easier to meet.
- **Nothing sweeps the old folder.** `%TEMP%\salon\worktrees` held about 767,000 folders, nearly
  all of other repository keys, most empty or holding one `.checks.lock`. They are likely the
  test repositories of test runs; that was not traced.

## Friction

- **The move to another drive moved nothing that mattered, and nothing said so.** The person
  moved the repository to escape the antivirus and learned two days later, from a list of
  processes, that the work was still on `C:`.
- **The first mend was too wide.** The user's `TEMP` and `TMP` were pointed at `V:` to move the
  worktrees, which moved every program's temporary files. The person had it undone. Salon had no
  setting of its own for the folder, which is what this work adds.
- **Test runs leave hundreds of thousands of folders in the temporary folder.** Found only by
  listing it. No check counts them and nothing removes them.
