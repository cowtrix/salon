---
task: 20261225-0926-reviewed
address: SAL-TK-852
workflow: reviewed
steps: SAL-PL-79b
stopped: reviewed
started: 2026-12-24T22:26:33Z
ended: 2026-12-24T22:55:31Z
branch: sal/tk-852
base: 3823d8dffe01e726d76bd0bdc3b2b126d94e2372
tokens: 298348
by-model: claude-opus-5-6=83518, claude-sonnet-5-6=131312
budget: 0
---

# Task 20261225-0926-reviewed

## Task

> ## What is wanted
>
> The commands `salon reach on <address>`, `off`, `pair`, `devices` and `forget <device>`, and the store behind them: whether reach is on and for which host name, the pairing code that is live, and the devices that are paired. Everything is off until `salon reach on`.
>
> This step opens no port and signs nobody in. The next step, SAL-PL-79c, makes the server listen on port 5142 and calls this store to take a code and to recognise a device. So the store must hold those two operations, tested here, although no command calls them.
>
> The files below are where I started reading. They are a start and no limit within the step's files.
>
> ## Settled
>
> - The person chose this: `pair` shows a one-time code at the machine, the phone enters it once and stays signed in until unused for 30 days, `devices` lists devices, `forget` shuts one out at once.
> - A code lasts ten minutes and dies after five wrong tries: a sixth guess is refused even when it is right.
> - The data folder holds no code and no device's secret, only their hashes.
> - The reach port is 5142 and fixed. 5140 is the server's and 5141 the made-up page's.
> - `on` takes effect when the server next starts, and says so. `off` and `forget` take effect at once, so a running server must see them: the store is read again, not kept from the start.
>
> See "Decided" and "The author's choices" in `docs/salon/plans/SAL-PL-79-reaching-salon-from-a-phone.md`.
>
> ## The store: `src/Salon.Engine/Reach.cs`
>
> Copy the way `src/Salon.Engine/RepositoryList.cs` keeps one file in the data folder: `Hold` (a lock file, with a wait), `Change` (read, change and write under the lock), `Write` (a pending file moved into place, tried again while a reader has it open) and `Read` (opened so that another process may replace it). A missing file means reach is off. A file that cannot be read is an error that names the file, and never counts as "on" or as a paired device.
>
> What needs care:
>
> - **Taking a code is one change under the lock.** Checking the code, counting a wrong try, using the code up and adding the device must not be separate, or two phones can use one code, and guesses made at once can pass the limit of five. The count of wrong tries is in the file, so starting the server again does not give new tries.
> - Make codes and secrets with `System.Security.Cryptography.RandomNumberGenerator`, and compare hashes with `CryptographicOperations.FixedTimeEquals`. A person types the code on a phone, but its hash is in a file: make the code long enough for both.
> - Take the time from a `TimeProvider`, as `Program` does with `_clock`. The 30 days run from the device's last use, so recognising a device also records that use. The next step may ask on every request and every few seconds: do not write the file each time.
> - An expired or used code, and a device signed out by 30 days, are refused by the store itself, not only left out of a list.
> - Put the port number 5142 in one place that `Salon.Host` can use too.
>
> ## The commands: `src/Salon.Cli/Program.cs`
>
> - Add them to the argument switch in `CommandAsync` and to `UsageTemplate`, beside `repos`. `ListRepositories`, `AddRepository` and `RemoveRepository` are the pattern for a command over a store in `_data`, with `Fail(SetupFailed, ...)` for a refusal. The commands work from any folder, in no repository.
> - They are typed by the person. Do not add `reach` to `TakesDetached`.
> - `on` takes `https://` and a host name, and nothing else. Beyond the cases the line names, think of a port, a user name, a query, an IPv6 address in brackets and capital letters. Store the name in one form, as the next step compares it with a request's `Host` and `Origin`.
> - `on` prints the `tailscale serve` command that points the address at port 5142 on this machine. **Nothing in this plan was checked against Tailscale.** Check the command's form in Tailscale's own documentation if you can, and say in your account whether you did.
> - `devices` must print something that `forget` takes. No secret or hash is printed.
>
> ## Not settled: choose, and say it in the manual
>
> - Whether `off` keeps the paired devices for the next `on`. I would keep them, take no device while reach is off, and end a live code.
> - Whether a second `pair` replaces a code that is still live. I would replace it, so that one code is live at a time.
> - How a device is named in `devices`.
>
> ## Documents
>
> - `docs/salon/manual/server.md`: a new heading "Reach from away", with the setup in the order the person does it, and the three facts the step's line names, all three in plain words. Leave the lines near the top that say the server listens on this machine alone: SAL-PL-79c changes them. This step and SAL-PL-79c land together, but do not write as if this step already opens the port.
> - `docs/salon/manual/commands.md`: the five commands, with what each refuses.
>
> ## Tests: `tests/Salon.Engine.Tests/ReachTests.cs`
>
> - For the store, copy the shape of `tests/Salon.Engine.Tests/ArchivedTasksTests.cs`: a data folder of its own under the temporary folder, removed after, and a new store object over the same folder to show that what was written is what is read.
> - For the commands, `InProcessSalon.RunAsync` in `tests/Salon.Engine.Tests/InProcessSalon.cs` runs a command line in the test. Its overload with `register` replaces services, such as the clock. `tests/Salon.Host.Tests/ReposCommandTests.cs` shows its use, and `Adds_started_together_are_all_listed` there shows a test of changes made at once.
> - Use a clock the test sets, and wait for no real time. `HandTime` in that project moves timestamps and timers but not `GetUtcNow`, so it does not move a date.
>
> Cover at least:
>
> - a used code, an expired code, a right code after five wrong ones, a device unused for 30 days and a forgotten device, each refused;
> - a device used on day 29 is still known on day 31;
> - two attempts at once with one code give one device;
> - the file holds neither the code nor the device's secret;
> - each address that `on` refuses, and `pair` refused while reach is off.
>
> ## Done when
>
> The five commands work as the line says, the tests above pass with the rest of the suite, and the two documents say what the commands do. No listener, page or sign-in is part of this step.
>
> The step's line, as the user approved it: **Reach commands and paired devices.** `salon reach on <address>`, `off`, `pair`, `devices` and `forget <device>` are added to `src/Salon.Cli/Program.cs`, over a store this step defines in `src/Salon.Engine/Reach.cs` in the data folder, safe to write from a command while the server runs. Reach is off until `salon reach on`. `on` takes an `https://` host name and refuses `http`, a path, `localhost` and an IP address, prints the `tailscale serve` command that points the address at port 5142, and says that the server must be started again. `pair` prints a one-time code and is refused while reach is off. A device unused for 30 days is signed out. The step writes a heading "Reach from away" in `docs/salon/manual/server.md`, with the setup and with three facts the person asked for: the machine's name is published in a public ledger, traffic is encrypted from end to end, and the free plan is for non-commercial use only. A test is to catch a stranger let in by a used code, an expired code, a sixth guess, a device unused for 30 days or a forgotten device.
>
> This is step SAL-PL-79b of the plan in docs/salon/plans/SAL-PL-79-reaching-salon-from-a-phone.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-79b` is built: `salon reach on <address>`, `off`, `pair`, `devices` and `forget <device>` work over a new store in `src/Salon.Engine/Reach.cs`. The build passed, and so did the new `ReachTests`, the `repos` command tests and the source-rule tests I selected. I left the full suite to the check step. I ticked the step in the plan and changed only the five files it lists.  **Choices the task left to me** (all written in the manual): - `off` keeps the paired devices for the next `on`, shuts them out meanwhile and ends a live code. - A second `pair` replaces the live code. - `devices` names each device by a six-character id, with when it was paired and last used. - `on` accepts a slash or a dot after the host name and drops it, as a copied address often has the slash. - The code is 12 letters and digits, shown as `XXXX-XXXX-XXXX`. It can be typed in any case, with or without the dashes.  **Behaviour to know about:** - A device's use is written at most once an hour, so it can be signed out up to an hour short of 30 days after its real last use. - `on` accepts a short name with no dot, such as `https://laptop`. I expect Tailscale only serves HTTPS on the full name, so the manual asks for the full name.  **For `SAL-PL-79c`:** - It can call `Host()` (null while reach is off), `Take(code)` and `Recognise(secret)`, and use `Reach.Port` for 5142. - All three calls can throw `ReachException`, for example when the file cannot be read. Treat that as refused. - I added a sentence under "Reach from away" in `server.md` saying the server does not yet listen on 5142, so no phone can reach salon yet. `SAL-PL-79c` should remove it.  **Not verified:** - I had no web access, so the printed command, `tailscale serve --bg http://127.0.0.1:5142`, was not checked against Tailscale's documentation. It comes from my own knowledge of their command line. - The commands were run inside the tests, not as an installed `salon`. | 131312 | 2bfe3a06 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: The `tailscale serve` command was not checked   `salon reach on` prints `tailscale serve --bg http://127.0.0.1:5142` (`ReachOn` in src/Salon.Cli/Program.cs). Neither the author nor this review could reach Tailscale's documentation. The form matches what I know of the current command line, but nobody has run it. The trial SAL-PL-79f is the first real check. - follow-up: SAL-PL-79c: a new host name shows in `Host()` at once   `salon reach on` says it takes effect when the server next starts, but `Reach.Host()` reads the file at each call, and `Recognise` and `Take` work again as soon as reach is on. If a server that already listens on 5142 compares each request with `Host()`, then `reach on` with another name, or `off` followed by `on`, takes effect without a restart. SAL-PL-79c should compare with the name read at start and use the store only to see `off` and `forget`, or change what the command and the manual say. - follow-up: SAL-PL-79c: a failed read is not a forgotten device   `Recognise` and `Host` throw `ReachException` when reach.json cannot be opened, with no second try. `Read` in src/Salon.Engine/Reach.cs copies RepositoryList here, as the task asked. A page that asks every few seconds could meet a short failure while another process replaces the file. I did not see this happen. SAL-PL-79c should refuse that one request or try again, and should not clear the cookie or end the page for good. `Write` and `Directory.CreateDirectory` can also throw a plain `IOException` or `UnauthorizedAccessException`, so catching `ReachException` alone does not cover every failure of `Take` and `Recognise`. - follow-up: SAL-PL-79c: remove the "does not yet listen" sentence   docs/salon/manual/server.md, under "Reach from away", says that the server does not yet listen on port 5142, so no phone can reach salon yet. That is right for this step and becomes false with SAL-PL-79c. The line of SAL-PL-79c in the plan names other lines of server.md to change, but not this one. | 167036 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,483 tests passed

