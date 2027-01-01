---
task: 20270101-0046-light
address: SAL-TK-1251
workflow: light
stopped: gate
started: 2026-12-31T13:46:17Z
ended: 2026-12-31T13:59:12Z
branch: sal/tk-1251
base: 55882513fdc7701f82aaa4a1d6f9a98e32d5028f
tokens: 38481
by-model: claude-haiku-5-5=43620, claude-sonnet-5-6=36300
budget: 0
---

# Task 20270101-0046-light

## Task

> The test `WebPushTests.Starts_at_once_end_with_one_pair` (tests/Salon.Engine.Tests/WebPushTests.cs) fails now and then in a wide run, saying that `push-key.pem` is in use by another process, and passes when run again.
>
> **Likely cause, from reading the code; it has not been reproduced on purpose.** `WebPush.ReadKey` (src/Salon.Engine/WebPush.cs) reads the key file with `File.ReadAllText`, which shares the file for reading only. `Key()` makes the pair in a pending file and moves it to `KeyPath`. On Windows the mover holds a handle with delete access for an instant after the new name appears. A second start that opens the file in that instant gets a sharing violation, which `ReadKey` turns into "The push keys at ... could not be read". Two real servers starting at once could meet the same error, so this is a fault of the product and not only of the test.
>
> **What is wanted**
> - `ReadKey` opens the file as `Reach.Read` does (src/Salon.Engine/Reach.cs, near line 279): a `FileStream` with `FileShare.ReadWrite | FileShare.Delete`, read through a `StreamReader`, with a short comment saying that another process may be moving the file into place.
> - What it answers for a missing file, an unreadable file and a file that is no valid key stays as it is.
> - Add one test in `WebPushTests` that fails without the change every time, not by luck. One way to try: make the key with `Push.PublicKey()`, hold the file open with a second `FileStream` that has delete access and shares everything (`FileOptions.DeleteOnClose` asks for that access on Windows), and see that `Push.PublicKey()` still gives the same key. If that does not fail on the old code, find another way that does, or say in your account that you found none.
>
> **Settled:** no retry loop, no lock, no change to how the pair is made or moved, and the existing test is neither loosened nor marked `flaky`.
>
> **Done when** the new test fails on the old read and passes on the new one, and all of `WebPushTests` passes. Say in your account whether you saw the new test fail first.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-haiku-5-5 | passed: `WebPush.ReadKey` now reads the key file the way `Reach.Read` does, and a new test in `WebPushTests` fails on the old read and passes on the new one. I saw the new test fail first.  **What changed** - `src/Salon.Engine/WebPush.cs`, `ReadKey`: the file is opened with `FileStream(..., FileAccess.Read, FileShare.ReadWrite \| FileShare.Delete)` and read through a `StreamReader`. There is a one-line comment saying another process may be moving the file into place. Missing, unreadable and invalid files answer as before. The key-making, moving, retry and lock code is untouched. - `tests/Salon.Engine.Tests/WebPushTests.cs`: added `A_key_file_another_process_holds_open_for_deletion_is_still_read`. It makes the key with `PublicKey()`, holds the file open with a `FileStream` that has delete access (`FileOptions.DeleteOnClose`, sharing read, write and delete), and checks that `PublicKey()` still returns the same key. The existing test is unchanged and not marked `flaky`.  **Verification** - `build` passed. - With the old `File.ReadAllText` read restored, the new test failed with `The process cannot access the file ... because it is being used by another process`. I then put the fix back. - With the fix, all 33 tests in `WebPushTests` pass.  **Unverified** - The failure was shown on Windows only. On Linux, .NET does not treat delete access as a conflict, so the new test would likely pass on the old code there. It is written for the Windows case the task describes. - I did not run the process tier or the whole suite. No change here touches git, salon or a server.  **Dependencies:** none added. | 2181 | f88a9628 |
| check | 1 | driver | passed: checks passed | 0 |  |
| confirm | 1 | claude-sonnet-5-6 (high) | passed: - unverified: New test's failure on the old read not re-run   I may not change files, so I did not run `A_key_file_another_process_holds_open_for_deletion_is_still_read` against `File.ReadAllText`. The author says it failed there with the sharing violation, and reading the code agrees: on Windows, `ReadAllText` does not share delete while the test's handle holds delete access. To check, restore the old read in `WebPush.ReadKey` and run that test on Windows. It should fail with 'being used by another process'. - unverified: The intermittent failure itself was not reproduced   The task's cause for `Starts_at_once_end_with_one_pair` failing comes from reading the code. The new test shows that a handle with delete access no longer blocks the read. It does not show that such a handle caused the failures seen in wide runs. If `push-key.pem` is reported in use again after this change, the cause is something else. | 36300 |  |

## Texts that judged

- confirm attempt 1: role `633ED7594A27B64A`, templates `2335C7A7A982841B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,530 tests passed

## Tool calls

- implement attempt 1: `read_file` 3, `build` 1, `test` 3
- confirm attempt 1: `read_file` 2, `search_files` 2, `test` 1

## Friction

- review finding: confirm attempt 1: passed with findings: "- unverified: New test's failure on the old read not re-run   I may not change files, so I did not run `A_key_file_another_process_holds_open_for_deletion_is_still_read` against `File.ReadAllText`. The author says it failed there with the sharing violation, and reading the code agrees: on Windows, `ReadAllText` does not share delete while the test's handle holds delete access. To check, restore the old read in `WebPush.ReadKey` and run that test on Windows. It should fail with 'being used by another process'. - unverified: The intermittent failure itself was not reproduced   The task's cause for `Starts_at_once_end_with_one_pair` failing comes from reading the code. The new test shows that a handle with delete access no longer blocks the read. It does not show that such a handle caused the failures seen in wide runs. If `push-key.pem` is reported in use again after this change, the cause is something else."

## Files reported changed

- `src/Salon.Engine/WebPush.cs`
- `tests/Salon.Engine.Tests/WebPushTests.cs`