## Tool calls

- implement attempt 1: `read_file` 16, `search_files` 9, `build` 2, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 9, `search_files` 3, `test` 1, 1 refused

## Friction

- waited: 15 min in all to start or for the machine's resources
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- unverified: The `tailscale serve` command was not checked   `salon reach on` prints `tailscale serve --bg http://127.0.0.1:5142` (`ReachOn` in src/Salon.Cli/Program.cs). Neither the author nor this review could reach Tailscale's documentation. The form matches what I know of the current command line, but nobody has run it. The trial SAL-PL-79f is the first real check. - follow-up: SAL-PL-79c: a new host name shows in `Host()` at once   `salon reach on` says it takes effect when the server next starts, but `Reach.Host()` reads the file at each call, and `Recognise` and `Take` work again as soon as reach is on. If a server that already listens on 5142 compares each request with `Host()`, then `reach on` with another name, or `off` followed by `on`, takes effect without a restart. SAL-PL-79c should compare with the name read at start and use the store only to see `off` and `forget`, or change what the command and the manual say. - follow-up: SAL-PL-79c: a failed read is not a forgotten device   `Recognise` and `Host` throw `ReachException` when reach.json cannot be opened, with no second try. `Read` in src/Salon.Engine/Reach.cs copies RepositoryList here, as the task asked. A page that asks every few seconds could meet a short failure while another process replaces the file. I did not see this happen. SAL-PL-79c should refuse that one request or try again, and should not clear the cookie or end the page for good. `Write` and `Directory.CreateDirectory` can also throw a plain `IOException` or `UnauthorizedAccessException`, so catching `ReachException` alone does not cover every failure of `Take` and `Recognise`. - follow-up: SAL-PL-79c: remove the "does not yet listen" sentence   docs/salon/manual/server.md, under "Reach from away", says that the server does not yet listen on port 5142, so no phone can reach salon yet. That is right for this step and becomes false with SAL-PL-79c. The line of SAL-PL-79c in the plan names other lines of server.md to change, but not this one."

## Files reported changed

- `docs/salon/manual/commands.md`
- `docs/salon/manual/server.md`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Engine/Reach.cs`
- `tests/Salon.Engine.Tests/ReachTests.cs`
